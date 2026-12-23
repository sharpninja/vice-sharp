using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record Vic20TrapObservation(Observation Cpu, byte? Jammed, (int Clock, ushort Pc)[] Handlers);

    /// <summary>2026-12-19. Exercise the VICE VIC-20 ROM admission and all handler return classes.</summary>
    public static IEnumerable<object[]> Vic20RomTrapCases()
    {
        foreach (var board in new[] { "vic20", "vic20ntsc" })
        {
            yield return [board, false, "disallowed"];
            foreach (var packed in new[] { false, true })
            foreach (var path in new[] { "unmatched", "handled", "load", "store", "call" })
                yield return [board, packed, path];
        }
    }

    /// <summary>2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001. Reject incorrect handling of admission, PC or substitute bus operations.</summary>
    [Theory]
    [MemberData(nameof(Vic20RomTrapCases))]
    public void Vic20_rom_trap_comparator_rejects_wrong_redispatch(string board, bool packed, string path)
    {
        Assert.StartsWith("vic20", board, StringComparison.Ordinal);
        var expected = ExpectedVic20RomTrap(path, packed);
        var cpu = expected.Cpu;
        CheckVic20Trap(expected, new(new([.. cpu.Transfers], [.. cpu.ClosingClocks], cpu.Completed), expected.Jammed, [.. expected.Handlers]));
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers, new(3, Access.MappedFetch, cpu.ClosingClocks[0].Pc, 2)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1)] } });
        Reject(expected with { Cpu = cpu with { ClosingClocks = [.. cpu.ClosingClocks.SkipLast(1)] } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { Pc = (ushort)(cpu.Completed.Pc ^ 1) } } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { A = (byte)(cpu.Completed.A ^ 1) } } });
        Reject(expected with { Jammed = expected.Jammed is null ? (byte)2 : null });
        Reject(expected with { Handlers = expected.Handlers.Length == 0 ? [(2, cpu.Completed.Pc)] : [] });
        if (expected.Handlers is [var call])
            Reject(expected with { Handlers = [(call.Clock + 1, call.Pc)] });
        return;

        void Reject(Vic20TrapObservation wrong) => Assert.ThrowsAny<XunitException>(() => CheckVic20Trap(expected, wrong));
    }

    /// <summary>2026-12-19. Compare the complete CPU and trap observations through the same test seam.</summary>
    private static void CheckVic20Trap(Vic20TrapObservation expected, Vic20TrapObservation actual)
    {
        CheckNop(expected.Cpu, actual.Cpu);
        Assert.Equal(expected.Jammed, actual.Jammed);
        Assert.Equal(expected.Handlers, actual.Handlers);
    }

    /// <summary>
    /// 2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001 ac-shared-binding.
    /// Feed each trap result through the production VIC-20 opcode dispatcher.
    /// </summary>
    [Theory]
    [MemberData(nameof(Vic20RomTrapCases))]
    public void Vic20_rom_trap_on_shared_board_matches_pinned_Vice(string board, bool packed, string path)
    {
        var expected = ExpectedVic20RomTrap(path, packed);
        var handlers = new List<(int, ushort)>();
        Mos6502? cpu = null;
        var closed = 0;
        var actual = ObserveSourceBoard(expected.Cpu, board, packed, configure: active =>
        {
            cpu = active;
            active.RomTrapHandler = processor =>
            {
                handlers.Add((closed, processor.PC));
                return SupplyVic20TrapResult(path, processor);
            };
        }, afterCpuTick: (_, ticks) => closed = ticks);
        Assert.NotNull(cpu);
        CheckVic20Trap(expected, new(actual, cpu.SharedJammedOpcode, [.. handlers]));
    }

    /// <summary>2026-12-19, ac-jam-rom-trap-admission. Supply independent trap protocol responses.</summary>
    private static uint SupplyVic20TrapResult(string path, Mos6502 cpu)
    {
        switch (path)
        {
            case "handled":
                cpu.PC = 0x591B;
                cpu.A = 0x78;
                cpu.X = 0x11;
                return 0;
            case "load": return 0x80A9;
            case "store": return 0x25628D;
            case "call": return 0xE46220;
            default: return uint.MaxValue;
        }
    }

    /// <summary>2026-12-19, TEST-MOS6502-OP-JAM-IMP02-001. Exercise the board's KERNAL patch with in-memory IEC media and an unmodified ROM data view.</summary>
    [Theory]
    [InlineData("vic20", false, true, true)]
    [InlineData("vic20", true, false, true)]
    [InlineData("vic20", true, true, false)]
    [InlineData("vic20", true, true, true)]
    [InlineData("vic20ntsc", false, true, true)]
    [InlineData("vic20ntsc", true, false, true)]
    [InlineData("vic20ntsc", true, true, false)]
    [InlineData("vic20ntsc", true, true, true)]
    public void Vic20_installed_serial_trap_uses_only_the_translated_Kernal_view(string board,
        bool mount, bool originalSignature, bool handled)
    {
        const ushort trapPc = 0xEE2E;
        var kernal = new byte[Vic20ViceRomNames.KernalRomSize];
        var offset = trapPc - 0xE000;
        kernal[offset] = 0x20;
        kernal[offset + 1] = originalSignature ? (byte)0xA0 : (byte)0xA1;
        kernal[offset + 2] = 0xE4;
        var transfers = new List<Transfer>();
        FetchAudit? audit = null;
        var machine = new ArchitectureBuilder(new FixtureRoms(kernal)).BuildVic20Machine(
            new Vic20Descriptor(board), bus => audit = new FetchAudit(bus, transfers));
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        if (mount)
            machine.Devices.GetAll<IecDrive>().Single(drive => drive.DriveNumber == 8).InsertDisk(new byte[D64Image.DiskSize35Track]);
        machine.Bus.Write(0x95, handled ? (byte)0x28 : (byte)0x29);
        cpu.SetNextInstructionAddress(trapPc);
        cpu.P = 0x25;
        Assert.NotNull(audit);
        audit.Clock = machine.Clock;
        audit.Origin = machine.Clock.TotalCycles;

        machine.Clock.Step(2);

        var patched = mount && originalSignature;
        var expectedPacket = (uint)((patched ? 0x02 : 0x20) | (kernal[offset + 1] << 8) | (0xE4 << 16));
        Assert.Equal(new Transfer(1, Access.PackedFetch, trapPc, expectedPacket), Assert.Single(transfers));
        Assert.Equal((byte)0x20, machine.Bus.Peek(trapPc));
        Assert.Equal(patched && handled ? (ushort)0xEEB2 : trapPc, cpu.PC);
        Assert.Equal(patched && handled ? (byte)0x20 : (byte)0x25, cpu.P);
        Assert.Null(cpu.SharedJammedOpcode);
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-rom-trap-admission.
    /// Model 6510dtvcore.c:1019-1040, vic20cpu.c:41, and traps.c:357-383.
    /// </summary>
    private static Vic20TrapObservation ExpectedVic20RomTrap(string path, bool packed)
    {
        var disallowed = string.Equals(path, "disallowed", StringComparison.Ordinal);
        var pc = disallowed ? Start : (ushort)0xE120;
        State opening = new(pc, InitialA, 2, 3, InitialS, 0x64);
        Transfer[] trapFetch = packed
            ? [new(1, Access.PackedFetch, pc, 0xE45702)]
            : [new(1, Access.MappedFetch, pc, 2), new(2, Access.MappedFetch, (ushort)(pc + 1), 0x57)];
        (int Clock, ushort Pc)[] handlers = disallowed ? [] : [(2, pc)];
        switch (path)
        {
            case "handled":
                return new(new(trapFetch, [opening, opening], opening with { Pc = 0x591B, A = 0x78, X = 0x11 }), null, handlers);
            case "load":
                return new(new(trapFetch, [opening, opening], opening with { Pc = (ushort)(pc + 2), A = 0x80, P = 0xE4 }),
                    null, handlers);
            case "store":
                var stored = opening with { Pc = (ushort)(pc + 3) };
                return new(new([.. trapFetch, new(3, Access.Write, 0x2562, opening.A)], [opening, opening, stored], stored),
                    null, handlers);
            case "call":
                var call = ExpectedCallBody(opening, drive: false, 0x62, 0xE4, alias: false);
                return new(new([.. trapFetch, .. call.Transfers], call.Closing, call.Completed), null, handlers);
            default:
                return new(new(trapFetch, [opening, opening, opening], opening), 2, handlers);
        }
    }
}
