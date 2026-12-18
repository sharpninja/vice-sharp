using Xunit;

namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Retains the original independent expected data and all nineteen row identities.</summary>
/// <remarks>2026-12-12: FR-ROMM-AVUI-001; FR-ROMM-COLLECT-001; FR-ROMM-COVER-001. Earlier analyzer maintenance preserved fixture data and mappings. 2026-12-13: Relocated unchanged expected expressions for the approved unit/integration provider separation; no acceptance change.</remarks>
internal static class HeadsContractData
{
internal static readonly string[] RequiredControls =
    ["RomMLibraryRail", "RomMGameGrid", "RomMStatus", "RomMSearch", "RomMServers", "RomMDetailCover", "RomMNewList"];

internal static readonly string[] RequiredActions =
    ["Connect", "Scan LAN", "Recents", "Load more", "Attach + play", "Attach", "All games", "CSDb discovery"];

public static TheoryData<string> DesktopCases => new()
    {
        "grid", "tab", "credentials", "tiles", "collections", "repeat-navigation",
        "collection-failure", "detail-guard", "auto-connect", "loader", "loader-invalid",
        "list-race", "grid-resize", "grid-keyboard", "delete-guard", "collection-create", "tile-page-boundary",
        "grid-scroll-focus", "tile-layout",
    };

internal static Dictionary<string, string> ScriptedObservation(string scenario) => scenario switch
    {
        "grid" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["initial"] = "6", ["paged"] = "6", ["items"] = "180", ["oldPending"] = "0", ["last"] = "179" },
        "grid-resize" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["narrow"] = "4", ["wide"] = "12", ["empty"] = "0", ["last"] = "59" },
        "grid-keyboard" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["right"] = "1", ["end"] = "59", ["home"] = "0" },
        "grid-scroll-focus" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["unrealized"] = "True", ["focusRetained"] = "True", ["right"] = "4", ["visible"] = "True" },
        "tile-layout" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["normalFits"] = "True", ["longFits"] = "True" },
        "tab" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["selected"] = "3", ["primary"] = "4", ["attach"] = "True", ["sameLoader"] = "True", ["closedDisposed"] = "True" },
        "credentials" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["base"] = "http://127.0.0.1:9/", ["token"] = "contract-token", ["sameLoader"] = "True", ["replaced"] = "True", ["oldDisposed"] = "True" },
        "tiles" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["title"] = "Grouped game", ["subtitle"] = "2 variants", ["primary"] = "2" },
        "collections" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["tab"] = "1", ["visible"] = "1", ["selected"] = "1", ["members"] = "1,2", ["deleted"] = "1" },
        "repeat-navigation" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["tab"] = "1", ["visible"] = "1" },
        "collection-failure" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["status"] = "Library operation failed: synthetic create failure", ["enabled"] = "True", ["createCalls"] = "1" },
        "detail-guard" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["name"] = "", ["addCalls"] = "0" },
        "auto-connect" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["before"] = "0", ["after"] = "1", ["return"] = "1" },
        "loader" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["auth"] = "http://server.invalid/root/cover.png|Bearer contract-token", ["anon"] = "http://cdn.invalid/cover.png|", ["requests"] = "2", ["disposed"] = "2", ["malformed"] = "null", ["canceled"] = "null" },
        "loader-invalid" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["rejected"] = "3", ["absolutePathRequests"] = "0" },
        "list-race" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["members"] = "3", ["selectedTile"] = "null" },
        "delete-guard" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["mismatchDeletes"] = "0", ["missingDeletes"] = "0" },
        "collection-create" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["text"] = "", ["enabled"] = "True", ["newName"] = "New collection", ["createCalls"] = "1" },
        "tile-page-boundary" => new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["before"] = "60 variants", ["after"] = "120 variants", ["selected"] = "0" },
        _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
    };
}
