namespace ViceSharp.Abstractions;

/// <summary>
/// Debugger/monitor engine providing breakpoints, disassembly,
/// memory inspection, register manipulation, and execution control.
/// </summary>
public interface IMonitor
{
    /// <summary>Executes a monitor command and returns the result.</summary>
    string ExecuteCommand(string command);

    /// <summary>Gets the current CPU register state.</summary>
    RegisterSnapshot GetRegisters();

    /// <summary>Disassembles instructions without mutating machine state.</summary>
    IReadOnlyList<DisassemblyEntry> Disassemble(ushort address, int count);

    /// <summary>True if execution is currently paused at a breakpoint.</summary>
    bool IsPaused { get; }
}
