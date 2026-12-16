using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and FR-MOS6510-OP-JMP-ABS-001 ac-direct-target.
    /// Use case: Execute near the end of the current direct fetch bank.
    /// Acceptance: INC_PC keeps the saved translation. JUMP chooses a new
    /// window only when needed. Reset imports the vector with invalidated limits.
    /// </summary>
    /// <param name="scenario">The source-derived fetch scenario.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    [Theory]
    [InlineData("linear")]
    [InlineData("jump")]
    [InlineData("jump-within")]
    [InlineData("branch")]
    [InlineData("nmi")]
    [InlineData("reset")]
    [InlineData("restore")]
    public void FetchBankLifecycle_source_assertions_reject_wrong_mocks(string scenario)
    {
        var actual = new List<string>();
        ushort begin = 0x8000;
        ushort end = 0x9FFD;
        byte opcode = BankLifecycleOpcode(scenario);
        long clk = 7;
        ScriptFetchBankLifecycle(scenario, opcode, ref clk, actual, Fetch, Rebase);
        AssertBankLifecycle(scenario, actual);
        Assert.ThrowsAny<XunitException>(() => AssertBankLifecycle(scenario, actual.Skip(1)));
        Assert.ThrowsAny<XunitException>(() => AssertBankLifecycle(scenario, actual.Append("15 translate A000")));
        Assert.ThrowsAny<XunitException>(() => AssertBankLifecycle(scenario,
            actual.Select(row => row.Replace(" pack ", " read ", StringComparison.Ordinal))));

        void Fetch(ushort pc, byte op, byte first, byte second, long clock)
        {
            if (pc >= begin && pc < end)
                actual.Add($"{clock} pack {pc:X4} {second:X2}{first:X2}{op:X2}");
            else
            {
                actual.Add($"{clock} read {pc:X4} {op:X2}");
                actual.Add($"{clock + 1} read {pc + 1:X4} {first:X2}");
            }
        }

        void Rebase(ushort target, bool force, long clock)
        {
            actual.Add($"{clock} jump {target:X4} {force}");
            if (!force && target >= begin && target < end)
                return;
            begin = 0xA000;
            end = 0xBFFD;
            actual.Add($"{clock} translate {target:X4}");
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
    /// Use case: Drive the actual shared bus and clocked CPU through the same
    /// cached window boundaries, transfers and imports as the source mocks.
    /// Acceptance: Match the exact notification, packed capture and mapped read order.
    /// </summary>
    [Theory]
    [InlineData("linear")]
    [InlineData("jump")]
    [InlineData("jump-within")]
    [InlineData("branch")]
    [InlineData("nmi")]
    [InlineData("reset")]
    [InlineData("restore")]
    public void FetchBankLifecycle_clocked_sequences_match_source(string scenario)
    {
        var actual = new List<string>();
        ushort begin = 0x8000;
        ushort end = 0x9FFD;
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        var ram = new SimpleRam();
        ram.Write(0x9000, 0xEA);
        ram.Write(0x9FFC, BankLifecycleOpcode(scenario));
        ram.Write(0x9FFD, scenario switch { "branch" => 2, "linear" => 0xEA, _ => 0 });
        ram.Write(0x9FFE, scenario switch { "jump-within" => 0x90, "jump" => 0xA0, _ => 0xEA });
        ram.Write(0x9FFF, 0xEA);
        ram.Write(0xA000, 0xEA);
        ram.Write(0xFFFB, 0xA0);
        ram.Write(0xFFFD, 0xA0);

        var bus = ArchitectureBuilder.CreateMachineBus(null);
        bus.RegisterDevice(ram);
        bus.ConnectPackedInstructionReader(ram, address => address >= begin && address < end, address =>
        {
            var bytes = (uint)(ram.Peek(address) | ram.Peek((ushort)(address + 1)) << 8 |
                ram.Peek((ushort)(address + 2)) << 16);
            actual.Add($"{clock.TotalCycles} pack {address:X4} {bytes:X6}");
            return bytes;
        }, (target, force) =>
        {
            actual.Add($"{clock.TotalCycles} jump {target:X4} {force}");
            if (!force && target >= begin && target < end)
                return;
            begin = 0xA000;
            end = 0xBFFD;
            actual.Add($"{clock.TotalCycles} translate {target:X4}");
        });
        var cpu = new Mos6502(new C64CpuBusCapture(bus, item =>
            actual.Add($"{clock.TotalCycles} {(item.IsWrite ? "write" : "read")} {item.Address:X4} {item.Data:X2}")))
        {
            PC = 0x9FFC, P = 0x25, S = 0xF7
        };
        var execution = new Mos6502.CycleExecution(cpu);
        clock.RegisterStagedCpu(execution);
        switch (scenario)
        {
            case "nmi":
                execution.SelectHardwareInterrupt = () => Mos6502.CycleExecution.HardwareInterrupt.Nmi;
                break;
            case "reset":
                execution.ReadResetVector();
                break;
            case "restore":
                cpu.PC = 0xA000;
                execution.RestartFromRestoredRegisters();
                break;
        }
        var elapsed = scenario switch
        {
            "linear" => 9, "nmi" => 8, "branch" => 5, "reset" or "restore" => 1, _ => 4
        };
        clock.Step(elapsed);
        AssertBankLifecycle(scenario, actual);
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Select the instruction at the last direct address.</summary>
    private static byte BankLifecycleOpcode(string scenario) => scenario switch
    {
        "jump" or "jump-within" => 0x4C,
        "branch" => 0xD0,
        _ => 0xEA
    };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05.
    /// Pinned mainc64cpu.c JUMP and non-DTV 6510dtvcore.c INC_PC and DO_INTERRUPT.
    /// </summary>
    /// <param name="scenario">The source-derived fetch scenario.</param>
    /// <param name="actual">The observed ordered rows.</param>
    /// <exception cref="ArgumentOutOfRangeException">The original fixture rejects an unsupported scenario.</exception>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Explicit options and private helper extraction preserve the original source-derived inputs, observations, assertions and negative controls; no acceptance is implied.</remarks>
    private static void AssertBankLifecycle(string scenario, IEnumerable<string> actual)
    {
        string[] expected = scenario switch
        {
            "linear" =>
                ["7 pack 9FFC EAEAEA", "9 read 9FFD EA", "10 read 9FFE EA", "11 read 9FFE EA",
                    "12 read 9FFF EA", "13 read 9FFF EA", "14 read A000 EA", "15 read A000 EA"],
            "jump" =>
                ["7 pack 9FFC A0004C", "10 jump A000 False", "10 translate A000", "10 pack A000 0000EA"],
            "jump-within" => ["7 pack 9FFC 90004C", "10 jump 9000 False", "10 pack 9000 0000EA"],
            "branch" =>
                ["7 pack 9FFC EA02D0", "9 read 9FFE EA", "10 read 9F00 00", "11 jump A000 False",
                    "11 translate A000", "11 pack A000 0000EA"],
            "nmi" =>
                ["7 read 9FFC EA", "8 read 9FFC EA", "9 write 01F7 9F", "10 write 01F6 FC", "11 write 01F5 25",
                    "12 read FFFA 00", "13 read FFFB A0", "14 jump A000 False", "14 translate A000", "14 pack A000 0000EA"],
            "reset" =>
                ["6 read FFFC 00", "6 read FFFD A0", "6 jump A000 True", "6 translate A000", "7 pack A000 0000EA"],
            "restore" => ["6 jump A000 True", "6 translate A000", "7 pack A000 0000EA"],
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        Assert.Equal(expected, actual, global::System.StringComparer.Ordinal);
    }

    /// <summary>Runs the original bank-lifecycle script through callbacks that retain their original shared bank cells.</summary>
    /// <param name="opcode">The fixture opcode.</param>
    /// <param name="Rebase">The original captured bank-rebase callback.</param>
    /// <param name="scenario">The fetch-bank scenario.</param>
    /// <param name="actual">The original observation list.</param>
    /// <param name="Fetch">The original captured fetch callback.</param>
    /// <param name="clk">The original scripted clock cell.</param>
    /// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-01 and TR-CYCLE-001 ac-04: Extract the existing source-derived fixture block without changing its observations or assertions.</remarks>
    private static void ScriptFetchBankLifecycle(string scenario, byte opcode, ref long clk, List<string> actual, Action<ushort, byte, byte, byte, long> Fetch, Action<ushort, bool, long> Rebase)
    {
        if (global::System.String.Equals(scenario, "restore", global::System.StringComparison.Ordinal))
        {
            Rebase(0xA000, true, 6);
            Fetch(0xA000, 0xEA, 0, 0, clk);
        }
        else if (global::System.String.Equals(scenario, "reset", global::System.StringComparison.Ordinal))
        {
            actual.Add("6 read FFFC 00");
            actual.Add("6 read FFFD A0");
            Rebase(0xA000, true, 6);
            Fetch(0xA000, 0xEA, 0, 0, clk);
        }
        else if (global::System.String.Equals(scenario, "nmi", global::System.StringComparison.Ordinal))
        {
            for (var i = 0; i < 2; i++)
                actual.Add($"{clk++} read 9FFC {opcode:X2}");
            actual.Add($"{clk++} write 01F7 9F");
            actual.Add($"{clk++} write 01F6 FC");
            actual.Add($"{clk++} write 01F5 25");
            actual.Add($"{clk++} read FFFA 00");
            actual.Add($"{clk++} read FFFB A0");
            Rebase(0xA000, false, clk);
            Fetch(0xA000, 0xEA, 0, 0, clk);
        }
        else
        {
            byte low = global::System.String.Equals(scenario, "branch", global::System.StringComparison.Ordinal) ? (byte)2 : global::System.String.Equals(scenario, "linear", global::System.StringComparison.Ordinal) ? (byte)0xEA : (byte)0;
            byte high = global::System.String.Equals(scenario, "jump-within", global::System.StringComparison.Ordinal) ? (byte)0x90 : global::System.String.Equals(scenario, "jump", global::System.StringComparison.Ordinal) ? (byte)0xA0 : (byte)0xEA;
            Fetch(0x9FFC, opcode, low, high, clk);
            if (global::System.String.Equals(scenario, "linear", global::System.StringComparison.Ordinal))
            {
                var next = 0x9FFD;
                while (next < 0xA000)
                {
                    Fetch((ushort)next, 0xEA, 0xEA, 0xEA, clk += 2);
                    next++;
                }
                actual.Add("15 read A000 EA");
            }
            else
            {
                clk += 3;
                if (global::System.String.Equals(scenario, "branch", global::System.StringComparison.Ordinal))
                {
                    actual.Add("9 read 9FFE EA");
                    actual.Add("10 read 9F00 00");
                    clk = 11;
                }
                var target = global::System.String.Equals(scenario, "jump-within", global::System.StringComparison.Ordinal) ? (ushort)0x9000 : (ushort)0xA000;
                Rebase(target, false, clk);
                Fetch(target, 0xEA, 0, 0, clk);
            }
        }
    }

}
