namespace ViceSharp.TestHarness.Vic20;

using System.Text;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Vic;
using ViceSharp.Core;
using Xunit;

/// <summary>Diagnostic-only: dump index histograms for pixel lockstep debug. Not a gate.</summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-01. This source maintenance does not authorize acceptance.</para></remarks>
[Collection("NativeVice")]
public sealed class Vic20PixelLockstepDiag
{
    /// <summary>Preserves the original Dump_ReadyPal_IndexHistogram test or fixture sequence.</summary>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-01. This source maintenance does not authorize acceptance.</para></remarks>
    [Fact]
    [Trait("Category", "ShimLegacy")]
    public void Dump_ReadyPal_IndexHistogram()
    {
        XvicOraclePrerequisites.ValidateCurrent();

        using var native = ViceNative.CreateInstance("vic20");
        native.Reset();
        var managed = MachineTestFactory.CreateVic20Machine("vic20");
        managed.Reset();
        var vic = Assert.IsType<Mos6561>(managed.Devices.GetByRole(DeviceRole.VideoChip));

        const int boot = 2_000_000;
        var videoDiv = -1;
        for (var i = 1; i <= boot; i++)
        {
            native.Step();
            managed.Clock.Step();
            if (videoDiv < 0 && i % 10000 == 0)
            {
                var n = native.GetVic20VideoState();
                var m = vic.CaptureVideoLockstepState((uint)i);
                if (Vic20VideoLockstep.DescribeMismatch(n, m) is not null)
                    videoDiv = i;
            }
        }

        var nIdx = new byte[Vic20PixelLockstep.PalNormalWidth * Vic20PixelLockstep.PalNormalHeight];
        Assert.True(native.TryCaptureFrameIndices(nIdx, out var nW, out var nH));
        var mIdx = vic.IndexFrameBuffer;
        Assert.Equal(nW * nH, mIdx.Length);

        var nh = new int[16];
        var mh = new int[16];
        var mismatches = 0;
        var first = -1;
        for (var i = 0; i < nW * nH; i++)
        {
            if (nIdx[i] < 16) nh[nIdx[i]]++;
            if (mIdx[i] < 16) mh[mIdx[i]]++;
            if (nIdx[i] != mIdx[i])
            {
                mismatches++;
                if (first < 0) first = i;
            }
        }
        var sb = CreatePixelHistogramDiagnostic(videoDiv, nW, nH, mismatches, first, nIdx, mIdx, nh, mh);

        // Force visible failure with dump for logs
        Assert.True(mismatches == 0, sb.ToString());
    }

    /// <summary>Performs the unchanged contiguous CreatePixelHistogramDiagnostic sequence for Dump_ReadyPal_IndexHistogram.</summary>
    /// <param name="videoDiv">The original videoDiv fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="nW">The original nW fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="nH">The original nH fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="mismatches">The original mismatches fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="first">The original first fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="nIdx">The original nIdx fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="mIdx">The original mIdx fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="nh">The original nh fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="mh">The original mh fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private StringBuilder CreatePixelHistogramDiagnostic(int videoDiv, int nW, int nH, int mismatches, int first, byte[] nIdx, byte[] mIdx, int[] nh, int[] mh)
    {

        var sb = new StringBuilder();
        sb.AppendLine(global::System.Globalization.CultureInfo.CurrentCulture, $"videoDivFirst={videoDiv} w={nW} h={nH} mismatches={mismatches} first={first}");
        if (first >= 0)
            sb.AppendLine(global::System.Globalization.CultureInfo.CurrentCulture, $"first x={first % nW} y={first / nW} n=0x{nIdx[first]:X2} m=0x{mIdx[first]:X2}");
        sb.Append("nHist:");
        for (var c = 0; c < 16; c++)
            if (nh[c] > 0) sb.Append(global::System.Globalization.CultureInfo.CurrentCulture, $" {c}={nh[c]}");
        sb.AppendLine();
        sb.Append("mHist:");
        for (var c = 0; c < 16; c++)
            if (mh[c] > 0) sb.Append(global::System.Globalization.CultureInfo.CurrentCulture, $" {c}={mh[c]}");
        sb.AppendLine();
        // Sample mid row
        var mid = (nH / 2) * nW;
        sb.Append("midRow n:");
        for (var x = 0; x < nW; x += 32)
            sb.Append($" {nIdx[mid + x]:X1}");
        sb.AppendLine();
        sb.Append("midRow m:");
        for (var x = 0; x < nW; x += 32)
            sb.Append($" {mIdx[mid + x]:X1}");
        sb.AppendLine();
        // Top row
        sb.Append("topRow n:");
        for (var x = 0; x < nW; x += 32)
            sb.Append($" {nIdx[x]:X1}");
        sb.AppendLine();
        sb.Append("topRow m:");
        for (var x = 0; x < nW; x += 32)
            sb.Append($" {mIdx[x]:X1}");
        return sb;
    }
}
