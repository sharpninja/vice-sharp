using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Services;

/// <summary>
/// The host snapshot service. FIX-XSNAPWARP-001: C64 sessions capture and restore the
/// v3 MACHINE snapshot (<see cref="MachineSnapshotStager"/>: clock, true RAM, color RAM, 6510
/// port, CPU, VIC, CIA1/2, SID) through the lockstep-proven chip injectors; the v1
/// runtime snapshot's 64KB Bus.Write replay scrambled live I/O registers on restore
/// (dead IRQ chain, the operator's "restarts in Warp mode"), so a v1 payload is
/// REFUSED on a C64 with a re-save message. Non-C64 machines (flat-RAM test
/// architectures with no I/O window) keep the v1 runtime snapshot, where the replay
/// is exact.
/// 2026-11-26, TR-DET-001 ac-vice-random-stream. A seeded C64 saves v4 with
/// the current random state and processor-port charge. Keep v2/v3 restore.
/// </summary>
/// <summary>
/// Handles snapshot requests for registered emulator sessions.
/// 2026-11-27: TR-APP-EXCEPTION-002/isolate-before-resume rejects queued
/// requests at the owning lock when their session was fault-detached.
/// </summary>
public sealed partial class SnapshotServiceHost : ISnapshotService
{
    /// <summary>The v1 runtime-snapshot format id (non-C64 machines; refused on a C64).</summary>
    public const string RuntimeSnapshotFormat = "vice-sharp.runtime-snapshot.v1";

    private readonly EmulatorRuntimeRegistry _registry;
    private readonly MachineSnapshotStager _stager = new();
    private readonly RuntimeSnapshotStore _legacyStore = new();

    public SnapshotServiceHost(EmulatorRuntimeRegistry registry)
        : this(registry, new ViceNativeFactory())
    {
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore. Own the public native reader and transaction.</summary>
    internal SnapshotServiceHost(EmulatorRuntimeRegistry registry, IViceNativeFactory factory)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(factory);

        _registry = registry;
        var validator = new ViceVsfEnvelopeValidator();
        _nativeReader = new C64ViceSnapshotReader(factory, validator);
        _vic20NativeReader = new Vic20ViceSnapshotReader(factory, validator);
        _nativeTransaction = new NativeSnapshotRestoreTransaction(registry);
    }

    public ValueTask<CaptureSnapshotResponse> CaptureSnapshotAsync(
        SessionRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_registry.TryGet(request.SessionId, out var session))
            return ValueTask.FromResult(new CaptureSnapshotResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null));

        lock (session.SyncRoot)
        {
            if (!_registry.IsCurrent(session))
                return ValueTask.FromResult(new CaptureSnapshotResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null));

            if (MachineSnapshotStager.CanSnapshot(session.Machine))
            {
                var hasClock = session.Machine.Clock is SystemClock;
                var hasRandomState = MachineSnapshotStager.CanCaptureRandomState(session.Machine);
                var format = hasRandomState ? MachineSnapshotStager.FormatV4
                    : hasClock ? MachineSnapshotStager.FormatV3 : MachineSnapshotStager.FormatV2;
                var payload = hasRandomState ? _stager.CaptureWithRandomState(session.Machine)
                    : hasClock ? _stager.CaptureWithClock(session.Machine) : _stager.Capture(session.Machine);
                return ValueTask.FromResult(new CaptureSnapshotResponse(
                    hasClock ? RpcStatus.Ok() : LegacyStatus(),
                    new SnapshotDto(format, (ulong)session.Machine.GetState().Cycle, payload)));
            }

            var snapshot = _legacyStore.Capture(session.Machine);
            var legacyPayload = new byte[snapshot.GetSerializedSize()];
            snapshot.Serialize(legacyPayload);
            return ValueTask.FromResult(new CaptureSnapshotResponse(
                RpcStatus.Ok(),
                new SnapshotDto(RuntimeSnapshotFormat, snapshot.Cycle, legacyPayload)));
        }
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore.
    /// Dispatch native VSF restore to the registered session transaction.
    /// </summary>
    /// <remarks>2026-12-12: FR-HOST-005/ac-02. Retain null-check payload, format precedence, the session lock and all response/mutation ordering.</remarks>
    public ValueTask<RestoreSnapshotResponse> RestoreSnapshotAsync(
        RestoreSnapshotRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateSnapshotReference(request.Snapshot, "request.Snapshot");

        if (!_registry.TryGet(request.SessionId, out var session))
            return ValueTask.FromResult(new RestoreSnapshotResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null));

        if (string.Equals(request.Snapshot.Format, NativeSnapshotFormat, StringComparison.Ordinal))
            return RestoreNativeAsync(session, request.Snapshot.Payload, cancellationToken);

        lock (session.SyncRoot)
        {
            if (!_registry.IsCurrent(session))
                return ValueTask.FromResult(new RestoreSnapshotResponse(HostProtocolMapper.MissingSessionStatus(request.SessionId), null));

            if (session.SnapshotMutationRejection is { } rejection)
                return ValueTask.FromResult(new RestoreSnapshotResponse(rejection, null));
            var isC64 = MachineSnapshotStager.CanSnapshot(session.Machine);

            var hasRandomState = string.Equals(request.Snapshot.Format, MachineSnapshotStager.FormatV4, StringComparison.Ordinal);
            var hasClock = hasRandomState ||
                string.Equals(request.Snapshot.Format, MachineSnapshotStager.FormatV3, StringComparison.Ordinal);
            if (hasClock || string.Equals(request.Snapshot.Format, MachineSnapshotStager.FormatV2, StringComparison.Ordinal))
            {
                return RestoreMachineSnapshot(session, request, isC64, hasRandomState, hasClock);
            }

            if (string.Equals(request.Snapshot.Format, RuntimeSnapshotFormat, StringComparison.Ordinal))
            {
                if (isC64)
                {
                    // FIX-XSNAPWARP-001: the v1 Bus.Write replay corrupts C64 I/O state.
                    return ValueTask.FromResult(new RestoreSnapshotResponse(
                        RpcStatus.InvalidArgument(
                            "This snapshot was saved by an older build and cannot be restored faithfully; please save a new snapshot."),
                        null));
                }

                var snapshot = new RuntimeSnapshot();
                snapshot.Deserialize(request.Snapshot.Payload);
                _legacyStore.Restore(session.Machine, snapshot);
                session.RecordSnapshotMutation();
                return ValueTask.FromResult(new RestoreSnapshotResponse(RpcStatus.Ok(), HostProtocolMapper.ToStatusDto(session)));
            }

            return ValueTask.FromResult(new RestoreSnapshotResponse(
                RpcStatus.InvalidArgument($"Snapshot format '{request.Snapshot.Format}' is not supported."),
                null));
        }
    }

    /// <summary>Restores the selected machine format while the caller retains the session lock.</summary>
    /// <remarks>2026-12-12: FR-HOST-005/ac-02. Preserve validation, legacy-position, mutation and response ordering.</remarks>
    private ValueTask<RestoreSnapshotResponse> RestoreMachineSnapshot(EmulatorRuntimeSession session, RestoreSnapshotRequest request, bool isC64, bool hasRandomState, bool hasClock)
    {
        if (!isC64)
        {
            return ValueTask.FromResult(new RestoreSnapshotResponse(RpcStatus.InvalidArgument("A machine snapshot can only be restored into a C64 session."), null));
        }

        if (request.Snapshot.Cycle > long.MaxValue)
            return ValueTask.FromResult(new RestoreSnapshotResponse(RpcStatus.InvalidArgument("Snapshot cycle exceeds the supported clock range."), null));
        try
        {
            if (hasRandomState)
                _stager.RestoreWithRandomState(session.Machine, request.Snapshot.Payload, request.Snapshot.Cycle);
            else if (hasClock)
                _stager.RestoreWithClock(session.Machine, request.Snapshot.Payload, request.Snapshot.Cycle);
            else
            {
                if (session.Machine is CoordinatorMachine rig)
                    rig.Coordinator.ValidateLegacyPosition((long)request.Snapshot.Cycle);
                _stager.Restore(session.Machine, request.Snapshot.Payload);
                if (session.Machine is CoordinatorMachine coordinated)
                    coordinated.Coordinator.RestoreLegacyPosition((long)request.Snapshot.Cycle);
                else if (session.Machine.Clock is SystemClock clock)
                    clock.RestoreLegacyPosition((long)request.Snapshot.Cycle);
            }
        }
        catch (ArgumentException ex)
        {
            return ValueTask.FromResult(new RestoreSnapshotResponse(RpcStatus.InvalidArgument(ex.Message), null));
        }

        session.RecordSnapshotMutation();
        return ValueTask.FromResult(new RestoreSnapshotResponse(hasClock ? RpcStatus.Ok() : LegacyStatus(), HostProtocolMapper.ToStatusDto(session)));
    }


    /// <summary>Validates the requested snapshot while retaining its original exception parameter label.</summary>
    /// <remarks>2026-12-12: FR-HOST-005/ac-02. Preserve the CallerArgumentExpression-derived request.Snapshot label; null would change the exception payload.</remarks>
    private static void ValidateSnapshotReference(SnapshotDto? snapshot, string parameterName) =>
        ArgumentNullException.ThrowIfNull(snapshot, parameterName);

    private static RpcStatus LegacyStatus() => new(RpcStatusCode.Ok,
        "Best-effort legacy snapshot: clock positions rebased, but missing clock scheduling and peripheral state cannot be reconstructed; exact continuation is not guaranteed.");
}
