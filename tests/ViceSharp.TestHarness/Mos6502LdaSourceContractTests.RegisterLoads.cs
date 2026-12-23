using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private static readonly string[] ImmediateLoadLeaves = ["immediate", "immediate-fetch-wrap"];
    private static readonly string[] ZeroPageLoadLeaves = ["zero-first", "zero-last"];
    private static readonly string[] ZeroPageIndexLoadLeaves = ["zero-index-zero", "zero-index-no-wrap", "zero-index-wrap"];
    private static readonly string[] AbsoluteLoadLeaves = ["absolute", "absolute-fetch-wrap"];
    private static readonly string[] AbsoluteXLoadLeaves = ["absolute-x-same-page", "absolute-x-cross", "absolute-x-wrap"];
    private static readonly string[] AbsoluteYLoadLeaves = ["absolute-y-same-page", "absolute-y-cross", "absolute-y-wrap"];
    private static readonly string[] IndirectXLoadLeaves = ["indirect-x-same-page", "indirect-x-index-wrap", "indirect-x-pointer-wrap"];
    private static readonly string[] IndirectYLoadLeaves = ["indirect-y-same-page", "indirect-y-cross", "indirect-y-wrap"];

    private enum LoadedRegisters { X, Y, Ax, StackAx }

    private static readonly (byte Opcode, LoadedRegisters Destination, string[] Paths, bool SwapZeroPageIndex)[] RegisterLoadLeaves =
    [
        (0xA0, LoadedRegisters.Y, ImmediateLoadLeaves, false),
        (0xA2, LoadedRegisters.X, ImmediateLoadLeaves, false),
        (0xA3, LoadedRegisters.Ax, IndirectXLoadLeaves, false),
        (0xA4, LoadedRegisters.Y, ZeroPageLoadLeaves, false),
        (0xA6, LoadedRegisters.X, ZeroPageLoadLeaves, false),
        (0xA7, LoadedRegisters.Ax, ZeroPageLoadLeaves, false),
        (0xAC, LoadedRegisters.Y, AbsoluteLoadLeaves, false),
        (0xAE, LoadedRegisters.X, AbsoluteLoadLeaves, false),
        (0xAF, LoadedRegisters.Ax, AbsoluteLoadLeaves, false),
        (0xB3, LoadedRegisters.Ax, IndirectYLoadLeaves, false),
        (0xB4, LoadedRegisters.Y, ZeroPageIndexLoadLeaves, false),
        (0xB6, LoadedRegisters.X, ZeroPageIndexLoadLeaves, true),
        (0xB7, LoadedRegisters.Ax, ZeroPageIndexLoadLeaves, true),
        (0xBB, LoadedRegisters.StackAx, AbsoluteYLoadLeaves, false),
        (0xBC, LoadedRegisters.Y, AbsoluteXLoadLeaves, false),
        (0xBE, LoadedRegisters.X, AbsoluteYLoadLeaves, false),
        (0xBF, LoadedRegisters.Ax, AbsoluteYLoadLeaves, false)
    ];

    /// <summary>
    /// 2026-12-18. Enumerate the pinned register-load dispatch leaves,
    /// including zero, positive, negative and LAS masked-to-zero inputs.
    /// </summary>
    public static IEnumerable<object[]> RegisterLoadCases()
    {
        foreach (var spec in RegisterLoadLeaves)
        foreach (var path in spec.Paths)
        {
            byte[] values = spec.Destination == LoadedRegisters.StackAx ? [0, 0x18, 0x53, 0xFF] : [0, 0x53, 0x80];
            foreach (var value in values)
            {
                yield return [spec.Opcode, path, value, "vic20", false];
                yield return [spec.Opcode, path, value, "vic20ntsc", false];
                yield return [spec.Opcode, path, value, "1541", false];
                if (!path.EndsWith("-fetch-wrap", StringComparison.Ordinal))
                {
                    yield return [spec.Opcode, path, value, "vic20", true];
                    yield return [spec.Opcode, path, value, "vic20ntsc", true];
                }
            }
        }
    }

    /// <summary>
    /// 2026-12-18. Compare source-derived bus transfers and register clocks
    /// against a scripted trace and negative controls.
    /// TEST-MOS6502-OP-LDX-IMM-001, TEST-MOS6502-OP-LDX-ZP-001,
    /// TEST-MOS6502-OP-LDX-ZPY-001, TEST-MOS6502-OP-LDX-ABS-001,
    /// TEST-MOS6502-OP-LDX-ABSY-001, TEST-MOS6502-OP-LDY-IMM-001,
    /// TEST-MOS6502-OP-LDY-ZP-001, TEST-MOS6502-OP-LDY-ZPX-001,
    /// TEST-MOS6502-OP-LDY-ABS-001, TEST-MOS6502-OP-LDY-ABSX-001,
    /// TEST-MOS6502-OP-LAX-ZP-001, TEST-MOS6502-OP-LAX-ZPY-001,
    /// TEST-MOS6502-OP-LAX-ABS-001, TEST-MOS6502-OP-LAX-ABSY-001,
    /// TEST-MOS6502-OP-LAX-INDX-001, TEST-MOS6502-OP-LAX-INDY-001,
    /// TEST-MOS6502-OP-LAS-ABSY-001.
    /// </summary>
    [Theory]
    [MemberData(nameof(RegisterLoadCases))]
    public void Register_load_comparator_rejects_wrong_reads_and_register_clocks(byte opcode, string path, byte value, string board, bool packed)
    {
        var expected = ExpectedRegisterLoad(opcode, path, value, board, packed);
        CheckNop(expected, expected with { Transfers = [.. expected.Transfers], ClosingClocks = [.. expected.ClosingClocks] });
        var first = expected.Transfers[0];
        var last = expected.ClosingClocks[^1];
        Reject(expected with { Transfers = [.. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [first with { Clock = first.Clock + 1 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [first with { Data = first.Data ^ 1 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [first with { Address = (ushort)(first.Address + 1) }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [.. expected.Transfers, first with { Kind = Access.Write }] });
        Reject(expected with { ClosingClocks = [.. expected.ClosingClocks.SkipLast(1), last with { X = (byte)(last.X ^ 1) }] });
        Reject(expected with { ClosingClocks = [.. expected.ClosingClocks.SkipLast(1), last with { A = (byte)(last.A ^ 1) }] });
        Reject(expected with { ClosingClocks = [.. expected.ClosingClocks.SkipLast(1), last with { P = (byte)(last.P ^ 0x80) }] });
        Reject(expected with { Completed = expected.Completed with { Pc = (ushort)(expected.Completed.Pc + 1) } });
        Reject(expected with { Completed = expected.Completed with { S = (byte)(expected.Completed.S ^ 1) } });
        return;

        void Reject(Observation actual) => Assert.ThrowsAny<XunitException>(() => CheckNop(expected, actual));
    }

    /// <summary>
    /// 2026-12-18. Bind the same fixtures to the real boards.
    /// FR-MOS6502-OP-LDX-IMM-001, FR-MOS6502-OP-LDX-ZP-001,
    /// FR-MOS6502-OP-LDX-ZPY-001, FR-MOS6502-OP-LDX-ABS-001,
    /// FR-MOS6502-OP-LDX-ABSY-001, FR-MOS6502-OP-LDY-IMM-001,
    /// FR-MOS6502-OP-LDY-ZP-001, FR-MOS6502-OP-LDY-ZPX-001,
    /// FR-MOS6502-OP-LDY-ABS-001, FR-MOS6502-OP-LDY-ABSX-001,
    /// FR-MOS6502-OP-LAX-ZP-001, FR-MOS6502-OP-LAX-ZPY-001,
    /// FR-MOS6502-OP-LAX-ABS-001, FR-MOS6502-OP-LAX-ABSY-001,
    /// FR-MOS6502-OP-LAX-INDX-001, FR-MOS6502-OP-LAX-INDY-001,
    /// FR-MOS6502-OP-LAS-ABSY-001.
    /// </summary>
    [Theory]
    [MemberData(nameof(RegisterLoadCases))]
    public void Register_load_on_shared_board_matches_pinned_Vice(byte opcode, string path, byte value, string board, bool packed)
    {
        var expected = ExpectedRegisterLoad(opcode, path, value, board, packed);
        CheckNop(expected, ObserveSourceBoard(expected, board, packed));
    }

    /// <summary>
    /// 2026-12-18. Keep common addressing from the LDA source cases.
    /// Apply the register-order differences from VICE 6510dtvcore.c:1222-1244
    /// and 6510core.c:1303-1347 to the same physical reads.
    /// </summary>
    private static Observation ExpectedRegisterLoad(byte opcode, string path, byte value, string board, bool packed)
    {
        var spec = Array.Find(RegisterLoadLeaves, item => item.Opcode == opcode);
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var source = Expected(path, packed ? "packed" : "mapped", value, packed ? (ushort)0xE120 : Start);
        if (drive)
            source = WithDriveTransferClocks(path, source);

        var first = source.Transfers[0];
        var transfers = new[] { first with { Data = (first.Data & 0xFFFF00) | opcode } }.Concat(source.Transfers.Skip(1)).ToArray();
        var opening = source.ClosingClocks[0];
        if (spec.SwapZeroPageIndex)
            opening = opening with { X = opening.Y, Y = opening.X };

        var loaded = spec.Destination == LoadedRegisters.StackAx ? (byte)(opening.S & value) : value;
        var result = spec.Destination switch
        {
            LoadedRegisters.X => opening with { X = loaded },
            LoadedRegisters.Y => opening with { Y = loaded },
            LoadedRegisters.Ax => opening with { A = loaded, X = loaded },
            _ => opening with { A = loaded, X = loaded, S = loaded }
        };
        result = result with
        {
            P = (byte)((opening.P & 0x7D) | (loaded == 0 ? 2 : 0) | (loaded & 0x80)),
            Pc = source.Completed.Pc
        };
        var clocks = Enumerable.Repeat(opening, source.ClosingClocks.Length).ToArray();
        if (!path.StartsWith("immediate", StringComparison.Ordinal))
        {
            if (drive)
            {
                for (var i = transfers[^1].Clock - 1; i < clocks.Length; i++)
                    clocks[i] = result with { Pc = opening.Pc };
            }
            else
            {
                clocks[^1] = spec.Destination switch
                {
                    LoadedRegisters.X or LoadedRegisters.Ax => opening with { X = value },
                    LoadedRegisters.Y => opening with { Y = value },
                    _ => opening
                };
            }
        }

        return new(transfers, clocks, result);
    }
}
