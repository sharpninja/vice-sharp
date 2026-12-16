using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cia;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cia.Mos6526.TimerPipeline;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-04, TEST-SNP-002/ac-01, and
/// FR-CIA-001/ac-timer-b-clock-and-cascade-pipeline. Define the mock gate for the
/// CIA1 and CIA2 register and timer projections and the first running one-shot gate.
/// </summary>
/// <remarks>
/// Independent fixtures follow pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075,
/// core/ciacore.c:2253-2270 and 2389-2421, core/ciatimer.c:132-159 and 210-243,
/// and core/ciatimer.h:255-339 and 392-402. The future bound cases supply readouts from
/// the same detached input at CIA1/CIA2 completion and after one real board clock.
/// </remarks>
public sealed class C64NativeCiaMandatoryStateTests
{
    private const long SavedClock = 203;

    private sealed record SavedCia(NativeCiaState Registers, ushort TimerAWord, ushort TimerBWord);

    private sealed record PortLatches(byte Pra, byte Prb, byte Ddra, byte Ddrb);
    private sealed record Controls(byte Cra, byte Crb, byte IrqMask);
    private sealed record TimerReadout(ushort Counter, ushort Latch, bool Running, Mos6526.TimerPipeline Pipeline);
    private sealed record CiaReadout(string Stage, PortLatches Ports, Controls Controls, TimerReadout A, TimerReadout B);
    private sealed record TimerGate(long Clock, byte Crb, TimerReadout TimerB, long? NextUnderflow);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-04 and TEST-SNP-002/ac-01.
    /// Use case: Compare both saved CIA register banks and all four timer projections at their respective apply stages.
    /// Acceptance: Accept exact independently scripted readouts and reject independent changes to each latch,
    /// direction, control and timer observation, or an omitted or misordered CIA stage.
    /// </summary>
    /// <param name="loadPrimed">True for a saved LOAD1 stage, false for a saved force-load strobe.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mock_matches_both_CIA_register_banks_and_timer_projections(bool loadPrimed)
    {
        var savedCia1 = CreateSavedCia1(loadPrimed);
        var savedCia2 = CreateSavedCia2();
        var first = new CiaReadout("CIA1", new(165, 90, 60, 195), new(5, 9, 5),
            new(4660, 17767, true, loadPrimed ? Count2 | Load1 : ForceLoad),
            new(3, 3, true, Count2 | Count3 | OneShot0 | OneShot));
        var second = new CiaReadout("CIA2", new(150, 105, 15, 240), new(3, 67, 18),
            new(57, 57, true, Count2 | Load), new(6, 11, true, Step));

        AssertApplyReadouts(savedCia1, savedCia2, [first, second]);
        Reject([first]);
        Reject([second, first]);
        Reject([first, first]);

        foreach (var wrong in StaleReadouts(first))
            Reject([wrong, second]);
        foreach (var wrong in StaleReadouts(second))
            Reject([first, wrong]);

        void Reject(CiaReadout[] wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertApplyReadouts(savedCia1, savedCia2, wrong));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-04, TEST-SNP-002/ac-01, and
    /// FR-CIA-001/ac-timer-b-clock-and-cascade-pipeline.
    /// Use case: Restore an already running PHI2 one-shot while Timer B's counter equals its reload latch.
    /// Acceptance: At the saved gate CRB still reads START and the first close decrements once
    /// without changing the latch or the absolute underflow deadline. Reject stopped, stalled, premature
    /// reload, wrong pipeline and early or late timing observations.
    /// </summary>
    [Fact]
    public void Mock_running_Timer_B_one_shot_at_latch_decrements_on_first_close()
    {
        var saved = CreateSavedCia1(loadPrimed: false);
        var loaded = new TimerGate(203, 9, new(3, 3, true, Count2 | Count3 | OneShot0 | OneShot), 206);
        var closed = new TimerGate(204, 9, new(2, 3, true, Count2 | Count3 | OneShot0 | OneShot), 206);
        AssertOneShotReadouts(saved, loaded, closed);

        Reject(loaded with { Crb = 8, TimerB = loaded.TimerB with { Running = false }, NextUnderflow = null }, closed);
        Reject(loaded, closed with { Clock = 203 });
        Reject(loaded, closed with { TimerB = closed.TimerB with { Counter = 3 } });
        Reject(loaded, closed with { TimerB = closed.TimerB with { Latch = 2 } });
        Reject(loaded, closed with { TimerB = closed.TimerB with { Pipeline = closed.TimerB.Pipeline | Load } });
        Reject(loaded, closed with { Crb = 8, TimerB = closed.TimerB with { Running = false } });
        Reject(loaded, closed with { NextUnderflow = null });
        Reject(loaded, closed with { NextUnderflow = 205 });
        Reject(loaded, closed with { NextUnderflow = 207 });

        void Reject(TimerGate atLoad, TimerGate first) =>
            Assert.ThrowsAny<XunitException>(() => AssertOneShotReadouts(saved, atLoad, first));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-04 and /ac-c64-native-cia-timer-live-start,
    /// TEST-SNP-002/ac-01. Bind the two saved load stages to the production C64 snapshot bridge.
    /// Use case: Restore the independently specified CIA1 and CIA2 banks on a real PAL board.
    /// Acceptance: The existing shared assertion matches both live CIA captures at their apply callbacks.
    /// </summary>
    /// <param name="model">The receiving PAL C64 profile.</param>
    /// <param name="loadPrimed">Selects the force-load strobe or its primed LOAD1 state.</param>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [InlineData("c64", false)]
    [InlineData("c64c", true)]
    public void Apply_restores_both_CIA_register_banks_and_timer_projections(string model, bool loadPrimed)
    {
        var first = CreateSavedCia1(loadPrimed);
        var second = CreateSavedCia2();
        var board = CreateBoard(model);
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        List<CiaReadout> observed = [];

        C64ViceSnapshotStateBridge.Apply(board, CreateDetachedState(first, second),
            onModuleApplied: stage =>
            {
                if (stage is "CIA1" or "CIA2")
                {
                    Assert.Equal(SavedClock, board.Clock.TotalCycles);
                    observed.Add(CaptureAppliedCia(stage, string.Equals(stage, "CIA1", StringComparison.Ordinal) ? cia1 : cia2));
                }
            });

        AssertApplyReadouts(first, second, [.. observed]);
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-timer-live-start and TEST-SNP-002/ac-01.
    /// Use case: Restore a Timer B PHI2 one-shot with counter equal to latch and distinct native START states.
    /// Acceptance: Both running PAL cases preserve START and decrement once at the first close. The
    /// stopped case reads START clear and keeps its counter and latch through that same close.
    /// </summary>
    /// <param name="model">The receiving PAL C64 profile.</param>
    /// <param name="running">Selects the loaded timer word with START set or clear.</param>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [InlineData("c64", true)]
    [InlineData("c64c", true)]
    [InlineData("c64c", false)]
    public void Apply_preserves_native_Timer_B_live_start_at_the_reload_latch(string model, bool running)
    {
        var first = CreateSavedCia1(loadPrimed: false);
        if (!running)
            first = first with { TimerBWord = 0x1128 };

        var board = CreateBoard(model);
        var cia = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        TimerGate? loaded = null;

        C64ViceSnapshotStateBridge.Apply(board, CreateDetachedState(first, CreateSavedCia2()),
            onModuleApplied: stage =>
            {
                if (string.Equals(stage, "CIA1", StringComparison.Ordinal))
                {
                    Assert.Null(loaded);
                    loaded = CaptureTimerBGate(board.Clock.TotalCycles, cia);
                }
            });

        var savedGate = Assert.IsType<TimerGate>(loaded);
        Assert.Equal(SavedClock, board.Clock.TotalCycles);
        board.Clock.Step();
        var firstClose = CaptureTimerBGate(board.Clock.TotalCycles, cia);

        if (running)
            AssertOneShotReadouts(first, savedGate, firstClose);
        else
            AssertStoppedOneShotReadouts(savedGate, firstClose);
    }

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-01. Construct the real source-clock PAL restore receiver.
    /// </summary>
    private static IMachine CreateBoard(string model)
    {
        var profile = C64MachineProfiles.Resolve(model);
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        return MachineTestFactory.CreateC64Machine(new C64Descriptor(profile with
        {
            CoreDefinition = core with { UseStagedCpu = true, UsePackedInstructionFetch = false, StartupRandomSeed = 1 }
        }));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-timer-live-start. Supply the
    /// pinned, independently scripted CIA fields at the bridge's detached-state boundary.
    /// Project register START exactly as snapshot-runtime.c:1251-1252 does, while passing
    /// the original timer words separately for the bridge to install.
    /// </summary>
    private static C64ViceSnapshotStateBridge.State CreateDetachedState(SavedCia first, SavedCia second)
    {
        var display = ImmutableArray.Create(new byte[40]);
        var video = new C64NativeVicContinuation(4, 17, false, false, true, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            display, display);
        var devices = new C64NativeSnapshotDevices(video,
            [(ulong)SavedClock, (ulong)SavedClock, (ulong)SavedClock, (ulong)SavedClock],
            [first.TimerAWord, first.TimerBWord, second.TimerAWord, second.TimerBWord],
            0, 0, ImmutableArray.Create(new byte[1024]));
        var cpu = new MachineState { PC = 0x8000, P = 0x24, S = 0xFD, Cycle = SavedClock };
        var pipeline = new NativeCpuPipelineState
        {
            Clk = (ulong)SavedClock, PportDir = 0x2F, PportData = 0x35, IrqClk = ulong.MaxValue, NmiClk = ulong.MaxValue
        };
        var ram = new byte[65536];
        ram[0x8000] = 0xEA;
        return new(cpu, pipeline, 4, 17, false, true, ImmutableArray.Create(new byte[64]),
            ProjectLoadedRegisters(first), ProjectLoadedRegisters(second), ImmutableArray.Create(ram), devices);
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-timer-live-start. Keep written
    /// control bits separate from the live START bit supplied by each decoded timer word.
    /// </summary>
    private static NativeCiaState ProjectLoadedRegisters(SavedCia source)
    {
        var saved = source.Registers;
        return new()
        {
            PortA = saved.PortA, PortB = saved.PortB, DdrA = saved.DdrA, DdrB = saved.DdrB,
            TimerA = saved.TimerA, TimerALatch = saved.TimerALatch, TimerB = saved.TimerB, TimerBLatch = saved.TimerBLatch,
            Cra = (byte)((saved.Cra & 0xFE) | (source.TimerAWord & 1)),
            Crb = (byte)((saved.Crb & 0xFE) | (source.TimerBWord & 1)),
            InterruptFlags = saved.InterruptFlags, IrqMask = saved.IrqMask
        };
    }

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-01. Observe the installed registers, pipeline and
    /// separate live run flags without executing a guest read.
    /// </summary>
    private static CiaReadout CaptureAppliedCia(string stage, Mos6526 cia)
    {
        var registers = cia.CaptureSnapshotState();
        var (pipelineA, pipelineB) = cia.CaptureTimerPipeline();
        var (runningA, runningB) = cia.CaptureTimerRunning();
        return new(stage, new(registers.PortA, registers.PortB, registers.DdrA, registers.DdrB),
            new(registers.Cra, registers.Crb, registers.IrqMask),
            new(registers.TimerACounter, registers.TimerALatch, runningA, pipelineA),
            new(registers.TimerBCounter, registers.TimerBLatch, runningB, pipelineB));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-timer-live-start.
    /// Compute the next underflow from the live steady PHI2 pipeline and counter, using
    /// the pinned ciatimer.h steady path. Peek CRB without a guest read or clock advance.
    /// </summary>
    private static TimerGate CaptureTimerBGate(long clock, Mos6526 cia)
    {
        var timer = CaptureAppliedCia("CIA1", cia).B;
        byte crb = cia.Peek(0xDC0F);
        const Mos6526.TimerPipeline steady = Count2 | Count3 | OneShot0 | OneShot;
        long? nextUnderflow = timer.Running && timer.Pipeline == steady && (crb & 0x60) == 0
            ? clock + timer.Counter
            : null;
        return new(clock, crb, timer, nextUnderflow);
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-timer-live-start. The $1128 word
    /// has neither START nor a primed count. The one-shot remains stopped at its latch.
    /// </summary>
    private static void AssertStoppedOneShotReadouts(TimerGate loaded, TimerGate firstClose)
    {
        var expected = new TimerGate(SavedClock, 0x08, new(3, 3, false, OneShot0 | OneShot), null);
        Assert.Equal(expected, loaded);
        Assert.Equal(expected with { Clock = SavedClock + 1 }, firstClose);
    }


    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-04. Supplies detached CIA1 input.
    /// The running B word is $196B. A running timer can have counter=latch after
    /// rewriting the latch to its current count outside LOAD (ciatimer.h:392-419).
    /// </summary>
    private static SavedCia CreateSavedCia1(bool loadPrimed) => new(new NativeCiaState
    {
        PortA = 0xA5, PortB = 0x5A, DdrA = 0x3C, DdrB = 0xC3,
        Cra = 0x05, Crb = 0x09, IrqMask = 0x05,
        TimerA = 0x1234, TimerALatch = 0x4567, TimerB = 0x0003, TimerBLatch = 0x0003
    }, loadPrimed ? (ushort)0x00A3 : (ushort)0x0031, 0x196B);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-04. Supplies detached CIA2 input just
    /// after A reloads and queues a B STEP in Timer A underflow mode.
    /// </summary>
    private static SavedCia CreateSavedCia2() => new(new NativeCiaState
    {
        PortA = 0x96, PortB = 0x69, DdrA = 0x0F, DdrB = 0xF0,
        Cra = 0x03, Crb = 0x43, IrqMask = 0x12,
        TimerA = 0x0039, TimerALatch = 0x0039, TimerB = 0x0006, TimerBLatch = 0x000B
    }, 0x0E23, 0x0005);

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-01. Checks raw latches, directions and controls
    /// before either CIA advances. Expected timer flags are the pinned word projections
    /// for just these four input timers, with START carried separately.
    /// </summary>
    private static void AssertApplyReadouts(SavedCia first, SavedCia second, CiaReadout[] actual)
    {
        CiaReadout[] expected =
        [
            Expected("CIA1", first),
            Expected("CIA2", second)
        ];
        Assert.Equal(expected, actual);

        static CiaReadout Expected(string stage, SavedCia source)
        {
            var registers = source.Registers;
            return new(stage, new(registers.PortA, registers.PortB, registers.DdrA, registers.DdrB),
                new(registers.Cra, registers.Crb, registers.IrqMask),
                ExpectedTimer(source.TimerAWord, registers.TimerA, registers.TimerALatch),
                ExpectedTimer(source.TimerBWord, registers.TimerB, registers.TimerBLatch));
        }
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-04. Enumerates the expected projection
    /// of the fixture words from the pinned ciatimer.h flags.
    /// </summary>
    private static TimerReadout ExpectedTimer(ushort word, ushort counter, ushort latch) =>
        new(counter, latch, Running: true, Pipeline: word switch
        {
            0x0031 => ForceLoad,
            0x00A3 => Count2 | Load1,
            0x196B => Count2 | Count3 | OneShot0 | OneShot,
            0x0E23 => Count2 | Load,
            0x0005 => Step,
            _ => throw new ArgumentOutOfRangeException(nameof(word))
        });

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-01. Reject individual losses masked by
    /// matching neighboring register or timer fields.
    /// </summary>
    private static IEnumerable<CiaReadout> StaleReadouts(CiaReadout sample)
    {
        yield return sample with { Ports = sample.Ports with { Pra = 0 } };
        yield return sample with { Ports = sample.Ports with { Prb = 0 } };
        yield return sample with { Ports = sample.Ports with { Ddra = 0 } };
        yield return sample with { Ports = sample.Ports with { Ddrb = 0 } };
        yield return sample with { Controls = sample.Controls with { Cra = 0 } };
        yield return sample with { Controls = sample.Controls with { Crb = 0 } };
        yield return sample with { Controls = sample.Controls with { IrqMask = 0 } };
        yield return sample with { A = sample.A with { Counter = 0 } };
        yield return sample with { A = sample.A with { Latch = 0 } };
        yield return sample with { A = sample.A with { Running = false } };
        yield return sample with { A = sample.A with { Pipeline = None } };
        yield return sample with { B = sample.B with { Counter = 0 } };
        yield return sample with { B = sample.B with { Latch = 0 } };
        yield return sample with { B = sample.B with { Running = false } };
        yield return sample with { B = sample.B with { Pipeline = None } };
    }

    /// <summary>
    /// 2026-12-16, FR-CIA-001/ac-timer-b-clock-and-cascade-pipeline. The $196B
    /// word already has COUNT3 and START. VICE decrements a positive counter at the
    /// next clock and keeps the steady pipeline until zero (ciatimer.h:264-280,319-339).
    /// From clock 203, three decrements give the absolute underflow at 206.
    /// </summary>
    private static void AssertOneShotReadouts(SavedCia source, TimerGate loaded, TimerGate firstClose)
    {
        const Mos6526.TimerPipeline pipeline = Count2 | Count3 | OneShot0 | OneShot;
        Assert.Equal(new TimerGate(SavedClock, source.Registers.Crb,
            ExpectedTimer(source.TimerBWord, source.Registers.TimerB, source.Registers.TimerBLatch), 206), loaded);
        Assert.Equal(new TimerGate(SavedClock + 1, 0x09, new(0x0002, 0x0003, true, pipeline), 206), firstClose);
    }
}
