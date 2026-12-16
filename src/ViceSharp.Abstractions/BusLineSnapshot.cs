namespace ViceSharp.Abstractions;

/// <summary>One line within a <see cref="BusSnapshot"/>.</summary>
/// <remarks>2026-12-12: Declaration copied from IInterSystemBus.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly record struct BusLineSnapshot(string Signal, bool IsHigh, IReadOnlyList<string> Pullers)
{
    /// <summary>True when at least one endpoint is pulling this line low.</summary>
    public bool IsAsserted => !IsHigh;
}
