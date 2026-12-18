namespace ViceSharp.Peripherals.C64;

/// <summary>
/// Decision made before the host's PHI2 access.
/// 2026-11-26, TR-REU1764-C64-001 ac-clock-ownership.
/// </summary>
internal enum Reu1764BusAction
{
    Pass,
    Start,
    Transfer,
    Hold,
    Finish
}
