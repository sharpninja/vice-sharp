using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia2-nmi-ownership.
/// Verify that the CIA2 source level and the CPU's pending NMI survive independently.
/// </summary>
/// <remarks>2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-cia2-nmi-ownership. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64NativeCia2NmiSnapshotTests
{
    private sealed record Checkpoint(long Clock, ushort Pc, byte HandlerCount, byte CiaFlags, bool LineAsserted, long? PendingClock);
    private sealed record Resume(Checkpoint Loaded, Mos6502.BusCycleTransfer? VectorHigh, Checkpoint First, Checkpoint Final);

    private static readonly Checkpoint Pending = new(295, 0x0828, 0, 0x81, true, 295);
    private static readonly Checkpoint Serviced = new(404, 0x0828, 1, 0x81, true, null);
    private static readonly ViceSnapshotManifest Rules = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
            new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);

    /// <summary>Check the restart, interrupt admission, and side effect against independent pinned VICE checkpoints.</summary>
    private static void AssertResume(Resume actual, bool pending, bool c64c)
    {
        Assert.Equal(pending ? Pending with { PendingClock = c64c ? 295 : 296 } : Serviced, actual.Loaded);
        Assert.Equal(pending ? new Mos6502.BusCycleTransfer(Mos6502.BusCycleAccess.Read, 0xfffb, 0x09) : null,
            actual.VectorHigh);
        Assert.Equal(pending ? new Checkpoint(305, 0x0900, 0, 0x81, true, null) : Serviced, actual.First);
        Assert.Equal(new Checkpoint(pending ? 371 : 464, 0x0828, 1, 0x81, true, null), actual.Final);
    }

    /// <summary>
    /// Use case: Mock Nmi Resume Distinguishes Level From Pending Edge.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia2-nmi-ownership.
    /// Reject source-derived pending state, missed service, premature vector, and duplicate service.
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void MockNmiResumeDistinguishesLevelFromPendingEdge(bool pending, bool c64c)
    {
        var before = pending ? Pending with { PendingClock = c64c ? 295 : 296 } : Serviced;
        var first = pending ? new Checkpoint(305, 0x0900, 0, 0x81, true, null) : Serviced;
        var after = new Checkpoint(pending ? 371 : 464, 0x0828, 1, 0x81, true, null);
        var expected = new Resume(before,
            pending ? new Mos6502.BusCycleTransfer(Mos6502.BusCycleAccess.Read, 0xfffb, 0x09) : null, first, after);
        AssertResume(expected, pending, c64c);

        foreach (var wrong in new[]
        {
            expected with { Loaded = before with { LineAsserted = false } },
            expected with { Loaded = before with { CiaFlags = 0 } },
            expected with { Loaded = before with { PendingClock = pending ? null : 404 } },
            expected with { VectorHigh = new Mos6502.BusCycleTransfer(Mos6502.BusCycleAccess.Read, 0xffff, 0x09) },
            expected with { First = first with { Clock = first.Clock - 1 } },
            expected with { First = first with { Pc = pending ? (ushort)0x0828 : (ushort)0x0900 } },
            expected with { First = first with { PendingClock = first.Clock } },
            expected with { Final = after with { HandlerCount = pending ? (byte)0 : (byte)2 } },
            expected with { Final = after with { LineAsserted = false } }
        })
            Assert.Throws<EqualException>(() => AssertResume(wrong, pending, c64c));
    }

    /// <summary>
    /// Use case: Native resume preserves pending nmi independently of its source.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia2-nmi-ownership.
    /// Load the two original CIA2 source checkpoints and clock the managed CPU through the next service opportunity.
    /// </summary>
    [Theory]
    [InlineData("c64c", true, "VICESHARP_C64_CIA2_PENDING_NMI_VSF", "BE4BA5F65050CA4CBAE92C6ED73A53416712A316754EFDBC6DD03B53AC4D7B08")]
    [InlineData("c64c", false, "VICESHARP_C64_CIA2_SERVICED_NMI_VSF", "203BDC1826C91CBD1123E9A714C91A767D5FD1853BDC69227013B6AFEA481412")]
    [InlineData("c64", true, "VICESHARP_C64_OLD_CIA2_PENDING_NMI_VSF", "BDEE448722149625334228D6D2A91BB0254DE7FBB15322112B69DCD64C60BBED")]
    [InlineData("c64", false, "VICESHARP_C64_OLD_CIA2_SERVICED_NMI_VSF", "0A1C5BA3481810718263E38D90E3E2E521A67DCF3C01672E9043DDAE1AEAD6B3")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_resume_preserves_pending_nmi_independently_of_its_source(
        string profile, bool pending, string variable, string hash)
    {
        var cancellation = TestContext.Current.CancellationToken;
        bool c64c = global::System.String.Equals(profile, "c64c", global::System.StringComparison.Ordinal);
        string path = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"Set {variable} to the pinned CIA2 NMI snapshot.");
        byte[] image = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(image)));
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var native = await reader.ReadReadyAsync(reader.Prepare(image, Rules),
            c64c ? ViceMachineModel.C64CPal : ViceMachineModel.C64Pal, cancellation);

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsType<Mos6502>(board.Devices.GetByRole(DeviceRole.Cpu));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var memory = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var session = new EmulatorRuntimeSession("c64-native-cia2-nmi", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        transaction.Commit(transaction.Begin(session), () => new C64NativeSnapshotRollback(board).Restore,
            () => C64ViceSnapshotStateBridge.Apply(board, native), cancellation);

        var loaded = Sample();
        Mos6502.BusCycleTransfer? vectorHigh = null;
        if (pending)
        {
            var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
            clock.Step(9);
            execution.TransferObserver = transfer => vectorHigh = transfer;
            clock.Step();
            execution.TransferObserver = null;
            // VICE's monitor samples after committing the vector. Close the
            // register-only part with the same host-step seam the board uses.
            Assert.True(execution.TryCompleteInstructionForStep());
        }
        var first = Sample();
        clock.Step((pending ? 371 : 464) - clock.TotalCycles);
        AssertResume(new Resume(loaded, vectorHigh, first, Sample()), pending, c64c);

        Checkpoint Sample()
        {
            var source = cia2.CaptureIrqPipeline();
            return new Checkpoint(clock.TotalCycles, cpu.PC, memory.Span[0xc000], source.Flags, source.LineAsserted,
                clock.CaptureStagedInterruptClocks().PendingNmiClock);
        }
    }
}
