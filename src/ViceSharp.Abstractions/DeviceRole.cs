namespace ViceSharp.Abstractions;

/// <summary>
/// Standard device roles for well-known machine components.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IDeviceRegistry.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public enum DeviceRole
{
    /// <summary>Board-level system core policy</summary>
    SystemCore,

    /// <summary>Main system CPU</summary>
    Cpu,
    
    /// <summary>Video display controller</summary>
    VideoChip,
    
    /// <summary>Audio sound generator</summary>
    AudioChip,
    
    /// <summary>Complex Interface Adapter 1</summary>
    Cia1,
    
    /// <summary>Complex Interface Adapter 2</summary>
    Cia2,

    /// <summary>Host VIA 6522 instance 1 (for example VIC-20 at $9110).</summary>
    Via1,

    /// <summary>Host VIA 6522 instance 2 (for example VIC-20 at $9120).</summary>
    Via2,
    
    /// <summary>Programmable Logic Array</summary>
    Pla,
    
    /// <summary>System RAM</summary>
    SystemRam,
    
    /// <summary>KERNAL ROM</summary>
    KernalRom,
    
    /// <summary>BASIC ROM</summary>
    BasicRom,
    
    /// <summary>Character Generator ROM</summary>
    ChargenRom,

    /// <summary>Expansion cartridge port</summary>
    CartridgePort,

    /// <summary>6502 CPU of an attached drive (1541 family).</summary>
    DriveCpu,

    /// <summary>VIA 6522 on a 1541-family drive.</summary>
    DriveVia,

    /// <summary>RAM on a 1541-family drive.</summary>
    DriveRam,

    /// <summary>DOS ROM on a 1541-family drive.</summary>
    DriveRom,

    /// <summary>Mounted disk image (D64 / G64 / D81 etc.) on a 1541-family drive.</summary>
    DriveDisk,
}
