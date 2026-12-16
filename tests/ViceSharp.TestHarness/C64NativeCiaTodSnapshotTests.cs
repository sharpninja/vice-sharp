using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod.
/// Continue TOD registers and the first power deadline from pinned x64sc checkpoints.
/// </summary>
public sealed class C64NativeCiaTodSnapshotTests
{
    private sealed record TodState(uint Time, uint Latch, uint Alarm, bool Latched, bool Stopped, byte Divider);
    private sealed record TodResume(long LoadedClock, TodState Loaded, TodState OtherAtLoad, long FirstDeadline,
        long OtherFirstDeadline, long ResultClock, uint GuestReads, TodState AfterReads, TodState AfterFirstPulse,
        long SecondDeadline, TodState BeforeTenth, TodState AfterTenth, TodState OtherAtEnd);
    private sealed record PowerGate(long Clock, long NextOne, long NextTwo, int PulseOne, int PulseTwo,
        int PhaseOne, int PhaseTwo, ulong RandomState);

    private const ulong PinnedSeededState = 2858380056802894601UL;
    private static readonly TodState Loaded = new(0x03391205, 0x03341205, 0x06090807, true, false, 0);
    private static readonly TodState Other = new(0x01000000, 0x01000000, 0, false, true, 0);
    private static readonly TodState AfterReads = Loaded with { Latch = 0x03391205, Latched = false };
    // Stock ciacore_inttod_entry trace in native-cia-tod-callback-order-r3/receipt.json.
    private static readonly PowerGate[] PinnedPowerSchedule =
    [
        new(19710, 39414, 39414, 1, 1, 19704, 19704, PinnedSeededState),
        new(39414, 59118, 59118, 2, 2, 39408, 39408, PinnedSeededState),
        new(59118, 78823, 78822, 3, 3, 59113, 59112, 6536984147852097375UL),
        new(78822, 78823, 98527, 3, 4, 59113, 78817, 10669737401502997684UL),
        new(78823, 98527, 98527, 4, 4, 78817, 78817, 7566953555607377829UL),
        new(98527, 118232, 118232, 5, 5, 98522, 98522, 5409108675079816539UL),
        new(118232, 137938, 137939, 6, 6, 118228, 118229, 11451444147557342721UL),
        new(137938, 157643, 137939, 7, 6, 137933, 118229, 842461797572166958UL),
        new(137939, 157643, 157643, 7, 7, 137933, 137933, 842461797572166958UL)
    ];
    private static readonly ViceSnapshotManifest Rules = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
            new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)])]);

    /// <summary>Match the loaded state, real guest reads and power observations from pinned x64sc.</summary>
    private static void AssertResume(TodResume result, bool fivePulses)
    {
        Assert.Equal(fivePulses ? 279 : 273, result.LoadedClock);
        Assert.Equal(Loaded, result.Loaded);
        Assert.Equal(Other, result.OtherAtLoad);
        Assert.Equal(19710L, result.FirstDeadline);
        Assert.Equal(19710L, result.OtherFirstDeadline);
        Assert.Equal(fivePulses ? 303 : 297, result.ResultClock);
        Assert.Equal(0x390534u, result.GuestReads);
        Assert.Equal(AfterReads, result.AfterReads);
        Assert.Equal(AfterReads with { Divider = 1 }, result.AfterFirstPulse);
        Assert.Equal(39414L, result.SecondDeadline);
        Assert.Equal(AfterReads with { Divider = fivePulses ? (byte)4 : (byte)5 }, result.BeforeTenth);
        Assert.Equal(AfterReads with { Time = 0x03391206 }, result.AfterTenth);
        Assert.Equal(Other, result.OtherAtEnd);
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Tod mock gate rejects lost latch or power phase.Reject losing the saved latch or phase, an early increment, and an altered stopped CIA.</summary>
    /// Acceptance:
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Tod_mock_gate_rejects_lost_latch_or_power_phase(bool fivePulses)
    {
        var sample = new TodResume(fivePulses ? 279 : 273, Loaded, Other, 19710, 19710, fivePulses ? 303 : 297,
            0x390534, AfterReads, AfterReads with { Divider = 1 }, 39414,
            AfterReads with { Divider = fivePulses ? (byte)4 : (byte)5 },
            AfterReads with { Time = 0x03391206 }, Other);
        AssertResume(sample, fivePulses);

        foreach (var wrong in new[]
        {
            sample with { LoadedClock = sample.LoadedClock + 1 },
            sample with { Loaded = Loaded with { Time = 0 } },
            sample with { Loaded = Loaded with { Latch = Loaded.Time } },
            sample with { Loaded = Loaded with { Alarm = 0 } },
            sample with { OtherAtLoad = Other with { Stopped = false } },
            sample with { FirstDeadline = 19709 },
            sample with { OtherFirstDeadline = 19711 },
            sample with { ResultClock = sample.ResultClock + 1 },
            sample with { GuestReads = 0x390539 },
            sample with { AfterReads = Loaded },
            sample with { AfterFirstPulse = AfterReads with { Divider = 1, Time = 0x03391206 } },
            sample with { SecondDeadline = 39415 },
            sample with { BeforeTenth = sample.BeforeTenth with { Time = 0x03391206 } },
            sample with { AfterTenth = AfterReads },
            sample with { OtherAtEnd = Other with { Divider = 1 } }
        })
            Assert.Throws<EqualException>(() => AssertResume(wrong, fivePulses));
    }

    /// <summary>
    /// Use case: Tod mock gate rejects altered seeded power schedule.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod.
    /// Reject an incorrect deadline, dispatch order, or extra draw.
    /// </summary>
    [Fact]
    public void Tod_mock_gate_rejects_altered_seeded_power_schedule()
    {
        foreach (var gate in PinnedPowerSchedule)
        {
            AssertPowerGate(gate, gate with { });
            Assert.Throws<EqualException>(() => AssertPowerGate(gate, gate with { NextOne = gate.NextOne + 1 }));
            Assert.Throws<EqualException>(() => AssertPowerGate(gate, gate with { NextTwo = gate.NextTwo - 1 }));
            Assert.Throws<EqualException>(() => AssertPowerGate(gate, gate with { PhaseTwo = gate.PhaseTwo + 1 }));
            Assert.Throws<EqualException>(() => AssertPowerGate(gate, gate with { RandomState = gate.RandomState ^ 1 }));
        }
    }

    /// <summary>Use one comparison for mock responses and the bound clock.</summary>
    private static void AssertPowerGate(PowerGate expected, PowerGate actual) => Assert.Equal(expected, actual);

    /// <summary>
    /// Use case: Native resume preserves tod.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod.
    /// Load the stock VSF, compare the three guest reads, and continue through the one-tenth update.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-cia-tod). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-tod. Contiguous typed helpers preserve prior repairs, assertions, fixtures and callback argument aliases; no acceptance claim.</remarks>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-tod. Contiguous typed helpers preserve prior repairs, assertions, fixtures and callback argument aliases; no acceptance claim.</remarks>
    [Theory]
    [InlineData("c64c", false, "VICESHARP_C64C_TOD_SIX_VSF", "249D2B546F6E11FCFAFCA4DCFE47B9F1FD4EF4867970D1244223D93A14334A67")]
    [InlineData("c64c", true, "VICESHARP_C64C_TOD_FIVE_VSF", "4D5A27A6A00FBB73A283419AD63BF7C7BEA1A0705209F06873F44DCB2A858E30")]
    [InlineData("c64", false, "VICESHARP_C64_TOD_SIX_VSF", "79290D85A0D017ABFCA0CCAF7789247D065218F27594BB7813092D6138515282")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_resume_preserves_tod(string profile, bool fivePulses, string variable, string hash)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Environment.GetEnvironmentVariable(variable)
            ?? throw new InvalidOperationException($"Set {variable} to the pinned CIA TOD snapshot.");
        byte[] image = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(image)));
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var native = await reader.ReadReadyAsync(reader.Prepare(image, Rules),
            string.Equals(profile, "c64c", StringComparison.Ordinal) ? ViceMachineModel.C64CPal : ViceMachineModel.C64Pal, cancellation);

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var memory = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var session = new EmulatorRuntimeSession("c64-native-cia-tod", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        transaction.Commit(transaction.Begin(session), () => new C64NativeSnapshotRollback(board).Restore,
            () => C64ViceSnapshotStateBridge.Apply(board, native), cancellation);

        var boardMemory = Assert.IsType<C64MemoryMap>(memory);
        Assert.Equal(native.Continuation!.CiaTod[0].RandomState, boardMemory.StartupRandom!.State);

        AssertTodResumeSequence(clock, cia1, cia2, memory, fivePulses);

        if (string.Equals(profile, "c64c", StringComparison.Ordinal) && !fivePulses)
            CheckSeededPowerSchedule();

        long Deadline(Mos6526 cia)
        { return ReadTodDeadline(clock, cia); }

        // A plain VSF does not serialize the PCG state. Use the separately
        // recorded native -seed 1 state as the input to this timed replay.
        void CheckSeededPowerSchedule()
        {
            var continuation = native.Continuation!;
            var seeded = native with
            {
                Continuation = continuation with
                {
                    CiaTod = [.. continuation.CiaTod.Select(tod => tod with { RandomState = PinnedSeededState })]
                }
            };
            transaction.Commit(transaction.Begin(session), () => new C64NativeSnapshotRollback(board).Restore,
                () => C64ViceSnapshotStateBridge.Apply(board, seeded), cancellation);

            foreach (var expected in PinnedPowerSchedule)
            {
                // 2026-11-28, FR-CIA-002/ac-c64-tod-alarm-source-slot.
                // The native debugger names the callback source clock. The
                // managed closing gate containing that callback is one later.
                clock.Step(expected.Clock + 1 - clock.TotalCycles);
                var one = cia1.CaptureTod();
                var two = cia2.CaptureTod();
                AssertPowerGate(expected, new PowerGate(clock.TotalCycles - 1, Deadline(cia1), Deadline(cia2),
                    one.PowerPulse, two.PowerPulse, one.PowerTicks, two.PowerTicks, boardMemory.StartupRandom!.State));
            }
        }
    }

    /// <summary>Encode CIA bytes in the same order as the VICE module, from tenths to hours.</summary>
    private static TodState Sample(Mos6526 cia)
    {
        var state = cia.CaptureTod();
        return new TodState(Pack(state.Tenths, state.Seconds, state.Minutes, state.Hours),
            Pack(state.LatchedTenths, state.LatchedSeconds, state.LatchedMinutes, state.LatchedHours),
            Pack(state.AlarmTenths, state.AlarmSeconds, state.AlarmMinutes, state.AlarmHours),
            state.Latched, state.Stopped, state.Divider);
    }

    private static uint Pack(byte tenths, byte seconds, byte minutes, byte hours)
        => tenths | ((uint)seconds << 8) | ((uint)minutes << 16) | ((uint)hours << 24);

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-tod. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static long ReadTodDeadline(SystemClock clock, Mos6526 cia)
    {

            var state = cia.CaptureTod();
            return clock.TotalCycles + state.PowerPeriod - state.CycleCounter;


    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-c64-native-cia-tod. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertTodResumeSequence(SystemClock clock, Mos6526 cia1, Mos6526 cia2, IMemory memory, bool fivePulses)
    {
        long loadedClock = clock.TotalCycles;
        var loaded = Sample(cia1);
        var other = Sample(cia2);
        long first = ReadTodDeadline(clock, cia1);
        long otherFirst = ReadTodDeadline(clock, cia2);

        clock.Step(24);
        long resultClock = clock.TotalCycles;
        uint reads = Pack(memory.Span[0x0200], memory.Span[0x0201], memory.Span[0x0202], 0);
        var afterReads = Sample(cia1);
        clock.Step((fivePulses ? 20271 : 20265) - clock.TotalCycles);
        var afterFirstPulse = Sample(cia1);
        long second = ReadTodDeadline(clock, cia1);
        clock.Step((fivePulses ? 80175 : 100137) - clock.TotalCycles);
        var beforeTenth = Sample(cia1);
        clock.Step((fivePulses ? 100143 : 120105) - clock.TotalCycles);
        AssertResume(new TodResume(loadedClock, loaded, other, first, otherFirst, resultClock, reads, afterReads,
            afterFirstPulse, second, beforeTenth, Sample(cia1), Sample(cia2)), fivePulses);


    }
}

