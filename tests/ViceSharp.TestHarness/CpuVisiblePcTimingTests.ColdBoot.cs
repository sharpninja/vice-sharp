using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed partial class CpuVisiblePcTimingTests
{
    private sealed record ColdGate(ulong Clock, ushort Pc, byte? X, byte? Y, byte? S, byte P,
        C64CpuBusTransfer[] Transfers);

    // Each row is a closing native gate. The first gate preserves the vector
    // and opcode reads in their original order on source clock 6.
    private static ColdGate[] ColdReference(string profile) => profile switch
    {
        "c64" or "c64c" =>
        [
            new(7, 0xFCE2, 0x00, 0, 0, 0x26, [new(false, 0xFFFC, 0xE2), new(false, 0xFFFD, 0xFC), new(false, 0xFCE2, 0xA2)]),
            new(8, 0xFCE2, 0x00, 0, 0, 0x26, [new(false, 0xFCE3, 0xFF)]),
            new(9, 0xFCE4, 0xFF, 0, 0, 0xA4, [new(false, 0xFCE4, 0x78)]),
            new(10, 0xFCE4, 0xFF, 0, 0, 0xA4, [new(false, 0xFCE5, 0x9A)]),
            new(11, 0xFCE5, 0xFF, 0, 0, 0xA4, [new(false, 0xFCE5, 0x9A)]),
            new(12, 0xFCE5, 0xFF, 0, 0, 0xA4, [new(false, 0xFCE6, 0xD8)]),
            new(13, 0xFCE6, 0xFF, 0, 0xFF, 0xA4, [new(false, 0xFCE6, 0xD8)]),
            new(14, 0xFCE6, 0xFF, 0, 0xFF, 0xA4, [new(false, 0xFCE7, 0x20)]),
            new(15, 0xFCE7, 0xFF, 0, 0xFF, 0xA4, [new(false, 0xFCE7, 0x20)]),
            new(16, 0xFCE7, 0xFF, 0, 0xFF, 0xA4, [new(false, 0xFCE8, 0x02)]),
            new(17, 0xFCE7, null, null, null, 0xA4, [new(false, 0x01FF, 0x00)]),
            new(18, 0xFCE9, null, null, 0xFE, 0xA4, [new(true, 0x01FF, 0xFC)])
        ],
        "ultimax" =>
        [
            new(7, 0xE000, 0, 0, 0, 0x26, [new(false, 0xFFFC, 0x00), new(false, 0xFFFD, 0xE0), new(false, 0xE000, 0x78)]),
            new(8, 0xE000, 0, 0, 0, 0x26, [new(false, 0xE001, 0xA9)]),
            new(9, 0xE001, 0, 0, 0, 0x26, [new(false, 0xE001, 0xA9)]),
            new(10, 0xE001, 0, 0, 0, 0x26, [new(false, 0xE002, 0x2F)]),
            new(11, 0xE003, 0, 0, 0, 0x24, [new(false, 0xE003, 0x85)]),
            new(12, 0xE003, 0, 0, 0, 0x24, [new(false, 0xE004, 0x00)]),
            new(13, 0xE005, null, null, null, 0x24, [new(true, 0x0000, 0x2F)])
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(profile))
    };

    /// <summary>
    /// FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04. 2026-11-26.
    /// Use case: Independently validate cold-start transfer and register
    /// assertions before introducing the corresponding CPU phases.
    /// Acceptance: Reject a shifted clock, absent or grouped read, wrong
    /// vector order, early register update, and incorrect successor PC.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [InlineData("ultimax")]
    public void Cold_boot_clock_gate_assertions_discriminate_transfers_and_registers(string profile)
    {
        var valid = ColdReference(profile);
        AssertColdGates(profile, valid);

        Reject(0, valid[0] with { Transfers = [valid[0].Transfers[1], valid[0].Transfers[0], valid[0].Transfers[2]] });
        Reject(1, valid[1] with { Clock = 9 });
        Reject(1, valid[1] with { Transfers = [] });
        Reject(1, valid[1] with { Transfers = [.. valid[1].Transfers, .. valid[2].Transfers] });
        Reject(1, valid[1] with { Pc = valid[2].Pc });
        Reject(1, valid[1] with { X = 0xFF, P = 0xA4 });
        Reject(6, valid[6] with { Transfers = [valid[6].Transfers[0] with { IsWrite = !valid[6].Transfers[0].IsWrite }] });

        if (!global::System.String.Equals(profile, "ultimax", global::System.StringComparison.Ordinal))
        {
            Reject(7, valid[7] with { Pc = valid[8].Pc });
            Reject(10, valid[10] with { Transfers = [] });
            Reject(11, valid[11] with { S = 0xFF, Pc = 0xFCE7 });
        }

        void Reject(int index, ColdGate replacement)
        {
            var wrong = (ColdGate[])valid.Clone();
            wrong[index] = replacement;
            Assert.ThrowsAny<XunitException>(() => AssertColdGates(profile, wrong));
        }
    }

    /// <summary>
    /// FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04. 2026-11-26.
    /// Use case: Run cold KERNAL and Ultimax fetches with the real C64
    /// memory map and system clock.
    /// Acceptance: The operand gate closes before its register update.
    /// The following access sees the updated registers, and the Ultimax
    /// port write occupies its own cycle.
    /// 2026-11-28, TR-CYCLE-001 ac-04. Use the board's staged clock and
    /// source-mapped instruction path for the retained raw reads.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [InlineData("ultimax")]
    public void Cold_boot_clock_gates_match_mapped_bus_and_registers(string profile)
    {
        List<C64CpuBusTransfer> transfers = [];
        var builder = new ArchitectureBuilder(MachineTestFactory.CreateC64RomProvider());
        var selected = C64MachineProfiles.Resolve(profile);
        var core = Assert.IsType<C64SystemCoreDefinition>(selected.SystemCore);
        var descriptor = new C64Descriptor(selected with
        {
            CoreDefinition = core with { UseStagedCpu = true, UsePackedInstructionFetch = false, StartupRandomSeed = 1 }
        });
        var machine = builder.BuildC64Machine(descriptor, bus => new C64CpuBusCapture(bus, transfers.Add));
        if (global::System.String.Equals(profile, "ultimax", global::System.StringComparison.Ordinal))
            AttachColdBootCartridge(machine);

        transfers.Clear();
        machine.WarmReset();
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        Assert.Equal(6L, machine.Clock.TotalCycles);

        List<ColdGate> observed = [];
        for (var i = 0; i < ColdReference(profile).Length; i++)
        {
            machine.Clock.Step();
            var closingGate = (ulong)machine.Clock.TotalCycles;
            observed.Add(new(closingGate, cpu.PC, cpu.X, cpu.Y, cpu.S, cpu.P, [.. transfers]));
            transfers.Clear();
        }

        AssertColdGates(profile, observed);
    }

    private static void AttachColdBootCartridge(IMachine machine)
    {
        var image = new byte[0x4000];
        Array.Fill(image, (byte)0xEA);
        Convert.FromHexString("78A92F8500A9378501A9008D1AD08D15D08D17D0A91B8D11D0A95A8D2ED04C00E1").CopyTo(image, 0x2000);
        Convert.FromHexString("4C00E1").CopyTo(image, 0x2100);
        Convert.FromHexString("4C00E000E000E0").CopyTo(image, 0x3FF9);
        Assert.Equal("651B58B516EE20E20D95E9CCF8B5009CE84E1CB9734C4AB9E22208A4D0E7D740", Convert.ToHexString(SHA256.HashData(image)));
        Assert.Single(machine.Devices.All.OfType<ICartridgePort>()).AttachCartridge(image, CartridgeMappingMode.Ultimax);
    }

    private static void AssertColdGates(string profile, IReadOnlyList<ColdGate> actual)
    {
        var reference = ColdReference(profile);
        Assert.Equal(reference.Length, actual.Count);
        for (var i = 0; i < reference.Length; i++)
        {
            var expected = reference[i];
            var row = actual[i];
            Assert.Equal(expected.Clock, row.Clock);
            Assert.Equal(expected.Transfers, row.Transfers);
            Assert.Equal(expected.Pc, row.Pc);
            Assert.Equal(expected.P, row.P);
            if (expected.X.HasValue) Assert.Equal(expected.X, row.X);
            if (expected.Y.HasValue) Assert.Equal(expected.Y, row.Y);
            if (expected.S.HasValue) Assert.Equal(expected.S, row.S);
        }
    }
}
