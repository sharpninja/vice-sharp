namespace ViceSharp.Architectures.Multisystem;

/// <summary>
/// YAML DTO for a multi-system topology document. Parsed by
/// MultiSystemYamlLoader; validated into MultiSystemBlueprint.
///
/// Top-level shape:
///   schemaVersion: 1
///   coordinator:
///     host:
///       id: c64-host
///       yamlPath: docs/samples/c64.machine.yaml
///       yamlInline: |
///         schemaVersion: 1
///         machine: ...
///       busAttachments:
///         - busId: iec
///           endpointName: c64
///     peripherals:
///       - id: drive-8
///         role: Independent
///         yamlPath: ...
///         busAttachments: ...
///     cartExtensions:
///       - id: ext-1
///         yamlPath: ...
///     buses:
///       - id: iec
///         signals: [ATN, CLK, DATA]
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed class MultiSystemDocument
{
    public int? SchemaVersion { get; set; }
    public MultiSystemSection? Coordinator { get; set; }
}
