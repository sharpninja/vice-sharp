namespace ViceSharp.Abstractions;

/// <summary>One named value in a decoded chip state (e.g. "$D012 RASTER" = 0x37).</summary>
/// <param name="Name">Display name.</param>
/// <param name="Value">The value.</param>
/// <param name="Width">Hex width in bytes for formatting (1 = "XX", 2 = "XXXX").</param>
/// <remarks>2026-12-12: Declaration copied from IStatefulDevice.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly record struct ChipStateField(string Name, int Value, int Width = 1);
