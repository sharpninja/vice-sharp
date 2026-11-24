using ViceSharp.Abstractions;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, TEST-VICE-001 ac-04 and TR-CYCLE-001 ac-04. An actual CPU
/// bus transfer with measured direction, address and data.
/// </summary>
internal readonly record struct C64CpuBusTransfer(bool IsWrite, ushort Address, byte Data);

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

    /// <inheritdoc />
    public void Write(ushort address, byte value)
    {
        bus.Write(address, value);
        observe(new(true, address, value));
    }

    /// <inheritdoc />
    public byte Peek(ushort address) => bus.Peek(address);

    /// <inheritdoc />
    public void RegisterDevice(IAddressSpace device) => bus.RegisterDevice(device);

    /// <inheritdoc />
    public void UnregisterDevice(IAddressSpace device) => bus.UnregisterDevice(device);
}
