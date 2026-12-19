using System.Net;
using ViceSharp.Heads.Tests.Contracts;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FluentAssertions;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Avalonia.Views;
using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;
using ViceSharp.RomM;
using Xunit;

namespace ViceSharp.Heads.Tests;
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <summary>Retains the existing RommDesktopContractTests contract declaration and behavior.</summary>
/// <remarks>2026-12-12: FR-ROMM-AVUI-001; FR-ROMM-COLLECT-001; FR-ROMM-COVER-001. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
public sealed partial class RommDesktopContractTests
{
    /// <summary>Preserves the existing _output production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private readonly ITestOutputHelper _output;
    /// <summary>Initializes the existing contract fixture.</summary>
    /// <param name = "output">The existing output input.</param>
    /// <remarks>2026-12-12: FR-ROMM-AVUI-001; FR-ROMM-COLLECT-001; FR-ROMM-COVER-001. Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    public RommDesktopContractTests(ITestOutputHelper output) => _output = output;
    /// <summary>Preserves the existing BehaviorAssertions_RejectEveryCorruptOrMissingObservation production binding and observations.</summary>
    /// <param name = "scenario">The unchanged scenario contract input.</param>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [Theory, MemberData(nameof(HeadsContractData.DesktopCases), MemberType = typeof(HeadsContractData))]
    public void BehaviorAssertions_RejectEveryCorruptOrMissingObservation(string scenario)
    {
        HeadsContractScenarios.BehaviorAssertions(scenario);
    }

    /// <summary>Preserves the existing DesktopBehavior_MatchesContract production binding and observations.</summary>
    /// <param name = "scenario">The unchanged scenario contract input.</param>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    [AvaloniaTheory, MemberData(nameof(HeadsContractData.DesktopCases), MemberType = typeof(HeadsContractData))]
    public async Task DesktopBehavior_MatchesContract(string scenario)
    {
        await HeadsContractScenarios.DesktopBehaviorAsync(Provider, scenario, _output).ConfigureAwait(true);
    }

    /// <summary>Preserves the existing InstanceMembers production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    /// <summary>Preserves the existing Field production binding and observations.</summary>
    /// <param name = "instance">The unchanged instance contract input.</param>
    /// <param name = "name">The unchanged name contract input.</param>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static object? Field(object instance, string name) => instance.GetType().GetField(name, InstanceMembers)!.GetValue(instance);
    /// <summary>Preserves the existing Field production binding and observations.</summary>
    /// <param name = "instance">The unchanged instance contract input.</param>
    /// <param name = "name">The unchanged name contract input.</param>
    /// <param name = "value">The unchanged value contract input.</param>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static void Field(object instance, string name, object? value) => instance.GetType().GetField(name, InstanceMembers)!.SetValue(instance, value);
    /// <summary>Preserves the existing Property production binding and observations.</summary>
    /// <param name = "instance">The unchanged instance contract input.</param>
    /// <param name = "name">The unchanged name contract input.</param>
    /// <param name = "value">The unchanged value contract input.</param>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static void Property(object instance, string name, object? value) => instance.GetType().GetProperty(name, InstanceMembers)!.SetValue(instance, value);
    /// <summary>Preserves the existing ControlNamed production binding and observations.</summary>
    /// <param name = "root">The unchanged root contract input.</param>
    /// <param name = "name">The unchanged name contract input.</param>
    /// <typeparam name = "T">The existing T contract type.</typeparam>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static T ControlNamed<T>(Visual root, string name)
        where T : Control => root.GetVisualDescendants().OfType<T>().Single(x => string.Equals(x.Name, name, StringComparison.Ordinal));
    /// <summary>Preserves the existing Click production binding and observations.</summary>
    /// <param name = "button">The unchanged button contract input.</param>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    /// <summary>Preserves the existing Layout production binding and observations.</summary>
    /// <param name = "window">The unchanged window contract input.</param>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    /// <summary>Preserves the existing Disposed production binding and observations.</summary>
    /// <param name = "loader">The unchanged loader contract input.</param>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static bool Disposed(object loader)
    {
        try
        {
            ((HttpClient)Field(loader, "_authenticated")!).CancelPendingRequests();
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }

    /// <summary>Preserves the existing ObserveDesktopAsync production binding and observations.</summary>
    /// <param name = "scenario">The unchanged scenario contract input.</param>
    /// <returns>The existing production result without synthesizing observations.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private static async Task<Dictionary<string, string>> ObserveDesktopAsync(string scenario)
    {
        if (scenario.StartsWith("loader", StringComparison.Ordinal))
            return await (ObserveLoaderAsync(scenario)).ConfigureAwait(true);
        using var f = new DesktopFixture();
        await (f.InitializeAsync()).ConfigureAwait(true);
        if (string.Equals(scenario, "auto-connect", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario1(f);
        }

        f.Show();
        var grid = ControlNamed<ListBox>(f.View, "RomMGameGrid");
        if (string.Equals(scenario, "grid-scroll-focus", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario2(f, grid);
        }

        if (string.Equals(scenario, "tile-layout", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario3(f, grid);
        }

        if (string.Equals(scenario, "tile-page-boundary", global::System.StringComparison.Ordinal))
        {
            return await (ObserveDesktopScenario4Async(f, grid)).ConfigureAwait(true);
        }

        if (string.Equals(scenario, "delete-guard", global::System.StringComparison.Ordinal))
        {
            return await (ObserveDesktopScenario5Async(f)).ConfigureAwait(true);
        }

        if (string.Equals(scenario, "collection-create", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario6(f);
        }

        if (string.Equals(scenario, "grid", global::System.StringComparison.Ordinal))
        {
            return await (ObserveDesktopScenario7Async(f, grid)).ConfigureAwait(true);
        }

        if (string.Equals(scenario, "grid-resize", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario8(f, grid);
        }
        return await ObserveDesktopRemainderAsync(f, grid, scenario).ConfigureAwait(true);
    }

    /// <summary>Continues the original ordered desktop observation branches after the grid-resize branch.</summary>
    /// <param name="f">The original initialized and shown fixture, still owned by the caller's using scope.</param>
    /// <param name="grid">The same actual grid resolved before any dispatched branch.</param>
    /// <param name="scenario">The unchanged original case name, also retained as the missing-case exception parameter.</param>
    /// <returns>The original branch result with captured UI context and unchanged callback order.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. MA0051 maintenance extracts only a contiguous suffix; loader/setup/autoconnect/show and fixture disposal remain in ObserveDesktopAsync. Expanded syntax tokens reproduce the retained original body; no new behavior or acceptance claim.</remarks>
    private static async Task<Dictionary<string, string>> ObserveDesktopRemainderAsync(DesktopFixture f, ListBox grid, string scenario)
    {

        if (string.Equals(scenario, "grid-keyboard", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario9(f, grid);
        }

        if (string.Equals(scenario, "tab", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario10(f, grid);
        }

        if (string.Equals(scenario, "credentials", global::System.StringComparison.Ordinal))
        {
            return await (ObserveDesktopScenario11Async(f)).ConfigureAwait(true);
        }

        if (string.Equals(scenario, "tiles", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario12(f, grid);
        }

        if (scenario is "collections" or "repeat-navigation")
        {
            return ObserveDesktopScenario13(f, scenario);
        }

        if (string.Equals(scenario, "collection-failure", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario14(f);
        }

        if (string.Equals(scenario, "detail-guard", global::System.StringComparison.Ordinal))
        {
            return ObserveDesktopScenario15(f, grid);
        }

        if (string.Equals(scenario, "list-race", global::System.StringComparison.Ordinal))
        {
            return await (ObserveDesktopScenario16Async(f)).ConfigureAwait(true);
        }

        throw new ArgumentOutOfRangeException(nameof(scenario));
    }

    /// <summary>Observes the existing loader authentication, ownership and invalid-base contracts.</summary>
    /// <param name = "scenario">The existing desktop contract case identifier.</param>
    /// <returns>The observations compared with the independent scripted contract.</returns>
    /// <remarks>2026-12-13: FR-ROMM-COVER-001/ac-01 existing context. Use an absolute opaque URN for the unchanged unsupported-scheme branch, preserving all three invalid-base controls and request assertions.</remarks>
    private static async Task<Dictionary<string, string>> ObserveLoaderAsync(string scenario)
    {
        var auth = new RecordingHandler();
        var anonymous = new RecordingHandler();
        using var loader = (AvaloniaCoverImageLoader)Activator.CreateInstance(typeof(AvaloniaCoverImageLoader), InstanceMembers, null, [new Uri("http://server.invalid/root/"), "contract-token", auth, anonymous], null)!;
        if (string.Equals(scenario, "loader-invalid", global::System.StringComparison.Ordinal))
        {
            int rejected = 0;
            foreach (Uri invalid in new[]
            {
                new Uri("relative", UriKind.Relative),
                new Uri("urn:vice-sharp:invalid-base"),
                new Uri("ftp://server.invalid/")
            }

            )
            {
                try
                {
                    using var unexpected = new AvaloniaCoverImageLoader(invalid, null);
                }
                catch (ArgumentException)
                {
                    rejected++;
                }
            }

            using var result = await (loader.LoadCoverAsync(new CoverRef(null, "https://other.invalid/private.png"))).ConfigureAwait(true);
            return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
            {
                ["rejected"] = rejected.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
                ["absolutePathRequests"] = auth.Requests.Count.ToString(global::System.Globalization.CultureInfo.CurrentCulture)
            };
        }

        using var first = await (loader.LoadCoverAsync(new CoverRef(null, "cover.png"))).ConfigureAwait(true);
        using var second = await (loader.LoadCoverAsync(new CoverRef("http://cdn.invalid/cover.png", null))).ConfigureAwait(true);
        using var canceled = await (loader.LoadCoverAsync(new CoverRef(null, "cancel.png"), new CancellationToken(true))).ConfigureAwait(true);
        loader.Dispose();
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["auth"] = auth.Requests.Single(),
            ["anon"] = anonymous.Requests.Single(),
            ["requests"] = (auth.Requests.Count + anonymous.Requests.Count).ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["disposed"] = (auth.Disposals + anonymous.Disposals).ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["malformed"] = first is null && second is null ? "null" : "bitmap",
            ["canceled"] = canceled is null ? "null" : "bitmap"
        };
    }

    /// <summary>Preserves the existing RecordingHandler production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class RecordingHandler : HttpMessageHandler
    {
        /// <summary>Preserves the existing Requests production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public List<string> Requests { get; } = [];
        /// <summary>Preserves the existing Disposals production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public int Disposals { get; private set; }

        /// <summary>Preserves the existing SendAsync production binding and observations.</summary>
        /// <param name = "request">The unchanged request contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri + "|" + request.Headers.Authorization);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) });
        }

        /// <summary>Preserves the existing Dispose production binding and observations.</summary>
        /// <param name = "disposing">The unchanged disposing contract input.</param>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Disposals++;
            base.Dispose(disposing);
        }
    }

    /// <summary>Preserves the existing CountingConnectionStore production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class CountingConnectionStore : IRomMConnectionStore
    {
        /// <summary>Preserves the existing Loads production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public int Loads { get; private set; }

        /// <summary>Preserves the existing LoadAsync production binding and observations.</summary>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<RomMConnection?> LoadAsync(CancellationToken cancellationToken = default)
        {
            Loads++;
            throw new IOException("synthetic connection store failure; no LAN access");
        }

        /// <summary>Preserves the existing SaveAsync production binding and observations.</summary>
        /// <param name = "connection">The unchanged connection contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task SaveAsync(RomMConnection connection, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        /// <summary>Preserves the existing ClearAsync production binding and observations.</summary>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task ClearAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }

    /// <summary>Preserves the existing DesktopFixture production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class DesktopFixture : IDisposable
    {
        /// <summary>Preserves the existing _directory production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "ViceSharp-desktop-behavior-" + Guid.NewGuid());
        /// <summary>Preserves the existing Vm production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public RomMLibraryViewModel Vm { get; }
        /// <summary>Preserves the existing Browse production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public LibraryBrowseViewModel Browse { get; private set; } = null!;
        /// <summary>Preserves the existing Gateway production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public BehaviorGateway Gateway { get; } = new();
        /// <summary>Preserves the existing Collections production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public BehaviorCollections Collections { get; } = new();
        /// <summary>Preserves the existing Window production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Window Window { get; } = new()
        {
            Width = 1000,
            Height = 600
        };
        /// <summary>Preserves the existing Tabs production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public TabControl Tabs { get; } = new();
        /// <summary>Preserves the existing View production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public LibraryView View { get; private set; } = null!;
        /// <summary>Preserves the existing Lists production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public ListsView Lists { get; private set; } = null!;

        /// <summary>2026-12-18: Seeds a synthetic history entry for FR-ROMM-LAUNCH-001/recents-double-click-feedback.</summary>
        private async Task SeedRecentsAsync()
        {
            var store = new FileRecentsStore(Path.Combine(_directory, "romm-recents.json"));
            await store.RecordAsync(RecentGame.FromTile(new RomTile(1, "Game 0001", "game0001.d64", "c64", 174848, null, true))).ConfigureAwait(true);
            Browse = new LibraryBrowseViewModel(Gateway, new NeverLauncher(), new DesktopMachine(), _directory, recents: store);
            await Browse.InitializeAsync().ConfigureAwait(true);
            Property(Vm, "Browse", Browse);
        }

        /// <summary>Preserves the existing DesktopFixture production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public DesktopFixture()
        {
            Vm = new RomMLibraryViewModel(new NoNetworkTarget(), Path.Combine(_directory, "cache"));
            Field(Vm, "_autoConnectTried", true);
            Field(Vm, "_gateway", Gateway);
            Field(Vm, "_collectionsGateway", Collections);
            Property(Vm, "ConnectedServerUrl", new Uri("http://127.0.0.1:9/"));
            Property(Vm, "ConnectedToken", "contract-token");
        }

        /// <summary>Preserves the existing InitializeAsync production binding and observations.</summary>
        /// <param name="seedRecents">Seeds Recents before the desktop views begin their asynchronous initialization.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public async Task InitializeAsync(bool seedRecents = false)
        {
            await (ReplaceBrowseAsync()).ConfigureAwait(true);
            if (seedRecents) await SeedRecentsAsync().ConfigureAwait(true);
            var collections = new CollectionsViewModel(Collections);
            await (collections.RefreshAsync()).ConfigureAwait(true);
            Property(Vm, "Collections", collections);
            View = new LibraryView(Vm);
            Lists = new ListsView(Vm);
            Tabs.Items.Add(new TabItem { Header = "Library", Content = View });
            Tabs.Items.Add(new TabItem { Header = "Lists", Content = Lists });
            Window.Content = Tabs;
        }

        /// <summary>Preserves the existing ReplaceBrowseAsync production binding and observations.</summary>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public async Task ReplaceBrowseAsync()
        {
            Browse = new LibraryBrowseViewModel(Gateway, new NeverLauncher(), new DesktopMachine(), _directory);
            await (Browse.InitializeAsync()).ConfigureAwait(true);
            Property(Vm, "Browse", Browse);
        }

        /// <summary>Preserves the existing Show production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Show()
        {
            Window.Show();
            Layout(Window);
        }

        /// <summary>Preserves the existing Dispose production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public void Dispose()
        {
            Window.Close();
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, true);
        }
    }

    /// <summary>Preserves the existing BehaviorGateway production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class BehaviorGateway : IRomMLibraryGateway
    {
        /// <summary>Preserves the existing Deferred production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public TaskCompletionSource<RomDetail>? Deferred { get; set; }
        /// <summary>Preserves the existing BoundaryVariants production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public bool BoundaryVariants { get; set; }

        /// <summary>Preserves the existing ResolvePlatformIdAsync production binding and observations.</summary>
        /// <param name = "slug">The unchanged slug contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<int> ResolvePlatformIdAsync(string slug, CancellationToken cancellationToken = default) => Task.FromResult(19);
        /// <summary>Preserves the existing BrowseAsync production binding and observations.</summary>
        /// <param name = "query">The unchanged query contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<LibraryPage> BrowseAsync(LibraryQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new LibraryPage(Enumerable.Range(1, 600).Skip(query.Offset).Take(query.Limit).Select(i => new RomTile(i, BoundaryVariants ? "Same title" : $"Game {i:D4}", $"game{i:D4}.d64", "c64", 174848, null, true)).ToList(), 600, query.Offset, new Dictionary<string, int>(global::System.StringComparer.Ordinal)));
        /// <summary>Preserves the existing GetRomAsync production binding and observations.</summary>
        /// <param name = "romId">The unchanged romId contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<RomDetail> GetRomAsync(int romId, CancellationToken cancellationToken = default) => romId == 1 && Deferred is not null ? Deferred.Task : Task.FromResult(new RomDetail(romId, $"Game {romId:D4}", "summary", "c64", null, [], []));
        /// <summary>Preserves the existing DownloadAsync production binding and observations.</summary>
        /// <param name = "romId">The unchanged romId contract input.</param>
        /// <param name = "fileName">The unchanged fileName contract input.</param>
        /// <param name = "expectedSizeBytes">The unchanged expectedSizeBytes contract input.</param>
        /// <param name = "cacheDir">The unchanged cacheDir contract input.</param>
        /// <param name = "progress">The unchanged progress contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<AcquiredGame> DownloadAsync(int romId, string fileName, long expectedSizeBytes, string cacheDir, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
        {
            if (RecentDownload is null) throw new InvalidOperationException();
            RecentDownloadCount++;
            return RecentDownload.Task;
        }

        /// <summary>2026-12-18: Holds the download pending for FR-ROMM-LAUNCH-001/recents-double-click-feedback.</summary>
        public TaskCompletionSource<AcquiredGame>? RecentDownload { get; set; }

        /// <summary>2026-12-18: Counts requests for FR-ROMM-LAUNCH-001/recents-double-click-feedback.</summary>
        public int RecentDownloadCount { get; private set; }
    }

    /// <summary>Preserves the existing BehaviorCollections production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class BehaviorCollections : IRomMCollectionsGateway
    {
        /// <summary>Preserves the existing _items production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        private readonly List<LibraryCollection> _items = [new(1, "X", 2, false, [1, 2]), new(2, "Y", 1, false, [3])];
        /// <summary>Preserves the existing Deleted production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public List<int> Deleted { get; } = [];
        /// <summary>Preserves the existing Creates production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public int Creates { get; private set; }
        /// <summary>Preserves the existing Adds production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public int Adds { get; private set; }

        /// <summary>Preserves the existing GetCollectionsAsync production binding and observations.</summary>
        /// <param name = "includeSmartVirtual">The unchanged includeSmartVirtual contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<IReadOnlyList<LibraryCollection>> GetCollectionsAsync(bool includeSmartVirtual, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<LibraryCollection>>(_items.ToArray());
        /// <summary>Preserves the existing CreateCollectionAsync production binding and observations.</summary>
        /// <param name = "name">The unchanged name contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<LibraryCollection> CreateCollectionAsync(string name, CancellationToken cancellationToken = default)
        {
            Creates++;
            if (string.Equals(name, "fail", global::System.StringComparison.Ordinal))
                throw new IOException("synthetic create failure");
            var created = new LibraryCollection(3, name, 0, false, []);
            _items.Add(created);
            return Task.FromResult(created);
        }

        /// <summary>Preserves the existing RenameCollectionAsync production binding and observations.</summary>
        /// <param name = "id">The unchanged id contract input.</param>
        /// <param name = "newName">The unchanged newName contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task RenameCollectionAsync(int id, string newName, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        /// <summary>Preserves the existing DeleteCollectionAsync production binding and observations.</summary>
        /// <param name = "id">The unchanged id contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task DeleteCollectionAsync(int id, CancellationToken cancellationToken = default)
        {
            Deleted.Add(id);
            _items.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }

        /// <summary>Preserves the existing AddRomsAsync production binding and observations.</summary>
        /// <param name = "id">The unchanged id contract input.</param>
        /// <param name = "romIds">The unchanged romIds contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task AddRomsAsync(int id, IReadOnlyList<int> romIds, CancellationToken cancellationToken = default)
        {
            Adds++;
            return Task.CompletedTask;
        }

        /// <summary>Preserves the existing RemoveRomsAsync production binding and observations.</summary>
        /// <param name = "id">The unchanged id contract input.</param>
        /// <param name = "romIds">The unchanged romIds contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task RemoveRomsAsync(int id, IReadOnlyList<int> romIds, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    /// <summary>Preserves the existing NeverLauncher production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class NeverLauncher : IGameLauncher
    {
        /// <summary>Preserves the existing LaunchAsync production binding and observations.</summary>
        /// <param name = "game">The unchanged game contract input.</param>
        /// <param name = "slot">The unchanged slot contract input.</param>
        /// <param name = "autostart">The unchanged autostart contract input.</param>
        /// <param name = "cancellationToken">The unchanged cancellationToken contract input.</param>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public Task<LaunchOutcome> LaunchAsync(AcquiredGame game, MediaSlot slot, bool autostart, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }

    /// <summary>Preserves the existing DesktopMachine production binding and observations.</summary>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
    private sealed class DesktopMachine : ICurrentMachineProvider
    {
        /// <summary>Preserves the existing GetActivePlatformSlug production binding and observations.</summary>
        /// <returns>The existing production result without synthesizing observations.</returns>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public string GetActivePlatformSlug() => "c64";
        /// <summary>Preserves the existing PlatformChanged production binding and observations.</summary>
        /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Preserve the original production binding in the separate integration project; shared contracts retain the same assertions and case identities. No acceptance claim.</remarks>
        public event EventHandler PlatformChanged
        {
            add
            {
            }

            remove
            {
            }
        }
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario1(DesktopFixture f)
    {
        Property(f.Vm, "Browse", null);
        Field(f.Vm, "_autoConnectTried", false);
        var store = new CountingConnectionStore();
        Field(f.Vm, "_connectionStore", store);
        var detached = new LibraryView(f.Vm);
        int before = store.Loads;
        f.Window.Content = detached;
        f.Window.Show();
        Layout(f.Window);
        int after = store.Loads;
        f.Window.Content = null;
        f.Window.Content = detached;
        Layout(f.Window);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["before"] = before.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["after"] = after.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["return"] = store.Loads.ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "grid">The unchanged grid contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario2(DesktopFixture f, ListBox grid)
    {
        grid.SelectedIndex = 3;
        Layout(f.Window);
        grid.ContainerFromIndex(3)!.Focus();
        Layout(f.Window);
        grid.ScrollIntoView(59);
        Layout(f.Window);
        bool unrealized = grid.ContainerFromIndex(3)is null;
        bool focusRetained = grid.IsKeyboardFocusWithin;
        // Send physical input to the window's actual focus target, not directly to the grid.
        f.Window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        f.Window.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        Layout(f.Window);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["unrealized"] = unrealized.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["focusRetained"] = focusRetained.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["right"] = grid.SelectedIndex.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["visible"] = (grid.ContainerFromIndex(4)is not null).ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "grid">The unchanged grid contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario3(DesktopFixture f, ListBox grid)
    {
        bool Fits()
        {
            var tile = grid.ContainerFromIndex(0)!;
            var slot = tile.Bounds.Size;
            tile.Measure(Size.Infinity);
            return tile.DesiredSize.Width <= slot.Width && tile.DesiredSize.Height <= slot.Height;
        }

        bool normalFits = Fits();
        f.Browse.Items.Clear();
        f.Browse.Items.Add(new GameGroup("A long title that must stay inside one tile", [new(1, "A long title that must stay inside one tile", new string ('x', 200) + ".d64", "c64", null, null, true)]));
        Layout(f.Window);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["normalFits"] = normalFits.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["longFits"] = Fits().ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "grid">The unchanged grid contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static async Task<Dictionary<string, string>> ObserveDesktopScenario4Async(DesktopFixture f, ListBox grid)
    {
        f.Gateway.BoundaryVariants = true;
        await (f.ReplaceBrowseAsync()).ConfigureAwait(true);
        Layout(f.Window);
        grid.SelectedIndex = 0;
        string Subtitle() => grid.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text?.EndsWith(" variants", StringComparison.Ordinal) == true).Text!;
        string before = Subtitle();
        Click(f.View.GetVisualDescendants().OfType<Button>().Single(b => string.Equals(b.Content?.ToString(), "Load more", global::System.StringComparison.Ordinal)));
        Layout(f.Window);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["before"] = before,
            ["after"] = Subtitle(),
            ["selected"] = grid.SelectedIndex.ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static async Task<Dictionary<string, string>> ObserveDesktopScenario5Async(DesktopFixture f)
    {
        f.Tabs.SelectedIndex = 1;
        Layout(f.Window);
        await (f.Lists.SelectCollectionAsync(1)).ConfigureAwait(true);
        Layout(f.Window);
        f.Vm.Collections!.SelectedCollection = f.Vm.Collections.Collections.Single(c => c.Id == 2);
        var delete = f.Lists.GetVisualDescendants().OfType<Button>().Single(b => string.Equals(b.Content?.ToString(), "Delete", global::System.StringComparison.Ordinal));
        Click(delete);
        Layout(f.Window);
        int mismatch = f.Collections.Deleted.Count;
        await (f.Lists.SelectCollectionAsync(999)).ConfigureAwait(true);
        Layout(f.Window);
        Click(delete);
        Layout(f.Window);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["mismatchDeletes"] = mismatch.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["missingDeletes"] = f.Collections.Deleted.Count.ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario6(DesktopFixture f)
    {
        var input = ControlNamed<TextBox>(f.View, "RomMNewList");
        input.Text = " New collection ";
        input.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Layout(f.Window);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["text"] = input.Text ?? "",
            ["enabled"] = input.IsEnabled.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["newName"] = f.Vm.Collections!.Collections.Last().Name,
            ["createCalls"] = f.Collections.Creates.ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "grid">The unchanged grid contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static async Task<Dictionary<string, string>> ObserveDesktopScenario7Async(DesktopFixture f, ListBox grid)
    {
        int initial = grid.GetVisualDescendants().OfType<LibraryCoverImage>().Count();
        await (f.Vm.LoadMoreAsync()).ConfigureAwait(true);
        await (f.Vm.LoadMoreAsync()).ConfigureAwait(true);
        Layout(f.Window);
        var images = grid.GetVisualDescendants().OfType<LibraryCoverImage>().ToArray();
        var pending = new TaskCompletionSource<Bitmap?>();
        var tokens = new List<CancellationToken>();
        var loads = images.Select(i => i.LoadAsync(ct =>
        {
            tokens.Add(ct);
            return pending.Task;
        })).ToArray();
        grid.ScrollIntoView(179);
        Layout(f.Window);
        int uncanceled = tokens.Count(t => !t.IsCancellationRequested);
        pending.SetResult(null);
        await (Task.WhenAll(loads)).ConfigureAwait(true);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["initial"] = initial.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["paged"] = images.Length.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["items"] = grid.ItemCount.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["oldPending"] = uncanceled.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["last"] = grid.IndexFromContainer(grid.ContainerFromIndex(179)!).ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "grid">The unchanged grid contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario8(DesktopFixture f, ListBox grid)
    {
        f.Window.Width = 760;
        Layout(f.Window);
        int narrow = grid.GetRealizedContainers().Count();
        f.Window.Width = 1500;
        Layout(f.Window);
        int wide = grid.GetRealizedContainers().Count();
        grid.ScrollIntoView(59);
        Layout(f.Window);
        int last = grid.IndexFromContainer(grid.ContainerFromIndex(59)!);
        f.Browse.Items.Clear();
        Layout(f.Window);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["narrow"] = narrow.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["wide"] = wide.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["last"] = last.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["empty"] = grid.GetRealizedContainers().Count().ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "grid">The unchanged grid contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario9(DesktopFixture f, ListBox grid)
    {
        grid.SelectedIndex = 0;
        grid.Focus();
        void KeyPress(Key key)
        {
            grid.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });
            Layout(f.Window);
        }

        KeyPress(Key.Right);
        int right = grid.SelectedIndex;
        KeyPress(Key.End);
        int end = grid.SelectedIndex;
        KeyPress(Key.Home);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["right"] = right.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["end"] = end.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["home"] = grid.SelectedIndex.ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "grid">The unchanged grid contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario10(DesktopFixture f, ListBox grid)
    {
        grid.SelectedIndex = 3;
        Layout(f.Window);
        var loader = Field(f.View, "_coverLoader")!;
        f.Tabs.SelectedIndex = 1;
        Layout(f.Window);
        f.Tabs.SelectedIndex = 0;
        Layout(f.Window);
        var result = new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["selected"] = grid.SelectedIndex.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["primary"] = f.Browse.SelectedGroup?.Primary.Id.ToString(global::System.Globalization.CultureInfo.CurrentCulture) ?? "null",
            ["attach"] = f.Browse.CanAttach.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["sameLoader"] = ReferenceEquals(loader, Field(f.View, "_coverLoader")).ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
        f.Window.Close();
        result["closedDisposed"] = Disposed(loader).ToString(global::System.Globalization.CultureInfo.CurrentCulture);
        return result;
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static async Task<Dictionary<string, string>> ObserveDesktopScenario11Async(DesktopFixture f)
    {
        var loader = Field(f.View, "_coverLoader")!;
        f.Vm.BaseUrl = "http://wrong.invalid/";
        f.Vm.Token = "wrong";
        var client = (HttpClient)Field(loader, "_authenticated")!;
        var result = new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["base"] = client.BaseAddress!.ToString(),
            ["token"] = client.DefaultRequestHeaders.Authorization!.Parameter!,
            ["sameLoader"] = ReferenceEquals(loader, Field(f.View, "_coverLoader")).ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
        await (f.ReplaceBrowseAsync()).ConfigureAwait(true);
        Layout(f.Window);
        result["replaced"] = (!ReferenceEquals(loader, Field(f.View, "_coverLoader"))).ToString(global::System.Globalization.CultureInfo.CurrentCulture);
        result["oldDisposed"] = Disposed(loader).ToString(global::System.Globalization.CultureInfo.CurrentCulture);
        return result;
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "grid">The unchanged grid contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario12(DesktopFixture f, ListBox grid)
    {
        f.Browse.Items.Clear();
        f.Browse.Items.Add(new GameGroup("Grouped game", [new(1, "Grouped game", "bad.txt", "c64", null, null, false), new(2, "Grouped game", "good.d64", "c64", null, null, true)]));
        Layout(f.Window);
        grid.SelectedIndex = 0;
        Layout(f.Window);
        string[] texts = grid.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").ToArray();
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["title"] = texts.FirstOrDefault(t => string.Equals(t, "Grouped game", global::System.StringComparison.Ordinal)) ?? "missing",
            ["subtitle"] = texts.FirstOrDefault(t => string.Equals(t, "2 variants", global::System.StringComparison.Ordinal)) ?? "missing",
            ["primary"] = f.Browse.SelectedGroup?.Primary.Id.ToString(global::System.Globalization.CultureInfo.CurrentCulture) ?? "null"
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "scenario">The unchanged scenario contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario13(DesktopFixture f, string scenario)
    {
        f.Tabs.SelectedIndex = 1;
        Layout(f.Window);
        var listsRail = (ListBox)Field(f.Lists, "_collectionsList")!;
        listsRail.SelectedItem = listsRail.Items.Cast<LibraryCollection>().Single(c => c.Id == 2);
        Layout(f.Window);
        f.Tabs.SelectedIndex = 0;
        Layout(f.Window);
        var libraryRail = (ListBox)Field(f.View, "_collectionsList")!;
        libraryRail.SelectedItem = f.Vm.Collections!.Collections.Single(c => c.Id == 1);
        Layout(f.Window);
        if (string.Equals(scenario, "repeat-navigation", global::System.StringComparison.Ordinal))
        {
            f.Tabs.SelectedIndex = 0;
            Layout(f.Window);
            libraryRail.SelectedItem = f.Vm.Collections.Collections.Single(c => c.Id == 1);
            Layout(f.Window);
            return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
            {
                ["tab"] = f.Tabs.SelectedIndex.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
                ["visible"] = (listsRail.SelectedItem as LibraryCollection)?.Id.ToString(global::System.Globalization.CultureInfo.CurrentCulture) ?? "null"
            };
        }

        var result = new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["tab"] = f.Tabs.SelectedIndex.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["visible"] = (listsRail.SelectedItem as LibraryCollection)?.Id.ToString(global::System.Globalization.CultureInfo.CurrentCulture) ?? "null",
            ["selected"] = f.Vm.Collections.SelectedCollection?.Id.ToString(global::System.Globalization.CultureInfo.CurrentCulture) ?? "null",
            ["members"] = string.Join(',', f.Vm.ListMemberTiles.Select(t => t.Id))
        };
        Click(f.Lists.GetVisualDescendants().OfType<Button>().Single(b => string.Equals(b.Content?.ToString(), "Delete", global::System.StringComparison.Ordinal)));
        Layout(f.Window);
        // If the UI offers a confirmation, explicitly accept the named collection.
        var confirm = f.Lists.GetVisualDescendants().OfType<Button>().SingleOrDefault(b => string.Equals(b.Name, "RomMConfirmDelete", global::System.StringComparison.Ordinal));
        if (confirm?.IsVisible == true)
        {
            Click(confirm);
            Layout(f.Window);
        }

        result["deleted"] = string.Join(',', f.Collections.Deleted);
        return result;
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario14(DesktopFixture f)
    {
        var input = ControlNamed<TextBox>(f.View, "RomMNewList");
        input.Text = "fail";
        input.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Layout(f.Window);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["status"] = ControlNamed<TextBlock>(f.View, "RomMStatus").Text!,
            ["enabled"] = input.IsEnabled.ToString(global::System.Globalization.CultureInfo.CurrentCulture),
            ["createCalls"] = f.Collections.Creates.ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <param name = "grid">The unchanged grid contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static Dictionary<string, string> ObserveDesktopScenario15(DesktopFixture f, ListBox grid)
    {
        grid.SelectedIndex = 0;
        Layout(f.Window);
        Property(f.Vm, "SelectedDetail", new RomDetailViewModel(new RomDetail(999, "wrong", null, "c64", null, [], []), f.Collections));
        ((ComboBox)Field(f.View, "_listPicker")!).SelectedItem = f.Vm.Collections!.Collections[0];
        Click((Button)Field(f.View, "_addToList")!);
        Layout(f.Window);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["name"] = ((TextBlock)Field(f.View, "_detailName")!).Text!,
            ["addCalls"] = f.Collections.Adds.ToString(global::System.Globalization.CultureInfo.CurrentCulture)
        };
    }

    /// <summary>2026-12-12: Preserve this desktop contract scenario's control operations, observation values and ordering.</summary>
    /// <param name = "f">The unchanged f contract input.</param>
    /// <returns>The unchanged contract operation or observed result.</returns>
    /// <remarks>2026-12-13: FR-ROMM-AVUI-001/ac-01, ac-03, ac-04; FR-ROMM-COVER-001/ac-01, ac-03, ac-04. Retain the existing production binding, same shared assertions, original UI context and lifetime order in the separate integration project; no acceptance claim.</remarks>
    private static async Task<Dictionary<string, string>> ObserveDesktopScenario16Async(DesktopFixture f)
    {
        var deferred = new TaskCompletionSource<RomDetail>();
        f.Gateway.Deferred = deferred;
        Task first = f.Vm.LoadListMembersAsync(f.Vm.Collections!.Collections[0]);
        Task second = f.Vm.LoadListMembersAsync(f.Vm.Collections.Collections[1]);
        await (second).ConfigureAwait(true);
        deferred.SetResult(new RomDetail(1, "old", null, "c64", null, [], []));
        await (first).ConfigureAwait(true);
        return new Dictionary<string, string>(global::System.StringComparer.Ordinal)
        {
            ["members"] = string.Join(',', f.Vm.ListMemberTiles.Select(t => t.Id)),
            ["selectedTile"] = f.Vm.SelectedListTile?.Id.ToString(global::System.Globalization.CultureInfo.CurrentCulture) ?? "null"
        };
    }
}
