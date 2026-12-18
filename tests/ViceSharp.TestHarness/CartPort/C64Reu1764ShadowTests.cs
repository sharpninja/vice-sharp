using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, TEST-REU1764-REGISTERS-001 ac-latches and TEST-REU1764-ADDRESS-001 ac-length.
/// Prove that native post-DMA register state and the programming shadow remain separate.
/// </summary>
public sealed class C64Reu1764ShadowTests
{
    /// <summary>REC state in decoded order, with the bank already masked to three bits.</summary>
    private sealed record Rec(ushort Host, ushort Expansion, int Bank, ushort Count, byte Command, byte Status);

    /// <summary>States at completion and after writing only the low bytes.</summary>
    private sealed record TransferResult(Rec AtCompletion, Rec AfterLowWrites, int TransferClocks);

    /// <summary>2026-11-26, TEST-REU1764-ADDRESS-001 ac-length. Verify autoload and the half-autoload quirk.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Autoload_and_shadow_assertions_reject_visible_values_used_as_shadows(bool autoLoad)
    {
        // Pinned reu.c:927-963, 1174-1208, 1393-1469. The first
        // compare fails, transferring one byte and one extra clock.
        var result = autoLoad
            ? new TransferResult(new(32767, 65535, 1, 256, 51, 48), new(32580, 65365, 1, 258, 51, 48), 2)
            : new TransferResult(new(32768, 0, 2, 255, 19, 48), new(32580, 65365, 2, 258, 19, 48), 2);
        AssertShadowResults(autoLoad, result);
        Reject(result with { AtCompletion = result.AtCompletion with { Count = 0 } });
        Reject(result with { AfterLowWrites = result.AfterLowWrites with { Host = 0x8044 } });
        Reject(result with { AfterLowWrites = result.AfterLowWrites with { Expansion = 0x0055 } });
        Reject(result with { AfterLowWrites = result.AfterLowWrites with { Count = 2 } });
        Reject(result with { AfterLowWrites = result.AfterLowWrites with { Bank = 3 } });
        Reject(result with { TransferClocks = 1 });

        void Reject(TransferResult wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertShadowResults(autoLoad, wrong));
    }

    /// <summary>2026-11-26, TEST-REU1764-REGISTERS-001 ac-latches and TEST-REU1764-ADDRESS-001 ac-length. Bind the two post-verify states to the real REC.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Controller_matches_mock_proven_autoload_and_shadow_results(bool autoLoad)
    {
        var reu = new Reu1764Controller(new byte[0x40000], _ => 0xa1, (_, _) =>
            Assert.Fail("Verify must not write host memory."), new InterruptLine(InterruptType.Irq), () => 0);
        reu.Attach();
        reu.StoreRegister(2, 0xff);
        reu.StoreRegister(3, 0x7f);
        reu.StoreRegister(4, 0xff);
        reu.StoreRegister(5, 0xff);
        reu.StoreRegister(6, 1);
        reu.StoreRegister(7, 0);
        reu.StoreRegister(8, 1);
        reu.StoreRegister(1, autoLoad ? (byte)0xb3 : (byte)0x93);
        int clocks = 0;
        while (reu.Advance(eligible: true))
        {
            clocks++;
            Assert.InRange(clocks, 1, 2);
        }

        var completion = Observe();
        reu.StoreRegister(2, 0x44);
        reu.StoreRegister(4, 0x55);
        reu.StoreRegister(7, 0x02);
        AssertShadowResults(autoLoad, new(completion, Observe(), clocks));

        byte Read(int index)
        {
            Assert.True(reu.TryReadRegister(index, peek: true, out var value));
            return value;
        }

        ushort Pair(int index) => (ushort)(Read(index) | (Read(index + 1) << 8));
        Rec Observe() => new(Pair(2), Pair(4), Read(6) & 7, Pair(7), Read(1), Read(0));
    }

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-latches and FR-REU1764-ADDRESS-001 ac-length. Shared controller assertions.</summary>
    private static void AssertShadowResults(bool autoLoad, TransferResult result)
    {
        var command = autoLoad ? (byte)0x33 : (byte)0x13;
        var bank = autoLoad ? 1 : 2;
        var expectedCompletion = autoLoad
            ? new Rec(0x7fff, 0xffff, bank, 0x0100, command, 0x30)
            : new Rec(0x8000, 0, bank, 0x00ff, command, 0x30);
        Assert.Equal(expectedCompletion, result.AtCompletion);
        Assert.Equal(new Rec(0x7f44, 0xff55, bank, 0x0102, command, 0x30), result.AfterLowWrites);
        Assert.Equal(2, result.TransferClocks);
    }
}
