namespace ViceSharp.Abstractions;

/// <summary>
/// Point-in-time view of an <see cref="IInterSystemBus"/>: the state of every
/// line and which endpoints are asserting it. Used to spy on bus traffic
/// (e.g. an IEC transfer) without perturbing it.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IInterSystemBus.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed class BusSnapshot
{
    public BusSnapshot(string busName, IReadOnlyList<BusLineSnapshot> lines, IReadOnlyList<string> endpoints)
    {
        BusName = busName;
        Lines = lines;
        Endpoints = endpoints;
    }

    /// <summary>The bus this snapshot was taken from (e.g. "IEC").</summary>
    public string BusName { get; }

    /// <summary>Per-line resolved level and the endpoints pulling each line low.</summary>
    public IReadOnlyList<BusLineSnapshot> Lines { get; }

    /// <summary>Names of every endpoint currently attached to the bus.</summary>
    public IReadOnlyList<string> Endpoints { get; }

    /// <summary>Endpoints pulling at least one line low - i.e. devices actively driving the bus.</summary>
    public IReadOnlyList<string> TalkingEndpoints =>
        Lines.SelectMany(line => line.Pullers).Distinct(StringComparer.Ordinal).ToList();
}
