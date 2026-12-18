using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, FR-MOS6510-TIMING-001 and TR-CYCLE-001 ac-04. Check the register state
/// at the native bus observation and at instruction completion independently.
/// </summary>
/// <remarks>2026-12-12: FR-MOS6510-TIMING-001 (ac-04); TR-CYCLE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64GateRegisterContractTests
{
    private sealed record Fixture(int Clock, string Pc, int? A, int? Y, int Status, string Successor);

    // These PC and status values are read at the VICE observer gate.
    // The successor is read separately by the native monitor at the same clock.
    private static Fixture Case(string name) => name switch
    {
        "cmp-bcc-lda" => new(22, "8009", null, null, 0xA4, "800c ff 00 00 00 00 17 00100111"),
        "cpy-after-iny" => new(20, "8008", null, 9, 0x25, "800a 00 00 09 00 00 17 10100100"),
        "bcs-after-cpy" => new(22, "800a", null, 9, 0xA4, "800c 00 00 09 00 00 17 10100100"),
        "sta-after-rol" => new(22, "800b", null, null, 0xA5, "800b fb 00 00 00 00 17 10100101"),
        "lda-indy-after-clc" => new(23, "8008", 0x4C, null, 0x24, "800a 4c 00 00 00 00 17 00100100"),
        "iny-after-cpy" => new(22, "800a", null, 0x2B, 0x25, "800b 00 00 2c 00 00 17 00100101"),
        "iny-after-pla" => new(27, "800b", null, 0x2A, 0x25, "800c 1f 00 2b 00 00 17 00100101"),
        "tax-after-bne" => new(26, "800e", null, 0, 0x27, "800f ff ff 00 00 00 17 10100101"),
        "bmi-after-tax" => new(29, "8011", null, null, 0xA5, "8013 ff ff 00 00 00 17 10100101"),
        "lda-after-store" => new(14, "8005", null, 0, 0x24, "8007 00 02 00 00 00 17 00100110"),
        "lda-after-bcs" => new(18, "8007", null, 0, 0x25, "8009 7f 00 00 00 00 17 00100101"),
        "sbc-after-sec" => new(18, "8007", null, null, 0x27, "800a 07 00 00 00 00 17 00100101"),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    /// <summary>2026-11-24, TR-CYCLE-001 ac-04. Select the measured R9 operand, access and completion boundaries.</summary>
    public static TheoryData<string> Cases => new()
    {
        "cmp-bcc-lda", "cpy-after-iny", "bcs-after-cpy", "sta-after-rol", "lda-indy-after-clc",
        "iny-after-cpy", "iny-after-pla", "tax-after-bne", "bmi-after-tax", "lda-after-store", "lda-after-bcs", "sbc-after-sec"
    };

    /// <summary>
    /// 2026-11-24, FR-MOS6510-TIMING-001 and TR-CYCLE-001 ac-04.
    /// Use case: Exercise the native gate assertions with a correct mock and deliberately wrong register states.
    /// Acceptance: Reject an incorrect gate, register or successor even at the correct CPU clock.
    /// </summary>
    /// <param name="name">The existing name input.</param>
    /// <remarks>2026-12-12: FR-MOS6510-TIMING-001 (ac-04); TR-CYCLE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Gate_assertions_discriminate_boundary_and_successor(string name)
    {
        var fixture = Case(name);
        AssertReference(name, fixture.Clock, fixture.Pc, fixture.A, fixture.Y, fixture.Status, fixture.Clock, fixture.Successor);
        Assert.ThrowsAny<XunitException>(() =>
            AssertReference(name, fixture.Clock + 1, fixture.Pc, fixture.A, fixture.Y, fixture.Status, fixture.Clock, fixture.Successor));
        Assert.ThrowsAny<XunitException>(() =>
            AssertReference(name, fixture.Clock, fixture.Pc, fixture.A, fixture.Y, fixture.Status ^ 1, fixture.Clock, fixture.Successor));
        Assert.ThrowsAny<XunitException>(() =>
            AssertReference(name, fixture.Clock, fixture.Pc, fixture.A, fixture.Y, fixture.Status, fixture.Clock + 1, fixture.Successor));
        Assert.ThrowsAny<XunitException>(() =>
            AssertReference(name, fixture.Clock, fixture.Pc, fixture.A, fixture.Y, fixture.Status, fixture.Clock,
                "ffff" + fixture.Successor[4..]));
        var successorPc = fixture.Successor[..4];
        Assert.ThrowsAny<XunitException>(() =>
            AssertReference(name, fixture.Clock, string.Equals(successorPc, fixture.Pc, global::System.StringComparison.Ordinal) ? "ffff" : successorPc, fixture.A, fixture.Y,
                fixture.Status, fixture.Clock, fixture.Successor));
        if (fixture.A.HasValue)
            Assert.ThrowsAny<XunitException>(() =>
                AssertReference(name, fixture.Clock, fixture.Pc, null, fixture.Y, fixture.Status, fixture.Clock, fixture.Successor));
        if (fixture.Y.HasValue)
            Assert.ThrowsAny<XunitException>(() =>
                AssertReference(name, fixture.Clock, fixture.Pc, fixture.A, fixture.Y ^ 1, fixture.Status, fixture.Clock, fixture.Successor));
    }

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04. Apply the same assertions to the native
    /// captures and the independent mocks. Optimized-out locals supply no expected value.
    /// </summary>
    internal static void AssertReference(string name, int gateClock, string livePc, int? liveA, int? liveY,
        int liveStatus, int successorClock, string successorRegisters)
    {
        var fixture = Case(name);
        AssertNativeGateRegisters(name, gateClock, livePc, liveA, liveY, liveStatus);
        Assert.Equal(fixture.Clock, successorClock);
        Assert.Equal(fixture.Successor, successorRegisters);
    }

    /// <summary>
    /// 2026-11-28, TR-CYCLE-001 ac-04. Share the native gate-register
    /// assertions with the clocked R9 chains and keep completion separate.
    /// </summary>
    internal static void AssertNativeGateRegisters(string name, int gateClock, string livePc, int? liveA, int? liveY,
        int liveStatus)
    {
        var fixture = Case(name);
        Assert.Equal(fixture.Clock, gateClock);
        Assert.Equal(fixture.Pc, livePc);
        if (fixture.A.HasValue)
            Assert.Equal(fixture.A, liveA);
        if (fixture.Y.HasValue)
            Assert.Equal(fixture.Y, liveY);
        Assert.Equal(fixture.Status, liveStatus);
    }
}
