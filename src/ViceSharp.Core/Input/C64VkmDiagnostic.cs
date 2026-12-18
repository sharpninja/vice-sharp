namespace ViceSharp.Core.Input;

/// <remarks>Analyzer repair context (2026-12-12): FR-INP-006 ac-7. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed record C64VkmDiagnostic(
    C64VkmDiagnosticSeverity Severity,
    string Message,
    string? Path,
    int LineNumber);
