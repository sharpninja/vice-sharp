using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// Convention ratchet: every xUnit test class that drives the native VICE
/// bridge (reSID/x64sc oracle) must join the <c>NativeVice</c> collection so
/// xUnit serializes it. Native VICE is a process-global, non-reentrant shim;
/// two native test classes running in parallel corrupt each other's oracle
/// state. The assembly currently disables all parallelization, but that is a
/// blunt safety net: this convention makes the requirement explicit and
/// survives any future re-enable of parallel collections.
///
/// Exemptions are structural, not a filename allow-list:
///   - non-test-class native users (shared helpers like LockstepValidator, the
///     ViceMachineValidationFixture) carry no test-method attribute, so the
///     "is a test class" gate skips them;
///   - files whose only ViceFact/ViceTheory occurrences are inside doc comments
///     or regex string literals (XmlDocsConventionTests) are not matched,
///     because the native-attribute probe only accepts a real attribute at the
///     start of a line.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-VICE-ORACLE-001/ac-02. This source maintenance does not authorize acceptance.</para></remarks>
/// <remarks>2026-12-13, MEMORY-BESTPRACTICE-100 section 4: retain the original repository source convention in separate integration ownership, with its original assertions and configured regex policy.</remarks>
[global::Xunit.Trait("Category", "Integration")]
public sealed class NativeCollectionConventionTests
{
    // A real [ViceFact]/[ViceTheory] attribute at the start of a line (not a
    // doc-comment mention or a string literal).
    /// <summary>Retain the existing NativeAttribute regex policy and source checks.</summary>
    /// <remarks>2026-12-12, MEMORY-BESTPRACTICE-100 sections 1 and 12: Restore the original configured regex timeout while retaining existing enclosing requirement context, patterns, captures and assertions. Exact member or field compatibility annotation only; no new build-tool AC or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "MA0009:Add regex evaluation timeout", Justification = "NativeAttribute: Preserve the original runtime Regex overload and its configured BCL default timeout; replacing it with an infinite timeout changes existing behavior.")]
    private static readonly Regex NativeAttribute = new(
        @"^[ \t]*\[\s*(?:ViceFact|ViceTheory)(?:Attribute)?\b",
        RegexOptions.Multiline | RegexOptions.Compiled);

    // Any xUnit test-method attribute at the start of a line (proves the file is
    // an executable test class rather than a helper or fixture).
    /// <summary>Retain the existing TestMethodAttribute regex policy and source checks.</summary>
    /// <remarks>2026-12-12, MEMORY-BESTPRACTICE-100 sections 1 and 12: Restore the original configured regex timeout while retaining existing enclosing requirement context, patterns, captures and assertions. Exact member or field compatibility annotation only; no new build-tool AC or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "MA0009:Add regex evaluation timeout", Justification = "TestMethodAttribute: Preserve the original runtime Regex overload and its configured BCL default timeout; replacing it with an infinite timeout changes existing behavior.")]
    private static readonly Regex TestMethodAttribute = new(
        @"^[ \t]*\[\s*(?:Fact|Theory|ViceFact|ViceTheory)(?:Attribute)?\b",
        RegexOptions.Multiline | RegexOptions.Compiled);

    // Direct native-bridge entry points. A file that instantiates the native
    // machine any other way is out of scope for this convention.
    private static readonly string[] NativeBridgeMarkers =
    {
        "ViceNative.CreateInstance",
        "ViceNativeBridge.CreateMachine",
    };

    /// <summary>
    /// FR: FR-QA-NATIVE-COLLECTION, TR: TR-QA-NATIVE-COLLECTION-CONVENTION.
    /// Use case: continuous-integration guard that every native-bridge test
    /// class is serialized under the NativeVice collection, so a future
    /// re-enable of parallel collections cannot race the process-global oracle.
    /// Acceptance: no test class in the harness drives the native VICE bridge
    /// without declaring [Collection("NativeVice")].
    /// 2026-11-26, TR-VICE-ORACLE-001 ac-02. Use the shared test source
    /// locator so staged assemblies find the executing checkout.
    /// </summary>
    [Fact]
    public void NativeBridgeTestClasses_DeclareNativeViceCollection()
    {
        var sourceDirectory = TestHarnessSource.FindDirectory();
        var violations = new List<string>();

        foreach (var file in Directory.EnumerateFiles(sourceDirectory, "*.cs", SearchOption.AllDirectories))
        {
            var normalized = file.Replace('\\', '/');
            if (normalized.Contains("/bin/", StringComparison.Ordinal)
                || normalized.Contains("/obj/", StringComparison.Ordinal))
                continue;

            // The convention test cites the markers in its own source; skip it.
            if (Path.GetFileName(file).Equals(
                    typeof(NativeCollectionConventionTests).Name + ".cs",
                    StringComparison.OrdinalIgnoreCase))
                continue;

            var contents = File.ReadAllText(file);

            var usesNative =
                NativeAttribute.IsMatch(contents)
                || NativeBridgeMarkers.Any(m => contents.Contains(m, StringComparison.Ordinal));
            if (!usesNative)
                continue;

            if (!TestMethodAttribute.IsMatch(contents))
                continue; // helper / fixture, not an executable test class.

            if (!contents.Contains("Collection(\"NativeVice\")", StringComparison.Ordinal))
                violations.Add(Path.GetRelativePath(sourceDirectory, file).Replace('\\', '/'));
        }

        violations.Sort(StringComparer.Ordinal);
        Assert.True(
            violations.Count == 0,
            "Native-bridge test classes missing [Collection(\"NativeVice\")]:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, violations.Select(v => "  - " + v)));
    }
}
