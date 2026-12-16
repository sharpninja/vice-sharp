using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-collision-latches and TEST-SNP-002.
/// Exercise the pinned VIC-II collision registers through the public restore and clock paths.
/// </summary>
/// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-collision-latches). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NativeVicCollisionSnapshotTests
{
    /// <summary>Retains the existing Latches contract declaration and behavior.</summary>
    /// <param name="Sprite">The existing Sprite input.</param>
    /// <param name="Background">The existing Background input.</param>
    /// <param name="Pending">The existing Pending input.</param>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-collision-latches). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Latches(byte Sprite, byte Background, byte Pending);
    private readonly record struct Start(long Clock, ushort Pc, byte A, byte SpriteReadback, byte BackgroundReadback,
        Latches Live, string RamBytes);
    /// <summary>Retains the existing CollisionRead contract declaration and behavior.</summary>
    /// <param name="Clock">The existing Clock input.</param>
    /// <param name="Address">The existing Address input.</param>
    /// <param name="Value">The existing Value input.</param>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-collision-latches). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct CollisionRead(long Clock, ushort Address, byte Value);
    private sealed record Witness(Start Saved, Latches AfterPeeks, Latches AfterOneClock,
        long FinalClock, ushort FinalPc, Latches Final, CollisionRead[] Reads, string RamBytes);

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-vic-collision-latches and TEST-SNP-002.
    /// Use case: Run the pinned collision continuation assertions with scripted observations.
    /// Acceptance: Reject swapped masks, stale readbacks, an early or lost pending clear, and incorrect timed reads.
    /// </summary>
    [Theory]
    [InlineData("unread", 10099, 0x8100, 0, 0x0000, 0x030700, 0x030700, "11223344", "03070000", 0)]
    [InlineData("sprite-read", 10103, 0x8103, 3, 0x0300, 0x000700, 0x000700, "11223344", "03070000", 1)]
    [InlineData("background-read", 10111, 0x8109, 7, 0x0307, 0, 0, "03223344", "03070000", 2)]
    [InlineData("sprite-clear-armed", 10099, 0x8100, 0, 0x0307, 0x03071E, 0x000700, "11223344", "00070000", 0)]
    [InlineData("background-clear-armed", 10099, 0x8100, 0, 0x0307, 0x03071F, 0x030000, "11223344", "03000000", 0)]
    public void Mock_collision_restore_rejects_wrong_latches_and_reads(string mode, int clock, int pc,
        int a, int readbacks, int live, int afterOneClock, string initialRam, string finalRam, int firstRead)
    {
        byte[] data = Convert.FromHexString(finalRam);
        CollisionRead[] scriptedReads =
        [
            new(10102, 0xD01E, data[0]), new(10110, 0xD01F, data[1]),
            new(10118, 0xD01E, data[2]), new(10126, 0xD01F, data[3])
        ];
        var start = new Start(clock, (ushort)pc, (byte)a, (byte)(readbacks >> 8), (byte)readbacks, Unpack(live), initialRam);
        var observed = new Witness(start, Unpack(live), Unpack(afterOneClock), 10131, 0x8118, default,
            scriptedReads[firstRead..], finalRam);
        AssertWitness(mode, observed);
        Reject(observed with { Saved = observed.Saved with { Clock = observed.Saved.Clock - 1 } });
        Reject(observed with { Saved = observed.Saved with { Pc = 0x8101 } });
        Reject(observed with { Saved = observed.Saved with { A = (byte)(observed.Saved.A ^ 1) } });
        Reject(observed with { Saved = observed.Saved with { SpriteReadback = (byte)(observed.Saved.SpriteReadback ^ 1) } });
        Reject(observed with { Saved = observed.Saved with { BackgroundReadback = (byte)(observed.Saved.BackgroundReadback ^ 1) } });
        Reject(observed with { Saved = observed.Saved with { Live = observed.Saved.Live with { Sprite = 0x80 } } });
        Reject(observed with { Saved = observed.Saved with { Live = observed.Saved.Live with { Background = 0x40 } } });
        Reject(observed with { Saved = observed.Saved with { Live = observed.Saved.Live with { Pending = (byte)(observed.Saved.Live.Pending ^ 1) } } });
        Reject(observed with { Saved = observed.Saved with { RamBytes = "FFFFFFFF" } });
        Reject(observed with { AfterPeeks = observed.AfterPeeks with { Sprite = 0x80 } });
        Reject(observed with { AfterOneClock = observed.AfterOneClock with { Background = 0x40 } });
        Reject(observed with { AfterOneClock = observed.AfterOneClock with { Pending = 0x1F } });
        Reject(observed with { FinalClock = observed.FinalClock + 1 });
        Reject(observed with { FinalPc = 0x8119 });
        Reject(observed with { Final = observed.Final with { Background = 0x07 } });
        Reject(observed with { Reads = observed.Reads[1..] });
        var reads = observed.Reads.ToArray();
        reads[0] = observed.Reads[0] with { Clock = observed.Reads[0].Clock + 1 };
        Reject(observed with { Reads = reads });
        reads[0] = observed.Reads[0] with { Address = (ushort)(observed.Reads[0].Address ^ 1) };
        Reject(observed with { Reads = reads });
        reads[0] = observed.Reads[0] with { Value = (byte)(observed.Reads[0].Value ^ 1) };
        Reject(observed with { Reads = reads });
        Reject(observed with { RamBytes = "FFFFFFFF" });

        void Reject(Witness incorrect) => Assert.ThrowsAny<XunitException>(() => AssertWitness(mode, incorrect));

        static Latches Unpack(int value) => new((byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-vic-collision-latches and TEST-SNP-002.
    /// Use case: Restore the stock checkpoints with unread, read, and armed collision clear states.
    /// Acceptance: Peeks preserve state and the clocked guest repeats the pinned reads, including after rollback.
    /// </summary>
    /// <param name="model">The existing model input.</param>
    /// <param name="mode">The existing mode input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-collision-latches). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Theory]
    [InlineData("c64", "unread")]
    [InlineData("c64", "sprite-read")]
    [InlineData("c64", "background-read")]
    [InlineData("c64", "sprite-clear-armed")]
    [InlineData("c64", "background-clear-armed")]
    [InlineData("c64c", "unread")]
    [InlineData("c64c", "sprite-read")]
    [InlineData("c64c", "background-read")]
    [InlineData("c64c", "sprite-clear-armed")]
    [InlineData("c64c", "background-clear-armed")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_continues_stock_collision_reads(string model, string mode)
    {
        string? directory = Environment.GetEnvironmentVariable("VICESHARP_C64_VIC_COLLISION_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(directory), "BLOCKED: Supply the stock VIC-II collision checkpoints.");
        var cancellation = TestContext.Current.CancellationToken;
        using var receipt = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation));
        Assert.Equal("cc67418cba58e71d8e70fd353e9de47199ad2075", receipt.RootElement.GetProperty("pin").GetString());
        var item = Assert.Single(receipt.RootElement.GetProperty("cases").EnumerateArray(),
            entry => string.Equals(entry.GetProperty("model").GetString(), model, global::System.StringComparison.Ordinal) && string.Equals(entry.GetProperty("mode").GetString(), mode, global::System.StringComparison.Ordinal));
        byte[] bytes = await ReadSnapshot("before");
        await ReadSnapshot("after");
        var expected = StockWitness(mode);
        Assert.Equal(expected.RamBytes, item.GetProperty("after").GetProperty("samples").GetString());
        Assert.Equal(expected.FinalClock, item.GetProperty("after").GetProperty("clock").GetInt64());
        Assert.Equal(expected.FinalPc, item.GetProperty("after").GetProperty("pc").GetUInt16());

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var engine = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var memory = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-vic-collision", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, bytes)), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);

        var rollback = new C64NativeSnapshotRollback(board);
        AssertWitness(mode, Observe());
        rollback.Restore();
        AssertWitness(mode, Observe());

        Task<byte[]> ReadSnapshot(string stage) => BanachReadCollisionSnapshotAsync(stage, directory, model, mode, item, cancellation);

        Latches ReadLatches()
        {
            var state = vic.CaptureEventLatches();
            return new(state.SpriteSprite, state.SpriteBackground, state.PendingCollisionClear);
        }

        Witness Observe() => BanachObserveVicCollisions(vic, board, cpu, memory, engine, expected, ReadLatches);
    }

    /// <summary>2026-11-27, ac-c64-native-vic-collision-latches. Observations independently captured from pinned x64sc.</summary>
    private static Witness StockWitness(string mode)
    {
        var (saved, result, firstRead) = mode switch
        {
            "unread" => (new Start(10099, 0x8100, 0, 0, 0, new(3, 7, 0), "11223344"), "03070000", 0),
            "sprite-read" => (new Start(10103, 0x8103, 3, 3, 0, new(0, 7, 0), "11223344"), "03070000", 1),
            "background-read" => (new Start(10111, 0x8109, 7, 3, 7, new(0, 0, 0), "03223344"), "03070000", 2),
            "sprite-clear-armed" => (new Start(10099, 0x8100, 0, 3, 7, new(3, 7, 0x1E), "11223344"), "00070000", 0),
            "background-clear-armed" => (new Start(10099, 0x8100, 0, 3, 7, new(3, 7, 0x1F), "11223344"), "03000000", 0),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        var first = saved.Live.Pending switch
        {
            0x1E => new Latches(0, saved.Live.Background, 0),
            0x1F => new Latches(saved.Live.Sprite, 0, 0),
            _ => saved.Live
        };
        var reads = Convert.FromHexString(result).Select((value, index) =>
            new CollisionRead(10102 + index * 8, (ushort)(0xD01E + index % 2), value)).Skip(firstRead).ToArray();
        return new(saved, saved.Live, first, 10131, 0x8118, new Latches(0, 0, 0), reads, result);
    }

    /// <summary>2026-11-27, ac-c64-native-vic-collision-latches. Share the assertions between the scripted and clocked runs.</summary>
    private static void AssertWitness(string mode, Witness actual)
    {
        var expected = StockWitness(mode);
        Assert.Equal(expected.Saved, actual.Saved);
        Assert.Equal(expected.AfterPeeks, actual.AfterPeeks);
        Assert.Equal(expected.AfterOneClock, actual.AfterOneClock);
        Assert.Equal(expected.FinalClock, actual.FinalClock);
        Assert.Equal(expected.FinalPc, actual.FinalPc);
        Assert.Equal(expected.Final, actual.Final);
        Assert.Equal(expected.Reads, actual.Reads);
        Assert.Equal(expected.RamBytes, actual.RamBytes);
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="vic">The existing vic input.</param>
    /// <param name="board">The existing board input.</param>
    /// <param name="cpu">The existing cpu input.</param>
    /// <param name="memory">The existing memory input.</param>
    /// <param name="engine">The existing engine input.</param>
    /// <param name="expected">The existing expected input.</param>
    /// <param name="ReadLatches">The existing ReadLatches input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-collision-latches). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static Witness BanachObserveVicCollisions(Mos6569 vic, IMachine board, Mos6502 cpu, IMemory memory, Mos6502.CycleExecution engine, Witness expected, Func<Latches> ReadLatches) {

            var live = ReadLatches();
            var registers = vic.CaptureSnapshotState().Registers;
            var saved = new Start(board.Clock.TotalCycles, cpu.PC, cpu.A, registers[0x1E], registers[0x1F],
                live, Convert.ToHexString(memory.Span.Slice(0xC000, 4)));
            Assert.Equal(live.Sprite, board.Bus.Peek(0xD01E));
            Assert.Equal(live.Background, board.Bus.Peek(0xD01F));
            var afterPeeks = ReadLatches();
            List<CollisionRead> reads = [];
            Latches first;
            engine.TransferObserver = transfer =>
            {
                if (transfer.Access == Mos6502.BusCycleAccess.Read && transfer.Address is 0xD01E or 0xD01F)
                    reads.Add(new(board.Clock.TotalCycles - 1, transfer.Address, transfer.Data));
            };
            try
            {
                board.Clock.Step();
                first = ReadLatches();
                board.Clock.Step((int)(expected.FinalClock - expected.Saved.Clock - 1));
            }
            finally
            {
                engine.TransferObserver = null;
            }
            return new(saved, afterPeeks, first, board.Clock.TotalCycles, cpu.PC, ReadLatches(), reads.ToArray(),
                Convert.ToHexString(memory.Span.Slice(0xC000, 4)));
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="stage">The existing stage input.</param>
    /// <param name="directory">The existing directory input.</param>
    /// <param name="model">The existing model input.</param>
    /// <param name="mode">The existing mode input.</param>
    /// <param name="item">The existing item input.</param>
    /// <param name="cancellation">The existing cancellation input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-collision-latches). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static async Task<byte[]> BanachReadCollisionSnapshotAsync(string stage, string directory, string model, string mode, JsonElement item, CancellationToken cancellation) {

            string path = Path.Combine(directory, $"{model}-{mode}", $"{stage}.vsf");
            byte[] file = await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true);
            Assert.Equal(item.GetProperty(stage).GetProperty("file").GetProperty("Hash").GetString(),
                Convert.ToHexString(SHA256.HashData(file)));
            return file;
        
    }
}
