namespace ViceSharp.Abstractions;

/// <summary>
/// Main-CPU resume/pipeline state exported by the native shim
/// (TR-LOCKSTEP-VSF-001): the x64sc in-flight context a .vsf carries beyond
/// the plain register file. Mirrors the native MAINCPU snapshot module
/// (last opcode info + BA-low stall flags), the C64MEM module's 6510
/// processor port (written data/dir plus effective read values selecting
/// ROM/IO banking), and the interrupt-status clocks.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IViceNative.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly struct NativeCpuPipelineState
{
    /// <summary>Native master clock (maincpu_clk) at export.</summary>
    public ulong Clk { get; init; }

    /// <summary>MAINCPU module last_opcode_info (opcode + IRQ delay/enable flags).</summary>
    public uint LastOpcodeInfo { get; init; }

    /// <summary>MAINCPU module maincpu_ba_low_flags (pending BA-low stall sources).</summary>
    public uint BaLowFlags { get; init; }

    /// <summary>6510 processor port data register ($01 written value).</summary>
    public byte PportData { get; init; }

    /// <summary>6510 processor port direction register ($00 written value).</summary>
    public byte PportDir { get; init; }

    /// <summary>Effective $01 read value (pull-ups applied); selects ROM/IO banking.</summary>
    public byte PportDataRead { get; init; }

    /// <summary>Effective $00 read value.</summary>
    public byte PportDirRead { get; init; }

    /// <summary>Pending interrupt mask (IK_* bits) from the interrupt status.</summary>
    public uint GlobalPendingInt { get; init; }

    /// <summary>Clock of the last IRQ line change.</summary>
    public ulong IrqClk { get; init; }

    /// <summary>Clock of the last NMI line change.</summary>
    public ulong NmiClk { get; init; }

    /// <summary>IRQ acknowledge-delay cycle counter.</summary>
    public ulong IrqDelayCycles { get; init; }

    /// <summary>NMI acknowledge-delay cycle counter.</summary>
    public ulong NmiDelayCycles { get; init; }
}
