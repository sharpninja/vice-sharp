using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;
using ViceSharp.Core.Input;
using ViceSharp.Core.Snapshots;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order and
/// TEST-SNP-002/ac-native-c64-managed-restore-order. Verify the installed CIA1 input
/// and USERPORT state at the synchronous completion of each native input stage.
/// </summary>
/// <remarks>
/// Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, c64/c64-snapshot.c:132-136,
/// keyboard.c:1299-1305, joyport/joyport.c:2116-2157, joyport/joystick.c:2760-2785,
/// and userport/userport.c:1126-1168. The detached fixture scripts decoded values
/// within those contracts. The external PB0 pull probes the receiving C64 binding.
/// </remarks>
public sealed class C64NativeSnapshotInputStageTests
{
    private const long SavedClock = 203;

    private sealed record StageReadout(string Stage, string KeyboardRows, byte Port1, byte Port2,
        C64DigitalPortSelection Selectors, UserPortSelection UserPort, byte Cia1Pa, byte Cia1Pb, byte Cia2Pb);

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order and
    /// TEST-SNP-002/ac-native-c64-managed-restore-order.
    /// Use case: Compare independently scripted completion samples for both saved joystick selections.
    /// Acceptance: Accept the correct stage samples and reject callbacks with delayed or stale input state.
    /// </summary>
    /// <param name="port1Connected">Which of the two saved physical ports has a digital joystick.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Mock_input_stage_readouts_reject_delayed_or_stale_state(bool port1Connected)
    {
        var before = new StageReadout("TAPEPORT", "0000000000000000", 0, 0,
            new(!port1Connected, port1Connected), new(1, 0), 0xFE, 0xFF, 0xFE);
        var keyboard = before with { Stage = "KEYBOARD", KeyboardRows = "0400000000000000", Cia1Pb = 0xFB };
        var joy1 = keyboard with
        {
            Stage = "JOYPORT1", Port1 = port1Connected ? (byte)1 : (byte)0,
            Selectors = new(port1Connected, port1Connected), Cia1Pb = port1Connected ? (byte)0xFA : (byte)0xFB
        };
        var joy2 = joy1 with
        {
            Stage = "JOYPORT2", Port2 = port1Connected ? (byte)0 : (byte)8,
            Selectors = new(port1Connected, !port1Connected), Cia1Pa = port1Connected ? (byte)0xFE : (byte)0xF6
        };
        var user = joy2 with { Stage = "USERPORT", UserPort = new(0, 0), Cia2Pb = 0xFF };
        StageReadout[] scripted = [before, keyboard, joy1, joy2, user];

        AssertStages(port1Connected, scripted);
        for (int index = 1; index < scripted.Length; index++)
        {
            var delayed = scripted.ToArray();
            delayed[index] = scripted[index - 1] with { Stage = scripted[index].Stage };
            Reject(delayed);
        }

        Reject([before, keyboard with { KeyboardRows = before.KeyboardRows }, joy1, joy2, user]);
        Reject([before, keyboard, joy1 with { Selectors = keyboard.Selectors }, joy2, user]);
        Reject([before, keyboard, joy1, joy2 with { Selectors = joy1.Selectors }, user]);
        if (port1Connected)
        {
            Reject([before, keyboard, joy1 with { Port1 = 0 }, joy2, user]);
            Reject([before, keyboard, joy1 with { Cia1Pb = keyboard.Cia1Pb }, joy2, user]);
        }
        else
        {
            Reject([before, keyboard, joy1, joy2 with { Port2 = 0 }, user]);
            Reject([before, keyboard, joy1, joy2 with { Cia1Pa = joy1.Cia1Pa }, user]);
        }
        Reject([before, keyboard, joy1, joy2, user with { UserPort = joy2.UserPort }]);
        Reject([before, keyboard, joy1, joy2, user with { Cia2Pb = joy2.Cia2Pb }]);

        void Reject(StageReadout[] wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertStages(port1Connected, wrong));
    }

    /// <summary>
    /// 2026-12-16, TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order and
    /// TEST-SNP-002/ac-native-c64-managed-restore-order.
    /// Use case: Apply detached C64 input state on both PAL models with opposite saved joystick selectors.
    /// Acceptance: The production callback exposes the installed input state and CIA pins at each stage.
    /// </summary>
    /// <param name="model">The PAL C64 profile to restore.</param>
    /// <param name="port1Connected">Which physical port to connect in the detached saved state.</param>
    [Theory]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    public void Apply_installs_input_state_before_each_stage_callback(string model, bool port1Connected)
    {
        var profile = C64MachineProfiles.Resolve(model);
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        var board = MachineTestFactory.CreateC64Machine(new C64Descriptor(profile with
        {
            CoreDefinition = core with { UseStagedCpu = true, StartupRandomSeed = 1 }
        }));
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        var userPort = Assert.Single(board.Devices.GetAll<UserPortBinding>());
        var connector = Assert.Single(board.Devices.GetAll<C64Cia2InterfaceDevice>());
        var bus = UserPortInterSystemBus.Create();
        connector.ConnectCia2(cia2, userPort: bus.AttachEndpoint("restore-board"));
        bus.AttachEndpoint("pb0-probe").Pull(UserPortInterSystemBus.Pb0, low: true);

        memory.RestoreKeyboardRows([0, 0, 0, 0, 0, 0, 0, 0x80], restorePressed: false);
        memory.RestoreJoysticks(0x10, 0x04, new(!port1Connected, port1Connected));
        Assert.Equal("0000000000000080", Convert.ToHexString(memory.CaptureKeyboardRows(out _)));
        Assert.Equal(new C64DigitalPortSelection(!port1Connected, port1Connected),
            memory.CaptureJoysticks(out byte oldPort1, out byte oldPort2));
        Assert.Equal(((byte)0x10, (byte)0x04), (oldPort1, oldPort2));
        Assert.Equal(new UserPortSelection(1, 0), userPort.Selection);
        Assert.Equal(0xFE, cia2.Peek(0xDD01));

        List<StageReadout> observed = [];
        C64ViceSnapshotStateBridge.Apply(board, CreateDetachedState(port1Connected),
            preserveDestinationPowerContext: true, onModuleApplied: Observe);
        AssertStages(port1Connected, [.. observed]);

        void Observe(string stage)
        {
            if (stage is not ("TAPEPORT" or "KEYBOARD" or "JOYPORT1" or "JOYPORT2" or "USERPORT"))
                return;

            Assert.Equal(SavedClock, board.Clock.TotalCycles);
            var selectors = memory.CaptureJoysticks(out byte port1, out byte port2);
            observed.Add(new(stage, Convert.ToHexString(memory.CaptureKeyboardRows(out _)), port1, port2,
                selectors, userPort.Selection, cia1.Peek(0xDC00), cia1.Peek(0xDC01), cia2.Peek(0xDD01)));
        }
    }

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-native-c64-managed-restore-order. Script a held row 0,
    /// column 2 key, one digital joystick and an inactive None user port. CIA1 drives
    /// row 0 low, and the selected joystick presses a line outside the key's row or column.
    /// </summary>
    private static C64ViceSnapshotStateBridge.State CreateDetachedState(bool port1Connected)
    {
        var display = ImmutableArray.Create(new byte[40]);
        var video = new C64NativeVicContinuation(4, 17, false, false, true, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            display, display);
        var input = new C64NativeCia1Input([0x04, 0, 0, 0, 0, 0, 0, 0],
            port1Connected ? (byte)0x01 : (byte)0, port1Connected ? (byte)0 : (byte)0x08);
        var devices = new C64NativeSnapshotDevices(video, [203, 203, 203, 203],
            [0, 0, 0, 0], 0, 0, ImmutableArray.Create(new byte[1024]), Cia1Input: input);
        var cpu = new MachineState { PC = 0x8000, P = 0x24, S = 0xFD, Cycle = SavedClock };
        var pipeline = new NativeCpuPipelineState
        {
            Clk = (ulong)SavedClock, PportDir = 0x2F, PportData = 0x35, IrqClk = ulong.MaxValue, NmiClk = ulong.MaxValue
        };
        var cia1 = new NativeCiaState { PortA = 0xFE, DdrA = 0x01 };
        return new(cpu, pipeline, 4, 17, false, true, ImmutableArray.Create(new byte[64]),
            cia1, default, ImmutableArray.Create(new byte[65536]), devices,
            DigitalPorts: new(port1Connected, !port1Connected), UserPort: new(0, 0));
    }

    /// <summary>
    /// 2026-12-16, TEST-SNP-002/ac-native-c64-managed-restore-order. Check stage order and
    /// values with the same oracle for scripted results and callback observations. At TAPEPORT,
    /// reset has cleared prior keys and buttons, while receiver selectors and USERPORT persist.
    /// </summary>
    private static void AssertStages(bool port1Connected, StageReadout[] actual)
    {
        const string heldKey = "0400000000000000";
        var connectedBefore = new C64DigitalPortSelection(!port1Connected, port1Connected);
        var connectedAfterJoy1 = new C64DigitalPortSelection(port1Connected, port1Connected);
        var connectedAfterJoy2 = new C64DigitalPortSelection(port1Connected, !port1Connected);
        var activeNone = new UserPortSelection(1, 0);

        byte port1 = port1Connected ? (byte)0x01 : (byte)0;
        byte port2 = port1Connected ? (byte)0 : (byte)0x08;
        byte paAfterJoy2 = port1Connected ? (byte)0xFE : (byte)0xF6;
        byte pbAfterJoy1 = port1Connected ? (byte)0xFA : (byte)0xFB;
        StageReadout[] expected =
        [
            new("TAPEPORT", "0000000000000000", 0, 0, connectedBefore, activeNone, 0xFE, 0xFF, 0xFE),
            new("KEYBOARD", heldKey, 0, 0, connectedBefore, activeNone, 0xFE, 0xFB, 0xFE),
            new("JOYPORT1", heldKey, port1, 0, connectedAfterJoy1, activeNone, 0xFE, pbAfterJoy1, 0xFE),
            new("JOYPORT2", heldKey, port1, port2, connectedAfterJoy2, activeNone, paAfterJoy2, pbAfterJoy1, 0xFE),
            new("USERPORT", heldKey, port1, port2, connectedAfterJoy2, new(0, 0), paAfterJoy2, pbAfterJoy1, 0xFF)
        ];
        Assert.Equal(expected, actual);
    }
}
