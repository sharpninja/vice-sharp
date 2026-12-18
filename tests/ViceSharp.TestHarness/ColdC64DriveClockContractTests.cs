using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>2026-12-15, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync. Prove the stock witness is discriminating.</summary>
public sealed class ColdC64DriveClockContractTests
{
    /// <summary>
    /// FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync.
    /// Use case: A scripted drive reports cold IEC and VSYNC clock state.
    /// Acceptance: It rejects eager progress, incorrect IEC offsets, rebased stops, and dropped fractions.
    /// </summary>
    [Fact]
    public void Cold_drive_clock_assertions_reject_eager_and_rebased_schedules()
    {
        var script = new Dictionary<long, ColdC64DriveClockContract.Point>
        {
            [6] = new(6, 0, 6, 0, 0, 66517),
            [115] = new(115, 0, 6, 0, 0, 66517),
            [116] = new(116, 112, 116, 111, 42374, 66517),
            [172] = new(172, 112, 116, 111, 42374, 66517),
            [173] = new(173, 169, 172, 168, 31774, 66517),
            [178] = new(178, 169, 172, 168, 31774, 66517),
            [179] = new(179, 178, 179, 175, 38641, 66517),
            [19655] = new(19655, 178, 179, 175, 38641, 66517),
            [19657] = new(19657, 19944, 19656, 19944, 9066, 66517),
            [39313] = new(39313, 39896, 39312, 39894, 24018, 66517),
        };
        ColdC64DriveClockContract.AssertTrace(host => script[host]);

        foreach (var invalid in new[]
        {
            script[6] with { LastHost = 0 },
            script[115] with { Drive = 116 },
            script[116] with { LastHost = 115 },
            script[116] with { Drive = 111 },
            script[173] with { LastHost = 173 },
            script[179] with { Fraction = 0 },
            script[19655] with { Drive = 19944 },
            script[19657] with { Drive = 178 },
            script[39313] with { Stop = 39896 },
            script[39313] with { Scale = 65536 },
        })
        {
            Assert.Throws<EqualException>(() => ColdC64DriveClockContract.AssertTrace(
                host => host == invalid.Host ? invalid : script[host]));
        }
    }
}
