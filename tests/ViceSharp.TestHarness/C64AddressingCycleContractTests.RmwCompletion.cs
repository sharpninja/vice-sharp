using ViceSharp.Chips.Cpu;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>2026-11-26, TR-CYCLE-001 ac-02/ac-04. Keep exact starting and ending values for each addressed RMW path.</summary>
    private sealed record RmwCompletionFixture(byte Opcode, string Path, byte Old, byte InitialP,
        byte Updated, byte NextP, byte? A, byte? NextA);

    private static readonly Lazy<RmwCompletionFixture[]> RmwCompletionFixtures = new(() =>
    [
        .. ReadModifyWritePaths.Select(row =>
        {
            var (opcode, path, old, p, updated, nextP) = row.Data;
            return new RmwCompletionFixture(opcode, path, old, p, updated, nextP, null, null);
        }),
        .. CombinedRmwPaths.Select(row =>
        {
            var (opcode, path, a, old, p, updated, nextA, nextP) = row.Data;
            return new RmwCompletionFixture(opcode, path, old, p, updated, nextP, a, nextA);
        })
    ]);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-write-old/ac-write-new
    /// and the 69 RMW siblings. Exercise both fetch paths, PC wrap,
    /// and an independent BA request on each body or successor slot.
    /// </summary>
    public static TheoryData<byte, string, int, string, int> RmwCompletionCases
    {
        get
        {
            var data = new TheoryData<byte, string, int, string, int>();
            for (var index = 0; index < RmwCompletionFixtures.Value.Length; index++)
            {
                var input = RmwCompletionFixtures.Value[index];
                foreach (var mode in new[] { "mapped", "packed", "wrap" })
                {
                    if (global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) && input.Path.Contains('-', StringComparison.Ordinal))
                        continue;
                    var (_, rows, width) = BuildRmwCompletionFixture(input, mode, 0);
                    data.Add(input.Opcode, input.Path, index, mode, 0);
                    for (var hold = 7 + width; hold <= rows[^1].Clock; hold++)
                        data.Add(input.Opcode, input.Path, index, mode, hold);
                }
            }
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-write-old/ac-write-new and TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Script RMW reads, transforms and writes with independent BA requests.
    /// Acceptance: Reject a different write kind, byte, address or closing state,
    /// a delayed write, a transfer on a denied read, and a missing successor.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ASL-ABS-001 ac-write-old.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="path">Unchanged addressing or successor path identity.</param>
    /// <param name="fixtureIndex">Unchanged selected fixture index.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="holdClock">Unchanged requested hold clock, or zero for no hold.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(RmwCompletionCases))]
    public void RmwCompletion_source_assertions_reject_wrong_mocks(byte opcode, string path,
        int fixtureIndex, string mode, int holdClock)
    {
        var input = RmwCompletionFixtures.Value[fixtureIndex];
        Assert.Equal((opcode, path), (input.Opcode, input.Path));
        var (start, fixtures, width) = BuildRmwCompletionFixture(input, mode, holdClock);
        var pinned = fixtures.Select(RmwCompletionTransfer).ToArray();
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(pinned, width, packed, holdClock);
        var (bus, ram) = PrepareRmwBus(fixtures);
        var (scripted, grantable) = ScriptRmw(opcode, path, start, bus, ram,
            input.A.HasValue ? (prior, cpu) => ModelCombinedRmw(opcode, prior, cpu) : null);
        if (fixtures[^2].Access == RmwAccess.Write)
            Assert.Equal(fixtures[^2].Data, ram.Peek(fixtures[^2].Address));
        var initialRam = PrepareReadCompletionRam(pinned);
        List<ReadCompletionGate> mock = [];
        var clocksHeld = 0;
        for (var index = 0; index < scripted.Length; index++)
        {
            var gate = RmwCompletionTransfer(scripted[index]);
            var successor = index == scripted.Length - 1;
            if (gate.Clock == holdClock && grantable[index])
            {
                mock.Add(new(gate.Clock, null, null, successor ? gate.Cpu : scripted[index - 1].Cpu));
                clocksHeld++;
            }
            var direct = packed && (index < width || successor);
            var packet = direct && (index == 0 || successor)
                ? ((ushort Address, uint Bytes)?)(gate.Transfer.Address, ReadSuccessorPacket(initialRam, gate.Transfer.Address)) : null;
            mock.Add(new(gate.Clock + clocksHeld, direct ? null : gate.Transfer, packet, gate.Cpu));
        }
        RmwCompletionCheckMock(expected, mock, width, pinned);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-write-old/ac-write-new and TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Bind the exact RMW fixtures to the real staged CPU and bus.
    /// Acceptance: Match both writes, each closing register and RAM value,
    /// and the clock effect of BA on reads and writes.
    /// </summary>
    [Theory]
    [MemberData(nameof(RmwCompletionCases))]
    public void RmwCompletion_clocked_sequences_match_source(byte opcode, string path,
        int fixtureIndex, string mode, int holdClock)
    {
        var input = RmwCompletionFixtures.Value[fixtureIndex];
        Assert.Equal((opcode, path), (input.Opcode, input.Path));
        var (start, fixtures, width) = BuildRmwCompletionFixture(input, mode, holdClock);
        var pinned = fixtures.Select(RmwCompletionTransfer).ToArray();
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(pinned, width, packed, holdClock);
        AssertReadCompletion(expected, CaptureReadCompletion(pinned, start, packed, holdClock, expected.Length));
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-write-old. Select a native fetch width and begin wrap cases at the last encoded bytes.</summary>
    private static (Registers Initial, RmwGate[] Gates, int Width) BuildRmwCompletionFixture(
        RmwCompletionFixture input, string mode, int holdClock)
    {
        var width = input.Path.StartsWith("abs", StringComparison.Ordinal) ? 3 : 2;
        var encodedWidth = global::System.String.Equals(input.Path, "acc", global::System.StringComparison.Ordinal) ? 1 : width;
        var pc = global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) ? (ushort)(65536 - encodedWidth) : LogicStartPc;
        var combinedArithmetic = input.A.HasValue && (input.Opcode >> 5) is 3 or 7;
        var mask = holdClock == 0 ? 0 : combinedArithmetic ? 0x14 : 0x54;
        var (initial, rows) = RmwOracle(input.Opcode, input.Path, input.Old, (byte)(input.InitialP ^ mask),
            input.Updated, (byte)(input.NextP ^ mask), input.A, input.NextA, pc);
        return (initial, rows, width);
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Preserve the ordinary and dummy access kinds in the shared clocked fixture.</summary>
    private static Gate RmwCompletionTransfer(RmwGate gate) =>
        Row(gate.Clock, gate.Access switch
        {
            RmwAccess.Read => Mos6502.BusCycleAccess.Read,
            RmwAccess.DummyRead => Mos6502.BusCycleAccess.DummyRead,
            RmwAccess.Write => Mos6502.BusCycleAccess.Write,
            RmwAccess.DummyWrite => Mos6502.BusCycleAccess.DummyWrite,
            _ => throw new InvalidOperationException("An ordinary RMW fixture must have a physical transfer.")
        }, gate.Address, gate.Data, gate.Cpu);
    /// <summary>
    /// Apply the unchanged RMW completion assertions, mutations and expected-rejection controls.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-ASL-ABS-001 ac-write-old.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="width">Unchanged instruction fetch width.</param>
    /// <param name="pinned">Unchanged pinned source gates.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void RmwCompletionCheckMock(ReadCompletionGate[] expected, List<ReadCompletionGate> mock,
        int width, Gate[] pinned)
    {
        AssertReadCompletion(expected, mock);
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, mock.Take(mock.Count - 1)));
        var wrong = mock.ToArray();
        wrong[^1] = mock[^1] with { Cpu = mock[^1].Cpu with { Pc = unchecked((ushort)(mock[^1].Cpu.Pc + 1)) } };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
        wrong[^1] = mock[^1];
        for (var index = width; index < mock.Count - 1; index++)
        {
            var gate = mock[index];
            if (gate.Bus is { } access)
            {
                wrong[index] = gate with { Bus = access with { Data = (byte)(access.Data ^ 1) } };
                Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
                wrong[index] = gate with { Bus = access with { Address = (ushort)(access.Address ^ 0x100) } };
                Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
                wrong[index] = gate with { Bus = access with { Access = access.Access == Mos6502.BusCycleAccess.Read
                    ? Mos6502.BusCycleAccess.DummyRead : Mos6502.BusCycleAccess.Read } };
                Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
            }
            else
            {
                wrong[index] = gate with { Bus = pinned[^1].Transfer };
                Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
            }
            wrong[index] = gate with { Clock = gate.Clock + 1 };
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
            wrong[index] = gate with { Cpu = gate.Cpu with { P = (byte)(gate.Cpu.P ^ 1) } };
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
            wrong[index] = gate;
        }
    }

}
