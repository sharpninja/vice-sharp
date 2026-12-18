using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial and TEST-SNP-002/ac-01.
/// Compare the saved CIA serial callback deadline and each physical close after restoring a pending CNT transition.
/// </summary>
public sealed class C64NativeCiaSerialFirstCloseTests
{
    private sealed record SerialClose(long Clock, byte Sdr, int Remaining, ushort Shifter, uint Delay,
        bool Buffered, bool Cnt, byte Flags, long? Alarm);

    // Pinned cc67418c, debugger reads at vice_sharp_snapshot_sink and the post-vicii_cycle observer.
    // Both PAL serial-455 fixtures have the same rows, before any monitor command can dispatch alarms.
    private static readonly SerialClose[] StockCloses =
    [
        new(455, 0xa5, 1, 0xa500, 0x0004, false, false, 0x09, 456),
        new(456, 0xa5, 1, 0xa500, 0x0004, false, false, 0x09, 456),
        new(457, 0xa5, 0, 0x4a00, 0x1008, false, true, 0x09, 457),
        new(458, 0xa5, 0, 0x4a00, 0x3000, false, true, 0x09, 458),
        new(459, 0xa5, 0, 0x4a00, 0x7000, false, true, 0x09, 459),
        new(460, 0xa5, 0, 0x4a00, 0xf000, false, true, 0x09, null),
        new(461, 0xa5, 0, 0x4a00, 0xf000, false, true, 0x09, null),
        new(462, 0xa5, 0, 0x4a00, 0xf000, false, true, 0x09, null)
    ];

    // Both CIA2 witnesses are private copies with only the pinned CIA1 Timer A and serial
    // fields applied to CIA2 at the same clock. Expected rows are from stock VICE after loading.
    private static readonly SerialClose[] StockBufferedCia2Closes =
    [
        new(215, 0x3c, 10, 0x0a50, 0xf000, true, true, 0, null),
        new(216, 0x3c, 10, 0x0a50, 0xf000, true, true, 0, null),
        new(217, 0x3c, 10, 0x0a50, 0xf000, true, true, 0, null),
        new(218, 0x3c, 10, 0x0a50, 0xf000, true, true, 0, null),
        new(219, 0x3c, 10, 0x0a50, 0xf000, true, true, 0, null),
        new(220, 0x3c, 10, 0x0a50, 0xf000, true, true, 0, null),
        new(221, 0x3c, 10, 0x0a50, 0xf000, true, true, 0, null),
        new(222, 0x3c, 10, 0x0a50, 0xf004, true, true, 1, 222),
        new(223, 0x3c, 9, 0x0a50, 0xe008, true, false, 1, 223),
        new(224, 0x3c, 9, 0x0a50, 0xc000, true, false, 1, 224),
        new(225, 0x3c, 9, 0x0a50, 0x8000, true, false, 1, 225),
        new(226, 0x3c, 9, 0x0a50, 0, true, false, 1, null),
        new(227, 0x3c, 9, 0x0a50, 0, true, false, 1, null),
        new(228, 0x3c, 9, 0x0a50, 0, true, false, 1, null)
    ];

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial. Discriminate a resumed transition
    /// that runs one cycle early, collapses an intermediate delay stage, or drops the restored callback.
    /// TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-first-close.
    /// Use case: Compare the scripted CIA1 closes around the restored SDR alarm.
    /// Acceptance: Clock 456 preserves the pending callback. Clock 457 reflects its dispatch, and each later delay stage and final disarm must match.
    /// </summary>
    [Fact]
    public void Mock_distinguishes_first_close_from_the_saved_alarm_dispatch()
    {
        AssertSeries(StockCloses, StockCloses.ToArray());
        var first = StockCloses[1];
        var dispatched = StockCloses[2];
        foreach (var wrong in new[]
        {
            dispatched with { Clock = first.Clock },
            first with { Alarm = null },
            first with { Alarm = 455 },
            first with { Alarm = 457 },
            first with { Sdr = 0 },
            first with { Remaining = 0 },
            first with { Shifter = 0x4a00 },
            first with { Delay = 0x1008 },
            first with { Buffered = true },
            first with { Cnt = true },
            first with { Flags = 0x01 }
        })
        {
            SerialClose[] rows = [StockCloses[0], wrong, .. StockCloses.AsSpan(2)];
            Assert.ThrowsAny<XunitException>(() => AssertSeries(StockCloses, rows));
        }
        Assert.ThrowsAny<XunitException>(() => AssertSeries(StockCloses, [StockCloses[0], .. StockCloses.AsSpan(2)]));
        var late = StockCloses.ToArray();
        (late[2], late[3]) = (late[3], late[2]);
        Assert.ThrowsAny<XunitException>(() => AssertSeries(StockCloses, late));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial. Distinguish the active CIA2
    /// buffer and shifter from idle state and distinguish the first stock CIA2 Timer A driven CNT edge.
    /// TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-timer-dispatch.
    /// Use case: Compare the scripted active CIA2 buffered continuation around Timer A dispatch.
    /// Acceptance: The Timer A close queues the SDR alarm with CNT high. The following close lowers CNT and consumes one half-edge while retaining the buffered byte.
    /// </summary>
    [Fact]
    public void Mock_CIA2_preserves_the_buffered_byte_through_the_first_CNT_edge()
    {
        AssertSeries(StockBufferedCia2Closes, StockBufferedCia2Closes.ToArray());
        var loaded = StockBufferedCia2Closes[0];
        var scheduled = StockBufferedCia2Closes[7];
        var edge = StockBufferedCia2Closes[8];
        Reject(0, loaded with { Shifter = 0x50 });
        Reject(0, loaded with { Buffered = false });
        Reject(7, scheduled with { Alarm = null });
        Reject(7, edge with { Clock = scheduled.Clock });
        Reject(8, edge with { Cnt = true });
        Reject(8, edge with { Buffered = false });
        Reject(11, StockBufferedCia2Closes[11] with { Alarm = 226 });

        void Reject(int index, SerialClose wrong)
        {
            var rows = StockBufferedCia2Closes.ToArray();
            rows[index] = wrong;
            Assert.ThrowsAny<XunitException>(() => AssertSeries(StockBufferedCia2Closes, rows));
        }
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-first-close and TEST-SNP-002/ac-01.
    /// Compare the real restored CIA phase against the stock physical closing-clock observations.
    /// TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial-timer-dispatch.
    /// Use case: Restore the CIA1 pending-alarm and CIA2 active-buffer fixtures on both PAL profiles.
    /// Acceptance: The restored serial phase matches each pinned physical closing-clock observation for the selected fixture.
    /// </summary>
    /// <param name="profile">The receiving PAL C64 profile.</param>
    /// <param name="bufferedCia2">Whether to use the active CIA2 buffered fixture.</param>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64c", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", true)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Public_restore_matches_each_pinned_serial_close(string profile, bool bufferedCia2)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var (input, expected) = await ReadFixtureAsync(profile, bufferedCia2, cancellation).ConfigureAwait(true);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var cia = Assert.IsType<Mos6526>(board.Devices.GetByRole(bufferedCia2 ? DeviceRole.Cia2 : DeviceRole.Cia1));
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-native-serial-first-close", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var result = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, input)), cancellation).ConfigureAwait(true);
        Assert.True(result.Status.Code == RpcStatusCode.Ok, result.Status.Message);

        var rows = new SerialClose[expected.Length];
        for (int index = 0; index < rows.Length; index++)
        {
            if (index != 0)
                clock.Step();
            var serial = cia.CaptureSerialOutput();
            long? alarm = serial.NativeAlarm is { } local ? clock.TotalCycles + local - cia.CaptureIrqPipeline().Clock : null;
            rows[index] = new(clock.TotalCycles, cia.CaptureSdr(), serial.SrBits, (ushort)serial.Shifter,
                serial.Delay, serial.Valid, serial.CntOutput, cia.DebugInterruptFlags, alarm);
        }
        AssertSeries(expected, rows);
    }

    /// <summary>2026-12-16, ac-c64-native-cia-serial-first-close. Load the verified untouched source and derive the exact verified CIA2 variant when required.</summary>
    private static async Task<(byte[] Input, SerialClose[] Expected)> ReadFixtureAsync(string profile, bool bufferedCia2,
        CancellationToken cancellation)
    {
        bool c64c = string.Equals(profile, "c64c", StringComparison.Ordinal);
        string variable = c64c ? "VICESHARP_C64C_SERIAL_VSF_DIR" : "VICESHARP_C64_SERIAL_VSF_DIR";
        string directory = Environment.GetEnvironmentVariable(variable) ?? throw new InvalidOperationException($"Set {variable} to the pinned serial fixture directory.");
        string path = Path.Combine(directory, bufferedCia2 ? "serial-buffered.vsf" : "serial-455.vsf");
        var (originalHash, derivedHash) = (c64c, bufferedCia2) switch
        {
            (false, false) => ("9426B33C89AD9CF85360E99E1DAF668646B4382B961F3A8929311B4BD09977A5", null),
            (true, false) => ("9F993E06D756265345751FEF351394EA617D2053A43457DDF768F99D0E48FE4A", null),
            (false, true) => ("5CFA2B11859932B96ED9CF5F8D8E2D649484D9E0B518C325E63F98B762B1B04B", "FF16452AC9D222AAC470E440E7EE8FFFCF50F5A15CC04F6B3E12C00277394508"),
            _ => ("81F51C2C9297577822C0B82D4BCC17F3FFB88479CE51AEE9C8BD6F029085210D", "FF91427EC24BCC0FBD0118CDA70D87C4176539EEAEC7B1C6371AC5E2BA96B71E")
        };
        byte[] original = await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(true);
        Assert.Equal(originalHash, Convert.ToHexString(SHA256.HashData(original)), StringComparer.Ordinal);
        if (!bufferedCia2)
            return (original, StockCloses);

        byte[] derived = CreateBufferedCia2Fixture(original);
        Assert.Equal(derivedHash, Convert.ToHexString(SHA256.HashData(derived)), StringComparer.Ordinal);
        return (derived, StockBufferedCia2Closes);
    }

    /// <summary>2026-12-16, ac-c64-native-cia-serial. Transplant the stock serial and Timer A bytes into CIA2 at the same host clock.</summary>
    private static byte[] CreateBufferedCia2Fixture(byte[] original)
    {
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc, []);
        var modules = new ViceVsfEnvelopeValidator().Validate(original, ViceMachineKind.C64Sc, rules).Modules;
        var first = Assert.Single(modules, module => string.Equals(module.Name, "CIA1", StringComparison.Ordinal));
        var second = Assert.Single(modules, module => string.Equals(module.Name, "CIA2", StringComparison.Ordinal));
        Assert.Equal(((byte)2, (byte)5, 99), (first.Major, first.Minor, first.Length));
        Assert.Equal(((byte)2, (byte)5, 99), (second.Major, second.Minor, second.Length));
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        var image = original.ToArray();
        ReadOnlySpan<int> serialAndTimer = [4, 5, 12, 14, 16, 17, 22, 41, 42, 45, 46, 49, 50, 51, 52, 53, 54, 55, 56];
        foreach (int offset in serialAndTimer)
            image[second.Offset + header + offset] = original[first.Offset + header + offset];
        return image;
    }

    /// <summary>2026-12-16, ac-c64-native-cia-serial. Require every physical close and each loaded serial value in order.</summary>
    private static void AssertSeries(SerialClose[] expected, SerialClose[] observations) =>
        Assert.Equal<SerialClose>((IEnumerable<SerialClose>)expected, observations);
}
