using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-write, TEST-SNP-002.
/// Verify the old-latch bit output and new pulled-up pins through the VIA2 mapped writes.
/// </summary>
public sealed partial class C64Native1541MountedWriteTests
{
    private sealed record Surface(byte ByteBefore, byte ByteAfter, bool Dirty, uint Head, bool Empty);
    private sealed record Rotation(ulong Clock, uint Accumulator, uint ReadShift, byte WriteShift,
        int BitCount, int Ue7, int Uf4, uint Index, ulong Lead, int SoDelay);
    private sealed record Sample(byte Bus, byte WriteLatch, byte ReadLatch, bool Level, bool Edge,
        Surface Track, Rotation Phase);
    private sealed record Case(ushort Address, byte Value, uint Head, byte PreviousShift, int BitCount,
        byte ReadyMask, bool ReadMode, int SoDelay, bool EmptyTrack, Sample Expected);

    private static readonly Case[] Cases =
    [
        // Set the last bit, wrap and reload from the previous A6 latch.
        new(0x1c01, 0x51, 57135, 0x80, 7, 6, false, 0, false,
            new(0x51, 0x5f, 0xa5, false, false, new(74, 75, true, 0, false),
                new(2000000, 114272, 843, 0xa6, 0, 0, 2, 1, 0, 16))),
        // Clear a set bit via the no-handshake alias, which also uses pulled-up inputs.
        new(0x1c0f, 0xa1, 1, 0, 7, 6, false, 0, false,
            new(0xa1, 0xaf, 0xa5, false, false, new(82, 18, true, 2, false),
                new(2000000, 114272, 843, 0xa6, 0, 0, 2, 1, 0, 16))),
        // A DDRA store changes the effective pins and consumes a due SO edge.
        new(0x1c03, 0xc0, 0, 0x80, 3, 6, false, 1, false,
            new(0xc0, 0xbf, 0xa5, false, true, new(82, 210, true, 1, false),
                new(2000000, 114272, 843, 0, 4, 0, 2, 1, 0, 0))),
        // Storing the latch while the drive is in read mode advances the read circuit.
        new(0x1c01, 0x51, 1, 0x80, 7, 6, true, 0, false,
            new(0x51, 0x5f, 0x4b, false, false, new(82, 82, false, 2, false),
                new(2000000, 0, 843, 0x4b, 0, 0, 2, 1, 0, 16))),
        // The motor gate freezes rotation and still lets the VIA replace the latch.
        new(0x1c01, 0x51, 57135, 0x80, 7, 2, false, 1, false,
            new(0x51, 0x5f, 0xa5, false, false, new(74, 74, false, 57135, false),
                new(1999999, 3142864, 421, 0x80, 7, 15, 1, 0, 15, 1))),
        // An installed disk with a missing active track has the one-reference cadence.
        new(0x1c01, 0x51, 0, 0x80, 7, 6, false, 0, true,
            new(0x51, 0x5f, 0xa5, false, false, new(82, 82, false, 0, true),
                new(2000000, 2, 843, 0xa6, 0, 0, 2, 1, 0, 16)))
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock mapped gcr write rejects early latch update and improper raw writes.2026-11-27, ac-c64-native-c1541-gcr-write. Prove the assertion detects incorrect write order and raw state.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_mapped_gcr_write_rejects_early_latch_update_and_improper_raw_writes()
    {
        foreach (var test in Cases)
            AssertSample(test, test.Expected);

        var writing = Cases[0];
        var a = writing.Expected;
        foreach (var wrong in new[]
        {
            a with { Bus = 0x5f },
            a with { WriteLatch = 0x51 },
            a with { ReadLatch = 0x4b },
            a with { Level = true },
            a with { Edge = true },
            a with { Track = a.Track with { ByteBefore = 0 } },
            a with { Track = a.Track with { ByteAfter = 74 } },
            a with { Track = a.Track with { Head = 57135 } },
            a with { Track = a.Track with { Dirty = false } },
            a with { Phase = a.Phase with { Clock = 1999999 } },
            a with { Phase = a.Phase with { WriteShift = 0x5f } },
            a with { Phase = a.Phase with { ReadShift = 421 } },
            a with { Phase = a.Phase with { Accumulator = 0 } },
            a with { Phase = a.Phase with { Ue7 = 15 } },
            a with { Phase = a.Phase with { Uf4 = 1 } },
            a with { Phase = a.Phase with { Index = 0 } },
            a with { Phase = a.Phase with { BitCount = 7 } },
            a with { Phase = a.Phase with { Lead = 15 } },
            a with { Phase = a.Phase with { SoDelay = 0 } }
        })
            Assert.ThrowsAny<XunitException>(() => AssertSample(writing, wrong));

        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[3], Cases[1].Expected));
        Assert.ThrowsAny<XunitException>(() => AssertSample(Cases[4], a));
        var missing = Cases[5];
        Assert.ThrowsAny<XunitException>(() =>
            AssertSample(missing, missing.Expected with { Track = missing.Expected.Track with { Empty = false } }));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-write. Reuse the same independently pinned field comparisons in the mapped binding.</summary>
    private static void AssertSample(Case test, Sample actual) => Assert.Equal(test.Expected, actual);
}
