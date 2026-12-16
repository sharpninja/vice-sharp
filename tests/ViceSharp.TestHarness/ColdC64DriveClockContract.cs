using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-15, FR-DRVTRUE-001 ac-02/ac-c64-cold-1541-iec-vsync.
/// Capture stock PAL drive 8 state around cold IEC and VSYNC boundaries.
/// </summary>
internal static class ColdC64DriveClockContract
{
    /// <summary>The actual drive cycle and requested stop are independently observable.</summary>
    internal sealed record Point(long Host, long Drive, long LastHost, long Stop, ushort Fraction, uint Scale);

    // Pinned cc67418c GDB entries in the C64 and C64C runs. Observations use
    // the managed host boundary immediately after each IEC or VSYNC call.
    private static readonly Point[] Stock =
    [
        new(6, 0, 6, 0, 0, 66517),
        new(115, 0, 6, 0, 0, 66517),
        new(116, 112, 116, 111, 42374, 66517),
        new(172, 112, 116, 111, 42374, 66517),
        new(173, 169, 172, 168, 31774, 66517),
        new(178, 169, 172, 168, 31774, 66517),
        new(179, 178, 179, 175, 38641, 66517),
        new(19655, 178, 179, 175, 38641, 66517),
        new(19657, 19944, 19656, 19944, 9066, 66517),
        new(39313, 39896, 39312, 39894, 24018, 66517),
    ];

    /// <summary>Invoke the provider at the exact stock checkpoints and compare every observed field.</summary>
    internal static void AssertTrace(Func<long, Point> observe)
    {
        foreach (var point in Stock)
            Assert.Equal(point, observe(point.Host));
    }
}
