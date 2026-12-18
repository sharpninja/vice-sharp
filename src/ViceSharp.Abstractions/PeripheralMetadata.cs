using System.Collections.Immutable;

namespace ViceSharp.Abstractions;

/// <summary>
/// Immutable description available before a peripheral is constructed or attached.
/// 2026-11-26, TR-REU1764-C64-001 ac-metadata. Family catalogs publish the
/// same metadata the running device exposes.
/// </summary>
/// <param name="Id">Stable peripheral type identifier.</param>
/// <param name="Name">Display name for a peripheral choice.</param>
/// <param name="Description">Description of the peripheral's function.</param>
/// <param name="SupportedSystems">Stable hardware-system identifiers.</param>
/// <param name="Features">Stable feature identifiers suitable for filtering.</param>
public sealed record PeripheralMetadata(string Id, string Name, string Description,
    ImmutableArray<string> SupportedSystems, ImmutableArray<string> Features)
{
    /// <summary>
    /// 2026-11-26, TR-REU1764-C64-001 ac-metadata. A compatibility value for
    /// peripheral implementations compiled before the metadata contract.
    /// </summary>
    public static PeripheralMetadata Unspecified { get; } = new("", "", "", [], []);

    /// <summary>
    /// 2026-11-26, TR-REU1764-C64-001 ac-metadata. Match a supported system ID.
    /// </summary>
    /// <param name="system">Hardware-system identifier.</param>
    /// <returns>Whether this catalog entry applies to that system.</returns>
    public bool SupportsSystem(string system) => SupportedSystems.Contains(system, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 2026-11-26, TR-REU1764-C64-001 ac-metadata. Match a feature ID.
    /// </summary>
    /// <param name="feature">Peripheral capability identifier.</param>
    /// <returns>Whether the device advertises that capability.</returns>
    public bool HasFeature(string feature) => Features.Contains(feature, StringComparer.OrdinalIgnoreCase);
}
