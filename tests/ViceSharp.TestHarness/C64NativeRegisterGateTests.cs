using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.RomFetch;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-28, FR-MOS6510-TIMING-001 and TR-CYCLE-001 ac-04.
/// Compare the live register file at each closing bus gate in the normal packed C64 execution path.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TEST-VICE-001/ac-04, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64NativeRegisterGateTests
{
    private const int FirstGate = 7;
    private const int PrefixClocks = 64;
    private const string NativeRevision = "cc67418cba58e71d8e70fd353e9de47199ad2075";
    private const string PalPrefixHash = "1D5BB879C0F9D4FE5507B8AAA50CA3410F889A2174128DD75FA74973745F7DB2";

    /// <summary>2026-11-28, TR-CYCLE-001 ac-04. Registers at the closing gate before the successor commits.</summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Gate(long Clock, ushort PC, byte A, byte X, byte Y, byte SP, byte P);

    /// <summary>
    /// 2026-11-28, TR-CYCLE-001 ac-04.
    /// Use case: Compare a scripted sequence of packed register observations.
    /// Acceptance: Reject drift in any clock or register, an omitted gate, and an extra gate.
    /// </summary>
    [Fact]
    public void Mock_native_register_gate_rejects_each_altered_field_and_incomplete_window()
    {
        Gate first = new(7, 0xfce2, 0, 0, 0, 0, 0x26);
        Gate second = new(8, 0xfce2, 0, 0, 0, 0, 0x26);
        AssertGates([first, second], [first, second]);
        foreach (Gate changed in new[]
        {
            first with { Clock = 6 }, first with { PC = 0xfce3 }, first with { A = 1 },
            first with { X = 1 }, first with { Y = 1 }, first with { SP = 1 },
            first with { P = 0x24 },
        })
            Assert.ThrowsAny<XunitException>(() => AssertGates([first, second], [changed, second]));
        Assert.ThrowsAny<XunitException>(() => AssertGates([first, second], [first]));
        Assert.ThrowsAny<XunitException>(() => AssertGates([first, second], [first, second, second]));
    }

    /// <summary>
    /// 2026-11-28, TR-CYCLE-001 ac-04.
    /// Use case: Boot each PAL board using the production packed fetch.
    /// Acceptance: All six registers match pinned VICE at each of the first 64 gates.
    /// </summary>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [InlineData("c64")]
    [InlineData("c64c")]
    public void Packed_boards_match_live_registers_in_first_sixty_four_gates(string selector)
    {
        string path = RequiredPath("VICESHARP_C64_PACKED_REGISTER_PREFIX");
        byte[] bytes = File.ReadAllBytes(path);
        Assert.Equal(PalPrefixHash, Convert.ToHexString(SHA256.HashData(bytes)));
        using var manifest = JsonDocument.Parse(bytes);
        var native = ReadCase(manifest, selector, PrefixClocks);
        AssertGates(native.GetProperty("Registers").EnumerateArray().Select(ReadJsonGate),
            ObservePackedBoard(selector, PrefixClocks));
    }

    /// <summary>
    /// 2026-11-28, FR-MOS6510-TIMING-001 and TR-CYCLE-001 ac-04.
    /// Use case: Boot every production no-cartridge profile using packed fetch.
    /// Acceptance: Every closing-gate register matches pinned VICE across ten native frame lengths.
    /// </summary>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [MemberData(nameof(X64ScVariantLockstepTests.NoCartridgeBootModelSelectors), MemberType = typeof(X64ScVariantLockstepTests))]
    public void Packed_boards_match_live_registers_at_every_gate_for_ten_frames(string selector)
    {
        var profile = C64MachineProfiles.Resolve(selector);
        int clocks = checked(10 * profile.CyclesPerLine * profile.RasterLines);
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(RequiredPath("VICESHARP_C64_PACKED_REGISTER_FRAMES")));
        Assert.True(manifest.RootElement.GetProperty("TenFrames").GetBoolean());
        var native = ReadCase(manifest, selector, clocks);
        string path = native.GetProperty("RegisterFile").GetString()!;
        using var file = File.OpenRead(path);
        Assert.Equal(native.GetProperty("RegisterFileSHA256").GetString(), Convert.ToHexString(SHA256.HashData(file)));
        AssertGates(File.ReadLines(path).Select(ReadCsvGate), ObservePackedBoard(selector, clocks));
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Only use a trace whose packed bus observations match the pinned baseline.</summary>
    /// <param name="manifest">The original manifest test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="selector">The original selector test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="clocks">The original clocks test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TEST-VICE-001/ac-04, TR-CYCLE-001/ac-04. This source maintenance does not authorize acceptance.</para></remarks>
    internal static JsonElement ReadCase(JsonDocument manifest, string selector, int clocks)
    {
        Assert.Equal(NativeRevision, manifest.RootElement.GetProperty("Revision").GetString());
        Assert.Equal("Packed", manifest.RootElement.GetProperty("Fetch").GetString());
        var native = Assert.Single(manifest.RootElement.GetProperty("Cases").EnumerateArray(),
            row => string.Equals(row.GetProperty("Model").GetString(), selector, global::System.StringComparison.Ordinal));
        Assert.True(native.GetProperty("Exact").GetBoolean(), $"Pinned native observation differs for {selector}.");
        Assert.Equal(clocks, native.GetProperty("ClockCount").GetInt32());
        return native;
    }

    /// <summary>2026-11-28, TR-CYCLE-001 ac-04. Read the live registers after each actual device clock.</summary>
    private static IEnumerable<Gate> ObservePackedBoard(string selector, int clocks)
    {
        var profile = C64MachineProfiles.Resolve(selector);
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        Assert.True(core.UseStagedCpu && core.UsePackedInstructionFetch);
        var builder = new ArchitectureBuilder(new RomProvider(RequiredPath("VICESHARP_ROM_PATH")));
        var board = builder.BuildC64Machine(new C64Descriptor(profile with
        {
            CoreDefinition = core with { StartupRandomSeed = 1 }
        }));
        board.WarmReset();
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        Assert.Equal(FirstGate - 1L, clock.TotalCycles);
        for (int index = 0; index < clocks; index++)
        {
            clock.Step();
            yield return new(clock.TotalCycles, cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
        }
    }

    /// <summary>2026-11-28, TR-CYCLE-001 ac-04. Fail on the first changed, missing, or extra register gate.</summary>
    private static void AssertGates(IEnumerable<Gate> expected, IEnumerable<Gate> actual)
    {
        using var observed = actual.GetEnumerator();
        foreach (Gate native in expected)
        {
            Assert.True(observed.MoveNext(), $"Managed register trace ended before clock {native.Clock}.");
            Assert.Equal(native, observed.Current);
        }
        Assert.False(observed.MoveNext(), "Managed register trace contains an extra gate.");
    }

    /// <summary>2026-11-28, TR-CYCLE-001 ac-04. Parse a verified native prefix row.</summary>
    private static Gate ReadJsonGate(JsonElement row) => new(
        row.GetProperty("Clock").GetInt64(), row.GetProperty("PC").GetUInt16(), row.GetProperty("A").GetByte(),
        row.GetProperty("X").GetByte(), row.GetProperty("Y").GetByte(), row.GetProperty("SP").GetByte(),
        row.GetProperty("P").GetByte());

    /// <summary>2026-11-28, TR-CYCLE-001 ac-04. Parse a live debugger row without projecting unobserved values.</summary>
    private static Gate ReadCsvGate(string row)
    {
        string[] fields = row.Split(',');
        Assert.Equal(8, fields.Length);
        Assert.Equal("CPU_GATE", fields[0]);
        return new(long.Parse(fields[1], CultureInfo.InvariantCulture), ushort.Parse(fields[2], CultureInfo.InvariantCulture),
            byte.Parse(fields[3], CultureInfo.InvariantCulture), byte.Parse(fields[4], CultureInfo.InvariantCulture),
            byte.Parse(fields[5], CultureInfo.InvariantCulture), byte.Parse(fields[6], CultureInfo.InvariantCulture),
            byte.Parse(fields[7], CultureInfo.InvariantCulture));
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Missing independent oracle evidence fails the integration lane.</summary>
    private static string RequiredPath(string variable) =>
        Environment.GetEnvironmentVariable(variable) is { Length: > 0 } path
            ? path
            : throw new InvalidOperationException($"Set {variable} for the pinned register-gate comparison.");
}
