using System.Globalization;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-immediate-so, TEST-SNP-002.
/// Verify the drive's second-clock arithmetic results and associated mechanism state.
/// </summary>
public sealed partial class C64Native1541ImmediateOverflowTests
{
    private sealed record Rotation(ulong Clock, uint Head, uint Index, ulong Lead, int Delay, int Counter, int Filter);
    private sealed record Sample(ushort Pc, long Clock, byte Accumulator, byte Nzvc, bool Edge, bool Level, Rotation Phase);
    private sealed record ArithmeticCase(byte Opcode, byte Accumulator, byte Operand, byte Flags, int Delay, bool Motor, bool Edge,
        byte Result, byte Nzvc, bool ResultEdge, bool ResultLevel, Rotation ResultPhase);

    private static readonly Rotation Due = new(2000002, 2, 17, 0, 0, 55, 1);
    private static readonly Rotation Later = Due with { Delay = 1 };
    private static readonly Rotation Idle = new(2000000, 1, 0, 15, 17, 60, 0);
    private static readonly ArithmeticCase[] Cases =
    [
        new(0x69, 0x01, 0x01, 0x64, 17, true, false, 0x02, 0x00, false, true, Due),
        new(0x69, 0x01, 0x01, 0x64, 18, true, false, 0x02, 0x00, false, false, Later),
        new(0x69, 0x50, 0x50, 0x24, 17, true, true, 0xa0, 0xc0, true, false, Idle),
        new(0x69, 0x15, 0x05, 0x6c, 17, true, true, 0x20, 0x00, false, true, Due),
        new(0x69, 0x50, 0x50, 0x2c, 17, true, true, 0x00, 0xc1, true, false, Idle),
        new(0xe9, 0x10, 0x01, 0x65, 17, true, false, 0x0f, 0x01, false, true, Due),
        new(0xe9, 0x80, 0x01, 0x25, 17, true, true, 0x7f, 0x41, true, false, Idle),
        new(0xe9, 0x10, 0x01, 0x2d, 17, false, true, 0x09, 0x01, false, false, Idle),
        new(0xe9, 0x80, 0x01, 0x2d, 17, true, true, 0x79, 0x41, true, false, Idle),
        new(0x6b, 0xff, 0xff, 0x64, 17, true, false, 0x7f, 0x01, false, true, Due),
        new(0x6b, 0x80, 0xff, 0x24, 17, true, true, 0x40, 0x41, true, false, Idle),
        new(0x6b, 0xff, 0xff, 0x6c, 17, true, false, 0xd5, 0x01, false, true, Due),
        new(0x6b, 0x80, 0xff, 0x2c, 17, true, true, 0xa0, 0x41, true, false, Idle),
        new(0xeb, 0x10, 0x01, 0x65, 17, true, false, 0x0f, 0x01, false, true, Due),
        new(0xeb, 0x80, 0x01, 0x2d, 17, true, true, 0x79, 0x41, true, false, Idle)
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock drive immediate arithmetic rejects wrong value flags and phase.2026-11-27, ac-c64-native-c1541-immediate-so. Prove the comparison discriminates the stock arithmetic and SO responses.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_drive_immediate_arithmetic_rejects_wrong_value_flags_and_phase()
    {
        string[] stock =
        [
            "514,2000002,2,0,0,0,0,0,1,2000002,2,17,0,0,55,1",
            "514,2000002,2,0,0,0,0,0,0,2000002,2,17,0,1,55,1",
            "514,2000002,160,0,0,1,1,1,0,2000000,1,0,15,17,60,0",
            "514,2000002,32,0,0,0,0,0,1,2000002,2,17,0,0,55,1",
            "514,2000002,0,1,0,1,1,1,0,2000000,1,0,15,17,60,0",
            "514,2000002,15,1,0,0,0,0,1,2000002,2,17,0,0,55,1",
            "514,2000002,127,1,0,0,1,1,0,2000000,1,0,15,17,60,0",
            "514,2000002,9,1,0,0,0,0,0,2000000,1,0,15,17,60,0",
            "514,2000002,121,1,0,0,1,1,0,2000000,1,0,15,17,60,0",
            "514,2000002,127,1,0,0,0,0,1,2000002,2,17,0,0,55,1",
            "514,2000002,64,1,0,0,1,1,0,2000000,1,0,15,17,60,0",
            "514,2000002,213,1,0,0,0,0,1,2000002,2,17,0,0,55,1",
            "514,2000002,160,1,0,0,1,1,0,2000000,1,0,15,17,60,0",
            "514,2000002,15,1,0,0,0,0,1,2000002,2,17,0,0,55,1",
            "514,2000002,121,1,0,0,1,1,0,2000000,1,0,15,17,60,0"
        ];
        Assert.Equal(Cases.Length, stock.Length);
        for (int i = 0; i < Cases.Length; i++)
            AssertSample(Cases[i], DecodeStockReply(stock[i]));

        var test = Cases[0];
        var a = DecodeStockReply(stock[0]);
        foreach (var wrong in new[]
        {
            a with { Pc = 0x0201 },
            a with { Clock = 2000003 },
            a with { Accumulator = 1 },
            a with { Nzvc = 0x80 },
            a with { Nzvc = 0x40 },
            a with { Nzvc = 0x02 },
            a with { Nzvc = 0x01 },
            a with { Edge = true },
            a with { Level = false },
            a with { Phase = Due with { Clock = 2000001 } },
            a with { Phase = Due with { Head = 1 } },
            a with { Phase = Due with { Index = 16 } },
            a with { Phase = Due with { Lead = 15 } },
            a with { Phase = Due with { Delay = 1 } },
            a with { Phase = Due with { Counter = 60 } },
            a with { Phase = Due with { Filter = 0 } }
        })
            Assert.ThrowsAny<XunitException>(() => AssertSample(test, wrong));

        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[7], DecodeStockReply(stock[7]) with { Edge = true }));
        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[14], DecodeStockReply(stock[14]) with { Edge = false }));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-immediate-so. Decode the recorded VICE flags and drive state.</summary>
    private static Sample DecodeStockReply(string reply)
    {
        int[] fields = Array.ConvertAll(reply.Split(','), field => int.Parse(field, CultureInfo.InvariantCulture));
        Assert.Equal(16, fields.Length);
        byte nzvc = (byte)((fields[5] << 7) | (fields[6] << 6) | (fields[4] << 1) | fields[3]);
        return new((ushort)fields[0], fields[1], (byte)fields[2], nzvc,
            fields[7] != 0, fields[8] != 0, new((ulong)fields[9], (uint)fields[10], (uint)fields[11],
                (ulong)fields[12], fields[13], fields[14], fields[15]));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-immediate-so. Share the same result and rotation assertion with the live drive.</summary>
    private static void AssertSample(ArithmeticCase test, Sample actual) =>
        Assert.Equal(new Sample(0x0202, 2000002, test.Result, test.Nzvc, test.ResultEdge, test.ResultLevel, test.ResultPhase), actual);
}
