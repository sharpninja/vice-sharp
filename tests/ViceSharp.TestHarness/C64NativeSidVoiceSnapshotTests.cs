using System.Buffers.Binary;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state, TEST-SNP-002.
/// Compares a native C64 SID checkpoint and the two guest reads after restoration.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-resid-model-boundary, TR-LOCKSTEP-VSF-001/ac-c64-native-resid-voice-state. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64NativeSidVoiceSnapshotTests
{
    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: A different resid model is rejected before board mutation.2026-11-28, ac-c64-native-resid-model-boundary. Native load must not silently install another model's filter state.</summary>
    /// Acceptance:
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-resid-model-boundary, TR-LOCKSTEP-VSF-001/ac-c64-native-resid-voice-state. This source maintenance does not authorize acceptance.</para></remarks>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task A_different_resid_model_is_rejected_before_board_mutation()
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "active-sid-c64.vsf");
        byte[] image = await File.ReadAllBytesAsync(path, cancellation);
        var validator = new ViceVsfEnvelopeValidator();
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc, []);
        var module = Assert.Single(validator.Validate(image, ViceMachineKind.C64Sc, rules).Modules, item => string.Equals(item.Name, "SID", global::System.StringComparison.Ordinal));
        Assert.Equal((1, 5), ((int)module.Major, (int)module.Minor));
        int sidModel = module.Offset + ViceVsfEnvelopeValidator.ModuleHeaderLength + 3;
        Assert.Equal(0, image[sidModel]);
        image[sidModel] = 1; // Ask stock x64sc to restore 8580 into a C64 with VIC-II 6569.

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: "c64");
        var ram = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var session = new EmulatorRuntimeSession("c64-native-sid-model", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        ram.Span[0x0200] = 0xa5;
        long clock = board.Clock.TotalCycles;
        ulong generation = session.SnapshotMutationGeneration;
        var sid = board.Devices.GetByRole(DeviceRole.AudioChip);

        var returned = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, image)), cancellation);
        Assert.Equal(RpcStatusCode.Unavailable, returned.Status.Code);
        Assert.Contains("SID", returned.Status.Message, StringComparison.Ordinal);
        Assert.Same(sid, board.Devices.GetByRole(DeviceRole.AudioChip));
        Assert.Equal((clock, generation, (byte)0xa5), (board.Clock.TotalCycles, session.SnapshotMutationGeneration, ram.Span[0x0200]));
    }

    private sealed record VoiceState(
        ulong Registers, uint Accumulator, uint Noise, ushort Rate, ushort Exponential, byte Envelope,
        byte Phase, bool HoldZero, ushort RatePeriod, ushort ExponentialPeriod, byte EnvelopePipeline,
        byte NoisePipeline, uint NoiseReset, uint FloatingTtl, ushort PulseOutput);

    private sealed record SidState(
        long Clock, uint Filters, byte Bus, uint Lifetime, byte DelayedWrite, byte WriteAddress, byte VoiceMask,
        VoiceState Voice1, VoiceState Voice2, VoiceState Voice3);

    private sealed record Continuation(SidState AtLoad, SidState AfterReads, byte Osc3, byte Env3);

    private static readonly VoiceState Inactive = new(
        0, 0x555555, 0x7FFFFE, 7, 0, 0x4E, 2, false, 8, 2, 0, 0, 0, 0, 0xFFF);

    private static readonly VoiceState Active = new(
        0xF0001100007FFF, 0x37578B, 0x001F00, 7, 0, 0xFF, 1, false, 8, 1, 0, 0, 0, 0, 0xFFF);

    private static readonly VoiceState ResumedInactive = Inactive with { Rate = 5, Envelope = 0x4D };

    private static readonly VoiceState ResumedActive = Active with
    {
        Accumulator = 0x3F577B, Noise = 0x003E00, Rate = 5, Envelope = 0, Phase = 0, HoldZero = true
    };

    /// <summary>Stock x64sc snapshots and emulated CPU reads from native-sid-clocked-wav-r4 for both PAL models.</summary>
    private static Continuation Stock(bool mos8580)
    {
        uint lifetime = mos8580 ? 663552U : 7424U;
        return new Continuation(
            new SidState(1003, 0x0F000000, 0xFF, lifetime, 0, 24, 7, Inactive, Inactive, Active),
            new SidState(1019, 0x0F000000, 0, lifetime, 0, 24, 7,
                ResumedInactive, ResumedInactive, ResumedActive),
            mos8580 ? (byte)0x70 : (byte)0x71, 0);
    }

    /// <summary>Apply the same assertion to the scripted and the production-bound observations.</summary>
    private static void AssertContinuation(Continuation actual, bool mos8580) => Assert.Equal(Stock(mos8580), actual);

    /// <summary>
    /// Use case: Sid mock gate rejects lost voice state and guessed readback.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state.
    /// Accept the pinned checkpoints and reject bus-only, reset, clock, and readback substitutions.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Sid_mock_gate_rejects_lost_voice_state_and_guessed_readback(bool mos8580)
    {
        var stock = Stock(mos8580);
        var first = stock.AtLoad;
        var last = stock.AfterReads;
        var scripted = stock with { AtLoad = first with { }, AfterReads = last with { } };
        AssertContinuation(scripted, mos8580);

        foreach (var incorrect in new[]
        {
            scripted with { AtLoad = first with { Clock = 1002 } },
            scripted with { AtLoad = first with { Filters = 0 } },
            scripted with { AtLoad = first with { Bus = 0 } },
            scripted with { AtLoad = first with { Lifetime = first.Lifetime - 1 } },
            scripted with { AtLoad = first with { WriteAddress = 0 } },
            scripted with { AtLoad = first with { DelayedWrite = 1 } },
            scripted with { AtLoad = first with { VoiceMask = 0 } },
            scripted with { AtLoad = first with { Voice1 = Inactive with { RatePeriod = 0 } } },
            scripted with { AtLoad = first with { Voice2 = Inactive with { ExponentialPeriod = 1 } } },
            scripted with { AtLoad = first with { Voice3 = Inactive } },
            scripted with { AtLoad = first with { Voice3 = Active with { PulseOutput = 0 } } },
            scripted with { AtLoad = first with { Voice3 = Active with { EnvelopePipeline = 1 } } },
            scripted with { AfterReads = last with { Clock = 1018 } },
            scripted with { AfterReads = last with { Voice3 = Active } },
            scripted with { AfterReads = last with { Voice3 = ResumedActive with { Noise = Active.Noise } } },
            scripted with { AfterReads = last with { Voice3 = ResumedActive with { HoldZero = false } } },
            scripted with { Osc3 = (byte)(scripted.Osc3 ^ 1) },
            scripted with { Env3 = 0xFF }
        })
            Assert.Throws<EqualException>(() => AssertContinuation(incorrect, mos8580));
    }

    /// <summary>
    /// Use case: Native resume preserves active voice.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state and TEST-SNP-002.
    /// Load the stock snapshot through a registered transaction and verify the mapped guest reads.
    /// </summary>
    [Theory]
    [InlineData(false, "c64",
        "E7B0A75E5D2795186C65410DFA3A8CA24A4EEE44EA54466A8079B920F8E919FF")]
    [InlineData(true, "c64c",
        "A9EBA655CCFEAE58579EB2496BE33F5CDAE6D6DFEEC34A944A4BF33B9E4AC33B")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_resume_preserves_active_voice(bool mos8580, string profile, string hash)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", $"active-sid-{profile}.vsf");
        byte[] image = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(image)));
        var rules = new ViceSnapshotManifest(ViceMachineKind.C64Sc,
            [new("MAINCPU", true, [new(1, 4, 4)]), new("VIC-II", true, [new(1, 3, 3)]),
                new("CIA1", true, [new(2, 5, 5)]), new("CIA2", true, [new(2, 5, 5)]),
                new("SIDEXTENDED", true, [new(1, 4, 4)])]);
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var native = await reader.ReadReadyAsync(reader.Prepare(image, rules),
            mos8580 ? ViceMachineModel.C64CPal : ViceMachineModel.C64Pal, cancellation);

        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var sid = Assert.IsAssignableFrom<Sid6581>(board.Devices.GetByRole(DeviceRole.AudioChip));
        var memory = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var session = new EmulatorRuntimeSession("c64-native-sid-voice", board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        transaction.Commit(transaction.Begin(session), () => new C64NativeSnapshotRollback(board).Restore,
            () => C64ViceSnapshotStateBridge.Apply(board, native), cancellation);
        var atLoad = Sample(sid, clock.TotalCycles);
        clock.Step(16);

        // Stock SID::read_state reads POT, OSC3 and ENV3 before recording the
        // bus byte and decay count in the follow-up VSF (resid/sid.cc:380-389).
        for (ushort address = 0xD419; address <= 0xD41C; address++)
            _ = sid.Read(address);

        var afterReads = Sample(sid, clock.TotalCycles);
        AssertContinuation(new Continuation(atLoad, afterReads, memory.Span[0x0200], memory.Span[0x0201]), mos8580);
    }

    /// <summary>Read the managed projection without issuing voice register accesses on the guest bus.</summary>
    private static SidState Sample(Sid6581 sid, long clock)
    {
        var image = sid.CaptureExecutionState();
        uint filters = (uint)(image.FilterLo | (image.FilterHi << 8) | (image.Resonance << 16) | (image.ModeVol << 24));
        return new SidState(clock, filters, image.BusValue, (uint)image.BusValueTtl, image.WritePipeline,
            image.WriteAddress, image.VoiceMask, Voice(0), Voice(1), Voice(2));

        VoiceState Voice(int index)
        {
            var voice = image.Voices[index];
            Span<byte> registers = stackalloc byte[sizeof(ulong)];
            registers.Clear();
            for (int i = 0; i < 7; i++)
                registers[i] = sid.Peek((ushort)(0xD400 + 7 * index + i));
            return new VoiceState(BinaryPrimitives.ReadUInt64LittleEndian(registers), voice.Accumulator,
                voice.ShiftRegister, (ushort)voice.Env.RateCounter, voice.Env.ExponentialCounter, voice.Env.EnvelopeCounter,
                (byte)voice.Env.State, voice.Env.HoldZero, (ushort)voice.Env.RatePeriod, voice.Env.ExponentialCounterPeriod,
                (byte)voice.Env.EnvelopePipeline, (byte)voice.ShiftPipeline, voice.ShiftRegisterReset,
                (uint)voice.FloatingOutputTtl, voice.PulseLevel);
        }
    }
}
