using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-true-drive-iec. Share the 1541-family
/// drive, VIA and coordinator assembly while the host supplies its IEC wiring.
/// </summary>
internal static class IecTrueDriveRigBuilder
{
    /// <summary>Build the IEC rig with a host-specific callback and DOS ROM.</summary>
    /// <remarks>2026-12-15, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync. Select board-driven timing before resetting the attached drive.</remarks>
    internal static CoordinatorMachine Build(IArchitectureBuilder builder, IArchitectureDescriptor hostDescriptor,
        C1541Descriptor driveDescriptor, string hostName, int hostCyclesPerFrame,
        Action<IMachine, IBusEndpoint, SystemCoordinator> connectHost, byte drivePortBPullUps = 0,
        bool useBoardTimedDrive = false)
    {
        var host = builder.Build(hostDescriptor);
        var drive = builder.Build(driveDescriptor);
        var iec = IecInterSystemBus.Create();
        var hostEndpoint = iec.AttachEndpoint(hostName);
        var driveEndpoint = iec.AttachEndpoint($"drive-{driveDescriptor.DeviceNumber}");
        var coordinator = new SystemCoordinator();
        connectHost(host, hostEndpoint, coordinator);

        var vias = drive.Devices.GetAll<Via6522>().OrderBy(via => via.BaseAddress).ToArray();
        drive.Devices.GetAll<C1541IecInterfaceDevice>().First()
            .ConnectVia1(vias[0], driveEndpoint, iec, drivePortBPullUps);
        drive.Devices.GetAll<C1541DriveMechanismDevice>().First().ConnectVia2(vias[1]);
        coordinator.AttachSystem(host);
        coordinator.AttachSystem(drive);
        coordinator.AttachBus(iec);
        if (useBoardTimedDrive)
            coordinator.ConfigureBoardTimedDrive(drive);
        coordinator.Reset();
        return new CoordinatorMachine(host, coordinator, hostCyclesPerFrame, iec);
    }
}
