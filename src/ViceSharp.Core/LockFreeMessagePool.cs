// This file is part of ViceSharp.
// Copyright (C) 2026 ViceSharp Contributors
//
// This program is free software; you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation; either version 2 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License along
// with this program; if not, write to the Free Software Foundation, Inc.,
// 51 Franklin Street, Fifth Floor, Boston, MA 02110-1301 USA.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using ViceSharp.Abstractions;

namespace ViceSharp.Core;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Lock-free fixed-capacity message pool used by <see cref="LockFreePubSub"/>.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-PUBSUB-001 ac-fr-pubsub-001-contract. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class LockFreeMessagePool : IMessagePool
{
    private readonly MessageSlot[] _slots;
    private readonly int[] _next;
    private readonly int _slotIndexMask;
    private int _freeHead;
    private int _activeCount;
    private long _sequence;
    private long _exhaustedRentCount;
    private long _forcedReclamationCount;

    /// <summary>
    /// Creates a fixed-capacity message pool.
    /// </summary>
    public LockFreeMessagePool(int capacity = 8192, int inlinePayloadSize = 64)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(inlinePayloadSize);

        InlinePayloadSize = inlinePayloadSize;
        _slots = new MessageSlot[capacity];
        _next = new int[capacity];
        _slotIndexMask = (capacity & (capacity - 1)) == 0 ? capacity - 1 : -1;

        for (var i = 0; i < capacity; i++)
        {
            _slots[i] = new MessageSlot(inlinePayloadSize);
            _next[i] = i + 1;
        }

        _next[capacity - 1] = -1;
        _freeHead = 0;
    }

    /// <summary>
    /// Maximum payload bytes stored inline in each slot.
    /// </summary>
    public int InlinePayloadSize { get; }

    /// <inheritdoc />
    public int Capacity => _slots.Length;

    /// <inheritdoc />
    public int ActiveCount => Volatile.Read(ref _activeCount);

    /// <summary>
    /// Number of rent attempts that failed because all slots were active.
    /// </summary>
    public long ExhaustedRentCount => Interlocked.Read(ref _exhaustedRentCount);

    /// <summary>
    /// Number of active slots reclaimed by frame-boundary reset.
    /// </summary>
    public long ForcedReclamationCount => Interlocked.Read(ref _forcedReclamationCount);

    /// <inheritdoc />
    public MessageHandle Rent()
    {
        if (TryRentForPublish(default, MessageKind.Unknown, payloadLength: 0, out var handle))
        {
            return handle;
        }

        throw new InvalidOperationException("The message pool is exhausted.");
    }

    /// <inheritdoc />
    public void Return(MessageHandle handle)
    {
        if (!IsCurrentHandle(handle, out var slot))
        {
            return;
        }

        while (true)
        {
            var refCount = Volatile.Read(ref slot.RefCount);
            if (refCount <= 0)
            {
                return;
            }

            if (Interlocked.CompareExchange(ref slot.RefCount, refCount - 1, refCount) != refCount)
            {
                continue;
            }

            if (refCount == 1)
            {
                slot.PayloadLength = 0;
                slot.UsesArena = false;
                slot.ArenaOffset = 0;
                if (slot.RentedFromFreeStack)
                {
                    PushFreeSlot(handle.SlotIndex);
                }

                Interlocked.Decrement(ref _activeCount);
            }

            return;
        }
    }

    /// <inheritdoc />
    public void Reset()
    {
        var activeCount = Volatile.Read(ref _activeCount);
        if (activeCount > 0)
        {
            Interlocked.Add(ref _forcedReclamationCount, activeCount);
        }

        for (var i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i];
            slot.Generation = NextGeneration(slot.Generation);
            slot.RefCount = 0;
            slot.Topic = default;
            slot.Kind = MessageKind.Unknown;
            slot.PayloadLength = 0;
            slot.UsesArena = false;
            slot.ArenaOffset = 0;
            slot.RentedFromFreeStack = false;
            _next[i] = i + 1;
        }

        _next[_next.Length - 1] = -1;
        Volatile.Write(ref _freeHead, 0);
        Volatile.Write(ref _activeCount, 0);
    }

    internal bool TryRent(Topic topic, MessageKind kind, int payloadLength, out MessageHandle handle)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(payloadLength);

        while (true)
        {
            var head = Volatile.Read(ref _freeHead);
            if (head < 0)
            {
                Interlocked.Increment(ref _exhaustedRentCount);
                handle = MessageHandle.Invalid;
                return false;
            }

            var next = _next[head];
            if (Interlocked.CompareExchange(ref _freeHead, next, head) != head)
            {
                continue;
            }

            var slot = _slots[head];
            var generation = NextGeneration(slot.Generation);
            var sequence = Interlocked.Increment(ref _sequence);
            slot.Generation = generation;
            slot.Topic = topic;
            slot.Kind = kind;
            slot.PayloadLength = payloadLength;
            slot.UsesArena = false;
            slot.ArenaOffset = 0;
            slot.RentedFromFreeStack = true;
            Volatile.Write(ref slot.RefCount, 1);
            Interlocked.Increment(ref _activeCount);

            handle = new MessageHandle(this, head, generation, topic, kind, payloadLength, sequence);
            return true;
        }
    }

    internal bool TryRentForPublish(Topic topic, MessageKind kind, int payloadLength, out MessageHandle handle)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(payloadLength);

        var sequence = Interlocked.Increment(ref _sequence);
        var start = GetSlotIndex(sequence - 1);
        for (var probe = 0; probe < _slots.Length; probe++)
        {
            var slotIndex = _slotIndexMask >= 0
                ? (start + probe) & _slotIndexMask
                : (start + probe) % _slots.Length;
            var slot = _slots[slotIndex];
            if (Interlocked.CompareExchange(ref slot.RefCount, 1, 0) != 0)
            {
                continue;
            }

            var generation = NextGeneration(slot.Generation);
            slot.Generation = generation;
            slot.Topic = topic;
            slot.Kind = kind;
            slot.PayloadLength = payloadLength;
            slot.UsesArena = false;
            slot.ArenaOffset = 0;
            slot.RentedFromFreeStack = false;
            Interlocked.Increment(ref _activeCount);

            handle = new MessageHandle(this, slotIndex, generation, topic, kind, payloadLength, sequence);
            return true;
        }

        Interlocked.Increment(ref _exhaustedRentCount);
        handle = MessageHandle.Invalid;
        return false;
    }

    private int GetSlotIndex(long value) =>
        _slotIndexMask >= 0
            ? (int)value & _slotIndexMask
            : (int)(value % _slots.Length);

    internal void ReturnPublished(MessageHandle handle)
    {
        if (!IsCurrentHandle(handle, out var slot))
        {
            return;
        }

        slot.PayloadLength = 0;
        slot.UsesArena = false;
        slot.ArenaOffset = 0;
        Volatile.Write(ref slot.RefCount, 0);
        Interlocked.Decrement(ref _activeCount);
    }

    internal Span<byte> GetInlinePayloadSpan(MessageHandle handle, int payloadLength)
    {
        if (payloadLength > InlinePayloadSize)
        {
            throw new ArgumentOutOfRangeException(nameof(payloadLength), payloadLength, "Payload is larger than the inline slot.");
        }

        if (!IsCurrentHandle(handle, out var slot))
        {
            throw new InvalidOperationException("The message handle is not active in this pool.");
        }

        slot.PayloadLength = payloadLength;
        slot.UsesArena = false;
        slot.ArenaOffset = 0;
        return slot.InlinePayload.AsSpan(0, payloadLength);
    }

    internal void SetArenaPayload(MessageHandle handle, int offset, int payloadLength)
    {
        if (!IsCurrentHandle(handle, out var slot))
        {
            throw new InvalidOperationException("The message handle is not active in this pool.");
        }

        slot.PayloadLength = payloadLength;
        slot.UsesArena = true;
        slot.ArenaOffset = offset;
    }

    internal ReadOnlySpan<byte> GetPayloadSpan(MessageHandle handle, PayloadArena arena)
    {
        if (!IsCurrentHandle(handle, out var slot))
        {
            throw new InvalidOperationException("The message handle is not active in this pool.");
        }

        return slot.UsesArena
            ? arena.GetSpan(slot.ArenaOffset, slot.PayloadLength)
            : slot.InlinePayload.AsSpan(0, slot.PayloadLength);
    }

    private void PushFreeSlot(int slotIndex)
    {
        while (true)
        {
            var head = Volatile.Read(ref _freeHead);
            _next[slotIndex] = head;
            if (Interlocked.CompareExchange(ref _freeHead, slotIndex, head) == head)
            {
                return;
            }
        }
    }

    private bool IsCurrentHandle(MessageHandle handle, out MessageSlot slot)
    {
        slot = null!;
        if (!handle.IsValid || !ReferenceEquals(handle.Owner, this) || (uint)handle.SlotIndex >= (uint)_slots.Length)
        {
            return false;
        }

        var candidate = _slots[handle.SlotIndex];
        if (Volatile.Read(ref candidate.RefCount) <= 0 || candidate.Generation != handle.Generation)
        {
            return false;
        }

        slot = candidate;
        return true;
    }

    private static int NextGeneration(int generation)
    {
        var next = unchecked(generation + 1);
        return next <= 0 ? 1 : next;
    }

    private sealed class MessageSlot
    {
        public MessageSlot(int inlinePayloadSize)
        {
            InlinePayload = new byte[inlinePayloadSize];
        }

        public readonly byte[] InlinePayload;
        public int Generation;
        public int RefCount;
        public Topic Topic;
        public MessageKind Kind;
        public int PayloadLength;
        public bool UsesArena;
        public bool RentedFromFreeStack;
        public int ArenaOffset;
    }
}
