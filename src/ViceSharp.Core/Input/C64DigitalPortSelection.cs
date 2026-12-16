using ViceSharp.Abstractions;

namespace ViceSharp.Core.Input;

/// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-joyport-selectors.
/// The digital device selection for each physical C64 control port.
/// </summary>
internal readonly record struct C64DigitalPortSelection(bool Port1Connected, bool Port2Connected);
