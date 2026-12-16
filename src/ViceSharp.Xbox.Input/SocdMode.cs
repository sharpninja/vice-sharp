namespace ViceSharp.Xbox.Input;

/// <summary>
/// The SOCD (Simultaneous Opposing Cardinal Directions) resolution policy applied
/// after the D-pad is merged into a stick's direction mask.
/// </summary>
/// <remarks>
/// Only <see cref="Neutral"/> exists for now: when both directions of an opposing
/// pair (Up+Down or Left+Right) are set, both are cleared. This is the safe,
/// hardware-faithful choice for a C64 joystick, which can never express an
/// opposing pair.
/// </remarks>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-GAMEPAD-006/ac-01. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public enum SocdMode
{
    /// <summary>Both directions of an opposing pair clear to neither.</summary>
    Neutral,
}

