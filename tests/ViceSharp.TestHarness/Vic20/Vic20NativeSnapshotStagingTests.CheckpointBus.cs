using System.Globalization;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Core;
using ViceSharp.Protocol;
using Xunit;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>
    /// 2026-12-19, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore and
    /// TEST-VICE-001/ac-ordered-reset-bus-extras. Compare the actual ordered mapped
    /// CPU transfer groups after the public READY restore for 100,000 closing clocks.
    /// </summary>
    [Theory]
    [InlineData("pal", "vic20")]
    [InlineData("ntsc", "vic20ntsc")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Checkpoint_mapped_cpu_bus_matches_pinned_xvic(string standard, string model)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", $"ready-xvic-{standard}-unexpanded.vsf");
        var bytes = await File.ReadAllBytesAsync(fixture, cancellation);
        var transfers = new List<CheckpointTransfer>();
        var capture = new CheckpointBusBuilder(new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider()), transfers.Add);
        var (_, _, session, rig, _, saved, service) = CreateReadyRestoreSessions(capture, model, bytes);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId, saved), cancellation);
        Assert.Equal(RpcStatusCode.Ok, restored.Status.Code);
        Assert.Equal(100002L, rig.Clock.TotalCycles);
        var cpu = rig.GetState();
        Assert.Equal((0, 9, 0, 253, 0xFDBA, 0x26), ((int)cpu.A, (int)cpu.X, (int)cpu.Y, (int)cpu.S, (int)cpu.PC, (int)cpu.P));
        transfers.Clear();

        using var trace = OpenVerifiedCheckpointTrace(model);
        Assert.Equal("VICE_SNAP,resume,100002,0,9,0,253,64954,38", await trace.ReadLineAsync(cancellation));
        var expected = new List<CheckpointTransfer>();
        for (long clock = 100003; clock <= 200002; clock++)
        {
            ReadCheckpointGate(trace, clock, expected);
            rig.Coordinator.Step();
            Assert.Equal(clock, rig.Clock.TotalCycles);
            Assert.True(expected.SequenceEqual(transfers), string.Create(CultureInfo.InvariantCulture,
                $"{model} closing clock {clock}: native [{string.Join(", ", expected)}], managed [{string.Join(", ", transfers)}]."));
            transfers.Clear();
            expected.Clear();
        }
    }

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Open the pinned capture and authenticate its exact raw bytes.</summary>
    private static StreamReader OpenVerifiedCheckpointTrace(string model)
    {
        var root = Environment.GetEnvironmentVariable("VICESHARP_VIC20_CHECKPOINT_TRACE_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(root), "Set the pinned xvic checkpoint trace directory for this integration case.");
        var stream = File.OpenRead(Path.Combine(root, $"{model}.stderr"));
        try
        {
            var hash = string.Equals(model, "vic20", StringComparison.Ordinal) ? "C0EFE187B7BC8730BCF58AC253C3D636D738CCA51403B9D00C7BC9D30F1C31F5" : "AF23F3E039F3D6C97157F4A31029932F0F867EEA084F9AD0910104DED8F27A29";
            Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(stream)));
            stream.Position = 0;
            return new StreamReader(stream);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>
    /// 2026-12-19, ac-ordered-reset-bus-extras. Keep every raw access in gate
    /// order, including dummy reads and writes, and fail on missing evidence.
    /// </summary>
    private static void ReadCheckpointGate(TextReader trace, long closingClock, List<CheckpointTransfer> expected,
        Action<string>? observeHalf = null)
    {
        while (trace.ReadLine() is { } line)
        {
            if (line.StartsWith("VICE_GATE,", StringComparison.Ordinal))
            {
                Assert.Equal(closingClock, long.Parse(line.AsSpan("VICE_GATE,".Length), CultureInfo.InvariantCulture));
                return;
            }
            if (!line.StartsWith("VICE_BUS,access,", StringComparison.Ordinal))
            {
                if (observeHalf is not null && line.StartsWith("VICE_OBS,", StringComparison.Ordinal))
                    observeHalf(line);
                continue;
            }
            var fields = line.Split(',');
            Assert.Equal(6, fields.Length);
            Assert.True(fields[2] is "read" or "write" or "dummy-read" or "dummy-write", $"Unknown xvic access kind {fields[2]}.");
            Assert.Equal(closingClock - 1, long.Parse(fields[5], CultureInfo.InvariantCulture));
            expected.Add(new(fields[2] is "write" or "dummy-write", fields[2] is "dummy-read" or "dummy-write",
                ushort.Parse(fields[3], CultureInfo.InvariantCulture),
                byte.Parse(fields[4], CultureInfo.InvariantCulture)));
        }
        Assert.Fail(string.Create(CultureInfo.InvariantCulture, $"Native xvic capture ended before closing clock {closingClock}."));
    }

    /// <summary>2026-12-19, ac-ordered-reset-bus-extras. Retain direction and dummy classification independently.</summary>
    [Fact]
    public void Mock_checkpoint_gate_retains_each_native_access_kind()
    {
        const string raw = """
            VICE_BUS,access,read,64954,240,100002
            VICE_BUS,access,dummy-read,511,0,100002
            VICE_BUS,access,write,511,253,100002
            VICE_BUS,access,dummy-write,510,41,100002
            VICE_GATE,100003
            """;
        var recorded = new List<CheckpointTransfer>();
        using var fixture = new StringReader(raw);
        ReadCheckpointGate(fixture, 100003, recorded);
        Assert.Equal(
            [new(false, false, 64954, 240), new(false, true, 511, 0), new(true, false, 511, 253), new(true, true, 510, 41)],
            recorded);
        using var unknown = new StringReader(raw.Replace("dummy-read", "missing", StringComparison.Ordinal));
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => ReadCheckpointGate(unknown, 100003, []));
    }

    /// <summary>2026-12-19, ac-ordered-reset-bus-extras. A mapped transfer retains its physical access kind.</summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    internal readonly record struct CheckpointTransfer(bool IsWrite, bool IsDummy, ushort Address, byte Value);

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Build the board with its original mapped devices.</summary>
    private sealed class CheckpointBusBuilder(ArchitectureBuilder inner, Action<CheckpointTransfer> observe) : IArchitectureBuilder
    {
        /// <inheritdoc/>
        public IMachine Build(IArchitectureDescriptor descriptor) => descriptor is Vic20Descriptor
            ? inner.BuildVic20Machine(descriptor, bus => new CheckpointBusCapture(bus, observe), usePackedKernalFetch: false)
            : inner.Build(descriptor);
    }

    /// <summary>2026-12-19, ac-ordered-reset-bus-extras. Observe completed reads, writes and real dummy accesses.</summary>
    internal sealed class CheckpointBusCapture(IBus bus, Action<CheckpointTransfer> observe) : IBus
    {
        /// <inheritdoc/>
        public byte Read(ushort address) => ObserveRead(address, bus.Read(address), false);

        /// <inheritdoc/>
        public byte ReadInstruction(ushort instructionAddress, ushort address) =>
            ObserveRead(address, bus.ReadInstruction(instructionAddress, address), false);

        /// <inheritdoc/>
        public byte ReadDummy(ushort address) => ObserveRead(address, bus.ReadDummy(address), true);

        /// <inheritdoc/>
        public void Write(ushort address, byte value)
        {
            bus.Write(address, value);
            observe(new(true, false, address, value));
        }

        /// <inheritdoc/>
        public void WriteDummy(ushort address, byte value)
        {
            bus.WriteDummy(address, value);
            observe(new(true, true, address, value));
        }

        /// <inheritdoc/>
        public CpuWriteEffect WriteCpu(ushort address, byte value)
        {
            var effect = bus.WriteCpu(address, value);
            observe(new(true, false, address, value));
            return effect;
        }

        /// <inheritdoc/>
        public byte Peek(ushort address) => bus.Peek(address);

        /// <inheritdoc/>
        public void RegisterDevice(IAddressSpace device) => bus.RegisterDevice(device);

        /// <inheritdoc/>
        public void UnregisterDevice(IAddressSpace device) => bus.UnregisterDevice(device);

        /// <inheritdoc/>
        public void NotifyInstructionJump(ushort instructionAddress, bool forceRefresh) =>
            bus.NotifyInstructionJump(instructionAddress, forceRefresh);

        /// <summary>2026-12-19, ac-ordered-reset-bus-extras. Report the returned value without a second read.</summary>
        private byte ObserveRead(ushort address, byte value, bool isDummy)
        {
            observe(new(false, isDummy, address, value));
            return value;
        }
    }
}
