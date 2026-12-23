using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

/// <summary>
/// FR-VIC20-003, TR-SYSTEM-CORE-001 and TEST-VICE-001.
/// 2026-12-19, ac-vic20-live-via-timer1-interrupt. Check request time, ordered
/// PHI2 transfers, and the registers visible during stock IRQ and NMI entry.
/// </summary>
public sealed partial class Vic20LiveViaInterruptTests
{
    /// <summary>Prove the entry assertions reject each incorrect scripted observation.</summary>
    [Theory]
    [InlineData("vic20", false)]
    [InlineData("vic20", true)]
    [InlineData("vic20ntsc", false)]
    [InlineData("vic20ntsc", true)]
    public void Mock_accepts_stock_entry_and_rejects_wrong_observations(string model, bool nmi)
    {
        var stock = CreateExpectedEntry(nmi);
        var correct = new EntryObservation(model, nmi, 55, [.. stock.Clocks]);
        AssertEntry(model, nmi, correct);
        Reject(model, nmi, correct with { SourceClock = 54 });
        Reject(model, nmi, correct with { SourceClock = 56 });
        Reject(model, nmi, correct with { Nmi = !nmi });
        Reject(model, nmi, correct with { Model = string.Equals(model, "vic20", StringComparison.Ordinal) ? "vic20ntsc" : "vic20" });
        Reject(model, nmi, correct with { Clocks = [.. correct.Clocks.Where(row => row.Clock != 60)] });
        Reject(model, nmi, correct with { Clocks = [.. correct.Clocks.Take(5), correct.Clocks[4], .. correct.Clocks.Skip(5)] });
        Reject(model, nmi, correct with { Clocks = [.. correct.Clocks.Reverse()] });
        RejectClock(model, nmi, correct, 57, row => row with { Kind = TransferKind.DummyRead });
        RejectClock(model, nmi, correct, 59, row => row with { Kind = TransferKind.Read });
        RejectClock(model, nmi, correct, 61, row => row with { Clock = 60 });
        RejectClock(model, nmi, correct, 62, row => row with { Sp = 0xFE });
        RejectClock(model, nmi, correct, 63, row => row with { Data = (byte)(row.Data | 0x10) });
        RejectClock(model, nmi, correct, 64, row => row with { Kind = TransferKind.Write });
        RejectClock(model, nmi, correct, 64, row => row with { P = (byte)(row.P ^ 0x04) });
        RejectClock(model, nmi, correct, 65, row => row with { Address = (ushort)(row.Address ^ 0x0004) });
        RejectClock(model, nmi, correct, 65, row => row with { Data = (byte)(row.Data ^ 1) });
        RejectClock(model, nmi, correct, 65, row => row with { Pc = correct.Clocks[^1].Pc });
        RejectClock(model, nmi, correct, 66, row => row with { Pc = 0x0225 });
    }

    /// <summary>Compare fields at the selected PHI2 boundary in the original source-clock order.</summary>
    private static void AssertEntry(string model, bool nmi, EntryObservation observed)
    {
        var expected = CreateExpectedEntry(nmi);
        Assert.Equal(model, observed.Model);
        Assert.Equal(nmi, observed.Nmi);
        Assert.Equal(expected.SourceClock, observed.SourceClock);
        Assert.Equal((IEnumerable<ObservedClock>)expected.Clocks, observed.Clocks);
    }

    /// <summary>Require an assertion failure from the production-bound comparison itself.</summary>
    private static void Reject(string model, bool nmi, EntryObservation observation) =>
        Assert.ThrowsAny<XunitException>(() => AssertEntry(model, nmi, observation));

    /// <summary>Change one field at one closing clock while preserving the other observations.</summary>
    private static void RejectClock(string model, bool nmi, EntryObservation observation,
        int clock, Func<ObservedClock, ObservedClock> change)
    {
        var clocks = observation.Clocks.Select(row => row.Clock == clock ? change(row) : row).ToArray();
        Reject(model, nmi, observation with { Clocks = clocks });
    }

    /// <summary>Decode the independently captured PAL and NTSC xvic IRQ and NMI entry windows.</summary>
    private static (int SourceClock, ObservedClock[] Clocks) CreateExpectedEntry(bool nmi)
    {
        const ushort interrupted = 0x0225;
        ushort vector = nmi ? (ushort)0xFFFA : (ushort)0xFFFE;
        ushort handler = nmi ? (ushort)0xFEA9 : (ushort)0xFF72;
        var vectorStatus = nmi ? (byte)0x22 : (byte)0x26;
        return (55,
        [
            new(55, 0x0223, 0x22, 0xFF, TransferKind.Read, 0x0223, 0xEA),
            new(56, 0x0223, 0x22, 0xFF, TransferKind.Read, 0x0224, 0xEA),
            new(57, 0x0224, 0x22, 0xFF, TransferKind.Read, 0x0224, 0xEA),
            new(58, 0x0224, 0x22, 0xFF, TransferKind.Read, 0x0225, 0xEA),
            new(59, interrupted, 0x22, 0xFF, TransferKind.DummyRead, interrupted, 0xEA),
            new(60, interrupted, 0x22, 0xFF, TransferKind.DummyRead, interrupted, 0xEA),
            new(61, interrupted, 0x22, 0xFE, TransferKind.Write, 0x01FF, 0x02),
            new(62, interrupted, 0x22, 0xFD, TransferKind.Write, 0x01FE, 0x25),
            new(63, interrupted, 0x22, 0xFC, TransferKind.Write, 0x01FD, 0x22),
            new(64, interrupted, vectorStatus, 0xFC, TransferKind.Read, vector, unchecked((byte)handler)),
            new(65, interrupted, vectorStatus, 0xFC, TransferKind.Read, (ushort)(vector + 1), (byte)(handler >> 8)),
            new(66, handler, 0x26, 0xFC, TransferKind.Read, handler, nmi ? (byte)0x78 : (byte)0x48)
        ]);
    }

    /// <summary>Classify physical access without inferring it from the address.</summary>
    private enum TransferKind { Read, DummyRead, Write }

    /// <summary>One closed clock and its CPU state and transfer.</summary>
    private sealed record ObservedClock(int Clock, ushort Pc, byte P, byte Sp, TransferKind Kind, ushort Address, byte Data);

    /// <summary>Timer source identity and the collected entry window.</summary>
    private sealed record EntryObservation(string Model, bool Nmi, int SourceClock, ObservedClock[] Clocks);
}
