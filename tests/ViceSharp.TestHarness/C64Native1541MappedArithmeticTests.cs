using System.Globalization;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mapped-alu-so, TEST-SNP-002.
/// Check the stock 1541 arithmetic state and source-defined grouped memory accesses.
/// </summary>
/// <remarks>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed partial class C64Native1541MappedArithmeticTests
{
    private const long DriveStart = 2_000_000;
    private const ushort Start = 0x0200;
    private const int Operand = -1;

    private sealed record Rotation(ulong Clock, uint Head, uint Index, ulong Lead, int Delay, int Counter, int Filter);
    private sealed record Sample(ushort Pc, long Clock, byte A, byte Nzvc, bool Edge, bool Level, Rotation Phase);
    private sealed record Transfer(int Clock, ushort Address, int Value, bool IsWrite = false);
    private sealed record Addressing(byte Delta, byte Low, byte High, byte X, byte Y, ushort? Pointer,
        ushort Target, int Cycles, Transfer[] Tail);
    private sealed record Path(Addressing Mode, byte Opcode, byte A, byte Value, byte P, bool SavedEdge,
        int Delay, Sample Expected, Transfer[] Trace);

    private static readonly Addressing[] Modes =
    [
        new(0x05, 0x10, 0, 0, 0, null, 0x10, 3, [new(2, 0x10, Operand)]),
        new(0x15, 0xff, 0, 2, 0, null, 1, 4, [new(2, 0xff, 0xea), new(2, 1, Operand)]),
        new(0x0d, 0x40, 3, 0, 0, null, 0x0340, 4, [new(2, 0x0202, 3), new(3, 0x0340, Operand)]),
        new(0x1d, 0x40, 3, 4, 0, null, 0x0344, 4, [new(2, 0x0202, 3), new(3, 0x0344, Operand)]),
        new(0x1d, 0xff, 3, 2, 0, null, 0x0401, 5,
            [new(2, 0x0202, 3), new(3, 0x0301, 0xea), new(4, 0x0401, Operand)]),
        new(0x19, 0x40, 3, 0, 4, null, 0x0344, 4, [new(2, 0x0202, 3), new(3, 0x0344, Operand)]),
        new(0x19, 0xff, 3, 0, 2, null, 0x0401, 5,
            [new(2, 0x0202, 3), new(3, 0x0301, 0xea), new(4, 0x0401, Operand)]),
        new(0x01, 0xfe, 0, 1, 0, 0x0340, 0x0340, 6,
            [new(5, 0xfe, 0xea), new(5, 0xff, 0x40), new(5, 0, 3), new(5, 0x0340, Operand)]),
        new(0x11, 0xff, 0, 0, 4, 0x0340, 0x0344, 5,
            [new(4, 0xff, 0x40), new(4, 0, 3), new(4, 0x0344, Operand)]),
        new(0x11, 0xff, 0, 0, 2, 0x03ff, 0x0401, 6,
            [new(4, 0xff, 0xff), new(4, 0, 3), new(5, 0x0301, 0xea), new(5, 0x0401, Operand)])
    ];

    /// <summary>2026-11-27, ac-c64-native-c1541-mapped-alu-so. Combine exact addressing leaves with the three recorded SO outcomes.</summary>
    private static IEnumerable<Path> Cases()
    {
        foreach (bool subtract in new[] { false, true })
        foreach (Addressing mode in Modes)
        for (int variant = 0; variant < 3; variant++)
        {
            byte opcode = (byte)((subtract ? 0xe0 : 0x60) + mode.Delta);
            bool setOverflow = variant == 2;
            bool level = variant == 0;
            int index = (mode.Cycles - 1) * 16 + 1;
            int delay = index + (variant == 1 ? 1 : 0);
            byte a = setOverflow ? (subtract ? (byte)0x80 : (byte)0x50) : (subtract ? (byte)0x10 : (byte)1);
            byte data = setOverflow && !subtract ? (byte)0x50 : (byte)1;
            byte p = (byte)((setOverflow ? 0x2c : 0x64) + (subtract ? 1 : 0));
            byte result = subtract ? (setOverflow ? (byte)0x79 : (byte)0x0f) : (setOverflow ? (byte)0 : (byte)2);
            byte nzvc = (byte)((subtract ? 1 : 0) | (setOverflow ? (subtract ? 0x40 : 0xc1) : 0));
            var rotation = setOverflow
                ? new Rotation(DriveStart, 1, 0, 15, delay, 60, 0)
                : new Rotation((ulong)(DriveStart + mode.Cycles), mode.Cycles <= 4 ? 2u : 3u, (uint)index,
                    0, level ? 0 : 1, 55 + 16 * (mode.Cycles - 2), 1);
            ushort pc = mode.High == 0 ? (ushort)0x0202 : (ushort)0x0203;
            Transfer[] trace = [new(0, Start, opcode), new(1, Start + 1, mode.Low),
                .. mode.Tail.Select(transfer => transfer.Value == Operand ? transfer with { Value = data } : transfer)];
            yield return new(mode, opcode, a, data, p, setOverflow, delay,
                new(pc, DriveStart + mode.Cycles, result, nzvc, setOverflow, level, rotation), trace);
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-mapped-alu-so. Independently seed the actual or mocked RAM.</summary>
    private static void LoadMemory(Addressing mode, byte opcode, byte value, Action<ushort, byte> write)
    {
        write(Start, opcode);
        write(Start + 1, mode.Low);
        write(Start + 2, mode.High);
        write(1, 0xea);
        write(0x10, 0xea);
        write(0xfe, 0xea);
        write(0xff, 0xea);
        write(0x0301, 0xea);
        if (mode.Pointer is ushort pointer)
        {
            write(0xff, (byte)pointer);
            write(0, (byte)(pointer >> 8));
        }
        write(mode.Target, value);
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock drive mapped arithmetic rejects wrong reads and so.2026-11-27, ac-c64-native-c1541-mapped-alu-so. Prove ordered and timed reads and stock state reject specific wrong responses.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_drive_mapped_arithmetic_rejects_wrong_reads_and_so()
    {
        string[] raw =
        CreateMappedArithmeticReplies();
        Path[] cases = Cases().ToArray();
        Assert.Equal(raw.Length, cases.Length);
        for (int i = 0; i < cases.Length; i++)
        {
            var path = cases[i];
            var ram = new byte[2048];
            LoadMemory(path.Mode, path.Opcode, path.Value, (address, value) => ram[address] = value);
            Transfer[] trace = [.. path.Trace.Select(read => read with { Value = ram[read.Address] })];
            Sample stock = DecodeStockReply(raw[i]);
            Compare(path, stock, trace);
            Transfer last = trace[^1];
            Assert.ThrowsAny<XunitException>(() => Compare(path, stock, trace[..^1]));
            Assert.ThrowsAny<XunitException>(() => Compare(path, stock, [.. trace[..^1], last with { Clock = last.Clock + 1 }]));
            Assert.ThrowsAny<XunitException>(() => Compare(path, stock, [.. trace[..^1], last with { Address = (ushort)(last.Address ^ 1) }]));
            Assert.ThrowsAny<XunitException>(() => Compare(path, stock, [.. trace[..^1], last with { Value = last.Value ^ 1 }]));
            Assert.ThrowsAny<XunitException>(() => Compare(path, stock with { Edge = !stock.Edge }, trace));
        }

        var first = cases[0];
        var a = DecodeStockReply(raw[0]);
        foreach (Sample wrong in new[]
        {
            a with { Pc = 0x0201 }, a with { Clock = 2000002 }, a with { A = 1 }, a with { Level = false },
            a with { Nzvc = 0x01 }, a with { Nzvc = 0x02 }, a with { Nzvc = 0x40 }, a with { Nzvc = 0x80 },
            a with { Phase = a.Phase with { Clock = 2000002 } }, a with { Phase = a.Phase with { Head = 1 } },
            a with { Phase = a.Phase with { Index = 32 } }, a with { Phase = a.Phase with { Lead = 15 } },
            a with { Phase = a.Phase with { Delay = 1 } }, a with { Phase = a.Phase with { Counter = 60 } },
            a with { Phase = a.Phase with { Filter = 0 } }
        })
            Assert.ThrowsAny<XunitException>(() => Compare(first, wrong, first.Trace));

        var grouped = cases[21];
        var reversed = grouped.Trace.ToArray();
        (reversed[2], reversed[3]) = (reversed[3], reversed[2]);
        Assert.ThrowsAny<XunitException>(() => Compare(grouped, DecodeStockReply(raw[21]), reversed));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-mapped-alu-so. Decode the unmodified stock arithmetic and rotation row.</summary>
    private static Sample DecodeStockReply(string reply)
    {
        int[] f = Array.ConvertAll(reply.Split(','), field => int.Parse(field, CultureInfo.InvariantCulture));
        Assert.Equal(16, f.Length);
        return new((ushort)f[0], f[1], (byte)f[2], (byte)((f[5] << 7) | (f[6] << 6) | (f[4] << 1) | f[3]),
            f[7] != 0, f[8] != 0, new((ulong)f[9], (uint)f[10], (uint)f[11], (ulong)f[12], f[13], f[14], f[15]));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-mapped-alu-so. Use identical outcome and read assertions for mock and production.</summary>
    private static void Compare(Path path, Sample sample, Transfer[] trace)
    {
        Assert.Equal(path.Expected, sample);
        Assert.Equal(path.Trace, trace);
    }

    /// <summary>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    private static string[] CreateMappedArithmeticReplies()
    {
        return [
            "514,2000003,2,0,0,0,0,0,1,2000003,2,33,0,0,71,1", "514,2000003,2,0,0,0,0,0,0,2000003,2,33,0,1,71,1",
            "514,2000003,0,1,0,1,1,1,0,2000000,1,0,15,33,60,0", "514,2000004,2,0,0,0,0,0,1,2000004,2,49,0,0,87,1",
            "514,2000004,2,0,0,0,0,0,0,2000004,2,49,0,1,87,1", "514,2000004,0,1,0,1,1,1,0,2000000,1,0,15,49,60,0",
            "515,2000004,2,0,0,0,0,0,1,2000004,2,49,0,0,87,1", "515,2000004,2,0,0,0,0,0,0,2000004,2,49,0,1,87,1",
            "515,2000004,0,1,0,1,1,1,0,2000000,1,0,15,49,60,0", "515,2000004,2,0,0,0,0,0,1,2000004,2,49,0,0,87,1",
            "515,2000004,2,0,0,0,0,0,0,2000004,2,49,0,1,87,1", "515,2000004,0,1,0,1,1,1,0,2000000,1,0,15,49,60,0",
            "515,2000005,2,0,0,0,0,0,1,2000005,3,65,0,0,103,1", "515,2000005,2,0,0,0,0,0,0,2000005,3,65,0,1,103,1",
            "515,2000005,0,1,0,1,1,1,0,2000000,1,0,15,65,60,0", "515,2000004,2,0,0,0,0,0,1,2000004,2,49,0,0,87,1",
            "515,2000004,2,0,0,0,0,0,0,2000004,2,49,0,1,87,1", "515,2000004,0,1,0,1,1,1,0,2000000,1,0,15,49,60,0",
            "515,2000005,2,0,0,0,0,0,1,2000005,3,65,0,0,103,1", "515,2000005,2,0,0,0,0,0,0,2000005,3,65,0,1,103,1",
            "515,2000005,0,1,0,1,1,1,0,2000000,1,0,15,65,60,0", "514,2000006,2,0,0,0,0,0,1,2000006,3,81,0,0,119,1",
            "514,2000006,2,0,0,0,0,0,0,2000006,3,81,0,1,119,1", "514,2000006,0,1,0,1,1,1,0,2000000,1,0,15,81,60,0",
            "514,2000005,2,0,0,0,0,0,1,2000005,3,65,0,0,103,1", "514,2000005,2,0,0,0,0,0,0,2000005,3,65,0,1,103,1",
            "514,2000005,0,1,0,1,1,1,0,2000000,1,0,15,65,60,0", "514,2000006,2,0,0,0,0,0,1,2000006,3,81,0,0,119,1",
            "514,2000006,2,0,0,0,0,0,0,2000006,3,81,0,1,119,1", "514,2000006,0,1,0,1,1,1,0,2000000,1,0,15,81,60,0",
            "514,2000003,15,1,0,0,0,0,1,2000003,2,33,0,0,71,1", "514,2000003,15,1,0,0,0,0,0,2000003,2,33,0,1,71,1",
            "514,2000003,121,1,0,0,1,1,0,2000000,1,0,15,33,60,0", "514,2000004,15,1,0,0,0,0,1,2000004,2,49,0,0,87,1",
            "514,2000004,15,1,0,0,0,0,0,2000004,2,49,0,1,87,1", "514,2000004,121,1,0,0,1,1,0,2000000,1,0,15,49,60,0",
            "515,2000004,15,1,0,0,0,0,1,2000004,2,49,0,0,87,1", "515,2000004,15,1,0,0,0,0,0,2000004,2,49,0,1,87,1",
            "515,2000004,121,1,0,0,1,1,0,2000000,1,0,15,49,60,0", "515,2000004,15,1,0,0,0,0,1,2000004,2,49,0,0,87,1",
            "515,2000004,15,1,0,0,0,0,0,2000004,2,49,0,1,87,1", "515,2000004,121,1,0,0,1,1,0,2000000,1,0,15,49,60,0",
            "515,2000005,15,1,0,0,0,0,1,2000005,3,65,0,0,103,1", "515,2000005,15,1,0,0,0,0,0,2000005,3,65,0,1,103,1",
            "515,2000005,121,1,0,0,1,1,0,2000000,1,0,15,65,60,0", "515,2000004,15,1,0,0,0,0,1,2000004,2,49,0,0,87,1",
            "515,2000004,15,1,0,0,0,0,0,2000004,2,49,0,1,87,1", "515,2000004,121,1,0,0,1,1,0,2000000,1,0,15,49,60,0",
            "515,2000005,15,1,0,0,0,0,1,2000005,3,65,0,0,103,1", "515,2000005,15,1,0,0,0,0,0,2000005,3,65,0,1,103,1",
            "515,2000005,121,1,0,0,1,1,0,2000000,1,0,15,65,60,0", "514,2000006,15,1,0,0,0,0,1,2000006,3,81,0,0,119,1",
            "514,2000006,15,1,0,0,0,0,0,2000006,3,81,0,1,119,1", "514,2000006,121,1,0,0,1,1,0,2000000,1,0,15,81,60,0",
            "514,2000005,15,1,0,0,0,0,1,2000005,3,65,0,0,103,1", "514,2000005,15,1,0,0,0,0,0,2000005,3,65,0,1,103,1",
            "514,2000005,121,1,0,0,1,1,0,2000000,1,0,15,65,60,0", "514,2000006,15,1,0,0,0,0,1,2000006,3,81,0,0,119,1",
            "514,2000006,15,1,0,0,0,0,0,2000006,3,81,0,1,119,1", "514,2000006,121,1,0,0,1,1,0,2000000,1,0,15,81,60,0"
        ];
    }
}
