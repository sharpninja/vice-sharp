namespace ViceSharp.Abstractions;

/// <summary>
/// A protocol-quantized signal bus bridging multiple IMachine instances.
/// Wired-OR (open-collector) model: a line is high only when no endpoint
/// pulls it low. IEC, user-port, and tape-port buses all conform.
/// </summary>
public interface IInterSystemBus
{
    /// <summary>Human-readable bus name (e.g. "IEC", "UserPort").</summary>
    string Name { get; }

    /// <summary>The set of named signal lines this bus carries.</summary>
    IReadOnlyList<string> Signals { get; }

    /// <summary>Register an endpoint on this bus. Returns an endpoint handle.</summary>
    IBusEndpoint AttachEndpoint(string endpointName);

    /// <summary>Detach a previously registered endpoint.</summary>
    void DetachEndpoint(IBusEndpoint endpoint);

    /// <summary>Resolved line state - true = high, false = low (any endpoint pulling low).</summary>
    bool ReadLine(string signal);

    /// <summary>Fired when a line transitions (any endpoint pull or release changing the resolved state).</summary>
    event EventHandler<BusEdgeEventArgs>? LineChanged;

    /// <summary>
    /// Capture a read-only snapshot of the whole bus at this instant: every
    /// line's resolved level and which attached endpoints are pulling it low
    /// (i.e. who is "talking"), plus the list of all attached endpoints. Pure
    /// observation - taking a snapshot never changes bus state.
    /// </summary>
    BusSnapshot Snapshot();
}
