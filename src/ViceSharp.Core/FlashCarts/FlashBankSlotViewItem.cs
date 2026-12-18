using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ViceSharp.Abstractions;

namespace ViceSharp.Core.FlashCarts;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Bindable snapshot of a bank slot.
/// 2026-11-23, TR-MVVM-001 and D6/R18: expose bank display fields through the view-facing contract.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-FLASHCART-001 portable-bank-builder. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class FlashBankSlotViewItem : IFlashCartBuilderBank
{
    public FlashBankSlotViewItem(FlashBankSlot slot)
    {
        Index = slot.Index;
        Offset = slot.Offset;
        Length = slot.Length;
        Label = slot.Label;
        SourceName = slot.SourceName ?? "";
        ContentKind = slot.ContentKind.ToString();
        IsFilled = slot.ContentKind != FlashBankContentKind.Empty;
    }

    public int Index { get; }
    public int Offset { get; }
    public int Length { get; }
    public string Label { get; }
    public string SourceName { get; }
    public string ContentKind { get; }
    public bool IsFilled { get; }
}
