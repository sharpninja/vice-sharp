namespace ViceSharp.Core;

/// <summary>
/// The board's floating 6510 port pins and native-clock discharge deadlines.
/// 2026-11-26, FR-MOS6510-PORT-001 ac-06 and TR-DET-001 ac-vice-random-stream.
/// Matches the pinned x64sc c64memsc.c zero_store and zero_read paths.
/// </summary>
internal sealed class C64ProcessorPortCharge(C64StartupRandom random, Func<ulong> clock, bool sx64)
{
    private const int FirstPin = 3;
    private const int LastPin = 7;
    private const uint StandardFalloff = 350000;
    private const uint Sx64Falloff = 1500000;
    private readonly PinCharge[] _pins = new PinCharge[LastPin - FirstPin + 1];
    private readonly int _firstConnectedPin = sx64 ? FirstPin : 6;

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Unsigned native clock and retained pin level.</summary>
    internal readonly record struct PinCharge(ulong Deadline, bool High, bool Active);

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Lowest pin with native charge on this board.</summary>
    internal int FirstConnectedPin => _firstConnectedPin;

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Copy absolute clock and charge state for replay.</summary>
    internal PinCharge[] Capture() => _pins.ToArray();

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Reinstate stored charge without drawing.</summary>
    internal void Restore(ReadOnlySpan<PinCharge> pins) => pins.CopyTo(_pins);

    /// <summary>2026-11-28, ac-c64-native-port-charge. Install the two charge pins serialized by stock C64MEM.</summary>
    internal void RestoreNativePins(PinCharge pin6, PinCharge pin7)
    {
        _pins[6 - FirstPin] = pin6;
        _pins[7 - FirstPin] = pin7;
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Observe one saved pin without discharging it.</summary>
    internal PinCharge GetPin(int pin) => _pins[pin - FirstPin];

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Clear charge and leave inactive deadlines dormant.</summary>
    internal void Reset()
    {
        for (var index = 0; index < _pins.Length; index++)
            _pins[index] = _pins[index] with { High = false, Active = false };
    }

    /// <summary>
    /// DDR releases charge in ascending pin order. Data writes refresh
    /// currently driven pins in descending order, including repeated writes.
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06.
    /// </summary>
    internal void OnWrite(ushort address, byte value, byte direction, byte data)
    {
        var writesDirection = address == 0;
        var affectedPins = writesDirection ? direction & ~value : direction;
        var driven = writesDirection ? data : value;
        var cycle = clock();
        for (var step = 0; step <= LastPin - _firstConnectedPin; step++)
        {
            var pin = writesDirection ? _firstConnectedPin + step : LastPin - step;
            var mask = 1 << pin;
            if ((affectedPins & mask) == 0)
                continue;

            var falloff = pin < 6 ? Sx64Falloff : StandardFalloff;
            var jitter = random.NextInclusive(falloff / 5);
            _pins[pin - FirstPin] = new(unchecked(cycle + falloff + jitter), (driven & mask) != 0, true);
        }
    }

    /// <summary>
    /// Apply visible input levels and discharge an expired pin on a data read,
    /// including while it is driven. At the deadline the held charge still applies.
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06.
    /// </summary>
    internal byte ApplyRead(byte value, byte direction, bool discharge)
    {
        var cycle = clock();
        for (var pin = _firstConnectedPin; pin <= LastPin; pin++)
        {
            var index = pin - FirstPin;
            var charge = _pins[index];
            var expired = charge.Active && charge.Deadline < cycle;
            if (discharge && expired)
                _pins[index] = charge with { High = false, Active = false };

            var mask = 1 << pin;
            if ((direction & mask) == 0)
                value = (byte)((value & ~mask) | (charge.High && !expired ? mask : 0));
        }
        return value;
    }
}
