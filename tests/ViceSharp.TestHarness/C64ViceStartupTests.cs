using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-DET-001 ac-vice-random-stream and TEST-X64SC-LOCKSTEP-001.
/// Pin the full physical RAM image and shared stream before the first fetch
/// and after warm reset and power cycling.
/// </summary>
/// <remarks>2026-12-12, TEST-VICE-001 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed partial class C64ViceStartupTests
{
    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Observe one C64 reset boundary.</summary>
    private sealed record StartupObservation(
        ulong Seed, byte VspChannels, byte VspLines, string RamSha256, ulong StreamState);

    /// <summary>
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Use both watched seeds on
    /// each of the 14 Phase E model selectors.
    /// </summary>
    public static TheoryData<string, ulong> SeededProfiles
    {
        get
        {
            var cases = new TheoryData<string, ulong>();
            foreach (var profile in C64MachineProfiles.All)
            {
                cases.Add(profile.Id, 1);
                cases.Add(profile.Id, 2);
            }
            return cases;
        }
    }

    /// <summary>
    /// Use case: Startup contract detects wrong seed draw order and ram.
    /// Acceptance:
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Verify the startup
    /// assertions on source-derived observations and deliberate corruptions.
    /// </summary>
    [Theory]
    [MemberData(nameof(SeededProfiles))]
    public void Startup_contract_detects_wrong_seed_draw_order_and_ram(string profile, ulong seed)
    {
        var cold = CaptureReference(seed, power: false);
        var power = CaptureReference(seed, power: true);
        AssertStartup(profile, seed, cold, cold, power);

        Reject(cold with { Seed = seed + 1 }, cold, power);
        Reject(cold with { VspChannels = cold.VspLines, VspLines = cold.VspChannels }, cold, power);
        Reject(cold with { RamSha256 = "corrupt" }, cold, power);
        Reject(cold with { StreamState = cold.StreamState ^ 1 }, cold, power);
        Reject(cold, cold with { RamSha256 = power.RamSha256 }, power);
        Reject(cold, cold with { StreamState = power.StreamState }, power);
        Reject(cold, cold, cold);
        Reject(cold, cold, power with { VspLines = (byte)(power.VspLines ^ 1) });
        Reject(cold, cold, power with { StreamState = cold.StreamState });
        Reject(cold, cold, power with { VspChannels = cold.VspChannels, VspLines = cold.VspLines });

        void Reject(StartupObservation first, StartupObservation warm, StartupObservation cycle) =>
            Assert.ThrowsAny<XunitException>(() => AssertStartup(profile, seed, first, warm, cycle));
    }

    /// <summary>
    /// Use case: Same source clock contract rejects omitted vsp draws or extra ram fill.
    /// Acceptance:
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Pinned machine_powerup
    /// always calls VIC-II initialization. Its same-clock check guards the RAM fill.
    /// </summary>
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    public void Same_source_clock_contract_rejects_omitted_vsp_draws_or_extra_ram_fill(ulong seed)
    {
        var correct = CaptureSameSourceReference(seed);
        AssertSameSourcePower(seed, correct);
        Assert.ThrowsAny<XunitException>(() => AssertSameSourcePower(seed, CaptureReference(seed, power: false)));
        Assert.ThrowsAny<XunitException>(() => AssertSameSourcePower(seed, CaptureReference(seed, power: true)));
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Confirm the power request redraws only the VIC-II masks.</summary>
    private static void AssertSameSourcePower(ulong seed, StartupObservation actual) =>
        Assert.Equal(CaptureSameSourceReference(seed), actual);

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Take the unchanged RAM and the state after two known draws.</summary>
    private static StartupObservation CaptureSameSourceReference(ulong seed)
    {
        var power = CaptureReference(seed, power: true);
        return power with
        {
            RamSha256 = CaptureReference(seed, power: false).RamSha256,
            StreamState = seed == 1 ? 6536984147852097375UL : 8227444904296029326UL
        };
    }

    /// <summary>
    /// Use case: C64 builder matches native seeded startup and power cycle.
    /// Acceptance:
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Bind the same observations
    /// to the normal C64 builder and verify that a second machine stays independent.
    /// </summary>
    [Theory]
    [MemberData(nameof(SeededProfiles))]
    public void C64_builder_matches_native_seeded_startup_and_power_cycle(string profile, ulong seed)
    {
        var machine = CreateMachine(profile, seed);
        var other = CreateMachine(profile, seed);

        var cold = Capture(machine);
        machine.WarmReset();
        var warm = Capture(machine);
        Assert.IsType<SystemClock>(machine.Clock).AdoptElapsedCycles(85);
        machine.Reset();

        AssertStartup(profile, seed, cold, warm, Capture(machine));
        Assert.Equal(cold, Capture(other));
    }

    /// <summary>
    /// Use case: C64 same source power cycle refreshes vsp and retains ram.
    /// Acceptance:
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. A repeated source clock keeps physical RAM.
    /// </summary>
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    public void C64_same_source_power_cycle_refreshes_vsp_and_retains_ram(ulong seed)
    {
        var machine = CreateMachine("c64", seed);
        machine.Reset();
        AssertSameSourcePower(seed, Capture(machine));
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Build a C64 with the recorded seed and controlled ROMs.</summary>
    internal static IMachine CreateMachine(string selector, ulong seed, ushort? romTrapDriveMask = null)
    {
        var profile = C64MachineProfiles.Resolve(selector);
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        var configured = profile with
        {
            BasicRomName = "startup-test-basic",
            KernalRomName = "startup-test-kernal",
            CharacterRomName = "startup-test-character",
            CoreDefinition = core with
            {
                // The retained raw observations use VICE's mapped LOAD view.
                // 2026-11-28, TEST-VICE-001 ac-04.
                UseStagedCpu = true,
                UsePackedInstructionFetch = false,
                StartupRandomSeed = seed,
                RomTrapDriveMask = romTrapDriveMask ?? core.RomTrapDriveMask
            }
        };
        return new ArchitectureBuilder(new StartupRoms()).Build(new C64Descriptor(configured));
    }

    /// <summary>2026-11-26, TR-DET-001 ac-vice-random-stream. Read physical RAM and stream state without drawing.</summary>
    private static StartupObservation Capture(IMachine machine)
    {
        var memory = Assert.IsType<C64MemoryMap>(machine.Devices.GetByRole(DeviceRole.SystemRam));
        var random = Assert.IsType<C64StartupRandom>(memory.StartupRandom);
        var hash = Convert.ToHexString(SHA256.HashData(memory.Span));
        return new(random.Seed, random.VspChannels, random.VspLines, hash, random.State);
    }

    /// <summary>2026-11-26, TEST-X64SC-LOCKSTEP-001. Keep the seeded startup contract independent of installed ROMs.</summary>
    private sealed class StartupRoms : IRomProvider
    {
        public ReadOnlyMemory<byte> LoadRom(string romName, string architecture) =>
            new byte[global::System.String.Equals(romName, "startup-test-character", global::System.StringComparison.Ordinal) ? 0x1000 : 0x2000];

        public bool IsAvailable(string romName, string architecture) =>
            romName is "startup-test-basic" or "startup-test-kernal" or "startup-test-character";
    }

    /// <summary>
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Confirm correct warm
    /// retention and advancement only on power cycling.
    /// </summary>
    private static void AssertStartup(string profile, ulong seed, StartupObservation cold,
        StartupObservation warm, StartupObservation power)
    {
        Assert.Equal(profile, C64MachineProfiles.Resolve(profile).Id);
        Assert.Equal(CaptureReference(seed, power: false), cold);
        Assert.Equal(cold, warm);
        Assert.Equal(CaptureReference(seed, power: true), power);
        Assert.NotEqual(cold.StreamState, power.StreamState);
        Assert.NotEqual(cold.RamSha256, power.RamSha256, global::System.StringComparer.Ordinal);
    }

    /// <summary>
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream.
    /// Cold hashes come from pinned stock x64sc on all 14 profiles.
    /// Continued fills come from the separately verified source projection
    /// starting at the watched first-gate state without further CPU activity.
    /// </summary>
    private static StartupObservation CaptureReference(ulong seed, bool power) => (seed, power) switch
    {
        (1, false) => new(1, 228, 55,
            "F64A947D9B64B6A8695D18ECA106037B8FE51273550B711E85B16CDCDDB6E896", 2858380056802894601UL),
        (1, true) => new(1, 95, 62,
            "A76CF3A053BE4844CD9F72103E618AF39CE200CE0AF6A103E588B39EC30702AE", 5214061759073311686UL),
        (2, false) => new(2, 226, 1,
            "8306DAFC8E9C988863658B3E3C612D09C977A7BB63EF2CF216BC86934D0F775A", 5676679421785667168UL),
        (2, true) => new(2, 167, 136,
            "BB8B3CE9DE16D288CA96BC3110CA4023D97CCC1CFDBC5FEA314937580462007B", 10775132566009269953UL),
        _ => throw new ArgumentOutOfRangeException(nameof(seed))
    };
}
