namespace ViceSharp.Xbox.Input;

/// <summary>
/// The per-stick hysteresis latch threaded through
/// <see cref="XboxJoystickMapper.Map"/>: the previous frame's raw
/// <see cref="StickConverter.ToDirectionMask"/> output for each analog stick,
/// carried prior-in / next-out so the mapper stays free of static state.
/// </summary>
/// <remarks>
/// The latch stores the <b>pre-SOCD, pre-D-pad</b> converter output for each stick
/// so per-stick hysteresis is preserved frame to frame; the D-pad merge and SOCD
/// pass are recomputed fresh on top of the raw stick masks every frame.
/// </remarks>
/// <param name="LeftStickBits">Prior raw direction mask from the left thumbstick.</param>
/// <param name="RightStickBits">Prior raw direction mask from the right thumbstick.</param>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-GAMEPAD-004/ac-01. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public readonly record struct MapperState(byte LeftStickBits, byte RightStickBits)
{
    /// <summary>
    /// The initial latch: both sticks centered (mask 0). Equal to <c>default</c>.
    /// </summary>
    public static MapperState Initial => default;
}

