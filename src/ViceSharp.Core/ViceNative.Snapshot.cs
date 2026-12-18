using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Core.Snapshots;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core;

public static unsafe partial class ViceNative
{
    /// <summary>2026-11-28, ac-c64-native-port-charge. Mirrors vice_snapshot_c64_processor_port.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotProcessorPortAbi
    {
        public ulong Deadline6;
        public ulong Deadline7;
        public byte DataOut;
        public byte Bit6;
        public byte Bit7;
        public byte Falloff6;
        public byte Falloff7;
    }

    /// <summary>2026-11-28, ac-c64-native-port-charge. Export the two paused pin states and output history.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_processor_port")]
    private static partial int ReadSnapshotProcessorPortNative(IntPtr instance, SnapshotProcessorPortAbi* state);

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
    /// Mirrors vice_snapshot_c64_devices in native/vice-snapshot-runtime.h.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotDevicesAbi
    {
        public fixed ulong CiaTimerClocks[4];
        public uint SidBusLifetime;
        public fixed ushort CiaTimerPipelines[4];
        public ushort RasterLine;
        public ushort VideoCounter;
        public ushort VideoCounterBase;
        public byte RasterCycle;
        public byte AllowBadLines;
        public byte BadLine;
        public byte Idle;
        public byte PrefetchCycles;
        public byte MatrixIndex;
        public byte SpriteDma;
        public byte LastPhi1;
        public byte LastPhi2;
        public byte RowCounter;
        public byte RefreshCounter;
        public byte Reg11Delay;
        public byte SpriteDisplay;
        public byte SidBusValue;
        public fixed byte ColorRam[1024];
        public fixed byte VideoBuffer[40];
        public fixed byte ColorBuffer[40];
    }

    /// <summary>2026-11-27, ac-c64-native-memhacks-readout. C ABI for the paused expansion control state.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotMemoryExpansionAbi
    {
        public uint Length;
        public int VideoPhi1Base;
        public int VideoPhi2Base;
        public ushort IoBase;
        public byte Kind;
        public byte Register;
        public byte CiaBank;
        public byte VideoBank;
        public byte LowBank;
        public byte HighBank;
        public byte WriteProtected;
        public fixed byte PiaRegisters[6];
        public fixed byte CpuSegments[4];
    }

    /// <summary>2026-11-27, ac-c64-native-memhacks-readout. Query or copy the whole loaded expansion.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_memory_expansion")]
    private static partial int ReadSnapshotMemoryExpansionNative(IntPtr machine,
        SnapshotMemoryExpansionAbi* state, byte* ram, uint capacity);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-raster-irq. Matches vice_snapshot_c64_raster_irq.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotRasterIrqAbi
    {
        public uint CompareLine;
        public byte Status;
        public byte Triggered;
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia1-input-restore. Matches the stock input export.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotCia1InputAbi
    {
        public fixed byte Rows[8];
        public byte Port1;
        public byte Port2;
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state. Matches vice_snapshot_c64_sid_voice.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotSidVoiceAbi
    {
        public uint Accumulator;
        public uint Noise;
        public uint NoiseReset;
        public uint FloatingTtl;
        public ushort Rate;
        public ushort Exponential;
        public ushort RatePeriod;
        public ushort ExponentialPeriod;
        public ushort PulseOutput;
        public byte Envelope;
        public byte Phase;
        public byte HoldZero;
        public byte EnvelopePipeline;
        public byte NoisePipeline;
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state. Matches vice_snapshot_c64_sid.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotSidAbi
    {
        public SnapshotSidVoiceAbi Voice1;
        public SnapshotSidVoiceAbi Voice2;
        public SnapshotSidVoiceAbi Voice3;
        public fixed byte Registers[25];
        public byte WritePipeline;
        public byte WriteAddress;
        public byte VoiceMask;
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-export. Matches vice_snapshot_c64_1541_cpu.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Snapshot1541CpuAbi
    {
        public ulong Clock;
        public ulong LastHost;
        public ulong StopClock;
        public ulong Fraction;
        public ulong Excess;
        public ulong IrqClock;
        public ulong NmiClock;
        public uint LastOpcodeInfo;
        public uint SyncFactor;
        public uint PendingInterrupts;
        public ushort Pc;
        public byte A;
        public byte X;
        public byte Y;
        public byte S;
        public byte P;
        public byte LastData;
        public fixed byte Ram[2048];
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-export. Matches vice_snapshot_c64_1541_via.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct SnapshotViaAbi
    {
        public ulong Clock;
        public ulong Timer1Alarm;
        public ulong Timer1Reload;
        public ulong Timer2Zero;
        public ulong Timer2LowAlarm;
        public ulong Timer2UnderflowAlarm;
        public ulong Timer2ShiftAlarm;
        public ulong Phi2ShiftAlarm;
        public ushort Timer1Latch;
        public byte PortA;
        public byte PortB;
        public byte Ddra;
        public byte Ddrb;
        public byte ShiftRegister;
        public byte Acr;
        public byte Pcr;
        public byte Ifr;
        public byte Ier;
        public byte Timer2LatchLow;
        public byte Timer2LatchHigh;
        public byte Timer2Low;
        public byte Timer2High;
        public byte Timer2LowActive;
        public byte Timer2IrqAllowed;
        public byte OldPa;
        public byte OldPb;
        public byte InputLatchA;
        public byte InputLatchB;
        public byte ShiftState;
        public byte Timer1Pb7;
        public byte Pins;

        /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Convert native VIA state for either board.</summary>
        internal readonly NativeViaContinuation ToContinuation() => new(Clock, Timer1Latch,
            Alarm(Timer1Alarm), Timer1Reload, Timer2Zero, Alarm(Timer2LowAlarm), Alarm(Timer2UnderflowAlarm),
            Alarm(Timer2ShiftAlarm), Alarm(Phi2ShiftAlarm), PortA, PortB, Ddra, Ddrb, ShiftRegister,
            Acr, Pcr, Ifr, Ier, Timer2LatchLow, Timer2LatchHigh, Timer2Low, Timer2High,
            Timer2LowActive != 0, Timer2IrqAllowed != 0, OldPa, OldPb, InputLatchA, InputLatchB,
            ShiftState, Timer1Pb7, Pins);

        private static ulong? Alarm(ulong clock) => clock == ulong.MaxValue ? null : clock;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export. Matches vice_snapshot_c64_1541_mechanism.
    /// 2026-11-27, ac-c64-native-c1541-write-protect-export. A byte in the trailing padding carries the saved flag.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Snapshot1541MechanismAbi
    {
        public ulong Clock;
        public ulong SavedRotationClock;
        public ulong SavedRotationAccumulator;
        public int HalfTrack;
        public uint Side;
        public uint HeadOffset;
        public uint TrackLength;
        public byte LedOn;
        public byte ByteReadyMask;
        public byte ByteReadyLevel;
        public byte ByteReadyEdge;
        public byte HasGcrImage;
        public byte HasP64Image;
        public byte ReadMode;
        public byte GcrRead;
        public byte HasImage;
        public byte WriteProtectMode;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export. Matches vice_snapshot_c64_1541_rotation.
    /// 2026-11-27, ac-c64-native-c1541-first-pcr-rotation. Include the physical write latch, RPM and wobble.
    /// 2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Match the native reference circuit fields.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct Snapshot1541RotationAbi
    {
        public ulong DriveClock;
        public ulong RotationClock;
        public ulong AttachClock;
        public ulong DetachClock;
        public ulong AttachDetachClock;
        public uint Accumulator;
        public uint ReadShift;
        public int Frequency;
        public int SpeedZone;
        public int BitCount;
        public int Rpm;
        public int WobbleFactor;
        public byte WriteShift;
        public byte ComplexMode;
        public byte WriteLatch;
        public ulong ReferenceLead;
        public uint ReferenceIndex;
        public uint NoFluxCounter;
        public uint NoiseState;
        public int Ue7Reload;
        public int Ue7;
        public int Uf4;
        public int SoDelay;
        public int FilterCounter;
        public int FilterState;
        public int PreviousFilterState;
        public int WriteFlux;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary. Mirrors vice_snapshot_c64_reu.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotReuAbi
    {
        public uint RamSize;
        public fixed byte Registers[11];
        public byte FloatingBus;
        public byte IrqAsserted;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary and ac-c64-native-tape-zero-gap. Mirrors vice_snapshot_c64_tape.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct SnapshotTapeAbi
    {
        public ulong AlarmClock;
        public ulong MotorStopClock;
        public ulong LastWriteClock;
        public ulong PendingGap;
        public ulong ElapsedGap;
        public uint ImageSize;
        public int Position;
        public int Mode;
        public int Direction;
        public int ZeroGapDelay;
        public byte Motor;
        public byte AlarmPending;
        public byte LastWriteHigh;
        public byte ReadOnly;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Mirrors the native serial transfer structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotCiaSerialAbi
    {
        public ulong AlarmClock;
        public uint Delay;
        public uint HalfEdges;
        public ushort Shifter;
        public byte Sdr;
        public byte Buffered;
        public byte CntOutput;
        public byte ForceFinish;
        public byte SpInput;
        /// <summary>2026-11-28, ac-c64-native-cia-cnt-input. The original ABI padding byte now carries the held CNT input.</summary>
        public byte CntInput;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline. Mirrors the loaded CIA interrupt transfer structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotCiaInterruptAbi
    {
        public ulong NextClock;
        public ulong LastRead;
        public ulong IdleAlarm;
        public uint Delay;
        public byte AckFlags;
        public byte NewFlags;
        public byte LineAsserted;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod. Mirrors the native TOD continuation.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotCiaTodAbi
    {
        public ulong AlarmClock;
        public ulong RandomState;
        public ulong PowerTicks;
        public ulong Period;
        public uint Live;
        public uint Alarm;
        public uint Latch;
        public int ClockHz;
        public int PowerHz;
        public int PowerPulse;
        public byte Divider;
        public byte Latched;
        public byte Stopped;
    }

    /// <summary>2026-11-26, TR-VSFLOCKSTEP-RESUME-001 ac-01. Apply the caller's validated load preconditions.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_machine_prepare_snapshot")]
    private static partial int PrepareSnapshotNative(IntPtr machine, int viciiModel, uint driveNoneMask);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Copy the successful native load boundary.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_devices")]
    private static partial int ReadSnapshotDevicesNative(IntPtr machine, SnapshotDevicesAbi* state);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-raster-irq. Copy the paused VIC-II raster IRQ.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_raster_irq")]
    private static partial int ReadSnapshotRasterIrqNative(IntPtr machine, SnapshotRasterIrqAbi* state);

    /// <summary>2026-11-27, ac-c64-native-vic-collision-latches. Read the live masks and deferred clear without reading $D01E or $D01F.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_vic_collision")]
    private static partial int ReadSnapshotVicCollisionNative(IntPtr machine, out byte sprite,
        out byte background, out byte pendingClear);

    /// <summary>2026-11-27, ac-c64-native-vic-light-pen. Matches vice_snapshot_c64_light_pen.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct SnapshotVicLightPenAbi
    {
        public ulong TriggerClock;
        public byte X;
        public byte Y;
        public byte Extra;
        public byte Low;
        public byte Triggered;
    }

    /// <summary>2026-11-27, ac-c64-native-vic-light-pen. Read the restored light pen without changing the input.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_vic_light_pen")]
    private static partial int ReadSnapshotVicLightPenNative(IntPtr machine, SnapshotVicLightPenAbi* state);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia1-input-restore. Copy the paused inputs.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_cia1_input")]
    private static partial int ReadSnapshotCia1InputNative(IntPtr machine, SnapshotCia1InputAbi* state);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state. Copy the paused native reSID write input.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_sid")]
    private static partial int ReadSnapshotSidNative(IntPtr machine, SnapshotSidAbi* state);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-export. Query one paused hardware drive.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_cpu")]
    private static partial int ReadSnapshot1541CpuNative(IntPtr machine, int unit, Snapshot1541CpuAbi* state);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-export. Copy one VIA at the paused drive boundary.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_via")]
    private static partial int ReadSnapshot1541ViaNative(IntPtr machine, int unit, int chip, SnapshotViaAbi* state);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export. Copy the paused unit's mechanism.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_mechanism")]
    private static partial int ReadSnapshot1541MechanismNative(IntPtr machine, int unit, Snapshot1541MechanismAbi* state);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export. Copy live rotation without side effects.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_rotation")]
    private static partial int ReadSnapshot1541RotationNative(IntPtr machine, int unit, Snapshot1541RotationAbi* state);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-tracks. Query or copy one paused half-track buffer.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_gcr_track")]
    private static partial int ReadSnapshot1541GcrTrackNative(IntPtr machine, int unit, uint halfTrack, byte* data,
        uint capacity, uint* length);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary. Read counters and state without touching IO2.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_reu")]
    private static partial int ReadSnapshotReuNative(IntPtr machine, SnapshotReuAbi* state, byte* ram, uint capacity);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Copy the loaded TAP without advancing it.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_tape")]
    private static partial int ReadSnapshotTapeNative(IntPtr machine, SnapshotTapeAbi* state, byte* image, uint capacity);

    /// <summary>2026-11-27, ac-c64-native-tape-port-selection. Read the selector independently of any loaded image.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_tape_port")]
    private static partial int ReadSnapshotTapePortNative(IntPtr machine, out int active, out int device,
        out int motor, out int emptyMode);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Read the paused Datasette layout from either VICE library.</summary>
    internal delegate int NativeTapeReader(IntPtr machine, SnapshotTapeAbi* state, byte* image, uint capacity);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Read the transport selector and empty controls separately.</summary>
    internal delegate int NativeTapePortReader(IntPtr machine, out int active, out int device, out int motor,
        out int emptyMode);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Detach the selected cassette
    /// and paused TAP or empty transport once for both x64sc and xvic.
    /// </summary>
    internal static (C64NativeTapeContinuation? Tape, C64NativeTapePort Port) ReadNativeTape(
        IntPtr instance, NativeTapeReader readTape, NativeTapePortReader readPort)
    {
        SnapshotTapeAbi state;
        if (readTape(instance, &state, null, 0) != 0 ||
            state.ImageSize > (uint)Array.MaxLength || state.AlarmPending > 1 ||
            readPort(instance, out int active, out int device, out int motor, out int emptyMode) != 0)
            throw UnsupportedTapeBoundary();

        var emptyTiming = state.ImageSize == 0 && device == C64NativeTapePort.Datasette
            ? new DatasetteMotorTiming(state.MotorStopClock, state.AlarmPending == 0 ? null : state.AlarmClock)
            : default;
        var port = new C64NativeTapePort(active != 0, device, motor != 0, emptyMode, emptyTiming,
            state.LastWriteClock, state.LastWriteHigh != 0);
        if (state.ImageSize == 0)
            return (null, port);

        var image = new byte[(int)state.ImageSize];
        fixed (byte* address = image)
        {
            if (readTape(instance, &state, address, (uint)image.Length) != 0 ||
                state.ImageSize != image.Length || state.Motor > 1 || state.AlarmPending > 1)
                throw UnsupportedTapeBoundary();
        }

        return (new C64NativeTapeContinuation(state.Mode, state.Motor != 0, state.AlarmPending != 0,
            state.AlarmClock, state.MotorStopClock, state.LastWriteClock, state.PendingGap, state.ElapsedGap,
            state.Direction, state.Position, state.ZeroGapDelay, ImmutableCollectionsMarshal.AsImmutableArray(image),
            state.LastWriteHigh != 0, state.ReadOnly != 0), port);
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Reject an incomplete paused tape or selector export.</summary>
    private static ViceSnapshotCompatibilityException UnsupportedTapeBoundary() =>
        new(ViceSnapshotErrorCode.StateExportFailed,
            "The pinned VICE runtime could not export the loaded datasette state.");

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Read the paused CIA pipeline.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_cia_serial")]
    private static partial int ReadSnapshotCiaSerialNative(IntPtr machine, int index, SnapshotCiaSerialAbi* state);

    /// <summary>2026-11-27, ac-c64-native-cia-portb-output. Observe CIA latch levels without issuing PRB reads.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_cia_portb")]
    private static partial int ReadSnapshotCiaPortBNative(IntPtr machine, int index, out byte toggles,
        out byte pulses, out byte published);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline. Read one paused interrupt pipeline.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_cia_interrupt")]
    private static partial int ReadSnapshotCiaInterruptNative(IntPtr machine, int index, SnapshotCiaInterruptAbi* state);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod. Observe the paused TOD state.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_cia_tod")]
    private static partial int ReadSnapshotCiaTodNative(IntPtr machine, int index, SnapshotCiaTodAbi* state);

    /// <summary>2026-11-28, ac-c64-native-board-rom. Copy the paused C64SC ROM arrays without mapped reads.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_board_rom")]
    private static partial int ReadSnapshotBoardRomNative(IntPtr instance, byte* rom, uint capacity);

    /// <summary>2026-11-28, ac-c64-native-resid-model-boundary. Read the effective loaded chip model and stereo count.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_sid_configuration")]
    private static partial int ReadSnapshotSidConfigurationNative(IntPtr instance, out int model, out int extraChips);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Manage the pinned C64SC snapshot-specific ABI.</summary>
    private sealed partial class ViceNativeInstance : IC64NativeSnapshotRuntime
    {
        /// <inheritdoc />
        public NativeBoardRomImages ReadSnapshotRom()
        {
            byte[] rom = new byte[NativeBoardRomImages.ImageSize];
            fixed (byte* data = rom)
            {
                if (ReadSnapshotBoardRomNative(_instance, data, (uint)rom.Length) != 1)
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                        "The pinned C64SC runtime did not export the restored system ROMs.");
            }
            return NativeBoardRomImages.Detach(rom);
        }

        /// <inheritdoc />
        public void PrepareSnapshot(int viciiModel, uint driveNoneMask)
        {
            if (PrepareSnapshotNative(_instance, viciiModel, driveNoneMask) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                    "The pinned C64SC runtime refused the snapshot model or drive configuration.");
        }

        /// <inheritdoc />
        public C64NativeSnapshotDevices ReadSnapshotDevices()
        {
            SnapshotDevicesAbi state;
            if (ReadSnapshotDevicesNative(_instance, &state) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned C64SC runtime has no successfully restored device state for this lease.");

            // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-raster-irq.
            // The raw register bank does not contain the independently latched IRQ flags.
            SnapshotRasterIrqAbi rasterIrq;
            if (ReadSnapshotRasterIrqNative(_instance, &rasterIrq) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned C64SC runtime did not export the restored VIC-II raster IRQ.");

            if (ReadSnapshotVicCollisionNative(_instance, out byte sprite, out byte background, out byte pendingClear) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned C64SC runtime did not export the restored VIC-II collision state.");

            SnapshotVicLightPenAbi pen;
            if (ReadSnapshotVicLightPenNative(_instance, &pen) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned C64SC runtime did not export the restored light pen.");

            var video = new C64NativeVicContinuation(
                state.RasterLine, state.RasterCycle, state.AllowBadLines != 0, state.BadLine != 0, state.Idle != 0,
                state.PrefetchCycles, state.MatrixIndex, state.SpriteDma, state.LastPhi1, state.LastPhi2,
                state.VideoCounter, state.VideoCounterBase, state.RowCounter, state.RefreshCounter,
                state.Reg11Delay, state.SpriteDisplay, ImmutableArray.Create(new ReadOnlySpan<byte>(state.VideoBuffer, 40)),
                ImmutableArray.Create(new ReadOnlySpan<byte>(state.ColorBuffer, 40)),
                new C64NativeRasterIrq(rasterIrq.CompareLine, rasterIrq.Status, rasterIrq.Triggered != 0),
                new C64NativeVicCollision(sprite, background, pendingClear),
                new C64NativeVicLightPen(pen.TriggerClock == ulong.MaxValue ? null : pen.TriggerClock,
                    pen.X, pen.Y, pen.Extra, pen.Low != 0, pen.Triggered != 0));
            var (tape, tapePort) = ReadNativeTape(_instance, ReadSnapshotTapeNative, ReadSnapshotTapePortNative);
            return new C64NativeSnapshotDevices(video,
                ImmutableArray.Create(new ReadOnlySpan<ulong>(state.CiaTimerClocks, 4)),
                ImmutableArray.Create(new ReadOnlySpan<ushort>(state.CiaTimerPipelines, 4)),
                state.SidBusValue, state.SidBusLifetime,
                ImmutableArray.Create(new ReadOnlySpan<byte>(state.ColorRam, 1024)), ReadSnapshotReu(), tape,
                [ReadSnapshotCiaSerial(0), ReadSnapshotCiaSerial(1)],
                [ReadSnapshotCiaInterrupt(0), ReadSnapshotCiaInterrupt(1)],
                [ReadSnapshotCiaTod(0), ReadSnapshotCiaTod(1)], ReadSnapshotSid(), ReadSnapshotDriveCpus(),
                ReadSnapshotCia1Input(), tapePort, [ReadSnapshotCiaPortB(0), ReadSnapshotCiaPortB(1)],
                ReadSnapshotMemoryExpansion(), ReadSnapshotProcessorPort());
        }

        /// <summary>2026-11-28, ac-c64-native-port-charge. Preserve stock absolute clocks after the native DWORD promotion.</summary>
        private C64NativeProcessorPort ReadSnapshotProcessorPort()
        {
            SnapshotProcessorPortAbi state;
            if (ReadSnapshotProcessorPortNative(_instance, &state) != 0 || state.Bit6 is not (0 or 0x40)
                || state.Bit7 is not (0 or 0x80) || state.Falloff6 > 1 || state.Falloff7 > 1)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The loaded C64 processor port has an unsupported charge state.");

            return new(state.DataOut, new(state.Deadline6, state.Bit6 != 0, state.Falloff6 != 0),
                new(state.Deadline7, state.Bit7 != 0, state.Falloff7 != 0));
        }

        /// <summary>2026-11-27, ac-c64-native-memhacks-readout. Detach the selected expansion from the native lease.</summary>
        private C64NativeMemoryExpansion? ReadSnapshotMemoryExpansion()
        {
            SnapshotMemoryExpansionAbi state;
            int result = ReadSnapshotMemoryExpansionNative(_instance, &state, null, 0);
            if (result == 0)
                return null;
            if (result != 1)
                throw InvalidExpansion();
            uint expectedLength = (C64MemoryExpansionKind)state.Kind switch
            {
                C64MemoryExpansionKind.C64_256K or C64MemoryExpansionKind.Plus256K => 0x40000,
                C64MemoryExpansionKind.Plus60K => 0xF000,
                _ => 0
            };
            if (expectedLength == 0 || state.Length != expectedLength)
                throw InvalidExpansion();
            byte[] ram = new byte[expectedLength];
            fixed (byte* destination = ram)
            {
                if (ReadSnapshotMemoryExpansionNative(_instance, &state, destination, expectedLength) != 1)
                    throw InvalidExpansion();
            }
            return new((C64MemoryExpansionKind)state.Kind, state.IoBase, state.Register, state.CiaBank,
                state.VideoBank, state.LowBank, state.HighBank, state.WriteProtected != 0,
                state.VideoPhi1Base, state.VideoPhi2Base,
                ImmutableArray.Create(new ReadOnlySpan<byte>(state.PiaRegisters, 6)),
                ImmutableArray.Create(new ReadOnlySpan<byte>(state.CpuSegments, 4)), ImmutableArray.Create(ram));

            static ViceSnapshotCompatibilityException InvalidExpansion() =>
                new(ViceSnapshotErrorCode.StateExportFailed, "The pinned C64SC runtime did not export the loaded memory expansion.");
        }

        /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia1-input-restore. Copy owned input bytes.</summary>
        private C64NativeCia1Input ReadSnapshotCia1Input()
        {
            SnapshotCia1InputAbi input;
            if (ReadSnapshotCia1InputNative(_instance, &input) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The restored keyboard or control-port state cannot be represented by the C64 CIA1 input mapping.");
            return new(ImmutableArray.Create(new ReadOnlySpan<byte>(input.Rows, 8)), input.Port1, input.Port2);
        }

        /// <summary>2026-11-27, ac-vic20-native-1540-export. Bind the shared drive projections to the x64sc ABI.</summary>
        private ImmutableArray<C64Native1541CpuContinuation> ReadSnapshotDriveCpus() =>
            new SnapshotIecDriveReader(_instance, "C64SC", ReadSnapshot1541CpuNative, ReadSnapshot1541ViaNative,
                ReadSnapshot1541MechanismNative, ReadSnapshot1541GcrTrackNative, ReadSnapshot1541RotationNative).Read();

        /// <summary>
        /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state.
        /// Validate and project the pinned C ABI before the live board is touched.
        /// </summary>
        private SidNativeSnapshotState ReadSnapshotSid()
        {
            if (ReadSnapshotSidConfigurationNative(_instance, out int model, out int extraChips) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned C64SC runtime did not export the loaded SID configuration.");
            if (extraChips != 0 || model is not (0 or 1))
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.UnsupportedModel,
                    "Native C64 restore requires exactly one SID with model 6581 or 8580.");

            SnapshotSidAbi state;
            if (ReadSnapshotSidNative(_instance, &state) != 0 || state.WriteAddress >= 32)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned C64SC runtime could not export the primary reSID state.");

            return new SidNativeSnapshotState(ImmutableArray.Create(new ReadOnlySpan<byte>(state.Registers, 25)),
                [ConvertVoice(state.Voice1), ConvertVoice(state.Voice2), ConvertVoice(state.Voice3)],
                state.WritePipeline, state.WriteAddress, (byte)(state.VoiceMask & 0x0F),
                Model: model == 1 ? SidSnapshotModel.Mos8580 : SidSnapshotModel.Mos6581);

            static SidNativeSnapshotVoice ConvertVoice(SnapshotSidVoiceAbi voice)
            {
                if (voice.FloatingTtl > int.MaxValue || voice.Phase > (byte)Sid6581.ReSidEnvelope.EnvStateE.Freezed
                    || voice.Exponential > byte.MaxValue || voice.ExponentialPeriod > byte.MaxValue)
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                        "The loaded reSID voice fields do not fit the managed chip state.");
                return new SidNativeSnapshotVoice(voice.Accumulator, voice.Noise, voice.NoiseReset, (int)voice.FloatingTtl,
                    voice.Rate, (byte)voice.Exponential, voice.RatePeriod, (byte)voice.ExponentialPeriod,
                    voice.PulseOutput, voice.Envelope, (Sid6581.ReSidEnvelope.EnvStateE)voice.Phase,
                    voice.HoldZero != 0, voice.EnvelopePipeline, voice.NoisePipeline);
            }
        }

        /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod. Copy the loaded registers and power schedule.</summary>
        private C64NativeCiaTodContinuation ReadSnapshotCiaTod(int index)
        {
            SnapshotCiaTodAbi state;
            if (ReadSnapshotCiaTodNative(_instance, index, &state) != 0 || state.AlarmClock > long.MaxValue
                || state.PowerHz is not (50 or 60) || state.ClockHz < state.PowerHz || state.PowerTicks > (ulong)state.ClockHz
                || state.Period is 0 or > int.MaxValue || state.Divider > 5 || state.PowerPulse < 0
                || state.PowerPulse >= state.PowerHz || state.Latched > 1 || state.Stopped > 1)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    $"The pinned C64SC runtime could not export CIA {index + 1} TOD state.");

            return new C64NativeCiaTodContinuation(state.AlarmClock, state.RandomState, (int)state.PowerTicks,
                (int)state.Period, state.Live, state.Alarm, state.Latch, state.ClockHz, state.PowerHz,
                state.PowerPulse, state.Divider, state.Latched != 0, state.Stopped != 0);
        }

        /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline. Capture the native result before any device runs.</summary>
        private C64NativeCiaInterruptContinuation ReadSnapshotCiaInterrupt(int index)
        {
            SnapshotCiaInterruptAbi state;
            if (ReadSnapshotCiaInterruptNative(_instance, index, &state) != 0 || state.LineAsserted > 1)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    $"The pinned C64SC runtime could not export CIA {index + 1} interrupt state.");

            return new C64NativeCiaInterruptContinuation(state.NextClock, state.LastRead == 0 ? null : state.LastRead,
                state.IdleAlarm == ulong.MaxValue ? null : state.IdleAlarm, state.Delay, state.AckFlags,
                state.NewFlags, state.LineAsserted != 0);
        }

        /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Take an immutable copy of one loaded CIA pipeline.</summary>
        private C64NativeCiaSerialContinuation ReadSnapshotCiaSerial(int index)
        {
            SnapshotCiaSerialAbi state;
            if (ReadSnapshotCiaSerialNative(_instance, index, &state) != 0 || state.HalfEdges > int.MaxValue)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    $"The pinned C64SC runtime could not export CIA {index + 1} serial state.");

            return new C64NativeCiaSerialContinuation(state.AlarmClock == ulong.MaxValue ? null : state.AlarmClock,
                state.Delay, (int)state.HalfEdges, state.Shifter, state.Sdr, state.Buffered != 0,
                state.CntOutput != 0, state.ForceFinish != 0, state.SpInput != 0, state.CntInput != 0);
        }

        /// <summary>2026-11-27, ac-c64-native-cia-portb-output. Copy both timer output modes for one loaded CIA.</summary>
        private C64NativeCiaPortB ReadSnapshotCiaPortB(int index)
        {
            if (ReadSnapshotCiaPortBNative(_instance, index, out byte toggles, out byte pulses, out byte published) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned C64SC runtime did not export the CIA timer output state.");
            return new(toggles, pulses, published);
        }

        /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary. Take independent ownership of all REC and DRAM bytes.</summary>
        private C64NativeReuContinuation? ReadSnapshotReu()
        {
            SnapshotReuAbi state;
            if (ReadSnapshotReuNative(_instance, &state, null, 0) != 0)
                throw UnsupportedReuBoundary();
            if (state.RamSize == 0)
                return null;
            if (state.RamSize != Reu1764Controller.Capacity)
                throw UnsupportedReuBoundary();

            var ram = new byte[Reu1764Controller.Capacity];
            fixed (byte* address = ram)
            {
                if (ReadSnapshotReuNative(_instance, &state, address, (uint)ram.Length) != 0 ||
                    state.RamSize != ram.Length || state.IrqAsserted > 1)
                    throw UnsupportedReuBoundary();
            }

            return new C64NativeReuContinuation(
                ImmutableArray.Create(new ReadOnlySpan<byte>(state.Registers, 11)), ImmutableArray.Create(ram),
                state.FloatingBus, state.IrqAsserted != 0);
        }

        /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary. Reject a state that cannot be exported completely.</summary>
        private static ViceSnapshotCompatibilityException UnsupportedReuBoundary() =>
            new(ViceSnapshotErrorCode.StateExportFailed,
                "The pinned C64SC runtime could not export a complete 1764 load boundary.");
    }
}
