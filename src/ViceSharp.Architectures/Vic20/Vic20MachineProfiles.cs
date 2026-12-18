using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;

namespace ViceSharp.Architectures.Vic20;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Built-in VIC-20 profile catalog and alias resolver.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-005 ac-04. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public static class Vic20MachineProfiles
{
    public static Vic20MachineProfile Default => Vic20Pal;

    public static Vic20MachineProfile Vic20Pal { get; } = new(
        "vic20",
        "Commodore VIC-20 PAL",
        ["vic20", "vic20pal", "pal", "xvic", "commodore-vic20"],
        1_108_405,
        VideoStandard.Pal,
        71,
        312,
        Vic20VicModel.Mos6561,
        Vic20ViceRomNames.ArchitectureKey,
        KernalRomName: Vic20ViceRomNames.KernalPal);

    public static Vic20MachineProfile Vic20Ntsc { get; } = new(
        "vic20ntsc",
        "Commodore VIC-20 NTSC",
        ["vic20ntsc", "ntsc", "xvic-ntsc"],
        1_022_727,
        VideoStandard.Ntsc,
        65,
        261,
        Vic20VicModel.Mos6560,
        Vic20ViceRomNames.ArchitectureKey,
        KernalRomName: Vic20ViceRomNames.KernalNtsc);

    public static IReadOnlyList<Vic20MachineProfile> All { get; } =
    [
        Vic20Pal,
        Vic20Ntsc
    ];

    private static readonly Dictionary<string, Vic20MachineProfile> ByAlias = All
        .SelectMany(profile => profile.Aliases.Append(profile.Id).Select(alias => (Alias: alias, Profile: profile)))
        .GroupBy(pair => pair.Alias, StringComparer.OrdinalIgnoreCase)
        .ToDictionary(group => group.Key, group => group.First().Profile, StringComparer.OrdinalIgnoreCase);

    public static Vic20MachineProfile Resolve(string selector)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(selector);

        if (ByAlias.TryGetValue(selector, out var profile))
            return profile;

        throw new ArgumentException($"Unknown xvic VIC-20 model selector '{selector}'.", nameof(selector));
    }

    public static bool TryResolve(string selector, out Vic20MachineProfile profile)
    {
        profile = Default;

        if (string.IsNullOrWhiteSpace(selector))
            return false;

        if (ByAlias.TryGetValue(selector, out var resolved))
        {
            profile = resolved;
            return true;
        }

        return false;
    }
}
