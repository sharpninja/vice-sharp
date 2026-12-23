using ViceSharp.Architectures.C1541;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record DriveTrapObservation(Transfer[] Transfers, State Final, int Clocks,
        byte? JammedOpcode, int HostSelections);

    /// <summary>
    /// 2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001 ac-shared-binding.
    /// Exercise the wrapped operand through real drive RAM and DOS ROM at the disabled trap boundary.
    /// </summary>
    [Theory]
    [InlineData(0xFFFF, 0x02, 1)]
    [InlineData(0xFFFF, 0x02, 2)]
    [InlineData(0xFFFE, 0x02, 1)]
    [InlineData(0xFFFF, 0x12, 1)]
    [InlineData(0xEC9B, 0x4C, 1)]
    public void Drive_disabled_trap_on_board_matches_pinned_Vice(ushort pc, byte opcode, int instructions)
    {
        var expected = ExpectedDriveTrap(pc, opcode, instructions);
        var rom = new byte[0x4000];
        rom[pc - 0xC000] = opcode;
        if (pc == 0xEC9B)
        {
            rom[0x2C9C] = 0xFF;
            rom[0x2C9D] = 0xEB;
        }
        if (pc == 0xFFFE)
            rom[^1] = 0x57;

        var transfers = new List<Transfer>();
        FetchAudit? audit = null;
        var machine = new ArchitectureBuilder(new FixtureRoms(driveDos: rom)).BuildC1541Machine(
            new C1541Descriptor(), bus => audit = new FetchAudit(bus, transfers));
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        var origin = clock.TotalCycles;
        Assert.NotNull(audit);
        audit.Clock = clock;
        audit.Origin = origin;
        audit.SourceCycle = () => checked((long)clock.CpuBusSourceClock + 1);
        machine.Bus.Write(0, 0x57);
        cpu.SetNextInstructionAddress(pc);
        cpu.A = expected.Final.A;
        cpu.X = expected.Final.X;
        cpu.Y = expected.Final.Y;
        cpu.S = expected.Final.S;
        cpu.P = expected.Final.P;
        var hostSelections = 0;
        cpu.SelectSharedJamHostAction = _ =>
        {
            hostSelections++;
            return Mos6502.CycleExecution.JamHostAction.Continue;
        };

        for (int index = 0; index < instructions; index++)
            machine.StepInstruction();

        CheckDriveTrap(expected, new(transfers.Select(AsPhysicalNopTransfer).ToArray(), CaptureJamState(cpu),
            checked((int)(clock.TotalCycles - origin)), cpu.SharedJammedOpcode, hostSelections));
    }

    /// <summary>
    /// 2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001 ac-mock-controls.
    /// Prove the disabled-trap regression check detects a missing or premature
    /// wrapped read, incorrect PC, clock rewind, or spurious JAM callback.
    /// </summary>
    [Theory]
    [InlineData(0xFFFF, 0x02, 1)]
    [InlineData(0xFFFF, 0x02, 2)]
    [InlineData(0xFFFE, 0x02, 1)]
    [InlineData(0xFFFF, 0x12, 1)]
    [InlineData(0xEC9B, 0x4C, 1)]
    public void Drive_disabled_trap_comparator_rejects_wrong_clock_and_latch(ushort pc, byte opcode, int instructions)
    {
        var expected = ExpectedDriveTrap(pc, opcode, instructions);
        CheckDriveTrap(expected, expected with { Transfers = [.. expected.Transfers] });
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1)] });
        var last = expected.Transfers[^1];
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1), last with { Address = (ushort)(last.Address ^ 1) }] });
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1), last with { Clock = last.Clock - 1 }] });
        Reject(expected with { Final = expected.Final with { Pc = (ushort)(expected.Final.Pc ^ 1) } });
        Reject(expected with { Final = expected.Final with { X = (byte)(expected.Final.X ^ 1) } });
        Reject(expected with { Clocks = expected.Clocks + 1 });
        Reject(expected with { JammedOpcode = expected.JammedOpcode.HasValue ? null : (byte)0x02 });
        Reject(expected with { HostSelections = expected.HostSelections + 1 });
        return;

        void Reject(DriveTrapObservation wrong) => Assert.ThrowsAny<XunitException>(() => CheckDriveTrap(expected, wrong));
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-drive-disabled-trap-ffff.
    /// The false match returns zero and retains both fetch clocks. Ordinary
    /// mapped ROM at EC9B still supplies the unpatched JMP EBFF.
    /// </summary>
    private static DriveTrapObservation ExpectedDriveTrap(ushort pc, byte opcode, int instructions)
    {
        State state = new(pc, 0xA1, 0x35, 0x68, 0xFA, 0xE9);
        if (opcode == 0x4C)
            return new([new(1, Access.Read, 0xEC9B, 0x4C), new(2, Access.Read, 0xEC9C, 0xFF),
                new(3, Access.Read, 0xEC9D, 0xEB)], state with { Pc = 0xEBFF }, 3, null, 0);

        var transfers = new List<Transfer>();
        var operandAddress = unchecked((ushort)(pc + 1));
        bool handled = pc == ushort.MaxValue && opcode == 0x02;
        for (int index = 0; index < instructions; index++)
        {
            transfers.Add(new(2 * index + 1, Access.Read, pc, opcode));
            transfers.Add(new(2 * index + 2, Access.Read, operandAddress, 0x57));
        }
        return new([.. transfers], state, handled ? instructions * 2 : 1, handled ? null : opcode, handled ? 0 : 1);
    }

    /// <summary>2026-12-19, ac-drive-disabled-trap-ffff. Apply the same assertions to the scripted and real drive.</summary>
    private static void CheckDriveTrap(DriveTrapObservation expected, DriveTrapObservation actual)
    {
        Assert.Equal(expected.Transfers, actual.Transfers);
        Assert.Equal(expected.Final, actual.Final);
        Assert.Equal(expected.Clocks, actual.Clocks);
        Assert.Equal(expected.JammedOpcode, actual.JammedOpcode);
        Assert.Equal(expected.HostSelections, actual.HostSelections);
    }
}
