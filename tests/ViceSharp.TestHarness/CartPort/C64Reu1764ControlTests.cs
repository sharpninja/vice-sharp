using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, TEST-REU1764-BUS-001 ac-command and TEST-REU1764-IRQ-001 ac-masks/ac-ack.
/// Checks the observable controller behavior when the host explicitly grants or withholds bus access.
/// </summary>
public sealed class C64Reu1764ControlTests
{
    /// <summary>Host-facing controller controls and separately observed DMA reads.</summary>
    private interface IControllerPort
    {
        void Store(byte register, byte value);
        byte Read(byte register, bool peek = false);
        bool Trigger();
        bool Clock(bool eligible);
        bool Irq { get; }
        bool HostIrq { set; }
        IReadOnlyList<ushort> DmaReads { get; }
    }

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-command. Prove immediate and delayed acceptance before a read grant.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Control_assertions_reject_repeated_triggers_and_early_dma(bool immediate)
    {
        AssertCommandAndGrant(new ScriptedPort(immediate), immediate);
        Assert.ThrowsAny<XunitException>(() =>
            AssertCommandAndGrant(new ScriptedPort(immediate) { RepeatTrigger = true }, immediate));
        Assert.ThrowsAny<XunitException>(() =>
            AssertCommandAndGrant(new ScriptedPort(immediate) { GrantWhileIneligible = true }, immediate));
    }

    /// <summary>2026-11-26, TEST-REU1764-IRQ-001 ac-masks/ac-ack. Show pending conditions, peek purity and source isolation.</summary>
    [Fact]
    public void Irq_assertions_reject_missing_late_mask_early_ack_and_foreign_line_clear()
    {
        AssertLateMaskAndAcknowledge(new ScriptedPort(immediate: true));
        Assert.ThrowsAny<XunitException>(() =>
            AssertLateMaskAndAcknowledge(new ScriptedPort(immediate: true) { IgnoreLateMask = true }));
        Assert.ThrowsAny<XunitException>(() =>
            AssertLateMaskAndAcknowledge(new ScriptedPort(immediate: true) { AcknowledgePeek = true }));
        Assert.ThrowsAny<XunitException>(() =>
            AssertLateMaskAndAcknowledge(new ScriptedPort(immediate: true) { ClearHostIrq = true }));
    }

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-command. Bind both trigger scenarios to the hardware controller.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Controller_matches_mock_proven_command_and_grant_cases(bool immediate) =>
        AssertCommandAndGrant(new ProductionPort(), immediate);

    /// <summary>2026-11-26, TEST-REU1764-IRQ-001 ac-masks and ac-ack. Bind IRQ actions to the shared source line.</summary>
    [Fact]
    public void Controller_matches_mock_proven_external_irq_and_status_acknowledgment() =>
        AssertLateMaskAndAcknowledge(new ProductionPort());

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 and TEST-REU1764-IRQ-001. Use the real controller, memory interactions, and wired-OR IRQ line.</summary>
    private sealed class ProductionPort : IControllerPort
    {
        private readonly List<ushort> _readAddresses = [];
        private readonly InterruptLine _line = new(InterruptType.Irq);
        private readonly ForeignIrqSource _foreign;
        private readonly Reu1764Controller _reu;
        private long _clock;

        public ProductionPort()
        {
            _foreign = new(_line);
            _reu = new(new byte[256 * 1024], address =>
            {
                _readAddresses.Add(address);
                return 0xa1;
            }, (_, _) => Assert.Fail("Stash must not write the host bus."), _line, () => _clock);
            _reu.Attach();
        }

        public bool Irq => _line.IsAsserted;
        public bool HostIrq
        {
            set
            {
                if (value)
                    _line.Assert(_foreign, _clock);
                else
                    _line.Release(_foreign, _clock);
            }
        }

        public IReadOnlyList<ushort> DmaReads => _readAddresses;
        public void Store(byte register, byte value) => _reu.StoreRegister(register, value);

        public byte Read(byte register, bool peek = false)
        {
            Assert.True(_reu.TryReadRegister(register, peek, out var value));
            return value;
        }

        public bool Trigger() => _reu.TriggerFromCpuWrite();

        public bool Clock(bool eligible)
        {
            _clock++;
            return _reu.Advance(eligible);
        }
    }

    /// <summary>2026-11-26, FR-REU1764-IRQ-001 ac-ack. An independently asserted IRQ source.</summary>
    private sealed class ForeignIrqSource(InterruptLine line) : IInterruptSource
    {
        public DeviceId Id => new(0x1234);
        public DeviceId SourceId => Id;
        public string Name => "Other IRQ source";
        public IReadOnlyList<IInterruptLine> ConnectedLines { get; } = [line];
        public void Reset() => line.Release(this);
    }

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-command. Require explicit CPU trigger and first eligible grant.</summary>
    private static void AssertCommandAndGrant(IControllerPort port, bool immediate)
    {
        Assert.False(port.Trigger());
        SetSingleByteStash(port);
        var command = immediate ? (byte)0x90 : (byte)0x80;
        port.Store(0x01, command);
        Assert.Equal(command, port.Read(0x01, peek: true));
        Assert.False(port.Clock(eligible: false));
        Assert.Empty(port.DmaReads);
        if (!immediate)
            Assert.False(port.Clock(eligible: true));

        Assert.Equal(!immediate, port.Trigger());
        Assert.False(port.Trigger());
        Assert.False(port.Clock(eligible: false));
        Assert.Empty(port.DmaReads);
        Assert.True(port.Clock(eligible: true));
        Assert.Equal((ushort)0xff00, Assert.Single(port.DmaReads));
        Assert.Equal(0x10, port.Read(0x01, peek: true));
        Assert.Equal(0x50, port.Read(0x00, peek: true));
        Assert.False(port.Trigger());
        Assert.False(port.Clock(eligible: true));
    }

    /// <summary>2026-11-26, FR-REU1764-IRQ-001 ac-masks/ac-ack. Check assertion and release through visible IO2 registers.</summary>
    private static void AssertLateMaskAndAcknowledge(IControllerPort port)
    {
        SetSingleByteStash(port);
        port.Store(0x01, 0x90);
        Assert.True(port.Clock(eligible: true));
        Assert.False(port.Irq);
        Assert.Equal(0x50, port.Read(0x00, peek: true));

        port.Store(0x09, 0x40);
        Assert.False(port.Irq);
        port.Store(0x09, 0x80);
        Assert.False(port.Irq);
        port.Store(0x09, 0xc0);
        Assert.True(port.Irq);
        port.Store(0x09, 0);
        Assert.True(port.Irq);
        Assert.Equal(0xd0, port.Read(0x00, peek: true));
        Assert.True(port.Irq);
        port.HostIrq = true;
        Assert.Equal(0xd0, port.Read(0x00));
        Assert.True(port.Irq);
        Assert.Equal(0x10, port.Read(0x00, peek: true));
        port.HostIrq = false;
        Assert.False(port.Irq);
    }

    /// <summary>2026-11-26, FR-REU1764-BUS-001 ac-command. Select one host byte without depending on defaults.</summary>
    private static void SetSingleByteStash(IControllerPort port)
    {
        port.Store(0x02, 0);
        port.Store(0x03, 0xff);
        port.Store(0x07, 1);
        port.Store(0x08, 0);
    }

    /// <summary>Independent one-byte script with a separate host IRQ source.</summary>
    private sealed class ScriptedPort(bool immediate) : IControllerPort
    {
        private bool _armed;
        private bool _pending;
        private bool _irq;
        private byte _status = 16;
        private byte _command = 16;
        private readonly List<ushort> _dmaReads = [];
        public bool RepeatTrigger { get; init; }
        public bool GrantWhileIneligible { get; init; }
        public bool IgnoreLateMask { get; init; }
        public bool AcknowledgePeek { get; init; }
        public bool ClearHostIrq { get; init; }
        public bool Irq => _irq || HostIrq;
        public bool HostIrq { get; set; }
        public IReadOnlyList<ushort> DmaReads => _dmaReads;

        public void Store(byte register, byte value)
        {
            switch (register)
            {
                case 1:
                    Assert.Equal(immediate ? 144 : 128, value);
                    _command = value;
                    _armed = !immediate;
                    _pending = immediate;
                    break;
                case 9 when value == 192 && _status == 80 && !IgnoreLateMask:
                    _irq = true;
                    _status = 208;
                    break;
            }
        }

        public byte Read(byte register, bool peek = false)
        {
            if (register == 1)
                return _command;
            Assert.Equal(0, register);
            var status = _status;
            if (!peek || AcknowledgePeek)
            {
                _status = 16;
                _irq = false;
                if (ClearHostIrq)
                    HostIrq = false;
            }
            return status;
        }

        public bool Trigger()
        {
            if (!_armed)
                return RepeatTrigger && _pending;
            _pending = true;
            _armed = false;
            return true;
        }

        public bool Clock(bool eligible)
        {
            if (!_pending || (!eligible && !GrantWhileIneligible))
                return false;
            _dmaReads.Add(65280);
            _status = 80;
            _command = 16;
            _pending = false;
            return true;
        }
    }
}
