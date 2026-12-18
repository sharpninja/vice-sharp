using ViceSharp.Abstractions;

namespace ViceSharp.Architectures.C64;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): FR-PRF-001 ac-08. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
public static class C64SystemCoreDefinitions
{
    /// <summary>
    /// Build the default core policy for the selected x64sc board.
    /// 2026-11-28, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
    /// Select the source-ordered clock and stock translated instruction
    /// fetch on all C64 profiles after the staged timing and restore gates.
    /// </summary>
    /// <param name="board">The selected C64 board model.</param>
    /// <param name="keyboardEnabled">Whether the board connects the keyboard matrix.</param>
    /// <param name="cartridgeBootExpected">Whether the selected board expects cartridge boot.</param>
    /// <returns>The profile's default CPU and device policy.</returns>
    public static C64SystemCoreDefinition ForProfile(
        C64BoardModel board,
        bool keyboardEnabled,
        bool cartridgeBootExpected)
    {
        var pla = board == C64BoardModel.Ultimax
            ? C64PlaPolicy.Ultimax
            : cartridgeBootExpected ? C64PlaPolicy.CartridgeRequired : C64PlaPolicy.Standard;

        var bus = board switch
        {
            C64BoardModel.SX64 => C64BusPolicy.Portable,
            C64BoardModel.Ultimax => C64BusPolicy.Max,
            C64BoardModel.C64GS => C64BusPolicy.GameSystem,
            _ => C64BusPolicy.Standard
        };
        var tapePortConnected = board is not (C64BoardModel.SX64 or C64BoardModel.C64GS);
        var iecBusConnected = board is not (C64BoardModel.Ultimax or C64BoardModel.C64GS);
        var cia2Connected = board is not C64BoardModel.Ultimax;

        var id = $"x64sc:{board.ToString().ToLowerInvariant()}:{pla.ToString().ToLowerInvariant()}";
        var traits = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["board"] = board.ToString(),
            ["pla"] = pla.ToString(),
            ["bus"] = bus.ToString(),
            ["tapePort"] = tapePortConnected ? "connected" : "absent",
            ["iecBus"] = iecBusConnected ? "connected" : "absent",
            ["cia2"] = cia2Connected ? "connected" : "absent"
        };

        return new C64SystemCoreDefinition(
            id,
            $"{board} system core",
            board,
            pla,
            bus,
            keyboardEnabled,
            tapePortConnected,
            iecBusConnected,
            cia2Connected,
            cartridgeBootExpected,
            traits)
        {
            UseStagedCpu = true,
            UsePackedInstructionFetch = true
        };
    }
}
