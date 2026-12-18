using System.IO;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Core;
using ViceSharp.Core.Media;
using ViceSharp.Host.Audio;
using ViceSharp.Protocol;
using ViceSharp.RomFetch;

namespace ViceSharp.Host.Runtime;

public sealed class DefaultEmulatorRuntimeFactory : IEmulatorRuntimeFactory
{
    private readonly IArchitectureBuilder _architectureBuilder;
    private readonly IReadOnlyDictionary<string, IArchitectureDescriptor> _descriptors;
    private readonly string _defaultArchitectureId;

    // Live sound-recording tap installed in the SID -> output path for sessions
    // this factory builds (FR-MED-003). Null for the explicit-builder ctors used
    // by headless test rigs. Created once and shared by every session this
    // factory creates (one interactive session at a time in practice).
    private readonly CaptureAudioTap? _audioTap;

    public DefaultEmulatorRuntimeFactory()
        : this(CreateDefaultAudioTap())
    {
    }

    /// <summary>
    /// FIX-XNOAUDIO-001: composes the default factory around an EXTERNALLY created live
    /// audio backend (the UWP head's XAudio2 tap; the desktop path creates its own via
    /// <see cref="CreateDefaultAudioTap"/>). An already-tapped backend passes through;
    /// a raw device backend is wrapped so capture keeps working; <c>null</c> stays silent.
    /// </summary>
    /// <param name="audioBackend">The live audio backend, or <c>null</c> for silence.</param>
    public DefaultEmulatorRuntimeFactory(IAudioBackend? audioBackend)
        : this(audioBackend as CaptureAudioTap
            ?? (audioBackend is null ? null : new CaptureAudioTap(audioBackend)))
    {
    }

    private DefaultEmulatorRuntimeFactory(CaptureAudioTap? audioTap)
        : this(CreateDefaultArchitectureBuilder(audioTap), CreateDefaultDescriptors(), CreateDefaultArchitectureId())
    {
        _audioTap = audioTap;
    }

    public DefaultEmulatorRuntimeFactory(
        IArchitectureBuilder architectureBuilder,
        IEnumerable<IArchitectureDescriptor> descriptors)
        : this(architectureBuilder, descriptors, MinimalHostArchitectureDescriptor.ArchitectureId)
    {
    }

    public DefaultEmulatorRuntimeFactory(
        IArchitectureBuilder architectureBuilder,
        IEnumerable<IArchitectureDescriptor> descriptors,
        string defaultArchitectureId)
    {
        ArgumentNullException.ThrowIfNull(architectureBuilder);
        ArgumentNullException.ThrowIfNull(descriptors);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultArchitectureId);

        _architectureBuilder = architectureBuilder;
        _defaultArchitectureId = defaultArchitectureId;
        _descriptors = descriptors
            .SelectMany(CreateDescriptorKeys)
            .GroupBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Descriptor, StringComparer.OrdinalIgnoreCase);
    }

    public EmulatorRuntimeSession Create(CreateEmulatorSessionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Create(
            request,
            request.TrueDrive,
            request.TrueDriveDevice,
            string.IsNullOrWhiteSpace(request.TrueDriveDiskImagePath) ? null : request.TrueDriveDiskImagePath);
    }

    /// <summary>
    /// FR-DRVTRUE-001: create a session, optionally as a cycle-accurate
    /// true-drive rig. A supported C64 in simulated mode uses its virtual IEC
    /// resources. True-drive mode connects a C64 or VIC-20 to its profile's drive
    /// through a <see cref="CoordinatorMachine"/>.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-true-drive-iec.
    /// </summary>
        /// <param name="request">The original host request.</param>
    /// <param name="trueDrive">Whether to use the true-drive coordinator.</param>
    /// <param name="driveDevice">The requested drive unit, defaulting to 8.</param>
    /// <param name="diskImagePath">The optional initial disk path.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: FR-DRVTRUE-001/ac-04. Factor machine construction after descriptor selection; preserve all request defaults and initial attachment ordering.</remarks>
    public EmulatorRuntimeSession Create(
        CreateEmulatorSessionRequest request,
        bool trueDrive,
        int driveDevice = 8,
        string? diskImagePath = null)
    {
        ArgumentNullException.ThrowIfNull(request);

        var architectureId = string.IsNullOrWhiteSpace(request.ArchitectureId) ? _defaultArchitectureId : request.ArchitectureId;

        if (!_descriptors.TryGetValue(architectureId, out var descriptor))
            throw new InvalidOperationException($"Architecture '{architectureId}' is not registered.");

        // FR-IECVDRIVE-001 ac-c64-clocked-simulated-unit-mode. Stock mapped
        // traps service the runtime's two virtual slots on CPU instruction fetches.
        if (!trueDrive && descriptor is C64Descriptor c64
            && c64.Profile.SystemCore is C64SystemCoreDefinition
                { UseStagedCpu: true, IecBusConnected: true, RomTrapDriveMask: 0 } c64Core)
        {
            descriptor = new C64Descriptor(c64.Profile with
            {
                CoreDefinition = c64Core with { RomTrapDriveMask = 0x0300 }
            });
        }

        // VIC-20 xvic -memory override (settings / create request).
        var memorySpec = string.IsNullOrWhiteSpace(request.Vic20MemorySpec) ? "none" : request.Vic20MemorySpec.Trim();
        if (descriptor is Vic20Descriptor vic20Base
            && !string.IsNullOrWhiteSpace(request.Vic20MemorySpec)
            && ViceSharp.Core.Vic20.Vic20MemoryLayout.TryParseMemorySpec(request.Vic20MemorySpec, out var ramBlocks))
        {
            descriptor = vic20Base.WithRamBlocks(ramBlocks);
        }

        return CreateSessionRuntime(request, descriptor, trueDrive, driveDevice, diskImagePath, memorySpec);
    }

    /// <summary>Build the selected machine and record its initial session and drive metadata.</summary>
    /// <param name="request">The validated session request.</param>
    /// <param name="descriptor">The selected, memory-configured architecture.</param>
    /// <param name="trueDrive">Whether to build the true-drive coordinator.</param>
    /// <param name="driveDevice">The requested drive unit.</param>
    /// <param name="diskImagePath">The optional initial disk path.</param>
    /// <param name="memorySpec">The original normalized memory-option text.</param>
    /// <returns>The newly constructed runtime session.</returns>
    /// <remarks>2026-12-12: FR-DRVTRUE-001/ac-04. Mechanical analyzer maintenance; preserve statement, callback, exception and state order.</remarks>
    private EmulatorRuntimeSession CreateSessionRuntime(CreateEmulatorSessionRequest request, IArchitectureDescriptor descriptor, bool trueDrive, int driveDevice, string? diskImagePath, string memorySpec)
    {
        // 2026-11-27, ac-vic20-true-drive-iec. Select the VIC-20 board callback and
        // the profile's 1540 DOS using the normal true-drive session option.
        var machine = (trueDrive, descriptor) switch
        {
            (true, C64Descriptor) => C64TrueDriveRigBuilder.Build(_architectureBuilder, descriptor, driveDevice, diskImagePath),
            (true, Vic20Descriptor vic20) => BuildVic20TrueDrive(vic20, driveDevice, diskImagePath),
            _ => _architectureBuilder.Build(descriptor)};
        bool isTrueDriveRig = machine is CoordinatorMachine;
        var sessionId = $"emulator-{Guid.NewGuid():N}";
        var session = new EmulatorRuntimeSession(sessionId, descriptor, machine, CreateIecBusActivityMonitor(machine))
        {
            // Expose the live audio tap so sound capture can attach a recorder
            // (null for explicit-builder test rigs with no live audio path).
            AudioCaptureTap = _audioTap,
            Vic20MemorySpec = descriptor is Vic20Descriptor ? (ViceSharp.Core.Vic20.Vic20MemoryLayout.TryParseMemorySpec(memorySpec, out var formatted) ? ViceSharp.Core.Vic20.Vic20MemoryLayout.FormatMemorySpec(formatted) : "none") : string.Empty,
        };
        // The true-drive rig boots with the disk inserted at build time, so the
        // session's media list must reflect it (otherwise the host reports the
        // drive empty even though the 1541 has the disk).
        if (isTrueDriveRig && !string.IsNullOrWhiteSpace(diskImagePath) && File.Exists(diskImagePath))
        {
            var slot = driveDevice == 9 ? MediaSlot.Drive9 : MediaSlot.Drive8;
            session.MediaAttachments[slot] = new MediaAttachmentDto(slot, diskImagePath, Path.GetFileName(diskImagePath), IsAttached: true, IsReadOnly: false, AppliedToRuntime: true);
        }

        return session;
    }

    /// <summary>2026-11-27, ac-vic20-true-drive-iec. Connect the shared drive to the VIC-20 VIA serial pins.</summary>
    private CoordinatorMachine BuildVic20TrueDrive(Vic20Descriptor descriptor, int unit, string? imagePath)
    {
        var profile = descriptor.Profile;
        var drive = new ViceSharp.Architectures.C1541.C1541Descriptor(profile.DefaultDriveDosRomName, unit, imagePath);
        return IecTrueDriveRigBuilder.Build(_architectureBuilder, descriptor, drive, "vic20",
            profile.CyclesPerLine * profile.RasterLines, (host, endpoint, coordinator) =>
            {
                var serial = host.Devices.GetAll<ViceSharp.Core.Vic20.Vic20SerialPort>().Single();
                var via1 = (ViceSharp.Chips.IEC.Via6522)host.Devices.GetByRole(DeviceRole.Via1)!;
                var via2 = (ViceSharp.Chips.IEC.Via6522)host.Devices.GetByRole(DeviceRole.Via2)!;
                serial.ConnectTrueDrive(via1, via2, endpoint, unit,
                    () => coordinator.SynchronizePeripheralSystemsForIec(write: false));
            }, drivePortBPullUps: 0x1A);
    }

    private static IEnumerable<(string Key, IArchitectureDescriptor Descriptor)> CreateDescriptorKeys(
        IArchitectureDescriptor descriptor)
    {
        yield return (descriptor.MachineName, descriptor);

        if (ReferenceEquals(descriptor, MinimalHostArchitectureDescriptor.Instance))
            yield return (MinimalHostArchitectureDescriptor.ArchitectureId, descriptor);

        if (descriptor is C64Descriptor c64Descriptor)
        {
            yield return (c64Descriptor.Profile.Id, descriptor);
            foreach (var alias in c64Descriptor.Profile.Aliases)
                yield return (alias, descriptor);
        }

        if (descriptor is Vic20Descriptor vic20Descriptor)
        {
            yield return (vic20Descriptor.Profile.Id, descriptor);
            yield return ("xvic", descriptor);
            foreach (var alias in vic20Descriptor.Profile.Aliases)
                yield return (alias, descriptor);
        }
    }

    // Wrap the platform real-time backend in a recording tap so a
    // StartCapture(Audio) can attach a WAV recorder at runtime without rebuilding
    // the machine. While nothing is recording the tap is a transparent pass-through.
    //
    // CRITICAL (parity): only install the tap when a REAL audio device exists. On
    // unsupported, device-unavailable, or non-opted-in headless/test hosts,
    // CreateDefault() returns null, and we must
    // pass null through to the SID (not a tap wrapping null) so the SID never
    // touches the audio path - otherwise it would emit samples and become an audio
    // timing source, perturbing cycle-accurate parity and pacing tests.
    private static CaptureAudioTap? CreateDefaultAudioTap()
    {
        var backend = AudioBackendFactory.CreateDefault();
        return backend is null ? null : new CaptureAudioTap(backend);
    }

    private static IArchitectureBuilder CreateDefaultArchitectureBuilder(IAudioBackend? audioBackend)
    {
        if (TryFindRomBasePath(out var romBasePath, requireC64: true, requireVic20: false)
            || TryFindRomBasePath(out romBasePath, requireC64: false, requireVic20: true))
        {
            return new ArchitectureBuilder(CreateC64RomProvider(romBasePath), audioBackend);
        }

        return new ArchitectureBuilder(audioBackend);
    }

    private static IEnumerable<IArchitectureDescriptor> CreateDefaultDescriptors()
    {
        yield return MinimalHostArchitectureDescriptor.Instance;

        // Register every C64 profile when a data root with C64/ is present.
        if (TryFindRomBasePath(out var c64Root, requireC64: true, requireVic20: false))
        {
            foreach (var profile in C64MachineProfiles.All)
                yield return new C64Descriptor(profile);

            // Iteration 2: always register VIC-20 profiles when the same data root
            // exists so settings Apply+Restart can target "vic20" / "vic20ntsc".
            // Machine build still requires VIC20 ROMs under dataRoot/VIC20/.
            foreach (var profile in Vic20MachineProfiles.All)
                yield return new Vic20Descriptor(profile);
            _ = c64Root;
        }
        else if (TryFindRomBasePath(out _, requireC64: false, requireVic20: true))
        {
            foreach (var profile in Vic20MachineProfiles.All)
                yield return new Vic20Descriptor(profile);
        }
    }

    private static string CreateDefaultArchitectureId()
    {
        return TryFindRomBasePath(out _, requireC64: true, requireVic20: false)
            ? "c64"
            : MinimalHostArchitectureDescriptor.ArchitectureId;
    }

    internal static bool TryFindC64RomBasePath(out string romBasePath)
        => TryFindRomBasePath(out romBasePath, requireC64: true, requireVic20: false);

    private static bool TryFindRomBasePath(out string romBasePath, bool requireC64, bool requireVic20)
    {
        var dataRoots = ViceDataPathResolver.FindDataRoots();
        foreach (var dataRoot in dataRoots)
        {
            var provider = CreateC64RomProvider(dataRoot, dataRoots.Where(path => !string.Equals(path, dataRoot, StringComparison.OrdinalIgnoreCase)));
            var c64Ok = !requireC64 || new C64RomSet().IsComplete(provider);
            var vicOk = !requireVic20 || new Vic20RomSet().IsComplete(provider);
            if (c64Ok && vicOk)
            {
                romBasePath = dataRoot;
                return true;
            }
        }

        // Repo-vendored VICE data (test/dev checkouts without PATH x64sc).
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (!File.Exists(Path.Combine(dir.FullName, "ViceSharp.slnx")))
                continue;
            var data = Path.Combine(dir.FullName, "native", "vice", "vice", "data");
            if (!Directory.Exists(data))
                break;
            var provider = new RomProvider(data, []);
            var c64Ok = !requireC64 || new C64RomSet().IsComplete(provider);
            var vicOk = !requireVic20 || new Vic20RomSet().IsComplete(provider);
            if (c64Ok && vicOk)
            {
                romBasePath = data;
                return true;
            }
            break;
        }

        romBasePath = string.Empty;
        return false;
    }

    private static RomProvider CreateC64RomProvider(string romBasePath)
    {
        return new RomProvider(romBasePath, ViceDataPathResolver.FindDataRoots().Where(path => !string.Equals(path, romBasePath, StringComparison.OrdinalIgnoreCase)));
    }

    private static RomProvider CreateC64RomProvider(string romBasePath, IEnumerable<string> fallbackRomBasePaths)
    {
        return new RomProvider(romBasePath, fallbackRomBasePaths);
    }

    private static IecBusActivityMonitor? CreateIecBusActivityMonitor(IMachine machine)
    {
        // On the true-drive rig the live IEC traffic flows on the coordinator's
        // own bus (the host's always-on bus is unused there), so watch that one.
        if (machine is CoordinatorMachine { IecBus: { } rigBus })
            return new IecBusActivityMonitor(rigBus);

        // Otherwise watch the machine's always-on IEC bus (the single instance
        // the drives are already wired to by the architecture builder), so the
        // activity indicator reflects the real bus rather than a throwaway one.
        var busDevice = machine.Devices.All.OfType<IecBusDevice>().FirstOrDefault();
        if (busDevice is null)
            return null;

        return new IecBusActivityMonitor(busDevice.Bus);
    }
}
