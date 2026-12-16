using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.IEC;

namespace ViceSharp.Core;

/// <summary>
/// 1541 serial IEC interface electronics connected to VIA1.
/// </summary>
public sealed class C1541IecInterfaceDevice : IDevice
{
    private byte _addressBits;
    private byte _portBOutput;
    private int _deviceNumber;
    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore. The wired endpoint for live and saved outputs.</summary>
    private IBusEndpoint? _iecEndpoint;

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore. Whether the drive has a wired IEC endpoint.</summary>
    internal bool IsConnected => _iecEndpoint is not null;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-iec-ownership-rollback. Preserve address and ATNA/CLK/DATA latches.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Checkpoint(int DeviceNumber, byte PortBOutput);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-iec-ownership-rollback. Read the IEC glue state without driving the bus.</summary>
    internal Checkpoint CaptureCheckpoint() => new(DeviceNumber, _portBOutput);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-iec-ownership-rollback. Restore the latches before any later ATN transition.</summary>
    internal void RestoreCheckpoint(Checkpoint state)
    {
        DeviceNumber = state.DeviceNumber;
        _portBOutput = state.PortBOutput;
    }

    public C1541IecInterfaceDevice(int deviceNumber = 8)
    {
        DeviceNumber = deviceNumber; // validates + computes the address jumper bits
    }

    public DeviceId Id => new(0x1400);
    public string Name => $"1541 IEC Interface #{DeviceNumber}";

    /// <summary>
    /// The drive's IEC device number (8..11). Settable at runtime to renumber a live drive:
    /// the setter recomputes the VIA1 PortB device-address jumper bits (bits 5-6) that the 1541
    /// DOS reads to decide which TALK/LISTEN addresses it answers, so a renumber takes effect
    /// without rebuilding the drive (the DOS re-reads the bits on its next ATN turnaround/reset).
    /// </summary>
    public int DeviceNumber
    {
        get => _deviceNumber;
        set
        {
            if (value is < 8 or > 11)
                throw new ArgumentOutOfRangeException(nameof(value), "Device number must be 8..11.");

            _deviceNumber = value;
            _addressBits = (byte)(((value - 8) & 0x03) << 5);
        }
    }

    /// <summary>
    /// Connects this 1541 IEC interface to the drive's VIA1 and IEC endpoint.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore.
    /// Keep the endpoint available when restoring the saved VIA output without a register access.
    /// </summary>
    public void ConnectVia1(Via6522 via1, IBusEndpoint iec, IInterSystemBus? bus = null) =>
        ConnectVia1(via1, iec, bus, 0);

    /// <summary>2026-11-27, ac-vic20-true-drive-iec. Bind the board-defined VIA input pull-up bits.</summary>
    internal void ConnectVia1(Via6522 via1, IBusEndpoint iec, IInterSystemBus? bus, byte portBPullUps)
    {
        ArgumentNullException.ThrowIfNull(via1);
        ArgumentNullException.ThrowIfNull(iec);
        _iecEndpoint = iec;

        var prevPbOut = via1.PortBOutputChanged;
        var prevPbIn = via1.PortBInput;

        via1.PortBOutputChanged = value =>
        {
            prevPbOut?.Invoke(value);
            PublishPortB(iec, value);
        };

        via1.PortBInput = () =>
        {
            byte composed = (byte)((prevPbIn?.Invoke() ?? 0) | portBPullUps);
            if (!iec.ReadLine(IecInterSystemBus.Data))
                composed |= 0x01;
            if (!iec.ReadLine(IecInterSystemBus.Clk))
                composed |= 0x04;
            if (!iec.ReadLine(IecInterSystemBus.Atn))
                composed |= 0x80;
            composed |= _addressBits;
            return composed;
        };

        if (bus is not null)
        {
            bus.LineChanged += (_, e) =>
            {
                if (!string.Equals(e.Signal, IecInterSystemBus.Atn, StringComparison.Ordinal))
                    return;

                via1.TriggerCa1(rising: !e.NewState);
                UpdateIecOutputs(iec);
            };
        }
    }

    public void Reset()
    {
        _portBOutput = 0;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore.
    /// Restore the drive output using the host's already installed ATN level.
    /// </summary>
    internal void RestoreNativePortB(byte output) =>
        PublishPortB(_iecEndpoint ?? throw new InvalidOperationException("The drive has no IEC endpoint."), output);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore. Drive CLK and DATA from the effective VIA byte.</summary>
    private void PublishPortB(IBusEndpoint endpoint, byte value)
    {
        _portBOutput = value;
        UpdateIecOutputs(endpoint);
        endpoint.Pull(IecInterSystemBus.Clk, low: (value & 0x08) != 0);
    }

    private void UpdateIecOutputs(IBusEndpoint iec)
    {
        var dataOut = (_portBOutput & 0x02) != 0;
        var atna = (_portBOutput & 0x10) != 0;
        var atnActive = !iec.ReadLine(IecInterSystemBus.Atn);
        iec.Pull(IecInterSystemBus.Data, low: dataOut || atna != atnActive);
    }
}
