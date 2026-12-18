using ViceSharp.Abstractions;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-07 and FR-SNP-003 ac-03.
/// Pinned x64sc supplies the physical RAM and raw port values after each
/// zero-page store, with both PAL VIC-II revisions and the PAL SX-64.
/// </summary>
/// <remarks>2026-12-12, FR-MOS6510-PORT-001 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64ProcessorPortRamTests
{
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Store(ushort Address, byte CpuData);

    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct State(byte Ram0, byte Ram1, byte Ram2, byte Direction, byte Data);

    private static Store[] Stores(byte direction) =>
        [new(0, direction), new(1, 0xFF), new(1, 0xFF), new(0, 7),
         new(0, 7), new(0, 0xE7), new(0, 7), new(2, 0x5A)];

    private static State[] Expected(byte phi1, byte direction) =>
        [new(phi1, 0, 0xFF, direction, 0), new(phi1, phi1, 0xFF, direction, 0xFF),
         new(phi1, phi1, 0xFF, direction, 0xFF), new(phi1, phi1, 0xFF, 7, 0xFF),
         new(phi1, phi1, 0xFF, 7, 0xFF), new(phi1, phi1, 0xFF, 0xE7, 0xFF),
         new(phi1, phi1, 0xFF, 7, 0xFF), new(phi1, phi1, 0x5A, 7, 0xFF)];

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-07 and FR-SNP-003 ac-03.
    /// Use case: The CPU writes the port with either observed VIC-II sample.
    /// Acceptance: Both RAM and latches match the native observation at
    /// every write. Reject CPU data in port RAM, a stale sample, a changed
    /// DDR or data latch, a VIC sample in ordinary RAM, or an omitted store.
    /// </summary>
    [Theory]
    [InlineData(0, 0xFF)]
    [InlineData(0xFF, 0x5C)]
    public void Mocks_distinguish_physical_ram_from_port_latches(byte phi1, byte direction)
    {
        State[] mock = phi1 == 0
            ? [new(0, 0, 255, 255, 0), new(0, 0, 255, 255, 255),
               new(0, 0, 255, 255, 255), new(0, 0, 255, 7, 255),
               new(0, 0, 255, 7, 255), new(0, 0, 255, 231, 255),
               new(0, 0, 255, 7, 255), new(0, 0, 90, 7, 255)]
            : [new(255, 0, 255, 92, 0), new(255, 255, 255, 92, 255),
               new(255, 255, 255, 92, 255), new(255, 255, 255, 7, 255),
               new(255, 255, 255, 7, 255), new(255, 255, 255, 231, 255),
               new(255, 255, 255, 7, 255), new(255, 255, 90, 7, 255)];
        AssertStores(phi1, direction, mock);
        Assert.ThrowsAny<XunitException>(() => AssertStores(phi1, direction, mock[..^1]));

        (int Row, State Wrong)[] negatives =
        [
            (0, mock[0] with { Ram0 = direction }),
            (1, mock[1] with { Ram1 = (byte)(phi1 ^ 0xFF) }),
            (0, mock[0] with { Direction = phi1 }),
            (1, mock[1] with { Data = 0 }),
            (7, mock[7] with { Ram2 = phi1 })
        ];
        foreach (var (row, wrong) in negatives)
        {
            State[] changed = [.. mock];
            changed[row] = wrong;
            Assert.ThrowsAny<XunitException>(() => AssertStores(phi1, direction, changed));
        }
    }

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-07 and FR-SNP-003 ac-03.
    /// Use case: The machine performs the native store sequence with the
    /// same preceding PHI1 sample, including after typed snapshot restore.
    /// Acceptance: All eight writes produce the same physical RAM and
    /// port latches in the live machine and after the restored boundary.
    /// </summary>
    [Theory]
    [InlineData("c64", 0, 0xFF)]
    [InlineData("c64", 0xFF, 0x5C)]
    [InlineData("c64c", 0, 0xFF)]
    [InlineData("c64c", 0xFF, 0x5C)]
    [InlineData("sx64pal", 0, 0xFF)]
    [InlineData("sx64pal", 0xFF, 0x5C)]
    public void Port_stores_use_the_captured_phi1_sample(string model, byte phi1, byte direction)
    {
        var source = MachineTestFactory.CreateC64Machine(model);
        var physical = Assert.IsAssignableFrom<IMemory>(source.Devices.GetByRole(DeviceRole.SystemRam));
        physical.Span[..3].Clear();
        physical.Span[2] = 0xFF;
        SamplePhi1(source, phi1);

        var store = new RuntimeSnapshotStore();
        var snapshot = store.Capture(source);
        AssertStores(phi1, direction, ObserveStores(source, direction));

        var destination = MachineTestFactory.CreateC64Machine(model);
        SamplePhi1(destination, (byte)(phi1 ^ 0xFF));
        store.Restore(destination, snapshot);
        AssertStores(phi1, direction, ObserveStores(destination, direction));
    }

    /// <summary>
    /// 2026-11-25, FR-SNP-003 ac-03.
    /// Use case: An older snapshot stores zero-page bytes without separate
    /// port metadata. Acceptance: The legacy restore keeps those RAM bytes
    /// and initializes the raw latches from its original zero-page image.
    /// Reject replaced physical bytes and missing latch initialization.
    /// </summary>
    [Theory]
    [InlineData(false, 0x2F, 0x37)]
    [InlineData(true, 0xA6, 0xC3)]
    public void Legacy_restore_mock_preserves_ram_and_port_initialization(bool staged, byte ram0, byte ram1)
    {
        var mock = new State(ram0, ram1, 0x5A, 0x2F, 0x37);
        AssertLegacyRestore(staged, mock);
        Assert.ThrowsAny<XunitException>(() => AssertLegacyRestore(staged, mock with { Ram0 = 0xFF }));
        Assert.ThrowsAny<XunitException>(() => AssertLegacyRestore(staged, mock with { Ram1 = 0xFF }));
        Assert.ThrowsAny<XunitException>(() => AssertLegacyRestore(staged, mock with { Direction = 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertLegacyRestore(staged, mock with { Data = 0 }));
    }

    /// <summary>
    /// 2026-11-25, FR-SNP-003 ac-03.
    /// Use case: Restore before ticking the VIC-II on the destination.
    /// Acceptance: Both old formats preserve the captured physical RAM
    /// while applying their original raw port-latch inputs.
    /// </summary>
    [Theory]
    [InlineData(false, 0x2F, 0x37)]
    [InlineData(true, 0xA6, 0xC3)]
    public void Legacy_restore_preserves_ram_and_port_initialization(bool staged, byte ram0, byte ram1)
    {
        var destination = MachineTestFactory.CreateC64Machine();
        SamplePhi1(destination, 0xFF);

        if (staged)
        {
            var source = MachineTestFactory.CreateC64Machine();
            source.Bus.Write(0, 0x2F);
            source.Bus.Write(1, 0x37);
            var physical = Assert.IsAssignableFrom<IMemory>(source.Devices.GetByRole(DeviceRole.SystemRam));
            physical.Span[0] = ram0;
            physical.Span[1] = ram1;
            physical.Span[2] = 0x5A;
            var stager = new MachineSnapshotStager();
            stager.Restore(destination, stager.Capture(source));
        }
        else
        {
            var memory = new byte[65536];
            memory[0] = ram0;
            memory[1] = ram1;
            memory[2] = 0x5A;
            new RuntimeSnapshotStore().Restore(destination, new RuntimeSnapshot(default, memory));
        }

        var ram = Assert.IsAssignableFrom<IMemory>(destination.Devices.GetByRole(DeviceRole.SystemRam));
        var port = Assert.IsType<Mos906114>(destination.Devices.GetByRole(DeviceRole.Pla));
        AssertLegacyRestore(staged, new State(ram.Span[0], ram.Span[1], ram.Span[2], port.DataDirection, port.DataRegister));
    }

    private static void AssertStores(byte phi1, byte direction, State[] observed) =>
        Assert.Equal(Expected(phi1, direction), observed);

    private static void AssertLegacyRestore(bool staged, State observed) =>
        Assert.Equal(new State(staged ? (byte)166 : (byte)47, staged ? (byte)195 : (byte)55, 90, 47, 55), observed);

    private static void SamplePhi1(IMachine machine, byte value)
    {
        var vic = Assert.IsAssignableFrom<Mos6569>(machine.Devices.GetByRole(DeviceRole.VideoChip));
        var original = vic.Phi1MemoryReader;
        try
        {
            vic.Phi1MemoryReader = _ => value;
            vic.Tick();
        }
        finally
        {
            vic.Phi1MemoryReader = original;
        }
    }

    private static State[] ObserveStores(IMachine machine, byte direction)
    {
        var physical = Assert.IsAssignableFrom<IMemory>(machine.Devices.GetByRole(DeviceRole.SystemRam));
        var port = Assert.IsType<Mos906114>(machine.Devices.GetByRole(DeviceRole.Pla));
        return Stores(direction).Select(store =>
        {
            machine.Bus.Write(store.Address, store.CpuData);
            return new State(physical.Span[0], physical.Span[1], physical.Span[2], port.DataDirection, port.DataRegister);
        }).ToArray();
    }
}
