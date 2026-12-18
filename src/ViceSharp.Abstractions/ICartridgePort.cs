namespace ViceSharp.Abstractions;

/// <summary>
/// Cartridge expansion port exposed by cartridge-capable machines.
/// </summary>
public interface ICartridgePort : IDevice
{
    /// <summary>Default mapping mode selected by the machine profile.</summary>
    CartridgeMappingMode DefaultMappingMode { get; }

    /// <summary>Currently attached cartridge mapping mode, or null when empty.</summary>
    CartridgeMappingMode? AttachedMappingMode { get; }

    /// <summary>True when a cartridge image is currently attached.</summary>
    bool IsCartridgeAttached { get; }

    /// <summary>Attach a raw cartridge payload using the requested mapping mode.</summary>
    void AttachCartridge(ReadOnlyMemory<byte> image, CartridgeMappingMode mappingMode);

    /// <summary>Eject the currently attached cartridge, if any.</summary>
    void EjectCartridge();

    /// <summary>
    /// Bind a cart-port InterSystemBus endpoint as the live GAME/EXROM pin
    /// source. When set + a cartridge is attached, the active mapping mode
    /// is derived from the pin state instead of the static
    /// <see cref="AttachedMappingMode"/>. Pass null to revert to static.
    /// </summary>
    void SetCartPortPinSource(IBusEndpoint? endpoint);
}
