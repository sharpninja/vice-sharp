using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
/// The pinned x64sc reset initializes devices, reads the low and high
/// reset-vector bytes once, and enters the KERNAL without a host step.
/// </summary>
public sealed class MachineResetBusTests
{
    private sealed record ResetResult(long Clock, ushort ProgramCounter, string[] Events);

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Verify reset-bus assertions with independent responses.
    /// Acceptance: Reject wrong reset-event order, dropped reads and duplicate reads.
    /// </summary>
    [Fact]
    public void Reset_assertions_reject_duplicate_or_early_vector_reads()
    {
        var fixture = new ResetResult(0, 0xFCE2,
            ["clocked-device", "mapped-device", "FFFC:E2", "FFFD:FC"]);
        AssertReset(fixture);

        Assert.ThrowsAny<XunitException>(() => AssertReset(fixture with { Clock = 1 }));
        Assert.ThrowsAny<XunitException>(() => AssertReset(fixture with { ProgramCounter = 0xE2FC }));
        Assert.ThrowsAny<XunitException>(() => AssertReset(fixture with
        {
            Events = ["FFFC:E2", "FFFD:FC", .. fixture.Events]
        }));
        Assert.ThrowsAny<XunitException>(() => AssertReset(fixture with
        {
            Events = ["clocked-device", "FFFC:E2", "FFFD:FC", "mapped-device"]
        }));
        Assert.ThrowsAny<XunitException>(() => AssertReset(fixture with
        {
            Events = ["clocked-device", "mapped-device", "FFFC:E2"]
        }));
    }

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Exercise the actual machine and clock resets with a readable bus.
    /// Acceptance: The CPU reads the two reset-vector bytes once, after device initialization.
    /// </summary>
    [Fact]
    public void Machine_reset_reads_the_vector_once_after_device_initialization()
    {
        var events = new List<string>();
        var bus = new ResetBus(events);
        var cpu = new Mos6502(bus);
        var clock = new SystemClock();
        var registry = new DeviceRegistry();
        var clocked = new ClockedResetMarker(events);
        clock.Register(cpu);
        clock.Register(clocked);
        registry.Add(cpu, DeviceRole.Cpu);
        registry.Add(clocked);
        registry.Add(new ResetMarker(events));
        var machine = new Machine(new C64Descriptor(), bus, clock, registry, cpu);

        clock.Step();
        events.Clear();
        machine.Reset();
        AssertReset(new(machine.Clock.TotalCycles, cpu.PC, [.. events]));

        events.Clear();
        machine.Reset();
        AssertReset(new(machine.Clock.TotalCycles, cpu.PC, [.. events]));
    }

    private static void AssertReset(ResetResult result)
    {
        Assert.Equal(0L, result.Clock);
        Assert.Equal((ushort)0xFCE2, result.ProgramCounter);
        Assert.Equal(["clocked-device", "mapped-device", "FFFC:E2", "FFFD:FC"], result.Events);
    }

    private sealed class ClockedResetMarker(List<string> events) : IClockedDevice
    {
        public DeviceId Id => new(0x70000001);
        public string Name => "Clocked marker";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public void Tick() { }
        public void Reset() => events.Add("clocked-device");
    }

    private sealed class ResetMarker(List<string> events) : IDevice
    {
        public DeviceId Id => new(0x70000002);
        public string Name => "Mapped marker";
        public void Reset() => events.Add("mapped-device");
    }

    private sealed class ResetBus(List<string> events) : IBus
    {
        public byte Read(ushort address)
        {
            byte value = address switch
            {
                0xFFFC => 0xE2,
                0xFFFD => 0xFC,
                _ => 0xEA
            };
            events.Add($"{address:X4}:{value:X2}");
            return value;
        }

        public void Write(ushort address, byte value) => throw new NotSupportedException();
        public byte Peek(ushort address) => throw new NotSupportedException();
        public void RegisterDevice(IAddressSpace device) => throw new NotSupportedException();
        public void UnregisterDevice(IAddressSpace device) => throw new NotSupportedException();
    }
}
