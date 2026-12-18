using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-SNP-003.
/// Check stock translation boundaries, processor-port resync and replay on an unexpanded C64.
/// </summary>
/// <remarks>2026-12-12: FR-MOS6510-TIMING-001 (ac-05); FR-SNP-003 (ac-05). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64StockFetchMappingTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-MOS6510-PORT-001 ac-02.
    /// Use case: Follow pinned c64memlimit.c and c64memsc.c for PLA translation.
    /// Acceptance: Reject a changed physical bank, a stale port mapping or an unsafe direct boundary.
    /// </summary>
    [Theory]
    [InlineData("basic")]
    [InlineData("port")]
    [InlineData("character-io")]
    [InlineData("replay")]
    public void StockFetch_board_assertions_reject_wrong_mocks(string scenario)
    {
        var active = (Begin: 0, Limit: 0, Bank: 'X');
        var pc = (ushort)0x9FFC;
        var port = (byte)7;
        var observations = ObserveBoard(scenario, target => pc = target, Jump, SetPort, Packet,
            () =>
            {
                var saved = active;
                Jump(pc);
                active = saved;
            });
        AssertBoard(scenario, observations);
        Assert.ThrowsAny<XunitException>(() => AssertBoard(scenario, observations.Skip(1)));
        Assert.ThrowsAny<XunitException>(() => AssertBoard(scenario, observations.Append("A000 5634AD")));
        var wrong = observations.Select(row => row.EndsWith("mapped", StringComparison.Ordinal)
            ? row.Replace("mapped", "000000", StringComparison.Ordinal)
            : row[..5] + "mapped");
        Assert.ThrowsAny<XunitException>(() => AssertBoard(scenario, wrong));

        void Jump(ushort target)
        {
            pc = target;
            active = port switch
            {
                0 => (2, 0xFFFD, 'R'),
                3 when target is >= 0xD000 and < 0xE000 => (0xD000, 0xDFFD, 'C'),
                7 when target is >= 0xD000 and < 0xE000 => (0, 0, 'X'),
                7 when target is >= 0xA000 and < 0xC000 => (0xA000, 0xBFFD, 'B'),
                _ => (2, 0x9FFD, 'R')
            };
        }

        void SetPort(byte value)
        {
            if (port == value)
                return;
            port = value;
            Jump(pc);
        }

        uint? Packet(ushort address)
        {
            if (address < active.Begin || address >= active.Limit)
                return null;
            return (active.Bank, address) switch
            {
                ('R', 0x9FFC) => 0xA0004C,
                ('R', 0xA000) => 0x1234AD,
                ('B', 0xA000) => 0x5634AD,
                ('C', 0xD000) => 0x927F42,
                _ => 0
            };
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05, FR-MOS6510-PORT-001 ac-02 and FR-SNP-003.
    /// Use case: Select stock fetch metadata on each unexpanded PAL board and observe its cached window.
    /// Acceptance: Match the source double's bank, boundary, port-write and typed restore results.
    /// </summary>
    [Theory]
    [InlineData("basic")]
    [InlineData("port")]
    [InlineData("character-io")]
    [InlineData("replay")]
    public void StockFetch_board_matches_the_source_translation(string scenario)
    {
        AssertBoard(scenario, ProbeBoard(C64MachineProfiles.C64Pal, scenario));
        AssertBoard(scenario, ProbeBoard(C64MachineProfiles.C64CPal, scenario));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-SNP-003.
    /// Use the production profile connection and snapshot store with synthetic ROM bytes.
    /// </summary>
    private static List<string> ProbeBoard(C64MachineProfile profile, string scenario)
    {
        var definition = ((C64SystemCoreDefinition)profile.SystemCore) with
        {
            UseStagedCpu = true, UsePackedInstructionFetch = true
        };
        var descriptor = new C64Descriptor(profile);
        var bus = ArchitectureBuilder.CreateMachineBus(definition);
        var irq = new InterruptLine(InterruptType.Irq);
        var nmi = new InterruptLine(InterruptType.Nmi);
        var cpu = new Mos6502(bus) { PC = 0x9FFC, P = 0x25 };
        var cia1 = new Mos6526(bus, irq) { BaseAddress = 0xDC00 };
        var cia2 = new Mos6526(bus, nmi) { BaseAddress = 0xDD00 };
        var vic = profile.VicII == C64VicIIModel.Mos8565 ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        var pla = new Mos906114(bus) { InputPullUp = 0x17 };
        var memory = new C64MemoryMap(vic, new Sid6581(bus), cia1, cia2, pla, cpuPcReader: () => cpu.PC);
        bus.RegisterDevice(memory);
        ArchitectureBuilder.ConnectC64PackedInstructionFetch(bus, memory, definition);

        bus.Write(0x0000, 7);
        bus.Write(0x0001, 7);
        new byte[] { 0x4C, 0x00, 0xA0 }.CopyTo(memory.Span[0x9FFC..]);
        new byte[] { 0xAD, 0x34, 0x12 }.CopyTo(memory.Span[0xA000..]);
        memory.Span.Slice(0xFFFC, 3).Clear();
        memory.Span[0xFFFF] = 0xA6;
        var basic = new byte[0x2000];
        new byte[] { 0xAD, 0x34, 0x56 }.CopyTo(basic, 0);
        memory.LoadBasicRom(basic);
        var characters = new byte[0x1000];
        new byte[] { 0x42, 0x7F, 0x92 }.CopyTo(characters, 0);
        memory.LoadCharacterRom(characters);

        var clock = new SystemClock(descriptor.MasterClockHz, cpu, irq, nmi);
        ArchitectureBuilder.RegisterC64Cpu(clock, cpu, definition);
        var devices = new DeviceRegistry();
        devices.Add(memory, DeviceRole.SystemRam, DeviceRole.CartridgePort);
        devices.Add(cpu, DeviceRole.Cpu);
        devices.Add(pla, DeviceRole.Pla);
        var machine = new Machine(descriptor, bus, clock, devices, cpu);
        return ObserveBoard(scenario, target => cpu.PC = target,
            target =>
            {
                cpu.PC = target;
                bus.NotifyInstructionJump(target, false);
            },
            value => bus.Write(0x0001, value),
            address => bus.CanCapturePackedInstruction(address) ? bus.CapturePackedInstruction(address) : null,
            () =>
            {
                var store = new RuntimeSnapshotStore();
                var saved = store.Capture(machine);
                bus.NotifyInstructionJump(cpu.PC, false);
                Assert.True(bus.CanCapturePackedInstruction(0xA000));
                store.Restore(machine, saved);
            });
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Drive identical board operations
    /// against the source double and the real memory map.
    /// </summary>
    /// <param name="scenario">The existing scenario input.</param>
    /// <param name="setPc">The existing setPc input.</param>
    /// <param name="jump">The existing jump input.</param>
    /// <param name="setPort">The existing setPort input.</param>
    /// <param name="packet">The existing packet input.</param>
    /// <param name="restore">The existing restore input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: FR-MOS6510-TIMING-001 (ac-05). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static List<string> ObserveBoard(string scenario,
        Action<ushort> setPc, Action<ushort> jump, Action<byte> setPort, Func<ushort, uint?> packet, Action restore)
    {
        var rows = new List<string>();
        if (string.Equals(scenario, "character-io", global::System.StringComparison.Ordinal))
        {
            setPc(0xD000);
            setPort(3);
            jump(0xD000);
            Sample(0xD000);
            setPort(7);
            Sample(0xD000);
            return rows;
        }

        jump(0x9FFC);
        Sample(0x9FFC);
        setPc(0xA000);
        Sample(0xA000);
        switch (scenario)
        {
            case "basic":
                jump(0xA000);
                Sample(0xA000);
                Sample(0xBFFC);
                Sample(0xBFFD);
                break;
            case "port":
                setPort(7);
                Sample(0xA000);
                setPort(0);
                Sample(0xA000);
                Sample(0xFFFC);
                Sample(0xFFFD);
                Sample(0x0001);
                break;
            case "replay":
                restore();
                Sample(0xA000);
                break;
        }
        return rows;

        void Sample(ushort address) =>
            rows.Add(packet(address) is uint value ? $"{address:X4} {value:X6}" : $"{address:X4} mapped");
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. Pin each observable stock translation result.</summary>
    /// <param name="scenario">The existing scenario input.</param>
    /// <param name="actual">The existing actual input.</param>
    /// <remarks>2026-12-12: FR-MOS6510-TIMING-001 (ac-05). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001, FR-SNP-003: Use explicit StringComparer.Ordinal in place of EqualityComparer&lt;string&gt;.Default, preserving ordinal string equality, null behavior, fixtures, assertions and ordering. Existing criterion context is retained; no new criterion or acceptance claim.</remarks>
    private static void AssertBoard(string scenario, IEnumerable<string> actual)
    {
        string[] expected = scenario switch
        {
            "basic" => ["9FFC A0004C", "A000 mapped", "A000 5634AD", "BFFC 000000", "BFFD mapped"],
            "port" => ["9FFC A0004C", "A000 mapped", "A000 mapped", "A000 1234AD",
                "FFFC 000000", "FFFD mapped", "0001 mapped"],
            "character-io" => ["D000 927F42", "D000 mapped"],
            "replay" => ["9FFC A0004C", "A000 mapped", "A000 mapped"],
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        Assert.Equal(expected, actual, global::System.StringComparer.Ordinal);
    }
}
