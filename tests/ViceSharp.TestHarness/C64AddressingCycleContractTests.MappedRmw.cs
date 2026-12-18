using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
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
    private const ushort ReuWriteAddress = 0xFF00;

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect,
    /// TEST-MOS6510-OP-ASL-ABS-001 ac-reu-bus, and their opcode siblings.
    /// Exercise all 42 bytes able to reach $FF00 with neither call, the
    /// dummy call, or the final call starting DMA. Source: mainc64cpu.c STORE
    /// and STORE_DUMMY and the existing opcode transform witnesses.
    /// </summary>
    public static TheoryData<byte, string, byte, byte, byte, byte, byte?, byte?, int> MappedRmwPaths
    {
        get
        {
            var data = new TheoryData<byte, string, byte, byte, byte, byte, byte?, byte?, int>();
            AddDocumented(0x00, 0x81, 0x6C, 0x02, 0x6D);
            AddDocumented(0x20, 0x40, 0x6D, 0x81, 0xEC);
            AddDocumented(0x40, 0xFF, 0x6D, 0x7F, 0x6D);
            AddDocumented(0x60, 0x00, 0x6D, 0x80, 0xEC);
            AddDocumented(0xC0, 0x00, 0x6D, 0xFF, 0xED);
            AddDocumented(0xE0, 0xFF, 0x6D, 0x00, 0x6F);
            AddCombined(0x00, 0x0F, 0x80, 0x6C, 0x00, 0x0F, 0x6D);
            AddCombined(0x20, 0xFF, 0x80, 0x6C, 0x00, 0x00, 0x6F);
            AddCombined(0x40, 0x80, 0x00, 0x6D, 0x00, 0x80, 0xEC);
            AddCombined(0x60, 0x7F, 0x01, 0x24, 0x00, 0x80, 0xE4);
            AddCombined(0xC0, 0x00, 0x02, 0x6D, 0x01, 0x00, 0xEC);
            AddCombined(0xE0, 0x80, 0x00, 0x25, 0x01, 0x7F, 0x65);
            return data;

            void AddDocumented(byte family, byte old, byte p, byte result, byte nextP)
            {
                Add(family, 0x0E, "abs-ff00", old, p, result, nextP, null, null);
                Add(family, 0x1E, "absx-ff00", old, p, result, nextP, null, null);
            }

            void AddCombined(byte family, byte a, byte old, byte p, byte result, byte nextA, byte nextP)
            {
                Add(family, 0x03, "indx-ff00", old, p, result, nextP, a, nextA);
                Add(family, 0x0F, "abs-ff00", old, p, result, nextP, a, nextA);
                Add(family, 0x13, "indy-ff00", old, p, result, nextP, a, nextA);
                Add(family, 0x1B, "absy-ff00", old, p, result, nextP, a, nextA);
                Add(family, 0x1F, "absx-ff00", old, p, result, nextP, a, nextA);
            }

            void Add(byte family, byte suffix, string path, byte old, byte p, byte result,
                byte nextP, byte? a, byte? nextA)
            {
                foreach (var dmaCall in new[] { 0, 1, 2 })
                    data.Add((byte)(family | suffix), path, old, p, result, nextP, a, nextA, dmaCall);
            }
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its siblings.
    /// Use case: An RMW instruction targets the C64 REU trigger address.
    /// Acceptance: The script must be sensitive to transfer suppression, DMA triggers,
    /// the retained RAM byte, and the clock reserved for the result.
    /// </summary>
    [Theory]
    [MemberData(nameof(MappedRmwPaths))]
    public void MappedRmw_source_assertions_reject_wrong_mocks(byte opcode, string path, byte old,
        byte initialP, byte result, byte finalP, byte? a, byte? nextA, int dmaCall)
    {
        var (start, fixture) = RmwOracle(opcode, path, old, initialP, result, finalP, a, nextA);
        var (bus, ram) = PrepareRmwBus(fixture);
        var triggers = new List<DmaTrigger>();
        var (rows, hold) = ScriptRmw(opcode, path, start, bus, ram,
            a.HasValue ? (prior, cpu) => ModelCombinedRmw(opcode, prior, cpu) : null,
            clock =>
            {
                var started = triggers.Count + 1 == dmaCall;
                triggers.Add(new(clock, ram.Peek(ReuWriteAddress), started));
                return started;
            });
        var observation = new MappedRmwObservation(rows, hold, hold, [.. triggers], ram.Peek(ReuWriteAddress));
        AssertMappedRmw(fixture, dmaCall, observation);

        var wrongWrite = (RmwGate[])rows.Clone();
        wrongWrite[^2] = dmaCall == 1 ? fixture[^2] : SuppressedResult(fixture[^2]);
        Reject(observation with { Gates = wrongWrite });
        Reject(observation with { Gates = [.. rows[..^2], rows[^1] with { Clock = rows[^1].Clock - 1 }] });
        var wrongHold = (bool[])hold.Clone();
        wrongHold[^2] = true;
        Reject(observation with { Hold = wrongHold });
        Reject(observation with { ForcedHold = wrongHold });
        Reject(observation with { Triggers = [.. triggers.Skip(1)] });
        Reject(observation with { Triggers = [.. triggers, triggers[^1]] });
        Reject(observation with { Triggers = [triggers[0] with { Ram = (byte)(old ^ 1) }, .. triggers.Skip(1)] });
        Reject(observation with { Ram = (byte)(observation.Ram ^ 1) });

        void Reject(MappedRmwObservation incorrect) =>
            Assert.ThrowsAny<XunitException>(() => AssertMappedRmw(fixture, dmaCall, incorrect));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect,
    /// TEST-MOS6510-OP-ASL-ABS-001 ac-reu-bus, and their 41 opcode siblings.
    /// Use case: Bind the source cases through the C64's decoded memory map and shared bus.
    /// Acceptance: The bound REU trigger observes mapped writes and the CPU consumes the
    /// same number of clocks with either a visible or a suppressed result transfer.
    /// </summary>
    /// <param name="opcode">The MOS6510 opcode byte.</param>
    /// <param name="path">The source-derived addressing path.</param>
    /// <param name="old">The original read-modify-write operand byte.</param>
    /// <param name="initialP">The initial status byte.</param>
    /// <param name="result">The expected result byte.</param>
    /// <param name="finalP">The expected final status byte.</param>
    /// <param name="a">The initial accumulator value.</param>
    /// <param name="nextA">The optional final accumulator byte.</param>
    /// <param name="dmaCall">The configured DMA-request ordinal.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [MemberData(nameof(MappedRmwPaths))]
    public void MappedRmw_clocked_sequences_match_source(byte opcode, string path, byte old,
        byte initialP, byte result, byte finalP, byte? a, byte? nextA, int dmaCall)
    {
        var (start, fixture) = RmwOracle(opcode, path, old, initialP, result, finalP, a, nextA);
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        var triggers = new List<DmaTrigger>();
        var physical = new List<C64CpuBusTransfer>();
        var typed = new List<Mos6502.BusCycleTransfer>();
        BasicBus bus = null!;
        bus = ArchitectureBuilder.CreateMachineBus(new C64Descriptor().MachineProfile.SystemCore, () =>
        {
            var started = triggers.Count + 1 == dmaCall;
            triggers.Add(new(clock.TotalCycles, bus.Peek(ReuWriteAddress), started));
            return started;
        });
        var irq = new InterruptLine(InterruptType.Irq);
        var memory = new C64MemoryMap(new Mos6569(bus, irq), new Sid6581(bus), new Mos6526(bus, irq),
            null, new Mos906114(bus), cia2Connected: false);
        bus.RegisterDevice(memory);
        SeedMappedRmwFixture(bus, fixture);
        Assert.Empty(triggers);
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        { PC = start.Pc, A = start.A, X = start.X, Y = start.Y, S = start.S, P = start.P };
        var device = new Mos6502.CycleExecution(cpu, typed.Add);
        clock.Register(device);
        var initialTicks = cpu.ExecutedCycles;
        var observed = new List<RmwGate>();
        var conditional = new List<bool>();
        var forced = new List<bool>();
        for (var i = 0; i < fixture.Length; i++)
        {
            conditional.Add(device.CanStealCurrentCycle);
            forced.Add(device.CanForceStealCurrentCycle);
            clock.Step();
            Assert.Equal(initialTicks + i + 1, cpu.ExecutedCycles);
            Assert.Equal(1, cpu.ViceClocksThisTick);
            var registers = new Registers(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
            if (typed.Count == 0)
            {
                Assert.Empty(physical);
                observed.Add(new(clock.TotalCycles, RmwAccess.SuppressedWrite, 0, 0, registers));
                continue;
            }

            CaptureMappedRmwGrantedTransfer(typed, physical, observed, clock, registers);
        }

        AssertMappedRmw(fixture, dmaCall,
            new([.. observed], [.. conditional], [.. forced], [.. triggers], bus.Peek(ReuWriteAddress)));
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-ASL-ABS-001 ac-reu-bus and its siblings.
    /// Assert actual clock positions, CPU state, DMA ordering and final RAM from one observation.
    /// </summary>
    private static void AssertMappedRmw(RmwGate[] fixture, int dmaCall, MappedRmwObservation observation)
    {
        var expected = (RmwGate[])fixture.Clone();
        var old = fixture[^3];
        var result = fixture[^2];
        DmaTrigger[] triggers = dmaCall == 1
            ? [new(old.Clock, old.Data, true)]
            : [new(old.Clock, old.Data, false), new(result.Clock, result.Data, dmaCall == 2)];
        if (dmaCall == 1)
            expected[^2] = SuppressedResult(result);
        Assert.Equal(expected, observation.Gates);
        AssertRmwHold(expected, observation.Hold);
        AssertRmwHold(expected, observation.ForcedHold);
        Assert.Equal(triggers, observation.Triggers);
        Assert.Equal(dmaCall == 1 ? old.Data : result.Data, observation.Ram);
    }

    private static RmwGate SuppressedResult(RmwGate gate) =>
        gate with { Access = RmwAccess.SuppressedWrite, Address = 0, Data = 0 };

    private sealed record DmaTrigger(long Clock, byte Ram, bool Started);
    private sealed record MappedRmwObservation(RmwGate[] Gates, bool[] Hold, bool[] ForcedHold,
        DmaTrigger[] Triggers, byte Ram);

    /// <summary>Seeds the existing mapped RMW fixture before its trigger assertions.</summary>
    /// <param name="bus">The original machine bus.</param>
    /// <param name="fixture">The source-derived ordered fixture rows.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void SeedMappedRmwFixture(BasicBus bus, IEnumerable<RmwGate> fixture)
    {
        bus.Write(0x0001, 0x34);
        bus.Write(0x0000, 0x07);
        foreach (var row in fixture)
        {
            if (row.Access is RmwAccess.Read or RmwAccess.DummyRead)
                bus.Write(row.Address, row.Data);
        }
    }

    /// <summary>Checks and records the original granted RMW transfer before clearing its observation buffers.</summary>
    /// <param name="registers">The register snapshot already taken for this tick.</param>
    /// <param name="clock">The original machine clock.</param>
    /// <param name="typed">The original typed-transfer buffer.</param>
    /// <param name="observed">The original ordered output rows.</param>
    /// <param name="physical">The original physical-transfer buffer.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void CaptureMappedRmwGrantedTransfer(List<Mos6502.BusCycleTransfer> typed, List<C64CpuBusTransfer> physical, List<RmwGate> observed, SystemClock clock, Registers registers)
    {
        var transfer = Assert.Single(typed);
        var access = transfer.Access switch
        {
            Mos6502.BusCycleAccess.Read => RmwAccess.Read,
            Mos6502.BusCycleAccess.DummyRead => RmwAccess.DummyRead,
            Mos6502.BusCycleAccess.DummyWrite => RmwAccess.DummyWrite,
            Mos6502.BusCycleAccess.Write => RmwAccess.Write,
            _ => throw new InvalidOperationException("Unexpected CPU transfer.")
        };
        Assert.Equal(new C64CpuBusTransfer(access is RmwAccess.DummyWrite or RmwAccess.Write,
            transfer.Address, transfer.Data), Assert.Single(physical));
        observed.Add(new(clock.TotalCycles, access, transfer.Address, transfer.Data, registers));
        physical.Clear();
        typed.Clear();
    }

}
