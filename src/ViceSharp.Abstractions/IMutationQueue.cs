namespace ViceSharp.Abstractions;

/// <summary>
/// Auditable queue for all state changes in the system.
/// </summary>
public interface IMutationQueue
{
    /// <summary>
    /// Record a state mutation.
    /// </summary>
    void Enqueue(DeviceId source, ushort address, byte oldValue, byte newValue, ulong cycle);

    /// <summary>
    /// Commit current buffer and swap to next buffer.
    /// </summary>
    void Commit();

    /// <summary>
    /// Reset the queue to empty state.
    /// </summary>
    void Clear();
}
