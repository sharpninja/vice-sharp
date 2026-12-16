using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, TEST-REU1764-REGISTERS-001 ac-reset.
/// Independently check the entire 1764 power-up pattern and reset retention.
/// </summary>
public sealed class C64Reu1764PowerUpTests
{
    /// <summary>Digest calculated from pinned reu.c:619-665 and ram.c:257-336.</summary>
    private const string ExpectedPattern = "BDD31DA34400EB5E8E22795CCA2AC58551E5EFB6B0616F1CF46525B052413DF7";

    /// <summary>2026-11-26, TEST-REU1764-REGISTERS-001 ac-reset. Prove memory size, pattern and reset retention assertions.</summary>
    [Fact]
    public void Power_up_oracle_rejects_wrong_ram_and_destructive_warm_reset()
    {
        var ram = new byte[262144];
        AssertLifecycle(ram, FillSourceFixture, _ => { });
        Assert.ThrowsAny<XunitException>(() => AssertLifecycle(ram, FillSourceFixture, FillSourceFixture));
        Assert.ThrowsAny<XunitException>(() => AssertLifecycle(ram, bytes =>
        {
            FillSourceFixture(bytes);
            bytes[0x353ff] ^= 0xff;
        }, _ => { }));
        Assert.ThrowsAny<XunitException>(() => AssertLifecycle(new byte[131072], FillSourceFixture, _ => { }));
    }

    /// <summary>2026-11-26, TEST-REU1764-REGISTERS-001 ac-reset. Bind the complete RAM checksum and reset assertions to the real REC.</summary>
    [Fact]
    public void Controller_Ram_matches_the_pinned_power_up_pattern_and_retains_warm_reset_data()
    {
        var ram = new byte[262144];
        var irq = new InterruptLine(InterruptType.Irq);
        var reu = new Reu1764Controller(ram, _ => 0, (_, _) => { }, irq, () => 0);
        AssertLifecycle(ram, _ => reu.PowerUp(), _ => reu.Reset());
        Assert.Throws<ArgumentException>(() => new Reu1764Controller(new byte[131072], _ => 0,
            (_, _) => { }, irq, () => 0));
    }

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-reset. Shared lifecycle assertions for both providers.</summary>
    /// <remarks>2026-12-12: FR-REU1764-REGISTERS-001 (existing criteria: ac-reset). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static void AssertLifecycle(byte[] ram, Action<byte[]> powerUp, Action<byte[]> reset)
    {
        Assert.Equal(262144, ram.Length);
        powerUp(ram);
        Assert.Equal(ExpectedPattern, Convert.ToHexString(SHA256.HashData(ram)));

        ram[0x2a00] = 0x69;
        ram[0x35400] = 0x96;
        var altered = Convert.ToHexString(SHA256.HashData(ram));
        Assert.NotEqual(ExpectedPattern, altered, StringComparer.Ordinal);
        reset(ram);
        Assert.Equal(altered, Convert.ToHexString(SHA256.HashData(ram)));

        powerUp(ram);
        Assert.Equal(ExpectedPattern, Convert.ToHexString(SHA256.HashData(ram)));
    }

    /// <summary>
    /// Source fixture using a four-byte pattern and 256-byte alternate strips,
    /// with absolute inverse blocks independently enumerated for the 1764.
    /// </summary>
    private static void FillSourceFixture(byte[] ram)
    {
        byte[] strip = [255, 0, 0, 255];
        for (int position = 0; position < 262144; position++)
        {
            var value = strip[position % strip.Length];
            ram[position] = (byte)((position / 256 % 2 == 0) ? value : 255 - value);
        }

        (int Start, int End)[] ranges =
        [
            (0x02a00, 0x053ff), (0x08000, 0x0abff), (0x0d600, 0x0ffff),
            (0x12a00, 0x153ff), (0x18000, 0x1abff), (0x1d600, 0x1ffff),
            (0x20000, 0x229ff), (0x25400, 0x27fff), (0x2ac00, 0x2d5ff),
            (0x30000, 0x329ff), (0x35400, 0x37fff), (0x3ac00, 0x3d5ff)
        ];
        foreach (var range in ranges)
            for (int position = range.Start; position <= range.End; position++)
                ram[position] = (byte)(255 - ram[position]);
    }
}
