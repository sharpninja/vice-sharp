using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record DriveJamRecoveryObservation(Transfer[] Transfers, ushort SelectionPc, ushort DrivePc,
        int ElapsedDriveClocks, int Selections, bool MonitorEntered, bool? HostPowerCycle, byte JammedOpcode);

    /// <summary>2026-12-19, ac-jam-host-action. Exercise each JAM byte and each returning 1541 host action.</summary>
    public static IEnumerable<object[]> DriveJamRecoveryCases()
    {
        foreach (var item in Vic20JamRecoveryCases())
        {
            if (string.Equals((string)item[1], "vic20", StringComparison.Ordinal))
                yield return [item[0], item[2]];
        }
    }

    /// <summary>
    /// 2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001 ac-shared-binding.
    /// Observe the real drive fetch at the rewind boundary, then apply a
    /// queued reset through its owning VIC-20 coordinator.
    /// </summary>
    [Theory]
    [MemberData(nameof(DriveJamRecoveryCases))]
    public void Drive_jam_recovery_on_board_matches_pinned_Vice(byte opcode, string action)
    {
        var expected = ExpectedDriveJamRecovery(opcode, action);
        var transfers = new List<Transfer>();
        FetchAudit? audit = null;
        var kernal = new byte[Vic20ViceRomNames.KernalRomSize];
        kernal[0x1FFC] = (byte)(JamRecoveryVector & 0xFF);
        kernal[0x1FFD] = (byte)(JamRecoveryVector >> 8);
        var builder = new ArchitectureBuilder(new FixtureRoms(kernal));
        var host = builder.BuildVic20Machine(new Vic20Descriptor("vic20"));
        StartVic20InstructionFixture(host, cycle: 0);
        var drive = builder.BuildC1541Machine(new C1541Descriptor(), bus => audit = new FetchAudit(bus, transfers));
        var coordinator = new SystemCoordinator();
        coordinator.AttachSystem(host);
        coordinator.AttachSystem(drive);
        host.Bus.Write(JamRamWitness, JamRamOriginal);
        drive.Bus.Write(JamRecoveryPc, opcode);
        drive.Bus.Write(JamRecoveryPc + 1, 0x57);
        var cpu = Assert.IsType<Mos6502>(drive.PrimaryCpu);
        var clock = Assert.IsType<SystemClock>(drive.Clock);
        cpu.SetNextInstructionAddress(JamRecoveryPc);
        Assert.NotNull(audit);
        audit.Clock = clock;
        audit.SourceCycle = () => checked((long)clock.CpuBusSourceClock + 1);
        var selectedPc = (ushort)0;
        var selections = 0;
        bool monitorEntered = false;
        cpu.SelectSharedJamHostAction = active =>
        {
            selections++;
            selectedPc = active.PC;
            monitorEntered = string.Equals(action, "monitor", StringComparison.Ordinal);
            return action switch
            {
                "monitor" => Mos6502.CycleExecution.JamHostAction.Monitor,
                "reset" => Mos6502.CycleExecution.JamHostAction.ResetCpu,
                "power-cycle" => Mos6502.CycleExecution.JamHostAction.PowerCycle,
                _ => Mos6502.CycleExecution.JamHostAction.Continue
            };
        };

        clock.Step();

        // The bus decorator labels the first mapped opcode as a plain Read.
        // Both access paths go through the 1541's address map.
        Assert.NotEmpty(transfers);
        if (transfers[0].Kind == Access.Read)
            transfers[0] = transfers[0] with { Kind = Access.MappedFetch };
        var snapshot = coordinator.CaptureClockSnapshot();
        bool? pendingPowerCycle = snapshot[0] == 3 ? snapshot[^1] == 2 : null;
        CheckDriveJamRecovery(expected, new([.. transfers], selectedPc, cpu.PC,
            checked((int)clock.TotalCycles), selections, monitorEntered, pendingPowerCycle, cpu.SharedJammedOpcode ?? 0));

        if (pendingPowerCycle is { } powerCycle)
        {
            VerifyRestoredDriveJamRequest(host, coordinator, cpu, snapshot, powerCycle);
            Assert.Equal(1, selections);
        }
    }

    /// <summary>2026-12-19, ac-jam-host-action. A restored pending request resets the host and releases the drive JAM.</summary>
    private static void VerifyRestoredDriveJamRequest(IMachine host, SystemCoordinator coordinator, Mos6502 cpu,
        byte[] snapshot, bool powerCycle)
    {
        Assert.Equal(0L, host.Clock.TotalCycles);
        coordinator.RestoreLegacyPosition(0);
        coordinator.RestoreClockSnapshot(snapshot);
        for (int cycle = 0; cpu.SharedJammedOpcode.HasValue && cycle < 16; cycle++)
            coordinator.Step();

        Assert.Null(cpu.SharedJammedOpcode);
        Assert.Equal(6L, host.Clock.TotalCycles);
        Assert.Equal(JamRecoveryVector, host.PrimaryCpu!.PC);
        Assert.Equal(powerCycle ? (byte)0xFF : JamRamOriginal, host.Bus.Peek(JamRamWitness));
    }

    /// <summary>
    /// 2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001 ac-mock-controls.
    /// Reject incorrect rewind, PC, monitor entry, host reset routing and duplicate host action selection.
    /// </summary>
    [Theory]
    [MemberData(nameof(DriveJamRecoveryCases))]
    public void Drive_jam_recovery_comparator_rejects_wrong_host_actions(byte opcode, string action)
    {
        var expected = ExpectedDriveJamRecovery(opcode, action);
        CheckDriveJamRecovery(expected, expected with { Transfers = [.. expected.Transfers] });
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1)] });
        Reject(expected with { Transfers = [.. expected.Transfers.Reverse()] });
        Reject(expected with { SelectionPc = (ushort)(expected.SelectionPc ^ 1) });
        Reject(expected with { DrivePc = (ushort)(expected.DrivePc ^ 1) });
        Reject(expected with { ElapsedDriveClocks = expected.ElapsedDriveClocks + 1 });
        Reject(expected with { Selections = 2 });
        Reject(expected with { MonitorEntered = !expected.MonitorEntered });
        Reject(expected with { HostPowerCycle = expected.HostPowerCycle is { } powerCycle ? !powerCycle : false });
        Reject(expected with { HostPowerCycle = expected.HostPowerCycle.HasValue ? null : true });
        Reject(expected with { JammedOpcode = 0xEA });
        return;

        void Reject(DriveJamRecoveryObservation wrong) =>
            Assert.ThrowsAny<XunitException>(() => CheckDriveJamRecovery(expected, wrong));
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-host-action.
    /// Pinned drivecpu.c:521-538 rewinds fetch before calling the host. Only
    /// Continue contributes a drive clock. Reset actions set EAA0 before requesting
    /// the owning machine's warm reset or power cycle. Observe before that reset runs.
    /// </summary>
    private static DriveJamRecoveryObservation ExpectedDriveJamRecovery(byte opcode, string action)
    {
        Transfer[] fetch = [new(1, Access.MappedFetch, JamRecoveryPc, opcode),
            new(2, Access.MappedFetch, JamRecoveryPc + 1, 0x57)];
        return action switch
        {
            "monitor" => new(fetch, JamRecoveryPc, JamRecoveryPc, 0, 1, true, null, opcode),
            "reset" => new(fetch, JamRecoveryPc, 0xEAA0, 0, 1, false, false, opcode),
            "power-cycle" => new(fetch, JamRecoveryPc, 0xEAA0, 0, 1, false, true, opcode),
            _ => new(fetch, JamRecoveryPc, JamRecoveryPc, 1, 1, false, null, opcode)
        };
    }

    /// <summary>2026-12-19, ac-jam-host-action. Compare ordered bus observations and the host action boundary.</summary>
    private static void CheckDriveJamRecovery(DriveJamRecoveryObservation expected, DriveJamRecoveryObservation actual)
    {
        Assert.Equal(expected.Transfers, actual.Transfers);
        Assert.Equal(expected.SelectionPc, actual.SelectionPc);
        Assert.Equal(expected.DrivePc, actual.DrivePc);
        Assert.Equal(expected.ElapsedDriveClocks, actual.ElapsedDriveClocks);
        Assert.Equal(expected.Selections, actual.Selections);
        Assert.Equal(expected.MonitorEntered, actual.MonitorEntered);
        Assert.Equal(expected.HostPowerCycle, actual.HostPowerCycle);
        Assert.Equal(expected.JammedOpcode, actual.JammedOpcode);
    }
}
