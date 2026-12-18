using System.Collections.Immutable;
using ViceSharp.Abstractions;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore and
/// ac-vic20-native-public-ready-restore. Prepare shared drive hardware for
/// a coordinated snapshot. The host supplies IEC pins and apply order.
/// </summary>
internal static class NativeIecDriveRestore
{
    /// <summary>Validated CPU, VIA pair, IEC output and optional mechanism for one drive.</summary>
    internal readonly record struct PreparedDrive(C1541NativeCpuRestore Cpu, C1541NativeViaRestore Via,
        C1541IecInterfaceDevice Iec, byte PortB, PreparedDriveMechanism? Mechanism)
    {
        /// <summary>Apply drive peripherals after the associated host IEC outputs are installed.</summary>
        internal void ApplyDevices()
        {
            Via.Apply();
            Iec.RestoreNativePortB(PortB);
            if (Mechanism is { } mechanism)
                mechanism.Device.RestoreNativeMechanism(mechanism.State, mechanism.PortB);
        }

        /// <summary>Capture the previous drive state including media, mechanism, RAM and CPU.</summary>
        internal Action CaptureRollback()
        {
            var drive = Cpu.Drive;
            var mechanism = drive.Devices.GetAll<C1541DriveMechanismDevice>().Single();
            return new C1541DriveRollback(drive, mechanism).Restore;
        }
    }

    /// <summary>Validated empty or raw GCR mechanism and effective VIA2 output.</summary>
    internal sealed record PreparedDriveMechanism(C1541DriveMechanismDevice Device,
        C64Native1541MechanismContinuation State, byte PortB);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-02, ac-c64-native-c1541-cpu-install,
    /// ac-c64-native-c1541-via-install and ac-vic20-native-public-ready-restore.
    /// Apply each drive's CPU and devices in source order after the host IEC outputs are installed.
    /// </summary>
    /// <param name="drives">The bound drives in the order returned by preparation.</param>
    internal static void ApplyPreparedDrives(PreparedDrive[] drives)
    {
        foreach (var drive in drives)
        {
            drive.Cpu.Apply();
            drive.ApplyDevices();
        }
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-03 and ac-c1541-iec-ownership-rollback.
    /// Pause peripheral synchronization for device rollback and the subsequent IEC latch restore.
    /// </summary>
    /// <param name="coordinator">The optional coordinator that owns peripheral synchronization.</param>
    /// <param name="restoreIec">The optional captured IEC rollback that wraps device restore.</param>
    /// <param name="restoreDevices">The board-specific rollback in its existing device order.</param>
    internal static void RestoreWithSynchronizationPaused(SystemCoordinator? coordinator,
        Action<Action>? restoreIec, Action restoreDevices)
    {
        using var synchronization = coordinator?.PausePeripheralSynchronization();
        if (restoreIec is { } restore)
            restore(restoreDevices);
        else
            restoreDevices();
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-iec-restore.
    /// Bind each exported unit to the coordinated CPU, VIAs and connected IEC interface before reset.
    /// 2026-11-27, ac-c64-native-c1541-mechanism-install. Bind a stable empty mechanism to the same unit.
    /// 2026-11-27, ac-c64-native-c1541-gcr-port-b. Validate mounted raw tracks before resetting the rig.
    /// </summary>
    internal static PreparedDrive[] Prepare(CoordinatorMachine? rig, ulong hostClock,
        ImmutableArray<C64Native1541CpuContinuation> sources)
    {
        if (rig is null || sources.IsDefaultOrEmpty)
            return [];

        if (rig.IecBus is not InterSystemBus || sources.Select(source => source.Unit).Distinct().Count() != sources.Length)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The native drive state requires unique units and the live coordinated IEC bus.");

        var prepared = new PreparedDrive[sources.Length];
        for (int i = 0; i < prepared.Length; i++)
        {
            var source = sources[i];
            var cpu = C1541NativeCpuRestore.Prepare(rig, hostClock, source);
            var pair = C1541NativeViaRestore.Prepare(cpu.Drive, source);
            var iec = cpu.Drive.Devices.GetAll<C1541IecInterfaceDevice>().SingleOrDefault();
            if (iec is not { IsConnected: true } || iec.DeviceNumber != source.Unit)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                    $"The saved drive {source.Unit} requires its connected IEC interface.");
            PreparedDriveMechanism? mechanism = null;
            if (source.Mechanism is { } saved)
            {
                if (saved.HasGcrImage)
                    ValidateRawGcr(saved, source.Unit);
                if (saved.HasGcrImage || saved is { HasImage: false, HasP64Image: false, TrackLength: 0 })
                {
                    var device = cpu.Drive.Devices.GetAll<C1541DriveMechanismDevice>().SingleOrDefault()
                        ?? throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                            $"The saved drive {source.Unit} requires its mechanism device.");
                    mechanism = new PreparedDriveMechanism(device, saved, source.Vias[1].OldPb);
                }
            }
            prepared[i] = new PreparedDrive(cpu, pair, iec, source.Vias[0].OldPb, mechanism);
        }

        return prepared;
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-port-b.
    /// Check the pinned GCRIMAGE topology and the independent DRIVE module head state.
    /// </summary>
    private static void ValidateRawGcr(C64Native1541MechanismContinuation state, int unit)
    {
        if (!state.HasImage && !state.HasP64Image && state.ReadOnly.HasValue && state.Rotation.ComplexMode
            && state.Side == 0 && state.HalfTrack is >= C64Native1541MechanismContinuation.MinHalfTrack
                and <= C64Native1541MechanismContinuation.MaxHalfTrack
            && !state.GcrTracks.IsDefault && state.GcrTracks.Length == C64Native1541MechanismContinuation.GcrSlotCount
            && state.GcrTracks.All(track => !track.IsDefault && track.Length <= C64Native1541MechanismContinuation.MaxTrackLength)
            && state.GcrTracks[state.HalfTrack - C64Native1541MechanismContinuation.MinHalfTrack].Length == state.TrackLength
            && state.HeadOffset < Math.Max(1u, state.TrackLength * 8))
            return;

        throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
            $"The saved drive {unit} has inconsistent raw GCR geometry or unavailable write protection.");
    }
}
