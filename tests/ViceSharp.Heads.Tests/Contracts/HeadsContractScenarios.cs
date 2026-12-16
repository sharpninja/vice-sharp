using FluentAssertions;
using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;
using Xunit;

namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Runs the same original Heads assertions through explicitly selected test-only providers.</summary>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001, FR-ROMM-COVER-001 and FR-ROMM-LAUNCH-001 AC-LAUNCH-05/06/07. Preserve existing semantic identities, inputs, cultures, cancellation, completion and disposal boundaries; no acceptance change.</remarks>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001, FR-ROMM-COVER-001 and FR-ROMM-LAUNCH-001. Explicit ConfigureAwait(true) documents the existing captured continuations at the same await operands; assertion and lifecycle order remain unchanged.</remarks>
internal static class HeadsContractScenarios
{
    /// <summary>Checks the original control and action presence observations.</summary>
    /// <param name="provider">The fixed controlled or actual provider.</param>
    public static void Layout(IHeadsContractProvider provider)
    {
        using var fixture = provider.CreateLayoutFixture();
        var observation = fixture.Observe();
        AssertLayout(observation.Controls, observation.Actions);
    }

    /// <summary>Retains every original missing-control and missing-action rejection.</summary>
    public static void LayoutAssertions()
    {
        foreach (string missing in HeadsContractData.RequiredControls)
        {
            Action check = () => AssertLayout(HeadsContractData.RequiredControls.Where(x => !string.Equals(x, missing, StringComparison.Ordinal)).ToArray(), HeadsContractData.RequiredActions);
            check.Should().Throw<Exception>();
        }
        foreach (string missing in HeadsContractData.RequiredActions)
        {
            Action check = () => AssertLayout(HeadsContractData.RequiredControls, HeadsContractData.RequiredActions.Where(x => !string.Equals(x, missing, StringComparison.Ordinal)).ToArray());
            check.Should().Throw<Exception>();
        }
    }

    /// <summary>Retains the original last-selection request and reverse completion order.</summary>
    /// <param name="provider">The fixed image provider.</param>
    /// <returns>The original scenario completion.</returns>
    public static async Task CoverLastSelectionAsync(IHeadsContractProvider provider)
    {
        using var slot = provider.CreateCoverFixture();
        slot.InitializeSlot();
        var old = new TaskCompletionSource<object?>();
        var newest = new TaskCompletionSource<object?>();
        CancellationToken oldToken = default;
        Task first = slot.SetAsync(async ct => { oldToken = ct; return await old.Task.ConfigureAwait(true); });
        Task second = slot.SetAsync(_ => newest.Task);
        object winner = slot.CreateImage(3);
        newest.SetResult(winner);
        await (second).ConfigureAwait(true);
        old.SetResult(slot.CreateImage(2));
        await (first).ConfigureAwait(true);
        AssertCover(slot.CurrentImage, winner, oldToken.IsCancellationRequested);
    }

    /// <summary>Retains the pending-clear cancellation and stale-result assertion.</summary>
    /// <param name="provider">The fixed image provider.</param>
    /// <returns>The original scenario completion.</returns>
    public static async Task CoverClearAsync(IHeadsContractProvider provider)
    {
        using var slot = provider.CreateCoverFixture();
        slot.InitializeSlot();
        var pending = new TaskCompletionSource<object?>();
        CancellationToken token = default;
        Task load = slot.SetAsync(async ct => { token = ct; return await pending.Task.ConfigureAwait(true); });
        slot.Clear();
        pending.SetResult(slot.CreateImage(2));
        await (load).ConfigureAwait(true);
        AssertCover(slot.CurrentImage, null, token.IsCancellationRequested);
    }

    /// <summary>Retains attach, pending request, detach, completion, assertion and explicit close order.</summary>
    /// <param name="provider">The fixed visual or controlled-detach provider.</param>
    /// <returns>The original scenario completion.</returns>
    public static async Task CoverDetachAsync(IHeadsContractProvider provider)
    {
        using var slot = provider.CreateCoverFixture();
        slot.InitializeSlot();
        slot.AttachVisual();
        var pending = new TaskCompletionSource<object?>();
        CancellationToken token = default;
        Task load = slot.SetAsync(async ct => { token = ct; return await pending.Task.ConfigureAwait(true); });
        slot.DetachVisual();
        pending.SetResult(slot.CreateImage(2));
        await (load).ConfigureAwait(true);
        try { AssertCover(slot.CurrentImage, null, token.IsCancellationRequested); }
        finally { slot.CloseVisual(); }
    }

    /// <summary>Retains synthetic loader failure, fallback, successful retry and null-result assertions.</summary>
    /// <param name="provider">The fixed image provider.</param>
    /// <returns>The original scenario completion.</returns>
    public static async Task CoverFailureAsync(IHeadsContractProvider provider)
    {
        using var slot = provider.CreateCoverFixture();
        slot.InitializeSlot();
        await (slot.SetAsync(_ => Task.FromException<object?>(new IOException("synthetic image failure")))).ConfigureAwait(true);
        slot.CurrentImage.Should().BeNull();
        object recovered = slot.CreateImage(4);
        await (slot.SetAsync(_ => Task.FromResult<object?>(recovered))).ConfigureAwait(true);
        slot.CurrentImage.Should().BeSameAs(recovered);
        await (slot.SetAsync(_ => Task.FromResult<object?>(null))).ConfigureAwait(true);
        slot.CurrentImage.Should().BeNull();
    }

    /// <summary>Retains wrong-image, missing-cancellation and missing-clear rejection without requiring a slot.</summary>
    /// <param name="provider">The opaque or actual bitmap identity provider.</param>
    public static void CoverAssertions(IHeadsContractProvider provider)
    {
        using var fixture = provider.CreateCoverFixture();
        using IDisposable expected = fixture.CreateImage(3);
        using IDisposable stale = fixture.CreateImage(2);
        Action wrongImage = () => AssertCover(stale, expected, true);
        Action noCancellation = () => AssertCover(expected, expected, false);
        Action noClear = () => AssertCover(stale, null, true);
        wrongImage.Should().Throw<Exception>();
        noCancellation.Should().Throw<Exception>();
        noClear.Should().Throw<Exception>();
    }

    /// <summary>Retains the two original detail requests, second-before-first completion and stale negative control.</summary>
    /// <param name="provider">The fixed detail provider.</param>
    /// <returns>The original scenario completion.</returns>
    public static async Task DetailLastSelectionAsync(IHeadsContractProvider provider)
    {
        var first = new TaskCompletionSource<RomDetail>();
        var second = new TaskCompletionSource<RomDetail>();
        using var fixture = provider.CreateDetailFixture(first.Task, second.Task);
        Task a = fixture.ShowAsync(1);
        Task b = fixture.ShowAsync(2);
        second.SetResult(new RomDetail(2, "second", null, "c64", null, [], []));
        await (b).ConfigureAwait(true);
        first.SetResult(new RomDetail(1, "first", null, "c64", null, [], []));
        await (a).ConfigureAwait(true);
        fixture.SelectedId.Should().Be(2);
        Action staleControl = () => ((int?)1).Should().Be(2);
        staleControl.Should().Throw<Exception>();
    }

    /// <summary>Retains all original dictionary corruption/removal controls and completes existing key/bound predicates.</summary>
    /// <param name="scenario">One original DesktopCases value.</param>
    public static void BehaviorAssertions(string scenario)
    {
        var correct = HeadsContractData.ScriptedObservation(scenario);
        AssertDesktopObservation(scenario, correct);
        foreach (string key in correct.Keys)
        {
            var corrupt = new Dictionary<string, string>(correct, StringComparer.Ordinal) { [key] = "incorrect" };
            Action check = () => AssertDesktopObservation(scenario, corrupt);
            check.Should().Throw<Exception>();
            var missing = new Dictionary<string, string>(correct, StringComparer.Ordinal);
            missing.Remove(key);
            check = () => AssertDesktopObservation(scenario, missing);
            check.Should().Throw<Exception>();
        }
        var extra = new Dictionary<string, string>(correct, StringComparer.Ordinal) { ["unexpected-key"] = "unexpected" };
        Action extraCheck = () => AssertDesktopObservation(scenario, extra);
        extraCheck.Should().Throw<Exception>();
        RejectNumericBounds(scenario, correct);
        if (string.Equals(scenario, "grid", StringComparison.Ordinal))
        {
            var nonVirtualized = new Dictionary<string, string>(correct, StringComparer.Ordinal) { ["initial"] = "60", ["paged"] = "180" };
            Action check = () => AssertDesktopObservation(scenario, nonVirtualized);
            check.Should().Throw<Exception>();
        }
    }

    /// <summary>Runs the unchanged observation assertions against the selected fixed provider.</summary>
    /// <param name="provider">The permanent scripted or actual provider.</param>
    /// <param name="scenario">The original data-row identity.</param>
    /// <param name="output">The original per-test observation output.</param>
    /// <returns>The observation/assertion completion.</returns>
    public static async Task DesktopBehaviorAsync(IHeadsContractProvider provider, string scenario, ITestOutputHelper output)
    {
        var actual = await provider.ObserveDesktopAsync(scenario).ConfigureAwait(true);
        output.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { scenario, provider = provider.Name, observations = actual }));
        AssertDesktopObservation(scenario, actual);
    }

    /// <summary>Retains attachment failure, notification, recents timing and next-game recovery assertions.</summary>
    /// <param name="provider">The selected boundary provider.</param>
    /// <param name="autostart">The original false/true row.</param>
    /// <param name="cancellationToken">The original test cancellation input.</param>
    /// <returns>The same boundary scenario completion.</returns>
    public static async Task AttachFailureAsync(IHeadsContractProvider provider, bool autostart, CancellationToken cancellationToken)
    {
        using var fixture = provider.CreateLaunchBoundaryFixture();
        fixture.TargetFailure = new InvalidOperationException("Synthetic host unavailable.");
        var statuses = new List<string>();
        fixture.Subject.PropertyChanged += (_, e) =>
        {
            if (string.Equals(e.PropertyName, nameof(ILaunchBoundarySubject.Status), StringComparison.Ordinal))
                statuses.Add(fixture.Subject.Status);
        };
        LaunchOutcome failed = await (fixture.Subject.AttachAsync(autostart, cancellationToken)).ConfigureAwait(true);
        failed.Success.Should().BeFalse();
        fixture.Subject.Status.Should().Contain("first.t64").And.Contain("Synthetic host unavailable.");
        statuses.Should().Contain(fixture.Subject.Status);
        fixture.RecentsLoadCalls.Should().Be(0);
        fixture.TargetFailure = null;
        fixture.SelectedTile = fixture.Second;
        LaunchOutcome retry = await (fixture.Subject.AttachAsync(autostart, cancellationToken)).ConfigureAwait(true);
        retry.Success.Should().BeTrue();
        fixture.LastPath.Should().EndWith("second.t64");
        fixture.Subject.Status.Should().Be("Synthetic launch complete.");
        fixture.RecentsLoadCalls.Should().Be(1);
    }

    /// <summary>Retains successful launch, recents warning and subsequent recovery assertions.</summary>
    /// <param name="provider">The selected boundary provider.</param>
    /// <param name="autostart">The original false/true row.</param>
    /// <param name="cancellationToken">The original test cancellation input.</param>
    /// <returns>The same boundary scenario completion.</returns>
    public static async Task RecentsRefreshFailureAsync(IHeadsContractProvider provider, bool autostart, CancellationToken cancellationToken)
    {
        using var fixture = provider.CreateLaunchBoundaryFixture();
        fixture.RecentsFailure = new IOException("Synthetic recents read failed.");
        LaunchOutcome launched = await (fixture.Subject.AttachAsync(autostart, cancellationToken)).ConfigureAwait(true);
        launched.Success.Should().BeTrue();
        launched.Message.Should().Be("Synthetic launch complete.");
        fixture.Subject.Status.Should().Contain("Recent games could not be refreshed")
            .And.Contain("Synthetic recents read failed.");
        fixture.RecentsFailure = null;
        fixture.SelectedTile = fixture.Second;
        (await (fixture.Subject.AttachAsync(autostart, cancellationToken)).ConfigureAwait(true)).Success.Should().BeTrue();
        fixture.LastPath.Should().EndWith("second.t64");
        fixture.Subject.Status.Should().Be("Synthetic launch complete.");
    }

    /// <summary>Retains the original disk, cartridge and failed-attachment payload subscenarios.</summary>
    /// <param name="provider">The selected media/launcher provider.</param>
    /// <param name="cancellationToken">The original test cancellation input.</param>
    /// <returns>The original payload scenario completion.</returns>
    public static async Task XboxPayloadAttachAndBootAsync(IHeadsContractProvider provider, CancellationToken cancellationToken)
    {
        byte[] bytes = { 1, 2, 3, 4, 5 };
        using var fixture = provider.CreateXboxPayloadFixture();
        var diskGame = await (fixture.CreateMediaAsync("b.d64", bytes, MediaKind.Disk, cancellationToken)).ConfigureAwait(true);
        var disk = fixture.CreateLauncher();
        LaunchOutcome diskOutcome = await (disk.Launcher.LaunchAsync(diskGame, MediaSlot.Drive8, autostart: true, cancellationToken)).ConfigureAwait(true);
        diskOutcome.Success.Should().BeTrue();
        disk.Attached.Should().NotBeNull();
        disk.Attached!.Value.Slot.Should().Be(MediaSlot.Drive8);
        disk.Attached.Value.Name.Should().Be("b.d64");
        disk.Attached.Value.Payload.Should().Equal(bytes);
        disk.AutostartCalls.Should().Be(1);
        disk.ColdResetCalls.Should().Be(0);
        var cartGame = await (fixture.CreateMediaAsync("w.crt", bytes, MediaKind.Cartridge, cancellationToken)).ConfigureAwait(true);
        var cart = fixture.CreateLauncher();
        await (cart.Launcher.LaunchAsync(cartGame, MediaSlot.Cartridge, autostart: true, cancellationToken)).ConfigureAwait(true);
        cart.ColdResetCalls.Should().Be(1);
        cart.AutostartCalls.Should().Be(0);
        var failing = fixture.CreateLauncher(attachResult: false);
        LaunchOutcome failOutcome = await (failing.Launcher.LaunchAsync(diskGame, MediaSlot.Drive8, autostart: true, cancellationToken)).ConfigureAwait(true);
        failOutcome.Success.Should().BeFalse();
        failing.AutostartCalls.Should().Be(0);
    }

    private static void RejectNumericBounds(string scenario, Dictionary<string, string> correct)
    {
        string[] keys = scenario switch { "grid" => ["initial", "paged"], "grid-resize" => ["narrow", "wide"], _ => [] };
        foreach (string key in keys)
            foreach (string value in new[] { "0", "31" })
            {
                var wrong = new Dictionary<string, string>(correct, StringComparer.Ordinal) { [key] = value };
                Action check = () => AssertDesktopObservation(scenario, wrong);
                check.Should().Throw<Exception>();
            }
    }

    private static void AssertLayout(string[] controls, string[] actions)
    {
        controls.Should().Contain(HeadsContractData.RequiredControls);
        actions.Should().Contain(HeadsContractData.RequiredActions);
    }

    private static void AssertCover(object? actual, object? expected, bool canceled)
    {
        actual.Should().BeSameAs(expected);
        canceled.Should().BeTrue();
    }

    private static void AssertDesktopObservation(string scenario, Dictionary<string, string> actual)
    {
        var expected = HeadsContractData.ScriptedObservation(scenario);
        actual.Keys.Should().BeEquivalentTo(expected.Keys);
        foreach (var (key, value) in expected)
        {
            if ((string.Equals(scenario, "grid", StringComparison.Ordinal) && key is "initial" or "paged") ||
                (string.Equals(scenario, "grid-resize", StringComparison.Ordinal) && key is "narrow" or "wide"))
                int.Parse(actual[key], global::System.Globalization.CultureInfo.CurrentCulture).Should().BeInRange(1, 30, "realization is bounded by the viewport, not total item count");
            else actual[key].Should().Be(value, $"{scenario}/{key} must match the contract");
        }
    }
}
