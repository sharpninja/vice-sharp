using System.Globalization;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-bit-so, TEST-SNP-002.
/// Verify both drive BIT forms against the source-derived SO circuit observations.
/// </summary>
public sealed partial class C64Native1541BitOverflowTests
{
    private sealed record Rotation(ulong Clock, uint Head, uint Index, ulong Lead, int Delay, int Counter, int Filter);
    private sealed record Sample(ushort Pc, long Clock, bool Zero, bool Negative, bool Overflow, bool Edge, bool Level, Rotation Phase);
    private sealed record BitCase(byte Opcode, byte Data, byte Flags, int Delay, bool Motor, bool Edge, Sample Expected);

    private static readonly Rotation ZeroPageDue = new(2000003, 2, 33, 0, 0, 71, 1);
    private static readonly Rotation AbsoluteDue = new(2000004, 2, 49, 0, 0, 87, 1);
    private static readonly Rotation ZeroPageIdle = new(2000000, 1, 0, 15, 33, 60, 0);
    private static readonly Rotation AbsoluteIdle = ZeroPageIdle with { Delay = 49 };
    private static readonly BitCase[] Cases =
    [
        new(0x24, 0x81, 0x64, 33, true, false, new(0x0202, 2000003, false, true, false, false, true, ZeroPageDue)),
        new(0x24, 0x80, 0x64, 34, true, false, new(0x0202, 2000003, true, true, false, false, false, ZeroPageDue with { Delay = 1 })),
        new(0x24, 0x40, 0x24, 33, true, true, new(0x0202, 2000003, true, false, true, true, false, ZeroPageIdle)),
        new(0x24, 0x00, 0x24, 33, false, true, new(0x0202, 2000003, true, false, false, false, false, ZeroPageIdle)),
        new(0x2c, 0x81, 0x64, 49, true, false, new(0x0203, 2000004, false, true, false, false, true, AbsoluteDue)),
        new(0x2c, 0x80, 0x64, 50, true, false, new(0x0203, 2000004, true, true, false, false, false, AbsoluteDue with { Delay = 1 })),
        new(0x2c, 0x40, 0x24, 49, true, true, new(0x0203, 2000004, true, false, true, true, false, AbsoluteIdle)),
        new(0x2c, 0x00, 0x24, 49, false, true, new(0x0203, 2000004, true, false, false, false, false, AbsoluteIdle))
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock drive bit rejects wrong flags and overflow phase.2026-11-27, ac-c64-native-c1541-bit-so. Feed the eight independent stock replies and reject corrupted phase fields.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_drive_bit_rejects_wrong_flags_and_overflow_phase()
    {
        string[] stock =
        [
            "514,2000003,0,1,0,0,1,2000003,2,33,0,0,71,1",
            "514,2000003,1,1,0,0,0,2000003,2,33,0,1,71,1",
            "514,2000003,1,0,1,1,0,2000000,1,0,15,33,60,0",
            "514,2000003,1,0,0,0,0,2000000,1,0,15,33,60,0",
            "515,2000004,0,1,0,0,1,2000004,2,49,0,0,87,1",
            "515,2000004,1,1,0,0,0,2000004,2,49,0,1,87,1",
            "515,2000004,1,0,1,1,0,2000000,1,0,15,49,60,0",
            "515,2000004,1,0,0,0,0,2000000,1,0,15,49,60,0"
        ];
        Assert.Equal(Cases.Length, stock.Length);
        for (int i = 0; i < Cases.Length; i++)
            AssertSample(Cases[i], DecodeStockReply(stock[i]));

        var test = Cases[0];
        var a = DecodeStockReply(stock[0]);
        foreach (var wrong in new[]
        {
            a with { Pc = 0x0203 },
            a with { Clock = 2000004 },
            a with { Zero = true },
            a with { Negative = false },
            a with { Overflow = true },
            a with { Edge = true },
            a with { Level = false },
            a with { Phase = ZeroPageDue with { Clock = 2000002 } },
            a with { Phase = ZeroPageDue with { Head = 1 } },
            a with { Phase = ZeroPageDue with { Index = 32 } },
            a with { Phase = ZeroPageDue with { Lead = 15 } },
            a with { Phase = ZeroPageDue with { Delay = 1 } },
            a with { Phase = ZeroPageDue with { Counter = 60 } },
            a with { Phase = ZeroPageDue with { Filter = 0 } }
        })
            Assert.ThrowsAny<XunitException>(() => AssertSample(test, wrong));

        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[6], DecodeStockReply(stock[6]) with { Edge = false }));
        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[7], DecodeStockReply(stock[7]) with { Edge = true }));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-bit-so. Adapt a recorded pinned VICE row to the shared comparison.</summary>
    private static Sample DecodeStockReply(string reply)
    {
        int[] fields = Array.ConvertAll(reply.Split(','), field => int.Parse(field, CultureInfo.InvariantCulture));
        Assert.Equal(14, fields.Length);
        return new((ushort)fields[0], fields[1], fields[2] != 0, fields[3] != 0, fields[4] != 0,
            fields[5] != 0, fields[6] != 0, new((ulong)fields[7], (uint)fields[8], (uint)fields[9],
                (ulong)fields[10], fields[11], fields[12], fields[13]));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-bit-so. Compare the same fields for recorded and live replies.</summary>
    private static void AssertSample(BitCase test, Sample actual) => Assert.Equal(test.Expected, actual);
}
