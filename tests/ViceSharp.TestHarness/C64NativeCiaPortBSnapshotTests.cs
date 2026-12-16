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

/// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-portb-output and TEST-SNP-002.</summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia-portb-output. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64NativeCiaPortBSnapshotTests
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct StartState(long Clock, ushort Pc, byte Cia1Toggles, byte Cia2Toggles,
        byte Cia1Pulses, byte Cia2Pulses);

    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct PortRead(long Clock, ushort Address, byte Value);

    private sealed record PortSequence(StartState Start, long StopClock, ushort StopPc, PortRead[] Reads, string RamBytes);

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-cia-portb-output and TEST-SNP-002.
    /// Use case: Reproduce pinned CIA timer-output reads in each saved mode.
    /// Acceptance: Reject missing or incorrect pin state, accesses, timing, and guest stores.
    /// </summary>
    [Theory]
    [InlineData("toggle")]
    [InlineData("pulse")]
    [InlineData("armed-pulse")]
    public void Mock_cia_portb_assertions_reject_incorrect_saved_pins_and_replay(string mode)
    {
        var observed = StockSequence(mode);
        AssertStockSequence(mode, observed);
        Reject(observed with { Start = observed.Start with { Clock = observed.Start.Clock - 1 } });
        Reject(observed with { Start = observed.Start with { Cia1Toggles = (byte)(observed.Start.Cia1Toggles ^ 0x40) } });
        Reject(observed with { Start = observed.Start with { Cia2Toggles = (byte)(observed.Start.Cia2Toggles ^ 0x80) } });
        Reject(observed with { Start = observed.Start with { Cia1Pulses = (byte)(observed.Start.Cia1Pulses ^ 0x40) } });
        Reject(observed with { Start = observed.Start with { Cia2Pulses = 0x80 } });
        Reject(observed with { Reads = observed.Reads[1..] });
        var reads = observed.Reads.ToArray();
        reads[0] = reads[0] with { Clock = reads[0].Clock + 1 };
        Reject(observed with { Reads = reads });
        reads[0] = observed.Reads[0] with { Address = 0xDD01 };
        Reject(observed with { Reads = reads });
        reads[0] = observed.Reads[0] with { Value = (byte)(observed.Reads[0].Value ^ 0x40) };
        Reject(observed with { Reads = reads });
        Reject(observed with { StopClock = observed.StopClock - 1 });
        Reject(observed with { StopPc = observed.Start.Pc });
        Reject(observed with { RamBytes = observed.RamBytes[..^2] + "00" });

        void Reject(PortSequence incorrect) =>
            Assert.ThrowsAny<XunitException>(() => AssertStockSequence(mode, incorrect));
    }

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-cia-portb-output and TEST-SNP-002.
    /// Use case: Continue a native save containing independent CIA timer output state.
    /// Acceptance: The real mapped reads and guest RAM match pinned VICE before and after rollback.
    /// </summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="mode">The original mode test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia-portb-output. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("c64", "toggle")]
    [InlineData("c64", "pulse")]
    [InlineData("c64", "armed-pulse")]
    [InlineData("c64c", "toggle")]
    [InlineData("c64c", "pulse")]
    [InlineData("c64c", "armed-pulse")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_replays_stock_cia_portb_outputs(string model, string mode)
    {
        string? directory = Environment.GetEnvironmentVariable("VICESHARP_C64_CIA_PORTB_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(directory), "BLOCKED: Supply the stock C64 CIA Port B checkpoints.");
        var cancellation = TestContext.Current.CancellationToken;
        using var receipt = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation));
        Assert.Equal("cc67418cba58e71d8e70fd353e9de47199ad2075", receipt.RootElement.GetProperty("pin").GetString());
        var item = Assert.Single(receipt.RootElement.GetProperty("cases").EnumerateArray(),
            entry => string.Equals(entry.GetProperty("model").GetString(), model, global::System.StringComparison.Ordinal) && string.Equals(entry.GetProperty("mode").GetString(), mode, global::System.StringComparison.Ordinal));
        string folder = Path.Combine(directory, $"{model}-{mode}");
        byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(folder, "before.vsf"), cancellation);
        Assert.Equal(item.GetProperty("before").GetProperty("file").GetProperty("Hash").GetString(),
            Convert.ToHexString(SHA256.HashData(bytes)));
        byte[] after = await File.ReadAllBytesAsync(Path.Combine(folder, "after.vsf"), cancellation);
        Assert.Equal(item.GetProperty("after").GetProperty("file").GetProperty("Hash").GetString(),
            Convert.ToHexString(SHA256.HashData(after)));
        Assert.Equal(StockSequence(mode).RamBytes, item.GetProperty("after").GetProperty("samples").GetString());

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var engine = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-cia-portb", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, bytes)), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);

        var rollback = new C64NativeSnapshotRollback(board);
        AssertStockSequence(mode, Observe());
        rollback.Restore();
        AssertStockSequence(mode, Observe());

        PortSequence Observe()
        {
            var first = cia1.CaptureTimerPortB();
            var second = cia2.CaptureTimerPortB();
            var start = new StartState(board.Clock.TotalCycles, cpu.PC, first.Toggles, second.Toggles,
                first.Pulses, second.Pulses);
            var reads = new List<PortRead>(24);
            engine.TransferObserver = transfer =>
            {
                if (transfer.Access == Mos6502.BusCycleAccess.Read && transfer.Address is 0xDC01 or 0xDD01)
                    reads.Add(new(board.Clock.TotalCycles - 1, transfer.Address, transfer.Data));
            };
            try
            {
                board.Clock.Step(192);
            }
            finally
            {
                engine.TransferObserver = null;
            }
            return new(start, board.Clock.TotalCycles, cpu.PC, reads.ToArray(), Convert.ToHexString(memory.Span.Slice(0xC000, 24)));
        }
    }

    /// <summary>2026-11-27, ac-c64-native-cia-portb-output. Fixed source-clock and register observations from the stock reloads.</summary>
    private static PortSequence StockSequence(string mode)
    {
        var (start, samples) = mode switch
        {
            "toggle" => (new StartState(117, 0x8100, 0, 0xC0, 0, 0), "DB1B5B9B1B5B5BDB5B9B9B1BDBDBDB5B9B9BDBDB5B5B1B9B"),
            "pulse" => (new StartState(117, 0x8100, 0, 0xC0, 0, 0), "DB1B1B1B1B1B5B1B1B9B1B1B5B1B1B5B1B1BDB1B1B1B1B1B"),
            "armed-pulse" => (new StartState(120, 0x8102, 0xC0, 0x80, 0xC0, 0), "1B1B1B1B1B5B1B9B1B1B1B1B9B1B1B1B1B1B1B1B1B1B1B1B"),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        var reads = Convert.FromHexString(samples).Select((value, index) =>
            new PortRead(start.Clock + 3 + index * 8, (ushort)(0xDC01 + (index % 2) * 0x100), value)).ToArray();
        return new(start, start.Clock + 192, (ushort)(start.Pc + 144), reads, samples);
    }

    /// <summary>2026-11-27, ac-c64-native-cia-portb-output. Share the assertions for mocked and real pin state and replay.</summary>
    private static void AssertStockSequence(string mode, PortSequence actual)
    {
        var expected = StockSequence(mode);
        Assert.Equal(expected.Start, actual.Start);
        Assert.Equal(expected.StopClock, actual.StopClock);
        Assert.Equal(expected.StopPc, actual.StopPc);
        Assert.Equal(expected.Reads, actual.Reads);
        Assert.Equal(expected.RamBytes, actual.RamBytes);
    }
}
