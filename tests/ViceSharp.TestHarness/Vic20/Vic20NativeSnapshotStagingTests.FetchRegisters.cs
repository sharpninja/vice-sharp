using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Vic;
using ViceSharp.Protocol;
using Xunit;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>
    /// 2026-12-19, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore.
    /// Compare architectural registers and visible PC on every restored PHI2.
    /// Verify opcode and stage at the directly observed first mapped opcode read.
    /// </summary>
    [Theory]
    [InlineData("pal", "vic20")]
    [InlineData("ntsc", "vic20ntsc")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Checkpoint_opcode_fetch_registers_match_diagnostic_xvic(string standard, string model)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", $"ready-xvic-{standard}-unexpanded.vsf");
        var bytes = await File.ReadAllBytesAsync(fixture, cancellation);
        Mos6502? active = null;
        CpuFetchSample? observed = null;
        var transfers = new List<CheckpointTransfer>();
        var capture = new CheckpointBusBuilder(new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider()), transfer =>
        {
            transfers.Add(transfer);
            if (active is { } cpu && !transfer.IsWrite && !transfer.IsDummy)
                observed = new(cpu.DebugOpcodeAddress, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P, transfer.Value, cpu.DebugCycle);
        });
        var (_, _, session, rig, _, saved, service) = CreateReadyRestoreSessions(capture, model, bytes);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId, saved), cancellation);
        Assert.Equal(RpcStatusCode.Ok, restored.Status.Code);
        Assert.Equal(100002L, rig.Clock.TotalCycles);
        active = Assert.IsType<Mos6502>(rig.PrimaryCpu);
        var phi2 = new CheckpointPhi2Registers(rig.Clock, active);
        rig.Clock.Register(phi2);
        var opening = new OpeningCpuProbe(rig, active);
        rig.Clock.Register(opening);
        var vicCycle = new VicCycleRegisterProbe(rig, active);
        using var live = OpenVerifiedFetchRegisterTrace(model);
        using var afterVic = OpenVerifiedVicCycleTrace(model, boot: false);
        using var openingTrace = OpenVerifiedOpeningTrace(model, boot: false);
        var (compared, mismatches, phi2Mismatches) =
            CompareRestoredRegisters(model, rig, live, afterVic, openingTrace, () => observed, () => observed = null,
                phi2, opening, vicCycle, transfers);
        WriteFetchRegisterReceipt(model, compared, mismatches, phi2.Count, phi2Mismatches);
        Assert.True(compared > 0);
        Assert.True(mismatches.Count == 0, string.Create(CultureInfo.InvariantCulture,
            $"{model}: {mismatches.Count}/{compared} fetch register mismatches; first: {mismatches.FirstOrDefault()}."));
        Assert.True(phi2Mismatches.Count == 0, string.Create(CultureInfo.InvariantCulture,
            $"{model}: {phi2Mismatches.Count}/{phi2.Count} PHI2 state mismatches; first: {phi2Mismatches.FirstOrDefault()?.Message}"));
    }

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Check each gate against the original observed cut.</summary>
    private static (int Compared, List<FetchRegisterMismatch> Mismatches, List<HalfCycleMismatch> Phi2Mismatches)
        CompareRestoredRegisters(string model, CoordinatorMachine rig, TextReader live, TextReader afterVic, TextReader openingTrace,
            Func<CpuFetchSample?> readManaged, Action clearManaged, CheckpointPhi2Registers phi2,
            OpeningCpuProbe opening, VicCycleRegisterProbe vicCycle, List<CheckpointTransfer> transfers)
    {
        var compared = 0;
        var mismatches = new List<FetchRegisterMismatch>();
        var phi2Mismatches = new List<HalfCycleMismatch>();
        using var bus = OpenVerifiedCheckpointTrace(model);
        Assert.StartsWith("VICE_SNAP,resume,100002,", bus.ReadLine(), StringComparison.Ordinal);
        var expected = new List<CheckpointTransfer>();
        var source = new ReadyHalfCycleIndex();
        var probe = new ReadyPhi2Probe(rig, phi2);
        for (long clock = 100003; clock <= 200002; clock++)
        {
            ReadCheckpointGate(bus, clock, expected, source.Observe);
            var (native, nativeRegisters, nativeOpcode, nativeMask) = ReadNativeFetchSample(live, clock);
            clearManaged();
            transfers.Clear();
            var priorCount = phi2.Count;
            rig.Coordinator.Step();
            Assert.Equal(clock, rig.Clock.TotalCycles);
            Assert.Equal(priorCount + 1, phi2.Count);
            Assert.Equal(clock, phi2.Clock);
            var managed = readManaged();
            opening.Compare(openingTrace, clock - 100002, clock, IsMappedOpcodeFetch(managed, Assert.Single(transfers)));
            vicCycle.Compare(model, clock, clock - 100002, nativeRegisters, ReadNativePostVicSample(afterVic, clock));
            if (probe.Compare(source.Close(clock, clock - 100002), native is not null, nativeRegisters, nativeOpcode, nativeMask,
                source, Assert.Single(expected), managed, Assert.Single(transfers)) is { } difference)
                phi2Mismatches.Add(difference);
            if (native is { } entry)
            {
                Assert.True(expected.Count > 0);
                var fetch = expected[^1];
                Assert.Equal(new CheckpointTransfer(false, false, (ushort)entry.Pc, (byte)entry.Opcode), fetch);
                compared++;
                if (entry != managed)
                    mismatches.Add(new(clock, entry, managed));
            }
            expected.Clear();
        }
        Assert.Null(openingTrace.ReadLine());
        opening.AssertEquivalent(model, boot: false);
        return (compared, mismatches, phi2Mismatches);
    }

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Parse exactly one real debugger sample at each gate.</summary>
    private static (CpuFetchSample? Fetch, RegisterValues Registers, byte Opcode, int PendingMask)
        ReadNativeFetchSample(TextReader reader, long clock)
    {
        string? row;
        do
        {
            row = reader.ReadLine();
            Assert.NotNull(row);
        }
        while (!row.StartsWith("XVIC_CPU,", StringComparison.Ordinal));
        var fields = row.Split(',');
        Assert.Equal(17, fields.Length);
        Assert.Equal(clock, long.Parse(fields[1], CultureInfo.InvariantCulture));
        const string opcodePrefix = "opcode = ";
        var opcode = reader.ReadLine();
        Assert.StartsWith(opcodePrefix, opcode, StringComparison.Ordinal);
        int p = DecodeNativeStatus(fields[7], fields[8], fields[9]);
        var registers = new RegisterValues(ParseField(fields[2]), ParseField(fields[3]), ParseField(fields[4]), ParseField(fields[5]),
            ParseField(fields[6]), p);
        // 4340 is the verified return address immediately after mapped LOAD(reg_pc)
        // and CLK_INC in the link-pinned diagnostic xvic, before LOAD(reg_pc + 1).
        var code = ParseField(opcode![opcodePrefix.Length..]);
        var mask = ParseField(fields[13]);
        if (ParseField(fields[10]) != 4340)
            return (null, registers, (byte)(code & 255), mask);
        return (new(registers.Pc, registers.A, registers.X, registers.Y, registers.Sp, registers.P, code, 0),
            registers, (byte)(code & 255), mask);
    }

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Parse invariant numeric fields from the debugger stream.</summary>
    private static int ParseField(string field) => int.Parse(field, CultureInfo.InvariantCulture);

    /// <summary>2026-12-19, TEST-VICE-001 ac-04. Apply pinned 6510dtvcore.c LOCAL_STATUS to the observed raw flag locals.</summary>
    private static int DecodeNativeStatus(string status, string negative, string zero)
    {
        var result = ParseField(status) | (ParseField(negative) & 0x80) | 0x20;
        return ParseField(zero) == 0 ? result | 2 : result;
    }

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Validate the exact debugger input before comparison.</summary>
    private static StreamReader OpenVerifiedFetchRegisterTrace(string model)
    {
        var root = Environment.GetEnvironmentVariable("VICESHARP_VIC20_CHECKPOINT_CPU_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(root));
        var hash = string.Equals(model, "vic20", StringComparison.Ordinal) ? "1ADF52E9BFEFBDDF02E5CD153EFBA9184A922048A204FAE651D0D2B54F696E68" : "EE40F853DE06C375971D9138E7A4F2084349BD71C8DBD10F57FEEB5ABC276563";
        return OpenHashedTrace(Path.Combine(root, $"{model}.gdb.log"), hash);
    }

    /// <summary>2026-12-19, TEST-VICE-001 ac-04. Validate the exact stream that the comparator will consume.</summary>
    private static StreamReader OpenHashedTrace(string path, string sha256)
    {
        var stream = File.OpenRead(path);
        try
        {
            Assert.Equal(sha256, Convert.ToHexString(SHA256.HashData(stream)));
            stream.Position = 0;
            return new StreamReader(stream);
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Retain every differing sample at the compared boundary.</summary>
    private static void WriteFetchRegisterReceipt(string model, int compared, List<FetchRegisterMismatch> mismatches,
        int phi2Compared, List<HalfCycleMismatch> phi2Mismatches)
    {
        var output = Environment.GetEnvironmentVariable("VICESHARP_VIC20_CHECKPOINT_CPU_OUTPUT");
        Assert.False(string.IsNullOrEmpty(output));
        File.WriteAllText(Path.Combine(output, $"{model}.json"), JsonSerializer.Serialize(
            new { model, compared, mismatches, phi2Compared, phi2Mismatches },
            new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Architectural state at the mapped opcode transfer.</summary>
    private sealed record CpuFetchSample(int Pc, int A, int X, int Y, int Sp, int P, int Opcode, int Stage);

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Exact closing clock and both register samples.</summary>
    private sealed record FetchRegisterMismatch(long Clock, CpuFetchSample Native, CpuFetchSample? Managed);

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Registers valid before post-clock CPU work.</summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Auto)]
    internal readonly record struct RegisterValues(int Pc, int A, int X, int Y, int Sp, int P);

    /// <summary>2026-12-22, TEST-VICE-001 ac-04. Project the architectural registers and instruction observation on either half.</summary>
    private static HalfCycleState ToCpuState(long half, RegisterValues cpu, byte opcode, int phase) => new()
    {
        HalfCycle = half, A = (byte)cpu.A, X = (byte)cpu.X, Y = (byte)cpu.Y, S = (byte)cpu.Sp, P = (byte)cpu.P,
        PC = (ushort)cpu.Pc, Opcode = opcode, MicroOpPhase = phase
    };

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Build state from a verified interrupt-idle PHI2 gate.</summary>
    private static HalfCycleState ToPhi2State(long half, RegisterValues cpu, byte opcode, int phase, CheckpointTransfer access, bool stolen)
    {
        var state = ToCpuState(half, cpu, opcode, phase);
        state.HasBusEvent = true;
        state.BusAddress = access.Address;
        state.BusData = access.Value;
        state.BusAccess = access.IsWrite ? HalfCycleBusAccess.Write : HalfCycleBusAccess.Read;
        state.IsDummy = access.IsDummy;
        state.BaState = stolen ? 1u : 0u;
        return state;
    }

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Align each side independently at its actual next opcode transfer.</summary>
    private sealed class ReadyPhi2Probe(IMachine rig, CheckpointPhi2Registers phi2)
    {
        private readonly SystemClock _clock = Assert.IsType<SystemClock>(rig.Clock);
        private readonly IInterruptLine _irq = Assert.IsType<Via6522>(rig.Devices.GetByRole(DeviceRole.Via2)).ConnectedLines.Single();
        private readonly IInterruptLine _nmi = Assert.IsType<Via6522>(rig.Devices.GetByRole(DeviceRole.Via1)).ConnectedLines.Single();
        private readonly Mos6561 _video = Assert.IsType<Mos6561>(rig.Devices.GetByRole(DeviceRole.VideoChip));
        private readonly FieldInfo _screenLatch = typeof(Mos6561).GetField("_vbuf", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The VIC-I screen latch observation is unavailable.");
        private readonly OpcodePhase _native = new();
        private readonly OpcodePhase _managed = new();

        public HalfCycleMismatch? Compare(long half, bool nativeOpening, RegisterValues nativeRegisters, byte nativeOpcode,
            int nativeMask, ReadyHalfCycleIndex source, CheckpointTransfer nativeBus, CpuFetchSample? managed, CheckpointTransfer managedBus)
        {
            var nativeAge = _native.Advance(nativeOpening);
            var managedAge = _managed.Advance(IsMappedOpcodeFetch(managed, managedBus));
            var timing = _clock.CaptureInterruptTiming();
            // The READY case requires the interrupt-idle state to be observed
            // independently at each side before constructing its comparator input.
            Assert.Equal(0, nativeMask & 0x43);
            Assert.False(_irq.IsAsserted);
            Assert.False(_nmi.IsAsserted);
            Assert.Null(timing.VicNmiAssertionClock);
            Assert.Null(timing.RestoredVicIrq);
            Assert.Equal(0, phi2.InterruptSequenceRemaining);
            // The wrapper's PHI1 payload is VIC-I's screen latch. Sample the
            // real managed latch after the VIC-I tick, just as xvic does.
            var managedLatch = Assert.IsType<byte>(_screenLatch.GetValue(_video));
            Assert.True(source.ScreenLatch == managedLatch, string.Create(CultureInfo.InvariantCulture,
                $"PHI1 {half - 1}: screen latch native ${source.ScreenLatch:X2}, managed ${managedLatch:X2}."));
            var pinned = ToPhi2State(half, nativeRegisters, nativeOpcode, nativeAge, nativeBus, source.Stolen);
            var observed = ToPhi2State(half, phi2.Registers, phi2.Opcode, managedAge, managedBus, !phi2.ConsumedClock);
            return LockstepValidator.CompareHalfCycleStates(observed, pinned);
        }
    }

    /// <summary>2026-12-22, TEST-VICE-001 ac-04. Identify opcode fetch from the managed transfer and CPU phase.</summary>
    private static bool IsMappedOpcodeFetch(CpuFetchSample? sample, CheckpointTransfer transfer) =>
        sample is { Stage: 0 } && !transfer.IsWrite && !transfer.IsDummy && transfer.Address == sample.Pc;

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Count the cycle of each instruction from its actual mapped opening.</summary>
    private sealed class OpcodePhase
    {
        private int _age = -1;
        public int Advance(bool opening)
        {
            _age = opening ? 0 : _age < 0 ? -1 : _age + 1;
            Assert.True(_age >= 0, "The resumed instruction stream has no observed opening.");
            return _age;
        }
    }

    /// <summary>2026-12-19, ac-vic20-native-public-ready-restore. Validate the ordered native observer records before comparing a gate.</summary>
    private sealed class ReadyHalfCycleIndex
    {
        private long? _origin;
        private long _next;
        private long _clock;
        public bool Stolen { get; private set; }
        public byte ScreenLatch { get; private set; }

        public void Observe(string line)
        {
            var fields = line.Split(',');
            Assert.Equal(12, fields.Length);
            Assert.Equal("1", fields[1]);
            var index = long.Parse(fields[2], CultureInfo.InvariantCulture);
            _origin ??= index;
            Assert.Equal(_next, index - _origin);
            Assert.Equal((_next & 1) == 0 ? "PHI1" : "PHI2", fields[3]);
            Assert.Equal("1", fields[4]);
            Assert.Equal("0", fields[5]); // VIC-20 has no BA line.
            if ((_next & 1) == 0)
            {
                _clock = long.Parse(fields[11], CultureInfo.InvariantCulture);
                Assert.Equal("idle", fields[6]);
                Assert.Equal("0", fields[7]);
                ScreenLatch = byte.Parse(fields[8], CultureInfo.InvariantCulture);
            }
            else
            {
                Assert.Equal(_clock, long.Parse(fields[11], CultureInfo.InvariantCulture));
                Assert.True(fields[10] is "0" or "1");
                Stolen = string.Equals(fields[10], "1", StringComparison.Ordinal);
            }
            _next++;
        }

        public long Close(long clock, long gateOrdinal)
        {
            Assert.Equal(clock, _clock);
            Assert.Equal(2 * gateOrdinal, _next);
            return _next - 1;
        }
    }

    /// <summary>
    /// 2026-12-19, ac-vic20-native-public-ready-restore. Sample after the mapped
    /// CPU transfer and before SystemClock completes the CPU's pending post-clock work.
    /// </summary>
    internal sealed class CheckpointPhi2Registers(IClock clock, Mos6502 cpu) : IClockedDevice
    {
        public DeviceId Id => new(0xFF02);
        public string Name => nameof(CheckpointPhi2Registers);
        public ClockPhase Phase => ClockPhase.Phi2;
        public uint ClockDivisor => 1;
        public long Clock { get; private set; }
        public int Count { get; private set; }
        public RegisterValues Registers { get; private set; }
        public byte Opcode { get; private set; }
        public int InterruptSequenceRemaining { get; private set; }
        public bool ConsumedClock { get; private set; }

        public void Tick()
        {
            Clock = clock.TotalCycles;
            Registers = new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
            Opcode = cpu.DebugOpcode;
            InterruptSequenceRemaining = cpu.DebugInterruptSequenceRemaining;
            ConsumedClock = cpu.ConsumedViceClockThisTick;
            Count++;
        }

        public void Reset()
        {
            Clock = 0;
            Registers = default;
            Opcode = 0;
            InterruptSequenceRemaining = 0;
            ConsumedClock = false;
            Count = 0;
        }
    }
}
