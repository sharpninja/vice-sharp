using System;
using System.IO;
using System.Linq;
using System.Text;
using ViceSharp.Monitor;
using Xunit;

namespace ViceSharp.TestHarness;

/// <summary>
/// Integration probe that disassembles the decrunched Pieces of Light IRQ handler
/// from the retained snapshot with the managed disassembler.
/// 2026-11-23: retain the portable R16 host-lane probe as supplementary
/// real-code evidence for FR-MON-001/ac-01 and TEST-MON-001.
/// </summary>
[Trait("Category", "Integration")]
public sealed class LiveHandlerTraceTests
{
    private readonly ITestOutputHelper _out;
    public LiveHandlerTraceTests(ITestOutputHelper output) => _out = output;

    /// <summary>
    /// FR-MON-001/ac-01 and TEST-MON-001, R16 supplementary real-code evidence.
    /// Use case: exploratory trace - locate the C64MEM RAM image inside the retained
    /// Pieces-of-Light .vsf, follow the $0314/$0315 CINV vector, and disassemble the live
    /// (decrunched) IRQ handler with <c>Mos6502Disassembler</c>, proving the in-house
    /// disassembler handles real demo code that the earlier partial stub could not.
    /// Acceptance: the C64MEM module is found in the snapshot (module walk throws
    /// otherwise) and the straight-line walk of up to 64 instructions from the vector
    /// decodes via OpcodeLength/Decode without desync or exception, stopping at RTI or
    /// JMP; the listing and VIC registers are written to test output.
    /// </summary>
    [Fact]
    public void Trace_LiveIrqHandler_FromUserSnapshot()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "vice-snapshot-20260630171307.vsf");
        Assert.True(File.Exists(path), $"Missing test fixture: {path}");

        var b = File.ReadAllBytes(path);
        int c64mem = FindModuleData(b, "C64MEM");
        int ramBase = c64mem + 4; // C64MEM: port0, port1, 2x reserved, then 64K RAM
        byte Peek(ushort a) => b[ramBase + a];

        ushort vec = (ushort)(Peek(0x0314) | (Peek(0x0315) << 8));
        byte d011 = Peek(0xD011), d016 = Peek(0xD016), d018 = Peek(0xD018), d012 = Peek(0xD012);
        _out.WriteLine($"IRQ $0314 -> ${vec:X4}   D011={d011:X2} D012={d012:X2} D016={d016:X2} D018={d018:X2}");
        _out.WriteLine("---- live handler disassembly (vice# Mos6502Disassembler) ----");

        ushort pc = vec;
        for (int i = 0; i < 64; i++)
        {
            var op = Peek(pc);
            var len = Mos6502Disassembler.OpcodeLength(op);
            var bytes = string.Join(" ", Enumerable.Range(0, len).Select(k => Peek((ushort)(pc + k)).ToString("X2")));
            _out.WriteLine($"{pc:X4}  {bytes,-9}{Mos6502Disassembler.Decode(pc, Peek)}");
            pc = (ushort)(pc + len);
            if (op == 0x40 || op == 0x4C) break; // RTI or JMP - end of straight-line run
        }
    }

    /// <summary>Finds the original VSF module data offset using ordinal module-name equality.</summary>
    /// <param name="b">Original snapshot bytes and framing.</param>
    /// <param name="name">The module name matched with the original ordinal semantics.</param>
    /// <returns>The original module data offset.</returns>
    /// <exception cref="InvalidOperationException">The original module walk cannot find the requested name.</exception>
    /// <remarks>2026-12-13, FR-MON-001/ac-01 and TEST-MON-001. Make the existing string operator's ordinal semantics explicit while preserving module order, bytes, bounds, returned lengths and errors. Supplementary monitor evidence only; no acceptance change.</remarks>
    private static int FindModuleData(byte[] b, string name)
    {
        int pos = 58;
        while (pos + 22 <= b.Length)
        {
            var moduleName = Encoding.ASCII.GetString(b, pos, 16).TrimEnd('\0', ' ');
            uint size = BitConverter.ToUInt32(b, pos + 18);
            if (string.Equals(moduleName, name, StringComparison.Ordinal)) return pos + 22;
            if (size < 22 || pos + (int)size > b.Length) break;
            pos += (int)size;
        }
        throw new InvalidOperationException($"Module '{name}' not found.");
    }
}
