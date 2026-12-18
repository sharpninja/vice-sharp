using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-28, FR-VIC-007 and TEST-VICE-001 ac-pieces-of-light-border-write-schedule. Compare actual border-color writes
/// after the same Pieces of Light snapshot resumes on pinned VICE and ViceSharp.
/// </summary>
/// <remarks>2026-12-12, FR-VIC-007 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64NativeRasterScheduleTests
{
    private const string FixtureHash = "8431F53B6DC8A1FB98293FBFF567BEA60A6FAEA70E876231CC290ADD8D6991C3";
    private const string NativeScheduleHash = "F251670B4BA7AA4252F08DAA50A705D94CA269E3F2AC716D2E56A884AD97EA4A";
    private const ulong SavedClock = 2216541978;
    private const int CaptureClocks = 3 * 19656;
    private const int ExpectedWrites = 3 * 31;

    /// <summary>2026-11-28, FR-VIC-007. A physical CPU write with the source clock before PHI2 closes.</summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct BorderWrite(ulong SourceClock, byte Data);

    /// <summary>
    /// 2026-11-28, FR-VIC-007 and TEST-VICE-001/ac-pieces-of-light-border-write-schedule.
    /// Use case: Compare a scripted sequence of border writes.
    /// Acceptance: Reject a timing shift, a different color, and a lost or extra write.
    /// </summary>
    [Fact]
    public void Mock_border_schedule_rejects_changed_or_missing_physical_writes()
    {
        BorderWrite[] expected = [new(SavedClock + 3, 13), new(SavedClock + 73, 1), new(SavedClock + 133, 13)];
        AssertSchedule(expected, expected.ToArray());
        Reject([expected[0] with { SourceClock = SavedClock + 4 }, expected[1], expected[2]]);
        Reject([expected[0], expected[1] with { Data = 2 }, expected[2]]);
        Reject(expected[1..]);
        Reject([.. expected, expected[^1]]);

        void Reject(BorderWrite[] wrong) => Assert.ThrowsAny<XunitException>(() => AssertSchedule(expected, wrong));
    }

    /// <summary>
    /// 2026-11-28, FR-VIC-007 and TEST-VICE-001/ac-pieces-of-light-border-write-schedule.
    /// Use case: Restore the pinned demo through the public snapshot service.
    /// Acceptance: Every PHI2 store to $D020 matches the native clock and byte across three frames.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Public_snapshot_resume_matches_the_pinned_physical_border_schedule()
    {
        var cancellation = TestContext.Current.CancellationToken;
        byte[] payload = await File.ReadAllBytesAsync(RequiredPath("VICESHARP_C64_RASTER_VSF"), cancellation);
        Assert.Equal(FixtureHash, Convert.ToHexString(SHA256.HashData(payload)));
        byte[] receipt = await File.ReadAllBytesAsync(RequiredPath("VICESHARP_C64_RASTER_RECEIPT"), cancellation);
        Assert.Equal(NativeScheduleHash, Convert.ToHexString(SHA256.HashData(receipt)));
        using var raw = JsonDocument.Parse(receipt);
        Assert.Equal(SavedClock, raw.RootElement.GetProperty("SavedClock").GetUInt64());
        Assert.Equal(CaptureClocks, raw.RootElement.GetProperty("Gates").GetInt32());
        var expected = raw.RootElement.GetProperty("Writes").EnumerateArray()
            .Select(row => new BorderWrite(row.GetProperty("SourceClock").GetUInt64(), row.GetProperty("Data").GetByte()))
            .ToArray();
        Assert.Equal(ExpectedWrites, expected.Length);

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard();
        var session = new EmulatorRuntimeSession("c64-public-raster", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var generation = session.SnapshotMutationGeneration;
        var response = await service.RestoreSnapshotAsync(
            new RestoreSnapshotRequest(session.SessionId, new SnapshotDto("vice.native.vsf", 0, payload)), cancellation);
        Assert.Equal(RpcStatusCode.Ok, response.Status.Code);
        Assert.Equal(generation + 1, session.SnapshotMutationGeneration);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        Assert.Equal((long)SavedClock, clock.TotalCycles);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));

        var managed = C64NativeSnapshotRuntimeBindingTests.ObserveManagedBoard(board, clock, vic, CaptureClocks)
            .Where(row => row.Phase == ClockPhase.Phi2 && row.Address == 0xd020 &&
                row.Access is C64ObserverAccess.Write or C64ObserverAccess.DummyWrite)
            .Select(row => new BorderWrite(row.Clock - 1, Assert.IsType<byte>(row.Data)))
            .ToArray();
        Assert.Equal((long)SavedClock + CaptureClocks, clock.TotalCycles);
        AssertSchedule(expected, managed);
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Compare the full order, timing, and byte of every write.</summary>
    private static void AssertSchedule(BorderWrite[] expected, BorderWrite[] actual) => Assert.Equal(expected, actual);

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. A missing demo fixture or raw receipt fails its integration lane.</summary>
    private static string RequiredPath(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value
            : throw new InvalidOperationException($"Set {name} for the pinned raster schedule integration.");
}
