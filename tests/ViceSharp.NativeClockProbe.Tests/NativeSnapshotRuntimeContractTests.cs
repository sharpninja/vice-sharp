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

    /// <summary>
    /// 2026-11-28, TEST-SNP-002/ac-native-snapshot-log-channel.
    /// Prove the pipe assertions reject standalone and interleaved VICE log output.
    /// </summary>
    [Fact]
    public void Runtime_mock_rejects_native_log_in_host_record_stream()
    {
        const string host = "VSF_RUNTIME,read,C64SC,0,0\nVSF_READY,SID,153,663552,153\n";
        string diagnostics = $"Error - {TapeDiagnostic}\n";
        AssertOutputChannels(host, diagnostics);
        Reject(diagnostics + host, diagnostics);
        Reject("Error - T" + host, diagnostics);
        Reject(host.TrimEnd('\n'), diagnostics);
        Reject(host, string.Empty);

        static void Reject(string stdout, string stderr) =>
            Assert.ThrowsAny<XunitException>(() => AssertOutputChannels(stdout, stderr));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
    /// The export contract detects omitted fetch latches, reordered CIA
    /// pipelines, a restarted SID decay count, and corrupt backing arrays.
    /// </summary>
    [Fact]
    public void Runtime_mock_rejects_incomplete_or_wrong_Ready_device_latches()
    {
        var script = new ReadyDeviceObservation(
            "225,3,1,0,0,4,40,0,0,255,880,840,6,154,27,0",
            "109163946,2147,4392,4392,4392", "153,663552,153",
            "4BA8E561539FC86B94F250EB27985572653276FAC31581E15C8FDF08DD83E8B4",
            "7EA876D646AE9AC0DC26B5DADE35C8CA70498AAEF0464DB2247D0AFBE823D62D",
            "9B9C4AC554078716A5E6A7BC3B1C82726F4987785B6AD7FF02464BA369B230B1");
        AssertReadyDevices(script);
        Reject(script with { VicTiming = "225,3,1,0,0,0,40,0,0,255,880,840,6,154,27,0" });
        Reject(script with { CiaTimerPipelines = "109163946,4392,2147,4392,4392" });
        Reject(script with { SidBus = "153,663551,153" });
        Reject(script with { SidBus = "0,663552,0" });
        Reject(script with { SidBus = "153,663552,0" });
        Reject(script with { ColorRamSha256 = "" });
        Reject(script with { VideoBufferSha256 = script.ColorBufferSha256 });
        Reject(script with { ColorBufferSha256 = script.VideoBufferSha256 });

        static void Reject(ReadyDeviceObservation wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertReadyDevices(wrong));
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-native-snapshot-redirected-stdout.
    /// Reject a logger-process crash, a lost native state boundary, and a
    /// second overlapping acquisition of the same native library.
    /// </summary>
    [Theory]
    [InlineData("C64SC", "109163946,22377,194,2,0,250,160")]
    [InlineData("VIC20", "100002,64954,0,9,0,253,38")]
    public void Runtime_mock_rejects_crash_wrong_cpu_state_and_overlap(string machine, string cpu)
    {
        var recorded = new RuntimeObservation(0,
            [
                $"VSF_RUNTIME,acquire,{machine},0",
                $"VSF_RUNTIME,busy,{machine},1",
                $"VSF_RUNTIME,read,{machine},0,0",
                $"VSF_RUNTIME,cpu,{machine},{cpu}",
                $"VSF_RUNTIME,write,{machine},0",
                $"VSF_RUNTIME,reacquire,{machine},0"
            ]);
        AssertRuntime(machine, recorded);
        Reject(recorded with { ExitCode = 139 });
        Reject(recorded with { RuntimeRecords = recorded.RuntimeRecords[..^1] });
        var busy = (string[])recorded.RuntimeRecords.Clone();
        busy[1] = $"VSF_RUNTIME,busy,{machine},0";
        Reject(recorded with { RuntimeRecords = busy });
        var wrongCpu = (string[])recorded.RuntimeRecords.Clone();
        wrongCpu[3] += "0";
        Reject(recorded with { RuntimeRecords = wrongCpu });
        var failedRead = (string[])recorded.RuntimeRecords.Clone();
        failedRead[2] = $"VSF_RUNTIME,read,{machine},-1,9";
        Reject(recorded with { RuntimeRecords = failedRead });

        void Reject(RuntimeObservation wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertRuntime(machine, wrong));
    }
}
