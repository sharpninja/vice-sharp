using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Apply already captured native device state
/// under the session lock, after rechecking the session and capturing rollback.
/// </summary>
/// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-03. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
internal sealed class NativeSnapshotRestoreTransaction(EmulatorRuntimeRegistry registry)
{
    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Inputs that can invalidate staged native state.</summary>
    internal sealed record Context(EmulatorRuntimeSession Session, ulong Generation, string? Profile,
        VideoStandard Video, ImmutableArray<MediaAttachmentDto> Media);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Capture the live context before opening a native lease.</summary>
    internal Context Begin(EmulatorRuntimeSession session)
    {
        lock (session.SyncRoot)
        {
            if (!registry.TryGet(session.SessionId, out var current) || !ReferenceEquals(current, session))
                throw Changed();
            if (session.SnapshotFault is not null)
                throw FaultedSession();
            return Capture(session);
        }
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Commit complete staged state to the live managed session.
    /// CaptureRollback returns the action that restores the already captured pre-apply state.
    /// Cancellation stops the transaction before apply. Apply and rollback then run to their actual outcome.
    /// </summary>
    internal void Commit(Context starting, Func<Action> captureRollback, Action apply, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var session = starting.Session;
        lock (session.SyncRoot)
        {
            // Input RPCs use their own lock. Protect the keyboard and
            // joystick state across rollback capture and managed apply.
            lock (session.InputStateSyncRoot)
            {
                if (!registry.RunIfCurrent(session, CommitCurrent))
                    throw Changed();
            }
        }

        void CommitCurrent()
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (session.SnapshotFault is not null)
                throw FaultedSession();
            var current = Capture(session);
            if (starting.Generation != current.Generation
                || !string.Equals(starting.Profile, current.Profile, StringComparison.Ordinal)
                || starting.Video != current.Video || !starting.Media.AsSpan().SequenceEqual(current.Media.AsSpan()))
                throw Changed();

            Action rollback;
            try
            {
                rollback = captureRollback();
            }
            catch (Exception)
            {
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                    "The session rollback state could not be captured.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                apply();
            }
            catch (Exception)
            {
                try
                {
                    rollback();
                }
                catch (Exception)
                {
                    session.FaultSnapshotRestore(ViceSnapshotErrorCode.ManagedApplyFailed, ViceSnapshotErrorCode.RollbackFailed);
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.RollbackFailed,
                        "The native restore and its rollback both failed.");
                }

                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedApplyFailed,
                    "The native restore failed and the previous session state was restored.");
            }

            session.RecordSnapshotMutation();
        }
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Capture the profile, clock standard and immutable media projection.</summary>
    private static Context Capture(EmulatorRuntimeSession session) => new(
        session, session.SnapshotMutationGeneration, (session.Architecture as IProfiledArchitectureDescriptor)?.MachineProfile.Id,
        session.Architecture.VideoStandard, [.. session.MediaAttachments.OrderBy(entry => entry.Key).Select(entry => entry.Value)]);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Report a stale restore without touching either session.</summary>
    private static ViceSnapshotCompatibilityException Changed() =>
        new(ViceSnapshotErrorCode.SessionChanged, "The session changed while the native snapshot was staged.");

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Reject a new transaction on a faulted live session.</summary>
    private static ViceSnapshotCompatibilityException FaultedSession() =>
        new(ViceSnapshotErrorCode.SessionChanged, "A native snapshot rollback failed. Destroy and recreate the emulator session.");
}
