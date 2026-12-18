using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Mock-first assertions for the external bus observer of PLAN-OBSERVER-001 (Phase C step 3, option B).
/// FR-VICE-001 AC4, TR-VICE-ORACLE-001 AC3/AC5, TEST-VICE-001 AC4.
/// The observer patches the contents of the machine's memory table rows with trampolines that record
/// each access (kind, address, data byte, clock), withholds the bank-base fast path by returning limit 0
/// from the wrapped translate, re-patches every row only after the real table rebuild returns, re-points
/// the dummy pointers at its own rows so dummy accesses are distinguishable, and in the per-cycle hook
/// rescans the known rows: an unpatched entry or an aliased dummy pointer is a fail-closed event, never a gap.
/// Rules fixed here, implemented later by tools/immutable-vice/bus-observer.c against a VICE-shaped double.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class BusObserverContractTests
{
    /// <summary>One scripted action of the VICE-shaped double: init, clock, read, write, dread, dwrite, cycle, translate, rewrite, alias, toggle.</summary>
    public sealed record BusStep(string Op, ulong A = 0, ulong B = 0);

    /// <summary>One observer or double output line: kind plus positional detail.</summary>
    public sealed record BusEvent(string Kind, string Detail);

    public sealed record TraceResult(int ExitCode, BusEvent[] Events);
    public sealed record Fixture(BusStep[] Steps, BusEvent[] Expected);

    /// <summary>Same seam and assertions for mocks and the later compiled C fixture.</summary>
    public interface IBusObserverProbe
    {
        TraceResult Run(BusStep[] steps);
    }

    // Double's stock read returns (address and 0xff) xor 0xa5; the observer never invents data.
    private static readonly BusEvent InitOk = new("init", "0");
    private static readonly BusEvent InitPatch = new("repatch", "514,1");

    /// <summary>Literal expectations precede the wrapper implementation.</summary>
    public static Fixture GetFixture(string name) => name switch
    {
        "empty" => CreateFixtureEmpty(),
        "init-only" => CreateFixtureInitOnly(),
        "read" => CreateFixtureRead(),
        "fetch" => CreateFixtureFetch(),
        "write-and-dummy" => CreateFixtureWriteAndDummy(),
        "translate" => CreateFixtureTranslate(),
        // A store that itself reassigns the pointers (the C64 CPU port at $0001: zero_store calls
        // mem_pla_config_changed, c64memsc.c 226 to 243, which re-aliases the dummy pointers intra-object)
        // keeps its own kind, decided at entry, and the wrapper heals the dummy pointers right after the
        // original store returns, so the following accesses are not reported as missing (S3 finding, x64sc
        // reset workload: the two writes STX $01 and STX $00 were the only kind-missing accesses in 100,000 cycles).
        "bank-by-store" => CreateFixtureBankByStore(),
        // S3 control: with VICESHARP_FAST_PATH=keep in the environment at rebuild time the wrapped translate
        // forwards the real result unchanged (limit kept, base not nulled), so the same binary can run the
        // equivalence pair; the default remains withheld.
        "translate-keep" => CreateFixtureTranslateKeep(),
        "rebuild-at-runtime" => CreateFixtureRebuildAtRuntime(),
        "rewrite-outside-init" => CreateFixtureRewriteOutsideInit(),
        "dummy-alias" => CreateFixtureDummyAlias(),
        // The monitor's toggle is wrapped: the watch rows are learned from it, the dummy pointers are
        // re-pointed at once, and a real pointer on a delegating watch row is not foreign.
        "watch-toggle" => CreateFixtureWatchToggle(),
        // A rebuild while the watch flag is 1 ends with an intra-object toggle (vic20mem.c 523) the wrap
        // cannot see; the watch rows are learned from the pointers after the real rebuild instead.
        "watch-flag1-after-rebuild" => CreateFixtureWatchFlag1AfterRebuild(),
        // A live row that is neither a known row nor the watch row is still foreign, every cycle.
        "foreign-row" => CreateFixtureForeignRow(),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    public static readonly string[] FixtureNames =
    [
        "empty", "init-only", "read", "fetch", "write-and-dummy", "translate",
        "rebuild-at-runtime", "rewrite-outside-init", "dummy-alias", "watch-toggle",
        "watch-flag1-after-rebuild", "foreign-row", "translate-keep", "bank-by-store"
    ];

    /// <summary>Exact event order proves capture, fail-closed rescan, re-patch timing and preserved input.</summary>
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

    /// <summary>2026-12-12: Preserve the literal 'empty' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureEmpty() => new([], []);

    /// <summary>2026-12-12: Preserve the literal 'init-only' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureInitOnly() => new([new("init")], [InitOk, InitPatch]);

    /// <summary>2026-12-12: Preserve the literal 'read' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureRead() => new(
            [new("init"), new("clock", 5), new("read", 0x1234), new("cycle")],
            [InitOk, InitPatch, new("access", "read,4660,145,5"), new("cycle", "5")]);

    /// <summary>2026-12-12: Preserve the literal 'fetch' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureFetch() => new(
            [new("init"), new("clock", 10), new("read", 0x0800), new("cycle"),
             new("clock", 11), new("read", 0x0801), new("cycle"),
             new("clock", 12), new("read", 0x0802), new("cycle")],
            [InitOk, InitPatch,
             new("access", "read,2048,165,10"), new("cycle", "10"),
             new("access", "read,2049,164,11"), new("cycle", "11"),
             new("access", "read,2050,167,12"), new("cycle", "12")]);

    /// <summary>2026-12-12: Preserve the literal 'write-and-dummy' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureWriteAndDummy() => new(
            [new("init"), new("write", 0xd020, 7), new("cycle"),
             new("dread", 0x0100), new("cycle"),
             new("dwrite", 0x0101, 66), new("cycle")],
            [InitOk, InitPatch,
             new("access", "write,53280,7,0"), new("cycle", "0"),
             new("access", "dummy-read,256,165,0"), new("cycle", "0"),
             new("access", "dummy-write,257,66,0"), new("cycle", "0")]);

    /// <summary>2026-12-12: Preserve the literal 'translate' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureTranslate() => new(
            [new("init"), new("translate", 0x1234)],
            [InitOk, InitPatch, new("translate", "0,1,8189,1")]);

    /// <summary>2026-12-12: Preserve the literal 'bank-by-store' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureBankByStore() => new(
            [new("init"), new("write", 0x0001, 7), new("read", 0x0100), new("cycle")],
            [InitOk, InitPatch,
             new("access", "write,1,7,0"), new("repatch", "0,1"),
             new("access", "read,256,165,0"), new("cycle", "0")]);

    /// <summary>2026-12-12: Preserve the literal 'translate-keep' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureTranslateKeep() => new(
            [new("keep"), new("init"), new("translate", 0x1234)],
            [InitOk, InitPatch, new("translate", "8189,0,8189,1")]);

    /// <summary>2026-12-12: Preserve the literal 'rebuild-at-runtime' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureRebuildAtRuntime() => new(
            [new("init"), new("read", 0x0100), new("cycle"), new("init"), new("read", 0x0100), new("cycle")],
            [InitOk, InitPatch, new("access", "read,256,165,0"), new("cycle", "0"),
             InitOk, InitPatch, new("access", "read,256,165,0"), new("cycle", "0")]);

    /// <summary>2026-12-12: Preserve the literal 'rewrite-outside-init' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureRewriteOutsideInit() => new(
            [new("init"), new("rewrite", 0x12), new("read", 0x1234), new("cycle"), new("read", 0x1234), new("cycle")],
            [InitOk, InitPatch,
             new("missing", "read,18"), new("repatch", "1,0"), new("cycle", "0"),
             new("access", "read,4660,145,0"), new("cycle", "0")]);

    /// <summary>2026-12-12: Preserve the literal 'dummy-alias' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureDummyAlias() => new(
            [new("init"), new("alias"), new("read", 0x0100), new("cycle"), new("read", 0x0100), new("cycle")],
            [InitOk, InitPatch,
             new("access", "missing,256,165,0"), new("repatch", "0,1"), new("cycle", "0"),
             new("access", "read,256,165,0"), new("cycle", "0")]);

    /// <summary>2026-12-12: Preserve the literal 'watch-toggle' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureWatchToggle() => new(
            [new("init"), new("toggle", 1), new("read", 0x0100), new("cycle"),
             new("toggle", 0), new("read", 0x0100), new("cycle"), new("read", 0x0100), new("cycle")],
            [InitOk, InitPatch,
             new("watch", "1"), new("access", "read,256,165,0"), new("cycle", "0"),
             new("watch", "0"), new("access", "read,256,165,0"), new("cycle", "0"),
             new("access", "read,256,165,0"), new("cycle", "0")]);

    /// <summary>2026-12-12: Preserve the literal 'watch-flag1-after-rebuild' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureWatchFlag1AfterRebuild() => new(
            [new("init"), new("toggle", 1), new("init"), new("read", 0x0100), new("cycle"), new("read", 0x0100), new("cycle")],
            [InitOk, InitPatch, new("watch", "1"), InitOk, InitPatch,
             new("access", "read,256,165,0"), new("cycle", "0"),
             new("access", "read,256,165,0"), new("cycle", "0")]);

    /// <summary>2026-12-12: Preserve the literal 'foreign-row' fixture and its existing contract assertions.</summary>
    private static Fixture CreateFixtureForeignRow() => new(
            [new("init"), new("foreign"), new("read", 0x0100), new("cycle"), new("cycle")],
            [InitOk, InitPatch,
             new("foreign", "read"), new("foreign", "write"), new("cycle", "0"),
             new("foreign", "read"), new("foreign", "write"), new("cycle", "0")]);
}
