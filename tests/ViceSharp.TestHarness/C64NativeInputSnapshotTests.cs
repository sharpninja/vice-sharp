using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia1-input-restore and TEST-SNP-002.
/// Compare the public snapshot restore with paused and resumed input behavior from both stock PAL boards.
/// </summary>
public sealed class C64NativeInputSnapshotTests
{
    private sealed record Observation(long LoadCycle, ushort LoadPc, long EndCycle, ushort EndPc,
        byte[] Rows, byte Port1, byte Port2, byte[] GuestBytes);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Input assertions reject stale or incorrect state.Prove that the stock input assertions reject stale state, incorrect clocks and altered guest reads.</summary>
    /// Acceptance:
    [Theory]
    [InlineData("released", 0, 0, "FFFFFFFF")]
    [InlineData("keyboard", 4, 0, "FFFFFBFE")]
    [InlineData("joystick", 0, 1, "FEFFFFFE")]
    [InlineData("combined", 4, 1, "FEFBFBFE")]
    public void Input_assertions_reject_stale_or_incorrect_state(
        string inputCase, byte row0, byte port2, string guestBytes)
    {
        var correct = new Observation(203, 0x8000, 287, 0x8042, [row0, 0, 0, 0, 0, 0, 0, 0],
            0, port2, Convert.FromHexString(guestBytes));
        AssertStock(inputCase, correct);
        foreach (var wrong in new[]
        {
            correct with { LoadCycle = 204 },
            correct with { LoadPc = 0x8001 },
            correct with { EndCycle = 286 },
            correct with { EndPc = 0x8043 },
            correct with { Rows = [(byte)(row0 ^ 4), 0, 0, 0, 0, 0, 0, 0] },
            correct with { Rows = [row0, 0, 0, 0, 0, 0, 0, 0x80] },
            correct with { Port1 = 1 },
            correct with { Port2 = 8 },
            correct with { GuestBytes = [correct.GuestBytes[0], correct.GuestBytes[1], correct.GuestBytes[2]] },
            correct with { GuestBytes = [(byte)(correct.GuestBytes[0] ^ 1), .. correct.GuestBytes.AsSpan(1)] }
        })
            Assert.ThrowsAny<XunitException>(() => AssertStock(inputCase, wrong));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native public restore matches stock cia1 input.Restore the four stock states in a live session and let the original guest execute its CIA1 reads.</summary>
    /// Acceptance:
    [Theory]
    [InlineData("c64", "VICESHARP_C64_INPUT_VSF_DIR")]
    [InlineData("c64c", "VICESHARP_C64C_INPUT_VSF_DIR")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_matches_stock_cia1_input(string profile, string variable)
    {
        string? directory = Environment.GetEnvironmentVariable(variable);
        Assert.False(string.IsNullOrWhiteSpace(directory), $"BLOCKED: Supply the stock input fixtures through {variable}.");
        var cancellation = TestContext.Current.CancellationToken;
        using var receipt = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation));
        Assert.Equal(profile, receipt.RootElement.GetProperty("model").GetString());
        var fixtureEntries = receipt.RootElement.GetProperty("cases").EnumerateArray()
            .ToDictionary(entry => entry.GetProperty("name").GetString()!, StringComparer.Ordinal);
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsAssignableFrom<ICpu>(board.PrimaryCpu);
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession($"c64-input-{profile}", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        foreach (string inputCase in new[] { "released", "keyboard", "joystick", "combined" })
        {
            var entry = fixtureEntries[inputCase].GetProperty("saved");
            string? expectedHash = entry.GetProperty("identity").GetProperty("Hash").GetString();
            string path = Path.Combine(directory, inputCase, "input.vsf");
            byte[] bytes = await File.ReadAllBytesAsync(path, cancellation);
            Assert.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(bytes)));

            memory.RestoreKeyboardRows([0, 0, 0, 0, 0, 0, 0, 0x80], restorePressed: false);
            memory.RestoreJoysticks(0x10, 0x04);
            ulong generation = session.SnapshotMutationGeneration;
            var result = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
                new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, bytes)), cancellation);
            Assert.True(result.Status.Code == RpcStatusCode.Ok, result.Status.Message);
            Assert.NotNull(result.EmulatorStatus);
            Assert.Equal(generation + 1, session.SnapshotMutationGeneration);
            var rows = memory.CaptureKeyboardRows(out _);
            memory.CaptureJoysticks(out byte port1, out byte port2);
            clock.Step(84);
            AssertStock(inputCase, new Observation(result.EmulatorStatus.Cycle, result.EmulatorStatus.Pc,
                clock.TotalCycles, cpu.PC, rows, port1, port2, memory.Span.Slice(0xC000, 4).ToArray()));
            Assert.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path, cancellation))));
        }
    }

    /// <summary>Pin the matrix, native joystick projection, and the four guest bytes to stock VICE.</summary>
    private static void AssertStock(string inputCase, Observation actual)
    {
        var (row, joystick, bytes) = inputCase switch
        {
            "released" => (0, 0, "FFFFFFFF"),
            "keyboard" => (4, 0, "FFFFFBFE"),
            "joystick" => (0, 1, "FEFFFFFE"),
            "combined" => (4, 1, "FEFBFBFE"),
            _ => throw new ArgumentOutOfRangeException(nameof(inputCase))
        };
        Assert.Equal((203L, (ushort)0x8000, 287L, (ushort)0x8042),
            (actual.LoadCycle, actual.LoadPc, actual.EndCycle, actual.EndPc));
        Assert.Equal(new byte[] { (byte)row, 0, 0, 0, 0, 0, 0, 0 }, actual.Rows);
        Assert.Equal(((byte)0, (byte)joystick), (actual.Port1, actual.Port2));
        Assert.Equal(Convert.FromHexString(bytes), actual.GuestBytes);
    }
}
