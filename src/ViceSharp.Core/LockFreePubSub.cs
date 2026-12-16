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

/// <summary>
/// Lock-free publish/subscribe implementation for the emulation hot path.
/// Publish uses a fixed route table, preallocated subscriber slots, and preallocated message storage.
/// Subscribe and unsubscribe are cold-path slot updates.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-PUBSUB-001 ac-fr-pubsub-001-contract. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class LockFreePubSub : IPubSub
{
    private const int DefaultMessageCapacity = 8192;
    private const int DefaultInlinePayloadSize = 64;
    private const int DefaultArenaCapacity = 64 * 1024;
    private const int DefaultTopicCapacity = 256;
    private const int DefaultSubscribersPerTopic = 16;
    private const int DefaultSubscriptionCapacity = 256;

    private readonly System.Threading.Lock _subscriptionLock = new();
    private readonly LockFreeMessagePool _messagePool;
    private readonly PayloadArena _payloadArena;
    private readonly int _inlinePayloadSize;
    private readonly int _subscribersPerTopic;

    private TopicRoute?[] _routes;
    private SubscriptionSlot?[] _subscriptionSlots;
    private int[] _freeSubscriptionSlots;
    private int _freeSubscriptionCount;
    private int _nextSubscriptionSlot;
    private int _routeCount;
    private int _subscriptionCount;
    private long _publishedMessageCount;
    private long _droppedMessageCount;

    /// <summary>
    /// Creates a pub/sub bus with fixed-capacity message and subscription storage.
    /// </summary>
    public LockFreePubSub(
        int messageCapacity = DefaultMessageCapacity,
        int inlinePayloadSize = DefaultInlinePayloadSize,
        int arenaCapacity = DefaultArenaCapacity,
        int maxArenaCapacity = DefaultArenaCapacity,
        int topicCapacity = DefaultTopicCapacity,
        int subscribersPerTopic = DefaultSubscribersPerTopic,
        int subscriptionCapacity = DefaultSubscriptionCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(messageCapacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(inlinePayloadSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(arenaCapacity);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxArenaCapacity, arenaCapacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(topicCapacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(subscribersPerTopic);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(subscriptionCapacity);

        _inlinePayloadSize = inlinePayloadSize;
        _subscribersPerTopic = subscribersPerTopic;
        _messagePool = new LockFreeMessagePool(messageCapacity, inlinePayloadSize);
        _payloadArena = new PayloadArena(arenaCapacity, maxArenaCapacity);
        _routes = new TopicRoute[RoundUpToPowerOfTwo(topicCapacity)];
        _subscriptionSlots = new SubscriptionSlot?[subscriptionCapacity];
        _freeSubscriptionSlots = new int[subscriptionCapacity];
    }

    /// <summary>
    /// Message pool used by this bus.
    /// </summary>
    public IMessagePool MessagePool => _messagePool;

    /// <summary>
    /// Payload arena used for raw payloads larger than the inline slot size.
    /// </summary>
    public PayloadArena PayloadArena => _payloadArena;

    /// <inheritdoc />
    public int SubscriptionCount => Volatile.Read(ref _subscriptionCount);

    /// <summary>
    /// Number of messages successfully published.
    /// </summary>
    public long PublishedMessageCount => Interlocked.Read(ref _publishedMessageCount);

    /// <summary>
    /// Number of messages dropped because the pool or arena was exhausted.
    /// </summary>
    public long DroppedMessageCount => Interlocked.Read(ref _droppedMessageCount);

    /// <inheritdoc />
    public void Publish<T>(Topic topic, T payload)
        where T : unmanaged
    {
        var payloadSize = Unsafe.SizeOf<T>();
        if (payloadSize > _inlinePayloadSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(payload),
                payloadSize,
                $"Typed pub/sub payloads must be {_inlinePayloadSize} bytes or smaller.");
        }

        var payloadCopy = payload;
        var payloadBytes = MemoryMarshal.CreateReadOnlySpan(
            ref Unsafe.As<T, byte>(ref payloadCopy),
            payloadSize);

        PublishCore(topic, payloadBytes, MessageKind.Typed, SubscriberPayloadKind.Typed, typeof(T).TypeHandle.Value);
    }

    /// <inheritdoc />
    public void Publish(Topic topic, MessageKind kind, PubSubPayload payload)
    {
        var payloadCopy = payload;
        var payloadBytes = MemoryMarshal.CreateReadOnlySpan(
            ref Unsafe.As<PubSubPayload, byte>(ref payloadCopy),
            PubSubPayload.Size);

        PublishCore(topic, payloadBytes, kind, SubscriberPayloadKind.Packed, typeof(PubSubMessage).TypeHandle.Value);
    }

    /// <inheritdoc />
    public void Publish(TopicId topic, ReadOnlySpan<byte> payload) =>
        PublishCore(topic, payload, MessageKind.Raw, SubscriberPayloadKind.Raw, payloadTypeHandle: 0);

    /// <inheritdoc />
    /// <remarks>2026-12-12, FR-PUBSUB-001 ac-fr-pubsub-001-contract: preserve the existing public subscription guard and exception contract.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "MA0015", Justification = "2026-12-12, FR-PUBSUB-001 ac-fr-pubsub-001-contract: The existing public generic width guard intentionally reports T in ParamName; substituting a value parameter would change the observed exception contract. Narrow compatibility-only exception; no behavior change.")]
    public SubscriptionHandle Subscribe<T>(Topic topic, Action<T> handler)
        where T : unmanaged
    {
        ArgumentNullException.ThrowIfNull(handler);

        var payloadSize = Unsafe.SizeOf<T>();
        if (payloadSize > _inlinePayloadSize)
        {
            throw new ArgumentOutOfRangeException(
                nameof(T),
                payloadSize,
                $"Typed pub/sub payloads must be {_inlinePayloadSize} bytes or smaller.");
        }

        MessageHandler invoker = (payload, _, _) => handler(MemoryMarshal.Read<T>(payload));
        return AddSubscription(topic, SubscriberPayloadKind.Typed, typeof(T).TypeHandle.Value, payloadSize, handler, invoker);
    }

    /// <inheritdoc />
    public SubscriptionHandle Subscribe(Topic topic, Action<PubSubMessage> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        MessageHandler invoker = (payload, kind, messageTopic) => handler(new PubSubMessage(
            messageTopic,
            kind,
            MemoryMarshal.Read<PubSubPayload>(payload)));
        return AddSubscription(topic, SubscriberPayloadKind.Packed, typeof(PubSubMessage).TypeHandle.Value, PubSubPayload.Size, handler, invoker);
    }

    /// <inheritdoc />
    public SubscriptionHandle Subscribe(TopicId topic, Action<ReadOnlySpan<byte>> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        MessageHandler invoker = (payload, _, _) => handler(payload);
        return AddSubscription(topic, SubscriberPayloadKind.Raw, payloadTypeHandle: 0, payloadSize: -1, handler, invoker);
    }

    /// <inheritdoc />
    public void Unsubscribe(SubscriptionHandle handle)
    {
        if (!handle.IsValid)
        {
            return;
        }

        lock (_subscriptionLock)
        {
            RemoveSubscriptionLocked(handle);
        }
    }

    /// <inheritdoc />
    public void Unsubscribe(TopicId topic, Action<ReadOnlySpan<byte>> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        lock (_subscriptionLock)
        {
            var route = TryFindRoute(topic);
            if (route is null)
            {
                return;
            }

            var entries = route.Subscribers;
            var highWater = Volatile.Read(ref route.HighWaterMark);
            foreach (var entry in entries)
            {
                if (entry.Active == 1 && entry.PayloadKind == SubscriberPayloadKind.Raw && Equals(entry.OriginalHandler, handler))
                {
                    RemoveSubscriptionLocked(new SubscriptionHandle(entry.SlotIndex, entry.Generation, topic));
                    return;
                }

                if (--highWater == 0)
                {
                    return;
                }
            }
        }
    }

    /// <inheritdoc />
    public void Flush()
    {
        // Delivery is synchronous for Iteration 1. This method remains in the
        // public contract for callers that coordinate with future queued modes.
    }

    /// <inheritdoc />
    public void FrameReset()
    {
        _messagePool.Reset();
        _payloadArena.Reset();
    }

    private void PublishCore(
        Topic topic,
        ReadOnlySpan<byte> payload,
        MessageKind kind,
        SubscriberPayloadKind payloadKind,
        nint payloadTypeHandle)
    {
        var route = TryFindRoute(topic);
        if (route is null || Volatile.Read(ref route.ActiveCount) == 0)
        {
            return;
        }

        if (!_messagePool.TryRentForPublish(topic, kind, payload.Length, out var handle))
        {
            Interlocked.Increment(ref _droppedMessageCount);
            return;
        }

        try
        {
            if (!CopyPayload(handle, payload))
            {
                Interlocked.Increment(ref _droppedMessageCount);
                return;
            }

            var deliveredPayload = _messagePool.GetPayloadSpan(handle, _payloadArena);
            var entries = route.Subscribers;
            var highWater = Volatile.Read(ref route.HighWaterMark);
            for (var i = 0; i < highWater; i++)
            {
                var entry = entries[i];
                // SubscriberEntry is a struct, so copying it out of the array
                // is not atomic. A concurrent Subscribe writing this slot can
                // tear the copy (Active reads 1 from the new entry while Handler
                // is still the default null). Capture and null-check the handler
                // so a racing subscribe never dereferences a null delegate; the
                // in-flight message is simply not delivered to the slot mid-swap.
                var handler = entry.Handler;
                if (handler is not null && Volatile.Read(ref entry.Active) == 1 && entry.CanAccept(payloadKind, payloadTypeHandle, payload.Length))
                {
                    handler(deliveredPayload, kind, topic);
                }
            }

            Interlocked.Increment(ref _publishedMessageCount);
        }
        finally
        {
            _messagePool.ReturnPublished(handle);
        }
    }

    private bool CopyPayload(MessageHandle handle, ReadOnlySpan<byte> payload)
    {
        if (payload.Length <= _inlinePayloadSize)
        {
            payload.CopyTo(_messagePool.GetInlinePayloadSpan(handle, payload.Length));
            return true;
        }

        if (!_payloadArena.TryAllocate(payload.Length, out var offset))
        {
            return false;
        }

        _messagePool.SetArenaPayload(handle, offset, payload.Length);
        payload.CopyTo(_payloadArena.GetSpan(offset, payload.Length));
        return true;
    }

    private SubscriptionHandle AddSubscription(
        Topic topic,
        SubscriberPayloadKind payloadKind,
        nint payloadTypeHandle,
        int payloadSize,
        Delegate originalHandler,
        MessageHandler invoker)
    {
        lock (_subscriptionLock)
        {
            var slotIndex = RentSubscriptionSlotLocked();
            var slot = _subscriptionSlots[slotIndex] ??= new SubscriptionSlot();
            var generation = unchecked(slot.Generation + 1);
            if (generation <= 0)
            {
                generation = 1;
            }

            slot.Generation = generation;
            slot.Topic = topic;
            var route = GetOrAddRouteLocked(topic);
            var routeSlotIndex = route.RentSlot();
            slot.RouteSubscriberIndex = routeSlotIndex;
            slot.Active = true;

            var entry = new SubscriberEntry(slotIndex, generation, topic, payloadKind, payloadTypeHandle, payloadSize, originalHandler, invoker);
            route.Subscribers[routeSlotIndex] = entry;
            route.ActivateSlot(routeSlotIndex);

            Interlocked.Increment(ref _subscriptionCount);

            return new SubscriptionHandle(slotIndex, generation, topic);
        }
    }

    private bool RemoveSubscriptionLocked(SubscriptionHandle handle)
    {
        if (!TryGetActiveSlot(handle, out var slot))
        {
            return false;
        }

        slot.Active = false;

        var route = TryFindRoute(handle.Topic);
        if (route is not null)
        {
            var routeSlotIndex = slot.RouteSubscriberIndex;
            if ((uint)routeSlotIndex < (uint)route.Subscribers.Length)
            {
                ref var entry = ref route.Subscribers[routeSlotIndex];
                if (entry.SlotIndex == handle.SlotIndex && entry.Generation == handle.Generation)
                {
                    Volatile.Write(ref entry.Active, 0);
                    entry = default;
                    route.ReturnSlot(routeSlotIndex);
                }
            }
        }

        ReturnSubscriptionSlotLocked(handle.SlotIndex);
        Interlocked.Decrement(ref _subscriptionCount);
        return true;
    }

    private int RentSubscriptionSlotLocked()
    {
        if (_freeSubscriptionCount > 0)
        {
            return _freeSubscriptionSlots[--_freeSubscriptionCount];
        }

        if (_nextSubscriptionSlot == _subscriptionSlots.Length)
        {
            GrowSubscriptionStorageLocked();
        }

        return _nextSubscriptionSlot++;
    }

    private void ReturnSubscriptionSlotLocked(int slotIndex)
    {
        if (_freeSubscriptionCount == _freeSubscriptionSlots.Length)
        {
            Array.Resize(ref _freeSubscriptionSlots, _freeSubscriptionSlots.Length * 2);
        }

        _freeSubscriptionSlots[_freeSubscriptionCount++] = slotIndex;
    }

    private void GrowSubscriptionStorageLocked()
    {
        var newLength = _subscriptionSlots.Length * 2;
        Array.Resize(ref _subscriptionSlots, newLength);
        Array.Resize(ref _freeSubscriptionSlots, newLength);
    }

    private bool TryGetActiveSlot(SubscriptionHandle handle, out SubscriptionSlot slot)
    {
        slot = null!;
        if ((uint)handle.SlotIndex >= (uint)_subscriptionSlots.Length)
        {
            return false;
        }

        var candidate = _subscriptionSlots[handle.SlotIndex];
        if (candidate is null || !candidate.Active || candidate.Generation != handle.Generation || candidate.Topic != handle.Topic)
        {
            return false;
        }

        slot = candidate;
        return true;
    }

    private TopicRoute? TryFindRoute(Topic topic)
    {
        var routes = Volatile.Read(ref _routes);
        var mask = routes.Length - 1;
        var start = topic.GetHashCode() & mask;

        for (var probe = 0; probe < routes.Length; probe++)
        {
            var route = routes[(start + probe) & mask];
            if (route is null || !Volatile.Read(ref route.HasTopic))
            {
                return null;
            }

            if (route.Topic == topic)
            {
                return route;
            }
        }

        return null;
    }

    private TopicRoute GetOrAddRouteLocked(Topic topic)
    {
        while (true)
        {
            var route = TryFindRoute(topic);
            if (route is not null)
            {
                return route;
            }

            if (_routeCount * 4 >= _routes.Length * 3)
            {
                GrowRouteTableLocked();
                continue;
            }

            return AddRouteLocked(topic);
        }
    }

    private TopicRoute AddRouteLocked(Topic topic)
    {
        var routes = _routes;
        var mask = routes.Length - 1;
        var start = topic.GetHashCode() & mask;

        for (var probe = 0; probe < routes.Length; probe++)
        {
            var index = (start + probe) & mask;
            if (routes[index] is null || !routes[index]!.HasTopic)
            {
                var route = new TopicRoute(topic, _subscribersPerTopic);
                routes[index] = route;
                Volatile.Write(ref route.HasTopic, true);
                _routeCount++;
                return route;
            }
        }

        GrowRouteTableLocked();
        return AddRouteLocked(topic);
    }

    private void GrowRouteTableLocked()
    {
        var original = _routes;
        var grown = new TopicRoute?[original.Length * 2];

        for (var i = 0; i < original.Length; i++)
        {
            var route = original[i];
            if (route is null || !route.HasTopic)
            {
                continue;
            }

            AddRouteToTable(grown, route);
        }

        Volatile.Write(ref _routes, grown);
    }

    private static void AddRouteToTable(TopicRoute?[] table, TopicRoute route)
    {
        var mask = table.Length - 1;
        var start = route.Topic.GetHashCode() & mask;

        for (var probe = 0; probe < table.Length; probe++)
        {
            var index = (start + probe) & mask;
            if (table[index] is null || !table[index]!.HasTopic)
            {
                table[index] = route;
                return;
            }
        }

        throw new InvalidOperationException("The pub/sub route table is full.");
    }

    private static int RoundUpToPowerOfTwo(int value)
    {
        var result = 1;
        while (result < value)
        {
            result <<= 1;
        }

        return result;
    }

    private sealed class SubscriptionSlot
    {
        public int Generation;
        public Topic Topic;
        public int RouteSubscriberIndex;
        public bool Active;
    }

    private delegate void MessageHandler(ReadOnlySpan<byte> payload, MessageKind kind, Topic topic);

    private enum SubscriberPayloadKind : byte
    {
        Raw,
        Typed,
        Packed,
    }

    private sealed class TopicRoute
    {
        private int[] _freeSlots;
        private int _freeSlotCount;
        private int _nextSlot;

        public TopicRoute(Topic topic, int subscriberCapacity)
        {
            Topic = topic;
            Subscribers = new SubscriberEntry[subscriberCapacity];
            _freeSlots = new int[subscriberCapacity];
        }

        public bool HasTopic;
        public Topic Topic { get; }
        public SubscriberEntry[] Subscribers;
        public int ActiveCount;
        public int HighWaterMark;

        public int RentSlot()
        {
            if (_freeSlotCount > 0)
            {
                return _freeSlots[--_freeSlotCount];
            }

            if (_nextSlot == Subscribers.Length)
            {
                Grow();
            }

            return _nextSlot++;
        }

        public void ActivateSlot(int slotIndex)
        {
            if (slotIndex >= HighWaterMark)
            {
                Volatile.Write(ref HighWaterMark, slotIndex + 1);
            }

            Volatile.Write(ref Subscribers[slotIndex].Active, 1);
            Interlocked.Increment(ref ActiveCount);
        }

        public void ReturnSlot(int slotIndex)
        {
            if (_freeSlotCount == _freeSlots.Length)
            {
                Array.Resize(ref _freeSlots, _freeSlots.Length * 2);
            }

            _freeSlots[_freeSlotCount++] = slotIndex;
            Interlocked.Decrement(ref ActiveCount);
        }

        private void Grow()
        {
            var oldLength = Subscribers.Length;
            Array.Resize(ref _freeSlots, _freeSlots.Length * 2);
            Array.Resize(ref Subscribers, oldLength * 2);
        }
    }

    private struct SubscriberEntry
    {
        public SubscriberEntry(
            int slotIndex,
            int generation,
            Topic topic,
            SubscriberPayloadKind payloadKind,
            nint payloadTypeHandle,
            int payloadSize,
            Delegate originalHandler,
            MessageHandler handler)
        {
            SlotIndex = slotIndex;
            Generation = generation;
            Topic = topic;
            PayloadKind = payloadKind;
            PayloadTypeHandle = payloadTypeHandle;
            PayloadSize = payloadSize;
            OriginalHandler = originalHandler;
            Handler = handler;
            Active = 0;
        }

        public int SlotIndex { get; }
        public int Generation { get; }
        public Topic Topic { get; }
        public SubscriberPayloadKind PayloadKind { get; }
        public nint PayloadTypeHandle { get; }
        public int PayloadSize { get; }
        public Delegate OriginalHandler { get; }
        public MessageHandler Handler { get; }
        public int Active;

        public bool CanAccept(SubscriberPayloadKind payloadKind, nint payloadTypeHandle, int payloadSize) =>
            PayloadKind switch
            {
                SubscriberPayloadKind.Raw => true,
                SubscriberPayloadKind.Packed => payloadKind == SubscriberPayloadKind.Packed && payloadSize == PubSubPayload.Size,
                _ => payloadKind == SubscriberPayloadKind.Typed && PayloadTypeHandle == payloadTypeHandle && PayloadSize == payloadSize,
            };
    }
}
