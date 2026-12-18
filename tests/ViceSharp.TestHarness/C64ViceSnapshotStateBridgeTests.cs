using System.Buffers.Binary;
using NSubstitute;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-03.
/// Pin C64MEM's separate CPU port latches and physical RAM fields
/// and reject incomplete exports before modifying the running board.
/// </summary>
public sealed class C64ViceSnapshotStateBridgeTests
{
    /// <summary>
    /// TR-LOCKSTEP-VSF-001 and FR-MOS6510-PORT-001.
    /// Use case: Native board restores independent processor port charge.2026-11-28, ac-c64-native-port-charge. Exercise stock-loaded history, deadline and unmanaged RAM through the real C64 port.</summary>
    /// Acceptance:
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-port-charge). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData("c64", ViceMachineModel.C64Pal)]
    [InlineData("c64c", ViceMachineModel.C64CPal)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_board_restores_independent_processor_port_charge(string profile, ViceMachineModel model)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", $"active-sid-{profile}.vsf");
        byte[] snapshot = await File.ReadAllBytesAsync(path, cancellation);
        var validator = new ViceVsfEnvelopeValidator();
        var manifest = new ViceSnapshotManifest(ViceMachineKind.C64Sc, []);
        var envelope = validator.Validate(snapshot, ViceMachineKind.C64Sc, manifest);
        var module = Assert.Single(envelope.Modules, entry => string.Equals(entry.Name, "C64MEM", StringComparison.Ordinal));
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        int start = module.Offset + header;
        const int tail = 4 + 0x10000;
        snapshot[start] = 7; // PLA latches BASIC/KERNAL and I/O visible.
        snapshot[start + 1] = 7; // Both native charge pins remain inputs.
        snapshot[start + tail] = 0x27;
        int savedClock = checked((int)BinaryPrimitives.ReadUInt64LittleEndian(snapshot.AsSpan(
            Assert.Single(envelope.Modules, entry => string.Equals(entry.Name, "MAINCPU", StringComparison.Ordinal)).Offset + header)));
        BinaryPrimitives.WriteInt32LittleEndian(snapshot.AsSpan(start + tail + 3), savedClock + 2);
        BinaryPrimitives.WriteInt32LittleEndian(snapshot.AsSpan(start + tail + 7), unchecked((int)0x80000000u));
        snapshot[start + tail + 11] = 0x40;
        snapshot[start + tail + 12] = 0x80;
        snapshot[start + tail + 13] = 1;
        snapshot[start + tail + 14] = 1;
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), validator);
        var source = await reader.ReadReadyAsync(reader.Prepare(snapshot, manifest), model, cancellation);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var charge = Assert.IsType<C64ProcessorPortCharge>(memory.ProcessorPortCharge);
        var originalPins = charge.Capture();
        var originalState = board.GetState();
        var previous = new C64NativeSnapshotRollback(board);
        var clock = Assert.IsType<SystemClock>(board.Clock);

        C64ViceSnapshotStateBridge.Apply(board, source);
        AssertRestoredPortCharge(source, memory, charge, clock, board, savedClock);
        previous.Restore();
        Assert.Equal(originalPins, charge.Capture());
        Assert.Equal(originalState, board.GetState());
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. The distinct written latches and hidden RAM bytes.</summary>
    private sealed record PortState(byte Direction, byte Data, byte RamZero, byte RamOne);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Native load-boundary values used by the C64 adapter.</summary>
    private sealed record ReadyState(long Clock, ushort Pc, byte A, byte X, byte Y, byte Sp, uint LastOpcode,
        PortState Port, ushort Raster, byte RasterCycle, byte VicPrefetch, CiaTimer[] Timers, string RamSha256,
        string ColorRamSha256);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Distinguish the saved counters, latches and timer pipelines.</summary>
    private sealed record CiaTimer(int Unit, ushort CounterA, ushort LatchA, ushort StateA,
        ushort CounterB, ushort LatchB, ushort StateB, byte Flags);

    private sealed record BoardTransfer(PortState Port, MachineState Cpu, ushort RasterLine,
        byte RasterCycle, bool AllowBadLines, bool IdleState, byte[] VicRegisters, byte[] PhysicalRam,
        CiaSnapshotState Cia1, CiaSnapshotState Cia2);

    /// <summary>
    /// Use case: Existing field set mock rejects omitted and conflated values.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-physical-ram-and-port-latches.
    /// Verify the same field-by-field assertion will reject a corrupt
    /// transfer of the READY boundary values and patterned raw RAM.
    /// </summary>
    [Fact]
    public void Existing_field_set_mock_rejects_omitted_and_conflated_values()
    {
        var good = PinnedTransfer();
        AssertTransfer(good);
        Reject(good with { Port = good.Port with { RamZero = good.Port.Direction } });
        Reject(good with { Port = good.Port with { Data = 0x37 } });
        Reject(good with { Cpu = new MachineState { PC = 0x576a } });
        Reject(good with { RasterCycle = 4 });
        Reject(good with { AllowBadLines = false });
        Reject(good with { IdleState = true });
        var wrongRegisters = (byte[])good.VicRegisters.Clone();
        wrongRegisters[0x11] ^= 0x10;
        Reject(good with { VicRegisters = wrongRegisters });
        var wrongRam = (byte[])good.PhysicalRam.Clone();
        wrongRam[0xa000] ^= 1;
        Reject(good with { PhysicalRam = wrongRam });
        Reject(good with { Cia1 = good.Cia2, Cia2 = good.Cia1 });
        Reject(good with { Cia1 = good.Cia1 with { TimerALatch = good.Cia1.TimerACounter } });

        static void Reject(BoardTransfer wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertTransfer(wrong));
    }

    /// <summary>
    /// Use case: Exports The Existing Stage Managed From Native Field Set.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-physical-ram-and-port-latches.
    /// Run the shared adapter on a clocked C64 with a scripted native provider.
    /// Assert the resulting raw RAM, written port latches, CPU, VIC, and CIA banks.
    /// </summary>
    [Fact]
    public void ExportsTheExistingStageManagedFromNativeFieldSet()
    {
        var fixture = PinnedTransfer();
        var machine = C64ViceStartupTests.CreateMachine("c64c", 1);
        var native = Substitute.For<IViceNative>();
        native.GetState().Returns(fixture.Cpu);
        native.GetCpuPipelineState().Returns(new NativeCpuPipelineState
        {
            PportDir = fixture.Port.Direction,
            PportData = fixture.Port.Data,
            PportDataRead = 0x37
        });
        native.GetVicState().Returns(new NativeVicState
        {
            Registers = fixture.VicRegisters,
            RasterLine = fixture.RasterLine,
            RasterCycle = fixture.RasterCycle,
            AllowBadLines = 1
        });
        native.GetCiaState(0).Returns(NativeTimerState(fixture.Cia1));
        native.GetCiaState(1).Returns(NativeTimerState(fixture.Cia2));
        native.PeekRam(Arg.Any<ushort>()).Returns(call => fixture.PhysicalRam[call.Arg<ushort>()]);

        LockstepValidator.StageManagedFromNative(machine, native);

        var port = Assert.IsType<Mos906114>(machine.Devices.GetByRole(DeviceRole.Pla));
        var ram = Assert.IsAssignableFrom<IMemory>(machine.Devices.GetByRole(DeviceRole.SystemRam)).Span.ToArray();
        var vic = Assert.IsType<Mos8565>(machine.Devices.GetByRole(DeviceRole.VideoChip)).CaptureSnapshotState();
        var cia1 = Assert.IsType<Mos6526>(machine.Devices.GetByRole(DeviceRole.Cia1)).CaptureSnapshotState();
        var cia2 = Assert.IsType<Mos6526>(machine.Devices.GetByRole(DeviceRole.Cia2)).CaptureSnapshotState();
        AssertTransfer(new(new(port.DataDirection, port.DataRegister, ram[0], ram[1]), machine.GetState(),
            vic.RasterLine, vic.InLineCycle, vic.AllowBadLines, vic.IdleState, vic.Registers, ram, cia1, cia2));
        native.Received(65536).PeekRam(Arg.Any<ushort>());
    }

    /// <summary>
    /// Use case: Validates Before Managed Mutation.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Reject an incomplete native
    /// export before mutating the live board memory, 6510 port, or clock.
    /// </summary>
    [Fact]
    public void ValidatesBeforeManagedMutation()
    {
        var machine = C64ViceStartupTests.CreateMachine("c64c", 1);
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        var memory = Assert.IsAssignableFrom<IMemory>(machine.Devices.GetByRole(DeviceRole.SystemRam));
        var port = Assert.IsType<Mos906114>(machine.Devices.GetByRole(DeviceRole.Pla));
        clock.Step(8);
        var before = CapturePort();
        var state = machine.GetState();
        byte[] beforeRam = memory.Span.ToArray();
        var native = Substitute.For<IViceNative>();
        native.GetVicState().Returns(new NativeVicState { Registers = new byte[63] });

        var error = Assert.Throws<ViceSnapshotCompatibilityException>(() => LockstepValidator.StageManagedFromNative(machine, native));
        Assert.Equal(ViceSnapshotErrorCode.StateExportFailed, error.Code);
        var after = machine.GetState();
        AssertEqualLiveState(before, CapturePort(), state.PC, after.PC, state.Cycle, after.Cycle);
        Assert.Equal(beforeRam, memory.Span.ToArray());
        native.DidNotReceive().PeekRam(Arg.Any<ushort>());

        PortState CapturePort() => new(port.DataDirection, port.DataRegister, memory.Span[0], memory.Span[1]);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Return the pinned CIA fields through the native API shape.</summary>
    private static NativeCiaState NativeTimerState(CiaSnapshotState source) => new()
    {
        PortA = source.PortA,
        PortB = source.PortB,
        DdrA = source.DdrA,
        DdrB = source.DdrB,
        TimerA = source.TimerACounter,
        TimerALatch = source.TimerALatch,
        TimerB = source.TimerBCounter,
        TimerBLatch = source.TimerBLatch,
        Cra = source.Cra,
        Crb = source.Crb,
        InterruptFlags = source.InterruptFlags,
        IrqMask = source.IrqMask
    };

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-physical-ram-and-port-latches.
    /// The READY registers, port and timer values come from the pinned observer.
    /// Patterned raw RAM exercises the transfer at every 16-bit address.
    /// </summary>
    private static BoardTransfer PinnedTransfer()
    {
        var ram = new byte[65536];
        for (int address = 0; address < ram.Length; address++)
            ram[address] = (byte)(address ^ (address >> 8));
        ram[0] = 0x30;
        ram[1] = 0;
        var vic = Convert.FromHexString("E84A000000000000626CB2B9ADB9A7B9001BFB000000080018000100E000000000000C0F0308010C0C0E0E010707070000000000000000000000000000000000");
        return new(new PortState(0x2f, 0xe7, 0x30, 0),
            new MachineState { A = 0xc2, X = 2, Y = 0, S = 0xfa, P = 0xa0, PC = 0x5769 },
            225, 3, true, false, vic, ram,
            new(0xf1, 0, 0xff, 0, 13055, 16421, 1279, 1279, 1, 8, 1, 0),
            new(0x97, 0, 0x3f, 0, 65535, 65535, 65535, 65535, 8, 8, 0, 0));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Compare the exact initial C64 staging field set.</summary>
    private static void AssertTransfer(BoardTransfer actual)
    {
        var expected = PinnedTransfer();
        var cpu = actual.Cpu;
        AssertReadyPort(actual.Port);
        Assert.Equal((expected.Cpu.PC, expected.Cpu.A, expected.Cpu.X, expected.Cpu.Y, expected.Cpu.S, expected.Cpu.P),
            (cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P));
        Assert.Equal((expected.RasterLine, expected.RasterCycle, expected.AllowBadLines, expected.IdleState),
            (actual.RasterLine, actual.RasterCycle, actual.AllowBadLines, actual.IdleState));
        Assert.Equal(expected.VicRegisters, actual.VicRegisters);
        Assert.Equal(expected.PhysicalRam, actual.PhysicalRam);
        Assert.Equal(expected.Cia1, actual.Cia1);
        Assert.Equal(expected.Cia2, actual.Cia2);
    }

    /// <summary>
    /// Use case: Restored state export mock rejects incomplete or wrong device state.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and TEST-VICE-001 ac-04.
    /// Prove the READY export assertions reject dropped pipeline state,
    /// swapped CIA ownership, mixed-up counters and damaged memory evidence.
    /// Expected values come from the pinned x64sc load-boundary debugger readout.
    /// </summary>
    [Fact]
    public void Restored_state_export_mock_rejects_incomplete_or_wrong_device_state()
    {
        var good = new ReadyState(109163946, 0x5769, 0xc2, 2, 0, 0xfa, 0xcd,
            new(0x2f, 0xe7, 0x30, 0), 225, 3, 4,
            [new(1, 13055, 16421, 2147, 1279, 1279, 4392, 1),
             new(2, 65535, 65535, 4392, 65535, 65535, 4392, 0)],
            "F9412A5D2F25025312F47739BFC65D8747FAB2D58D1F4B3B3385818A1B2F5383",
            "4BA8E561539FC86B94F250EB27985572653276FAC31581E15C8FDF08DD83E8B4");
        Compare(good);
        Reject(good with { Clock = good.Clock + 1 });
        Reject(good with { Pc = 0x576b });
        Reject(good with { LastOpcode = 0 });
        Reject(good with { VicPrefetch = 0 });
        Reject(good with { Timers = [good.Timers[1], good.Timers[0]] });
        Reject(good with { Timers = [good.Timers[0]] });
        Reject(good with { Timers = [good.Timers[0] with { CounterA = 16421 }, good.Timers[1]] });
        Reject(good with { Timers = [good.Timers[0] with { StateA = 0 }, good.Timers[1]] });
        Reject(good with { ColorRamSha256 = good.RamSha256 });
        Reject(good with { Port = good.Port with { RamZero = good.Port.Direction } });

        static void Compare(ReadyState observation)
        {
            var requests = new Queue<long>([109163946]);
            AssertReadyState(ReadRestoredState(109163946));
            Assert.Empty(requests);

            ReadyState ReadRestoredState(long clock)
            {
                Assert.Equal(requests.Dequeue(), clock);
                return observation;
            }
        }

        static void Reject(ReadyState candidate) =>
            Assert.ThrowsAny<XunitException>(() => Compare(candidate));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Check observed native state before binding the managed adapter.</summary>
    private static void AssertReadyState(ReadyState state)
    {
        Assert.Equal((109163946L, (ushort)0x5769, (byte)0xc2, (byte)2, (byte)0, (byte)0xfa, 0xcdu),
            (state.Clock, state.Pc, state.A, state.X, state.Y, state.Sp, state.LastOpcode));
        AssertReadyPort(state.Port);
        Assert.Equal((225, 3, 4), ((int)state.Raster, (int)state.RasterCycle, (int)state.VicPrefetch));
        Assert.Collection(state.Timers,
            timer => Assert.Equal(new CiaTimer(1, 13055, 16421, 2147, 1279, 1279, 4392, 1), timer),
            timer => Assert.Equal(new CiaTimer(2, 65535, 65535, 4392, 65535, 65535, 4392, 0), timer));
        Assert.Equal("F9412A5D2F25025312F47739BFC65D8747FAB2D58D1F4B3B3385818A1B2F5383", state.RamSha256);
        Assert.Equal("4BA8E561539FC86B94F250EB27985572653276FAC31581E15C8FDF08DD83E8B4", state.ColorRamSha256);
    }

    /// <summary>
    /// Use case: Saved ram and port assertions reject conflated fields and swapped latches.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Prove the assertions distinguish each saved field.
    /// </summary>
    [Fact]
    public void Saved_ram_and_port_assertions_reject_conflated_fields_and_swapped_latches()
    {
        // READY, C64MEM module 0.1, bytes 193,194 and 197,198 of the
        // pinned image. VICE c64memsnapshot.c:216-224 saves data, DDR,
        // the cartridge lines and then the physical RAM separately.
        var export = new PortState(47, 231, 48, 0);
        AssertReadyPort(export);
        Reject(export with { RamZero = export.Direction, RamOne = export.Data });
        Reject(export with { RamZero = 0xff, RamOne = 0xff });
        Reject(export with { Direction = export.Data, Data = export.Direction });
        Reject(export with { Data = 0 });

        static void Reject(PortState wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertReadyPort(wrong));
    }

    /// <summary>
    /// Use case: Preflight assertions reject partial managed mutation.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Prove the preflight checks reject destructive partial staging.
    /// </summary>
    [Fact]
    public void Preflight_assertions_reject_partial_managed_mutation()
    {
        var before = new PortState(0x07, 0x37, 0xa1, 0xb2);
        AssertEqualLiveState(before, before, 0x2345, 0x2345, 8, 8);
        Assert.ThrowsAny<XunitException>(() => AssertEqualLiveState(before, before with { RamZero = 0 },
            0x2345, 0x2345, 8, 8));
        Assert.ThrowsAny<XunitException>(() => AssertEqualLiveState(before, before,
            0x2345, 0x5769, 8, 8));
        Assert.ThrowsAny<XunitException>(() => AssertEqualLiveState(before, before,
            0x2345, 0x2345, 8, 0));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Assert the source READY C64MEM latch and RAM values.</summary>
    private static void AssertReadyPort(PortState state) =>
        Assert.Equal(new PortState(0x2f, 0xe7, 0x30, 0x00), state);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Check visible state and clock after a rejected export.</summary>
    private static void AssertEqualLiveState(PortState before, PortState after,
        ushort beforePc, ushort afterPc, long beforeClock, long afterClock)
    {
        Assert.Equal(before, after);
        Assert.Equal(beforePc, afterPc);
        Assert.Equal(beforeClock, afterClock);
    }

    /// <summary>Checks the original restored charge deadlines and bus-read side effects before rollback.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-port-charge. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="source">Original source value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="memory">Original memory value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="charge">Original charge value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="clock">Original clock value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="board">Original board value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="savedClock">Original savedClock value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertRestoredPortCharge(C64ViceSnapshotStateBridge.State source, C64MemoryMap memory, C64ProcessorPortCharge charge, SystemClock clock, IMachine board, int savedClock)
    {
        Assert.Equal(source.PhysicalRam.AsSpan(0, 2).ToArray(), memory.Span[..2].ToArray());
        Assert.Equal(0x27, memory.CaptureRandomSnapshot()!.OutputHistory);
        Assert.Equal(new C64ProcessorPortCharge.PinCharge((ulong)savedClock + 2, true, true), charge.GetPin(6));
        Assert.Equal(new C64ProcessorPortCharge.PinCharge(0xffff_ffff_8000_0000, true, true), charge.GetPin(7));
        clock.AdoptElapsedCycles(savedClock + 2);
        Assert.Equal(0xc0, board.Bus.Read(1) & 0xc0);
        clock.AdoptElapsedCycles(savedClock + 3);
        Assert.Equal(0x80, board.Bus.Peek(1) & 0xc0);
        Assert.True(charge.GetPin(6).Active);
        Assert.Equal(0x80, board.Bus.Read(1) & 0xc0);
        Assert.False(charge.GetPin(6).Active);
        Assert.True(charge.GetPin(7).Active);
    }
}
