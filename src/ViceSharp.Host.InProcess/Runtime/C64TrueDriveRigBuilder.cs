using System.Linq;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// FR-DRVTRUE-001 / FR-IECLOAD-001: builds the gated "true-drive" rig - a C64
/// host plus a cycle-accurate emulated 1541 (6502 + VIA1/VIA2 + DOS ROM) wired
/// CIA2 &lt;-&gt; IEC &lt;-&gt; VIA1 under one <see cref="SystemCoordinator"/> - and
/// presents it as a single <see cref="CoordinatorMachine"/> for the host runtime.
///
/// This is the same wiring proven end-to-end by the true-drive LOAD test; the
/// factory only builds it when the user opts a drive into True Drive, so the
/// default (simulated) path is byte-identical and native lockstep parity is
/// unaffected.
/// </summary>
public static class C64TrueDriveRigBuilder
{
    // PAL C64 frame: 312 lines x 63 cycles. Matches Commodore64.RunFrame and the
    // host-cycle budget the coordinator advances per frame.
    private const int HostCyclesPerFrame = 19656;

    /// <summary>
    /// Build the C64 + true-drive 1541 coordinator rig.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-vsync.
    /// Route stock normal-border VIC-II VSYNC to installed restored drive schedules.
    /// 2026-11-27, ac-vic20-true-drive-iec. Keep CIA2 on the C64 and share the drive assembly.
    /// 2026-12-15, FR-DRVTRUE-001 ac-c64-cold-1541-iec-vsync. Use the board
    /// clock for the initial drive schedule as well as imported schedules.
    /// </summary>
    /// <param name="builder">Architecture builder (with C64 ROMs).</param>
    /// <param name="hostDescriptor">The C64 host descriptor to build.</param>
    /// <param name="driveDevice">IEC device number for the drive (8 or 9).</param>
    /// <param name="diskImagePath">Optional D64 image to insert at build time.</param>
    /// <returns>A <see cref="CoordinatorMachine"/> driving the whole rig.</returns>
    public static CoordinatorMachine Build(
        IArchitectureBuilder builder,
        IArchitectureDescriptor hostDescriptor,
        int driveDevice = 8,
        string? diskImagePath = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(hostDescriptor);

        return IecTrueDriveRigBuilder.Build(builder, hostDescriptor, new C1541Descriptor(driveDevice, diskImagePath),
            "c64", HostCyclesPerFrame, ConnectHost, useBoardTimedDrive: true);
    }

    /// <summary>
    /// 2026-11-27, ac-vic20-true-drive-iec. Bind the original C64 host callbacks to the shared rig.
    /// 2026-12-15, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close. Keep both drive and sound listeners.
    /// </summary>
    private static void ConnectHost(IMachine host, IBusEndpoint hostEndpoint, SystemCoordinator coord)
    {
        var cia2 = (Mos6526)host.Devices.GetByRole(DeviceRole.Cia2)!;
        host.Devices.GetAll<C64Cia2InterfaceDevice>().First().ConnectRestorableTrueDrive(cia2, hostEndpoint, coord);

        if (host.Devices.GetByRole(DeviceRole.VideoChip) is Mos6569 vic)
        {
            // Pinned viciisc/vicii.c:438-451 uses the next display line.
            // With normal borders, NTSC's last displayed line is 274.
            const int ntscLastDisplayedLine = 274;
            int syncAfterLine = vic.IsNtscVideo ? ntscLastDisplayedLine - vic.TotalLines : vic.TotalLines - 1;
            vic.RasterDrawBoundary += line =>
            {
                if (line == syncAfterLine)
                    coord.SynchronizeRestoredPeripheralSystemsToHost();
            };
        }

    }
}
