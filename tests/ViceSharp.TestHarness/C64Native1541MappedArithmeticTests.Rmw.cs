using System.Globalization;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64Native1541MappedArithmeticTests
{
    private sealed record WriteObservation(int Clock, ushort Pc, byte A, byte P, Rotation Phase, bool Edge, bool Level);
    private sealed record CompoundPath(Addressing Mode, byte Opcode, byte A, byte P, byte Original, bool Edge, int Delay,
        Sample Expected, byte Result, Transfer[] Trace, WriteObservation[] Writes);
    private sealed record CompoundSample(Sample Cpu, byte Memory);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-rmw-alu-so.
    /// Pair the VICE compound addressing paths with the recorded arithmetic and rotation cases.
    /// </summary>
    private static IEnumerable<CompoundPath> CompoundCases()
    {
        foreach (bool subtract in new[] { false, true })
        foreach (Addressing mode in Modes)
        for (int variant = 0; variant < 3; variant++)
        {
            byte opcode = (byte)((subtract ? 0xe0 : 0x60) + mode.Delta + 2);
            bool overflow = variant == 2;
            bool due = variant == 0;
            int cycles = mode.Delta switch
            {
                0x05 => 5,
                0x0d or 0x15 => 6,
                0x19 or 0x1d => 7,
                _ => 8
            };
            int penultimate = cycles - 1;
            int index = (penultimate - 1) * 16 + 1;
            int delay = index + (variant == 1 ? 1 : 0);
            byte a = overflow ? (subtract ? (byte)0x80 : (byte)0x50) : (subtract ? (byte)0x10 : (byte)1);
            byte original = subtract ? (byte)0 : (overflow ? (byte)0xa0 : (byte)3);
            byte p = (byte)((overflow ? 0x2c : 0x64) + (subtract ? 1 : 0));
            byte result = !subtract && overflow ? (byte)0x50 : (byte)1;
            byte nextA = subtract ? (overflow ? (byte)0x79 : (byte)0x0f) : (overflow ? (byte)0 : (byte)3);
            byte flags = (byte)((subtract ? 1 : 0) | (overflow ? (subtract ? 0x40 : 0xc1) : 0));
            var initial = new Rotation(DriveStart, 1, 0, 15, delay, 60, 0);
            var phase = overflow ? initial
                : new Rotation((ulong)(DriveStart + penultimate), penultimate == 4 ? 2u : 3u, (uint)index,
                    0, due ? 0 : 1, 55 + 16 * (penultimate - 2), 1);
            ushort pc = mode.High == 0 ? (ushort)0x0202 : (ushort)0x0203;
            Transfer[] trace =
            [
                new(0, Start, opcode), new(1, Start + 1, mode.Low),
                .. CompoundReads(mode, original),
                new(penultimate, mode.Target, original, true),
                new(cycles, mode.Target, result, true)
            ];
            WriteObservation[] writes =
            [
                new(penultimate, Start, a, p, initial, overflow, false),
                new(cycles, pc, nextA, (byte)((p & 0x3c) | flags), phase, overflow, due)
            ];
            yield return new(mode, opcode, a, p, original, overflow, delay,
                new(pc, DriveStart + cycles, nextA, flags, overflow, due, phase), result, trace, writes);
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-rmw-alu-so. Read timing from the pinned RRA and ISB macros.</summary>
    private static Transfer[] CompoundReads(Addressing mode, byte value)
    {
        bool crossPage = mode.Target == 0x0401;
        ushort oldPage = crossPage ? (ushort)0x0301 : mode.Target;
        byte dummy = crossPage ? (byte)0xea : value;
        return mode.Delta switch
        {
            0x05 => [new(2, mode.Target, value)],
            0x15 => [new(2, mode.Low, 0xea), new(3, mode.Target, value)],
            0x0d => [new(2, 0x0202, mode.High), new(3, mode.Target, value)],
            0x19 or 0x1d => [new(2, 0x0202, mode.High), new(3, oldPage, dummy), new(4, mode.Target, value)],
            0x01 => [new(2, 0xfe, 0xea), new(3, 0xff, 0x40), new(3, 0, 3), new(5, mode.Target, value)],
            _ => [new(2, 0xff, crossPage ? 0xff : 0x40), new(2, 0, 3), new(4, oldPage, dummy), new(5, mode.Target, value)]
        };
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock drive compound arithmetic rejects wrong writes and so.2026-11-27, ac-c64-native-c1541-rmw-alu-so. Verify the expected comparisons reject wrong transfers and intervening state.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_drive_compound_arithmetic_rejects_wrong_writes_and_so()
    {
        string[] raw =
        CreateCompoundMockReplies();
        CompoundPath[] paths = CompoundCases().ToArray();
        Assert.Equal(raw.Length, paths.Length);
        for (int i = 0; i < paths.Length; i++)
        {
            var path = paths[i];
            var ram = new byte[2048];
            LoadMemory(path.Mode, path.Opcode, path.Original, (address, value) => ram[address] = value);
            var trace = new List<Transfer>();
            foreach (Transfer access in path.Trace)
            {
                if (access.IsWrite)
                {
                    ram[access.Address] = (byte)access.Value;
                    trace.Add(access);
                }
                else
                    trace.Add(access with { Value = ram[access.Address] });
            }
            Transfer[] transfers = trace.ToArray();
            int finalField = raw[i].LastIndexOf(',');
            var sample = new CompoundSample(DecodeStockReply(raw[i][..finalField]),
                byte.Parse(raw[i].AsSpan(finalField + 1), CultureInfo.InvariantCulture));
            Assert.Equal(sample.Memory, ram[path.Mode.Target]);
            WriteObservation[] writes =
            [
                path.Writes[0],
                new(path.Writes[1].Clock, sample.Cpu.Pc, sample.Cpu.A, (byte)((path.P & 0x3c) | sample.Cpu.Nzvc),
                    sample.Cpu.Phase, sample.Cpu.Edge, sample.Cpu.Level)
            ];
            CompareCompound(path, sample, transfers, writes);
            var old = transfers[^2];
            var final = transfers[^1];
            Assert.ThrowsAny<XunitException>(() => CompareCompound(path, sample, [.. transfers[..^2], final], writes));
            Assert.ThrowsAny<XunitException>(() => CompareCompound(path, sample, [.. transfers[..^2], final, old], writes));
            Assert.ThrowsAny<XunitException>(() => CompareCompound(path, sample, [.. transfers[..^2], old with { Clock = old.Clock + 1 }, final], writes));
            Assert.ThrowsAny<XunitException>(() => CompareCompound(path, sample, [.. transfers[..^1], final with { Value = final.Value ^ 1 }], writes));
            Assert.ThrowsAny<XunitException>(() => CompareCompound(path, sample with { Memory = (byte)(sample.Memory ^ 1) }, transfers, writes));
            Assert.ThrowsAny<XunitException>(() => CompareCompound(path, sample, transfers,
                [writes[0] with { Phase = writes[0].Phase with { Clock = DriveStart + 1 } }, writes[1]]));
            Assert.ThrowsAny<XunitException>(() => CompareCompound(path, sample, transfers, [writes[0], writes[1] with { P = (byte)(writes[1].P ^ 0x40) }]));
            Assert.ThrowsAny<XunitException>(() => CompareCompound(path, sample, transfers, [writes[0], writes[1] with { Edge = !writes[1].Edge }]));
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-rmw-alu-so. Compare both write observations and the stock final state.</summary>
    private static void CompareCompound(CompoundPath path, CompoundSample sample, Transfer[] transfer, WriteObservation[] writes)
    {
        Assert.Equal(new CompoundSample(path.Expected, path.Result), sample);
        Assert.Equal(path.Trace, transfer);
        Assert.Equal(path.Writes, writes);
    }

    /// <summary>Creates the unchanged ordered stock reply literals once for the existing negative controls.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-rmw-alu-so. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <returns>The original fixture expression, constructed once at the original call position.</returns>
    private static string[] CreateCompoundMockReplies()
    {
        return [
            "514,2000005,3,0,0,0,0,0,1,2000004,2,49,0,0,87,1,1", "514,2000005,3,0,0,0,0,0,0,2000004,2,49,0,1,87,1,1",
            "514,2000005,0,1,0,1,1,1,0,2000000,1,0,15,49,60,0,80", "514,2000006,3,0,0,0,0,0,1,2000005,3,65,0,0,103,1,1",
            "514,2000006,3,0,0,0,0,0,0,2000005,3,65,0,1,103,1,1", "514,2000006,0,1,0,1,1,1,0,2000000,1,0,15,65,60,0,80",
            "515,2000006,3,0,0,0,0,0,1,2000005,3,65,0,0,103,1,1", "515,2000006,3,0,0,0,0,0,0,2000005,3,65,0,1,103,1,1",
            "515,2000006,0,1,0,1,1,1,0,2000000,1,0,15,65,60,0,80", "515,2000007,3,0,0,0,0,0,1,2000006,3,81,0,0,119,1,1",
            "515,2000007,3,0,0,0,0,0,0,2000006,3,81,0,1,119,1,1", "515,2000007,0,1,0,1,1,1,0,2000000,1,0,15,81,60,0,80",
            "515,2000007,3,0,0,0,0,0,1,2000006,3,81,0,0,119,1,1", "515,2000007,3,0,0,0,0,0,0,2000006,3,81,0,1,119,1,1",
            "515,2000007,0,1,0,1,1,1,0,2000000,1,0,15,81,60,0,80", "515,2000007,3,0,0,0,0,0,1,2000006,3,81,0,0,119,1,1",
            "515,2000007,3,0,0,0,0,0,0,2000006,3,81,0,1,119,1,1", "515,2000007,0,1,0,1,1,1,0,2000000,1,0,15,81,60,0,80",
            "515,2000007,3,0,0,0,0,0,1,2000006,3,81,0,0,119,1,1", "515,2000007,3,0,0,0,0,0,0,2000006,3,81,0,1,119,1,1",
            "515,2000007,0,1,0,1,1,1,0,2000000,1,0,15,81,60,0,80", "514,2000008,3,0,0,0,0,0,1,2000007,3,97,0,0,135,1,1",
            "514,2000008,3,0,0,0,0,0,0,2000007,3,97,0,1,135,1,1", "514,2000008,0,1,0,1,1,1,0,2000000,1,0,15,97,60,0,80",
            "514,2000008,3,0,0,0,0,0,1,2000007,3,97,0,0,135,1,1", "514,2000008,3,0,0,0,0,0,0,2000007,3,97,0,1,135,1,1",
            "514,2000008,0,1,0,1,1,1,0,2000000,1,0,15,97,60,0,80", "514,2000008,3,0,0,0,0,0,1,2000007,3,97,0,0,135,1,1",
            "514,2000008,3,0,0,0,0,0,0,2000007,3,97,0,1,135,1,1", "514,2000008,0,1,0,1,1,1,0,2000000,1,0,15,97,60,0,80",
            "514,2000005,15,1,0,0,0,0,1,2000004,2,49,0,0,87,1,1", "514,2000005,15,1,0,0,0,0,0,2000004,2,49,0,1,87,1,1",
            "514,2000005,121,1,0,0,1,1,0,2000000,1,0,15,49,60,0,1", "514,2000006,15,1,0,0,0,0,1,2000005,3,65,0,0,103,1,1",
            "514,2000006,15,1,0,0,0,0,0,2000005,3,65,0,1,103,1,1", "514,2000006,121,1,0,0,1,1,0,2000000,1,0,15,65,60,0,1",
            "515,2000006,15,1,0,0,0,0,1,2000005,3,65,0,0,103,1,1", "515,2000006,15,1,0,0,0,0,0,2000005,3,65,0,1,103,1,1",
            "515,2000006,121,1,0,0,1,1,0,2000000,1,0,15,65,60,0,1", "515,2000007,15,1,0,0,0,0,1,2000006,3,81,0,0,119,1,1",
            "515,2000007,15,1,0,0,0,0,0,2000006,3,81,0,1,119,1,1", "515,2000007,121,1,0,0,1,1,0,2000000,1,0,15,81,60,0,1",
            "515,2000007,15,1,0,0,0,0,1,2000006,3,81,0,0,119,1,1", "515,2000007,15,1,0,0,0,0,0,2000006,3,81,0,1,119,1,1",
            "515,2000007,121,1,0,0,1,1,0,2000000,1,0,15,81,60,0,1", "515,2000007,15,1,0,0,0,0,1,2000006,3,81,0,0,119,1,1",
            "515,2000007,15,1,0,0,0,0,0,2000006,3,81,0,1,119,1,1", "515,2000007,121,1,0,0,1,1,0,2000000,1,0,15,81,60,0,1",
            "515,2000007,15,1,0,0,0,0,1,2000006,3,81,0,0,119,1,1", "515,2000007,15,1,0,0,0,0,0,2000006,3,81,0,1,119,1,1",
            "515,2000007,121,1,0,0,1,1,0,2000000,1,0,15,81,60,0,1", "514,2000008,15,1,0,0,0,0,1,2000007,3,97,0,0,135,1,1",
            "514,2000008,15,1,0,0,0,0,0,2000007,3,97,0,1,135,1,1", "514,2000008,121,1,0,0,1,1,0,2000000,1,0,15,97,60,0,1",
            "514,2000008,15,1,0,0,0,0,1,2000007,3,97,0,0,135,1,1", "514,2000008,15,1,0,0,0,0,0,2000007,3,97,0,1,135,1,1",
            "514,2000008,121,1,0,0,1,1,0,2000000,1,0,15,97,60,0,1", "514,2000008,15,1,0,0,0,0,1,2000007,3,97,0,0,135,1,1",
            "514,2000008,15,1,0,0,0,0,0,2000007,3,97,0,1,135,1,1", "514,2000008,121,1,0,0,1,1,0,2000000,1,0,15,97,60,0,1"
        ];
    }
}
