using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-fetch/ac-repeat and the
    /// other eleven JAM opcodes. Exercise their pinned packed refetch
    /// with stable, two-clock replacement, and three-clock replacement.
    /// </summary>
    public static TheoryData<byte, byte, int> PackedJamCases
    {
        get
        {
            var data = new TheoryData<byte, byte, int>();
            foreach (var pair in JamCases)
            {
                var opcode = (byte)pair[0];
                var replacement = (byte)pair[1];
                data.Add(opcode, replacement, 0);
                data.Add(opcode, replacement, 10);
                data.Add(opcode, replacement, replacement == 0xAD ? 12 : 11);
            }
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-fetch/ac-repeat.
    /// Use case: Simulate VICE packed JAM capture around a timed live replacement.
    /// Acceptance: Reject a rolled-back or omitted clock, a recapture during
    /// a hold, a mapped read, the wrong width, and loss of the saved JAM.
    /// </summary>
    [Theory]
    [MemberData(nameof(PackedJamCases))]
    public void JamPacked_source_assertions_reject_wrong_mocks(byte opcode, byte replacement, int holdClock)
    {
        List<PackedJamGate> mocked = [];
        var memory = new byte[] { opcode, 0x71, 0x85 };
        byte? saved = null;
        for (var pass = 0; pass < 2; pass++)
        {
            var clocks = 2;
            for (var slot = 0; slot < clocks; slot++)
            {
                var now = 7 + mocked.Count;
                if (pass == 1 && slot == 0 && now != holdClock)
                    memory[0] = replacement;
                if (now == holdClock)
                {
                    mocked.Add(new(now, null, false, saved, JamStart));
                    now++;
                    memory[0] = slot == 0 ? replacement : replacement == 0xAD ? (byte)0xA9 : (byte)0xAD;
                }
                uint? packet = null;
                if (slot == 0)
                {
                    packet = (uint)(memory[0] | memory[1] << 8 | memory[2] << 16);
                    clocks = memory[0] == 0xAD ? 3 : 2;
                }
                mocked.Add(new(now, packet, false, saved, JamStart));
            }
            saved ??= memory[0];
            mocked.Add(new(7 + mocked.Count, null, false, saved, JamStart));
        }
        var expected = ExpectedPackedJam(opcode, replacement, holdClock);
        AssertPackedJam(expected, mocked);
        Assert.ThrowsAny<XunitException>(() => AssertPackedJam(expected, mocked.Skip(1)));
        var wrong = mocked.ToArray();
        wrong[2] = wrong[2] with { Clock = wrong[2].Clock - 2 };
        Assert.ThrowsAny<XunitException>(() => AssertPackedJam(expected, wrong));
        wrong[2] = mocked[2] with { MappedTransfer = true };
        Assert.ThrowsAny<XunitException>(() => AssertPackedJam(expected, wrong));
        wrong[2] = mocked[2];
        wrong[^2] = wrong[^2] with { Capture = 0x857100u | replacement };
        Assert.ThrowsAny<XunitException>(() => AssertPackedJam(expected, wrong));
        wrong[^2] = mocked[^2];
        wrong[^1] = wrong[^1] with { Saved = null, Cpu = JamStart with { Pc = JamPc + 2 } };
        Assert.ThrowsAny<XunitException>(() => AssertPackedJam(expected, wrong));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-fetch/ac-repeat.
    /// Use case: Run the same packed JAM rows through the actual CPU and bus.
    /// Acceptance: Retain the first opcode, finish the elapsed fetch slots
    /// and idle cycle, and capture the live refetch only on its granted clock.
    /// </summary>
    [Theory]
    [MemberData(nameof(PackedJamCases))]
    public void JamPacked_clocked_sequences_match_source(byte opcode, byte replacement, int holdClock)
    {
        var expected = ExpectedPackedJam(opcode, replacement, holdClock);
        var (bus, ram) = PrepareJamBus(opcode);
        uint? captured = null;
        bus.ConnectPackedInstructionReader(ram, address => address == JamPc, address =>
        {
            Assert.Null(captured);
            captured = ReadSuccessorPacket(ram, address);
            return captured.Value;
        });
        var mapped = false;
        var cpu = new Mos6502(new C64CpuBusCapture(bus, _ => mapped = true))
        {
            PC = JamStart.Pc, A = JamStart.A, X = JamStart.X, Y = JamStart.Y,
            S = JamStart.S, P = JamStart.P
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        if (holdClock != 0)
            clock.Register(new MappedFetchHold(clock, holdClock));
        var engine = new Mos6502.CycleExecution(cpu, _ => mapped = true);
        clock.RegisterStagedCpu(engine);
        var observed = new List<PackedJamGate>();
        foreach (var row in expected)
        {
            if (row.Clock == 10 && holdClock != 10)
                ram.Write(JamPc, replacement);
            captured = null;
            mapped = false;
            clock.Step();
            observed.Add(new(clock.TotalCycles, captured, mapped, engine.CaptureReplayState().JammedOpcode,
                new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P)));
            if (clock.TotalCycles == holdClock)
                ram.Write(JamPc, holdClock == 10 ? replacement : replacement == 0xAD ? (byte)0xA9 : (byte)0xAD);
        }
        AssertPackedJam(expected, observed);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-repeat. Keep packet, typed or physical access, and saved opcode distinct.</summary>
    private sealed record PackedJamGate(long Clock, uint? Capture, bool MappedTransfer, byte? Saved, Registers Cpu);

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-fetch/ac-repeat. Pin the FETCH_OPCODE and one-clock continue sequence.</summary>
    private static PackedJamGate[] ExpectedPackedJam(byte opcode, byte replacement, int holdClock)
    {
        var first = new PackedJamGate(7, 0x857100u | opcode, false, null, JamStart);
        var idle = first with { Clock = 9, Capture = null, Saved = opcode };
        var refetch = idle with { Clock = holdClock == 10 ? 11 : 10, Capture = 0x857100u | replacement };
        var last = replacement == 0xAD ? 12 : 11;
        var rows = new List<PackedJamGate> { first, first with { Clock = 8, Capture = null }, idle, refetch };
        for (var gate = 11; gate <= last; gate++)
            rows.Add(idle with { Clock = holdClock == 10 || holdClock == gate ? gate + 1 : gate });
        if (holdClock > 0)
            rows.Insert(holdClock - 7, idle with { Clock = holdClock });
        rows.Add(idle with { Clock = last + (holdClock == 0 ? 1 : 2) });
        return [.. rows];
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-fetch/ac-repeat. Use the same sequence assertion against both providers.</summary>
    private static void AssertPackedJam(IEnumerable<PackedJamGate> expected, IEnumerable<PackedJamGate> actual) =>
        Assert.Equal(expected, actual);
}
