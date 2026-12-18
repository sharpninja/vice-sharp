namespace ViceSharp.Abstractions;

/// <summary>An endpoint handle for an attached system on an IInterSystemBus.</summary>
/// <remarks>2026-12-12: Declaration copied from IInterSystemBus.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface IBusEndpoint
{
    /// <summary>Endpoint name as supplied at attach time.</summary>
    string Name { get; }

    /// <summary>
    /// Pull a signal line. <paramref name="low"/> = true pulls the line low (asserts).
    /// <paramref name="low"/> = false releases this endpoint's pull. Other endpoints
    /// pulling the same line keep it low (wired-OR).
    /// </summary>
    void Pull(string signal, bool low);

    /// <summary>Resolved line state as seen by this endpoint.</summary>
    bool ReadLine(string signal);
}
