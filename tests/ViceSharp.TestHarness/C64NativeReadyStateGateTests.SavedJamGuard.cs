using System.Buffers.Binary;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.C64NativeHostInterruptResumeTests;

namespace ViceSharp.TestHarness;

public sealed partial class C64NativeReadyStateGateTests
{
    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002 ac-c64-native-saved-jam.
    /// Use case: Compare scripted RESET and IRQ/NMI rows for a native snapshot with saved JAM.
    /// Acceptance: Reject changes to transfers, masks, clocks or the JAM outcome.
    /// </summary>
    [Theory]
    [InlineData("c64", true)]
    [InlineData("c64", false)]
    [InlineData("c64c", true)]
    [InlineData("c64c", false)]
    public void Mock_saved_jam_guard_rejects_wrong_reset_and_interrupt_gates(string model, bool reset)
    {
        var expected = SavedJamGuardGates(model, reset);
        string[] rows = MockSavedJamGuardRows(model, reset);
        AssertGates(expected, ReadSavedJamGuardGates(rows, expected, reset));
        RejectGateMutations(expected);
        Assert.Throws<InvalidDataException>(() => ReadSavedJamGuardGates(rows[..^1], expected, reset));
        AssertSavedJamGuardLatch(reset, actual: !reset);
        Assert.ThrowsAny<XunitException>(() => AssertSavedJamGuardLatch(reset, actual: reset));
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002 ac-c64-native-saved-jam.
    /// Use case: Restore a saved-JAM snapshot through the public path with RESET or IRQ/NMI pending.
    /// Acceptance: The latch and four closing gates on the physical CPU bus match the native observation.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-saved-jam). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData("c64", true)]
    [InlineData("c64", false)]
    [InlineData("c64c", true)]
    [InlineData("c64c", false)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task PalPublicReadyRestoreMatchesSavedJamInterruptGuard(string model, bool reset)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string directory = Path.Combine(RequiredPath("VICESHARP_C64_SAVED_JAM_EVIDENCE_ROOT"),
            $"phase-e-ready-jam-guard-r1-{model}");
        string receipt = Path.Combine(directory, "pending-host-interrupts.json");
        AssertFileHash(receipt, string.Equals(model, "c64", StringComparison.Ordinal)
            ? "E49EB8B3043BE345DF007135609BCAAE7FF2E7FA7DCF22855D4ED7273E0F935B"
            : "07FEF88BE56A648D2BCE632DA06CDCE58BC0E4E0A47D5879CD3D3906CFA5A5B6");
        using var receiptJson = JsonDocument.Parse(await File.ReadAllBytesAsync(receipt, cancellation));
        var native = receiptJson.RootElement;
        Assert.Equal("cc67418cba58e71d8e70fd353e9de47199ad2075", native.GetProperty("NativeRevision").GetString());
        Assert.True(native.GetProperty("SavedJamGuard").GetBoolean());
        string scenario = reset ? "reset" : "irqnmi";
        var sample = Assert.Single(native.GetProperty("Cases").EnumerateArray(),
            row => string.Equals(row.GetProperty("Name").GetString(), (reset ? "Reset" : "IrqNmi"), StringComparison.Ordinal));
        string fixture = Path.Combine(directory, scenario, $"{scenario}.vsf");
        AssertFileHash(fixture, sample.GetProperty("FixtureSHA256").GetString());
        string bus = ReadHashedInput(sample, "Raw", "RawSHA256");
        byte[] payload = await File.ReadAllBytesAsync(fixture, cancellation);
        Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(107)));
        Assert.Equal(reset ? 4u : 3u, BinaryPrimitives.ReadUInt32LittleEndian(
            payload.AsSpan(native.GetProperty("AbsoluteFieldOffset").GetInt32())));

        Gate[] expected = SavedJamGuardGates(model, reset);
        Gate[] observed = ReadSavedJamGuardGates(File.ReadLines(bus)
            .SkipWhile(line => !string.Equals(line, "VICE_SNAP,load,0", StringComparison.Ordinal)).Skip(1), expected, reset);
        AssertGates(expected, observed);

        var board = await RestorePublicReady(model, payload, native.GetProperty("SavedClock").GetInt64(),
            cancellation, PalOraclePower, prepareReceiver: PrepareReceivingSta);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        Assert.True(execution.IsJammed);
        AssertGates(observed, ObserveGates(board, clock, _ => AssertSavedJamGuardLatch(reset, execution.IsJammed)));
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Filter to complete physical PHI2 gates after load.</summary>
    private static Gate[] ReadSavedJamGuardGates(IEnumerable<string> rows, Gate[] expected, bool reset) =>
        LockstepValidator.ReadC64ExactObserverTrace(rows, 2 * expected.Length, expected[0].Clock,
                waitForResume: false, expectedResetExtras: reset ? 2 : 0)
            .Where(row => row.Phase == ClockPhase.Phi2).Select(ProjectNativeGate).ToArray();

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. RESET releases JAM at its first closing gate.</summary>
    private static void AssertSavedJamGuardLatch(bool reset, bool actual) => Assert.Equal(!reset, actual);

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Author the expected gates from the pinned captures.</summary>
    /// <remarks>2026-12-12: TEST-SNP-002 (existing criteria: ac-c64-native-saved-jam). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static Gate[] SavedJamGuardGates(string model, bool reset)
    {
        if (reset)
            return Expected(model, "Reset");

        var example = SavedJamPrefix(model, jammed: true);
        Gate[] first = [.. example.Select(gate => new Gate((ulong)gate.Clock, 3, new[] { gate.Transfer }))];
        var next = string.Equals(model, "c64", StringComparison.Ordinal) ? new C64ObserverRawAccess(C64ObserverAccess.Read, 0xe5d1, 0x8d)
            : new C64ObserverRawAccess(C64ObserverAccess.Read, 0x576b, 0x60);
        return [.. first, new Gate(first[^1].Clock + 1, 0, new[] { next })];
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Script the observer feed independently of expected typed gates.</summary>
    /// <remarks>2026-12-12: TEST-SNP-002 (existing criteria: ac-c64-native-saved-jam). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static string[] MockSavedJamGuardRows(string model, bool reset)
    {
        (ulong Clock, string Transfer, int Address, int Data, byte Mask)[] feed = reset
            ? [(7, "read", 65532, 226, 0), (8, "read", 64739, 255, 0),
                (9, "read", 64740, 120, 0), (10, "read", 64741, 154, 0)]
            : string.Equals(model, "c64", StringComparison.Ordinal)
                ? [(2142507, "read", 58831, 133, 3), (2142508, "read", 58832, 204, 3),
                    (2142509, "write", 0, 0, 3), (2142510, "read", 58833, 141, 0)]
                : [(109163947, "read", 22377, 208, 3), (109163948, "read", 22378, 251, 3),
                    (109163949, "write", 0, 194, 3), (109163950, "read", 22379, 96, 0)];

        List<string> lines = [];
        for (int i = 0; i < feed.Length; ++i)
        {
            var (clock, transfer, address, data, mask) = feed[i];
            lines.Add(FormattableString.Invariant($"VICE_BUS,access,{transfer},{address},{data},{clock - 1}"));
            if (reset && i == 0)
                lines.AddRange(["VICE_BUS,access,read,65533,252,6", "VICE_BUS,extra,read,65533,252",
                    "VICE_BUS,access,read,64738,162,6", "VICE_BUS,extra,read,64738,162"]);
            lines.Add(FormattableString.Invariant($"VICE_BUS,cycle,{clock}"));
            lines.Add(FormattableString.Invariant($"VICE_OBS,1,{2 * i},PHI1,0,1,idle,0,0,{mask},0,{clock}"));
            lines.Add(FormattableString.Invariant($"VICE_OBS,1,{2 * i + 1},PHI2,1,1,{transfer},{address},{data},{mask},0,{clock}"));
            lines.Add(FormattableString.Invariant($"VICE_GATE,{clock}"));
        }
        return [.. lines];
    }
}
