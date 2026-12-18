using System.Globalization;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-MOS6510-PORT-001 ac-06, TR-DET-001 ac-vice-random-stream, TEST-CPU-001.
/// Pin x64sc's processor-port draw order, deadlines and read-side discharge.
/// </summary>
/// <remarks>2026-12-12, FR-MOS6510-PORT-001 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64VicePortChargeTests
{
    private const string NativeRevision = "cc67418cba58e71d8e70fd353e9de47199ad2075";

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Read the six independent stock x64sc capture projections.</summary>
    private static ChargeFixture LoadFixture()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "C64", "port-charge-pinned.json");
        var fixture = JsonSerializer.Deserialize<ChargeFixture>(File.ReadAllBytes(path));
        Assert.NotNull(fixture);
        Assert.Equal(NativeRevision, fixture.Revision);
        Assert.Equal(6, fixture.Cases.Length);
        Assert.Equal(42, fixture.Cases.Sum(row => row.Writes.Length));
        Assert.Equal(68, fixture.Cases.Sum(row => row.Writes.Sum(write => write.Draws.Length)));
        Assert.Equal(108, fixture.Cases.Sum(row => row.Reads.Length));
        return fixture;
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Both PAL models and SX-64, each with high and low writes.</summary>
    public static TheoryData<int> ChargeScenarios => new() { 0, 1, 2, 3, 4, 5 };

    /// <summary>
    /// Use case: Guest store contract rejects using the closing clock for charge.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06 and TR-CYCLE-001 ac-04.
    /// A guest store uses its native source clock. The closing gate is one later.
    /// </summary>
    [Fact]
    public void Guest_store_contract_rejects_using_the_closing_clock_for_charge()
    {
        var expected = LoadFixture().Cases[0].Writes[1];
        var pinSix = Assert.Single(expected.Draws, pin => pin.Pin == 6);
        AssertGuestStoreClock(expected, pinSix.Deadline);
        Assert.ThrowsAny<XunitException>(() => AssertGuestStoreClock(expected, pinSix.Deadline + 1));
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Compare the clocked capacitor deadline with pinned VICE.</summary>
    private static void AssertGuestStoreClock(WriteVector write, ulong deadline)
    {
        Assert.Equal(17, write.Clock);
        Assert.Equal(Assert.Single(write.Draws, pin => pin.Pin == 6).Deadline, deadline);
    }

    /// <summary>
    /// Use case: Guest store uses source clock before the closing gate.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06. Execute the two real zero-page guest stores.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Guest_store_uses_source_clock_before_the_closing_gate(string model)
    {
        var machine = C64ViceStartupTests.CreateMachine(model, 1);
        var (clock, _, charge) = ResolveBoard(machine);
        var memory = Assert.IsType<C64MemoryMap>(machine.Devices.GetByRole(DeviceRole.SystemRam));
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        byte[] code = [0xa9, 0xff, 0x85, 0x00, 0xa9, 0xff, 0x85, 0x01];
        code.CopyTo(memory.Span[0x1000..]);
        cpu.PC = 0x1000;
        Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution).RestartFromRestoredRegisters();
        clock.AdoptElapsedCycles(8);
        clock.Step(10);
        Assert.Equal(18, clock.TotalCycles);
        AssertGuestStoreClock(LoadFixture().Cases[0].Writes[1], charge.GetPin(6).Deadline);
    }

    /// <summary>
    /// Use case: Assertion contract detects extra draws swapped deadlines and incorrect discharge.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06.
    /// Accept the native mock outcomes, then reject incorrect write or read results.
    /// </summary>
    [Theory]
    [MemberData(nameof(ChargeScenarios))]
    public void Assertion_contract_detects_extra_draws_swapped_deadlines_and_incorrect_discharge(int caseIndex)
    {
        var vector = LoadFixture().Cases[caseIndex];
        var writes = vector.Writes.Select(row => new WriteObservation(row.After, row.Draws.ToArray())).ToArray();
        var reads = vector.Reads.Select(row => new ReadObservation(row.Ddr, row.Read, row.ActiveAfterDdr,
            row.ActiveAfterData, row.Output ? vector.Writes[1].After : vector.Writes[^1].After)).ToArray();
        AssertPortTrace(vector, writes, reads);

        var extraDraw = writes.ToArray();
        extraDraw[4] = extraDraw[4] with { After = writes[5].After[..^1] };
        Assert.ThrowsAny<XunitException>(() => AssertPortTrace(vector, extraDraw, reads));

        var reordered = writes.ToArray();
        var alteredPins = reordered[1].Draws.ToArray();
        (alteredPins[0], alteredPins[1]) = (alteredPins[1], alteredPins[0]);
        reordered[1] = reordered[1] with { Draws = alteredPins };
        Assert.ThrowsAny<XunitException>(() => AssertPortTrace(vector, reordered, reads));

        var early = reads.ToArray();
        var onDeadline = Array.FindIndex(vector.Reads, row => row.Offset == 0);
        early[onDeadline] = early[onDeadline] with { ActiveAfterData = 0 };
        Assert.ThrowsAny<XunitException>(() => AssertPortTrace(vector, writes, early));

        var wrongDdr = reads.ToArray();
        wrongDdr[0] = wrongDdr[0] with { ActiveAfterDdr = 0 };
        Assert.ThrowsAny<XunitException>(() => AssertPortTrace(vector, writes, wrongDdr));

        var wrongRead = reads.ToArray();
        wrongRead[0] = wrongRead[0] with { Read = (byte)(wrongRead[0].Read ^ 1) };
        Assert.ThrowsAny<XunitException>(() => AssertPortTrace(vector, writes, wrongRead));
        Assert.ThrowsAny<XunitException>(() => AssertPortTrace(vector, writes, reads[..^1]));
    }

    /// <summary>
    /// Use case: C64 board matches pinned charge and discharge.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06. Apply the captured CPU bus events
    /// to a real seeded board. Isolate each deadline sample from other reads.
    /// </summary>
    [Theory]
    [MemberData(nameof(ChargeScenarios))]
    public void C64_board_matches_pinned_charge_and_discharge(int caseIndex)
    {
        var vector = LoadFixture().Cases[caseIndex];
        var machine = C64ViceStartupTests.CreateMachine(vector.Model, 1);
        var (clock, random, charge) = ResolveBoard(machine);
        var writes = new WriteObservation[vector.Writes.Length];
        for (var index = 0; index < vector.Writes.Length; index++)
        {
            var row = vector.Writes[index];
            ApplyWrite(machine, clock, row);
            var pins = new PinDraw[row.Draws.Length];
            for (var draw = 0; draw < pins.Length; draw++)
            {
                var pin = row.Draws[draw].Pin;
                var observed = charge.GetPin(pin);
                Assert.True(observed.Active);
                pins[draw] = new(pin, observed.Deadline, observed.High ? (byte)(1 << pin) : (byte)0);
            }
            writes[index] = new(random.State.ToString(CultureInfo.InvariantCulture), pins);
        }

        var reads = vector.Reads.Select(row => ReadAtDeadline(vector, row)).ToArray();
        AssertPortTrace(vector, writes, reads);
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Write at the source clock before the scheduler advances.</summary>
    private static void ApplyWrite(IMachine machine, SystemClock clock, WriteVector row)
    {
        clock.AdoptElapsedCycles(row.Clock);
        machine.Bus.Write(row.Address, row.Value);
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Compare DDR and data reads around the same saved deadline.</summary>
    private static ReadObservation ReadAtDeadline(ChargeVector vector, ReadVector row)
    {
        var machine = C64ViceStartupTests.CreateMachine(vector.Model, 1);
        var (clock, random, charge) = ResolveBoard(machine);
        var writeCount = row.Output ? 2 : vector.Writes.Length;
        foreach (var write in vector.Writes.AsSpan(0, writeCount))
            ApplyWrite(machine, clock, write);

        return ReadPortAtClock(machine, clock, random, charge, row);
    }

    /// <summary>
    /// 2026-11-27, FR-MOS6510-PORT-001 ac-floating-input-sequential-discharge.
    /// Replay the captured releases and both deadlines on the same PAL board.
    /// </summary>
    internal static void AssertPalInputDischargeSequence(string model)
    {
        var vector = Assert.Single(LoadFixture().Cases,
            item => global::System.String.Equals(item.Model, model, global::System.StringComparison.Ordinal) && item.Writes[1].Value == 0xFF);
        var machine = C64ViceStartupTests.CreateMachine(model, 1);
        var (clock, random, charge) = ResolveBoard(machine);
        foreach (var write in vector.Writes)
            ApplyWrite(machine, clock, write);

        var reads = vector.Reads.Where(row => !row.Output).OrderBy(row => row.Clock).ToArray();
        Assert.Equal(6, reads.Length);
        var observed = new ReadObservation[reads.Length];
        for (int index = 0; index < reads.Length; index++)
        {
            var row = reads[index];
            Assert.Equal((ulong)(row.Clock - row.Offset), charge.GetPin(row.Pin).Deadline);
            observed[index] = ReadPortAtClock(machine, clock, random, charge, row);
        }

        AssertPortReads(vector with { Reads = reads }, observed);
    }

    /// <summary>2026-11-27, ac-floating-input-sequential-discharge. Read through the mapped port and preserve charge on inspection.</summary>
    private static ReadObservation ReadPortAtClock(IMachine machine, SystemClock clock, C64StartupRandom random,
        C64ProcessorPortCharge charge, ReadVector row)
    {
        clock.AdoptElapsedCycles(row.Clock);
        var direction = machine.Bus.Read(0);
        var afterDirection = charge.GetPin(row.Pin);
        _ = machine.Bus.Peek(1);
        Assert.Equal(afterDirection, charge.GetPin(row.Pin));
        var data = machine.Bus.Read(1);
        return new(direction, data, afterDirection.Active ? 1 : 0,
            charge.GetPin(row.Pin).Active ? 1 : 0, random.State.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Obtain the production board clock, stream and pins.</summary>
    private static (SystemClock Clock, C64StartupRandom Random, C64ProcessorPortCharge Charge) ResolveBoard(IMachine machine)
    {
        var memory = Assert.IsType<C64MemoryMap>(machine.Devices.GetByRole(DeviceRole.SystemRam));
        return (Assert.IsType<SystemClock>(machine.Clock), Assert.IsType<C64StartupRandom>(memory.StartupRandom),
            Assert.IsType<C64ProcessorPortCharge>(memory.ProcessorPortCharge));
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Check every verified native observation.</summary>
    private static void AssertPortTrace(ChargeVector expected, WriteObservation[] writes, ReadObservation[] reads)
    {
        Assert.Equal(expected.Writes.Length, writes.Length);
        for (var index = 0; index < writes.Length; index++)
        {
            var write = expected.Writes[index];
            Assert.Equal(write.After, writes[index].After);
            Assert.Equal(write.Draws, writes[index].Draws);
        }

        AssertPortReads(expected, reads);
    }

    /// <summary>2026-11-27, ac-floating-input-sequential-discharge. Use the same stock assertions for mock, single and sequential reads.</summary>
    private static void AssertPortReads(ChargeVector expected, ReadObservation[] reads)
    {
        Assert.Equal(expected.Reads.Length, reads.Length);
        for (var index = 0; index < reads.Length; index++)
        {
            var read = expected.Reads[index];
            var before = read.Output ? expected.Writes[1].After : expected.Writes[^1].After;
            Assert.Equal(new ReadObservation(read.Ddr, read.Read, read.ActiveAfterDdr, read.ActiveAfterData, before),
                reads[index]);
        }
    }

    // 2026-11-26, FR-MOS6510-PORT-001 ac-06. The fixture and provider share
    // these event shapes. The fixture uses decimal strings for exact uint64 draws.
    private sealed record ChargeFixture(string Revision, ChargeVector[] Cases);
    private sealed record ChargeVector(string Model, WriteVector[] Writes, ReadVector[] Reads);
    private sealed record WriteVector(long Clock, ushort Address, byte Value, string After, PinDraw[] Draws);
    private sealed record PinDraw(int Pin, ulong Deadline, byte Value);
    private sealed record ReadVector(int Pin, bool Output, long Clock, byte Ddr, byte Read, int Offset,
        int ActiveAfterDdr, int ActiveAfterData);
    private sealed record WriteObservation(string After, PinDraw[] Draws);
    private sealed record ReadObservation(byte Ddr, byte Read, int ActiveAfterDdr, int ActiveAfterData, string After);
}
