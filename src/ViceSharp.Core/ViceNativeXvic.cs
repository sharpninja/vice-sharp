using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;
using ViceSharp.RomFetch;

namespace ViceSharp.Core;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Native VICE xvic (VIC-20) library interop binding (vice_xvic.dll).
/// Separate from <see cref="ViceNative"/> / vice_x64 because VICE machine
/// globals cannot share a process image between C64SC and VIC20.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-LOCKSTEP-VSF-001 ac-03. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public static unsafe partial class ViceNativeXvic
{
    internal const string LibraryName = "vice_xvic";
    private static readonly string[] AlternateLibraryNames = ["vice_xvic"];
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

    // DllImport resolver is installed once on the Core assembly by ViceNative
    // (combined vice_x64 + vice_xvic). Do not call SetDllImportResolver here; make sure it ran.
    static ViceNativeXvic()
    {
        ViceNative.EnsureResolverInstalled();
    }

    public static bool IsAvailable => ResolvedLibraryPath.Value is not null;

    /// <summary>Absolute path of the resolved vice_xvic library, or null.</summary>
    public static string? ResolvedPath => ResolvedLibraryPath.Value;
    public static string AvailabilityMessage => ResolvedLibraryPath.Value is { } path
        ? $"Native VICE xvic library resolved at '{path}'."
        : "Native VICE xvic library not found. The shim builders were retired (PLAN-NATIVERESTORE-001 R2 A); tests bound to 'vice_xvic' are ShimLegacy until Phase F rebinds them to the observer binaries.";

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

    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Pass the saved drive topology before xvic reads the VSF.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_machine_prepare_snapshot")]
    private static partial int PrepareSnapshotNative(IntPtr instance, int unusedViciiModel, uint driveNoneMask);

    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Copy a paused motherboard VIA context.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_vic20_via")]
    private static partial int ReadSnapshotViaNative(IntPtr instance, int chip, ViceNative.SnapshotViaAbi* state);

    /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Get restored VIC-20 joystick lines and the selector.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_vic20_joyport")]
    private static partial int ReadSnapshotJoyportNative(IntPtr instance, out int selector, out byte buttons);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Read the rest of the stock VIC-I continuation.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_vic20_video_aux")]
    private static partial int ReadSnapshotVideoAuxNative(IntPtr instance, Vic20NativeVideoAux* video);

    /// <summary>2026-11-27, ac-vic20-native-board-rom. Copy the stock reader's live VIC-20 ROM arrays.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_vic20_rom")]
    private static partial int ReadSnapshotRomNative(IntPtr instance, byte* rom, uint capacity);

    /// <summary>2026-11-27, ac-vic20-native-public-ready-restore. Read paused host IEC pulls.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_vic20_iec")]
    private static partial int ReadSnapshotIecNative(IntPtr instance, out byte value);

    // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-1540-export.
    // The shared NMOS drive layout is exported by each native library.
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_cpu")]
    private static partial int ReadSnapshotDriveCpuNative(IntPtr instance, int unit, ViceNative.Snapshot1541CpuAbi* state);

    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_via")]
    private static partial int ReadSnapshotDriveViaNative(IntPtr instance, int unit, int chip, ViceNative.SnapshotViaAbi* state);

    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_mechanism")]
    private static partial int ReadSnapshotDriveMechanismNative(IntPtr instance, int unit,
        ViceNative.Snapshot1541MechanismAbi* state);

    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_gcr_track")]
    private static partial int ReadSnapshotDriveTrackNative(IntPtr instance, int unit, uint slot, byte* data,
        uint capacity, uint* written);

    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_1541_rotation")]
    private static partial int ReadSnapshotDriveRotationNative(IntPtr instance, int unit,
        ViceNative.Snapshot1541RotationAbi* state);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Read the same pinned first-port Datasette ABI on xvic.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_tape")]
    private static partial int ReadSnapshotTapeNative(IntPtr instance, ViceNative.SnapshotTapeAbi* state,
        byte* image, uint capacity);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Read the first-port selector and empty motor controls.</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_snapshot_get_c64_tape_port")]
    private static partial int ReadSnapshotTapePortNative(IntPtr instance, out int active, out int device,
        out int motor, out int emptyMode);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_write_snapshot", StringMarshalling = StringMarshalling.Utf8)]
    public static partial int WriteSnapshotNative(IntPtr instance, string path);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_peek_ram")]
    private static partial byte PeekRamNative(IntPtr instance, ushort address);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_peek_bus")]
    private static partial byte PeekBusNative(IntPtr instance, ushort address);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_write")]
    private static partial void WriteMemoryNative(IntPtr instance, ushort address, byte value);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_attach_disk", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int AttachDiskNative(IntPtr instance, uint unit, uint drive, string path);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_detach_disk")]
    private static partial int DetachDiskNative(IntPtr instance, uint unit, uint drive);

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_set_keyboard_matrix_key")]
    private static partial int SetKeyboardMatrixKeyNative(IntPtr instance, int row, int column, int pressed);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_a")]
    public static partial byte GetA(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_x")]
    public static partial byte GetX(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_y")]
    public static partial byte GetY(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_p")]
    public static partial byte GetP(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_sp")]
    public static partial byte GetS(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_pc")]
    public static partial ushort GetPC(IntPtr instance);

    [LibraryImport(LibraryName, EntryPoint = "vice_vic_get_state")]
    public static partial void GetVicState(IntPtr instance, ref ViceNative.ViceVicState state);

    [LibraryImport(LibraryName, EntryPoint = "vice_vic20_get_video_state")]
    public static partial void GetVic20VideoState(IntPtr instance, ref ViceNative.ViceVic20VideoState state);

    /// <summary>
    /// Capture the visible VIC-I canvas as BGRA (palette-expanded).
    /// Returns non-zero on success. PAL normal is 448x284.
    /// </summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_machine_capture_visible_frame")]
    public static partial int CaptureVisibleFrame(IntPtr instance, [Out] byte[] buffer, int length, out int width, out int height);

    /// <summary>Capture palette-index frame (one byte per pixel).</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_vic_capture_frame_indices")]
    public static partial int CaptureFrameIndices(IntPtr instance, [Out] byte[] buffer, int length, out int width, out int height);

    /// <summary>VIC-I mono PCM capture (vic_sound_oracle_render).</summary>
    [LibraryImport(LibraryName, EntryPoint = "vice_vic20_render_samples")]
    public static partial int RenderVic20SamplesNative(
        IntPtr instance, [Out] short[] buffer, int length, int speed, int cyclesPerSec, int deltaTCycles);

    [LibraryImport(LibraryName, EntryPoint = "vice_cpu_get_pipeline_state")]
    public static partial void GetCpuPipelineState(IntPtr instance, ref ViceNative.ViceCpuPipelineState state);

    [LibraryImport(LibraryName, EntryPoint = "vice_cia_get_state")]
    public static partial void GetCiaState(IntPtr instance, int ciaIndex, ref ViceNative.ViceCiaState state);

    public static bool IsVic20ModelSelector(string? modelSelector)
    {
        if (string.IsNullOrWhiteSpace(modelSelector))
            return false;

        return modelSelector.Equals("vic20", StringComparison.OrdinalIgnoreCase)
            || modelSelector.Equals("vic20pal", StringComparison.OrdinalIgnoreCase)
            || modelSelector.Equals("vic20ntsc", StringComparison.OrdinalIgnoreCase)
            || modelSelector.Equals("xvic", StringComparison.OrdinalIgnoreCase)
            || modelSelector.Equals("vic21", StringComparison.OrdinalIgnoreCase)
            || modelSelector.Equals("vic1001", StringComparison.OrdinalIgnoreCase)
            || modelSelector.Equals("supervic", StringComparison.OrdinalIgnoreCase);
    }

    public static IViceNative CreateInstance(string? modelSelector = null)
    {
        if (!IsAvailable)
            throw new DllNotFoundException(AvailabilityMessage);

        var handle = string.IsNullOrWhiteSpace(modelSelector)
            ? Create()
            : CreateModel(modelSelector);

        if (handle == IntPtr.Zero)
            throw new InvalidOperationException($"Native VICE xvic failed to create a machine for model '{modelSelector ?? "default"}'.");

        return new Vic20NativeInstance(handle);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Acquire the independent xvic singleton using the snapshot ABI.</summary>
    internal static (int Status, IViceNative? Native) TryCreateSnapshotInstance(string modelSelector)
    {
        if (!IsAvailable)
            throw new DllNotFoundException(AvailabilityMessage);

        int status = TryCreateSnapshotModel(modelSelector, out var handle);
        return (status, status == 0 && handle != IntPtr.Zero ? new Vic20NativeInstance(handle) : null);
    }

    [LibraryImport(LibraryName, EntryPoint = "vice_machine_try_create_model", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int TryCreateSnapshotModel(string selector, out IntPtr handle);

    private static string? FindLibraryPath()
    {
        // Evaluated once through ResolvedLibraryPath (IsAvailable, ResolvedPath, AvailabilityMessage,
        // CreateInstance); recorded by the PLAN-NATIVERESTORE-001 D2 load detector (round 7 N24).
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
            // Test bin often has only vice_xvic.dll; MinGW deps (libstdc++-6, zlib1, …)
            // live next to the authoritative build under repo native/. Walk parents.
            foreach (var root in EnumerateSearchRoots(sourceDirectory))
            {
                var repoNative = Path.Combine(root, "native");
                if (!Directory.Exists(repoNative))
                    continue;
                if (string.Equals(Path.GetFullPath(sourceDirectory), Path.GetFullPath(repoNative), StringComparison.OrdinalIgnoreCase))
                    continue;
                CopyNativeRuntimeFiles(repoNative, runtimeDirectory);
                break;
            }

            var expectedDataDirectory = Path.Combine(runtimeDirectory, "vice", "vice", "data");
            if (!Directory.Exists(expectedDataDirectory))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(expectedDataDirectory)!);
                Directory.CreateSymbolicLink(expectedDataDirectory, dataRoot);
            }

            // Vic20 ROMs live under VIC20/; accept either C64 or VIC20 tree.
            if (!Directory.Exists(Path.Combine(expectedDataDirectory, "VIC20"))
                && !Directory.Exists(Path.Combine(expectedDataDirectory, "C64")))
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
        var input = $"{sourceInfo.FullName}|{sourceInfo.LastWriteTimeUtc.Ticks}|{sourceInfo.Length}|{dataRoot}|xvic";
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

    private sealed class Vic20NativeInstance : IViceNative, IVic20NativeSnapshotRuntime
    {
        private readonly IntPtr _instance;
        private long _cycleBaseline;

        public Vic20NativeInstance(IntPtr instance)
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
            _cycleBaseline = ReadNativeCycle();
            return result;
        }

        public int WriteSnapshot(string path) => WriteSnapshotNative(_instance, path);

        /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Keep xvic's selected model and prepare its drive graph.</summary>
        public void PrepareSnapshot(uint driveNoneMask)
        {
            if (PrepareSnapshotNative(_instance, -1, driveNoneMask) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeReadFailed,
                    "The pinned xvic runtime rejected the saved drive preconditions.");
        }

        /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Copy the actual installed CPU, RAM, VIC-I and VIA contexts.</summary>
        public Vic20NativeSnapshotState ReadSnapshotBoard(bool includesRom)
        {
            var pipeline = GetCpuPipelineState();
            var cpu = GetState();
            var video = GetVic20VideoState();
            Vic20NativeVideoAux videoAux;
            if (pipeline.Clk > long.MaxValue || video.Cycle != (uint)pipeline.Clk
                || ReadSnapshotVideoAuxNative(_instance, &videoAux) != 1)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned xvic runtime did not export VIC-I at the paused CPU clock.");
            var via1 = ReadSnapshotVia(0, pipeline.Clk);
            var via2 = ReadSnapshotVia(1, pipeline.Clk);
            if (ReadSnapshotJoyportNative(_instance, out int selector, out byte buttons) != 1)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned xvic runtime did not export the loaded control port.");
            if (ReadSnapshotIecNative(_instance, out byte iecPulls) != 1 || (iecPulls & ~0x83) != 0)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned xvic runtime did not export the loaded host IEC pins.");
            var (tape, tapePort) = ViceNative.ReadNativeTape(_instance, ReadSnapshotTapeNative, ReadSnapshotTapePortNative);
            var drives = new ViceNative.SnapshotIecDriveReader(_instance, "xvic", ReadSnapshotDriveCpuNative,
                ReadSnapshotDriveViaNative, ReadSnapshotDriveMechanismNative, ReadSnapshotDriveTrackNative,
                ReadSnapshotDriveRotationNative).Read();
            const int addressCount = 0x10000;
            var ram = ImmutableArray.CreateBuilder<byte>(addressCount);
            for (int address = 0; address < addressCount; address++)
                ram.Add(PeekRam((ushort)address));
            return new(cpu with { Cycle = (long)pipeline.Clk }, pipeline,
                Vic20NativeVideoContinuation.Detach(video, videoAux), via1, via2, ram.MoveToImmutable(), new(selector, buttons),
                tape, tapePort, includesRom ? ReadSnapshotRom() : null, drives, iecPulls);
        }

        /// <summary>2026-11-27, ac-vic20-native-board-rom. Detach the full ROM images from the loaded native lease.</summary>
        /// <remarks>2026-12-22, ac-vic20-native-kernal-fetch-rom. Keep the stock translated KERNAL after the three mapped ROM images.</remarks>
        private NativeBoardRomImages ReadSnapshotRom()
        {
            byte[] rom = new byte[NativeBoardRomImages.ImageSize + NativeBoardRomImages.BasicAndKernalSize];
            fixed (byte* data = rom)
            {
                if (ReadSnapshotRomNative(_instance, data, (uint)rom.Length) != 1)
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                        "The pinned xvic runtime did not export the loaded system ROM images.");
            }
            return NativeBoardRomImages.Detach(rom.AsSpan(0, NativeBoardRomImages.ImageSize)) with
            {
                KernalFetch = ImmutableArray.Create(rom.AsSpan(NativeBoardRomImages.ImageSize))
            };
        }

        /// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Require the VIA anchor from the same board clock.</summary>
        private NativeViaContinuation ReadSnapshotVia(int chip, ulong cpuClock)
        {
            ViceNative.SnapshotViaAbi state;
            if (ReadSnapshotViaNative(_instance, chip, &state) != 1 || state.Clock != cpuClock)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    $"The pinned xvic runtime did not export VIA{chip + 1} at the paused CPU clock.");
            return state.ToContinuation();
        }

        public void AttachCartridge(ReadOnlyMemory<byte> image, CartridgeMappingMode mappingMode)
            => throw new NotSupportedException("Vic20 native cartridge attach is not wired in N0 (use later cart slice).");

        public void AttachDisk(uint unit, uint drive, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Disk path is required.", nameof(path));

            var result = AttachDiskNative(_instance, unit, drive, path);
            if (result != 0)
                throw new InvalidOperationException($"Native VICE xvic failed to attach disk unit {unit}, drive {drive}, path '{path}'. Error code: {result}.");
        }

        public void DetachDisk(uint unit, uint drive)
        {
            var result = DetachDiskNative(_instance, unit, drive);
            if (result != 0)
                throw new InvalidOperationException($"Native VICE xvic failed to detach disk unit {unit}, drive {drive}. Error code: {result}.");
        }

        public void SetKeyboardMatrixKey(int row, int column, bool pressed)
        {
            var result = SetKeyboardMatrixKeyNative(_instance, row, column, pressed ? 1 : 0);
            if (result != 0)
                throw new InvalidOperationException($"Native VICE xvic failed to set keyboard matrix key ({row},{column}). Error code: {result}.");
        }

        public int FeedKeyboardBuffer(ReadOnlySpan<byte> petscii) => -1;

        public void FlushKeyboardBuffer() { }

        public int Autostart(string path) => -1;

        public bool AutostartInProgress() => false;

        public void StepCycles(uint cycles)
        {
            for (uint i = 0; i < cycles; i++)
                Step();
        }

        public byte PeekRam(ushort address) => PeekRamNative(_instance, address);

        /// <inheritdoc />
        public byte PeekBus(ushort address) => PeekBusNative(_instance, address);

        /// <inheritdoc />
        public void WriteBus(ushort address, byte value) => WriteMemoryNative(_instance, address, value);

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
            var state = new ViceNative.ViceVicState();
            ViceNativeXvic.GetVicState(_instance, ref state);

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

        public Vic20VideoLockstepState GetVic20VideoState()
        {
            var state = new ViceNative.ViceVic20VideoState();
            ViceNativeXvic.GetVic20VideoState(_instance, ref state);
            return new Vic20VideoLockstepState
            {
                Cycle = state.Cycle,
                RasterLine = state.RasterLine,
                RasterCycle = state.RasterCycle,
                Area = state.Area,
                FetchState = state.FetchState,
                TextCols = state.TextCols,
                TextLines = state.TextLines,
                YCounter = state.YCounter,
                RowCounter = state.RowCounter,
                BlankThisLine = state.BlankThisLine,
                LineWasBlank = state.LineWasBlank,
                CharHeight = state.CharHeight,
                Memptr = state.Memptr,
                MemptrInc = state.MemptrInc,
                Regs = state.GetRegs(),
                Cbuf = state.GetCbuf(),
                Gbuf = state.GetGbuf(),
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
            width = 0;
            height = 0;
            if (indexBuffer is null || indexBuffer.Length < 1)
                return false;
            var res = CaptureFrameIndices(_instance, indexBuffer, indexBuffer.Length, out width, out height);
            return res != 0 && width > 0 && height > 0;
        }

        public int RenderVic20Samples(short[] buffer, int sampleRate, int cyclesPerSec, int deltaTCycles)
        {
            if (buffer is null || buffer.Length < 1 || sampleRate <= 0 || cyclesPerSec <= 0)
                return 0;
            return RenderVic20SamplesNative(
                _instance, buffer, buffer.Length, sampleRate, cyclesPerSec, deltaTCycles);
        }

        public NativeCiaState GetCiaState(int ciaIndex)
        {
            // Vic20 has VIA not CIA; export zeros for interface parity.
            var state = new ViceNative.ViceCiaState();
            ViceNativeXvic.GetCiaState(_instance, ciaIndex, ref state);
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
            var state = new ViceNative.ViceCpuPipelineState();
            ViceNativeXvic.GetCpuPipelineState(_instance, ref state);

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
            ViceNativeXvic.Destroy(_instance);
        }

        private long ReadNativeCycle()
        {
            var state = new ViceNative.ViceVicState();
            ViceNativeXvic.GetVicState(_instance, ref state);
            return state.Cycle;
        }
    }
}
