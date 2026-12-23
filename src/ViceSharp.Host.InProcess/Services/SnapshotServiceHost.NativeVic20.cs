using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core.Vic20;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Services;

public sealed partial class SnapshotServiceHost
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-public-ready-restore.
    /// Stage a private xvic lease. Install the host, its selected IEC drive
    /// and the media projection together through the shared transaction.
    /// </summary>
    private async ValueTask<RestoreSnapshotResponse> RestoreNativeVic20Async(EmulatorRuntimeSession session,
        Vic20MachineProfile profile, byte[] payload, CancellationToken cancellationToken)
    {
        try
        {
            var starting = _nativeTransaction.Begin(session);
            var input = _vic20NativeReader.Prepare(payload);
            var machine = session.Machine;
            var (savedDrives, hasRawDisk) = ValidateVic20Target(machine, profile, input, starting);
            var model = profile.VideoStandard == VideoStandard.Ntsc ? ViceMachineModel.Vic20Ntsc : ViceMachineModel.Vic20Pal;
            var staged = await _vic20NativeReader.ReadAsync(input, model, cancellationToken).ConfigureAwait(false);
            if (staged.Board.DriveCpus.Length != savedDrives ||
                (savedDrives != 0 && staged.Board.DriveCpus[0].Unit != 8))
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                    "The saved VIC-20 disk unit is outside the configured 1540 topology.");

            if (hasRawDisk && staged.Board.DriveCpus[0].Mechanism is not { HasGcrImage: true })
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                    "The pinned xvic reader did not export the embedded unit-8 GCR surface.");

            bool tapeReadOnly = ReadSnapshotTapeReadOnly(payload, input.Envelope);
            Vic20NativeBoardRestore.PreparedBoard prepared = default;
            lock (session.SyncRoot)
            {
                _nativeTransaction.Commit(starting, () =>
                {
                    prepared = Vic20NativeBoardRestore.Prepare(machine, staged.Board, input.Memory,
                        input.KeyboardRows, input.KeyboardColumns, input.JoyPort, staged.VisibleRaster, input.FsDrive,
                        input.UserPort, input.StandardCartridge);
                    return prepared.Rollback;
                }, () =>
                {
                    // 2026-11-28, ac-vic20-native-standard-cart. Stage the
                    // conventional read-only block image before changing either attachment.
                    MediaAttachmentDto? cartridge = null;
                    if (!input.StandardCartridge.IsDefault)
                    {
                        const string name = "Snapshot cartridge.bin";
                        string path = MediaServiceHost.WritePayloadToHostCache(input.StandardCartridge.AsSpan(), name);
                        cartridge = new MediaAttachmentDto(MediaSlot.Cartridge, path, name, true, true, true);
                    }
                    prepared.Apply();
                    ApplyRestoredTapeAttachment(session, staged.Board.Tape, tapeReadOnly);
                    if (cartridge is not null)
                    {
                        session.MediaAttachments[MediaSlot.Cartridge] = cartridge;
                        session.Vic20ExpansionCartKind = "blk";
                    }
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
    /// 2026-11-27, ac-vic20-native-public-ready-restore. Require the snapshot's
    /// exact coordinated drive and refuse device state without a transfer.
    /// 2026-12-22, ac-vic20-native-gcr-media-restore. Admit an embedded raw surface through the shared drive adapter.
    /// </summary>
    private static (int DriveCount, bool HasRawDisk) ValidateVic20Target(IMachine machine, Vic20MachineProfile profile,
        Vic20ViceSnapshotReader.PreparedInput input, NativeSnapshotRestoreTransaction.Context starting)
    {
        var envelope = input.Envelope;
        int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        var driveCpus = envelope.Modules.Where(module =>
            module.Name.StartsWith("DRIVECPU", StringComparison.Ordinal)).ToArray();
        if (driveCpus.Length != 0 && (driveCpus is not [{ Name: "DRIVECPU0" }]
            || machine is not CoordinatorMachine { Coordinator.Systems: [_, var unit8] }
            || unit8.Architecture is not C1541Descriptor { DeviceNumber: 8 } driveDescriptor
            || !string.Equals(driveDescriptor.DosRomName, profile.DefaultDriveDosRomName, StringComparison.Ordinal)))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The saved VIC-20 READY drive requires a coordinated unit-8 1540 with the matching DOS ROM.");

        var rawDisks = envelope.Modules.Where(module => module.Name.StartsWith("GCRIMAGE", StringComparison.Ordinal)).ToArray();
        if ((driveCpus.Length == 0 && machine is CoordinatorMachine)
            || rawDisks.Length != 0 && !CanRestoreRawGcr(envelope, input.DriveNoneMask, rawDisks)
            || !input.StandardCartridge.IsDefault && !machine.Devices.GetAll<Vic20ExpansionCartPort>().Any()
            || input.JoyPort > 1
            || envelope.Modules.Any(module => module.Name is "IEEEVIA1" or "IEEEVIA2"
                || module.Name.StartsWith("IMAGE", StringComparison.Ordinal)
                || module.Name.StartsWith("P64IMAGE", StringComparison.Ordinal)
                || module.Name.StartsWith("DRIVEROM", StringComparison.Ordinal)
                || module.Name.StartsWith("VDRIVEIMAGE", StringComparison.Ordinal) && module.Length != header)
            || starting.Media.Any(item => item.IsAttached &&
                item.Slot is MediaSlot.Cartridge or MediaSlot.Drive8 or MediaSlot.Drive9)
            || machine.Devices.GetAll<Vic20Cartridge>().Count != 0
            || machine.Devices.GetAll<Vic20ExpansionCartPort>().Any(port => port.AttachedKind != Vic20ExpansionCartKind.None))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The VIC-20 session does not have a transfer for the requested disk, cartridge, or port payload.");
        return (driveCpus.Length, rawDisks.Length != 0);
    }
}
