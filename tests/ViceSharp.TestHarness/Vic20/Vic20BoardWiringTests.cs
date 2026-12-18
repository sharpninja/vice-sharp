namespace ViceSharp.TestHarness.Vic20;

using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Vic;
using ViceSharp.Core;
using ViceSharp.Core.Vic20;
using ViceSharp.Host.Runtime;
using Xunit;

/// <summary>
/// Board wiring and open-bus rules from VICE (vic20via1/2, colorram_read, idle IEC).
/// Drives shipped ArchitectureBuilder machines, not mocks of the units under test.
/// </summary>
public sealed class Vic20BoardWiringTests
{
    /// <summary>2026-11-28, FR-VIC20-001 ac-vici-via1-pa5-pen-schedule. Drive stock output, input and no-handshake paths.</summary>
    [Theory]
    [InlineData("vic20", 0x9111)]
    [InlineData("vic20", 0x911f)]
    [InlineData("vic20ntsc", 0x9111)]
    [InlineData("vic20ntsc", 0x911f)]
    public void Via1_pa5_schedules_light_pen_and_fire_only_changes_input(string profile, ushort port)
    {
        var machine = MachineTestFactory.CreateVic20Machine(profile);
        var keyboard = Assert.Single(machine.Devices.GetAll<Vic20KeyboardMatrix>());
        var vic = Assert.IsType<Mos6561>(machine.Devices.GetByRole(DeviceRole.VideoChip));
        var start = (vic.Peek(0x9006), vic.Peek(0x9007));

        machine.Bus.Write(port, 0xdf); // PA5 still an input.
        keyboard.JoystickMask = 0x10;
        Assert.Equal(0, machine.Bus.Peek(0x9111) & 0x20);
        machine.Clock.Step();
        Assert.Equal(start, (vic.Peek(0x9006), vic.Peek(0x9007)));
        keyboard.JoystickMask = 0;

        machine.Bus.Write(0x9113, 0x20); // DDRA now drives PA5 low.
        machine.Bus.Write(port, 0xff); // Released, but the scheduled pulse still fires.
        Assert.Equal(start, (vic.Peek(0x9006), vic.Peek(0x9007)));
        var expectedX = (byte)((2 * ((vic.CycleInLine + 2) % vic.CyclesPerLine) + 1) | 1);
        machine.Clock.Step();
        Assert.Equal((expectedX, (byte)0), (vic.Peek(0x9006), vic.Peek(0x9007)));
        machine.Bus.Write(port, 0xdf);
        machine.Clock.Step();
        Assert.Equal((expectedX, (byte)0), (vic.Peek(0x9006), vic.Peek(0x9007)));
    }

    [Fact]
    public void DualVia_BasesAndInterruptRoles_MatchViceBoard()
    {
        var machine = MachineTestFactory.CreateVic20Machine("vic20");
        var vias = machine.Devices.GetAll<Via6522>().OrderBy(v => v.BaseAddress).ToArray();
        Assert.Equal(2, vias.Length);
        Assert.Equal(0x9110, vias[0].BaseAddress);
        Assert.Equal(0x9120, vias[1].BaseAddress);

        // VIA1 NMI, VIA2 IRQ: roles on registry
        Assert.Same(vias[0], machine.Devices.GetByRole(DeviceRole.Via1));
        Assert.Same(vias[1], machine.Devices.GetByRole(DeviceRole.Via2));
        Assert.Equal("VIA1", vias[0].Name);
        Assert.Equal("VIA2", vias[1].Name);
    }

    [Fact]
    public void Via1_IdlePortA_IsViceIec7E()
    {
        var machine = MachineTestFactory.CreateVic20Machine("vic20");
        machine.Reset();
        Assert.Equal(Vic20IecPort.IdlePortAInput, machine.Bus.Peek(0x911F));
        Assert.Equal(0x7E, Vic20IecPort.IdlePortAInput);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-true-drive-iec. Observe bus levels
    /// before the VIA publishes an output and supply new input at synchronization.
    /// </summary>
    [Fact]
    public void True_drive_iec_synchronizes_guest_access_and_preserves_diagnostic_peek()
    {
        var cpuBus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var via1 = new Via6522(cpuBus, irq) { BaseAddress = 0x9110, Size = 16 };
        var via2 = new Via6522(cpuBus, irq) { BaseAddress = 0x9120, Size = 16 };
        Vic20IecPort.AttachIdleVia1PortA(via1);
        var serial = new Vic20SerialPort(new Mos6502(cpuBus), cpuBus, new IecDrive(8), new IecDrive(9));
        var bus = IecInterSystemBus.Create();
        var host = bus.AttachEndpoint("host");
        var disk = bus.AttachEndpoint("disk");
        var sampled = new List<(bool Clock, bool Data, bool Attention)>();
        serial.ConnectTrueDrive(via1, via2, host, 8, () =>
        {
            sampled.Add((bus.ReadLine(IecInterSystemBus.Clk), bus.ReadLine(IecInterSystemBus.Data),
                bus.ReadLine(IecInterSystemBus.Atn)));
            if (sampled.Count == 1)
                disk.Pull(IecInterSystemBus.Data, low: true);
        });
        Assert.Equal(0x7E, via1.Peek(0x911F));
        Assert.Empty(sampled);
        Assert.Equal(0x7C, via1.Read(0x911F));
        Assert.Equal((false, true, true), Assert.Single(sampled));
        disk.Pull(IecInterSystemBus.Data, low: false);
        Assert.Equal(0x7E, via1.Read(0x9111));
        Assert.Equal(2, sampled.Count);

        via1.Write(0x9113, 0x80);
        via1.Write(0x9111, 0x80);
        Assert.Equal(4, sampled.Count);
        Assert.True(sampled[^1].Attention);
        Assert.False(bus.ReadLine(IecInterSystemBus.Atn));

        via2.Write(0x912C, 0xCC);
        Assert.Equal(5, sampled.Count);
        Assert.False(sampled[^1].Clock);
        Assert.True(bus.ReadLine(IecInterSystemBus.Clk));
        Assert.True(bus.ReadLine(IecInterSystemBus.Data));
        via2.Write(0x912C, 0xCC);
        Assert.Equal(5, sampled.Count);
        via2.Write(0x912C, 0xEE);
        Assert.Equal((true, true, false), sampled[^1]);
        Assert.False(bus.ReadLine(IecInterSystemBus.Clk));
        Assert.False(bus.ReadLine(IecInterSystemBus.Data));

        var driveVia = new Via6522(cpuBus, irq) { BaseAddress = 0x1800, Size = 16 };
        new C1541IecInterfaceDevice(9).ConnectVia1(driveVia, disk, bus, portBPullUps: 0x1A);
        Assert.Equal(0xBF, driveVia.Read(0x1800));
    }

    [Fact]
    public void ColorRam_ReadCombinesNibbleWithVBusHigh_AsViceColorramRead()
    {
        var machine = MachineTestFactory.CreateVic20Machine("vic20");
        var bus = Assert.IsType<BasicBus>(machine.Bus);
        // VICE colorram_store: low nibble only
        bus.Write(0x9600, 0xAB); // store 0x0B
        // Set V-bus last data high nibble (VICE vic20_v_bus_last_data)
        bus.NoteVBusData(0x90);
        var peek = bus.Peek(0x9600);
        // colorram_peek: nibble | (v_bus & 0xf0) without updating in peek path...
        // Our Peek does not update; Read does. Either way high should be from VBus.
        Assert.Equal(0x0B, peek & 0x0F);
        Assert.Equal(0x90, peek & 0xF0);
    }

    [Fact]
    public void SystemRam_UninstalledBlk_DoesNotClaimBus()
    {
        var machine = MachineTestFactory.CreateVic20Machine(
            new Architectures.Vic20.Vic20Descriptor("vic20").WithRamBlocks(Vic20RamBlocks.None));
        var ram = machine.Devices.GetAll<Vic20SystemRam>().Single();
        Assert.False(ram.HandlesAddress(0x2000));
        Assert.False(ram.HandlesAddress(0xA000));
        Assert.True(ram.HandlesAddress(0x1000)); // base main always
    }

    [Fact]
    public async Task ConsoleHost_TryGetVicIPixelAspect_UsesViceVicIFormulas()
    {
        await using var host = ConsoleHostComposition.BuildDefault();
        var result = host.StartC64Session(new ConsoleSessionOptions("vic20"));
        Assert.True(result.Success, result.Error);
        Assert.True(host.TryGetVicIPixelAspect(result.SessionId, out var aspect));
        Assert.Equal(Mos6561.GetPixelAspectRatio(ntsc: false), aspect, 5);

        // C64 must not report VIC-I aspect
        await using var host64 = ConsoleHostComposition.BuildDefault();
        var c64 = host64.StartC64Session(new ConsoleSessionOptions("c64"));
        if (c64.Success)
            Assert.False(host64.TryGetVicIPixelAspect(c64.SessionId, out _));
    }
}
