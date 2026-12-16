namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record EmulatorStatusDto(
    string SessionId,
    string Architecture,
    EmulatorRunState RunState,
    long Cycle,
    MachineStateDto MachineState,
    string PowerState = "On",
    double LimiterRatePercent = 100,
    double MeasuredFps = 0,
    long FrameCount = 0,
    long NominalClockHz = 0,
    double EffectiveClockHz = 0,
    double EffectiveClockPercent = 0,
    ushort Pc = 0,
    string ModelId = "",
    string HostAutomationDescription = "",
    bool HostAutomationActive = false,
    string LastHostAutomationError = "",
    bool IecBusActive = false,
    long IecBusTransitionCount = 0,
    string IecBusActivityState = "Idle")
{
    public double MeasuredFramesPerSecond => MeasuredFps;

    /// <summary>
    /// Per-CPU speed entries - one per CPU in the rig (host first, then each peripheral CPU) so
    /// the status surface lists each distinctly. Init-only with an empty default so existing
    /// construction sites are unaffected; set via a <c>with</c> expression on the mapping path.
    /// </summary>
    public IReadOnlyList<PerCpuRateDto> PerCpuRates { get; init; } = Array.Empty<PerCpuRateDto>();

    /// <summary>
    /// Live IEC bus line states for the monitor panel - one entry per signal (ATN/CLK/DATA/SRQ)
    /// with its resolved level and who is pulling it. Init-only with an empty default; populated
    /// only for sessions that have a true-drive IEC bus.
    /// </summary>
    public IReadOnlyList<IecBusLineDto> IecBusLines { get; init; } = Array.Empty<IecBusLineDto>();
}
