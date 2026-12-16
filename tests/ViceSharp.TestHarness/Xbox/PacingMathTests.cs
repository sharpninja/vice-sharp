
namespace ViceSharp.TestHarness.Xbox;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;


/// <summary>
/// PLAN-XBOXUWP slice S2. Golden-value tests locking the pure pacing math shared by both gates
/// (PacingMath), so a future edit to the deficit/quantum/warp formulas is caught. Parity with the
/// former SemaphoreEmulationGate math is guaranteed by construction (SemaphoreEmulationGate now
/// delegates to PacingMath) and re-verified by the existing SemaphoreEmulationGatePacingTests.
/// </summary>
/// <remarks>2026-12-12: TEST-INPROC-003. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
[Trait("Category", "Xbox")]
public sealed class PacingMathTests
{
    private const long Freq = 985248;   // PAL C64-ish clock, stable golden values
    private const long Sw = 1_000_000;  // stopwatch frequency

    [Fact]
    public void Quantum_IsClockSecondOverPacingHz()
        => Assert.Equal(1970, PacingMath.ComputePacedQuantumCycles(Freq, 100)); // 985248 / 500 = 1970.49 -> 1970

    [Fact]
    public void Deficit_OnAnchor_IsZero()
    {
        var deficit = PacingMath.ComputeRealtimeDeficit(Freq, 100, Sw, 0, 0, 0, 0, out var resync);
        Assert.Equal(0, deficit);
        Assert.False(resync);
    }

    [Fact]
    public void Deficit_Ahead_ClampsToZero()
    {
        var deficit = PacingMath.ComputeRealtimeDeficit(Freq, 100, Sw, 0, 0, 0, 1000, out _);
        Assert.Equal(0, deficit);
    }

    [Fact]
    public void Deficit_OneSecondBehind_CapsAtStepCap()
    {
        var deficit = PacingMath.ComputeRealtimeDeficit(Freq, 100, Sw, 0, 0, Sw, 0, out var resync);
        Assert.Equal(Freq / 4, deficit);
        Assert.False(resync);
    }

    [Fact]
    public void Deficit_CatastrophicGap_ResyncsToStepCap()
    {
        var deficit = PacingMath.ComputeRealtimeDeficit(Freq, 100, Sw, 0, 0, 5 * Sw, 0, out var resync);
        Assert.Equal(Freq / 4, deficit);
        Assert.True(resync);
    }

    [Fact]
    public void LimitedAdvance_IsDeficitPlusQuantum()
    {
        var advance = PacingMath.ComputeLimitedAdvanceCycles(Freq, 100, Sw, 0, 0, Sw, 0, out _);
        Assert.Equal((Freq / 4) + 1970, advance);
    }

    [Fact]
    public void WarpSlice_IsQuantumTimesBurst()
        => Assert.Equal((Freq / 500) * 64, PacingMath.WarpSliceCycles(Freq)); // 1970 * 64 = 126080
}
