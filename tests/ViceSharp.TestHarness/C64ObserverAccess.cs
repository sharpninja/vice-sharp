using ViceSharp.Abstractions;

namespace ViceSharp.TestHarness;


/// <summary>
/// 2026-11-24, Phase E Step 1, TR-VICE-ORACLE-001 ac-03.
/// The access kinds emitted by the immutable x64sc observer.
/// 2026-11-24, TEST-VICE-001 ac-04. Preserve both dummy directions from
/// the raw native bus record in an exact comparison.
/// </summary>
/// <remarks>2026-12-12: TEST-VICE-001 (ac-03, ac-04); TR-VICE-ORACLE-001 (ac-03, ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
internal enum C64ObserverAccess
{
    Idle,
    Read,
    Write,
    Dummy,
    DummyRead,
    DummyWrite
}
