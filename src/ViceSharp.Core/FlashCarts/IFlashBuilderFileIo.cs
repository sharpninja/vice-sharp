namespace ViceSharp.Core.FlashCarts;

/// <summary>Platform file read/write for the flash cart image builder ViewModel.</summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-FLASHCART-001 portable-bank-builder. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public interface IFlashBuilderFileIo
{
    Task WriteAllBytesAsync(string path, byte[] data, CancellationToken cancellationToken = default);
}
