namespace ViceSharp.Abstractions;

/// <summary>
/// System bus that connects all devices together.
/// </summary>
public interface IBus
{
    /// <summary>
    /// Read a byte from the specified address.
    /// </summary>
    byte Read(ushort address);

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-NOP-ZP04-001 ac-vic20-nop-body,
    /// FR-MOS6502-OP-NOP-ZPX14-001 ac-1541-nop-body, and related aliases.
    /// Read on a CPU dummy cycle. The ordinary address handler remains the
    /// default, as in the stock VICE nowatch tables.
    /// </summary>
    byte ReadDummy(ushort address) => Read(address);

    /// <summary>
    /// Read a byte in an instruction fetch, with the machine's selected fetch view.
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission and TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// </summary>
    /// <param name="instructionAddress">Start of the instruction whose bytes are being fetched.</param>
    /// <param name="address">Address driven on this cycle.</param>
    /// <returns>The fetched byte.</returns>
    byte ReadInstruction(ushort instructionAddress, ushort address) => Read(address);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Select a side-effect-free packed
    /// instruction view from the memory map at the first opcode attempt.
    /// The CPU can preserve this choice across a bus hold.
    /// </summary>
    bool CanCapturePackedInstruction(ushort instructionAddress) => false;

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-LDA-IMM-001 ac-direct-fetch.
    /// Whether the board can open a direct fetch window using portable byte reads.
    /// </summary>
    bool CanReadScalarInstruction(ushort instructionAddress) => false;

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-LDA-IMM-001 ac-direct-fetch.
    /// Read one direct instruction byte at its fetch clock without mapped bus effects.
    /// </summary>
    byte ReadScalarInstruction(ushort address) =>
        throw new InvalidOperationException("The bus has no scalar instruction view.");

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Capture the opcode and next
    /// two bytes of the selected direct view in little-endian order on grant.
    /// Read the currently selected bank and bypass ordinary read side effects.
    /// </summary>
    /// <exception cref="InvalidOperationException">The bus has no packed view.</exception>
    uint CapturePackedInstruction(ushort instructionAddress) =>
        throw new InvalidOperationException("The bus has no packed instruction view.");

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Move the translated fetch
    /// window on a control transfer, reset or host register import.
    /// </summary>
    /// <param name="instructionAddress">Target program counter.</param>
    /// <param name="forceRefresh">Discard the previous window even when it contains the target.</param>
    void NotifyInstructionJump(ushort instructionAddress, bool forceRefresh) { }

    /// <summary>
    /// Write a byte to the specified address.
    /// </summary>
    void Write(ushort address, byte value);

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-ASL-ZP-001 ac-modify-clock-order.
    /// Write the original byte during a read-modify-write cycle. Stock VICE
    /// uses the ordinary storage callback when no separate dummy handler is configured.
    /// </summary>
    void WriteDummy(ushort address, byte value) => Write(address, value);

    /// <summary>
    /// Write a CPU byte and return any effect of a configured machine modifier.
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its RMW siblings.
    /// Preserve ordinary writes on buses with no configured modifier.
    /// </summary>
    /// <param name="address">Destination of the physical transfer.</param>
    /// <param name="value">Byte driven by the CPU.</param>
    /// <returns>The effect to consider after the transfer.</returns>
    CpuWriteEffect WriteCpu(ushort address, byte value)
    {
        Write(address, value);
        return CpuWriteEffect.None;
    }

    /// <summary>
    /// Read without side effects.
    /// </summary>
    byte Peek(ushort address);

    /// <summary>
    /// Register a device on the bus.
    /// </summary>
    void RegisterDevice(IAddressSpace device);

    /// <summary>
    /// Unregister a device from the bus.
    /// </summary>
    void UnregisterDevice(IAddressSpace device);
}
