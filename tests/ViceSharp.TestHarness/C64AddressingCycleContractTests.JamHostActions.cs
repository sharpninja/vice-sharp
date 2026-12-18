using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    private enum JamEventKind { Read, Prompt, Idle, Monitor, PowerUp, BoardReset }

    private sealed record JamHostEvent(long Clock, JamEventKind Kind, Registers Cpu,
        ushort Address = 0, byte Value = 0);

    private static readonly Registers JamMonitorState = new(0x9040, 0xA8, 0x52, 0xB4, 0xEF, 0x66);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action and its siblings.
    /// Exercise every JAM opcode with each of the four mainc64cpu.c JAM macro outcomes.
    /// </summary>
    public static TheoryData<byte, string> JamHostActions
    {
        get
        {
            var result = new TheoryData<byte, string>();
            foreach (var row in JamCases)
            {
                var opcode = (byte)row[0];
                if (opcode != (byte)row[1])
                    continue;
                foreach (var action in new[] { "continue", "monitor", "reset", "power-cycle" })
                    result.Add(opcode, action);
            }
            return result;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action and its siblings.
    /// Use case: A JAM dispatch selects one host action after the fetch.
    /// Acceptance: Discriminate duplicate prompts, extra idle clocks, lost monitor changes,
    /// reset order, or altered vector, registers, or clocks before the successor fetch.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="action">The selected JAM host action.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(JamHostActions))]
    public void JamHostActions_source_assertions_reject_wrong_mocks(byte opcode, string action)
    {
        var expected = JamHostOracle(opcode, action);
        var actual = ScriptJamHostAction(opcode, action);
        Assert.Equal(expected, actual);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, actual[..^1]));
        JamHostEvent[] repeatedPrompt = [.. actual[..3], actual[2], .. actual[3..]];
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, repeatedPrompt));
        for (var i = 0; i < actual.Length; i++)
        {
            var item = actual[i];
            Reject(i, item with { Clock = item.Clock + 1 });
            Reject(i, item with { Cpu = item.Cpu with { A = (byte)(item.Cpu.A ^ 1) } });
            Reject(i, item with { Kind = item.Kind == JamEventKind.Idle ? JamEventKind.Prompt : JamEventKind.Idle });
            if (item.Kind == JamEventKind.Read)
            {
                Reject(i, item with { Address = (ushort)(item.Address ^ 1) });
                Reject(i, item with { Value = (byte)(item.Value ^ 1) });
            }
        }
        if (global::System.String.Equals(action, "power-cycle", global::System.StringComparison.Ordinal))
        {
            var reversed = (JamHostEvent[])actual.Clone();
            (reversed[3], reversed[4]) = (reversed[4], reversed[3]);
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, reversed));
        }

        void Reject(int index, JamHostEvent replacement)
        {
            var wrong = (JamHostEvent[])actual.Clone();
            wrong[index] = replacement;
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, wrong));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action and its siblings.
    /// Use case: Select a host action after a JAM through the staged C64 CPU clock.
    /// Acceptance: Retain the mock gate's event sequence and check real phase-one
    /// ticks, physical reads and board power-up before the reset vector.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="action">The selected JAM host action.</param>
    /// <exception cref="ArgumentOutOfRangeException">The original fixture rejects an unsupported scenario.</exception>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(JamHostActions))]
    public void JamHostActions_clocked_sequences_match_source(byte opcode, string action)
    {
        var expected = JamHostOracle(opcode, action);
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        var (bus, vic, memory, powerOnByte, retainedByte) = CreateJamHostBoardFixture(opcode);
        var devices = new DeviceRegistry();
        devices.Add(memory, DeviceRole.SystemRam);
        devices.Add(vic, DeviceRole.VideoChip);
        var events = new List<JamHostEvent>();
        var phaseOneClocks = new List<long>();
        Mos6502 cpu = null!;
        cpu = new Mos6502(new C64CpuBusCapture(bus, transfer =>
        {
            Assert.False(transfer.IsWrite);
            events.Add(new(clock.TotalCycles, JamEventKind.Read, CurrentRegisters(), transfer.Address, transfer.Data));
        }));
        SetRegisters(JamHostStart);
        cpu.RomTrapAdmission = memory.AllowsRomTrap;
        var resetSourceClock = -1L;
        var machine = new Machine(new C64Descriptor(), bus, clock, devices, cpu);
        clock.ResetBoardAfterJam = (adapter, powerUp) =>
        {
            resetSourceClock = clock.TotalCycles;
            machine.PrepareC64JamReset(adapter, powerUp);
        };
        clock.Register(new JamBoardClockProbe(() => phaseOneClocks.Add(clock.TotalCycles), () =>
        {
            var ram = memory.Span[0x4000];
            Assert.Equal(global::System.String.Equals(action, "power-cycle", global::System.StringComparison.Ordinal) ? powerOnByte : retainedByte, ram);
            if (ram == powerOnByte)
                events.Add(new(resetSourceClock, JamEventKind.PowerUp, CurrentRegisters()));
            events.Add(new(clock.TotalCycles, JamEventKind.BoardReset, CurrentRegisters()));
        }));
        var execution = new Mos6502.CycleExecution(cpu)
        {
            SelectJamHostAction = _ =>
            {
                events.Add(new(clock.TotalCycles, JamEventKind.Prompt, CurrentRegisters()));
                return action switch
                {
                    "continue" => Mos6502.CycleExecution.JamHostAction.Continue,
                    "monitor" => ImportMonitor(),
                    "reset" => Mos6502.CycleExecution.JamHostAction.ResetCpu,
                    "power-cycle" => Mos6502.CycleExecution.JamHostAction.PowerCycle,
                    _ => throw new ArgumentOutOfRangeException(nameof(action))
                };
            }
        };
        clock.RegisterStagedCpu(execution);
        RunAndAssertJamHostAction(action, clock, events, phaseOneClocks, expected, execution, memory, powerOnByte, retainedByte, CurrentRegisters);
        Registers CurrentRegisters() => new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
        void SetRegisters(Registers registers)
        {
            SetJamRegisters(cpu, registers);
        }
        Mos6502.CycleExecution.JamHostAction ImportMonitor()
        {
            return ImportJamHostMonitor(clock, events, SetRegisters, CurrentRegisters);
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
    /// Probe actual phase-one advancement and the board reset boundary.
    /// </summary>
    private sealed class JamBoardClockProbe(Action tick, Action reset) : IClockedDevice
    {
        public DeviceId Id => new(0x7101);
        public string Name => "JAM board clock probe";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public void Tick() => tick();
        public void Reset() => reset();
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
    /// Ordered source witnesses from mainc64cpu.c JAM and cpu_reset, 6510dtvcore.c
    /// DO_INTERRUPT, and machine.c machine_jam. Reset loads the two vector bytes
    /// while the native CPU clock is six, then sets I and refetches.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="action">The selected JAM host action.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static JamHostEvent[] JamHostOracle(byte opcode, string action)
    {
        JamHostEvent[] prefix =
        [
            new(7, JamEventKind.Read, JamHostStart, JamPc, opcode),
            new(8, JamEventKind.Read, JamHostStart, JamPc + 1, 0x71),
            new(8, JamEventKind.Prompt, JamHostStart)
        ];
        JamHostEvent[] reset =
        [
            new(6, JamEventKind.BoardReset, JamHostStart),
            new(6, JamEventKind.Read, JamHostStart, 0xFFFC, 0x34),
            new(6, JamEventKind.Read, JamHostStart, 0xFFFD, 0x92),
            new(7, JamEventKind.Read, JamHostStart with { Pc = 0x9234, P = 0xA5 }, 0x9234, 0xEA)
        ];
        if (global::System.String.Equals(action, "reset", global::System.StringComparison.Ordinal))
            return [.. prefix, .. reset];
        if (global::System.String.Equals(action, "power-cycle", global::System.StringComparison.Ordinal))
            return [.. prefix, new(8, JamEventKind.PowerUp, JamHostStart), .. reset];
        if (global::System.String.Equals(action, "monitor", global::System.StringComparison.Ordinal))
        {
            return
            [
                .. prefix,
                new(8, JamEventKind.Monitor, JamMonitorState),
                new(9, JamEventKind.Read, JamMonitorState, 0x9040, 0xEA),
                new(10, JamEventKind.Read, JamMonitorState, 0x9041, 0x19),
                new(11, JamEventKind.Idle, JamMonitorState)
            ];
        }
        return
        [
            .. prefix,
            new(9, JamEventKind.Idle, JamHostStart),
            new(10, JamEventKind.Read, JamHostStart, JamPc, opcode),
            new(11, JamEventKind.Read, JamHostStart, JamPc + 1, 0x71),
            new(12, JamEventKind.Idle, JamHostStart)
        ];
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
    /// Exercise the source rules with a scripted host response and test RAM.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="action">The selected JAM host action.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static JamHostEvent[] ScriptJamHostAction(byte opcode, string action)
    {
        var (bus, ram) = PrepareJamBus(opcode);
        ram.LoadRom(0x9040, [0xEA, 0x19]);
        var cpu = JamHostStart;
        long clock = 6;
        List<JamHostEvent> events = [];
        Read(cpu.Pc);
        Read((ushort)(cpu.Pc + 1));
        events.Add(new(clock, JamEventKind.Prompt, cpu));

        if (action is "reset" or "power-cycle")
        {
            if (global::System.String.Equals(action, "power-cycle", global::System.StringComparison.Ordinal))
                events.Add(new(clock, JamEventKind.PowerUp, cpu));
            clock = 6;
            events.Add(new(clock, JamEventKind.BoardReset, cpu));
            var low = Read(0xFFFC, advance: false);
            var high = Read(0xFFFD, advance: false);
            cpu = cpu with { Pc = (ushort)(low + 256 * high), P = (byte)(cpu.P | 4) };
            Read(cpu.Pc);
        }
        else
        {
            if (global::System.String.Equals(action, "monitor", global::System.StringComparison.Ordinal))
            {
                cpu = JamMonitorState;
                events.Add(new(clock, JamEventKind.Monitor, cpu));
            }
            else
            {
                events.Add(new(++clock, JamEventKind.Idle, cpu));
            }
            Read(cpu.Pc);
            Read((ushort)(cpu.Pc + 1));
            events.Add(new(++clock, JamEventKind.Idle, cpu));
        }
        return [.. events];

        byte Read(ushort address, bool advance = true)
        {
            if (advance)
                clock++;
            var value = bus.Read(address);
            events.Add(new(clock, JamEventKind.Read, cpu, address, value));
            return value;
        }
    }

    /// <summary>Creates the original JAM host-action board and verifies its seeded ROM bytes.</summary>
    /// <param name="opcode">The JAM opcode byte.</param>
    /// <returns>The same board objects and original power-on and retained RAM bytes.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static (BasicBus Bus, Mos6569 Vic, C64MemoryMap Memory, byte PowerOnByte, byte RetainedByte) CreateJamHostBoardFixture(byte opcode)
    {
        var irq = new InterruptLine(InterruptType.Irq);
        var bus = new BasicBus();
        var vic = new Mos6569(bus, irq);
        var memory = new C64MemoryMap(vic, new Sid6581(bus), new Mos6526(bus, irq),
            null, new Mos906114(bus) { InputPullUp = 0x17 }, cia2Connected: false);
        bus.RegisterDevice(memory);
        var kernal = new byte[0x2000];
        kernal[JamPc - 0xE000] = opcode;
        kernal[JamPc + 1 - 0xE000] = 0x71;
        kernal[0x1FFC] = 0x34;
        kernal[0x1FFD] = 0x92;
        memory.LoadKernalRom(kernal);
        var cartridge = new byte[0x2000];
        cartridge[0x1040] = 0xEA;
        cartridge[0x1041] = 0x19;
        cartridge[0x1234] = 0xEA;
        memory.AttachCartridge(cartridge, CartridgeMappingMode.Standard8K);
        Assert.Equal(opcode, bus.Peek(JamPc));
        Assert.Equal(0x34, bus.Peek(0xFFFC));
        var powerOnByte = memory.Span[0x4000];
        var retainedByte = (byte)(powerOnByte ^ 0xFF);
        memory.Span[0x4000] = retainedByte;
        return (bus, vic, memory, powerOnByte, retainedByte);
    }

    /// <summary>Runs the original number of host-action clocks and applies the unchanged event and RAM assertions.</summary>
    /// <param name="retainedByte">The deliberate retained RAM byte.</param>
    /// <param name="execution">The original staged CPU engine.</param>
    /// <param name="events">The existing event list.</param>
    /// <param name="powerOnByte">The original power-on RAM byte.</param>
    /// <param name="clock">The staged machine clock.</param>
    /// <param name="phaseOneClocks">The existing phase-one observations.</param>
    /// <param name="CurrentRegisters">The original register reader retaining its captured CPU cell.</param>
    /// <param name="action">The selected JAM host action.</param>
    /// <param name="expected">The unchanged pinned oracle rows.</param>
    /// <param name="memory">The original machine memory.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void RunAndAssertJamHostAction(string action, SystemClock clock, List<JamHostEvent> events, List<long> phaseOneClocks, JamHostEvent[] expected, Mos6502.CycleExecution execution, C64MemoryMap memory, byte powerOnByte, byte retainedByte, Func<Registers> CurrentRegisters)
    {
        var steps = action switch { "continue" => 6, "monitor" => 5, _ => 4 };
        for (var i = 0; i < steps; i++)
        {
            var before = events.Count;
            clock.Step();
            if (events.Count == before || events[^1].Kind == JamEventKind.Prompt)
                events.Add(new(clock.TotalCycles, JamEventKind.Idle, CurrentRegisters()));
        }

        Assert.Equal(expected, events.ToArray());
        Assert.Equal(expected.Where(row => row.Kind == JamEventKind.Idle ||
            (row.Kind == JamEventKind.Read && row.Clock != 6)).Select(row => row.Clock), phaseOneClocks);
        Assert.Equal(action is "continue" or "monitor", execution.IsJammed);
        Assert.Equal(global::System.String.Equals(action, "power-cycle", global::System.StringComparison.Ordinal) ? powerOnByte : retainedByte, memory.Span[0x4000]);
    }

    /// <summary>Runs the original monitor import through the existing captured register callbacks.</summary>
    /// <param name="CurrentRegisters">The original register-read callback.</param>
    /// <param name="clock">The machine clock.</param>
    /// <param name="events">The original event list.</param>
    /// <param name="SetRegisters">The original register-write callback.</param>
    /// <returns>The unchanged monitor host-action result.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static Mos6502.CycleExecution.JamHostAction ImportJamHostMonitor(SystemClock clock, List<JamHostEvent> events, Action<Registers> SetRegisters, Func<Registers> CurrentRegisters)
    {
        SetRegisters(JamMonitorState);
        events.Add(new(clock.TotalCycles, JamEventKind.Monitor, CurrentRegisters()));
        return Mos6502.CycleExecution.JamHostAction.Monitor;
    }

}
