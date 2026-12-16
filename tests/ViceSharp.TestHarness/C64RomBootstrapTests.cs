namespace ViceSharp.TestHarness;

using NSubstitute;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Host.Startup;
using Xunit;

/// <summary>FR-CFG-002 / TEST-CFG-001: desktop first-run ROM acquisition and offline reuse.</summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical requirement context: FR-CFG-002, TEST-CFG-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check complete C64 ROM cache reuse, acquisition of only missing canonical BASIC/KERNAL/character ROMs, propagated failure/cancellation and rejection of a downloader that supplies no usable ROM. Current effective canonical context: FR-CFG-002/ac-6, FR-CFG-002/ac-7, FR-CFG-002/ac-8, FR-CFG-002/ac-9, TEST-CFG-001/ac-2. Scope: These bootstrap-seam cases are part of the broader startup/cache/hash/remote-host criterion, not proof of the entire desktop startup requirement. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public sealed class C64RomBootstrapTests
{
    private static readonly string[] Required =
        [C64ViceRomNames.Basic, C64ViceRomNames.KernalRev3, C64ViceRomNames.Character];

    /// <summary>FR-CFG-002 / TEST-CFG-001. Use case: Fresh install. Acceptance: All three canonical ROMs are acquired.</summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical requirement context: FR-CFG-002, TEST-CFG-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check complete C64 ROM cache reuse, acquisition of only missing canonical BASIC/KERNAL/character ROMs, propagated failure/cancellation and rejection of a downloader that supplies no usable ROM. Current effective canonical context: FR-CFG-002/ac-6, FR-CFG-002/ac-7, TEST-CFG-001/ac-2. Scope: These bootstrap-seam cases are part of the broader startup/cache/hash/remote-host criterion, not proof of the entire desktop startup requirement. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    /// <remarks>2026-12-12, FR-CFG-002, TEST-CFG-001: Use explicit StringComparer.Ordinal in place of EqualityComparer&lt;string&gt;.Default, preserving ordinal string equality, null behavior, fixtures, assertions and ordering. Existing criterion context is retained; no new criterion or acceptance claim.</remarks>
    [Fact]
    public async Task EmptyCache_DownloadsCanonicalSet()
    {
        var available = new HashSet<string>(global::System.StringComparer.Ordinal);
        var provider = CreateProvider(available);
        var downloaded = new List<string>();

        await C64RomBootstrap.EnsureCoreSetAsync(provider, (name, _) =>
        {
            downloaded.Add(name);
            available.Add(name);
            return Task.CompletedTask;
        }, TestContext.Current.CancellationToken);

        Assert.Equal(Required, downloaded, global::System.StringComparer.Ordinal);
        Assert.True(new C64RomSet().IsComplete(provider));
    }

    /// <summary>FR-CFG-002 / TEST-CFG-001. Use case: Offline cached start. Acceptance: No download is attempted.</summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical requirement context: FR-CFG-002, TEST-CFG-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check complete C64 ROM cache reuse, acquisition of only missing canonical BASIC/KERNAL/character ROMs, propagated failure/cancellation and rejection of a downloader that supplies no usable ROM. Current effective canonical context: FR-CFG-002/ac-6, FR-CFG-002/ac-7, TEST-CFG-001/ac-2. Scope: These bootstrap-seam cases are part of the broader startup/cache/hash/remote-host criterion, not proof of the entire desktop startup requirement. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    /// <remarks>2026-12-12, FR-CFG-002, TEST-CFG-001: Use explicit StringComparer.Ordinal in place of EqualityComparer&lt;string&gt;.Default, preserving ordinal string equality, null behavior, fixtures, assertions and ordering. Existing criterion context is retained; no new criterion or acceptance claim.</remarks>
    [Fact]
    public async Task CompleteCache_DoesNotDownload()
    {
        var provider = CreateProvider(new HashSet<string>(Required, global::System.StringComparer.Ordinal));
        await C64RomBootstrap.EnsureCoreSetAsync(provider,
            (_, _) => throw new HttpRequestException("Offline"), TestContext.Current.CancellationToken);
    }

    /// <summary>FR-CFG-002 / TEST-CFG-001. Use case: Interrupted first run. Acceptance: Only the missing ROM is fetched.</summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical requirement context: FR-CFG-002, TEST-CFG-001. A criterion-specific association is not explicit in the retained source. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check complete C64 ROM cache reuse, acquisition of only missing canonical BASIC/KERNAL/character ROMs, propagated failure/cancellation and rejection of a downloader that supplies no usable ROM. Current effective canonical context: FR-CFG-002/ac-6, FR-CFG-002/ac-7, TEST-CFG-001/ac-2. Scope: These bootstrap-seam cases are part of the broader startup/cache/hash/remote-host criterion, not proof of the entire desktop startup requirement. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    /// <remarks>2026-12-12, FR-CFG-002, TEST-CFG-001: Use explicit StringComparer.Ordinal in place of EqualityComparer&lt;string&gt;.Default, preserving ordinal string equality, null behavior, fixtures, assertions and ordering. Existing criterion context is retained; no new criterion or acceptance claim.</remarks>
    [Fact]
    public async Task PartialCache_DownloadsOnlyMissingRom()
    {
        var available = new HashSet<string>(Required.Take(2), global::System.StringComparer.Ordinal);
        var downloaded = new List<string>();
        await C64RomBootstrap.EnsureCoreSetAsync(CreateProvider(available), (name, _) =>
        {
            downloaded.Add(name);
            available.Add(name);
            return Task.CompletedTask;
        }, TestContext.Current.CancellationToken);
        Assert.Equal([C64ViceRomNames.Character], downloaded);
    }

    /// <summary>FR-CFG-002 / TEST-CFG-001. Use case: Download failure. Acceptance: Provisioning fails with the original error.</summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Check complete C64 ROM cache reuse, acquisition of only missing canonical BASIC/KERNAL/character ROMs, propagated failure/cancellation and rejection of a downloader that supplies no usable ROM. Current effective canonical context: FR-CFG-002/ac-8, TEST-CFG-001/ac-2. Scope: These bootstrap-seam cases are part of the broader startup/cache/hash/remote-host criterion, not proof of the entire desktop startup requirement. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task DownloadFailure_IsPropagated()
    {
        var attempts = 0;
        await Assert.ThrowsAsync<HttpRequestException>(() => C64RomBootstrap.EnsureCoreSetAsync(
            CreateProvider([]), (_, _) =>
            {
                attempts++;
                throw new HttpRequestException("Offline");
            }, TestContext.Current.CancellationToken));
        Assert.Equal(1, attempts);
    }

    /// <summary>FR-CFG-002 / TEST-CFG-001. Use case: Cancelled startup. Acceptance: No download occurs and cancellation propagates.</summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Check complete C64 ROM cache reuse, acquisition of only missing canonical BASIC/KERNAL/character ROMs, propagated failure/cancellation and rejection of a downloader that supplies no usable ROM. Current effective canonical context: FR-CFG-002/ac-8, TEST-CFG-001/ac-2. Scope: These bootstrap-seam cases are part of the broader startup/cache/hash/remote-host criterion, not proof of the entire desktop startup requirement. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task CancelledStartup_DoesNotDownload()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => C64RomBootstrap.EnsureCoreSetAsync(
            CreateProvider([]), (_, _) => throw new InvalidOperationException("Unexpected download"), cancellation.Token));
    }

    /// <summary>FR-CFG-002 / TEST-CFG-001. Use case: Incomplete acquisition. Acceptance: Missing files prevent success.</summary>
    /// <returns>A task completing the original test or fixture operation with its existing context capture.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Check complete C64 ROM cache reuse, acquisition of only missing canonical BASIC/KERNAL/character ROMs, propagated failure/cancellation and rejection of a downloader that supplies no usable ROM. Current effective canonical context: FR-CFG-002/ac-8, TEST-CFG-001/ac-2. Scope: These bootstrap-seam cases are part of the broader startup/cache/hash/remote-host criterion, not proof of the entire desktop startup requirement. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task DownloadWithoutUsableRom_Fails()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => C64RomBootstrap.EnsureCoreSetAsync(
            CreateProvider([]), (_, _) => Task.CompletedTask, TestContext.Current.CancellationToken));
    }

    private static IRomProvider CreateProvider(HashSet<string> available)
    {
        var provider = Substitute.For<IRomProvider>();
        provider.IsAvailable(Arg.Any<string>(), "C64").Returns(call => available.Contains(call.ArgAt<string>(0)));
        return provider;
    }
}
