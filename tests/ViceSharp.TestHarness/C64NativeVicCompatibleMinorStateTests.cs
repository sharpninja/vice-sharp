using System.Buffers.Binary;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-compatible-minor-fields and TEST-SNP-002/ac-01.
/// Qualifies the same restored-state comparison for all complete VIC-II minor versions accepted by pinned x64sc.
/// </summary>
public sealed class C64NativeVicCompatibleMinorStateTests
{
    // cc67418c viciisc/vicii-snapshot.c:168-292 reads the same fields after the version check.
    // Stock PAL frame/step-24 states have this scanline; the planned private input
    // independently distinguishes a saved scroll of 2 from a control-register scroll of 3.
    private const string Scanline = "9AEAB81065FDF2D15383A3FB2A1C18B8713AF7AD343EF6DC62ED2C4BBCCD49C4";
    private const string Canvas = "BC850715A984D06B657335621C020DC0375DD9DBA278956C6522321AD6A374A6";

    private sealed record RestoredFields(
        bool Restored,
        int ChipLine,
        int CanvasLine,
        bool FramePending,
        byte VerticalScroll,
        byte Control11,
        int LineBufferCursor,
        string LineBufferHash,
        string PaddedCanvasHash,
        uint SpriteData,
        bool BorderActive);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-compatible-minor-fields. Exercise the expected
    /// complete-layout result and make each independently omitted or substituted field fail the comparison.
    /// Use case: Compare the scripted continuation for complete VIC-II 1.0 through 1.3 payloads.
    /// Acceptance: All complete versions match the same saved state, and substitutions of individual fields fail the comparison.
    /// </summary>
    /// <param name="minor">An admitted minor version of the complete VIC-II 1.x module.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Complete_minor_versions_require_the_same_continuation(byte minor)
    {
        var stockResponse = new RestoredFields(true, 311, 0, true, 2, 0x1b, 504, Scanline, Canvas, 0x965aa5, true);
        AssertContinuation(minor, stockResponse);

        foreach (var wrong in new[]
        {
            stockResponse with { Restored = false },
            stockResponse with { ChipLine = 0 },
            stockResponse with { CanvasLine = 311 },
            stockResponse with { FramePending = false },
            stockResponse with { VerticalScroll = 3 },
            stockResponse with { Control11 = 0x1a },
            stockResponse with { LineBufferCursor = 0 },
            stockResponse with { LineBufferHash = Canvas },
            stockResponse with { PaddedCanvasHash = Scanline },
            stockResponse with { SpriteData = 0 },
            stockResponse with { BorderActive = false }
        })
            Assert.ThrowsAny<XunitException>(() => AssertContinuation(minor, wrong));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-vic-compatible-minor-fields; TEST-SNP-002/ac-01.
    /// Pass each minor version through the pinned native reader and production snapshot service.
    /// Keep the original fixture and compare a separately owned complete layout with distinct scroll and sprite state.
    /// Use case: Restore a private copy of the complete PAL payload with each admitted minor version.
    /// Acceptance: Public restore through the pinned reader preserves the saved continuation, including scroll distinct from D011. The truncated 1.0 control is rejected without changing the restored state or generation, and the original fixture hash is preserved.
    /// </summary>
    /// <param name="profile">The receiving PAL C64 profile.</param>
    /// <param name="minor">The admitted minor version to install in the private module header.</param>
    [Theory]
    [InlineData("c64", 0)]
    [InlineData("c64", 1)]
    [InlineData("c64", 2)]
    [InlineData("c64", 3)]
    [InlineData("c64c", 0)]
    [InlineData("c64c", 1)]
    [InlineData("c64c", 2)]
    [InlineData("c64c", 3)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Public_restore_preserves_complete_compatible_minor_state(string profile, byte minor)
    {
        string? root = Environment.GetEnvironmentVariable("VICESHARP_C64_VIC_DRAW_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(root), "Supply the retained stock PAL draw fixtures.");
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(root, $"{profile}-frame", "step-24.vsf");
        byte[] original = await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true);
        string hash = string.Equals(profile, "c64", StringComparison.Ordinal)
            ? "8E2F7AB5AF8C65393376FE80F723087525A75045E674F2CE22A0D17E046480BE"
            : "833EAAFFD29ADD89F32EC60955B309C1122BBD0BAD336680BBBB8A2478311077";
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(original)), StringComparer.Ordinal);
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc, []);
        var envelope = new ViceVsfEnvelopeValidator().Validate(original, ViceMachineKind.C64Sc, rules);
        var module = Assert.Single(envelope.Modules, entry => string.Equals(entry.Name, "VIC-II", StringComparison.Ordinal));
        Assert.Equal(((byte)1, (byte)3), (module.Major, module.Minor));
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        int payload = module.Offset + header;

        byte[] complete = original.ToArray();
        // viciisc/vicii-snapshot.c writes ysmooth and sprite 0 data independently of the register bank.
        BinaryPrimitives.WriteUInt32LittleEndian(complete.AsSpan(payload + 689), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(complete.AsSpan(payload + 1785), 0x965aa5);
        complete[module.Offset + 17] = minor;

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession($"c64-vic-minor-{profile}-{minor}", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var response = await service.RestoreSnapshotAsync(Request(complete), cancellation).ConfigureAwait(true);
        Assert.True(response.Status.Code == RpcStatusCode.Ok, response.Status.Message);
        AssertContinuation(minor, Observe(vic));

        if (minor == 0)
        {
            // Remove only the last canvas byte and keep the enclosing module directory valid.
            int missingByte = module.Offset + module.Length - 1;
            byte[] incomplete = [.. complete.AsSpan(0, missingByte), .. complete.AsSpan(missingByte + 1)];
            BinaryPrimitives.WriteInt32LittleEndian(incomplete.AsSpan(payload - sizeof(uint)), module.Length - 1);
            ulong generation = session.SnapshotMutationGeneration;
            var rejected = await service.RestoreSnapshotAsync(Request(incomplete), cancellation).ConfigureAwait(true);
            Assert.NotEqual(RpcStatusCode.Ok, rejected.Status.Code);
            Assert.Equal(generation, session.SnapshotMutationGeneration);
            AssertContinuation(minor, Observe(vic));
        }
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(original)), StringComparer.Ordinal);

        RestoreSnapshotRequest Request(byte[] bytes) => new(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, bytes));
    }

    /// <summary>2026-12-16, ac-c64-native-vic-compatible-minor-fields. Observe separately owned fields without running a clock or issuing a guest register read.</summary>
    private static RestoredFields Observe(Mos6569 vic)
    {
        var canvas = Assert.IsType<VideoRenderer.RasterCanvas>(vic.CaptureNativeRasterCanvas());
        var draw = vic.CaptureRendering().Draw;
        return new(true, vic.CaptureSnapshotState().RasterLine, canvas.Line, vic.CaptureFrameStart().StartOfFrame,
            vic.YScroll, (byte)(vic.Peek(0xd011) & 0x7f), draw.DbufOffset,
            Convert.ToHexString(SHA256.HashData(draw.LineIndices)), Convert.ToHexString(SHA256.HashData(canvas.PaddedIndices.AsSpan())),
            vic.CaptureSprites()[0].Data, vic.CaptureBorder().MainBorder);
    }

    private static void AssertContinuation(byte minor, RestoredFields actual)
    {
        Assert.True(actual.Restored, $"Complete VIC-II 1.{minor} payload must restore.");
        Assert.Equal((311, 0, true), (actual.ChipLine, actual.CanvasLine, actual.FramePending));
        Assert.Equal(((byte)2, (byte)0x1b), (actual.VerticalScroll, actual.Control11));
        Assert.Equal(504, actual.LineBufferCursor);
        Assert.Equal(Scanline, actual.LineBufferHash, StringComparer.Ordinal);
        Assert.Equal(Canvas, actual.PaddedCanvasHash, StringComparer.Ordinal);
        Assert.Equal(0x965aa5U, actual.SpriteData);
        Assert.True(actual.BorderActive);
    }
}
