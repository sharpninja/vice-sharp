using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
/// Pin all eight branch conditions on four paths against x64sc
/// cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c BRANCH().
/// The 8565 and 6569 native boundary receipts have identical transfer
/// rows and terminal registers for these 32 captured inputs.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-MOS6510-TIMING-001/ac-05, TR-CYCLE-001/ac-04, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-taken-branch-resume. This source maintenance does not authorize acceptance.</para></remarks>
public sealed partial class C64BranchBusContractTests
{
    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. The opcode and starting status
    /// combinations used in the pinned monitor programs.
    /// </summary>
    public static TheoryData<byte, byte, string> BranchCases
    {
        get
        {
            var cases = new TheoryData<byte, byte, string>();
            foreach (var (opcode, untaken, taken) in new (byte, byte, byte)[]
            {
                (0x10, 0xA5, 0x25), (0x30, 0x25, 0xA5),
                (0x50, 0x65, 0x25), (0x70, 0x25, 0x65),
                (0x90, 0x25, 0x24), (0xB0, 0x24, 0x25),
                (0xD0, 0x27, 0x25), (0xF0, 0x25, 0x27)
            })
            {
                cases.Add(opcode, untaken, "not-taken");
                cases.Add(opcode, taken, "same-page");
                cases.Add(opcode, taken, "forward-page");
                cases.Add(opcode, taken, "backward-page");
            }
            return cases;
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Check pinned branch cases against a transfer double.
    /// Acceptance: Reject altered clocks, targets, flags and dummy addresses.
    /// </summary>
    [Theory]
    [MemberData(nameof(BranchCases))]
    public void Branch_bus_assertions_reject_incorrect_mocks(byte opcode, byte status, string path)
    {
        var expected = Pinned(opcode, status, path);
        var mock = ScriptBranch(opcode, status, path);
        AssertBranch(expected, mock);
        Reject(mock with { Successor = (ushort)(mock.Successor + 1) });
        Reject(mock with { SuccessorClock = mock.SuccessorClock + 1 });
        Reject(mock with { Status = (byte)(mock.Status ^ 0x01) });
        Reject(mock with { Transfers = mock.Transfers[..^1] });
        var altered = (BranchTransfer[])mock.Transfers.Clone();
        altered[1] = altered[1] with { Clock = 6 };
        Reject(mock with { Transfers = altered });
        if (mock.Transfers.Length > 2)
        {
            var ordinary = (BranchTransfer[])mock.Transfers.Clone();
            ordinary[2] = ordinary[2] with { Access = Read };
            Reject(mock with { Transfers = ordinary });
        }
        if (mock.Transfers.Length > 3)
        {
            var wrongPage = (BranchTransfer[])mock.Transfers.Clone();
            wrongPage[3] = wrongPage[3] with { Address = mock.Successor };
            Reject(mock with { Transfers = wrongPage });
        }

        void Reject(BranchRun wrong) => Assert.ThrowsAny<XunitException>(() => AssertBranch(expected, wrong));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Observe each branch on the clocked CPU.
    /// Acceptance: Match the ordered transfers through the successor fetch.
    /// </summary>
    [Theory]
    [MemberData(nameof(BranchCases))]
    public void Branch_bus_matches_pinned_native_paths(byte opcode, byte status, string path)
    {
        var expected = Pinned(opcode, status, path);
        var ram = new SimpleRam();
        ram.Fill(0xFF);
        foreach (var fetch in expected.Transfers.Take(2))
            ram.Write(fetch.Address, fetch.Data);
        ram.Write((ushort)(expected.Transfers[0].Address + 2), 0x90);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        var cpu = new Mos6502(bus) { PC = expected.Transfers[0].Address, P = status, A = 0x45, X = 3, Y = 5, S = 0xF8 };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(5);
        List<BranchTransfer> transfers = [];
        clock.Register(new Mos6502.CycleExecution(cpu,
            transfer => transfers.Add(new(clock.TotalCycles, transfer.Access, transfer.Address, transfer.Data))));
        for (var index = 0; index < expected.Transfers.Length; index++)
            clock.Step();
        var instructionTransfers = transfers.ToArray();
        transfers.Clear();
        clock.Step();

        var successor = Assert.Single(transfers);
        Assert.Equal(Read, successor.Access);
        Assert.Equal(cpu.PC, successor.Address);
        AssertBranch(expected, new(successor.Clock, cpu.PC, cpu.P, cpu.A, cpu.X, cpu.Y, cpu.S, instructionTransfers));
    }

    /// <summary>
    /// Use case: Drive branch bus matches pinned branch macro.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-taken-branch-resume.
    /// Exercise the same BRANCH macro paths through the 1541's mapped fetch mode.
    /// 2026-12-22, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-taken-branch-resume.
    /// Drive the entire mapped clock, including VICE's post-clock branch action.
    /// </summary>
    /// <param name="opcode">The original opcode test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="status">The original status test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="path">The original path test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-TIMING-001/ac-05, TR-CYCLE-001/ac-04, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-taken-branch-resume. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [MemberData(nameof(BranchCases))]
    public void Drive_branch_bus_matches_pinned_branch_macro(byte opcode, byte status, string path)
    {
        var expected = Pinned(opcode, status, path);
        var ram = new SimpleRam();
        ram.Fill(0xff);
        foreach (var transfer in expected.Transfers)
            ram.Write(transfer.Address, transfer.Data);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        List<BranchTransfer> transfers = [];
        long clock = 5;
        var capture = new C64CpuBusCapture(bus, transfer =>
        {
            Assert.False(transfer.IsWrite);
            var phase = clock - 6;
            transfers.Add(new(clock, phase is 0 or 1 ? Read : DummyRead, transfer.Address, transfer.Data));
        });
        var cpu = new Mos6502(capture, useDriveInstructionCoreTiming: true);
        var driveClock = new SystemClock(1_000_000, cpu, new InterruptLine(InterruptType.Irq));
        driveClock.Register(cpu);
        driveClock.Reset(deferredDevice: cpu, initialCycle: clock);
        cpu.AdoptNativeInstructionBoundary(0x45, 3, 5, 0xf8, status, expected.Transfers[0].Address, 0);
        while (++clock < expected.SuccessorClock)
            driveClock.Step();

        Assert.Equal(string.Equals(path, "same-page", global::System.StringComparison.Ordinal), cpu.LastOpcodeDelaysInterrupt);
        Assert.True(cpu.IsInstructionBoundary);
        var successor = cpu.PC;
        var instructionTransfers = transfers.ToArray();
        transfers.Clear();
        driveClock.Step();
        var fetch = Assert.Single(transfers);
        Assert.Equal(driveClock.TotalCycles, fetch.Clock);
        Assert.Equal(successor, fetch.Address);
        AssertBranch(expected, new(fetch.Clock, successor, cpu.P, cpu.A, cpu.X, cpu.Y, cpu.S, instructionTransfers));
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. One PHI2 operation in the native
    /// branch window, including the dummy read classification.
    /// </summary>
    private sealed record BranchTransfer(long Clock, Mos6502.BusCycleAccess Access, ushort Address, byte Data);

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Ordered opcode-window transfers
    /// and the CPU state when VICE reaches the successor boundary.
    /// </summary>
    private sealed record BranchRun(long SuccessorClock, ushort Successor, byte Status, byte A, byte X, byte Y,
        byte S, BranchTransfer[] Transfers);

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Native records from the paired
    /// boundary fixture SHA-256 1D8F8AF5649DA1811A8D74FD0C454020F3EB581DE304F6313F14A684C7E0A778.
    /// </summary>
    private static BranchRun Pinned(byte opcode, byte status, string path) => path switch
    {
        "not-taken" => new(8, 0x8002, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0x8000, opcode), new(7, Read, 0x8001, 0x40)]),
        "same-page" => new(9, 0x8042, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0x8000, opcode), new(7, Read, 0x8001, 0x40), new(8, DummyRead, 0x8002, 0x90)]),
        "forward-page" => new(10, 0x8102, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0x80FC, opcode), new(7, Read, 0x80FD, 0x04), new(8, DummyRead, 0x80FE, 0x90), new(9, DummyRead, 0x8002, 0xFF)]),
        "backward-page" => new(10, 0x80FD, status, 0x45, 3, 5, 0xF8,
            [new(6, Read, 0x8100, opcode), new(7, Read, 0x8101, 0xFB), new(8, DummyRead, 0x8102, 0x90), new(9, DummyRead, 0x81FD, 0xFF)]),
        _ => throw new ArgumentOutOfRangeException(nameof(path))
    };

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Scripted bus double follows the
    /// signed displacement, fallthrough and old page from native source.
    /// </summary>
    /// <param name="opcode">The original opcode test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="status">The original status test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="path">The original path test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-TIMING-001/ac-05, TR-CYCLE-001/ac-04, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-taken-branch-resume. This source maintenance does not authorize acceptance.</para></remarks>
    private static BranchRun ScriptBranch(byte opcode, byte status, string path)
    {
        var (source, displacement) = path switch
        {
            "forward-page" => (0x80FC, 4),
            "backward-page" => (0x8100, -5),
            _ => (0x8000, 64)
        };
        var fallthrough = source + 2;
        var successor = fallthrough;
        List<BranchTransfer> reads = [new(6, Read, (ushort)source, opcode), new(7, Read, (ushort)(source + 1), unchecked((byte)displacement))];
        if (!string.Equals(path, "not-taken", global::System.StringComparison.Ordinal))
        {
            successor += displacement;
            reads.Add(new(8, DummyRead, (ushort)fallthrough, 0x90));
            if (fallthrough / 256 != successor / 256)
                reads.Add(new(9, DummyRead, (ushort)(((fallthrough / 256) * 256) + successor % 256), 0xFF));
        }
        return new(6 + reads.Count, (ushort)successor, status, 0x45, 3, 5, 0xF8, [.. reads]);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Compare all source-window rows
    /// and native successor registers independently of the provider.
    /// </summary>
    private static void AssertBranch(BranchRun expected, BranchRun actual)
    {
        Assert.Equal(expected.Transfers, actual.Transfers);
        Assert.Equal(expected with { Transfers = actual.Transfers }, actual);
    }
}
