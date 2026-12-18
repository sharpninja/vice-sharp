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
/// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-MOS6510-OP-LDA-ABS-001 ac-fetch.
/// Follow the stock Super Snapshot V5 ROML translation through ROM and export RAM.
/// </summary>
/// <remarks>2026-12-12, FR-MOS6510-OP-JSR-ABS-001 ac-fetch. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64SuperSnapshotFetchTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-MOS6510-OP-LDA-ABS-001 ac-operand.
    /// Use case: An export mapping replaces the source of an operand between CPU clocks.
    /// Acceptance: Stock capture retains the old bytes, and mapped reads use the live export RAM.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SuperSnapshot_fetch_source_mock_proves_the_operand_assertions(bool packed)
    {
        var rom = new byte[] { 0xAD, 0x34, 0x00 };
        var export = (byte[])rom.Clone();
        var result = new List<string>();
        var bank = rom;
        var cpuBytes = packed ? (byte[])bank.Clone() : new byte[3];
        for (var slot = 0; slot < 3; slot++)
        {
            if (!packed)
            {
                cpuBytes[slot] = bank[slot];
                result.Add($"{7 + slot} R {0x8800 + slot:X4} {cpuBytes[slot]:X2}");
            }
            if (slot == 1)
            {
                bank = export;
                bank[2] = 8;
            }
        }
        var target = cpuBytes[1] + (cpuBytes[2] << 8);
        var systemRam = new Dictionary<int, byte> { [0x0034] = 0x31, [0x0834] = 0x92 };
        result.Add($"10 R {target:X4} {systemRam[target]:X2}");
        result.Add($"10 A {systemRam[target]:X2}");
        AssertFetch(packed, result);
        Assert.ThrowsAny<XunitException>(() => AssertFetch(!packed, result));
        Assert.ThrowsAny<XunitException>(() => AssertFetch(packed, result.Append("11 R 8802 08")));
        Assert.ThrowsAny<XunitException>(() => AssertFetch(packed, result.SkipLast(1)));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-SNP-003.
    /// Use case: Write the Super Snapshot IO1 register and read ROML through both source paths.
    /// Acceptance: Bank bits 2 and 4 are independent, bit 3 blocks later writes,
    /// and directly translated ROML retains the native disabled-register quirk.
    /// </summary>
    [Fact]
    public void SuperSnapshot_register_source_mock_proves_the_bank_assertions()
    {
        var rom = new byte[] { 0x10, 0x20, 0x30, 0x40 };
        var bank = 0;
        var disabled = false;
        var result = new List<string>();
        foreach (var input in new byte[] { 0x02, 0x06, 0x12, 0x16, 0x0A, 0x06 })
        {
            if (!disabled)
            {
                bank = (input & 4) / 4 + (input & 16) / 8;
                disabled = (input & 8) != 0;
            }
            result.Add($"{input:X2} {(disabled ? 0 : rom[bank]):X2} {rom[bank]:X2}");
        }
        AssertRegister(result);
        Assert.ThrowsAny<XunitException>(() => AssertRegister(result.Reverse<string>()));
        Assert.ThrowsAny<XunitException>(() => AssertRegister(result.Select(row =>
            row.Replace("0A 00 10", "0A 00 00", StringComparison.Ordinal))));
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 and TR-CYCLE-001 ac-04.
    /// Use case: Resume a Super Snapshot ROML export window after the RAM is modified.
    /// Acceptance: Keep the board mode, export bytes and raw fetch window from the capture.
    /// </summary>
    [Fact]
    public void SuperSnapshot_export_source_mock_proves_the_replay_assertions()
    {
        var data = new byte[4];
        for (var address = 0; address < data.Length; address++)
            data[address] = ((address + 1) / 2 & 1) == 0 ? (byte)0xFF : (byte)0;
        var rows = new List<string> { $"{data[0]:X2} {data[1]:X2}" };
        data[2] = 8;
        var saved = data.ToArray();
        data[2] = 0xA5;
        rows.Add($"{data[2]:X2}");
        saved.CopyTo(data, 0);
        rows.Add($"{data[2]:X2} {(data[0] | data[1] << 8 | data[2] << 16):X6}");
        AssertExport(rows);
        Assert.ThrowsAny<XunitException>(() => AssertExport(rows.SkipLast(1)));
        Assert.ThrowsAny<XunitException>(() => AssertExport(rows.Select(row =>
            row.Replace("08 0800FF", "A5 A500FF", StringComparison.Ordinal))));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-fetch/ac-return-address.
    /// Use case: Stock VICE packed fetch holds an old high byte while the
    /// cartridge changes before the last JSR clock.
    /// Acceptance: Both pushes precede the live high-byte read, and that
    /// read supplies the target even when the packet held a different value.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SuperSnapshot_jsr_source_mock_proves_the_late_operand_assertions(bool packed)
    {
        var source = new byte[] { 0x20, 0x34, 0 };
        var packet = packed ? source.ToArray() : null;
        var rows = new List<string>();
        if (packet is null)
        {
            rows.Add($"7 R 8800 {source[0]:X2}");
            rows.Add($"8 R 8801 {source[1]:X2}");
        }
        var low = (packet ?? source)[1];
        source[2] = 8;
        ushort pc = 0x8802;
        byte s = 0xF7;
        rows.Add($"9 R {0x100 + s:X4} A6");
        rows.Add($"10 W {0x100 + s--:X4} {pc >> 8:X2}");
        rows.Add($"11 W {0x100 + s:X4} {(byte)pc:X2}");
        rows.Add($"12 R {pc:X4} {source[2]:X2}");
        rows.Add($"12 PC {low | source[2] << 8:X4}");
        AssertJsr(packed, rows);
        Assert.ThrowsAny<XunitException>(() => AssertJsr(packed, rows.SkipLast(2).Append("12 PC 0034")));
        Assert.ThrowsAny<XunitException>(() => AssertJsr(packed, rows.Append("13 R 0834 92")));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-MOS6510-OP-LDA-ABS-001 ac-operand.
    /// Use case: Replace the actual ROML backing with export RAM between CPU operand clocks.
    /// Acceptance: Match the source mock on the staged shared bus for both PAL VIC-II revisions.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SuperSnapshot_clocked_fetch_uses_the_selected_source(bool packed)
    {
        foreach (var profile in new[] { C64MachineProfiles.C64Pal, C64MachineProfiles.C64CPal })
        {
            var rig = CreateRig(profile, packed);
            rig.Clock.Step(2);
            rig.Bus.Write(0xDE00, 0x00);
            rig.Bus.Write(0x8802, 0x08);
            rig.Clock.Step(2);
            rig.Transfers.Add($"{rig.Clock.TotalCycles} A {rig.Cpu.A:X2}");
            AssertFetch(packed, rig.Transfers);
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-fetch/ac-return-address.
    /// Use case: Run JSR through the actual map while IO1 replaces the high operand.
    /// Acceptance: Both fetch modes take the same live high-byte read after the pushes.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SuperSnapshot_clocked_jsr_reads_the_live_high_operand(bool packed)
    {
        foreach (var profile in new[] { C64MachineProfiles.C64Pal, C64MachineProfiles.C64CPal })
        {
            var rig = CreateRig(profile, packed, opcode: 0x20);
            rig.Clock.Step(2);
            rig.Bus.Write(0xDE00, 0x00);
            rig.Bus.Write(0x8802, 0x08);
            rig.Machine.StepInstruction();
            rig.Transfers.Add($"{rig.Clock.TotalCycles} PC {rig.Cpu.PC:X4}");
            AssertJsr(packed, rig.Transfers);
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
    /// Use case: Select all V5 ROM banks and then disable the IO1 register.
    /// Acceptance: Match the source mock and only admit starts below the native ROML limit.
    /// </summary>
    [Fact]
    public void SuperSnapshot_register_controls_both_fetch_sources()
    {
        var rig = CreateRig(C64MachineProfiles.C64Pal, packed: true);
        var rows = new List<string>();
        foreach (var input in new byte[] { 0x02, 0x06, 0x12, 0x16, 0x0A, 0x06 })
        {
            rig.Bus.Write(0xDE00, input);
            Assert.True(rig.Bus.CanCapturePackedInstruction(0x9FFC));
            Assert.False(rig.Bus.CanCapturePackedInstruction(0x9FFD));
            var mapped = rig.Bus.Read(0x8000);
            var packed = (byte)rig.Bus.CapturePackedInstruction(0x8000);
            rows.Add($"{input:X2} {mapped:X2} {packed:X2}");
        }
        AssertRegister(rows);
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 and TR-CYCLE-001 ac-04.
    /// Use case: Replay a machine whose translated ROML points at export RAM.
    /// Acceptance: Restore the mode and bytes even after a later export RAM write and bank change.
    /// </summary>
    [Fact]
    public void SuperSnapshot_export_replay_restores_mode_and_direct_fetch_ram()
    {
        var rig = CreateRig(C64MachineProfiles.C64CPal, packed: true);
        rig.Bus.Write(0xDE00, 0x00);
        var rows = new List<string> { $"{rig.Bus.Read(0x8000):X2} {rig.Bus.Read(0x8001):X2}" };
        rig.Bus.Write(0x8002, 0x08);
        var store = new RuntimeSnapshotStore();
        var saved = store.Capture(rig.Machine);
        rig.Bus.Write(0x8002, 0xA5);
        rows.Add($"{rig.Bus.Read(0x8002):X2}");
        rig.Bus.Write(0xDE00, 0x16);
        store.Restore(rig.Machine, saved);
        rows.Add($"{rig.Bus.Read(0x8002):X2} {rig.Bus.CapturePackedInstruction(0x8000):X6}");
        AssertExport(rows);
    }

    /// <summary>2026-11-26, FR-MOS6510-TIMING-001 ac-05. A controlled board with the live cartridge.</summary>
    private sealed record Rig(BasicBus Bus, SystemClock Clock, Mos6502 Cpu, IMachine Machine, List<string> Transfers);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Attach the actual four-bank
    /// cartridge to a real C64 map using synthetic ROM and RAM bytes.
    /// </summary>
    private static Rig CreateRig(C64MachineProfile profile, bool packed, byte opcode = 0xAD)
    {
        var definition = ((C64SystemCoreDefinition)profile.SystemCore) with
        {
            UseStagedCpu = true, UsePackedInstructionFetch = packed
        };
        var descriptor = new C64Descriptor(profile);
        var bus = ArchitectureBuilder.CreateMachineBus(definition);
        var irq = new InterruptLine(InterruptType.Irq);
        var nmi = new InterruptLine(InterruptType.Nmi);
        SystemClock? clock = null;
        var transfers = new List<string>();
        var cpu = new Mos6502(new C64CpuBusCapture(bus, item =>
            transfers.Add($"{clock!.TotalCycles} {(item.IsWrite ? "W" : "R")} {item.Address:X4} {item.Data:X2}")))
        { PC = 0x8800, P = 0x25, S = 0xF7 };
        var cia1 = new Mos6526(bus, irq) { BaseAddress = 0xDC00 };
        var cia2 = new Mos6526(bus, nmi) { BaseAddress = 0xDD00 };
        var vic = profile.VicII == C64VicIIModel.Mos8565 ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        var pla = new Mos906114(bus) { InputPullUp = 0x17 };
        var memory = new C64MemoryMap(vic, new Sid6581(bus), cia1, cia2, pla, cpuPcReader: () => cpu.PC);
        bus.RegisterDevice(memory);
        ArchitectureBuilder.ConnectC64PackedInstructionFetch(bus, memory, definition);
        var rom = new byte[0x10000];
        for (var bank = 0; bank < 4; bank++)
            rom[bank * 0x4000] = (byte)((bank + 1) * 0x10);
        rom[0x0800] = opcode;
        rom[0x0801] = 0x34;
        memory.AttachCartridge(rom, CartridgeMappingMode.SuperSnapshotV5);
        memory.Span[0x0034] = 0x31;
        memory.Span[0x01F7] = 0xA6;
        memory.Span[0x0834] = 0x92;
        clock = new SystemClock(descriptor.MasterClockHz, cpu, irq, nmi);
        clock.AdoptElapsedCycles(6);
        ArchitectureBuilder.RegisterC64Cpu(clock, cpu, definition);
        bus.NotifyInstructionJump(cpu.PC, true);
        var devices = new DeviceRegistry();
        devices.Add(cpu, DeviceRole.Cpu);
        devices.Add(memory, DeviceRole.SystemRam, DeviceRole.CartridgePort);
        devices.Add(pla, DeviceRole.Pla);
        return new(bus, clock, cpu, new Machine(descriptor, bus, clock, devices, cpu), transfers);
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Stock x64sc and intercepted FETCH_OPCODE observations.</summary>
    private static void AssertFetch(bool packed, IEnumerable<string> actual)
    {
        string[] expected = packed
            ? ["10 R 0034 31", "10 A 31"]
            : ["7 R 8800 AD", "8 R 8801 34", "9 R 8802 08", "10 R 0834 92", "10 A 92"];
        Assert.Equal(expected, actual, global::System.StringComparer.Ordinal);
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Pin supersnapshot.c IO1 register and MMU semantics.</summary>
    private static void AssertRegister(IEnumerable<string> actual) =>
        Assert.Equal(new[] { "02 10 10", "06 20 20", "12 30 30", "16 40 40", "0A 00 10", "06 00 10" }, actual, global::System.StringComparer.Ordinal);

    /// <summary>2026-11-26, FR-SNP-003. Distinguish retained bytes from the later RAM contents.</summary>
    private static void AssertExport(IEnumerable<string> actual) =>
        Assert.Equal(new[] { "FF 00", "A5", "08 0800FF" }, actual, global::System.StringComparer.Ordinal);

    /// <summary>2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-return-address. Pin the post-push high-byte read.</summary>
    private static void AssertJsr(bool packed, IEnumerable<string> actual)
    {
        string[] body = ["9 R 01F7 A6", "10 W 01F7 88", "11 W 01F6 02", "12 R 8802 08", "12 PC 0834"];
        string[] expected = packed ? body : ["7 R 8800 20", "8 R 8801 34", .. body];
        Assert.Equal(expected, actual, global::System.StringComparer.Ordinal);
    }
}
