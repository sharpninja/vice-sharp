using System.Buffers.Binary;
using ViceSharp.Abstractions;

namespace ViceSharp.RomFetch;

/// <summary>
/// ROM image descriptor
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-CFG-002/ac-2. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public record RomDescriptor
{
    public string Name { get; init; } = string.Empty;
    public ushort Address { get; init; }
    public int Size { get; init; }
    public string Md5Hash { get; init; } = string.Empty;
    public string Sha1Hash { get; init; } = string.Empty;
}

