using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;

namespace ViceSharp.Architectures.Adhoc;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// <see cref="IMachine"/> implementation produced by an <see cref="AdhocMachineBlueprint"/>.
/// Wraps the bus and clock allocated by the underlying <see cref="IArchitectureBuilder"/>
/// and exposes the registered chip devices through an <see cref="IDeviceRegistry"/>.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed class AdhocMachine : IMachine
{
    public AdhocMachine(IArchitectureDescriptor architecture, IBus bus, IClock clock, IReadOnlyList<IDevice> devices)
    {
        Architecture = architecture;
        Bus = bus;
        Clock = clock;
        Devices = new AdhocDeviceRegistry(devices);
    }

    public IBus Bus { get; }
    public IClock Clock { get; }
    public IDeviceRegistry Devices { get; }
    public IArchitectureDescriptor Architecture { get; }

    public void RunFrame()
    {
        // Run a generic PAL frame so callers driving the adhoc machine from a
        // host get useful default behaviour. Frame size is hard coded for now;
        // a future schema revision can make this configurable.
        Clock.Step(19656);
    }

    public void StepInstruction()
    {
        // Step a single cycle. The ad-hoc loader does not yet know how to ask
        // a specific CPU to advance one instruction in a chip-agnostic way.
        Clock.Step();
    }

    public void Reset()
    {
        Clock.Reset();
        foreach (var device in Devices.All)
        {
            device.Reset();
        }
    }

    public MachineState GetState()
    {
        // Ad-hoc machines are chip-agnostic. Surface a default snapshot until
        // a future schema revision picks a designated CPU role to read from.
        return default;
    }
}
