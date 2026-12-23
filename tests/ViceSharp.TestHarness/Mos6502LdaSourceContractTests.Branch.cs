using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record BranchLeaf(ushort Pc, sbyte Displacement, bool SupportsPackedFetch = true);
    private sealed record BranchObservation(Observation Cpu, bool[] ClosingDelay, bool RetiredDelay,
        (int Clock, ushort Target, int ClosedClocks)[] Jumps, int[] OverflowSamples);

    private static readonly BranchLeaf[] BranchLeaves =
    [
        new(0x0410, 0), new(0x0430, 2), new(0x0420, -2),
        new(0x04FC, 127), new(0x0502, -128),
        new(0xFFFF, -1, false), new(0xFFFC, 4, false), new(0xFFFE, -2, false)
    ];

    /// <summary>2026-12-18. Cross branch predicates, signed displacement boundaries, board and fetch profile.</summary>
    public static IEnumerable<object[]> RelativeBranchCases()
    {
        byte[] opcodes = [0x10, 0x30, 0x50, 0x70, 0x90, 0xB0, 0xD0, 0xF0];
        foreach (var opcode in opcodes)
        for (var leaf = 0; leaf < BranchLeaves.Length; leaf++)
        foreach (var flagSet in new[] { false, true })
        {
            yield return [opcode, leaf, flagSet, "1541", false, false];
            yield return [opcode, leaf, flagSet, "vic20", false, false];
            yield return [opcode, leaf, flagSet, "vic20ntsc", false, false];
            if (BranchLeaves[leaf].SupportsPackedFetch)
            {
                yield return [opcode, leaf, flagSet, "vic20", true, false];
                yield return [opcode, leaf, flagSet, "vic20ntsc", true, false];
            }
            if (opcode is 0x50 or 0x70)
                yield return [opcode, leaf, flagSet, "1541", false, true];
        }
    }

    /// <summary>
    /// 2026-12-18. Prove that the branch oracle rejects premature PC and delay
    /// publication, unsampled SO, and bus observations that omit dummy cycles.
    /// </summary>
    [Theory]
    [MemberData(nameof(RelativeBranchCases))]
    public void Relative_branch_comparator_rejects_wrong_retirement(byte opcode, int leaf, bool flag, string board, bool packed, bool edge)
    {
        var expected = ExpectedBranch(opcode, leaf, flag, board, packed, edge);
        CheckRelativeBranch(expected, expected with { ClosingDelay = [.. expected.ClosingDelay] });
        var cpu = expected.Cpu;
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers, new(4, Access.DummyRead, 0, 0)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1),
            cpu.Transfers[^1] with { Address = (ushort)(cpu.Transfers[^1].Address ^ 0x100) }] } });
        Reject(expected with { Cpu = cpu with { ClosingClocks = [.. cpu.ClosingClocks.SkipLast(1),
            cpu.ClosingClocks[^1] with { Pc = (ushort)(cpu.ClosingClocks[^1].Pc ^ 1) }] } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { Pc = (ushort)(cpu.Completed.Pc ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { P = (byte)(cpu.Completed.P ^ 0x40) } } });
        Reject(expected with { RetiredDelay = !expected.RetiredDelay });
        Reject(expected with { ClosingDelay = [.. expected.ClosingDelay.SkipLast(1), true] });
        Reject(expected with { Jumps = expected.Jumps.Length == 0 ? [(2, cpu.Completed.Pc, 1)] : [] });
        if (expected.Jumps is [var jump])
            Reject(expected with { Jumps = [(jump.Clock, jump.Target, jump.ClosedClocks - 1)] });
        Reject(expected with { OverflowSamples = expected.OverflowSamples.Length == 0 ? [2] : [1] });
        return;

        void Reject(BranchObservation actual) => Assert.ThrowsAny<XunitException>(() => CheckRelativeBranch(expected, actual));
    }

    /// <summary>2026-12-18. Bind branch fetches, delay and SO to the production shared CPU.</summary>
    /// <remarks>
    /// The packed fetch and fall-through dummy callback see the same KERNAL byte.
    /// FR-MOS6502-OP-BPL-REL-001, TEST-MOS6502-OP-BPL-REL-001.
    /// FR-MOS6502-OP-BMI-REL-001, TEST-MOS6502-OP-BMI-REL-001.
    /// FR-MOS6502-OP-BVC-REL-001, TEST-MOS6502-OP-BVC-REL-001.
    /// FR-MOS6502-OP-BVS-REL-001, TEST-MOS6502-OP-BVS-REL-001.
    /// FR-MOS6502-OP-BCC-REL-001, TEST-MOS6502-OP-BCC-REL-001.
    /// FR-MOS6502-OP-BCS-REL-001, TEST-MOS6502-OP-BCS-REL-001.
    /// FR-MOS6502-OP-BNE-REL-001, TEST-MOS6502-OP-BNE-REL-001.
    /// FR-MOS6502-OP-BEQ-REL-001, TEST-MOS6502-OP-BEQ-REL-001.
    /// </remarks>
    [Theory]
    [MemberData(nameof(RelativeBranchCases))]
    public void Relative_branch_on_shared_board_matches_pinned_Vice(byte opcode, int leaf, bool flag, string board, bool packed, bool edge)
    {
        var expected = ExpectedBranch(opcode, leaf, flag, board, packed, edge);
        var delays = new List<bool>();
        var jumps = new List<(int, ushort, int)>();
        var soSamples = new List<int>();
        Func<bool>? delay = null;
        var actual = ObserveSourceBoard(expected.Cpu, board, packed, cpu =>
        {
            delay = () => cpu.LastOpcodeDelaysInterrupt;
            if (cpu.SampleDriveOverflowInput is { } sample)
                cpu.SampleDriveOverflowInput = () =>
                {
                    soSamples.Add(delays.Count);
                    sample();
                    if (edge)
                        cpu.P |= 0x40;
                };
        }, _ => delays.Add(delay!()), (clock, target) => jumps.Add((clock, target, delays.Count)));
        Assert.NotNull(delay);
        CheckRelativeBranch(expected, new(actual, [.. delays], delay(), [.. jumps], [.. soSamples]));
    }

    private static void CheckRelativeBranch(BranchObservation expected, BranchObservation actual)
    {
        CheckNop(expected.Cpu, actual.Cpu);
        Assert.Equal(expected.ClosingDelay, actual.ClosingDelay);
        Assert.Equal(expected.RetiredDelay, actual.RetiredDelay);
        Assert.Equal(expected.Jumps, actual.Jumps);
        Assert.Equal(expected.OverflowSamples, actual.OverflowSamples);
    }

    private static BranchObservation ExpectedBranch(byte opcode, int leaf, bool flag, string board, bool packed, bool edge)
    {
        var path = BranchLeaves[leaf];
        var pc = packed ? (ushort)(0xE100 | (path.Pc & 0xFF)) : path.Pc;
        var fallThrough = unchecked((ushort)(pc + 2));
        var target = unchecked((ushort)(fallThrough + path.Displacement));
        var cross = (fallThrough >> 8) != (target >> 8);
        var mask = opcode switch
        {
            0x10 or 0x30 => 0x80,
            0x50 or 0x70 => 0x40,
            0x90 or 0xB0 => 0x01,
            0xD0 or 0xF0 => 0x02,
            _ => throw new ArgumentOutOfRangeException(nameof(opcode))
        };
        var inputP = (byte)((InitialP & ~mask) | (flag ? mask : 0));
        var driveOverflow = (opcode is 0x50 or 0x70) && string.Equals(board, "1541", StringComparison.Ordinal);
        var effectiveFlag = flag || (edge && driveOverflow);
        var taken = effectiveFlag == ((opcode & 0x20) != 0);
        var displacement = unchecked((byte)path.Displacement);
        Transfer[] fetch = packed
            ? [new(1, Access.PackedFetch, pc, (uint)(opcode | (displacement << 8) | 0x570000))]
            : [new(1, Access.MappedFetch, pc, opcode),
                new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), displacement)];
        var fallThroughByte = packed ? 0x57u : 0xC4u;
        Transfer[] body = !taken ? [] : cross
            ? [new(3, Access.DummyRead, fallThrough, fallThroughByte),
                new(4, Access.DummyRead, (ushort)((fallThrough & 0xFF00) | (target & 0xFF)), 0xB2)]
            : [new(3, Access.DummyRead, fallThrough, fallThroughByte)];

        State opening = new(pc, InitialA, 2, 3, InitialS, inputP);
        var decided = opening with { Pc = fallThrough, P = (byte)(inputP | (edge && driveOverflow ? 0x40 : 0)) };
        State[] closing = [opening, opening, .. Enumerable.Repeat(decided, body.Length)];
        var retired = decided with { Pc = taken ? target : fallThrough };
        var clocks = closing.Length;
        return new(new Observation([.. fetch, .. body], closing, retired),
            new bool[clocks], taken && !cross, taken ? [(clocks, target, clocks)] : [],
            driveOverflow ? [2] : []);
    }
}
