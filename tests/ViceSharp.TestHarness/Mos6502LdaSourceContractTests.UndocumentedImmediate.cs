using ViceSharp.Chips.Cpu;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record ImmediateVector(byte A, byte X, byte Value, byte P, byte ResultA, byte ResultX, byte ResultP);
    private sealed record ImmediateObservation(Observation Cpu, byte OpcodeInfo);

    /// <summary>
    /// 2026-12-19. Pinned VICE expectations for both ANC encodings and ASR, ANE, LXA and SBX.
    /// Vectors isolate carry/borrow, the ANE EF and LXA EE constants, N/Z, and preservation of D and V.
    /// </summary>
    private static readonly Dictionary<byte, ImmediateVector[]> UndocumentedImmediateVectors = new()
    {
        [0x0B] =
        [
            new(0x00, 0x00, 0xFF, 0x75, 0x00, 0x00, 0x76),
            new(0x80, 0xFF, 0xFF, 0x34, 0x80, 0xFF, 0xB5),
            new(0xFF, 0xFF, 0x01, 0x7C, 0x01, 0xFF, 0x7C),
            new(0xFF, 0x10, 0xFF, 0x7D, 0xFF, 0x10, 0xFD),
            new(0x7F, 0xF0, 0x7F, 0x74, 0x7F, 0xF0, 0x74),
            new(0x55, 0xF0, 0x55, 0x35, 0x55, 0xF0, 0x34),
            new(0x80, 0x80, 0x01, 0xFD, 0x00, 0x80, 0x7E),
            new(0x81, 0x81, 0x82, 0x36, 0x80, 0x81, 0xB5),
            new(0xFF, 0xFF, 0xFF, 0x36, 0xFF, 0xFF, 0xB5),
            new(0x00, 0xFF, 0xFF, 0x74, 0x00, 0xFF, 0x76),
            new(0x10, 0xFF, 0xFF, 0x34, 0x10, 0xFF, 0x34),
            new(0xFF, 0xFF, 0x80, 0x74, 0x80, 0xFF, 0xF5)
        ],
        [0x4B] =
        [
            new(0x00, 0x00, 0xFF, 0x75, 0x00, 0x00, 0x76),
            new(0x80, 0xFF, 0xFF, 0x34, 0x40, 0xFF, 0x34),
            new(0xFF, 0xFF, 0x01, 0x7C, 0x00, 0xFF, 0x7F),
            new(0xFF, 0x10, 0xFF, 0x7D, 0x7F, 0x10, 0x7D),
            new(0x7F, 0xF0, 0x7F, 0x74, 0x3F, 0xF0, 0x75),
            new(0x55, 0xF0, 0x55, 0x35, 0x2A, 0xF0, 0x35),
            new(0x80, 0x80, 0x01, 0xFD, 0x00, 0x80, 0x7E),
            new(0x81, 0x81, 0x82, 0x36, 0x40, 0x81, 0x34),
            new(0xFF, 0xFF, 0xFF, 0x36, 0x7F, 0xFF, 0x35),
            new(0x00, 0xFF, 0xFF, 0x74, 0x00, 0xFF, 0x76),
            new(0x10, 0xFF, 0xFF, 0x34, 0x08, 0xFF, 0x34),
            new(0xFF, 0xFF, 0x80, 0x74, 0x40, 0xFF, 0x74)
        ],
        [0x8B] =
        [
            new(0x00, 0x00, 0xFF, 0x75, 0x00, 0x00, 0x77),
            new(0x80, 0xFF, 0xFF, 0x34, 0xEF, 0xFF, 0xB4),
            new(0xFF, 0xFF, 0x01, 0x7C, 0x01, 0xFF, 0x7C),
            new(0xFF, 0x10, 0xFF, 0x7D, 0x10, 0x10, 0x7D),
            new(0x7F, 0xF0, 0x7F, 0x74, 0x70, 0xF0, 0x74),
            new(0x55, 0xF0, 0x55, 0x35, 0x50, 0xF0, 0x35),
            new(0x80, 0x80, 0x01, 0xFD, 0x00, 0x80, 0x7F),
            new(0x81, 0x81, 0x82, 0x36, 0x80, 0x81, 0xB4),
            new(0xFF, 0xFF, 0xFF, 0x36, 0xFF, 0xFF, 0xB4),
            new(0x00, 0xFF, 0xFF, 0x74, 0xEF, 0xFF, 0xF4),
            new(0x10, 0xFF, 0xFF, 0x34, 0xFF, 0xFF, 0xB4),
            new(0xFF, 0xFF, 0x80, 0x74, 0x80, 0xFF, 0xF4)
        ],
        [0xAB] =
        [
            new(0x00, 0x00, 0xFF, 0x75, 0xEE, 0xEE, 0xF5),
            new(0x80, 0xFF, 0xFF, 0x34, 0xEE, 0xEE, 0xB4),
            new(0xFF, 0xFF, 0x01, 0x7C, 0x01, 0x01, 0x7C),
            new(0xFF, 0x10, 0xFF, 0x7D, 0xFF, 0xFF, 0xFD),
            new(0x7F, 0xF0, 0x7F, 0x74, 0x7F, 0x7F, 0x74),
            new(0x55, 0xF0, 0x55, 0x35, 0x55, 0x55, 0x35),
            new(0x80, 0x80, 0x01, 0xFD, 0x00, 0x00, 0x7F),
            new(0x81, 0x81, 0x82, 0x36, 0x82, 0x82, 0xB4),
            new(0xFF, 0xFF, 0xFF, 0x36, 0xFF, 0xFF, 0xB4),
            new(0x00, 0xFF, 0xFF, 0x74, 0xEE, 0xEE, 0xF4),
            new(0x10, 0xFF, 0xFF, 0x34, 0xFE, 0xFE, 0xB4),
            new(0xFF, 0xFF, 0x80, 0x74, 0x80, 0x80, 0xF4)
        ],
        [0xCB] =
        [
            new(0x00, 0x00, 0xFF, 0x75, 0x00, 0x01, 0x74),
            new(0x80, 0xFF, 0xFF, 0x34, 0x80, 0x81, 0xB4),
            new(0xFF, 0xFF, 0x01, 0x7C, 0xFF, 0xFE, 0xFD),
            new(0xFF, 0x10, 0xFF, 0x7D, 0xFF, 0x11, 0x7C),
            new(0x7F, 0xF0, 0x7F, 0x74, 0x7F, 0xF1, 0xF4),
            new(0x55, 0xF0, 0x55, 0x35, 0x55, 0xFB, 0xB4),
            new(0x80, 0x80, 0x01, 0xFD, 0x80, 0x7F, 0x7D),
            new(0x81, 0x81, 0x82, 0x36, 0x81, 0xFF, 0xB4),
            new(0xFF, 0xFF, 0xFF, 0x36, 0xFF, 0x00, 0x37),
            new(0x00, 0xFF, 0xFF, 0x74, 0x00, 0x01, 0x74),
            new(0x10, 0xFF, 0xFF, 0x34, 0x10, 0x11, 0x34),
            new(0xFF, 0xFF, 0x80, 0x74, 0xFF, 0x7F, 0x75)
        ]
    };

    /// <summary>2026-12-19. Exercise mapped and KERNAL fetch paths for each of the six opcode bytes.</summary>
    public static IEnumerable<object[]> UndocumentedImmediateCases()
    {
        byte[] opcodes = [0x0B, 0x2B, 0x4B, 0x8B, 0xAB, 0xCB];
        (string Board, bool Packed, bool Wrap)[] profiles =
        [
            ("1541", false, false), ("1541", false, true),
            ("vic20", false, false), ("vic20", false, true),
            ("vic20ntsc", false, false), ("vic20ntsc", false, true),
            ("vic20", true, false), ("vic20ntsc", true, false)
        ];
        foreach (var opcode in opcodes)
        for (var vector = 0; vector < UndocumentedImmediateVectors[opcode == 0x2B ? (byte)0x0B : opcode].Length; vector++)
        foreach (var (board, packed, wrap) in profiles)
            yield return [opcode, vector, board, packed, wrap];
    }

    /// <summary>
    /// 2026-12-19. Verify the immediate-opcode test rejects wrong fetches, early results,
    /// incorrect final registers and status, unexpected transfers, and incorrect opcode-info.
    /// </summary>
    [Theory]
    [MemberData(nameof(UndocumentedImmediateCases))]
    public void Undocumented_immediate_comparator_rejects_wrong_fetch_and_results(byte opcode, int vector,
        string board, bool packed, bool wrap)
    {
        var expected = ExpectedUndocumentedImmediate(opcode, vector, board, packed, wrap);
        var cpu = expected.Cpu;
        CheckUndocumentedImmediate(expected, new(new([.. cpu.Transfers], [.. cpu.ClosingClocks], cpu.Completed), expected.OpcodeInfo));
        var last = cpu.Transfers[^1];
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers, new(2, Access.Read, 0xABCD, 0)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1), last with { Clock = last.Clock + 1 }] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1), last with { Kind = Access.DummyRead }] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1), last with { Data = last.Data ^ 1 }] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1), last with { Address = (ushort)(last.Address ^ 1) }] } });
        Reject(expected with { Cpu = cpu with { ClosingClocks = [cpu.ClosingClocks[0], cpu.Completed] } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { A = (byte)(cpu.Completed.A ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { X = (byte)(cpu.Completed.X ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { P = (byte)(cpu.Completed.P ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { Pc = (ushort)(cpu.Completed.Pc ^ 1) } } });
        Reject(expected with { OpcodeInfo = (byte)(expected.OpcodeInfo ^ 1) });
        return;

        void Reject(ImmediateObservation wrong) => Assert.ThrowsAny<XunitException>(() => CheckUndocumentedImmediate(expected, wrong));
    }

    /// <summary>2026-12-19. Check the same exact observations with mock and production providers.</summary>
    private static void CheckUndocumentedImmediate(ImmediateObservation expected, ImmediateObservation actual)
    {
        CheckNop(expected.Cpu, actual.Cpu);
        Assert.Equal(expected.OpcodeInfo, actual.OpcodeInfo);
    }

    /// <summary>
    /// 2026-12-19. Bind the verified mock assertions to the shared MOS6502 on each stock board.
    /// </summary>
    /// <remarks>
    /// FR-MOS6502-OP-ANC-IMM0B-001, TEST-MOS6502-OP-ANC-IMM0B-001.
    /// FR-MOS6502-OP-ANC-IMM2B-001, TEST-MOS6502-OP-ANC-IMM2B-001.
    /// FR-MOS6502-OP-ASR-IMM-001, TEST-MOS6502-OP-ASR-IMM-001.
    /// FR-MOS6502-OP-ANE-IMM-001, TEST-MOS6502-OP-ANE-IMM-001.
    /// FR-MOS6502-OP-LXA-IMM-001, TEST-MOS6502-OP-LXA-IMM-001.
    /// FR-MOS6502-OP-SBX-IMM-001, TEST-MOS6502-OP-SBX-IMM-001.
    /// ac-shared-fetch-path, ac-immediate-result, ac-immediate-clock-order,
    /// ac-mock-controls and ac-shared-binding.
    /// </remarks>
    [Theory]
    [MemberData(nameof(UndocumentedImmediateCases))]
    public void Undocumented_immediate_on_shared_board_matches_pinned_Vice(byte opcode, int vector,
        string board, bool packed, bool wrap)
    {
        var expected = ExpectedUndocumentedImmediate(opcode, vector, board, packed, wrap);
        Mos6502? cpu = null;
        var actual = ObserveSourceBoard(expected.Cpu, board, packed, configure: active => cpu = active);
        Assert.NotNull(cpu);
        CheckUndocumentedImmediate(expected, new(actual, cpu.LastInstructionOpcodeNumber));
    }

    /// <summary>
    /// 2026-12-19. Model closing clocks and dispatch metadata from 6510dtvcore.c and 6510core.c.
    /// </summary>
    private static ImmediateObservation ExpectedUndocumentedImmediate(byte opcode, int vectorIndex, string board, bool packed, bool wrap)
    {
        var vector = UndocumentedImmediateVectors[opcode == 0x2B ? (byte)0x0B : opcode][vectorIndex];
        var pc = wrap ? (ushort)0xFFFF : packed ? (ushort)0xE120 : Start;
        Transfer[] fetch = packed
            ? [new(1, Access.PackedFetch, pc, (uint)(opcode | (vector.Value << 8) | (0x57 << 16)))]
            : [new(1, Access.MappedFetch, pc, opcode), new(2, Access.MappedFetch, unchecked((ushort)(pc + 1)), vector.Value)];
        State before = new(pc, vector.A, vector.X, 0x91, InitialS, vector.P);
        var after = before with { Pc = unchecked((ushort)(pc + 2)), A = vector.ResultA, X = vector.ResultX, P = vector.ResultP };
        var info = opcode is 0x8B or 0xAB && !string.Equals(board, "1541", StringComparison.Ordinal)
            ? (byte)0x80 : opcode;
        return new(new(fetch, [before, before], after), info);
    }
}
