using ViceSharp.Abstractions;

namespace ViceSharp.Core;

/// <summary>
/// Default IInterSystemBus implementation. Wired-OR (open-collector) model:
/// each line is high when no endpoint pulls it low. LineChanged fires only on
/// resolved-state transitions.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class InterSystemBus : IInterSystemBus
{
    private readonly List<Endpoint> _endpoints = new();
    private readonly Dictionary<string, bool> _resolved = new(StringComparer.Ordinal);
    private bool _lineEventsPaused;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore.
    /// Keep resolved levels current while suppressing line notifications during a state transfer.
    /// </summary>
    internal LineNotificationPause PauseLineNotifications()
    {
        bool previouslyPaused = _lineEventsPaused;
        _lineEventsPaused = true;
        return new LineNotificationPause(this, previouslyPaused);
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore. Restore the enclosing notification state.</summary>
    internal readonly struct LineNotificationPause(InterSystemBus bus, bool previouslyPaused) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose() => bus._lineEventsPaused = previouslyPaused;
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-iec-ownership-rollback.
    /// Restore the original pulls by endpoint identity without delivering intermediate edges.
    /// 2026-11-27, ac-c64-native-c1541-iec-restore. Share the transfer's notification scope.
    /// </summary>
    internal Action<Action> CaptureRollback()
    {
        var endpoints = _endpoints.ToArray();
        var pulls = endpoints.Select(endpoint => Signals.Where(endpoint.IsPullingLow).ToArray()).ToArray();
        return restoreDevices =>
        {
            if (!_endpoints.SequenceEqual(endpoints, ReferenceEqualityComparer.Instance))
                throw new InvalidOperationException("The bus endpoints changed during restore.");
            using var pause = PauseLineNotifications();
            restoreDevices();
            for (int index = 0; index < endpoints.Length; index++)
                endpoints[index].RestorePulls(pulls[index]);
            Recompute();
        };
    }

    public InterSystemBus(string name, IReadOnlyList<string> signals)
    {
        Name = name;
        Signals = signals;
        foreach (var s in signals)
            _resolved[s] = true;
    }

    public string Name { get; }

    public IReadOnlyList<string> Signals { get; }

    public event EventHandler<BusEdgeEventArgs>? LineChanged;

    public IBusEndpoint AttachEndpoint(string endpointName)
    {
        var ep = new Endpoint(this, endpointName);
        _endpoints.Add(ep);
        return ep;
    }

    public void DetachEndpoint(IBusEndpoint endpoint)
    {
        if (endpoint is not Endpoint ep || !_endpoints.Remove(ep))
            throw new InvalidOperationException("Endpoint is not attached to this bus.");
        Recompute();
    }

    public bool ReadLine(string signal)
    {
        if (!_resolved.TryGetValue(signal, out var value))
            throw new ArgumentException($"Unknown signal '{signal}'.", nameof(signal));
        return value;
    }

    public BusSnapshot Snapshot()
    {
        var lines = new List<BusLineSnapshot>(Signals.Count);
        foreach (var signal in Signals)
        {
            List<string>? pullers = null;
            foreach (var ep in _endpoints)
            {
                if (!ep.IsPullingLow(signal))
                    continue;
                pullers ??= new List<string>();
                pullers.Add(ep.Name);
            }

            lines.Add(new BusLineSnapshot(
                signal,
                _resolved[signal],
                (IReadOnlyList<string>?)pullers ?? Array.Empty<string>()));
        }

        var endpoints = new List<string>(_endpoints.Count);
        foreach (var ep in _endpoints)
            endpoints.Add(ep.Name);

        return new BusSnapshot(Name, lines, endpoints);
    }

    internal void Recompute()
    {
        foreach (var signal in Signals)
        {
            var resolved = true;
            foreach (var ep in _endpoints)
            {
                if (ep.IsPullingLow(signal))
                {
                    resolved = false;
                    break;
                }
            }

            var previous = _resolved[signal];
            if (previous != resolved)
            {
                _resolved[signal] = resolved;
                if (!_lineEventsPaused)
                    LineChanged?.Invoke(this, new BusEdgeEventArgs(signal, resolved));
            }
        }
    }

    private sealed class Endpoint : IBusEndpoint
    {
        private readonly InterSystemBus _bus;
        private readonly HashSet<string> _pulled = new(StringComparer.Ordinal);

        public Endpoint(InterSystemBus bus, string name)
        {
            _bus = bus;
            Name = name;
        }

        public string Name { get; }

        public bool IsPullingLow(string signal) => _pulled.Contains(signal);

        /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-iec-ownership-rollback. Restore the endpoint before recomputing shared levels.</summary>
        public void RestorePulls(string[] signals)
        {
            _pulled.Clear();
            _pulled.UnionWith(signals);
        }

        public void Pull(string signal, bool low)
        {
            if (!_bus.Signals.Contains(signal, StringComparer.Ordinal))
                throw new ArgumentException($"Unknown signal '{signal}'.", nameof(signal));
            var changed = low ? _pulled.Add(signal) : _pulled.Remove(signal);
            if (changed)
                _bus.Recompute();
        }

        public bool ReadLine(string signal) => _bus.ReadLine(signal);
    }
}
