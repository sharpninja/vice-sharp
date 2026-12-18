using ViceSharp.Abstractions;

namespace ViceSharp.Architectures.C64;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// C64 required ROM set.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-001 ac-08. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class C64RomSet : IRomSet
{
    public C64RomSet()
        : this("C64", C64ViceRomNames.Basic, C64ViceRomNames.KernalRev3, C64ViceRomNames.Character)
    {
    }

    public C64RomSet(
        string architecture,
        string basicRomName = C64ViceRomNames.Basic,
        string kernalRomName = C64ViceRomNames.KernalRev3,
        string characterRomName = C64ViceRomNames.Character)
    {
        Architecture = string.IsNullOrWhiteSpace(architecture) ? "C64" : architecture;
        BasicRomName = string.IsNullOrWhiteSpace(basicRomName) ? C64ViceRomNames.Basic : basicRomName;
        KernalRomName = string.IsNullOrWhiteSpace(kernalRomName) ? C64ViceRomNames.KernalRev3 : kernalRomName;
        CharacterRomName = string.IsNullOrWhiteSpace(characterRomName) ? C64ViceRomNames.Character : characterRomName;
    }

    /// <inheritdoc />
    public string Architecture { get; }

    public string BasicRomName { get; }

    public string KernalRomName { get; }

    public string CharacterRomName { get; }

    /// <inheritdoc />
    public bool IsComplete(IRomProvider provider)
    {
        return provider.IsAvailable(BasicRomName, Architecture)
            && (IsKernalRequired(KernalRomName) ? provider.IsAvailable(KernalRomName, Architecture) : true)
            && provider.IsAvailable(CharacterRomName, Architecture);
    }

    public static bool IsKernalRequired(string kernalRomName)
        => !string.Equals(kernalRomName, C64ViceRomNames.KernalNone, StringComparison.OrdinalIgnoreCase);
}
