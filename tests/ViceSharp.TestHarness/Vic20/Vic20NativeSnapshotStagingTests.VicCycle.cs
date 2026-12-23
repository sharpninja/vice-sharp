using System.Globalization;
using System.Reflection;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Vic;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>
    /// 2026-12-19, TEST-VICE-001 ac-04 and TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore.
    /// Sample real CPU registers adjacent to VIC-I's tick, in its unchanged
    /// position after the CPU transfer. This is the VIC-I dispatch boundary.
    /// </summary>
    private sealed class VicCycleRegisterProbe
    {
        private readonly CheckpointPhi2Registers _before;
        private readonly CheckpointPhi2Registers _after;

        public VicCycleRegisterProbe(IMachine rig, Mos6502 cpu)
        {
            var clock = Assert.IsType<SystemClock>(rig.Clock);
            var vic = Assert.IsType<Mos6561>(rig.Devices.GetByRole(DeviceRole.VideoChip));
            var field = typeof(SystemClock).GetField("_phi2FastDevices", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("The board's PHI2 dispatch could not be observed.");
            var devices = Assert.IsType<IClockedDevice[]>(field.GetValue(clock));
            var vicIndex = Array.IndexOf(devices, vic);
            Assert.True(vicIndex > 0);
            Assert.Same(cpu, devices[vicIndex - 1]);
            _before = new(clock, cpu);
            _after = new(clock, cpu);
            IClockedDevice[] withProbes = [.. devices.AsSpan(0, vicIndex), _before, vic, _after, .. devices.AsSpan(vicIndex + 1)];
            field.SetValue(clock, withProbes);
        }

        /// <summary>Verify that each independent sample occurred at the paired native clock.</summary>
        public void Compare(string model, long clock, long gate, RegisterValues nativeBefore, RegisterValues nativeAfter)
        {
            Assert.Equal((gate, clock), ((long)_before.Count, _before.Clock));
            Assert.Equal((gate, clock), ((long)_after.Count, _after.Clock));
            if (_before.Registers != nativeBefore)
                Assert.Fail(string.Create(CultureInfo.InvariantCulture,
                    $"{model} gate {gate} clock {clock} before VIC-I: native {nativeBefore}, managed {_before.Registers}."));
            if (_after.Registers != nativeAfter)
                Assert.Fail(string.Create(CultureInfo.InvariantCulture,
                    $"{model} gate {gate} clock {clock} after VIC-I: native {nativeAfter}, managed {_after.Registers}."));
        }
    }

    /// <summary>2026-12-19, TEST-VICE-001 ac-04. Read the CPU state recorded immediately after native vic_cycle returns.</summary>
    private static RegisterValues ReadNativePostVicSample(TextReader reader, long clock)
    {
        const string prefix = "XVIC_PRE,*__wrap_vic_cycle+9,";
        string? row;
        do
        {
            row = reader.ReadLine();
            Assert.NotNull(row);
        }
        while (!row.StartsWith(prefix, StringComparison.Ordinal));
        var fields = row.Split(',');
        Assert.Equal(13, fields.Length);
        Assert.Equal(clock, long.Parse(fields[2], CultureInfo.InvariantCulture));
        var status = DecodeNativeStatus(fields[8], fields[9], fields[10]);
        return new(ParseField(fields[3]), ParseField(fields[4]), ParseField(fields[5]), ParseField(fields[6]),
            ParseField(fields[7]), status);
    }

    /// <summary>2026-12-19, TEST-VICE-001 ac-04. Authenticate the independently captured post-VIC trace.</summary>
    private static StreamReader OpenVerifiedVicCycleTrace(string model, bool boot)
    {
        var setting = boot ? "VICESHARP_VIC20_BOOT_POST_VIC_DIRECTORY" : "VICESHARP_VIC20_RESTORE_POST_VIC_DIRECTORY";
        var root = Environment.GetEnvironmentVariable(setting);
        Assert.False(string.IsNullOrEmpty(root), $"Set {setting} for the independently captured post-VIC trace.");
        var expectedHash = (model, boot) switch
        {
            ("vic20", false) => "BCA496867C72DC92C872C9E233802A149D3048A50B337E2B68257A401E7B735A",
            ("vic20ntsc", false) => "51084DE7693B449A09D0A90A67E457FBDAC36FE3CE032F491BC0648226E49EEA",
            ("vic20", true) => "ED4E6B9E00144A4DF7E32C949C82153D7A97FBC6F8217839B5DF251D41ABCF97",
            ("vic20ntsc", true) => "BF259470BAC0B60F46ABDE97EDA18B665EAD55381ED10B8B0F05F9EDD028341B",
            _ => throw new ArgumentOutOfRangeException(nameof(model), model, "No pinned VIC-I cycle trace for this model.")
        };
        return OpenHashedTrace(Path.Combine(root, $"{model}.gdb.log"), expectedHash);
    }
}
