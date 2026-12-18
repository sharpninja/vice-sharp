using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-port-selection and TEST-SNP-002.
/// Verify cassette selection independently of installed TAP media.
/// </summary>
public sealed class C64NativeTapePortTests
{
    private sealed record PortState(long Clock, ushort Pc, bool Attached, bool Motor, bool HasTape, byte Readback);

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-tape-port-selection and TEST-SNP-002.
    /// Use case: Check stock disconnected and empty-datasette signal paths with known inputs.
    /// Acceptance: The test rejects wrong selectors, motor states, TAP presence, PC, clock and readback.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Mock_cassette_selector_assertions_reject_wrong_restored_state(bool attached)
    {
        var saved = new PortState(6, 0x8000, attached, false, false, 0);
        var after = new PortState(28, 0x8011, attached, attached, false, 0x17);
        AssertStockSelection(attached, resumed: false, saved);
        AssertStockSelection(attached, resumed: true, after);
        foreach (var wrong in new[]
        {
            saved with { Attached = !saved.Attached },
            saved with { Motor = true },
            saved with { HasTape = true },
            saved with { Readback = 0x17 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertStockSelection(attached, resumed: false, wrong));
        foreach (var wrong in new[]
        {
            after with { Clock = 27 },
            after with { Pc = 0x800E },
            after with { Attached = !after.Attached },
            after with { Motor = !after.Motor },
            after with { HasTape = true },
            after with { Readback = 0x07 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertStockSelection(attached, resumed: true, wrong));
    }

    /// <summary>
    /// FR/TR: TR-LOCKSTEP-VSF-001 ac-c64-native-tape-port-selection and TEST-SNP-002.
    /// Use case: Restore a stock snapshot onto a PAL C64 with the opposite cassette selection.
    /// Acceptance: The guest motor and port-read sequence matches stock and replays after rollback.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-tape-port-selection). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    [InlineData("c64c", true)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_preserves_the_stock_cassette_selection(string model, bool attached)
    {
        string? directory = Environment.GetEnvironmentVariable("VICESHARP_C64_TAPE_PORT_VSF_DIR");
        Assert.False(string.IsNullOrWhiteSpace(directory), "BLOCKED: Supply the stock C64 tape port receipt.");
        var cancellation = TestContext.Current.CancellationToken;
        using var receipt = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation));
        Assert.Equal("cc67418cba58e71d8e70fd353e9de47199ad2075", receipt.RootElement.GetProperty("pin").GetString());
        string selector = attached ? "datasette" : "none";
        var item = Assert.Single(receipt.RootElement.GetProperty("cases").EnumerateArray(),
            entry => string.Equals(entry.GetProperty("model").GetString(), model, StringComparison.Ordinal) && string.Equals(entry.GetProperty("device").GetString(), selector, StringComparison.Ordinal));
        string path = Path.Combine(directory, $"{model}-{selector}", "before.vsf");
        byte[] bytes = await File.ReadAllBytesAsync(path, cancellation);
        string? sha = item.GetProperty("before").GetProperty("file").GetProperty("Hash").GetString();
        Assert.Equal(sha, Convert.ToHexString(SHA256.HashData(bytes)));
        string after = Path.Combine(directory, $"{model}-{selector}", "after.vsf");
        Assert.Equal(item.GetProperty("after").GetProperty("file").GetProperty("Hash").GetString(),
            Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(after, cancellation))));

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var tape = Assert.Single(board.Devices.GetAll<Datasette>());
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        SetOppositeTapeSelection(tape, attached);
        Assert.Equal(!attached, tape.IsAttached);
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession("c64-restore-tape-port", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var generation = session.SnapshotMutationGeneration;
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, bytes)), cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        Assert.Equal(generation + 1, session.SnapshotMutationGeneration);
        AssertStockSelection(attached, resumed: false, Observe());

        var rollback = new C64NativeSnapshotRollback(board);
        board.Clock.Step(22);
        AssertStockSelection(attached, resumed: true, Observe());
        if (attached)
            tape.Detach();
        else
            tape.Attach();
        tape.MotorEnabled = true;
        rollback.Restore();
        AssertStockSelection(attached, resumed: false, Observe());
        board.Clock.Step(22);
        AssertStockSelection(attached, resumed: true, Observe());

        PortState Observe() =>
            new(board.Clock.TotalCycles, cpu.PC, tape.IsAttached, tape.MotorEnabled, tape.HasTape, memory.Span[0xC000]);
    }

    /// <summary>Use the same source-derived checkpoint assertions with mock and mapped boards.</summary>
    private static void AssertStockSelection(bool attached, bool resumed, PortState actual) =>
        Assert.Equal(resumed
            ? new PortState(28, 0x8011, attached, attached, false, 0x17)
            : new PortState(6, 0x8000, attached, false, false, 0), actual);

    /// <summary>Selects the original opposite cassette attachment and starts the same motor before restore.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-tape-port-selection. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="tape">Original tape value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="attached">Original attached value, reference or alias supplied at the unchanged execution point.</param>
    private static void SetOppositeTapeSelection(Datasette tape, bool attached)
    {
        if (attached)
            tape.Detach();
        else
            tape.Attach();
        tape.MotorEnabled = true;
    }
}
