using System.Buffers.Binary;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16. Specify the independently derived CIA2 TOD and interrupt continuation
/// observations for TR-LOCKSTEP-VSF-001 and TEST-SNP-002/ac-01.
/// </summary>
/// <remarks>
/// The input fields are CIA 2.5 payload values, derived from VICE
/// cc67418cba58e71d8e70fd353e9de47199ad2075. The scripted observations do not
/// represent a native capture. The bound cases feed the same comparators from
/// the CIA2 apply callback, closing gates and guest reads of the receiving C64.
/// </remarks>
public sealed class C64NativeCia2MandatoryContinuationTests
{
    private sealed record TodPayload(long MainCpuClock, byte Cra, uint Live, uint Alarm,
        byte Status, uint Latch, long DeadlineDelta, byte Divider, byte InterruptMask);

    private sealed record TodReadout(uint Live, uint Alarm, uint Latch, bool Latched, bool Stopped,
        byte Divider, byte InterruptFlags, byte InterruptMask, bool NmiAsserted);

    private sealed record TodResume(long ApplyClock, long LoadedDeadline, TodReadout Applied,
        long BeforeDispatchClock, TodReadout BeforeDispatch, long AfterDispatchClock, TodReadout AfterDispatch,
        byte FirstTenths, bool LatchedAfterTenths, byte SecondTenths);

    private sealed record InterruptPayload(long MainCpuClock, byte Flags, byte Mask, byte ReadIcr,
        byte Line, uint Delay, byte ReaderAck, byte ReaderNew);

    private sealed record InterruptReadout(byte Flags, byte Mask, bool NmiAsserted, long? LastRead,
        long NextClock, uint Delay, byte Ack, byte New);

    private sealed record InterruptResume(long ApplyClock, InterruptReadout Cia2, InterruptReadout Cia1,
        long ClosingClock, long GuestReadClock, byte GuestRead, bool NmiAfterRead);

    // VICE core/ciacore.c:2407-2410,2436-2464,2511: live, alarm, status, latch, delta and divider.
    private static readonly TodPayload SavedTod = new(300, 0x00, 0x01234508, 0x01234509,
        0x01, 0x01234407, 5, 5, 0);

    // VICE core/ciacore.c:2441-2446,2542-2551: reproduce the C64C acknowledged CIA1
    // payload's relevant fields in CIA2, including the two bytes actually consumed by
    // the CIA 2.5 reader. The sibling in this detached case has no interrupt history.
    private static readonly InterruptPayload SavedInterrupt = new(213, 0x81, 0x01, 0x81,
        0, 0x2002, 0, 0);

    /// <summary>
    /// 2026-12-16. TR-LOCKSTEP-VSF-001/ac-c64-native-cia-tod, TEST-SNP-002/ac-01
    /// and FR-CIA-002/ac-c64-tod-alarm-source-slot.
    /// Use case: Restore CIA2 running with a held TOD read latch and a power pulse due at the divider match.
    /// Acceptance: Match the distinct live, alarm and latch values at apply, hold through the deadline's
    /// closing gate, then advance the live time and latch the alarm flag at the following gate.
    /// A CIA2 tenths read returns the saved latch before exposing the updated live tenths.
    /// </summary>
    [Fact]
    public void Mock_CIA2_active_TOD_resumes_at_saved_source_deadline_and_releases_latch()
    {
        var applied = new TodReadout(0x01234508, 0x01234509, 0x01234407, true, false, 5, 0, 0, false);
        var beforeDispatch = new TodReadout(0x01234508, 0x01234509, 0x01234407, true, false, 5, 0, 0, false);
        var afterDispatch = new TodReadout(0x01234509, 0x01234509, 0x01234407, true, false, 0, 0x04, 0, false);
        var observed = new TodResume(300, 305, applied, 305, beforeDispatch, 306, afterDispatch, 0x07, false, 0x09);
        AssertTodResume(SavedTod, observed);

        Reject(observed with { ApplyClock = 301 });
        Reject(observed with { LoadedDeadline = 306 });
        Reject(observed with { Applied = applied with { Live = 0x01000000 } });
        Reject(observed with { Applied = applied with { Alarm = 0 } });
        Reject(observed with { Applied = applied with { Latch = applied.Live } });
        Reject(observed with { Applied = applied with { Latched = false } });
        Reject(observed with { Applied = applied with { Stopped = true } });
        Reject(observed with { Applied = applied with { Divider = 4 } });
        Reject(observed with { BeforeDispatchClock = 304 });
        Reject(observed with { BeforeDispatch = afterDispatch });
        Reject(observed with { AfterDispatchClock = 307 });
        Reject(observed with { AfterDispatch = beforeDispatch });
        Reject(observed with { AfterDispatch = afterDispatch with { Divider = 5 } });
        Reject(observed with { AfterDispatch = afterDispatch with { Latch = afterDispatch.Live } });
        Reject(observed with { AfterDispatch = afterDispatch with { InterruptFlags = 0 } });
        Reject(observed with { AfterDispatch = afterDispatch with { NmiAsserted = true } });
        Reject(observed with { FirstTenths = 0x09 });
        Reject(observed with { LatchedAfterTenths = true });
        Reject(observed with { SecondTenths = 0x07 });

        static void Reject(TodResume wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertTodResume(SavedTod, wrong));
    }

    /// <summary>
    /// 2026-12-16. TR-LOCKSTEP-VSF-001/ac-c64-native-cia-interrupt-pipeline
    /// and TEST-SNP-002/ac-01.
    /// Use case: Restore recent CIA2 ICR history on a PAL C64C while the physical NMI source is released.
    /// Acceptance: Preserve CIA2's nonzero raw latch, read age, next IFR clock and pending delay word.
    /// Keep CIA1 independent and return $81 at the next guest CIA2 ICR read on source clock 216.
    /// </summary>
    [Fact]
    public void Mock_CIA2_acknowledged_IFR_restores_recent_read_and_resumes_ICR()
    {
        var cia2 = new InterruptReadout(0x81, 0x01, false, 212, 214, 0x2002, 0, 0);
        var cia1 = new InterruptReadout(0, 0, false, null, 214, 0, 0, 0);
        var observed = new InterruptResume(213, cia2, cia1, 217, 216, 0x81, false);
        AssertInterruptResume(SavedInterrupt, observed);

        Reject(observed with { ApplyClock = 212 });
        Reject(observed with { Cia2 = cia1, Cia1 = cia2 });
        Reject(observed with { Cia2 = cia2 with { Flags = 0 } });
        Reject(observed with { Cia2 = cia2 with { Mask = 0 } });
        Reject(observed with { Cia2 = cia2 with { NmiAsserted = true } });
        Reject(observed with { Cia2 = cia2 with { LastRead = null } });
        Reject(observed with { Cia2 = cia2 with { LastRead = 213 } });
        Reject(observed with { Cia2 = cia2 with { NextClock = 213 } });
        Reject(observed with { Cia2 = cia2 with { Delay = 0x0220 } });
        Reject(observed with { Cia2 = cia2 with { Delay = 0x2000 } });
        Reject(observed with { Cia2 = cia2 with { Ack = 0x81 } });
        Reject(observed with { Cia2 = cia2 with { New = 0x01 } });
        Reject(observed with { Cia1 = cia1 with { LastRead = 212 } });
        Reject(observed with { ClosingClock = 216 });
        Reject(observed with { GuestReadClock = 212 });
        Reject(observed with { GuestRead = 0 });
        Reject(observed with { NmiAfterRead = true });

        static void Reject(InterruptResume wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertInterruptResume(SavedInterrupt, wrong));
    }

    private static readonly ViceSnapshotManifest Rules = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
            new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);

    /// <summary>
    /// 2026-12-16. TR-LOCKSTEP-VSF-001/ac-c64-native-cia-tod, TEST-SNP-002/ac-01
    /// and FR-CIA-002/ac-c64-tod-alarm-source-slot.
    /// Use case: Native-load a derived CIA2 TOD payload in the original stock PAL TOD container.
    /// Acceptance: The native export and the synchronous CIA2 apply capture preserve the derived load,
    /// and live clocks and mapped reads satisfy the mock's transition and latch assertions.
    /// </summary>
    /// <param name="profile">The receiving PAL C64 model.</param>
    /// <param name="variable">The environment variable for the original stock TOD file.</param>
    /// <param name="hash">The untouched stock file SHA-256.</param>
    /// <returns>The native-load and managed-resume verification task.</returns>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [InlineData("c64c", "VICESHARP_C64C_TOD_SIX_VSF", "249D2B546F6E11FCFAFCA4DCFE47B9F1FD4EF4867970D1244223D93A14334A67")]
    [InlineData("c64", "VICESHARP_C64_TOD_SIX_VSF", "79290D85A0D017ABFCA0CCAF7789247D065218F27594BB7813092D6138515282")]
    public async Task Native_derived_CIA2_active_TOD_resumes_at_saved_source_deadline(string profile, string variable, string hash)
    {
        var cancel = TestContext.Current.CancellationToken;
        byte[] image = await ReadPinnedImageAsync(variable, hash, cancel).ConfigureAwait(true);
        var saved = SavedTod with { MainCpuClock = 273 };
        SetTodPayload(image, saved);

        var native = await ReadNativeAsync(image, profile, cancel).ConfigureAwait(true);
        var devices = Assert.IsType<C64NativeSnapshotDevices>(native.Continuation);
        var exported = devices.CiaTod[1];
        Assert.Equal((ulong)(saved.MainCpuClock + saved.DeadlineDelta), exported.AlarmClock);
        Assert.Equal(ExpectedTodAtLoad(saved), new TodReadout(exported.Live, exported.Alarm, exported.Latch,
            exported.Latched, exported.Stopped, exported.Divider, native.Cia2.InterruptFlags,
            native.Cia2.IrqMask, devices.CiaInterrupts[1].LineAsserted));

        CheckLiveTod(profile, native, saved);
    }

    /// <summary>
    /// 2026-12-16. TR-LOCKSTEP-VSF-001/ac-c64-native-cia-interrupt-pipeline and TEST-SNP-002/ac-01.
    /// Use case: Native-load the retained PAL CIA1 acknowledge lanes transposed to CIA2,
    /// and redirect the original guest ICR instruction to CIA2.
    /// Acceptance: At CIA2 apply, retain the physical line, raw latch, read history and pipeline
    /// from the native export, then obtain the revision-specific result from a live guest read.
    /// </summary>
    /// <param name="profile">The receiving PAL C64 model.</param>
    /// <param name="variable">The environment variable for the pinned IRQ fixture directory.</param>
    /// <param name="hash">The untouched stock acknowledge file SHA-256.</param>
    /// <param name="expectedRead">The pinned ICR result for this CIA revision.</param>
    /// <returns>The native-load and managed-resume verification task.</returns>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [InlineData("c64c", "VICESHARP_C64C_IRQ_VSF_DIR", "A9F05BCB6BC315210A7E86E956EB7A197461EDE016B7D2CC924D42FB0DBB7E29", (byte)0x81)]
    [InlineData("c64", "VICESHARP_C64_IRQ_VSF_DIR", "2390F62BF08FC4AA74CD1E747BA8E104AF8C73DAFBED8FF77C65F686912E08CE", (byte)0x00)]
    public async Task Native_derived_CIA2_acknowledged_IFR_restores_recent_read_and_resumes_ICR(
        string profile, string variable, string hash, byte expectedRead)
    {
        var cancel = TestContext.Current.CancellationToken;
        byte[] image = await ReadPinnedImageAsync(variable, hash, cancel, "ack.vsf").ConfigureAwait(true);
        bool c64c = string.Equals(profile, "c64c", StringComparison.Ordinal);
        var saved = c64c ? SavedInterrupt : SavedInterrupt with { Flags = 0x80 };
        TransposeAcknowledgeToCia2(image);

        var native = await ReadNativeAsync(image, profile, cancel).ConfigureAwait(true);
        var exported = Assert.IsType<C64NativeSnapshotDevices>(native.Continuation).CiaInterrupts[1];
        Assert.Equal(ExpectedInterruptAtLoad(saved), new InterruptReadout(native.Cia2.InterruptFlags, native.Cia2.IrqMask,
            exported.LineAsserted, (long?)exported.LastRead, (long)exported.NextClock,
            exported.Delay, exported.AckFlags, exported.NewFlags));

        CheckLiveInterrupt(profile, native, saved, expectedRead);
    }

    /// <summary>2026-12-16, TEST-SNP-002/ac-01. Read and hash the unmodified stock fixture before deriving input.</summary>
    private static async Task<byte[]> ReadPinnedImageAsync(string variable, string hash, CancellationToken cancel,
        string? file = null)
    {
        string location = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"Set {variable} to the pinned snapshot location.");
        string path = file is null ? location : Path.Combine(location, file);
        byte[] image = await File.ReadAllBytesAsync(path, cancel).ConfigureAwait(true);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(image)));
        return image;
    }

    /// <summary>2026-12-16, TEST-SNP-002/ac-01. Use the production stock snapshot reader for the derived image.</summary>
    private static ValueTask<C64ViceSnapshotStateBridge.State> ReadNativeAsync(byte[] image, string profile, CancellationToken cancel)
    {
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var model = string.Equals(profile, "c64c", StringComparison.Ordinal) ? ViceMachineModel.C64CPal : ViceMachineModel.C64Pal;
        return reader.ReadReadyAsync(reader.Prepare(image, Rules), model, cancel);
    }

    /// <summary>2026-12-16, TEST-SNP-002/ac-01. Find a payload by validated VSF framing.</summary>
    private static int PayloadOffset(ViceSnapshotEnvelope envelope, string name) =>
        Assert.Single(envelope.Modules, module => string.Equals(module.Name, name, StringComparison.Ordinal)).Offset
        + ViceVsfEnvelopeValidator.ModuleHeaderLength;

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-tod. Set the derived CIA 2.5 TOD fields in memory.</summary>
    private static void SetTodPayload(byte[] image, TodPayload saved)
    {
        var envelope = new ViceVsfEnvelopeValidator().Validate(image, ViceMachineKind.C64Sc, Rules);
        int offset = PayloadOffset(envelope, "CIA2");
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(offset + 8, 4), saved.Live);
        image[offset + 13] = saved.InterruptMask;
        image[offset + 14] = saved.Cra;
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(offset + 23, 4), saved.Alarm);
        image[offset + 28] = saved.Status;
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(offset + 29, 4), saved.Latch);
        BinaryPrimitives.WriteInt64LittleEndian(image.AsSpan(offset + 33, 8), saved.DeadlineDelta);
        image[offset + 48] = saved.Divider;
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-interrupt-pipeline.
    /// Move only the serialized IFR fields, including the encoded ACK/NEW doubles, into CIA2.
    /// </summary>
    private static void TransposeAcknowledgeToCia2(byte[] image)
    {
        var envelope = new ViceVsfEnvelopeValidator().Validate(image, ViceMachineKind.C64Sc, Rules);
        int cia1 = PayloadOffset(envelope, "CIA1");
        int cia2 = PayloadOffset(envelope, "CIA2");
        ReadOnlySpan<int> byteFields = [13, 20, 27, 47];
        foreach (int offset in byteFields)
        {
            image[cia2 + offset] = image[cia1 + offset];
            image[cia1 + offset] = 0;
        }

        const int delayOffset = 57;
        const int savedInterruptLength = 20; // IFR_DELAY (DWORD), ACK (double), NEW (double).
        image.AsSpan(cia1 + delayOffset, savedInterruptLength).CopyTo(image.AsSpan(cia2 + delayOffset, savedInterruptLength));
        image.AsSpan(cia1 + delayOffset, savedInterruptLength).Clear();

        // c64/c64memsnapshot.c:217-221: physical RAM follows four C64MEM bytes.
        // The retained MAINCPU at $0827 is about to execute LDA $DC0D.
        int instruction = PayloadOffset(envelope, "C64MEM") + 4 + 0x0827;
        Assert.Equal(0xAD, image[instruction]);
        Assert.Equal(0x0D, image[instruction + 1]);
        Assert.Equal(0xDC, image[instruction + 2]);
        image[instruction + 2] = 0xDD;
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-tod. Sample the CIA2 apply stage, two gates and mapped reads.</summary>
    private static void CheckLiveTod(string profile, C64ViceSnapshotStateBridge.State native, TodPayload saved)
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var clock = board.Clock;
        var cia = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var memory = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        TodReadout? applied = null;
        long applyClock = -1;
        long deadline = -1;
        C64ViceSnapshotStateBridge.Apply(board, native, preserveDestinationPowerContext: true, onModuleApplied: stage =>
        {
            if (string.Equals(stage, "CIA2", StringComparison.Ordinal))
            {
                Assert.Null(applied);
                applyClock = clock.TotalCycles;
                var tod = cia.CaptureTod();
                deadline = applyClock + tod.PowerPeriod - tod.CycleCounter;
                applied = CaptureTod(cia);
            }
        });

        clock.Step(saved.DeadlineDelta);
        long beforeClock = clock.TotalCycles;
        var before = CaptureTod(cia);
        clock.Step();
        long afterClock = clock.TotalCycles;
        var after = CaptureTod(cia);
        byte first = memory.Read(0xDD08);
        bool latchedAfterTenths = cia.CaptureTod().Latched;
        byte second = memory.Read(0xDD08);
        AssertTodResume(saved, new TodResume(applyClock, deadline, Assert.IsType<TodReadout>(applied),
            beforeClock, before, afterClock, after, first, latchedAfterTenths, second));
    }

    /// <summary>2026-12-16, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-interrupt-pipeline. Sample apply and execute the guest LDA.</summary>
    private static void CheckLiveInterrupt(string profile, C64ViceSnapshotStateBridge.State native,
        InterruptPayload saved, byte expectedRead)
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var clock = board.Clock;
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var cpu = Assert.IsType<Mos6502>(board.Devices.GetByRole(DeviceRole.Cpu));
        long applyClock = -1;
        InterruptReadout? loadedCia1 = null;
        InterruptReadout? loadedCia2 = null;
        C64ViceSnapshotStateBridge.Apply(board, native, preserveDestinationPowerContext: true, onModuleApplied: stage =>
        {
            if (string.Equals(stage, "CIA2", StringComparison.Ordinal))
            {
                Assert.Null(loadedCia2);
                applyClock = clock.TotalCycles;
                loadedCia1 = CaptureInterrupt(cia1, applyClock);
                loadedCia2 = CaptureInterrupt(cia2, applyClock);
            }
        });

        clock.Step(4);
        var after = CaptureInterrupt(cia2, clock.TotalCycles);
        AssertInterruptResume(saved, new InterruptResume(applyClock, Assert.IsType<InterruptReadout>(loadedCia2),
            Assert.IsType<InterruptReadout>(loadedCia1), clock.TotalCycles, Assert.IsType<long>(after.LastRead),
            cpu.A, after.NmiAsserted), expectedRead);
    }

    /// <summary>2026-12-16, TEST-SNP-002/ac-01. Capture TOD and its interrupt consequence without a guest read.</summary>
    private static TodReadout CaptureTod(Mos6526 cia)
    {
        var tod = cia.CaptureTod();
        var irq = cia.CaptureIrqPipeline();
        return new TodReadout(Pack(tod.Tenths, tod.Seconds, tod.Minutes, tod.Hours),
            Pack(tod.AlarmTenths, tod.AlarmSeconds, tod.AlarmMinutes, tod.AlarmHours),
            Pack(tod.LatchedTenths, tod.LatchedSeconds, tod.LatchedMinutes, tod.LatchedHours),
            tod.Latched, tod.Stopped, tod.Divider, irq.Flags, cia.DebugInterruptMask, irq.LineAsserted);

        static uint Pack(byte tenths, byte seconds, byte minutes, byte hours) =>
            tenths | ((uint)seconds << 8) | ((uint)minutes << 16) | ((uint)hours << 24);
    }

    /// <summary>2026-12-16, TEST-SNP-002/ac-01. Observe raw IFR and rebase CIA-local timestamps to MAINCPU clocks.</summary>
    private static InterruptReadout CaptureInterrupt(Mos6526 cia, long clock)
    {
        var irq = cia.CaptureIrqPipeline();
        long? read = irq.LastRead < irq.Clock - 120 ? null : clock + irq.LastRead - irq.Clock;
        return new InterruptReadout(irq.Flags, cia.DebugInterruptMask, irq.LineAsserted, read,
            clock + irq.NextClock - irq.Clock, unchecked((uint)irq.Delay), irq.AckFlags, irq.NewFlags);
    }

    /// <summary>2026-12-16, TEST-SNP-002/ac-01. Decode the independent CIA TOD fixture expectation.</summary>
    private static TodReadout ExpectedTodAtLoad(TodPayload saved) =>
        new(saved.Live, saved.Alarm, saved.Latch, (saved.Status & 1) != 0,
            (saved.Status & 2) != 0, saved.Divider, 0, saved.InterruptMask, false);

    /// <summary>2026-12-16, TEST-SNP-002/ac-01. Decode the independent CIA interrupt fixture expectation.</summary>
    private static InterruptReadout ExpectedInterruptAtLoad(InterruptPayload saved)
    {
        long? lastRead = saved.ReadIcr == 0 ? null : saved.MainCpuClock + 128 - saved.ReadIcr;
        return new(saved.Flags, saved.Mask, saved.Line != 0, lastRead,
            saved.MainCpuClock + 1, saved.Delay, saved.ReaderAck, saved.ReaderNew);
    }

    private static void AssertTodResume(TodPayload saved, TodResume observed)
    {
        var loaded = ExpectedTodAtLoad(saved);
        long deadline = saved.MainCpuClock + saved.DeadlineDelta;
        Assert.Equal(saved.MainCpuClock, observed.ApplyClock);
        Assert.Equal(deadline, observed.LoadedDeadline);
        Assert.Equal(loaded, observed.Applied);
        Assert.Equal(deadline, observed.BeforeDispatchClock);
        Assert.Equal(loaded, observed.BeforeDispatch);

        // VICE core/ciacore.c:1908-1951,2000-2019. This fixture matches the divider
        // at the first power callback, increments BCD tenths 8 to 9, and hits the
        // alarm with its interrupt masked. c64/c64cpusc.c:47-51 orders the next close.
        Assert.Equal((saved.Cra & 0x80) == 0 ? 5 : 4, saved.Divider);
        Assert.Equal(deadline + 1, observed.AfterDispatchClock);
        Assert.Equal(loaded with { Live = 0x01234509, Divider = 0, InterruptFlags = 0x04 }, observed.AfterDispatch);

        // VICE core/ciacore.c:1260-1275. The first tenths read releases the saved latch.
        Assert.Equal(0x07, observed.FirstTenths);
        Assert.False(observed.LatchedAfterTenths);
        Assert.Equal(0x09, observed.SecondTenths);
    }

    private static void AssertInterruptResume(InterruptPayload saved, InterruptResume observed, byte expectedRead = 0x81)
    {
        // VICE core/ciacore.c:2441-2446,2542-2551. CIA_IFR_NEXT does not advance the
        // delay word here. Neither RAISE stage is set in the saved delay.
        Assert.Equal(saved.MainCpuClock, observed.ApplyClock);
        Assert.Equal(ExpectedInterruptAtLoad(saved), observed.Cia2);
        Assert.Equal(new InterruptReadout(0, 0, false, null, saved.MainCpuClock + 1, 0, 0, 0), observed.Cia1);

        // VICE core/ciacore.c:382-386,429-434,1327-1358. ACK0 consumes zero reader
        // ACK bits; READ1 expires. The next fast-CIA ICR read returns the surviving
        // $81; the old CIA clears bit 7 at ACK0 and returns $00. Both outputs stay released.
        Assert.Equal(217, observed.ClosingClock);
        Assert.Equal(216, observed.GuestReadClock);
        Assert.Equal(expectedRead, observed.GuestRead);
        Assert.False(observed.NmiAfterRead);
    }
}
