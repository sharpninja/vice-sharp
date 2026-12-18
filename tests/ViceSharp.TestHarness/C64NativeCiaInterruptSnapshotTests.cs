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
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline.
/// Compare the saved CIA latch, physical IRQ and resumed CPU read with pinned x64sc.
/// </summary>
/// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-cia-interrupt-pipeline). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64NativeCiaInterruptSnapshotTests
{
    private sealed record CiaInterrupt(byte Flags, bool Asserted, int Delay, byte Ack, byte New, long? LastRead);
    private sealed record InterruptResume(long ArmedClock, CiaInterrupt Armed, bool ArmedBoardIrq,
        long AcknowledgedClock, CiaInterrupt Acknowledged, bool AcknowledgedBoardIrq,
        CiaInterrupt OtherCia, long ContinuedClock, long? ContinuedReadClock, byte ReadValue, bool ContinuedBoardIrq);

    private static readonly CiaInterrupt Idle = new(0, false, 0, 0, 0, null);
    private static readonly CiaInterrupt Armed = new(0x81, true, 0, 0, 0, null);
    private static readonly ViceSnapshotManifest Rules = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
            new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);

    /// <summary>Compare the native load boundary and first continued CPU read for each PAL model.</summary>
    private static void AssertResume(InterruptResume actual, bool c64c)
    {
        Assert.Equal(209, actual.ArmedClock);
        Assert.Equal(Armed, actual.Armed);
        Assert.True(actual.ArmedBoardIrq);
        Assert.Equal(213, actual.AcknowledgedClock);
        Assert.Equal(new CiaInterrupt(c64c ? (byte)0x81 : (byte)0x80, false, 0x2002, 0, 0, 212),
            actual.Acknowledged);
        Assert.False(actual.AcknowledgedBoardIrq);
        Assert.Equal(Idle, actual.OtherCia);
        Assert.Equal(217, actual.ContinuedClock);
        Assert.Equal(216L, actual.ContinuedReadClock);
        Assert.Equal(c64c ? (byte)0x81 : (byte)0x00, actual.ReadValue);
        Assert.False(actual.ContinuedBoardIrq);
    }

    /// <summary>
    /// Use case: Mock Acknowledged Interrupt Rejects Stale Flags Driving Irq.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline.
    /// Prove the test rejects reconstructed IRQ state and the corrected-but-incompatible ACK decoding.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MockAcknowledgedInterruptRejectsStaleFlagsDrivingIrq(bool c64c)
    {
        var ack = new CiaInterrupt(c64c ? (byte)0x81 : (byte)0x80, false, 0x2002, 0, 0, 212);
        var expected = new InterruptResume(209, Armed, true, 213, ack, false, Idle, 217, 216,
            c64c ? (byte)0x81 : (byte)0x00, false);
        AssertResume(expected, c64c);

        foreach (var wrong in new[]
        {
            expected with { Armed = Armed with { Asserted = false } },
            expected with { ArmedBoardIrq = false },
            expected with { Acknowledged = ack with { Flags = 0 } },
            expected with { Acknowledged = ack with { Asserted = true } },
            expected with { Acknowledged = ack with { Delay = 0 } },
            expected with { Acknowledged = ack with { Ack = 0x81 } },
            expected with { Acknowledged = ack with { New = 0x01 } },
            expected with { Acknowledged = ack with { LastRead = 213 } },
            expected with { AcknowledgedBoardIrq = true },
            expected with { OtherCia = Armed },
            expected with { ContinuedClock = 218 },
            expected with { ContinuedReadClock = 212 },
            expected with { ReadValue = (byte)(expected.ReadValue ^ 0x81) },
            expected with { ContinuedBoardIrq = true }
        })
            Assert.ThrowsAny<XunitException>(() => AssertResume(wrong, c64c));
    }

    /// <summary>
    /// Use case: Native resume preserves acknowledged interrupt.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline.
    /// Load independent, hash-pinned VICE checkpoints into the registered clock and execute the next LDA.
    /// </summary>
    /// <param name="profile">The existing profile input.</param>
    /// <param name="armedHash">The existing armedHash input.</param>
    /// <param name="ackHash">The existing ackHash input.</param>
    /// <returns>The task representing the existing asynchronous operation and its original result.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-c64-native-cia-interrupt-pipeline). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Theory]
    [InlineData("c64", "CB25D1CD86EA074F9DF815B0DA51F554DD3769F2B7A84B8A07A080C5E9AC7B5D",
        "2390F62BF08FC4AA74CD1E747BA8E104AF8C73DAFBED8FF77C65F686912E08CE")]
    [InlineData("c64c", "0D7E64BAAD7368DAF43A4FC754487F1CB84DF929A6B2D32978CE0C49C862BE92",
        "A9F05BCB6BC315210A7E86E956EB7A197461EDE016B7D2CC924D42FB0DBB7E29")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_resume_preserves_acknowledged_interrupt(string profile, string armedHash, string ackHash)
    {
        var cancellation = TestContext.Current.CancellationToken;
        bool c64c = string.Equals(profile, "c64c", global::System.StringComparison.Ordinal);
        string variable = c64c ? "VICESHARP_C64C_IRQ_VSF_DIR" : "VICESHARP_C64_IRQ_VSF_DIR";
        string folder = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"Set {variable} to the pinned CIA interrupt snapshots.");
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsType<Mos6502>(board.Devices.GetByRole(DeviceRole.Cpu));
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var session = new EmulatorRuntimeSession("c64-native-cia-irq", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);

        await RestoreAsync("armed.vsf", armedHash);
        long armedClock = clock.TotalCycles;
        var armed = Sample(cia1);
        bool armedBoardIrq = clock.LiveIrqAsserted;

        await RestoreAsync("ack.vsf", ackHash);
        long ackClock = clock.TotalCycles;
        var ack = Sample(cia1);
        bool ackBoardIrq = clock.LiveIrqAsserted;
        var other = Sample(cia2);

        clock.Step(4);
        AssertResume(new InterruptResume(armedClock, armed, armedBoardIrq, ackClock, ack, ackBoardIrq,
            other, clock.TotalCycles, Sample(cia1).LastRead, cpu.A, clock.LiveIrqAsserted), c64c);

        CiaInterrupt Sample(Mos6526 cia)
        {
            var state = cia.CaptureIrqPipeline();
            long? lastRead = state.LastRead < state.Clock - 120
                ? null : clock.TotalCycles + state.LastRead - state.Clock;
            // A reset CIA uses a local -2 sentinel when there is no saved ICR read.
            if (state.LastRead == -2)
                lastRead = null;
            return new CiaInterrupt(state.Flags, state.LineAsserted, state.Delay, state.AckFlags, state.NewFlags, lastRead);
        }

        async Task RestoreAsync(string file, string hash)
        {
            var image = await File.ReadAllBytesAsync(Path.Combine(folder, file), cancellation).ConfigureAwait(true);
            Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(image)));
            var state = await reader.ReadReadyAsync(reader.Prepare(image, Rules),
                c64c ? ViceMachineModel.C64CPal : ViceMachineModel.C64Pal, cancellation).ConfigureAwait(true);
            transaction.Commit(transaction.Begin(session), () => new C64NativeSnapshotRollback(board).Restore,
                () => C64ViceSnapshotStateBridge.Apply(board, state), cancellation);
        }
    }
}
