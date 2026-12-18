using System.Runtime.InteropServices;

namespace ViceSharp.Peripherals.C64;

/// <summary>
/// The host clock's next REU action. A verify lookahead uses the current
/// boundary without consuming an additional clock.
/// 2026-11-26, FR-REU1764-SWAP-001 ac-swap and FR-REU1764-VERIFY-001 ac-mismatch.
/// </summary>
internal enum Reu1764DmaPhase
{
    Inactive,
    Read,
    Write,
    VerifyExtraClock,
    VerifyLookahead
}
