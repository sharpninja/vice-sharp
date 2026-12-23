using ViceSharp.Abstractions;

namespace ViceSharp.Chips.IEC;

/// <summary>
/// MOS 6522 Versatile Interface Adapter (VIA). Bus-addressable, clocked,
/// IRQ-emitting. Supports the 16-register layout (Port A/B, DDR A/B, two
/// 16-bit timers, shift register, ACR, PCR, IFR, IER).
///
/// Machine-specific boards connect external pins through the Port A/B and
/// control-line callbacks; the VIA itself has no knowledge of that board
/// wiring.
///
/// Implementation scope: register R/W with mirroring, one-shot + continuous
/// Timer 1 + one-shot Timer 2 decrement, IFR/IER + IRQ assertion, port
/// input/output callbacks. Shift register modes, CB1/CB2 handshake, and
/// latched-input quirks land in later slices.
/// </summary>
public sealed partial class Via6522 : IClockedDevice, IAddressSpace, IInterruptSource
{
    private const ushort DefaultBaseAddress = 0x0000;
    private const ushort DefaultMirrorSize = 0x0010;

    private const byte IfrTimer1 = 0x40;
    private const byte IfrTimer2 = 0x20;
    private const byte IfrCb1 = 0x10;
    private const byte IfrCb2 = 0x08;
    private const byte IfrSr = 0x04;
    private const byte IfrCa1 = 0x02;
    private const byte IfrCa2 = 0x01;
    private const byte IfrAny = 0x80;

    private const byte PcrCa1ActiveEdgeMask = 0x01; // PCR bit 0: 1 = rising, 0 = falling
    private const byte PcrCa2ModeMask = 0x0E;       // PCR bits 3..1 select CA2 mode
    private const byte PcrCb1ActiveEdgeMask = 0x10; // PCR bit 4: 1 = rising, 0 = falling
    private const byte PcrCb2ModeMask = 0xE0;       // PCR bits 7..5 select CB2 mode

    // CA2 mode encodings (PCR bits 3..1 packed into 0..7). Match the CB2
    // encoding bit-for-bit; only the four landed modes are named here so
    // unused constants do not raise warnings.
    private const int Ca2ModeHandshakeOut = 0b100;
    private const int Ca2ModePulseOut = 0b101;
    private const int Ca2ModeManualLow = 0b110;
    private const int Ca2ModeManualHigh = 0b111;

    // CB2 mode encodings (PCR bits 7..5 packed into 0..7)
    private const int Cb2ModeInputNegEdge = 0b000;
    private const int Cb2ModeInputNegIndependent = 0b001;
    private const int Cb2ModeInputPosEdge = 0b010;
    private const int Cb2ModeInputPosIndependent = 0b011;
    private const int Cb2ModeHandshakeOut = 0b100;
    private const int Cb2ModePulseOut = 0b101;
    private const int Cb2ModeManualLow = 0b110;
    private const int Cb2ModeManualHigh = 0b111;

    private const byte AcrT1ContinuousMask = 0x40;
    private const byte AcrT1Pb7Mask = 0x80; // ACR bit 7: route T1 onto PB7
    private const byte AcrT2PulseCountMask = 0x20; // ACR bit 5: 0 = phi2 countdown, 1 = count PB6 negative edges
    private const byte AcrShiftModeMask = 0x1C; // bits 4..2 select shift mode
    private const byte Pb7Mask = 0x80;

    private readonly IBus _bus;
    private readonly IInterruptLine _irqLine;

    private byte _portAOutput;
    private byte _portBOutput;
    private byte _ddra;
    private byte _ddrb;
    // FR-VIA-003 ac-native-port-flag-acknowledge. The pinned build keeps the
    // serialized latch bytes but reads live pins with MYVIA_NEED_LATCHING disabled.
    private byte _inputLatchA;
    private byte _inputLatchB;

    private ushort _t1Counter;
    private ushort _t1Latch;
    private ushort _t2Counter;
    private bool _t1Running;
    /// <summary>
    /// 2026-11-27, FR-VIA-001 ac-t1-one-shot-keeps-counting.
    /// One-based count phase after the one-shot alarm, or zero before the alarm.
    /// </summary>
    private int _t1AfterAlarmPhase;
    private bool _t2Running;
    /// <summary>
    /// VICE continuous T1 period is (latch + 2): N..0 then one phi2 before
    /// reload. Free-run only; one-shot fires on the 0 sample.
    /// </summary>
    private bool _t1ZeroStatePending;
    /// <summary>
    /// Timer values visible to CPU bus access this phi2. VICE viacore reads T1/T2
    /// at <c>maincpu_clk</c> before CLK_INC advances rclk; Vic20 Phi2 ticks VIA
    /// before the CPU so post-Tick <see cref="_t1Counter"/> matches export peeks.
    /// Capture pre-Tick counters at the start of <see cref="Tick"/> and return
    /// them from <see cref="Read"/> (NTSC soft-BIT $9124 c=521027: LOAD $C0 V=1
    /// while end-of-cycle peek is $BF).
    /// </summary>
    private ushort _t1BusVisible;
    private ushort _t2BusVisible;

    private byte _sr;
    private byte _acr;
    private byte _pcr;
    private byte _ifr;
    private byte _ier;
    private bool _irqAsserted;

    // Shift register state. _srShiftCount tracks bits shifted in the current
    // 8-bit transfer; the SR IFR latches when it reaches 8. _srShifting is
    // armed by SR writes (out modes) and by entering an in mode; it auto-
    // disarms on IFR latch and re-arms on the next SR write / mode entry.
    private int _srShiftCount;
    private bool _srShifting;

    // Timer 1 PB7 output state. When ACR bit 7 = 1 the T1 underflow event is
    // routed onto PB7: ACR bit 6 = 1 (continuous) toggles _pb7TimerToggle on
    // every underflow (free-run square wave); ACR bit 6 = 0 (one-shot) drives
    // _pb7TimerToggle low on T1 start and high on the first underflow. The
    // bit overrides ORB bit 7 in port-B reads while DDRB bit 7 = 1.
    private bool _pb7TimerToggle;

    // CB2 pin state. PCR bits 7..5 select the output mode (manual low/high,
    // handshake, pulse) or one of four input edge-detect modes that latch
    // IFR bit 3 via TriggerCb2. Defaults to high so manual-high and unused
    // configurations idle at the inactive level.
    private bool _cb2State = true;

    // CA2 pin state. PCR bits 3..1 select the output mode (manual low/high,
    // handshake, pulse) or one of four input edge-detect modes that latch
    // IFR bit 0 via TriggerCa2. Defaults to high so manual-high and unused
    // configurations idle at the inactive level (symmetric with CB2).
    private bool _ca2State = true;

    // Remaining phi2 cycles before CA2/CB2 pulse-output (PCR mode 101) lines
    // return to the idle high level. The mode drives the corresponding pin
    // low for exactly one cycle on its trigger event (PA read for CA2, ORB
    // write for CB2). A non-zero counter is decremented in Tick(); when it
    // hits zero the line is restored to true.
    private int _ca2PulseRemaining;
    private int _cb2PulseRemaining;

    public Via6522(IBus bus, IInterruptLine irqLine)
    {
        _bus = bus;
        _irqLine = irqLine;
        Id = new DeviceId(0x1200);
        SourceId = Id;
        Name = "MOS 6522 VIA";
    }

    /// <inheritdoc />
    public DeviceId Id { get; init; }

    /// <inheritdoc />
    public string Name { get; init; }

    /// <inheritdoc />
    public DeviceId SourceId { get; init; }

    /// <summary>Base address of the owning board's VIA register window.</summary>
    public ushort BaseAddress { get; init; } = DefaultBaseAddress;

    /// <summary>Mirrored window size of the owning board's VIA register window.</summary>
    public ushort Size { get; init; } = DefaultMirrorSize;

    /// <inheritdoc />
    public uint ClockDivisor => 1;

    /// <inheritdoc />
    public ClockPhase Phase => ClockPhase.Phi2;

    /// <inheritdoc />
    public IReadOnlyList<IInterruptLine> ConnectedLines => new[] { _irqLine };

    /// <summary>Port A external input function.</summary>
    public Func<byte>? PortAInput { get; set; }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-true-drive-iec. Allow the board to
    /// synchronize an external device before a guest port read. Peeks observe only.
    /// </summary>
    internal Action? PortAReading { get; set; }

    /// <summary>
    /// 2026-12-19, TR-SYSTEM-CORE-001. Supply the board's interrupt source
    /// timestamp when the Timer 1 zero alarm fires.
    /// 2026-12-22, TEST-ARCH-CHIPGLUE-001. The board-specific criterion is
    /// documented at the clock binding. The reusable chip takes a callback.
    /// </summary>
    internal Func<long>? Timer1InterruptSourceClock { get; set; }

    /// <summary>Port B external input function.</summary>
    public Func<byte>? PortBInput { get; set; }

    /// <summary>Fires after Port A output bits change.</summary>
    public Action<byte>? PortAOutputChanged { get; set; }

    /// <summary>Read PRA combined with inverted DDRA for output callbacks.</summary>
    internal byte PublishedPortAPins => ComposePortPins(_portAOutput, _ddra);

    /// <summary>Fires after Port B output bits change.</summary>
    public Action<byte>? PortBOutputChanged { get; set; }

    /// <summary>
    /// Notify connected hardware of a mapped peripheral control write before committing the register.
    /// </summary>
    internal Action<byte>? PeripheralControlWriting { get; set; }

    /// <inheritdoc />
    /// <remarks>2026-12-19, ac-drive-rom-idle-trap. Start the alarm timeline with all five native alarms disabled.</remarks>
    public void Reset()
    {
        _portAOutput = 0;
        _portBOutput = 0;
        _ddra = 0;
        _ddrb = 0;
        _t1Counter = 0xFFFF;
        _t1Latch = 0xFFFF;
        _t2Counter = 0xFFFF;
        _t1BusVisible = 0xFFFF;
        _t2BusVisible = 0xFFFF;
        _t1Running = false;
        _t1AfterAlarmPhase = 0;
        _restoredTimers = TrackDriveIdleAlarms ? new RestoredTimers(0, 0, null, 0xFF,
            new RestoredTimer2(0, null, null, 0xFF, 0xFF, false, false),
            new RestoredShift(16, null, null, true, true, true)) : null;
        _restoredBusOpen = false;
        _t2Running = false;
        _t1ZeroStatePending = false;
        _sr = 0;
        _acr = 0;
        _pcr = 0;
        _ifr = 0;
        _ier = 0;
        _srShiftCount = 0;
        _srShifting = false;
        _pb7TimerToggle = false;
        _cb2State = true;
        _ca2State = true;
        _ca2PulseRemaining = 0;
        _cb2PulseRemaining = 0;
        if (_irqAsserted)
        {
            _irqLine.Release(this);
            _irqAsserted = false;
        }
    }

    /// <inheritdoc />
    public bool HandlesAddress(ushort address)
        => address >= BaseAddress && address < (ushort)(BaseAddress + Size);

    /// <inheritdoc />
    public byte Read(ushort address)
    {
        var reg = (byte)((address - BaseAddress) & 0x0F);
        switch (reg)
        {
            case 0x00: // ORB / IRB
                {
                    AcknowledgePortB();
                    var input = PortBInput?.Invoke() ?? 0xFF;
                    return ComposePortBRead(input);
                }
            case 0x01: // ORA / IRA - clears CA1/CA2 in IFR
                return CompleteReadPhase28();
            case 0x02: return _ddrb;
            case 0x03: return _ddra;
            case 0x04: // T1C-L: read low + clear T1 flag
                _ifr &= unchecked((byte)~IfrTimer1);
                RefreshIrq();
                // Pre-Tick bus-visible (VICE LOAD at maincpu_clk before CLK_INC).
                return (byte)(_t1BusVisible & 0xFF);
            case 0x05: return (byte)(_t1BusVisible >> 8);
            case 0x06: return (byte)(_t1Latch & 0xFF);
            case 0x07: return (byte)(_t1Latch >> 8);
            case 0x08: // T2C-L: read low + clear T2 flag
                _ifr &= unchecked((byte)~IfrTimer2);
                RefreshIrq();
                return (byte)(ReadTimer2BusCounter() & 0xFF);
            case 0x09: return (byte)(ReadTimer2BusCounter() >> 8);
            case 0x0A:
                // Reading SR clears the SR IFR flag and rearms an 8-bit shift
                // transfer for the active mode (common 6522 idiom for chained
                // shift-in operations).
                _ifr &= unchecked((byte)~IfrSr);
                RefreshIrq();
                if (_restoredTimers.HasValue)
                    RearmRestoredShift();
                else
                {
                    _srShiftCount = 0;
                    _srShifting = GetShiftMode() != 0;
                }
                return _sr;
            case 0x0B: return _acr;
            case 0x0C: return _pcr;
            case 0x0D: return _ifr;
            case 0x0E: return (byte)(_ier | 0x80);
            case 0x0F: // ORA no-handshake
                {
                    PortAReading?.Invoke();
                    var input = PortAInput?.Invoke() ?? 0xFF;
                    return (byte)((_portAOutput & _ddra) | (input & (byte)~_ddra));
                }
            default: return 0;
        }
    }

    /// <inheritdoc />
    public void Write(ushort address, byte value)
    {
        var reg = (byte)((address - BaseAddress) & 0x0F);
        switch (reg)
        {
            case 0x00:
                ApplyWritePhase8(ref @value);
                break;
            case 0x01:
                AcknowledgePortA();
                _portAOutput = value;
                PortAOutputChanged?.Invoke(ComposePortPins(_portAOutput, _ddra));
                break;
            case 0x02:
                _ddrb = value;
                PortBOutputChanged?.Invoke(ComposePortPins(_portBOutput, _ddrb));
                break;
            case 0x03:
                _ddra = value;
                PortAOutputChanged?.Invoke(ComposePortPins(_portAOutput, _ddra));
                break;
            case 0x04:
                SetTimer1Latch((ushort)((_t1Latch & 0xFF00) | value));
                break;
            case 0x05:
                ApplyWritePhase7(ref @value);
                break;
            case 0x06:
                SetTimer1Latch((ushort)((_t1Latch & 0xFF00) | value));
                break;
            case 0x07:
                SetTimer1Latch((ushort)((value << 8) | (_t1Latch & 0x00FF)));
                _ifr &= unchecked((byte)~IfrTimer1);
                RefreshIrq();
                break;
            case 0x08:
                WriteTimer2Low(value);
                break;
            case 0x09:
                WriteTimer2High(value);
                break;
            case 0x0A:
                WriteShiftRegister(value);
                break;
            case 0x0B:
                ApplyWritePhase11(ref @value);
                break;
            case 0x0C:
                // The board observes the write at the source clock before the PCR is replaced.
                ApplyWritePhase4(ref @value);
                break;
            case 0x0D:
            case 0x0E:
                WriteInterruptRegister(reg, value);
                break;
            case 0x0F:
                _portAOutput = value;
                // Viacore publishes the same effective pins via either PRA address.
                PortAOutputChanged?.Invoke(PublishedPortAPins);
                break;
        }
    }

    /// <summary>Reload Timer 2, start counting, and acknowledge its IRQ in the existing order.</summary>
    /// <remarks>2026-12-12, FR-VIA-001/ac-08 and ac-t2-native-cascaded-underflow: retain live and restored high-byte start behavior.</remarks>
    /// <param name="value">Timer 2 high byte from the guest store.</param>
    private void WriteTimer2High(byte value)
    {
        _t2Counter = (ushort)((value << 8) | (_restoredTimers?.Timer2LatchLow ?? (byte)_t2Counter));
        _t2BusVisible = _t2Counter;
        _t2Running = true;
        ReloadRestoredTimer2(value);
        _ifr &= unchecked((byte)~IfrTimer2);
        RefreshIrq();
    }

    /// <summary>Apply the distinct IFR acknowledgement or IER set/clear operation.</summary>
    /// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001/ac-04: factor existing interrupt state updates without changing IRQ refresh order.</remarks>
    /// <param name="register">Original IFR or IER register number, respectively $0D or $0E.</param>
    /// <param name="value">Original guest byte containing flag bits and the IER set/clear selector.</param>
    private void WriteInterruptRegister(byte register, byte value)
    {
        if (register == 0x0D)
        {
            if ((value & IfrAny) == 0)
            {
                _ifr &= (byte)~(value & 0x7F);
                RefreshIrq();
            }
            return;
        }
        if ((value & IfrAny) != 0)
            _ier |= (byte)(value & 0x7F);
        else
            _ier &= (byte)~(value & 0x7F);
        RefreshIrq();
    }

    /// <summary>Write the restored low latch or live Timer 2 counter through the existing path.</summary>
    /// <remarks>2026-12-12, FR-VIA-001/ac-t2-native-cascaded-underflow: retain independent restored latch and bus-visible counter state.</remarks>
    /// <param name="value">Timer 2 low byte from the guest store.</param>
    private void WriteTimer2Low(byte value)
    {
        if (_restoredTimers is { } timers)
        {
            _restoredTimers = timers with { Timer2LatchLow = value };
            return;
        }
        _t2Counter = (ushort)((_t2Counter & 0xFF00) | value);
        _t2BusVisible = _t2Counter;
    }

    /// <summary>Store a shift byte, rearm the current mode, and acknowledge the prior shift interrupt.</summary>
    /// <remarks>2026-12-12, FR-VIA-002/ac-01 and ac-native-shift-half-phase: preserve the existing live/restored rearm and IRQ order.</remarks>
    /// <param name="value">New shift-register byte.</param>
    private void WriteShiftRegister(byte value)
    {
        _sr = value;
        // Active phi2 modes begin the fresh eight-bit transfer on the next Tick.
        if (_restoredTimers.HasValue)
            RearmRestoredShift();
        else
        {
            _srShiftCount = 0;
            _srShifting = GetShiftMode() != 0;
        }
        _ifr &= unchecked((byte)~IfrSr);
        RefreshIrq();
    }

    /// <summary>2026-11-27, FR-VIA-003 ac-native-port-flag-acknowledge. ORA leaves independently latched CA2 pending.</summary>
    private void AcknowledgePortA()
    {
        var acknowledged = IfrCa1 | ((_pcr & 0x0A) == 0x02 ? 0 : IfrCa2);
        _ifr = (byte)(_ifr & ~acknowledged);
        RefreshIrq();
    }

    /// <summary>2026-11-27, FR-VIA-003 ac-native-port-flag-acknowledge. ORB leaves independently latched CB2 pending.</summary>
    private void AcknowledgePortB()
    {
        var acknowledged = IfrCb1 | ((_pcr & 0xA0) == 0x20 ? 0 : IfrCb2);
        _ifr = (byte)(_ifr & ~acknowledged);
        RefreshIrq();
    }

    /// <inheritdoc />
    public byte Peek(ushort address)
    {
        var reg = (byte)((address - BaseAddress) & 0x0F);
        return reg switch
        {
            0x00 => ComposePortBRead(PortBInput?.Invoke() ?? 0xFF),
            0x01 => (byte)((_portAOutput & _ddra) | ((PortAInput?.Invoke() ?? 0xFF) & (byte)~_ddra)),
            0x02 => _ddrb,
            0x03 => _ddra,
            0x04 => (byte)(_t1Counter & 0xFF),
            0x05 => (byte)(_t1Counter >> 8),
            0x06 => (byte)(_t1Latch & 0xFF),
            0x07 => (byte)(_t1Latch >> 8),
            0x08 => (byte)(_t2Counter & 0xFF),
            0x09 => (byte)(_t2Counter >> 8),
            0x0A => _sr,
            0x0B => _acr,
            0x0C => _pcr,
            0x0D => _ifr,
            0x0E => (byte)(_ier | 0x80),
            0x0F => (byte)((_portAOutput & _ddra) | ((PortAInput?.Invoke() ?? 0xFF) & (byte)~_ddra)),
            _ => 0,
        };
    }

    /// <summary>2026-12-19, ac-jam-host-action. Sample both counters without clocking the VIA before a selectable drive fetch.</summary>
    internal void CaptureBusVisibleCounters()
    {
        // Snapshot pre-advance counters for CPU Read this phi2 (VICE access at
        // maincpu_clk before CLK_INC). Peek keeps post-Tick counters so end-of-
        // cycle dumps match native export after maincpu_clk++.
        _t1BusVisible = _t1Counter;
        _t2BusVisible = _t2Counter;
    }

    /// <inheritdoc />
    public void Tick()
    {
        CaptureBusVisibleCounters();
        // CA2/CB2 pulse-output mode 101: each non-zero counter represents one
        // remaining phi2 cycle that the corresponding line must stay low. The
        // trigger (ORA read for CA2, ORB write for CB2) sets the counter to 1
        // and the state to false; this Tick restores the line to high when
        // the counter reaches zero. Pulse mode without a trigger leaves the
        // counter at zero, so the line idles high - matching the 6522 spec.
        if (_ca2PulseRemaining > 0)
        {
            _ca2PulseRemaining--;
            if (_ca2PulseRemaining == 0)
                _ca2State = true;
        }
        ApplyTickPhase36();

        if (_restoredTimers is null)
            TickShiftRegister();
    }

    /// <summary>
    /// 2026-11-27, FR-VIA-001 ac-t1-one-shot-keeps-counting.
    /// Drop the one-shot alarm at zero and retain the separate counter phase.
    /// </summary>
    private void DisarmTimer1Alarm()
    {
        _t1Running = false;
        _t1AfterAlarmPhase = _t1Latch + 1;
    }

    /// <summary>
    /// Simulates an edge transition on the PB6 input pin. In T2 pulse-count
    /// mode (ACR bit 5 = 1) each negative (high-to-low) transition decrements
    /// the T2 counter; underflow latches IFR bit 5 and (gated by IER bit 5)
    /// asserts the IRQ output. Positive transitions and calls made while
    /// ACR bit 5 = 0 (phi2 countdown mode) are ignored: the 6522 spec gates
    /// PB6 counting exclusively on falling edges in pulse-count mode.
    /// </summary>
    /// <param name="rising">True for a low-to-high transition; false for high-to-low.</param>
    public void TriggerPb6(bool rising)
    {
        // Only negative edges count, and only while pulse-count mode is armed.
        if (rising || (_acr & AcrT2PulseCountMask) == 0)
            return;
        if (_t2Counter == 0)
        {
            _t2Counter = 0xFFFF;
            _ifr |= IfrTimer2;
            RefreshIrq();
        }
        else
        {
            _t2Counter--;
        }
        PreserveRestoredTimer2Pulse();
    }

    /// <summary>
    /// Simulates an edge transition on the CA1 input pin. The configured
    /// active edge (PCR bit 0: 1 = rising, 0 = falling) gates whether the
    /// transition latches IFR bit 1; IER bit 1 then gates the IRQ output.
    /// When CA2 is in handshake output mode (PCR bits 3..1 = 100) an active
    /// CA1 edge also restores CA2 to high, completing the read handshake.
    /// </summary>
    /// <param name="rising">True for a low-to-high transition; false for high-to-low.</param>
    public void TriggerCa1(bool rising)
    {
        var activeEdgeIsRising = (_pcr & PcrCa1ActiveEdgeMask) != 0;
        if (rising == activeEdgeIsRising)
        {
            _ifr |= IfrCa1;
            RefreshIrq();
            if (GetCa2Mode() == Ca2ModeHandshakeOut)
                _ca2State = true;
        }
    }

    /// <summary>
    /// Simulates an edge transition on the CB1 input pin. The configured
    /// active edge (PCR bit 4: 1 = rising, 0 = falling) gates whether the
    /// transition latches IFR bit 4; IER bit 4 then gates the IRQ output.
    /// When CB2 is in handshake output mode (PCR bits 7..5 = 100) an active
    /// CB1 edge also restores CB2 to high, completing the write handshake.
    /// </summary>
    /// <param name="rising">True for a low-to-high transition; false for high-to-low.</param>
    public void TriggerCb1(bool rising)
    {
        UpdateRestoredCb1Input(rising);
        var activeEdgeIsRising = (_pcr & PcrCb1ActiveEdgeMask) != 0;
        if (rising == activeEdgeIsRising)
        {
            _ifr |= IfrCb1;
            RefreshIrq();
            if (GetCb2Mode() == Cb2ModeHandshakeOut)
                _cb2State = true;
        }
    }

    /// <summary>
    /// Simulates an edge transition on the CB2 input pin. Only valid for CB2
    /// input modes (PCR bits 7..5 in 000..011). The configured edge direction
    /// (PCR bit 5: 1 = rising, 0 = falling) gates whether the transition
    /// latches IFR bit 3; IER bit 3 then gates the IRQ output. Output modes
    /// ignore the call (the pin is driven by the VIA in those cases).
    /// </summary>
    /// <param name="rising">True for a low-to-high transition; false for high-to-low.</param>
    public void TriggerCb2(bool rising)
    {
        var mode = GetCb2Mode();
        // Output modes (100..111) ignore externally-driven edges.
        if (_restoredTimers.HasValue ? !UpdateRestoredCb2Input(rising) : mode >= Cb2ModeHandshakeOut)
            return;
        // Edge direction for input modes is encoded in PCR bit 6 (mode bit 1):
        // 0 = negative/falling active (modes 000/001), 1 = positive/rising
        // active (modes 010/011). Mode bit 0 (PCR bit 5) selects
        // active-vs-independent latching, which we treat uniformly here.
        var activeEdgeIsRising = (mode & 0b010) != 0;
        if (rising == activeEdgeIsRising)
        {
            _ifr |= IfrCb2;
            RefreshIrq();
        }
    }

    /// <summary>
    /// Current CB2 pin level. In output modes this reflects the VIA-driven
    /// state (manual low/high, handshake idle/asserted, pulse). In input
    /// modes it is unaffected by TriggerCb2 (which only latches IFR) and
    /// retains whatever level was last applied by a prior output mode.
    /// </summary>
    public bool Cb2State => _cb2State;

    /// <summary>
    /// Simulates an edge transition on the CA2 input pin. Only valid for CA2
    /// input modes (PCR bits 3..1 in 000..011). The configured edge direction
    /// (PCR bit 2: 1 = rising, 0 = falling) gates whether the transition
    /// latches IFR bit 0; IER bit 0 then gates the IRQ output. Output modes
    /// ignore the call (the pin is driven by the VIA in those cases).
    /// </summary>
    /// <param name="rising">True for a low-to-high transition; false for high-to-low.</param>
    public void TriggerCa2(bool rising)
    {
        var mode = GetCa2Mode();
        // Output modes (100..111) ignore externally-driven edges.
        if (mode >= Ca2ModeHandshakeOut)
            return;
        // Edge direction for input modes is encoded in PCR bit 2 (mode bit 1):
        // 0 = negative/falling active (modes 000/001), 1 = positive/rising
        // active (modes 010/011). Mode bit 0 (PCR bit 1) selects
        // active-vs-independent latching, which we treat uniformly here.
        var activeEdgeIsRising = (mode & 0b010) != 0;
        if (rising == activeEdgeIsRising)
        {
            _ifr |= IfrCa2;
            RefreshIrq();
        }
    }

    /// <summary>
    /// Current CA2 pin level. In output modes this reflects the VIA-driven
    /// state (manual low/high, handshake idle/asserted, pulse). In input
    /// modes it is unaffected by TriggerCa2 (which only latches IFR) and
    /// retains whatever level was last applied by a prior output mode.
    /// </summary>
    public bool Ca2State => _ca2State;

    /// <summary>
    /// Returns the active CB2 mode from PCR bits 7..5, packed as values 0..7.
    /// </summary>
    private int GetCb2Mode() => (_pcr & PcrCb2ModeMask) >> 5;

    /// <summary>
    /// Returns the active CA2 mode from PCR bits 3..1, packed as values 0..7.
    /// </summary>
    private int GetCa2Mode() => (_pcr & PcrCa2ModeMask) >> 1;

    /// <summary>
    /// Returns the active ACR shift-register mode (ACR bits 4..2 packed into
    /// values 0..7).
    /// </summary>
    private int GetShiftMode() => (_acr & AcrShiftModeMask) >> 2;

    /// <summary>
    /// Composes the port-B read value from output latch, DDR, and external
    /// input pins. When ACR bit 7 = 1 routes T1 onto PB7 and DDRB bit 7 = 1
    /// selects PB7 as an output, the timer-driven _pb7TimerToggle replaces
    /// the ORB bit 7 contribution; other bits follow the standard rule
    /// (output bits from ORB, input bits from the external input function).
    /// </summary>
    private byte ComposePortBRead(byte input)
    {
        var outputBits = (byte)(_portBOutput & _ddrb);
        var inputBits = (byte)(input & (byte)~_ddrb);
        var combined = (byte)(outputBits | inputBits);
        if ((_acr & AcrT1Pb7Mask) != 0 && (_ddrb & Pb7Mask) != 0)
        {
            combined = (byte)(combined & unchecked((byte)~Pb7Mask));
            if (_pb7TimerToggle)
                combined |= Pb7Mask;
        }
        return combined;
    }

    private static byte ComposePortPins(byte outputLatch, byte dataDirection)
    {
        return (byte)(outputLatch | ~dataDirection);
    }

    /// <summary>
    /// Advances the shift register one phi2 cycle. Implemented modes:
    /// - 010 (shift in under phi2): clocks one bit from CB2 (defaults to 0
    ///   while CB2 plumbing is pending) into the LSB of SR.
    /// - 110 (shift out under phi2): rotates SR left, emitting MSB to CB2
    ///   (sink TBD); the bit also feeds back into the LSB so the byte
    ///   survives 8 shifts (matches NMOS 6522 wrap-around behaviour).
    /// After 8 shifts the SR IFR bit latches and shifting halts until SR is
    /// re-armed via $0A write/read or an ACR mode change.
    ///
    /// Modes 001, 011, 100, 101, 111 (T2- and CB1-clocked) are stubs: they
    /// require T2 underflow events and CB1 pin plumbing that are not yet
    /// implemented. They currently behave as if the shift clock never ticks,
    /// matching a powered-on chip with no external CB1 stimulus.
    /// </summary>
    private void TickShiftRegister()
    {
        if (!_srShifting)
        {
            return;
        }

        var mode = GetShiftMode();
        switch (mode)
        {
            case 0b010: // shift in under phi2
                {
                    // CB2 not yet plumbed - sample 0 as a safe default. Real
                    // CB2 input lands when board-specific pin wiring supplies it.
                    var incoming = 0;
                    _sr = (byte)(((_sr << 1) | (incoming & 0x01)) & 0xFF);
                    AdvanceShiftCount();
                    break;
                }
            case 0b110: // shift out under phi2
                {
                    // Emit MSB to CB2 (sink TBD) and rotate it back into the
                    // LSB so the source byte survives an 8-bit transfer.
                    var msb = (byte)((_sr >> 7) & 0x01);
                    _sr = (byte)(((_sr << 1) | msb) & 0xFF);
                    AdvanceShiftCount();
                    break;
                }
            default:
                // Modes 001 / 011 / 100 / 101 / 111: T2- and CB1-clocked
                // transfers. Stubbed pending T2 underflow event hookup and
                // CB1 pin plumbing - see class summary for scope.
                break;
        }
    }

    private void AdvanceShiftCount()
    {
        _srShiftCount++;
        if (_srShiftCount >= 8)
        {
            _ifr |= IfrSr;
            _srShifting = false;
            _srShiftCount = 0;
            RefreshIrq();
        }
    }

    /// <summary>2026-11-27, FR-VIA-001 ac-t2-native-cascaded-underflow. Keep the actual source stamp when an alarm supplies it.</summary>
    private void RefreshIrq(long? sourceClock = null)
    {
        var pending = (byte)(_ifr & _ier & 0x7F);
        var shouldAssert = pending != 0;
        if (shouldAssert)
            _ifr |= IfrAny;
        else
            _ifr &= unchecked((byte)~IfrAny);

        if (shouldAssert && !_irqAsserted)
        {
            if (sourceClock is { } clock)
                _irqLine.Assert(this, clock);
            else
                _irqLine.Assert(this);
            _irqAsserted = true;
        }
        else if (!shouldAssert && _irqAsserted)
        {
            if (sourceClock is { } clock)
                _irqLine.Release(this, clock);
            else
                _irqLine.Release(this);
            _irqAsserted = false;
        }
    }


    /// <summary>2026-12-12, FR-VIC-010: preserve the ordered Write operations and their original early-return boundary.</summary>
    private void ApplyWritePhase4(ref byte @value)
    {
        PeripheralControlWriting?.Invoke(value);
                _pcr = value;
                // Apply CB2 output modes immediately on PCR change. Manual
                // low/high latch the pin to a static level; handshake and
                // pulse output modes idle the pin high until the next ORB
                // write (or external CB1 stimulus) drives the handshake.
                // Input modes leave _cb2State untouched so any prior level
                // persists until a TriggerCb2 edge arrives.
                switch (GetCb2Mode())
                {
                    case Cb2ModeManualLow:
                        _cb2State = false;
                        break;
                    case Cb2ModeManualHigh:
                        _cb2State = true;
                        break;
                    case Cb2ModeHandshakeOut:
                    case Cb2ModePulseOut:
                        _cb2State = true; // idle high until ORB write triggers the handshake
                        break;
                }
                // Apply CA2 output modes on the same PCR write (bits 3..1).
                // Mirrors the CB2 handling: manual low/high latch directly,
                // handshake / pulse idle high until an ORA read drives the
                // handshake, and input modes leave _ca2State alone.
                switch (GetCa2Mode())
                {
                    case Ca2ModeManualLow:
                        _ca2State = false;
                        break;
                    case Ca2ModeManualHigh:
                        _ca2State = true;
                        break;
                    case Ca2ModeHandshakeOut:
                    case Ca2ModePulseOut:
                        _ca2State = true; // idle high until ORA read triggers the handshake
                        break;
                }
    }


    /// <summary>2026-12-12, FR-VIC-010: preserve the ordered Write operations and their original early-return boundary.</summary>
    private void ApplyWritePhase7(ref byte @value)
    {
        _t1Latch = (ushort)((value << 8) | (_t1Latch & 0x00FF));
                _t1Counter = _t1Latch;
                // Same-cycle CPU read after T1H write sees the loaded value
                // (VICE store at current rclk; no CLK_INC between write and a
                // following read in the same instruction is rare, but bus
                // visible must track the write).
                _t1BusVisible = _t1Latch;
                _t1Running = true;
                _t1AfterAlarmPhase = 0;
                _t1ZeroStatePending = false;
                // PB7 timer mode init: ACR bit 7 = 1 + bit 6 = 0 (one-shot)
                // drives PB7 low at T1 start; the bit returns high on the
                // first underflow. Continuous mode leaves the toggle state
                // alone (it free-runs from prior underflows).
                if ((_acr & AcrT1Pb7Mask) != 0 && (_acr & AcrT1ContinuousMask) == 0)
                    _pb7TimerToggle = false;
                ReloadRestoredTimer1();
                _ifr &= unchecked((byte)~IfrTimer1);
                RefreshIrq();
    }


    /// <summary>2026-12-12, FR-VIC-010: preserve the ordered Write operations and their original early-return boundary.</summary>
    private void ApplyWritePhase8(ref byte @value)
    {
        AcknowledgePortB();
                _portBOutput = value;
                PortBOutputChanged?.Invoke(ComposePortPins(_portBOutput, _ddrb));
                // Handshake output mode (PCR bits 7..5 = 100): an ORB write
                // drives CB2 low; the line stays low until the next CB1
                // active edge restores it. This is the canonical 6522 write-
                // handshake protocol used by boards that wire CB1/CB2.
                if (GetCb2Mode() == Cb2ModeHandshakeOut)
                    _cb2State = false;
                // Pulse output mode (PCR bits 7..5 = 101): an ORB write
                // drives CB2 low for exactly one phi2 cycle. The pulse
                // counter is decremented in Tick(); when it hits zero the
                // line is automatically restored high.
                else if (GetCb2Mode() == Cb2ModePulseOut)
                {
                    _cb2State = false;
                    _cb2PulseRemaining = 1;
                }
    }


    /// <summary>2026-12-12, FR-VIC-010: preserve the ordered Write operations and their original early-return boundary.</summary>
    private void ApplyWritePhase11(ref byte @value)
    {
        {
                    var prevMode = GetShiftMode();
                    if (_restoredTimers.HasValue && ((_acr ^ value) & value & AcrT1Pb7Mask) != 0)
                        _pb7TimerToggle = true;
                    SwitchRestoredTimer2Clock(value);
                    ConfigureRestoredShift(value);
                    _acr = value;
                    var newMode = GetShiftMode();
                    if (_restoredTimers is null && newMode != prevMode)
                    {
                        // Mode change rearms the shift state machine for the
                        // new direction (or disables it for mode 000).
                        _srShiftCount = 0;
                        _srShifting = newMode != 0;
                    }
                }
    }


    /// <summary>2026-12-12, FR-VIC-010: preserve the ordered Tick operations and their original early-return boundary.</summary>
    private void ApplyTickPhase12()
    {
        var t1Continuous = (_acr & AcrT1ContinuousMask) != 0;
            if (_t1ZeroStatePending)
            {
                _t1ZeroStatePending = false;
                _ifr |= IfrTimer1;
                RefreshIrq(Timer1InterruptSourceClock?.Invoke());
                if ((_acr & AcrT1Pb7Mask) != 0)
                {
                    if (t1Continuous)
                        _pb7TimerToggle = !_pb7TimerToggle;
                    else
                        _pb7TimerToggle = true;
                }
                if (t1Continuous)
                    _t1Counter = _t1Latch;
                else
                    DisarmTimer1Alarm();
            }
            else if (_t1Counter == 0)
            {
                if (t1Continuous)
                {
                    // Free-run: hold 0 for one phi2, fire+reload next tick.
                    _t1ZeroStatePending = true;
                }
                else
                {
                    // One-shot: fire on the 0 sample (N+1 from load).
                    _ifr |= IfrTimer1;
                    RefreshIrq(Timer1InterruptSourceClock?.Invoke());
                    if ((_acr & AcrT1Pb7Mask) != 0)
                        _pb7TimerToggle = true;
                    DisarmTimer1Alarm();
                }
            }
            else
            {
                _t1Counter--;
            }
    }


    /// <summary>2026-12-12, FR-VIC-010: preserve the ordered Read operations and their original early-return boundary.</summary>
    private byte CompleteReadPhase28()
    {
        AcknowledgePortA();
                // Handshake output mode (PCR bits 3..1 = 100): an ORA / IRA
                // read drives CA2 low; the line stays low until the next CA1
                // active edge restores it. Symmetric with CB2's ORB-write
                // handshake.
                if (GetCa2Mode() == Ca2ModeHandshakeOut)
                    _ca2State = false;
                // Pulse output mode (PCR bits 3..1 = 101): an ORA / IRA read
                // drives CA2 low for exactly one phi2 cycle. The pulse
                // counter is decremented in Tick(); when it hits zero the
                // line is automatically restored high.
                else if (GetCa2Mode() == Ca2ModePulseOut)
                {
                    _ca2State = false;
                    _ca2PulseRemaining = 1;
                }
                {
                    PortAReading?.Invoke();
                    var input = PortAInput?.Invoke() ?? 0xFF;
                    return (byte)((_portAOutput & _ddra) | (input & (byte)~_ddra));
                }
    }


    /// <summary>2026-12-12, FR-VIC-010: preserve the ordered Tick operations and their original early-return boundary.</summary>
    private void ApplyTickPhase36()
    {
        if (_cb2PulseRemaining > 0)
        {
            _cb2PulseRemaining--;
            if (_cb2PulseRemaining == 0)
                _cb2State = true;
        }

        if (_restoredTimers is { } restored)
        {
            TickRestoredTimers(restored);
        }
        else if (_t1Running)
        {
            // VICE viacore.c continuous T1 period is (latch+2): N..0, FFFF, reload.
            // One-shot fires on the 0 sample (N+1); free-run spends one extra
            // phi2 in the 0/FFFF state before reload so periods do not drift
            // early vs xvic (c=577679 nIrqClk lag with N+1 free-run).
            ApplyTickPhase12();
        }
        else if (_t1AfterAlarmPhase != 0)
        {
            // Pinned VICE viacore_t1 reloads even when the one-shot alarm
            // is disarmed. The extra phase yields $FFFF between zero and N.
            _t1AfterAlarmPhase = _t1AfterAlarmPhase % (_t1Latch + 2) + 1;
            _t1Counter = unchecked((ushort)(_t1Latch + 1 - _t1AfterAlarmPhase));
        }

        // 2026-11-27, FR-VIA-001 criterion 5, Timer 2 one-shot countdown.
        if (_restoredTimers is null && _t2Running && (_acr & AcrT2PulseCountMask) == 0)
        {
            if (_t2Running && _t2Counter == 0)
            {
                _ifr |= IfrTimer2;
                RefreshIrq();
                _t2Running = false;
            }
            if (_t2Running)
            {
                _t2Counter = unchecked((ushort)(_t2Counter - 1));
            }
        }
    }
}
