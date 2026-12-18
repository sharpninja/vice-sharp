using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using ViceSharp.Abstractions;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01 and ac-03, TEST-SNP-002.
/// Pin the preflight boundary before any native VICE read or managed mutation.
/// The structures come from pinned snapshot.c, c64-snapshot.c, and vic20-snapshot.c.
/// </summary>
/// <remarks>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class ViceVsfEnvelopeValidatorTests
{
    private sealed record MockRead(byte[] Bytes, string Machine, EnvelopeObservation Observation);

    private sealed record EnvelopeObservation(int HeaderLength, string[] Modules, string? Error = null);

    private static readonly ViceSnapshotManifest C64Rules = new(ViceMachineKind.C64Sc,
        [new("MAINCPU", true, [new(1, 2, 4)]), new("VIC-II", true, [new(1, 3, 3)])]);
    private static readonly ViceSnapshotManifest Vic20Rules = new(ViceMachineKind.Vic20,
        [new("MAINCPU", true, [new(1, 4, 4)])]);

    /// <summary>
    /// Use case: Envelope mock rejects wrong framing and rejection codes.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01 and ac-03. Check the same
    /// assertion wakes up for a missing module, wrong header, payload
    /// mutation, or imprecise framing rejection.
    /// </summary>
    [Fact]
    public void Envelope_mock_rejects_wrong_framing_and_rejection_codes()
    {
        foreach (var test in PinnedCases())
        {
            int calls = 0;
            var reply = test.Observation;
            CheckRead(test, Read);
            Assert.Equal(1, calls);
            var wrong = test.Observation.Error is null
                ? test.Observation with { HeaderLength = 0 }
                : test.Observation with { Error = "NativeReadFailed" };
            reply = wrong;
            Assert.ThrowsAny<XunitException>(() => CheckRead(test, Read));

            EnvelopeObservation Read(byte[] bytes, string machine)
            {
                Assert.Same(test.Bytes, bytes);
                Assert.Equal(test.Machine, machine);
                calls++;
                return reply;
            }
        }
        var positive = PinnedCases()[0];
        var withoutLast = positive.Observation with { Modules = positive.Observation.Modules[..^1] };
        Assert.ThrowsAny<XunitException>(() => CheckRead(positive, (_, _) => withoutLast));
        Assert.ThrowsAny<XunitException>(() => CheckRead(positive, (bytes, _) =>
        {
            bytes[^1] ^= 1;
            return positive.Observation;
        }));
    }

    /// <summary>
    /// Use case: Envelope preflight matches pinned container and module rules.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01 and ac-03. Bind each pinned
    /// acceptance or rejection observation to the production preflight.
    /// </summary>
    [Fact]
    public void Envelope_preflight_matches_pinned_container_and_module_rules()
    {
        // These tests isolate framing from native payload validation. The
        // selected rules match the corresponding pinned module versions.
        IViceSnapshotEnvelopeValidator validator = new ViceVsfEnvelopeValidator();
        foreach (var test in PinnedCases())
            CheckRead(test, Read);

        EnvelopeObservation Read(byte[] bytes, string machine)
        {
            var manifest = global::System.String.Equals(machine, "C64SC", global::System.StringComparison.Ordinal) ? C64Rules : Vic20Rules;
            try
            {
                var result = validator.Validate(bytes, manifest.Machine, manifest);
                Assert.Equal(manifest.Machine, result.Container.Machine);
                Assert.Equal((bytes[19], bytes[20]), (result.Container.Major, result.Container.Minor));
                return new(result.Container.HeaderLength, result.Modules.Select(module =>
                    FormattableString.Invariant(
                        $"{module.Name}:{module.Major}.{module.Minor}:{module.Offset}:{module.Length}")).ToArray());
            }
            catch (ViceSnapshotCompatibilityException error)
            {
                return new(0, [], error.Code.ToString());
            }
        }
    }

    /// <summary>
    /// Use case: Preflight preserves the verified fixture bytes.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01 and TR-VSFLOCKSTEP-RESUME-001 ac-01.
    /// Inspect the actual frozen VICE inputs without copying out or rewriting a payload.
    /// Module counts, MAINCPU variants, and extents come from the fixture inventory.
    /// </summary>
    [Theory]
    [InlineData("ready-c64sc-truedrive.vsf", ViceMachineKind.C64Sc, 24, 2, 113,
        "5C284F5CF0A1BC7E01A2E4117A74158B7A9D60485F5626448F4B7655C0E23C19")]
    [InlineData("ready-xvic-pal-unexpanded.vsf", ViceMachineKind.Vic20, 20, 4, 105,
        "20932DC3E8634F9024EA1E82D57B953CAAB7C796A912F0884E0516934EDF8014")]
    [InlineData("ready-xvic-ntsc-unexpanded.vsf", ViceMachineKind.Vic20, 20, 4, 105,
        "338A26D1CD576BDED98E7C079E23345B3E82A38AC0A0737FBB41287A5D31AC41")]
    public void Preflight_preserves_the_verified_fixture_bytes(string name, ViceMachineKind machine,
        int moduleCount, byte cpuMinor, int cpuLength, string sha256)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", name);
        byte[] bytes = File.ReadAllBytes(path);
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(bytes)));
        var rules = machine == ViceMachineKind.C64Sc ? C64Rules : Vic20Rules;
        var layout = new ViceVsfEnvelopeValidator().Validate(bytes, machine, rules);
        Assert.Equal(58, layout.Container.HeaderLength);
        Assert.Equal(moduleCount, layout.Modules.Length);
        Assert.Equal(new ViceSnapshotModuleDescriptor("MAINCPU", 1, cpuMinor, 58, cpuLength), layout.Modules[0]);
        Assert.Equal(bytes.Length, layout.Modules[^1].Offset + layout.Modules[^1].Length);
        Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. All malformed inputs fail before a native provider can enter.</summary>
    private static MockRead[] PinnedCases()
    {
        byte[] cpu = Module("MAINCPU", 1, 4, [0xde, 0xad]);
        byte[] legacyCpu = Module("MAINCPU", 1, 2, [0xc0]);
        byte[] video = Module("VIC-II", 1, 3, [0xfa, 0x00, 0x66]);
        byte[] optional = Module("FUTURE", 15, 45, []);
        byte[] c64 = Header("C64SC", 2, 0, current: true);
        byte[] vic = Header("VIC20", 3, 1, current: true);
        byte[] legacy = Header("C64SC", 2, 0, current: false);
        byte[] small = (byte[])cpu.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(small.AsSpan(18), 21);
        byte[] overflowing = (byte[])cpu.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(overflowing.AsSpan(18), uint.MaxValue);
        return
        [
            new([..legacy, ..legacyCpu, ..video], "C64SC", new(37, ["MAINCPU:1.2:37:23", "VIC-II:1.3:60:25"])),
            new([..c64, ..video, ..cpu, ..optional], "C64SC",
                new(58, ["VIC-II:1.3:58:25", "MAINCPU:1.4:83:24", "FUTURE:15.45:107:22"])),
            new([..vic, ..Module("MAINCPU", 1, 4, [0x20])], "VIC20", new(58, ["MAINCPU:1.4:58:23"])),
            Reject([..vic, ..legacyCpu], "WrongMachine"),
            Reject([..Header("C64SC", 2, 1, current: true), ..cpu, ..video], "UnsupportedContainerVersion"),
            Reject([..c64, ..cpu, ..video, ..cpu], "DuplicateMandatoryModule"),
            Reject([..legacy, ..video], "MissingMandatoryModule"),
            Reject([..c64, ..Module("MAINCPU", 1, 5, []), ..video], "UnsupportedModuleVersion"),
            Reject(c64[..57], "InvalidLength"),
            Reject([..c64, ..small, ..video], "InvalidLength"),
            Reject([..c64, ..overflowing, ..video], "InvalidLength"),
            Reject([..legacy, ..cpu, ..video, 0], "TrailingData")
        ];

        static MockRead Reject(byte[] input, string error) => new(input, "C64SC", new(0, [], error));
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. Match the documented byte observations exactly.</summary>
    private static void CheckRead(MockRead source, Func<byte[], string, EnvelopeObservation> read)
    {
        byte[] before = (byte[])source.Bytes.Clone();
        var result = read(source.Bytes, source.Machine);
        try
        {
            Assert.Equal(source.Observation.Error, result.Error);
            Assert.Equal(source.Observation.HeaderLength, result.HeaderLength);
            Assert.Equal(source.Observation.Modules, result.Modules);
            Assert.Equal(before, source.Bytes);
        }
        finally
        {
            before.CopyTo(source.Bytes, 0);
        }
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. Frame a synthetic snapshot header.</summary>
    private static byte[] Header(string machine, byte major, byte minor, bool current)
    {
        var result = new byte[current ? 58 : 37];
        "VICE Snapshot File\x1a"u8.CopyTo(result);
        result[19] = major;
        result[20] = minor;
        Encoding.ASCII.GetBytes(machine).CopyTo(result, 21);
        if (current)
        {
            "VICE Version\x1a"u8.CopyTo(result.AsSpan(37));
            result[50] = 3;
            result[51] = 11;
        }
        return result;
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. Frame a module with its inclusive little-endian size.</summary>
    private static byte[] Module(string name, byte major, byte minor, byte[] payload)
    {
        var result = new byte[22 + payload.Length];
        Encoding.ASCII.GetBytes(name).CopyTo(result, 0);
        result[16] = major;
        result[17] = minor;
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(18), (uint)result.Length);
        payload.CopyTo(result, 22);
        return result;
    }
}
