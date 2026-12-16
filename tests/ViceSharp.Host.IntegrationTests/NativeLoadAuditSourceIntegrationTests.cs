using Xunit;
using ViceSharp.TestHarness;

namespace ViceSharp.Host.IntegrationTests;

/// <summary>TR-VICE-ORACLE-001/ac-02/ac-04: preserve both real binding source checks that keep audit calls off native Step paths.</summary>
/// <remarks>2026-12-13: Retain original source assertions, inputs, case attributes and changelog context under separate integration ownership. No new AC or acceptance claim.</remarks>
/// <remarks>2026-12-13, TR-VICE-ORACLE-001 ac-02/ac-04: inspect the current ViceNativeXvic owner after source extraction; preserve the Step and audit assertions.</remarks>
[Trait("Category", "Integration")]
public sealed class NativeLoadAuditSourceIntegrationTests
{

    /// <summary>
    /// TR-VICE-ORACLE-001 AC2; PLAN-NATIVERESTORE-001 D2 (never from a per-cycle path).
    /// Use case: the audit must stay off the native stepping paths so deterministic output is unchanged.
    /// Acceptance: the source of each binding's instance class contains the unchanged one-line Step forwarder and
    /// no reference to the audit, while the resolver part of the same file does record.
    /// 2026-11-26, TR-VICE-ORACLE-001 ac-02. Inspect the executing checkout
    /// when the harness was built on another host.
    /// </summary>
    [Theory]
    [InlineData("ViceNative.cs", "private sealed partial class ViceNativeInstance : IViceNative")]
    [InlineData("ViceNativeXvic.cs", "private sealed class Vic20NativeInstance : IViceNative")]
    public void InstanceStepPaths_NeverReferenceTheAudit(string file, string declaration)
    {
        var sourceDirectory = TestHarnessSource.FindDirectory();
        var path = Path.GetFullPath(Path.Combine(sourceDirectory, "..", "..", "src", "ViceSharp.Core", file));
        var text = File.ReadAllText(path);
        var start = text.IndexOf(declaration, StringComparison.Ordinal);
        Assert.True(start >= 0, $"{declaration} not found in {file}");
        var body = text[start..];
        Assert.Contains("public void Step() => StepNative(_instance);", body);
        Assert.DoesNotContain("NativeLoadAudit", body);
        Assert.Contains("NativeLoadAudit.Record", text[..start]);
    }

}
