using ViceSharp.Architectures.C1541;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private const int DriveIdleOpeningClock = 40;
    private const ushort DriveIdleTrapAddress = 0xEC9B;
    private const ushort DriveIdleContinuation = 0xEBFF;

    private sealed record DriveIdleTrapObservation(Transfer[] Transfers, State Final, int Clock,
        byte? JammedOpcode, int HostSelections);

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Share the exact mock inputs with the drive board binding.</summary>
    public static TheoryData<string, int, int, int> DriveIdleTrapCases { get; } = new()
    {
        { "alarm-first", 62, 83, 62 },
        { "stop-first", 83, 62, 62 },
        { "same-deadline", 62, 62, 62 },
        { "no-alarm", int.MaxValue, 62, 62 },
        { "stop-inside-fetch", 83, 41, 41 },
        { "alarm-inside-fetch", 41, 83, 41 },
        { "raw-jump", 62, 83, 43 },
        { "wrong-signature", 62, 83, 41 },
        { "disabled-address", 62, 83, 62 },
        { "other-address", 62, 83, 41 }
    };

    /// <summary>
    /// 2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001 ac-shared-binding.
    /// Observe the raw drive ROM, monitor redirect, live VIA timer and coordinator stop policy.
    /// </summary>
    [Theory]
    [MemberData(nameof(DriveIdleTrapCases))]
    public void Drive_idle_trap_on_board_matches_pinned_Vice(string scenario, int alarmClock, int stopClock, int finalClock)
    {
        var expected = ExpectedDriveIdleTrap(scenario, finalClock);
        var rom = new byte[0x4000];
        rom[0x2C9B] = scenario is "wrong-signature" ? (byte)0x02 : (byte)0x4C;
        rom[0x2C9C] = 0xFF;
        rom[0x2C9D] = scenario is "disabled-address" ? (byte)0xEA : (byte)0xEB;
        rom[^1] = 0x02;
        var transfers = new List<Transfer>();
        FetchAudit? audit = null;
        var machine = new ArchitectureBuilder(new FixtureRoms(driveDos: rom)).BuildC1541Machine(
            new C1541Descriptor { TrapIdle = true }, bus => audit = new FetchAudit(bus, transfers));
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        ushort openingPc = expected.Transfers[0].Address;
        machine.Bus.Write(0, 0x57);
        machine.Bus.Write(0x0200, 0x02);
        machine.Bus.Write(0x0201, 0x57);
        cpu.SetNextInstructionAddress(openingPc);
        if (expected.JammedOpcode.HasValue && expected.HostSelections == 0)
        {
            LatchDriveJamBeforeIdleProbe(cpu, clock, openingPc);
            machine.Bus.Write(0x0200, 0xEA);
        }

        clock.RestoreLegacyPosition(DriveIdleOpeningClock);
        if (alarmClock != int.MaxValue)
        {
            int timer = alarmClock - DriveIdleOpeningClock;
            machine.Bus.Write(0x1804, (byte)timer);
            machine.Bus.Write(0x1805, (byte)(timer >> 8));
        }
        cpu.A = expected.Final.A;
        cpu.X = expected.Final.X;
        cpu.Y = expected.Final.Y;
        cpu.S = expected.Final.S;
        cpu.P = expected.Final.P;
        Assert.NotNull(audit);
        audit.Clock = clock;
        audit.SourceCycle = () => checked((long)clock.CpuBusSourceClock + 1);
        int hostSelections = 0;
        cpu.SelectSharedJamHostAction = _ =>
        {
            hostSelections++;
            return Mos6502.CycleExecution.JamHostAction.Continue;
        };

        using (clock.UseDriveStopClock(stopClock))
            machine.StepInstruction();

        CheckDriveIdleTrap(expected, new(transfers.Select(AsPhysicalNopTransfer).ToArray(), CaptureJamState(cpu),
            checked((int)clock.TotalCycles), cpu.SharedJammedOpcode, hostSelections));
    }

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Use the real first-JAM monitor path to redirect a still-jammed drive.</summary>
    private static void LatchDriveJamBeforeIdleProbe(Mos6502 cpu, SystemClock clock, ushort openingPc)
    {
        cpu.SetNextInstructionAddress(0x0200);
        cpu.SelectSharedJamHostAction = active =>
        {
            active.SetNextInstructionAddress(openingPc);
            return Mos6502.CycleExecution.JamHostAction.Monitor;
        };
        clock.Step();
        Assert.Equal((byte)0x02, cpu.SharedJammedOpcode);
        Assert.Equal(0L, clock.TotalCycles);
    }

    /// <summary>
    /// 2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001 ac-mock-controls.
    /// Verify the two bounds on the stock idle clock assignment and the distinct
    /// outcomes of a raw JMP, a retained JAM opcode, and a disabled patch.
    /// </summary>
    [Theory]
    [MemberData(nameof(DriveIdleTrapCases))]
    public void Drive_idle_trap_comparator_rejects_wrong_source_branch(string scenario, int alarmClock,
        int stopClock, int finalClock)
    {
        Assert.True(alarmClock > DriveIdleOpeningClock);
        Assert.True(stopClock > DriveIdleOpeningClock);
        int expectedClock = scenario switch
        {
            "raw-jump" => DriveIdleOpeningClock + 3,
            "wrong-signature" or "other-address" => DriveIdleOpeningClock + 1,
            _ => Math.Min(alarmClock, stopClock)
        };
        var expected = ExpectedDriveIdleTrap(scenario, expectedClock);
        var scripted = expected with { Transfers = [.. expected.Transfers], Clock = finalClock };
        CheckDriveIdleTrap(expected, scripted);
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1)] });
        Reject(expected with { Transfers = [.. expected.Transfers.Reverse()] });
        var first = expected.Transfers[0];
        Reject(expected with { Transfers = [first with { Clock = first.Clock + 1 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [first with { Data = first.Data ^ 1 }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Final = expected.Final with { Pc = (ushort)(expected.Final.Pc ^ 1) } });
        Reject(expected with { Final = expected.Final with { X = (byte)(expected.Final.X ^ 1) } });
        Reject(expected with { Clock = expected.Clock + 1 });
        if (expected.Clock < DriveIdleOpeningClock + 3)
            Reject(expected with { Clock = DriveIdleOpeningClock + 3 });
        Reject(expected with { JammedOpcode = expected.JammedOpcode.HasValue ? null : (byte)0x02 });
        Reject(expected with { HostSelections = expected.HostSelections + 1 });
        return;

        void Reject(DriveIdleTrapObservation wrong) =>
            Assert.ThrowsAny<XunitException>(() => CheckDriveIdleTrap(expected, wrong));
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-drive-rom-idle-trap.
    /// In pinned VICE, the monitor changes the drive register PC without
    /// clearing JAM. The next fetch can see raw JMP while the retained $02
    /// dispatches the configured trap. Address matching remains independent of the byte read.
    /// </summary>
    private static DriveIdleTrapObservation ExpectedDriveIdleTrap(string scenario, int finalClock)
    {
        State state = new(DriveIdleContinuation, 0xA1, 0x35, 0x68, 0xFA, 0xE9);
        Transfer[] jumpFetch = [new(41, Access.Read, DriveIdleTrapAddress, 0x4C),
            new(42, Access.Read, DriveIdleTrapAddress + 1, 0xFF), new(43, Access.Read, DriveIdleTrapAddress + 2, 0xEB)];
        return scenario switch
        {
            "raw-jump" => new(jumpFetch, state, finalClock, null, 0),
            "wrong-signature" => new([new(41, Access.Read, DriveIdleTrapAddress, 0x02),
                new(42, Access.Read, DriveIdleTrapAddress + 1, 0xFF)], state with { Pc = DriveIdleTrapAddress }, finalClock, 0x02, 1),
            "disabled-address" => new([new(41, Access.Read, 0xFFFF, 0x02), new(42, Access.Read, 0x0000, 0x57)],
                state with { Pc = 0xFFFF }, finalClock, null, 0),
            "other-address" => new([new(41, Access.Read, 0x0200, 0xEA), new(42, Access.Read, 0x0201, 0x57)],
                state with { Pc = 0x0200 }, finalClock, 0x02, 0),
            _ => new(jumpFetch, state, finalClock, 0x02, 0)
        };
    }

    /// <summary>2026-12-19, ac-drive-rom-idle-trap. Compare the completed drive state and ordered mapped bus observations.</summary>
    private static void CheckDriveIdleTrap(DriveIdleTrapObservation expected, DriveIdleTrapObservation actual)
    {
        Assert.Equal(expected.Transfers, actual.Transfers);
        Assert.Equal(expected.Final, actual.Final);
        Assert.Equal(expected.Clock, actual.Clock);
        Assert.Equal(expected.JammedOpcode, actual.JammedOpcode);
        Assert.Equal(expected.HostSelections, actual.HostSelections);
    }
}
