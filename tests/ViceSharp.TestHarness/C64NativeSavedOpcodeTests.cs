using System.Collections.Immutable;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-saved-opcode-irq and TEST-SNP-002.
/// Verify saved MAINCPU opcode markers at the first staged C64 boundary.
/// </summary>
public sealed partial class C64NativeSavedOpcodeTests
{
    private const ulong SavedClock = 269;
    private const ushort Successor = 0x8032;
    private const byte IncAbsolute = 0xEE;

    private sealed record Boundary(ulong Clock, Mos6502.BusCycleTransfer Transfer);
    private sealed record IrqContinuation(Boundary First, ulong Clock, ushort Pc, byte StackPointer,
        ushort ReturnAddress, byte SuccessorByte, byte HandlerByte);

    /// <summary>
    /// 2026-11-27, ac-c64-native-saved-opcode-irq. Derive the first access from
    /// pinned 6510core.h and mainc64cpu.c interrupt_check_irq_delay/nmi_delay.
    /// The pairs isolate the opcode number and each flag in MAINCPU.
    /// </summary>
    public static TheoryData<uint, byte, uint, bool, bool> BoundaryCases => new()
    {
        // Saved opcode info, status, age, NMI instead of IRQ, interrupt admitted.
        { 0x458, 0x20, 4, false, false }, { 0x058, 0x20, 4, false, true },
        { 0x428, 0x20, 4, false, false }, { 0x028, 0x20, 4, false, true },
        { 0x278, 0x24, 2, false, true },  { 0x078, 0x24, 2, false, false },
        { 0x1D0, 0x20, 2, false, false }, { 0x1D0, 0x20, 3, false, true },
        { 0x0D0, 0x20, 2, false, true },
        { 0x1D0, 0x20, 2, true, false }, { 0x1D0, 0x20, 3, true, true },
        { 0x000, 0x24, 2, true, false }, { 0x0EA, 0x24, 2, true, true }
    };

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-saved-opcode-irq.
    /// Use case: Supply an independent correctly timed first access from a mocked resumed bus.
    /// Acceptance: Reject an IRQ/NMI entry in place of the successor, the opposite substitution,
    /// a shifted gate, or a stale opcode byte or address.
    /// </summary>
    [Theory]
    [MemberData(nameof(BoundaryCases))]
    public void Mock_accepts_the_source_first_fetch_and_rejects_wrong_transfers(
        uint opcodeInfo, byte status, uint age, bool nmi, bool interruptAdmitted)
    {
        var delay = (opcodeInfo & 0x100) != 0 ? 3U : 2U;
        var eligible = nmi ? (opcodeInfo & 0xFF) != 0 :
            ((status & 4) == 0 || (opcodeInfo & 0x200) != 0) && (opcodeInfo & 0x400) == 0;
        var mock = new Boundary(270, new(eligible && age >= delay ? Mos6502.BusCycleAccess.DummyRead :
            Mos6502.BusCycleAccess.Read, 0x8032, 0xEE));
        AssertFirst(interruptAdmitted, mock);
        Assert.ThrowsAny<XunitException>(() => AssertFirst(interruptAdmitted, mock with { Clock = 271 }));
        Assert.ThrowsAny<XunitException>(() => AssertFirst(interruptAdmitted, mock with
        {
            Transfer = mock.Transfer with { Access = interruptAdmitted ?
                Mos6502.BusCycleAccess.Read : Mos6502.BusCycleAccess.DummyRead }
        }));
        Assert.ThrowsAny<XunitException>(() => AssertFirst(interruptAdmitted, mock with
        {
            Transfer = mock.Transfer with { Address = 0x8033 }
        }));
        Assert.ThrowsAny<XunitException>(() => AssertFirst(interruptAdmitted, mock with
        {
            Transfer = mock.Transfer with { Data = 0xEA }
        }));
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-saved-opcode-irq.
    /// Use case: Replay stock C64C CLI at clock 269 against its ready CIA1 IRQ.
    /// Acceptance: The successor increments $C000 before IRQ pushes $8035.
    /// The handler copies its byte to $C001 and reaches $9006 at clock 290.
    /// </summary>
    [Fact]
    public void Mock_accepts_the_stock_cli_continuation_and_rejects_wrong_service_order()
    {
        var witnessed = new IrqContinuation(new(270, new(Mos6502.BusCycleAccess.Read, 0x8032, 0xEE)),
            290, 0x9006, 0xFA, 0x8035, 1, 1);
        AssertCli(witnessed);
        Reject(witnessed with { Clock = 289 });
        Reject(witnessed with { Pc = 0x9007 });
        Reject(witnessed with { StackPointer = 0xFD });
        Reject(witnessed with { ReturnAddress = 0x8032 });
        Reject(witnessed with { SuccessorByte = 0 });
        Reject(witnessed with { HandlerByte = 0 });

        static void Reject(IrqContinuation wrong) => Assert.ThrowsAny<XunitException>(() => AssertCli(wrong));
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-saved-opcode-irq.
    /// Use case: Apply the scripted paused native CPU and CIA export to both PAL boards.
    /// Acceptance: The restored opcode number and marker select the pinned first physical access.
    /// </summary>
    [Theory]
    [MemberData(nameof(BoundaryCases))]
    public void Native_transfer_uses_the_saved_previous_opcode_for_admission(
        uint opcodeInfo, byte status, uint age, bool nmi, bool interruptAdmitted)
    {
        foreach (var model in new[] { "c64", "c64c" })
        {
            var board = C64ViceStartupTests.CreateMachine(model, 1);
            C64ViceSnapshotStateBridge.Apply(board, Snapshot(opcodeInfo, status, age, nmi));
            AssertFirst(interruptAdmitted, ObserveFirst(board));
        }
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-saved-opcode-irq.
    /// Use case: Apply the paused C64C CIA1 witness with native MAINCPU $0458.
    /// Acceptance: Match the stock resumed handler, return address, cycles and RAM bytes.
    /// </summary>
    [Fact]
    public void Native_transfer_replays_the_pinned_CLI_successor_before_the_irq_frame()
    {
        var board = C64ViceStartupTests.CreateMachine("c64c", 1);
        C64ViceSnapshotStateBridge.Apply(board, Snapshot(0x458, 0x20, 4, nmi: false));
        AssertResumedCli(board);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-saved-opcode-irq and TEST-SNP-002.
    /// Use case: Restore the untouched stock armed CIA1 CLI snapshot through the public service.
    /// Acceptance: Both PAL boards retain the native IRQ stamp and execute the successor before the frame.
    /// </summary>
    [Theory]
    [InlineData("c64", "VICESHARP_C64_CLI_IRQ_VSF", "2D4AF534ADE06CFB984D3F7771BEF53D2EBEE074C1D3F4B03BC24112E28C81F7", 266, 3)]
    [InlineData("c64c", "VICESHARP_C64C_CLI_IRQ_VSF", "7D03064DDBB1AF07946138786401F7A64032AEB566C3ABB346DD9093D06F290A", 265, 4)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_resumes_the_stock_armed_CLI(
        string model, string variable, string expectedHash, long irqClock, uint irqDelay)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"Set {variable} to the pinned raised-CIA1 CLI snapshot.");
        byte[] payload = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(payload)));

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var session = new EmulatorRuntimeSession($"c64-public-cli-{model}", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        ulong generation = session.SnapshotMutationGeneration;
        var response = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, payload)), cancellation);
        Assert.True(response.Status.Code == RpcStatusCode.Ok, response.Status.Message);
        Assert.NotNull(response.EmulatorStatus);
        Assert.Equal((long)SavedClock, response.EmulatorStatus.Cycle);
        Assert.Equal(Successor, response.EmulatorStatus.Pc);
        Assert.Equal(generation + 1, session.SnapshotMutationGeneration);

        var clock = Assert.IsType<SystemClock>(board.Clock);
        var interrupt = clock.CaptureStagedInterruptClocks();
        Assert.True(clock.LiveIrqAsserted);
        Assert.True(interrupt.IrqPending);
        Assert.Equal(irqClock, interrupt.IrqAssertClock);
        Assert.Equal(irqDelay, interrupt.IrqDelay);
        AssertResumedCli(board);
        Assert.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path, cancellation))));
    }

    /// <summary>2026-11-27, TEST-SNP-002. Use the same resumed boundary checks for scripted and stock native state.</summary>
    private static void AssertResumedCli(IMachine board)
    {
        var first = ObserveFirst(board);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        clock.Step(20);
        AssertCli(new(first, (ulong)clock.TotalCycles, cpu.PC, cpu.S,
            (ushort)(ram.Span[0x01FC] | ram.Span[0x01FD] << 8), ram.Span[0xC000], ram.Span[0xC001]));
    }

    /// <summary>
    /// 2026-11-27, TEST-SNP-002. Use the correct board-clock position and
    /// record the completed bus access without accessing it a second time.
    /// </summary>
    private static Boundary ObserveFirst(IMachine board)
    {
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var staged = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        Assert.Equal((long)SavedClock, clock.TotalCycles);
        List<Mos6502.BusCycleTransfer> observed = [];
        staged.TransferObserver = observed.Add;
        try
        {
            clock.Step();
        }
        finally
        {
            staged.TransferObserver = null;
        }
        return new((ulong)clock.TotalCycles, Assert.Single(observed));
    }

    /// <summary>
    /// 2026-11-27, TEST-SNP-002. Script an already asserted CIA source at the
    /// stock C64C clock, vector and successor bytes, with alternate opcode markers.
    /// </summary>
    private static C64ViceSnapshotStateBridge.State Snapshot(uint opcodeInfo, byte status, uint age, bool nmi)
    {
        var ram = new byte[65536];
        Convert.FromHexString("EE00C0EAEA4C3680").CopyTo(ram, Successor);
        Convert.FromHexString("AD00C08D01C0AD0DDC40").CopyTo(ram, 0x9000);
        ram[0xFFFF] = ram[0xFFFB] = 0x90;
        var pixels = ImmutableArray.Create(new byte[40]);
        var video = new C64NativeVicContinuation(4, 17, false, false, true, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            pixels, pixels);
        var asserted = new C64NativeCiaInterruptContinuation(SavedClock, null, null, 0, 0, 0, true);
        var idle = asserted with { LineAsserted = false };
        var devices = new C64NativeSnapshotDevices(video, [SavedClock, SavedClock, SavedClock, SavedClock],
            [0, 0, 0, 0], 0, 0, ImmutableArray.Create(new byte[1024]),
            CiaInterrupts: nmi ? [idle, asserted] : [asserted, idle]);
        var registers = new MachineState { PC = Successor, P = status, S = 0xFD, Cycle = (long)SavedClock };
        var pipeline = new NativeCpuPipelineState
        {
            Clk = SavedClock,
            PportDir = 0x2F,
            PportData = 0x35,
            LastOpcodeInfo = opcodeInfo,
            GlobalPendingInt = nmi ? 1U : 2U,
            IrqClk = nmi ? ulong.MaxValue : SavedClock - age,
            NmiClk = nmi ? SavedClock - age : ulong.MaxValue,
            IrqDelayCycles = nmi ? 0U : age,
            NmiDelayCycles = nmi ? age : 0U
        };
        var cia = new NativeCiaState { InterruptFlags = 0x81, IrqMask = 1, TimerALatch = 4 };
        return new(registers, pipeline, 4, 17, false, true, ImmutableArray.Create(new byte[64]),
            nmi ? default : cia, nmi ? cia : default, ImmutableArray.Create(ram), devices);
    }

    /// <summary>2026-11-27, TEST-SNP-002. Observe the first bus kind, slot, location and byte.</summary>
    private static void AssertFirst(bool interruptAdmitted, Boundary sample)
    {
        Assert.Equal(SavedClock + 1, sample.Clock);
        Assert.Equal(new Mos6502.BusCycleTransfer(
            interruptAdmitted ? Mos6502.BusCycleAccess.DummyRead : Mos6502.BusCycleAccess.Read,
            Successor, IncAbsolute), sample.Transfer);
    }

    /// <summary>2026-11-27, TEST-SNP-002. Compare the saved CLI replay with the stock reload receipt.</summary>
    private static void AssertCli(IrqContinuation value)
    {
        AssertFirst(interruptAdmitted: false, value.First);
        Assert.Equal(290UL, value.Clock);
        Assert.Equal(0x9006, value.Pc);
        Assert.Equal(0xFA, value.StackPointer);
        Assert.Equal(0x8035, value.ReturnAddress);
        Assert.Equal(1, value.SuccessorByte);
        Assert.Equal(1, value.HandlerByte);
    }
}
