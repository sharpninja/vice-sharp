using System.Buffers.Binary;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-board-rom. Check the optional stock ROM module and live C64 overlays.</summary>
public sealed class C64NativeBoardRomTests
{
    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Optional stock roms replace visible overlays and roll back.Copy only the stock-loaded images into the CPU and VIC-II views, and restore the exact previous views on rollback.</summary>
    /// Acceptance:
    [Theory]
    [InlineData("c64", ViceMachineModel.C64Pal)]
    [InlineData("c64c", ViceMachineModel.C64CPal)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Optional_stock_roms_replace_visible_overlays_and_roll_back(string profile, ViceMachineModel model)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var file = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf");
        byte[] stock = await File.ReadAllBytesAsync(file, cancellation);
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var manifest = new ViceSnapshotManifest(ViceMachineKind.C64Sc, []);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile, trapDriveMask: 1 << 8);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var bus = board.Bus;
        bus.Write(0, 7);
        bus.Write(1, 3); // Map KERNAL, BASIC and character ROM.
        // Character ROM is visible to VIC-II in banks 0 and 2.
        memory.RestoreVicBanks(memory.CaptureVicBanks() with { Phi1Bank = 0, Phi2Bank = 0 });
        var original = Observe();
        var rollback = new C64NativeSnapshotRollback(board);

        const int headerSize = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        byte[] module = new byte[headerSize + 0x5000];
        "C64ROM"u8.CopyTo(module);
        BinaryPrimitives.WriteInt32LittleEndian(module.AsSpan(18), module.Length);
        module[headerSize] = 0xa1;
        module[headerSize + 0x2000] = 0xb2;
        module[headerSize + 0x4000] = 0xc3;
        new byte[] { 0x20, 0x97, 0xee }.CopyTo(module, headerSize + 0xd24);
        var staged = await reader.ReadReadyAsync(reader.Prepare([.. stock, .. module], manifest), model, cancellation);
        var rom = Assert.IsType<NativeBoardRomImages>(staged.Rom);
        byte[] exported = [.. rom.Kernal, .. rom.Basic, .. rom.Character];
        Assert.Equal(module.AsSpan(headerSize).ToArray(), exported);
        memory.RestoreNativeRomImages(rom);
        Assert.Equal(((byte)0xa1, (byte)0xb2, (byte)0xc3, (byte)0xc3, (byte)0x20, (byte)0x02), Observe());

        var absent = await reader.ReadReadyAsync(reader.Prepare(stock, manifest), model, cancellation);
        Assert.Null(absent.Rom);
        memory.RestoreNativeRomImages(absent.Rom);
        Assert.Equal(((byte)0xa1, (byte)0xb2, (byte)0xc3, (byte)0xc3, (byte)0x20, (byte)0x02), Observe());
        rollback.Restore();
        Assert.Equal(original, Observe());

        BinaryPrimitives.WriteInt32LittleEndian(module.AsSpan(18), module.Length - 1);
        var shortRom = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
            reader.Prepare([.. stock, .. module.AsSpan(0, module.Length - 1)], manifest));
        Assert.Equal(ViceSnapshotErrorCode.InvalidLength, shortRom.Code);
        Assert.Equal(original, Observe());

        (byte Kernal, byte Basic, byte Char, byte VicChar, byte Data, byte Fetch) Observe() =>
            (bus.Peek(0xe000), bus.Peek(0xa000), bus.Peek(0xd000), memory.ReadVideoMemory(0x1000),
                bus.Peek(0xed24), bus.ReadInstruction(0xed24, 0xed24));
    }
}
