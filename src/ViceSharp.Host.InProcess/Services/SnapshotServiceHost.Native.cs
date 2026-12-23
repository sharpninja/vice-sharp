using System.Buffers.Binary;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Peripherals.C64;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Services;

public sealed partial class SnapshotServiceHost
{
    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore. Public format identifier for a native VICE snapshot.</summary>
    public const string NativeSnapshotFormat = "vice.native.vsf";

    /// <summary>
    /// 2026-11-27, TR-VSFLOCKSTEP-RESUME-001 ac-01 and TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Validate the versioned modules the managed reader uses for native launch configuration.
    /// VICE validates the remaining device payloads during load.
    /// </summary>
    private static readonly ViceSnapshotManifest C64LaunchManifest = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 2, 4)]), new("VIC-II", true, [new(1, 0, 3)])]);

    private readonly C64ViceSnapshotReader _nativeReader;
    private readonly Vic20ViceSnapshotReader _vic20NativeReader;
    private readonly NativeSnapshotRestoreTransaction _nativeTransaction;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Stage a private native continuation outside the live session lock and commit it once.
    /// 2026-11-27, ac-c64-native-tape-session-projection. Publish the session's TAP attachment in the same commit.
    /// 2026-11-27, ac-c64-native-public-reu-restore. Admit the sole supported REC on a board with its configured port.
    /// 2026-11-27, ac-c64-native-public-1541-topology. Reject a board missing the saved drive before native acquisition.
    /// 2026-11-27, ac-c64-native-public-1541-gcr. Route the paired raw drive-8 module to the native reader
    /// and require a matching mounted drive export before beginning managed apply.
    /// </summary>
    private async ValueTask<RestoreSnapshotResponse> RestoreNativeAsync(EmulatorRuntimeSession session,
        byte[] payload, CancellationToken cancellationToken)
    {
        if (session.Architecture is IProfiledArchitectureDescriptor { MachineProfile: Vic20MachineProfile vic20 })
            return await RestoreNativeVic20Async(session, vic20, payload, cancellationToken).ConfigureAwait(false);

        var board = session.Machine;
        if (session.Architecture is not IProfiledArchitectureDescriptor { MachineProfile: C64MachineProfile profile }
            || board.Clock is not SystemClock
            || board.PrimaryCpu is not Mos6502 { ActiveCycleExecution: not null }
            || !MachineSnapshotStager.CanSnapshot(board)
            || ResolveNativeModel(profile.Id) is not { } model)
        {
            return new RestoreSnapshotResponse(RpcStatus.Unavailable(
                "Native VSF restore requires a C64 session with the source-clock execution core and supported board wiring."), null);
        }

        try
        {
            var starting = _nativeTransaction.Begin(session);
            var input = _nativeReader.Prepare(payload, C64LaunchManifest);
            if (input.ViciiModel != NativeViciiModel(profile.VicII))
                return new RestoreSnapshotResponse(RpcStatus.InvalidArgument(
                    "The saved VIC-II model differs from the session model."), null);

            // Pinned drivecpu.c and drivecpu65c02.c use zero-indexed DRIVECPU modules.
            C64ViceSnapshotStateBridge.ValidateDriveTarget(board, input.Envelope.Modules.Any(module =>
                module.Name is "DRIVECPU0" or "DRIVECPU1" or "DRIVECPU2" or "DRIVECPU3"));
            var hasReuWiring = board.Devices.GetByRole(DeviceRole.SystemRam) is C64MemoryMap { Reu1764Port: not null };
            var rawDisks = input.Envelope.Modules.Where(module => module.Name.StartsWith("GCRIMAGE", StringComparison.Ordinal)).ToArray();
            if ((rawDisks.Length != 0 && !CanRestoreRawGcr(input.Envelope, input.DriveNoneMask, rawDisks))
                || HasUnboundMedia(payload, input.Envelope, hasReuWiring) || starting.Media.Any(item =>
                    item.IsAttached && item.Slot is MediaSlot.Cartridge or MediaSlot.Drive8 or MediaSlot.Drive9))
                return new RestoreSnapshotResponse(RpcStatus.Unavailable(
                    "The C64 session cannot restore the requested disk or cartridge state."), null);

            bool tapeReadOnly = ReadSnapshotTapeReadOnly(payload, input.Envelope);
            var state = await _nativeReader.ReadReadyAsync(input, model, cancellationToken).ConfigureAwait(false);
            if (rawDisks.Length != 0 && (state.Continuation is not { DriveCpus.IsDefaultOrEmpty: false } continuation
                || !continuation.DriveCpus.Any(drive => drive is { Unit: 8, Mechanism.HasGcrImage: true })))
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned C64SC snapshot reader did not export the embedded raw drive-8 image.");
            lock (session.SyncRoot)
            {
                C64ViceSnapshotStateBridge.ValidateSidTarget(board, state.Continuation?.Sid);
                _nativeTransaction.Commit(starting, () => new C64NativeSnapshotRollback(board).Restore,
                    () =>
                    {
                        // 2026-11-28, TR-DET-001/ac-stock-c64-vsf-retains-destination-power-context.
                        // Stock snapshots omit the receiver's global PCG and the two mains phases.
                        C64ViceSnapshotStateBridge.Apply(board, state, preserveDestinationPowerContext: true);
                        ApplyRestoredTapeAttachment(session, state.Continuation?.Tape, tapeReadOnly);
                    }, cancellationToken);
                return new RestoreSnapshotResponse(RpcStatus.Ok(), HostProtocolMapper.ToStatusDto(session));
            }
        }
        catch (ViceSnapshotCompatibilityException error)
        {
            return new RestoreSnapshotResponse(ToNativeRestoreStatus(error), null);
        }
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-1541-gcr.
    /// Pinned drive-snapshot.c writes GCRIMAGE 3.1 under the zero-based true-drive index.
    /// Admit one such drive-8 module with its active DRIVE8 and DRIVECPU0.
    /// 2026-12-22, ac-vic20-native-gcr-media-restore. Apply the same stock framing rule to xvic.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-gcr. Make ordinal module-name equality explicit while retaining predicates and evaluation order.</remarks>
    private static bool CanRestoreRawGcr(ViceSnapshotEnvelope envelope, uint driveNoneMask,
        ViceSnapshotModuleDescriptor[] rawDisks) =>
        rawDisks is [{ Name: "GCRIMAGE0", Major: 3, Minor: 1 }]
        && (driveNoneMask & 1) == 0
        && envelope.Modules.Count(module => string.Equals(module.Name, "DRIVE8", StringComparison.Ordinal)) == 1
        && envelope.Modules.Count(module => string.Equals(module.Name, "DRIVECPU0", StringComparison.Ordinal)) == 1;

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Keep the public path fail-closed for media modules that have no C64 transfer adapter yet.
    /// 2026-11-27, ac-c64-native-public-reu-restore. Account for the matching 1764 adapter.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-public-ready-restore. Retain ordinal module matching and media predicate short-circuit order.</remarks>
    private static bool HasUnboundMedia(byte[] payload, ViceSnapshotEnvelope envelope, bool hasReuWiring) =>
        envelope.Modules.Any(module =>
            string.Equals(module.Name, "C64CART", StringComparison.Ordinal) && !CanRestoreCartridge(payload, module, envelope, hasReuWiring)
            || module.Name.StartsWith("P64IMAGE", StringComparison.Ordinal)
            || module.Name.StartsWith("IMAGE", StringComparison.Ordinal)
            || module.Name.StartsWith("VDRIVEIMAGE", StringComparison.Ordinal)
                && module.Length != ViceVsfEnvelopeValidator.ModuleHeaderLength);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-reu-restore.
    /// Pinned c64carthooks.c writes the count, 61 global bytes, then the little-endian IDs.
    /// Its REU reader requires a matching module. reu.c defines the size word, 16 registers and RAM.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-public-reu-restore. Retain ordinal REU module matching and validation order.</remarks>
    private static bool CanRestoreCartridge(ReadOnlySpan<byte> snapshot, ViceSnapshotModuleDescriptor module,
        ViceSnapshotEnvelope envelope, bool hasReuWiring)
    {
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        var payload = snapshot.Slice(module.Offset + header, module.Length - header);
        if (payload.Length == 1)
            return payload[0] == 0;

        const int cartridgeIdOffset = 62;
        if (!hasReuWiring || module is not { Major: 0, Minor: 1 }
            || payload.Length != cartridgeIdOffset + sizeof(int) || payload[0] != 1
            || BinaryPrimitives.ReadInt32LittleEndian(payload[cartridgeIdOffset..]) != C64PeripheralCatalog.Reu1764.Selector)
            return false;

        const int registerBytes = 16;
        const int stockReuLength = header + sizeof(uint) + registerBytes + C64NativeReuContinuation.RamLength;
        var reu = envelope.Modules.FirstOrDefault(entry => string.Equals(entry.Name, "REU1764", StringComparison.Ordinal));
        return reu is { Major: 0, Minor: 0, Length: stockReuLength }
            && BinaryPrimitives.ReadUInt32LittleEndian(snapshot[(reu.Offset + header)..]) == C64NativeReuContinuation.RamLength / 1024;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-session-projection.
    /// Pinned tape/tape-snapshot.c reads the media read-only byte first in TAPE.
    /// Use the validated original range before awaiting the native load.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-tape-session-projection. Retain ordinal TAPE module matching and payload evaluation order.</remarks>
    private static bool ReadSnapshotTapeReadOnly(ReadOnlySpan<byte> payload, ViceSnapshotEnvelope envelope)
    {
        var tape = envelope.Modules.FirstOrDefault(module => string.Equals(module.Name, "TAPE", StringComparison.Ordinal));
        return tape is { Length: > ViceVsfEnvelopeValidator.ModuleHeaderLength }
            && payload[tape.Offset + ViceVsfEnvelopeValidator.ModuleHeaderLength] != 0;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-session-projection.
    /// Publish exact embedded bytes only after managed apply. A cache failure leaves the old projection
    /// in place and the restore transaction rolls back the device state.
    /// </summary>
    private static void ApplyRestoredTapeAttachment(EmulatorRuntimeSession session, C64NativeTapeContinuation? tape,
        bool readOnly)
    {
        if (tape is null)
        {
            session.MediaAttachments.Remove(MediaSlot.Tape);
            return;
        }

        const string name = "Snapshot tape.tap";
        string path = MediaServiceHost.WritePayloadToHostCache(tape.Image.AsSpan(), name);
        session.MediaAttachments[MediaSlot.Tape] = new MediaAttachmentDto(MediaSlot.Tape, path, name,
            IsAttached: true, IsReadOnly: readOnly, AppliedToRuntime: true);
    }

    /// <summary>2026-11-27, ac-c64-native-public-ready-restore. Translate a staged or transactional rejection to an RPC status.</summary>
    private static RpcStatus ToNativeRestoreStatus(ViceSnapshotCompatibilityException error) => error.Code switch
    {
        ViceSnapshotErrorCode.NativeRuntimeUnavailable or ViceSnapshotErrorCode.NativeBusy or
            ViceSnapshotErrorCode.UnsupportedModel => RpcStatus.Unavailable(error.Message),
        ViceSnapshotErrorCode.SessionChanged or ViceSnapshotErrorCode.ManagedValidationFailed =>
            RpcStatus.FailedPrecondition(error.Message),
        ViceSnapshotErrorCode.StateExportFailed or ViceSnapshotErrorCode.ManagedApplyFailed or
            ViceSnapshotErrorCode.RollbackFailed => new RpcStatus(RpcStatusCode.Internal, error.Message),
        _ => RpcStatus.InvalidArgument(error.Message)
    };

    /// <summary>2026-11-27, ac-c64-native-public-ready-restore. Match canonical C64 profile IDs to exact native runtime model selectors.</summary>
    private static ViceMachineModel? ResolveNativeModel(string profile) => profile switch
    {
        "c64" => ViceMachineModel.C64Pal,
        "c64c" => ViceMachineModel.C64CPal,
        "c64old" => ViceMachineModel.C64OldPal,
        "ntsc" => ViceMachineModel.C64Ntsc,
        "newntsc" => ViceMachineModel.C64CNtsc,
        "oldntsc" => ViceMachineModel.C64OldNtsc,
        "paln" => ViceMachineModel.C64PalN,
        "sx64pal" => ViceMachineModel.Sx64Pal,
        "sx64ntsc" => ViceMachineModel.Sx64Ntsc,
        "pet64pal" => ViceMachineModel.Pet64Pal,
        "pet64ntsc" => ViceMachineModel.Pet64Ntsc,
        "ultimax" => ViceMachineModel.Ultimax,
        "c64gs" => ViceMachineModel.C64Gs,
        "c64jap" => ViceMachineModel.C64Jap,
        _ => null
    };

    /// <summary>2026-11-27, ac-c64-native-public-ready-restore. Translate the board chip enum to the saved x64sc identifiers in pinned vicii.h.</summary>
    private static byte NativeViciiModel(C64VicIIModel model) => model switch
    {
        C64VicIIModel.Mos6569 => 0,
        C64VicIIModel.Mos8565 => 1,
        C64VicIIModel.Mos6569R1 => 2,
        C64VicIIModel.Mos6567R8 => 3,
        C64VicIIModel.Mos8562 => 4,
        C64VicIIModel.Mos6567R56A => 5,
        C64VicIIModel.Mos6572 => 6,
        _ => byte.MaxValue
    };
}
