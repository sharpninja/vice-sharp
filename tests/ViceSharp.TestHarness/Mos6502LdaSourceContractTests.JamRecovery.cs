using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private const ushort JamRecoveryPc = 0x0200;
    private const ushort JamRecoveryVector = 0x3678;
    private const ushort JamRamWitness = 0x0090;
    private const byte JamRamOriginal = 0x31;

    private sealed record JamRecoveryObservation(Transfer[] Transfers, State Selected, State Completed,
        byte? Jammed, long FinalClock, int Selections, byte RamWitness);

    /// <summary>2026-12-19. Run all twelve JAM bytes through the VIC-20 host action matrix.</summary>
    public static IEnumerable<object[]> Vic20JamRecoveryCases()
    {
        byte[] opcodes = [0x02, 0x12, 0x22, 0x32, 0x42, 0x52, 0x62, 0x72, 0x92, 0xB2, 0xD2, 0xF2];
        foreach (var opcode in opcodes)
        foreach (var board in new[] { "vic20", "vic20ntsc" })
        foreach (var action in new[] { "continue", "monitor", "reset", "power-cycle" })
            yield return [opcode, board, action];
    }

    /// <summary>
    /// 2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001 ac-mock-controls.
    /// Reject duplicate action selections, wrong reset timing or vector order,
    /// incorrect monitor import and failure to distinguish warm reset from power-on fill.
    /// </summary>
    [Theory]
    [MemberData(nameof(Vic20JamRecoveryCases))]
    public void Vic20_jam_recovery_comparator_rejects_wrong_host_actions(byte opcode, string board, string action)
    {
        Assert.StartsWith("vic20", board, StringComparison.Ordinal);
        var expected = ExpectedVic20JamRecovery(opcode, action);
        CheckJamRecovery(expected, expected with { Transfers = [.. expected.Transfers] });
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1)] });
        Reject(expected with { Transfers = [.. expected.Transfers, expected.Transfers[^1]] });
        Reject(expected with { Selections = 2 });
        Reject(expected with { FinalClock = expected.FinalClock + 1 });
        Reject(expected with { RamWitness = (byte)(expected.RamWitness ^ 1) });
        Reject(expected with { Selected = expected.Selected with { Pc = (ushort)(expected.Selected.Pc ^ 1) } });
        Reject(expected with { Completed = expected.Completed with { P = (byte)(expected.Completed.P ^ 4) } });
        Reject(expected with { Jammed = expected.Jammed is null ? opcode : null });
        return;

        void Reject(JamRecoveryObservation wrong) => Assert.ThrowsAny<XunitException>(() => CheckJamRecovery(expected, wrong));
    }

    /// <summary>2026-12-19. Apply the same VIC-20 host action requirements to mock and board observations.</summary>
    private static void CheckJamRecovery(JamRecoveryObservation expected, JamRecoveryObservation actual)
    {
        Assert.Equal(expected.Transfers.Select(AsPhysicalNopTransfer), actual.Transfers.Select(AsPhysicalNopTransfer));
        Assert.Equal(expected.Selected, actual.Selected);
        Assert.Equal(expected.Completed, actual.Completed);
        Assert.Equal(expected.Jammed, actual.Jammed);
        Assert.Equal(expected.FinalClock, actual.FinalClock);
        Assert.Equal(expected.Selections, actual.Selections);
        Assert.Equal(expected.RamWitness, actual.RamWitness);
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-host-action.
    /// mainviccpu.c:457-477,607-628 and 6510dtvcore.c:417-428 rebase
    /// reset to six, read both vector bytes, retain GPRs and set I.
    /// </summary>
    private static JamRecoveryObservation ExpectedVic20JamRecovery(byte opcode, string action)
    {
        State opening = new(JamRecoveryPc, 0xA1, 0x35, 0x68, 0xFA, 0xE9);
        Transfer[] fetch = [new(11, Access.Read, JamRecoveryPc, opcode), new(12, Access.MappedFetch, JamRecoveryPc + 1, 0x57)];
        if (action is "reset" or "power-cycle")
            return new([.. fetch, new(6, Access.Read, 0xFFFC, 0x78), new(6, Access.Read, 0xFFFD, 0x36)],
                opening, opening with { Pc = JamRecoveryVector, P = 0xED }, null, 6, 1,
                string.Equals(action, "power-cycle", StringComparison.Ordinal) ? (byte)0xFF : JamRamOriginal);
        if (string.Equals(action, "monitor", StringComparison.Ordinal))
            return new(fetch, opening, new(0xE125, 0x43, 0x21, 0x82, 0xFD, 0x2C), opcode, 12, 1, JamRamOriginal);
        return new(fetch, opening, opening, opcode, 13, 1, JamRamOriginal);
    }

    /// <summary>2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001 ac-shared-binding. Apply the tested action across the live VIC-20 clock and reset binding.</summary>
    [Theory]
    [MemberData(nameof(Vic20JamRecoveryCases))]
    public void Vic20_jam_recovery_on_board_matches_pinned_Vice(byte opcode, string board, string action)
    {
        var expected = ExpectedVic20JamRecovery(opcode, action);
        var transfers = new List<Transfer>();
        FetchAudit? audit = null;
        var kernal = new byte[Vic20ViceRomNames.KernalRomSize];
        kernal[0x1FFC] = (byte)(JamRecoveryVector & 0xFF);
        kernal[0x1FFD] = (byte)(JamRecoveryVector >> 8);
        var machine = new ArchitectureBuilder(new FixtureRoms(kernal)).BuildVic20Machine(
            new Vic20Descriptor(board), bus => audit = new FetchAudit(bus, transfers));
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        clock.RestoreLegacyPosition(10);
        Assert.NotNull(audit);
        audit.Clock = clock;
        machine.Bus.Write(JamRecoveryPc, opcode);
        machine.Bus.Write(JamRecoveryPc + 1, 0x57);
        machine.Bus.Write(JamRamWitness, JamRamOriginal);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        cpu.SetNextInstructionAddress(JamRecoveryPc);
        cpu.A = expected.Selected.A;
        cpu.X = expected.Selected.X;
        cpu.Y = expected.Selected.Y;
        cpu.S = expected.Selected.S;
        cpu.P = expected.Selected.P;
        var selections = 0;
        State? selected = null;
        cpu.SelectSharedJamHostAction = active =>
        {
            selections++;
            selected = CaptureJamState(active);
            return SelectVic20JamAction(active, action);
        };

        clock.Step(string.Equals(action, "continue", StringComparison.Ordinal) ? 3 : 2);

        Assert.NotNull(selected);
        CheckJamRecovery(expected, new([.. transfers], selected, CaptureJamState(cpu), cpu.SharedJammedOpcode,
            clock.TotalCycles, selections, machine.Bus.Peek(JamRamWitness)));
    }

    /// <summary>2026-12-19, ac-jam-host-action. Select a host action and script the register import a monitor may supply.</summary>
    private static Mos6502.CycleExecution.JamHostAction SelectVic20JamAction(Mos6502 cpu, string action)
    {
        switch (action)
        {
            case "monitor":
                cpu.PC = 0xE125;
                cpu.A = 0x43;
                cpu.X = 0x21;
                cpu.Y = 0x82;
                cpu.S = 0xFD;
                cpu.P = 0x2C;
                return Mos6502.CycleExecution.JamHostAction.Monitor;
            case "reset": return Mos6502.CycleExecution.JamHostAction.ResetCpu;
            case "power-cycle": return Mos6502.CycleExecution.JamHostAction.PowerCycle;
            default: return Mos6502.CycleExecution.JamHostAction.Continue;
        }
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-latch-and-interrupts.
    /// Verify that a reset clears JAM and restoring a real CPU execution image
    /// keeps the prior opcode latched even when memory now contains INX.
    /// </summary>
    [Theory]
    [InlineData("1541", 1, 1)]
    [InlineData("vic20", 2, 4)]
    [InlineData("vic20", 3, 3)]
    [InlineData("vic20ntsc", 2, 4)]
    [InlineData("vic20ntsc", 3, 3)]
    public void Shared_jam_execution_image_restores_latched_dispatch(string board, int captureTick, int resumeTicks)
    {
        var builder = new ArchitectureBuilder(new FixtureRoms());
        var machine = string.Equals(board, "1541", StringComparison.Ordinal)
            ? builder.BuildC1541Machine(new C1541Descriptor())
            : builder.BuildVic20Machine(new Vic20Descriptor(board));
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        if (!string.Equals(board, "1541", StringComparison.Ordinal))
            StartVic20InstructionFixture(machine);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        machine.Bus.Write(JamRecoveryPc, 0x12);
        machine.Bus.Write(JamRecoveryPc + 1, 0x57);
        cpu.SetNextInstructionAddress(JamRecoveryPc);
        cpu.X = 0x25;
        var selections = 0;
        cpu.SelectSharedJamHostAction = _ =>
        {
            selections++;
            return Mos6502.CycleExecution.JamHostAction.Continue;
        };
        clock.Step(captureTick);
        Assert.Equal((byte)0x12, cpu.SharedJammedOpcode);
        var original = CaptureJamState(cpu);
        var image = cpu.CaptureExecutionImage();
        var restoreClock = clock.CaptureClockRollback();

        cpu.Reset();
        Assert.Null(cpu.SharedJammedOpcode);
        machine.Bus.Write(JamRecoveryPc, 0xE8);
        clock.AdoptElapsedCycles(clock.TotalCycles + 1);
        restoreClock();
        cpu.RestoreExecutionImage(image);
        Assert.Equal(image, cpu.CaptureExecutionImage());
        var origin = clock.TotalCycles;
        clock.Step(resumeTicks);

        Assert.Equal(original, CaptureJamState(cpu));
        Assert.Equal((byte)0x12, cpu.SharedJammedOpcode);
        Assert.Equal(resumeTicks, clock.TotalCycles - origin);
        Assert.Equal(1, selections);
    }

    /// <summary>2026-12-19. Capture the same full register state used by the source-derived mock.</summary>
    private static State CaptureJamState(Mos6502 cpu) => new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
}
