using System.Text;

namespace ViceSharp.Launcher;

/// <summary>
/// Parsed descriptor from a topology YAML that may include testbench keys.
/// ARCH-TESTBENCH-001 / CLI-LAUNCHER-001.
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-CFG-001/ac-02. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public sealed record ViceTopologyDescriptor
{
    public bool? DebugCart { get; init; }
    public long? LimitCycles { get; init; }
    public string? HostKind { get; init; }
    public string RawYaml { get; init; } = string.Empty;
}

