namespace ViceSharp.Abstractions;

/// <summary>Edge transition event payload for IInterSystemBus.LineChanged.</summary>
/// <remarks>2026-12-12: Declaration copied from IInterSystemBus.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed class BusEdgeEventArgs : EventArgs
{
    public BusEdgeEventArgs(string signal, bool newState)
    {
        Signal = signal;
        NewState = newState;
    }

    /// <summary>Signal name that transitioned.</summary>
    public string Signal { get; }

    /// <summary>New resolved state - true = high, false = low.</summary>
    public bool NewState { get; }
}
