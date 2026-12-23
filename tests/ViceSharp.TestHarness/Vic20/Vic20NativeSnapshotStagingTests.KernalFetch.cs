using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    private const ushort NativeKernalProbeAddress = 0xFFE0;

    /// <summary>2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-kernal-fetch-rom. Reject conflated data and translated KERNAL views and an incorrect upper limit.</summary>
    [Fact]
    public void Mock_native_kernal_view_distinguishes_mapped_data_from_cpu_fetch()
    {
        AssertNativeKernalViews((0x08, 0xF7, false));
        Assert.ThrowsAny<XunitException>(() => AssertNativeKernalViews((0x08, 0x08, false)));
        Assert.ThrowsAny<XunitException>(() => AssertNativeKernalViews((0xF7, 0xF7, false)));
        Assert.ThrowsAny<XunitException>(() => AssertNativeKernalViews((0x08, 0xF7, true)));
    }

    /// <summary>2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-kernal-fetch-rom. Verify both native ROM views through each CPU translation mode and after rollback.</summary>
    [Theory]
    [InlineData("vic20", ViceMachineModel.Vic20Pal, false, "E71F21ED110E36BA6510E003356024F163C63E6E3061B60AF527F851C6FCC761")]
    [InlineData("vic20", ViceMachineModel.Vic20Pal, true, "E71F21ED110E36BA6510E003356024F163C63E6E3061B60AF527F851C6FCC761")]
    [InlineData("vic20ntsc", ViceMachineModel.Vic20Ntsc, false, "C658D0AFA570851EB8B4C4A6339F730A77F43A8CFF6425CB07A9168894FF1BED")]
    [InlineData("vic20ntsc", ViceMachineModel.Vic20Ntsc, true, "C658D0AFA570851EB8B4C4A6339F730A77F43A8CFF6425CB07A9168894FF1BED")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_kernal_fetch_remains_independent_of_the_saved_data_rom(string model, ViceMachineModel nativeModel,
        bool packed, string expectedHash)
    {
        string? root = Environment.GetEnvironmentVariable("VICESHARP_VIC20_DISTINCT_KERNAL_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(root));
        var cancel = TestContext.Current.CancellationToken;
        byte[] bytes = await File.ReadAllBytesAsync(Path.Combine(root, $"{model}-distinct-kernal.vsf"), cancel);
        Assert.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(bytes)));

        var builder = new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider());
        var machine = builder.BuildVic20Machine(new Vic20Descriptor(model), usePackedKernalFetch: packed);
        var bus = Assert.IsType<BasicBus>(machine.Bus);
        var before = ObserveNativeKernalViews(bus, packed);
        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var input = reader.Prepare(bytes);
        var staged = await reader.ReadAsync(input, nativeModel, cancel);
        var undo = Vic20NativeBoardRestore.Apply(machine, staged.Board, input.Memory, input.KeyboardRows,
            input.KeyboardColumns, input.JoyPort, staged.VisibleRaster, input.FsDrive);
        try
        {
            AssertNativeKernalViews(ObserveNativeKernalViews(bus, packed));
        }
        finally
        {
            undo();
        }
        Assert.Equal(before, ObserveNativeKernalViews(bus, packed));
    }

    /// <summary>Read the same address through the mapped data and selected CPU translation paths.</summary>
    private static (byte Mapped, byte Fetch, bool CanTranslateUpperLimit) ObserveNativeKernalViews(BasicBus bus, bool packed)
    {
        if (packed)
        {
            Assert.True(bus.CanCapturePackedInstruction(NativeKernalProbeAddress));
            return (bus.Read(NativeKernalProbeAddress), (byte)bus.CapturePackedInstruction(NativeKernalProbeAddress),
                bus.CanCapturePackedInstruction(0xFFFD));
        }
        Assert.True(bus.CanReadScalarInstruction(NativeKernalProbeAddress));
        return (bus.Read(NativeKernalProbeAddress), bus.ReadScalarInstruction(NativeKernalProbeAddress),
            bus.CanReadScalarInstruction(0xFFFD));
    }

    /// <summary>Compare with the pinned xvic KERNAL data byte, translated fetch byte and exclusive bank limit.</summary>
    private static void AssertNativeKernalViews((byte Mapped, byte Fetch, bool CanTranslateUpperLimit) actual)
    {
        Assert.Equal(((byte)0x08, (byte)0xF7, false), actual);
    }
}
