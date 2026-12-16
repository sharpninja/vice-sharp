using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-empty-datasette-motor-stop and TEST-SNP-002.
/// Verify the empty C64 Datasette's native delayed-stop continuation across both alarm boundaries.
/// </summary>
/// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-empty-datasette-motor-stop). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NativeDatasetteMotorStopTests
{
    /// <summary>
    /// 2026-11-27, ac-c64-native-empty-datasette-motor-stop. Keep running state, scheduled alarm and
    /// stop deadline independent. A null alarm denotes an unarmed scheduler, and zero means no stop deadline.
    /// </summary>
    private sealed record MotorCheckpoint(long Clock, ushort Pc, bool Motor, long StopClock, long? AlarmClock,
        bool Attached = true, bool Playing = false, bool HasTape = false, bool Cia1Flag = false);

    /// <summary>
    /// 2026-11-27, ac-c64-native-empty-datasette-motor-stop. Check the ordered samples against the
    /// pinned x64sc snapshots at the same clocks on the PAL C64 and C64C.
    /// </summary>
    private static void AssertContinuation(Func<long, MotorCheckpoint> observe)
    {
        Assert.Equal(new(24, 0x800E, true, 32023, 32018), observe(24));
        Assert.Equal(new(32017, 0x8012, true, 32023, 32018), observe(32017));
        Assert.Equal(new(32022, 0x8012, true, 32023, 32023), observe(32022));
        Assert.Equal(new(32027, 0x8012, false, 0, null), observe(32027));
        Assert.Equal(new(33461, 0x8018, false, 0, null), observe(33461));
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-empty-datasette-motor-stop and TEST-SNP-002.
    /// Use case: resume a native empty cassette with an earlier alarm and a later motor stop.
    /// Acceptance: The scripted stock observations pass. Wrong clocks, lost or premature alarms,
    /// early or missing motor stops, and unexpected transport or FLAG transitions fail.
    /// </summary>
    [Fact]
    public void Mock_empty_datasette_continuation_rejects_wrong_motor_or_alarm_state()
    {
        MotorCheckpoint saved = new(24, 0x800E, true, 32023, 32018);
        MotorCheckpoint startupPending = new(32017, 0x8012, true, 32023, 32018);
        MotorCheckpoint rearmed = new(32022, 0x8012, true, 32023, 32023);
        MotorCheckpoint stopped = new(32027, 0x8012, false, 0, null);
        MotorCheckpoint final = new(33461, 0x8018, false, 0, null);
        var script = new Dictionary<long, MotorCheckpoint>
        {
            [24] = saved,
            [32017] = startupPending,
            [32022] = rearmed,
            [32027] = stopped,
            [33461] = final
        };
        AssertContinuation(clock => script[clock]);

        foreach (var (sampleClock, wrong) in new (long, MotorCheckpoint)[]
        {
            (24, saved with { Clock = 25 }),
            (24, saved with { Pc = 0x800C }),
            (24, saved with { Motor = false }),
            (24, saved with { StopClock = 0 }),
            (24, saved with { AlarmClock = null }),
            (24, saved with { AlarmClock = 32023 }),
            (24, saved with { Attached = false }),
            (32017, startupPending with { AlarmClock = 32023 }),
            (32022, rearmed with { AlarmClock = 32018 }),
            (32022, rearmed with { Motor = false }),
            (32022, rearmed with { Playing = true }),
            (32022, rearmed with { HasTape = true }),
            (32022, rearmed with { Cia1Flag = true }),
            (32027, stopped with { Motor = true }),
            (32027, stopped with { StopClock = 32023 }),
            (32027, stopped with { AlarmClock = 32023 }),
            (33461, final with { Cia1Flag = true })
        })
        {
            Assert.ThrowsAny<XunitException>(() => AssertContinuation(clock =>
                clock == sampleClock ? wrong : script[clock]));
        }
    }

    /// <summary>
    /// Use case: Native public restore preserves the empty datasette motor stop.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-empty-datasette-motor-stop and TEST-SNP-002.
    /// Restore either side of the guest motor-off write, then replay the pending stop after rollback.
    /// </summary>
    /// <param name="model">The existing model input.</param>
    /// <param name="pending">The existing pending input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-empty-datasette-motor-stop). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    [InlineData("c64c", true)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_preserves_the_empty_datasette_motor_stop(string model, bool pending)
    {
        string? directory = Environment.GetEnvironmentVariable("VICESHARP_C64_DATASETTE_STOP_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(directory), "Supply the pinned C64 Datasette motor-stop receipt.");
        var cancellation = TestContext.Current.CancellationToken;
        using var receipt = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation));
        Assert.Equal("cc67418cba58e71d8e70fd353e9de47199ad2075", receipt.RootElement.GetProperty("pin").GetString());
        var variant = Assert.Single(receipt.RootElement.GetProperty("cases").EnumerateArray(),
            item => string.Equals(item.GetProperty("model").GetString(), model, global::System.StringComparison.Ordinal));
        string fixture = pending ? "motor-stopping.vsf" : "motor-on.vsf";
        byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(directory, model, fixture), cancellation);
        Assert.Equal(variant.GetProperty(pending ? "stopping" : "on").GetProperty("snapshot").GetProperty("Hash").GetString(),
            Convert.ToHexString(SHA256.HashData(bytes)));

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var tape = Assert.Single(board.Devices.GetAll<Datasette>());
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-native-datasette-motor-stop", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        ulong priorGeneration = session.SnapshotMutationGeneration;
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, bytes)), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        Assert.Equal(priorGeneration + 1, session.SnapshotMutationGeneration);
        Assert.Equal(pending ? 24 : 19, board.Clock.TotalCycles);
        if (!pending)
            Assert.Equal(new MotorCheckpoint(19, 0x800A, true, 0, 32018), Observe(19));

        var first = Observe(24);
        var rollback = new C64NativeSnapshotRollback(board);
        AssertContinuation(clock => clock == 24 ? first : Observe(clock));
        rollback.Restore();
        AssertContinuation(Observe);

        MotorCheckpoint Observe(long clock)
        {
            board.Clock.Step(clock - board.Clock.TotalCycles);
            // x64sc's exec checkpoint exports registers after the previous
            // instruction commits, before it reads the opcode at the checkpoint PC.
            execution.TryCompleteInstructionForStep();
            Assert.True(execution.IsInstructionBoundary);
            Assert.Equal(clock, board.Clock.TotalCycles);
            var timing = tape.MotorTiming;
            return new(board.Clock.TotalCycles, cpu.PC, tape.MotorEnabled, (long)timing.StopClock,
                (long?)timing.AlarmClock, tape.IsAttached, tape.PlayPressed, tape.HasTape,
                (cia1.DebugInterruptFlags & 0x10) != 0);
        }
    }
}
