using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;
using ViceSharp.TestHarness;
using Xunit;

namespace ViceSharp.Host.IntegrationTests;

/// <summary>2026-12-15, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync. Verify the public true-drive session against stock PAL clock observations.</summary>
public sealed class ColdC64DriveClockIntegrationTests
{
    /// <summary>
    /// FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync.
    /// Use case: Start the normal true-drive session with the C64 and 1541 firmware.
    /// Acceptance: Both PAL models reproduce the stock IEC and VSYNC clock observations.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public void Cold_drive_matches_stock_iec_and_vsync_clock_boundaries(string profile)
    {
        var runtime = new DefaultEmulatorRuntimeFactory(audioBackend: null);
        var session = runtime.Create(new CreateEmulatorSessionRequest(profile, TrueDrive: true));
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        Assert.Equal(2, rig.Coordinator.Systems.Count);
        var drive = rig.Coordinator.Systems[1];

        ColdC64DriveClockContract.AssertTrace(host =>
        {
            rig.Coordinator.Step(host - rig.Host.Clock.TotalCycles);
            var schedule = rig.Coordinator.ReadPeripheralClock(drive);
            Assert.True(schedule.HasValue, $"The drive schedule is missing at host clock {host}.");
            var value = schedule.Value;
            return new ColdC64DriveClockContract.Point(rig.Host.Clock.TotalCycles, drive.Clock.TotalCycles,
                value.LastHost, value.Stop, value.Fraction, value.Scale);
        });
    }
}
