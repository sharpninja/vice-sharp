using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>2026-11-27, FR-MOS6510-OP-JSR-ABS-001 ac-execute-instruction-late-high and TEST-MOS6510-OP-JSR-ABS-001.</summary>
public sealed class Mos6502DirectJsrTests
{
    private sealed record Witness(ushort Start, byte Stack, ushort Target, ushort ReturnAddress, byte Dummy);
    private sealed record Access(ushort Address, byte Value, bool Write = false);
    private sealed record Outcome(int Cycles, ushort Pc, byte Stack, CpuControlTransferEvent Transfer, Access[] Accesses);

    private static readonly Witness[] Cases =
    [
        new(0x0200, 0xff, 0x0434, 0x0202, 0),
        new(0x01fd, 0xff, 0x0134, 0x01ff, 4),
        new(0xffff, 0xff, 0x0434, 0x0001, 0),
        new(0x0200, 0x00, 0x0434, 0x0202, 0)
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock instruction jsr rejects the wrong target stack order and wrap.2026-11-27, ac-execute-instruction-late-high. Exercise ordered bus assertions with independent seeded memory.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_instruction_jsr_rejects_the_wrong_target_stack_order_and_wrap()
    {
        foreach (var test in Cases)
        {
            var memory = new byte[0x10000];
            Seed(test.Start, (address, value) => memory[address] = value);
            var expected = Expect(test);
            var observations = expected.Accesses.Select(access =>
            {
                if (!access.Write)
                    return access with { Value = memory[access.Address] };
                memory[access.Address] = access.Value;
                return access;
            }).ToArray();
            AssertOutcome(expected, expected with { Accesses = observations });
            Reject(expected with { Accesses = observations[..2].Concat(observations[3..]).ToArray() });
            Reject(expected with { Accesses = [.. observations[..3], observations[4], observations[3], observations[5]] });
            Reject(expected with { Accesses = [.. observations[..3], observations[5], observations[3], observations[4]] });
            Reject(expected with { Accesses = [.. observations[..5], observations[5] with { Value = 0xff }] });
            Reject(expected with { Pc = 0x0435 });
            Reject(expected with { Stack = test.Stack });
            Reject(expected with { Cycles = 5 });
            Reject(expected with { Transfer = expected.Transfer with { ReturnPc = test.ReturnAddress } });

            void Reject(Outcome wrong) => Assert.ThrowsAny<XunitException>(() => AssertOutcome(expected, wrong));
        }
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Instruction execution reads the high operand after both stack writes.2026-11-27, ac-execute-instruction-late-high. Bind the same expected observations to the public CPU API.</summary>
    /// Acceptance:
    [Fact]
    public void Instruction_execution_reads_the_high_operand_after_both_stack_writes()
    {
        foreach (var test in Cases)
        {
            var memory = new RamDevice(0, 0xffff, new byte[0x10000]);
            Seed(test.Start, memory.Write);
            var tap = new RecordingRam(memory);
            var bus = new BasicBus();
            bus.RegisterDevice(tap);
            ICpu cpu = new Mos6502(bus) { PC = test.Start, S = test.Stack, P = 0x24 };
            var core = Assert.IsType<Mos6502>(cpu);
            var pubSub = new LockFreePubSub();
            var transfers = new List<CpuControlTransferEvent>();
            pubSub.Subscribe<CpuControlTransferEvent>(CpuControlTransferEvent.Topic, transfers.Add);
            core.ConnectPubSub(pubSub);
            int cycles = cpu.ExecuteInstruction();
            AssertOutcome(Expect(test), new(cycles, core.PC, core.S, Assert.Single(transfers), [.. tap.Accesses]));
        }
    }

    /// <summary>2026-11-27, ac-execute-instruction-late-high. Supply the same JSR operand bytes for every source address.</summary>
    private static void Seed(ushort start, Action<ushort, byte> write)
    {
        write(start, 0x20);
        write(unchecked((ushort)(start + 1)), 0x34);
        write(unchecked((ushort)(start + 2)), 0x04);
    }

    /// <summary>2026-11-27, ac-execute-instruction-late-high. Project the pinned JSR macro and its two-byte fetch.</summary>
    private static Outcome Expect(Witness test)
    {
        ushort pushHigh = (ushort)(0x0100 + test.Stack);
        ushort pushLow = (ushort)(0x0100 + unchecked((byte)(test.Stack - 1)));
        var events = new CpuControlTransferEvent(test.Start, test.Target, unchecked((ushort)(test.ReturnAddress + 1)), 0x20);
        return new(6, test.Target, unchecked((byte)(test.Stack - 2)), events,
        [
            new(test.Start, 0x20), new(unchecked((ushort)(test.Start + 1)), 0x34), new(pushHigh, test.Dummy),
            new(pushHigh, (byte)(test.ReturnAddress >> 8), true), new(pushLow, (byte)test.ReturnAddress, true),
            new(test.ReturnAddress, (byte)(test.Target >> 8))
        ]);
    }

    /// <summary>2026-11-27, ac-execute-instruction-late-high. Compare all bus accesses and the architectural result.</summary>
    private static void AssertOutcome(Outcome expected, Outcome observed)
    {
        Assert.Equal((expected.Cycles, expected.Pc, expected.Stack, expected.Transfer),
            (observed.Cycles, observed.Pc, observed.Stack, observed.Transfer));
        Assert.Equal<Access>(expected.Accesses.AsEnumerable(), observed.Accesses.AsEnumerable());
    }

    /// <summary>2026-11-27, ac-execute-instruction-late-high. Observe actual bus reads and writes without changing their data.</summary>
    private sealed class RecordingRam(RamDevice memory) : IAddressSpace
    {
        public List<Access> Accesses { get; } = [];
        public DeviceId Id => memory.Id;
        public string Name => memory.Name;
        public bool HandlesAddress(ushort address) => memory.HandlesAddress(address);
        public byte Peek(ushort address) => memory.Peek(address);
        public void Reset() => memory.Reset();

        /// <inheritdoc />
        public byte Read(ushort address)
        {
            byte value = memory.Read(address);
            Accesses.Add(new(address, value));
            return value;
        }

        /// <inheritdoc />
        public void Write(ushort address, byte value)
        {
            memory.Write(address, value);
            Accesses.Add(new(address, value, Write: true));
        }
    }
}
