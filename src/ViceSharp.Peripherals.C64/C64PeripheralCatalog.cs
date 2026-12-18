using System.Collections.Immutable;
using ViceSharp.Abstractions;

namespace ViceSharp.Peripherals.C64;

/// <summary>
/// Catalog of C64-family peripherals, including their C128 compatibility.
/// 2026-11-26, FR-PERIPHERAL-CART-REU-001 ac-profile-1/ac-profile-2 and
/// TR-REU1764-C64-001 ac-metadata. Catalog lookup has no device side effects.
/// </summary>
public static class C64PeripheralCatalog
{
    /// <summary>
    /// 2026-11-26, FR-PERIPHERAL-CART-REU-001 ac-profile-1/ac-profile-2.
    /// The pinned CARTRIDGE_REU selector and CARTRIDGE_GROUP_RAMEX group.
    /// </summary>
    public static C64PeripheralRegistration Reu1764 { get; } = new(-105, 0x0002,
        new("commodore-1764", "RAM Expansion Module", "256 KiB Commodore 1764 memory expansion.",
            ["c64", "c64c", "sx64", "c128"], ["ram-expansion", "dma", "irq"]), 0xdf00, 0xdfff, 0x1f);

    /// <summary>2026-11-26, TR-REU1764-C64-001 ac-metadata. Entries available without opening a device.</summary>
    public static ImmutableArray<C64PeripheralRegistration> Entries { get; } = [Reu1764];

    /// <summary>2026-11-26, FR-PERIPHERAL-CART-REU-001 ac-profile-1/ac-profile-2. Resolve a native selector.</summary>
    /// <param name="selector">Native cartridge type ID.</param>
    /// <returns>The catalog entry when this type is registered.</returns>
    public static C64PeripheralRegistration? Resolve(int selector) =>
        Entries.FirstOrDefault(entry => entry.Selector == selector);
}
