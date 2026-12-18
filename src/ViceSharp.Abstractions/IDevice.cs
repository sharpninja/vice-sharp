namespace ViceSharp.Abstractions;

/// <summary>
/// Base interface for all hardware devices in the emulator.
/// Every component in the system implements this interface.
/// </summary>
public interface IDevice
{
    /// <summary>
    /// Unique identifier for this device instance.
    /// </summary>
    DeviceId Id { get; }

    /// <summary>
    /// Human readable name of the device.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Reset the device to its initial power-on state.
    /// </summary>
    void Reset();
}
