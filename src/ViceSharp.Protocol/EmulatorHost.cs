namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public static class EmulatorHost
{
    public const string ServiceName = "vice_sharp.v1.EmulatorHost";
    public const string CreateSession = "CreateSession";
    public const string GetStatus = "GetStatus";
    public const string Start = "Start";
    public const string Pause = "Pause";
    public const string Resume = "Resume";
    public const string Reset = "Reset";
    public const string ColdReset = "ColdReset";
    public const string WarmReset = "WarmReset";
    public const string ResetAndAutostartDrive8 = "ResetAndAutostartDrive8";
    public const string LoadProgram = "LoadProgram";
    public const string StepCycle = "StepCycle";
    public const string StepFrame = "StepFrame";
    public const string RewindCycle = "RewindCycle";
    public const string RewindFrame = "RewindFrame";
    public const string SetLimiterRate = "SetLimiterRate";
    public const string CloseSession = "CloseSession";
}
