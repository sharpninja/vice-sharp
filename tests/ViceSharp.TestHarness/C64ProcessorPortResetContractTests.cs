using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-06. Covers both reset entry points using
/// the independent pinned x64sc C64, C64C and SX-64 recordings.
/// </summary>
/// <remarks>2026-12-12, FR-HOST-006 fr-host-006-ac-1. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64ProcessorPortResetContractTests
{
    private const string WarmRam = "0C6ED846D04B03DD210DACF053C801C4C23770CD7147B4CF580A783F724692FE";
    private const string C64PowerRam = "603DAC699A27F5DF7D53E02A345CD80A349DC0466D62D97D582F539F58793193";
    private const string Sx64PowerRam = "79C95AE5C4486A0AB5FD3884119CC619DC860843E2E70A76B2874316ECD08CB5";

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-06.
    /// Use case: A reset request starts with a charged port and a guest-written RAM sentinel.
    /// Acceptance: Reject the wrong reset clock, RAM mode, continued RNG state,
    /// board readback or surviving charge.
    /// </summary>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    [InlineData("c64c", true)]
    [InlineData("sx64pal", false)]
    [InlineData("sx64pal", true)]
    public void Reset_mocks_distinguish_ram_random_and_port_state(string model, bool powerCycle)
    {
        var port = ExpectedPort(model, powerCycle);
        var pins = ExpectedPins(model);
        var ram = ExpectedRam(model, powerCycle);
        AssertNativeReset(model, powerCycle, port, pins, ram);

        var otherMode = ExpectedPort(model, !powerCycle);
        Assert.ThrowsAny<XunitException>(() => AssertNativeReset(model, powerCycle, otherMode, pins, ram));
        Assert.ThrowsAny<XunitException>(() => AssertNativeReset(model, powerCycle, port, pins, ExpectedRam(model, !powerCycle)));
        Assert.ThrowsAny<XunitException>(() => AssertNativeReset(model, powerCycle, port[..2], pins, ram));

        string[] legacyPort = [.. port];
        var fields = legacyPort[2].Split(',');
        fields[3] = "47";
        fields[4] = "55";
        fields[10] = "55";
        legacyPort[2] = string.Join(',', fields);
        Assert.ThrowsAny<XunitException>(() => AssertNativeReset(model, powerCycle, legacyPort, pins, ram));

        string[] stillCharged = [.. pins];
        stillCharged[^1] = stillCharged[^1][..^3] + "128,1";
        Assert.ThrowsAny<XunitException>(() => AssertNativeReset(model, powerCycle, port, stillCharged, ram));
    }

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-06. Binds the same assertions to
    /// observed port rows, ordered pin states and full RAM hashes.
    /// </summary>
    internal static void AssertNativeReset(string model, bool powerCycle, string[] port, string[] pins, string[] ram)
    {
        Assert.Equal(ExpectedPort(model, powerCycle), port);
        Assert.Equal(ExpectedPins(model), pins);
        Assert.Equal(ExpectedRam(model, powerCycle), ram);
    }

    /// <summary>
    /// 2026-11-25, FR-HOST-006 and FR-MOS6510-PORT-001 ac-06.
    /// Use case: A warm reset follows guest writes to main RAM and color RAM.
    /// Acceptance: All bytes survive, including RAM under I/O and the last color byte.
    /// </summary>
    [Fact]
    public void Warm_reset_memory_mock_rejects_comparison_gaps()
    {
        var beforeMain = new byte[0x10000];
        beforeMain[0xc000] = 0x96;
        beforeMain[0xd021] = 0x69;
        var beforeColor = new byte[0x400];
        beforeColor[0] = 0x0b;
        beforeColor[^1] = 0x05;
        byte[] afterMain = [.. beforeMain];
        byte[] afterColor = [.. beforeColor];
        AssertWarmMemory(beforeMain, afterMain, beforeColor, afterColor);

        Assert.ThrowsAny<XunitException>(() => AssertWarmMemory(beforeMain, afterMain[..^1], beforeColor, afterColor));
        Assert.ThrowsAny<XunitException>(() => AssertWarmMemory(beforeMain, afterMain, beforeColor, afterColor[..^1]));
        afterMain[0xd021] = 0;
        Assert.ThrowsAny<XunitException>(() => AssertWarmMemory(beforeMain, afterMain, beforeColor, afterColor));
        afterMain[0xd021] = 0x69;
        afterColor[^1] = 0x0e;
        Assert.ThrowsAny<XunitException>(() => AssertWarmMemory(beforeMain, afterMain, beforeColor, afterColor));
    }

    /// <summary>
    /// 2026-11-25, FR-HOST-006 and FR-MOS6510-PORT-001 ac-06. Compares both complete
    /// board memory regions at a warm reset boundary.
    /// </summary>
    internal static void AssertWarmMemory(byte[] beforeMain, byte[] afterMain, byte[] beforeColor, byte[] afterColor)
    {
        Assert.Equal(0x10000, beforeMain.Length);
        Assert.Equal(0x400, beforeColor.Length);
        Assert.Equal(beforeMain, afterMain);
        Assert.Equal(beforeColor, afterColor);
    }

    private static string[] ExpectedPort(string model, bool powerCycle)
    {
        var sx64 = global::System.String.Equals(model, "sx64pal", global::System.StringComparison.Ordinal);
        var board = sx64 ? 2 : 0;
        var activeRawLatch = sx64 ? 199 : 223;
        var activeGuestRead = sx64 ? 255 : 223;
        var resetRead = sx64 ? 7 : 23;
        var initialRandom = sx64 ? 9184325901373143831UL : 7566953555607377829UL;
        var powerOnRandom = sx64 ? 11845889810314957003UL : 350461471930211279UL;
        var requestedRandom = powerCycle ? powerOnRandom : initialRandom;
        var sentinel = powerCycle ? "255,255" : "150,105";
        return
        [
            $"0,85,{board},7,255,255,{activeRawLatch},{initialRandom},150,105,{activeGuestRead}",
            $"1,85,{board},7,255,255,{activeRawLatch},{requestedRandom},{sentinel},{activeGuestRead}",
            $"2,6,{board},0,0,0,{resetRead},{requestedRandom},{sentinel},{resetRead}"
        ];
    }

    private static string[] ExpectedPins(string model)
    {
        int[] deadlines = global::System.String.Equals(model, "sx64pal", global::System.StringComparison.Ordinal)
            ? [1582981, 1690674, 1765250, 372430, 366170]
            : [0, 0, 0, 381409, 351442];
        var pins = new List<string>(15);
        for (var phase = 0; phase < 3; phase++)
        {
            for (var pin = 3; pin <= 7; pin++)
            {
                var deadline = deadlines[pin - 3];
                var active = phase < 2 && deadline != 0;
                var value = active ? 1 << pin : 0;
                pins.Add($"{phase},{pin},{deadline},{value},{(active ? 1 : 0)}");
            }
        }
        return [.. pins];
    }

    private static string[] ExpectedRam(string model, bool powerCycle)
    {
        var resetRam = powerCycle
            ? (global::System.String.Equals(model, "sx64pal", global::System.StringComparison.Ordinal) ? Sx64PowerRam : C64PowerRam)
            : WarmRam;
        return [WarmRam, resetRam, resetRam];
    }
}
