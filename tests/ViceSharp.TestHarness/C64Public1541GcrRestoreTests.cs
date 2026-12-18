using System.Buffers.Binary;
using System.Text;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.C64;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-1541-gcr and TEST-SNP-002.
/// Verify which mounted snapshot layouts reach the native reader.
/// </summary>
public sealed partial class C64Public1541GcrRestoreTests
{
    private const string EnteredNativeReader = "Native acquisition reached the scripted reader.";
    private const string TestBasic = "raw-gcr-test-basic";
    private const string TestKernal = "raw-gcr-test-kernal";
    private const string TestCharacter = "raw-gcr-test-character";
    private sealed record Layout(string Disk, byte Major, byte Minor, int DiskCount, int CpuCount, bool Active, bool Admit);
    private sealed record Observation(RpcStatusCode Code, bool LeaseReached, bool HasStatus,
        long ClockDelta, ulong GenerationDelta, bool SameRam, bool SameBytes);

    private static readonly Layout[] Layouts =
    [
        new("GCRIMAGE0", 3, 1, 1, 1, true, true),
        new("GCRIMAGE0", 3, 0, 1, 1, true, false),
        new("GCRIMAGE0", 3, 2, 1, 1, true, false),
        new("GCRIMAGE0", 3, 1, 2, 1, true, false),
        new("GCRIMAGE0", 3, 1, 1, 0, true, false),
        new("GCRIMAGE0", 3, 1, 1, 2, true, false),
        new("GCRIMAGE0", 3, 1, 1, 1, false, false),
        new("GCRIMAGE1", 3, 1, 1, 1, true, false),
        new("P64IMAGE0", 1, 0, 1, 1, true, false),
        new("IMAGE0", 1, 0, 1, 1, true, false),
        new("VDRIVEIMAGE8", 1, 0, 1, 1, true, false)
    ];

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock public mount assertions reject wrong admission or mutation.2026-11-27, ac-c64-native-public-1541-gcr. Prove that the assertions reject wrong admission and session mutation.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_public_mount_assertions_reject_wrong_admission_or_mutation()
    {
        foreach (Layout layout in Layouts)
        {
            var reply = new Observation(RpcStatusCode.Unavailable, layout.Admit, false, 0, 0, true, true);
            AssertObservation(layout, reply);
            Reject(reply with { LeaseReached = !reply.LeaseReached });
            Reject(reply with { Code = RpcStatusCode.Ok });
            Reject(reply with { HasStatus = true });
            Reject(reply with { ClockDelta = 1 });
            Reject(reply with { GenerationDelta = 1 });
            Reject(reply with { SameRam = false });
            Reject(reply with { SameBytes = false });

            void Reject(Observation bad) =>
                Assert.ThrowsAny<XunitException>(() => AssertObservation(layout, bad));
        }
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Public restore routes only supported 1541 raw media.
    /// Acceptance:
    /// 2026-11-27, ac-c64-native-public-1541-gcr. Observe public framing, media admission and unchanged state
    /// with an independent native factory that records whether the public request reaches acquisition.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-public-1541-gcr). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Fact]
    public async Task Public_restore_routes_only_supported_1541_raw_media()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var session = CreateRawMediaTarget();
        var registered = new EmulatorRuntimeRegistry();
        registered.Add(session);
        var ram = Assert.IsAssignableFrom<IMemory>(session.Machine.Devices.GetByRole(DeviceRole.SystemRam));
        byte[] before = ram.Span.ToArray();
        long clock = session.Machine.Clock.TotalCycles;
        ulong generation = session.SnapshotMutationGeneration;
        foreach (Layout layout in Layouts)
        {
            byte[] input = MakeEnvelope(layout);
            byte[] original = (byte[])input.Clone();
            var native = new UnavailableNativeReader();
            ISnapshotService service = new SnapshotServiceHost(registered, native);
            var response = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
                new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, input)), cancellation);

            Assert.Equal(layout.Admit ? 1 : 0, native.Calls);
            AssertObservation(layout, new(response.Status.Code, string.Equals(response.Status.Message, EnteredNativeReader, StringComparison.Ordinal),
                response.EmulatorStatus is not null, session.Machine.Clock.TotalCycles - clock,
                session.SnapshotMutationGeneration - generation, before.AsSpan().SequenceEqual(ram.Span),
                original.AsSpan().SequenceEqual(input)));
        }
    }

    /// <summary>2026-11-27, ac-c64-native-public-1541-gcr. Construct the registered staged C64 and true 1541.</summary>
    private static EmulatorRuntimeSession CreateRawMediaTarget()
    {
        var descriptor = new C64Descriptor("c64c");
        var core = Assert.IsType<C64SystemCoreDefinition>(descriptor.Profile.SystemCore);
        descriptor = new C64Descriptor(descriptor.Profile with
        {
            BasicRomName = TestBasic,
            KernalRomName = TestKernal,
            CharacterRomName = TestCharacter,
            CoreDefinition = core with { UseStagedCpu = true, StartupRandomSeed = 1 }
        });
        var builder = new ArchitectureBuilder(new TestRoms());
        var runtime = new DefaultEmulatorRuntimeFactory(builder, [descriptor], descriptor.Profile.Id);
        return runtime.Create(new CreateEmulatorSessionRequest("c64c", TrueDrive: true));
    }

    /// <summary>2026-11-27, ac-c64-native-public-1541-gcr. Build pinned module framing and a one-byte nonempty raw half-track.</summary>
    private static byte[] MakeEnvelope(Layout layout)
    {
        var header = new byte[37];
        "VICE Snapshot File\u001a"u8.CopyTo(header);
        header[19] = 2;
        "C64SC"u8.CopyTo(header.AsSpan(21));
        using var output = new MemoryStream();
        output.Write(header);
        Write("MAINCPU", 1, 4, new byte[103]);
        Write("VIC-II", 1, 3, [1]);
        Write("DRIVE8", 2, 0, [layout.Active ? (byte)1 : (byte)0, 1]);
        for (int i = 0; i < layout.CpuCount; i++)
            Write("DRIVECPU0", 1, 0, [0]);

        var raw = new byte[4 + 168 * 4 + 1];
        BinaryPrimitives.WriteUInt32LittleEndian(raw, 168);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(4), 1);
        raw[8] = 0xA5;
        for (int i = 0; i < layout.DiskCount; i++)
            Write(layout.Disk, layout.Major, layout.Minor, layout.Disk.StartsWith("GCRIMAGE", StringComparison.Ordinal) ? raw : [0]);
        return output.ToArray();

        void Write(string name, byte major, byte minor, ReadOnlySpan<byte> body)
        {
            Span<byte> moduleHeader = stackalloc byte[22];
            moduleHeader.Clear();
            Encoding.ASCII.GetBytes(name, moduleHeader);
            moduleHeader[16] = major;
            moduleHeader[17] = minor;
            BinaryPrimitives.WriteUInt32LittleEndian(moduleHeader[18..], (uint)(moduleHeader.Length + body.Length));
            output.Write(moduleHeader);
            output.Write(body);
        }
    }

    /// <summary>2026-11-27, ac-c64-native-public-1541-gcr. Compare all admission and failure-side-effect observations.</summary>
    private static void AssertObservation(Layout layout, Observation observed) =>
        Assert.Equal(new Observation(RpcStatusCode.Unavailable, layout.Admit, false, 0, 0, true, true), observed);

    /// <summary>2026-11-27, ac-c64-native-public-1541-gcr. Detect a request reaching native acquisition without loading a test VSF.</summary>
    private sealed class UnavailableNativeReader : IViceNativeFactory
    {
        public int Calls { get; private set; }

        /// <inheritdoc />
        public ValueTask<IViceNativeLease> AcquireAsync(ViceMachineKind machine, ViceMachineModel model,
            TimeSpan timeout, CancellationToken cancellationToken)
        {
            Calls++;
            Assert.Equal(ViceMachineKind.C64Sc, machine);
            Assert.Equal(ViceMachineModel.C64CPal, model);
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeRuntimeUnavailable, EnteredNativeReader);
        }
    }

    /// <summary>2026-11-27, ac-c64-native-public-1541-gcr. Provide the staged board and its drive with deterministic test ROMs.</summary>
    private sealed class TestRoms : IRomProvider
    {
        /// <inheritdoc />
        public bool IsAvailable(string romName, string architecture) =>
            romName is TestBasic or TestKernal or TestCharacter or C1541ViceRomNames.Dos1541;

        /// <inheritdoc />
        public ReadOnlyMemory<byte> LoadRom(string romName, string architecture) => new byte[romName switch
        {
            TestCharacter => 0x1000,
            C1541ViceRomNames.Dos1541 => C1541ViceRomNames.Dos1541RomSize,
            _ => 0x2000
        }];
    }
}
