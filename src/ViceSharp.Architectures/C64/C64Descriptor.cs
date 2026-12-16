using ViceSharp.Abstractions;

namespace ViceSharp.Architectures.C64;

/// <summary>
/// C64 x64sc architecture descriptor.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-001 ac-08. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class C64Descriptor : IProfiledArchitectureDescriptor
{
    public C64Descriptor()
        : this(C64MachineProfiles.Default)
    {
    }

    public C64Descriptor(string modelSelector)
        : this(C64MachineProfiles.Resolve(modelSelector))
    {
    }

    public C64Descriptor(C64MachineProfile profile)
    {
        Profile = profile ?? throw new ArgumentNullException(nameof(profile));
    }

    public C64MachineProfile Profile { get; }

    /// <inheritdoc />
    public IMachineProfile MachineProfile => Profile;

    /// <inheritdoc />
    public string MachineName => Profile.DisplayName;

    /// <inheritdoc />
    public long MasterClockHz => Profile.NominalClockHz;

    /// <inheritdoc />
    public VideoStandard VideoStandard => Profile.VideoStandard;

    /// <inheritdoc />
    public IReadOnlyList<DeviceDescriptor> Devices => Profile.SystemCore.Cia2Connected
        ? _devicesWithCia2
        : _devicesWithoutCia2;

    private static readonly DeviceDescriptor[] _devicesWithCia2 =
    {
        new("6510 CPU", new DeviceId(0x0001), DeviceRole.Cpu, 0x0000, 0),
        new("VIC-II", new DeviceId(0x0003), DeviceRole.VideoChip, 0xD000, 0x0400),
        new("SID", new DeviceId(0x0004), DeviceRole.AudioChip, 0xD400, 0x0400),
        new("CIA1", new DeviceId(0x0005), DeviceRole.Cia1, 0xDC00, 0x0100),
        new("CIA2", new DeviceId(0x0006), DeviceRole.Cia2, 0xDD00, 0x0100),
        new("PLA", new DeviceId(0x0007), DeviceRole.Pla, 0x0001, 1),
        new("Cartridge port", new DeviceId(0x0008), DeviceRole.CartridgePort, 0x8000, 0x8000),
        new("System RAM", new DeviceId(0x0101), DeviceRole.SystemRam, 0x0000, 0x10000),
    };

    private static readonly DeviceDescriptor[] _devicesWithoutCia2 =
    {
        new("6510 CPU", new DeviceId(0x0001), DeviceRole.Cpu, 0x0000, 0),
        new("VIC-II", new DeviceId(0x0003), DeviceRole.VideoChip, 0xD000, 0x0400),
        new("SID", new DeviceId(0x0004), DeviceRole.AudioChip, 0xD400, 0x0400),
        new("CIA1", new DeviceId(0x0005), DeviceRole.Cia1, 0xDC00, 0x0100),
        new("PLA", new DeviceId(0x0007), DeviceRole.Pla, 0x0001, 1),
        new("Cartridge port", new DeviceId(0x0008), DeviceRole.CartridgePort, 0x8000, 0x8000),
        new("System RAM", new DeviceId(0x0101), DeviceRole.SystemRam, 0x0000, 0x10000),
    };

    /// <inheritdoc />
    public IRomSet? RequiredRoms => new C64RomSet(
        Profile.RomSet,
        Profile.BasicRomName,
        Profile.KernalRomName,
        Profile.CharacterRomName);
}
