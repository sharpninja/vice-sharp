using ViceSharp.Chips.Cpu;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ARR-IMM-001 ac-decimal and FR-MOS6510-OP-ANE-IMM-001
    /// ac-rdy/ac-successor. Keep fixed results for both source paths where an operand hold matters.
    /// </summary>
    private sealed record ImmediateWitness(byte Opcode, Registers Start, byte Operand,
        byte A, byte X, byte P, byte HeldA, byte HeldP);

    private static readonly Lazy<ImmediateWitness[]> ImmediateWitnesses = new(BuildImmediateWitnesses);

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04 and FR-MOS6510-OP-LXA-IMM-001 ac-rdy.
    /// Test both fetch paths, wrap and each conditional or mandatory hold position.
    /// </summary>
    public static TheoryData<byte, int, string, int, bool> ImmediateCompletionCases
    {
        get
        {
            var cases = new TheoryData<byte, int, string, int, bool>();
            for (var index = 0; index < ImmediateWitnesses.Value.Length; index++)
            foreach (var mode in new[] { "mapped", "packed", "wrap" })
            {
                var opcode = ImmediateWitnesses.Value[index].Opcode;
                cases.Add(opcode, index, mode, 0, false);
                for (var hold = 7; hold <= 9; hold++)
                {
                    cases.Add(opcode, index, mode, hold, false);
                    cases.Add(opcode, index, mode, hold, true);
                }
            }
            return cases;
        }
    }

    /// <summary>
    /// Use case: Immediate Completion source assertions reject wrong mocks.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-ARR-IMM-001 ac-rotate/ac-binary/ac-decimal
    /// and FR-MOS6510-OP-ANE-IMM-001 ac-rdy/ac-result/ac-successor.
    /// Exercise the expected arithmetic and fetch boundary with an independent
    /// mock that reports the opcode marker, hold state and complete CPU state.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ANE-IMM-001 ac-rdy.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="witness">Unchanged selected fixture index.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="mandatory">Unchanged mandatory-hold case flag.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(ImmediateCompletionCases))]
    public void ImmediateCompletion_source_assertions_reject_wrong_mocks(byte opcode, int witness, string mode,
        int hold, bool mandatory)
    {
        var (pinned, sensitive) = ImmediateCompletionFixture(opcode, witness, mode, hold, mandatory);
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(pinned, 2, packed, hold);
        var marks = ImmediateMarkers(opcode, sensitive, hold);
        var start = pinned[0].Cpu;
        var ram = PrepareReadCompletionRam(pinned);
        var successor = unchecked((ushort)(start.Pc + 2));
        var operandAddress = unchecked((ushort)(start.Pc + 1));
        List<ReadCompletionGate> mock = [];
        List<(byte LastOpcode, bool HeldSensitiveCycle)> actualMarks = [];
        byte lastOpcode = 0;
        bool operandHeld = false;
        uint packet = 0;
        var clock = 7;

        AddHold(7, start);
        lastOpcode = ram.Peek(start.Pc);
        if (packed)
        {
            packet = ReadSuccessorPacket(ram, start.Pc);
            Emit(new(clock, null, (start.Pc, packet), start));
        }
        else
            Emit(MappedRead(start.Pc, start));
        if (hold == 8)
            operandHeld = sensitive;
        AddHold(8, start);
        var operand = packed ? (byte)(packet >> 8) : ram.Peek(operandAddress);
        Emit(packed ? new(clock, null, null, start) : MappedRead(operandAddress, start));

        var committed = ImmediateCompletionCommitResult(opcode, operand, start, successor, sensitive, ref operandHeld, ref lastOpcode);
        AddHold(9, committed);
        lastOpcode = ram.Peek(successor);
        Emit(packed ? new(clock, null, (successor, ReadSuccessorPacket(ram, successor)), committed)
            : MappedRead(successor, committed));

        ImmediateCompletionCheckMock(expected, mock, marks, actualMarks, hold, start, opcode, committed, Reject);
        ReadCompletionGate MappedRead(ushort address, Registers cpu) =>
            new(clock, new(Read, address, ram.Peek(address)), null, cpu);

        void AddHold(int slot, Registers cpu)
        {
            if (hold == slot)
                Emit(new(clock, null, null, cpu));
        }

        void Emit(ReadCompletionGate row)
        {
            mock.Add(row);
            actualMarks.Add((lastOpcode, operandHeld));
            clock++;
        }

        void Reject(int index, ReadCompletionGate corrupt)
        {
            ImmediateCompletionRejectRow(index, corrupt, mock, expected);
        }
    }

    /// <summary>
    /// Use case: Immediate Completion clocked sequences match source.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-ANE-IMM-001 and FR-MOS6510-OP-LXA-IMM-001
    /// ac-rdy/ac-successor. Read the real marker and temporary ownership latch
    /// at the same clock close as the mocked full-state and bus observations.
    /// </summary>
    [Theory]
    [MemberData(nameof(ImmediateCompletionCases))]
    public void ImmediateCompletion_clocked_sequences_match_source(byte opcode, int witness, string mode,
        int hold, bool mandatory)
    {
        var (pinned, sensitive) = ImmediateCompletionFixture(opcode, witness, mode, hold, mandatory);
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(pinned, 2, packed, hold);
        List<(byte LastOpcode, bool HeldSensitiveCycle)> markers = [];
        var actual = CaptureReadCompletion(pinned, pinned[0].Cpu, packed, hold, expected.Length, mandatory, engine =>
        {
            var state = engine.CaptureReplayState();
            markers.Add((state.LastOpcode, state.HeldSensitiveCycle));
        });
        AssertReadCompletion(expected, actual);
        Assert.Equal(ImmediateMarkers(opcode, sensitive, hold), markers);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ANE-IMM-001 ac-rdy/ac-successor. The special marker survives only the operand lane.</summary>
    private static (byte LastOpcode, bool HeldSensitiveCycle)[] ImmediateMarkers(byte opcode, bool sensitive, int hold)
    {
        List<(byte LastOpcode, bool HeldSensitiveCycle)> rows = [(opcode, false), (opcode, sensitive && hold == 8), (0xEA, false)];
        switch (hold)
        {
            case 7: rows.Insert(0, (0, false)); break;
            case 8: rows.Insert(1, (opcode, sensitive)); break;
            case 9: rows.Insert(2, (sensitive ? (byte)0x80 : opcode, false)); break;
        }
        return [.. rows];
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ARR-IMM-001 ac-decimal and FR-MOS6510-OP-SBX-IMM-001 ac-result. Supply fixed arithmetic and masking witnesses.</summary>
    private static ImmediateWitness[] BuildImmediateWitnesses()
    {
        var rows = UndocumentedImmediatePaths.Select(row =>
        {
            var (opcode, a, operand, p, nextA, nextX, nextP) = row.Data;
            return new ImmediateWitness(opcode, LogicStart with { A = a, P = p }, operand,
                nextA, nextX, nextP, nextA, nextP);
        }).ToList();
        rows.Add(new(0x6B, LogicStart with { A = 0xFF, P = 0x2C }, 0x05, 0x08, 3, 0x2C, 0x08, 0x2C));
        rows.Add(new(0x6B, LogicStart with { A = 0xFF, P = 0x2C }, 0x40, 0x20, 3, 0x6C, 0x20, 0x6C));
        foreach (byte p in new byte[] { 0xE4, 0xE5, 0xEC })
        {
            var flags = (byte)((p & 8) | 0x67);
            rows.Add(new(0xCB, LogicStart with { A = 0xFF, P = p }, 3, 0xFF, 0, flags, 0xFF, flags));
        }

        var baseStart = LogicStart with { A = 0, X = 0xFF, P = 0x25 };
        rows.Add(new(0x8B, baseStart, 1, 1, 0xFF, 0x25, 0, 0x27));
        rows.Add(new(0x8B, baseStart, 0xFF, 0xEF, 0xFF, 0xA5, 0xEE, 0xA5));
        rows.Add(new(0x8B, baseStart with { A = 1 }, 1, 1, 0xFF, 0x25, 1, 0x25));
        rows.Add(new(0x8B, baseStart with { A = 0x10, X = 0x55, P = 0xE9 }, 0xE1, 0x41, 0x55, 0x69, 0x40, 0x69));
        rows.Add(new(0xAB, baseStart, 1, 0, 0, 0x27, 0, 0x27));
        rows.Add(new(0xAB, baseStart, 0xFF, 0xEE, 0xEE, 0xA5, 0xEE, 0xA5));
        rows.Add(new(0xAB, baseStart with { A = 1 }, 1, 1, 1, 0x25, 1, 0x25));
        rows.Add(new(0xAB, baseStart with { A = 0x10, X = 0x55, P = 0xE9 }, 0xE1, 0xE0, 0xE0, 0xE9, 0xE0, 0xE9));
        return [.. rows];
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Relocate independent exact source rows and vary irrelevant flag values.</summary>
    private static (Gate[] Gates, bool Sensitive) ImmediateCompletionFixture(byte opcode, int witness, string mode,
        int hold, bool mandatory)
    {
        var entry = ImmediateWitnesses.Value[witness];
        Assert.Equal(opcode, entry.Opcode);
        var sensitive = opcode is 0x8B or 0xAB;
        var toggle = mandatory ? (sensitive ? 0x5D : opcode == 0x6B ? 0x14 : 0x54) : 0;
        var start = entry.Start with { Pc = global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) ? (ushort)0xFFFE : LogicStartPc,
            P = (byte)(entry.Start.P ^ toggle) };
        var held = sensitive && hold == 8;
        var final = start with { A = held ? entry.HeldA : entry.A, X = entry.X,
            P = (byte)((held ? entry.HeldP : entry.P) ^ toggle) };
        return (ReadPathOracle(opcode, "imm", entry.Operand, start, start, final), sensitive);
    }
    /// <summary>
    /// Calculate the independent immediate result and publish the same held-operand marker changes.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ANE-IMM-001 ac-rdy.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="operand">Operand byte already sampled by the independent script.</param>
    /// <param name="start">Original starting register snapshot.</param>
    /// <param name="successor">Original wrapped successor address.</param>
    /// <param name="sensitive">Whether the unchanged source case has a hold-sensitive operand.</param>
    /// <param name="operandHeld">Original captured operand-hold storage, updated at the same script point.</param>
    /// <param name="lastOpcode">Original captured opcode marker storage, updated at the same script point.</param>
    /// <returns>The same values computed at the end of the original contiguous block.</returns>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static Registers ImmediateCompletionCommitResult(byte opcode, byte operand, Registers start,
        ushort successor, bool sensitive, ref bool operandHeld, ref byte lastOpcode)
    {
        Registers result;
        if (sensitive)
        {
            var ane = opcode == 0x8B;
            var mask = ane && !operandHeld ? 239 : 238;
            var value = (byte)((start.A | mask) & operand & (ane ? start.X : 255));
            var p = (start.P & 0x7D) | (value & 0x80) | (value == 0 ? 2 : 0);
            result = start with { A = value, X = ane ? start.X : value, P = (byte)p };
            operandHeld = false;
            lastOpcode = 0x80;
        }
        else
            result = ModelUndocumentedImmediate(opcode, operand, start);
        var committed = result with { Pc = successor };
        return committed;
    }

    /// <summary>
    /// Apply the unchanged immediate completion assertions and all expected-rejection controls.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ANE-IMM-001 ac-rdy.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="marks">Unchanged source-derived expected marker observations.</param>
    /// <param name="actualMarks">Original independently scripted opcode and hold markers.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="start">Original starting register snapshot.</param>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="committed">Original committed register snapshot.</param>
    /// <param name="reject">Original synchronous local rejection callback; it is never retained.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void ImmediateCompletionCheckMock(ReadCompletionGate[] expected, List<ReadCompletionGate> mock,
        (byte LastOpcode, bool HeldSensitiveCycle)[] marks, List<(byte LastOpcode, bool HeldSensitiveCycle)> actualMarks,
        int hold, Registers start, byte opcode, Registers committed, Action<int, ReadCompletionGate> reject)
    {
        AssertReadCompletion(expected, mock);
        Assert.Equal(marks, actualMarks);
        var operandRow = hold is 7 or 8 ? 2 : 1;
        reject(operandRow, mock[operandRow] with { Cpu = committed });
        var finalRow = mock.Count - 1;
        reject(finalRow, mock[finalRow] with { Cpu = committed with { A = (byte)(committed.A ^ 1) } });
        reject(finalRow, mock[finalRow] with { Cpu = committed with { X = (byte)(committed.X ^ 1) } });
        for (var bit = 0; bit < 8; bit++)
            reject(finalRow, mock[finalRow] with { Cpu = committed with { P = (byte)(committed.P ^ (1 << bit)) } });
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, mock.Take(finalRow)));
        if (hold != 0)
        {
            var heldRow = hold - 7;
            reject(heldRow, mock[heldRow] with { Bus = new(Read, start.Pc, opcode) });
            var wrongMarker = actualMarks.ToArray();
            var original = wrongMarker[heldRow];
            wrongMarker[heldRow] = ((byte)(original.LastOpcode ^ 1), original.HeldSensitiveCycle);
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(marks, wrongMarker));
            wrongMarker[heldRow] = (original.LastOpcode, !original.HeldSensitiveCycle);
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(marks, wrongMarker));
        }
    }

    /// <summary>
    /// Apply the original single-row immediate negative control through the unchanged assertion seam.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ANE-IMM-001 ac-rdy.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="index">Original observation row index supplied to the local rejection callback.</param>
    /// <param name="corrupt">The same deliberately corrupted observation supplied to the original rejection callback.</param>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void ImmediateCompletionRejectRow(int index, ReadCompletionGate corrupt,
        List<ReadCompletionGate> mock, ReadCompletionGate[] expected)
    {
        var wrong = mock.ToArray();
        wrong[index] = corrupt;
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
    }

}
