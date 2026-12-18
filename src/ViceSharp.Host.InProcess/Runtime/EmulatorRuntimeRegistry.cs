using System.Diagnostics.CodeAnalysis;
using ViceSharp.Abstractions;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <remarks>2026-12-12, FR-HOST-001 ac-04. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public sealed class EmulatorRuntimeRegistry
{
    private readonly Dictionary<string, EmulatorRuntimeSession> _sessions = new(StringComparer.OrdinalIgnoreCase);
    /// <remarks>2026-12-12: FR-HOST-001/ac-04. Use a private typed lock while retaining all existing critical-section boundaries and operation order.</remarks>
    private readonly System.Threading.Lock _syncRoot = new();
    private readonly AppExceptionBoundary _faultReporter;

    /// <summary>Creates a host registry with the process exception reporter.</summary>
    public EmulatorRuntimeRegistry() : this(AppExceptionBoundary.Process)
    {
    }

    /// <summary>2026-11-26: binds the host reporter for TR-APP-EXCEPTION-002 fault isolation.</summary>
    internal EmulatorRuntimeRegistry(AppExceptionBoundary reporter) => _faultReporter = reporter;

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

    /// <summary>
    /// 2026-11-26: TR-APP-EXCEPTION-002/isolate-before-resume and secondary-faults.
    /// Stop the damaged instance and remove it by identity. Fault reporting and
    /// capture finalization stay off the worker that advances its siblings.
    /// 2026-11-27: TR-APP-EXCEPTION-002/isolate-before-resume retires the instance
    /// under the emulation lock and excludes pending input effects at their
    /// commit boundary without waiting for the input owner to prepare or return.
    /// </summary>
    internal void DetachFaultedSession(EmulatorRuntimeSession session, Exception fault)
    {
        lock (session.SyncRoot)
        {
            if (session.IsFaultDetached)
                return;

            lock (session.InputCommitSyncRoot)
            lock (_syncRoot)
            {
                session.IsFaultDetached = true;
                session.RunState = EmulatorRunState.Stopped;
                session.PowerState = "Off";
                if (_sessions.TryGetValue(session.SessionId, out var current) && ReferenceEquals(current, session))
                    _sessions.Remove(session.SessionId);
            }
        }

        _ = Task.Run(() =>
        {
            var reporter = _faultReporter;
            reporter.ReportStopped("emulation-session", fault);
            try
            {
                foreach (var cleanupFault in session.EndAllCapturesCollectingFaults())
                    reporter.ReportSecondary("emulation-session", "capture-cleanup-failed", cleanupFault);
            }
            catch (Exception cleanupFault)
            {
                reporter.ReportSecondary("emulation-session", "capture-cleanup-failed", cleanupFault);
            }
        });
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

    /// <summary>Checks whether this exact instance still owns the session ID.</summary>
    /// <remarks>Hold the session lock when using this check to admit work serialized by that lock.</remarks>
    internal bool IsCurrent(EmulatorRuntimeSession session)
    {
        lock (_syncRoot)
        {
            return IsCurrentUnderLock(session);
        }
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Serialize a live snapshot
    /// commit with replacement and removal of the registered session.
    /// The caller holds the session and any needed input locks. The operation
    /// must avoid acquiring those locks, native I/O, capture finalization and
    /// session-change notifications.
    /// </summary>
    internal bool RunIfCurrent(EmulatorRuntimeSession session, Action operation)
    {
        lock (_syncRoot)
        {
            if (!IsCurrentUnderLock(session))
                return false;
            operation();
            return true;
        }
    }

    private bool IsCurrentUnderLock(EmulatorRuntimeSession session) =>
        !session.IsFaultDetached &&
        _sessions.TryGetValue(session.SessionId, out var current) &&
        ReferenceEquals(current, session);

    private void OnSessionChanged(EmulatorRuntimeSession session) => SessionChanged?.Invoke(this, session);
}
