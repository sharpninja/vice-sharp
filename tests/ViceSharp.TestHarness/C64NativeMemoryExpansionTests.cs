using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Text;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-memhacks-readout. Source-derived expansion snapshot cases.</summary>
public sealed class C64NativeMemoryExpansionTests
{
    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Installs each live board mapping and rolls back.2026-11-27, ac-c64-native-memhacks-board-map. Exercise shared board RAM and I/O with all installed devices.</summary>
    /// Acceptance:
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public void Installs_each_live_board_mapping_and_rolls_back()
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard();
        var bus = board.Bus;
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        bus.Write(0, 0x07);
        bus.Write(1, 0x37);
        memory.Span[0x0400] = 0x01;
        memory.Span[0x1200] = 0x02;

        byte[] piaRam = new byte[0x40000];
        piaRam[0x0400 + 0x4000] = 0x10;
        piaRam[0x0000 + 0x8000] = 0x11;
        piaRam[0x0000 + 0xC000] = 0x12;
        piaRam[0x0000 + 0x10000] = 0x13;
        piaRam[0x0400 + 0x38000] = 0xD1;
        var pia = new C64NativeMemoryExpansion(C64MemoryExpansionKind.C64_256K, 0xDF80,
            0, 2, 0, 0, 0, false, 0x38000, 0x38000, [0x55, 0x21, 4, 0x11, 0xC3, 4],
            [1, 2, 3, 4], ImmutableArray.Create(piaRam));
        memory.RestoreNativeMemoryExpansion(pia);
        Assert.Equal(0x10, bus.Read(0x0400));
        Assert.Equal(0x11, bus.Read(0x4000));
        Assert.Equal(0x12, bus.Read(0x8000));
        Assert.Equal(0x13, bus.Read(0xC000));
        Assert.Equal(0xD1, memory.ReadVideoMemory(0x0400));
        Assert.Equal(0x21, bus.Read(0xDF84));
        bus.Write(0xDF81, 0);
        Assert.Equal(0x55, bus.Read(0xDF80));
        bus.Write(0xDF80, 0x66);
        Assert.Equal(0x66, bus.Read(0xDF80));
        Assert.Equal(0x10, bus.Read(0x0400));
        var original = new C64NativeSnapshotRollback(board);
        bus.Write(0x0400, 0xE1);
        AssertPlusSixtyMapping(memory, bus);
        AssertPlus256Mapping(memory, bus);
        memory.RestoreNativeMemoryExpansion(null);
        Assert.Equal(0x02, bus.Read(0x1200));

        original.Restore();
        Assert.Equal(0x66, bus.Read(0xDF80));
        Assert.Equal(0x10, bus.Read(0x0400));
        Assert.Equal(0xD1, memory.ReadVideoMemory(0x0400));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Reads three distinct stock memory expansions.Read each stock module variant through the pinned native loader and detach the live mapping.</summary>
    /// Acceptance:
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-01, ac-02, ac-03, ac-04, ac-05, ac-06, ac-07, ac-c64c-ready-sid-bus-restore, ac-c64-physical-ram-and-port-latches, ac-native-snapshot-redirected-stdout, ac-c64-sid-export-preserves-restored-latch, ac-c64-vic-matrix-cursor-restore, ac-native-restore-after-session-close, ac-c64-virtual-drive-rollback, ac-c64-iec-channel-rollback, ac-c64-reu-rollback, ac-c64-reu-grant-rollback, ac-c1541-media-rotation-rollback, ac-c1541-via-timer-rollback, ac-c1541-ram-coordinator-rollback, ac-c1541-iec-ownership-rollback, ac-c1541-processor-bus-rollback, ac-c64-native-reu-boundary, ac-c64-native-reu-apply, ac-c64-native-reu-preflight, ac-c64-native-tape-boundary, ac-c64-native-tape-play-apply, ac-c64-native-tape-sense, ac-c64-native-tape-zero-gap, ac-c64-native-tape-long-gap, ac-c64-standalone-clock-rollback, ac-c64-native-cia-serial, ac-c64-native-cia-interrupt-pipeline, ac-c64-native-cia2-nmi-ownership, ac-c64-native-cia-tod, ac-c64-native-resid-voice-state, ac-c64-native-c1541-cpu-export, ac-c64-native-c1541-via-export, ac-c64-native-c1541-clock-schedule, ac-c64-native-c1541-vsync, ac-c64-native-c1541-cia2-iec, ac-c64-native-c1541-cpu-install, ac-c64-native-c1541-via-install, ac-c64-native-c1541-irq-entry, ac-c64-native-c1541-irq-vector, ac-c64-native-c1541-pending-irq, ac-c64-native-c1541-iec-restore, ac-c64-native-c1541-mechanism-export, ac-c64-native-c1541-mechanism-install, ac-c64-native-c1541-live-rotation-export, ac-c64-native-c1541-first-pcr-rotation, ac-c64-native-c1541-first-port-b-rotation, ac-c64-native-c1541-guest-via2-resume, ac-c64-native-c1541-taken-branch-resume, ac-c64-native-c1541-absolute-pcr-store, ac-c64-native-c1541-absolute-port-b-read, ac-c64-native-c1541-ca2-consumes-byte-ready-edge, ac-c64-native-public-ready-restore, ac-c64-native-tape-session-projection, ac-c64-native-public-reu-restore, ac-c64-native-public-1541-topology, ac-c64-native-c1541-gcr-tracks, ac-c64-native-c1541-gcr-read-circuit, ac-c64-native-c1541-write-protect-export, ac-c64-native-c1541-gcr-port-b, ac-c64-native-c1541-gcr-port-a, ac-c64-native-c1541-gcr-write, ac-c64-native-c1541-gcr-seek, ac-c64-native-c1541-branch-so, ac-c64-native-c1541-status-so, ac-c64-native-c1541-bit-so, ac-c64-native-c1541-immediate-so, ac-c64-native-c1541-mapped-alu-so, ac-c64-native-c1541-rmw-alu-so, ac-c64-native-c1541-stack-sequence, ac-mos6502-shared-jsr-operands, ac-c64-native-public-1541-gcr, ac-c64-native-saved-opcode-irq, ac-c64-native-vic-raster-irq, ac-c64-native-cia1-input-restore, ac-c64-native-glue-bank-alarm, ac-c64-native-tape-port-selection, ac-c64-native-cia-portb-output, ac-c64-native-vic-collision-latches, ac-c64-native-vic-sprite-continuation, ac-c64-native-vic-light-pen, ac-c64-native-vic-draw-continuation, ac-c64-native-fsdrive-filename, ac-c64-native-cia2-fast-iec-loopback, ac-c64-native-empty-datasette-motor-stop, ac-c64-native-mounted-datasette-delayed-stop, ac-c64-native-joyport-selectors, ac-vic20-native-fsdrive-filename, ac-vic20-native-board-rom, ac-vic20-native-1540-export, ac-vic20-true-drive-iec, ac-vic20-native-public-ready-restore, ac-c64-native-memhacks-readout, ac-c64-native-memhacks-board-map, ac-native-userport-selection, ac-native-tape-record-write-pin, ac-c64-native-board-rom, ac-c64-native-cia-cnt-input, ac-c64-native-resid-model-boundary, ac-c64-native-vic-vertical-scroll, ac-vic20-native-standard-cart, ac-vic20-native-maincpu-released-irq, ac-vic20-native-maincpu-pending-nmi, ac-vic20-native-maincpu-empty-trap, ac-c64-native-port-charge, ac-native-empty-c2n-keeps-start-alarm, ac-native-c2n-rollback-rewinds-read-cursor, ac-native-cia-snapshot-flag-ack, ac-c64-native-gcr-archive-slot-count, ac-vic20-native-ready-host-branch-clocks, ac-native-c64-host-interrupt-resume, ac-c64-native-saved-jam, ac-native-snapshot-log-channel, ac-native-c64-managed-restore-order). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Reads_three_distinct_stock_memory_expansions()
    {
        var cancellation = TestContext.Current.CancellationToken;
        byte[] fixture = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory,
            "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf"), cancellation);
        var validator = new ViceVsfEnvelopeValidator();
        var manifest = new ViceSnapshotManifest(ViceMachineKind.C64Sc, []);
        var original = validator.Validate(fixture, ViceMachineKind.C64Sc, manifest);
        var selector = Assert.Single(original.Modules, entry => string.Equals(entry.Name, "C64MEMHACKS", StringComparison.Ordinal));
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), validator);
        Assert.Null((await Read(fixture)).MemoryExpansion);

        byte[] pia = [0x55, 0x21, 0x04, 0x11, 0xC3, 0x04];
        byte[] segments = [1, 2, 3, 12];
        byte[] bigRam = Enumerable.Range(0, 0x40000).Select(i => unchecked((byte)(i * 17 + (i >> 8)))).ToArray();
        byte[] sixtyRam = bigRam.AsSpan(0, 0xF000).ToArray();
        var c64 = Assert.IsType<C64NativeMemoryExpansion>(await ReadExpansion(1, "C64_256K", 0,
            [0x00, 0xDE, .. pia, 2, .. segments], bigRam));
        AssertReadPiaExpansion(c64, pia, segments, bigRam);

        var sixty = Assert.IsType<C64NativeMemoryExpansion>(await ReadExpansion(2, "PLUS60K", 1,
            [0x40, 0xD0, 1], sixtyRam));
        Assert.Equal(C64MemoryExpansionKind.Plus60K, sixty.Kind);
        Assert.Equal(0xD040, sixty.IoBase);
        Assert.Equal(1, sixty.Register);
        Assert.Equal(sixtyRam, sixty.Ram.ToArray());

        var plus = Assert.IsType<C64NativeMemoryExpansion>(await ReadExpansion(3, "PLUS256K", 1,
            [0xDB, 2, 3, 1, 1], bigRam));
        AssertReadPlusExpansion(plus, bigRam);
        Assert.Null((await Read(fixture)).MemoryExpansion);

        async ValueTask<C64NativeSnapshotDevices> Read(byte[] bytes)
        {
            var input = reader.Prepare(bytes, manifest);
            var staged = await reader.ReadReadyAsync(input, ViceMachineModel.C64CPal, cancellation).ConfigureAwait(true);
            return Assert.IsType<C64NativeSnapshotDevices>(staged.Continuation);
        }

        async ValueTask<C64NativeMemoryExpansion?> ReadExpansion(byte kind, string moduleName, byte minor,
            byte[] registers, byte[] ram)
        {
            const int headerLength = ViceVsfEnvelopeValidator.ModuleHeaderLength;
            byte[] bytes = new byte[fixture.Length + headerLength + registers.Length + ram.Length];
            fixture.CopyTo(bytes, 0);
            bytes[selector.Offset + headerLength] = kind;
            int offset = fixture.Length;
            Encoding.ASCII.GetBytes(moduleName, bytes.AsSpan(offset, 16));
            bytes[offset + 17] = minor;
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + 18), bytes.Length - offset);
            registers.CopyTo(bytes, offset + headerLength);
            ram.CopyTo(bytes, offset + headerLength + registers.Length);
            return (await Read(bytes).ConfigureAwait(true)).MemoryExpansion;
        }
    }

    /// <summary>Checks the original PLUS60K live mapping before the PLUS256K installation.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-memhacks-board-map. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="memory">Original memory value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="bus">Original bus value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertPlusSixtyMapping(C64MemoryMap memory, IBus bus)
    {

        byte[] sixtyRam = new byte[0xF000];
        sixtyRam[0x0200] = 0xA0;
        memory.RestoreNativeMemoryExpansion(new(C64MemoryExpansionKind.Plus60K, 0xD040,
            1, 0, 0, 0, 0, false, -1, -1, [], [], ImmutableArray.Create(sixtyRam)));
        Assert.Equal(0x01, bus.Read(0x0400));
        Assert.Equal(0xA0, bus.Read(0x1200));
        Assert.Equal(0x01, memory.ReadVideoMemory(0x0400));
        Assert.Equal(0xFF, bus.Read(0xD040));
        Assert.Equal(0x80, bus.Peek(0xD0FF));
        bus.Write(0xD041, 0);
        Assert.Equal(0x02, bus.Read(0x1200));
    }

    /// <summary>Checks the same PLUS256K RAM, video mapping and protected register operations.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-memhacks-board-map. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="memory">Original memory value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="bus">Original bus value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertPlus256Mapping(C64MemoryMap memory, IBus bus)
    {

        byte[] plusRam = new byte[0x40000];
        plusRam[0x30400] = 0xC3;
        plusRam[0x11200] = 0xC1;
        plusRam[0x20400] = 0xD2;
        plusRam[0x10400] = 0xD3;
        var plus = new C64NativeMemoryExpansion(C64MemoryExpansionKind.Plus256K, 0xD100,
            0x4B, 0, 2, 3, 1, false, -1, -1, [], [], ImmutableArray.Create(plusRam));
        memory.RestoreNativeMemoryExpansion(plus);
        Assert.Equal(0xC3, bus.Read(0x0400));
        Assert.Equal(0xC1, bus.Read(0x1200));
        Assert.Equal(0x01, memory.ReadVideoMemory(0x0400));
        bus.Write(0xD100, 0x4B); // Same logical video bank leaves stock physical mapping alone.
        Assert.Equal(0x01, memory.ReadVideoMemory(0x0400));
        bus.Write(0xD1FF, 0x57); // Select video bank 1 and write-protect the register.
        Assert.Equal(0xD3, memory.ReadVideoMemory(0x0400));
        bus.Write(0xD100, 0x4B);
        Assert.Equal(0x57, bus.Peek(0xD100));
        Assert.Equal(0xD3, memory.ReadVideoMemory(0x0400));
        Assert.NotEqual(0, bus.Read(0xA000)); // BASIC remains selected over expansion RAM.
    }

    /// <summary>Checks the unchanged PIA expansion fields returned by the original native read.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-memhacks-board-map. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="c64">Original c64 value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="pia">Original pia value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="segments">Original segments value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="bigRam">Original bigRam value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertReadPiaExpansion(C64NativeMemoryExpansion c64, byte[] pia, byte[] segments, byte[] bigRam)
    {
        Assert.Equal(C64MemoryExpansionKind.C64_256K, c64.Kind);
        Assert.Equal(0xDF80, c64.IoBase);
        Assert.Equal(pia, c64.PiaRegisters.ToArray());
        Assert.Equal(segments, c64.CpuSegments.ToArray());
        Assert.Equal(2, c64.CiaBank);
        Assert.Equal(0x38000, c64.VideoPhi1Base);
        Assert.Equal(0x38000, c64.VideoPhi2Base);
        Assert.Equal(bigRam, c64.Ram.ToArray());
    }

    /// <summary>Checks the unchanged PLUS256K export fields while native read closures remain in place.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-memhacks-board-map. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="plus">Original plus value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="bigRam">Original bigRam value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertReadPlusExpansion(C64NativeMemoryExpansion plus, byte[] bigRam)
    {
        Assert.Equal(C64MemoryExpansionKind.Plus256K, plus.Kind);
        Assert.Equal(0xDB, plus.Register);
        Assert.Equal(2, plus.VideoBank);
        Assert.Equal(3, plus.LowBank);
        Assert.Equal(1, plus.HighBank);
        Assert.True(plus.WriteProtected);
        Assert.Equal(-1, plus.VideoPhi1Base);
        Assert.Equal(-1, plus.VideoPhi2Base);
        Assert.Equal(bigRam, plus.Ram.ToArray());
    }
}
