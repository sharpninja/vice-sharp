using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-mos6502-shared-jsr-operands, TEST-SNP-002.
/// Exercise the shared MOS6502 JSR operand ordering on the two VIC-20 profiles.
/// </summary>
public sealed class Vic20SharedJsrTests
{
    private sealed record TestCase(ushort Start, ushort Target, byte HighPush, byte LowPush);
    private sealed record Access(ushort Address, byte Value, long Clock, bool Write = false);
    private static readonly TestCase[] Cases = [new(0x0200, 0x0434, 2, 2), new(0x01fd, 0x0134, 1, 0xff)];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock shared jsr rejects wrong operand and stack order.2026-11-27, ac-mos6502-shared-jsr-operands. Prove the comparator rejects wrong ordering and the wrong low latch.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_shared_jsr_rejects_wrong_operand_and_stack_order()
    {
        foreach (TestCase test in Cases)
        {
            ushort lowAddress = (ushort)(test.Start + 1);
            ushort highAddress = (ushort)(test.Start + 2);
            Access[] script = [
                new(test.Start, 0x20, 10), new(lowAddress, 0x34, 11),
                new(0x01ff, test.HighPush, 13, true), new(0x01fe, test.LowPush, 14, true),
                new(highAddress, (byte)(test.Target >> 8), 15)
            ];
            var memory = new byte[2048];
            Seed(test, (address, value) => memory[address] = value);
            var observed = new List<Access>();
            foreach (Access access in script)
            {
                if (access.Write)
                {
                    memory[access.Address] = access.Value;
                    observed.Add(access);
                }
                else
                    observed.Add(access with { Value = memory[access.Address] });
            }
            Compare(test, test.Target, 0xfd, memory[0x01ff], memory[0x01fe], observed.ToArray());
            Assert.ThrowsAny<XunitException>(() => Compare(test, 0x01ff, 0xfd, test.HighPush, test.LowPush, script));
            Assert.ThrowsAny<XunitException>(() => Compare(test, test.Target, 0xfe, test.HighPush, test.LowPush, script));
            Assert.ThrowsAny<XunitException>(() => Compare(test, test.Target, 0xfd, test.HighPush, test.LowPush,
                [script[0], script[2], script[1], script[3], script[4]]));
            Assert.ThrowsAny<XunitException>(() => Compare(test, test.Target, 0xfd, test.HighPush, test.LowPush,
                [script[0], script[1] with { Clock = 12 }, script[2], script[3], script[4]]));
            Assert.ThrowsAny<XunitException>(() => Compare(test, test.Target, 0xfd, test.HighPush, test.LowPush,
                [script[0], script[1] with { Value = 0xff }, script[2], script[3], script[4]]));
            Assert.ThrowsAny<XunitException>(() => Compare(test, test.Target, 0xfd, test.HighPush, test.LowPush,
                [script[0], script[1], script[3], script[2], script[4]]));
            Assert.ThrowsAny<XunitException>(() => Compare(test, test.Target, 0xfd, test.HighPush, test.LowPush,
                [script[0], script[1], script[4], script[2], script[3]]));
        }
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Vic20 latches the low operand before the stack writes.2026-11-27, ac-mos6502-shared-jsr-operands. Bind both JSR cases to each VIC-20 machine.</summary>
    /// Acceptance:
    [Theory]
    [InlineData("vic20")]
    [InlineData("vic20ntsc")]
    public void Vic20_latches_the_low_operand_before_the_stack_writes(string profile)
    {
        foreach (TestCase test in Cases)
        {
            var machine = new ArchitectureBuilder(new Vic20TestRoms()).Build(new Vic20Descriptor(profile));
            var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
            var ram = Assert.IsAssignableFrom<IAddressSpace>(machine.Devices.GetByRole(DeviceRole.SystemRam));
            var audit = new OperandAudit(ram, machine.Clock, test.Start);
            var pubSub = Assert.IsAssignableFrom<IPubSub>(machine.PubSub);
            CpuControlTransferEvent? transfer = null;
            var subscription = pubSub.Subscribe<CpuControlTransferEvent>(
                CpuControlTransferEvent.Topic, observed => transfer = observed);
            Seed(test, ram.Write);
            cpu.PC = test.Start;
            cpu.S = 0xff;
            machine.Bus.RegisterDevice(audit);
            try
            {
                machine.Clock.Step(7);
            }
            finally
            {
                machine.Bus.UnregisterDevice(audit);
                pubSub.Unsubscribe(subscription);
            }

            Assert.True(transfer.HasValue);
            Compare(test, transfer.Value.Target, cpu.S, ram.Peek(0x01ff), ram.Peek(0x01fe), audit.Transfers.ToArray());
        }
    }

    /// <summary>2026-11-27, ac-mos6502-shared-jsr-operands. Supply the ROM ranges needed for an isolated RAM instruction.</summary>
    private sealed class Vic20TestRoms : IRomProvider
    {
        /// <inheritdoc />
        /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-mos6502-shared-jsr-operands). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
        public bool IsAvailable(string romName, string architecture)
            => string.Equals(architecture, Vic20ViceRomNames.ArchitectureKey, StringComparison.Ordinal) && RomSize(romName) != 0;

        /// <inheritdoc />
        public ReadOnlyMemory<byte> LoadRom(string romName, string architecture)
            => IsAvailable(romName, architecture)
                ? new byte[RomSize(romName)]
                : throw new InvalidOperationException($"Unexpected ROM: {architecture}/{romName}");

        /// <summary>2026-11-27, ac-mos6502-shared-jsr-operands. Use the normal VIC-20 ROM window sizes.</summary>
        private static int RomSize(string name) => name switch
        {
            Vic20ViceRomNames.Basic => Vic20ViceRomNames.BasicRomSize,
            Vic20ViceRomNames.KernalPal or Vic20ViceRomNames.KernalNtsc => Vic20ViceRomNames.KernalRomSize,
            Vic20ViceRomNames.Character => Vic20ViceRomNames.CharacterRomSize,
            _ => 0
        };
    }

    /// <summary>2026-11-27, ac-mos6502-shared-jsr-operands. Trace the operand and stack cycles on the real RAM bus.</summary>
    private sealed class OperandAudit(IAddressSpace ram, IClock clock, ushort opcodeAddress) : IAddressSpace
    {
        public List<Access> Transfers { get; } = [];
        /// <inheritdoc />
        public DeviceId Id => ram.Id;
        /// <inheritdoc />
        public string Name => ram.Name;
        /// <inheritdoc />
        public void Reset() => ram.Reset();
        /// <inheritdoc />
        public bool HandlesAddress(ushort address)
            => address is 0x01fe or 0x01ff || (address >= opcodeAddress && address <= opcodeAddress + 2);
        /// <inheritdoc />
        public byte Peek(ushort address) => ram.Peek(address);
        /// <inheritdoc />
        public byte Read(ushort address)
        {
            byte value = ram.Read(address);
            Transfers.Add(new(address, value, clock.TotalCycles));
            return value;
        }
        /// <inheritdoc />
        public void Write(ushort address, byte value)
        {
            ram.Write(address, value);
            Transfers.Add(new(address, value, clock.TotalCycles, Write: true));
        }
    }

    /// <summary>2026-11-27, ac-mos6502-shared-jsr-operands. Seed the same bytes in the mock or production machine.</summary>
    private static void Seed(TestCase test, Action<ushort, byte> write)
    {
        write(0x01fe, 0x00);
        write(0x01ff, 0x00);
        write(test.Start, 0x20);
        write((ushort)(test.Start + 1), 0x34);
        write((ushort)(test.Start + 2), 4);
    }

    /// <summary>2026-11-27, ac-mos6502-shared-jsr-operands. Confirm fetch order, original low byte, and overwritten high byte.</summary>
    private static void Compare(TestCase test, ushort target, byte sp, byte high, byte low, Access[] transfers)
    {
        Assert.Equal((test.Target, (byte)0xfd, test.HighPush, test.LowPush), (target, sp, high, low));
        int opcode = Array.FindIndex(transfers, access => !access.Write && access.Address == test.Start);
        Assert.True(opcode >= 0);
        int[] writes = Enumerable.Range(0, transfers.Length).Where(index => transfers[index].Write).ToArray();
        Assert.Equal(2, writes.Length);
        Assert.Equal(((ushort)0x01ff, test.HighPush), (transfers[writes[0]].Address, transfers[writes[0]].Value));
        Assert.Equal(((ushort)0x01fe, test.LowPush), (transfers[writes[1]].Address, transfers[writes[1]].Value));
        int lowFetch = Array.FindIndex(transfers, opcode + 1, access => !access.Write && access.Address == test.Start + 1);
        Assert.True(lowFetch > opcode && lowFetch < writes[0]);
        Assert.Equal((transfers[opcode].Clock + 1, (byte)0x34), (transfers[lowFetch].Clock, transfers[lowFetch].Value));
        int highFetch = Array.FindIndex(transfers, writes[1] + 1, access => !access.Write && access.Address == test.Start + 2);
        Assert.True(highFetch > writes[1]);
        Assert.Equal((byte)(test.Target >> 8), transfers[highFetch].Value);
    }
}
