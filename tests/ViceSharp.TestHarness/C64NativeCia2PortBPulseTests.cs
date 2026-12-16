using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-portb-output and TEST-SNP-002/ac-01.
/// Specify the CIA2 Port B pulse at the native restore stage and its first resumed guest read.
/// </summary>
/// <remarks>
/// Expected values are from the two native PAL captures under
/// docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/cia2-portb-stock-20261216T171320Z.
/// Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 reconstructs the pulses from the
/// loaded timer OUT bits, which are set in both CIA2 timer words and clear in both CIA1 words.
/// The separate native monitor Port B operation is excluded from the guest replay.
/// </remarks>
public sealed class C64NativeCia2PortBPulseTests
{
    private sealed record ApplyReadout(long Clock, ushort Pc, byte Cia1Toggles, byte Cia1Pulses,
        byte Cia2Toggles, byte Cia2Pulses);

    private sealed record BusEvent(long SourceClock, ushort Address, byte Data);

    private sealed record ReadClose(long Clock, ushort Pc, byte Accumulator);

    private sealed record StoreClose(long Clock, ushort Pc, byte RamValue);

    private sealed record ResumeReadout(ApplyReadout Applied, BusEvent? FirstPortRead,
        ReadClose ReadClosed, BusEvent? FirstResultWrite, StoreClose StoreClosed);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-portb-output and TEST-SNP-002/ac-01.
    /// Use case: Resume the PAL CIA2 armed-pulse fixture with both timer outputs active at apply.
    /// Acceptance: Require the independent CIA pulse and toggle masks at clock 120, the first mapped
    /// CIA2 read at source clock 123 with value $5B, and its exact accumulator and RAM continuation.
    /// Reject missing, stale and misrouted pulse observations and missing or altered bus events.
    /// </summary>
    [Fact]
    public void Mock_CIA2_Port_B_requires_live_pulses_and_exact_first_guest_read()
    {
        var applied = new ApplyReadout(120, 0x8102, 0x80, 0x00, 0xC0, 0xC0);
        var read = new BusEvent(123, 0xDD01, 0x5B);
        var readClosed = new ReadClose(124, 0x8105, 0x5B);
        var write = new BusEvent(127, 0xC000, 0x5B);
        var storeClosed = new StoreClose(128, 0x8108, 0x5B);
        var observed = new ResumeReadout(applied, read, readClosed, write, storeClosed);
        AssertStockResume(observed);

        Reject(observed with { Applied = applied with { Clock = 121 } });
        Reject(observed with { Applied = applied with { Pc = 0x8100 } });
        Reject(observed with { Applied = applied with { Cia1Pulses = 0xC0, Cia2Pulses = 0x00 } });
        Reject(observed with { Applied = applied with { Cia1Pulses = 0xC0 } });
        Reject(observed with { Applied = applied with { Cia2Pulses = 0x00 } });
        Reject(observed with { Applied = applied with { Cia2Pulses = 0x40 } });
        Reject(observed with { Applied = applied with { Cia2Pulses = 0x80 } });
        Reject(observed with { Applied = applied with { Cia2Toggles = 0x80 } });

        Reject(observed with { FirstPortRead = null });
        Reject(observed with { FirstPortRead = read with { SourceClock = 122 } });
        Reject(observed with { FirstPortRead = read with { SourceClock = 124 } });
        Reject(observed with { FirstPortRead = read with { Address = 0xDC01 } });
        Reject(observed with { FirstPortRead = read with { Data = 0x1B } });
        Reject(observed with { FirstPortRead = read with { Data = 0xDB } });
        Reject(observed with { ReadClosed = readClosed with { Clock = 123 } });
        Reject(observed with { ReadClosed = readClosed with { Pc = 0x8102 } });
        Reject(observed with { ReadClosed = readClosed with { Accumulator = 0x1B } });

        Reject(observed with { FirstResultWrite = null });
        Reject(observed with { FirstResultWrite = write with { SourceClock = 128 } });
        Reject(observed with { FirstResultWrite = write with { Address = 0xC001 } });
        Reject(observed with { FirstResultWrite = write with { Data = 0x1B } });
        Reject(observed with { StoreClosed = storeClosed with { Clock = 127 } });
        Reject(observed with { StoreClosed = storeClosed with { Pc = 0x8105 } });
        Reject(observed with { StoreClosed = storeClosed with { RamValue = 0 } });

        static void Reject(ResumeReadout wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertStockResume(wrong));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-portb-output and TEST-SNP-002/ac-01.
    /// Use case: Restore the original stock CIA2 armed-pulse checkpoint on each PAL model.
    /// Acceptance: Compare the actual CIA2 stage, first guest Port B read, and result store against
    /// the same independent timeline used by the mock gate.
    /// </summary>
    /// <param name="model">The PAL model and its relative fixture subdirectory.</param>
    /// <param name="hash">The SHA-256 of that model's stock before.vsf.</param>
    /// <returns>The stock native load and managed continuation verification task.</returns>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [InlineData("c64", "DD3130FF2F07CEDEE2E499A4840EC6F5DE0EB07B26BA6FA40E9A0B7D57F8016A")]
    [InlineData("c64c", "A727B34BCCDFF0E4F1923065CA670D344B3071494349507134CD67422CC7AC27")]
    public async Task Native_stock_CIA2_Port_B_restores_live_pulses_and_first_guest_read(string model, string hash)
    {
        const string variable = "VICESHARP_C64_CIA2_PORTB_STOCK_DIR";
        string directory = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"Set {variable} to the stock CIA2 Port B fixture directory.");
        var cancellation = TestContext.Current.CancellationToken;
        byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(directory, model, "before.vsf"), cancellation)
            .ConfigureAwait(true);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(bytes)), StringComparer.Ordinal);
        var manifest = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
                new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var nativeModel = string.Equals(model, "c64c", StringComparison.Ordinal)
            ? ViceMachineModel.C64CPal : ViceMachineModel.C64Pal;
        var state = await reader.ReadReadyAsync(reader.Prepare(bytes, manifest), nativeModel, cancellation)
            .ConfigureAwait(true);
        AssertStockResume(ObserveStockResume(model, state));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-portb-output and TEST-SNP-002/ac-01.
    /// Capture Port B without a guest read during apply, then observe the CPU's LDA and STA.
    /// Sample the committed PC after each closing bus gate, at the same clock as the stock monitor.
    /// </summary>
    private static ResumeReadout ObserveStockResume(string model, C64ViceSnapshotStateBridge.State state)
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var clock = board.Clock;
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var memory = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        ApplyReadout? applied = null;
        C64ViceSnapshotStateBridge.Apply(board, state, preserveDestinationPowerContext: true, onModuleApplied: stage =>
        {
            if (string.Equals(stage, "CIA2", StringComparison.Ordinal))
            {
                Assert.Null(applied);
                var first = cia1.CaptureTimerPortB();
                var second = cia2.CaptureTimerPortB();
                applied = new ApplyReadout(clock.TotalCycles, cpu.PC, first.Toggles, first.Pulses,
                    second.Toggles, second.Pulses);
            }
        });

        var applyCapture = Assert.IsType<ApplyReadout>(applied);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var previous = execution.TransferObserver;
        BusEvent? firstPortRead = null;
        BusEvent? firstWrite = null;
        int transfers = 0;
        execution.TransferObserver = transfer =>
        {
            transfers++;
            if (transfer.Access == Mos6502.BusCycleAccess.Read && transfer.Address is 0xDC01 or 0xDD01)
                firstPortRead ??= new BusEvent(clock.TotalCycles - 1, transfer.Address, transfer.Data);
            if (transfer.Access == Mos6502.BusCycleAccess.Write)
                firstWrite ??= new BusEvent(clock.TotalCycles - 1, transfer.Address, transfer.Data);
        };

        try
        {
            clock.Step(4);
            CompleteMonitorBoundary();
            var readClosed = new ReadClose(clock.TotalCycles, cpu.PC, cpu.A);
            clock.Step(4);
            CompleteMonitorBoundary();
            var storeClosed = new StoreClose(clock.TotalCycles, cpu.PC, memory.Span[0xC000]);
            return new ResumeReadout(applyCapture, firstPortRead, readClosed, firstWrite, storeClosed);
        }
        finally
        {
            execution.TransferObserver = previous;
        }

        void CompleteMonitorBoundary()
        {
            long closingClock = clock.TotalCycles;
            int transferCount = transfers;
            Assert.True(execution.IsInstructionBoundary || execution.TryCompleteInstructionForStep());
            Assert.Equal(closingClock, clock.TotalCycles);
            Assert.Equal(transferCount, transfers);
        }
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-portb-output and TEST-SNP-002/ac-01.
    /// Compare mock observations and live stage and transfer captures with the stock timeline.
    /// </summary>
    private static void AssertStockResume(ResumeReadout observed)
    {
        Assert.Equal(new ApplyReadout(120, 0x8102, 0x80, 0x00, 0xC0, 0xC0), observed.Applied);
        Assert.Equal(new BusEvent(123, 0xDD01, 0x5B), observed.FirstPortRead);
        Assert.Equal(new ReadClose(124, 0x8105, 0x5B), observed.ReadClosed);
        Assert.Equal(new BusEvent(127, 0xC000, 0x5B), observed.FirstResultWrite);
        Assert.Equal(new StoreClose(128, 0x8108, 0x5B), observed.StoreClosed);
    }
}
