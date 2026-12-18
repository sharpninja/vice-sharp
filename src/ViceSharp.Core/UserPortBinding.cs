using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.IEC;

namespace ViceSharp.Core;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-native-userport-selection.
/// Gate the board's user-port connection independently of the device ID.
/// </summary>
internal sealed class UserPortBinding : IDevice
{
    private IBusEndpoint? _endpoint;

    /// <inheritdoc />
    public DeviceId Id => new(0x0F01);

    /// <inheritdoc />
    public string Name => "User port";

    /// <summary>The stock live selected device and independent active byte.</summary>
    internal UserPortSelection Selection { get; private set; } = new(1, 0);

    /// <summary>Attach the endpoint already configured by the board or its topology.</summary>
    internal void ConnectEndpoint(IBusEndpoint endpoint) => _endpoint = endpoint;

    /// <summary>Wire the VIC-20's VIA1 output, input and PCR PA2 source.</summary>
    internal void ConnectVic20Via(Via6522 via)
    {
        var previousInput = via.PortBInput;
        via.PortBInput = () => ReadPortB(previousInput?.Invoke() ?? 0xFF);
        via.PortBOutputChanged += WritePortB;
        via.PeripheralControlWriting += pcr =>
        {
            if (pcr != via.Peek((ushort)(via.BaseAddress + 0x0C)))
                WritePa2((pcr & 0x20) != 0);
        };
    }

    /// <summary>Preserve the incoming board byte when the port is inactive.</summary>
    internal byte ReadPortB(byte original) =>
        Selection.Active != 0 && _endpoint is { } endpoint
            ? (byte)(original & UserPortInterSystemBus.ReadPortB(endpoint)) : original;

    /// <summary>Publish the effective PB output only while the port is active.</summary>
    internal void WritePortB(byte value)
    {
        if (Selection.Active != 0 && _endpoint is { } endpoint)
            UserPortInterSystemBus.WritePortB(endpoint, value);
    }

    /// <summary>Publish the board's PA2 signal only while the port is active.</summary>
    internal void WritePa2(bool high)
    {
        if (Selection.Active != 0)
            _endpoint?.Pull(UserPortInterSystemBus.Pa2, low: !high);
    }

    /// <summary>Validate the supported device before creating the deferred selector transfer.</summary>
    internal Action? Prepare(UserPortSelection? source)
    {
        if (source is not { } saved)
            return null;
        if (saved.Device != 0)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The selected USERPORT device has no managed state transfer.");
        return () => Selection = saved;
    }

    /// <summary>Capture the exact selected mode without touching any pins.</summary>
    internal Action CaptureRollback()
    {
        var saved = Selection;
        return () => Selection = saved;
    }

    /// <summary>Board reset leaves the port's configured mode attached.</summary>
    public void Reset() { }
}
