using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core.Wiring;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Verify the paused C64 TAP export.</summary>
/// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-tape-boundary). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NativeTapeSnapshotTests
{
    private static readonly ViceSnapshotManifest ActiveRules = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
            new("TAPEPORT", true, [new(1, 0, 0)]), new("DATASETTE", true, [new(1, 5, 5)]),
            new("TAPE", true, [new(1, 0, 0)]), new("TAPIMAGE", true, [new(1, 0, 0)])]);
    private const string FixtureHash = "AE69BA8FE182E711484440818012E9817102FAA2E87C30BFB8F53378D2DD10E8";
    private const string V0FixtureHash = "A6B66DEF9F81B621248D411B3B25098941280196A8A5B0DAFA7EAAC7852ABE71";
    private const string LongGapFixtureHash = "9B85F40E6AB8B621B69B518FD8DC21FF17155DADE8978FEAF7380E37CCCE573F";

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-long-gap. Select the stock cassette recording being compared.</summary>
    private enum PlayScenario { Ordinary, V0ZeroGap, V1LongGap }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Observable fields after VICE attaches the image.</summary>
    private sealed record Tape(int Mode, bool Motor, bool AlarmPending, ulong AlarmClock, ulong MotorStopClock,
        ulong LastWriteClock, ulong PendingGap, ulong ElapsedGap, int Direction, int Position, string ImageHex);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Observe two exports and an independent lease.</summary>
    private sealed record Observation(ulong InitialClock, Tape? First, Tape? Second, ulong FinalClock, Tape? Absent);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-play-apply. CIA1 and tape state sampled at native CPU boundaries.</summary>
    private sealed record PlayCheckpoint(long Clock, byte CiaFlags, int Position, long NextAlarm);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-play-apply. Observe the board before and after native alarm delivery.</summary>
    private sealed record PlayResume(string ImageHex, PlayCheckpoint Before, PlayCheckpoint After,
        bool OldTapeRemains, bool OldFluxPending);

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order and TEST-SNP-002. Capture the installed tape before input restoration.</summary>
    private sealed record TapeStage(bool Attached, bool Playing, bool Motor, int Position, long? Alarm, string ImageHex);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-sense. Sample processor-port bit 4 as input and output.</summary>
    private sealed record Sense(byte Loaded, byte AfterPlay, byte DrivenHigh, byte DrivenLow);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-zero-gap. Observe the zero byte and the next independent pulse.</summary>
    private sealed record ZeroGap(PlayCheckpoint Zero, PlayCheckpoint Following);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-long-gap. Observe chunking without false FLAG edges.</summary>
    private sealed record LongGap(PlayCheckpoint Start, PlayCheckpoint Intermediate, PlayCheckpoint End);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-standalone-clock-rollback. Capture the exact rollback clock and alarm.</summary>
    private sealed record LongGapRollback(long Clock, int RemainingGap, long NextAlarm, ulong Generation);

    // Pinned VICE resaved the restored boundary at the same MAINCPU clock.
    // Image attachment retains PLAY and the scheduled alarm but clears the old gap and write bookkeeping.
    private static readonly Tape StockReload = new(1, true, true, 32404, 0, 0, 0, 0, 0, 1,
        "4336342D544150452D5241570100000008000000302000F401004028");

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Require both exports to match the stock reload.</summary>
    private static void AssertExport(Observation actual)
    {
        Assert.Equal(32211UL, actual.InitialClock);
        Assert.Equal(StockReload, actual.First);
        Assert.Equal(StockReload, actual.Second);
        Assert.Equal(actual.InitialClock, actual.FinalClock);
        Assert.Null(actual.Absent);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-play-apply. Verify the stock DC0D clear and tape alarm observations.</summary>
    private static void AssertPlayResume(PlayResume actual)
    {
        Assert.Equal(StockReload.ImageHex, actual.ImageHex);
        Assert.Equal(new PlayCheckpoint(32401, 0x00, 1, 32404), actual.Before);
        Assert.Equal(new PlayCheckpoint(32404, 0x10, 2, 32660), actual.After);
        Assert.False(actual.OldTapeRemains);
        Assert.False(actual.OldFluxPending);
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order and TEST-SNP-002. Require the stock image, controls and alarm at both boundaries.</summary>
    private static void AssertTapeStage(TapeStage? tapePort, TapeStage? keyboard)
    {
        var expected = new TapeStage(true, true, StockReload.Motor, StockReload.Position, (long)StockReload.AlarmClock, StockReload.ImageHex);
        Assert.Equal(expected, tapePort);
        Assert.Equal(expected, keyboard);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-sense. Verify the independent input and the guest latch.</summary>
    private static void AssertSense(Sense actual) => Assert.Equal(new Sense(0x10, 0, 0x10, 0), actual);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-zero-gap. Use the stock restored delay and cursor deltas.</summary>
    private static void AssertZeroGap(ZeroGap actual)
    {
        Assert.Equal(new PlayCheckpoint(32404, 0x10, 2, 35104), actual.Zero);
        Assert.Equal(new PlayCheckpoint(35104, 0x10, 3, 35360), actual.Following);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-long-gap. Compare the stock wake-up and flux checkpoints.</summary>
    private static void AssertLongGap(LongGap actual)
    {
        Assert.Equal(new PlayCheckpoint(32404, 0x10, 5, 132404), actual.Start);
        Assert.Equal(new PlayCheckpoint(132406, 0x00, 5, 152404), actual.Intermediate);
        Assert.Equal(new PlayCheckpoint(152404, 0x10, 6, 152660), actual.End);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-standalone-clock-rollback. Require saved clock and scheduler position together.</summary>
    private static void AssertLongGapRollback(LongGapRollback actual) =>
        Assert.Equal(new LongGapRollback(32404, 20_000, 132404, 1), actual);

    /// <summary>
    /// Use case: MockV1 Standalone Rollback Rejects Clock And Alarm Drift.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-standalone-clock-rollback. Reject partial or uncommitted clock recovery.
    /// </summary>
    [Fact]
    public void MockV1StandaloneRollbackRejectsClockAndAlarmDrift()
    {
        var expected = new LongGapRollback(32404, 20_000, 132404, 1);
        AssertLongGapRollback(expected);
        Assert.Throws<EqualException>(() => AssertLongGapRollback(expected with { Clock = 152404 }));
        Assert.Throws<EqualException>(() => AssertLongGapRollback(expected with { RemainingGap = 0 }));
        Assert.Throws<EqualException>(() => AssertLongGapRollback(expected with { NextAlarm = 132405 }));
        Assert.Throws<EqualException>(() => AssertLongGapRollback(expected with { Generation = 2 }));
    }

    /// <summary>
    /// Use case: MockV1 Long Gap Keeps Intermediate Alarm Silent.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-long-gap. Reject skipped chunks, duplicate flux and clock drift.
    /// </summary>
    [Fact]
    public void MockV1LongGapKeepsIntermediateAlarmSilent()
    {
        var start = new PlayCheckpoint(32404, 0x10, 5, 132404);
        var intermediate = new PlayCheckpoint(132406, 0, 5, 152404);
        var end = new PlayCheckpoint(152404, 0x10, 6, 152660);
        var expected = new LongGap(start, intermediate, end);
        AssertLongGap(expected);
        foreach (var wrong in new[]
        {
            expected with { Start = start with { NextAlarm = 152404 } },
            expected with { Intermediate = intermediate with { CiaFlags = 0x10 } },
            expected with { Intermediate = intermediate with { Position = 6 } },
            expected with { Intermediate = intermediate with { NextAlarm = 152406 } },
            expected with { End = end with { CiaFlags = 0 } },
            expected with { End = end with { Position = 5 } }
        })
            Assert.Throws<EqualException>(() => AssertLongGap(wrong));
    }

    /// <summary>
    /// Use case: MockV0 Zero Gap Uses The Saved Delay And One Byte.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-zero-gap. Reject the default delay and an invented v0 extension.
    /// </summary>
    [Fact]
    public void MockV0ZeroGapUsesTheSavedDelayAndOneByte()
    {
        var first = new PlayCheckpoint(32404, 0x10, 2, 35104);
        var following = new PlayCheckpoint(35104, 0x10, 3, 35360);
        var expected = new ZeroGap(first, following);
        AssertZeroGap(expected);
        Assert.Throws<EqualException>(() => AssertZeroGap(expected with { Zero = first with { NextAlarm = 34904 } }));
        Assert.Throws<EqualException>(() => AssertZeroGap(expected with { Zero = first with { Position = 5 } }));
        Assert.Throws<EqualException>(() => AssertZeroGap(expected with { Following = following with { CiaFlags = 0 } }));
        Assert.Throws<EqualException>(() => AssertZeroGap(expected with { Following = following with { Position = 2 } }));
        Assert.Throws<EqualException>(() => AssertZeroGap(expected with { Following = following with { NextAlarm = 35104 } }));
    }

    /// <summary>
    /// Use case: Mock loaded sense rejects transport and output aliases.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-sense. Detect SENSE incorrectly following the saved PLAY bit or blocking a guest output.
    /// </summary>
    [Fact]
    public void Mock_loaded_sense_rejects_transport_and_output_aliases()
    {
        var native = new Sense(0x10, 0, 0x10, 0);
        AssertSense(native);
        Assert.Throws<EqualException>(() => AssertSense(native with { Loaded = 0 }));
        Assert.Throws<EqualException>(() => AssertSense(native with { AfterPlay = 0x10 }));
        Assert.Throws<EqualException>(() => AssertSense(native with { DrivenHigh = 0 }));
        Assert.Throws<EqualException>(() => AssertSense(native with { DrivenLow = 0x10 }));
    }

    /// <summary>
    /// Use case: Mock registered play rejects wrong flux and cursor.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-play-apply. Catch missed, early, shifted and duplicate flux delivery.
    /// </summary>
    /// <remarks>2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order, TEST-SNP-002. Reject delayed tape selection, image, playback and alarms at the stage boundary.</remarks>
    [Fact]
    public void Mock_registered_play_rejects_wrong_flux_and_cursor()
    {
        var before = new PlayCheckpoint(32401, 0, 1, 32404);
        var after = new PlayCheckpoint(32404, 0x10, 2, 32660);
        var resumed = new PlayResume(StockReload.ImageHex, before, after, false, false);
        AssertPlayResume(resumed);
        foreach (var wrong in new[]
        {
            resumed with { ImageHex = string.Empty },
            resumed with { Before = before with { Clock = 32402 } },
            resumed with { Before = before with { CiaFlags = 0x10 } },
            resumed with { Before = before with { Position = 2 } },
            resumed with { Before = before with { NextAlarm = 32405 } },
            resumed with { After = after with { Clock = 32405 } },
            resumed with { After = after with { CiaFlags = 0 } },
            resumed with { After = after with { Position = 1 } },
            resumed with { After = after with { Position = 3 } },
            resumed with { After = after with { NextAlarm = 32661 } },
            resumed with { OldTapeRemains = true },
            resumed with { OldFluxPending = true }
        })
            Assert.ThrowsAny<XunitException>(() => AssertPlayResume(wrong));

        var stage = new TapeStage(true, true, true, 1, 32404, StockReload.ImageHex);
        AssertTapeStage(stage, stage);
        foreach (var delayed in new[] { stage with { Attached = false }, stage with { Playing = false },
            stage with { Motor = false }, stage with { Position = 0 }, stage with { Alarm = null }, stage with { ImageHex = "" } })
            Assert.Throws<EqualException>(() => AssertTapeStage(delayed, stage));
    }

    /// <summary>
    /// Use case: Mock cassette export rejects changed boundary.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Reject stale file state, cursor movement, and lease leakage.
    /// </summary>
    [Fact]
    public void Mock_cassette_export_rejects_changed_boundary()
    {
        var loaded = new Observation(32211, StockReload, StockReload, 32211, null);
        AssertExport(loaded);
        foreach (var wrong in new Tape?[]
        {
            null,
            StockReload with { Mode = 0 },
            StockReload with { Motor = false },
            StockReload with { AlarmPending = false },
            StockReload with { AlarmClock = 193 },
            StockReload with { MotorStopClock = 32404 },
            StockReload with { LastWriteClock = 20 },
            StockReload with { PendingGap = 1 },
            StockReload with { ElapsedGap = 384 },
            StockReload with { Direction = 1 },
            StockReload with { Position = 0 },
            StockReload with { ImageHex = StockReload.ImageHex[..^2] },
            StockReload with { ImageHex = StockReload.ImageHex[..^2] + "20" }
        })
            Assert.ThrowsAny<XunitException>(() => AssertExport(loaded with { First = wrong }));

        Assert.ThrowsAny<XunitException>(() => AssertExport(loaded with { InitialClock = 32210 }));
        Assert.ThrowsAny<XunitException>(() => AssertExport(loaded with { FinalClock = 32212 }));
        Assert.ThrowsAny<XunitException>(() => AssertExport(loaded with { Second = StockReload with { Position = 2 } }));
        Assert.ThrowsAny<XunitException>(() => AssertExport(loaded with { Absent = StockReload }));
    }

    /// <summary>
    /// Use case: Native resume exports the loaded cassette.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Test the same contract with the stock reader and ABI.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_resume_exports_the_loaded_cassette()
    {
        string path = GetFixturePath();
        var cancellation = TestContext.Current.CancellationToken;
        byte[] original = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal(FixtureHash, Convert.ToHexString(SHA256.HashData(original)));
        var factory = new ViceNativeFactory();
        var reader = new C64ViceSnapshotReader(factory, new ViceVsfEnvelopeValidator());
        var prepared = reader.Prepare(original, ActiveRules);
        Assert.Equal(FixtureHash, Convert.ToHexString(SHA256.HashData(prepared.Bytes.AsSpan())));

        ulong initialClock;
        ulong finalClock;
        C64NativeTapeContinuation? first;
        C64NativeTapeContinuation? second;
        await using (var lease = await factory.AcquireAsync(ViceMachineKind.C64Sc, ViceMachineModel.C64CPal,
            TimeSpan.FromSeconds(10), cancellation))
        {
            var runtime = Assert.IsAssignableFrom<IC64NativeSnapshotRuntime>(lease.Native);
            runtime.PrepareSnapshot(prepared.ViciiModel, prepared.DriveNoneMask);
            Assert.Equal(0, lease.Native.ReadSnapshot(path));
            initialClock = lease.Native.GetCpuPipelineState().Clk;
            first = C64ViceSnapshotStateBridge.CaptureReadyContinuation(lease.Native).Continuation!.Tape;
            second = runtime.ReadSnapshotDevices().Tape;
            finalClock = lease.Native.GetCpuPipelineState().Clk;
        }

        var absent = await ReadReadyWithoutTapeAsync(reader, cancellation);
        AssertExport(new Observation(initialClock, Observe(first), Observe(second), finalClock,
            Observe(absent.Continuation!.Tape)));
        Assert.Equal(FixtureHash, Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path, cancellation))));
    }

    /// <summary>
    /// Use case: Native resume drives the restored play alarm.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-play-apply. Run the same 6510 input and clock sequence as VICE.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public Task Native_resume_drives_the_restored_play_alarm() =>
        RunRegisteredPlayAsync(GetFixturePath(), FixtureHash, PlayScenario.Ordinary);

    /// <summary>
    /// Use case: Native resume uses the saved v0 zero gap.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-zero-gap. Run both live alarms with the saved resource.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public Task Native_resume_uses_the_saved_v0_zero_gap()
    {
        string path = Environment.GetEnvironmentVariable("VICESHARP_C64_TAPE_V0_VSF")
            ?? throw new InvalidOperationException("Set VICESHARP_C64_TAPE_V0_VSF to the pinned custom v0 delay fixture.");
        return RunRegisteredPlayAsync(path, V0FixtureHash, PlayScenario.V0ZeroGap);
    }

    /// <summary>
    /// Use case: Native resume preserves long gap alarm chunks.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-long-gap. Exercise wake-ups through the real registered board.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public Task Native_resume_preserves_long_gap_alarm_chunks()
    {
        string path = Environment.GetEnvironmentVariable("VICESHARP_C64_TAPE_LONG_GAP_VSF")
            ?? throw new InvalidOperationException("Set VICESHARP_C64_TAPE_LONG_GAP_VSF to the pinned long-gap fixture.");
        return RunRegisteredPlayAsync(path, LongGapFixtureHash, PlayScenario.V1LongGap);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-play-apply, ac-c64-native-tape-zero-gap and ac-c64-native-tape-long-gap. Drive the common stock replay program.</summary>
    /// <param name="path">The existing path input.</param>
    /// <param name="expectedHash">The existing expectedHash input.</param>
    /// <param name="scenario">The existing scenario input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-tape-play-apply, ac-c64-native-tape-zero-gap, ac-c64-native-tape-long-gap). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static async Task RunRegisteredPlayAsync(string path, string expectedHash, PlayScenario scenario)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        byte[] original = await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true);
        Assert.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(original)));
        var active = await reader.ReadReadyAsync(reader.Prepare(original, ActiveRules), ViceMachineModel.C64CPal, cancellation).ConfigureAwait(true);
        var absent = await ReadReadyWithoutTapeAsync(reader, cancellation).ConfigureAwait(true);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard();
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var tape = Assert.Single(board.Devices.GetAll<Datasette>());
        var flagWire = Assert.Single(board.Devices.GetAll<DatasetteCia1FlagBinding>());
        var session = new EmulatorRuntimeSession("c64-native-tape", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        Commit(active);
        Assert.Equal(32211, clock.TotalCycles);
        var (before, after) = BanachObserveTapeClearRead(board, clock, Sample);

        if (scenario == PlayScenario.V0ZeroGap)
        {
            Assert.Equal(new PlayCheckpoint(32401, 0x00, 1, 32404), before);
            clock.Step(2700);
            AssertZeroGap(new ZeroGap(after, Sample()));
            return;
        }

        if (scenario == PlayScenario.V1LongGap)
        { BanachVerifyLongGapRollback(before, flagWire, transaction, session, board, cancellation, ReadLongGap, clock); return; }

        string image = Convert.ToHexString(tape.CopyImage() ?? []);

        Commit(absent);
        AssertPlayResume(new PlayResume(image, before, after, tape.HasTape, flagWire.CapturePulse().HavePendingPulse));
        Assert.Equal(2UL, session.SnapshotMutationGeneration);

        void Commit(C64ViceSnapshotStateBridge.State state) =>
            transaction.Commit(transaction.Begin(session), () => new C64NativeSnapshotRollback(board).Restore,
                () => C64ViceSnapshotStateBridge.Apply(board, state), cancellation);

        LongGap ReadLongGap()
        {
            clock.Step(100_002);
            var intermediate = Sample();
            clock.Step(19_998);
            return new LongGap(after, intermediate, Sample());
        }

        PlayCheckpoint Sample()
        {
            var pending = flagWire.CapturePulse();
            // Pinned monitor used sidefx on and read the actual $DC0D register
            // at each boundary. It advances due CIA acknowledgement stages.
            return new PlayCheckpoint(clock.TotalCycles, board.Bus.Read(0xdc0d), tape.PulseOffset,
                pending.HavePendingPulse ? clock.TotalCycles + pending.CyclesUntilNextPulse : -1);
        }
    }

    /// <summary>
    /// Use case: Native resume preserves cassette sense.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-sense. Verify loaded SENSE and subsequent CPU-visible control.
    /// </summary>
    /// <remarks>2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order, TEST-SNP-002. Observe the stock tape image and active alarm before keyboard restore.</remarks>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_resume_preserves_cassette_sense()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        byte[] original = await File.ReadAllBytesAsync(GetFixturePath(), cancellation);
        Assert.Equal(FixtureHash, Convert.ToHexString(SHA256.HashData(original)));
        var active = await reader.ReadReadyAsync(reader.Prepare(original, ActiveRules), ViceMachineModel.C64CPal, cancellation);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard();
        var tape = Assert.Single(board.Devices.GetAll<Datasette>());
        ApplyWithTapeStageReadout(board, tape, active);
        Assert.True(tape.PlayPressed);
        byte loaded = ReadBit();
        var rollback = new C64NativeSnapshotRollback(board);

        tape.PlayPressed = false;
        tape.PlayPressed = true;
        byte afterPlay = ReadBit();
        board.Bus.Write(0x0000, 0x3f); // Bit 4 switches to output while the tape drives SENSE low.
        byte drivenHigh = ReadBit();
        board.Bus.Write(0x0001, 0x07);
        byte drivenLow = ReadBit();
        AssertSense(new Sense(loaded, afterPlay, drivenHigh, drivenLow));
        rollback.Restore();
        Assert.Equal(loaded, ReadBit());

        byte ReadBit() => (byte)(board.Bus.Read(0x0001) & 0x10);
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order and TEST-SNP-002. Sample restored transport state before the CPU resumes.</summary>
    private static void ApplyWithTapeStageReadout(IMachine board, Datasette tape, C64ViceSnapshotStateBridge.State state)
    {
        var flag = Assert.Single(board.Devices.GetAll<DatasetteCia1FlagBinding>());
        Assert.False(tape.HasTape);
        TapeStage? tapePort = null;
        TapeStage? keyboard = null;
        C64ViceSnapshotStateBridge.Apply(board, state, onModuleApplied: Observe);
        AssertTapeStage(tapePort, keyboard);

        void Observe(string stage)
        {
            if (string.Equals(stage, "TAPEPORT", StringComparison.Ordinal))
                tapePort = ReadStage();
            if (string.Equals(stage, "KEYBOARD", StringComparison.Ordinal))
                keyboard = ReadStage();
        }

        TapeStage ReadStage()
        {
            var pulse = flag.CapturePulse();
            long? alarm = pulse.HavePendingPulse ? board.Clock.TotalCycles + pulse.CyclesUntilNextPulse : null;
            return new TapeStage(tape.IsAttached, tape.PlayPressed, tape.MotorEnabled, tape.PulseOffset, alarm,
                Convert.ToHexString(tape.CopyImage() ?? []));
        }
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Locate the pinned fixture supplied to the integration target.</summary>
    private static string GetFixturePath() => Environment.GetEnvironmentVariable("VICESHARP_C64_TAPE_VSF")
        ?? throw new InvalidOperationException("Set VICESHARP_C64_TAPE_VSF to the pinned active cassette fixture.");

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Load the pinned READY boundary without the old tape.</summary>
    /// <param name="reader">The existing reader input.</param>
    /// <param name="cancellation">The existing cancellation input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-tape-boundary). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static async Task<C64ViceSnapshotStateBridge.State> ReadReadyWithoutTapeAsync(
        C64ViceSnapshotReader reader, CancellationToken cancellation)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf");
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 2, 4)]), new("VIC-II", true, [new(1, 3, 3)])]);
        var input = reader.Prepare(await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true), rules);
        return await reader.ReadReadyAsync(input, ViceMachineModel.C64CPal, cancellation).ConfigureAwait(true);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Project the live result into the mock-tested contract.</summary>
    private static Tape? Observe(C64NativeTapeContinuation? tape) => tape is null ? null : new Tape(
        tape.Mode, tape.Motor, tape.AlarmPending, tape.AlarmClock, tape.MotorStopClock, tape.LastWriteClock,
        tape.PendingGap, tape.ElapsedGap, tape.Direction, tape.Position, Convert.ToHexString(tape.Image.AsSpan()));

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="before">The existing before input.</param>
    /// <param name="flagWire">The existing flagWire input.</param>
    /// <param name="transaction">The existing transaction input.</param>
    /// <param name="session">The existing session input.</param>
    /// <param name="board">The existing board input.</param>
    /// <param name="cancellation">The existing cancellation input.</param>
    /// <param name="ReadLongGap">The existing ReadLongGap input.</param>
    /// <param name="clock">The existing clock input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-tape-boundary, ac-c64-native-tape-play-apply, ac-c64-native-tape-sense, ac-c64-native-tape-zero-gap, ac-c64-native-tape-long-gap, ac-c64-standalone-clock-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachVerifyLongGapRollback(PlayCheckpoint before, DatasetteCia1FlagBinding flagWire, NativeSnapshotRestoreTransaction transaction, EmulatorRuntimeSession session, IMachine board, CancellationToken cancellation, Func<LongGap> ReadLongGap, SystemClock clock) {

            Assert.Equal(new PlayCheckpoint(32401, 0x00, 1, 32404), before);
            Assert.Equal(20_000, flagWire.CapturePulse().RemainingGapCycles);
            LongGap? firstPass = null;
            var starting = transaction.Begin(session);
            var error = Assert.Throws<ViceSnapshotCompatibilityException>(() => transaction.Commit(starting,
                () => new C64NativeSnapshotRollback(board).Restore,
                () =>
                {
                    firstPass = ReadLongGap();
                    throw new InvalidOperationException("Inject a failure after advancing the standalone C64.");
                }, cancellation));
            Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, error.Code);
            AssertLongGap(Assert.IsType<LongGap>(firstPass));
            var restored = flagWire.CapturePulse();
            AssertLongGapRollback(new LongGapRollback(clock.TotalCycles, restored.RemainingGapCycles,
                restored.HavePendingPulse ? clock.TotalCycles + restored.CyclesUntilNextPulse : -1,
                session.SnapshotMutationGeneration));
            AssertLongGap(ReadLongGap());
            return;
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="board">The existing board input.</param>
    /// <param name="clock">The existing clock input.</param>
    /// <param name="Sample">The existing Sample input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-tape-boundary, ac-c64-native-tape-play-apply, ac-c64-native-tape-sense, ac-c64-native-tape-zero-gap, ac-c64-native-tape-long-gap, ac-c64-standalone-clock-rollback). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static (PlayCheckpoint before, PlayCheckpoint after) BanachObserveTapeClearRead(IMachine board, SystemClock clock, Func<PlayCheckpoint> Sample) {

        byte[] program = [0xad, 0x0d, 0xdc, 0x4c, 0x0f, 0x08]; // LDA $DC0D; JMP $080F
        program.CopyTo(Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam)).Span[0x080c..]);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        Assert.Equal(0x080c, cpu.PC);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var transfers = new List<Mos6502.BusCycleTransfer>();
        execution.TransferObserver = transfers.Add;
        clock.Step(32401 - clock.TotalCycles);
        var before = Sample();
        clock.Step(3);
        var after = Sample();
        execution.TransferObserver = null;
        var icrReads = transfers.Where(x => x.Address == 0xdc0d).ToArray();
        Assert.True(icrReads.Length == 1 && icrReads[0].Data == 0x10,
            $"Expected one ICR clear read with $10. First transfers: {string.Join(", ", transfers.Take(8))}. ICR reads: {string.Join(", ", icrReads.AsEnumerable())}.");

        return (before, after);
    }
}
