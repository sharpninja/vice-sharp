using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, FR-REU1764-REGISTERS-001 ac-io2, ac-reset and ac-latches.
/// Tests the REC's IO2 selection and reset-visible register contents against
/// pinned reu.c:269, 602, 868, 927, 980 and 1034.
/// </summary>
public sealed class C64Reu1764RegisterTests
{
    /// <summary>Source-derived reset values, in REC offset order from $00 through $0A.</summary>
    private static readonly byte[] ResetRegisters = [0x10, 0x10, 0, 0, 0, 0, 0xf8, 0xff, 0xff, 0x1f, 0x3f];

    /// <summary>Scriptable register IO used by the oracle and real adapter.</summary>
    private interface IRegisterPort
    {
        void Reset();
        bool Read(ushort address, bool peek, out byte value);
        bool Write(ushort address, byte value);
    }

    /// <summary>2026-11-26, TEST-REU1764-REGISTERS-001 ac-io2 and ac-reset. Checks reset and aliases.</summary>
    [Theory]
    [InlineData(0xdf00)]
    [InlineData(0xdf20)]
    [InlineData(0xdfe0)]
    public void Reset_and_alias_assertions_reject_open_bus_and_wrong_latches(int start)
    {
        var script = new ScriptedPort();
        script.OnReset();
        // Independent source-pinned fixture, one byte per register.
        byte[] values = [16, 16, 0, 0, 0, 0, 248, 255, 255, 31, 63];
        for (int offset = 0; offset < 32; offset++)
        {
            var value = offset < values.Length ? values[offset] : (byte)255;
            script.OnRead((ushort)(start + offset), peek: true, value);
            script.OnRead((ushort)(start + offset), peek: false, value);
        }

        var expectedReads = script.Copy();
        AssertResetAndAliases(script, (ushort)start);
        script.AssertConsumed();

        var openBus = expectedReads.Copy();
        openBus.ChangeRead(1, 0, claimed: false);
        Assert.ThrowsAny<XunitException>(() => AssertResetAndAliases(openBus, (ushort)start));

        var badMask = expectedReads.Copy();
        badMask.ChangeRead(13, 0x00);
        Assert.ThrowsAny<XunitException>(() => AssertResetAndAliases(badMask, (ushort)start));

        var badUnused = expectedReads.Copy();
        badUnused.ChangeRead(23, 0x00);
        Assert.ThrowsAny<XunitException>(() => AssertResetAndAliases(badUnused, (ushort)start));
    }

    /// <summary>2026-11-26, TEST-REU1764-REGISTERS-001 ac-latches. Checks writable, forced-one and read-only bits.</summary>
    [Fact]
    public void Register_store_assertions_reject_mutated_status_missing_aliases_and_bad_masks()
    {
        var script = new ScriptedPort();
        script.OnReset();
        script.OnWrite(0xdfe0, 0xff);
        script.OnRead(0xdf00, peek: true, 0x10);
        script.OnWrite(0xdfe1, 0x6d);
        script.OnRead(0xdf01, peek: true, 0x6d);
        script.OnWrite(0xdfe6, 0xa3);
        script.OnRead(0xdf06, peek: true, 0xfb);
        script.OnWrite(0xdfe9, 0x40);
        script.OnRead(0xdf09, peek: true, 0x5f);
        script.OnWrite(0xdfea, 0x80);
        script.OnRead(0xdf0a, peek: true, 0xbf);
        script.OnWrite(0xdf0b, 0x13);
        script.OnRead(0xdffb, peek: true, 0xff);

        var correct = script.Copy();
        AssertStores(script);
        script.AssertConsumed();

        foreach (var (step, wrong) in new (int, byte)[]
        {
            (2, 0xff), (4, 0x21), (6, 0x03), (8, 0x40), (10, 0x80), (12, 0x13)
        })
        {
            var incorrect = correct.Copy();
            incorrect.ChangeRead(step, wrong);
            Assert.ThrowsAny<XunitException>(() => AssertStores(incorrect));
        }
    }

    /// <summary>2026-11-26, TEST-REU1764-REGISTERS-001 ac-reset and ac-latches. Bind the proven reset and store assertions to the REC register file.</summary>
    [Fact]
    public void Rec_register_file_matches_mock_proven_reset_and_store_values()
    {
        var port = new RegisterFilePort();
        AssertResetAndAliases(port, 0xdf00);
        AssertResetAndAliases(port, 0xdf20);
        AssertResetAndAliases(port, 0xdfe0);
        AssertStores(port);
    }

    /// <summary>
    /// 2026-11-26, TEST-REU1764-REGISTERS-001 ac-io2 and ac-latches.
    /// Supply a decoded address in register-file unit tests. Machine IO2 and
    /// the active-device read and write side effects are tested at the device boundary.
    /// </summary>
    private sealed class RegisterFilePort : IRegisterPort
    {
        private readonly Reu1764RegisterFile _registers = new();

        public void Reset() => _registers.Reset();

        public bool Read(ushort address, bool peek, out byte value)
        {
            value = _registers.Peek(address & 0x1f);
            return true;
        }

        public bool Write(ushort address, byte value)
        {
            _registers.Store(address & 0x1f, value);
            return true;
        }
    }

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-reset and ac-io2. Shared reset/alias assertions.</summary>
    private static void AssertResetAndAliases(IRegisterPort port, ushort start)
    {
        port.Reset();
        for (int offset = 0; offset < 32; offset++)
        {
            var expected = offset < ResetRegisters.Length ? ResetRegisters[offset] : (byte)0xff;
            AssertRegister(port, (ushort)(start + offset), expected, peek: true);
            AssertRegister(port, (ushort)(start + offset), expected, peek: false);
        }
    }

    /// <summary>2026-11-26, FR-REU1764-REGISTERS-001 ac-latches. Shared forced-one and read-only register assertions.</summary>
    private static void AssertStores(IRegisterPort port)
    {
        port.Reset();
        Assert.True(port.Write(0xdfe0, 0xff));
        AssertRegister(port, 0xdf00, 0x10, peek: true);
        Assert.True(port.Write(0xdfe1, 0x6d));
        AssertRegister(port, 0xdf01, 0x6d, peek: true);
        Assert.True(port.Write(0xdfe6, 0xa3));
        AssertRegister(port, 0xdf06, 0xfb, peek: true);
        Assert.True(port.Write(0xdfe9, 0x40));
        AssertRegister(port, 0xdf09, 0x5f, peek: true);
        Assert.True(port.Write(0xdfea, 0x80));
        AssertRegister(port, 0xdf0a, 0xbf, peek: true);
        Assert.True(port.Write(0xdf0b, 0x13));
        AssertRegister(port, 0xdffb, 0xff, peek: true);
    }

    /// <summary>Checks the driven byte separately from whether the device is selected.</summary>
    private static void AssertRegister(IRegisterPort port, ushort register, byte expected, bool peek)
    {
        Assert.True(port.Read(register, peek, out var actual), $"REC did not drive IO2 at ${register:X4}.");
        Assert.Equal(expected, actual);
    }

    /// <summary>Independent fixed IO script. Its ordered operations are also checked.</summary>
    private sealed class ScriptedPort : IRegisterPort
    {
        private readonly List<Step> _steps = [];
        private int _cursor;
        private readonly record struct Step(char Operation, ushort Address, bool Peek, byte Byte, bool Claimed);

        public void OnReset() => _steps.Add(new('X', 0, false, 0, true));
        public void OnRead(ushort address, bool peek, byte value) => _steps.Add(new('R', address, peek, value, true));
        public void OnWrite(ushort address, byte value) => _steps.Add(new('W', address, false, value, true));

        public void Reset() => Assert.Equal('X', _steps[_cursor++].Operation);

        public bool Read(ushort address, bool peek, out byte value)
        {
            var step = _steps[_cursor++];
            Assert.Equal(('R', address, peek), (step.Operation, step.Address, step.Peek));
            value = step.Byte;
            return step.Claimed;
        }

        public bool Write(ushort address, byte value)
        {
            var step = _steps[_cursor++];
            Assert.Equal(('W', address, value), (step.Operation, step.Address, step.Byte));
            return step.Claimed;
        }

        public ScriptedPort Copy()
        {
            var copy = new ScriptedPort();
            copy._steps.AddRange(_steps);
            return copy;
        }

        public void ChangeRead(int index, byte value, bool claimed = true)
        {
            Assert.Equal('R', _steps[index].Operation);
            _steps[index] = _steps[index] with { Byte = value, Claimed = claimed };
        }

        public void AssertConsumed() => Assert.Equal(_steps.Count, _cursor);
    }
}
