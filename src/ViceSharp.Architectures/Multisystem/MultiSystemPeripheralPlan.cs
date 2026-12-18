using ViceSharp.Abstractions;
using ViceSharp.Architectures.Adhoc;
using ViceSharp.Core;

namespace ViceSharp.Architectures.Multisystem;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed record MultiSystemPeripheralPlan(
    string Id,
    string Role,
    Fidelity Fidelity,
    string? Kind,
    int? DeviceNumber,
    string? DiskImagePath,
    string? YamlText,
    IReadOnlyList<MultiSystemBusAttachmentPlan> BusAttachments);
