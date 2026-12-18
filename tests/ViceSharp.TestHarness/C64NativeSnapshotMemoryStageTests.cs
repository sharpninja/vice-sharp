using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Pla;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order and TEST-SNP-002.
/// Witness C64, GLUE and MEMHACKS state before the next native reader stage.
/// </summary>
/// <remarks>
/// The independent detached fixture follows pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075:
/// c64/c64-snapshot.c:121-132, c64/c64memsnapshot.c:266-312,
/// c64/c64gluelogic.c:60-62,223-244 and c64/c64-memory-hacks.c:238-255.
/// </remarks>
public sealed class C64NativeSnapshotMemoryStageTests
{
    private const ulong SavedClock = 400;
    private const ushort RamProbe = 0x1200;

    private sealed record C64State(byte RamZero, byte RamOne, byte Ram, byte Direction, byte Data,
        byte Basic, byte Kernal, byte Character);

    private sealed record GlueState(byte Kind, int OldBank, bool Armed, long? AlarmClock);

    private sealed record StageReadout(string Stage, C64State? C64 = null, GlueState? Glue = null,
        byte? MappedRam = null, byte? PhysicalRam = null, byte? ExpansionRegister = null,
        byte? Kernal = null, bool? AlarmArmed = null);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order and TEST-SNP-002.
    /// Use case: Validate scripted C64, GLUE and memory-expansion boundary readouts.
    /// Acceptance: Accept the scripted installation and reject stale values at each boundary even when
    /// the notifications and the following stage's observations remain correct.
    /// </summary>
    [Fact]
    public void Scripted_memory_stage_readouts_reject_delayed_effects()
    {
        var installedC64 = new C64State(0xA1, 0xB2, 0x42, 0x2F, 0x37, 0x51, 0x62, 0x73);
        StageReadout[] scripted =
        [
            new("MAINCPU", Kernal: 0xE2),
            new("C64", C64: installedC64),
            new("CIA1", C64: installedC64),
            new("VIC-II", AlarmArmed: false),
            new("GLUE", Glue: new(1, 2, true, 401), MappedRam: 0x42, PhysicalRam: 0x42),
            new("MEMHACKS", MappedRam: 0xA0, PhysicalRam: 0x42, ExpansionRegister: 0x80),
            new("TAPEPORT", MappedRam: 0xA0, PhysicalRam: 0x42, ExpansionRegister: 0x80)
        ];
        AssertStageReadouts(scripted);

        Reject(new("C64", C64: installedC64 with { Ram = 0, Direction = 0, Data = 0 }));
        Reject(new("C64", C64: installedC64 with { Basic = 0xE1, Kernal = 0xE2, Character = 0xE3 }));
        Reject(new("GLUE", Glue: new(1, 2, false, null), MappedRam: 0x42, PhysicalRam: 0x42));
        Reject(new("MEMHACKS", MappedRam: 0x42, PhysicalRam: 0x42));
        Reject(new("MEMHACKS", MappedRam: 0xA0, PhysicalRam: 0xA0, ExpansionRegister: 0x80));

        void Reject(StageReadout delayed)
        {
            var observed = scripted.Select(row => string.Equals(row.Stage, delayed.Stage, StringComparison.Ordinal) ? delayed : row).ToArray();
            Assert.ThrowsAny<XunitException>(() => AssertStageReadouts(observed));
        }
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order and TEST-SNP-002.
    /// Use case: Bind the scripted readouts to the actual staged C64 restore on each PAL VIC-II model.
    /// Acceptance: C64 RAM and ROM, GLUE and the memory expansion are visible at their respective stage notifications.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public void Bridge_installs_memory_stage_effects_before_the_next_stage(string model)
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var pla = Assert.IsType<Mos906114>(board.Devices.GetByRole(DeviceRole.Pla));
        memory.RestoreNativeRomImages(CreateRomImages(0xE1, 0xE2, 0xE3));

        List<StageReadout> observed = [];
        C64ViceSnapshotStateBridge.Apply(board, CreateDetachedState(),
            preserveDestinationPowerContext: true, onModuleApplied: Observe);
        AssertStageReadouts([.. observed]);

        void Observe(string stage)
        {
            switch (stage)
            {
                case "MAINCPU":
                    observed.Add(new(stage, Kernal: memory.Peek(0xE000)));
                    break;
                case "C64":
                case "CIA1":
                    observed.Add(new(stage, C64: new(memory.Span[0], memory.Span[1], memory.Span[RamProbe],
                        pla.DataDirection, pla.DataRegister, memory.Peek(0xA000), memory.Peek(0xE000),
                        memory.CaptureNativeRomImages().Character[0])));
                    break;
                case "VIC-II":
                    observed.Add(new(stage, AlarmArmed: memory.CaptureVicBanks().Armed));
                    break;
                case "GLUE":
                    var banks = memory.CaptureVicBanks();
                    observed.Add(new(stage, Glue: new(banks.Kind, banks.OldBank, banks.Armed, banks.AlarmClock),
                        MappedRam: memory.Peek(RamProbe), PhysicalRam: memory.Span[RamProbe]));
                    break;
                case "MEMHACKS":
                case "TAPEPORT":
                    observed.Add(new(stage, MappedRam: memory.Peek(RamProbe), PhysicalRam: memory.Span[RamProbe],
                        ExpansionRegister: memory.Peek(0xD0FF)));
                    break;
            }
        }
    }

    /// <summary>Compare installed state at the callbacks without deriving expected values from the receiver.</summary>
    private static void AssertStageReadouts(StageReadout[] observed)
    {
        var c64 = new C64State(0xA1, 0xB2, 0x42, 0x2F, 0x37, 0x51, 0x62, 0x73);
        StageReadout[] expected =
        [
            new("MAINCPU", Kernal: 0xE2),
            new("C64", C64: c64),
            new("CIA1", C64: c64),
            new("VIC-II", AlarmArmed: false),
            new("GLUE", Glue: new(1, 2, true, (long)SavedClock + 1), MappedRam: 0x42, PhysicalRam: 0x42),
            new("MEMHACKS", MappedRam: 0xA0, PhysicalRam: 0x42, ExpansionRegister: 0x80),
            new("TAPEPORT", MappedRam: 0xA0, PhysicalRam: 0x42, ExpansionRegister: 0x80)
        ];
        Assert.Equal(expected, observed);
    }

    /// <summary>Script saved RAM, PLA and ROM data, a custom GLUE alarm and an enabled Plus60K mapping.</summary>
    private static C64ViceSnapshotStateBridge.State CreateDetachedState()
    {
        var ram = new byte[0x10000];
        ram[0] = 0xA1;
        ram[1] = 0xB2;
        ram[RamProbe] = 0x42;
        var expansionRam = new byte[0xF000];
        expansionRam[0x0200] = 0xA0;
        var expansion = new C64NativeMemoryExpansion(C64MemoryExpansionKind.Plus60K, 0xD040,
            1, 0, 0, 0, 0, false, -1, -1, [], [], ImmutableArray.CreateRange(expansionRam));

        var pixels = ImmutableArray.CreateRange(new byte[40]);
        var video = new C64NativeVicContinuation(4, 17, false, false, true,
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, pixels, pixels);
        var devices = new C64NativeSnapshotDevices(video, [SavedClock, SavedClock, SavedClock, SavedClock],
            [0, 0, 0, 0], 0, 0, ImmutableArray.CreateRange(new byte[1024]), MemoryExpansion: expansion);
        var cpu = new MachineState { PC = 0x8000, P = 0x24, S = 0xFD, Cycle = (long)SavedClock };
        var port = new NativeCpuPipelineState { Clk = SavedClock, PportDir = 0x2F, PportData = 0x37 };
        return new(cpu, port, 4, 17, false, true, ImmutableArray.CreateRange(new byte[64]),
            default, default, ImmutableArray.CreateRange(ram), devices, Glue: new(1, 2, true),
            Rom: CreateRomImages(0x51, 0x62, 0x73));
    }

    /// <summary>Provide distinguishable image bytes at the three ROM readout offsets.</summary>
    private static NativeBoardRomImages CreateRomImages(byte basic, byte kernal, byte character)
    {
        const int romSize = NativeBoardRomImages.BasicAndKernalSize;
        var images = new byte[NativeBoardRomImages.ImageSize];
        images[0] = kernal;
        images[romSize] = basic;
        images[2 * romSize] = character;
        return NativeBoardRomImages.Detach(images);
    }
}
