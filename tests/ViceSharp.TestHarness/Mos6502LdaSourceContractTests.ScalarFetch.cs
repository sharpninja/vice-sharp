using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    /// <summary>2026-12-19. Select portable KERNAL fetch cases on both stock VIC-20 boards.</summary>
    public static IEnumerable<object[]> Vic20ScalarFetchCases()
    {
        foreach (var board in new[] { "vic20", "vic20ntsc" })
        foreach (var path in new[] { "immediate", "absolute-live", "last-direct", "first-mapped", "sequential", "jam-refetch", "trap" })
            yield return [board, path];
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-LDA-IMM-001 ac-direct-fetch and
    /// FR-MOS6502-OP-JAM-IMP02-001 ac-jam-rom-trap-admission. Exercise the scalar
    /// comparator with separate transfer clocks and independently supplied byte values.
    /// </summary>
    [Theory]
    [MemberData(nameof(Vic20ScalarFetchCases))]
    public void Vic20_scalar_fetch_comparator_rejects_wrong_mode_and_slot(string board, string path)
    {
        Assert.StartsWith("vic20", board, StringComparison.Ordinal);
        var expected = ExpectedVic20ScalarFetch(path);
        CheckVic20ScalarFetch(expected, new([.. expected.Transfers], [.. expected.ClosingClocks], expected.Completed));
        var first = expected.Transfers[0];
        var last = expected.Transfers[^1];
        Reject(expected with { Transfers = [first with { Kind = Access.PackedFetch }, .. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1), last with { Clock = last.Clock + 1 }] });
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1), last with { Data = last.Data ^ 1 }] });
        Reject(expected with { Transfers = [.. expected.Transfers.SkipLast(1)] });
        Reject(expected with { Completed = expected.Completed with { Pc = (ushort)(expected.Completed.Pc ^ 1) } });
        Reject(expected with { Completed = expected.Completed with { A = (byte)(expected.Completed.A ^ 1) } });
        return;

        void Reject(Observation wrong) => Assert.ThrowsAny<XunitException>(() => CheckVic20ScalarFetch(expected, wrong));
    }

    /// <summary>2026-12-19. Compare direct scalar fetch separately from raw mapped callbacks.</summary>
    private static void CheckVic20ScalarFetch(Observation expected, Observation actual) => CheckNop(expected, actual);

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-LDA-ABS-001 ac-direct-fetch.
    /// Run the portable path on either PAL or NTSC with scripted ROM changes between fetch clocks.
    /// </summary>
    [Theory]
    [MemberData(nameof(Vic20ScalarFetchCases))]
    public void Vic20_scalar_fetch_through_shared_board_matches_pinned_Vice(string board, string path)
    {
        var expected = ExpectedVic20ScalarFetch(path);
        var opening = expected.ClosingClocks[0];
        var (kernal, basic) = CreateScalarFetchRoms(path, opening.Pc);
        var transfers = new List<Transfer>();
        FetchAudit? audit = null;
        var machine = new ArchitectureBuilder(new FixtureRoms(kernal, basic)).BuildVic20Machine(
            new Vic20Descriptor(board), bus => audit = new FetchAudit(bus, transfers), usePackedKernalFetch: false);
        Assert.NotNull(audit);
        audit.Clock = machine.Clock;
        audit.Origin = machine.Clock.TotalCycles;
        var dataTransfers = expected.Transfers.Where(item => item.Kind == Access.Read).ToArray();
        if (dataTransfers.Length != 0)
            machine.Bus.RegisterDevice(new MappedMemory(machine.Clock, dataTransfers, expected.Completed.Pc, claimsAll: false));
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        StartVic20InstructionFixture(machine);
        cpu.SetNextInstructionAddress(opening.Pc);
        cpu.A = opening.A;
        cpu.X = opening.X;
        cpu.Y = opening.Y;
        cpu.S = opening.S;
        cpu.P = opening.P;
        if (string.Equals(path, "trap", StringComparison.Ordinal))
            cpu.RomTrapHandler = static _ => 0x80A9;

        var rom = Assert.IsType<RomDevice>(machine.Devices.GetByRole(DeviceRole.KernalRom));
        var slot = 0;
        var closing = new ClosingClockAudit(cpu, () => ChangeScalarFetchRom(path, ++slot, rom, kernal));
        machine.Clock.Register(closing);
        machine.Clock.Step(expected.ClosingClocks.Length);

        CheckVic20ScalarFetch(expected, new([.. transfers], [.. closing.States], new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P)));
        if (string.Equals(path, "jam-refetch", StringComparison.Ordinal))
            Assert.Equal((byte)0x12, cpu.SharedJammedOpcode);
    }

    /// <summary>2026-12-19, ac-direct-fetch. Seed the independent portable ROM and ordinary BASIC fallback bytes.</summary>
    private static (byte[] Kernal, byte[] Basic) CreateScalarFetchRoms(string path, ushort pc)
    {
        var kernal = new byte[Vic20ViceRomNames.KernalRomSize];
        var basic = new byte[Vic20ViceRomNames.BasicRomSize];
        if (string.Equals(path, "sequential", StringComparison.Ordinal))
        {
            basic[^2] = 0x80;
            basic[^1] = 0x57;
            kernal[0] = 0xA9;
            kernal[1] = 0x80;
        }
        else
        {
            var offset = pc - 0xE000;
            var (opcode, low, high) = path switch
            {
                "absolute-live" => (0xAD, 0x11, 0x22),
                "jam-refetch" => (0x12, 0x57, 0xC7),
                "trap" => (0x02, 0x57, 0xC7),
                _ => (0xA9, 0x80, 0xC7)
            };
            kernal[offset] = (byte)opcode;
            kernal[offset + 1] = (byte)low;
            kernal[offset + 2] = (byte)high;
        }
        return (kernal, basic);
    }

    /// <summary>2026-12-19, ac-direct-fetch. Change only future bytes so early packet capture is observable.</summary>
    private static void ChangeScalarFetchRom(string path, int slot, RomDevice rom, byte[] kernal)
    {
        switch (path, slot)
        {
            case ("absolute-live", 1): kernal[0x121] = 0x50; break;
            case ("absolute-live", 2): kernal[0x122] = 0x12; break;
            case ("jam-refetch", 3): kernal[0x120] = 0x4C; break;
            default: return;
        }
        rom.RestoreSnapshotContents(kernal);
    }

    /// <summary>
    /// 2026-12-19. Observe the direct byte reads in the portable branch of
    /// vic20cpu.c:138-162 and the exclusive translated limit in vic20mem.c:497-504.
    /// </summary>
    private static Observation ExpectedVic20ScalarFetch(string path)
    {
        var pc = path switch
        {
            "last-direct" => (ushort)0xFFFC,
            "first-mapped" => (ushort)0xFFFD,
            "sequential" => (ushort)0xDFFE,
            _ => (ushort)0xE120
        };
        State opening = new(pc, InitialA, 2, 3, InitialS, 0x64);
        var immediate = opening with { Pc = (ushort)(pc + 2), A = 0x80, P = 0xE4 };
        switch (path)
        {
            case "absolute-live":
                return new(
                    [new(1, Access.DirectFetch, pc, 0xAD), new(2, Access.DirectFetch, (ushort)(pc + 1), 0x50),
                        new(3, Access.DirectFetch, (ushort)(pc + 2), 0x12), new(4, Access.Read, 0x1250, 0xC9)],
                    [opening, opening, opening, opening with { A = 0xC9 }],
                    immediate with { Pc = (ushort)(pc + 3), A = 0xC9 });
            case "first-mapped":
                return new([new(1, Access.MappedFetch, pc, 0xA9), new(2, Access.MappedFetch, (ushort)(pc + 1), 0x80)],
                    [opening, opening], immediate);
            case "sequential":
                var next = opening with { Pc = 0xE000 };
                return new([new(1, Access.MappedFetch, pc, 0x80), new(2, Access.MappedFetch, 0xDFFF, 0x57),
                    new(3, Access.MappedFetch, 0xE000, 0xA9), new(4, Access.MappedFetch, 0xE001, 0x80)],
                    [opening, opening, next, next], immediate with { Pc = 0xE002 });
            case "jam-refetch":
                return new([new(1, Access.DirectFetch, pc, 0x12), new(2, Access.DirectFetch, (ushort)(pc + 1), 0x57),
                    new(4, Access.DirectFetch, pc, 0x4C), new(5, Access.DirectFetch, (ushort)(pc + 1), 0x57),
                    new(6, Access.DirectFetch, (ushort)(pc + 2), 0xC7)],
                    Enumerable.Repeat(opening, 7).ToArray(), opening);
            case "trap":
                return new([new(1, Access.DirectFetch, pc, 2), new(2, Access.DirectFetch, (ushort)(pc + 1), 0x57)],
                    [opening, opening], immediate);
            default:
                return new([new(1, Access.DirectFetch, pc, 0xA9), new(2, Access.DirectFetch, (ushort)(pc + 1), 0x80)],
                    [opening, opening], immediate);
        }
    }
}
