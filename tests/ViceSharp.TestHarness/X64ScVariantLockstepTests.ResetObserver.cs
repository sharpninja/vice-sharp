using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.RomFetch;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class X64ScVariantLockstepTests
{
    private const int ResetObserverClocks = 100_000;
    private const ulong FirstResetObserverClock = 7;

    /// <summary>
    /// 2026-11-28, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Compare every profiled C64 from its measured reset boundary.
    /// Acceptance: The production clock and mapped CPU bus agree with all
    /// retained native fields and physical transfers for 100,000 clocks,
    /// including the ordered reset-clock extras.
    /// 2026-11-28, TEST-VICE-001 ac-ordered-reset-bus-extras. Attach the two
    /// observed additional reset transfers to the closing PHI2 comparison.
    /// </summary>
    /// <remarks>2026-12-12: TR-CYCLE-001 (existing criteria: ac-04). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [Trait("Category", "Integration")]
    [MemberData(nameof(RequiredModelSelectors))]
    public void From_reset_observer_fields_match_pinned_x64sc_for_100000_clocks(string selector)
    {
        string manifestPath = RequiredResetEvidence("VICESHARP_C64_RESET_RECEIPT");
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        var entry = Assert.Single(manifest.RootElement.GetProperty("Windows").EnumerateArray(),
            row => string.Equals(row.GetProperty("Selector").GetString(), selector, StringComparison.Ordinal));
        Assert.Equal(ResetObserverClocks, entry.GetProperty("Result").GetProperty("Gates").GetInt32());
        string trace = entry.GetProperty("Trace").GetString()!;
        AssertResetObserverWindow(selector, trace, entry.GetProperty("SHA256").GetString()!, ResetObserverClocks);
    }

    /// <summary>
    /// 2026-11-28, TR-CYCLE-001 and TEST-VICE-001 ac-ten-profile-frame-bus-parity.
    /// Use case: exercise the physical bus across ten frame wraps on every no-cartridge profile.
    /// Acceptance: two typed half-cycle observations and the ordered raw transfers agree with pinned VICE
    /// on every closing gate in the profile-specific window. CPU register comparison is a separate assertion.
    /// </summary>
    /// <remarks>2026-12-12: TR-CYCLE-001 (existing criteria: ac-ten-profile-frame-bus-parity). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [MemberData(nameof(NoCartridgeBootModelSelectors))]
    public void From_reset_observer_fields_match_pinned_x64sc_for_ten_profile_frames(string selector)
    {
        var profile = C64MachineProfiles.Resolve(selector);
        int clocks = checked(10 * profile.CyclesPerLine * profile.RasterLines);
        string manifestPath = RequiredResetEvidence("VICESHARP_C64_TEN_FRAME_RECEIPT");
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(manifestPath));
        var entry = Assert.Single(manifest.RootElement.GetProperty("Results").EnumerateArray(),
            row => string.Equals(row.GetProperty("Selector").GetString(), selector, StringComparison.Ordinal));
        var native = entry.GetProperty("Native");
        Assert.Equal("Observed", entry.GetProperty("Status").GetString());
        Assert.Equal(clocks, native.GetProperty("Gates").GetInt32());
        Assert.Equal(2 * clocks, native.GetProperty("Observations").GetInt32());
        Assert.Equal(0, native.GetProperty("UnavailableFields").GetInt32());
        string trace = entry.GetProperty("RawTrace").GetString()!;
        AssertResetObserverWindow(selector, trace, entry.GetProperty("RawTraceSHA256").GetString()!, clocks);
    }

    /// <summary>
    /// 2026-11-28, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-ordered-reset-bus-extras.
    /// Use case: boot every C64 profile with its production packed fetch and cartridge mapping.
    /// Acceptance: compare both half-cycles, every mapped CPU transfer, and the two reset-vector
    /// reads against the packed x64sc capture over ten frames or the recorded cartridge window.
    /// </summary>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [MemberData(nameof(RequiredModelSelectors))]
    public void From_reset_packed_observer_fields_match_pinned_x64sc(string selector)
    {
        var profile = C64MachineProfiles.Resolve(selector);
        bool cartridgeBoot = profile.CartridgeBootExpected;
        int clocks = cartridgeBoot ? ResetObserverClocks : checked(10 * profile.CyclesPerLine * profile.RasterLines);
        string path = RequiredResetEvidence(cartridgeBoot
            ? "VICESHARP_C64_PACKED_CARTRIDGE_RESET" : "VICESHARP_C64_PACKED_REGISTER_FRAMES");
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(path));
        var entry = C64NativeRegisterGateTests.ReadCase(manifest, selector, clocks);
        var baseline = entry.GetProperty("Baseline");
        string[] launch = baseline.GetProperty("Arguments").EnumerateArray().Select(arg => arg.GetString()!).ToArray();
        string? cartridgeHash = cartridgeBoot ? entry.GetProperty("Cartridge").GetProperty("Hash").GetString() : null;
        AssertBootBusWindow(selector, baseline.GetProperty("Stderr").GetString()!,
            baseline.GetProperty("StderrSHA256").GetString()!, launch, cartridgeHash, clocks, packedFetch: true);
    }

    /// <summary>
    /// 2026-11-28, TEST-VICE-001 ac-04 and ac-ordered-reset-bus-extras.
    /// Check the forced mapped reset using the retained launch and cartridge without changing the stock profiles.
    /// </summary>
    private static void AssertResetObserverWindow(string selector, string trace, string traceHash, int clocks)
    {
        using var nativeConfig = JsonDocument.Parse(File.ReadAllBytes(Path.ChangeExtension(trace, ".json")));
        var config = nativeConfig.RootElement;
        Assert.Equal(traceHash, config.GetProperty("RawTraceSHA256").GetString());
        string[] launch = config.GetProperty("Launch").EnumerateArray().Select(arg => arg.GetString()!).ToArray();
        AssertBootBusWindow(selector, trace, traceHash, launch, config.GetProperty("CartridgeSHA256").GetString(),
            clocks, packedFetch: false);
    }

    /// <summary>
    /// 2026-11-28, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-ordered-reset-bus-extras.
    /// Compare each wire observation and mapped CPU transfer. Packed x64sc reads the KERNAL
    /// opcode directly from the translated bank. Only the vector reads reach the bus observer.
    /// </summary>
    /// <remarks>2026-12-12: TR-CYCLE-001 (existing criteria: ac-04). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static void AssertBootBusWindow(string selector, string trace, string traceHash, string[] launch,
        string? cartridgeHash, int clocks, bool packedFetch)
    {
        Assert.Equal(traceHash, ResetEvidenceHash(trace));
        const string resetGate = "VICE_BUS,cycle,7";
        const string accessPrefix = "VICE_BUS,access,";
        var resetTransfers = File.ReadLines(trace)
            .TakeWhile(line => !string.Equals(line, resetGate, StringComparison.Ordinal))
            .Where(line => line.StartsWith(accessPrefix, StringComparison.Ordinal))
            .Select(ParseResetPhysicalRead)
            .ToArray();
        Assert.Equal(packedFetch ? 2 : 3, resetTransfers.Length);
        Assert.Equal((ushort)0xFFFC, resetTransfers[0].Address);
        Assert.Equal((ushort)0xFFFD, resetTransfers[1].Address);
        if (!packedFetch)
            Assert.Equal((ushort)(resetTransfers[0].Data | resetTransfers[1].Data << 8), resetTransfers[2].Address);

        var profile = C64MachineProfiles.Resolve(selector);
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        Assert.True(core.UseStagedCpu && core.UsePackedInstructionFetch,
            $"{selector} must select the clocked CPU and translated instruction fetch by default.");
        var seedIndex = Array.IndexOf(launch, "-seed");
        Assert.InRange(seedIndex, 0, launch.Length - 2);
        ulong seed = ulong.Parse(launch[seedIndex + 1], CultureInfo.InvariantCulture);
        List<C64CpuBusTransfer> physical = [];
        string romData = RequiredResetEvidence("VICESHARP_ROM_PATH");
        var builder = new ArchitectureBuilder(new RomProvider(romData));
        var descriptor = new C64Descriptor(profile with
        {
            CoreDefinition = core with { UsePackedInstructionFetch = packedFetch, StartupRandomSeed = seed }
        });
        var machine = builder.BuildC64Machine(descriptor, bus => new C64CpuBusCapture(bus, physical.Add));
        AttachRecordedResetCartridge(machine, cartridgeHash, launch);
        physical.Clear();
        // The factory has performed the one seeded power-up fill.
        machine.WarmReset();
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        Assert.Equal((long)FirstResetObserverClock - 1, clock.TotalCycles);
        var vic = Assert.IsAssignableFrom<Mos6569>(machine.Devices.GetByRole(DeviceRole.VideoChip));
        var observations = C64NativeSnapshotRuntimeBindingTests.ObserveManagedBoard(machine, clock, vic, clocks);
        var difference = LockstepValidator.CompareC64ExactObserverTrace(observations.Select(CheckPhysicalGate),
            File.ReadLines(trace), 2 * clocks, FirstResetObserverClock, expectedResetExtras: resetTransfers.Length - 1);
        Assert.True(difference is null, $"{selector} reset observer differs at {difference}");

        C64ObserverRecord CheckPhysicalGate(C64ObserverRecord observation)
        {
            if (observation.Phase != ClockPhase.Phi2)
                return observation;
            if (observation.Clock == FirstResetObserverClock)
            {
                return CheckOriginalFirstResetGate(observation, resetTransfers, physical, packedFetch);
            }

            if (observation.Access == C64ObserverAccess.Idle)
                Assert.Empty(physical);
            else
                Assert.Equal(new C64CpuBusTransfer(observation.Access is C64ObserverAccess.Write or C64ObserverAccess.DummyWrite,
                    observation.Address, Assert.IsType<byte>(observation.Data)), Assert.Single(physical));
            physical.Clear();
            return observation;
        }
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Keep the two reset-vector reads and the opcode on their shared source clock.</summary>
    private static C64CpuBusTransfer ParseResetPhysicalRead(string raw)
    {
        var fields = raw.Split(',');
        Assert.Equal(6, fields.Length);
        Assert.Equal("read", fields[2]);
        Assert.Equal("6", fields[5]);
        return new(false, ushort.Parse(fields[3], CultureInfo.InvariantCulture),
            byte.Parse(fields[4], CultureInfo.InvariantCulture));
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Reuse the exact cartridge mapping and image from the retained native run.</summary>
    private static void AttachRecordedResetCartridge(IMachine machine, string? hash, string[] launch)
    {
        if (hash is null)
            return;
        var mapping = launch.Contains("-cartultimax", StringComparer.Ordinal)
            ? (Argument: "-cartultimax", Mode: CartridgeMappingMode.Ultimax)
            : (Argument: "-cartgs", Mode: CartridgeMappingMode.GameSystem);
        var index = Array.IndexOf(launch, mapping.Argument);
        Assert.InRange(index, 0, launch.Length - 2);
        byte[] image = File.ReadAllBytes(launch[index + 1]);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(image)));
        Assert.Single(machine.Devices.All.OfType<ICartridgePort>()).AttachCartridge(image, mapping.Mode);
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Verify the exact native trace before streaming it.</summary>
    private static string ResetEvidenceHash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Require the pinned inputs for the explicit integration lane.</summary>
    private static string RequiredResetEvidence(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value
            : throw new InvalidOperationException($"Set {name} to the pinned C64 reset evidence.");

    /// <summary>Checks the original first reset gate; the existing local observer retains the same captures and the moved Select callback captures no outer state.</summary>
    /// <remarks>2026-12-12: TEST-VICE-001/ac-ordered-reset-bus-extras. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="observation">Original observation value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="resetTransfers">Original resetTransfers value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="physical">Original physical value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="packedFetch">Original packedFetch value, reference or alias supplied at the unchanged execution point.</param>
    /// <returns>The original fixture expression, constructed once at the original call position.</returns>
    private static C64ObserverRecord CheckOriginalFirstResetGate(C64ObserverRecord observation, C64CpuBusTransfer[] resetTransfers, List<C64CpuBusTransfer> physical, bool packedFetch)
    {
        Assert.Equal(resetTransfers.Length, physical.Count);
        if (packedFetch)
            Assert.Equal(C64ObserverAccess.Idle, observation.Access);
        else
        {
            var opcode = physical[2];
            Assert.Equal((C64ObserverAccess.Read, opcode.Address, (byte?)opcode.Data),
                (observation.Access, observation.Address, observation.Data));
        }
        var vector = physical[0];
        var additional = physical.Skip(1).Select(access => new C64ObserverRawAccess(
            access.IsWrite ? C64ObserverAccess.Write : C64ObserverAccess.Read, access.Address, access.Data)).ToArray();
        physical.Clear();
        return observation with
        {
            Access = vector.IsWrite ? C64ObserverAccess.Write : C64ObserverAccess.Read,
            Address = vector.Address,
            Data = vector.Data,
            ResetTransfers = additional
        };
    }
}
