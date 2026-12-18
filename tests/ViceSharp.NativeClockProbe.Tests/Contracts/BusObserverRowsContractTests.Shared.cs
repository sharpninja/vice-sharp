using NSubstitute;
using Xunit.Sdk;
using static ViceSharp.NativeClockProbe.Tests.BusObserverContractTests;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Mock-first assertions for PLAN-OBSERVER-001 slice S1b: the x64sc table layout, where the 32
/// configuration rows are static arrays of 0x101 entries (c64memsc.c 110 to 111), the current row is
/// mem_read_tab[mem_config] (169 to 184), mem_get_current_bank_config() is global (222), the watch
/// functions delegate to the current row (150 to 162) and a banking change re-points all four pointers
/// intra-object. The observer reaches every row from the current row pointer by stride 0x101, proves
/// the layout once through the global mem_read_tab_set (fail closed: "layout,0" and only the live row
/// is patched), selects the saved original by the current configuration, and rescans the current row
/// each cycle. FR-VICE-001 AC4, TR-VICE-ORACLE-001 AC3/AC5, TEST-VICE-001 AC4.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class BusObserverRowsContractTests
{
    private const int Rows = 32;
    private static readonly BusEvent InitOk = new("init", "0");
    private static readonly BusEvent Layout = new("layout", "32");
    private static readonly BusEvent InitPatch = new("repatch", (Rows * 514) + ",1");

    /// <summary>The single-row fixtures hold under the 32-row layout with the layout event and the larger patch count.</summary>
    private static BusEvent[] Adapt(BusEvent[] single) =>
        single.SelectMany(e => e == new BusEvent("repatch", "514,1") ? new[] { Layout, InitPatch } : [e]).ToArray();

    public static Fixture GetFixture(string name) => name switch
    {
        "bank-switch" => new(
            [new("init"), new("bank", 7), new("read", 0x1234), new("cycle"), new("read", 0x1234), new("cycle")],
            [InitOk, Layout, InitPatch,
             new("access", "missing,4660,145,0"), new("repatch", "0,1"), new("cycle", "0"),
             new("access", "read,4660,145,0"), new("cycle", "0")]),
        "rewrite-noncurrent-row" => new(
            [new("init"), new("rewriterow", 3, 0x12), new("bank", 3), new("read", 0x1234), new("cycle"), new("read", 0x1234), new("cycle")],
            [InitOk, Layout, InitPatch,
             new("missing", "read,18"), new("repatch", "1,1"), new("cycle", "0"),
             new("access", "read,4660,145,0"), new("cycle", "0")]),
        "bank-then-rebuild" => new(
            [new("init"), new("bank", 5), new("cycle"), new("init"), new("read", 0x0100), new("cycle")],
            [InitOk, Layout, InitPatch,
             new("repatch", "0,1"), new("cycle", "0"),
             InitOk, Layout, InitPatch,
             new("access", "read,256,165,0"), new("cycle", "0")]),
        _ => new(BusObserverContractTests.GetFixture(name).Steps, Adapt(BusObserverContractTests.GetFixture(name).Expected))
    };

    public static readonly string[] FixtureNames =
    [
        .. BusObserverContractTests.FixtureNames, "bank-switch", "rewrite-noncurrent-row", "bank-then-rebuild"
    ];

    internal static void AssertProbe(IBusObserverProbe probe, string name)
    {
        var fixture = GetFixture(name);
        var input = fixture.Steps.ToArray();
        var actual = probe.Run(input);
        Assert.NotNull(actual);
        Assert.Equal(0, actual.ExitCode);
        Assert.Equal(fixture.Expected, actual.Events);
        Assert.Equal(fixture.Steps, input);
    }
}
