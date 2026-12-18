using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Pla;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-DET-001 ac-vice-random-stream, FR-MOS6510-PORT-001 ac-06,
/// and TEST-SNP-001. Keep the next pin draw and power fill identical after restore.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-MOS6510-PORT-001/ac-06, TR-DET-001/ac-vice-random-stream. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64ViceRandomReplayTests
{
    /// <summary>
    /// Use case: Replay contract detects a reseed changed latches and wrong continuation.
    /// Acceptance:
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Prove the replay assertions
    /// against separately captured VICE snapshots, port writes and power fills.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [InlineData("sx64pal")]
    public void Replay_contract_detects_a_reseed_changed_latches_and_wrong_continuation(string model)
    {
        var checkpoint = ExpectedCheckpoint(model);
        var next = ExpectedNext(model);
        AssertReplay(model, checkpoint, next);

        Reject(checkpoint with { Seed = 2 }, next);
        Reject(checkpoint with { RandomState = 2858380056802894601UL }, next);
        Reject(checkpoint with { Clock = 21 }, next);
        Reject(checkpoint with { Direction = 7 }, next);
        Reject(checkpoint with { Data = 0 }, next);
        Reject(checkpoint with { RamZero = 0xff }, next);
        Reject(checkpoint with { RamOne = 0xff }, next);
        Reject(checkpoint with { Pin6Deadline = checkpoint.Pin6Deadline + 1 }, next);
        Reject(checkpoint, next with { AfterDirectionDrop = checkpoint.RandomState });
        Reject(checkpoint, next with { ReadAfterDirectionDrop = 0 });
        Reject(checkpoint, next with { PowerState = checkpoint.RandomState });
        Reject(checkpoint, next with { PowerRamSha = "stale RAM" });

        void Reject(ReplayCheckpoint start, ReplayContinuation continuation) =>
            Assert.ThrowsAny<XunitException>(() => AssertReplay(model, start, continuation));
    }

    /// <summary>
    /// Use case: Rejection assertions detect any observed checkpoint mutation.
    /// Acceptance:
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Detect mutation when preflight rejects a save.
    /// </summary>
    [Fact]
    public void Rejection_assertions_detect_any_observed_checkpoint_mutation()
    {
        var before = ExpectedCheckpoint("c64");
        AssertUnmodified(before, before);
        Assert.ThrowsAny<XunitException>(() => AssertUnmodified(before, before with { Clock = 21 }));
        Assert.ThrowsAny<XunitException>(() => AssertUnmodified(before, before with { RamZero = 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertUnmodified(before, before with { RandomState = 0 }));
    }

    /// <summary>
    /// Use case: Snapshots restore raw port and exact next draw and power fill.
    /// Acceptance:
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Both managed snapshot
    /// paths restore the same continuation into an interrupted or fresh board.
    /// </summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="fresh">The original fresh test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-PORT-001/ac-06, TR-DET-001/ac-vice-random-stream. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    [InlineData("c64c", true)]
    [InlineData("sx64pal", false)]
    [InlineData("sx64pal", true)]
    public async Task Snapshots_restore_raw_port_and_exact_next_draw_and_power_fill(string model, bool fresh)
    {
        var source = CreateCheckpoint(model);
        var target = fresh ? C64ViceStartupTests.CreateMachine(model, 2) : source;
        var store = new RuntimeSnapshotStore();
        var replayImage = store.Capture(source);
        var registry = new EmulatorRuntimeRegistry();
        var sourceSession = AddSession(registry, "random-source", source);
        var targetSession = fresh ? AddSession(registry, "random-target", target) : sourceSession;
        var service = new SnapshotServiceHost(registry);
        var ct = TestContext.Current.CancellationToken;
        var captured = await service.CaptureSnapshotAsync(new(sourceSession.SessionId), ct);
        Assert.True(captured.Status.IsSuccess, captured.Status.Message);
        var fileImage = Assert.IsType<SnapshotDto>(captured.Snapshot);
        Assert.Equal(MachineSnapshotStager.FormatV4, fileImage.Format);

        target.Reset();
        RestoreReplay();
        var replayCheckpoint = ObserveCheckpoint(target);
        var (afterDrop, data) = AdvancePort(target);
        RestoreReplay();
        var (powerState, powerRam) = ObservePowerCycle(target);
        AssertReplay(model, replayCheckpoint, new(afterDrop, data, powerState, powerRam));

        await RestoreFile();
        var fileCheckpoint = ObserveCheckpoint(target);
        (afterDrop, data) = AdvancePort(target);
        await RestoreFile();
        (powerState, powerRam) = ObservePowerCycle(target);
        AssertReplay(model, fileCheckpoint, new(afterDrop, data, powerState, powerRam));

        void RestoreReplay()
        {
            store.Restore(target, replayImage);
            // RuntimeSnapshotStore.Play positions the owning clock after Restore.
            Assert.IsType<SystemClock>(target.Clock).AdoptElapsedCycles((long)replayImage.Cycle);
        }

        async Task RestoreFile()
        {
            var result = await (service.RestoreSnapshotAsync(new(targetSession.SessionId, fileImage), ct)).ConfigureAwait(true);
            Assert.True(result.Status.IsSuccess, result.Status.Message);
        }
    }

    /// <summary>
    /// Use case: Invalid random snapshot preserves live board.
    /// Acceptance:
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Reject an invalid header
    /// or a different board's pin layout before mutating current machine state.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Invalid_random_snapshot_preserves_live_board(bool differentBoard)
    {
        var c64 = CreateCheckpoint("c64");
        var sx64 = CreateCheckpoint("sx64pal");
        var registry = new EmulatorRuntimeRegistry();
        var target = AddSession(registry, "target", c64);
        var source = differentBoard ? AddSession(registry, "source", sx64) : target;
        var service = new SnapshotServiceHost(registry);
        var ct = TestContext.Current.CancellationToken;
        var result = await service.CaptureSnapshotAsync(new(source.SessionId), ct);
        var snapshot = Assert.IsType<SnapshotDto>(result.Snapshot);
        if (!differentBoard)
            snapshot = snapshot with { Payload = snapshot.Payload[..8] };

        var before = ObserveCheckpoint(c64);
        var response = await service.RestoreSnapshotAsync(new(target.SessionId, snapshot), ct);
        Assert.Equal(RpcStatusCode.InvalidArgument, response.Status.Code);
        AssertUnmodified(before, ObserveCheckpoint(c64));
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Write the captured bytes and set distinct RAM under the port.</summary>
    private static IMachine CreateCheckpoint(string model)
    {
        var machine = C64ViceStartupTests.CreateMachine(model, 1);
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        var memory = Memory(machine);
        clock.AdoptElapsedCycles(12);
        machine.Bus.Write(0, 0xff);
        clock.AdoptElapsedCycles(17);
        machine.Bus.Write(1, 0xff);
        clock.AdoptElapsedCycles(20);
        machine.Bus.Write(1, 0xff);
        memory.Span[0] = 0x96;
        memory.Span[1] = 0x69;
        return machine;
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Observe the saved raw state without changing it.</summary>
    private static ReplayCheckpoint ObserveCheckpoint(IMachine machine)
    {
        var memory = Memory(machine);
        var random = Assert.IsType<C64StartupRandom>(memory.StartupRandom);
        var charge = Assert.IsType<C64ProcessorPortCharge>(memory.ProcessorPortCharge);
        var pla = Assert.IsType<Mos906114>(machine.Devices.GetByRole(DeviceRole.Pla));
        return new(random.Seed, random.State, machine.Clock.TotalCycles, pla.DataDirection,
            pla.DataRegister, memory.Span[0], memory.Span[1], charge.GetPin(6).Deadline);
    }

    /// <summary>2026-11-26, FR-MOS6510-PORT-001 ac-06. Continue with the next pinned write and read.</summary>
    private static (ulong State, byte Data) AdvancePort(IMachine machine)
    {
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        clock.AdoptElapsedCycles(25);
        machine.Bus.Write(0, 7);
        var state = Memory(machine).StartupRandom!.State;
        clock.AdoptElapsedCycles(34);
        return (state, machine.Bus.Read(1));
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Power up starting at the saved draw position.</summary>
    private static (ulong State, string RamSha) ObservePowerCycle(IMachine machine)
    {
        machine.Reset();
        var memory = Memory(machine);
        return (memory.StartupRandom!.State, Convert.ToHexString(SHA256.HashData(memory.Span)));
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Obtain the actual seeded board memory.</summary>
    private static C64MemoryMap Memory(IMachine machine) =>
        Assert.IsType<C64MemoryMap>(machine.Devices.GetByRole(DeviceRole.SystemRam));

    /// <summary>2026-11-26, TEST-SNP-001. Exercise the real host snapshot service with this board.</summary>
    private static EmulatorRuntimeSession AddSession(EmulatorRuntimeRegistry registry, string id, IMachine machine)
    {
        var session = new EmulatorRuntimeSession(id, machine.Architecture, machine);
        registry.Add(session);
        return session;
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Compare persisted and future observables.</summary>
    private static void AssertReplay(string model, ReplayCheckpoint checkpoint, ReplayContinuation next)
    {
        Assert.Equal(ExpectedCheckpoint(model), checkpoint);
        Assert.Equal(ExpectedNext(model), next);
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Reject any change in the observed live state.</summary>
    private static void AssertUnmodified(ReplayCheckpoint before, ReplayCheckpoint after) => Assert.Equal(before, after);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-PORT-001 ac-06. State at the source clock of the
    /// second data write in the pinned port trace. Set distinct physical bytes
    /// to distinguish them from the written port bytes.
    /// </summary>
    private static ReplayCheckpoint ExpectedCheckpoint(string model) => model switch
    {
        "c64" or "c64c" => new(1, 7566953555607377829UL, 20, 0xff, 0xff, 0x96, 0x69, 351442),
        "sx64pal" => new(1, 9184325901373143831UL, 20, 0xff, 0xff, 0x96, 0x69, 394506),
        _ => throw new ArgumentOutOfRangeException(nameof(model))
    };

    /// <summary>
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. The next DDR write/read
    /// pair and the independent power cycle from the captured draw position.
    /// See pport-decay-all-levels-verified and processor-port-reset-lifecycle-verified.
    /// </summary>
    private static ReplayContinuation ExpectedNext(string model) => model switch
    {
        "c64" or "c64c" => new(5409108675079816539UL, 0xdf, 350461471930211279UL,
            "603DAC699A27F5DF7D53E02A345CD80A349DC0466D62D97D582F539F58793193"),
        "sx64pal" => new(13159206707800476376UL, 0xff, 11845889810314957003UL,
            "79C95AE5C4486A0AB5FD3884119CC619DC860843E2E70A76B2874316ECD08CB5"),
        _ => throw new ArgumentOutOfRangeException(nameof(model))
    };

    // 2026-11-26, TR-DET-001 ac-vice-random-stream. Distinguish the raw latches
    // and hidden RAM from the stream position and absolute pin deadline.
    private sealed record ReplayCheckpoint(ulong Seed, ulong RandomState, long Clock,
        byte Direction, byte Data, byte RamZero, byte RamOne, ulong Pin6Deadline);
    private sealed record ReplayContinuation(ulong AfterDirectionDrop, byte ReadAfterDirectionDrop,
        ulong PowerState, string PowerRamSha);
}
