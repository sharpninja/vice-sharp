using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-MOS6510-OP-LDA-ABS-001 ac-fetch/ac-operand.
    /// Use case: A cart alarm changes the live ROML map before the high operand
    /// clock, or while BA is blocking the initial fetch.
    /// Acceptance: Choose the native mapped or packed branch once. A packed
    /// read uses the current view when granted and holds those bytes for both
    /// remaining fetch gates. Mapped reads keep sampling the live address map.
    /// </summary>
    /// <param name="scenario">The source-derived fetch scenario.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [InlineData("stock")]
    [InlineData("mapped")]
    [InlineData("stock-held-opcode")]
    [InlineData("mapped-held-opcode")]
    [InlineData("stock-held-high")]
    public void PackedFetch_source_assertions_reject_wrong_mocks(string scenario)
    {
        var (direct, hold, change) = PackedFetchInput(scenario);
        var observations = new List<string>();
        var activeBank = 0;
        long cycle = 7;
        var operandLow = (byte)0;
        var operandHigh = (byte)0;
        uint captured = 0;
        for (var slot = 0; slot < 3; slot++)
        {
            if (slot == 0)
                observations.Add($"{cycle} select {direct}");
            if (cycle == hold)
            {
                EndClock(false);
                cycle++;
            }

            if (direct && slot == 0)
            {
                captured = 0x0034ADu | ((uint)activeBank << 19);
                observations.Add($"{cycle} pack {captured:X6}");
            }
            var value = direct
                ? (byte)(captured >> (slot * 8))
                : slot == 0 ? (byte)0xAD : slot == 1 ? (byte)0x34 : (byte)(activeBank * 8);
            if (!direct)
                observations.Add($"{cycle} read {0x8800 + slot:X4} {value:X2}");
            if (slot == 1)
                operandLow = value;
            if (slot == 2)
                operandHigh = value;
            EndClock(slot == 2);
            cycle++;
        }
        var effective = operandLow | operandHigh << 8;
        var data = effective == 0x0034 ? 0x31 : 0x92;
        observations.Add($"{cycle} read {effective:X4} {data:X2}");
        observations.Add($"{cycle} A {data:X2}");
        AssertPackedFetchNegativeControls(scenario, observations, effective, cycle, direct);

        void EndClock(bool ready)
        {
            observations.Add($"{cycle} {(ready ? "ready" : "fetching")}");
            if (cycle == change)
                activeBank = 1;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-MOS6510-OP-LDA-ABS-001 ac-operand.
    /// Use case: A shared bus receives its direct fetch view from machine configuration.
    /// Acceptance: Match all mock-gated selection, arbitration, capture and data-read
    /// observations through the real clocked CPU.
    /// </summary>
    [Theory]
    [InlineData("stock")]
    [InlineData("mapped")]
    [InlineData("stock-held-opcode")]
    [InlineData("mapped-held-opcode")]
    [InlineData("stock-held-high")]
    public void PackedFetch_clocked_sequences_match_source(string scenario)
    {
        AssertPackedFetch(scenario, CapturePackedFetch(scenario, resumeAfterFirstClock: false));
        AssertPackedFetch(scenario, CapturePackedFetch(scenario, resumeAfterFirstClock: true));
    }

    /// <summary>
    /// 2026-11-26, FR-SNP-003 and FR-MOS6510-TIMING-001 ac-05.
    /// Observe the uninterrupted sequence or restore its pending fetch at clock seven.
    /// </summary>
    /// <param name="scenario">The source-derived fetch scenario.</param>
    /// <param name="resumeAfterFirstClock">Whether to restore the captured CPU state after the first fetch clock.</param>
    /// <returns>The original ordered source-derived observations.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static List<string> CapturePackedFetch(string scenario, bool resumeAfterFirstClock)
    {
        var (direct, hold, change) = PackedFetchInput(scenario);
        var observed = new List<string>();
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        var ram = CreatePackedFetchFixtureRam();
        var bus = ArchitectureBuilder.CreateMachineBus(null);
        bus.RegisterDevice(ram);
        bus.ConnectPackedInstructionReader(ram, address =>
        {
            Assert.Equal((ushort)0x8800, address);
            var eligible = direct || (global::System.String.Equals(scenario, "mapped-held-opcode", global::System.StringComparison.Ordinal) && clock.TotalCycles > change);
            observed.Add($"{clock.TotalCycles} select {eligible}");
            return eligible;
        }, address =>
        {
            return CapturePackedFetchFixturePacket(ram, address, observed, clock);
        });
        var (cpu, execution) = CreateCpu();
        var lastFetchClock = hold != 0 ? 10 : 9;
        while (clock.TotalCycles < lastFetchClock)
        {
            clock.Step();
            var ready = execution.CaptureReplayState().Fetch.Ready;
            observed.Add($"{clock.TotalCycles} {(ready ? "ready" : "fetching")}");
            Assert.Equal((ushort)0x8800, cpu.PC);
            Assert.Equal((byte)0x45, cpu.A);
            Assert.Equal((byte)0x25, cpu.P);
            if (clock.TotalCycles == change)
                ram.Write(0x8802, 0x08);
            if (resumeAfterFirstClock && clock.TotalCycles == 7)
            {
                var state = execution.CaptureReplayState();
                clock = new SystemClock();
                clock.AdoptElapsedCycles(7);
                (cpu, execution) = CreateCpu();
                execution.RestoreReplayState(state);
            }
        }
        clock.Step();
        observed.Add($"{clock.TotalCycles} A {cpu.A:X2}");
        return observed;

        (Mos6502 Cpu, Mos6502.CycleExecution Execution) CreateCpu()
        {
            var cpuBus = new C64CpuBusCapture(bus, transfer =>
                observed.Add($"{clock.TotalCycles} {(transfer.IsWrite ? "write" : "read")} {transfer.Address:X4} {transfer.Data:X2}"));
            var processor = new Mos6502(cpuBus) { PC = 0x8800, A = 0x45, X = 0x03, Y = 0x05, S = 0xF7, P = 0x25 };
            if (hold > clock.TotalCycles)
                clock.Register(new MappedFetchHold(clock, hold));
            var adapter = new Mos6502.CycleExecution(processor);
            clock.RegisterStagedCpu(adapter);
            return (processor, adapter);
        }
    }

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Supply the initial memory view and the
    /// independently scheduled BA and cartridge alarm clocks.
    /// </summary>
    private static (bool Direct, int Hold, int Change) PackedFetchInput(string scenario) => scenario switch
    {
        "stock" => (true, 0, 8),
        "mapped" => (false, 0, 8),
        "stock-held-opcode" => (true, 7, 7),
        "mapped-held-opcode" => (false, 7, 7),
        "stock-held-high" => (true, 9, 8),
        _ => throw new ArgumentOutOfRangeException(nameof(scenario))
    };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-MOS6510-OP-LDA-ABS-001 ac-operand.
    /// Pin stock c64cpusc.c FETCH_OPCODE, mainc64cpu.c interrupt_delay, and
    /// C64 Super Snapshot V5 ROML switching at cc67418c.
    /// </summary>
    /// <param name="scenario">The source-derived fetch scenario.</param>
    /// <param name="observed">The original ordered observations.</param>
    /// <exception cref="ArgumentOutOfRangeException">The original fixture rejects an unsupported scenario.</exception>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static void AssertPackedFetch(string scenario, IEnumerable<string> observed)
    {
        string[] expected = scenario switch
        {
            "stock" =>
                ["7 select True", "7 pack 0034AD", "7 fetching", "8 fetching", "9 ready",
                    "10 read 0034 31", "10 A 31"],
            "mapped" =>
                ["7 select False", "7 read 8800 AD", "7 fetching", "8 read 8801 34", "8 fetching",
                    "9 read 8802 08", "9 ready", "10 read 0834 92", "10 A 92"],
            "stock-held-opcode" =>
                ["7 select True", "7 fetching", "8 pack 0834AD", "8 fetching", "9 fetching",
                    "10 ready", "11 read 0834 92", "11 A 92"],
            "mapped-held-opcode" =>
                ["7 select False", "7 fetching", "8 read 8800 AD", "8 fetching", "9 read 8801 34",
                    "9 fetching", "10 read 8802 08", "10 ready", "11 read 0834 92", "11 A 92"],
            "stock-held-high" =>
                ["7 select True", "7 pack 0034AD", "7 fetching", "8 fetching", "9 fetching",
                    "10 ready", "11 read 0034 31", "11 A 31"],
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        Assert.Equal(expected, observed, global::System.StringComparer.Ordinal);
    }

    /// <summary>
    /// 2026-11-28, FR-MOS6510-TIMING-001 ac-c64-cartridge-packed-banks.
    /// Use case: Exercise the pinned translated-bank assertions using scripted cartridge packets.
    /// Acceptance: Accept the right bank and packet, and reject incorrect mapped or direct choices and bytes.
    /// </summary>
    [Theory]
    [InlineData(CartridgeMappingMode.GameSystem)]
    [InlineData(CartridgeMappingMode.Ultimax)]
    public void Cartridge_packed_window_mock_rejects_wrong_selection_and_packet(CartridgeMappingMode mode)
    {
        var probes = CartridgePackedProbes(mode);
        var correct = probes.Select(probe => probe.Packet).ToArray();
        AssertCartridgePackets(probes, correct);
        for (int index = 0; index < probes.Length; index++)
        {
            var wrongSelection = correct.ToArray();
            wrongSelection[index] = correct[index].HasValue ? null : 0u;
            Assert.ThrowsAny<XunitException>(() => AssertCartridgePackets(probes, wrongSelection));
            if (correct[index] is { } packet)
            {
                var wrongPacket = correct.ToArray();
                wrongPacket[index] = packet ^ 0x0100u;
                Assert.ThrowsAny<XunitException>(() => AssertCartridgePackets(probes, wrongPacket));
            }
        }
    }

    /// <summary>
    /// 2026-11-28, FR-MOS6510-TIMING-001 ac-c64-cartridge-packed-banks and TEST-VICE-001 ac-ordered-reset-bus-extras.
    /// Use case: Fetch through the real C64 cartridge map using the same cases as the mock.
    /// Acceptance: The translated bank selection and packet bytes match pinned VICE for both cartridge modes.
    /// </summary>
    [Theory]
    [InlineData(CartridgeMappingMode.GameSystem)]
    [InlineData(CartridgeMappingMode.Ultimax)]
    public void Cartridge_packed_window_matches_pinned_bank_selection(CartridgeMappingMode mode)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var memory = new C64MemoryMap(new Mos6569(bus, irq), new Sid6581(bus), new Mos6526(bus, irq),
            null, new Mos906114(bus) { InputPullUp = 0x17 }, cia2Connected: false,
            defaultCartridgeMappingMode: mode);
        bus.RegisterDevice(memory);
        memory.ConnectPackedInstructionFetch(bus);
        memory.Span.Fill(0xc4);
        memory.Write(0, 0x2f);
        memory.Write(1, 0x37);
        byte[] kernal = new byte[0x2000];
        kernal.AsSpan().Fill(0xa1);
        new byte[] { 0xa2, 0x55, 0x72 }.CopyTo(kernal, 0x1ce2);
        memory.LoadKernalRom(kernal);
        byte[] cartridge = new byte[mode == CartridgeMappingMode.GameSystem ? 0x80000 : 0x4000];
        cartridge.AsSpan().Fill(0xb3);
        if (mode == CartridgeMappingMode.Ultimax)
        {
            cartridge.AsSpan(0x2000).Fill(0xd5);
            new byte[] { 0xa9, 0x78, 0x20 }.CopyTo(cartridge, 0x2000);
        }
        memory.AttachCartridge(cartridge, mode);

        var probes = CartridgePackedProbes(mode);
        AssertCartridgePackets(probes, probes.Select(probe => ReadPacket(probe.Address)).ToArray());

        uint? ReadPacket(ushort address)
        {
            bus.NotifyInstructionJump(address, forceRefresh: true);
            return bus.CanCapturePackedInstruction(address) ? bus.CapturePackedInstruction(address) : null;
        }
    }

    /// <summary>
    /// 2026-11-28, FR-MOS6510-TIMING-001 ac-c64-cartridge-packed-banks.
    /// Exercise x64sc c64memlimit.c limits and c64-generic.c ROMH aliases with independent bytes.
    /// </summary>
    private static (ushort Address, uint? Packet)[] CartridgePackedProbes(CartridgeMappingMode mode) =>
        mode == CartridgeMappingMode.GameSystem
            ? [(0x0001, null), (0x0002, 0xc4c4c4), (0x7ffc, 0xc4c4c4), (0x7ffd, null),
                (0x8000, null), (0x9ffc, null), (0xa000, null), (0xc000, 0xc4c4c4), (0xd000, null),
                (0xe000, 0xa1a1a1), (0xfce2, 0x7255a2), (0xfffc, 0xa1a1a1), (0xfffd, null)]
            : [(0x0001, null), (0x0002, 0xc4c4c4), (0x07fc, 0xc4c4c4), (0x07fd, null),
                (0x0800, null), (0x1000, null), (0x8000, 0xb3b3b3), (0x9ffc, 0xb3b3b3), (0x9ffd, null),
                (0xa000, 0x2078a9), (0xbffc, 0xd5d5d5), (0xbffd, null),
                (0xc000, null), (0xd000, null), (0xe000, 0x2078a9), (0xfffc, 0xd5d5d5), (0xfffd, null)];

    /// <summary>2026-11-28, ac-c64-cartridge-packed-banks. Compare the native bank decision and all three packet bytes.</summary>
    private static void AssertCartridgePackets((ushort Address, uint? Packet)[] expected, uint?[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (int index = 0; index < expected.Length; index++)
        {
            var probe = expected[index];
            Assert.True(probe.Packet == actual[index],
                $"At ${probe.Address:X4}, expected packed value {probe.Packet:X6}, found {actual[index]:X6}.");
        }
    }

    /// <summary>Applies the unchanged packed-fetch assertions and deliberately corrupted observations.</summary>
    /// <param name="scenario">The original fetch scenario.</param>
    /// <param name="observations">The original scripted rows.</param>
    /// <param name="cycle">The current scripted clock.</param>
    /// <param name="effective">The calculated operand address.</param>
    /// <param name="direct">Whether packed reads were selected.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void AssertPackedFetchNegativeControls(string scenario, List<string> observations, int effective, long cycle, bool direct)
    {
        AssertPackedFetch(scenario, observations);
        Assert.ThrowsAny<XunitException>(() => AssertPackedFetch(scenario, observations.Skip(1)));
        Assert.ThrowsAny<XunitException>(() => AssertPackedFetch(scenario, observations.Append("11 read 8802 08")));
        var changed = observations.ToArray();
        changed[^2] = effective == 0x0034 ? $"{cycle} read 0834 92" : $"{cycle} read 0034 31";
        Assert.ThrowsAny<XunitException>(() => AssertPackedFetch(scenario, changed));
        changed = observations.ToArray();
        var ready = Array.FindIndex(changed, row => row.EndsWith("ready", StringComparison.Ordinal));
        changed[ready] = changed[ready].Replace("ready", "fetching", StringComparison.Ordinal);
        Assert.ThrowsAny<XunitException>(() => AssertPackedFetch(scenario, changed));
        var reselected = observations.ToList();
        reselected.Insert(1, "8 select True");
        Assert.ThrowsAny<XunitException>(() => AssertPackedFetch(scenario, reselected));
        if (direct)
        {
            var recaptured = observations.ToList();
            recaptured.Insert(2, "9 pack 0834AD");
            Assert.ThrowsAny<XunitException>(() => AssertPackedFetch(scenario, recaptured));
        }
    }

    /// <summary>Creates the unchanged packed-fetch RAM fixture.</summary>
    /// <returns>The original four-byte seeded RAM instance.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static SimpleRam CreatePackedFetchFixtureRam()
    {
        var ram = new SimpleRam();
        ram.Write(0x8800, 0xAD);
        ram.Write(0x8801, 0x34);
        ram.Write(0x0034, 0x31);
        ram.Write(0x0834, 0x92);
        return ram;
    }

    /// <summary>Reads the same three RAM bytes and records the original packed-fetch observation.</summary>
    /// <param name="ram">The original fixture RAM.</param>
    /// <param name="clock">The clock referenced by the original callback at invocation time.</param>
    /// <param name="observed">The original ordered observation list.</param>
    /// <param name="address">The first instruction-byte address.</param>
    /// <returns>The original three-byte packed instruction value.</returns>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static uint CapturePackedFetchFixturePacket(SimpleRam ram, ushort address, List<string> observed, SystemClock clock)
    {
        var packed = (uint)(ram.Peek(address)
            | ram.Peek((ushort)(address + 1)) << 8
            | ram.Peek((ushort)(address + 2)) << 16);
        observed.Add($"{clock.TotalCycles} pack {packed:X6}");
        return packed;
    }

}
