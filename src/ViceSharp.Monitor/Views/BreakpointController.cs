using ViceSharp.Abstractions;

namespace ViceSharp.Monitor.Views;

/// <remarks>Analyzer repair context (2026-12-12): FR-MON-003 ac-08. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class BreakpointController
{
    private readonly HashSet<ushort> _breakpoints = new HashSet<ushort>();

    /// <remarks>2026-12-12, FR-MON-003: retain this existing public API for compatibility.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0046", Justification = "2026-12-12, FR-MON-003: Existing subscribers consume the ushort breakpoint address directly; replacing the public event payload with EventArgs would break handlers. Compatibility-only exception preserving the existing public contract; no behavior change.")]
    public event EventHandler<ushort>? BreakpointHit;

    public IReadOnlyCollection<ushort> Breakpoints => _breakpoints;

    public void Add(ushort address)
    {
        _breakpoints.Add(address);
    }

    public void Remove(ushort address)
    {
        _breakpoints.Remove(address);
    }

    public void Clear()
    {
        _breakpoints.Clear();
    }

    public bool IsBreakpoint(ushort address)
    {
        return _breakpoints.Contains(address);
    }

    public void CheckBreakpoint(ushort pc)
    {
        if (_breakpoints.Contains(pc))
        {
            BreakpointHit?.Invoke(this, pc);
        }
    }
}