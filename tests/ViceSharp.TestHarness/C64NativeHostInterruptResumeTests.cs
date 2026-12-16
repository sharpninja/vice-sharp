using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002 ac-native-c64-host-interrupt-resume.
/// Exercise the host-interrupt bits loaded by pinned VICE from MAINCPU.
/// </summary>
public sealed class C64NativeHostInterruptResumeTests
{
    private const ulong Mos8565SavedClock = 109163946;
    private const ulong Mos6569SavedClock = 2142506;
    private const int ComparedClocks = 4;
    private const string PinnedReceiptHash = "00DCE0394E0B9A246710D9003DAC1DB76B4BD31E1C05143FD5E45BE0FF4679C0";

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002/ac-native-c64-host-interrupt-resume.
    /// A closing clock, its live pending mask and every CPU transfer in physical order.
    /// </summary>
    internal readonly record struct Gate(ulong Clock, byte Mask, params C64ObserverRawAccess[] Transfers);

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002/ac-native-c64-host-interrupt-resume.
    /// Use case: Validate saved host interrupt gates using a scripted provider.
    /// Acceptance: Reject every individual mask-bit error, a wrong clock, direction, address or byte,
    /// an incomplete window, and missing, additional or reordered transfers.
    /// </summary>
    [Theory]
    [InlineData("c64c", "Reset")]
    [InlineData("c64c", "Trap")]
    [InlineData("c64c", "Monitor")]
    [InlineData("c64c", "Dma")]
    [InlineData("c64", "Reset")]
    [InlineData("c64", "Trap")]
    [InlineData("c64", "Monitor")]
    [InlineData("c64", "Dma")]
    public void Mock_host_interrupt_resume_rejects_shift_wrong_flag_and_wrong_transfer(string model, string scenario)
    {
        Gate[] example = Expected(model, scenario);
        AssertGates(example, example.Select(gate => gate with { Transfers = gate.Transfers.ToArray() }).ToArray());
        RejectGateMutations(example);
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Exercise the shared gate assertions with wrong observations.</summary>
    internal static void RejectGateMutations(Gate[] example)
    {
        Reject([example[0] with { Clock = example[0].Clock + 1 }, .. example[1..]]);
        Reject(example[..^1]);

        for (int gateIndex = 0; gateIndex < example.Length; gateIndex++)
        {
            Gate gate = example[gateIndex];
            for (int bit = 0; bit < 7; bit++)
                Substitute(gateIndex, gate with { Mask = (byte)(gate.Mask ^ (1 << bit)) });

            var transfers = gate.Transfers;
            Substitute(gateIndex, gate with { Transfers = transfers[..^1] });
            Substitute(gateIndex, gate with { Transfers = [.. transfers, transfers[0]] });
            if (transfers.Length > 1)
                Substitute(gateIndex, gate with { Transfers = [transfers[0], transfers[2], transfers[1]] });

            for (int transferIndex = 0; transferIndex < transfers.Length; transferIndex++)
            {
                var transfer = transfers[transferIndex];
                ReplaceTransfer(transfer with { Address = (ushort)(transfer.Address ^ 1) });
                ReplaceTransfer(transfer with { Data = (byte)(transfer.Data ^ 1) });
                ReplaceTransfer(transfer with { Kind = OppositeDirection(transfer.Kind) });

                void ReplaceTransfer(C64ObserverRawAccess wrong)
                {
                    var wrongTransfers = transfers.ToArray();
                    wrongTransfers[transferIndex] = wrong;
                    Substitute(gateIndex, gate with { Transfers = wrongTransfers });
                }
            }
        }

        void Reject(Gate[] wrong) => Assert.ThrowsAny<XunitException>(() => AssertGates(example, wrong));

        void Substitute(int gateIndex, Gate wrong)
        {
            var changed = example.ToArray();
            changed[gateIndex] = wrong;
            Reject(changed);
        }
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002/ac-native-c64-host-interrupt-resume.
    /// Use case: Resume the four host interrupt scenarios through public restore on each PAL board.
    /// Acceptance: The interrupt mask and ordered transfers match pinned VICE at each tracked closing clock.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-native-c64-host-interrupt-resume). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [InlineData("c64c", "Reset")]
    [InlineData("c64c", "Trap")]
    [InlineData("c64c", "Monitor")]
    [InlineData("c64c", "Dma")]
    [InlineData("c64", "Reset")]
    [InlineData("c64", "Trap")]
    [InlineData("c64", "Monitor")]
    [InlineData("c64", "Dma")]
    public async Task Public_restore_matches_the_pinned_host_interrupt_resume(string model, string scenario)
    {
        var cancellation = TestContext.Current.CancellationToken;
        bool mos6569 = string.Equals(model, "c64", StringComparison.Ordinal);
        const string variable = "VICESHARP_C64_HOST_INTERRUPT_EXACT_RECEIPT";
        string evidencePath = Environment.GetEnvironmentVariable(variable) ??
            throw new InvalidOperationException($"Set {variable} to the source capture.");
        byte[] receipt = await File.ReadAllBytesAsync(evidencePath, cancellation);
        Assert.Equal(PinnedReceiptHash, Convert.ToHexString(SHA256.HashData(receipt)));
        using var evidence = JsonDocument.Parse(receipt);
        Assert.Equal("cc67418cba58e71d8e70fd353e9de47199ad2075",
            evidence.RootElement.GetProperty("NativeRevision").GetString());
        var profile = Assert.Single(evidence.RootElement.GetProperty("Models").EnumerateArray(),
            row => string.Equals(row.GetProperty("Model").GetString(), model, StringComparison.Ordinal));
        var native = Assert.Single(profile.GetProperty("Cases").EnumerateArray(),
            row => string.Equals(row.GetProperty("Name").GetString(), scenario, StringComparison.Ordinal));
        string fixture = Assert.IsType<string>(native.GetProperty("Fixture").GetString());
        byte[] payload = await File.ReadAllBytesAsync(fixture, cancellation);
        Assert.Equal(native.GetProperty("FixtureSHA256").GetString(), Convert.ToHexString(SHA256.HashData(payload)));
        uint savedMask = scenario switch
        {
            "Reset" => 0x04,
            "Trap" => 0x08,
            "Monitor" => 0x10,
            "Dma" => 0x20,
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        Assert.Equal(savedMask, BinaryPrimitives.ReadUInt32LittleEndian(
            payload.AsSpan(profile.GetProperty("AbsoluteFieldOffset").GetInt32())));
        Gate[] expected = Expected(model, scenario);
        string[] raw = native.GetProperty("Gates").EnumerateArray()
            .SelectMany(gate => gate.GetProperty("RawRows").EnumerateArray())
            .Select(row => row.GetString()!).ToArray();
        var nativeGates = LockstepValidator.ReadC64ExactObserverTrace(raw, 2 * ComparedClocks, expected[0].Clock,
                waitForResume: false, expectedResetExtras: string.Equals(scenario, "Reset", StringComparison.Ordinal) ? 2 : 0)
            .Where(row => row.Phase == ClockPhase.Phi2).Select(ProjectNativeGate).ToArray();
        AssertGates(expected, nativeGates);

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: model);
        var session = new EmulatorRuntimeSession("c64-host-interrupt", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var response = await service.RestoreSnapshotAsync(
            new RestoreSnapshotRequest(session.SessionId, new SnapshotDto("vice.native.vsf", 0, payload)), cancellation);
        Assert.Equal(RpcStatusCode.Ok, response.Status.Code);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        Assert.Equal((long)(mos6569 ? Mos6569SavedClock : Mos8565SavedClock), clock.TotalCycles);
        AssertGates(nativeGates, ObserveGates(board, clock));
    }

    /// <summary>2026-11-28, ac-native-c64-host-interrupt-resume. Read physical CPU transfers for each managed closing clock.</summary>
    internal static Gate[] ObserveGates(IMachine board, SystemClock clock, Action<int>? afterGate = null)
    {
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        List<Mos6502.BusCycleTransfer> transfers = [];
        var observed = new Gate[ComparedClocks];
        var previous = execution.TransferObserver;
        execution.TransferObserver = transfers.Add;
        try
        {
            for (int index = 0; index < observed.Length; index++)
            {
                transfers.Clear();
                clock.Step();
                observed[index] = new((ulong)clock.TotalCycles, clock.CaptureStagedInterruptMask(),
                    transfers.Select(ProjectManagedAccess).ToArray());
                afterGate?.Invoke(index);
            }
        }
        finally
        {
            execution.TransferObserver = previous;
        }
        return observed;
    }

    /// <summary>2026-11-28, ac-native-c64-host-interrupt-resume. Preserve the primary access and any ordered reset reads.</summary>
    internal static Gate ProjectNativeGate(C64ObserverRecord row) =>
        new(row.Clock, row.InterruptMask,
            [new(row.Access, row.Address, Assert.IsType<byte>(row.Data)), .. row.ResetTransfers ?? []]);

    /// <summary>2026-11-28, ac-native-c64-host-interrupt-resume. Preserve both dummy directions on the physical bus.</summary>
    private static C64ObserverRawAccess ProjectManagedAccess(Mos6502.BusCycleTransfer transfer) =>
        new(transfer.Access switch
        {
            Mos6502.BusCycleAccess.Read => C64ObserverAccess.Read,
            Mos6502.BusCycleAccess.Write => C64ObserverAccess.Write,
            Mos6502.BusCycleAccess.DummyRead => C64ObserverAccess.DummyRead,
            Mos6502.BusCycleAccess.DummyWrite => C64ObserverAccess.DummyWrite,
            _ => throw new ArgumentOutOfRangeException(nameof(transfer))
        }, transfer.Address, transfer.Data);

    /// <summary>2026-11-28, ac-native-c64-host-interrupt-resume. Change direction while preserving dummy status for a negative control.</summary>
    private static C64ObserverAccess OppositeDirection(C64ObserverAccess access) => access switch
    {
        C64ObserverAccess.Read => C64ObserverAccess.Write,
        C64ObserverAccess.Write => C64ObserverAccess.Read,
        C64ObserverAccess.DummyRead => C64ObserverAccess.DummyWrite,
        C64ObserverAccess.DummyWrite => C64ObserverAccess.DummyRead,
        _ => throw new ArgumentOutOfRangeException(nameof(access))
    };

    /// <summary>2026-11-28, ac-native-c64-host-interrupt-resume. Pinned VICE's first four closing gates for each input.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-native-c64-host-interrupt-resume). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    internal static Gate[] Expected(string model, string scenario)
    {
        if (string.Equals(scenario, "Reset", StringComparison.Ordinal))
            return [new(7, 0, new(C64ObserverAccess.Read, 0xfffc, 0xe2),
                    new(C64ObserverAccess.Read, 0xfffd, 0xfc), new(C64ObserverAccess.Read, 0xfce2, 0xa2)),
                new(8, 0, new C64ObserverRawAccess(C64ObserverAccess.Read, 0xfce3, 0xff)),
                new(9, 0, new C64ObserverRawAccess(C64ObserverAccess.Read, 0xfce4, 0x78)),
                new(10, 0, new C64ObserverRawAccess(C64ObserverAccess.Read, 0xfce5, 0x9a))];

        byte mask = string.Equals(scenario, "Dma", StringComparison.Ordinal) ? (byte)0x20 : (byte)0;
        if (string.Equals(model, "c64", StringComparison.Ordinal))
            return [new(Mos6569SavedClock + 1, mask, new C64ObserverRawAccess(C64ObserverAccess.Read, 0xe5cf, 0x85)),
                new(Mos6569SavedClock + 2, mask, new C64ObserverRawAccess(C64ObserverAccess.Read, 0xe5d0, 0xcc)),
                new(Mos6569SavedClock + 3, mask, new C64ObserverRawAccess(C64ObserverAccess.Write, 0x00cc, 0x00)),
                new(Mos6569SavedClock + 4, 0, new C64ObserverRawAccess(C64ObserverAccess.Read, 0xe5d1, 0x8d))];

        return [new(Mos8565SavedClock + 1, mask, new C64ObserverRawAccess(C64ObserverAccess.Read, 0x5769, 0xd0)),
            new(Mos8565SavedClock + 2, mask, new C64ObserverRawAccess(C64ObserverAccess.Read, 0x576a, 0xfb)),
            new(Mos8565SavedClock + 3, mask, new C64ObserverRawAccess(C64ObserverAccess.DummyRead, 0x576b, 0x60)),
            new(Mos8565SavedClock + 4, 0, new C64ObserverRawAccess(C64ObserverAccess.Read, 0x5766, 0xcd))];
    }

    /// <summary>2026-11-28, ac-native-c64-host-interrupt-resume. Require complete ordered equality.</summary>
    internal static void AssertGates(Gate[] expected, Gate[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (int index = 0; index < expected.Length; index++)
        {
            Assert.Equal(expected[index].Clock, actual[index].Clock);
            Assert.Equal(expected[index].Mask, actual[index].Mask);
            Assert.Equal(expected[index].Transfers, actual[index].Transfers);
        }
    }
}
