using System.Collections.Immutable;
using ViceSharp.Abstractions;

namespace ViceSharp.Peripherals.C64;

/// <summary>
/// Registration for a C64-family cartridge choice from the pinned VICE catalog.
/// 2026-11-26, FR-PERIPHERAL-CART-REU-001 ac-profile-1/ac-profile-2 and
/// TR-REU1764-C64-001 ac-metadata.
/// </summary>
/// <param name="Selector">Native cartridge type ID.</param>
/// <param name="Group">Native cartridge group.</param>
/// <param name="Metadata">Stable device discovery metadata.</param>
/// <param name="FirstIo2Address">First host IO2 address selected by this device.</param>
/// <param name="LastIo2Address">Last host IO2 address selected by this device.</param>
/// <param name="RegisterMask">Mask mapping host addresses to decoded registers.</param>
public sealed record C64PeripheralRegistration(int Selector, int Group, PeripheralMetadata Metadata,
    ushort FirstIo2Address, ushort LastIo2Address, byte RegisterMask);
