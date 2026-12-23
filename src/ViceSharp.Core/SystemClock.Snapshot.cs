using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Core.Vic20;

namespace ViceSharp.Core;

/// <remarks>Analyzer repair context (2026-12-12): TR-LOCKSTEP-VSF-001 ac-03. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public sealed partial class SystemClock
{
    private const byte ClockSnapshotVersion = 1;
    private const byte ClockSnapshotVersionWithVicNmi = 2;
    private const byte ClockSnapshotVersionWithVicStartupReset = 3;
    private const byte ClockSnapshotVersionWithVicPower = 4;

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-ram-coordinator-rollback.
    /// Keep exact in-process counters and IRQ edge stamps on either CPU execution path.
    /// </summary>
    internal Action CaptureClockRollback()
    {
        var devices = _devices.ToArray();
        long cycle = _cycle;
        var timing = CaptureInterruptTiming();
        timing = timing with { StagedSchedule = timing.StagedSchedule ?? CaptureStagedSchedule() };
        return () =>
        {
            if (!_devices.SequenceEqual(devices, ReferenceEqualityComparer.Instance))
                throw new InvalidOperationException("The clock devices changed during restore.");
            _cycle = cycle;
            InjectInterruptTiming(timing);
        };
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 and FR-MOS6510-INTERRUPT-001 ac-06.
    /// Typed in-process schedule state. Master-cycle position stays with the replay caller.
    /// </summary>
    internal sealed record StagedClockReplay(long Frequency, StagedDevicePhase[] Phases,
        InterruptLine.ReplayState? Irq, InterruptLine.ReplayState? Nmi);

    /// <summary>
    /// 2026-11-26, FR-SNP-003. One device's dispatch identity and its divisor position.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct StagedDevicePhase(DeviceId Id, ClockPhase Phase, uint Divisor, uint Counter);

    /// <summary>
    /// 2026-11-26, FR-SNP-003 and FR-MOS6510-INTERRUPT-001 ac-06.
    /// Capture the current device phases and physical line latches without changing the file format.
    /// </summary>
    private StagedClockReplay CaptureStagedSchedule()
    {
        return new(FrequencyHz,
            _devices.Select(device => new StagedDevicePhase(device.Id, device.Phase, device.ClockDivisor, GetCounter(device))).ToArray(),
            CaptureLine(_irqLine), CaptureLine(_nmiLine));

        static InterruptLine.ReplayState? CaptureLine(IInterruptLine? line) => line switch
        {
            null => null,
            InterruptLine supported => supported.CaptureReplayState(),
            _ => throw new InvalidOperationException("Exact staged replay requires snapshot-capable interrupt lines.")
        };
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003. Check the entire staged schedule before the owning restore mutates the machine.
    /// </summary>
    internal void ValidateStagedSchedule(StagedClockReplay state)
    {
        if (_cycleExecution is null || state.Frequency != FrequencyHz || state.Phases.Length != _devices.Count ||
            !LineMatches(_irqLine, state.Irq) || !LineMatches(_nmiLine, state.Nmi))
            throw InvalidSnapshot("in-process staged topology does not match", SnapshotPayloadParameterName);
        for (var index = 0; index < _devices.Count; index++)
        {
            var device = _devices[index];
            var phase = state.Phases[index];
            if (phase.Id != device.Id || phase.Phase != device.Phase || phase.Divisor != device.ClockDivisor ||
                phase.Counter >= device.ClockDivisor)
                throw InvalidSnapshot("in-process staged device phase does not match", SnapshotPayloadParameterName);
        }

        static bool LineMatches(IInterruptLine? line, InterruptLine.ReplayState? snapshot) =>
            snapshot is null ? line is null : line is InterruptLine;
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 and FR-MOS6510-INTERRUPT-001 ac-06.
    /// Restore the captured line state after chips and inputs, then resume the same counter slots.
    /// </summary>
    private void RestoreStagedSchedule(StagedClockReplay state)
    {
        if (_irqLine is InterruptLine irq && state.Irq is { } irqState)
            irq.RestoreReplayState(irqState);
        if (_nmiLine is InterruptLine nmi && state.Nmi is { } nmiState)
            nmi.RestoreReplayState(nmiState);
        for (var index = 0; index < _devices.Count; index++)
            SetCounter(_devices[index], state.Phases[index].Counter);
        _debugFetchIrqSample = default;
    }

    /// <summary>
    /// Captures master-cycle position, dispatch counters and interrupt timing at
    /// a completed tick boundary. Callers must stop concurrent stepping. Device
    /// microstate is owned by the machine snapshot, not this clock payload.
    /// FR-SNP-001/002, TR-STATE-001, TR-DET-001, TEST-SNP-001.
    /// 2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi.
    /// Extend the payload when a VIC-20 NMI timestamp must survive the restore.
    /// 2026-12-19, ac-vic20-startup-reset-order. Preserve a startup reset pending at the saved boundary.
    /// 2026-12-19, ac-vic20-seeded-power-up-ram. Retain the seed, continuation and last power clock.
    /// </summary>
    public byte[] CaptureSnapshot()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        var vicNmi = _vicNmiAssertionClock;
        if (vicNmi is null && _cpu?.UsesVic20InstructionCore == true && _nmiLine is InterruptLine line
            && line.PendingRisingEdge)
        {
            var stamp = line.CaptureReplayState().AssertClock;
            vicNmi = stamp is >= 0 ? (ulong)stamp.Value : (ulong)_cycle;
        }
        var power = Vic20PowerRam?.CapturePowerState();
        var version = power.HasValue ? ClockSnapshotVersionWithVicPower
            : _vic20StartupResetPending ? ClockSnapshotVersionWithVicStartupReset
            : vicNmi.HasValue ? ClockSnapshotVersionWithVicNmi : ClockSnapshotVersion;
        writer.Write(version);
        writer.Write(FrequencyHz);
        writer.Write(_cycle);
        writer.Write(_irqAssertCycle);
        writer.Write(_irqDelayCycles);
        writer.Write(_nmiWasAsserted);
        writer.Write(_nmiPending);
        WriteLine(writer, _irqLine);
        WriteLine(writer, _nmiLine);
        writer.Write(_devices.Count);
        foreach (var device in _devices)
        {
            writer.Write(device.Id.Value);
            writer.Write((int)device.Phase);
            writer.Write(device.ClockDivisor);
            writer.Write(GetCounter(device));
        }
        if (power.HasValue)
            writer.Write(_vic20StartupResetPending);
        if (version >= ClockSnapshotVersionWithVicStartupReset)
            writer.Write(vicNmi.HasValue);
        if (vicNmi.HasValue)
            writer.Write(vicNmi.Value);
        if (power is { } context)
        {
            writer.Write(context.Seed);
            writer.Write(context.State);
            writer.Write(context.LastPowerClock);
        }
        return stream.ToArray();
    }

    /// <summary>Validates the entire payload and target schedule without changing state; returns its cycle.</summary>
    public long ValidateSnapshot(ReadOnlySpan<byte> payload) => ReadSnapshot(payload).Cycle;

    /// <summary>
    /// Restores a validated clock payload without ticking or resetting devices.
    /// The target must have the same frequency and ordered device schedule.
    /// 2026-11-23, FR-SNP-002 and TR-ALLOC-001: discard the transient IRQ diagnostic sample.
    /// 2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi.
    /// Restore the exact VIC-20 stamp when provided. A legacy latched edge starts at the restored clock.
    /// </summary>
    public void RestoreSnapshot(ReadOnlySpan<byte> payload)
    {
        var state = ReadSnapshot(payload);
        _cycle = state.Cycle;
        _irqAssertCycle = state.IrqAssertCycle;
        _irqDelayCycles = state.IrqDelayCycles;
        _nmiWasAsserted = state.NmiWasAsserted;
        _nmiPending = state.NmiPending;
        _restoredVicIrq = null;
        _vicNmiAssertionClock = state.VicNmiAssertionClock;
        _vic20StartupResetPending = state.Vic20StartupResetPending;
        if (state.Vic20Power is { } power)
            Vic20PowerRam!.RestorePowerState(power);
        if (_cpu?.UsesVic20InstructionCore == true && state.NmiPending)
        {
            _vicNmiAssertionClock ??= (ulong)state.Cycle;
            _nmiPending = false;
        }
        RestoreLine(_irqLine, state.Irq);
        RestoreLine(_nmiLine, state.Nmi);
        for (var i = 0; i < _devices.Count; i++)
            SetCounter(_devices[i], state.Counters[i]);
        RestartStagedInterruptsFromFile();
        _debugFetchIrqSample = default;
    }

    /// <summary>
    /// Best-effort legacy import when only a cycle is available: derive fixed
    /// divisor phases from reset, discard stale NMI edges, and restart IRQ delay
    /// at the imported cycle. This is not exact continuation of a saved clock.
    /// Call after the legacy chip injectors, without concurrent stepping.
    /// 2026-11-23, FR-SNP-002 and TR-ALLOC-001: discard the transient IRQ diagnostic sample.
    /// </summary>
    public void RestoreLegacyPosition(long cycle)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cycle);
        _cycle = cycle;
        foreach (var device in _devices)
            SetCounter(device, device.ClockDivisor > 1 ? (uint)(cycle % device.ClockDivisor) : 0);
        _nmiWasAsserted = _nmiLine?.IsAsserted == true;
        _nmiPending = false;
        _restoredVicIrq = null;
        _vicNmiAssertionClock = null;
        _vic20StartupResetPending = false;
        _irqAssertCycle = _irqLine?.IsAsserted == true ? cycle : long.MaxValue;
        _irqDelayCycles = 0;
        if (_irqLine is InterruptLine irq) irq.ConsumeRisingEdge();
        if (_nmiLine is InterruptLine nmi) nmi.ConsumeRisingEdge();
        RestartStagedInterruptsFromFile();
        _debugFetchIrqSample = default;
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 ac-03 and FR-MOS6510-INTERRUPT-001 ac-06.
    /// Seed the staged clock from the file's available timing and line state.
    /// In-process timing that has no representation in the file is cleared.
    /// </summary>
    private void RestartStagedInterruptsFromFile()
    {
        if (_cycleExecution is null)
            return;
        var irqPending = _irqLine?.IsAsserted == true;
        var irqStamp = _irqAssertCycle != long.MaxValue
            ? _irqAssertCycle
            : irqPending ? _cycle : (long?)null;
        _stagedInterruptClocks = new(irqStamp, null, _nmiPending ? _cycle : null,
            (uint)_irqDelayCycles, _nmiPending ? 2u : 0, irqPending);
    }

    private ClockState ReadSnapshot(ReadOnlySpan<byte> payload)
    {
        if (payload.Length > 1_048_576)
            throw InvalidSnapshot("exceeds the supported size", SnapshotPayloadParameterName);
        try
        {
            using var stream = new MemoryStream(payload.ToArray(), writable: false);
            using var reader = new BinaryReader(stream);
            var version = reader.ReadByte();
            var legacyVicStartup = version == ClockSnapshotVersionWithVicStartupReset;
            var legacyVicNmi = version == ClockSnapshotVersionWithVicNmi;
            var seededVic = version == ClockSnapshotVersionWithVicPower;
            bool compatibleVicExtension = _cpu?.UsesVic20InstructionCore == true
                && (legacyVicNmi || legacyVicStartup || (seededVic && Vic20PowerRam?.CapturePowerState() is not null));
            if ((version != ClockSnapshotVersion && !compatibleVicExtension) || reader.ReadInt64() != FrequencyHz)
                throw InvalidSnapshot("version or frequency does not match", SnapshotPayloadParameterName);
            var cycle = reader.ReadInt64();
            var irqCycle = reader.ReadInt64();
            var irqDelay = reader.ReadInt32();
            if (cycle < 0 || irqDelay < 0 || (irqCycle != long.MaxValue && (irqCycle < 0 || irqCycle > cycle)))
                throw InvalidSnapshot("invalid cycle or interrupt delay", SnapshotPayloadParameterName);
            var nmiWasAsserted = ReadFlag(reader);
            var nmiPending = ReadFlag(reader);
            var irq = ReadLine(reader, _irqLine);
            var nmi = ReadLine(reader, _nmiLine);
            if (reader.ReadInt32() != _devices.Count)
                throw InvalidSnapshot("device count does not match", SnapshotPayloadParameterName);
            var counters = new uint[_devices.Count];
            for (var i = 0; i < counters.Length; i++)
            {
                var device = _devices[i];
                if (reader.ReadUInt32() != device.Id.Value || reader.ReadInt32() != (int)device.Phase
                    || reader.ReadUInt32() != device.ClockDivisor)
                    throw InvalidSnapshot("device identity, phase or divisor does not match", SnapshotPayloadParameterName);
                counters[i] = reader.ReadUInt32();
                if (device.ClockDivisor == 0 || counters[i] >= device.ClockDivisor)
                    throw InvalidSnapshot("device counter is out of range", SnapshotPayloadParameterName);
            }
            var (pendingVicStartup, vicNmi, power) = ReadVic20ClockTail(reader, version, cycle);
            if (stream.Position != stream.Length)
                throw InvalidSnapshot("unexpected trailing bytes", SnapshotPayloadParameterName);
            return new(cycle, irqCycle, irqDelay, nmiWasAsserted, nmiPending, irq, nmi, counters, vicNmi, pendingVicStartup, power);
        }
        catch (EndOfStreamException ex)
        {
            throw new ArgumentException("Clock snapshot is truncated.", nameof(payload), ex);
        }
    }

    /// <summary>
    /// 2026-12-19, ac-vic20-seeded-power-up-ram. Validate the VIC-20 clock
    /// extension before any target state is modified.
    /// </summary>
    private static (bool PendingReset, ulong? Nmi, Vic20SystemRam.PowerState? Power) ReadVic20ClockTail(
        BinaryReader reader, byte version, long cycle)
    {
        bool seededVic = version == ClockSnapshotVersionWithVicPower;
        bool legacyVicStartup = version == ClockSnapshotVersionWithVicStartupReset;
        bool legacyVicNmi = version == ClockSnapshotVersionWithVicNmi;
        bool pendingVicStartup = legacyVicStartup || (seededVic && ReadFlag(reader));
        bool hasVicNmi = legacyVicNmi || ((legacyVicStartup || seededVic) && ReadFlag(reader));
        ulong? vicNmi = hasVicNmi ? reader.ReadUInt64() : null;
        Vic20SystemRam.PowerState? power = seededVic
            ? new(reader.ReadUInt64(), reader.ReadUInt64(), reader.ReadInt64()) : null;
        if (power is { LastPowerClock: < 0 })
            throw InvalidSnapshot("VIC-20 power context has a negative clock", SnapshotPayloadParameterName);
        if (pendingVicStartup && cycle < Vic20ResetClock)
            throw InvalidSnapshot("VIC-20 startup reset precedes the initial clock", SnapshotPayloadParameterName);
        if (vicNmi > (ulong)cycle)
            throw InvalidSnapshot("VIC-20 NMI timestamp exceeds the saved clock", SnapshotPayloadParameterName);
        return (pendingVicStartup, vicNmi, power);
    }

    private static void WriteLine(BinaryWriter writer, IInterruptLine? line)
    {
        writer.Write(line is not null);
        if (line is null) return;
        if (line is not InterruptLine concrete)
            throw new InvalidOperationException("Clock snapshots require snapshot-capable interrupt lines.");
        writer.Write(concrete.PendingRisingEdge);
        var sources = concrete.CaptureSources();
        writer.Write(sources.Length);
        foreach (var source in sources) writer.Write(source);
    }

    private static LineState? ReadLine(BinaryReader reader, IInterruptLine? line)
    {
        var present = ReadFlag(reader);
        if (present != (line is not null) || (present && line is not InterruptLine))
            throw InvalidSnapshot("interrupt line topology does not match", SnapshotPayloadParameterName);
        if (!present) return null;
        var edge = ReadFlag(reader);
        var count = reader.ReadInt32();
        if (count < 0 || count > (reader.BaseStream.Length - reader.BaseStream.Position) / sizeof(uint))
            throw InvalidSnapshot("invalid interrupt source count", SnapshotPayloadParameterName);
        var sources = new uint[count];
        for (var i = 0; i < count; i++)
        {
            sources[i] = reader.ReadUInt32();
            if (i > 0 && sources[i] <= sources[i - 1])
                throw InvalidSnapshot("interrupt source identities are not unique and ordered", SnapshotPayloadParameterName);
        }
        return new(edge, sources);
    }

    private static bool ReadFlag(BinaryReader reader) => reader.ReadByte() switch
    {
        0 => false,
        1 => true,
        _ => throw InvalidSnapshot("invalid boolean flag", SnapshotPayloadParameterName)
    };

    private static void RestoreLine(IInterruptLine? line, LineState? state)
    {
        if (line is InterruptLine concrete && state is not null)
            concrete.RestoreSources(state.Sources, state.Edge);
    }

    private uint GetCounter(IClockedDevice device)
    {
        foreach (var entry in _phi1SlowDevices)
            if (ReferenceEquals(entry.Device, device)) return entry.Counter;
        foreach (var entry in _phi2SlowDevices)
            if (ReferenceEquals(entry.Device, device)) return entry.Counter;
        return 0;
    }

    private void SetCounter(IClockedDevice device, uint counter)
    {
        for (var i = 0; i < _phi1SlowDevices.Length; i++)
            if (ReferenceEquals(_phi1SlowDevices[i].Device, device)) _phi1SlowDevices[i].Counter = counter;
        for (var i = 0; i < _phi2SlowDevices.Length; i++)
            if (ReferenceEquals(_phi2SlowDevices[i].Device, device)) _phi2SlowDevices[i].Counter = counter;
    }

    // 2026-12-12, FR-SNP-003: preserve the root payload argument name through the shared exception factory.
    private const string SnapshotPayloadParameterName = "payload";

    private static ArgumentException InvalidSnapshot(string reason, string parameterName) => new($"Clock snapshot {reason}.", parameterName);
    private sealed record LineState(bool Edge, uint[] Sources);
    private sealed record ClockState(long Cycle, long IrqAssertCycle, int IrqDelayCycles,
        bool NmiWasAsserted, bool NmiPending, LineState? Irq, LineState? Nmi, uint[] Counters,
        ulong? VicNmiAssertionClock, bool Vic20StartupResetPending, Vic20SystemRam.PowerState? Vic20Power);
}
