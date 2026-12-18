using ViceSharp.Abstractions;

namespace ViceSharp.TestHarness;


/// <summary>
/// 2026-11-28, TEST-VICE-001 ac-ordered-reset-bus-extras.
/// The direction, address and value of an additional physical transfer on the reset gate.
/// </summary>
/// <param name="Kind">The existing Kind input.</param>
/// <param name="Address">The existing Address input.</param>
/// <param name="Data">The existing Data input.</param>
/// <remarks>2026-12-12: TEST-VICE-001 (ac-ordered-reset-bus-extras). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
internal readonly record struct C64ObserverRawAccess(C64ObserverAccess Kind, ushort Address, byte Data);
