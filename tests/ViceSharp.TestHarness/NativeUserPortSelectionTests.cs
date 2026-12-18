using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-native-userport-selection. Exercise both live user-port board bindings.</summary>
public sealed class NativeUserPortSelectionTests
{
    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Both boards preserve independent user port fields.Toggle the independent selector through the restore path and verify the physical input and output gates.</summary>
    /// Acceptance:
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public void Both_boards_preserve_independent_user_port_fields(bool vic20)
    {
        var board = vic20 ? MachineTestFactory.CreateVic20Machine() : MachineTestFactory.CreateC64Machine();
        var binding = Assert.Single(board.Devices.GetAll<UserPortBinding>());
        var bus = UserPortInterSystemBus.Create();
        var host = bus.AttachEndpoint("host");
        var peripheral = bus.AttachEndpoint("peripheral");
        if (vic20)
            binding.ConnectEndpoint(host);
        else
            Assert.Single(board.Devices.GetAll<C64Cia2InterfaceDevice>()).ConnectCia2(
                Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2)), userPort: host);

        ushort port = vic20 ? (ushort)0x9110 : (ushort)0xDD01;
        ushort direction = vic20 ? (ushort)0x9112 : (ushort)0xDD03;
        board.Bus.Write(direction, 0);
        peripheral.Pull(UserPortInterSystemBus.Pb0, low: true);
        Assert.Equal(0xFE, board.Bus.Read(port));
        var original = binding.CaptureRollback();

        var apply = binding.Prepare(new UserPortSelection(0, 0));
        apply?.Invoke();
        Assert.Equal(new(0, 0), binding.Selection);
        Assert.Equal(0xFF, board.Bus.Read(port));
        board.Bus.Write(direction, 0x02);
        board.Bus.Write(port, 0x00);
        Assert.True(bus.ReadLine(UserPortInterSystemBus.Pb1));
        Assert.Throws<ViceSnapshotCompatibilityException>(() => binding.Prepare(new UserPortSelection(1, 2)));
        Assert.Equal(new(0, 0), binding.Selection);

        board.Reset();
        Assert.Equal(new(0, 0), binding.Selection);
        Assert.Null(binding.Prepare(null));
        original();
        Assert.Equal(new(1, 0), binding.Selection);
        Assert.Equal(0xFE, board.Bus.Read(port));
        board.Bus.Write(direction, 0x02);
        board.Bus.Write(port, 0x00);
        Assert.False(bus.ReadLine(UserPortInterSystemBus.Pb1));
    }
}
