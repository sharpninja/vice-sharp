using System.Collections.Immutable;
using NSubstitute;
using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using static ViceSharp.TestHarness.NativeSnapshotOwnershipContract;

namespace ViceSharp.Host.IntegrationTests;

/// <summary>
/// 2026-12-12, TR-LOCKSTEP-VSF-001/ac-03. Exercise production staging and
/// lease ownership with scripted native calls and real temporary file I/O.
/// This does not claim native heap bounds or whole-machine snapshot parity.
/// </summary>
public sealed class NativeSnapshotRepeatedRestoreIntegrationTests
{
    /// <summary>
    /// 2026-12-12, TR-LOCKSTEP-VSF-001/ac-03.
    /// Use case: repeated native restore ownership through the production stager.
    /// Acceptance: bind the unit mock gate's exact assertions to the production
    /// stager and lease for success, rejection, capture failure and cancellation.
    /// </summary>
    /// <remarks>2026-12-13, TR-LOCKSTEP-VSF-001/ac-03. Retain the original explicit uncaptured continuation in this existing theory and all eight provider-bound rows. Exact-member xUnit1030 compatibility annotation only; no assertion, fixture, lifetime or acceptance change.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "xUnit1030:Do not call ConfigureAwait(false) in test method", Justification = "2026-12-13, TR-LOCKSTEP-VSF-001/ac-03: Preserve the original explicit uncaptured ConfigureAwait(false) continuation and the ordered eight-row staging observations/assertions. Exact-member compatibility annotation; no body, lifetime, parallelization setting or severity change.") ]
    [Theory]
    [InlineData(ViceMachineModel.C64Pal, 0)]
    [InlineData(ViceMachineModel.C64Pal, 1)]
    [InlineData(ViceMachineModel.C64Pal, 2)]
    [InlineData(ViceMachineModel.C64Pal, 3)]
    [InlineData(ViceMachineModel.C64CPal, 0)]
    [InlineData(ViceMachineModel.C64CPal, 1)]
    [InlineData(ViceMachineModel.C64CPal, 2)]
    [InlineData(ViceMachineModel.C64CPal, 3)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Repeated_staging_releases_each_lease_and_temporary_input(ViceMachineModel model, int failure)
    {
        var outcome = (Outcome)failure;
        var actual = new Observation[Repetitions];
        var factory = new ObservedFactory();
        var stager = new NativeSnapshotStager(factory);
        for (int index = 0; index < actual.Length; index++)
            actual[index] = await ObserveOneAsync(stager, factory, model, index, outcome).ConfigureAwait(false);
        AssertRun(outcome, actual);
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-03. Observe one owned staging lifetime independently.</summary>
    private static async Task<Observation> ObserveOneAsync(NativeSnapshotStager stager, ObservedFactory factory,
        ViceMachineModel model, int index, Outcome expected)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var native = Substitute.For<IViceNative>();
        int disposed = 0;
        bool alive = false, captured = false, inputMatched = false;
        string? input = null;
        ImmutableArray<byte> bytes = [0x56, 0x53, 0x46, (byte)index];
        native.When(value => value.Dispose()).Do(_ => disposed++);
        native.ReadSnapshot(Arg.Any<string>()).Returns(call =>
        {
            input = call.Arg<string>();
            alive = disposed == 0;
            inputMatched = File.ReadAllBytes(input).AsSpan().SequenceEqual(bytes.AsSpan());
            if (expected == Outcome.Canceled)
                stop.Cancel();
            return expected == Outcome.NativeRejected ? -1 : 0;
        });
        factory.QueueNative(native);
        Outcome observed = Outcome.Success;
        int returned = -1;
        try
        {
            returned = await stager.ReadAsync(ViceMachineKind.C64Sc, model, bytes, _ => { }, _ =>
            {
                captured = true;
                Assert.Equal(0, disposed);
                if (expected == Outcome.CaptureFailed)
                    throw new InvalidOperationException("scripted capture failure");
                return index;
            }, stop.Token).ConfigureAwait(false);
        }
        catch (ViceSnapshotCompatibilityException error) when (error.Code == ViceSnapshotErrorCode.NativeReadFailed)
        { observed = Outcome.NativeRejected; }
        catch (InvalidOperationException error) when (string.Equals(error.Message, "scripted capture failure", StringComparison.Ordinal))
        { observed = Outcome.CaptureFailed; }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        { observed = Outcome.Canceled; }
        return new(index, observed, disposed, alive, captured, TemporaryInputRemains(input),
            factory.LeaseReadable, inputMatched, returned);
    }

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-03. Check both the owned file and its temporary directory.</summary>
    private static bool TemporaryInputRemains(string? path) => path is null || File.Exists(path)
        || Directory.Exists(Path.GetDirectoryName(path));

    /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-03. Expose the production lease after staging has returned.</summary>
    private sealed class ObservedFactory : IViceNativeFactory
    {
        private readonly Queue<IViceNative> _instances = new();
        private readonly ViceNativeFactory _factory;
        private IViceNativeLease? _lease;

        /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-03. Keep the same real factory across repeated loads.</summary>
        internal ObservedFactory() => _factory = new((_, _) => (0, _instances.Dequeue()), TimeProvider.System,
            static (_, _) => throw new InvalidOperationException("An immediately available instance must not wait."));

        /// <summary>2026-12-12, TR-LOCKSTEP-VSF-001/ac-03. Supply the next independent native boundary.</summary>
        internal void QueueNative(IViceNative native) => _instances.Enqueue(native);

        internal bool LeaseReadable
        {
            get
            {
                try { return _lease?.Native is not null; }
                catch (ObjectDisposedException) { return false; }
            }
        }

        /// <inheritdoc />
        public async ValueTask<IViceNativeLease> AcquireAsync(ViceMachineKind machine, ViceMachineModel model,
            TimeSpan timeout, CancellationToken cancellationToken)
        {
            _lease = await _factory.AcquireAsync(machine, model, timeout, cancellationToken).ConfigureAwait(false);
            return _lease;
        }
    }
}
