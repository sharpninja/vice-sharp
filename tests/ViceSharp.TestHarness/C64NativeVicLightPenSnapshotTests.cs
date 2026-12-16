using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-light-pen and TEST-SNP-002.
/// Verify the stock pending and latched VIC-II light-pen cases through public restore.
/// </summary>
/// <remarks>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64NativeVicLightPenSnapshotTests
{
    private readonly record struct Pen(bool Low, bool Triggered, byte X, byte Y, byte Extra, int Countdown, byte Irq, bool IrqHeld);
    private readonly record struct Checkpoint(long Clock, ushort Pc, Pen State);
    private sealed record Witness(Checkpoint Before, Pen FirstClock, Checkpoint After, string Samples);

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-vic-light-pen and TEST-SNP-002.
    /// Use case: Script independent stock input, beam trigger and IRQ observations on each PAL chip.
    /// Acceptance: Wrong input levels, trigger times, coordinates, IRQ and guest stores are rejected.
    /// </summary>
    [Theory]
    [InlineData("c64", "idle", 43, 0x8100, false, false, 0, 0, 0, false, 46, 1, 0, true, "0000702EF8")]
    [InlineData("c64", "armed", 43, 0x8100, true, false, 0, 2, 1, true, 126, 0, 2, false, "7E00F87E70")]
    [InlineData("c64", "released-armed", 43, 0x8100, false, false, 0, 2, 1, true, 126, 0, 2, false, "7E00F87E70")]
    [InlineData("c64", "latched", 45, 0x8101, true, true, 126, 0, 0, true, 126, 0, 2, false, "7E00F87E70")]
    [InlineData("c64c", "idle", 43, 0x8100, false, false, 0, 0, 0, false, 45, 1, 0, true, "0000702DF8")]
    [InlineData("c64c", "armed", 43, 0x8100, true, false, 0, 1, 1, true, 125, 0, 1, false, "7D00F87D70")]
    [InlineData("c64c", "released-armed", 43, 0x8100, false, false, 0, 1, 1, true, 125, 0, 1, false, "7D00F87D70")]
    [InlineData("c64c", "latched", 45, 0x8101, true, true, 125, 0, 0, true, 125, 0, 1, false, "7D00F87D70")]
    public void Mock_stock_light_pen_assertions_reject_wrong_schedule_and_irq(string model, string mode, int clock, int pc,
        bool low, bool latched, int x, int extra, int countdown, bool firstFired, int finalX, int finalY,
        int finalExtra, bool finalIrq, string samples)
    {
        var start = new Pen(low, latched, (byte)x, 0, (byte)extra, countdown, latched ? (byte)0x88 : (byte)0, latched);
        var first = new Pen(low, firstFired, firstFired ? (byte)finalX : (byte)0, 0, 0, 0,
            firstFired ? (byte)0x88 : (byte)0, firstFired);
        var end = new Pen(true, true, (byte)finalX, (byte)finalY, (byte)finalExtra, 0,
            finalIrq ? (byte)0x88 : (byte)0, finalIrq);
        var observed = new Witness(new(clock, (ushort)pc, start), first, new(103, 0x812E, end), samples);
        var expected = Stock(model, mode);
        AssertWitness(expected, observed);
        Reject(observed with { Before = observed.Before with { Clock = clock + 1 } });
        Reject(observed with { Before = observed.Before with { Pc = (ushort)(pc - 1) } });
        RejectStart(start with { Low = !start.Low });
        RejectStart(start with { Triggered = !start.Triggered });
        RejectStart(start with { X = (byte)(start.X ^ 1) });
        RejectStart(start with { Y = 1 });
        RejectStart(start with { Extra = (byte)(start.Extra ^ 1) });
        RejectStart(start with { Countdown = start.Countdown + 1 });
        Reject(observed with { FirstClock = first with { Triggered = !first.Triggered } });
        Reject(observed with { FirstClock = first with { Countdown = 1 } });
        Reject(observed with { FirstClock = first with { Irq = (byte)(first.Irq ^ 0x08) } });
        Reject(observed with { After = observed.After with { State = end with { IrqHeld = !end.IrqHeld } } });
        Reject(observed with { After = observed.After with { State = end with { Extra = (byte)(end.Extra ^ 1) } } });
        Reject(observed with { After = observed.After with { Clock = 104 } });
        Reject(observed with { After = observed.After with { Pc = 0x812F } });
        Reject(observed with { Samples = "FFFFFFFFFF" });

        void Reject(Witness wrong) => Assert.ThrowsAny<XunitException>(() => AssertWitness(expected, wrong));
        void RejectStart(Pen wrong) => Reject(observed with { Before = observed.Before with { State = wrong } });
    }

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-vic-light-pen and TEST-SNP-002.
    /// Use case: Replay idle, armed, released-armed, and latched snapshots on both PAL boards.
    /// Acceptance: The public restore, next beam clock, mapped guest registers, IRQ and rollback agree with native VICE.
    /// </summary>
    [Theory]
    [InlineData("c64", "idle")]
    [InlineData("c64", "armed")]
    [InlineData("c64", "released-armed")]
    [InlineData("c64", "latched")]
    [InlineData("c64c", "idle")]
    [InlineData("c64c", "armed")]
    [InlineData("c64c", "released-armed")]
    [InlineData("c64c", "latched")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_continues_stock_light_pen(string model, string mode)
    {
        string? directory = Environment.GetEnvironmentVariable("VICESHARP_C64_LIGHT_PEN_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(directory), "BLOCKED: Supply the stock C64 light-pen checkpoints.");
        var cancellation = TestContext.Current.CancellationToken;
        byte[] receiptBytes = await File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation);
        Assert.Equal("217C8EFEFF492D7530B9C7FB6D855B5D17C3E595533D9D0BE89FFBE56F859955",
            Convert.ToHexString(SHA256.HashData(receiptBytes)));
        using var receipt = JsonDocument.Parse(receiptBytes);
        var item = Assert.Single(receipt.RootElement.GetProperty("cases").EnumerateArray(),
            row => global::System.String.Equals(row.GetProperty("model").GetString(), model, global::System.StringComparison.Ordinal) && global::System.String.Equals(row.GetProperty("mode").GetString(), mode, global::System.StringComparison.Ordinal));
        byte[] before = await ReadSnapshotAsync("before");
        await ReadSnapshotAsync("after");
        var expected = Stock(model, mode);
        Assert.Equal(expected.Samples, item.GetProperty("after").GetProperty("samples").GetString());

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var memory = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-vic-light-pen", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, before)), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);

        var rollback = new C64NativeSnapshotRollback(board);
        AssertWitness(expected, Observe());
        rollback.Restore();
        AssertWitness(expected, Observe());

        async Task<byte[]> ReadSnapshotAsync(string stage)
        {
            string path = Path.Combine(directory, $"{model}-{mode}", $"{stage}.vsf");
            byte[] bytes = await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true);
            Assert.Equal(item.GetProperty(stage).GetProperty("file").GetProperty("Hash").GetString(),
                Convert.ToHexString(SHA256.HashData(bytes)));
            return bytes;
        }

        Pen Sample()
        {
            var state = vic.CaptureEventLatches();
            Assert.Equal(state.LightPenX, board.Bus.Peek(0xD013));
            Assert.Equal(state.LightPenY, board.Bus.Peek(0xD014));
            return new Pen(state.LightPenState, state.LightPenTriggered, state.LightPenX, state.LightPenY,
                state.LightPenExtraBits, state.LightPenCountdown, (byte)(board.Bus.Peek(0xD019) & 0x8F),
                vic.CaptureIrqPipeline().LineHeld);
        }

        Witness Observe()
        {
            var start = new Checkpoint(board.Clock.TotalCycles, cpu.PC, Sample());
            board.Clock.Step();
            var first = Sample();
            board.Clock.Step(expected.After.Clock - expected.Before.Clock - 1);
            return new(start, first, new(board.Clock.TotalCycles, cpu.PC, Sample()),
                Convert.ToHexString(memory.Span.Slice(0xC000, 5)));
        }
    }

    /// <summary>2026-11-27, ac-c64-native-vic-light-pen. Expected state from the clock-43 and clock-45 stock reloads.</summary>
    private static Witness Stock(string model, string mode)
    {
        bool idle = global::System.String.Equals(mode, "idle", global::System.StringComparison.Ordinal);
        bool latched = global::System.String.Equals(mode, "latched", global::System.StringComparison.Ordinal);
        bool armed = mode is "armed" or "released-armed";
        bool low = mode is "armed" or "latched";
        bool is6569 = global::System.String.Equals(model, "c64", global::System.StringComparison.Ordinal);
        byte offset = is6569 ? (byte)2 : (byte)1;
        byte x = is6569 ? (byte)0x7E : (byte)0x7D;
        byte laterX = is6569 ? (byte)0x2E : (byte)0x2D;
        var start = new Pen(low, latched, latched ? x : (byte)0, 0, armed ? offset : (byte)0, armed ? 1 : 0,
            latched ? (byte)0x88 : (byte)0, latched);
        var first = idle ? start : new Pen(low, true, x, 0, 0, 0, 0x88, true);
        var end = new Pen(true, true, idle ? laterX : x, idle ? (byte)1 : (byte)0, idle ? (byte)0 : offset,
            0, idle ? (byte)0x88 : (byte)0, idle);
        byte[] samples = idle ? [0, 0, 0x70, laterX, 0xF8] : [x, 0, 0xF8, x, 0x70];
        return new(new(latched ? 45 : 43, latched ? (ushort)0x8101 : (ushort)0x8100, start), first,
            new(103, 0x812E, end), Convert.ToHexString(samples));
    }

    /// <summary>2026-11-27, ac-c64-native-vic-light-pen. Share the assertions on mock, real and rollback observations.</summary>
    private static void AssertWitness(Witness expected, Witness actual)
    {
        Assert.Equal(expected.Before, actual.Before);
        Assert.Equal(expected.FirstClock, actual.FirstClock);
        Assert.Equal(expected.After, actual.After);
        Assert.Equal(expected.Samples, actual.Samples);
    }
}
