namespace ViceSharp.TestHarness.C1541;

using FluentAssertions;
using NSubstitute;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.Multisystem;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using Xunit;

/// <summary>
/// FR/TR: ARCH-DRIVE-IMAGE-001 (Phase G1).
/// Use case: A user supplies a D64 image path in the multi-system YAML
/// peripheral spec; the 1541 machine builds with the image mounted and
/// reachable via the device registry under DeviceRole.DriveDisk. VIA2
/// wiring (Phase G2+) will resolve sector data from this device.
/// </summary>
/// <remarks>2026-12-13: Retains the remaining unit cases after environmental case separation; original assertion and requirement context remain unchanged.</remarks>
public sealed class D64AttachTests
{
    /// <summary>
    /// FR/TR: ARCH-DRIVE-IMAGE-001
    /// Use case: Descriptor without a diskImagePath leaves the machine
    /// without a DriveDisk device (drive is empty).
    /// Acceptance: GetByRole(DriveDisk) returns null.
    /// </summary>
    [Fact]
    public void DescriptorWithoutImagePath_HasNoDriveDiskDevice()
    {
        // 2026-12-13: the no-image control uses an in-memory ROM seam; its disk-absence assertion and descriptor are unchanged.
        var provider = Substitute.For<IRomProvider>();
        provider.IsAvailable(C1541ViceRomNames.Dos1541, C1541ViceRomNames.ArchitectureKey).Returns(true);
        provider.LoadRom(C1541ViceRomNames.Dos1541, C1541ViceRomNames.ArchitectureKey)
            .Returns(new ReadOnlyMemory<byte>(new byte[C1541ViceRomNames.Dos1541RomSize]));
        var descriptor = new C1541Descriptor();

        var machine = new ArchitectureBuilder(provider).Build(descriptor);

        machine.Devices.GetByRole(DeviceRole.DriveDisk).Should().BeNull();
    }
}
