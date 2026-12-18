using System.Globalization;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// PLAN-OBSERVER-001 S4b: the VICE_OBS emitter (tools/immutable-vice/obs-emitter.c), the pure part of the
/// composition. Per CPU cycle it writes two step 1 lines (OBSERVATION-LINE-SLICE.md), PHI1 then PHI2, with the
/// half-cycle index 2n and 2n+1 for cycle index n since the emitter started, from one input record the machine
/// glue fills from VICE globals. Rules fixed here: PHI1 is idle with address 0 (the CPU is off the bus; contract
/// amendment A1) and the PHI1 data VICE exposes; AEC in PHI1 is low where the VIC owns PHI1 (x64sc) and high on
/// the VIC-20 (D15). 2026-11-24, Phase E A2: x64sc PHI2 AEC stays high during the
/// three VIC-II warning clocks and follows the actual pinned prefetch counter after resume;
/// a cycle without a CPU access is idle with
/// an empty data column, which the decoder fails closed as Missing:Data, never a guessed byte.
/// FR-VICE-001 AC4, TR-VICE-ORACLE-001 AC3/AC5, TEST-VICE-001 AC4.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class ObsEmitterContractTests
{
    /// <summary>
    /// One cycle as the glue hands it to the emitter. Kind null means no CPU access; Phi1Data null means not exposed.
    /// 2026-11-24, Phase E A2 and TR-CYCLE-001 ac-04: the VICE prefetch countdown is sampled after vicii_cycle.
    /// </summary>
    public sealed record CycleInput(ulong Clock, string? Kind, ushort Address, byte Data, byte Mask, bool BaHigh, bool Stolen,
        byte? Phi1Data, int ViciiPrefetchCycles = 4);
    /// <summary>Machine rules: whether the VIC owns PHI1 and whether x64sc VIC-II prefetch is applicable.</summary>
    public sealed record Rules(bool AecPhi1Low, bool AecFromViciiPrefetch);
    public sealed record TraceResult(int ExitCode, string[] Lines);
    public sealed record Fixture(Rules Rules, CycleInput[] Inputs, string[] Expected);

    public interface IObsEmitterProbe
    {
        TraceResult Run(Rules rules, CycleInput[] inputs);
    }

    public static readonly Rules X64sc = new(true, true);
    public static readonly Rules Xvic = new(false, false);

    private static string Line(long half, string phase, int aec, int ba, string access, int address, string data, int mask, int stolen, ulong clock) =>
        $"VICE_OBS,1,{half},{phase},{aec},{ba},{access},{address},{data},{mask},{stolen},{clock}";

    public static Fixture GetFixture(string name) => name switch
    {
        "empty" => new(X64sc, [], []),
        "single-read" => new(X64sc,
            [new(20, "read", 65532, 226, 0, true, false, 17)],
            [Line(0, "PHI1", 0, 1, "idle", 0, "17", 0, 0, 20), Line(1, "PHI2", 1, 1, "read", 65532, "226", 0, 0, 20)]),
        "write-then-dummy" => new(X64sc,
            [new(20, "read", 65532, 226, 0, true, false, 17), new(21, "write", 53280, 7, 2, true, false, 18), new(22, "dummy", 256, 165, 2, true, false, 19)],
            [Line(0, "PHI1", 0, 1, "idle", 0, "17", 0, 0, 20), Line(1, "PHI2", 1, 1, "read", 65532, "226", 0, 0, 20),
             Line(2, "PHI1", 0, 1, "idle", 0, "18", 2, 0, 21), Line(3, "PHI2", 1, 1, "write", 53280, "7", 2, 0, 21),
             Line(4, "PHI1", 0, 1, "idle", 0, "19", 2, 0, 22), Line(5, "PHI2", 1, 1, "dummy", 256, "165", 2, 0, 22)]),
        // The countdown is 3, 2, 1, 0 after four BA-low clocks. The third can still write.
        "ba-low-four" => new(X64sc,
            [new(30, "dummy", 505, 234, 0, false, false, 0, 3), new(31, "write", 505, 234, 0, false, false, 0, 2),
             new(32, "write", 504, 9, 0, false, false, 0, 1), new(33, null, 0, 0, 0, false, true, 0, 0),
             new(34, "read", 4100, 5, 0, true, false, 0, 4)],
            [Line(0, "PHI1", 0, 0, "idle", 0, "0", 0, 0, 30), Line(1, "PHI2", 1, 0, "dummy", 505, "234", 0, 0, 30),
             Line(2, "PHI1", 0, 0, "idle", 0, "0", 0, 0, 31), Line(3, "PHI2", 1, 0, "write", 505, "234", 0, 0, 31),
             Line(4, "PHI1", 0, 0, "idle", 0, "0", 0, 0, 32), Line(5, "PHI2", 1, 0, "write", 504, "9", 0, 0, 32),
             Line(6, "PHI1", 0, 0, "idle", 0, "0", 0, 1, 33), Line(7, "PHI2", 0, 0, "idle", 0, "", 0, 1, 33),
             Line(8, "PHI1", 0, 1, "idle", 0, "0", 0, 0, 34), Line(9, "PHI2", 1, 1, "read", 4100, "5", 0, 0, 34)]),
        "resumed-prefetch" => new(X64sc,
            [new(6000, "write", 504, 9, 0, false, false, 17, 1), new(6001, null, 0, 0, 0, false, true, 18, 0)],
            [Line(0, "PHI1", 0, 0, "idle", 0, "17", 0, 0, 6000), Line(1, "PHI2", 1, 0, "write", 504, "9", 0, 0, 6000),
             Line(2, "PHI1", 0, 0, "idle", 0, "18", 0, 1, 6001), Line(3, "PHI2", 0, 0, "idle", 0, "", 0, 1, 6001)]),
        // A stolen cycle has no CPU access: PHI2 idle, address 0, empty data (fails closed downstream), stolen 1.
        "stolen-idle" => new(X64sc,
            [new(40, "read", 4096, 1, 0, false, false, 9, 2), new(41, null, 0, 0, 0, false, true, 10, 1),
             new(42, null, 0, 0, 0, false, true, 11, 0), new(43, "read", 4097, 2, 0, true, false, 12)],
            [Line(0, "PHI1", 0, 0, "idle", 0, "9", 0, 0, 40), Line(1, "PHI2", 1, 0, "read", 4096, "1", 0, 0, 40),
             Line(2, "PHI1", 0, 0, "idle", 0, "10", 0, 1, 41), Line(3, "PHI2", 1, 0, "idle", 0, "", 0, 1, 41),
             Line(4, "PHI1", 0, 0, "idle", 0, "11", 0, 1, 42), Line(5, "PHI2", 0, 0, "idle", 0, "", 0, 1, 42),
             Line(6, "PHI1", 0, 1, "idle", 0, "12", 0, 0, 43), Line(7, "PHI2", 1, 1, "read", 4097, "2", 0, 0, 43)]),
        // Interrupt mask and maximum values pass through unchanged; unknown PHI1 data is an empty column.
        "mask-and-bounds" => new(X64sc,
            [new(ulong.MaxValue, "write", 65535, 255, 127, true, false, null)],
            [Line(0, "PHI1", 0, 1, "idle", 0, "", 127, 0, ulong.MaxValue), Line(1, "PHI2", 1, 1, "write", 65535, "255", 127, 0, ulong.MaxValue)]),
        // VIC-20 rules (D15): ba 0, aec 1 on both half-cycles, stolen 0, whatever BA the glue passes.
        "xvic-rules" => new(Xvic,
            [new(6, "read", 65532, 34, 0, false, false, 201), new(7, "read", 65533, 253, 0, false, false, 202)],
            [Line(0, "PHI1", 1, 0, "idle", 0, "201", 0, 0, 6), Line(1, "PHI2", 1, 0, "read", 65532, "34", 0, 0, 6),
             Line(2, "PHI1", 1, 0, "idle", 0, "202", 0, 0, 7), Line(3, "PHI2", 1, 0, "read", 65533, "253", 0, 0, 7)]),
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    public static readonly string[] FixtureNames = ["empty", "single-read", "write-then-dummy", "ba-low-four", "resumed-prefetch", "stolen-idle", "mask-and-bounds", "xvic-rules"];

    internal static void AssertProbe(IObsEmitterProbe probe, string name)
    {
        var fixture = GetFixture(name);
        var actual = probe.Run(fixture.Rules, fixture.Inputs.ToArray());
        Assert.NotNull(actual);
        Assert.Equal(0, actual.ExitCode);
        Assert.Equal(fixture.Expected, actual.Lines);
    }
}
