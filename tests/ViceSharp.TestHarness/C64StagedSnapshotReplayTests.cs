using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-SNP-003 and FR-MOS6510-INTERRUPT-001 ac-06.
/// Verify restoration at an in-flight staged C64 CPU gate.
/// </summary>
/// <remarks>2026-12-12: FR-MOS6510-INTERRUPT-001 (ac-06); FR-SNP-003 (ac-06). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64StagedSnapshotReplayTests
{
    /// <summary>
    /// 2026-11-26, FR-SNP-003 and TR-CYCLE-001 ac-04.
    /// Use case: Resume before or after a side-effecting read, after a mapped
    /// dummy write, or while the final JSR operand is held.
    /// Acceptance: Reject an advanced or rewound gate, wrong data, or a repeated read.
    /// </summary>
    /// <param name="scenario">The existing scenario input.</param>
    /// <remarks>2026-12-12: FR-SNP-003 (ac-04); TR-CYCLE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Theory]
    [InlineData("cia-before")]
    [InlineData("cia-after")]
    [InlineData("rmw-suppressed")]
    [InlineData("jsr-held")]
    public void StagedReplay_source_assertions_reject_wrong_mocks(string scenario)
    {
        var clock = scenario switch { "cia-before" => 9L, "cia-after" => 10L, "rmw-suppressed" => 11L, _ => 12L };
        var pending = string.Equals(scenario, "cia-before", global::System.StringComparison.Ordinal) ? (byte)0x81 : (byte)0;
        var scheduled = new List<ReplayGate>();
        if (string.Equals(scenario, "cia-before", global::System.StringComparison.Ordinal))
        {
            var read = pending;
            pending = 0;
            Add(new(false, 0xDC0D, read));
            Add(new(false, 0x8003, 0xEA));
        }
        else if (string.Equals(scenario, "cia-after", global::System.StringComparison.Ordinal))
        {
            Add(new(false, 0x8003, 0xEA));
            Add(new(false, 0x8004, 0xEA));
        }
        else if (string.Equals(scenario, "rmw-suppressed", global::System.StringComparison.Ordinal))
        {
            Add(null);
            Add(new(false, 0x8003, 0xEA));
        }
        else
        {
            Add(new(false, 0x8002, 0x90));
            Add(new(false, 0x9000, 0xEA));
        }
        AssertReplay(scenario, scheduled);
        var wrong = scheduled.ToArray();
        wrong[0] = wrong[0] with { Clock = wrong[0].Clock - 1 };
        Assert.ThrowsAny<XunitException>(() => AssertReplay(scenario, wrong));
        wrong[0] = scheduled[0] with { Transfer = new(false, 0xDC0D, 0) };
        Assert.ThrowsAny<XunitException>(() => AssertReplay(scenario, wrong));
        wrong[0] = scheduled[0] with { IcrPending = 1 };
        Assert.ThrowsAny<XunitException>(() => AssertReplay(scenario, wrong));
        Assert.ThrowsAny<XunitException>(() => AssertReplay(scenario, scheduled.Skip(1)));
        Assert.ThrowsAny<XunitException>(() => AssertReplay(scenario, scheduled.Append(scheduled[0])));

        void Add(C64CpuBusTransfer? transfer) => scheduled.Add(new(++clock, transfer, pending & 1));
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 ac-03 and FR-MOS6510-INTERRUPT-001 ac-06.
    /// Use case: Restore a register-only file or retain pending line edges in a runtime image.
    /// Acceptance: Detect a stale in-flight read, stripped source stamps or a reset divider.
    /// </summary>
    [Fact]
    public void StagedReplay_rejects_wrong_file_and_clock_mocks()
    {
        var program = new Dictionary<ushort, byte> { [0x8000] = 0xAD, [0x8002] = 0xDC };
        var savedPc = (ushort)0x8000;
        var restartRead = new C64CpuBusTransfer(false, savedPc, program[savedPc]);
        AssertRegisterOnlyRead(restartRead);
        Assert.ThrowsAny<XunitException>(() => AssertRegisterOnlyRead(new(false, 0x8002, program[0x8002])));

        var phase = 2;
        var pulse = (++phase % 3) == 0 ? 1 : 0;
        var timing = new SystemClock.StagedInterruptClocks(7, 8, 8);
        AssertClockReplay(timing, pulse);
        Assert.ThrowsAny<XunitException>(() => AssertClockReplay(timing with { IrqAssertClock = null }, pulse));
        Assert.ThrowsAny<XunitException>(() => AssertClockReplay(timing with { IrqReleaseClock = null }, pulse));
        Assert.ThrowsAny<XunitException>(() => AssertClockReplay(timing with { PendingNmiClock = 9 }, pulse));
        Assert.ThrowsAny<XunitException>(() => AssertClockReplay(timing, 0));
    }

    /// <summary>2026-11-26, FR-SNP-003 ac-03. Legacy file continuation starts at the saved PC.</summary>
    private static void AssertRegisterOnlyRead(C64CpuBusTransfer transfer) =>
        Assert.Equal(new C64CpuBusTransfer(false, 0x8000, 0xAD), transfer);

    /// <summary>2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. Exact runtime replay retains the line stamps and divider.</summary>
    private static void AssertClockReplay(SystemClock.StagedInterruptClocks timing, int slowTicks)
    {
        Assert.Equal(7, timing.IrqAssertClock);
        Assert.Equal(8, timing.IrqReleaseClock);
        Assert.Equal(8, timing.PendingNmiClock);
        Assert.Equal(1, slowTicks);
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 and FR-MOS6510-INTERRUPT-001 ac-06.
    /// Use case: Rewind the same machine or restore a fresh machine at a staged CPU gate.
    /// Acceptance: Match uninterrupted execution and the source replay witness.
    /// The snapshot store leaves the elapsed master clock with the replay caller.
    /// </summary>
    [Theory]
    [InlineData("cia-before")]
    [InlineData("cia-after")]
    [InlineData("rmw-suppressed")]
    [InlineData("jsr-held")]
    public void StagedReplay_restores_the_real_machine_bus_trace(string scenario)
    {
        var source = PrepareRig(scenario);
        var capturedClock = scenario switch { "cia-before" => 9L, "cia-after" => 10L, "rmw-suppressed" => 11L, _ => 12L };
        source.Clock.Step(capturedClock - source.Clock.TotalCycles);
        source.Transfers.Clear();

        var store = new RuntimeSnapshotStore();
        var snapshot = (RuntimeSnapshot)store.Capture(source.Machine);
        Assert.Equal(capturedClock, snapshot.State.Cycle);
        Assert.Empty(source.Transfers);
        var executedAtCapture = source.Machine.PrimaryCpu!.ExecutedCycles;
        var uninterrupted = Follow(source);
        AssertReplay(scenario, uninterrupted);
        var endState = source.Machine.GetState();

        var fresh = PrepareRig(scenario);
        RestoreAndCheck(fresh);
        RestoreAndCheck(source);

        void RestoreAndCheck(Rig target)
        {
            var elapsed = target.Clock.TotalCycles;
            store.Restore(target.Machine, snapshot);
            Assert.Empty(target.Transfers);
            Assert.Equal(elapsed, target.Clock.TotalCycles);
            Assert.Equal(executedAtCapture, target.Machine.PrimaryCpu!.ExecutedCycles);
            target.Clock.AdoptElapsedCycles(snapshot.State.Cycle);
            var afterRestore = Follow(target);
            Assert.Equal(uninterrupted, afterRestore);
            Assert.Equal(endState, target.Machine.GetState());
        }

        static ReplayGate[] Follow(Rig rig)
        {
            var gates = new ReplayGate[2];
            for (var index = 0; index < gates.Length; index++)
            {
                rig.Clock.Step();
                C64CpuBusTransfer? transfer = rig.Transfers.Count == 0 ? null : Assert.Single(rig.Transfers);
                gates[index] = new(rig.Clock.TotalCycles, transfer, rig.Cia.Peek(0xDC0D) & 1);
                rig.Transfers.Clear();
            }
            return gates;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06 and FR-SNP-003.
    /// Use case: Replay after a source has pulsed and before the clock sampled the line.
    /// Acceptance: Restore both edge stamps, the pending NMI and the slow-device divider.
    /// </summary>
    [Fact]
    public void StagedReplay_restores_raw_edges_and_divider_position()
    {
        var source = PrepareRig("stamped");
        source.Clock.Step(2);
        var line = new SnapshotInterruptSource();
        source.Irq.Assert(line, 7);
        source.Irq.Release(line, 8);
        source.Nmi.Assert(line, 8);
        var store = new RuntimeSnapshotStore();
        var snapshot = (RuntimeSnapshot)store.Capture(source.Machine);
        var fresh = PrepareRig("stamped");
        store.Restore(fresh.Machine, snapshot);
        fresh.Clock.AdoptElapsedCycles(snapshot.State.Cycle);
        Assert.False(fresh.Irq.IsAsserted);
        Assert.True(fresh.Nmi.IsAsserted);
        Assert.Equal(0, fresh.Slow!.Ticks);
        fresh.Clock.Step();
        AssertClockReplay(fresh.Clock.CaptureStagedInterruptClocks(), fresh.Slow.Ticks);
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 ac-03.
    /// Use case: Load a managed v2 or v3 file onto a staged CPU that is partway through an instruction.
    /// Acceptance: Restore the saved clock and restart fetching at the file's saved PC.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StagedReplay_managed_files_restart_at_the_saved_pc(bool withClock)
    {
        var source = PrepareRig("neutral");
        source.Clock.Step(3);
        var savedClock = source.Clock.TotalCycles;
        var stager = new MachineSnapshotStager();
        var payload = withClock ? stager.CaptureWithClock(source.Machine) : stager.Capture(source.Machine);
        var target = PrepareRig("neutral");
        target.Clock.Step(2);
        target.Nmi.Assert(new SnapshotInterruptSource(), 8);
        target.Clock.Step();
        Assert.Equal(8, target.Clock.CaptureStagedInterruptClocks().PendingNmiClock);
        target.Transfers.Clear();
        if (withClock)
            stager.RestoreWithClock(target.Machine, payload, (ulong)savedClock);
        else
        {
            stager.Restore(target.Machine, payload);
            target.Clock.RestoreLegacyPosition(savedClock);
        }
        Assert.Empty(target.Transfers);
        Assert.Equal(savedClock, target.Clock.TotalCycles);
        Assert.Null(target.Clock.CaptureStagedInterruptClocks().PendingNmiClock);
        target.Clock.Step();
        AssertRegisterOnlyRead(Assert.Single(target.Transfers));
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003.
    /// Use case: Apply an in-process snapshot to an incompatible CPU or schedule.
    /// Acceptance: A mismatch is reported before altering registers, memory or elapsed clock.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void StagedReplay_rejects_an_incompatible_target_before_applying_state(bool staged)
    {
        var source = PrepareRig("stamped");
        source.Clock.Step(2);
        var store = new RuntimeSnapshotStore();
        var snapshot = store.Capture(source.Machine);
        var target = PrepareRig("neutral", staged);
        target.Machine.Bus.Write(0x8000, 0x7A);
        var before = target.Machine.GetState();
        Assert.Throws<ArgumentException>(() => store.Restore(target.Machine, snapshot));
        Assert.Equal(before, target.Machine.GetState());
        Assert.Equal(0x7A, target.Machine.Bus.Peek(0x8000));
        Assert.Empty(target.Transfers);
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003. Assemble real CIA and C64 address-space devices without external ROMs.
    /// </summary>
    /// <param name="scenario">The existing scenario input.</param>
    /// <param name="staged">The existing staged input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: FR-SNP-003. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static Rig PrepareRig(string scenario, bool staged = true)
    {
        var descriptor = new C64Descriptor();
        var bus = ArchitectureBuilder.CreateMachineBus(descriptor.MachineProfile.SystemCore,
            string.Equals(scenario, "rmw-suppressed", global::System.StringComparison.Ordinal) ? () => true : null);
        var irq = new InterruptLine(InterruptType.Irq);
        var nmi = new InterruptLine(InterruptType.Nmi);
        var cia = new Mos6526(bus, irq) { BaseAddress = 0xDC00 };
        var cia2 = new Mos6526(bus, nmi) { BaseAddress = 0xDD00 };
        var pla = new Mos906114(bus) { InputPullUp = 0x17 };
        var vic = new Mos6569(bus, irq);
        var memory = new C64MemoryMap(vic, new Sid6581(bus), cia, cia2, pla, nmiLine: nmi);
        bus.RegisterDevice(memory);

        byte[] instruction = scenario switch
        {
            "rmw-suppressed" => [0x0E, 0, 0xFF],
            "jsr-held" => [0x20, 0, 0x90],
            _ => [0xAD, 0x0D, 0xDC]
        };
        instruction.CopyTo(memory.Span[0x8000..]);
        memory.Span[0x8003] = 0xEA;
        memory.Span[0x8004] = 0xEA;
        memory.Span[0x9000] = 0xEA;
        var kernal = new byte[0x2000];
        kernal[0x1F00] = 0x81;
        memory.LoadKernalRom(kernal);
        if (scenario is "cia-before" or "cia-after")
            cia.InjectSnapshotState(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, interruptFlags: 1, irqMask: 1);

        var transfers = new List<C64CpuBusTransfer>();
        var cpu = new Mos6502(new C64CpuBusCapture(bus, transfers.Add))
        { PC = 0x8000, P = 0x24, S = 0xF8 };
        var clock = new SystemClock(descriptor.MasterClockHz, cpu, irq, nmi);
        clock.AdoptElapsedCycles(6);
        if (string.Equals(scenario, "jsr-held", global::System.StringComparison.Ordinal))
            clock.Register(new SnapshotHold(clock));
        SlowReplayProbe? slow = null;
        if (string.Equals(scenario, "stamped", global::System.StringComparison.Ordinal))
        {
            slow = new SlowReplayProbe();
            clock.Register(slow);
        }
        clock.Register(cia);
        clock.Register(cia2);
        if (staged)
            clock.RegisterStagedCpu(new Mos6502.CycleExecution(cpu));
        else
            clock.Register(cpu);
        var registry = BanachCreateReplayRegistry(cpu, memory, cia, cia2, vic, pla);
        return new(new Machine(descriptor, bus, clock, registry, cpu), clock, cia, irq, nmi, transfers, slow);
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 and TR-CYCLE-001 ac-04. Hold the JSR high-operand cycle.
    /// </summary>
    private sealed class SnapshotHold(SystemClock clock) : IClockedDevice, ICpuCycleStealer
    {
        public DeviceId Id => new(0x7272);
        public string Name => "JSR snapshot hold";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => clock.TotalCycles == 12;
        public bool IsCpuCycleStealMandatory => false;
        public void Tick() { }
        public void Reset() { }
    }

    /// <summary>2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. A source external to the CIA chips.</summary>
    private sealed class SnapshotInterruptSource : IInterruptSource
    {
        public DeviceId Id => new(0x7273);
        public string Name => "Snapshot interrupt source";
        public DeviceId SourceId => Id;
        public IReadOnlyList<IInterruptLine> ConnectedLines => Array.Empty<IInterruptLine>();
        public void Reset() { }
    }

    /// <summary>2026-11-26, FR-SNP-003. Observe actual divisor ticks after restore.</summary>
    private sealed class SlowReplayProbe : IClockedDevice
    {
        public DeviceId Id => new(0x7274);
        public string Name => "Snapshot divider probe";
        public uint ClockDivisor => 3;
        public ClockPhase Phase => ClockPhase.Phi1;
        internal int Ticks { get; private set; }
        public void Tick() => Ticks++;
        public void Reset() => Ticks = 0;
    }

    private sealed record Rig(IMachine Machine, SystemClock Clock, Mos6526 Cia, InterruptLine Irq,
        InterruptLine Nmi, List<C64CpuBusTransfer> Transfers, SlowReplayProbe? Slow);

    /// <summary>
    /// 2026-11-26, FR-SNP-003. Bus and CIA state must agree at every resumed gate.
    /// </summary>
    private static void AssertReplay(string scenario, IEnumerable<ReplayGate> actual)
    {
        ReplayGate[] expected = scenario switch
        {
            "cia-before" => [new(10, new(false, 0xDC0D, 0x81), 0), new(11, new(false, 0x8003, 0xEA), 0)],
            "cia-after" => [new(11, new(false, 0x8003, 0xEA), 0), new(12, new(false, 0x8004, 0xEA), 0)],
            "rmw-suppressed" => [new(12, null, 0), new(13, new(false, 0x8003, 0xEA), 0)],
            "jsr-held" => [new(13, new(false, 0x8002, 0x90), 0), new(14, new(false, 0x9000, 0xEA), 0)],
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        Assert.Equal(expected, actual);
    }

    private sealed record ReplayGate(long Clock, C64CpuBusTransfer? Transfer, int IcrPending);

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="cpu">The existing cpu input.</param>
    /// <param name="memory">The existing memory input.</param>
    /// <param name="cia">The existing cia input.</param>
    /// <param name="cia2">The existing cia2 input.</param>
    /// <param name="vic">The existing vic input.</param>
    /// <param name="pla">The existing pla input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: FR-MOS6510-INTERRUPT-001 (ac-03, ac-04, ac-06); FR-SNP-003 (ac-03, ac-04, ac-06); TR-CYCLE-001 (ac-03, ac-04, ac-06). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static DeviceRegistry BanachCreateReplayRegistry(Mos6502 cpu, C64MemoryMap memory, Mos6526 cia, Mos6526 cia2, Mos6569 vic, Mos906114 pla) {
        var registry = new DeviceRegistry();
        registry.Add(cpu, DeviceRole.Cpu);
        registry.Add(memory, DeviceRole.SystemRam, DeviceRole.CartridgePort);
        registry.Add(cia, DeviceRole.Cia1);
        registry.Add(cia2, DeviceRole.Cia2);
        registry.Add(vic, DeviceRole.VideoChip);
        registry.Add(pla, DeviceRole.Pla);

        return registry;
    }
}
