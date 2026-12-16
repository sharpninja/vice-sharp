using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-raster-irq and TEST-SNP-002.
/// Compare the installed native VIC-II IRQ state and its resumed guest acknowledgment.
/// </summary>
/// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-raster-irq). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NativeVicRasterIrqTests
{
    private sealed record RasterCheckpoint(long Clock, ushort Pc, ushort LiveRaster, ushort Compare,
        bool Triggered, byte IrqRegister, byte IrqMask, bool Held, bool LineHeld, uint[] Sources);

    private sealed record HandlerCheckpoint(long Clock, ushort Pc, byte StackPointer, ushort ReturnPc,
        byte SuccessorValue, byte HandlerValue);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// 2026-11-27, ac-c64-native-vic-raster-irq. Use case: Apply the stock paused VIC and CPU
    /// observations to the public assertions. Acceptance: A missing or falsely synthesized
    /// source, an overwritten compare, a wrong IRQ stamp or a failed acknowledgment is rejected.
    /// </summary>
    [Fact]
    public void Mock_raster_resume_rejects_wrong_irq_ownership_and_acknowledgment()
    {
        const uint vicSource = 3;
        var pending = new RasterCheckpoint(393, 0x8071, 6, 5, false, 0xF1, 0xF1, true, true, [vicSource]);
        var acknowledged = new RasterCheckpoint(420, 0x900B, 6, 5, false, 0x70, 0xF1, false, false, []);
        AssertRaster(pending, vicSource, pending: true);
        AssertRaster(acknowledged, vicSource, pending: false);

        foreach (var wrong in new[]
        {
            pending with { LiveRaster = 5 }, pending with { Compare = 6 },
            pending with { Triggered = true }, pending with { IrqRegister = 0x71 },
            pending with { IrqMask = 0xF0 }, pending with { Held = false },
            pending with { LineHeld = false }, pending with { Sources = [5] },
            pending with { Sources = [vicSource, 5] }
        })
            Assert.ThrowsAny<XunitException>(() => AssertRaster(wrong, vicSource, pending: true));

        foreach (var wrong in new[]
        {
            acknowledged with { Clock = 419 }, acknowledged with { Pc = 0x9006 },
            acknowledged with { IrqRegister = 0xF1 }, acknowledged with { Sources = [vicSource] }
        })
            Assert.ThrowsAny<XunitException>(() => AssertRaster(wrong, vicSource, pending: false));

        AssertTiming(315, 78, true);
        Assert.ThrowsAny<XunitException>(() => AssertTiming(393, 78, true));
        Assert.ThrowsAny<XunitException>(() => AssertTiming(315, 0, true));
        Assert.ThrowsAny<XunitException>(() => AssertTiming(315, 78, false));

        var fetch = new Mos6502.BusCycleTransfer(Mos6502.BusCycleAccess.Read, 0x8071, 0xEE);
        AssertFirst(394, fetch);
        Assert.ThrowsAny<XunitException>(() => AssertFirst(395, fetch));
        Assert.ThrowsAny<XunitException>(() => AssertFirst(394, fetch with { Access = Mos6502.BusCycleAccess.DummyRead }));

        var handler = new HandlerCheckpoint(414, 0x9006, 0xFA, 0x8074, 1, 1);
        AssertHandler(handler);
        Assert.ThrowsAny<XunitException>(() => AssertHandler(handler with { ReturnPc = 0x8071 }));
        Assert.ThrowsAny<XunitException>(() => AssertHandler(handler with { HandlerValue = 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertHandler(handler with { Pc = 0x8074 }));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// 2026-11-27, ac-c64-native-vic-raster-irq. Use case: Restore both exact stock PAL files
    /// through the public service. Acceptance: The VIC sources retain their original VIC and MAINCPU
    /// fields, and the guest clears the original raster IRQ only at the pinned acknowledgment.
    /// </summary>
    /// <param name="profile">The existing profile input.</param>
    /// <param name="variable">The existing variable input.</param>
    /// <param name="armedHash">The existing armedHash input.</param>
    /// <param name="acknowledgedHash">The existing acknowledgedHash input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-raster-irq). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Theory]
    [InlineData("c64", "VICESHARP_C64_RASTER_IRQ_VSF_DIR",
        "745211809FFB51D0A9F63B314D9DE4C9DC2EF3A49DA59F3AFCA972EFEC2A623C",
        "36367ADD5C4BE52F071F6FDAC7E7088193F8A18DAD3944BC394FA7C98E5BE717")]
    [InlineData("c64c", "VICESHARP_C64C_RASTER_IRQ_VSF_DIR",
        "C16D2AE4503F6BE4A1BA95F62C8C098C660B9DEAA2D85A1C7457A44E6980A344",
        "D6E7D769821147152F82EC3237266AD2E54238190BCB7734C2F759E52D5C8F9F")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_preserves_the_stock_raster_irq(
        string profile, string variable, string armedHash, string acknowledgedHash)
    {
        string directory = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"Set {variable} to the stock raster IRQ checkpoint folder.");
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var irq = Assert.IsType<InterruptLine>(Assert.Single(vic.ConnectedLines));
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession($"raster-irq-{profile}", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var cancellation = TestContext.Current.CancellationToken;

        await RestoreAsync("after-cli.vsf", armedHash, 393, 0x8071);
        AssertRaster(Sample(), vic.SourceId.Value, pending: true);
        var timing = clock.CaptureStagedInterruptClocks();
        AssertTiming(timing.IrqAssertClock, timing.IrqDelay, timing.IrqPending);
        Assert.False(irq.PendingRisingEdge);
        BanachObserveRasterIrqHandler(execution, clock, cpu, ram);
        Assert.True(clock.LiveIrqAsserted);
        clock.Step(6);
        AssertRaster(Sample(), vic.SourceId.Value, pending: false);

        await RestoreAsync("after-cli.vsf", armedHash, 393, 0x8071);
        Assert.True(clock.LiveIrqAsserted);
        await RestoreAsync("after-raster-ack.vsf", acknowledgedHash, 420, 0x900B);
        AssertRaster(Sample(), vic.SourceId.Value, pending: false);
        Assert.False(irq.PendingRisingEdge);

        RasterCheckpoint Sample()
        {
            var compare = vic.CaptureRasterCompare();
            return new(clock.TotalCycles, cpu.PC, vic.CurrentRasterLine,
                compare.Line, compare.Triggered, board.Bus.Peek(0xD019), board.Bus.Peek(0xD01A),
                vic.CaptureIrqPipeline().LineHeld, clock.LiveIrqAsserted, irq.CaptureSources());
        }

        Task RestoreAsync(string fileName, string sha256, long savedClock, ushort pc) => BanachRestoreRasterIrqAsync(fileName, sha256, savedClock, pc, directory, cancellation, session, service);
    }

    /// <summary>2026-11-27, TEST-SNP-002. Check both the logical latch and exact physical line ownership.</summary>
    private static void AssertRaster(RasterCheckpoint actual, uint vicSource, bool pending)
    {
        Assert.Equal(pending ? 393L : 420L, actual.Clock);
        Assert.Equal(pending ? (ushort)0x8071 : (ushort)0x900B, actual.Pc);
        Assert.Equal((ushort)6, actual.LiveRaster);
        Assert.Equal((ushort)5, actual.Compare);
        Assert.False(actual.Triggered);
        Assert.Equal(pending ? (byte)0xF1 : (byte)0x70, actual.IrqRegister);
        Assert.Equal((byte)0xF1, actual.IrqMask);
        Assert.Equal(pending, actual.Held);
        Assert.Equal(pending, actual.LineHeld);
        Assert.Equal(pending ? new[] { vicSource } : Array.Empty<uint>(), actual.Sources.AsEnumerable());
    }

    /// <summary>2026-11-27, TEST-SNP-002. Observe the original restored IRQ assertion and eligibility.</summary>
    private static void AssertTiming(long? stamp, uint delay, bool pending)
    {
        Assert.Equal(315L, stamp);
        Assert.Equal(78U, delay);
        Assert.True(pending);
    }

    /// <summary>2026-11-27, TEST-SNP-002. Match the VICE post-CLI normal fetch before the IRQ frame.</summary>
    private static void AssertFirst(long clock, Mos6502.BusCycleTransfer transfer)
    {
        Assert.Equal(394, clock);
        Assert.Equal(new Mos6502.BusCycleTransfer(Mos6502.BusCycleAccess.Read, 0x8071, 0xEE), transfer);
    }

    /// <summary>2026-11-27, TEST-SNP-002. Match the independent stock boundary and handler observations.</summary>
    private static void AssertHandler(HandlerCheckpoint actual) =>
        Assert.Equal(new HandlerCheckpoint(414, 0x9006, 0xFA, 0x8074, 1, 1), actual);

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="fileName">The existing fileName input.</param>
    /// <param name="sha256">The existing sha256 input.</param>
    /// <param name="savedClock">The existing savedClock input.</param>
    /// <param name="pc">The existing pc input.</param>
    /// <param name="directory">The existing directory input.</param>
    /// <param name="cancellation">The existing cancellation input.</param>
    /// <param name="session">The existing session input.</param>
    /// <param name="service">The existing service input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-raster-irq). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static async Task BanachRestoreRasterIrqAsync(string fileName, string sha256, long savedClock, ushort pc, string directory, CancellationToken cancellation, EmulatorRuntimeSession session, ISnapshotService service) {

            string path = Path.Combine(directory, fileName);
            byte[] bytes = await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true);
            Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(bytes)));
            ulong generation = session.SnapshotMutationGeneration;
            var result = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
                new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, bytes)), cancellation).ConfigureAwait(true);
            Assert.True(result.Status.Code == RpcStatusCode.Ok, result.Status.Message);
            Assert.NotNull(result.EmulatorStatus);
            Assert.Equal((savedClock, pc, generation + 1),
                (result.EmulatorStatus.Cycle, result.EmulatorStatus.Pc, session.SnapshotMutationGeneration));
            Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true))));
        
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="execution">The existing execution input.</param>
    /// <param name="clock">The existing clock input.</param>
    /// <param name="cpu">The existing cpu input.</param>
    /// <param name="ram">The existing ram input.</param>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64-native-vic-raster-irq). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static void BanachObserveRasterIrqHandler(Mos6502.CycleExecution execution, SystemClock clock, Mos6502 cpu, IMemory ram) {

        List<Mos6502.BusCycleTransfer> first = [];
        execution.TransferObserver = first.Add;
        try
        {
            clock.Step();
        }
        finally
        {
            execution.TransferObserver = null;
        }
        AssertFirst(clock.TotalCycles, Assert.Single(first));
        clock.Step(20);
        AssertHandler(new(clock.TotalCycles, cpu.PC, cpu.S, (ushort)(ram.Span[0x01FC] | (ram.Span[0x01FD] << 8)),
            ram.Span[0xC000], ram.Span[0xC001]));

    }
}
