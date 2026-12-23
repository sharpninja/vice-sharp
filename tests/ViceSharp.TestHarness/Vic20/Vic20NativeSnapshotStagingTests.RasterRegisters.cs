using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Chips.Vic;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>
    /// 2026-12-22, FR-VIC20-001 ac-vici-native-raster-register-counter.
    /// Check the independent register encoding and reject incorrect read and peek values.
    /// </summary>
    [Fact]
    public void Native_raster_register_observations_reject_wrong_counter_and_row_bits()
    {
        var expected = new RasterRegisters(0xA3, 0x82, 0xA3, 0x82);
        AssertRasterRegisters(expected, new(0xA3, 0x82, 0xA3, 0x82));
        foreach (var wrong in new[]
        {
            expected with { Rows = 0x23 },
            expected with { Counter = 0x83 },
            expected with { PeekRows = 0xA2 },
            expected with { PeekCounter = 0 }
        })
            Assert.Throws<EqualException>(() => AssertRasterRegisters(expected, wrong));
    }

    /// <summary>
    /// 2026-12-22, FR-VIC20-001 ac-vici-native-raster-register-counter.
    /// Observe the CPU-facing number through public restore on PAL and both NTSC raster modes.
    /// Expected lines come from the pinned vic_read_rasterline branches, not the host raster counter.
    /// </summary>
    [Theory]
    [InlineData("vic20", 22000)]
    [InlineData("vic20ntsc", 22000)]
    [InlineData("vic20ntsc", 100002)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Restored_raster_registers_match_pinned_xvic_counter(string model, int trigger)
    {
        var (savedClock, hash, samples) = SelectRasterRegisterFixture(model, trigger);
        var cancellation = TestContext.Current.CancellationToken;
        var bytes = trigger == 100002
            ? await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-xvic-ntsc-unexpanded.vsf"), cancellation)
            : await ReadRasterInterlaceFixture(model, trigger, cancellation);
        if (hash is not null)
            Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(bytes)));
        var builder = new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider());
        var (_, _, session, rig, _, _, service) = CreateReadyRestoreSessions(builder, model, bytes);
        var saved = new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, savedClock, bytes);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId, saved), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);

        var video = Assert.IsType<Mos6561>(rig.Devices.GetByRole(DeviceRole.VideoChip));
        foreach (var (clock, line) in samples)
        {
            while (rig.Clock.TotalCycles < clock)
            {
                cancellation.ThrowIfCancellationRequested();
                rig.Coordinator.Step();
            }
            Assert.Equal(clock, rig.Clock.TotalCycles);
            byte[]? registers = video.CaptureVideoLockstepState().Regs;
            Assert.NotNull(registers);
            int rows = (registers[3] & 0x7F) | ((line & 1) << 7);
            int counter = line >> 1;
            AssertRasterRegisters(new((byte)rows, (byte)counter, (byte)rows, (byte)counter),
                ObserveRasterRegisters(rig.Bus));
        }
    }

    /// <summary>2026-12-22, ac-vici-native-raster-register-counter. PAL, shifted NTSC interlace, and noninterlaced half-line samples.</summary>
    private static (ulong Clock, string? Hash, (long Clock, int Line)[] Samples) SelectRasterRegisterFixture(string model, int trigger)
        => (model, trigger) switch
        {
            ("vic20", 22000) => (22002, "D3294E67736EB4F904CA1840F660A70E43AB93D4621E4494243D420442EA9CD3",
                [(22002, 309), (22151, 311), (22152, 0)]),
            ("vic20ntsc", 22000) => (22002, "E4984FF0FFB29361D82E34E43CDE489E907269C5B26B3F11D43483CC2481C6D5",
                [(22002, 78), (33929, 261), (33930, 0), (50922, 261), (50923, 262),
                    (50955, 262), (50956, 0), (50960, 0), (68017, 262), (68018, 0), (68084, 1)]),
            ("vic20ntsc", 100002) => (100002, null, [(101752, 260), (101753, 261), (101785, 261), (101786, 0)]),
            _ => throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "No pinned raster register fixture.")
        };

    /// <summary>2026-12-22, ac-vici-native-raster-register-counter. Read the retained stock interlace fixture.</summary>
    private static Task<byte[]> ReadRasterInterlaceFixture(string model, int trigger, CancellationToken cancellation)
    {
        var root = Environment.GetEnvironmentVariable("VICESHARP_VIC20_INTERLACE_VSF_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(root), "Set the directory containing the pinned VIC-I interlace fixtures.");
        return File.ReadAllBytesAsync(Path.Combine(root, $"{model}-{trigger}.vsf"), cancellation);
    }

    /// <summary>2026-12-22, ac-vici-native-raster-register-counter. Capture reads and peeks at both VIC-I addresses.</summary>
    private static RasterRegisters ObserveRasterRegisters(IBus bus) =>
        new(bus.Read(0x9003), bus.Read(0x9004), bus.Peek(0x9003), bus.Peek(0x9004));

    /// <summary>2026-12-22, ac-vici-native-raster-register-counter. Public register address observations.</summary>
    private sealed record RasterRegisters(byte Rows, byte Counter, byte PeekRows, byte PeekCounter);

    /// <summary>2026-12-22, ac-vici-native-raster-register-counter. Shared assertion for scripted and real bus data.</summary>
    private static void AssertRasterRegisters(RasterRegisters expected, RasterRegisters observed) => Assert.Equal(expected, observed);
}
