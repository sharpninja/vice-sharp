namespace ViceSharp.TestHarness.Tape;

using FluentAssertions;
using ViceSharp.Chips.Tape;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

/// <summary>
/// FR/TR: FR-TAPE (BACKFILL-TAPE chip-level tests).
/// Use case: TapImage parses the .TAP container header and exposes the raw
/// pulse stream; TapPulseReader iterates pulses honoring the v0/v1 format
/// rules (non-zero byte = byte * 8 cycles, zero byte in v1 = 24-bit LE
/// long pulse). Coverage backfill for RUNTIME-TAPE-001's chip surface.
/// </summary>
public sealed class TapImageTests
{
    private const string Signature = "C64-TAPE-RAW";

    /// <summary>
    /// FR/TR: FR-TAPE
    /// Use case: A well-formed 20-byte TAP header followed by a declared
    /// pulse-data block loads successfully and exposes the version and
    /// pulse-data length to the caller.
    /// Acceptance: TryAttach returns true; Version == 0; PulseDataLength ==
    /// declared size (0x10).
    /// </summary>
    [Fact]
    public void TryAttach_ValidHeaderV0_ParsesVersionAndLength()
    {
        var image = BuildTapImage(version: 0, pulseData: new byte[0x10]);

        var ok = TapImage.TryAttach(image, out var tap);

        ok.Should().BeTrue();
        tap.Should().NotBeNull();
        tap!.Version.Should().Be(0);
        tap.PulseDataLength.Should().Be(0x10);
    }

    /// <summary>
    /// FR/TR: FR-TAPE
    /// Use case: A buffer whose first 12 bytes are not the canonical
    /// "C64-TAPE-RAW" signature must be rejected so the datasette never
    /// pretends to play random bytes.
    /// Acceptance: TryAttach returns false; out image is null.
    /// </summary>
    [Fact]
    public void TryAttach_BadSignature_ReturnsFalse()
    {
        var bytes = new byte[24];
        // Wrong signature: "BAD-SIGNATURE" prefix
        var bad = "BAD-SIGNATUR"u8;
        bad.CopyTo(bytes.AsSpan(0, 12));
        // Plausible version + size to prove rejection is signature-driven.
        bytes[12] = 0;
        bytes[16] = 4;

        var ok = TapImage.TryAttach(bytes, out var tap);

        ok.Should().BeFalse();
        tap.Should().BeNull();
    }

    /// <summary>
    /// FR/TR: FR-TAPE
    /// Use case: Pulse iteration for v0/v1 short-form bytes returns
    /// byte * 8 host cycles per pulse, which matches VICE's TAP timing
    /// convention used by RUNTIME-TAPE-001.
    /// Acceptance: For pulse data [0x08, 0x10, 0x20], reader yields 64,
    /// 128, 256 cycles, then reports no more pulses.
    /// </summary>
    [Fact]
    public void PulseReader_ShortFormBytes_YieldsByteTimesEight()
    {
        var image = BuildTapImage(version: 0, pulseData: new byte[] { 0x08, 0x10, 0x20 });
        TapImage.TryAttach(image, out var tap).Should().BeTrue();

        var reader = tap!.CreatePulseReader();

        reader.TryReadNextPulse(out var p1).Should().BeTrue();
        p1.Should().Be(64);
        reader.TryReadNextPulse(out var p2).Should().BeTrue();
        p2.Should().Be(128);
        reader.TryReadNextPulse(out var p3).Should().BeTrue();
        p3.Should().Be(256);
        reader.TryReadNextPulse(out _).Should().BeFalse();
    }

    /// <summary>
    /// FR/TR: FR-TAPE
    /// Use case: A datasette with a tape inserted but the motor or play
    /// button disengaged must NOT emit pulses, mirroring physical motor
    /// gating that the CIA1 timing depends on.
    /// Acceptance: With MotorEnabled=false (default), TryReadNextPulse
    /// returns false even though HasTape is true.
    /// </summary>
    [Fact]
    public void Datasette_MotorOff_DoesNotEmitPulses()
    {
        var datasette = new Datasette();
        datasette.InsertTape(BuildTapImage(version: 0, pulseData: new byte[] { 0x08, 0x10 }));
        datasette.PlayPressed = true;
        datasette.MotorEnabled = false;

        var emitted = datasette.TryReadNextPulse(out var cycles);

        emitted.Should().BeFalse();
        cycles.Should().Be(0);
        datasette.HasTape.Should().BeTrue();
    }

    /// <summary>
    /// FR/TR: FR-TAPE
    /// Use case: With motor on and play pressed, the datasette streams
    /// pulses from the inserted tape image into the cycle-budget domain
    /// (consumed by the CIA1 FLAG line and KERNAL tape routines).
    /// Acceptance: TryReadNextPulse returns true and yields byte * 8
    /// cycles for the first pulse byte.
    /// </summary>
    [Fact]
    public void Datasette_MotorOnAndPlay_EmitsPulses()
    {
        var datasette = new Datasette();
        datasette.InsertTape(BuildTapImage(version: 0, pulseData: new byte[] { 0x08, 0x10 }));
        datasette.MotorEnabled = true;
        datasette.PlayPressed = true;

        var emitted = datasette.TryReadNextPulse(out var cycles);

        emitted.Should().BeTrue();
        cycles.Should().Be(64);
    }

    /// <summary>
    /// 2026-11-28, FR-TAP-002 ac-v1-live-extension-cursor. Exercise the shared
    /// assertions with pinned gap observations and reject incorrect intervals,
    /// availability, and cursor advancement.
    /// </summary>
    [Theory]
    [InlineData(0, 0x123456, 2500)]
    [InlineData(1, 0x123456, 2500)]
    [InlineData(2, 0x123456, 2500)]
    [InlineData(3, 0x123456, 2500)]
    [InlineData(3, 0, 2673)]
    [InlineData(3, 0, 0)]
    public void Mock_live_v1_extension_and_cursor(int extensionBytes, int encodedGap, int zeroGapDelay)
    {
        var extension = extensionBytes == 3
            ? new LivePulse(encodedGap != 0 || zeroGapDelay != 0, encodedGap == 0 ? zeroGapDelay : encodedGap, 5)
            : new LivePulse(false, 0, 1);
        var successor = extensionBytes == 3 ? new LivePulse(true, 56, 6) : new LivePulse(false, 0, 1);
        var script = new[] { new LivePulse(true, 40, 1), extension, successor };
        AssertScript(script);

        for (var index = 0; index < script.Length; index++)
        {
            var expected = script[index];
            foreach (var wrong in new[]
            {
                expected with { HasPulse = !expected.HasPulse },
                expected with { Cycles = expected.Cycles + 1 },
                expected with { Offset = expected.Offset + 1 }
            })
            {
                var altered = (LivePulse[])script.Clone();
                altered[index] = wrong;
                Assert.ThrowsAny<XunitException>(() => AssertScript(altered));
            }
        }

        void AssertScript(LivePulse[] observations)
        {
            var source = new Queue<LivePulse>(observations);
            AssertLiveV1Extension(extensionBytes, encodedGap, zeroGapDelay, source.Dequeue);
            Assert.Empty(source);
        }
    }

    /// <summary>
    /// 2026-11-28, FR-TAP-002 ac-v1-live-extension-cursor. Bind the same
    /// pulse-by-pulse contract to the live mounted-image decoder.
    /// </summary>
    [Theory]
    [InlineData(0, 0x123456, 2500)]
    [InlineData(1, 0x123456, 2500)]
    [InlineData(2, 0x123456, 2500)]
    [InlineData(3, 0x123456, 2500)]
    [InlineData(3, 0, 2673)]
    [InlineData(3, 0, 0)]
    public void Live_v1_extension_and_cursor(int extensionBytes, int encodedGap, int zeroGapDelay)
    {
        byte[] payload = [5, 0, (byte)encodedGap, (byte)(encodedGap >> 8), (byte)(encodedGap >> 16), 7];
        var length = extensionBytes == 3 ? payload.Length : 2 + extensionBytes;
        Assert.True(TapImage.TryAttach(BuildTapImage(1, payload[..length]), out var image));
        var reader = image!.CreatePulseReader(zeroGapDelay);
        AssertLiveV1Extension(extensionBytes, encodedGap, zeroGapDelay, () =>
        {
            bool hasPulse = reader.TryReadNextPulse(out int cycles);
            return new(hasPulse, cycles, reader.Offset);
        });
    }

    /// <summary>2026-11-28, ac-v1-live-extension-cursor. Observe the result, duration and position of each read.</summary>
    private readonly record struct LivePulse(bool HasPulse, int Cycles, int Offset);

    /// <summary>2026-11-28, ac-v1-live-extension-cursor. Compare three consecutive reads to the pinned cursor rules.</summary>
    private static void AssertLiveV1Extension(int extensionBytes, int encodedGap, int zeroGapDelay, Func<LivePulse> read)
    {
        Assert.Equal(new(true, 40, 1), read());
        if (extensionBytes < 3)
        {
            Assert.Equal(new(false, 0, 1), read());
            Assert.Equal(new(false, 0, 1), read());
            return;
        }

        int expectedGap = encodedGap == 0 ? zeroGapDelay : encodedGap;
        Assert.Equal(new(expectedGap > 0, expectedGap, 5), read());
        Assert.Equal(new(true, 56, 6), read());
    }

    private static byte[] BuildTapImage(byte version, byte[] pulseData)
    {
        var buffer = new byte[20 + pulseData.Length];
        var sig = System.Text.Encoding.ASCII.GetBytes(Signature);
        sig.CopyTo(buffer, 0);
        buffer[12] = version;
        // bytes 13..15 are reserved/zero
        var len = pulseData.Length;
        buffer[16] = (byte)(len & 0xFF);
        buffer[17] = (byte)((len >> 8) & 0xFF);
        buffer[18] = (byte)((len >> 16) & 0xFF);
        buffer[19] = (byte)((len >> 24) & 0xFF);
        pulseData.CopyTo(buffer, 20);
        return buffer;
    }
}
