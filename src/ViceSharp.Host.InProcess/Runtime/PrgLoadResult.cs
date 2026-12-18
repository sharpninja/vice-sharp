using ViceSharp.Abstractions;

namespace ViceSharp.Host.Runtime;

/// <summary>Result of <see cref="PrgMemoryLoader.Load"/>.</summary>
/// <remarks>2026-12-12, FR-UIDROP-002 ac-03. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public readonly record struct PrgLoadResult(
    bool Success,
    ushort LoadAddress,
    int ByteCount,
    bool Ran,
    string? Error)
{
    /// <summary>Failed load; no bytes were written.</summary>
    public static PrgLoadResult Fail(string error)
        => new(false, 0, 0, false, error);
}
