using ViceSharp.Abstractions;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.C64ObserverAccess;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, TR-CYCLE-001 ac-02/ac-04 and TEST-VICE-001 ac-04.
/// Check independent x64sc PHI2 evidence for the two BA edges and for
/// real stack writes completed while the VIC-II prefetch counter is positive.
/// </summary>
public sealed class C64VicIiNativeArbitrationTests
{
    private const string NativeBadline = """
        VICE_OBS,1,6433,PHI2,1,1,read,33026,129,0,0,3223
        VICE_OBS,1,6435,PHI2,1,0,read,33024,76,0,0,3224
        VICE_OBS,1,6437,PHI2,1,0,idle,0,,0,1,3225
        VICE_OBS,1,6439,PHI2,1,0,idle,0,,0,1,3226
        VICE_OBS,1,6441,PHI2,0,0,idle,0,,0,1,3227
        VICE_OBS,1,6519,PHI2,0,0,idle,0,,0,1,3266
        VICE_OBS,1,6521,PHI2,1,1,idle,0,,0,1,3267
        VICE_OBS,1,6523,PHI2,1,1,read,33025,0,0,0,3268
        """;

    private const string NativeSprite = """
        VICE_OBS,1,2109,PHI2,1,1,read,33026,129,0,0,1061
        VICE_OBS,1,2111,PHI2,1,0,read,33024,76,0,0,1062
        VICE_OBS,1,2113,PHI2,1,0,idle,0,,0,1,1063
        VICE_OBS,1,2115,PHI2,1,0,idle,0,,0,1,1064
        VICE_OBS,1,2117,PHI2,0,0,idle,0,,0,1,1065
        VICE_OBS,1,2119,PHI2,0,0,idle,0,,0,1,1066
        VICE_OBS,1,2121,PHI2,1,1,idle,0,,0,1,1067
        VICE_OBS,1,2123,PHI2,1,1,read,33025,0,0,0,1068
        """;

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-02/ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Observe CPU read holds at the BA edges of a badline and isolated sprite DMA.
    /// Acceptance: Check BA, AEC, and the read-hold boundaries against pinned VICE.
    /// </summary>
    [Theory]
    [InlineData(false, 3224, 3267)]
    [InlineData(true, 1062, 1067)]
    public void Read_hold_witness_distinguishes_BA_and_AEC(bool sprite, int fall, int release)
    {
        var fixture = Decode(sprite ? NativeSprite : NativeBadline);
        AssertReadWindow(fixture, fall, release);

        Reject(1, row => row with { Access = Idle, Address = 0, Data = null, Stolen = true });
        Reject(2, row => row with { Aec = false });
        Reject(3, row => row with { Stolen = false });
        Reject(4, row => row with { Aec = true });
        Reject(6, row => row with { Access = Read, Address = 0x8101, Data = 0, Stolen = false });
        Reject(7, row => row with { Clock = row.Clock + 1 });

        void Reject(int index, Func<C64ObserverRecord, C64ObserverRecord> change)
        {
            var wrong = (C64ObserverRecord[])fixture.Clone();
            wrong[index] = change(wrong[index]);
            Assert.ThrowsAny<XunitException>(() => AssertReadWindow(wrong, fall, release));
        }
    }

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Observe an interrupt entry during the BA-low lead window.
    /// Acceptance: The dummy read and both stack writes complete with AEC high before VIC-II takes the bus.
    /// </summary>
    [Fact]
    public void Stack_write_witness_keeps_real_writes_in_the_lead_window()
    {
        var actual = Decode("""
            VICE_OBS,1,4063635,PHI2,1,0,dummy,505,234,66,0,2031824
            VICE_OBS,1,4063637,PHI2,1,0,write,505,234,66,0,2031825
            VICE_OBS,1,4063639,PHI2,1,0,write,504,9,66,0,2031826
            VICE_OBS,1,4063641,PHI2,0,0,idle,0,,66,1,2031827
            """);
        AssertStackWindow(actual);
        var wrong = (C64ObserverRecord[])actual.Clone();
        wrong[2] = wrong[2] with { Stolen = true };
        Assert.ThrowsAny<XunitException>(() => AssertStackWindow(wrong));
        wrong[2] = actual[2] with { Aec = false };
        Assert.ThrowsAny<XunitException>(() => AssertStackWindow(wrong));
    }

    private static void AssertReadWindow(C64ObserverRecord[] rows, int fall, int release)
    {
        Assert.Equal(8, rows.Length);
        AssertRow(rows[0], fall - 1, true, true, false, Read, 0x8102, 0x81);
        AssertRow(rows[1], fall, false, true, false, Read, 0x8100, 0x4C);
        AssertRow(rows[2], fall + 1, false, true, true, Idle, 0, null);
        AssertRow(rows[3], fall + 2, false, true, true, Idle, 0, null);
        AssertRow(rows[4], fall + 3, false, false, true, Idle, 0, null);
        AssertRow(rows[5], release - 1, false, false, true, Idle, 0, null);
        AssertRow(rows[6], release, true, true, true, Idle, 0, null);
        AssertRow(rows[7], release + 1, true, true, false, Read, 0x8101, 0);
    }

    private static void AssertStackWindow(C64ObserverRecord[] rows)
    {
        AssertRow(rows[0], 2031824, false, true, false, Dummy, 0x01F9, 0xEA);
        AssertRow(rows[1], 2031825, false, true, false, Write, 0x01F9, 0xEA);
        AssertRow(rows[2], 2031826, false, true, false, Write, 0x01F8, 0x09);
        AssertRow(rows[3], 2031827, false, false, true, Idle, 0, null);
    }

    private static void AssertRow(C64ObserverRecord row, int clock, bool ba, bool aec, bool stolen,
        C64ObserverAccess access, ushort address, byte? data)
    {
        Assert.Equal((2L * (clock - 7)) + 1, row.HalfCycle);
        Assert.Equal(ClockPhase.Phi2, row.Phase);
        Assert.Equal((ulong)clock, row.Clock);
        Assert.Equal((ba, aec, stolen, access, address, data),
            (row.Ba, row.Aec, row.Stolen, row.Access, row.Address, row.Data));
    }

    private static C64ObserverRecord[] Decode(string rows) => rows.Split('\n').Select(line =>
    {
        var decoded = LockstepValidator.DecodeC64ObserverLine(line.TrimEnd('\r') + "\n");
        Assert.Null(decoded.Error);
        return Assert.NotNull(decoded.Record);
    }).ToArray();
}
