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
/// Frame-scoped bump allocator for variable-sized pub/sub payloads.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-PUBSUB-001 ac-fr-pubsub-001-contract. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class PayloadArena
{
    private readonly System.Threading.Lock _growLock = new();
    private readonly int _maxCapacity;
    private byte[] _buffer;
    private int _offset;
    private long _growCount;
    private long _allocationFailureCount;

    /// <summary>
    /// Creates a frame-scoped payload arena.
    /// </summary>
    public PayloadArena(int initialCapacity = 64 * 1024, int maxCapacity = 64 * 1024)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(initialCapacity);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxCapacity, initialCapacity);

        _buffer = new byte[initialCapacity];
        _maxCapacity = maxCapacity;
    }

    /// <summary>
    /// Current arena capacity in bytes.
    /// </summary>
    public int Capacity => _buffer.Length;

    /// <summary>
    /// Maximum arena capacity in bytes.
    /// </summary>
    public int MaxCapacity => _maxCapacity;

    /// <summary>
    /// Bytes currently reserved in this frame.
    /// </summary>
    public int Used => Volatile.Read(ref _offset);

    /// <summary>
    /// Number of arena growth operations.
    /// </summary>
    public long GrowCount => Interlocked.Read(ref _growCount);

    /// <summary>
    /// Number of allocation requests that could not fit within <see cref="MaxCapacity"/>.
    /// </summary>
    public long AllocationFailureCount => Interlocked.Read(ref _allocationFailureCount);

    /// <summary>
    /// Attempts to reserve a contiguous payload range.
    /// </summary>
    public bool TryAllocate(int length, out int offset)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        if (length == 0)
        {
            offset = 0;
            return true;
        }

        while (true)
        {
            var current = Volatile.Read(ref _offset);
            var next = current + length;
            if (next < current)
            {
                Interlocked.Increment(ref _allocationFailureCount);
                offset = -1;
                return false;
            }

            var buffer = _buffer;
            if (next <= buffer.Length)
            {
                if (Interlocked.CompareExchange(ref _offset, next, current) == current)
                {
                    offset = current;
                    return true;
                }

                continue;
            }

            if (!GrowToFit(next))
            {
                Interlocked.Increment(ref _allocationFailureCount);
                offset = -1;
                return false;
            }
        }
    }

    /// <summary>
    /// Gets a mutable span over an allocated arena range.
    /// </summary>
    public Span<byte> GetSpan(int offset, int length)
    {
        if (offset < 0 || length < 0 || offset > _buffer.Length - length)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "The requested arena range is outside the backing buffer.");
        }

        return _buffer.AsSpan(offset, length);
    }

    /// <summary>
    /// Resets the arena for a new frame.
    /// </summary>
    public void Reset() => Volatile.Write(ref _offset, 0);

    private bool GrowToFit(int requiredCapacity)
    {
        lock (_growLock)
        {
            if (requiredCapacity <= _buffer.Length)
            {
                return true;
            }

            if (requiredCapacity > _maxCapacity)
            {
                return false;
            }

            var nextCapacity = _buffer.Length;
            while (nextCapacity < requiredCapacity)
            {
                var doubled = nextCapacity * 2;
                nextCapacity = doubled <= 0 || doubled > _maxCapacity ? _maxCapacity : doubled;
                if (nextCapacity == _maxCapacity)
                {
                    break;
                }
            }

            var next = new byte[nextCapacity];
            _buffer.AsSpan(0, Volatile.Read(ref _offset)).CopyTo(next);
            _buffer = next;
            Interlocked.Increment(ref _growCount);
            return true;
        }
    }
}
