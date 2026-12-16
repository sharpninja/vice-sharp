using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, TEST-REU1764-ADDRESS-001 ac-wrap and ac-length.
/// Separate the 19-bit REC counter from the 256 KiB backed range.
/// </summary>
public sealed class C64Reu1764AddressTests
{
    /// <summary>Counter and memory observations after one source-defined test transfer.</summary>
    private sealed record Observation(ushort Host, int Expansion, int Clocks, int Remaining,
        byte AtZero, byte Next, byte Latch, ushort FirstRead, ushort LastRead);

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-wrap. Prove the two counter boundaries and independent fix bits.</summary>
    [Theory]
    [InlineData(0, 1, 1, 0xcd, 0xcd, 0)]
    [InlineData(0x80, 0xffff, 1, 0xab, 0xab, 0xffff)]
    [InlineData(0x40, 1, 0x7ffff, 0x42, 0xcd, 0)]
    [InlineData(0xc0, 0xffff, 0x7ffff, 0x42, 0xab, 0xffff)]
    public void Counter_and_unbacked_bank_assertions_reject_incorrect_mocks(byte flags, ushort host,
        int expansion, byte valueAtZero, byte latch, ushort lastRead)
    {
        // The source discards writes at $7FFFF. The following byte is written
        // at REC $00000 only when that cursor advances.
        var sourceObservation = flags switch
        {
            0 => new Observation(1, 1, 2, 1, 205, 0x69, 205, 65535, 0),
            128 => new Observation(65535, 1, 2, 1, 171, 0x69, 171, 65535, 65535),
            64 => new Observation(1, 524287, 2, 1, 66, 0x69, 205, 65535, 0),
            _ => new Observation(65535, 524287, 2, 1, 66, 0x69, 171, 65535, 65535)
        };
        Check(sourceObservation);
        Reject(sourceObservation with { Expansion = 0x3ffff });
        Reject(sourceObservation with { AtZero = 0xff });
        Reject(sourceObservation with { Next = 0xcd });
        Reject(sourceObservation with { LastRead = 0x0001 });
        Reject(sourceObservation with { Latch = 0xff });

        void Check(Observation observed) => AssertWrap(observed, host, expansion, valueAtZero, latch, lastRead);
        void Reject(Observation wrong) => Assert.ThrowsAny<XunitException>(() => Check(wrong));
    }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-length. Prove that zero means 65,536 bus accesses.</summary>
    [Fact]
    public void Zero_length_assertions_reject_noop_off_by_one_and_wrong_wrap()
    {
        var expected = new Observation(0x80ff, 0x10000, 65536, 1, 0x7b, 0x7b, 0x7b, 0x80ff, 0x80fe);
        AssertZeroLength(expected);
        Reject(expected with { Clocks = 0 });
        Reject(expected with { Clocks = 65535 });
        Reject(expected with { Host = 0x80fe });
        Reject(expected with { Remaining = 0 });
        Reject(expected with { LastRead = 0x80ff });

        static void Reject(Observation wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertZeroLength(wrong));
    }

    /// <summary>2026-11-26, TEST-REU1764-ADDRESS-001 ac-wrap. Bind counter and memory checks to the actual DMA engine.</summary>
    [Theory]
    [InlineData(0, 1, 1, 0xcd, 0xcd, 0)]
    [InlineData(0x80, 0xffff, 1, 0xab, 0xab, 0xffff)]
    [InlineData(0x40, 1, 0x7ffff, 0x42, 0xcd, 0)]
    [InlineData(0xc0, 0xffff, 0x7ffff, 0x42, 0xab, 0xffff)]
    public void Dma_counters_and_backing_match_mock_proven_wrap_and_fixed_cases(byte flags, ushort host,
        int expansion, byte valueAtZero, byte latch, ushort lastRead)
    {
        var actual = Transfer(0xffff, 0x7ffff, 2, flags, address => address == 0xffff ? (byte)0xab : (byte)0xcd);
        AssertWrap(actual, host, expansion, valueAtZero, latch, lastRead);
    }

    /// <summary>2026-11-26, TEST-REU1764-ADDRESS-001 ac-length. Bind the full 65,536-access case.</summary>
    [Fact]
    public void Dma_zero_length_wraps_host_after_65536_reads() =>
        AssertZeroLength(Transfer(0x80ff, 0, 0, 0, _ => 0x7b));

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-wrap. Assert clocks and first/last host addresses independently.</summary>
    private static void AssertWrap(Observation observed, ushort host, int expansion,
        byte valueAtZero, byte latch, ushort lastRead) =>
        Assert.Equal(new Observation(host, expansion, 2, 1, valueAtZero, 0x69, latch, 0xffff, lastRead), observed);

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-length. Assert a zero count advances one full host address space.</summary>
    private static void AssertZeroLength(Observation observed) =>
        Assert.Equal(new Observation(0x80ff, 0x10000, 65536, 1, 0x7b, 0x7b, 0x7b, 0x80ff, 0x80fe), observed);

    /// <summary>2026-11-26, TEST-REU1764-ADDRESS-001 ac-wrap and ac-length. Run the production engine against independently supplied host bytes.</summary>
    private static Observation Transfer(ushort host, int expansionAddress, ushort length, byte flags,
        Func<ushort, byte> read)
    {
        byte[] ram = new byte[256 * 1024];
        ram[0] = 0x42;
        ram[1] = 0x69;
        int accesses = 0;
        int clocks = 0;
        ushort first = 0;
        ushort last = 0;
        var dma = new Reu1764Dma(ram, address =>
        {
            if (accesses++ == 0)
                first = address;
            last = address;
            return read(address);
        }, (_, _) => Assert.Fail("Stash must not issue a host write."));
        dma.Begin(0x90, host, expansionAddress, length, flags);
        while (dma.Phase != Reu1764DmaPhase.Inactive)
        {
            Assert.True(clocks < 65536);
            clocks++;
            dma.Advance();
        }
        Assert.Equal(clocks, accesses);
        return new(dma.HostAddress, dma.ExpansionAddress, clocks, dma.Remaining, ram[0], ram[1],
            dma.FloatingBus, first, last);
    }
}
