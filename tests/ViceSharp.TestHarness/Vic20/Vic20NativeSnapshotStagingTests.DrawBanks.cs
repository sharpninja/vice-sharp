using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Vic;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-draw-banks. Reject a dropped bank, mismatched cursor and premature pointer swap.</summary>
    [Fact]
    public void Mock_draw_banks_distinguish_the_saved_selector_and_actual_write_bank()
    {
        DrawBankObservation[] mock =
        [
            new(76, 1, 1, 2, 0),
            new(76, 0, 1, 2, 7),
            new(30, 1, 0, 7, 7)
        ];
        for (int checkpoint = 0; checkpoint < mock.Length; checkpoint++)
            AssertDrawBanks(checkpoint, mock[checkpoint]);

        Assert.ThrowsAny<XunitException>(() => AssertDrawBanks(0, mock[0] with { BankZeroRow28 = 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertDrawBanks(1, mock[1] with { WriteBank = 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertDrawBanks(1, mock[1] with { Selector = 1 }));
        Assert.ThrowsAny<XunitException>(() => AssertDrawBanks(1, mock[1] with { Cursor = 75 }));
        Assert.ThrowsAny<XunitException>(() => AssertDrawBanks(2, mock[2] with { BankZeroRow28 = 2 }));
        Assert.ThrowsAny<XunitException>(() => AssertDrawBanks(2, mock[2] with { BankOneRow28 = 0 }));
        AssertResumedRasterSpan(0, [0, 7, 7, 7], [7, 7, 7, 7]);
        AssertResumedRasterSpan(3, [3, 7, 7, 7], [7, 7, 7, 7]);
        Assert.ThrowsAny<XunitException>(() => AssertResumedRasterSpan(0, [7, 7, 7, 7], [7, 7, 7, 7]));
        Assert.ThrowsAny<XunitException>(() => AssertResumedRasterSpan(3, [0, 7, 7, 7], [7, 7, 7, 7]));
        Assert.ThrowsAny<XunitException>(() => AssertResumedRasterSpan(3, [3, 5, 7, 7], [7, 7, 7, 7]));
        Assert.ThrowsAny<XunitException>(() => AssertResumedRasterSpan(3, [3, 7, 7, 7], [3, 7, 7, 7]));
    }

    /// <summary>2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-draw-banks. Verify both saved planes and exact stock draw-bank continuation.</summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Public_restore_preserves_both_vic_i_draw_banks_and_their_write_pointer()
    {
        var cancel = TestContext.Current.CancellationToken;
        string? root = Environment.GetEnvironmentVariable("VICESHARP_VIC20_COLORED_FIELDS_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(root));
        byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(root, "vic20ntsc-39000.vsf"), cancel);
        Assert.Equal("FF245D187C1BBC74C791A2DFF358806106DF6F03A5F7AA20B7D9C8D3F39CA863",
            Convert.ToHexString(SHA256.HashData(bytes)));
        var builder = new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider());
        var (registry, _, session, rig, _, _, service) = CreateReadyRestoreSessions(builder, "vic20ntsc", bytes);
        var saved = new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 39000, bytes);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId, saved), cancel);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        var video = Assert.IsType<Mos6561>(rig.Devices.GetByRole(DeviceRole.VideoChip));
        AssertDrawBankCheckpoint(0, video, "3DEF198FC5BD63238DEC076C06B0D14E381ECFBE4B05AFB087F3FDCED260A7A0",
            "48651E99D156C218FD8F7D45DEB9D622F2D5C8F930232C2A9CB920164706AD6B");

        rig.Bus.Write(0x900F, 0x47);
        AdvanceDrawBankFixture(rig, 39130, cancel);
        var firstRows = Assert.IsType<Mos6561.NativeDrawBanks>(video.CaptureNativeDrawBanks());
        int firstPixel = FirstResumedPixel(firstRows);
        AssertResumedRasterSpan(0, firstRows.Odd.AsSpan(firstPixel, 4),
            firstRows.Odd.AsSpan(firstPixel + firstRows.Layout.Pitch, 4));
        AdvanceDrawBankFixture(rig, 56001, cancel);
        AssertDrawBankCheckpoint(1, video, "3DEF198FC5BD63238DEC076C06B0D14E381ECFBE4B05AFB087F3FDCED260A7A0",
            "D8857A94093251734A968A02C6ABA4FBC864840CB1B644CAA58CAC666CD85FED");
        AdvanceDrawBankFixture(rig, 70101, cancel);
        AssertDrawBankCheckpoint(2, video, "A4E97F95CB2066E5205239C3FB42CCEB8C3F8B532C07511BAEA4EA77BBED81BE",
            "D84867CF5E549C954936FA3D67526D745CF4EA0F62468AB15BDE71C34A14B5E5");
        await AssertDrawBankRollback(registry, session, rig, video, bytes, cancel);
        await AssertNonzeroSavedRasterSpan(builder, cancel);
    }

    /// <summary>2026-12-22, FR-VIC20-001 ac-vici-native-unpainted-raster-span. The pinned stock sentinel survives only at the unpainted pixel.</summary>
    private static async Task AssertNonzeroSavedRasterSpan(ArchitectureBuilder builder, CancellationToken cancel)
    {
        string? root = Environment.GetEnvironmentVariable("VICESHARP_VIC20_SENTINEL_DRAW_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(root));
        byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(root, "vic20ntsc-39000-sentinel.vsf"), cancel).ConfigureAwait(false);
        Assert.Equal("83CE064A747B8A16C25B21EBF0A648658DB07CEB4AD8D253EA501D3A3C88A1BE",
            Convert.ToHexString(SHA256.HashData(bytes)));
        var (_, _, session, rig, _, _, service) = CreateReadyRestoreSessions(builder, "vic20ntsc", bytes);
        var saved = new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 39000, bytes);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId, saved), cancel).ConfigureAwait(false);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        var video = Assert.IsType<Mos6561>(rig.Devices.GetByRole(DeviceRole.VideoChip));
        var before = Assert.IsType<Mos6561.NativeDrawBanks>(video.CaptureNativeDrawBanks());
        int start = FirstResumedPixel(before);
        Assert.Equal<byte>([3, 5, 6, 4], before.Odd.AsSpan(start, 4));

        rig.Bus.Write(0x900F, 0x47);
        AdvanceDrawBankFixture(rig, 39130, cancel);
        var after = Assert.IsType<Mos6561.NativeDrawBanks>(video.CaptureNativeDrawBanks());
        AssertResumedRasterSpan(3, after.Odd.AsSpan(start, 4), after.Odd.AsSpan(start + after.Layout.Pitch, 4));
    }

    /// <summary>Locate the first physical pixel of the stock raster row sampled through the padded allocation.</summary>
    private static int FirstResumedPixel(Mos6561.NativeDrawBanks banks) =>
        (76 + 2) * banks.Layout.Pitch + banks.Layout.OffscreenLeft;

    /// <summary>2026-12-22, ac-vic20-native-draw-banks. Reuse the mock-checked observations and compare the entire padded allocation to stock bytes.</summary>
    private static void AssertDrawBankCheckpoint(int checkpoint, Mos6561 video, string expectedEven, string expectedOdd)
    {
        var banks = Assert.IsType<Mos6561.NativeDrawBanks>(video.CaptureNativeDrawBanks());
        const int row28 = 46588;
        AssertDrawBanks(checkpoint, new(banks.Cursor, banks.Selector, banks.WriteBank,
            banks.Even[row28], banks.Odd[row28]));
        var evenHash = Convert.ToHexString(SHA256.HashData(banks.Even.AsSpan()));
        var oddHash = Convert.ToHexString(SHA256.HashData(banks.Odd.AsSpan()));
        if ((!string.Equals(expectedEven, evenHash, StringComparison.Ordinal)
            || !string.Equals(expectedOdd, oddHash, StringComparison.Ordinal))
            && Environment.GetEnvironmentVariable("VICESHARP_VIC20_CHECKPOINT_CPU_OUTPUT") is { } output)
        {
            File.WriteAllBytes(Path.Combine(output, $"draw-{checkpoint}-even.bin"), banks.Even.ToArray());
            File.WriteAllBytes(Path.Combine(output, $"draw-{checkpoint}-odd.bin"), banks.Odd.ToArray());
        }
        Assert.Equal(expectedEven, evenHash);
        Assert.Equal(expectedOdd, oddHash);
    }

    /// <summary>2026-12-22, ac-vic20-native-draw-banks. Advance the exact approved stock checkpoint clock.</summary>
    private static void AdvanceDrawBankFixture(CoordinatorMachine rig, long clock, CancellationToken cancel)
    {
        while (rig.Clock.TotalCycles < clock)
        {
            cancel.ThrowIfCancellationRequested();
            rig.Coordinator.Step();
        }
        Assert.Equal(clock, rig.Clock.TotalCycles);
    }

    /// <summary>2026-12-22, ac-vic20-native-draw-banks. A transaction failure restores both prior banks and the paused draw state.</summary>
    private static async Task AssertDrawBankRollback(EmulatorRuntimeRegistry registry, EmulatorRuntimeSession session,
        CoordinatorMachine rig, Mos6561 video, byte[] bytes, CancellationToken cancel)
    {
        var before = Assert.IsType<Mos6561.NativeDrawBanks>(video.CaptureNativeDrawBanks());
        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var input = reader.Prepare(bytes);
        var staged = await reader.ReadAsync(input, ViceMachineModel.Vic20Ntsc, cancel).ConfigureAwait(false);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var context = transaction.Begin(session);
        Vic20NativeBoardRestore.PreparedBoard prepared = default;
        Mos6561.NativeDrawBanks? replaced = null;
        var failed = Assert.Throws<ViceSnapshotCompatibilityException>(() => transaction.Commit(context, () =>
        {
            prepared = Vic20NativeBoardRestore.Prepare(rig, staged.Board, input.Memory, input.KeyboardRows, input.KeyboardColumns,
                input.JoyPort, staged.VisibleRaster, input.FsDrive, input.UserPort, input.StandardCartridge);
            return prepared.Rollback;
        }, () =>
        {
            prepared.Apply();
            replaced = video.CaptureNativeDrawBanks();
            throw new InvalidOperationException("Simulated failure after replacing both native draw banks.");
        }, cancel));
        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, failed.Code);
        var reset = Assert.IsType<Mos6561.NativeDrawBanks>(replaced);
        Assert.Equal(76, reset.Cursor);
        Assert.Equal(1, reset.WriteBank);
        Assert.Equal(70101, rig.Clock.TotalCycles);
        var after = Assert.IsType<Mos6561.NativeDrawBanks>(video.CaptureNativeDrawBanks());
        Assert.Equal((before.Cursor, before.Selector, before.WriteBank), (after.Cursor, after.Selector, after.WriteBank));
        Assert.True(before.Even.AsSpan().SequenceEqual(after.Even.AsSpan()));
        Assert.True(before.Odd.AsSpan().SequenceEqual(after.Odd.AsSpan()));
    }
    /// <summary>2026-12-22, ac-vic20-native-draw-banks. Compare stock observations immediately after undump and on either side of the canvas handoff.</summary>
    private static void AssertDrawBanks(int checkpoint, DrawBankObservation actual)
    {
        var expected = checkpoint switch
        {
            0 => new DrawBankObservation(76, 1, 1, 2, 0),
            1 => new DrawBankObservation(76, 0, 1, 2, 7),
            2 => new DrawBankObservation(30, 1, 0, 7, 7),
            _ => throw new ArgumentOutOfRangeException(nameof(checkpoint))
        };
        Assert.Equal(expected, actual);
    }

    /// <summary>2026-12-22, ac-vic20-native-draw-banks. Independent cursor, selector, write-bank and physical pixel probes.</summary>
    private sealed record DrawBankObservation(int Cursor, int Selector, int WriteBank, byte BankZeroRow28, byte BankOneRow28);

    /// <summary>2026-12-22, FR-VIC20-001 ac-vici-native-unpainted-raster-span. The unblanked zero-column line retains its open pixel, then the blank line paints its full width.</summary>
    private static void AssertResumedRasterSpan(byte retained, ReadOnlySpan<byte> visible, ReadOnlySpan<byte> blank)
    {
        Assert.Equal<byte>([retained, 7, 7, 7], visible);
        Assert.Equal<byte>([7, 7, 7, 7], blank);
    }
}
