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
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01/ac-02/ac-03 and ac-native-snapshot-redirected-stdout.
    /// 2026-11-28, FR-VSFLOCKSTEP-001 fr-vsflockstep-001-ac-1 and TEST-VSFLOCKSTEP-001
    /// test-vsflockstep-001-ac-1. Check the real load return code and normalized last error independently.
    /// 2026-11-28, TEST-SNP-002/ac-native-snapshot-log-channel. Verify VICE diagnostics only use stderr.
    /// Execute the same contract against both linked pinned runtimes in a
    /// child process with redirected output. The C host holds both leases
    /// concurrently and tests same-library overlap, read, write, and release.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public void Runtime_preserves_the_pinned_snapshot_boundary_with_redirected_output()
    {
        var evidence = RequiredPath("VICESHARP_SNAPSHOT_RUNTIME_TEST_OUTPUT");
        Directory.CreateDirectory(evidence);
        var runtime = RequiredPath("VICESHARP_PINNED_SNAPSHOT_RUNTIME_DIR");
        var ready = RequiredPath("VICESHARP_PINNED_NORMALIZED_C64_VSF");
        var vic20 = RequiredPath("VICESHARP_PINNED_VIC20_VSF");
        var c64Write = Path.Combine(evidence, "c64sc-roundtrip.vsf");
        var vic20Write = Path.Combine(evidence, "vic20-roundtrip.vsf");
        var readyDeviceBytes = Path.Combine(evidence, "c64sc-ready-device-memory.bin");
        var fixture = new CompiledCFixture("native-snapshot-runtime", ["native-snapshot-runtime-driver.c"], "-ldl");
        var result = fixture.Run(
        [
            Path.Combine(runtime, "libvice_x64.so"), Path.Combine(runtime, "libvice_xvic.so"),
            ready, vic20, c64Write, vic20Write, readyDeviceBytes
        ]);
        File.WriteAllText(Path.Combine(evidence, "native.stdout.log"), result.Output);
        File.WriteAllText(Path.Combine(evidence, "native.stderr.log"), result.Error);
        AssertOutputChannels(result.Output, result.Error);
        foreach (string machine in new[] { "C64SC", "VIC20" })
        {
            var records = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.TrimEnd('\r'))
                .Where(line => line.StartsWith("VSF_RUNTIME,", StringComparison.Ordinal)
                    && line.Contains($",{machine},", StringComparison.Ordinal))
                .ToArray();
            AssertRuntime(machine, new RuntimeObservation(result.ExitCode, records));
        }
        Assert.True(new FileInfo(c64Write).Length > 58);
        Assert.True(new FileInfo(vic20Write).Length > 58);
        byte[] memory = File.ReadAllBytes(readyDeviceBytes);
        Assert.Equal(1104, memory.Length);
        AssertReadyDevices(new ReadyDeviceObservation(
            ReadReady("VIC"), ReadReady("CIA"), ReadReady("SID"),
            Hash(memory.AsSpan(0, 1024)), Hash(memory.AsSpan(1024, 40)), Hash(memory.AsSpan(1064, 40))));

        string ReadReady(string device)
        {
            string prefix = $"VSF_READY,{device},";
            var line = Assert.Single(result.Output.Split('\n'), line => line.StartsWith(prefix, StringComparison.Ordinal));
            return line[prefix.Length..].TrimEnd('\r');
        }

        static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));

        static string RequiredPath(string variable) =>
            Environment.GetEnvironmentVariable(variable) is { Length: > 0 } path
                ? path
                : throw new InvalidOperationException($"Set {variable} for the pinned native runtime test.");
    }
}
