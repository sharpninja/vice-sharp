using ViceSharp.Abstractions;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    /// <summary>
    /// 2026-12-19, TR-SYSTEM-CORE-001 ac-vic20-startup-reset-order.
    /// Initialize the clock for independently supplied opcode fixtures that set their
    /// own CPU and memory state. Native board boot has its own startup test.
    /// </summary>
    private static void StartVic20InstructionFixture(IMachine machine, long? cycle = null)
    {
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        clock.RestoreLegacyPosition(cycle ?? clock.TotalCycles);
    }
}
