using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, TEST-REU1764-ADDRESS-001 ac-host-map and
/// TR-REU1764-C64-001 ac-composition/ac-clock-ownership.
/// Prove that the DMA memory view bypasses the CPU's two port addresses
/// while still following banking and ordinary mapped RAM stores.
/// </summary>
public sealed class C64Reu1764BoardTests
{
    /// <summary>Observe both physical bytes, both CPU latches and the selected ROM and RAM paths.</summary>
    private sealed record MemoryObservation(byte[] PortRamBefore, byte[] PortRamAfter, byte[] CpuPortBefore,
        byte[] CpuPortAfter, byte BasicVisible, byte UnderBasic, byte Ff00, int TriggerCount);

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-host-map. Reject CPU port access or wrong banking on a DMA cycle.</summary>
    [Fact]
    public void Dma_view_assertions_reject_cpu_port_access_rom_bypass_and_recursive_trigger()
    {
        var path = new ScriptedDmaView();
        var observed = RunDmaViews(path);
        AssertSameDmaViews(observed);
        Reject(observed with { PortRamBefore = [0x07, 0x37] });
        Reject(observed with { PortRamAfter = [0x69, 0x73] });
        Reject(observed with { CpuPortAfter = [0xa5, 0xb6] });
        Reject(observed with { BasicVisible = 0x69 });
        Reject(observed with { UnderBasic = 0xcd });
        Reject(observed with { Ff00 = 0 });
        Reject(observed with { TriggerCount = 1 });

        static void Reject(MemoryObservation wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertSameDmaViews(wrong));
    }

    /// <summary>2026-11-26, TEST-REU1764-ADDRESS-001 ac-host-map. Bind the same assertions to each mapped VIC-II version.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void C64_DMA_memory_view_matches_mock_proven_banking_and_port_behavior(bool newVic)
    {
        var path = new C64DmaView(newVic);
        AssertSameDmaViews(RunDmaViews(path));
        path.TestCpuTriggerStillOnBus();
    }

    /// <summary>Minimal host DMA surface observed by the provider-independent scenario.</summary>
    private interface IDmaView
    {
        byte ReadDma(ushort address);
        void WriteDma(ushort address, byte value);
        byte PortDirection { get; }
        byte PortData { get; }
        int TriggerCount { get; }
        byte PhysicalRam(ushort address);
    }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-host-map. Exercise read and write effects on each side of the decode.</summary>
    private static MemoryObservation RunDmaViews(IDmaView path)
    {
        byte[] before = [path.ReadDma(0), path.ReadDma(1)];
        byte[] beforePort = [path.PortDirection, path.PortData];
        path.WriteDma(0, 0xa5);
        path.WriteDma(1, 0xb6);
        var basic = path.ReadDma(0xa123);
        path.WriteDma(0xa123, 0x47);
        path.WriteDma(0xff00, 0xf1);
        return new(before, [path.PhysicalRam(0), path.PhysicalRam(1)], beforePort,
            [path.PortDirection, path.PortData], basic, path.PhysicalRam(0xa123),
            path.PhysicalRam(0xff00), path.TriggerCount);
    }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-host-map. Shared expectations from pinned c64memsc.c:542-564.</summary>
    private static void AssertSameDmaViews(MemoryObservation observed)
    {
        Assert.Equal(new byte[] { 0x69, 0x73 }, observed.PortRamBefore);
        Assert.Equal(new byte[] { 0xa5, 0xb6 }, observed.PortRamAfter);
        Assert.Equal(new byte[] { 0x07, 0x37 }, observed.CpuPortBefore);
        Assert.Equal(observed.CpuPortBefore, observed.CpuPortAfter);
        Assert.Equal(0xcd, observed.BasicVisible);
        Assert.Equal(0x47, observed.UnderBasic);
        Assert.Equal(0xf1, observed.Ff00);
        Assert.Equal(0, observed.TriggerCount);
    }

    /// <summary>Independent mapped-memory script with the 6510 port values held separately.</summary>
    private sealed class ScriptedDmaView : IDmaView
    {
        private readonly Dictionary<ushort, byte> _data = new()
        {
            [0] = 105,
            [1] = 115,
            [41251] = 105,
            [65280] = 0
        };

        public byte ReadDma(ushort address) => address == 41251 ? (byte)205 : _data[address];
        public void WriteDma(ushort address, byte value) => _data[address] = value;
        public byte PortDirection => 7;
        public byte PortData => 55;
        public int TriggerCount => 0;
        public byte PhysicalRam(ushort address) => _data[address];
    }

    /// <summary>2026-11-26, TEST-REU1764-ADDRESS-001 ac-host-map. Bind the checks to the real memory and CPU bus modifier.</summary>
    private sealed class C64DmaView : IDmaView
    {
        private readonly BasicBus _bus;
        private readonly Mos906114 _pla;
        private readonly C64MemoryMap _memory;

        public C64DmaView(bool newVic)
        {
            var profile = newVic ? C64MachineProfiles.C64CPal : C64MachineProfiles.C64Pal;
            _bus = ArchitectureBuilder.CreateMachineBus(profile.SystemCore, () =>
            {
                TriggerCount++;
                return false;
            });
            var irq = new InterruptLine(InterruptType.Irq);
            var vic = newVic ? new Mos8565(_bus, irq) : new Mos6569(_bus, irq);
            _pla = new Mos906114(_bus);
            _memory = new C64MemoryMap(vic, new Sid6581(_bus), new Mos6526(_bus, irq), null,
                _pla, cia2Connected: false);
            _bus.RegisterDevice(_memory);
            _bus.Write(0, 0x07);
            _bus.Write(1, 0x37);
            _memory.Span[0] = 0x69;
            _memory.Span[1] = 0x73;
            _memory.Span[0xa123] = 0x69;
            byte[] basic = new byte[0x2000];
            basic[0x123] = 0xcd;
            _memory.LoadBasicRom(basic);
        }

        public byte ReadDma(ushort address) => _memory.ReadDma(address);
        public void WriteDma(ushort address, byte value) => _memory.WriteDma(address, value);
        public byte PortDirection => _pla.DataDirection;
        public byte PortData => _pla.DataRegister;
        public int TriggerCount { get; private set; }
        public byte PhysicalRam(ushort address) => _memory.Span[address];

        public void TestCpuTriggerStillOnBus()
        {
            _bus.WriteCpu(0xff00, 0);
            Assert.Equal(1, TriggerCount);
        }
    }
}
