using ViceSharp.Abstractions;
using ViceSharp.Chips.IEC;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
/// Stage both 1541 VIAs on their owning drive before the registered restore advances a device.
/// </summary>
internal sealed class C1541NativeViaRestore(
    Via6522 via1, Via6522.Checkpoint state1, Via6522 via2, Via6522.Checkpoint state2, InterruptLine irq)
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
    /// Resolve the two VIA device contexts and project the loaded timer and port state.
    /// </summary>
    internal static C1541NativeViaRestore Prepare(IMachine drive, C64Native1541CpuContinuation source)
    {
        var vias = drive.Devices.GetAll<Via6522>().OrderBy(via => via.BaseAddress).ToArray();
        if (source.Vias.IsDefault || source.Vias.Length != 2 || vias.Length != 2
            || vias[0].BaseAddress != 0x1800 || vias[1].BaseAddress != 0x1C00
            || vias[0].ConnectedLines.SingleOrDefault() is not InterruptLine irq
            || !ReferenceEquals(irq, vias[1].ConnectedLines.SingleOrDefault()))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                $"The saved drive {source.Unit} requires its two 1541 VIA contexts and shared IRQ line.");

        return new C1541NativeViaRestore(vias[0], source.Vias[0].ProjectTimerAndPortCheckpoint(source.Clock, "1541"),
            vias[1], source.Vias[1].ProjectTimerAndPortCheckpoint(source.Clock, "1541"), irq);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-install.
    /// Install checkpoint values and IRQ source ownership without causing a new edge or a port callback.
    /// </summary>
    internal void Apply()
    {
        via1.RestoreCheckpoint(state1);
        via2.RestoreCheckpoint(state2);
        irq.RestoreSource(via1, state1.IrqAsserted);
        irq.RestoreSource(via2, state2.IrqAsserted);
    }
}
