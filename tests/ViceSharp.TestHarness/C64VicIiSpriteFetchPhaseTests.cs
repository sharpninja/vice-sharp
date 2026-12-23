using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-25, FR-VIC-010 ac-01/ac-02/ac-07 and FR-SNP-003 ac-03.
/// Pins the three sprite fetch observations to their actual x64sc
/// closing gates on both PAL VIC-II revisions.
/// </summary>
/// <remarks>2026-12-12, FR-SNP-003 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64VicIiSpriteFetchPhaseTests
{
    private static readonly byte[] IdleBytes = [0x00, 0x10];

    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Observation(long Clock, byte? Phi1, byte Pointer, byte Mc, uint Data);

    /// <summary>2026-12-22, FR-VIC-010/ac-sprite-idle-fetch-ram. Pinned viciisc/vicii-fetch.c merges the inactive $3FFF read into the middle lane without advancing the counter.</summary>
    private static Observation[] Expected(int sprite, byte idleByte)
    {
        // Pinned x64sc observed sprite 0 at source gates 1065/1066/1067.
        // Each following sprite has its own two-slot pair and unique bytes.
        var pointerGate = 1065 + sprite * 2;
        var pointer = (byte)(0x80 + sprite);
        var pattern = (uint)(sprite * 0x101010 + 0x010203);
        return
        [
            new(pointerGate, pointer, pointer, 0, 0xFF00FF | ((uint)idleByte << 8)),
            new(pointerGate + 1, (byte)(pattern >> 8), pointer, 2, (pattern & 0xFFFF00) | 0xFF),
            new(pointerGate + 2, null, pointer, 3, pattern)
        ];
    }

    /// <summary>
    /// FR-VIC-010 ac-02/ac-07. Use case: The pointer arrives on PHI1 and
    /// the final data byte arrives on a later PHI2. Acceptance: Each stage
    /// distinguishes the pointer, byte lane and memory counter at its
    /// own gate. Captured rows accept the correct mock and reject early
    /// fetches, wrong bytes and reordered or omitted gates.
    /// 2026-12-22, FR-VIC-010/ac-sprite-idle-fetch-ram: discriminate the two
    /// explicit idle RAM values independently of the active data bytes.
    /// </summary>
    [Theory]
    [InlineData(0, 1065, 0x80, 0x02, 0x0102FFu, 0x010203u)]
    [InlineData(1, 1067, 0x81, 0x12, 0x1112FFu, 0x111213u)]
    [InlineData(2, 1069, 0x82, 0x22, 0x2122FFu, 0x212223u)]
    [InlineData(3, 1071, 0x83, 0x32, 0x3132FFu, 0x313233u)]
    [InlineData(4, 1073, 0x84, 0x42, 0x4142FFu, 0x414243u)]
    [InlineData(5, 1075, 0x85, 0x52, 0x5152FFu, 0x515253u)]
    [InlineData(6, 1077, 0x86, 0x62, 0x6162FFu, 0x616263u)]
    [InlineData(7, 1079, 0x87, 0x72, 0x7172FFu, 0x717273u)]
    public void Mocks_reject_early_and_incomplete_sprite_data(
        int sprite, long pointerGate, byte pointer, byte middle, uint partial, uint complete)
    {
        Observation[] actual =
        [
            new(pointerGate, pointer, pointer, 0, 0xFF00FF),
            new(pointerGate + 1, middle, pointer, 2, partial),
            new(pointerGate + 2, null, pointer, 3, complete)
        ];
        AssertStages(sprite, actual);
        Assert.ThrowsAny<XunitException>(() => AssertStages(sprite, actual[..2]));
        Assert.ThrowsAny<XunitException>(() => AssertStages(sprite, [actual[1], actual[0], actual[2]]));
        Assert.ThrowsAny<XunitException>(() => AssertStages(sprite,
            [actual[0] with { Mc = 1 }, actual[1], actual[2]]));
        Assert.ThrowsAny<XunitException>(() => AssertStages(sprite,
            [actual[0], actual[1] with { Mc = 3, Data = complete }, actual[2]]));
        Assert.ThrowsAny<XunitException>(() => AssertStages(sprite,
            [actual[0] with { Phi1 = 0xFF }, actual[1], actual[2]]));
        Assert.ThrowsAny<XunitException>(() => AssertStages(sprite,
            [actual[0], actual[1], actual[2] with { Data = partial }]));
        Observation[] nonzeroIdle = [actual[0] with { Data = 0xFF10FF }, actual[1], actual[2]];
        AssertStages(sprite, nonzeroIdle, idleByte: 0x10);
        Assert.ThrowsAny<XunitException>(() => AssertStages(sprite, actual, idleByte: 0x10));
        Assert.ThrowsAny<XunitException>(() => AssertStages(sprite, nonzeroIdle));
    }

    /// <summary>
    /// FR-VIC-010 ac-02/ac-07. Use case: All eight enabled sprites fetch
    /// across the end of a raster line. Acceptance: Each observation of
    /// the actual board matches the native pointer and three data lanes,
    /// with the proper intermediate memory counter on both PAL models.
    /// 2026-12-22, FR-VIC-010/ac-sprite-idle-fetch-ram. Supply both idle bytes explicitly.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Real_board_fetches_data_on_its_native_phase(string model)
    {
        foreach (var idleByte in IdleBytes)
        {
            var (machine, vic) = CreateBoard(model, idleByte);
            for (var sprite = 0; sprite < 8; sprite++)
            {
                AdvanceTo(machine, vic, 1065 + sprite * 2);
                AssertStages(sprite, ReadStages(machine, vic, sprite), idleByte);
            }
        }
    }

    /// <summary>
    /// FR-VIC-010 ac-07 and FR-SNP-003 ac-03. Use case: Restore between
    /// the pointer and the first data byte. Acceptance: The restored
    /// execution resumes the same three native stages exactly once.
    /// 2026-12-22, FR-VIC-010/ac-sprite-idle-fetch-ram. Restore onto a
    /// board with the opposite idle byte before checking the retained latch.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Typed_restore_keeps_the_pending_sprite_fetch(string model)
    {
        foreach (var idleByte in IdleBytes)
        {
            var (source, sourceVic) = CreateBoard(model, idleByte);
            AdvanceTo(source, sourceVic, 1065);
            var store = new RuntimeSnapshotStore();
            var snapshot = store.Capture(source);
            var (destination, destinationVic) = CreateBoard(model, (byte)(idleByte ^ 0x10));
            store.Restore(destination, snapshot);
            AssertStages(0, ReadStages(destination, destinationVic, 0), idleByte);
        }
    }

    /// <summary>2026-12-22, FR-VIC-010/ac-sprite-idle-fetch-ram. Use the same expected latches and counters for mock, live and restored observations.</summary>
    private static void AssertStages(int sprite, Observation[] actual, byte idleByte = 0) =>
        Assert.Equal(Expected(sprite, idleByte), actual);

    /// <summary>2026-12-22, FR-VIC-010/ac-sprite-idle-fetch-ram. Initialize the idle-read source independently of VICE's warm-up RAM bit flips.</summary>
    private static (IMachine Machine, Mos6569 Vic) CreateBoard(string model, byte idleByte)
    {
        var machine = MachineTestFactory.CreateC64Machine(model);
        machine.Clock.Unregister(Assert.IsAssignableFrom<IClockedDevice>(machine.Devices.GetByRole(DeviceRole.Cpu)));
        machine.Bus.Write(0x3FFF, idleByte);
        var vic = Assert.IsAssignableFrom<Mos6569>(machine.Devices.GetByRole(DeviceRole.VideoChip));
        for (var sprite = 0; sprite < 8; sprite++)
        {
            machine.Bus.Write((ushort)(0x07F8 + sprite), (byte)(0x80 + sprite));
            for (var offset = 0; offset < 64; offset++)
                machine.Bus.Write((ushort)(0x2000 + sprite * 64 + offset), (byte)(sprite * 16 + offset % 16 + 1));
        }
        WriteAt(machine, vic, 13, 0xD011, 0);
        WriteAt(machine, vic, 17, 0xD015, 0);
        WriteAt(machine, vic, 21, 0xD017, 0);
        WriteAt(machine, vic, 27, 0xD018, 0x14);
        for (var sprite = 0; sprite < 8; sprite++)
            WriteAt(machine, vic, 33 + sprite * 4, (ushort)(0xD001 + sprite * 2), 16);
        WriteAt(machine, vic, 67, 0xD015, 0xFF);
        return (machine, vic);
    }

    private static void WriteAt(IMachine machine, Mos6569 vic, long gate, ushort address, byte value)
    {
        AdvanceTo(machine, vic, gate);
        machine.Bus.Write(address, value);
    }

    private static void AdvanceTo(IMachine machine, Mos6569 vic, long gate) =>
        machine.Clock.Step(gate - RasterClock(vic));

    private static long RasterClock(Mos6569 vic) =>
        (long)vic.CurrentRasterLine * vic.CyclesPerLine + vic.RasterX;

    private static Observation[] ReadStages(IMachine machine, Mos6569 vic, int sprite)
    {
        var result = new Observation[3];
        for (var stage = 0; stage < result.Length; stage++)
        {
            if (stage > 0)
                machine.Clock.Step();
            var state = vic.CaptureSprites()[sprite];
            result[stage] = new(RasterClock(vic), stage < 2 ? vic.LastReadPhi1 : null,
                state.Pointer, state.Mc, state.Data);
        }
        return result;
    }
}
