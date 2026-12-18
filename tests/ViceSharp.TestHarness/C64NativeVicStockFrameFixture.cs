namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TEST-SNP-002/ac-01 and TR-LOCKSTEP-VSF-001/ac-c64-native-vic-draw-continuation,
/// ac-c64-native-vic-raster-canvas and ac-c64-native-vic-compatible-minor-fields.
/// Share the retained stock draw receipt and PAL frame-wrap fixture locations and raw pins.
/// </summary>
internal static class C64NativeVicStockFrameFixture
{
    /// <summary>Environment variable selecting the retained stock draw directory.</summary>
    internal const string DirectoryVariable = "VICESHARP_C64_VIC_DRAW_VSF_DIR";

    /// <summary>SHA-256 of the original stock draw receipt bytes.</summary>
    internal const string DrawReceiptSha256 = "3A2B5EECBCA56BE34BAF5EFF81FB8E4D41BBDFA97FB912C67A860640A23BEE2F";

    /// <summary>SHA-256 of the original PAL C64 frame-wrap VSF.</summary>
    internal const string C64FrameSha256 = "8E2F7AB5AF8C65393376FE80F723087525A75045E674F2CE22A0D17E046480BE";

    /// <summary>SHA-256 of the original PAL C64C frame-wrap VSF.</summary>
    internal const string C64CFrameSha256 = "833EAAFFD29ADD89F32EC60955B309C1122BBD0BAD336680BBBB8A2478311077";

    /// <summary>Read the unmodified stock draw receipt.</summary>
    /// <param name="directory">The retained fixture directory selected by the caller.</param>
    /// <param name="cancellation">Cancellation for the file read.</param>
    /// <returns>The original receipt bytes.</returns>
    internal static Task<byte[]> ReadDrawReceiptAsync(string directory, CancellationToken cancellation) =>
        File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation);

    /// <summary>Read the original stock VSF at the PAL frame-wrap checkpoint.</summary>
    /// <param name="directory">The retained fixture directory selected by the caller.</param>
    /// <param name="profile">The PAL fixture profile.</param>
    /// <param name="cancellation">Cancellation for the file read.</param>
    /// <returns>The original frame-wrap fixture bytes.</returns>
    internal static Task<byte[]> ReadFrameWrapAsync(string directory, string profile, CancellationToken cancellation) =>
        File.ReadAllBytesAsync(Path.Combine(directory, $"{profile}-frame", "step-24.vsf"), cancellation);
}
