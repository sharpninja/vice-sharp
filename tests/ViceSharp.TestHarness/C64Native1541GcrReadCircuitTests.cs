using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-read-circuit, TEST-SNP-002.
/// Match pinned VICE's mounted and empty complex read circuit at the reference-clock boundary.
/// </summary>
public sealed class C64Native1541GcrReadCircuitTests
{
    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-read-circuit. The complete sampled live fields.</summary>
    private sealed record Reading(uint HeadBit, uint Accumulator, int FilterCounter, int FilterState,
        int FilterLastState, uint NoFlux, int Ue7, int Uf4, uint Index, ulong Lead);

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-read-circuit. The pinned inputs and expected two reference-clock samples.</summary>
    private sealed record ReadCase(string Name, bool HasGcr, int Length, Reading Start, Reading First, Reading Second);

    // The two loaded cases come from the stock GDB REF rows for the directly attached D64.
    // The empty cases follow rotation.c:256-277 and the one-step fallback at 384-385.
    private static readonly ReadCase[] ReadCases =
    [
        new("last bit wraps", true, 7142,
            new(57135, 3142864, 60, 0, 0, 200, 0, 0, 0, 0),
            new(0, 0, 61, 0, 0, 199, 1, 0, 1, 1),
            new(0, 57136, 62, 0, 0, 198, 2, 0, 2, 2)),
        new("first set bit reaches filter next cycle", true, 7142,
            new(1, 3142864, 60, 0, 0, 200, 0, 0, 0, 0),
            new(2, 0, 39, 1, 0, 199, 1, 0, 1, 1),
            new(2, 57136, 40, 1, 1, 312, 1, 0, 2, 2)),
        new("no disk keeps its saved head offset", false, 0,
            new(19, 3199999, 60, 0, 0, 200, 0, 0, 0, 0),
            new(19, 0, 61, 0, 0, 199, 1, 0, 1, 1),
            new(19, 1, 62, 0, 0, 198, 2, 0, 2, 2)),
        new("missing track on attached disk resets its head offset", true, 0,
            new(19, 3199999, 60, 0, 0, 200, 0, 0, 0, 0),
            new(0, 0, 61, 0, 0, 199, 1, 0, 1, 1),
            new(0, 1, 62, 0, 0, 198, 2, 0, 2, 2))
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock read circuit rejects lost bits and reordered reference events.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-c1541-gcr-read-circuit. Establish both ordered samples and reject changed state in every field.
    /// </summary>
    [Fact]
    public void Mock_read_circuit_rejects_lost_bits_and_reordered_reference_events()
    {
        foreach (var read in ReadCases)
            AssertReadings(read, read.First, read.Second);

        var flux = ReadCases[1];
        var first = flux.First;
        var second = flux.Second;
        foreach (var wrong in new[]
        {
            first with { HeadBit = 1 },
            first with { Accumulator = 1 },
            first with { FilterCounter = 61 },
            first with { FilterState = 0 },
            first with { FilterLastState = 1 },
            first with { NoFlux = 198 },
            first with { Ue7 = 2 },
            first with { Uf4 = 1 },
            first with { Index = 2 },
            first with { Lead = 0 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertReadings(flux, wrong, second));

        Assert.ThrowsAny<XunitException>(() => AssertReadings(flux, second, first));
        Assert.ThrowsAny<XunitException>(() => AssertReadings(flux, first, second with { FilterLastState = 0 }));
        var empty = ReadCases[2];
        Assert.ThrowsAny<XunitException>(() => AssertReadings(empty, empty.First with { HeadBit = 0 }, empty.Second));
        var missing = ReadCases[3];
        Assert.ThrowsAny<XunitException>(() => AssertReadings(missing, missing.First with { HeadBit = 19 }, missing.Second));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mounted complex read matches the pinned reference clocks.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-c1541-gcr-read-circuit. Bind the pinned cases to the shared production circuit.
    /// </summary>
    [Fact]
    public void Mounted_complex_read_matches_the_pinned_reference_clocks()
    {
        var track = new byte[ReadCases[0].Length];
        track[0] = 0x40; // The last disk bit is clear and the first set bit has offset one.
        AssertStockTrack(track);
        AssertProductionReadings(ReadCases[2], []);
        AssertProductionReadings(ReadCases[3], []);
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-gcr-read-circuit. Bind the same loaded cases to an exported stock track.
    /// </summary>
    internal static void AssertStockTrack(ReadOnlySpan<byte> track)
    {
        AssertProductionReadings(ReadCases[0], track);
        AssertProductionReadings(ReadCases[1], track);
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-gcr-read-circuit. Exercise the recorded reference leads at a fixed drive clock.
    /// </summary>
    private static void AssertProductionReadings(ReadCase read, ReadOnlySpan<byte> track)
    {
        const ulong clock = 100;
        const byte motorAndReady = 6;
        Assert.Equal(read.Length, track.Length);
        var drive = new C1541DriveMechanismDevice();
        var start = read.Start;
        var circuit = new C64Native1541ReferenceCircuit(start.Lead, start.Index, start.NoFlux, 0x1234abcd,
            0, start.Ue7, start.Uf4, 0, start.FilterCounter, start.FilterState, start.FilterLastState, 0);
        var phase = new C64Native1541RotationContinuation(clock, start.Accumulator, 0, 0, 0, 0, 0, true,
            0, 0, 0, 30000, 0, 0, circuit);

        uint head = start.HeadBit;
        phase = drive.AdvanceNativeComplexRead(phase, clock, 1, motorAndReady, track, read.HasGcr, ref head);
        var first = Capture(phase, head);
        phase = drive.AdvanceNativeComplexRead(phase, clock, 2, motorAndReady, track, read.HasGcr, ref head);
        AssertReadings(read, first, Capture(phase, head));

        static Reading Capture(C64Native1541RotationContinuation measured, uint offset)
        {
            var chip = measured.Circuit;
            return new Reading(offset, measured.Accumulator, chip.FilterCounter, chip.FilterState, chip.PreviousFilterState,
                chip.NoFluxCounter, chip.Ue7, chip.Uf4, chip.Index, chip.Lead);
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-read-circuit. Apply the same ordered record equality to mock and production readings.</summary>
    private static void AssertReadings(ReadCase read, Reading first, Reading second)
    {
        Assert.True(read.First == first, $"{read.Name} first reference clock. Expected {read.First}. Actual {first}.");
        Assert.True(read.Second == second, $"{read.Name} second reference clock. Expected {read.Second}. Actual {second}.");
    }
}
