using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-STA-INDX-001 ac-pc/ac-bus-hold and
    /// FR-MOS6510-OP-NOP-IMPEA-001 ac-body-1/ac-successor.
    /// Select the held body clock or mandatory store and wrap the next PC.
    /// </summary>
    public static TheoryData<byte, string, string?, string, int> StoreNoopCompletionCases
    {
        get
        {
            var data = new TheoryData<byte, string, string?, string, int>();
            foreach (var row in StorePaths)
            {
                var (opcode, path, register) = row.Data;
                Add(opcode, path, register);
            }
            foreach (var row in NoopPaths)
            {
                var (opcode, path) = row.Data;
                Add(opcode, path, null);
            }
            return data;

            void Add(byte opcode, string path, string? register)
            {
                foreach (var mode in new[] { "mapped", "packed", "wrap" })
                {
                    if (global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) && (path.Contains("wrap", StringComparison.Ordinal) ||
                        path.Contains("cross", StringComparison.Ordinal) || path.EndsWith("-zero", StringComparison.Ordinal)))
                        continue;
                    var (rows, width) = StoreNoopCompletionFixture(opcode, path, register, mode, 0);
                    data.Add(opcode, path, register, mode, 0);
                    for (var hold = 7 + width; hold <= rows[^1].Clock; hold++)
                        data.Add(opcode, path, register, mode, hold);
                }
            }
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Model the selected store or NOP through its first successor grant.
    /// Acceptance: Reject a premature transfer, incorrect data or flags, a delayed
    /// write, and failure to commit the store PC before its body.
    /// </summary>
    /// <remarks>2026-12-12, TR-CYCLE-001 ac-04.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="path">Unchanged addressing or successor path identity.</param>
    /// <param name="register">Unchanged source register selector, or null for NOP.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="holdClock">Unchanged requested hold clock, or zero for no hold.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(StoreNoopCompletionCases))]
    public void StoreNoopCompletion_source_assertions_reject_wrong_mocks(byte opcode, string path,
        string? register, string mode, int holdClock)
    {
        var (pinned, width) = StoreNoopCompletionFixture(opcode, path, register, mode, holdClock);
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(pinned, width, packed, holdClock, advanceBeforeBody: register != null);
        var seeded = PrepareReadCompletionRam(pinned);
        Gate[] source;
        bool[] holdable;
        if (register is null)
        {
            source = RelocateNoop(ScriptNoop(opcode, path), pinned[0].Cpu.Pc, holdClock != 0);
            holdable = Enumerable.Repeat(true, source.Length).ToArray();
        }
        else
        {
            var (bus, ram) = PrepareStoreBus(pinned);
            (source, holdable) = ScriptStore(path, register, pinned[0].Cpu, bus, ram);
            Assert.Equal(pinned[^2].Transfer.Data, ram.Peek(pinned[^2].Transfer.Address));
        }
        List<ReadCompletionGate> mock = [];
        var delayed = 0;
        for (var index = 0; index < source.Length; index++)
        {
            var row = source[index];
            var nextOpcode = index == source.Length - 1;
            var pcAlreadyCommitted = nextOpcode || register != null && index == width;
            if (row.Clock == holdClock && holdable[index])
            {
                mock.Add(new(row.Clock, null, null, pcAlreadyCommitted ? row.Cpu : source[index - 1].Cpu));
                delayed++;
            }
            var direct = packed && (index < width || nextOpcode);
            var packet = direct && (index == 0 || nextOpcode)
                ? ((ushort Address, uint Bytes)?)(row.Transfer.Address, ReadSuccessorPacket(seeded, row.Transfer.Address)) : null;
            mock.Add(new(row.Clock + delayed, direct ? null : row.Transfer, packet, row.Cpu));
        }
        StoreNoopCompletionCheckMock(expected, mock, width, source);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Execute the same store or NOP case on the real staged CPU bus.
    /// Acceptance: Match the closing registers, physical reads and writes,
    /// and first granted mapped read or packed capture at the successor.
    /// </summary>
    [Theory]
    [MemberData(nameof(StoreNoopCompletionCases))]
    public void StoreNoopCompletion_clocked_sequences_match_source(byte opcode, string path,
        string? register, string mode, int holdClock)
    {
        var (pinned, width) = StoreNoopCompletionFixture(opcode, path, register, mode, holdClock);
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(pinned, width, packed, holdClock, advanceBeforeBody: register != null);
        AssertReadCompletion(expected, CaptureReadCompletion(pinned, pinned[0].Cpu, packed, holdClock, expected.Length));
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Use the native instruction width and exact source-gate fixture.</summary>
    private static (Gate[] Gates, int FetchWidth) StoreNoopCompletionFixture(byte opcode, string path, string? register,
        string mode, int holdClock)
    {
        var width = path.StartsWith("abs", StringComparison.Ordinal) ? 3 : 2;
        var length = global::System.String.Equals(path, "implied", global::System.StringComparison.Ordinal) ? 1 : width;
        var pc = global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) ? (ushort)(65536 - length) : LogicStartPc;
        var gates = register is null
            ? RelocateNoop(NoopOracle(opcode, path), pc, holdClock != 0)
            : StoreOracle(opcode, path, register, pc, holdClock != 0).Expected;
        return (gates, width);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-NOP-IMPEA-001 ac-successor/ac-preserve. Relocate instruction addresses and vary untouched flags.</summary>
    private static Gate[] RelocateNoop(Gate[] source, ushort pc, bool alternateInput)
    {
        return source.Select(row =>
        {
            var access = row.Transfer;
            if (access.Address is >= LogicStartPc and <= LogicStartPc + 3)
                access = access with { Address = unchecked((ushort)(pc + access.Address - LogicStartPc)) };
            var status = alternateInput ? (byte)(row.Cpu.P ^ 0xDF) : row.Cpu.P;
            var cpu = row.Cpu with { Pc = unchecked((ushort)(pc + row.Cpu.Pc - LogicStartPc)), P = status };
            return row with { Transfer = access, Cpu = cpu };
        }).ToArray();
    }
    /// <summary>
    /// Check the unchanged store/NOP completion sequence and all negative controls.
    /// </summary>
    /// <remarks>2026-12-12, TR-CYCLE-001 ac-04.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="width">Unchanged instruction fetch width.</param>
    /// <param name="source">Original independently scripted source gates.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void StoreNoopCompletionCheckMock(ReadCompletionGate[] expected,
        List<ReadCompletionGate> mock, int width, Gate[] source)
    {
        AssertReadCompletion(expected, mock);
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, mock.Take(mock.Count - 1)));
        var wrong = mock.ToArray();
        for (var index = width; index < mock.Count; index++)
        {
            var row = mock[index];
            wrong[index] = row with { Clock = row.Clock + 1 };
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
            wrong[index] = row with { Cpu = row.Cpu with { P = (byte)(row.Cpu.P ^ 1) } };
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
            wrong[index] = row with { Cpu = row.Cpu with { Pc = unchecked((ushort)(row.Cpu.Pc - 1)) } };
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
            if (row.Bus is { } access)
            {
                wrong[index] = row with { Bus = access with { Data = (byte)(access.Data ^ 1) } };
                Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
                wrong[index] = row with { Bus = access with { Access = access.Access == Read ? DummyRead : Read } };
            }
            else
            {
                wrong[index] = row with { Packet = null, Bus = source[^1].Transfer };
            }
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
            wrong[index] = row;
        }
    }

}
