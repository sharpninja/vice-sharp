using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// Runs the existing C64 host drive-mode assertion against installed ROMs.
/// </summary>
/// <remarks>
/// 2026-12-12: FR-IECVDRIVE-001/ac-c64-clocked-simulated-unit-mode.
/// Reclassify the same four real-ROM cases into the separate host integration
/// project, preserving their ordered inputs and shared original assertion body.
/// The existing FR mapping includes TEST-IECVDRIVE-001 through TEST-IECVDRIVE-005;
/// this wrapper retains the drive-mode subclaim and adds no criterion or coverage.
/// </remarks>
[Trait("Category", "Integration")]
[Trait("Host", "Linux")]
public sealed class C64HostDriveModeIntegrationTests
{
    /// <summary>
    /// Checks the original fetch/data view and virtual-unit flags for each mode.
    /// </summary>
    /// <param name="modelSelector">The unchanged C64 model selector.</param>
    /// <param name="trueDrive">The unchanged simulated or physical-drive selection.</param>
    /// <remarks>2026-12-12: FR-IECVDRIVE-001/ac-c64-clocked-simulated-unit-mode. Delegate to the retained helper without duplicating or weakening its assertions.</remarks>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64c", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", true)]
    public void Host_drive_mode_selects_the_native_trap_view(string modelSelector, bool trueDrive)
    {
        new C64InstalledRomTrapTests().Host_drive_mode_selects_the_native_trap_view(modelSelector, trueDrive);
    }
}
