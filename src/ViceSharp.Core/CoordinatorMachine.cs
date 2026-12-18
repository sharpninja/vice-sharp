using System.Collections.Generic;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;

namespace ViceSharp.Core;

/// <summary>
/// Presents a coordinator-driven rig - a C64 host plus its true-drive 1541
/// peripheral(s), wired together over the IEC bus - as a single
/// <see cref="IMachine"/>, so the host runtime (which only knows IMachine)
/// transparently runs the whole rig in cycle-lockstep.
///
/// Bus / Clock / Devices / Architecture / state are the C64 host's - that is
/// what the runtime reads for video, memory, and status. RunFrame /
/// StepInstruction / Reset drive the <see cref="SystemCoordinator"/> so the
/// C64 and the drive advance together (the drive also catches up lazily on
/// every IEC access via the coordinator's peripheral sync).
/// </summary>
public sealed class CoordinatorMachine : IMachine
{
    private readonly IMachine _host;
    private readonly SystemCoordinator _coordinator;
    private readonly Action _stepCoordinator;
    private readonly int _hostCyclesPerFrame;

    public CoordinatorMachine(
        IMachine host,
        SystemCoordinator coordinator,
        int hostCyclesPerFrame,
        IInterSystemBus? iecBus = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(coordinator);
        if (hostCyclesPerFrame <= 0)
            throw new ArgumentOutOfRangeException(nameof(hostCyclesPerFrame), hostCyclesPerFrame, "Frame cycle count must be positive.");

        _host = host;
        _coordinator = coordinator;
        _stepCoordinator = coordinator.Step;
        _hostCyclesPerFrame = hostCyclesPerFrame;
        IecBus = iecBus;
    }

    /// <summary>
    /// The live inter-system IEC bus the rig's peripherals are wired to (the
    /// bus that actually carries traffic), or null. Distinct from the host's
    /// internal always-on bus; used by the host runtime to monitor real IEC
    /// activity on the true-drive path.
    /// </summary>
    public IInterSystemBus? IecBus { get; }

    /// <summary>The C64 host machine presented to the runtime.</summary>
    public IMachine Host => _host;

    /// <summary>The coordinator driving the host + its peripherals.</summary>
    public SystemCoordinator Coordinator => _coordinator;

    public IBus Bus => _host.Bus;

    public IClock Clock => _host.Clock;

    /// <summary>The rig's primary CPU is the C64 host's CPU (drive CPUs are their own systems).</summary>
    public ICpu? PrimaryCpu => _host.PrimaryCpu;

    /// <summary>
    /// The rig's per-CPU roster: the host first (system 0) then each peripheral system's CPU,
    /// each carrying its own ExecutedCycles and clock so the status surface lists every CPU -
    /// host and each drive - distinctly.
    /// </summary>
    public IReadOnlyList<CpuInfo> CpuInfos
    {
        get
        {
            var roster = new List<CpuInfo>(_coordinator.Systems.Count);
            foreach (var system in _coordinator.Systems)
            {
                if (system.PrimaryCpu is { } cpu)
                    roster.Add(new CpuInfo(system.Architecture.MachineName, cpu.ExecutedCycles, system.Clock.FrequencyHz));
            }

            return roster;
        }
    }

    public IDeviceRegistry Devices => _host.Devices;

    public IArchitectureDescriptor Architecture => _host.Architecture;

    public MachineState GetState() => _host.GetState();

    public void RunFrame() => _coordinator.Step(_hostCyclesPerFrame);

    /// <summary>
    /// 2026-11-26, FR-CPU-TRACE-001 and TR-PUBSUB-CPU-001.
    /// Use the same staged CPU boundary when the rig coordinates other systems.
    /// 2026-11-27, TR-LIB-001 ac-step-after-vic-dma-hold. Keep stepping the coordinator during an opcode-fetch hold.
    /// </summary>
    public void StepInstruction()
    {
        var cpu = _host.PrimaryCpu;
        if ((cpu as Mos6502)?.ActiveCycleExecution is { } staged)
        {
            staged.StepInstruction(_stepCoordinator);
            return;
        }

        do
        {
            _coordinator.Step();
        }
        while (cpu is not null && !cpu.IsInstructionBoundary);
    }

    public void Reset() => _coordinator.Reset();

    /// <summary>
    /// 2026-11-25, FR-HOST-006 and FR-MOS6510-PORT-001 ac-06.
    /// Warm-reset the host through the same coordinator that resets its peripherals.
    /// </summary>
    public void WarmReset() => _coordinator.WarmReset();
}
