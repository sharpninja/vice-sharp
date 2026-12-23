using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

/// <summary>
/// 2026-12-19, TR-SYSTEM-CORE-001/ac-vic20-startup-reset-order and
/// TEST-VICE-001/ac-vic20-startup-reset-order. Compare the ordered bus reads and
/// X at the first opcode in each reset epoch, using pinned xvic's mapped window.
/// </summary>
public sealed partial class Vic20StartupResetContractTests
{
    /// <summary>2026-12-19, ac-vic20-startup-reset-order. A closing clock and the physical CPU reads it closes.</summary>
    private sealed record StartupCycle(long Clock, byte? OpcodeFetchX, C64CpuBusTransfer[] Transfers);

    /// <summary>
    /// 2026-12-19, ac-vic20-startup-reset-order. Bind the pinned report's exact
    /// reset sequence and reject a wrong count, clock, register or transfer.
    /// </summary>
    [Theory]
    [InlineData("vic20")]
    [InlineData("vic20ntsc")]
    public void Mock_accepts_pinned_startup_and_rejects_each_wrong_observation(string model)
    {
        Assert.True(model is "vic20" or "vic20ntsc");
        var mock = new StartupCycle[]
        {
            new(7, 0x00, [new(false, 0xFFFC, 0x22), new(false, 0xFFFD, 0xFD), new(false, 0xFD22, 0xA2)]),
            new(8, null, [new(false, 0xFD23, 0xFF)]),
            new(7, 0xFF, [new(false, 0xFFFC, 0x22), new(false, 0xFFFD, 0xFD), new(false, 0xFD22, 0xA2)]),
            new(8, null, [new(false, 0xFD23, 0xFF)]),
            new(9, null, [new(false, 0xFD24, 0x78)]),
        };
        AssertStartup(mock);
        Reject([mock[0], mock[1], mock[4]]);
        Reject([mock[0], mock[1], mock[2] with { Clock = 9 }, mock[3], mock[4]]);
        Reject([mock[0], mock[1], mock[2] with { OpcodeFetchX = 0 }, mock[3], mock[4]]);
        var reset = mock[2].Transfers;
        Reject([mock[0], mock[1], mock[2] with { Transfers = [reset[1], reset[0], reset[2]] }, mock[3], mock[4]]);
        Reject([mock[0], mock[1], mock[2] with { Transfers = [reset[0], reset[2]] }, mock[3], mock[4]]);
        Reject([mock[0], mock[1], mock[2] with { Transfers = [.. reset, reset[2]] }, mock[3], mock[4]]);
        Reject([mock[0], mock[1], mock[2] with { Transfers = [reset[0], reset[1], reset[2] with { IsWrite = true }] }, mock[3], mock[4]]);
        Reject([mock[0], mock[1], mock[2] with { Transfers = [reset[0], reset[1], reset[2] with { Data = 0xEA }] }, mock[3], mock[4]]);
        return;

        void Reject(StartupCycle[] wrong) => Assert.ThrowsAny<XunitException>(() => AssertStartup(wrong));
    }

    /// <summary>2026-12-19, ac-vic20-startup-reset-order. Preserve repeat clock labels by comparing sequence position.</summary>
    private static void AssertStartup(IReadOnlyList<StartupCycle> cycles)
    {
        Assert.Collection(cycles,
            first => AssertVectorAndFetch(first, 0),
            operand => AssertCycle(operand, 8, null, new C64CpuBusTransfer(false, 0xFD23, 0xFF)),
            second => AssertVectorAndFetch(second, 0xFF),
            operand => AssertCycle(operand, 8, null, new C64CpuBusTransfer(false, 0xFD23, 0xFF)),
            next => AssertCycle(next, 9, null, new C64CpuBusTransfer(false, 0xFD24, 0x78)));
    }

    /// <summary>2026-12-19, ac-vic20-startup-reset-order. Both vectors and the first mapped fetch precede gate seven.</summary>
    private static void AssertVectorAndFetch(StartupCycle cycle, byte x) =>
        AssertCycle(cycle, 7, x, new(false, 0xFFFC, 0x22), new(false, 0xFFFD, 0xFD), new(false, 0xFD22, 0xA2));

    /// <summary>2026-12-19, ac-vic20-startup-reset-order. Match the gate, sampled X and complete ordered transfer group.</summary>
    private static void AssertCycle(StartupCycle cycle, long clock, byte? x, params C64CpuBusTransfer[] transfers)
    {
        Assert.Equal(clock, cycle.Clock);
        Assert.Equal(x, cycle.OpcodeFetchX);
        Assert.Equal(transfers, cycle.Transfers);
    }
}
