namespace ViceSharp.Avalonia.Host;

/// <summary>Transfers cleanup fault reporting from a deadline owner to cleanup still in progress.</summary>
/// <remarks>2026-12-22: TR-APP-EXCEPTION-002/secondary-faults reports each observed failure without waiting for a later stage to finish.</remarks>
internal sealed class CleanupFaultBuffer(Action<Exception> reportLate)
{
    private readonly System.Threading.Lock _gate = new();
    private List<Exception>? _pending = [];

    /// <summary>Passes a stage-level fault callback and captures exceptions escaping the cleanup routine.</summary>
    internal async Task RunAsync(Func<Action<Exception>, Task> cleanup)
    {
        try
        {
            await cleanup(Record).ConfigureAwait(false);
        }
        catch (Exception fault)
        {
            Record(fault);
        }
    }

    /// <summary>Returns the faults observed before the deadline owner decides its disposition.</summary>
    internal Exception[] Snapshot()
    {
        lock (_gate)
            return _pending!.ToArray();
    }

    /// <summary>Reports faults caught since the snapshot, then lets later stages report as soon as they catch a fault.</summary>
    internal void ForwardLateFaults(int alreadyReported)
    {
        while (true)
        {
            Exception[] batch;
            lock (_gate)
            {
                if (_pending!.Count == alreadyReported)
                {
                    _pending = null;
                    return;
                }

                batch = [.. _pending.Skip(alreadyReported)];
                _pending.Clear();
                alreadyReported = 0;
            }

            foreach (var fault in batch)
                reportLate(fault);
        }
    }

    /// <summary>Queues a fault before the handoff and reports it directly after the handoff.</summary>
    private void Record(Exception fault)
    {
        lock (_gate)
        {
            if (_pending is { } pending)
            {
                pending.Add(fault);
                return;
            }
        }

        reportLate(fault);
    }
}
