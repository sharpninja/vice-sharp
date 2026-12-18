using ViceSharp.Abstractions;

namespace ViceSharp.TestHarness;
// 2026-12-12: C64CpuBusTransfer is declared in C64CpuBusTransfer.cs; original source retained in the audit receipt.

/// <summary>
/// 2026-11-24, TEST-VICE-001 ac-04. Record completed transfers from the
/// CPU's bus, without substituting a peek or interpreting opcode state.
/// </summary>
internal sealed class C64CpuBusCapture(IBus bus, Action<C64CpuBusTransfer> observe) : IBus
{
    /// <inheritdoc />
    public byte Read(ushort address)
    {
        var value = bus.Read(address);
        observe(new(false, address, value));
        return value;
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// Forward the selected fetch view and record its actual byte once.
    /// </summary>
    public byte ReadInstruction(ushort instructionAddress, ushort address)
    {
        var value = bus.ReadInstruction(instructionAddress, address);
        observe(new(false, address, value));
        return value;
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Keep board-selected packed
    /// fetch semantics through the physical mapped-access tap.
    /// </summary>
    public bool CanCapturePackedInstruction(ushort instructionAddress) =>
        bus.CanCapturePackedInstruction(instructionAddress);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Forward the direct packet
    /// without reporting a mapped device read.
    /// </summary>
    public uint CapturePackedInstruction(ushort instructionAddress) =>
        bus.CapturePackedInstruction(instructionAddress);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Forward the fetch window's
    /// control transfer without introducing an observed device access.
    /// </summary>
    public void NotifyInstructionJump(ushort instructionAddress, bool forceRefresh) =>
        bus.NotifyInstructionJump(instructionAddress, forceRefresh);

    /// <inheritdoc />
    public void Write(ushort address, byte value)
    {
        bus.Write(address, value);
        observe(new(true, address, value));
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-ASL-ABS-001 ac-reu-bus.
    /// Record the physical CPU transfer and forward the bus modifier's result.
    /// </summary>
    public CpuWriteEffect WriteCpu(ushort address, byte value)
    {
        var effect = bus.WriteCpu(address, value);
        observe(new(true, address, value));
        return effect;
    }

    /// <inheritdoc />
    public byte Peek(ushort address) => bus.Peek(address);

    /// <inheritdoc />
    public void RegisterDevice(IAddressSpace device) => bus.RegisterDevice(device);

    /// <inheritdoc />
    public void UnregisterDevice(IAddressSpace device) => bus.UnregisterDevice(device);
}
