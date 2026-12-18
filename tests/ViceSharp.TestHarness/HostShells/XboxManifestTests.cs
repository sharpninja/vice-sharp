namespace ViceSharp.TestHarness.HostShells;

using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

/// <summary>
/// PLAN-XBOXUWP slice S31 (IMPL-XBOXUWP-031): the UWP-on-Xbox-console head ships a
/// valid Package.appxmanifest, guarded so it applies ONLY to the real UWP build
/// (ViceSharpXboxUwp==true) while the workload-free net10.0 fallback ignores it.
///
/// FR: FR-XBOXPKG-003. TR: TR-XBOXPKG-002. Use case: the MSIX for the Dev-Mode
/// Xbox console must carry a schema-valid manifest that targets the Xbox device
/// family, declares an x64 identity whose Publisher matches the S0 self-signed
/// dev cert (CN=ViceSharpDev per docs/xbox/on-console-setup-runbook.md), and
/// declares the general internetClient capability the operator's chosen HTTPS
/// ROM-download path (FR-XROM-002) requires. The fallback build must not try to
/// process the manifest so the whole solution keeps building without the UWP
/// workload.
///
/// Acceptance (TEST-XBOXPKG-003), all validated off-console by raw file read:
///   - src/ViceSharp.Xbox/Package.appxmanifest exists and parses as valid XML.
///   - It declares TargetDeviceFamily Name="Windows.Xbox" with
///     MinVersion 10.0.19041.0 and MaxVersionTested 10.0.26100.0.
///   - Identity ProcessorArchitecture == "x64".
///   - It declares the internetClient capability.
///   - The csproj includes Package.appxmanifest ONLY inside an ItemGroup guarded
///     by the ViceSharpXboxUwp==true condition (the fallback TFM ignores it).
///
/// RED before S31 lands: the manifest does not exist, so XDocument.Load throws
/// and the csproj carries no AppxManifest include.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical requirement context: FR-XBOXPKG-003, FR-XROM-002, TEST-XBOXPKG-003. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion. Current effective canonical context: FR-XBOXPKG-003/ac-01, TEST-XBOXPKG-003. Scope: Manifest target-family/x64/capability assertions relate to the current package criterion. Csproj_IncludesManifest_OnlyUnderUwpCondition is build metadata infrastructure with no product AC; asset existence is supporting package consistency, not console registration/runtime proof. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public sealed class XboxManifestTests
{
    /// <summary>Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion. Current effective canonical context: FR-XBOXPKG-003/ac-01, TEST-XBOXPKG-003. Scope: Manifest target-family/x64/capability assertions relate to the current package criterion. Csproj_IncludesManifest_OnlyUnderUwpCondition is build metadata infrastructure with no product AC; asset existence is supporting package consistency, not console registration/runtime proof. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    [Trait("Category", "Xbox")]
    public void Manifest_Exists_AndParsesAsValidXml()
    {
        Assert.True(
            File.Exists(ManifestPath),
            $"Expected the UWP head manifest at '{ManifestPath}'.");

        // Must not throw: XDocument.Load enforces well-formed XML.
        var document = XDocument.Load(ManifestPath);
        Assert.NotNull(document.Root);
        Assert.Equal("Package", document.Root!.Name.LocalName);
    }

    /// <summary>Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion. Current effective canonical context: FR-XBOXPKG-003/ac-01, TEST-XBOXPKG-003. Scope: Manifest target-family/x64/capability assertions relate to the current package criterion. Csproj_IncludesManifest_OnlyUnderUwpCondition is build metadata infrastructure with no product AC; asset existence is supporting package consistency, not console registration/runtime proof. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    [Trait("Category", "Xbox")]
    public void Manifest_TargetsXboxDeviceFamily_WithPinnedVersions()
    {
        var document = XDocument.Load(ManifestPath);

        var xbox = Elements(document, "TargetDeviceFamily")
            .FirstOrDefault(e =>
                string.Equals(
                    (string?)e.Attribute("Name"),
                    "Windows.Xbox",
                    StringComparison.Ordinal));

        Assert.True(
            xbox is not null,
            "Expected a TargetDeviceFamily Name=\"Windows.Xbox\" element.");

        Assert.Equal("10.0.19041.0", (string?)xbox!.Attribute("MinVersion"));
        Assert.Equal("10.0.26100.0", (string?)xbox.Attribute("MaxVersionTested"));
    }

    /// <summary>Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion. Current effective canonical context: FR-XBOXPKG-003/ac-01, TEST-XBOXPKG-003. Scope: Manifest target-family/x64/capability assertions relate to the current package criterion. Csproj_IncludesManifest_OnlyUnderUwpCondition is build metadata infrastructure with no product AC; asset existence is supporting package consistency, not console registration/runtime proof. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    [Trait("Category", "Xbox")]
    public void Manifest_Identity_IsX64_WithDevCertPublisher()
    {
        var document = XDocument.Load(ManifestPath);

        var identity = Elements(document, "Identity").FirstOrDefault();
        Assert.True(identity is not null, "Expected an Identity element.");

        Assert.Equal("x64", (string?)identity!.Attribute("ProcessorArchitecture"));

        // Publisher must match the S0 self-signed dev cert subject so the
        // sideloaded MSIX validates (docs/xbox/on-console-setup-runbook.md).
        Assert.Equal("CN=ViceSharpDev", (string?)identity.Attribute("Publisher"));
    }

    /// <summary>Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion. Current effective canonical context: FR-XBOXPKG-003/ac-01, TEST-XBOXPKG-003. Scope: Manifest target-family/x64/capability assertions relate to the current package criterion. Csproj_IncludesManifest_OnlyUnderUwpCondition is build metadata infrastructure with no product AC; asset existence is supporting package consistency, not console registration/runtime proof. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    [Trait("Category", "Xbox")]
    public void Manifest_DeclaresInternetClientCapability()
    {
        var document = XDocument.Load(ManifestPath);

        var declaresInternetClient = Elements(document, "Capability")
            .Any(e =>
                string.Equals(
                    (string?)e.Attribute("Name"),
                    "internetClient",
                    StringComparison.Ordinal));

        Assert.True(
            declaresInternetClient,
            "Expected a Capability Name=\"internetClient\" (needed for the chosen HTTPS ROM download).");
    }

    /// <summary>Preserves the original Csproj_IncludesManifest_OnlyUnderUwpCondition test or fixture sequence.</summary>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical requirement context: FR-XBOXPKG-003, FR-XROM-002, TEST-XBOXPKG-003. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Verify the existing conditional csproj manifest inclusion as project/build metadata. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: This is infrastructure under the no-build/test-product-AC policy, not a product packaging/runtime acceptance result. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    /// <remarks>2026-12-12, MEMORY-BESTPRACTICE-100 sections 1 and 12: Restore the original configured regex timeout while retaining existing enclosing requirement context, patterns, captures and assertions. Exact member or field compatibility annotation only; no new build-tool AC or acceptance claim.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "MA0009:Add regex evaluation timeout", Justification = "Csproj_IncludesManifest_OnlyUnderUwpCondition: Preserve the original runtime Regex overload and its configured BCL default timeout; replacing it with an infinite timeout changes existing behavior.")]
    [Fact]
    [Trait("Category", "Xbox")]
    public void Csproj_IncludesManifest_OnlyUnderUwpCondition()
    {
        var csproj = File.ReadAllText(CsprojPath);

        Assert.Contains("Package.appxmanifest", csproj);

        // Every ItemGroup that mentions Package.appxmanifest MUST be guarded by
        // the ViceSharpXboxUwp==true condition, so the workload-free net10.0
        // fallback never tries to process the manifest.
        var itemGroups = Regex.Matches(
            csproj,
            "<ItemGroup\\b[^>]*>.*?</ItemGroup>",
            RegexOptions.Singleline);

        var manifestGroups = itemGroups
            .Where(m => m.Value.Contains("Package.appxmanifest", StringComparison.Ordinal))
            .ToList();

        Assert.True(
            manifestGroups.Count > 0,
            "Expected an ItemGroup that includes Package.appxmanifest.");

        foreach (var group in manifestGroups)
        {
            Assert.True(
                group.Value.Contains("'$(ViceSharpXboxUwp)'=='true'", StringComparison.Ordinal),
                "Expected the Package.appxmanifest ItemGroup to be guarded by the ViceSharpXboxUwp==true condition.");
        }
    }

    /// <summary>Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check the Xbox package XML family, architecture, capability, asset references and conditional manifest project inclusion. Current effective canonical context: FR-XBOXPKG-003/ac-01, TEST-XBOXPKG-003. Scope: Manifest target-family/x64/capability assertions relate to the current package criterion. Csproj_IncludesManifest_OnlyUnderUwpCondition is build metadata infrastructure with no product AC; asset existence is supporting package consistency, not console registration/runtime proof. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    [Trait("Category", "Xbox")]
    public void Manifest_ReferencedVisualAssets_ExistOnDisk()
    {
        var document = XDocument.Load(ManifestPath);
        var headDir = Path.GetDirectoryName(ManifestPath)!;

        // Collect every manifest reference to a visual asset: the <Logo> element text plus any
        // attribute value ending in .png (Square150x150Logo / Square44x44Logo / Wide310x150Logo /
        // SplashScreen Image). MSIX registration fails (DEP0700 / 0x80073CF6) if any is missing
        // from the package, so each referenced file MUST exist on disk under the head.
        var references = document.Descendants()
            .Where(e => string.Equals(e.Name.LocalName, "Logo", StringComparison.Ordinal))
            .Select(e => e.Value)
            .Concat(document.Descendants()
                .Attributes()
                .Select(a => a.Value)
                .Where(v => v.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
            .Select(r => r.Trim())
            .Where(r => r.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        Assert.NotEmpty(references);

        foreach (var reference in references)
        {
            var path = Path.Combine(headDir, reference.Replace('\\', Path.DirectorySeparatorChar));
            Assert.True(
                File.Exists(path),
                $"Manifest references visual asset '{reference}' but '{path}' does not exist; "
                    + "MSIX registration would fail with DEP0700 / 0x80073CF6.");
        }
    }

    private static System.Collections.Generic.IEnumerable<XElement> Elements(
        XDocument document,
        string localName)
        => document.Descendants()
            .Where(e => string.Equals(e.Name.LocalName, localName, StringComparison.Ordinal));

    private static string ManifestPath => Path.Combine(
        RepoRoot,
        "src",
        "ViceSharp.Xbox",
        "Package.appxmanifest");

    private static string CsprojPath => Path.Combine(
        RepoRoot,
        "src",
        "ViceSharp.Xbox",
        "ViceSharp.Xbox.csproj");

    private static string RepoRoot
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ViceSharp.slnx")))
                directory = directory.Parent;

            if (directory is null)
                throw new InvalidOperationException("Could not locate repository root.");

            return directory.FullName;
        }
    }
}
