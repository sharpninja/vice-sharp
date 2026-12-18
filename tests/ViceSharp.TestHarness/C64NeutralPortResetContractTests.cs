using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-02/ac-03/ac-06. Pins the pre-KERNAL
/// 6510 reset state and the different tape outcomes observed in pinned x64sc.
/// </summary>
/// <remarks>2026-12-12: FR-MOS6510-PORT-001 (ac-01, ac-02, ac-03, ac-06). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NeutralPortResetContractTests
{
    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-02/ac-03/ac-06.
    /// Use case: Reset follows an idle, released, or driven-high motor output.
    /// Acceptance: The zero latches still expose KERNAL. Board readback and
    /// motor state match the pinned result for the observed pin history.
    /// </summary>
    [Theory]
    [InlineData("c64", "Idle", 0x17, false)]
    [InlineData("c64", "Released", 0x17, true)]
    [InlineData("c64", "DrivenHigh", 0x17, true)]
    [InlineData("c64c", "Idle", 0x17, false)]
    [InlineData("c64c", "Released", 0x17, true)]
    [InlineData("c64c", "DrivenHigh", 0x17, true)]
    [InlineData("sx64pal", "Idle", 0x07, false)]
    [InlineData("sx64pal", "Released", 0x07, false)]
    [InlineData("sx64pal", "DrivenHigh", 0x07, false)]
    public void Neutral_reset_mock_rejects_wrong_latches_banking_or_motor(
        string model, string fixture, byte readback, bool motor)
    {
        AssertNeutralReset(model, fixture, 0, 0, readback, 0x85, motor);
        Assert.ThrowsAny<XunitException>(() => AssertNeutralReset(model, fixture, 0x2f, 0x37, readback, 0x85, motor));
        Assert.ThrowsAny<XunitException>(() => AssertNeutralReset(model, fixture, 0, 0, (byte)(readback ^ 0x10), 0x85, motor));
        Assert.ThrowsAny<XunitException>(() => AssertNeutralReset(model, fixture, 0, 0, readback, 0xb7, motor));
        Assert.ThrowsAny<XunitException>(() => AssertNeutralReset(model, fixture, 0, 0, readback, 0x85, !motor));
    }

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-02/ac-03/ac-06. Binds the exact
    /// same neutral-latch assertions to a native or managed reset observation.
    /// </summary>
    /// <param name="model">The existing model input.</param>
    /// <param name="fixture">The existing fixture input.</param>
    /// <param name="ddr">The existing ddr input.</param>
    /// <param name="data">The existing data input.</param>
    /// <param name="visible">The existing visible input.</param>
    /// <param name="kernal">The existing kernal input.</param>
    /// <param name="motor">The existing motor input.</param>
    /// <remarks>2026-12-12: FR-MOS6510-PORT-001 (ac-01, ac-02, ac-03, ac-06). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    internal static void AssertNeutralReset(
        string model, string fixture, byte ddr, byte data, byte visible, byte kernal, bool motor)
    {
        var sx64 = string.Equals(model, "sx64pal", global::System.StringComparison.Ordinal);
        Assert.Equal(0, ddr);
        Assert.Equal(0, data);
        Assert.Equal(sx64 ? 0x07 : 0x17, visible);
        Assert.Equal(0x85, kernal);
        Assert.Equal(!sx64 && !string.Equals(fixture, "Idle", global::System.StringComparison.Ordinal), motor);
    }
}
