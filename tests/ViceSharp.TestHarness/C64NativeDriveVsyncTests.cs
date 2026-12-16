using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-vsync and TEST-SNP-002.
/// Compare the managed drive catch-up clocks with the raster-draw VSYNC of pinned x64sc.
/// </summary>
public sealed class C64NativeDriveVsyncTests
{
    // Independent stock observations from native-1541-board-events-r1/receipt.json.
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-c1541-vsync). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static readonly IReadOnlyDictionary<string, long[]> NativeClocks = new Dictionary<string, long[]>(StringComparer.Ordinal)
    {
        ["c64c"] = [19656, 39312],
        ["newntsc"] = [780, 17875],
        ["oldntsc"] = [832, 17600],
        ["paln"] = [20280, 40560]
    };

    /// <summary>Apply the same ordered observation check to the mock and the physical managed rig.</summary>
    private static void AssertVsync(string model, long[] actual) => Assert.Equal<long>(NativeClocks[model], actual);

    /// <summary>
    /// Use case: Vsync mock rejects wrong or missing callbacks.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-vsync.
    /// Reject ordinary frame wrapping on NTSC, off-by-one edges, early sync, and missing frames.
    /// </summary>
    [Theory]
    [InlineData("c64c", 19656, 39312, 19655)]
    [InlineData("newntsc", 780, 17875, 17095)]
    [InlineData("oldntsc", 832, 17600, 16768)]
    [InlineData("paln", 20280, 40560, 19656)]
    public void Vsync_mock_rejects_wrong_or_missing_callbacks(string model, long first, long second, long wrongFirst)
    {
        AssertVsync(model, [first, second]);
        Assert.Throws<EqualException>(() => AssertVsync(model, [wrongFirst, second]));
        Assert.Throws<EqualException>(() => AssertVsync(model, [first, second + 1]));
        Assert.Throws<EqualException>(() => AssertVsync(model, [first]));
        Assert.Throws<EqualException>(() => AssertVsync(model, [first - 1, first, second]));
    }

    /// <summary>
    /// Use case: Restored drive catches up on the stock vsync cycle.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-vsync.
    /// Run the real VIC-II and 1541 board with no host guest accesses to CIA2.
    /// </summary>
    [Theory]
    [InlineData("c64c")]
    [InlineData("newntsc")]
    [InlineData("oldntsc")]
    [InlineData("paln")]
    public void Restored_drive_catches_up_on_the_stock_vsync_cycle(string model)
    {
        var descriptor = new C64Descriptor(model);
        var rig = C64TrueDriveRigBuilder.Build(new QuietHostBuilder(), descriptor);
        var coordinator = rig.Coordinator;
        var drive = Assert.Single(coordinator.Systems.Skip(1));
        const long initialHost = Mos6569.ResetRasterCycle;
        Assert.IsType<SystemClock>(rig.Clock).AdoptElapsedCycles(initialHost);
        long initialDrive = drive.Clock.TotalCycles;
        var scale = (uint)((1_000_000L << 16) / descriptor.MasterClockHz);
        coordinator.RestorePeripheralClock(drive, initialDrive, new(initialHost, initialDrive, 0, scale));

        var observed = new List<long>();
        long previous = initialHost;
        int physicalFrame = descriptor.Profile.CyclesPerLine * descriptor.Profile.RasterLines;
        while (rig.Clock.TotalCycles < Math.Max(2 * physicalFrame, NativeClocks[model][1]) + 1)
        {
            coordinator.Step();
            long current = coordinator.ReadPeripheralClock(drive)!.Value.LastHost;
            if (current == previous)
                continue;
            Assert.Equal(rig.Clock.TotalCycles, current);
            observed.Add(current);
            previous = current;
        }
        AssertVsync(model, [.. observed]);
    }

    /// <summary>Supply real VIC-II, CIA2 and 1541 devices to the production rig builder without host ROMs.</summary>
    private sealed class QuietHostBuilder : IArchitectureBuilder
    {
        public IMachine Build(IArchitectureDescriptor descriptor)
        {
            if (descriptor is IDriveArchitectureDescriptor)
                return new ArchitectureBuilder(new IdleDriveRom()).Build(descriptor);

            var profile = Assert.IsType<C64Descriptor>(descriptor).Profile;
            var bus = new BasicBus();
            var irq = new InterruptLine(InterruptType.Irq);
            Mos6569 vic = profile.VicII switch
            {
                C64VicIIModel.Mos8565 => new Mos8565(bus, irq),
                C64VicIIModel.Mos8562 => new Mos8562(bus, irq),
                C64VicIIModel.Mos6567R56A => new Mos6567R56A(bus, irq),
                C64VicIIModel.Mos6572 => new Mos6572(bus, irq),
                _ => throw new ArgumentException("Unexpected VIC-II model.", nameof(descriptor))
            };
            var cia = new Mos6526(bus, new InterruptLine(InterruptType.Nmi));
            var devices = new DeviceRegistry();
            devices.Add(vic, DeviceRole.VideoChip);
            devices.Add(cia, DeviceRole.Cia2);
            devices.Add(new C64Cia2InterfaceDevice());
            var clock = new SystemClock(profile.NominalClockHz);
            clock.Register(vic);
            clock.Register(cia);
            return new Machine(descriptor, bus, clock, devices, new Mos6502(bus));
        }
    }

    /// <summary>Run an idle guest program on the hardware 1541 CPU without reading a ROM file.</summary>
    internal sealed class IdleDriveRom : IRomProvider
    {
        private readonly byte[] _drive = MakeImage();

        /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-c1541-vsync). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
        public bool IsAvailable(string romName, string architecture) =>
            string.Equals(romName, C1541ViceRomNames.Dos1541, StringComparison.Ordinal) && string.Equals(architecture, C1541ViceRomNames.ArchitectureKey, StringComparison.Ordinal);

        public ReadOnlyMemory<byte> LoadRom(string romName, string architecture) =>
            IsAvailable(romName, architecture) ? _drive : throw new ArgumentException("Unexpected ROM request.", nameof(romName));

        /// <summary>Install an absolute JMP loop and point all three vectors to it.</summary>
        private static byte[] MakeImage()
        {
            var image = new byte[C1541ViceRomNames.Dos1541RomSize];
            image[0] = 0x4C;
            image[2] = 0xC0;
            for (int i = image.Length - 5; i < image.Length; i += 2)
                image[i] = image[2];
            return image;
        }
    }
}
