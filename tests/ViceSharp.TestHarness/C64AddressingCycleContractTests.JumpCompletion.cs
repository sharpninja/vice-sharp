using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JMP-ABS-001 ac-direct-target and FR-MOS6510-OP-JMP-IND-001 ac-pointer-wrap.
    /// Include direct target endpoints, indirect pointer wrap, and each subsequent held clock.
    /// </summary>
    public static TheoryData<byte, ushort, ushort, bool, int> JumpCompletionCases
    {
        get
        {
            var data = new TheoryData<byte, ushort, ushort, bool, int>();
            foreach (var row in JumpPaths)
            {
                var (opcode, operand, high) = row.Data;
                Add(opcode, operand, high);
            }
            Add(0x4C, 0, 0);
            Add(0x4C, 0xFFFC, 0);
            Add(0x4C, 0xFFFF, 0);
            return data;

            void Add(byte opcode, ushort operand, ushort high)
            {
                var pinned = JumpOracle(opcode, operand, high);
                foreach (var packed in new[] { false, true })
                {
                    if (packed && pinned[^1].Transfer.Address > 0xFFFC)
                        continue;
                    data.Add(opcode, operand, high, packed, 0);
                    for (var hold = 10; hold <= pinned[^1].Clock; hold++)
                        data.Add(opcode, operand, high, packed, hold);
                }
            }
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JMP-ABS-001 ac-direct-target and FR-MOS6510-OP-JMP-IND-001 ac-indirect-target.
    /// Use case: Construct the direct target or page-wrapped indirect pointer from separately sampled bytes.
    /// Acceptance: Reject the wrong pointer byte, target, extra cycle, or mapped transfer on a packed grant.
    /// </summary>
    [Theory]
    [MemberData(nameof(JumpCompletionCases))]
    public void JumpCompletion_source_assertions_reject_wrong_mocks(byte opcode, ushort operand, ushort highLane,
        bool packed, int holdClock)
    {
        var pinned = JumpOracle(opcode, operand, highLane);
        var ram = PrepareReadCompletionRam(pinned);
        var start = pinned[0].Cpu;
        List<Gate> source = [];
        byte Sample(ushort address, Registers cpu)
        {
            var value = ram.Peek(address);
            source.Add(Row(7 + source.Count, Read, address, value, cpu));
            return value;
        }
        Assert.Equal(opcode, Sample(start.Pc, start));
        var target = Sample((ushort)(start.Pc + 1), start) + 256 * Sample((ushort)(start.Pc + 2), start);
        if (opcode == 0x6C)
        {
            var pointer = target;
            target = Sample((ushort)pointer, start) +
                256 * Sample((ushort)(pointer / 256 * 256 + (pointer + 1) % 256), start);
        }
        Sample((ushort)target, start with { Pc = (ushort)target });
        var expected = ReadCompletionOracle(pinned, 3, packed, holdClock);
        var mock = ReadCompletionOracle([.. source], 3, packed, holdClock);
        AssertReadCompletion(expected, mock);
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, mock[..^1]));
        var wrong = mock.ToArray();
        wrong[^1] = wrong[^1] with { Cpu = start };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
        wrong[^1] = mock[^1] with { Bus = null, Packet = null };
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
        wrong[^1] = mock[^1];
        if (opcode == 0x6C)
        {
            var index = holdClock == 10 ? 4 : 3;
            var read = wrong[index].Bus!.Value;
            wrong[index] = wrong[index] with { Bus = read with { Address = (ushort)(read.Address ^ 0x0100) } };
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JMP-ABS-001 ac-direct-target and FR-MOS6510-OP-JMP-IND-001 ac-indirect-target.
    /// Use case: Grant the JUMP target's first opcode after the held or unheld pointer path.
    /// Acceptance: Match the exact physical bus, pointer wrap, PC, and packed or mapped target fetch.
    /// </summary>
    [Theory]
    [MemberData(nameof(JumpCompletionCases))]
    public void JumpCompletion_clocked_sequences_match_source(byte opcode, ushort operand, ushort highLane,
        bool packed, int holdClock)
    {
        var pinned = JumpOracle(opcode, operand, highLane);
        var expected = ReadCompletionOracle(pinned, 3, packed, holdClock);
        AssertReadCompletion(expected, CaptureReadCompletion(pinned, pinned[0].Cpu, packed, holdClock, expected.Length));
    }
}
