namespace ViceSharp.Core.FlashCarts;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Optional session hook so heads can attach a built image without the VM knowing MediaService.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-FLASHCART-001 portable-bank-builder. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public interface IFlashBuilderSessionHook
{
    Task AttachImageAsync(string profileId, byte[] image, string displayName, CancellationToken cancellationToken = default);
}
