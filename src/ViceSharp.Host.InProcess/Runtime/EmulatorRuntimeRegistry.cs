using System.Diagnostics.CodeAnalysis;
using ViceSharp.Abstractions;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

public sealed class EmulatorRuntimeRegistry
{
    private readonly Dictionary<string, EmulatorRuntimeSession> _sessions = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _syncRoot = new();
    private readonly AppExceptionBoundary _faultReporter;

    /// <summary>Creates a host registry with the process exception reporter.</summary>
    public EmulatorRuntimeRegistry() : this(AppExceptionBoundary.Process)
    {
    }

    /// <summary>2026-11-26: binds the host reporter for TR-APP-EXCEPTION-002 fault isolation.</summary>
    internal EmulatorRuntimeRegistry(AppExceptionBoundary reporter) => _faultReporter = reporter;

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

    private void OnSessionChanged(EmulatorRuntimeSession session) => SessionChanged?.Invoke(this, session);
}
