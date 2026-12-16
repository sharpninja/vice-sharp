using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64R9ChainTimingTests
{
    /// <summary>2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference. One original monitor RAM write.</summary>
    private readonly record struct ProgramWrite(ushort Address, string Hex);

    /// <summary>2026-11-28, FR-MOS6510-INTERRUPT-001 ac-r9-masked-wait-clock. Keep the delay separate from both IRQ inputs.</summary>
    private readonly record struct IrqGate(int Clock, ushort PC, uint Delay, bool Asserted, bool Pending);

    /// <summary>2026-11-28, FR-MOS6510-OP-BNE-REL-001 ac-r9-badline-resumed-fetch. Preserve unmeasured pins as null.</summary>
    private readonly record struct BranchGate(int Clock, ushort PC, bool? Aec, bool? Ba, bool? Held);

    /// <summary>2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference. One archived PAL wait-loop or branch window.</summary>
    private sealed record ContentionFixture(string Name, string Model, ushort Entry, ProgramWrite[] Program,
        Gate[] Transfers, IrqGate[] Irq, BranchGate[] Branch)
    {
        internal bool IsWait => Irq.Length != 0;
        internal int FirstClock => IsWait ? Irq[0].Clock : Branch[0].Clock;
        internal int LastClock => IsWait ? Irq[^1].Clock : Branch[^1].Clock;
    }

    /// <summary>2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference. Bind the original eight pinned observations.</summary>
    private sealed record ContentionArchive(string NativeRevision, ContentionFixture[] Cases);

    private static readonly ContentionArchive Contention = ReadContentionArchive();

    /// <summary>2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference. Run both scenarios for each native path and PAL model.</summary>
    public static TheoryData<string, string> ContentionCases
    {
        get
        {
            var cases = new TheoryData<string, string>();
            foreach (var item in Contention.Cases)
                cases.Add(item.Name, item.Model);
            return cases;
        }
    }

    /// <summary>
    /// FR: FR-MOS6510-INTERRUPT-001 and FR-MOS6510-OP-BNE-REL-001. TR: TR-CYCLE-001 ac-04.
    /// Use case: Validate the native masked IRQ timing and bad-line observation comparator.
    /// Acceptance: Accept every native row and reject missing, extra, shifted or altered observations.
    /// 2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference. Check all eight fixture scenarios.
    /// </summary>
    /// <remarks>2026-12-16, TEST-CPU-001/ac-r9-wait-and-hold-reference,
    /// FR-MOS6510-INTERRUPT-001/ac-r9-masked-wait-clock and FR-MOS6510-OP-BNE-REL-001/ac-r9-badline-resumed-fetch.
    /// Pin the leading wait transfer and reject incorrect resumed branch transfers independently.</remarks>
    [Theory]
    [MemberData(nameof(ContentionCases))]
    public void Mock_R9_contention_gate_rejects_wrong_timing_and_state(string name, string model)
    {
        var fixture = FindContentionCase(name, model);
        AssertContentionWindow(fixture, fixture.Transfers.ToArray(), fixture.Irq.ToArray(), fixture.Branch.ToArray());
        var first = fixture.Transfers[0];
        Assert.ThrowsAny<XunitException>(() =>
            AssertContentionWindow(fixture, fixture.Transfers.Skip(1), fixture.Irq, fixture.Branch));
        Assert.ThrowsAny<XunitException>(() =>
            AssertContentionWindow(fixture, fixture.Transfers.Prepend(first), fixture.Irq, fixture.Branch));
        foreach (var wrong in new[]
        {
            first with { Clock = first.Clock + 1 },
            first with { Access = "dummy-write" },
            first with { Address = (ushort)(first.Address ^ 1) },
            first with { Data = (byte)(first.Data ^ 1) },
        })
        {
            var transfers = fixture.Transfers.ToArray();
            transfers[0] = wrong;
            Assert.ThrowsAny<XunitException>(() => AssertContentionWindow(fixture, transfers, fixture.Irq, fixture.Branch));
        }
        if (fixture.IsWait)
        {
            Assert.Equal(new Gate(86, "dummy-read", 0x8009, 0), first);
            var sample = fixture.Irq[0];
            RejectIrq(sample with { Delay = sample.Delay + 1 });
            RejectIrq(sample with { Asserted = !sample.Asserted });
            RejectIrq(sample with { Pending = !sample.Pending });
            RejectIrq(sample with { PC = (ushort)(sample.PC ^ 1) });
        }
        else
        {
            AssertRejectsWrongBranchObservations(fixture);
        }

        void RejectIrq(IrqGate wrong)
        {
            var gates = fixture.Irq.ToArray();
            gates[0] = wrong;
            Assert.ThrowsAny<XunitException>(() => AssertContentionWindow(fixture, fixture.Transfers, gates, fixture.Branch));
        }
    }

    /// <summary>
    /// 2026-12-16, FR-MOS6510-OP-BNE-REL-001/ac-r9-badline-resumed-fetch.
    /// Rejects altered resumed transfers, transfer during a hold, and altered observed bus pins.
    /// </summary>
    private static void AssertRejectsWrongBranchObservations(ContentionFixture fixture)
    {
        var sample = fixture.Branch[1];
        var operand = fixture.Transfers[1];
        var target = fixture.Transfers[^1];
        RejectTransfer(1, operand with { Clock = operand.Clock - 1 });
        RejectTransfer(1, operand with { Data = (byte)(operand.Data ^ 1) });
        RejectTransfer(fixture.Transfers.Length - 1, target with { Address = (ushort)(target.Address ^ 1) });
        Assert.ThrowsAny<XunitException>(() => AssertContentionWindow(fixture,
            fixture.Transfers.Where((_, index) => index != 2), fixture.Irq, fixture.Branch));
        if (sample.Held is true)
        {
            var extra = operand with { Clock = sample.Clock };
            Assert.ThrowsAny<XunitException>(() => AssertContentionWindow(fixture,
                fixture.Transfers.Take(1).Append(extra).Concat(fixture.Transfers.Skip(1)), fixture.Irq, fixture.Branch));
        }
        RejectBranch(sample with { PC = (ushort)(sample.PC ^ 1) });
        if (sample.Held.HasValue)
        {
            RejectBranch(sample with { Held = !sample.Held });
            RejectBranch(sample with { Ba = !sample.Ba });
            RejectBranch(sample with { Aec = !sample.Aec });
        }

        void RejectBranch(BranchGate wrong)
        {
            var gates = fixture.Branch.ToArray();
            gates[1] = wrong;
            Assert.ThrowsAny<XunitException>(() => AssertContentionWindow(fixture, fixture.Transfers, fixture.Irq, gates));
        }

        void RejectTransfer(int index, Gate wrong)
        {
            var transfers = fixture.Transfers.ToArray();
            transfers[index] = wrong;
            Assert.ThrowsAny<XunitException>(() => AssertContentionWindow(fixture, transfers, fixture.Irq, fixture.Branch));
        }
    }

    /// <summary>
    /// FR: FR-MOS6510-INTERRUPT-001 and FR-MOS6510-OP-BNE-REL-001. TR: TR-CYCLE-001 ac-04.
    /// Use case: Execute the original monitor programs on the actual staged PAL boards.
    /// Acceptance: Match every physical transfer and the independent IRQ, PC and measured bus pin samples.
    /// 2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference. The board supplies CIA timing and actual VIC-II holds.
    /// </summary>
    [Theory]
    [MemberData(nameof(ContentionCases))]
    public void Staged_PAL_board_matches_native_R9_contention(string name, string model) =>
        VerifyContention(name, model);

    /// <summary>
    /// 2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference. Bind a
    /// VICE wait-loop or branch hold window to the real PAL board.
    /// </summary>
    internal static void VerifyContention(string name, string model)
    {
        var fixture = FindContentionCase(name, model);
        List<C64CpuBusTransfer> physical = [];
        var board = CreateStagedBoard(model, fixture.Entry, physical.Add);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        Assert.Equal(ClockBeforeFirstFetch, clock.TotalCycles);
        Assert.Equal(fixture.Entry, cpu.PC);
        cpu.S = cpu.A = cpu.X = cpu.Y = 0;
        cpu.P = 0x26;
        memory.Span.Clear();
        foreach (var write in fixture.Program)
            Convert.FromHexString(write.Hex).AsSpan().CopyTo(memory.Span[write.Address..]);

        List<Mos6502.BusCycleTransfer> reported = [];
        List<Gate> transfers = [];
        List<IrqGate> interrupts = [];
        List<BranchGate> branch = [];
        execution.TransferObserver = reported.Add;
        try
        {
            for (int closing = ClockBeforeFirstFetch + 1; closing <= fixture.LastClock; closing++)
            {
                reported.Clear();
                physical.Clear();
                clock.Step();
                if (closing < fixture.FirstClock)
                    continue;
                RecordContentionTransfers(closing, clock, reported, physical, transfers);

                var irq = clock.CaptureStagedInterruptClocks();
                if (fixture.IsWait)
                {
                    if (closing == fixture.Irq[interrupts.Count].Clock)
                        interrupts.Add(new(closing, cpu.PC, irq.IrqDelay, clock.LiveIrqAsserted, irq.IrqPending));
                }
                else
                {
                    var stock = fixture.Branch[closing - fixture.FirstClock];
                    bool ba = !vic.NativeBaLow;
                    branch.Add(new(closing, cpu.PC, stock.Aec.HasValue ? ba || vic.PrefetchCycles > 0 : null,
                        stock.Ba.HasValue ? ba : null, stock.Held.HasValue ? irq.HeldRead : null));
                }
            }
            AssertContentionWindow(fixture, transfers, interrupts, branch);
        }
        finally
        {
            execution.TransferObserver = null;
        }
    }

    /// <summary>2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference. Validate provenance and the complete PAL inventory.</summary>
    /// <remarks>2026-12-12: TEST-CPU-001 (existing criteria: ac-r9-wait-and-hold-reference). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static ContentionArchive ReadContentionArchive()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "C64", "r9-wait-and-branch-pinned.json");
        var archive = JsonSerializer.Deserialize<ContentionArchive>(File.ReadAllBytes(path));
        if (archive is null || !string.Equals(archive.NativeRevision, Revision, StringComparison.Ordinal) || archive.Cases.Length != 8
            || archive.Cases.Select(item => (item.Name, item.Model)).Distinct().Count() != 8)
            throw new InvalidDataException("Expected all eight pinned R9 contention windows.");
        return archive;
    }

    /// <remarks>2026-12-12: FR-MOS6510-INTERRUPT-001 (existing criteria: ac-01, ac-02, ac-03, ac-04, ac-05, ac-06, ac-07, ac-r9-masked-wait-clock). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static ContentionFixture FindContentionCase(string name, string model) =>
        Assert.Single(Contention.Cases, item => string.Equals(item.Name, name, StringComparison.Ordinal) && string.Equals(item.Model, model, StringComparison.Ordinal));

    /// <summary>
    /// 2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference.
    /// Check each observational stream independently so one divergence does not hide another.
    /// </summary>
    private static void AssertContentionWindow(ContentionFixture fixture, IEnumerable<Gate> transfers,
        IEnumerable<IrqGate> irq, IEnumerable<BranchGate> branch)
    {
        Assert.Multiple(
            () => Assert.Equal(fixture.Transfers.AsEnumerable(), transfers),
            () => Assert.Equal(fixture.Irq.AsEnumerable(), irq),
            () => Assert.Equal(fixture.Branch.AsEnumerable(), branch));
    }

    /// <summary>Checks and records the same mapped transfer at the original contention closing gate.</summary>
    /// <remarks>2026-12-12: TEST-CPU-001/ac-r9-wait-and-hold-reference. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="closing">Original closing value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="clock">Original clock value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="reported">Original reported value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="physical">Original physical value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="transfers">Original transfers value, reference or alias supplied at the unchanged execution point.</param>
    private static void RecordContentionTransfers(int closing, SystemClock clock, List<Mos6502.BusCycleTransfer> reported, List<C64CpuBusTransfer> physical, List<Gate> transfers)
    {

        Assert.Equal(closing, clock.TotalCycles);
        Assert.Equal(reported.Count, physical.Count);
        Assert.InRange(reported.Count, 0, 1);
        if (reported.Count == 1)
        {
            var transfer = reported[0];
            string access = AccessName(transfer.Access);
            Assert.Equal(new C64CpuBusTransfer(access is "write" or "dummy-write", transfer.Address, transfer.Data),
                Assert.Single(physical));
            transfers.Add(new(closing, access, transfer.Address, transfer.Data));
        }
    }
}
