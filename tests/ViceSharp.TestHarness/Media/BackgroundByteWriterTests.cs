namespace ViceSharp.TestHarness.Media;

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using ViceSharp.Core.Media;
using Xunit;

/// <summary>
/// FR-MED (review finding: blocking I/O on the emulation worker). The background
/// writer decouples the producer (emulation worker enqueuing copies) from the
/// slow consumer (socket/file writes on a dedicated thread), with ArrayPool-backed
/// payloads so there is no per-write GC churn.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the capture worker queue: FIFO payloads, complete/join, ignored late writes, default blocking behavior, deliberate drop-on-full without producer stall and isolated callback faults. Current effective canonical context: TR-MEDIA-001/ac-5. Scope: This is production capture-pipeline component coverage of emulation-worker isolation, not build tooling. Queue/fake-consumer checks do not establish a complete ffmpeg output or normal-hardware frame-loss acceptance result. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public sealed class BackgroundByteWriterTests
{
    /// <summary>Preserves the original Enqueue_ThenComplete_WritesAllPayloadsInOrder test or fixture sequence.</summary>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the capture worker queue: FIFO payloads, complete/join, ignored late writes, default blocking behavior, deliberate drop-on-full without producer stall and isolated callback faults. Current effective canonical context: TR-MEDIA-001/ac-5. Scope: This is production capture-pipeline component coverage of emulation-worker isolation, not build tooling. Queue/fake-consumer checks do not establish a complete ffmpeg output or normal-hardware frame-loss acceptance result. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void Enqueue_ThenComplete_WritesAllPayloadsInOrder()
    {
        var written = new List<byte[]>();
        var gate = new global::System.Threading.Lock();
        using var writer = new BackgroundByteWriter(
            (buf, len) => { lock (gate) written.Add(buf[..len]); }, capacity: 8, name: "test");

        for (var i = 0; i < 50; i++)
            writer.Enqueue(new byte[] { (byte)i, (byte)(i + 1) });

        writer.CompleteAndJoin(TimeSpan.FromSeconds(5));

        written.Should().HaveCount(50);
        for (var i = 0; i < 50; i++)
        {
            written[i].Should().Equal((byte)i, (byte)(i + 1));
        }
        writer.Faulted.Should().BeFalse();
    }

    /// <summary>Exercise the capture worker queue: FIFO payloads, complete/join, ignored late writes, default blocking behavior, deliberate drop-on-full without producer stall and isolated callback faults.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the capture worker queue: FIFO payloads, complete/join, ignored late writes, default blocking behavior, deliberate drop-on-full without producer stall and isolated callback faults. Current effective canonical context: TR-MEDIA-001/ac-5. Scope: This is production capture-pipeline component coverage of emulation-worker isolation, not build tooling. Queue/fake-consumer checks do not establish a complete ffmpeg output or normal-hardware frame-loss acceptance result. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void Enqueue_AfterComplete_IsIgnored()
    {
        var count = 0;
        var writer = new BackgroundByteWriter((_, _) => Interlocked.Increment(ref count), capacity: 4, name: "test");
        writer.Enqueue(new byte[] { 1 });
        writer.CompleteAndJoin(TimeSpan.FromSeconds(5));

        writer.Enqueue(new byte[] { 2 }); // after complete - dropped

        Volatile.Read(ref count).Should().Be(1);
        writer.Dispose();
    }

    /// <summary>
    /// Bug repro (emulator freezes when video recording starts): when the consumer
    /// (a stalled ffmpeg socket) stops draining, a blocking bounded queue applies
    /// back-pressure onto the producer - which is the emulation worker - freezing the
    /// emulator. A drop-on-full writer must NEVER block the producer; it drops the
    /// overflow and counts it instead.
    /// </summary>
    // xUnit1051: deliberate consumer stall + wall-clock bound to prove non-blocking;
    // TestContext-driven cancellation does not apply to the simulated stall.
#pragma warning disable xUnit1051
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the capture worker queue: FIFO payloads, complete/join, ignored late writes, default blocking behavior, deliberate drop-on-full without producer stall and isolated callback faults. Current effective canonical context: TR-MEDIA-001/ac-5. Scope: This is production capture-pipeline component coverage of emulation-worker isolation, not build tooling. Queue/fake-consumer checks do not establish a complete ffmpeg output or normal-hardware frame-loss acceptance result. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task Enqueue_WithDropPolicy_WhenConsumerStalls_NeverBlocksProducer()
    {
        using var release = new ManualResetEventSlim(false);
        using var writer = new BackgroundByteWriter(
            (_, _) => release.Wait(), capacity: 2, name: "test", dropWhenFull: true);

        // The single consumer write blocks forever, so the bounded queue saturates at
        // capacity. With drop-on-full the producer must complete the whole burst well
        // inside the timeout rather than blocking on a full queue.
        var producer = Task.Run(() =>
        {
            for (var i = 0; i < 5000; i++)
                writer.Enqueue(new byte[] { (byte)i });
        });

        var finished = await Task.WhenAny(producer, Task.Delay(TimeSpan.FromSeconds(2)));
        finished.Should().BeSameAs(producer,
            "a drop-on-full writer must not apply back-pressure to the emulation worker");
        writer.DroppedCount.Should().BeGreaterThan(0);

        release.Set(); // let the consumer drain so teardown joins promptly
        await producer; // observe completion / surface any producer exception
    }
#pragma warning restore xUnit1051

    /// <summary>
    /// The default (blocking) policy is unchanged: with a consumer that keeps up,
    /// every payload is written and nothing is dropped.
    /// </summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the capture worker queue: FIFO payloads, complete/join, ignored late writes, default blocking behavior, deliberate drop-on-full without producer stall and isolated callback faults. Current effective canonical context: TR-MEDIA-001/ac-5. Scope: This is production capture-pipeline component coverage of emulation-worker isolation, not build tooling. Queue/fake-consumer checks do not establish a complete ffmpeg output or normal-hardware frame-loss acceptance result. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void DefaultPolicy_WritesEverything_AndDropsNothing()
    {
        var count = 0;
        using var writer = new BackgroundByteWriter(
            (_, _) => Interlocked.Increment(ref count), capacity: 4, name: "test");

        for (var i = 0; i < 100; i++)
            writer.Enqueue(new byte[] { (byte)i });
        writer.CompleteAndJoin(TimeSpan.FromSeconds(5));

        Volatile.Read(ref count).Should().Be(100);
        writer.DroppedCount.Should().Be(0);
    }

    /// <summary>Exercise the capture worker queue: FIFO payloads, complete/join, ignored late writes, default blocking behavior, deliberate drop-on-full without producer stall and isolated callback faults.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the capture worker queue: FIFO payloads, complete/join, ignored late writes, default blocking behavior, deliberate drop-on-full without producer stall and isolated callback faults. Current effective canonical context: TR-MEDIA-001/ac-5. Scope: This is production capture-pipeline component coverage of emulation-worker isolation, not build tooling. Queue/fake-consumer checks do not establish a complete ffmpeg output or normal-hardware frame-loss acceptance result. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void WriteCallbackThrows_FaultsWriter_WithoutPropagatingToProducer()
    {
        var writer = new BackgroundByteWriter((_, _) => throw new InvalidOperationException("boom"), capacity: 4, name: "test");

        // Producer must never see the consumer's exception.
        var ex = Record.Exception(() =>
        {
            for (var i = 0; i < 20; i++) writer.Enqueue(new byte[] { (byte)i });
            writer.CompleteAndJoin(TimeSpan.FromSeconds(5));
        });

        ex.Should().BeNull();
        writer.Faulted.Should().BeTrue();
        writer.Dispose();
    }
}
