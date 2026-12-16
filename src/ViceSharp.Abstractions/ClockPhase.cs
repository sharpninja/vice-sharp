namespace ViceSharp.Abstractions;

/// <summary>
/// Clock phase indicating which half of the clock cycle the device operates on.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IClock.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public enum ClockPhase
{
    /// <summary>Phase 1 (rising edge)</summary>
    Phi1 = 1,
    
    /// <summary>Phase 2 (falling edge)</summary>
    Phi2 = 2
}