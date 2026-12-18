namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public static class MonitorService
{
    public const string ServiceName = "vice_sharp.v1.MonitorService";
    public const string ExecuteCommand = "ExecuteCommand";
    public const string ReadRegisters = "ReadRegisters";
    public const string Disassemble = "Disassemble";
    public const string ListBreakpoints = "ListBreakpoints";
    public const string AddBreakpoint = "AddBreakpoint";
    public const string RemoveBreakpoint = "RemoveBreakpoint";
    public const string ReadMemory = "ReadMemory";
    public const string WriteMemory = "WriteMemory";
    public const string GetTickHistory = "GetTickHistory";
    public const string ReadMemoryAtTick = "ReadMemoryAtTick";
    public const string GetChipStateAtTick = "GetChipStateAtTick";
}
