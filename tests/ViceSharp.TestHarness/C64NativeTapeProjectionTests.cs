using System.Security.Cryptography;
using ViceSharp.Core;
using ViceSharp.Core.Wiring;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-session-projection, TEST-SNP-002.
/// Prove that the public slot and the restored datasette describe the same media.
/// </summary>
/// <remarks>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64NativeTapeProjectionTests
{
    private const string TapeHash = "D1184BF2EB3A6AE236315EF172DB2E709EC5F77562917FF1239076A19CEB626A";
    private const string SnapshotHash = "AE69BA8FE182E711484440818012E9817102FAA2E87C30BFB8F53378D2DD10E8";
    private const int TapeModuleOffset = 190893;
    private const int TapeReadOnlyOffset = 190915;

    /// <summary>2026-11-27, ac-c64-native-tape-session-projection. Observe both the host attachment and the actual tape and alarm.</summary>
    private sealed record TapeState(bool Attached, bool Applied, bool ReadOnly, string? FileHash, string? DeviceHash,
        long? Alarm);

    /// <summary>2026-11-27, ac-c64-native-tape-session-projection. Observe a successful public restore at the saved clock.</summary>
    private sealed record Restored(RpcStatusCode Code, long? ReportedClock, long Clock, ulong Generation, TapeState Tape);

    /// <summary>2026-11-27, ac-c64-native-tape-session-projection. Verify that rejection preserves all registered and live state.</summary>
    private sealed record Rejected(RpcStatusCode Code, bool HasStatus, bool AttachmentUnchanged, bool TapeUnchanged,
        long Clock, ulong Generation);

    /// <summary>2026-11-27, ac-c64-native-tape-session-projection. Compare attached, rejected, empty and ejected outcomes.</summary>
    private sealed record Observations(Restored Mounted, Rejected Malformed, Restored Empty, Restored Remounted,
        RpcStatusCode EjectStatus, TapeState Ejected, ulong EjectGeneration);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock tape projection rejects stale or inconsistent state.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-tape-session-projection. Verify rejection of stale rows, differing bytes, lost alarms and extra mutations.
    /// </summary>
    [Fact]
    public void Mock_tape_projection_rejects_stale_or_inconsistent_state()
    {
        var mountedTape = new TapeState(true, true, false, TapeHash, TapeHash, 32404);
        var empty = new TapeState(false, false, false, null, null, null);
        var mounted = new Restored(RpcStatusCode.Ok, 32211, 32211, 1, mountedTape);
        var rejected = new Rejected(RpcStatusCode.InvalidArgument, false, true, true, 32211, 0);
        var cleared = new Restored(RpcStatusCode.Ok, 109163946, 109163946, 1, empty);
        var readOnly = mounted with { Tape = mountedTape with { ReadOnly = true } };
        var observed = new Observations(mounted, rejected, cleared, readOnly, RpcStatusCode.Ok, empty, 1);
        AssertProjection(observed);
        foreach (var wrong in new[]
        {
            observed with { Mounted = mounted with { Tape = mountedTape with { Attached = false } } },
            observed with { Mounted = mounted with { Tape = mountedTape with { Applied = false } } },
            observed with { Mounted = mounted with { Tape = mountedTape with { ReadOnly = true } } },
            observed with { Mounted = mounted with { Tape = mountedTape with { FileHash = SnapshotHash } } },
            observed with { Mounted = mounted with { Tape = mountedTape with { DeviceHash = null } } },
            observed with { Mounted = mounted with { Tape = mountedTape with { Alarm = null } } },
            observed with { Mounted = mounted with { ReportedClock = 32404 } },
            observed with { Mounted = mounted with { Clock = 0 } },
            observed with { Mounted = mounted with { Generation = 2 } },
            observed with { Malformed = rejected with { Code = RpcStatusCode.Ok } },
            observed with { Malformed = rejected with { HasStatus = true } },
            observed with { Malformed = rejected with { AttachmentUnchanged = false } },
            observed with { Malformed = rejected with { TapeUnchanged = false } },
            observed with { Malformed = rejected with { Clock = 0 } },
            observed with { Malformed = rejected with { Generation = 1 } },
            observed with { Empty = cleared with { Tape = mountedTape } },
            observed with { Remounted = mounted },
            observed with { Remounted = mounted with { Tape = empty } },
            observed with { EjectStatus = RpcStatusCode.NotFound },
            observed with { Ejected = mountedTape },
            observed with { EjectGeneration = 0 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertProjection(wrong));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native public restore tracks the embedded tape slot.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-tape-session-projection. Travel through the registered native restore, list and eject entry points.
    /// </summary>
    /// <returns>The asynchronous public tape projection scenario.</returns>
    /// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-session-projection: Preserve one ordered restore, rejection, remount and eject transaction with the same async observation boundaries and captured session. Exact member-only size annotation; no assertion, input, lifetime or acceptance change.</remarks>
    /// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-session-projection: Keep the existing Fact attribute before source-only analyzer metadata so the documented-test scanner retains the existing requirement, use-case and acceptance context. All test observations and assertions are unchanged.</remarks>
    [Fact]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "TR-LOCKSTEP-VSF-001 ac-c64-native-tape-session-projection: Preserve one ordered restore, rejection, remount and eject transaction with the same async observation boundaries and captured session.")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_tracks_the_embedded_tape_slot()
    {
        var token = TestContext.Current.CancellationToken;
        string path = Environment.GetEnvironmentVariable("VICESHARP_C64_TAPE_VSF")
            ?? throw new InvalidOperationException("Set VICESHARP_C64_TAPE_VSF to the pinned cassette fixture.");
        byte[] active = await File.ReadAllBytesAsync(path, token);
        Assert.Equal(SnapshotHash, Hash(active));
        // Pinned tape-snapshot.c reads TAPE's first payload byte into the registered read-only field.
        // Keep the original fixture and change just that byte in a test input.
        Assert.True(active.AsSpan(TapeModuleOffset, 4).SequenceEqual("TAPE"u8));
        Assert.Equal(0, active[TapeReadOnlyOffset]);
        byte[] readOnly = [.. active];
        readOnly[TapeReadOnlyOffset] = 1;
        byte[] ready = await File.ReadAllBytesAsync(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf"), token);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard();
        var tape = Assert.Single(board.Devices.GetAll<Datasette>());
        var flag = Assert.Single(board.Devices.GetAll<DatasetteCia1FlagBinding>());
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-public-tape", board.Architecture, board);
        registry.Add(session);
        ISnapshotService snapshots = new SnapshotServiceHost(registry);
        IMediaService media = new MediaServiceHost(registry);
        var request = new SessionRequest(session.SessionId);

        // A distinct valid TAP starts in the slot. It must never masquerade as the restored image.
        byte[] previous = Convert.FromHexString("4336342D544150452D5241570100000008000000302000F401004029");
        var attach = await media.AttachMediaAsync(new AttachMediaRequest(session.SessionId, MediaSlot.Tape,
            "", "previous.tap", IsReadOnly: true, Payload: previous), token);
        Assert.Equal(RpcStatusCode.Ok, attach.Status.Code);
        Assert.Equal(Hash(previous), Hash(tape.CopyImage()));
        var mounted = await Restore(active);
        var current = await Attachment();
        var starting = session.SnapshotMutationGeneration;
        var rejected = await RestoreRequest(active[..16]);
        var malformed = new Rejected(rejected.Status.Code, rejected.EmulatorStatus is not null,
            current == await Attachment(), mounted.Tape == await ObserveTape(), board.Clock.TotalCycles,
            session.SnapshotMutationGeneration - starting);
        var empty = await Restore(ready);
        var remounted = await Restore(readOnly);
        starting = session.SnapshotMutationGeneration;
        var detached = await media.DetachMediaAsync(new DetachMediaRequest(session.SessionId, MediaSlot.Tape), token);
        AssertProjection(new Observations(mounted, malformed, empty, remounted, detached.Status.Code,
            await ObserveTape(), session.SnapshotMutationGeneration - starting));
        Assert.Equal(SnapshotHash, Hash(await File.ReadAllBytesAsync(path, token)));

        ValueTask<RestoreSnapshotResponse> RestoreRequest(byte[] payload) =>
            snapshots.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
                new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, payload)), token);

        async Task<Restored> Restore(byte[] payload)
        {
            ulong generation = session.SnapshotMutationGeneration;
            var response = await RestoreRequest(payload).ConfigureAwait(true);
            return new Restored(response.Status.Code, response.EmulatorStatus?.Cycle, board.Clock.TotalCycles,
                session.SnapshotMutationGeneration - generation, await ObserveTape().ConfigureAwait(true));
        }

        async Task<MediaAttachmentDto?> Attachment()
        {
            var listed = await media.ListMediaAsync(request, token).ConfigureAwait(true);
            Assert.Equal(RpcStatusCode.Ok, listed.Status.Code);
            return listed.Attachments.SingleOrDefault(row => row.Slot == MediaSlot.Tape);
        }

        async Task<TapeState> ObserveTape()
        {
            var attachment = await Attachment().ConfigureAwait(true);
            var pulse = flag.CapturePulse();
            return new TapeState(attachment?.IsAttached == true, attachment?.AppliedToRuntime == true,
                attachment?.IsReadOnly == true, attachment is not null && File.Exists(attachment.FilePath)
                    ? Hash(await File.ReadAllBytesAsync(attachment.FilePath, token).ConfigureAwait(true))
                    : null,
                Hash(tape.CopyImage()), pulse.HavePendingPulse ? board.Clock.TotalCycles + pulse.CyclesUntilNextPulse : null);
        }
    }

    /// <summary>2026-11-27, ac-c64-native-tape-session-projection. Apply the same pinned expectations to mocked observations and public services.</summary>
    private static void AssertProjection(Observations actual)
    {
        var attached = new Restored(RpcStatusCode.Ok, 32211, 32211, 1,
            new TapeState(true, true, false, TapeHash, TapeHash, 32404));
        var absent = new TapeState(false, false, false, null, null, null);
        Assert.Equal(attached, actual.Mounted);
        Assert.Equal(new Rejected(RpcStatusCode.InvalidArgument, false, true, true, 32211, 0), actual.Malformed);
        Assert.Equal(new Restored(RpcStatusCode.Ok, 109163946, 109163946, 1, absent), actual.Empty);
        Assert.Equal(attached with { Tape = attached.Tape with { ReadOnly = true } }, actual.Remounted);
        Assert.Equal(RpcStatusCode.Ok, actual.EjectStatus);
        Assert.Equal(absent, actual.Ejected);
        Assert.Equal(1UL, actual.EjectGeneration);
    }

    /// <summary>2026-11-27, ac-c64-native-tape-session-projection. Compare bytes independently from their filename or transport cursor.</summary>
    private static string? Hash(byte[]? bytes) => bytes is null ? null : Convert.ToHexString(SHA256.HashData(bytes));
}
