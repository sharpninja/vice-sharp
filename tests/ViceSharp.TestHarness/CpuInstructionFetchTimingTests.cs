using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// VICE 6510 instruction fetch timing independent of opcode execution.
/// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04. The pinned
/// c64cpusc.c FETCH_OPCODE clocks two reads and the optional third read;
/// 6510dtvcore.c fetch_tab independently determines which opcodes use it.
/// </summary>
public sealed class CpuInstructionFetchTimingTests
{
    private const byte Operand = 0x5A;
    private const byte High = 0x9B;

    // Bit n corresponds to column n of the pinned fetch_tab row. JSR has
    // bit 0 clear in row 2 because its high-byte read follows the pushes.
    private static readonly ushort[] ThirdClockRows =
    [
        0xF000, 0xFA00, 0xF000, 0xFA00, 0xF000, 0xFA00, 0xF000, 0xFA00,
        0xF000, 0xFA00, 0xF000, 0xFA00, 0xF000, 0xFA00, 0xF000, 0xFA00
    ];

    private sealed record Sample(C64CpuBusTransfer[] Transfers, bool Ready, byte Opcode, byte Low, byte High);

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-04. Enumerate the pinned opcode input
    /// domain including all undocumented encodings.
    /// </summary>
    public static TheoryData<byte> Opcodes
    {
        get
        {
            var data = new TheoryData<byte>();
            for (var opcode = 0; opcode <= byte.MaxValue; opcode++)
                data.Add((byte)opcode);
            return data;
        }
    }

    /// <summary>
    /// FR-MOS6510-TIMING-001 ac-05, TR-CYCLE-001 ac-04. 2026-11-26.
    /// Use case: Prove the fetch assertions independently of a CPU engine.
    /// Acceptance: Exactly one physical read on each successive clock. A
    /// missing read, wrong byte or early dispatch fails at that clock.
    /// </summary>
    [Theory]
    [MemberData(nameof(Opcodes))]
    public void Fetch_assertions_reject_shifted_or_missing_bus_reads(byte opcode)
    {
        const ushort pc = 0xFFFF;
        var expected = Expected(opcode, pc);
        AssertFetch(opcode, pc, expected);

        var withoutOperand = (Sample[])expected.Clone();
        withoutOperand[1] = withoutOperand[1] with { Transfers = [] };
        Assert.ThrowsAny<XunitException>(() => AssertFetch(opcode, pc, withoutOperand));

        var earlyDispatch = (Sample[])expected.Clone();
        earlyDispatch[0] = earlyDispatch[0] with { Ready = true };
        Assert.ThrowsAny<XunitException>(() => AssertFetch(opcode, pc, earlyDispatch));

        var wrongLatch = (Sample[])expected.Clone();
        wrongLatch[1] = wrongLatch[1] with { Low = 0xA5 };
        Assert.ThrowsAny<XunitException>(() => AssertFetch(opcode, pc, wrongLatch));

        var unwrapped = (Sample[])expected.Clone();
        unwrapped[1] = unwrapped[1] with { Transfers = [new(false, 0xFFFF, Operand)] };
        Assert.ThrowsAny<XunitException>(() => AssertFetch(opcode, pc, unwrapped));

        // A later matching fetch cannot compensate for a grouped earlier one.
        var grouped = (Sample[])expected.Clone();
        grouped[0] = grouped[0] with { Transfers = [.. expected[0].Transfers, .. expected[1].Transfers] };
        Assert.ThrowsAny<XunitException>(() => AssertFetch(opcode, pc, grouped));
    }

    /// <summary>
    /// FR-MOS6510-TIMING-001 ac-05, TR-CYCLE-001 ac-04. 2026-11-26.
    /// Use case: Fetch any 6510 opcode through mapped RAM across the end
    /// of the address space.
    /// Acceptance: The tested phase state supplies the observed address
    /// and operand on each clock, and completion prevents another read.
    /// </summary>
    [Theory]
    [MemberData(nameof(Opcodes))]
    public void Clocked_fetch_matches_pinned_6510_transfer_sequence(byte opcode)
    {
        var ram = new SimpleRam();
        ram.Write(0xFFFF, opcode);
        ram.Write(0x0000, Operand);
        ram.Write(0x0001, High);
        var bus = new BasicBus();
        bus.RegisterDevice(ram);

        AssertFetch(opcode, 0xFFFF, ObserveFetch(bus, 0xFFFF));
    }

    /// <summary>
    /// FR-MOS6510-TIMING-001 ac-05, TR-CYCLE-001 ac-04. 2026-11-26.
    /// Use case: The reset vector selects the first ROM instruction on
    /// the two pinned PAL boards.
    /// Acceptance: Fetch LDX and its immediate byte on adjacent clocks
    /// from the actual mapped KERNAL.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Clocked_fetch_reads_the_reset_instruction_from_mapped_kernal(string profile)
    {
        var machine = MachineTestFactory.CreateC64Machine(profile);
        var cpu = Assert.IsAssignableFrom<ICpu>(machine.PrimaryCpu);
        var pc = cpu.PC;
        Assert.Equal(0xFCE2, pc);
        AssertFetch(0xA2, pc, ObserveFetch(machine.Bus, pc), 0xFF);
    }

    private static Sample[] ObserveFetch(IBus bus, ushort pc)
    {
        List<C64CpuBusTransfer> transfers = [];
        var capture = new C64CpuBusCapture(bus, transfers.Add);
        var fetch = new Mos6502.InstructionFetch(pc);
        List<Sample> samples = [];
        while (!fetch.Ready && samples.Count < 3)
        {
            transfers.Clear();
            fetch.Step(capture);
            samples.Add(new([.. transfers], fetch.Ready, fetch.Opcode, fetch.Low, fetch.High));
        }

        transfers.Clear();
        Assert.Throws<InvalidOperationException>(() => fetch.Step(capture));
        Assert.Empty(transfers);
        return [.. samples];
    }

    private static Sample[] Expected(byte opcode, ushort pc, byte operand = Operand)
    {
        var third = (ThirdClockRows[opcode >> 4] & (1 << (opcode & 0x0F))) != 0;
        Sample first = new([new(false, pc, opcode)], false, opcode, 0, 0);
        Sample second = new([new(false, unchecked((ushort)(pc + 1)), operand)], !third, opcode, operand, 0);
        return third
            ? [first, second, new([new(false, unchecked((ushort)(pc + 2)), High)], true, opcode, operand, High)]
            : [first, second];
    }

    private static void AssertFetch(byte opcode, ushort pc, IReadOnlyList<Sample> observed, byte operand = Operand)
    {
        var expected = Expected(opcode, pc, operand);
        Assert.Equal(expected.Length, observed.Count);
        for (var cycle = 0; cycle < expected.Length; cycle++)
        {
            Assert.Equal(expected[cycle].Transfers, observed[cycle].Transfers);
            Assert.Equal(expected[cycle].Ready, observed[cycle].Ready);
            Assert.Equal(expected[cycle].Opcode, observed[cycle].Opcode);
            Assert.Equal(expected[cycle].Low, observed[cycle].Low);
            Assert.Equal(expected[cycle].High, observed[cycle].High);
        }
    }
}
