using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, FR-MOS6510-PORT-001 ac-01/ac-05/ac-06 and TR-CYCLE-001 ac-04.
/// Processor-port deadline, random consumption and bus fixtures captured from pinned x64sc.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-MOS6510-PORT-001/ac-01, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64ProcessorPortTimingContractTests
{
    private static readonly string[] C64Writes =
    [
        "12:2858380056802894601:",
        "17:6536984147852097375:7@376085,6@367169",
        "20:7566953555607377829:7@381409,6@351442",
        "25:5409108675079816539:6@379027,7@369382",
        "28:5409108675079816539:",
        "39:5409108675079816539:",
        "44:11451444147557342721:6@394530,7@411931"
    ];

    private static readonly string[] Sx64Writes =
    [
        "12:2858380056802894601:",
        "17:5069004017616700162:7@376085,6@367169,5@1634539,4@1506111,3@1624314",
        "20:9184325901373143831:7@369377,6@394506,5@1765250,4@1596064,3@1569235",
        "25:13159206707800476376:3@1528872,4@1537320,5@1521342,6@358861,7@363076",
        "28:13159206707800476376:",
        "39:13159206707800476376:",
        "44:14626639460475719119:5@1618038,6@401840,7@393045"
    ];

    private static readonly (int Pin, long InputDeadline, long OutputDeadline)[] C64Pins =
    [
        (6, 394530, 367169),
        (7, 411931, 376085)
    ];

    private static readonly (int Pin, long InputDeadline, long OutputDeadline)[] Sx64Pins =
    [
        (3, 1528872, 1624314),
        (4, 1537320, 1506111),
        (5, 1618038, 1634539),
        (6, 401840, 367169),
        (7, 393045, 376085)
    ];

    /// <summary>
    /// 2026-11-24, FR-MOS6510-PORT-001 ac-01/ac-05/ac-06 and TR-CYCLE-001 ac-04.
    /// Use case: A guest writes both levels, repeats writes, changes direction and reads $0000/$0001.
    /// Acceptance: The assertion rejects a missing draw, reversed per-pin order, incorrect
    /// port data and a charge discharged at equality or by a DDR read.
    /// </summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="high">The original high test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-PORT-001/ac-01, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    [InlineData("c64c", true)]
    [InlineData("sx64pal", false)]
    [InlineData("sx64pal", true)]
    public void Native_port_mocks_distinguish_exact_timing_and_wiring(string model, bool high)
    {
        var correct = ExpectedReads(model, high);
        var writes = string.Equals(model, "sx64pal", global::System.StringComparison.Ordinal) ? Sx64Writes : C64Writes;
        var boundaries = ExpectedBoundaries(model, high);
        AssertReference(model, high, writes, correct, boundaries);

        Assert.ThrowsAny<XunitException>(() => AssertReference(model, high, writes[1..], correct, boundaries));
        string[] reordered = [.. writes];
        var components = reordered[1].Split(':');
        reordered[1] = $"{components[0]}:{components[1]}:{string.Join(',', components[2].Split(',').Reverse())}";
        Assert.ThrowsAny<XunitException>(() => AssertReference(model, high, reordered, correct, boundaries));

        var actual = correct[1];
        correct[1] = "34:1:AA";
        Assert.ThrowsAny<XunitException>(() => AssertReference(model, high, writes, correct, boundaries));
        correct[1] = actual;

        var boundary = boundaries[1];
        boundaries[1] = boundary[..^1] + "0";
        Assert.ThrowsAny<XunitException>(() => AssertReference(model, high, writes, correct, boundaries));
        boundaries[1] = boundary;
        var misplacedDdrDischarge = boundaries[2].Split(':');
        misplacedDdrDischarge[6] = "0";
        boundaries[2] = string.Join(':', misplacedDdrDischarge);
        Assert.ThrowsAny<XunitException>(() => AssertReference(model, high, writes, correct, boundaries));
    }

    /// <summary>2026-11-24, FR-MOS6510-PORT-001 ac-01/ac-05/ac-06. Binds the same clocked assertions to real providers.</summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="high">The original high test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="writes">The original writes test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="reads">The original reads test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="boundaries">The original boundaries test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-PORT-001/ac-01, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
    internal static void AssertReference(string model, bool high, string[] writes, string[] reads, string[] boundaries)
    {
        Assert.Equal(string.Equals(model, "sx64pal", global::System.StringComparison.Ordinal) ? Sx64Writes : C64Writes, writes);
        Assert.Equal(ExpectedReads(model, high), reads);
        Assert.Equal(ExpectedBoundaries(model, high), boundaries);
    }

    /// <summary>Preserves the original ExpectedReads test or fixture sequence.</summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="high">The original high test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-PORT-001/ac-01, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
    private static string[] ExpectedReads(string model, bool high)
    {
        var value = string.Equals(model, "sx64pal", global::System.StringComparison.Ordinal)
            ? (high ? 0xFF : 0x00)
            : (high ? 0xDF : 0x10);
        return ["31:0:07", $"34:1:{value:X2}", $"47:1:{value:X2}"];
    }

    /// <summary>Preserves the original ExpectedBoundaries test or fixture sequence.</summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="high">The original high test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-PORT-001/ac-01, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
    private static string[] ExpectedBoundaries(string model, bool high)
    {
        var sx64 = string.Equals(model, "sx64pal", global::System.StringComparison.Ordinal);
        var pins = sx64 ? Sx64Pins : C64Pins;
        var boundaries = new List<string>();
        foreach (var pin in pins)
        foreach (var output in Enumerable.Range(0, 2))
        foreach (var offset in Enumerable.Range(-1, 3))
        {
            var deadline = output == 0 ? pin.InputDeadline : pin.OutputDeadline;
            var clock = deadline + offset;
            var activeAfterData = offset > 0 ? 0 : 1;
            var ddr = output == 0 ? 0x07 : 0xFF;
            var read = output != 0
                ? (high ? 0xFF : 0x00)
                : ExpectedInputData(pins, sx64, high, clock);
            boundaries.Add($"{pin.Pin}:{output}:{offset}:{deadline}:{clock}:{ddr:X2}:1:{read:X2}:{activeAfterData}");
        }
        return [.. boundaries];
    }

    private static int ExpectedInputData(
        (int Pin, long InputDeadline, long OutputDeadline)[] pins, bool sx64, bool high, long clock)
    {
        var value = sx64 ? (high ? 0x07 : 0x00) : (high ? 0x1F : 0x10);
        foreach (var pin in pins)
            if (high && clock <= pin.InputDeadline)
                value |= 1 << pin.Pin;
        return value;
    }
}
