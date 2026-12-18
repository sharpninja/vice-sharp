using ViceSharp.Abstractions;

namespace ViceSharp.Architectures.C64;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-001 ac-08. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public static class C64ViceRomNames
{
    public const string Basic = "basic-901226-01.bin";
    public const string Character = "chargen-901225-01.bin";
    public const string CharacterJapanese = "chargen-906143-02.bin";
    public const string KernalJapanese = "kernal-906145-02.bin";
    public const string KernalRev1 = "kernal-901227-01.bin";
    public const string KernalRev2 = "kernal-901227-02.bin";
    public const string KernalRev3 = "kernal-901227-03.bin";
    public const string KernalGs = "kernal-390852-01.bin";
    public const string KernalSx64 = "kernal-251104-04.bin";
    public const string Kernal4064 = "kernal-901246-01.bin";
    public const string KernalNone = "kernal-none.bin";
}
