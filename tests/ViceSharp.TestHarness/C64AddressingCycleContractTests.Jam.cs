using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    private sealed record JamGate(long Clock, Mos6502.BusCycleTransfer? Access, Registers Cpu, bool Jammed, bool? Holdable);
    private const ushort JamPc = 0xE120;
    /// <summary>Initial scripted register fixture for JAM contracts.</summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action: Preserve fixture values and make their static dependency order explicit in one partial declaration.</remarks>
    private static readonly Registers JamStart = new(JamPc, 0x31, 3, 5, 0xF8, 0x25);
    /// <summary>Host-action register fixture derived from the initialized JAM register fixture.</summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action: Preserve fixture values and make their static dependency order explicit in one partial declaration.</remarks>
    private static readonly Registers JamHostStart = JamStart with { P = 0xA1 };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Each jam byte persists after an ordinary, two-byte or three-byte
    /// opcode replaces the original instruction in memory.
    /// ac-fetch, ac-jam-latch, ac-repeat and reset vector coverage.
    /// Machine actions, mapped traps and interrupt suppression remain open.
    /// FR-MOS6510-OP-JAM-IMP02-001 and TEST-MOS6510-OP-JAM-IMP02-001.
    /// FR-MOS6510-OP-JAM-IMP12-001 and TEST-MOS6510-OP-JAM-IMP12-001.
    /// FR-MOS6510-OP-JAM-IMP22-001 and TEST-MOS6510-OP-JAM-IMP22-001.
    /// FR-MOS6510-OP-JAM-IMP32-001 and TEST-MOS6510-OP-JAM-IMP32-001.
    /// FR-MOS6510-OP-JAM-IMP42-001 and TEST-MOS6510-OP-JAM-IMP42-001.
    /// FR-MOS6510-OP-JAM-IMP52-001 and TEST-MOS6510-OP-JAM-IMP52-001.
    /// FR-MOS6510-OP-JAM-IMP62-001 and TEST-MOS6510-OP-JAM-IMP62-001.
    /// FR-MOS6510-OP-JAM-IMP72-001 and TEST-MOS6510-OP-JAM-IMP72-001.
    /// FR-MOS6510-OP-JAM-IMP92-001 and TEST-MOS6510-OP-JAM-IMP92-001.
    /// FR-MOS6510-OP-JAM-IMPB2-001 and TEST-MOS6510-OP-JAM-IMPB2-001.
    /// FR-MOS6510-OP-JAM-IMPD2-001 and TEST-MOS6510-OP-JAM-IMPD2-001.
    /// FR-MOS6510-OP-JAM-IMPF2-001 and TEST-MOS6510-OP-JAM-IMPF2-001.
    /// </summary>
    public static IEnumerable<object[]> JamCases =>
        new byte[] { 0x02, 0x12, 0x22, 0x32, 0x42, 0x52, 0x62, 0x72, 0x92, 0xB2, 0xD2, 0xF2 }
            .SelectMany(opcode => new[] { opcode, (byte)0xA9, (byte)0xAD }, (opcode, replacement) => new object[] { opcode, replacement });

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// Use case: Model a JAM followed by live memory changes.
    /// Acceptance: Check the repeated fetch and idle clocks, the saved
    /// operation and the unchanged architectural state until reset.
    /// </summary>
    [Theory]
    [MemberData(nameof(JamCases))]
    public void Jam_source_assertions_reject_wrong_mocks(byte opcode, byte replacement)
    {
        var expected = JamOracle(opcode, replacement);
        var (bus, ram) = PrepareJamBus(opcode);
        List<JamGate> script = [];
        for (var pass = 0; pass < 2; pass++)
        {
            if (pass != 0)
                ram.Write(JamPc, replacement);
            var live = Sample(JamPc, pass != 0);
            Sample(JamPc + 1, pass != 0);
            if (live == 0xAD)
                Sample(JamPc + 2, true);
            script.Add(new(7 + script.Count, null, JamStart, true, false));
        }
        var mock = script.ToArray();
        Assert.Equal(expected, mock);
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock[..^1]));
        RejectJam(expected, mock, 2, mock[2] with { Jammed = false });
        RejectJam(expected, mock, 2, mock[2] with { Holdable = true });
        RejectJam(expected, mock, 2, mock[2] with { Access = mock[1].Access });
        RejectJam(expected, mock, mock.Length - 1, mock[^1] with { Cpu = JamStart with { A = 0x71, Pc = JamPc + 2 } });
        var resetLow = bus.Read(0xFFFC);
        var resetHigh = bus.Read(0xFFFD);
        var resetPc = (ushort)(resetLow + 256 * resetHigh);
        CheckJamReset([new(false, 0xFFFC, resetLow), new(false, 0xFFFD, resetHigh)], resetPc, jammed: false);
        Assert.ThrowsAny<XunitException>(() =>
            CheckJamReset([new(false, 0xFFFD, resetHigh), new(false, 0xFFFC, resetLow)], resetPc, jammed: false));
        Assert.ThrowsAny<XunitException>(() =>
            CheckJamReset([new(false, 0xFFFC, resetLow), new(false, 0xFFFD, resetHigh)], resetPc, jammed: true));

        byte Sample(ushort address, bool jammed)
        {
            var value = bus.Read(address);
            script.Add(new(7 + script.Count, new(Read, address, value), JamStart, jammed, true));
            return value;
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Execute real JAM with a mid-jam memory change and reset.
    /// Acceptance: Refetch live bytes, keep the jammed operation, and
    /// resume only after clearing the latch and reading the reset vector.
    /// </summary>
    [Theory]
    [MemberData(nameof(JamCases))]
    public void Jam_clocked_sequences_match_source(byte opcode, byte replacement) =>
        AssertJamClocked(opcode, JamOracle(opcode, replacement), replacement);

    private static JamGate[] JamOracle(byte opcode, byte replacement)
    {
        var extra = replacement == 0xAD;
        List<JamGate> rows =
        [
            JamRead(7, JamPc, opcode, JamStart),
            JamRead(8, JamPc + 1, 0x71, JamStart),
            new(9, null, JamStart, true, false),
            JamRead(10, JamPc, replacement, JamStart, jammed: true),
            JamRead(11, JamPc + 1, 0x71, JamStart, jammed: true)
        ];
        if (extra)
            rows.Add(JamRead(12, JamPc + 2, 0x85, JamStart, jammed: true));
        rows.Add(new(extra ? 13 : 12, null, JamStart, true, false));
        return [.. rows];
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04.
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-substitute.
    /// Use case: Check the ROM trap outcomes using independent fake mapping and trap data.
    /// Acceptance: Reject calling a disallowed handler, repeating the opcode fetch,
    /// skipping the late JSR high-byte read or advancing after an unmatched trap.
    /// </summary>
    /// <param name="outcome">The scripted ROM-trap outcome.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [InlineData("disallowed")]
    [InlineData("unmatched")]
    [InlineData("handled")]
    [InlineData("immediate")]
    [InlineData("absolute")]
    [InlineData("jsr")]
    public void Trap_source_assertions_reject_wrong_mocks(string outcome)
    {
        var (bus, _) = PrepareJamBus(0x02);
        var mapping = !global::System.String.Equals(outcome, "disallowed", global::System.StringComparison.Ordinal);
        var calls = 0;
        var expected = TrapOracle(outcome);
        List<JamGate> mock =
        [
            JamRead(7, JamPc, bus.Read(JamPc), JamStart),
            JamRead(8, JamPc + 1, bus.Read(JamPc + 1), JamStart)
        ];
        var trap = mapping ? MockHandler() : uint.MaxValue;
        if (trap == uint.MaxValue)
        {
            mock.Add(new(9, null, JamStart, true, false));
        }
        else if (trap == 0)
        {
            mock.Add(JamRead(9, 0xC400, bus.Read(0xC400), JamStart with { A = 0x28, Pc = 0xC400 }, holdable: null));
        }
        else if (trap % 256 == 0xA9)
        {
            var a = (byte)(trap / 256);
            mock.Add(JamRead(9, JamPc + 2, bus.Read(JamPc + 2), JamStart with { A = a, Pc = JamPc + 2 }, holdable: null));
        }
        else if (trap % 256 == 0x20)
        {
            AppendMockJamTrapJsr(trap, bus, mock);
        }
        else
        {
            var address = (ushort)(trap / 256);
            var a = bus.Read(address);
            mock.Add(JamRead(9, address, a, JamStart with { A = a }, holdable: null));
            mock.Add(JamRead(10, JamPc + 3, bus.Read(JamPc + 3), JamStart with { A = a, P = 0xA5, Pc = JamPc + 3 }));
        }
        Assert.Equal(expected, mock);
        AssertTrapCalls(outcome, calls);
        Assert.ThrowsAny<XunitException>(() => AssertTrapCalls(outcome, 1 - calls));
        RejectJam(expected, [.. mock], 2, mock[2] with { Access = mock[1].Access });
        RejectJam(expected, [.. mock], 2, mock[2] with { Jammed = !mock[2].Jammed });
        RejectJam(expected, [.. mock], 2, mock[2] with { Cpu = mock[2].Cpu with { A = (byte)(mock[2].Cpu.A ^ 1) } });
        if (global::System.String.Equals(outcome, "jsr", global::System.StringComparison.Ordinal))
        {
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, mock.Where(row => row.Clock != 12)));
            RejectJam(expected, [.. mock], 5, JamRead(12, JamPc + 2, 0x43, mock[5].Cpu));
            RejectJam(expected, [.. mock], 6, JamRead(13, 0x4320, 0x91, mock[6].Cpu with { Pc = 0x4320 }));
        }

        uint MockHandler()
        {
            calls++;
            return outcome switch
            {
                "handled" => 0,
                "immediate" => 0x000042A9,
                "absolute" => 0x004320AD,
                "jsr" => 0x00432020,
                _ => uint.MaxValue
            };
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and FR-MOS6510-OP-JAM-IMP02-001.
    /// Use case: Check mapped permission and all trap outcomes through the CPU.
    /// Acceptance: Match the typed and physical bus rows, resume PC, state
    /// and handler call count for each supplied mapping and trap result.
    /// </summary>
    /// <param name="outcome">The scripted ROM-trap outcome.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [InlineData("disallowed")]
    [InlineData("unmatched")]
    [InlineData("handled")]
    [InlineData("immediate")]
    [InlineData("absolute")]
    [InlineData("jsr")]
    public void Trap_clocked_sequences_match_source(string outcome)
    {
        var calls = 0;
        var mappingChecks = 0;
        var jamPrompts = 0;
        AssertJamClocked(0x02, TrapOracle(outcome), configure: engine =>
        {
            engine.SelectJamHostAction = _ =>
            {
                jamPrompts++;
                return Mos6502.CycleExecution.JamHostAction.Continue;
            };
            engine.IsRomTrapAllowed = address =>
            {
                Assert.Equal(JamPc, address);
                mappingChecks++;
                return !global::System.String.Equals(outcome, "disallowed", global::System.StringComparison.Ordinal);
            };
            engine.HandleRomTrap = cpu =>
            {
                calls++;
                switch (outcome)
                {
                    case "handled":
                        cpu.A = 0x28;
                        cpu.PC = 0xC400;
                        return 0;
                    case "immediate": return 0x000042A9;
                    case "absolute": return 0x004320AD;
                    case "jsr": return 0x00432020;
                    default: return uint.MaxValue;
                }
            };
        });
        Assert.Equal(1, mappingChecks);
        AssertTrapCalls(outcome, calls);
        Assert.Equal(outcome is "disallowed" or "unmatched" ? 1 : 0, jamPrompts);
    }

    private static void AssertJamClocked(byte opcode, JamGate[] expected, byte? replacement = null,
        Action<Mos6502.CycleExecution>? configure = null)
    {
        var (bus, ram) = PrepareJamBus(opcode);
        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = JamStart.Pc, A = JamStart.A, X = JamStart.X, Y = JamStart.Y,
            S = JamStart.S, P = JamStart.P
        };
        var engine = new Mos6502.CycleExecution(cpu, typed.Add);
        configure?.Invoke(engine);
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        clock.RegisterStagedCpu(engine);
        List<JamGate> actual = [];
        foreach (var row in expected)
        {
            if (row.Clock == 10 && replacement is byte changed)
                ram.Write(JamPc, changed);
            bool? holdable = row.Holdable.HasValue ? engine.CanStealCurrentCycle : null;
            if (holdable.HasValue)
                Assert.Equal(holdable.Value, engine.CanForceStealCurrentCycle);
            clock.Step();
            Mos6502.BusCycleTransfer? access = typed.Count == 0 ? null : Assert.Single(typed);
            if (access is Mos6502.BusCycleTransfer observed)
                Assert.Equal(new C64CpuBusTransfer(observed.Access is Write or DummyWrite,
                    observed.Address, observed.Data), Assert.Single(physical));
            else
                Assert.Empty(physical);
            actual.Add(new(clock.TotalCycles, access, new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P),
                engine.IsJammed, holdable));
            typed.Clear();
            physical.Clear();
        }
        Assert.Equal(expected, actual.ToArray());
        if (replacement.HasValue)
        {
            engine.Reset();
            CheckJamReset([.. physical], cpu.PC, engine.IsJammed);
            physical.Clear();
            Assert.Empty(typed);
            clock.Step();
            Assert.Equal(new Mos6502.BusCycleTransfer(Read, 0x9234, 0xEA), Assert.Single(typed));
            Assert.False(engine.IsJammed);
        }
    }

    private static JamGate[] TrapOracle(string outcome)
    {
        JamGate[] tail = outcome switch
        {
            "disallowed" or "unmatched" => [new(9, null, JamStart, true, false)],
            "handled" => [JamRead(9, 0xC400, 0xEA, JamStart with { A = 0x28, Pc = 0xC400 }, holdable: null)],
            "immediate" => [JamRead(9, JamPc + 2, 0x85, JamStart with { A = 0x42, Pc = JamPc + 2 }, holdable: null)],
            "absolute" =>
            [
                JamRead(9, 0x4320, 0x91, JamStart with { A = 0x91 }, holdable: null),
                JamRead(10, JamPc + 3, 0xEA, JamStart with { A = 0x91, P = 0xA5, Pc = JamPc + 3 })
            ],
            "jsr" =>
            [
                new(9, new(DummyRead, 0x01F8, 0x5A), JamStart, false, null),
                new(10, new(Write, 0x01F8, 0xE1), JamStart with { Pc = 0xE122, S = 0xF7 }, false, false),
                new(11, new(Write, 0x01F7, 0x22), JamStart with { Pc = 0xE122, S = 0xF6 }, false, false),
                JamRead(12, 0xE122, 0x85, JamStart with { Pc = 0xE122, S = 0xF6 }),
                JamRead(13, 0x8520, 0xEA, JamStart with { Pc = 0x8520, S = 0xF6 })
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(outcome))
        };
        return [JamRead(7, JamPc, 0x02, JamStart), JamRead(8, JamPc + 1, 0x71, JamStart), .. tail];
    }

    private static JamGate JamRead(long clock, ushort address, byte value, Registers cpu,
        bool jammed = false, bool? holdable = true) => new(clock, new(Read, address, value), cpu, jammed, holdable);

    private static void CheckJamReset(C64CpuBusTransfer[] transfers, ushort pc, bool jammed)
    {
        C64CpuBusTransfer[] expected = [new(false, 0xFFFC, 0x34), new(false, 0xFFFD, 0x92)];
        Assert.Equal(expected, transfers);
        Assert.Equal(0x9234, pc);
        Assert.False(jammed);
    }

    private static (BasicBus Bus, SimpleRam Ram) PrepareJamBus(byte opcode)
    {
        var ram = new SimpleRam();
        ram.LoadRom(JamPc, [opcode, 0x71, 0x85, 0xEA]);
        ram.LoadRom(0xFFFC, [0x34, 0x92]);
        ram.Write(0x9234, 0xEA);
        ram.Write(0xC400, 0xEA);
        ram.Write(0x4320, 0x91);
        ram.Write(0x01F8, 0x5A);
        ram.Write(0x8520, 0xEA);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);
        return (bus, ram);
    }

    /// <summary>Checks the scripted trap-handler invocation count.</summary>
    /// <param name="outcome">The scripted ROM-trap outcome.</param>
    /// <param name="calls">The observed trap-handler invocation count.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static void AssertTrapCalls(string outcome, int calls) => Assert.Equal(global::System.String.Equals(outcome, "disallowed", global::System.StringComparison.Ordinal) ? 0 : 1, calls);

    private static void RejectJam(JamGate[] expected, JamGate[] mock, int index, JamGate wrong)
    {
        var changed = (JamGate[])mock.Clone();
        changed[index] = wrong;
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(expected, changed));
    }

    /// <summary>Appends the original substituted-JSR mock rows with its stack callback and register cell kept together.</summary>
    /// <param name="mock">The original scripted observation list.</param>
    /// <param name="bus">The original test bus.</param>
    /// <param name="trap">The scripted trap replacement.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void AppendMockJamTrapJsr(uint trap, BasicBus bus, List<JamGate> mock)
    {
        var stack = (ushort)(0x100 + JamStart.S);
        mock.Add(new(9, new(DummyRead, stack, bus.Read(stack)), JamStart, false, null));
        var returnPc = (ushort)(JamPc + 2);
        var state = JamStart with { Pc = returnPc };
        Push((byte)(returnPc / 256));
        Push((byte)returnPc);
        var high = bus.Read(returnPc);
        mock.Add(JamRead(12, returnPc, high, state));
        var target = (ushort)(high * 256 + (byte)(trap / 256));
        mock.Add(JamRead(13, target, bus.Read(target), state with { Pc = target }));

        void Push(byte data)
        {
            var address = (ushort)(0x100 + state.S);
            bus.Write(address, data);
            state = state with { S = (byte)(state.S - 1) };
            mock.Add(new(7 + mock.Count, new(Write, address, data), state, false, false));
        }
    }

}
