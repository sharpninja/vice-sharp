using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-02/ac-03 and TR-CYCLE-001 ac-04.
    /// Cover all 42 SLO, RLA, SRE, RRA, DCP and ISB opcode bytes with
    /// source-derived memory, accumulator and status witnesses.
    /// ac-fetch, ac-address, ac-transform and ac-write-old/ac-write-new.
    /// The ac-reu-write-effect cases use the shared bus modifier fixture.
    /// FR-MOS6510-OP-SLO-INDX-001 and TEST-MOS6510-OP-SLO-INDX-001.
    /// FR-MOS6510-OP-SLO-ZP-001 and TEST-MOS6510-OP-SLO-ZP-001.
    /// FR-MOS6510-OP-SLO-ABS-001 and TEST-MOS6510-OP-SLO-ABS-001.
    /// FR-MOS6510-OP-SLO-INDY-001 and TEST-MOS6510-OP-SLO-INDY-001.
    /// FR-MOS6510-OP-SLO-ZPX-001 and TEST-MOS6510-OP-SLO-ZPX-001.
    /// FR-MOS6510-OP-SLO-ABSY-001 and TEST-MOS6510-OP-SLO-ABSY-001.
    /// FR-MOS6510-OP-SLO-ABSX-001 and TEST-MOS6510-OP-SLO-ABSX-001.
    /// FR-MOS6510-OP-RLA-INDX-001 and TEST-MOS6510-OP-RLA-INDX-001.
    /// FR-MOS6510-OP-RLA-ZP-001 and TEST-MOS6510-OP-RLA-ZP-001.
    /// FR-MOS6510-OP-RLA-ABS-001 and TEST-MOS6510-OP-RLA-ABS-001.
    /// FR-MOS6510-OP-RLA-INDY-001 and TEST-MOS6510-OP-RLA-INDY-001.
    /// FR-MOS6510-OP-RLA-ZPX-001 and TEST-MOS6510-OP-RLA-ZPX-001.
    /// FR-MOS6510-OP-RLA-ABSY-001 and TEST-MOS6510-OP-RLA-ABSY-001.
    /// FR-MOS6510-OP-RLA-ABSX-001 and TEST-MOS6510-OP-RLA-ABSX-001.
    /// FR-MOS6510-OP-SRE-INDX-001 and TEST-MOS6510-OP-SRE-INDX-001.
    /// FR-MOS6510-OP-SRE-ZP-001 and TEST-MOS6510-OP-SRE-ZP-001.
    /// FR-MOS6510-OP-SRE-ABS-001 and TEST-MOS6510-OP-SRE-ABS-001.
    /// FR-MOS6510-OP-SRE-INDY-001 and TEST-MOS6510-OP-SRE-INDY-001.
    /// FR-MOS6510-OP-SRE-ZPX-001 and TEST-MOS6510-OP-SRE-ZPX-001.
    /// FR-MOS6510-OP-SRE-ABSY-001 and TEST-MOS6510-OP-SRE-ABSY-001.
    /// FR-MOS6510-OP-SRE-ABSX-001 and TEST-MOS6510-OP-SRE-ABSX-001.
    /// FR-MOS6510-OP-RRA-INDX-001 and TEST-MOS6510-OP-RRA-INDX-001.
    /// FR-MOS6510-OP-RRA-ZP-001 and TEST-MOS6510-OP-RRA-ZP-001.
    /// FR-MOS6510-OP-RRA-ABS-001 and TEST-MOS6510-OP-RRA-ABS-001.
    /// FR-MOS6510-OP-RRA-INDY-001 and TEST-MOS6510-OP-RRA-INDY-001.
    /// FR-MOS6510-OP-RRA-ZPX-001 and TEST-MOS6510-OP-RRA-ZPX-001.
    /// FR-MOS6510-OP-RRA-ABSY-001 and TEST-MOS6510-OP-RRA-ABSY-001.
    /// FR-MOS6510-OP-RRA-ABSX-001 and TEST-MOS6510-OP-RRA-ABSX-001.
    /// FR-MOS6510-OP-DCP-INDX-001 and TEST-MOS6510-OP-DCP-INDX-001.
    /// FR-MOS6510-OP-DCP-ZP-001 and TEST-MOS6510-OP-DCP-ZP-001.
    /// FR-MOS6510-OP-DCP-ABS-001 and TEST-MOS6510-OP-DCP-ABS-001.
    /// FR-MOS6510-OP-DCP-INDY-001 and TEST-MOS6510-OP-DCP-INDY-001.
    /// FR-MOS6510-OP-DCP-ZPX-001 and TEST-MOS6510-OP-DCP-ZPX-001.
    /// FR-MOS6510-OP-DCP-ABSY-001 and TEST-MOS6510-OP-DCP-ABSY-001.
    /// FR-MOS6510-OP-DCP-ABSX-001 and TEST-MOS6510-OP-DCP-ABSX-001.
    /// FR-MOS6510-OP-ISB-INDX-001 and TEST-MOS6510-OP-ISB-INDX-001.
    /// FR-MOS6510-OP-ISB-ZP-001 and TEST-MOS6510-OP-ISB-ZP-001.
    /// FR-MOS6510-OP-ISB-ABS-001 and TEST-MOS6510-OP-ISB-ABS-001.
    /// FR-MOS6510-OP-ISB-INDY-001 and TEST-MOS6510-OP-ISB-INDY-001.
    /// FR-MOS6510-OP-ISB-ZPX-001 and TEST-MOS6510-OP-ISB-ZPX-001.
    /// FR-MOS6510-OP-ISB-ABSY-001 and TEST-MOS6510-OP-ISB-ABSY-001.
    /// FR-MOS6510-OP-ISB-ABSX-001 and TEST-MOS6510-OP-ISB-ABSX-001.
    /// </summary>
    public static TheoryData<byte, string, byte, byte, byte, byte, byte, byte> CombinedRmwPaths
    {
        get
        {
            var data = new TheoryData<byte, string, byte, byte, byte, byte, byte, byte>();
            (byte Suffix, string Path)[] paths =
            [
                (0x03, "indx"), (0x03, "indx-wrap"), (0x03, "indx-high-wrap"),
                (0x07, "zp"), (0x0F, "abs"),
                (0x13, "indy"), (0x13, "indy-zero"), (0x13, "indy-cross"),
                (0x13, "indy-wrap"), (0x13, "indy-high-wrap"),
                (0x17, "zpx"), (0x17, "zpx-wrap"),
                (0x1B, "absy"), (0x1B, "absy-zero"), (0x1B, "absy-cross"), (0x1B, "absy-wrap"),
                (0x1F, "absx"), (0x1F, "absx-zero"), (0x1F, "absx-cross"), (0x1F, "absx-wrap")
            ];
            AddFamily(0x00, (0x0F, 0x80, 0x6C, 0x00, 0x0F, 0x6D), (0x00, 0x00, 0x6D, 0x00, 0x00, 0x6E),
                (0x01, 0x40, 0x6C, 0x80, 0x81, 0xEC), (0xFF, 0x01, 0x6D, 0x02, 0xFF, 0xEC));
            AddFamily(0x20, (0xFF, 0x80, 0x6C, 0x00, 0x00, 0x6F), (0xF0, 0x00, 0x6D, 0x01, 0x00, 0x6E),
                (0x80, 0x40, 0x6D, 0x81, 0x80, 0xEC), (0xFF, 0xFF, 0x6D, 0xFF, 0xFF, 0xED));
            AddFamily(0x40, (0x00, 0x01, 0x6C, 0x00, 0x00, 0x6F), (0x80, 0x00, 0x6D, 0x00, 0x80, 0xEC),
                (0x7F, 0xFF, 0x6C, 0x7F, 0x00, 0x6F), (0xFF, 0x80, 0x6D, 0x40, 0xBF, 0xEC));
            AddFamily(0x60, (0x7F, 0x01, 0x24, 0x00, 0x80, 0xE4), (0xFF, 0x00, 0x25, 0x80, 0x7F, 0x65),
                (0x00, 0x15, 0x2C, 0x0A, 0x11, 0x2C), (0x99, 0x02, 0x2C, 0x01, 0x00, 0xAD));
            AddFamily(0xC0, (0xFF, 0x00, 0x6C, 0xFF, 0xFF, 0x6F), (0x00, 0x02, 0x6D, 0x01, 0x00, 0xEC),
                (0x65, 0x01, 0x6C, 0x00, 0x65, 0x6D), (0x03, 0x00, 0x6D, 0xFF, 0x03, 0x6C));
            AddFamily(0xE0, (0x80, 0x00, 0x25, 0x01, 0x7F, 0x65), (0x00, 0xFF, 0x24, 0x00, 0xFF, 0xA4),
                (0x00, 0xFF, 0x2C, 0x00, 0x99, 0xAC), (0x00, 0x0A, 0x2D, 0x0B, 0x9F, 0xAC));
            return data;

            void AddFamily(byte family, params (byte A, byte Old, byte P, byte New, byte NextA, byte NextP)[] witnesses)
            {
                foreach (var (suffix, path) in paths)
                {
                    foreach (var (a, old, p, updated, nextA, nextP) in witnesses)
                        data.Add((byte)(family | suffix), path, a, old, p, updated, nextA, nextP);
                }
            }
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Model the combined addressing and arithmetic before CPU binding.
    /// Acceptance: Check the memory write byte separately from A and the flags.
    /// </summary>
    [Theory]
    [MemberData(nameof(CombinedRmwPaths))]
    public void CombinedRmw_source_assertions_reject_wrong_mocks(byte opcode, string path, byte a,
        byte old, byte p, byte updated, byte nextA, byte nextP)
    {
        var (start, expected) = RmwOracle(opcode, path, old, p, updated, nextP, a, nextA);
        var (bus, ram) = PrepareRmwBus(expected);
        var (actual, hold) = ScriptRmw(opcode, path, start, bus, ram,
            (prior, cpu) => ModelCombinedRmw(opcode, prior, cpu));
        AssertRmwMock(expected, actual, hold, start, ram);
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Bind the combined opcode fixtures to the clocked CPU.
    /// Acceptance: Match the committed CPU state and both physical write cycles.
    /// </summary>
    [Theory]
    [MemberData(nameof(CombinedRmwPaths))]
    public void CombinedRmw_clocked_sequences_match_source(byte opcode, string path, byte a,
        byte old, byte p, byte updated, byte nextA, byte nextP)
    {
        var (start, expected) = RmwOracle(opcode, path, old, p, updated, nextP, a, nextA);
        AssertRmwClocked(start, expected);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-ISA-001 ac-01/ac-03. Independently model
    /// the combined ALU stages including the rotate carry used by ADC.
    /// </summary>
    private static (byte Value, Registers State) ModelCombinedRmw(byte opcode, byte old, Registers cpu)
    {
        var (modified, shiftedFlags) = ModelRmw(opcode, old, cpu.P);
        switch (opcode / 32)
        {
            case 3:
                var (sum, addFlags) = ModelArithmetic(cpu.A, modified, shiftedFlags, subtract: false);
                return (modified, cpu with { A = sum, P = addFlags });
            case 6:
                var difference = (cpu.A + 256 - modified) % 256;
                return (modified, cpu with { P = CombinedFlags(cpu.P, cpu.A >= modified, difference) });
            case 7:
                var (result, subFlags) = ModelArithmetic(cpu.A, modified, cpu.P, subtract: true);
                return (modified, cpu with { A = result, P = subFlags });
        }

        var combined = (opcode / 32) switch
        {
            0 => (byte)(cpu.A | modified),
            1 => (byte)(cpu.A & modified),
            2 => (byte)(cpu.A ^ modified),
            _ => throw new ArgumentOutOfRangeException(nameof(opcode))
        };
        return (modified, cpu with { A = combined, P = CombinedFlags(cpu.P, (shiftedFlags & 1) != 0, combined) });
    }

    private static byte CombinedFlags(byte status, bool carry, int nz) =>
        (byte)((status & 0x7C) | (carry ? 1 : 0) | (nz == 0 ? 2 : 0) | (nz >= 128 ? 0x80 : 0));
}
