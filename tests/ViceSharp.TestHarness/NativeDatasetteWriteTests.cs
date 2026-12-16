using System.Collections.Immutable;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core.Wiring;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>2026-11-28, TR-LOCKSTEP-VSF-001 ac-native-tape-record-write-pin. Exercise real board pin and TAP write paths.</summary>
/// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-native-tape-record-write-pin). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class NativeDatasetteWriteTests
{
    /// <summary>
    /// TR-LOCKSTEP-VSF-001 ac-native-tape-record-write-pin.
    /// Use case: Drive the restored Datasette WRITE pin from the real board.
    /// Acceptance: Both TAP formats encode the pinned short and overflow gaps and roll back the transport.
    /// </summary>
    /// <param name="profile">The existing profile input.</param>
    /// <param name="vic20">The existing vic20 input.</param>
    /// <param name="version">The existing version input.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-native-tape-record-write-pin). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [Theory]
    [InlineData("c64", false, 0)]
    [InlineData("c64c", false, 1)]
    [InlineData("vic20", true, 0)]
    [InlineData("vic20ntsc", true, 1)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public void Record_pin_continues_with_stock_gap_encoding(string profile, bool vic20, byte version)
    {
        var board = vic20 ? MachineTestFactory.CreateVic20Machine(profile) : MachineTestFactory.CreateC64Machine(profile);
        var tape = Assert.Single(board.Devices.GetAll<Datasette>());
        var read = Assert.Single(board.Devices.GetAll<DatasetteReadBinding>());
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var original = BanachCreateWritableTapeFixture(version, vic20, profile);
        ushort direction = vic20 ? (ushort)0x9122 : (ushort)0;
        ushort output = vic20 ? (ushort)0x9120 : (ushort)1;
        byte low = vic20 ? (byte)0 : (byte)0x37;
        board.Bus.Write(direction, vic20 ? (byte)8 : (byte)0x0F);
        board.Bus.Write(output, low);

        var previous = tape.CaptureNativeRestoreRollback();
        var mounted = new C64NativeTapeContinuation(4, true, false, ulong.MaxValue, 0, 10,
            0, 0, 0, 1, 2500, ImmutableArray.Create(original), LastWriteHigh: false, ReadOnly: false);
        var port = new C64NativeTapePort(false, C64NativeTapePort.Datasette, true, 0, default);
        var apply = NativeDatasetteRestore.Prepare(mounted, port, 10, tape, read, writePinHigh: false);
        Assert.NotNull(apply);
        apply();
        Assert.False(tape.PortActive);
        Assert.True(tape.IsAttached);
        Assert.True(tape.RecordPressed);

        DriveWritePin(16, true); // Six cycles writes nothing and preserves the starting clock.
        Assert.Equal(original, tape.CopyImage());
        Assert.Equal(1, tape.PulseOffset);
        DriveWritePin(17, false);
        DriveWritePin(18, true);
        DriveWritePin(19, false);
        DriveWritePin(2065, true);

        byte[] expected = version == 0
            ? [.. original[..20], 0xAA, 1, 0]
            : [.. original[..20], 0xAA, 1, 0, 0xFF, 0x07, 0x00];
        expected[16] = (byte)(expected.Length - 20);
        Assert.Equal(expected, tape.CopyImage());
        Assert.Equal(expected.Length - 20, tape.PulseOffset);

        previous();
        Assert.True(tape.PortActive);
        Assert.False(tape.RecordPressed);
        Assert.Null(tape.CopyImage());

        void DriveWritePin(long cycle, bool high)
        {
            clock.RestoreLegacyPosition(cycle);
            board.Bus.Write(output, (byte)(low | (high ? 8 : 0)));
        }
    }

    /// <summary>2026-12-12: Preserve this contract's original ordered operations, inputs, assertions and lifetime boundaries.</summary>
    /// <param name="version">The existing version input.</param>
    /// <param name="vic20">The existing vic20 input.</param>
    /// <param name="profile">The existing profile input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (ac-native-tape-record-write-pin). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static byte[] BanachCreateWritableTapeFixture(byte version, bool vic20, string profile) {
        byte[] original = new byte[23];
        "C64-TAPE-RAW"u8.CopyTo(original);
        original[12] = version;
        original[13] = vic20 ? (byte)1 : (byte)0;
        original[14] = profile.EndsWith("ntsc", StringComparison.Ordinal) ? (byte)1 : (byte)0;
        original[15] = 0x33;
        original[16] = 3;
        original[20] = 0xAA;
        original[21] = 0xBB;
        original[22] = 0xCC;

        return original;
    }
}
