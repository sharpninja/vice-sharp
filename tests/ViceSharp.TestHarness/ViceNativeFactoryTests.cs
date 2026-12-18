using NSubstitute;
using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Source-independent tests for
/// the approved non-blocking native lease lifetime and virtual clock.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-03. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class ViceNativeFactoryTests
{
    private enum Fixture
    {
        BusyUntilDeadline,
        CanceledBetweenAttempts,
        CanceledAsNativeReturns,
        IndependentMachineLeases
    }

    private sealed record Observation(string Outcome, int ElapsedMilliseconds, int[] Attempts,
        int ReturnedC64, int ReturnedVic20, int Released);

    /// <summary>
    /// Use case: Acquisition mock rejects timeout cancellation and ownership errors.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Prove the lease assertions
    /// detect an overshot deadline, an extra native call after cancellation,
    /// leaked ownership, or treating the native DLLs as one singleton.
    /// </summary>
    [Fact]
    public void Acquisition_mock_rejects_timeout_cancellation_and_ownership_errors()
    {
        var busy = new Observation("NativeBusy", 10000,
            Enumerable.Range(0, 400).Select(index => index * 25).ToArray(), 0, 0, 0);
        var canceled = new Observation("Canceled", 50, [0, 25], 0, 0, 0);
        var raced = new Observation("Canceled", 0, [0], 0, 0, 1);
        var overlap = new Observation("Acquired", 0, [0, 0], 1, 1, 2);
        Check(Fixture.BusyUntilDeadline, busy, busy with
        {
            ElapsedMilliseconds = 10025,
            Attempts = [.. busy.Attempts, 10000]
        });
        Check(Fixture.CanceledBetweenAttempts, canceled, canceled with { Attempts = [0, 25, 50] });
        Check(Fixture.CanceledAsNativeReturns, raced, raced with { Released = 0 });
        Check(Fixture.IndependentMachineLeases, overlap, overlap with { ReturnedVic20 = 0, Released = 1 });

        static void Check(Fixture fixture, Observation scripted, Observation bad)
        {
            AssertAcquisition(fixture, scripted);
            Assert.ThrowsAny<XunitException>(() => AssertAcquisition(fixture, bad));
        }
    }

    /// <summary>
    /// Use case: Busy Singleton Times Out In Ten Seconds Without Indefinite Native Wait.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Verify the native busy deadline on a virtual clock.
    /// </summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-03. This source maintenance does not authorize acceptance.</para></remarks>
    [Fact]
    public async Task BusySingleton_TimesOutInTenSecondsWithoutIndefiniteNativeWait()
    {
        var clock = new LeaseClock();
        var attempts = new List<int>();
        var factory = new ViceNativeFactory((machine, selector) =>
        {
            Assert.Equal((ViceMachineKind.C64Sc, "c64c"), (machine, selector));
            attempts.Add(clock.Milliseconds);
            return (1, null);
        }, clock, clock.Delay);

        var failure = await Assert.ThrowsAsync<ViceSnapshotCompatibilityException>(async () =>
            await (factory.AcquireAsync(ViceMachineKind.C64Sc, ViceMachineModel.C64CPal,
                TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).ConfigureAwait(true));
        AssertAcquisition(Fixture.BusyUntilDeadline,
            new(failure.Code.ToString(), clock.Milliseconds, [.. attempts], 0, 0, 0));
    }

    /// <summary>
    /// Use case: Cancellation During Acquisition Releases All Resources.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Cancel a waiting acquisition before another native attempt.
    /// </summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-03. This source maintenance does not authorize acceptance.</para></remarks>
    [Fact]
    public async Task CancellationDuringAcquisition_ReleasesAllResources()
    {
        var clock = new LeaseClock();
        var attempts = new List<int>();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var factory = new ViceNativeFactory((_, _) =>
        {
            attempts.Add(clock.Milliseconds);
            return (1, null);
        }, clock, async (duration, cancellationToken) =>
        {
            await (clock.Delay(duration, cancellationToken)).ConfigureAwait(true);
            if (clock.Milliseconds == 50)
                stop.Cancel();
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await (factory.AcquireAsync(ViceMachineKind.C64Sc, ViceMachineModel.C64Pal,
                TimeSpan.FromSeconds(10), stop.Token)).ConfigureAwait(true));
        AssertAcquisition(Fixture.CanceledBetweenAttempts, new("Canceled", clock.Milliseconds, [.. attempts], 0, 0, 0));
    }

    /// <summary>
    /// Use case: Cancellation As Native Returns Destroys The Transient Instance.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Cancel at the handoff and release the new lease before returning.
    /// </summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-03. This source maintenance does not authorize acceptance.</para></remarks>
    [Fact]
    public async Task CancellationAsNativeReturns_DestroysTheTransientInstance()
    {
        var clock = new LeaseClock();
        var attempts = new List<int>();
        var native = Substitute.For<IViceNative>();
        int released = 0;
        native.When(value => value.Dispose()).Do(_ => released++);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var factory = new ViceNativeFactory((_, _) =>
        {
            attempts.Add(clock.Milliseconds);
            stop.Cancel();
            return (0, native);
        }, clock, clock.Delay);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await (factory.AcquireAsync(ViceMachineKind.C64Sc, ViceMachineModel.C64Pal,
                TimeSpan.FromSeconds(10), stop.Token)).ConfigureAwait(true));
        AssertAcquisition(Fixture.CanceledAsNativeReturns, new("Canceled", clock.Milliseconds, [.. attempts], 0, 0, released));
    }

    /// <summary>
    /// Use case: C64 And Vic20 Leases Can Overlap And Release Once Each.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Keep simultaneous leases in separate native machines.
    /// </summary>
    [Fact]
    public async Task C64AndVic20LeasesCanOverlapAndReleaseOnceEach()
    {
        var clock = new LeaseClock();
        var attempts = new List<int>();
        var c64 = Substitute.For<IViceNative>();
        var vic20 = Substitute.For<IViceNative>();
        int released = 0;
        c64.When(value => value.Dispose()).Do(_ => released++);
        vic20.When(value => value.Dispose()).Do(_ => released++);
        var factory = new ViceNativeFactory((machine, selector) =>
        {
            attempts.Add(clock.Milliseconds);
            return (machine, selector) switch
            {
                (ViceMachineKind.C64Sc, "c64ntsc") => (0, c64),
                (ViceMachineKind.Vic20, "vic20ntsc") => (0, vic20),
                _ => throw new InvalidOperationException($"Unexpected native model {selector}.")
            };
        }, clock, clock.Delay);

        var token = TestContext.Current.CancellationToken;
        await using var first = await factory.AcquireAsync(ViceMachineKind.C64Sc, ViceMachineModel.C64Ntsc,
            TimeSpan.FromSeconds(10), token);
        await using var second = await factory.AcquireAsync(ViceMachineKind.Vic20, ViceMachineModel.Vic20Ntsc,
            TimeSpan.FromSeconds(10), token);
        Assert.Same(c64, first.Native);
        Assert.Same(vic20, second.Native);
        Assert.Equal(0, released);
        await second.DisposeAsync();
        await first.DisposeAsync();
        await first.DisposeAsync();
        AssertAcquisition(Fixture.IndependentMachineLeases, new("Acquired", clock.Milliseconds, [.. attempts], 1, 1, released));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Advance only when the managed factory requests an async delay.</summary>
    private sealed class LeaseClock : TimeProvider
    {
        public int Milliseconds { get; private set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Milliseconds;

        public Task Delay(TimeSpan duration, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Milliseconds += (int)duration.TotalMilliseconds;
            return Task.CompletedTask;
        }
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Verify every attempt time and native handle disposition.</summary>
    private static void AssertAcquisition(Fixture fixture, Observation actual)
    {
        Observation expected = fixture switch
        {
            Fixture.BusyUntilDeadline => new("NativeBusy", 10000,
                Enumerable.Range(0, 400).Select(index => index * 25).ToArray(), 0, 0, 0),
            Fixture.CanceledBetweenAttempts => new("Canceled", 50, [0, 25], 0, 0, 0),
            Fixture.CanceledAsNativeReturns => new("Canceled", 0, [0], 0, 0, 1),
            Fixture.IndependentMachineLeases => new("Acquired", 0, [0, 0], 1, 1, 2),
            _ => throw new ArgumentOutOfRangeException(nameof(fixture))
        };
        Assert.Equal(expected.Outcome, actual.Outcome);
        Assert.Equal(expected.ElapsedMilliseconds, actual.ElapsedMilliseconds);
        Assert.Equal(expected.Attempts, actual.Attempts);
        Assert.Equal((expected.ReturnedC64, expected.ReturnedVic20, expected.Released),
            (actual.ReturnedC64, actual.ReturnedVic20, actual.Released));
    }
}
