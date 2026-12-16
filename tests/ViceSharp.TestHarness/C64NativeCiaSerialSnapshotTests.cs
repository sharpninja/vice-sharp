using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Verify native CIA serial resume at the active and callback boundaries.</summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia-cnt-input, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64NativeCiaSerialSnapshotTests
{
    /// <summary>
    /// TR-LOCKSTEP-VSF-001 and FR-CIA-005.
    /// Use case: Restored cnt only shifts on a new rising edge.2026-11-28, ac-c64-native-cia-cnt-input. Preserve the held CNT level and unfinished receive on both CIAs.</summary>
    /// Acceptance:
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia-cnt-input, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial. This source maintenance does not authorize acceptance.</para></remarks>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Restored_cnt_only_shifts_on_a_new_rising_edge()
    {
        var cancellation = TestContext.Current.CancellationToken;
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf");
        byte[] bytes = await File.ReadAllBytesAsync(fixture, cancellation);
        var validator = new ViceVsfEnvelopeValidator();
        var launch = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);
        var envelope = validator.Validate(bytes, ViceMachineKind.C64Sc, launch);
        var cia1Module = Assert.Single(envelope.Modules, item => string.Equals(item.Name, "CIA1", global::System.StringComparison.Ordinal));
        var cia2Module = Assert.Single(envelope.Modules, item => string.Equals(item.Name, "CIA2", global::System.StringComparison.Ordinal));
        SetRestoredReceiveFixture(cia1Module,7,0x0b,0x80, bytes); // Four bits received, CNT low, SP high.
        SetRestoredReceiveFixture(cia2Module,8,0x03,0x40, bytes); // Four bits received, CNT high, SP low.
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), validator);
        var saved = await reader.ReadReadyAsync(reader.Prepare(bytes, launch), ViceMachineModel.C64CPal, cancellation);
        var serial = Assert.IsType<C64NativeSnapshotDevices>(saved.Continuation).CiaSerial;
        Assert.Equal((false, true), (serial[0].CntInput, serial[0].SpInput));
        Assert.Equal((true, false), (serial[1].CntInput, serial[1].SpInput));

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard();
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        C64ViceSnapshotStateBridge.ApplyCiaSerial(cia1, saved.Cia1.Cra, serial[0], (long)saved.Port.Clk);
        C64ViceSnapshotStateBridge.ApplyCiaSerial(cia2, saved.Cia2.Cra, serial[1], (long)saved.Port.Clk);
        var first = ((byte)0x0b, 4, true, false);
        var second = ((byte)0x03, 4, false, true);
        Assert.Equal(first, cia1.CaptureSerialInput());
        Assert.Equal(second, cia2.CaptureSerialInput());
        var rollback = new C64NativeSnapshotRollback(board);
        cia1.SetSerialClockInput(false);
        cia2.SetSerialClockInput(true);
        Assert.Equal(first, cia1.CaptureSerialInput());
        Assert.Equal(second, cia2.CaptureSerialInput());
        cia1.SetSerialClockInput(true);
        cia1.SetSerialClockInput(true);
        cia2.SetSerialClockInput(false);
        Assert.Equal(((byte)0x17, 5, true, true), cia1.CaptureSerialInput());
        Assert.Equal(((byte)0x03, 4, false, false), cia2.CaptureSerialInput());
        cia2.SetSerialClockInput(true);
        Assert.Equal(((byte)0x06, 5, false, true), cia2.CaptureSerialInput());
        rollback.Restore();
        Assert.Equal(first, cia1.CaptureSerialInput());
        Assert.Equal(second, cia2.CaptureSerialInput());
    }

    /// <summary>Performs the unchanged SetReceive local-function body for Restored_cnt_only_shifts_on_a_new_rising_edge with explicit stable captures.</summary>
    /// <param name="module">The unchanged module input to the original local function.</param>
    /// <param name="edges">The unchanged edges input to the original local function.</param>
    /// <param name="shifter">The unchanged shifter input to the original local function.</param>
    /// <param name="inputs">The unchanged inputs input to the original local function.</param>
    /// <param name="bytes">The original bytes fixture or observation input, passed without conversion or mutation.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-cia-cnt-input. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static void SetRestoredReceiveFixture(ViceSnapshotModuleDescriptor module, byte edges, byte shifter, byte inputs, byte[] bytes)         {
            // Pinned 2.5 fields in core/ciacore.c:2258-2349 and ciatimer.c:210-219.
            // The retained READY writer permits trailing bytes after those fields.
            var payload = bytes.AsSpan(module.Offset + ViceVsfEnvelopeValidator.ModuleHeaderLength,
                module.Length - ViceVsfEnvelopeValidator.ModuleHeaderLength);
            payload[14] &= 0xbf; // CRA input mode.
            payload[22] = edges;
            payload[45] = shifter;
            payload[49] = 0; // SHIFTER_HI.
            payload[50] = 0; // SDR_ALARM.
            payload[51] = inputs;
        }


    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Loaded or clocked serial state of one CIA.</summary>
    private sealed record SerialState(long Clock, byte Sdr, int Bits, ushort Shifter, uint Delay,
        bool Buffered, bool Cnt, bool SerialFlag);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Evidence from the two independently loaded VICE checkpoints.</summary>
    private sealed record SerialResume(SerialState Loaded, long? SavedAlarm, SerialState AfterFirstReload,
        SerialState AfterSecondReload, SerialState OtherCia);

    private static readonly SerialState Active = new(203, 0xa5, 10, 0x0a50, 0xf000, false, true, false);
    private static readonly SerialState LastRisePending = new(455, 0xa5, 1, 0xa500, 0x0004, false, false, true);
    private static readonly SerialState WithBufferedWrite = new(215, 0x3c, 10, 0x0a50, 0xf000, true, true, false);
    private static readonly ViceSnapshotManifest Rules = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
            new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Check stock outputs without resetting the shifter or altering CIA2.</summary>
    private static void AssertResume(SerialResume actual, bool pending)
    {
        Assert.Equal(pending ? LastRisePending : Active, actual.Loaded);
        Assert.Equal(pending ? 456L : (long?)null, actual.SavedAlarm);
        var afterFirst = pending
            ? new SerialState(458, 0xa5, 0, 0x4a00, 0x3000, false, true, true)
            : new SerialState(452, 0xa5, 1, 0xa500, 0, false, false, true);
        var afterSecond = new SerialState(pending ? 461 : 503, 0xa5, 0, 0x4a00, 0xf000, false, true, true);
        Assert.Equal(afterFirst, actual.AfterFirstReload);
        Assert.Equal(afterSecond, actual.AfterSecondReload);
        Assert.Equal(new SerialState(afterSecond.Clock, 0, 0, 0, 0xf000, false, true, false), actual.OtherCia);
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Both bytes retain their position in the serial stream.</summary>
    private static void AssertBufferedResume(SerialResume actual)
    {
        Assert.Equal(WithBufferedWrite, actual.Loaded);
        Assert.Null(actual.SavedAlarm);
        Assert.Equal(new SerialState(515, 0x3c, 14, 0x94f0, 0xf000, false, true, true), actual.AfterFirstReload);
        Assert.Equal(new SerialState(905, 0x3c, 0, 0x7800, 0xf000, false, true, true), actual.AfterSecondReload);
        Assert.Equal(new SerialState(905, 0, 0, 0, 0xf000, false, true, false), actual.OtherCia);
    }

    /// <summary>
    /// Use case: Mock Buffered Serial Resume Rejects Dropped Queue.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Reject dropping or prematurely taking the queued SDR byte.
    /// </summary>
    [Fact]
    public void MockBufferedSerialResumeRejectsDroppedQueue()
    {
        var middle = new SerialState(515, 0x3c, 14, 0x94f0, 0xf000, false, true, true);
        var after = new SerialState(905, 0x3c, 0, 0x7800, 0xf000, false, true, true);
        var expected = new SerialResume(WithBufferedWrite, null, middle, after,
            new SerialState(905, 0, 0, 0, 0xf000, false, true, false));
        AssertBufferedResume(expected);
        Assert.Throws<EqualException>(() => AssertBufferedResume(expected with { Loaded = WithBufferedWrite with { Buffered = false } }));
        Assert.Throws<EqualException>(() => AssertBufferedResume(expected with { Loaded = WithBufferedWrite with { Shifter = 0x78 } }));
        Assert.Throws<EqualException>(() => AssertBufferedResume(expected with { AfterFirstReload = middle with { Buffered = true } }));
        Assert.Throws<EqualException>(() => AssertBufferedResume(expected with { AfterSecondReload = after with { Bits = 3 } }));
    }

    /// <summary>
    /// Use case: Mock Serial Resume Rejects Restart And Lost Alarm.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Reject altered serial data, delay history, lost callbacks and cross-CIA state.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MockSerialResumeRejectsRestartAndLostAlarm(bool pending)
    {
        var before = pending ? LastRisePending : Active;
        var middle = pending
            ? new SerialState(458, 0xa5, 0, 0x4a00, 0x3000, false, true, true)
            : new SerialState(452, 0xa5, 1, 0xa500, 0, false, false, true);
        var after = new SerialState(pending ? 461 : 503, 0xa5, 0, 0x4a00, 0xf000, false, true, true);
        var other = new SerialState(after.Clock, 0, 0, 0, 0xf000, false, true, false);
        var expected = new SerialResume(before, pending ? 456L : null, middle, after, other);
        AssertResume(expected, pending);
        foreach (var wrong in new[]
        {
            expected with { Loaded = before with { Sdr = 0 } },
            expected with { Loaded = before with { Bits = 16 } },
            expected with { Loaded = before with { Shifter = 0 } },
            expected with { Loaded = before with { Delay = before.Delay ^ 4 } },
            expected with { Loaded = before with { Buffered = true } },
            expected with { Loaded = before with { Cnt = !before.Cnt } },
            expected with { SavedAlarm = pending ? null : 204 },
            expected with { AfterFirstReload = middle with { Clock = middle.Clock + 1 } },
            expected with { AfterFirstReload = middle with { Cnt = !middle.Cnt } },
            expected with { AfterSecondReload = after with { SerialFlag = false } },
            expected with { OtherCia = other with { Sdr = 0xa5, SerialFlag = true } }
        })
            Assert.Throws<EqualException>(() => AssertResume(wrong, pending));
    }

    /// <summary>
    /// Use case: Native resume preserves serial output.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Bind the mock-tested observations to both stock PAL variants.
    /// </summary>
    /// <param name="profile">The original profile test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="fixtureName">The original fixtureName test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="fixtureHash">The original fixtureHash test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-cia-cnt-input, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("c64c", "serial-active.vsf", "44AAB39D6BE0C88E2570D8E8F5C3918685496E0F5B9CF34C7BFA3C5ED1C8CEA4")]
    [InlineData("c64c", "serial-455.vsf", "9F993E06D756265345751FEF351394EA617D2053A43457DDF768F99D0E48FE4A")]
    [InlineData("c64c", "serial-buffered.vsf", "81F51C2C9297577822C0B82D4BCC17F3FFB88479CE51AEE9C8BD6F029085210D")]
    [InlineData("c64", "serial-active.vsf", "422AD177D5D5DF5DC0D0188429075A36133CF65E45233CA61576EBE02FC44FD8")]
    [InlineData("c64", "serial-455.vsf", "9426B33C89AD9CF85360E99E1DAF668646B4382B961F3A8929311B4BD09977A5")]
    [InlineData("c64", "serial-buffered.vsf", "5CFA2B11859932B96ED9CF5F8D8E2D649484D9E0B518C325E63F98B762B1B04B")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_resume_preserves_serial_output(string profile, string fixtureName, string fixtureHash)
    {
        var cancellation = TestContext.Current.CancellationToken;
        bool c64c = string.Equals(profile, "c64c", global::System.StringComparison.Ordinal);
        string variable = c64c ? "VICESHARP_C64C_SERIAL_VSF_DIR" : "VICESHARP_C64_SERIAL_VSF_DIR";
        string folder = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"Set {variable} to the pinned CIA serial snapshots.");
        string fixture = Path.Combine(folder, fixtureName);
        byte[] original = await File.ReadAllBytesAsync(fixture, cancellation);
        Assert.Equal(fixtureHash, Convert.ToHexString(SHA256.HashData(original)));
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var active = await reader.ReadReadyAsync(reader.Prepare(original, Rules),
            c64c ? ViceMachineModel.C64CPal : ViceMachineModel.C64Pal, cancellation);
        var native = active.Continuation!.CiaSerial[0];
        var expected = fixtureName switch
        {
            "serial-455.vsf" => LastRisePending,
            "serial-buffered.vsf" => WithBufferedWrite,
            _ => Active
        };
        Assert.Equal(expected, new SerialState((long)active.Port.Clk, native.Sdr, native.HalfEdges, native.Shifter,
            native.Delay, native.Buffered, native.CntOutput, (active.Cia1.InterruptFlags & 0x08) != 0));

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var session = new EmulatorRuntimeSession("c64-native-cia-serial", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        transaction.Commit(transaction.Begin(session), () => new C64NativeSnapshotRollback(board).Restore,
            () => C64ViceSnapshotStateBridge.Apply(board, active), cancellation);

        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var loaded = Sample(cia1);
        int middleClock = fixtureName switch { "serial-455.vsf" => 458, "serial-buffered.vsf" => 515, _ => 452 };
        int afterClock = fixtureName switch { "serial-455.vsf" => 461, "serial-buffered.vsf" => 905, _ => 503 };
        clock.Step(middleClock - clock.TotalCycles);
        var middle = Sample(cia1);
        clock.Step(afterClock - clock.TotalCycles);
        var actual = new SerialResume(loaded, (long?)native.AlarmClock, middle, Sample(cia1), Sample(cia2));
        if (string.Equals(fixtureName, "serial-buffered.vsf", global::System.StringComparison.Ordinal))
            AssertBufferedResume(actual);
        else
            AssertResume(actual, pending: string.Equals(fixtureName, "serial-455.vsf", global::System.StringComparison.Ordinal));

        SerialState Sample(Mos6526 cia)
        {
            var state = cia.CaptureSerialOutput();
            return new SerialState(clock.TotalCycles, cia.CaptureSdr(), state.SrBits, (ushort)state.Shifter,
                state.Delay, state.Valid, state.CntOutput, (cia.DebugInterruptFlags & 0x08) != 0);
        }
    }
}
