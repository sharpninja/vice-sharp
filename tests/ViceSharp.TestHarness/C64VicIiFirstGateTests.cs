using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-25, FR-VIC-010 ac-07 and FR-SNP-003 ac-03.
/// Checks the native startup raster position and the first four fetch
/// gates, including an active sprite retained through reset and replay.
/// 2026-11-28, FR-VIC-010 ac-reset-phi1-seeded-ram. Match the startup
/// seed used by the pinned VICE capture before comparing fetched bytes.
/// 2026-11-28, FR-VIC-010 ac-reset-phi2-bus-latch. Compare the latch on
/// the native reset boundary and the following four closing gates.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-SNP-003/ac-03, FR-VIC-010/ac-07, FR-VIC-010/ac-reset-phi1-seeded-ram, FR-VIC-010/ac-reset-phi2-bus-latch, TEST-VIC-001/ac-reset-phi1-seeded-ram, TEST-VIC-001/ac-reset-phi2-bus-latch. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64VicIiFirstGateTests
{
    private const ulong NativeStartupSeed = 1;
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct State(int RasterCycle, int Prefetch, int Mc, uint Data, int Phi1, int Dma, int Phi2 = 0xFF);

    private static State[] Expected(string mode) => mode switch
    {
        "Cold" =>
        [
            new(6, 0, 0, 0, 0, 0, Phi2: 0),
            new(7, 4, 0, 0, 0, 0),
            new(8, 4, 0, 0x0000FF, 0, 0),
            new(9, 4, 0, 0x0000FF, 0, 0),
            new(10, 4, 0, 0x0000FF, 0, 0)
        ],
        "Warm" =>
        [
            new(6, 4, 3, 0x616263, 0xFF, 0x40),
            new(7, 3, 4, 0x616463, 0x64, 0x40),
            new(8, 4, 5, 0x6164FF, 0, 0x40),
            new(9, 4, 5, 0x6164FF, 0, 0x40),
            new(10, 4, 5, 0x6164FF, 0, 0x40)
        ],
        "PowerCycle" =>
        [
            new(6, 4, 3, 0x616263, 0xFF, 0x40),
            new(7, 3, 4, 0x61FF63, 0xFF, 0x40),
            new(8, 4, 5, 0x61FFFF, 0, 0x40),
            new(9, 4, 5, 0x61FFFF, 0, 0x40),
            new(10, 4, 5, 0x61FFFF, 0, 0x40)
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    /// <summary>
    /// FR-VIC-010 ac-07 and FR-SNP-003 ac-03.
    /// Use case: The first PHI1 follows a reset with no departing cycle
    /// selected. Acceptance: A pre-reset fetch cannot run at the reset
    /// coordinate, and the next real PHI2 honors the retained prefetch.
    /// Reject early data, reset-to-zero prefetch, and dropped observations.
    /// 2026-11-28, FR-VIC-010 ac-reset-phi1-seeded-ram. Reject a wrong
    /// PHI1 byte at the final sampled gate even when the sprite state agrees.
    /// 2026-11-28, FR-VIC-010 ac-reset-phi2-bus-latch. Reject a PHI2
    /// value carried from the wrong side of the reset boundary.
    /// </summary>
    /// <param name="mode">The original mode test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="prefetch">The original prefetch test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="startMc">The original startMc test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="startData">The original startData test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="startPhi1">The original startPhi1 test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="firstPhi1">The original firstPhi1 test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="firstData">The original firstData test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="dma">The original dma test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="endMc">The original endMc test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="endData">The original endData test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-SNP-003/ac-03, FR-VIC-010/ac-07, FR-VIC-010/ac-reset-phi1-seeded-ram, FR-VIC-010/ac-reset-phi2-bus-latch, TEST-VIC-001/ac-reset-phi1-seeded-ram, TEST-VIC-001/ac-reset-phi2-bus-latch. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("Cold", 0, 0, 0u, 0, 0, 0u, 0, 0, 255u)]
    [InlineData("Warm", 4, 3, 6382179u, 255, 100, 6382691u, 64, 5, 6382847u)]
    [InlineData("PowerCycle", 4, 3, 6382179u, 255, 255, 6422371u, 64, 5, 6422527u)]
    public void Mocks_reject_a_departing_fetch_on_reset(
        string mode, int prefetch, int startMc, uint startData, int startPhi1,
        int firstPhi1, uint firstData, int dma, int endMc, uint endData)
    {
        var resetPhi2 = string.Equals(mode, "Cold", global::System.StringComparison.Ordinal) ? 0 : 0xFF;
        State[] actual =
        [
            new(6, prefetch, startMc, startData, startPhi1, dma, resetPhi2),
            new(7, dma == 0 ? 4 : 3, dma == 0 ? 0 : 4, firstData, firstPhi1, dma),
            new(8, 4, endMc, endData, 0, dma),
            new(9, 4, endMc, endData, 0, dma),
            new(10, 4, endMc, endData, 0, dma)
        ];
        AssertGates(mode, actual);
        Assert.ThrowsAny<XunitException>(() => AssertGates(mode, actual[..^1]));
        Assert.ThrowsAny<XunitException>(() => AssertGates(mode,
            [actual[0], actual[1] with { Mc = actual[1].Mc + 1 }, .. actual[2..]]));
        Assert.ThrowsAny<XunitException>(() => AssertGates(mode,
            [actual[0] with { Prefetch = prefetch ^ 4 }, .. actual[1..]]));
        Assert.ThrowsAny<XunitException>(() => AssertGates(mode,
            [actual[0] with { Phi1 = startPhi1 ^ 0xFF }, .. actual[1..]]));
        Assert.ThrowsAny<XunitException>(() => AssertGates(mode,
            [actual[0] with { Phi2 = resetPhi2 ^ 0xFF }, .. actual[1..]]));
        Assert.ThrowsAny<XunitException>(() => AssertGates(mode,
            [actual[0], actual[1] with { Phi2 = 0 }, .. actual[2..]]));
        Assert.ThrowsAny<XunitException>(() => AssertGates(mode,
            [.. actual[..2], actual[2] with { Data = endData ^ 0x01 }, .. actual[3..]]));
        Assert.ThrowsAny<XunitException>(() => AssertGates(mode,
            [.. actual[..^1], actual[^1] with { Phi1 = 0x02 }]));
        Assert.ThrowsAny<XunitException>(() => AssertGates(mode,
            [actual[1], actual[0], .. actual[2..]]));
    }

    /// <summary>
    /// FR-VIC-010 ac-07 and FR-SNP-003 ac-03.
    /// Use case: Start or reset an actual C64 board and optionally restore
    /// the same in-memory image at the untouched reset gate. Acceptance:
    /// Both boards observe the exact native data, counter and prefetch
    /// sequence on clocks 6 through 10.
    /// 2026-11-28, FR-VIC-010 ac-reset-phi1-seeded-ram. Use VICE seed 1
    /// for both the original board and the restore destination.
    /// 2026-11-28, FR-VIC-010 ac-reset-phi2-bus-latch. Cold starts
    /// with zero PHI2 data, and the first completed VIC-II cycle supplies $FF.
    /// </summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="mode">The original mode test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="restore">The original restore test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-SNP-003/ac-03, FR-VIC-010/ac-07, FR-VIC-010/ac-reset-phi1-seeded-ram, FR-VIC-010/ac-reset-phi2-bus-latch, TEST-VIC-001/ac-reset-phi1-seeded-ram, TEST-VIC-001/ac-reset-phi2-bus-latch. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("c64", "Cold", false)]
    [InlineData("c64", "Cold", true)]
    [InlineData("c64", "Warm", false)]
    [InlineData("c64", "Warm", true)]
    [InlineData("c64", "PowerCycle", false)]
    [InlineData("c64", "PowerCycle", true)]
    [InlineData("c64c", "Cold", false)]
    [InlineData("c64c", "Cold", true)]
    [InlineData("c64c", "Warm", false)]
    [InlineData("c64c", "Warm", true)]
    [InlineData("c64c", "PowerCycle", false)]
    [InlineData("c64c", "PowerCycle", true)]
    public void Board_executes_the_native_first_fetch_after_reset(string model, string mode, bool restore)
    {
        var machine = CreateBoard(model);
        var vic = GetVic(machine);
        machine.Bus.Write(0x07FE, 0x86);
        for (var offset = 0; offset < 9; offset++)
            machine.Bus.Write((ushort)(0x2180 + offset), (byte)(0x61 + offset));
        if (!string.Equals(mode, "Cold", global::System.StringComparison.Ordinal))
        {
            WriteAt(machine, vic, 13, 0xD011, 0);
            WriteAt(machine, vic, 19, 0xD018, 0x14);
            WriteAt(machine, vic, 25, 0xD00D, 16);
            WriteAt(machine, vic, 31, 0xD017, 0x40);
            WriteAt(machine, vic, 35, 0xD015, 0x40);
            machine.Clock.Step(1081 - RasterClock(vic));
            Assert.Equal(3, vic.GetSpriteMc(6));
            Assert.Equal(0x616263u, vic.GetSpriteData(6));
            if (string.Equals(mode, "Warm", global::System.StringComparison.Ordinal))
                machine.WarmReset();
            else
                machine.Reset();
        }
        if (restore)
        {
            var store = new RuntimeSnapshotStore();
            var snapshot = store.Capture(machine);
            machine = CreateBoard(model);
            store.Restore(machine, snapshot);
            vic = GetVic(machine);
        }

        var states = new State[5];
        for (var i = 0; i < states.Length; i++)
        {
            if (i > 0)
                machine.Clock.Step();
            states[i] = new(vic.RasterX, vic.PrefetchCycles, vic.GetSpriteMc(6),
                vic.GetSpriteData(6), vic.LastReadPhi1, vic.CaptureSnapshotState().SpriteDmaActiveMask,
                vic.LastBusPhi2);
        }
        AssertGates(mode, states);
    }

    /// <summary>
    /// 2026-12-16, FR-VIC-010/ac-reset-phi2-bus-latch and TEST-VIC-001/ac-reset-phi2-bus-latch.
    /// Use case: Observe a VIC-II register write, reset, and first closing PHI2 on each PAL model.
    /// Acceptance: Accept the scripted observations and reject a wrong write, premature idle,
    /// wrong retained data, or a latch that fails to close.
    /// </summary>
    /// <param name="model">The PAL profile whose latch observations are scripted.</param>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Mock_chip_reset_rejects_wrong_phi2_latch_observations(string model)
    {
        AssertPhi2LatchRetention(model, written: 0x5A, retained: 0x5A, firstClose: 0xFF);
        Assert.ThrowsAny<XunitException>(() =>
            AssertPhi2LatchRetention(model, written: 0x00, retained: 0x5A, firstClose: 0xFF));
        Assert.ThrowsAny<XunitException>(() =>
            AssertPhi2LatchRetention(model, written: 0x5A, retained: 0xFF, firstClose: 0xFF));
        Assert.ThrowsAny<XunitException>(() =>
            AssertPhi2LatchRetention(model, written: 0x5A, retained: 0xA5, firstClose: 0xFF));
        Assert.ThrowsAny<XunitException>(() =>
            AssertPhi2LatchRetention(model, written: 0x5A, retained: 0x5A, firstClose: 0x5A));
    }

    /// <summary>
    /// 2026-11-28, FR-VIC-010 and TEST-VIC-001 ac-reset-phi2-bus-latch.
    /// Use case: Write the VIC-II latch before a chip reset.
    /// Acceptance: The reset retains the written value. The next closing PHI2 restores the VICE idle value.
    /// 2026-12-16, FR-VIC-010/ac-reset-phi2-bus-latch and TEST-VIC-001/ac-reset-phi2-bus-latch.
    /// Captures the register write, reset, and first close for the assertion shared with the scripted cases.
    /// </summary>
    /// <param name="model">The PAL profile whose physical VIC-II latch is sampled.</param>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Chip_reset_preserves_written_phi2_latch_until_cycle_closes(string model)
    {
        var machine = CreateBoard(model);
        var vic = GetVic(machine);
        vic.Write(0xD020, 0x5A);
        var written = vic.LastBusPhi2;
        vic.Reset();
        var retained = vic.LastBusPhi2;

        machine.Clock.Step();
        AssertPhi2LatchRetention(model, written, retained, vic.LastBusPhi2);
    }

    /// <summary>
    /// 2026-12-16, FR-VIC-010/ac-reset-phi2-bus-latch and TEST-VIC-001/ac-reset-phi2-bus-latch.
    /// Checks the exact PHI2 latch byte at each boundary using the same expectations for both providers.
    /// </summary>
    private static void AssertPhi2LatchRetention(string model, byte written, byte retained, byte firstClose)
    {
        Assert.True(written == 0x5A && retained == 0x5A && firstClose == 0xFF,
            $"{model} PHI2 latch (write, reset, first close): expected $5A, $5A, $FF; " +
            $"observed ${written:X2}, ${retained:X2}, ${firstClose:X2}.");
    }

    /// <summary>
    /// 2026-11-28, FR-VIC-010 ac-reset-phi1-seeded-ram. Bind RAM contents
    /// to the retained observer command's <c>-seed 1</c> for this comparison.
    /// </summary>
    private static IMachine CreateBoard(string model)
    {
        var profile = C64MachineProfiles.Resolve(model);
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        var descriptor = new C64Descriptor(profile with
        {
            CoreDefinition = core with { StartupRandomSeed = NativeStartupSeed }
        });
        var machine = MachineTestFactory.CreateC64Machine(descriptor);
        machine.Clock.Unregister(Assert.IsAssignableFrom<IClockedDevice>(machine.Devices.GetByRole(DeviceRole.Cpu)));
        return machine;
    }

    private static Mos6569 GetVic(IMachine machine) =>
        Assert.IsAssignableFrom<Mos6569>(machine.Devices.GetByRole(DeviceRole.VideoChip));

    private static void WriteAt(IMachine machine, Mos6569 vic, int gate, ushort address, byte value)
    {
        machine.Clock.Step(gate - RasterClock(vic));
        machine.Bus.Write(address, value);
    }

    private static int RasterClock(Mos6569 vic) => vic.CurrentRasterLine * vic.CyclesPerLine + vic.RasterX;

    private static void AssertGates(string mode, State[] actual) => Assert.Equal(Expected(mode), actual);
}
