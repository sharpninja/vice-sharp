using ViceSharp.Abstractions;

namespace ViceSharp.TestHarness;


/// <summary>
/// 2026-11-24, TEST-VICE-001 ac-04 and TR-CYCLE-001 ac-04. An actual CPU
/// bus transfer with measured direction, address and data.
/// </summary>
/// <remarks>2026-12-12: TEST-VICE-001/ac-04. Extracted into its matching file with declaration tokens, public contract, layout and existing documentation retained; no behavior or acceptance change.</remarks>
internal readonly record struct C64CpuBusTransfer(bool IsWrite, ushort Address, byte Data);
