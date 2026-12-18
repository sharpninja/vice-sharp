namespace ViceSharp.TestHarness.Multisystem;

using ViceSharp.Abstractions;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

/// <summary>
/// Integration tests: SystemCoordinator wrapping a real C64 IMachine. Proves
/// the coordinator-driven path produces the same observable behavior as the
/// previous direct machine.Clock.Step() loop in Program.cs.
///
/// FR/TR: ARCH-MULTISYSTEM-001 (Phase A3 - console host coordinator-driven loop).
/// Use case: Console host wraps a single C64 in a coordinator (backward-compat
/// for --machine-yaml single-machine YAML).
/// Acceptance: After N coordinator.Step() calls, the clock has advanced
/// N cycles from the reset boundary and the CPU matches direct stepping.
/// </summary>
public sealed class CoordinatorRealMachineIntegrationTests
{
    /// <summary>
    /// FR/TR: ARCH-MULTISYSTEM-001
    /// Use case: Coordinator-driven path advances a real C64 machine exactly
    /// as the legacy direct-step loop did.
    /// Acceptance: 50_000 coordinator.Step() calls advance both the
    /// machine and host counters by 50_000 from the native reset epoch.
    /// </summary>
    [Fact]
    public void Coordinator_DrivingRealC64_AdvancesMachineCycles_OneToOne()
    {
        var machine = MachineTestFactory.CreateC64Machine();
        machine.Reset();
        var coord = new SystemCoordinator();
        coord.AttachSystem(machine);
        long resetClock = machine.Clock.TotalCycles;
        Assert.Equal(6, resetClock);

        coord.Step(50_000);

        Assert.Equal(resetClock + 50_000, coord.TotalHostCycles);
        Assert.Equal(resetClock + 50_000, machine.Clock.TotalCycles);
    }

    /// <summary>
    /// FR/TR: ARCH-MULTISYSTEM-001
    /// Use case: Coordinator-driven loop and legacy direct-step loop must
    /// produce identical CPU end state for the same cycle count.
    /// Acceptance: Final PC after 50_000 cycles via coordinator matches final
    /// PC via direct Clock.Step() loop.
    /// </summary>
    [Fact]
    public void Coordinator_DrivingRealC64_ProducesSameCpuState_AsDirectStep()
    {
        var directMachine = MachineTestFactory.CreateC64Machine();
        directMachine.Reset();
        for (int i = 0; i < 50_000; i++)
            directMachine.Clock.Step();
        var directState = directMachine.GetState();

        var coordMachine = MachineTestFactory.CreateC64Machine();
        coordMachine.Reset();
        var coord = new SystemCoordinator();
        coord.AttachSystem(coordMachine);
        coord.Step(50_000);
        var coordState = coordMachine.GetState();

        Assert.Equal(directState.PC, coordState.PC);
        Assert.Equal(directState.A, coordState.A);
        Assert.Equal(directState.X, coordState.X);
        Assert.Equal(directState.Y, coordState.Y);
        Assert.Equal(directState.S, coordState.S);
        Assert.Equal(directState.P, coordState.P);
        Assert.Equal(directState.Cycle, coordState.Cycle);
    }

    /// <summary>
    /// FR/TR: ARCH-MULTISYSTEM-001
    /// Use case: Coordinator.Reset forwards to a real C64.
    /// Acceptance: After Step(1000) then Reset(), both clock views report
    /// the C64 reset epoch and PC matches the reset vector.
    /// </summary>
    [Fact]
    public void Coordinator_Reset_ForwardsToRealMachine()
    {
        var machine = MachineTestFactory.CreateC64Machine();
        machine.Reset();
        var coord = new SystemCoordinator();
        coord.AttachSystem(machine);
        AssertResetBoundary(coord.TotalHostCycles, machine.Clock.TotalCycles, machine.GetState().PC);
        coord.Step(1000);

        coord.Reset();

        AssertResetBoundary(coord.TotalHostCycles, machine.Clock.TotalCycles, machine.GetState().PC);
        coord.Step();
        Assert.Equal(7, coord.TotalHostCycles);
        Assert.Equal(7, machine.Clock.TotalCycles);

        coord.WarmReset();

        AssertResetBoundary(coord.TotalHostCycles, machine.Clock.TotalCycles, machine.GetState().PC);
    }

    /// <summary>
    /// 2026-11-28, FR-MOS6510-TIMING-001 ac-c64-coordinator-reset-epoch and TR-CYCLE-001.
    /// Use case: Validate the coordinator's native reset-boundary assertion.
    /// Acceptance: Reject either clock at zero and a vector at the wrong PC.
    /// </summary>
    [Fact]
    public void C64_reset_boundary_assertions_reject_wrong_clocks_and_vector()
    {
        AssertResetBoundary(6, 6, 0xFCE2);
        Assert.ThrowsAny<XunitException>(() => AssertResetBoundary(0, 6, 0xFCE2));
        Assert.ThrowsAny<XunitException>(() => AssertResetBoundary(6, 0, 0xFCE2));
        Assert.ThrowsAny<XunitException>(() => AssertResetBoundary(6, 6, 0xFCE3));
    }

    /// <summary>2026-11-28, FR-MOS6510-TIMING-001 ac-c64-coordinator-reset-epoch. Compare both clocks and the original reset vector.</summary>
    private static void AssertResetBoundary(long coordinatorClock, long boardClock, ushort pc)
    {
        Assert.Equal(6, coordinatorClock);
        Assert.Equal(6, boardClock);
        Assert.Equal(0xFCE2, pc);
    }
}
