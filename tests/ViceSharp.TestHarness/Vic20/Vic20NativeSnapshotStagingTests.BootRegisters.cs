using System.Globalization;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>
    /// 2026-12-19, TEST-VICE-001/ac-ordered-reset-bus-extras and
    /// TR-SYSTEM-CORE-001/ac-vic20-startup-reset-order. Compare every measured
    /// closing CPU state, ordered transfer and VIC-I screen latch in the
    /// seed-1 boot window, including both startup reset epochs.
    /// </summary>
    [Theory]
    [InlineData("vic20")]
    [InlineData("vic20ntsc")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public void Boot_mapped_cpu_state_matches_pinned_xvic(string model)
    {
        using var bus = OpenVerifiedBootTrace(model, cpuTrace: false);
        using var cpuTrace = OpenVerifiedBootTrace(model, cpuTrace: true);
        using var afterVic = OpenVerifiedVicCycleTrace(model, boot: true);
        using var openingTrace = OpenVerifiedOpeningTrace(model, boot: true);
        var transfers = new List<CheckpointTransfer>();
        Mos6502? active = null;
        CpuFetchSample? observedFetch = null;
        var rig = BuildSeededBootBoard(model, transfer =>
        {
            transfers.Add(transfer);
            if (active is { } cpu && !transfer.IsWrite && !transfer.IsDummy)
                observedFetch = new(cpu.DebugOpcodeAddress, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P, transfer.Value, cpu.DebugCycle);
        });
        active = Assert.IsType<Mos6502>(rig.PrimaryCpu);
        var registers = new CheckpointPhi2Registers(rig.Clock, active);
        rig.Clock.Register(registers);
        var opening = new OpeningCpuProbe(rig, active);
        rig.Clock.Register(opening);
        var vicCycle = new VicCycleRegisterProbe(rig, active);
        var probe = new ReadyPhi2Probe(rig, registers);
        var source = new ReadyHalfCycleIndex();
        var expected = new List<CheckpointTransfer>();
        const int gateCount = 100_001;
        for (var gate = 1; gate <= gateCount; gate++)
        {
            TestContext.Current.CancellationToken.ThrowIfCancellationRequested();
            // The first two clocks belong to the first startup reset epoch.
            long clock = gate <= 2 ? gate + 6L : gate + 4L;
            ReadCheckpointGate(bus, clock, expected, source.Observe);
            var (fetch, nativeRegisters, opcode, pendingMask) = ReadNativeFetchSample(cpuTrace, clock);
            observedFetch = null;
            rig.Clock.Step();
            Assert.Equal(clock, rig.Clock.TotalCycles);
            Assert.Equal(clock, registers.Clock);
            opening.Compare(openingTrace, gate, clock, IsMappedOpcodeFetch(observedFetch, transfers[^1]),
                resetOpening: gate is 1 or 3);
            vicCycle.Compare(model, clock, gate, nativeRegisters, ReadNativePostVicSample(afterVic, clock));
            var half = source.Close(clock, gate);
            CompareBootGate(model, half, expected, transfers, probe, source,
                (fetch, nativeRegisters, opcode, pendingMask), observedFetch);
            expected.Clear();
            transfers.Clear();
        }
        Assert.Null(openingTrace.ReadLine());
        opening.AssertEquivalent(model, boot: true);
    }

    /// <summary>2026-12-19, TEST-VICE-001 ac-ordered-reset-bus-extras. Retain reset transfers before comparing the closing state.</summary>
    private static void CompareBootGate(string model, long half, List<CheckpointTransfer> expected, List<CheckpointTransfer> transfers,
        ReadyPhi2Probe probe, ReadyHalfCycleIndex source, (CpuFetchSample? Fetch, RegisterValues Registers, byte Opcode, int Mask) native,
        CpuFetchSample? observedFetch)
    {
        Assert.True(expected.SequenceEqual(transfers), string.Create(CultureInfo.InvariantCulture,
            $"{model} half-cycle {half}: native [{string.Join(", ", expected)}], managed [{string.Join(", ", transfers)}]."));
        var mismatch = probe.Compare(half, native.Fetch is not null, native.Registers, native.Opcode, native.Mask,
            source, expected[^1], observedFetch, transfers[^1]);
        Assert.True(mismatch is null, mismatch?.Message);
        if (native.Fetch is not null)
            Assert.Equal(native.Fetch, observedFetch);
    }

    /// <summary>2026-12-19, TR-SYSTEM-CORE-001/ac-vic20-startup-reset-order. Build the matching unexpanded seed-1 board.</summary>
    private static IMachine BuildSeededBootBoard(string model, Action<CheckpointTransfer> observe)
    {
        var stock = Vic20MachineProfiles.Resolve(model);
        var core = Vic20SystemCoreDefinition.Unexpanded(stock.DefaultDriveModel, stock.DefaultDriveDosRomName)
            with { StartupRandomSeed = 1 };
        var profile = new Vic20MachineProfile(stock.Id, stock.DisplayName, stock.Aliases, stock.NominalClockHz,
            stock.VideoStandard, stock.CyclesPerLine, stock.RasterLines, stock.Vic, stock.RomSet,
            stock.BasicRomName, stock.KernalRomName, stock.CharacterRomName, CoreDefinition: core);
        var capture = new CheckpointBusBuilder(new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider()), observe);
        return capture.Build(new Vic20Descriptor(profile));
    }

    /// <summary>2026-12-19, TEST-VICE-001/ac-ordered-reset-bus-extras. Authenticate the boot inputs before comparing.</summary>
    private static StreamReader OpenVerifiedBootTrace(string model, bool cpuTrace)
    {
        string setting = cpuTrace ? "VICESHARP_VIC20_BOOT_CPU_DIRECTORY" : "VICESHARP_VIC20_BOOT_TRACE_DIRECTORY";
        var root = Environment.GetEnvironmentVariable(setting);
        Assert.False(string.IsNullOrEmpty(root), $"Set {setting} for the pinned xvic boot integration test.");
        var expectedHash = (model, cpuTrace) switch
        {
            ("vic20", false) => "E3EB183311162EBB565393A60979F6FAE5B064036A12A420DCC4216C8223CEA8",
            ("vic20ntsc", false) => "89AE763B3B4ED3C1E5991A299E3129C885F25C7706AC8A09EEDD1DC670347326",
            ("vic20", true) => "85902597B783D29B43451A5410A5EBFD4712E39E33A631877C6D71B9AD4F69AB",
            ("vic20ntsc", true) => "446E70CBB2176E2D6EBD4A270F5E7EB8BADF2DDCF7E0FFC78A68CED235AF17E8",
            _ => throw new ArgumentOutOfRangeException(nameof(model), model, "No pinned boot trace for this model.")
        };
        return OpenHashedTrace(Path.Combine(root, model + (cpuTrace ? ".gdb.log" : ".stderr")), expectedHash);
    }
}
