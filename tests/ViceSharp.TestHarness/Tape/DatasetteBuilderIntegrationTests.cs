namespace ViceSharp.TestHarness.Tape;

using FluentAssertions;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Tape;
using ViceSharp.Core;
using ViceSharp.Core.Wiring;
using Xunit;

/// <summary>
/// FR/TR: FR-TAPE + FR-CIA (BACKFILL-TAPE builder integration).
/// Use case: BACKFILL-TAPE #78 landed DatasetteCia1FlagBinding as a
/// standalone wire helper, but the C64 ArchitectureBuilder did not
/// actually instantiate it; a built C64 machine therefore would not
/// deliver tape pulses through to CIA1 FLAG under normal Tick()
/// pumping. This slice closes that gap by registering the binding as
/// an IClockedDevice in the C64 build path so the system clock ticks
/// it alongside CIA1, VIC-II, etc.
/// Acceptance: For a C64 profile with TapePortConnected, the built
/// machine exposes both an ITapeDevice and a DatasetteCia1FlagBinding;
/// inserting a TAP image with motor+play and stepping the clock for a
/// pulse's cycle budget latches CIA1 ICR bit 4; with no tape inserted
/// even long Step runs leave CIA1 FLAG quiet.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-RUNTIME-TAPE-002/ac-02, FR-RUNTIME-TAPE-002/ac-vic20-pcr-motor-and-ca1. This source maintenance does not authorize acceptance.</para></remarks>
[Collection("NativeVice")]
public sealed class DatasetteBuilderIntegrationTests
{
    private const string Signature = "C64-TAPE-RAW";

    /// <summary>
    /// 2026-11-27, FR-RUNTIME-TAPE-002 ac-02/ac-07 and ac-vic20-pcr-motor-and-ca1.
    /// Verify the cassette signals through the stock VIA registers on both VIC-20 models.
    /// 2026-12-22, FR-RUNTIME-TAPE-002/ac-vic20-pcr-motor-and-ca1.
    /// Use the current board clock for VICE's motor delay after stock startup settles.
    /// </summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-RUNTIME-TAPE-002/ac-02, FR-RUNTIME-TAPE-002/ac-vic20-pcr-motor-and-ca1. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("vic20")]
    [InlineData("vic20ntsc")]
    public void Vic20_Datasette_Follows_Pcr_Sense_And_Falling_Ca1(string model)
    {
        var machine = MachineTestFactory.CreateVic20Machine(model);
        MachineTestFactory.CompleteVic20Startup(machine);
        var tape = Assert.Single(machine.Devices.GetAll<Datasette>());
        var readWire = Assert.Single(machine.Devices.GetAll<DatasetteReadBinding>());
        var via1 = Assert.IsType<Via6522>(machine.Devices.GetByRole(DeviceRole.Via1));
        var via2 = Assert.IsType<Via6522>(machine.Devices.GetByRole(DeviceRole.Via2));
        var bus = machine.Bus;

        Assert.Equal(0x40, bus.Peek(0x911F) & 0x40);
        tape.PlayPressed = true;
        Assert.Equal(0, bus.Peek(0x911F) & 0x40);
        bus.Write(0x9113, 0x40);
        bus.Write(0x911F, 0x40);
        Assert.Equal(0x40, bus.Peek(0x911F) & 0x40);
        Assert.Equal(0, bus.Peek(0x912D) & 0x02);

        AssertVic20MotorAlarms(machine, tape, via1);
        PrimeDatasettePulseFixture(tape);
        via2.Write(0x912C, 0x01);
        readWire.RestorePulse(1, havePendingPulse: true);
        readWire.Tick();
        Assert.Equal(0, via2.Peek(0x912D) & 0x02);
        via2.Write(0x912C, 0x00);
        readWire.RestorePulse(1, havePendingPulse: true);
        readWire.Tick();
        Assert.Equal(0x02, via2.Peek(0x912D) & 0x02);
        Assert.Equal(0, via1.Peek(0x911D) & 0x02);
    }

    /// <summary>2026-12-22, FR-RUNTIME-TAPE-002/ac-vic20-pcr-motor-alarm-board-clock. Check source-clock delays and the repeated transitions through VIA1.</summary>
    private static void AssertVic20MotorAlarms(IMachine machine, Datasette tape, Via6522 via1)
    {
        var bus = machine.Bus;
        bus.Write(0x911C, 0x00);
        Assert.False(tape.MotorEnabled);
        const ulong motorDelay = 32_000;
        var startAlarm = (ulong)machine.Clock.TotalCycles + motorDelay;
        bus.Write(0x911C, 0x08);
        Assert.True(via1.Ca2State);
        Assert.True(tape.MotorEnabled);
        Assert.Equal(startAlarm, tape.MotorTiming.AlarmClock);
        machine.Clock.Step();
        var stopAlarm = (ulong)machine.Clock.TotalCycles + motorDelay;
        bus.Write(0x911C, 0x0A);
        Assert.Equal(stopAlarm, tape.MotorTiming.StopClock);
        machine.Clock.Step();
        bus.Write(0x911C, 0x0A);
        Assert.Equal(stopAlarm, tape.MotorTiming.StopClock);
        bus.Write(0x911C, 0x08);
        Assert.Equal(0UL, tape.MotorTiming.StopClock);
        Assert.Equal(startAlarm, tape.MotorTiming.AlarmClock);
    }

    /// <summary>Performs the unchanged contiguous PrimeDatasettePulseFixture sequence for Vic20_Datasette_Follows_Pcr_Sense_And_Falling_Ca1.</summary>
    /// <param name="tape">The original tape fixture or observation input, passed without conversion or mutation.</param>
    /// <remarks>2026-12-12: FR-RUNTIME-TAPE-002/ac-vic20-pcr-motor-and-ca1. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private void PrimeDatasettePulseFixture(Datasette tape)
    {

        tape.InsertTape(BuildTapImage(version: 0, pulseData: [0x04]));
        tape.MotorEnabled = true;
        tape.MotorTiming = default;
        tape.PlayPressed = true;
    }

    private static byte[] BuildTapImage(byte version, byte[] pulseData)
    {
        var buffer = new byte[20 + pulseData.Length];
        var sig = System.Text.Encoding.ASCII.GetBytes(Signature);
        sig.CopyTo(buffer, 0);
        buffer[12] = version;
        var len = pulseData.Length;
        buffer[16] = (byte)(len & 0xFF);
        buffer[17] = (byte)((len >> 8) & 0xFF);
        buffer[18] = (byte)((len >> 16) & 0xFF);
        buffer[19] = (byte)((len >> 24) & 0xFF);
        pulseData.CopyTo(buffer, 20);
        return buffer;
    }

    private static IMachine? TryBuildC64Machine()
    {
        try
        {
            return MachineTestFactory.CreateC64Machine();
        }
        catch (DirectoryNotFoundException)
        {
            // No C64 ROMs available in this worktree; the binding wire
            // shape is still covered by the unit-level DatasetteCia1FlagTests
            // suite. The full-build integration assertions only run when
            // ROMs are present.
            return null;
        }
    }

    /// <summary>
    /// FR/TR: FR-TAPE + FR-CIA (BACKFILL-TAPE builder integration).
    /// Use case: A C64 profile that declares TapePortConnected (the
    /// default "c64" breadbox) must end up with the Datasette AND the
    /// DatasetteCia1FlagBinding registered in the device set, so that
    /// the built machine has a complete pulse-to-FLAG path on every
    /// host phi2 cycle.
    /// Acceptance: After building a default C64 machine, the device
    /// registry contains exactly one ITapeDevice (the Datasette) and
    /// exactly one DatasetteCia1FlagBinding.
    /// </summary>
    [Fact]
    public void DefaultC64Build_RegistersDatasetteAndCia1FlagBinding()
    {
        var machine = TryBuildC64Machine();
        Assert.SkipWhen(machine is null, "C64 ROM set is not available in this environment; integration assertions require BASIC/KERNAL/character ROMs.");

        machine.Devices.All.OfType<ITapeDevice>().Should().HaveCount(1,
            "C64 with TapePortConnected exposes a Datasette");
        machine.Devices.All.OfType<DatasetteCia1FlagBinding>().Should().HaveCount(1,
            "the builder must instantiate the Datasette to CIA1 FLAG binding alongside the Datasette");
    }

    /// <summary>
    /// FR/TR: FR-TAPE + FR-CIA (BACKFILL-TAPE builder integration).
    /// Use case: With a tape inserted, motor on, and play pressed, the
    /// system clock ticking the binding must deliver each tape pulse
    /// through to CIA1's FLAG latch (ICR bit 4) without any extra
    /// caller-side plumbing.
    /// Acceptance: After loading a TAP image with a 4*8=32-cycle first
    /// pulse and stepping the C64 clock for at least 32 cycles, CIA1
    /// ICR reports bit 4 set.
    /// </summary>
    [Fact]
    public void BuiltC64_WithTape_DeliversPulseToCia1Flag()
    {
        var machine = TryBuildC64Machine();
        Assert.SkipWhen(machine is null, "C64 ROM set is not available in this environment; integration assertions require BASIC/KERNAL/character ROMs.");
        var datasette = machine.Devices.All.OfType<Datasette>().Single();
        var cia1 = machine.Devices.GetByRole(DeviceRole.Cia1) as Mos6526
            ?? throw new InvalidOperationException("Built C64 did not expose CIA1.");

        // Single 32-cycle pulse (4 * 8 = 32 cycles).
        datasette.InsertTape(BuildTapImage(version: 0, pulseData: new byte[] { 0x04 }));
        datasette.MotorEnabled = true;
        datasette.PlayPressed = true;

        // Step the clock long enough for the binding to consume the pulse.
        // The binding is Phi2 + divisor 1 so each Step() fires one binding tick.
        machine.Clock.Step(64);

        var icr = cia1.Read(0xDC0D);
        (icr & 0x10).Should().Be(0x10,
            "with motor+play and a tape inserted, the binding ticked by the system clock latches CIA1 FLAG");
    }

    /// <summary>
    /// FR/TR: FR-TAPE + FR-CIA (BACKFILL-TAPE builder integration).
    /// Use case: When no tape is inserted into the built machine, the
    /// system clock can still tick the binding indefinitely without
    /// ever asserting CIA1 FLAG. This isolates the tape path so non
    /// tape software is never disturbed.
    /// Acceptance: After 10_000 Step()s with no tape inserted, CIA1
    /// ICR bit 4 stays clear.
    /// </summary>
    [Fact]
    public void BuiltC64_WithoutTape_NeverLatchesCia1Flag()
    {
        var machine = TryBuildC64Machine();
        Assert.SkipWhen(machine is null, "C64 ROM set is not available in this environment; integration assertions require BASIC/KERNAL/character ROMs.");
        var datasette = machine.Devices.All.OfType<Datasette>().Single();
        var cia1 = machine.Devices.GetByRole(DeviceRole.Cia1) as Mos6526
            ?? throw new InvalidOperationException("Built C64 did not expose CIA1.");

        // No tape inserted; even with motor/play asserted the gate inside
        // Datasette.TryReadNextPulse returns false so no pulses flow.
        datasette.MotorEnabled = true;
        datasette.PlayPressed = true;

        machine.Clock.Step(10_000);

        var icr = cia1.Read(0xDC0D);
        (icr & 0x10).Should().Be(0x00,
            "without a tape, no pulses are produced so CIA1 FLAG never latches");
    }
}
