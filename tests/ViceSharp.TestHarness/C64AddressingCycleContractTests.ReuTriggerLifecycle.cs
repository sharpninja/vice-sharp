using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its 41 siblings.
    /// Distinguish a disabled trigger, an unarmed trigger, DMA requested by the old
    /// write, and DMA armed between the two writes. Follow every case with a STORE.
    /// </summary>
    public static TheoryData<byte, string, byte, byte, byte, byte, byte?, byte?, string> ReuTriggerLifecycleCases
    {
        get
        {
            var result = new TheoryData<byte, string, byte, byte, byte, byte, byte?, byte?, string>();
            foreach (var row in MappedRmwPaths)
            {
                var (opcode, path, old, p, updated, flags, a, nextA, call) = row.Data;
                if (call != 0)
                    continue;
                foreach (var mode in new[] { "disabled", "unarmed", "dummy", "result" })
                    result.Add(opcode, path, old, p, updated, flags, a, nextA, mode);
            }
            return result;
        }
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect. Keep a CPU idle slot, a device-owned slot and ordinary transfers distinct.</summary>
    private sealed record ReuLifecycleGate(long Clock, Mos6502.BusCycleTransfer? Bus, bool Consumed,
        Registers Cpu, byte Host, byte? DmaByte);

    /// <summary>
    /// Use case: Reu Trigger Lifecycle source assertions reject wrong mocks.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
    /// Script the VICE dummy/result/following-store sequence independently and reject
    /// a leaked suppression, premature DMA, lost CPU write clock, or extra trigger.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="path">Unchanged addressing or successor path identity.</param>
    /// <param name="old">Original RMW input byte.</param>
    /// <param name="initialP">Original starting processor flags.</param>
    /// <param name="result">Unchanged independently expected result byte.</param>
    /// <param name="finalP">Unchanged independently expected closing processor flags.</param>
    /// <param name="a">Original optional accumulator witness.</param>
    /// <param name="nextA">Unchanged optional expected accumulator result.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(ReuTriggerLifecycleCases))]
    public void ReuTriggerLifecycle_source_assertions_reject_wrong_mocks(byte opcode, string path, byte old,
        byte initialP, byte result, byte finalP, byte? a, byte? nextA, string mode)
    {
        var (start, raw) = RmwOracle(opcode, path, old, initialP, result, finalP, a, nextA);
        var expected = ReuLifecycleOracle(raw, mode);
        var (bus, ram) = PrepareRmwBus(raw);
        SeedFollowingStore(ram.Write, raw[^1].Address);
        var requests = new List<DmaTrigger>();
        var armed = global::System.String.Equals(mode, "dummy", global::System.StringComparison.Ordinal);
        var queued = false;
        var (script, _) = ScriptRmw(opcode, path, start, bus, ram,
            a.HasValue ? (prior, cpu) => ModelCombinedRmw(opcode, prior, cpu) : null,
            clock => Trigger(clock));
        List<ReuLifecycleGate> mock = [];
        foreach (var gate in script[..^1])
            mock.Add(new(gate.Clock, ToReuLifecycleTransfer(gate), true, gate.Cpu,
                gate.Access == RmwAccess.Write ? gate.Data : old, null));

        var next = script[^1].Cpu;
        var now = script[^1].Clock;
        if (queued)
        {
            queued = false;
            var copied = bus.Read(ReuWriteAddress);
            mock.Add(new(now++, null, false, next, copied, copied));
        }

        var opcodeAddress = script[^1].Address;
        Sample(opcodeAddress, next);
        var low = Sample((ushort)(opcodeAddress + 1), next);
        var high = Sample((ushort)(opcodeAddress + 2), next);
        next = next with { Pc = (ushort)(opcodeAddress + 3) };
        var target = (ushort)(high * 256 + low);
        bus.Write(target, next.A);
        Trigger(now);
        mock.Add(new(now++, new(Write, target, next.A), true, next, ram.Peek(ReuWriteAddress), null));
        Sample(next.Pc, next);

        ReuTriggerLifecycleCheckMock(expected, mock, raw, mode, requests, Reject);
        byte Sample(ushort address, Registers cpu)
        {
            var value = bus.Read(address);
            mock.Add(new(now++, new(Read, address, value), true, cpu, ram.Peek(ReuWriteAddress), null));
            return value;
        }

        bool Trigger(long clock)
        {
            var starts = armed;
            requests.Add(new(clock, ram.Peek(ReuWriteAddress), starts));
            queued |= starts;
            armed = global::System.String.Equals(mode, "result", global::System.StringComparison.Ordinal) && requests.Count == 1;
            return starts;
        }

        void Reject(int index, ReuLifecycleGate corrupt)
        {
            ReuTriggerLifecycleRejectRow(index, corrupt, mock, expected);
        }
    }

    /// <summary>
    /// Use case: Reu Trigger Lifecycle clocked sequences match source.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
    /// Bind the exact same sequence to the C64 memory map, shared bus modifier
    /// and staged CPU. The attached one-byte DMA fixture controls BA and reads
    /// the actual mapped host byte on the first stealable clock.
    /// </summary>
    [Theory]
    [MemberData(nameof(ReuTriggerLifecycleCases))]
    public void ReuTriggerLifecycle_clocked_sequences_match_source(byte opcode, string path, byte old,
        byte initialP, byte result, byte finalP, byte? a, byte? nextA, string mode) =>
        AssertClockedReuTrigger(opcode, path, old, initialP, result, finalP, a, nextA, mode, hardware: null);

    /// <summary>
    /// TR-REU1764-C64-001.
    /// Use case: Reu Trigger Lifecycle with 1764 and MOS6569 matches source.2026-11-26, TEST-MOS6510-OP-ASL-ABS-001 ac-reu-bus and its 41 siblings. Bind the exact fixture cases to the real 1764 with MOS 6569.</summary>
    /// Acceptance:
    [Theory]
    [MemberData(nameof(ReuTriggerLifecycleCases))]
    public void ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source(byte opcode, string path, byte old,
        byte initialP, byte result, byte finalP, byte? a, byte? nextA, string mode) =>
        AssertClockedReuTrigger(opcode, path, old, initialP, result, finalP, a, nextA, mode, false);

    /// <summary>
    /// TR-REU1764-C64-001.
    /// Use case: Reu Trigger Lifecycle with 1764 and MOS8565 matches source.2026-11-26, TEST-MOS6510-OP-ASL-ABS-001 ac-reu-bus and its 41 siblings. Bind the exact fixture cases to the real 1764 with MOS 8565.</summary>
    /// Acceptance:
    [Theory]
    [MemberData(nameof(ReuTriggerLifecycleCases))]
    public void ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source(byte opcode, string path, byte old,
        byte initialP, byte result, byte finalP, byte? a, byte? nextA, string mode) =>
        AssertClockedReuTrigger(opcode, path, old, initialP, result, finalP, a, nextA, mode, true);

    /// <summary>2026-11-26, TEST-MOS6510-OP-ASL-ABS-001 ac-reu-bus. Reuse the same CPU, map and expected clocks for fixture and peripheral.</summary>
    /// <remarks>2026-12-12, TR-REU1764-C64-001 ac-clock-ownership.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="path">Unchanged addressing or successor path identity.</param>
    /// <param name="old">Original RMW input byte.</param>
    /// <param name="initialP">Original starting processor flags.</param>
    /// <param name="result">Unchanged independently expected result byte.</param>
    /// <param name="finalP">Unchanged independently expected closing processor flags.</param>
    /// <param name="a">Original optional accumulator witness.</param>
    /// <param name="nextA">Unchanged optional expected accumulator result.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="hardware">Original REU binding selector: fixture, MOS6569 or MOS8565.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    private static void AssertClockedReuTrigger(byte opcode, string path, byte old, byte initialP,
        byte result, byte finalP, byte? a, byte? nextA, string mode, bool? hardware)
    {
        var (start, raw) = RmwOracle(opcode, path, old, initialP, result, finalP, a, nextA);
        var expected = ReuLifecycleOracle(raw, mode);
        var clock = ReuTriggerLifecycleCreateClock();
        var requests = new List<DmaTrigger>();
        Func<bool> trigger = null!;
        BasicBus bus = null!;
        var profile = hardware == true ? C64MachineProfiles.C64CPal : C64MachineProfiles.C64Pal;
        bus = ArchitectureBuilder.CreateMachineBus(profile.SystemCore, () =>
        {
            var starts = trigger();
            requests.Add(new(clock.TotalCycles, bus.Peek(ReuWriteAddress), starts));
            return starts;
        });
        var irq = new InterruptLine(InterruptType.Irq);
        Mos6569 video = hardware == true ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        var memory = new C64MemoryMap(video, new Sid6581(bus), new Mos6526(bus, irq), null,
            new Mos906114(bus), cia2Connected: false);
        bus.RegisterDevice(memory);

        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        { PC = start.Pc, A = start.A, X = start.X, Y = start.Y, S = start.S, P = start.P };
        var engine = new Mos6502.CycleExecution(cpu, typed.Add);
        byte? hardwareDmaByte = null;
        Func<byte?> lastDmaByte;
        Action arm;
        if (hardware.HasValue)
        {
            var reu = new Reu1764Controller(new byte[0x40000], address =>
            {
                Assert.Equal(ReuWriteAddress, address);
                var value = memory.ReadDma(address);
                Assert.Null(hardwareDmaByte);
                hardwareDmaByte = value;
                return value;
            }, (_, _) => Assert.Fail("The stash command must not write C64 memory."), irq, () => clock.TotalCycles);
            var port = new C64Reu1764Port(reu, C64PeripheralCatalog.Reu1764, video, () => engine.CanForceStealCurrentCycle);
            memory.ConnectCartridgeIo2(port);
            ReuTriggerLifecycleConfigureHardware(mode, reu, clock, port, video, bus);
            arm = () => reu.StoreRegister(1, 0x80);
            trigger = reu.TriggerFromCpuWrite;
            lastDmaByte = () => hardwareDmaByte;
        }
        else
        {
            ReuTriggerLifecycleConfigureFixture(bus, engine, mode, clock, out arm, out trigger, out lastDmaByte);
        }
        ReuTriggerLifecycleSeedClockedBus(bus, raw, requests, clock, engine);
        var actual = ReuTriggerLifecycleCaptureClocked(expected, typed, physical, cpu, clock, bus,
            lastDmaByte, mode, raw, arm, () => hardwareDmaByte = null);
        Assert.Equal(expected, actual);
        Assert.Equal(ReuLifecycleTriggers(raw, mode), requests);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect. Pin the two write clocks before device ownership and a later non-RMW STORE.</summary>
    private static ReuLifecycleGate[] ReuLifecycleOracle(RmwGate[] raw, string mode)
    {
        var old = raw[^3].Data;
        var final = raw[^2].Data;
        var result = global::System.String.Equals(mode, "dummy", global::System.StringComparison.Ordinal) ? old : final;
        var rows = raw[..^2].Select(gate => new ReuLifecycleGate(gate.Clock, ToReuLifecycleTransfer(gate),
            true, gate.Cpu, old, null)).ToList();
        rows.Add(new(raw[^2].Clock, global::System.String.Equals(mode, "dummy", global::System.StringComparison.Ordinal) ? null : ToReuLifecycleTransfer(raw[^2]),
            true, raw[^2].Cpu, result, null));
        var next = raw[^1].Cpu;
        var clock = raw[^1].Clock;
        if (mode is "dummy" or "result")
            rows.Add(new(clock++, null, false, next, result, result));
        var pc = next.Pc;
        rows.Add(new(clock++, new(Read, pc, 0x8D), true, next, result, null));
        rows.Add(new(clock++, new(Read, (ushort)(pc + 1), 0), true, next, result, null));
        rows.Add(new(clock++, new(Read, (ushort)(pc + 2), 0xFF), true, next, result, null));
        next = next with { Pc = (ushort)(pc + 3) };
        rows.Add(new(clock++, new(Write, ReuWriteAddress, next.A), true, next, next.A, null));
        rows.Add(new(clock, new(Read, next.Pc, 0xEA), true, next, next.A, null));
        return [.. rows];
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect. Check each and only physically delivered trigger write.</summary>
    private static DmaTrigger[] ReuLifecycleTriggers(RmwGate[] raw, string mode)
    {
        var old = raw[^3];
        var next = raw[^2];
        var successor = raw[^1];
        return mode switch
        {
            "dummy" => [new(old.Clock, old.Data, true), new(successor.Clock + 4, successor.Cpu.A, false)],
            "result" => [new(old.Clock, old.Data, false), new(next.Clock, next.Data, true), new(successor.Clock + 4, successor.Cpu.A, false)],
            _ => [new(old.Clock, old.Data, false), new(next.Clock, next.Data, false), new(successor.Clock + 3, successor.Cpu.A, false)]
        };
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Project the pinned RMW access including a consumed transfer-free write clock.</summary>
    private static Mos6502.BusCycleTransfer? ToReuLifecycleTransfer(RmwGate gate) =>
        gate.Access == RmwAccess.SuppressedWrite ? null : RmwCompletionTransfer(gate).Transfer;

    /// <summary>2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect. Program STA $FF00 immediately after the RMW.</summary>
    private static void SeedFollowingStore(Action<ushort, byte> write, ushort pc)
    {
        write(pc, 0x8D);
        write((ushort)(pc + 1), 0);
        write((ushort)(pc + 2), 0xFF);
        write((ushort)(pc + 3), 0xEA);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect. Controlled one-byte device exercising the production bus and arbitration seams.</summary>
    private sealed class ReuDmaFixture(IBus bus, Mos6502.CycleExecution cpu, bool enabled) : IClockedDevice, ICpuCycleStealer
    {
        private bool _armed;
        private bool _queued;
        public DeviceId Id => new(0x7313);
        public string Name => "One-byte expansion DMA fixture";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => false;
        public bool IsCpuCycleStealMandatory => LastTransferredByte.HasValue;
        public byte? LastTransferredByte { get; private set; }

        public void Arm() => _armed = enabled;

        public bool TryTrigger()
        {
            if (!_armed)
                return false;
            _armed = false;
            _queued = true;
            return true;
        }

        public void Tick()
        {
            LastTransferredByte = null;
            if (!_queued || !cpu.CanForceStealCurrentCycle)
                return;
            LastTransferredByte = bus.Read(ReuWriteAddress);
            _queued = false;
        }

        public void Reset()
        {
            _armed = false;
            _queued = false;
            LastTransferredByte = null;
        }
    }
    /// <summary>
    /// Check the unchanged REU trigger lifecycle observations and rejection controls.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="raw">Unchanged source-derived RMW gates.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="requests">Original trigger-request list shared with the existing callback.</param>
    /// <param name="reject">Original synchronous local rejection callback; it is never retained.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void ReuTriggerLifecycleCheckMock(ReuLifecycleGate[] expected, List<ReuLifecycleGate> mock,
        RmwGate[] raw, string mode, List<DmaTrigger> requests, Action<int, ReuLifecycleGate> reject)
    {
        Assert.Equal(expected, mock);
        Assert.Equal(ReuLifecycleTriggers(raw, mode), requests);
        var resultIndex = raw.Length - 2;
        reject(resultIndex, mock[resultIndex] with { Consumed = false });
        reject(mock.Count - 2, mock[^2] with { Bus = null });
        reject(mock.Count - 2, mock[^2] with { Host = (byte)(mock[^2].Host ^ 1) });
        if (mode is "dummy" or "result")
        {
            var dmaIndex = raw.Length - 1;
            reject(dmaIndex, mock[dmaIndex] with { DmaByte = null });
            reject(dmaIndex, mock[dmaIndex] with { Consumed = true });
            reject(resultIndex, mock[resultIndex] with { DmaByte = mock[dmaIndex].DmaByte });
        }
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(ReuLifecycleTriggers(raw, mode), requests.SkipLast(1)));
    }

    /// <summary>
    /// Configure the existing REU hardware fixture and source-ordered clock ownership in the original order.
    /// </summary>
    /// <remarks>2026-12-12, TR-REU1764-C64-001 ac-clock-ownership.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="reu">The existing REU controller instance.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="port">The existing REU bus port instance.</param>
    /// <param name="video">The existing video device instance.</param>
    /// <param name="bus">The original mapped bus instance.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void ReuTriggerLifecycleConfigureHardware(string mode, Reu1764Controller reu,
        SystemClock clock, C64Reu1764Port port, Mos6569 video, BasicBus bus)
    {
        if (!global::System.String.Equals(mode, "disabled", global::System.StringComparison.Ordinal))
            reu.Attach();
        clock.Register(port.BeforeVideo);
        clock.Register(video);
        // 2026-11-26, TR-REU1764-C64-001 ac-clock-ownership. Use the
        // board's pre-CPU DMA binding with the existing oracle clocks.
        clock.ConfigureSourceOrderedBus(video, () => video.NativeBaLow, port.TryOccupyBus);
        bus.Write(0, 0x07);
        bus.Write(1, 0x37);
        bus.Write(0xdf02, 0);
        bus.Write(0xdf03, 0xff);
        bus.Write(0xdf07, 1);
        bus.Write(0xdf08, 0);
        if (global::System.String.Equals(mode, "dummy", global::System.StringComparison.Ordinal))
            bus.Write(0xdf01, 0x80);
    }

    /// <summary>
    /// Seed the same mapped RMW and following STORE bytes before registering the staged CPU.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="bus">The original mapped bus instance.</param>
    /// <param name="raw">Unchanged source-derived RMW gates.</param>
    /// <param name="requests">Original trigger-request list shared with the existing callback.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="engine">The original staged CPU execution instance.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void ReuTriggerLifecycleSeedClockedBus(BasicBus bus, RmwGate[] raw,
        List<DmaTrigger> requests, SystemClock clock, Mos6502.CycleExecution engine)
    {
        bus.Write(0x0001, 0x34);
        bus.Write(0x0000, 0x07);
        foreach (var row in raw)
            if (row.Access is RmwAccess.Read or RmwAccess.DummyRead)
                bus.Write(row.Address, row.Data);
        SeedFollowingStore(bus.Write, raw[^1].Address);
        Assert.Empty(requests);
        clock.RegisterStagedCpu(engine);
    }

    /// <summary>
    /// Capture the same ordered clock observations while retaining the original DMA-byte storage owner.
    /// </summary>
    /// <remarks>2026-12-12, TR-REU1764-C64-001 ac-clock-ownership.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <param name="typed">Original typed CPU transfer capture list.</param>
    /// <param name="physical">Original physical bus transfer capture list.</param>
    /// <param name="cpu">Original current CPU or register storage; ref updates preserve the owner capture.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="bus">The original mapped bus instance.</param>
    /// <param name="lastDmaByte">Original selected DMA observation delegate, retaining its existing owner.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="raw">Unchanged source-derived RMW gates.</param>
    /// <param name="arm">Original selected REU arming delegate.</param>
    /// <param name="clearHardwareDmaByte">Synchronous callback that clears the original captured DMA-byte storage before each step.</param>
    /// <returns>The same values computed at the end of the original contiguous block.</returns>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static List<ReuLifecycleGate> ReuTriggerLifecycleCaptureClocked(ReuLifecycleGate[] expected,
        List<Mos6502.BusCycleTransfer> typed, List<C64CpuBusTransfer> physical, Mos6502 cpu,
        SystemClock clock, BasicBus bus, Func<byte?> lastDmaByte, string mode, RmwGate[] raw,
        Action arm, Action clearHardwareDmaByte)
    {
        List<ReuLifecycleGate> actual = [];
        foreach (var _ in expected)
        {
            typed.Clear();
            physical.Clear();
            clearHardwareDmaByte();
            var before = cpu.ExecutedCycles;
            clock.Step();
            var consumed = cpu.ExecutedCycles != before;
            Assert.Equal(before + (consumed ? 1 : 0), cpu.ExecutedCycles);
            Mos6502.BusCycleTransfer? access = null;
            if (typed.Count > 0)
            {
                var item = Assert.Single(typed);
                access = item;
                Assert.Equal(new C64CpuBusTransfer(item.Access is Write or DummyWrite, item.Address, item.Data),
                    Assert.Single(physical));
            }
            else
                Assert.Empty(physical);
            actual.Add(new(clock.TotalCycles, access, consumed, new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P),
                bus.Peek(ReuWriteAddress), lastDmaByte()));
            if (global::System.String.Equals(mode, "result", global::System.StringComparison.Ordinal) && clock.TotalCycles == raw[^3].Clock)
                arm();
        }
        return actual;
    }

    /// <summary>
    /// Apply the original single-row REU lifecycle rejection through the unchanged assertion seam.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="index">Original observation row index supplied to the local rejection callback.</param>
    /// <param name="corrupt">The same deliberately corrupted observation supplied to the original rejection callback.</param>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void ReuTriggerLifecycleRejectRow(int index, ReuLifecycleGate corrupt,
        List<ReuLifecycleGate> mock, ReuLifecycleGate[] expected)
    {
        var wrong = mock.ToArray();
        wrong[index] = corrupt;
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
    }

    /// <summary>
    /// Create the same REU DMA fixture and bind its original clock and observation callbacks.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="bus">The original mapped bus instance.</param>
    /// <param name="engine">The original staged CPU execution instance.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="arm">Original selected REU arming delegate.</param>
    /// <param name="trigger">Original selected REU trigger delegate; the out parameter writes the owning storage.</param>
    /// <param name="lastDmaByte">Original selected DMA observation delegate, retaining its existing owner.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void ReuTriggerLifecycleConfigureFixture(BasicBus bus, Mos6502.CycleExecution engine,
        string mode, SystemClock clock, out Action arm, out Func<bool> trigger, out Func<byte?> lastDmaByte)
    {
        var fixture = new ReuDmaFixture(bus, engine, !global::System.String.Equals(mode, "disabled", global::System.StringComparison.Ordinal));
        if (mode is "dummy" or "disabled")
            fixture.Arm();
        clock.Register(fixture);
        arm = fixture.Arm;
        trigger = fixture.TryTrigger;
        lastDmaByte = () => fixture.LastTransferredByte;
    }

    /// <summary>
    /// Create the original REU test clock at the unchanged elapsed-cycle boundary.
    /// </summary>
    /// <remarks>2026-12-12, TR-REU1764-C64-001 ac-clock-ownership.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <returns>The same values computed at the end of the original contiguous block.</returns>
    private static SystemClock ReuTriggerLifecycleCreateClock()
    {
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        return clock;
    }

}
