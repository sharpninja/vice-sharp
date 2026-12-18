using ViceSharp.Chips.Cpu;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Extend the per-byte transfer, index and status fixtures with mapped and packed
    /// successors, PC wrap, a withheld successor grant, and opposite preserved flags.
    /// </summary>
    public static TheoryData<byte, string, int, string, bool, bool> RegisterCompletionCases
    {
        get
        {
            var cases = new TheoryData<byte, string, int, string, bool, bool>();
            var transfers = TransferPaths.ToArray();
            var indexes = IndexPaths.ToArray();
            var flags = SimpleStatusPaths.ToArray();
            for (var index = 0; index < transfers.Length; index++)
                Add(transfers[index].Data.Item1, "transfer", index);
            for (var index = 0; index < indexes.Length; index++)
                Add(indexes[index].Data.Item1, "index", index);
            for (var index = 0; index < flags.Length; index++)
                Add(flags[index].Data.Item1, "status", index);

            return cases;

            void Add(byte opcode, string family, int index)
            {
                foreach (var mode in new[] { "mapped", "packed", "wrap" })
                foreach (var hold in new[] { false, true })
                foreach (var alternate in new[] { false, true })
                    cases.Add(opcode, family, index, mode, hold, alternate);
            }
        }
    }

    /// <summary>
    /// Use case: Register Completion source assertions reject wrong mocks.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Prove the transfer, index, status and successor assertions against an independent
    /// register file and bus script, with corrupted effects and missing or mistimed fetches.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-ISA-001 ac-01.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="family">Unchanged transfer, index or status case family.</param>
    /// <param name="index">Unchanged selected fixture index.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="alternate">Unchanged flag selecting the alternate preserved-register witness.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(RegisterCompletionCases))]
    public void RegisterCompletion_source_assertions_reject_wrong_mocks(byte opcode, string family,
        int index, string mode, bool hold, bool alternate)
    {
        var source = RegisterCompletionFixture(opcode, family, index, mode, alternate);
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(source, 2, packed, hold ? 9 : 0);
        var start = source[0].Cpu;
        var next = unchecked((ushort)(start.Pc + 1));
        var committed = RegisterCompletionModelRegisters(opcode, family, start, next);
        var memory = new Dictionary<ushort, byte> { [start.Pc] = opcode, [next] = 0xEA };
        memory[unchecked((ushort)(next + 1))] = 0x5D;
        memory[unchecked((ushort)(next + 2))] = 0xB6;
        List<ReadCompletionGate> mock =
        [
            ReadGate(7, start.Pc, start),
            packed ? new(8, null, null, start) : ReadGate(8, next, start)
        ];
        if (hold)
            mock.Add(new(9, null, null, committed));
        mock.Add(ReadGate(hold ? 10 : 9, next, committed));
        AssertReadCompletion(expected, mock);

        Reject(1, mock[1] with { Cpu = start with { Pc = next, P = (byte)(start.P ^ 1) } });
        if (hold)
            Reject(2, ReadGate(9, next, committed));
        var last = mock.Count - 1;
        Reject(last, mock[last] with { Cpu = committed with { Pc = start.Pc } });
        Reject(last, mock[last] with { Cpu = committed with { A = (byte)(committed.A ^ 1) } });
        Reject(last, mock[last] with { Cpu = committed with { X = (byte)(committed.X ^ 1) } });
        Reject(last, mock[last] with { Cpu = committed with { Y = (byte)(committed.Y ^ 1) } });
        Reject(last, mock[last] with { Cpu = committed with { S = (byte)(committed.S ^ 1) } });
        for (var bit = 0; bit < 8; bit++)
            Reject(last, mock[last] with { Cpu = committed with { P = (byte)(committed.P ^ (1 << bit)) } });
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, mock.Take(last)));

        ReadCompletionGate ReadGate(long clock, ushort address, Registers cpu)
        {
            var value = memory[address];
            if (!packed)
                return new(clock, new Mos6502.BusCycleTransfer(Read, address, value), null, cpu);
            var middle = memory[unchecked((ushort)(address + 1))];
            var high = memory[unchecked((ushort)(address + 2))];
            return new(clock, null, (address, (uint)(value | middle << 8 | high << 16)), cpu);
        }

        void Reject(int position, ReadCompletionGate bad)
        {
            var corrupt = mock.ToArray();
            corrupt[position] = bad;
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, corrupt));
        }
    }

    /// <summary>
    /// Use case: Register Completion clocked sequences match source.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Bind the same source cases and full-state assertions to the clocked CPU and physical bus.
    /// </summary>
    [Theory]
    [MemberData(nameof(RegisterCompletionCases))]
    public void RegisterCompletion_clocked_sequences_match_source(byte opcode, string family,
        int index, string mode, bool hold, bool alternate)
    {
        var source = RegisterCompletionFixture(opcode, family, index, mode, alternate);
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var holdClock = hold ? 9 : 0;
        var expected = ReadCompletionOracle(source, 2, packed, holdClock);
        AssertReadCompletion(expected, CaptureReadCompletion(source, source[0].Cpu, packed, holdClock, expected.Length));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01 and TR-CYCLE-001 ac-04.
    /// Relocate the pinned three-gate source fixtures and vary only bits the opcode preserves.
    /// </summary>
    private static Gate[] RegisterCompletionFixture(byte opcode, string family, int index, string mode,
        bool alternate)
    {
        Gate[] source;
        int preserved;
        if (global::System.String.Equals(family, "transfer", global::System.StringComparison.Ordinal))
        {
            var (code, from, to, input, p) = TransferPaths.ElementAt(index).Data;
            Assert.Equal(opcode, code);
            source = TransferOracle(code, from, to, input, p).Expected;
            preserved = global::System.String.Equals(to, "S", global::System.StringComparison.Ordinal) ? 0xDF : 0x5D;
        }
        else if (global::System.String.Equals(family, "index", global::System.StringComparison.Ordinal))
        {
            var (code, input, value, p) = IndexPaths.ElementAt(index).Data;
            Assert.Equal(opcode, code);
            source = IndexOracle(code, IndexStart(code, input), value, p);
            preserved = 0x5D;
        }
        else
        {
            var (code, input, p) = SimpleStatusPaths.ElementAt(index).Data;
            Assert.Equal(opcode, code);
            source = StatusOracle(code, input, p).Expected;
            preserved = code switch
            {
                0x18 or 0x38 => 0xDE,
                0xD8 or 0xF8 => 0xD7,
                0xB8 => 0x9F,
                _ => throw new ArgumentOutOfRangeException(nameof(opcode))
            };
        }

        var relocated = RelocateNoop(source, global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) ? ushort.MaxValue : LogicStartPc, false);
        return alternate
            ? relocated.Select(row => row with { Cpu = row.Cpu with { P = (byte)(row.Cpu.P ^ preserved) } }).ToArray()
            : relocated;
    }
    /// <summary>
    /// Compute the same independent transfer, index or status result before constructing bus observations.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-ISA-001 ac-01.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="family">Unchanged transfer, index or status case family.</param>
    /// <param name="start">Original starting register snapshot.</param>
    /// <param name="next">Original successor register state or address.</param>
    /// <returns>The same values computed at the end of the original contiguous block.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The original opcode switch rejects an unsupported byte.</exception>
    private static Registers RegisterCompletionModelRegisters(byte opcode, string family, Registers start, ushort next)
    {
        var registers = new Dictionary<char, byte>
        {
            ['A'] = start.A, ['X'] = start.X, ['Y'] = start.Y, ['S'] = start.S
        };
        var p = start.P;
        if (global::System.String.Equals(family, "status", global::System.StringComparison.Ordinal))
        {
            var bits = new System.Collections.BitArray(new[] { p });
            bits[opcode is 0x18 or 0x38 ? 0 : opcode == 0xB8 ? 6 : 3] = opcode is 0x38 or 0xF8;
            var result = new byte[1];
            bits.CopyTo(result, 0);
            p = result[0];
        }
        else
        {
            var (destination, value) = opcode switch
            {
                0x8A => ('A', registers['X']),
                0x98 => ('A', registers['Y']),
                0x9A => ('S', registers['X']),
                0xA8 => ('Y', registers['A']),
                0xAA => ('X', registers['A']),
                0xBA => ('X', registers['S']),
                0x88 => ('Y', unchecked((byte)(registers['Y'] - 1))),
                0xCA => ('X', unchecked((byte)(registers['X'] - 1))),
                0xC8 => ('Y', unchecked((byte)(registers['Y'] + 1))),
                0xE8 => ('X', unchecked((byte)(registers['X'] + 1))),
                _ => throw new ArgumentOutOfRangeException(nameof(opcode))
            };
            registers[destination] = value;
            if (destination != 'S')
                p = (byte)((p & 0x7D) | (value == 0 ? 2 : 0) | (value & 0x80));
        }

        var committed = new Registers(next, registers['A'], registers['X'], registers['Y'], registers['S'], p);
        return committed;
    }

}
