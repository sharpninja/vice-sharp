using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    private enum ReadOperation { Logic, Load, Compare, Bit }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Retain each opcode's independent input and expected gate states.</summary>
    private sealed record ReadFamilyFixture(byte Opcode, string Path, byte Operand, ReadOperation Operation,
        string Register, Registers Start, Registers DataClose, Registers Completed);

    private static readonly Lazy<ReadFamilyFixture[]> ReadFamilyFixtures = new(BuildReadFamilyFixtures);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02, TR-CYCLE-001 ac-04.
    /// Exercise both fetch paths and wrap for each bitwise, load, compare
    /// and BIT fixture. Independently hold each post-fetch read.
    /// </summary>
    /// <value>The original ordered source-derived theory inputs.</value>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    public static TheoryData<byte, string, int, string, int> ReadFamilyCompletionCases
    {
        get
        {
            var data = new TheoryData<byte, string, int, string, int>();
            for (var index = 0; index < ReadFamilyFixtures.Value.Length; index++)
            {
                var fixture = ReadFamilyFixtures.Value[index];
                foreach (var mode in new[] { "mapped", "packed", "wrap" })
                {
                    if (global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) && fixture.Path.Contains('-', StringComparison.Ordinal))
                        continue;
                    var (gates, width) = BuildReadFamilyOracle(fixture, mode, 0);
                    data.Add(fixture.Opcode, fixture.Path, index, mode, 0);
                    for (var hold = 7 + width; hold <= gates[^1].Clock; hold++)
                        data.Add(fixture.Opcode, fixture.Path, index, mode, hold);
                }
            }
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02, TR-CYCLE-001 ac-04.
    /// Use case: Script the decoded operand path and gate-specific result.
    /// Acceptance: Match the separate pinned observations and reject incorrect
    /// bus kind, byte, register state, hold, or successor fetch source.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="fixtureIndex">The index of the original source-derived fixture.</param>
    /// <param name="mode">The original mapped or packed fetch mode.</param>
    /// <param name="holdClock">The selected held bus clock, or zero for no hold.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(ReadFamilyCompletionCases))]
    public void ReadFamilyCompletion_source_assertions_reject_wrong_mocks(byte opcode, string path,
        int fixtureIndex, string mode, int holdClock)
    {
        var fixture = ReadFamilyFixtures.Value[fixtureIndex];
        Assert.Equal((opcode, path), (fixture.Opcode, fixture.Path));
        var (pinned, width) = BuildReadFamilyOracle(fixture, mode, holdClock);
        var start = pinned[0].Cpu;
        var expected = ReadCompletionOracle(pinned, width, global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal), holdClock);
        var scripted = fixture.Operation switch
        {
            ReadOperation.Logic => ScriptLogic(opcode, path, start, pinned),
            ReadOperation.Load => ScriptLoadCompare(path, fixture.Register, false, start, pinned),
            ReadOperation.Compare => ScriptLoadCompare(path, fixture.Register, true, start, pinned),
            _ => ScriptBitRead(path, start, pinned)
        };

        var ram = PrepareReadCompletionRam(pinned);
        List<ReadCompletionGate> mock = [];
        for (var index = 0; index < scripted.Length; index++)
        {
            var row = scripted[index];
            var nextOpcode = index == scripted.Length - 1;
            if (row.Clock == holdClock)
                mock.Add(new(row.Clock, null, null, nextOpcode ? row.Cpu : scripted[index - 1].Cpu));
            var direct = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal) && (index < width || nextOpcode);
            var packet = direct && (index == 0 || nextOpcode)
                ? ((ushort Address, uint Bytes)?)(row.Transfer.Address, ReadSuccessorPacket(ram, row.Transfer.Address)) : null;
            mock.Add(new(row.Clock + (holdClock != 0 && row.Clock >= holdClock ? 1 : 0),
                direct ? null : row.Transfer, packet, row.Cpu));
        }

        AssertReadCompletion(expected, mock);
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, mock.Take(mock.Count - 1)));
        var wrong = mock.ToArray();
        wrong[^1] = wrong[^1] with { Cpu = wrong[^1].Cpu with { P = (byte)(wrong[^1].Cpu.P ^ 2) } };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
        wrong[^1] = mock[^1] with { Bus = null, Packet = null };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
        wrong[^1] = mock[^1];
        for (var index = width; index < mock.Count - 1; index++)
        {
            var row = mock[index];
            if (row.Bus is { } access)
            {
                wrong[index] = row with { Bus = access with { Access = access.Access == Read ? DummyRead : Read } };
                Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
                wrong[index] = row with { Bus = access with { Data = (byte)(access.Data ^ 1) } };
            }
            else
                wrong[index] = row with { Bus = scripted[^1].Transfer };
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
            wrong[index] = row;
        }
        var dataIndex = mock.Count - (holdClock == pinned[^1].Clock ? 3 : 2);
        wrong[dataIndex] = wrong[dataIndex] with { Cpu = mock[^1].Cpu };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02 and TR-CYCLE-001 ac-04.
    /// Use case: Exercise the same exact observations on the staged CPU.
    /// Acceptance: Verify physical reads, packed captures, preserved state,
    /// exact register publication clocks, and the next opcode address.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="fixtureIndex">The index of the original source-derived fixture.</param>
    /// <param name="mode">The original mapped or packed fetch mode.</param>
    /// <param name="holdClock">The selected held bus clock, or zero for no hold.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(ReadFamilyCompletionCases))]
    public void ReadFamilyCompletion_clocked_sequences_match_source(byte opcode, string path,
        int fixtureIndex, string mode, int holdClock)
    {
        var fixture = ReadFamilyFixtures.Value[fixtureIndex];
        Assert.Equal((opcode, path), (fixture.Opcode, fixture.Path));
        var (pinned, width) = BuildReadFamilyOracle(fixture, mode, holdClock);
        var expected = ReadCompletionOracle(pinned, width, global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal), holdClock);
        AssertReadCompletion(expected, CaptureReadCompletion(pinned, pinned[0].Cpu, global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal), holdClock, expected.Length));
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Reuse fixed decoded operands and extend each status leaf across the addressing modes.</summary>
    private static ReadFamilyFixture[] BuildReadFamilyFixtures()
    {
        var fixtures = new HashSet<ReadFamilyFixture>();
        foreach (var row in LogicPaths)
        {
            var (opcode, path, a, operand, result) = row.Data;
            AddLogic(opcode, path, a, operand, result);
            if (a != 0x65 || operand != 0xF0)
                continue;
            if (path is "absx" or "absy")
                AddLogic(opcode, path + "-zero", a, operand, result);
            switch (opcode >> 5)
            {
                case 0: AddLogic(opcode, path, 0, 0, 0); AddLogic(opcode, path, 0x11, 2, 0x13); break;
                case 1: AddLogic(opcode, path, 0x80, 1, 0); AddLogic(opcode, path, 0xF0, 0x81, 0x80); break;
                case 2: AddLogic(opcode, path, 0xA5, 0xA5, 0); AddLogic(opcode, path, 0x81, 0x80, 1); break;
            }
        }
        foreach (var row in LoadComparePaths)
        {
            var (opcode, path, register, compare, operand, flags, pc, comparedValue) = row.Data;
            if (pc != LogicStartPc)
                continue;
            AddLoadCompare(opcode, path, register, compare, operand, flags, comparedValue);
            if (compare)
                AddLoadCompare(opcode, path, register, true, 0, 0xED, 0x80);
        }
        foreach (var row in BitPaths)
        {
            var (opcode, path, a, operand, p, next) = row.Data;
            var start = LogicStart with { A = a, P = p };
            fixtures.Add(new(opcode, path, operand, ReadOperation.Bit, "A", start, start, start with { P = next }));
        }
        return fixtures.ToArray();

        void AddLogic(byte opcode, string path, byte a, byte operand, byte result)
        {
            var start = LoadCompareStart(path, "A", LogicStartPc, a);
            var status = result == 0 ? (byte)0x6F : result >= 0x80 ? (byte)0xED : (byte)0x6D;
            fixtures.Add(new(opcode, path, operand, ReadOperation.Logic, "A", start, start, start with { A = result, P = status }));
        }

        void AddLoadCompare(byte opcode, string path, string register, bool compare, byte operand, byte flags, byte? compared)
        {
            var start = LoadCompareStart(path, register, LogicStartPc, compared);
            var pinned = LoadCompareOracle(opcode, path, register, compare, operand, flags, start);
            fixtures.Add(new(opcode, path, operand, compare ? ReadOperation.Compare : ReadOperation.Load,
                register, start, pinned[^2].Cpu, pinned[^1].Cpu));
        }
    }

    /// <summary>2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02. Retain each operation's unused flags and original register timing.</summary>
    /// <param name="fixture">The independently selected source-derived fixture.</param>
    /// <param name="mode">The original mapped or packed fetch mode.</param>
    /// <param name="holdClock">The selected held bus clock, or zero for no hold.</param>
    /// <returns>The original ordered rows and instruction width.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static (Gate[] Gates, int Width) BuildReadFamilyOracle(ReadFamilyFixture fixture, string mode, int holdClock)
    {
        var width = fixture.Path.StartsWith("abs", StringComparison.Ordinal) ? 3 : 2;
        var pc = global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) ? (ushort)(65536 - width) : LogicStartPc;
        var preserved = fixture.Operation switch { ReadOperation.Compare => 0x5C, ReadOperation.Bit => 0x1D, _ => 0x5D };
        var toggle = holdClock == 0 ? 0 : preserved;
        Registers InitialFlags(Registers registers) => registers with { Pc = pc, P = (byte)(registers.P ^ toggle) };
        return (ReadPathOracle(fixture.Opcode, fixture.Path, fixture.Operand, InitialFlags(fixture.Start),
            InitialFlags(fixture.DataClose), InitialFlags(fixture.Completed)), width);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-BIT-ZP-001 ac-bit-flags. Build the scripted N, V and Z values independently.</summary>
    private static Gate[] ScriptBitRead(string path, Registers start, Gate[] expected)
    {
        var (rows, value) = ScriptReadPath(path, start, expected);
        var p = (start.P & 0x3D) + 128 * (value / 128) + 64 * (value / 64 % 2) + ((start.A & value) == 0 ? 2 : 0);
        rows[^1] = rows[^1] with { Cpu = start with { Pc = rows[^1].Transfer.Address, P = (byte)p } };
        return rows;
    }
}
