using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Serial;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-fsdrive-filename and TEST-SNP-002.
/// Compare the original filename workspace and the next KERNAL transfer with pinned VICE.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia2-fast-iec-loopback, TR-LOCKSTEP-VSF-001/ac-c64-native-fsdrive-filename. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64NativeFsDriveSnapshotTests
{
    private const string Pin = "cc67418cba58e71d8e70fd353e9de47199ad2075";
    private const string ReceiptHash = "0DB4A1E3F70CC68E896C428165AD67F4810AF92CAC7C40948C76A147B31148BA";
    private sealed record Frame(ushort PC, int Cursor, string Buffer);
    private sealed record Stock(Frame Initial, Frame Continued, long InitialClock, byte[] Original,
        byte[] Reloaded, byte[] AfterWrites);
    private sealed record FastIecObservation(byte Initial, byte UnchangedWrite, string GuestReads, byte Undump, byte Rollback);

    /// <summary>2026-11-27, TEST-SNP-002. Exercise all four stock buffer states on both PAL C64s.</summary>
    public static TheoryData<string, string> Cases => new()
    {
        { "c64", "idle" }, { "c64", "short" }, { "c64", "full" }, { "c64", "spent" },
        { "c64c", "idle" }, { "c64c", "short" }, { "c64c", "full" }, { "c64c", "spent" }
    };

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock filename buffer rejects incomplete or early serial updates.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-fsdrive-filename.
    /// Decode raw stock reloads with a scripted provider and reject lost cursor or inactive bytes.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Mock_filename_buffer_rejects_incomplete_or_early_serial_updates(string model, string scenario)
    {
        var stock = await ReadStockAsync(model, scenario);
        var initial = ReadScripted(stock.Reloaded);
        var continued = ReadScripted(stock.AfterWrites);
        Assert.Equal(ReadScripted(stock.Original), initial);
        AssertFrame(stock.Initial, initial);
        AssertFrame(stock.Continued, continued);

        // KERNAL CIOUT buffers the second byte $46. The emulated
        // FSDRIVE receives the already buffered $45 and grows at most to 255.
        byte[] predicted = Convert.FromHexString(initial.Buffer);
        int cursor = initial.Cursor;
        if (cursor < 255)
            predicted[cursor++] = 0x45;
        AssertFrame(stock.Continued, new(0x8300, cursor, Convert.ToHexString(predicted)));
        Assert.ThrowsAny<XunitException>(() => AssertFrame(stock.Continued, continued with { PC = initial.PC }));
        Assert.ThrowsAny<XunitException>(() => AssertFrame(stock.Continued, continued with { Cursor = continued.Cursor + 1 }));
        Assert.ThrowsAny<XunitException>(() => AssertFrame(stock.Continued, continued with { Buffer = continued.Buffer[..510] }));
        predicted[255] ^= 0x80;
        Assert.ThrowsAny<XunitException>(() => AssertFrame(stock.Continued, continued with { Buffer = Convert.ToHexString(predicted) }));
        predicted[255] ^= 0x80;
        predicted[0] ^= 0x01;
        Assert.ThrowsAny<XunitException>(() => AssertFrame(stock.Continued, continued with { Buffer = Convert.ToHexString(predicted) }));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native public restore resumes stock filename buffer.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-fsdrive-filename.
    /// Use the public native snapshot service and execute the unmodified stock KERNAL program.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_resumes_stock_filename_buffer(string model, string scenario)
    {
        var stock = await ReadStockAsync(model, scenario);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model, trapDriveMask: 1 << 8);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var serial = Assert.IsType<VirtualDriveServer>(memory.SerialDrive);
        var trap = Assert.IsType<KernalSerialTrap>(memory.SerialTrap);
        // Pinned VICE uses a present filesystem device at unit 8. A blank
        // virtual disk makes that device present on the managed board as well.
        var disk = new D64Image(new byte[D64Image.DiskSize35Track]);
        disk.Format();
        board.Devices.GetAll<IecDrive>().Single(drive => drive.DriveNumber == 8).InsertDisk(disk.RawData);
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-fsdrive", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, stock.Original)), TestContext.Current.CancellationToken);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        Assert.Equal(stock.InitialClock, board.Clock.TotalCycles);
        AssertFrame(stock.Initial, Observe());
        var rollback = new C64NativeSnapshotRollback(board);
        RunGuest();
        AssertFrame(stock.Continued, Observe());
        // Consume the current name and change its first byte, including in
        // the saturated case where the guest itself could not append bytes.
        serial.Unlisten(0x28, 0xF0);
        serial.Open(0x28, 0xF0);
        serial.Write(0x28, 0xF0, 0x7F);
        Assert.Equal((byte)0x7F, serial.CaptureFilename().Buffer[0]);
        rollback.Restore();
        AssertFrame(stock.Initial, Observe());
        RunGuest();
        AssertFrame(stock.Continued, Observe());

        Frame Observe()
        {
            var saved = serial.CaptureFilename();
            return new(cpu.PC, saved.Cursor, Convert.ToHexString(saved.Buffer.AsSpan()));
        }

        void RunGuest()
        {
            const int maxInstructions = 800;
            for (int step = 0; step < maxInstructions && cpu.PC != stock.Continued.PC; step++)
                board.StepInstruction();
            var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
            var latches = trap.CaptureCheckpoint();
            Assert.True(cpu.PC == stock.Continued.PC,
                $"Expected PC {stock.Continued.PC:X4}, saw {cpu.PC:X4}, JAM={execution.IsJammed}, "
                + $"device={latches.ActiveDevice}, secondary={latches.Secondary:X2}, "
                + $"status={memory.Span[0x90]:X2}, BSOUR={memory.Span[0x95]:X2}.");
        }
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock fast iec pins reject stale inputs and snapshot writes.2026-11-27, ac-c64-native-cia2-fast-iec-loopback. Exercise the source-derived witness and its negative controls.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_fast_iec_pins_reject_stale_inputs_and_snapshot_writes()
    {
        // c64cia2.c inverts (PRA | ~DDRA). iecbus.c moves its CLK and
        // DATA bits to PA6 and PA7, while the low six bits stay local to CIA2.
        byte[] writes = [0x00, 0x10, 0x20, 0x30, 0x30];
        var pins = new byte[writes.Length];
        for (int index = 0; index < writes.Length; index++)
        {
            byte direction = index == writes.Length - 1 ? (byte)0x00 : (byte)0x38;
            int output = writes[index] | ~direction;
            pins[index] = (byte)((output & 0x3F) | ((~output & 0x30) << 2));
        }
        var expected = new FastIecObservation(0xC0, 0xC0, "C79767373F", 0, 0xC0);
        var actual = new FastIecObservation(0xC0, 0xC0, Convert.ToHexString(pins), 0, 0xC0);
        AssertFastIec(expected, actual);
        Reject(actual with { Initial = 0x40 });
        Reject(actual with { UnchangedWrite = 0 });
        Reject(actual with { GuestReads = "C76797373F" });
        Reject(actual with { GuestReads = "C7976737" });
        Reject(actual with { Undump = 0xC0 });
        Reject(actual with { Rollback = 0 });
        void Reject(FastIecObservation wrong) => Assert.ThrowsAny<XunitException>(() => AssertFastIec(expected, wrong));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native public restore matches stock fast iec pins.2026-11-27, ac-c64-native-cia2-fast-iec-loopback. Bind the stock CIA2 witness to each public PAL restore.</summary>
    /// Acceptance:
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="hash">The original hash test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia2-fast-iec-loopback, TR-LOCKSTEP-VSF-001/ac-c64-native-fsdrive-filename. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("c64", "D3A9BD0AA4C454B636584E5F6D4757D02AAA970E86F52D8B5948554E91711D33")]
    [InlineData("c64c", "0698798DD9C1D14DE36FF43A31EB9F48DBDB9D4D712FC2536243037ED68564BA")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_matches_stock_fast_iec_pins(string model, string hash)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string? path = Environment.GetEnvironmentVariable("VICESHARP_C64_FAST_IEC_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(path), "Supply the captured stock CIA2 pin witness directory.");
        byte[] recorded = await File.ReadAllBytesAsync(Path.Combine(path,
            $"native-c64-fsdrive-cia2-pins-r1-{model}", "pin-readback.vsf"), cancellation);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(recorded)));
        var stock = await ReadStockAsync(model, "short");
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model, trapDriveMask: 1 << 8);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-fast-iec", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var request = new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, stock.Original));
        await RestoreStock();
        byte initial = ReadSerialPins();
        board.Bus.Write(0xDD00, cia2.PortAOutputLatch);
        byte unchanged = ReadSerialPins();
        var rollback = new C64NativeSnapshotRollback(board);

        // Use the exact instructions and recorded reads from the same stock snapshot.
        const int programLength = 63;
        ReadRam(recorded, 0x8200, programLength).AsSpan().CopyTo(memory.Span[0x8200..]);
        for (int instructions = 0; instructions < 40 && cpu.PC != 0x8300; instructions++)
            board.StepInstruction();
        Assert.Equal((ushort)0x8300, cpu.PC);
        string reads = Convert.ToHexString(memory.Span.Slice(0xC000, 5));
        await RestoreStock();
        byte undump = ReadSerialPins();
        rollback.Restore();
        AssertFastIec(new(0xC0, 0xC0, Convert.ToHexString(ReadRam(recorded, 0xC000, 5)), 0, 0xC0),
            new(initial, unchanged, reads, undump, ReadSerialPins()));

        byte ReadSerialPins() => (byte)(board.Bus.Peek(0xDD00) & 0xC0);
        async Task RestoreStock()
        {
            var restored = await (service.RestoreSnapshotAsync(request, cancellation)).ConfigureAwait(true);
            Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        }
    }

    /// <summary>2026-11-27, ac-c64-native-cia2-fast-iec-loopback. Compare all source-observable pin states.</summary>
    private static void AssertFastIec(FastIecObservation expected, FastIecObservation actual)
    {
        Assert.Equal(expected, actual);
    }

    /// <summary>2026-11-27, ac-c64-native-cia2-fast-iec-loopback. Read physical C64MEM RAM from the unchanged stock witness.</summary>
    /// <param name="snapshot">The original snapshot test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="address">The original address test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="count">The original count test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia2-fast-iec-loopback, TR-LOCKSTEP-VSF-001/ac-c64-native-fsdrive-filename. This source maintenance does not authorize acceptance.</para></remarks>
    private static byte[] ReadRam(byte[] snapshot, int address, int count)
    {
        for (int offset = 58; offset < snapshot.Length;)
        {
            var module = snapshot.AsSpan(offset);
            int length = BinaryPrimitives.ReadInt32LittleEndian(module[18..]);
            Assert.InRange(length, 22, module.Length);
            if (string.Equals(Encoding.ASCII.GetString(module[..16]).TrimEnd('\0'), "C64MEM", global::System.StringComparison.Ordinal))
                return module[..length].Slice(26 + address, count).ToArray();
            offset += length;
        }
        throw new InvalidDataException("Stock pin witness is missing C64MEM.");
    }

    /// <summary>2026-11-27, TEST-SNP-002. Make the raw stock data immutable at the witness boundary.</summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="scenario">The original scenario test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia2-fast-iec-loopback, TR-LOCKSTEP-VSF-001/ac-c64-native-fsdrive-filename. This source maintenance does not authorize acceptance.</para></remarks>
    private static async Task<Stock> ReadStockAsync(string model, string scenario)
    {
        var token = TestContext.Current.CancellationToken;
        string? directory = Environment.GetEnvironmentVariable("VICESHARP_C64_FSDRIVE_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(directory), "Supply the stock FSDRIVE checkpoint directory.");
        byte[] receipt = await (File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), token)).ConfigureAwait(true);
        Assert.Equal(ReceiptHash, Convert.ToHexString(SHA256.HashData(receipt)));
        using var json = JsonDocument.Parse(receipt);
        Assert.Equal(Pin, json.RootElement.GetProperty("pin").GetString());
        var item = Assert.Single(json.RootElement.GetProperty("cases").EnumerateArray(),
            row => string.Equals(row.GetProperty("model").GetString(), model, global::System.StringComparison.Ordinal) && string.Equals(row.GetProperty("scenario").GetString(), scenario, global::System.StringComparison.Ordinal));
        var initial = item.GetProperty("saved");
        var afterWrites = item.GetProperty("afterWrites");
        return new(FromJson(initial), FromJson(afterWrites), initial.GetProperty("clock").GetInt64(),
            await (ReadFileAsync(initial)).ConfigureAwait(true), await (ReadFileAsync(item.GetProperty("reloaded"))).ConfigureAwait(true), await (ReadFileAsync(afterWrites)).ConfigureAwait(true));

        static Frame FromJson(JsonElement item) => new(item.GetProperty("pc").GetUInt16(),
            item.GetProperty("cursor").GetInt32(), item.GetProperty("buffer").GetString()!);

        async Task<byte[]> ReadFileAsync(JsonElement item)
        {
            var file = item.GetProperty("file");
            byte[] bytes = await (File.ReadAllBytesAsync(file.GetProperty("Path").GetString()!, token)).ConfigureAwait(true);
            Assert.Equal(file.GetProperty("Hash").GetString(), Convert.ToHexString(SHA256.HashData(bytes)));
            return bytes;
        }
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-fsdrive-filename. Parse the scripted fixture independently
    /// from the production bridge using the pinned serial/fsdrive.c snapshot fields.
    /// </summary>
    /// <param name="bytes">The original bytes test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia2-fast-iec-loopback, TR-LOCKSTEP-VSF-001/ac-c64-native-fsdrive-filename. This source maintenance does not authorize acceptance.</para></remarks>
    private static Frame ReadScripted(byte[] bytes)
    {
        ushort? pc = null;
        ushort? cursor = null;
        string? buffer = null;
        for (int offset = 58; offset < bytes.Length;)
        {
            var remaining = bytes.AsSpan(offset);
            int length = BinaryPrimitives.ReadInt32LittleEndian(remaining[18..]);
            Assert.InRange(length, 22, remaining.Length);
            string name = Encoding.ASCII.GetString(remaining[..16]).TrimEnd('\0');
            var body = remaining[22..length];
            if (string.Equals(name, "MAINCPU", global::System.StringComparison.Ordinal))
                pc = BinaryPrimitives.ReadUInt16LittleEndian(body[12..]);
            if (string.Equals(name, "FSDRIVE", global::System.StringComparison.Ordinal))
            {
                Assert.Equal(258, body.Length);
                Assert.Equal((byte)0, remaining[16]);
                Assert.Equal((byte)0, remaining[17]);
                buffer = Convert.ToHexString(body[..256]);
                cursor = BinaryPrimitives.ReadUInt16LittleEndian(body[256..]);
            }
            offset += length;
        }
        Assert.NotNull(pc);
        Assert.NotNull(cursor);
        Assert.NotNull(buffer);
        return new(pc.Value, cursor.Value, buffer);
    }

    /// <summary>2026-11-27, ac-c64-native-fsdrive-filename. Compare the full filename workspace at each boundary.</summary>
    private static void AssertFrame(Frame expected, Frame actual)
    {
        Assert.Equal(expected.PC, actual.PC);
        Assert.Equal(expected.Cursor, actual.Cursor);
        Assert.Equal(expected.Buffer, actual.Buffer);
    }
}
