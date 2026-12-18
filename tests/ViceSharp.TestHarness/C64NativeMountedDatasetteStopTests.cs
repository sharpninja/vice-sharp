using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core.Wiring;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-mounted-datasette-delayed-stop and TEST-SNP-002.
/// Verify continued playback during a delayed motor stop and the effect of native TAP reattachment.
/// </summary>
/// <remarks>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64NativeMountedDatasetteStopTests
{
    private const string StockTapeHash = "0CB5E13A525D0DC4A599DB2E3493F8830876B4F4A9A7E0CA2A6811850CB11508";

    /// <summary>
    /// 2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. Record the two independent clocks,
    /// pulse cursor and chunk state, and FLAG without mutating the cassette.
    /// </summary>
    private sealed record Checkpoint(long Clock, ushort Pc, bool Running, long StopClock, long? AlarmClock,
        int Cursor, int PendingGap, int ElapsedGap, bool Flag, bool Playing = true, string TapeHash = StockTapeHash);

    /// <summary>
    /// 2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. Compare the motor-off write, early pulse,
    /// nominal deadline and actual cutoff to the exact snapshots on both PAL boards.
    /// </summary>
    private static void AssertUninterrupted(Func<long, Checkpoint> observe, Action acknowledgeFlag)
    {
        Assert.Equal(new(32216, 0x0810, true, 64215, 32404, 1, 0, 0, true), observe(32216));
        acknowledgeFlag();
        Assert.Equal(new(32240, 0x0810, true, 64215, 32404, 1, 0, 0, false), observe(32240));
        Assert.Equal(new(32408, 0x0810, true, 64215, 132404, 5, 20000, 100000, true), observe(32408));
        acknowledgeFlag();
        Assert.Equal(new(64664, 0x0810, true, 64215, 132404, 5, 20000, 100000, false), observe(64664));
        Assert.Equal(new(132401, 0x0810, true, 64215, 132404, 5, 20000, 100000, false), observe(132401));
        Assert.Equal(new(132404, 0x0810, false, 0, null, 5, 20000, 100000, false), observe(132404));
        Assert.Equal(new(132407, 0x0810, false, 0, null, 5, 20000, 100000, false), observe(132407));
        Assert.Equal(new(132440, 0x0810, false, 0, null, 5, 20000, 100000, false), observe(132440));
}
    /// <summary>
    /// 2026-11-27, ac-c64-native-mounted-datasette-delayed-stop. A stock undump of the pending VSF
    /// reattaches the image and clears the stop deadline. The unexpired read alarm still continues PLAY.
    /// </summary>
    private static void AssertUndump(Func<long, Checkpoint> observe)
    {
        Assert.Equal(new(32216, 0x0810, true, 0, 32404, 1, 0, 0, true), observe(32216));
        Assert.Equal(new(140504, 0x0810, true, 0, 152404, 5, 0, 120000, true), observe(140504));
    }

    /// <summary>
    /// Use case: Mock mounted play uses the read alarm as the actual motor stop.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-mounted-datasette-delayed-stop and TEST-SNP-002.
    /// Script the exact continuing path. Reject false FLAG edges, premature cutoff and changes to the staged gap.
    /// </summary>
    [Fact]
    public void Mock_mounted_play_uses_the_read_alarm_as_the_actual_motor_stop()
    {
        var pending = new Checkpoint(32216, 0x0810, true, 64215, 32404, 1, 0, 0, true);
        var beforeRead = pending with { Clock = 32240, Flag = false };
        var read = new Checkpoint(32408, 0x0810, true, 64215, 132404, 5, 20000, 100000, true);
        var afterDeadline = read with { Clock = 64664, Flag = false };
        var beforeCallback = afterDeadline with { Clock = 132401 };
        var stopped = new Checkpoint(132404, 0x0810, false, 0, null, 5, 20000, 100000, false);
        var stock = new Dictionary<long, Checkpoint>
        {
            [32216] = pending,
            [32240] = beforeRead,
            [32408] = read,
            [64664] = afterDeadline,
            [132401] = beforeCallback,
            [132404] = stopped,
            [132407] = stopped with { Clock = 132407 },
            [132440] = stopped with { Clock = 132440 }
        };
        long sampledClock = 0;
        var acknowledgments = new List<long>();
        AssertUninterrupted(clock =>
        {
            sampledClock = clock;
            return stock[clock];
        }, () => acknowledgments.Add(sampledClock));
        Assert.Equal(new long[] { 32216, 32408 }, acknowledgments);

        foreach (var (clock, wrong) in new (long, Checkpoint)[]
        {
            (32216, pending with { Clock = 32215 }),
            (32216, pending with { Pc = 0x080E }),
            (32216, pending with { Running = false }),
            (32216, pending with { StopClock = 0 }),
            (32216, pending with { AlarmClock = 64215 }),
            (32240, beforeRead with { Flag = true }),
            (32408, read with { Flag = false }),
            (32408, read with { Cursor = 1 }),
            (32408, read with { AlarmClock = 64215 }),
            (64664, afterDeadline with { Running = false }),
            (132401, beforeCallback with { PendingGap = 0 }),
            (132404, stopped with { Running = true }),
            (132404, stopped with { StopClock = 64215 }),
            (132404, stopped with { AlarmClock = 132404 }),
            (132404, stopped with { Flag = true }),
            (132404, stopped with { Cursor = 6 }),
            (132404, stopped with { ElapsedGap = 120000 }),
            (132404, stopped with { Playing = false }),
            (132407, stock[132407] with { TapeHash = string.Empty })
        })
        {
            Assert.ThrowsAny<XunitException>(() => AssertUninterrupted(
                sample => sample == clock ? wrong : stock[sample], () => { }));
        }
    }

    /// <summary>
    /// Use case: Mock native tap reattachment clears the stop and continues playback.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-mounted-datasette-delayed-stop and TEST-SNP-002.
    /// Script the stock mount-on-undump path. Reject retention of the old stop or cancellation of the read alarm.
    /// </summary>
    [Fact]
    public void Mock_native_tap_reattachment_clears_the_stop_and_continues_playback()
    {
        var reloaded = new Checkpoint(32216, 0x0810, true, 0, 32404, 1, 0, 0, true);
        var later = new Checkpoint(140504, 0x0810, true, 0, 152404, 5, 0, 120000, true);
        AssertUndump(clock => clock == 32216 ? reloaded : later);

        foreach (var wrong in new[]
        {
            reloaded with { StopClock = 64215 },
            reloaded with { AlarmClock = null },
            reloaded with { Cursor = 0 },
            reloaded with { Playing = false }
        })
            Assert.ThrowsAny<XunitException>(() => AssertUndump(clock => clock == 32216 ? wrong : later));

        foreach (var wrong in new[]
        {
            later with { Running = false },
            later with { AlarmClock = 132404 },
            later with { PendingGap = 20000 },
            later with { ElapsedGap = 100000 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertUndump(clock => clock == 32216 ? reloaded : wrong));
    }

    /// <summary>
    /// Use case: Native public restore matches mounted motor stop and reattachment.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-mounted-datasette-delayed-stop and TEST-SNP-002.
    /// Exercise the live guest pin edge and a fresh undump of the saved pending-stop checkpoint.
    /// 2026-11-28, ac-native-cia-snapshot-flag-ack and ac-native-c2n-rollback-rewinds-read-cursor.
    /// Compare the CIA at the same snapshot boundary and repeat the tape cursor changes after rollback.
    /// </summary>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    [InlineData("c64c", true)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_matches_mounted_motor_stop_and_reattachment(string model, bool reloadPending)
    {
        string? directory = Environment.GetEnvironmentVariable("VICESHARP_C64_MOUNTED_STOP_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(directory), "Supply the stock mounted Datasette receipt.");
        var cancellation = TestContext.Current.CancellationToken;
        using var receipt = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation));
        Assert.Equal("cc67418cba58e71d8e70fd353e9de47199ad2075", receipt.RootElement.GetProperty("pin").GetString());
        var item = Assert.Single(receipt.RootElement.GetProperty("cases").EnumerateArray(),
            entry => global::System.String.Equals(entry.GetProperty("model").GetString(), model, global::System.StringComparison.Ordinal));
        string snapshot = reloadPending ? "pending" : "ready";
        byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(directory, model, $"{snapshot}.vsf"), cancellation);
        Assert.Equal(item.GetProperty(snapshot).GetProperty("snapshot").GetProperty("Hash").GetString(),
            Convert.ToHexString(SHA256.HashData(bytes)));

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var tape = Assert.Single(board.Devices.GetAll<Datasette>());
        var wire = Assert.Single(board.Devices.GetAll<DatasetteCia1FlagBinding>());
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-native-mounted-datasette", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        ulong generation = session.SnapshotMutationGeneration;
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, bytes)), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        Assert.Equal(generation + 1, session.SnapshotMutationGeneration);

        if (reloadPending)
        {
            AssertUndump(Observe);
            return;
        }

        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        byte[] guest = [0xA9, 0x37, 0x85, 0x01, 0x4C, 0x10, 0x08];
        guest.CopyTo(ram.Span[0x080C..]);
        var first = Observe(32216);
        var rollback = new C64NativeSnapshotRollback(board);
        AssertUninterrupted(clock => clock == 32216 ? first : Observe(clock), AcknowledgeFlag);
        rollback.Restore();
        AssertUninterrupted(Observe, AcknowledgeFlag);

        void AcknowledgeFlag() => board.Bus.Read(0xDC0D);

        Checkpoint Observe(long at)
        { return ObserveMountedStopCheckpoint(at, board, cpu, execution, tape, wire, cia1); }
    }

    /// <summary>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    private static Checkpoint ObserveMountedStopCheckpoint(long at, IMachine board, Mos6502 cpu, Mos6502.CycleExecution execution, Datasette tape, DatasetteCia1FlagBinding wire, Mos6526 cia1)
    {
            board.Clock.Step(at - board.Clock.TotalCycles);
            execution.TryCompleteInstructionForStep();
            Assert.True(execution.IsInstructionBoundary);
            Assert.Equal(at, board.Clock.TotalCycles);
            var pulse = wire.CapturePulse();
            long? alarm = pulse.HavePendingPulse ? at + pulse.CyclesUntilNextPulse : (long?)tape.MotorTiming.AlarmClock;
            bool flag = (cia1.ReadNativeSnapshotInterruptFlags() & 0x10) != 0;
            return new(at, cpu.PC, tape.MotorEnabled, (long)tape.MotorTiming.StopClock, alarm, tape.PulseOffset,
                pulse.RemainingGapCycles, checked((int)pulse.ElapsedGapCycles), flag,
                tape.PlayPressed, Convert.ToHexString(SHA256.HashData(Assert.IsType<byte[]>(tape.CopyImage()))));
        }
}
