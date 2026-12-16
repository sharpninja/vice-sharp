namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record InputSettingsDto(
    string KeyboardMapId = "c64:gtk3_pos",
    InputPort PrimaryJoystickPort = InputPort.Joystick2,
    bool SwapJoystickPorts = false,
    string Mode = "keyboard-joystick");
