using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.IEC;

namespace ViceSharp.Core;

/// <summary>
/// C64 CIA2-facing interface electronics for the user-port and IEC bus.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed class C64Cia2InterfaceDevice : IDevice
{
    public DeviceId Id => new(0x6402);
    public string Name => "C64 CIA2 Interface";

    /// <summary>2026-11-27, ac-native-userport-selection. Own the same gate used by CIA2 pin callbacks.</summary>
    internal UserPortBinding UserPort { get; } = new();

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia2-fast-iec-loopback.
    /// Last inverted CIA2 port output on the no-drive callback. VICE initializes
    /// it independently of CIA register state and keeps it across CIA undump.
    /// </summary>
    internal byte FastIecHostOutput { get; set; } = 0xFF;

    /// <summary>
    /// 2026-11-27, ac-c64-native-cia2-fast-iec-loopback. Bind the pinned
    /// no-drive port feedback used when KERNAL traps decline a serial access.
    /// </summary>
    internal void ConnectFastIec(Mos6526 cia2)
    {
        var previousWrite = cia2.PortAOutputPublished;
        var previousInput = cia2.PortAInput;
        cia2.PortAOutputPublished = (pins, liveChange, update) =>
        {
            previousWrite?.Invoke(pins, liveChange, update);
            if (liveChange)
                FastIecHostOutput = (byte)~pins;
        };
        cia2.PortAInput = () =>
        {
            int local = (previousInput?.Invoke() ?? 0x3F) & 0x3F;
            return (byte)(local | ((FastIecHostOutput & 0x30) << 2));
        };
    }

    /// <summary>
    /// Connects the C64 CIA2 pins to the supplied bus endpoints.
    /// </summary>
    public void ConnectCia2(
        Mos6526 cia2,
        IBusEndpoint? userPort = null,
        IBusEndpoint? iec = null,
        Action? synchronizeIec = null) => ConnectCia2(cia2, userPort, iec, synchronizeIec, null);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec.
    /// Connect the C64 true-drive bus with source-clock timing for restored drive schedules.
    /// </summary>
    internal void ConnectRestorableTrueDrive(Mos6526 cia2, IBusEndpoint iec, SystemCoordinator coordinator) =>
        ConnectCia2(cia2, null, iec, coordinator.SynchronizePeripheralSystemsToHost, coordinator);

    /// <summary>Wire CIA2 output publication and reads to the configured board endpoints.</summary>
    private void ConnectCia2(Mos6526 cia2, IBusEndpoint? userPort, IBusEndpoint? iec,
        Action? synchronizeIec, SystemCoordinator? coordinator)
    {
        ArgumentNullException.ThrowIfNull(cia2);
        if (userPort is null && iec is null)
            throw new ArgumentException("At least one bus endpoint must be supplied.", nameof(userPort));
        if (userPort is not null)
            UserPort.ConnectEndpoint(userPort);

        // Chain with callbacks already set by the C64 builder, including VIC
        // bank selection on PA0/PA1 and profile-specific floating input masks.
        var prevPbOut = cia2.PortBOutputChanged;
        var prevPbIn = cia2.PortBInput;
        var prevPaOut = cia2.PortAOutputPublished;
        var prevPaIn = cia2.PortAInput;

        cia2.PortBOutputChanged = value =>
        {
            prevPbOut?.Invoke(value);
            if (userPort is not null)
                UserPort.WritePortB(value);
        };

        cia2.PortBInput = () =>
        {
            byte composed = prevPbIn?.Invoke() ?? 0xFF;
            if (userPort is not null)
                composed = UserPort.ReadPortB(composed);
            return composed;
        };

        // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-glue-bank-alarm.
        // Preserve the pin publication reason in the chained board callback.
        cia2.PortAOutputPublished = (value, liveChange, update) =>
        {
            prevPaOut?.Invoke(value, liveChange, update);
            if (userPort is not null)
                UserPort.WritePa2((value & 0x04) != 0);
            PublishIecPortA(cia2, iec, synchronizeIec, coordinator, value, liveChange);
        };

        cia2.PortAInput = () =>
        {
            byte composed = prevPaIn?.Invoke() ?? 0;
            return ReadIecPortA(iec, synchronizeIec, coordinator, composed);
        };
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001: retain synchronization before ordered ATN/CLK/DATA publication.</summary>
    private static void PublishIecPortA(Mos6526 cia2, IBusEndpoint? iec, Action? synchronizeIec,
        SystemCoordinator? coordinator, byte value, bool liveChange)
    {
        if (iec is null)
            return;
        byte pulls;
        if (coordinator?.HasRestoredPeripheralClocks == true)
        {
            if (liveChange)
                coordinator.SynchronizePeripheralSystemsForIec(write: true);
            pulls = value;
        }
        else
        {
            synchronizeIec?.Invoke();
            pulls = (byte)(cia2.PortAOutputLatch & cia2.PortADataDirection);
        }
        iec.Pull(IecInterSystemBus.Atn, low: (pulls & 0x08) != 0);
        iec.Pull(IecInterSystemBus.Clk, low: (pulls & 0x10) != 0);
        iec.Pull(IecInterSystemBus.Data, low: (pulls & 0x20) != 0);
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001: retain the prior input callback before synchronized CLK/DATA reads.</summary>
    private static byte ReadIecPortA(IBusEndpoint? iec, Action? synchronizeIec,
        SystemCoordinator? coordinator, byte composed)
    {
        if (iec is null)
            return composed;
        if (coordinator?.HasRestoredPeripheralClocks == true)
            coordinator.SynchronizePeripheralSystemsForIec(write: false);
        else
            synchronizeIec?.Invoke();
        composed &= 0x3F;
        if (iec.ReadLine(IecInterSystemBus.Clk))
            composed |= 0x40;
        if (iec.ReadLine(IecInterSystemBus.Data))
            composed |= 0x80;
        return composed;
    }

    public void Reset()
    {
    }
}
