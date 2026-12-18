namespace ViceSharp.Abstractions;

/// <summary>
/// External peripheral device connected to the system.
/// </summary>
public interface IPeripheral : IDevice
{
    /// <summary>
    /// 2026-11-26, TR-REU1764-C64-001 ac-metadata. Describe a peripheral type
    /// independently of its attachment and runtime state.
    /// </summary>
    PeripheralMetadata Metadata => PeripheralMetadata.Unspecified;

    /// <summary>
    /// Attach peripheral to the host system.
    /// </summary>
    void Attach();

    /// <summary>
    /// Detach peripheral from the host system.
    /// </summary>
    void Detach();

    /// <summary>
    /// True if device is currently attached.
    /// </summary>
    bool IsAttached { get; }
}
