using System.Diagnostics.CodeAnalysis;

namespace ViceSharp.Host.Runtime;

/// <remarks>2026-12-12, FR-HOST-001 ac-04. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public sealed class EmulatorRuntimeRegistry
{
    private readonly Dictionary<string, EmulatorRuntimeSession> _sessions = new(StringComparer.OrdinalIgnoreCase);
    /// <remarks>2026-12-12: FR-HOST-001/ac-04. Use a private typed lock while retaining all existing critical-section boundaries and operation order.</remarks>
    private readonly System.Threading.Lock _syncRoot = new();

    /// <remarks>2026-12-12, FR-HOST-001 ac-04. Existing subscribers consume EmulatorRuntimeSession directly; an EventArgs replacement would change the public event handler contract. Compatibility-only exception preserving the existing public contract; no behavior change.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0046", Justification = "2026-12-12, FR-HOST-001 ac-04. Existing subscribers consume EmulatorRuntimeSession directly; an EventArgs replacement would change the public event handler contract. Compatibility-only exception preserving the existing public contract; no behavior change.")]
    public event EventHandler<EmulatorRuntimeSession>? SessionChanged;

    public void Add(EmulatorRuntimeSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        lock (_syncRoot)
        {
            _sessions.Add(session.SessionId, session);
        }

        OnSessionChanged(session);
    }

    /// <summary>Snapshot of all live sessions (for the emulation pump to iterate without holding the registry lock during frame work).</summary>
    public EmulatorRuntimeSession[] Snapshot()
    {
        lock (_syncRoot)
        {
            return _sessions.Values.ToArray();
        }
    }

    public bool TryGet(string sessionId, [NotNullWhen(true)] out EmulatorRuntimeSession? session)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            session = null;
            return false;
        }

        lock (_syncRoot)
        {
            return _sessions.TryGetValue(sessionId, out session);
        }
    }

    public bool Remove(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return false;

        lock (_syncRoot)
        {
            return _sessions.Remove(sessionId);
        }
    }

    public void Replace(EmulatorRuntimeSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        lock (_syncRoot)
        {
            _sessions[session.SessionId] = session;
        }

        OnSessionChanged(session);
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Serialize a live snapshot
    /// commit with replacement and removal of the registered session.
    /// The caller holds the session lock and performs no native I/O here.
    /// </summary>
    internal bool RunIfCurrent(EmulatorRuntimeSession session, Action operation)
    {
        lock (_syncRoot)
        {
            if (!_sessions.TryGetValue(session.SessionId, out var current) || !ReferenceEquals(current, session))
                return false;
            operation();
            return true;
        }
    }

    private void OnSessionChanged(EmulatorRuntimeSession session) => SessionChanged?.Invoke(this, session);
}
