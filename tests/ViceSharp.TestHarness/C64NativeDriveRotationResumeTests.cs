using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation and TEST-SNP-002.
/// Verify the first stock VIA2 control write consumes elapsed time in the old mode.
/// </summary>
public sealed partial class C64NativeDriveRotationResumeTests(ITestOutputHelper output)
{
    private sealed record Rotation(ulong Clock, uint Accumulator, int BitCount, uint ReadShift, byte WriteShift,
        bool Complex, bool ReadMode, byte ReadyMask, bool ReadyLevel, bool ReadyEdge, byte ReadLatch, byte WriteLatch,
        int Zone, int Rpm, int Wobble);

    private sealed record Transition(ulong SourceClock, ushort Address, byte Value, Rotation Before, Rotation After,
        byte BusLatch);

    // Independent stock VICE observations bracketing the VIA2 store at drive clock 5530.
    private static readonly Rotation StockBefore = new(5468, 613704, 0, 0, 0, false, false, 0x04, true, false,
        0x11, 0x55, 3, 30000, 2);
    private static readonly Rotation StockAfter = StockBefore with
    {
        Clock = 5530, Accumulator = 690608, BitCount = 3, ReadShift = 0x044, WriteShift = 0xa8,
        Complex = true, ReadMode = true, ReadyMask = 0x06
    };
    private static readonly Transition Stock = new(5530, 0x1c0c, 0x0e, StockBefore, StockAfter, 0x0e);

    /// <summary>Check the values before and after the real mapped write.</summary>
    private static void AssertStockTransition(Transition actual) => Assert.Equal(Stock, actual);

    /// <summary>
    /// Use case: Native install resumes rotation before the first pcr write.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation and TEST-SNP-002.
    /// Apply the stock source-clock write through the live mapped VIA2 on a restored board.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_install_resumes_rotation_before_the_first_pcr_write() =>
        AssertStockTransition(await WriteRestoredPcrAsync());

    /// <summary>
    /// Use case: Native install continues rotation through first port b read.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-port-b-rotation and TEST-SNP-002.
    /// Check reference phase and both byte-ready signals after the real mapped VIA2 read.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_install_continues_rotation_through_first_port_b_read() =>
        AssertStockPortB(await ReadRestoredPortBAsync());

    /// <summary>
    /// Use case: Native restore matches first firmware generated via2 accesses.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-guest-via2-resume and TEST-SNP-002.
    /// Observe the real drive firmware without supplying the VIA2 read or write.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_restore_matches_first_firmware_generated_via2_accesses() =>
        AssertGuestAccesses(await RunSavedFirmwareAsync(output));

    /// <summary>
    /// Use case: First pcr rotation mock rejects phase loss and early mode change.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation.
    /// Reject a saved phase masquerading as live phase and any incorrect rotation or pin update.
    /// </summary>
    [Fact]
    public void First_pcr_rotation_mock_rejects_phase_loss_and_early_mode_change()
    {
        AssertStockTransition(Stock with { Before = StockBefore with { }, After = StockAfter with { } });
        Reject(Stock with { SourceClock = 5529 });
        Reject(Stock with { Address = 0x1c01 });
        Reject(Stock with { Value = 0x0c });
        Reject(Stock with { BusLatch = 0x1c });

        foreach (var wrong in new[]
        {
            StockBefore with { Clock = 3407 },
            StockBefore with { Accumulator = 460492 },
            StockBefore with { WriteLatch = 0 },
            StockBefore with { Zone = 2 },
            StockBefore with { Rpm = 29999 },
            StockBefore with { Wobble = 0 },
            StockBefore with { ReadMode = true },
            StockBefore with { ReadyMask = 0x06 }
        })
            Reject(Stock with { Before = wrong });

        foreach (var wrong in new[]
        {
            StockBefore,
            StockAfter with { Clock = 5531 },
            StockAfter with { Accumulator = 690607 },
            StockAfter with { BitCount = 2 },
            StockAfter with { ReadShift = 0 },
            StockAfter with { WriteShift = 0x55 },
            StockAfter with { Complex = false },
            StockAfter with { ReadMode = false },
            StockAfter with { ReadyMask = 0x04 },
            StockAfter with { ReadyLevel = false },
            StockAfter with { ReadyEdge = true },
            StockAfter with { ReadLatch = 0 }
        })
            Reject(Stock with { After = wrong });

        static void Reject(Transition wrong) =>
            Assert.Throws<EqualException>(() => AssertStockTransition(wrong));
    }
}
