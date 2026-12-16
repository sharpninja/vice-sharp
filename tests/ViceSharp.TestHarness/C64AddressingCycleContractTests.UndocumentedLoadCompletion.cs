using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-LAX-INDX-001 and FR-MOS6510-OP-LAS-ABSY-001
    /// ac-address/ac-registers/ac-successor, TR-CYCLE-001 ac-04.
    /// Execute each undocumented memory-load source fixture across valid fetch paths
    /// and independently withheld reads after the instruction packet.
    /// </summary>
    public static TheoryData<byte, string, byte, byte, byte, string, int> UndocumentedLoadCompletionCases
    {
        get
        {
            var bases = UndocumentedLoadPaths.Select(row => row.Data).ToList();
            foreach (var row in UndocumentedLoadPaths.Where(row => global::System.String.Equals(row.Data.Item2, "absy", global::System.StringComparison.Ordinal)))
            {
                var (opcode, _, data, result, p) = row.Data;
                bases.Add((opcode, "absy-zero", data, result, p));
            }

            var cases = new TheoryData<byte, string, byte, byte, byte, string, int>();
            foreach (var (opcode, path, data, result, p) in bases)
            foreach (var mode in new[] { "mapped", "packed", "wrap" })
            {
                // Use ordinary address fixtures at PC wrap to keep the successor
                // storage independent of addressing-wrap fixture bytes.
                if (global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) && path.Contains('-', StringComparison.Ordinal))
                    continue;
                var (pinned, width) = UndocumentedLoadCompletionFixture(opcode, path, data, result, p, mode, 0);
                cases.Add(opcode, path, data, result, p, mode, 0);
                for (var hold = 7 + width; hold <= pinned[^1].Clock; hold++)
                    cases.Add(opcode, path, data, result, p, mode, hold);
            }
            return cases;
        }
    }

    /// <summary>
    /// Use case: Undocumented Load Completion source assertions reject wrong mocks.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-LAX-INDX-001 and FR-MOS6510-OP-LAS-ABSY-001
    /// ac-address/ac-registers/ac-successor. Prove intermediate X, flag preservation,
    /// address path, and mapped or packed successor checks with independent mocks.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-LAX-INDX-001 ac-registers.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="path">Unchanged addressing or successor path identity.</param>
    /// <param name="data">Original independently selected data byte.</param>
    /// <param name="result">Unchanged independently expected result byte.</param>
    /// <param name="p">Original independently selected flag result.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(UndocumentedLoadCompletionCases))]
    public void UndocumentedLoadCompletion_source_assertions_reject_wrong_mocks(byte opcode, string path,
        byte data, byte result, byte p, string mode, int hold)
    {
        var (pinned, width) = UndocumentedLoadCompletionFixture(opcode, path, data, result, p, mode, hold);
        var start = pinned[0].Cpu;
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(pinned, width, packed, hold);
        var (script, operand) = ScriptReadPath(path, start, pinned);
        var las = opcode == 0xBB;
        var loaded = las ? (byte)(start.S & operand) : operand;
        if (!las)
            script[^2] = script[^2] with { Cpu = start with { X = loaded } };
        var flags = (byte)((start.P & 0x7D) | (loaded == 0 ? 2 : 0) | (loaded & 0x80));
        var committed = start with { Pc = script[^1].Transfer.Address, A = loaded, X = loaded,
            S = las ? loaded : start.S, P = flags };
        script[^1] = script[^1] with { Cpu = committed };

        var ram = PrepareReadCompletionRam(pinned);
        List<ReadCompletionGate> mock = [];
        for (var index = 0; index < script.Length; index++)
        {
            var row = script[index];
            var successor = index == script.Length - 1;
            if (row.Clock == hold)
                mock.Add(new(row.Clock, null, null, successor ? committed : script[index - 1].Cpu));
            var packetPhase = packed && (index < width || successor);
            var packet = packetPhase && (index == 0 || successor)
                ? ((ushort, uint)?)(row.Transfer.Address, ReadSuccessorPacket(ram, row.Transfer.Address)) : null;
            mock.Add(new(row.Clock + (hold > 0 && row.Clock >= hold ? 1 : 0),
                packetPhase ? null : row.Transfer, packet, row.Cpu));
        }

        AssertReadCompletion(expected, mock);
        for (var index = width; index < mock.Count - 1; index++)
        {
            var row = mock[index];
            if (row.Bus is { } access)
            {
                Reject(index, row with { Bus = access with { Address = (ushort)(access.Address ^ 1) } });
                Reject(index, row with { Bus = access with { Data = (byte)(access.Data ^ 1) } });
                Reject(index, row with { Bus = access with { Access = access.Access == Read ? DummyRead : Read } });
            }
            else
                Reject(index, row with { Bus = script[^2].Transfer });
        }

        UndocumentedLoadCompletionCheckState(mock, hold, script, committed, expected, Reject);
        void Reject(int index, ReadCompletionGate bad)
        {
            var corrupt = mock.ToArray();
            corrupt[index] = bad;
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, corrupt));
        }
    }

    /// <summary>
    /// Use case: Undocumented Load Completion clocked sequences match source.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-LAX-INDX-001 and FR-MOS6510-OP-LAS-ABSY-001
    /// ac-address/ac-registers/ac-successor. Bind the same observations to the
    /// clocked CPU, physical reads and direct instruction capture.
    /// </summary>
    [Theory]
    [MemberData(nameof(UndocumentedLoadCompletionCases))]
    public void UndocumentedLoadCompletion_clocked_sequences_match_source(byte opcode, string path,
        byte data, byte result, byte p, string mode, int hold)
    {
        var (pinned, width) = UndocumentedLoadCompletionFixture(opcode, path, data, result, p, mode, hold);
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(pinned, width, packed, hold);
        AssertReadCompletion(expected, CaptureReadCompletion(pinned, pinned[0].Cpu, packed, hold, expected.Length));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-LAX-INDX-001 and FR-MOS6510-OP-LAS-ABSY-001
    /// ac-registers/ac-successor. Keep the VICE LAX data-gate X separate from the
    /// successor state. LAS samples old S and writes all three destinations after the read.
    /// </summary>
    private static (Gate[] Gates, int Width) UndocumentedLoadCompletionFixture(byte opcode, string path,
        byte data, byte result, byte p, string mode, int hold)
    {
        var width = path.StartsWith("abs", StringComparison.Ordinal) ? 3 : 2;
        var pc = global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) ? (ushort)(65536 - width) : LogicStartPc;
        var start = LoadCompareStart(path, "A", pc, null);
        var toggle = hold == 0 ? 0 : 0x5D;
        start = start with { P = (byte)(start.P ^ toggle) };
        var las = opcode == 0xBB;
        var close = las ? start : start with { X = result };
        var next = start with { A = result, X = result, S = las ? result : start.S, P = (byte)(p ^ toggle) };
        return (ReadPathOracle(opcode, path, data, start, close, next), width);
    }
    /// <summary>
    /// Check the same undocumented-load data/successor states and expected-rejection controls.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-LAX-INDX-001 ac-registers.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="script">Original independently scripted gates.</param>
    /// <param name="committed">Original committed register snapshot.</param>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <param name="reject">Original synchronous local rejection callback; it is never retained.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void UndocumentedLoadCompletionCheckState(List<ReadCompletionGate> mock, int hold,
        Gate[] script, Registers committed, ReadCompletionGate[] expected, Action<int, ReadCompletionGate> reject)
    {
        var dataIndex = mock.Count - (hold == script[^1].Clock ? 3 : 2);
        reject(dataIndex, mock[dataIndex] with { Cpu = committed });
        reject(dataIndex, mock[dataIndex] with { Cpu = mock[dataIndex].Cpu with { X = (byte)(mock[dataIndex].Cpu.X ^ 1) } });
        if (hold == script[^1].Clock)
            reject(mock.Count - 2, mock[^2] with { Bus = script[^1].Transfer });
        reject(mock.Count - 1, mock[^1] with { Cpu = committed with { S = (byte)(committed.S ^ 1) } });
        reject(mock.Count - 1, mock[^1] with { Cpu = committed with { A = (byte)(committed.A ^ 1) } });
        for (var bit = 0; bit < 8; bit++)
            reject(mock.Count - 1, mock[^1] with { Cpu = committed with { P = (byte)(committed.P ^ (1 << bit)) } });
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, mock.Take(mock.Count - 1)));
    }

}
