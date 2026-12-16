using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>
/// Pre-allocated pool of message slots for zero-allocation pub/sub delivery.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IPubSub.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface IMessagePool
{
    /// <summary>
    /// Rents a message slot from the pool.
    /// </summary>
    MessageHandle Rent();

    /// <summary>
    /// Returns a message slot to the pool.
    /// </summary>
    void Return(MessageHandle handle);

    /// <summary>
    /// Total number of slots in the pool.
    /// </summary>
    int Capacity { get; }

    /// <summary>
    /// Number of slots currently rented.
    /// </summary>
    int ActiveCount { get; }

    /// <summary>
    /// Returns all slots to the pool.
    /// </summary>
    void Reset();
}
