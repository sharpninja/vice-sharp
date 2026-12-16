using System.Security.Cryptography;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01, ac-03, and ac-native-snapshot-redirected-stdout.
/// Pin the successful in-process snapshot load, stock CPU state, and
/// native singleton behavior with stdout redirected by the parent.
/// </summary>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class NativeSnapshotRuntimeContractTests
{
    internal sealed record RuntimeObservation(int ExitCode, string[] RuntimeRecords);

    private const string TapeDiagnostic = "T64 snapshot support is not implemented";

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
    /// Independent pinned READY readout, including the physical memory backing ranges.
    /// </summary>
    private sealed record ReadyDeviceObservation(string VicTiming, string CiaTimerPipelines, string SidBus,
        string ColorRamSha256, string VideoBufferSha256, string ColorBufferSha256);

    private static readonly ReadyDeviceObservation PinnedReadyDevices = new(
        "225,3,1,0,0,4,40,0,0,255,880,840,6,154,27,0",
        "109163946,2147,4392,4392,4392", "153,663552,153",
        "4BA8E561539FC86B94F250EB27985572653276FAC31581E15C8FDF08DD83E8B4",
        "7EA876D646AE9AC0DC26B5DADE35C8CA70498AAEF0464DB2247D0AFBE823D62D",
        "9B9C4AC554078716A5E6A7BC3B1C82726F4987785B6AD7FF02464BA369B230B1");

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
    /// Compare the native load boundary with the stock debugger observations.
    /// </summary>
    private static void AssertReadyDevices(ReadyDeviceObservation actual)
    {
        Assert.Equal(PinnedReadyDevices.VicTiming, actual.VicTiming);
        Assert.Equal(PinnedReadyDevices.CiaTimerPipelines, actual.CiaTimerPipelines);
        Assert.Equal(PinnedReadyDevices.SidBus, actual.SidBus);
        Assert.Equal(PinnedReadyDevices.ColorRamSha256, actual.ColorRamSha256);
        Assert.Equal(PinnedReadyDevices.VideoBufferSha256, actual.VideoBufferSha256);
        Assert.Equal(PinnedReadyDevices.ColorBufferSha256, actual.ColorBufferSha256);
    }

    /// <summary>
    /// 2026-11-28, TEST-SNP-002/ac-native-snapshot-log-channel.
    /// Keep the host records complete and preserve the native error on the diagnostic stream.
    /// </summary>
    private static void AssertOutputChannels(string stdout, string stderr)
    {
        Assert.EndsWith("\n", stdout, StringComparison.Ordinal);
        Assert.All(stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries), line =>
            Assert.True(line.StartsWith("VSF_RUNTIME,", StringComparison.Ordinal)
                        || line.StartsWith("VSF_READY,", StringComparison.Ordinal),
                $"Unexpected data on the native snapshot host's record stream: {line}"));
        Assert.Contains(TapeDiagnostic, stderr, StringComparison.Ordinal);
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01/ac-03 and ac-native-snapshot-redirected-stdout.
    /// Compare the C64SC READY and VIC-20 PAL observations at the native
    /// load boundary before any restored CPU steps run.
    /// </summary>
    internal static void AssertRuntime(string machine, RuntimeObservation actual)
    {
        string cpu = machine switch
        {
            "C64SC" => "109163946,22377,194,2,0,250,160",
            "VIC20" => "100002,64954,0,9,0,253,38",
            _ => throw new ArgumentOutOfRangeException(nameof(machine))
        };
        string[] expected =
        [
            $"VSF_RUNTIME,acquire,{machine},0",
            $"VSF_RUNTIME,busy,{machine},1",
            $"VSF_RUNTIME,read,{machine},0,0",
            $"VSF_RUNTIME,cpu,{machine},{cpu}",
            $"VSF_RUNTIME,write,{machine},0",
            $"VSF_RUNTIME,reacquire,{machine},0"
        ];
        Assert.Equal(0, actual.ExitCode);
        Assert.Equal(expected, actual.RuntimeRecords);
    }
}
