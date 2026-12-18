using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using ViceSharp.Abstractions;
using ViceSharp.RomFetch;

namespace ViceSharp.Core;

/// <summary>
/// Native VICE library interop binding
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-LOCKSTEP-VSF-001 ac-03. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public static unsafe partial class ViceNative
{
    private const string LibraryName = "vice_x64";
    private static readonly string[] AlternateLibraryNames = ["vice_x64", "vice-shim"];
    private static readonly string[] RelativeSearchDirectories =
    [
        "",
        "native",
        Path.Combine("runtimes", "win-x64", "native"),
        Path.Combine("runtimes", "linux-x64", "native"),
        Path.Combine("runtimes", "osx-x64", "native"),
        Path.Combine("runtimes", "osx-arm64", "native")
    ];

    private static readonly Lazy<string?> ResolvedLibraryPath = new(FindLibraryPath);

    static ViceNative()
    {
        // Combined resolver: vice_x64 (this class) and vice_xvic (ViceNativeXvic).
        // Only one SetDllImportResolver is allowed per assembly.
        NativeLibrary.SetDllImportResolver(typeof(ViceNative).Assembly, ResolveLibraryCombined);
    }

    /// <summary>
    /// Runs this type's static constructor (the combined resolver installation) when called from
    /// <see cref="ViceNativeXvic"/>, so an xvic-first process also resolves through the audited resolver instead of
    /// the runtime's unaudited default probing (PLAN-NATIVERESTORE-001 D2 load detector; found by the xvic-first
    /// fresh-process control).
    /// </summary>
    internal static void EnsureResolverInstalled()
    {
    }

    private static IntPtr ResolveLibraryCombined(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        // PLAN-NATIVERESTORE-001 D2 load detector: every outcome of this resolver is recorded when
        // VICESHARP_NATIVE_LOAD_LOG is set (NativeLoadAudit); nothing here runs on a per-cycle path.
        if (string.Equals(libraryName, LibraryName, StringComparison.Ordinal))
        {
            var path = ResolvedLibraryPath.Value;
            if (path is null)
            {
                NativeLoadAudit.Record(LibraryName, null, NativeLoadAudit.Fallback);
                return IntPtr.Zero;
            }
            return LoadNativeWithSiblingSearch(LibraryName, path);
        }

        if (string.Equals(libraryName, ViceNativeXvic.LibraryName, StringComparison.Ordinal))
        {
            var path = ViceNativeXvic.ResolvedPath;
            if (path is null)
            {
                NativeLoadAudit.Record(ViceNativeXvic.LibraryName, null, NativeLoadAudit.Fallback);
                return IntPtr.Zero;
            }
            return LoadNativeWithSiblingSearch(ViceNativeXvic.LibraryName, path);
        }

        return IntPtr.Zero;
    }

    /// <summary>
    /// Load a MinGW-built vice_*.dll so sibling runtime DLLs (libstdc++-6, zlib1, …)
    /// in the same directory are found. Plain <see cref="NativeLibrary.Load(string)"/>
    /// often fails with 0x8007007E when those deps are not on PATH.
    /// </summary>
    private static IntPtr LoadNativeWithSiblingSearch(string libraryName, string fullPath)
    {
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir) && OperatingSystem.IsWindows())
            NativeMethods.SetDllDirectory(dir);
        try
        {
            var handle = NativeLibrary.Load(fullPath);
            NativeLoadAudit.Record(libraryName, fullPath, NativeLoadAudit.Loaded);
            return handle;
        }
        catch (Exception e) when (e is DllNotFoundException or BadImageFormatException)
        {
            NativeLoadAudit.Record(libraryName, fullPath, NativeLoadAudit.Failed);
            throw;
        }
        finally
        {
            if (!string.IsNullOrEmpty(dir) && OperatingSystem.IsWindows())
                NativeMethods.SetDllDirectory(null!);
        }
    }

    private static class NativeMethods
    {
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetDllDirectory(string? lpPathName);
    }

    public static bool IsAvailable => ResolvedLibraryPath.Value is not null;
    public static string AvailabilityMessage => ResolvedLibraryPath.Value is { } path
        ? $"Native VICE library resolved at '{path}'."
        : "Native VICE library not found. Build or copy 'vice_x64'/'vice-shim' into the test output or a searched native directory.";

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_create")]
    public static partial IntPtr Create();

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_create_model", StringMarshalling = StringMarshalling.Utf8)]
    public static partial IntPtr CreateModel(string modelSelector);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_destroy")]
    public static partial void Destroy(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_reset")]
    public static partial void ResetNative(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_step_cycle")]
    public static partial void StepNative(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_read_snapshot", StringMarshalling = StringMarshalling.Utf8)]
    public static partial int ReadSnapshotNative(IntPtr instance, string path);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_write_snapshot", StringMarshalling = StringMarshalling.Utf8)]
    public static partial int WriteSnapshotNative(IntPtr instance, string path);

    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_last_error")]
    public static partial int SnapshotLastError();

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_attach_cartridge")]
    private static partial int AttachCartridgeNative(IntPtr instance, byte* image, int length, int mappingMode);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_attach_disk", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int AttachDiskNative(IntPtr instance, uint unit, uint drive, string path);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_detach_disk")]
    private static partial int DetachDiskNative(IntPtr instance, uint unit, uint drive);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_peek_ram")]
    private static partial byte PeekRamNative(IntPtr instance, ushort address);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_read")]
    public static partial byte ReadMemory(IntPtr instance, ushort address);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_write")]
    public static partial void WriteMemory(IntPtr instance, ushort address, byte value);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_get_model")]
    public static partial int GetModel(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_set_keyboard_matrix_key")]
    private static partial int SetKeyboardMatrixKeyNative(IntPtr instance, int row, int column, int pressed);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_kbdbuf_feed")]
    private static partial int KbdbufFeedNative(IntPtr instance, ReadOnlySpan<byte> petscii, int length);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_kbdbuf_flush")]
    private static partial void KbdbufFlushNative(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_autostart", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int AutostartNative(IntPtr instance, string path);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_autostart_in_progress")]
    private static partial int AutostartInProgressNative(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_step_cycles")]
    private static partial void StepCyclesNative(IntPtr instance, uint cycles);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_cia1_store")]
    public static partial void StoreCia1Register(IntPtr instance, byte registerIndex, byte value);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_cia1_read")]
    public static partial byte ReadCia1Register(IntPtr instance, byte registerIndex);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_a")]
    public static partial byte GetA(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_x")]
    public static partial byte GetX(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_y")]
    public static partial byte GetY(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_sp")]
    public static partial byte GetS(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_p")]
    public static partial byte GetP(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_pc")]
    public static partial ushort GetPC(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_drivecpu_get_a")]
    public static partial byte GetDriveA(IntPtr instance, uint unit);

    [LibraryImport(LibraryName, EntryPoint = "vice_drivecpu_get_x")]
    public static partial byte GetDriveX(IntPtr instance, uint unit);

    [LibraryImport(LibraryName, EntryPoint = "vice_drivecpu_get_y")]
    public static partial byte GetDriveY(IntPtr instance, uint unit);

    [LibraryImport(LibraryName, EntryPoint = "vice_drivecpu_get_sp")]
    public static partial byte GetDriveS(IntPtr instance, uint unit);

    [LibraryImport(LibraryName, EntryPoint = "vice_drivecpu_get_p")]
    public static partial byte GetDriveP(IntPtr instance, uint unit);

    [LibraryImport(LibraryName, EntryPoint = "vice_drivecpu_get_pc")]
    public static partial ushort GetDrivePC(IntPtr instance, uint unit);

    [LibraryImport(LibraryName, EntryPoint = "vice_drive_set_true_emulation")]
    public static partial int SetDriveTrueEmulation(IntPtr instance, uint unit, int enabled);

    [LibraryImport(LibraryName, EntryPoint = "vice_drive_get_true_emulation")]
    public static partial int GetDriveTrueEmulation(IntPtr instance, uint unit);

    [LibraryImport(LibraryName, EntryPoint = "vice_drive_get_clock_residue")]
    public static partial int GetDriveClockResidue(IntPtr instance, uint unit, out ulong attachClk, out ulong detachClk, out ulong attachDetachClk);

    [LibraryImport(LibraryName, EntryPoint = "vice_drivecpu_get_cycle_accum")]
    public static partial ulong GetDriveCycleAccum(IntPtr instance, uint unit);

    [LibraryImport(LibraryName, EntryPoint = "vice_drivecpu_set_cycle_accum")]
    public static partial int SetDriveCycleAccum(IntPtr instance, uint unit, ulong value);

    [LibraryImport(LibraryName, EntryPoint = "vice_vic_get_state")]
    public static partial void GetVicState(IntPtr instance, ref ViceVicState state);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_capture_visible_frame")]
    public static partial int CaptureVisibleFrame(IntPtr instance, [Out] byte[] buffer, int length, out int width, out int height);

    // Per-pixel VIC oracle (PLAN-VICEPARITY-001 Phase 0 / TR-VIC-ORACLE-001): the
    // visible frame as raw VICE palette indices (one byte per pixel, 0x00-0x0F),
    // copied from the viciisc raster draw buffer that vicii-draw-cycle.c fills
    // 8 pixels per cycle. Index-exact comparison is palette-independent, so
    // parity ACs compare colour identity rather than RGB conversion.
    [LibraryImport(LibraryName, EntryPoint = "vice_vic_capture_frame_indices")]
    public static partial int CaptureVicFrameIndices(IntPtr instance, [Out] byte[] buffer, int length, out int width, out int height);

    [LibraryImport(LibraryName, EntryPoint = "vice_vic_get_graphics_priority_at_raster")]
    public static partial int GetGraphicsPriorityAtRaster(IntPtr instance, ushort rasterLine, [Out] byte[] buffer, int length);

    [LibraryImport(LibraryName, EntryPoint = "vice_cia_get_state")]
    public static partial void GetCiaState(IntPtr instance, int ciaIndex, ref ViceCiaState state);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_get_state")]
    public static partial void GetSidState(IntPtr instance, ref ViceSidState state);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_render_samples")]
    public static partial nuint RenderSidSamples(IntPtr instance, [Out] short[] buffer, nuint n, int deltaTCycles);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_engine_read")]
    public static partial byte ReadSidEngine(IntPtr instance, ushort addr);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_clock")]
    public static partial void ClockSid(IntPtr instance, int cycles);

    // Single-cycle reSID oracle (PLAN-VICEPARITY-001 Phase 0). Unlike vice_sid_clock,
    // which batches through clock(delta_t) and drops the envelope/waveform single-cycle
    // pipelines, the exact API drives reSID::SID::clock() one cycle at a time so managed
    // parity tests can assert bit-exact equality. Open syncs registers once; afterwards
    // drive writes through SidExactWrite only (a re-sync would clobber pipeline state).

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_exact_open")]
    public static partial int SidExactOpen(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_exact_reset")]
    public static partial void SidExactReset(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_exact_clock")]
    public static partial int SidExactClock(IntPtr instance, int cycles);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_exact_write")]
    public static partial void SidExactWrite(IntPtr instance, ushort addr, byte value);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_exact_read")]
    public static partial byte SidExactRead(IntPtr instance, ushort addr);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_exact_output")]
    public static partial short SidExactOutput(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_exact_get_state")]
    public static partial void SidExactGetState(IntPtr instance, ref ViceSidExactState state);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_exact_set_sampling")]
    public static partial int SidExactSetSampling(IntPtr instance, int method, double sampleFreq, double passFreq, double filterScale);

    [LibraryImport(LibraryName, EntryPoint = "vice_sid_exact_clock_buffered")]
    public static partial int SidExactClockBuffered(IntPtr instance, int cycles, [Out] short[] buffer, int bufferLength, out int cyclesRemaining);

    [LibraryImport(LibraryName, EntryPoint = "vice_interrupt_get_state")]
    public static partial void GetInterruptState(IntPtr instance, ref ViceInterruptState state);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_pipeline_state")]
    public static partial void GetCpuPipelineState(IntPtr instance, ref ViceCpuPipelineState state);

    public static IViceNative CreateInstance(string? modelSelector = null)
    {
        // Vic20 models route to the separate xvic oracle (vice_xvic.dll).
        if (ViceNativeXvic.IsVic20ModelSelector(modelSelector))
            return ViceNativeXvic.CreateInstance(modelSelector);

        if (!IsAvailable)
            throw new DllNotFoundException(AvailabilityMessage);

        var handle = string.IsNullOrWhiteSpace(modelSelector)
            ? Create()
            : CreateModel(modelSelector);

        if (handle == IntPtr.Zero)
            throw new InvalidOperationException($"Native VICE failed to create a machine for model '{modelSelector ?? "default"}'.");

        return new ViceNativeInstance(handle);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Acquire the C64 snapshot runtime without waiting under the native lock.</summary>
    internal static (int Status, IViceNative? Native) TryCreateSnapshotInstance(string modelSelector)
    {
        if (!IsAvailable)
            throw new DllNotFoundException(AvailabilityMessage);

        int status = TryCreateSnapshotModel(modelSelector, out var handle);
        return (status, status == 0 && handle != IntPtr.Zero ? new ViceNativeInstance(handle) : null);
    }

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_try_create_model", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int TryCreateSnapshotModel(string selector, out IntPtr handle);

    public static byte GetCpuRegister(IntPtr instance, int registerId)
    {
        return registerId switch
        {
            0 => GetA(instance),
            1 => GetX(instance),
            2 => GetY(instance),
            3 => GetP(instance),
            4 => GetS(instance),
            5 => (byte)(GetPC(instance) & 0xFF),
            6 => (byte)(GetPC(instance) >> 8),
            _ => throw new ArgumentOutOfRangeException(nameof(registerId), registerId, "Expected CPU register id 0-6.")
        };
    }

    public static void AttachCartridge(IntPtr instance, ReadOnlyMemory<byte> image, CartridgeMappingMode mappingMode)
    {
        if (image.IsEmpty)
            throw new ArgumentException("Cartridge image must not be empty.", nameof(image));

        var imageBytes = image.ToArray();
        fixed (byte* imagePointer = imageBytes)
        {
            var result = AttachCartridgeNative(instance, imagePointer, imageBytes.Length, (int)mappingMode);
            if (result != 0)
                throw new InvalidOperationException($"Native VICE failed to attach cartridge image. Error code: {result}.");
        }
    }

    public static byte PeekRam(IntPtr instance, ushort address) => PeekRamNative(instance, address);

    public static void AttachDisk(IntPtr instance, uint unit, uint drive, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Disk path is required.", nameof(path));

        var result = AttachDiskNative(instance, unit, drive, path);
        if (result != 0)
            throw new InvalidOperationException($"Native VICE failed to attach disk unit {unit}, drive {drive}, path '{path}'. Error code: {result}.");
    }

    public static void DetachDisk(IntPtr instance, uint unit, uint drive)
    {
        var result = DetachDiskNative(instance, unit, drive);
        if (result != 0)
            throw new InvalidOperationException($"Native VICE failed to detach disk unit {unit}, drive {drive}. Error code: {result}.");
    }

    public static void SetKeyboardMatrixKey(IntPtr instance, int row, int column, bool pressed)
    {
        var result = SetKeyboardMatrixKeyNative(instance, row, column, pressed ? 1 : 0);
        if (result != 0)
            throw new InvalidOperationException($"Native VICE failed to set keyboard matrix key row {row}, column {column}. Error code: {result}.");
    }

    /// <summary>Native layout for <c>vice_vic20_get_video_state</c> (Pack=1).</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ViceVic20VideoState
    {
        public uint Cycle;
        public ushort RasterLine;
        public byte RasterCycle;
        public byte Area;
        public byte FetchState;
        public byte TextCols;
        public byte TextLines;
        public byte YCounter;
        public byte RowCounter;
        public byte BlankThisLine;
        public byte LineWasBlank;
        public byte CharHeight;
        public ushort Memptr;
        public ushort MemptrInc;
        public fixed byte Regs[16];
        public fixed byte Cbuf[32];
        public fixed byte Gbuf[32];

        public readonly byte[] GetRegs()
        {
            fixed (byte* p = Regs)
                return new ReadOnlySpan<byte>(p, 16).ToArray();
        }

        public readonly byte[] GetCbuf()
        {
            fixed (byte* p = Cbuf)
                return new ReadOnlySpan<byte>(p, 32).ToArray();
        }

        public readonly byte[] GetGbuf()
        {
            fixed (byte* p = Gbuf)
                return new ReadOnlySpan<byte>(p, 32).ToArray();
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ViceVicState
    {
        public uint Cycle;
        public ushort RasterLine;
        public byte RasterCycle;
        public byte BadLine;
        public byte DisplayState;
        public byte SpriteDma;
        public fixed byte Registers[64];

        /// <summary>
        /// TR-LOCKSTEP-VSF-001: .vsf VIC-II module resume context beyond the
        /// register file (viciisc/vicii-snapshot.c). AllowBadLines is the DEN
        /// seen-at-line-$30 latch gating every badline (and BA-low CPU stall)
        /// for the rest of the frame; IdleState is the display/idle g-access
        /// state. Mirrors struct vice_vic_state in native/vice-shim.h.
        /// </summary>
        public byte AllowBadLines;
        public byte IdleState;

        /// <summary>
        /// Register file through native vicii_peek (vicii-mem.c:747-770): the
        /// CPU-visible debug view (unused-bit OR table, live raster in
        /// $D011/$D012, irq_status in $D019). <see cref="Registers"/> stays
        /// the RAW vicii.regs store. Mirrors struct vice_vic_state in
        /// native/vice-shim.h (field appended so prior offsets are unchanged).
        /// </summary>
        public fixed byte RegistersPeek[64];

        public readonly byte[] GetRegisters()
        {
            fixed (byte* registers = Registers)
            {
                return new ReadOnlySpan<byte>(registers, 64).ToArray();
            }
        }

        public readonly byte[] GetRegistersPeek()
        {
            fixed (byte* registers = RegistersPeek)
            {
                return new ReadOnlySpan<byte>(registers, 64).ToArray();
            }
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ViceCiaState
    {
        public byte PortA;
        public byte PortB;
        public byte DdrA;
        public byte DdrB;
        // Field order mirrors struct vice_cia_state in native/vice-shim.h; the
        // trailing TR-LOCKSTEP-VSF-001 latch/mask fields are appended below.
        public ushort TimerA;
        public ushort TimerB;
        public byte Icr;
        public byte Cra;
        public byte Crb;
        public byte InterruptFlag;

        /// <summary>TR-LOCKSTEP-VSF-001: Timer A reload latch (ciat_read_latch).</summary>
        public ushort TimerALatch;

        /// <summary>TR-LOCKSTEP-VSF-001: Timer B reload latch (ciat_read_latch).</summary>
        public ushort TimerBLatch;

        /// <summary>TR-LOCKSTEP-VSF-001: live CIA IRQ-output state (ciacore irq_enabled).</summary>
        public byte IrqLineActive;

        /// <summary>Padding; keeps the native struct mirror byte-exact.</summary>
        public byte Reserved;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ViceSidState
    {
        public fixed byte Registers[32];
        public fixed uint Accumulators[3];
        public fixed byte Envelopes[3];

        public uint FilterState;

        public readonly byte[] GetRegisters()
        {
            fixed (byte* registers = Registers)
            {
                return new ReadOnlySpan<byte>(registers, 32).ToArray();
            }
        }

        public readonly uint[] GetAccumulators()
        {
            fixed (uint* accumulators = Accumulators)
            {
                return new ReadOnlySpan<uint>(accumulators, 3).ToArray();
            }
        }

        public readonly byte[] GetEnvelopes()
        {
            fixed (byte* envelopes = Envelopes)
            {
                return new ReadOnlySpan<byte>(envelopes, 3).ToArray();
            }
        }
    }

    /// <summary>
    /// Full reSID internal state exported by the single-cycle oracle
    /// (vice_sid_exact_get_state). Field order and packing mirror
    /// struct vice_sid_exact_state in vice-shim.h byte for byte.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ViceSidExactState
    {
        public fixed byte Registers[32];
        public fixed uint Accumulator[3];
        public fixed uint ShiftRegister[3];
        public fixed uint ShiftRegisterReset[3];
        public fixed uint ShiftPipeline[3];
        public fixed uint FloatingOutputTtl[3];
        public fixed ushort PulseOutput[3];
        public fixed ushort RateCounter[3];
        public fixed ushort RateCounterPeriod[3];
        public fixed ushort ExponentialCounter[3];
        public fixed ushort ExponentialCounterPeriod[3];
        public fixed byte EnvelopeCounter[3];
        public fixed byte EnvelopeState[3];
        public fixed byte HoldZero[3];
        public fixed byte EnvelopePipeline[3];
        public byte BusValue;
        public uint BusValueTtl;
        public byte WritePipeline;
        public byte WriteAddress;
        public byte VoiceMask;
        // VICE-Sharp S9 parity probe: reSID internal filter state.
        // [0]=Vlp [1]=Vbp [2]=Vhp [3]=v1 [4]=v2 [5]=v3 [6]=sum [7]=mix
        // [8]=filter.output() [9]=Vlp_x [10]=Vlp_vc [11]=Vbp_x [12]=Vbp_vc [13]=Vddt_Vw_2
        public fixed int FilterProbe[9];

        public readonly int[] GetFilterProbe()
        {
            fixed (int* fp = FilterProbe)
            {
                return new ReadOnlySpan<int>(fp, 9).ToArray();
            }
        }

        public readonly byte[] GetRegisters()
        {
            fixed (byte* registers = Registers)
            {
                return new ReadOnlySpan<byte>(registers, 32).ToArray();
            }
        }

        public readonly uint[] GetAccumulators()
        {
            fixed (uint* accumulator = Accumulator)
            {
                return new ReadOnlySpan<uint>(accumulator, 3).ToArray();
            }
        }

        public readonly uint[] GetShiftRegisters()
        {
            fixed (uint* shiftRegister = ShiftRegister)
            {
                return new ReadOnlySpan<uint>(shiftRegister, 3).ToArray();
            }
        }

        public readonly uint[] GetShiftRegisterResets()
        {
            fixed (uint* srr = ShiftRegisterReset)
            {
                return new ReadOnlySpan<uint>(srr, 3).ToArray();
            }
        }

        public readonly uint[] GetShiftPipelines()
        {
            fixed (uint* sp = ShiftPipeline)
            {
                return new ReadOnlySpan<uint>(sp, 3).ToArray();
            }
        }

        public readonly byte[] GetEnvelopeCounters()
        {
            fixed (byte* envelopeCounter = EnvelopeCounter)
            {
                return new ReadOnlySpan<byte>(envelopeCounter, 3).ToArray();
            }
        }

        public readonly ushort[] GetRateCounters()
        {
            fixed (ushort* rateCounter = RateCounter)
            {
                return new ReadOnlySpan<ushort>(rateCounter, 3).ToArray();
            }
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ViceInterruptState
    {
        public byte IrqAsserted;
        public byte NmiAsserted;
        public byte GlobalPending;
        public byte IrqSourceCount;
        public byte NmiSourceCount;
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001: x64sc main-CPU resume/pipeline state, mirroring
    /// <c>struct vice_cpu_pipeline_state</c> in native/vice-shim.h byte for byte
    /// (1-byte packing). Carries the .vsf-restored in-flight context beyond the
    /// plain register file: the MAINCPU module's last_opcode_info and BA-low
    /// stall flags (mainc64cpu.c maincpu_snapshot_read_module), the C64MEM
    /// module's 6510 processor port (c64memsnapshot.c; dir/data written values
    /// plus the effective read values that select ROM/IO banking), and the
    /// interrupt-status clocks (interrupt.c snapshot sub-modules).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ViceCpuPipelineState
    {
        public ulong Clk;
        public uint LastOpcodeInfo;
        public uint BaLowFlags;
        public byte PportData;
        public byte PportDir;
        public byte PportDataRead;
        public byte PportDirRead;
        public uint GlobalPendingInt;
        public ulong IrqClk;
        public ulong NmiClk;
        public ulong IrqDelayCycles;
        public ulong NmiDelayCycles;
    }

    private static string? FindLibraryPath()
    {
        // Evaluated once through ResolvedLibraryPath; this is the probe behind IsAvailable, AvailabilityMessage
        // and CreateInstance, so it is recorded by the D2 load detector (round 7 N24).
        string? result = null;
        foreach (var candidatePath in EnumerateCandidateLibraryPaths())
        {
            result = TryCreateRelocatedRuntime(candidatePath, out var relocatedPath) ? relocatedPath : candidatePath;
            break;
        }

        NativeLoadAudit.Record(LibraryName, result, result is null ? NativeLoadAudit.Unresolved : NativeLoadAudit.Resolved);
        return result;
    }

    private static IEnumerable<string> EnumerateCandidateLibraryPaths()
    {
        foreach (var root in EnumerateSearchRoots(AppContext.BaseDirectory))
        {
            foreach (var relativeDirectory in RelativeSearchDirectories)
            {
                var candidateDirectory = Path.Combine(root, relativeDirectory);
                foreach (var libraryName in AlternateLibraryNames)
                {
                    foreach (var fileName in GetCandidateFileNames(libraryName))
                    {
                        var candidatePath = Path.Combine(candidateDirectory, fileName);
                        if (File.Exists(candidatePath))
                            yield return candidatePath;
                    }
                }
            }
        }
    }

    private static bool TryCreateRelocatedRuntime(string sourceLibraryPath, out string relocatedLibraryPath)
    {
        relocatedLibraryPath = string.Empty;

        if (!ViceDataPathResolver.TryFindDataRoot(out var dataRoot))
            return false;

        try
        {
            var sourceDirectory = Path.GetDirectoryName(sourceLibraryPath);
            if (string.IsNullOrWhiteSpace(sourceDirectory))
                return false;

            var runtimeDirectory = Path.Combine(
                Path.GetTempPath(),
                "ViceSharpNative",
                CreateRuntimeDirectoryName(sourceLibraryPath, dataRoot));
            Directory.CreateDirectory(runtimeDirectory);
            CopyNativeRuntimeFiles(sourceDirectory, runtimeDirectory);

            var expectedDataDirectory = Path.Combine(runtimeDirectory, "vice", "vice", "data");
            if (!Directory.Exists(expectedDataDirectory))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(expectedDataDirectory)!);
                Directory.CreateSymbolicLink(expectedDataDirectory, dataRoot);
            }

            // Accept C64 or VIC20 ROM trees (multi-machine native oracles).
            if (!Directory.Exists(Path.Combine(expectedDataDirectory, "C64"))
                && !Directory.Exists(Path.Combine(expectedDataDirectory, "VIC20")))
            {
                return false;
            }

            relocatedLibraryPath = Path.Combine(runtimeDirectory, Path.GetFileName(sourceLibraryPath));
            return File.Exists(relocatedLibraryPath);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (PlatformNotSupportedException)
        {
            return false;
        }
    }

    private static string CreateRuntimeDirectoryName(string sourceLibraryPath, string dataRoot)
    {
        var sourceInfo = new FileInfo(sourceLibraryPath);
        var input = $"{sourceInfo.FullName}|{sourceInfo.LastWriteTimeUtc.Ticks}|{sourceInfo.Length}|{dataRoot}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)))[..16];
    }

    private static void CopyNativeRuntimeFiles(string sourceDirectory, string runtimeDirectory)
    {
        foreach (var sourcePath in Directory.EnumerateFiles(sourceDirectory, "*.dll", SearchOption.TopDirectoryOnly))
        {
            var destinationPath = Path.Combine(runtimeDirectory, Path.GetFileName(sourcePath));
            var sourceInfo = new FileInfo(sourcePath);
            var destinationInfo = new FileInfo(destinationPath);
            if (destinationInfo.Exists &&
                destinationInfo.Length == sourceInfo.Length &&
                destinationInfo.LastWriteTimeUtc >= sourceInfo.LastWriteTimeUtc)
            {
                continue;
            }

            File.Copy(sourcePath, destinationPath, overwrite: true);
            File.SetLastWriteTimeUtc(destinationPath, sourceInfo.LastWriteTimeUtc);
        }
    }

    private static IEnumerable<string> EnumerateSearchRoots(string startingDirectory)
    {
        var current = new DirectoryInfo(startingDirectory);
        while (current is not null)
        {
            yield return current.FullName;
            current = current.Parent;
        }
    }

    private static IEnumerable<string> GetCandidateFileNames(string baseName)
    {
        if (OperatingSystem.IsWindows())
        {
            yield return $"{baseName}.dll";
            yield break;
        }

        if (OperatingSystem.IsMacOS())
        {
            yield return $"lib{baseName}.dylib";
            yield return $"{baseName}.dylib";
            yield break;
        }

        yield return $"lib{baseName}.so";
        yield return $"{baseName}.so";
    }

    private sealed partial class ViceNativeInstance : IViceNative
    {
        private readonly IntPtr _instance;
        private long _cycleBaseline;

        public ViceNativeInstance(IntPtr instance)
        {
            _instance = instance;
        }

        public void Reset()
        {
            ResetNative(_instance);
            _cycleBaseline = ReadNativeCycle();
        }

        public void Step() => StepNative(_instance);

        public int ReadSnapshot(string path)
        {
            var result = ReadSnapshotNative(_instance, path);
            // Re-baseline so GetState().Cycle counts forward from the loaded
            // state, mirroring Reset().
            _cycleBaseline = ReadNativeCycle();
            return result;
        }

        public int WriteSnapshot(string path) => WriteSnapshotNative(_instance, path);

        public void AttachCartridge(ReadOnlyMemory<byte> image, CartridgeMappingMode mappingMode)
        {
            ViceNative.AttachCartridge(_instance, image, mappingMode);
        }

        public void AttachDisk(uint unit, uint drive, string path)
        {
            ViceNative.AttachDisk(_instance, unit, drive, path);
        }

        public void DetachDisk(uint unit, uint drive)
        {
            ViceNative.DetachDisk(_instance, unit, drive);
        }

        public void SetKeyboardMatrixKey(int row, int column, bool pressed)
        {
            ViceNative.SetKeyboardMatrixKey(_instance, row, column, pressed);
        }

        public int FeedKeyboardBuffer(ReadOnlySpan<byte> petscii)
            => KbdbufFeedNative(_instance, petscii, petscii.Length);

        public void FlushKeyboardBuffer() => KbdbufFlushNative(_instance);

        public int Autostart(string path) => AutostartNative(_instance, path);

        public bool AutostartInProgress() => AutostartInProgressNative(_instance) != 0;

        public void StepCycles(uint cycles) => StepCyclesNative(_instance, cycles);

        public byte PeekRam(ushort address) => PeekRamNative(_instance, address);

        /// <inheritdoc />
        /// <remarks>C64 path: physical RAM peek (I/O uses dedicated CIA/VIC APIs).</remarks>
        public byte PeekBus(ushort address) => PeekRamNative(_instance, address);

        /// <inheritdoc />
        public void WriteBus(ushort address, byte value) => WriteMemory(_instance, address, value);

        public MachineState GetState()
        {
            return new MachineState
            {
                A = GetA(_instance),
                X = GetX(_instance),
                Y = GetY(_instance),
                S = GetS(_instance),
                P = GetP(_instance),
                PC = GetPC(_instance),
                Cycle = Math.Max(0, ReadNativeCycle() - _cycleBaseline)
            };
        }

        public NativeVicState GetVicState()
        {
            var state = new ViceVicState();
            global::ViceSharp.Core.ViceNative.GetVicState(_instance, ref state);

            return new NativeVicState
            {
                Cycle = state.Cycle,
                RasterLine = state.RasterLine,
                RasterCycle = state.RasterCycle,
                BadLine = state.BadLine,
                DisplayState = state.DisplayState,
                SpriteDma = state.SpriteDma,
                Registers = state.GetRegisters(),
                AllowBadLines = state.AllowBadLines,
                IdleState = state.IdleState
            };
        }

        public bool TryCaptureVisibleFrame(byte[] bgraBuffer, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (bgraBuffer is null || bgraBuffer.Length < 4)
                return false;
            var res = CaptureVisibleFrame(_instance, bgraBuffer, bgraBuffer.Length, out width, out height);
            return res != 0 && width > 0 && height > 0;
        }

        public bool TryCaptureFrameIndices(byte[] indexBuffer, out int width, out int height)
        {
            // C64 path: index capture uses vice_vic_capture_frame_indices when available.
            width = 0;
            height = 0;
            return false;
        }

        public int RenderVic20Samples(short[] buffer, int sampleRate, int cyclesPerSec, int deltaTCycles)
            => 0; // C64 SID path uses vice_sid_render_samples; VIC-I is xvic-only.

        public Vic20VideoLockstepState GetVic20VideoState()
            => throw new NotSupportedException("VIC-I video lockstep export is only available on the xvic (VIC-20) oracle.");

        public NativeCiaState GetCiaState(int ciaIndex)
        {
            var state = new ViceCiaState();
            global::ViceSharp.Core.ViceNative.GetCiaState(_instance, ciaIndex, ref state);

            return new NativeCiaState
            {
                PortA = state.PortA,
                PortB = state.PortB,
                DdrA = state.DdrA,
                DdrB = state.DdrB,
                TimerA = state.TimerA,
                TimerB = state.TimerB,
                TimerALatch = state.TimerALatch,
                TimerBLatch = state.TimerBLatch,
                Cra = state.Cra,
                Crb = state.Crb,
                InterruptFlags = state.InterruptFlag,
                IrqMask = (byte)(state.Icr & 0x7F)
            };
        }

        public NativeCpuPipelineState GetCpuPipelineState()
        {
            var state = new ViceCpuPipelineState();
            global::ViceSharp.Core.ViceNative.GetCpuPipelineState(_instance, ref state);

            return new NativeCpuPipelineState
            {
                Clk = state.Clk,
                LastOpcodeInfo = state.LastOpcodeInfo,
                BaLowFlags = state.BaLowFlags,
                PportData = state.PportData,
                PportDir = state.PportDir,
                PportDataRead = state.PportDataRead,
                PportDirRead = state.PportDirRead,
                GlobalPendingInt = state.GlobalPendingInt,
                IrqClk = state.IrqClk,
                NmiClk = state.NmiClk,
                IrqDelayCycles = state.IrqDelayCycles,
                NmiDelayCycles = state.NmiDelayCycles
            };
        }

        public void Dispose()
        {
            Destroy(_instance);
        }

        private long ReadNativeCycle()
        {
            var state = new ViceVicState();
            global::ViceSharp.Core.ViceNative.GetVicState(_instance, ref state);
            return state.Cycle;
        }
    }
}
