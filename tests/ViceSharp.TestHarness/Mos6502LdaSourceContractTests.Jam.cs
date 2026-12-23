using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record JamObservation(Observation Cpu, int Elapsed, byte? LatchedOpcode,
        int HostSelections, bool Interrupted);

    /// <summary>
    /// 2026-12-19. Exercise all JAM dispatch bytes and the native fetch profiles,
    /// including a mapped memory change at the first jam address.
    /// </summary>
    public static IEnumerable<object[]> JamSourceCases()
    {
        byte[] opcodes = [0x02, 0x12, 0x22, 0x32, 0x42, 0x52, 0x62, 0x72, 0x92, 0xB2, 0xD2, 0xF2];
        (string Board, bool Packed, bool Wrap)[] profiles =
        [
            ("1541", false, false), ("1541", false, true),
            ("vic20", false, false), ("vic20", false, true),
            ("vic20ntsc", false, false), ("vic20ntsc", false, true),
            ("vic20", true, false), ("vic20ntsc", true, false)
        ];
        foreach (var opcode in opcodes)
        foreach (var (board, packed, wrap) in profiles)
        {
            // The disabled 1541 trap sentinel is tested by the separate ac-drive-disabled-trap-ffff matrix.
            if (opcode == 0x02 && wrap && string.Equals(board, "1541", StringComparison.Ordinal))
                continue;
            yield return [opcode, board, packed, wrap, (byte)0];
            if (!packed)
            {
                yield return [opcode, board, packed, wrap, (byte)0xEA];
                yield return [opcode, board, packed, wrap, (byte)0x4C];
            }
        }
    }

    /// <summary>
    /// 2026-12-19. Prove the direct comparator detects missing or misclocked
    /// refetches, dispatch of changed memory, repeat prompts, or interrupt entry.
    /// </summary>
    /// <remarks>
    /// FR-MOS6502-OP-JAM-IMP02-001, TEST-MOS6502-OP-JAM-IMP02-001.
    /// FR-MOS6502-OP-JAM-IMP12-001, TEST-MOS6502-OP-JAM-IMP12-001.
    /// FR-MOS6502-OP-JAM-IMP22-001, TEST-MOS6502-OP-JAM-IMP22-001.
    /// FR-MOS6502-OP-JAM-IMP32-001, TEST-MOS6502-OP-JAM-IMP32-001.
    /// FR-MOS6502-OP-JAM-IMP42-001, TEST-MOS6502-OP-JAM-IMP42-001.
    /// FR-MOS6502-OP-JAM-IMP52-001, TEST-MOS6502-OP-JAM-IMP52-001.
    /// FR-MOS6502-OP-JAM-IMP62-001, TEST-MOS6502-OP-JAM-IMP62-001.
    /// FR-MOS6502-OP-JAM-IMP72-001, TEST-MOS6502-OP-JAM-IMP72-001.
    /// FR-MOS6502-OP-JAM-IMP92-001, TEST-MOS6502-OP-JAM-IMP92-001.
    /// FR-MOS6502-OP-JAM-IMPB2-001, TEST-MOS6502-OP-JAM-IMPB2-001.
    /// FR-MOS6502-OP-JAM-IMPD2-001, TEST-MOS6502-OP-JAM-IMPD2-001.
    /// FR-MOS6502-OP-JAM-IMPF2-001, TEST-MOS6502-OP-JAM-IMPF2-001.
    /// ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts and ac-mock-controls.
    /// </remarks>
    [Theory]
    [MemberData(nameof(JamSourceCases))]
    public void Jam_comparator_rejects_missing_refetch_and_wrong_latch(byte opcode, string board, bool packed,
        bool wrap, byte replacement)
    {
        var expected = ExpectedContinuedJam(opcode, board, packed, wrap, replacement);
        var cpu = expected.Cpu;
        CheckJam(expected, expected with { Cpu = new([.. cpu.Transfers], [.. cpu.ClosingClocks], cpu.Completed) });
        var finalFetch = cpu.Transfers[^1];
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1)] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers, finalFetch] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1),
            finalFetch with { Clock = finalFetch.Clock + 1 }] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1),
            finalFetch with { Kind = Access.DummyRead }] } });
        Reject(expected with { Cpu = cpu with { Transfers = [.. cpu.Transfers.SkipLast(1),
            finalFetch with { Data = finalFetch.Data ^ 1 }] } });
        Reject(expected with { Cpu = cpu with { ClosingClocks = [.. cpu.ClosingClocks.SkipLast(1),
            cpu.ClosingClocks[^1] with { Pc = (ushort)(cpu.Completed.Pc ^ 1) }] } });
        Reject(expected with { Cpu = cpu with { Completed = cpu.Completed with { A = (byte)(cpu.Completed.A ^ 1) } } });
        Reject(expected with { LatchedOpcode = 0xEA });
        Reject(expected with { HostSelections = 2 });
        Reject(expected with { Interrupted = true });
        Reject(expected with { Elapsed = expected.Elapsed + 1 });
        return;

        void Reject(JamObservation wrong) => Assert.ThrowsAny<XunitException>(() => CheckJam(expected, wrong));
    }

    /// <summary>2026-12-19. Compare the same JAM obligations for mocked and CPU-provided observations.</summary>
    private static void CheckJam(JamObservation expected, JamObservation actual)
    {
        CheckNop(expected.Cpu, actual.Cpu);
        Assert.Equal(expected.Elapsed, actual.Elapsed);
        Assert.Equal(expected.LatchedOpcode, actual.LatchedOpcode);
        Assert.Equal(expected.HostSelections, actual.HostSelections);
        Assert.Equal(expected.Interrupted, actual.Interrupted);
    }

    /// <summary>
    /// 2026-12-19. Bind continued JAM through both mapped boards, including physical interrupt input
    /// and the 1541's source timestamps during the fetch it rewinds.
    /// </summary>
    [Theory]
    [MemberData(nameof(JamSourceCases))]
    public void Jam_on_shared_board_matches_pinned_Vice(byte opcode, string board, bool packed, bool wrap, byte replacement)
    {
        var expected = ExpectedContinuedJam(opcode, board, packed, wrap, replacement);
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var selections = 0;
        var pulse = new LiveNmiFixtureSource();
        Mos6502? cpu = null;
        SystemClock? clock = null;
        var origin = 0L;
        var actual = ObserveSourceBoard(expected.Cpu, board, packed,
            configure: active =>
            {
                cpu = active;
                active.SelectSharedJamHostAction = _ =>
                {
                    selections++;
                    return Mos6502.CycleExecution.JamHostAction.Continue;
                };
            },
            afterCpuTick: (machine, closed) =>
            {
                if (closed != 1)
                    return;
                clock = Assert.IsType<SystemClock>(machine.Clock);
                origin = clock.TotalCycles - 1;
                var role = drive ? DeviceRole.DriveVia : DeviceRole.Via1;
                var source = Assert.IsAssignableFrom<IInterruptSource>(machine.Devices.GetByRole(role));
                var line = Assert.IsType<InterruptLine>(Assert.Single(source.ConnectedLines));
                line.Assert(pulse, origin);
            },
            observeDriveFetchClock: drive);
        Assert.NotNull(cpu);
        Assert.NotNull(clock);
        var interrupted = cpu.DebugInterruptSequenceRemaining != 0 || clock.CaptureInterruptTiming().VicNmiAssertionClock is not null;
        CheckJam(expected, new(actual, checked((int)(clock.TotalCycles - origin)), cpu.SharedJammedOpcode, selections, interrupted));
    }

    /// <summary>
    /// 2026-12-19. Model 6510dtvcore.c:1788-1814,1854-1875 and
    /// 6510core.c:2375-2395,2463-2484. Drive FETCH uses two source addresses
    /// before rewind, even though a continued JAM contributes one elapsed clock.
    /// </summary>
    private static JamObservation ExpectedContinuedJam(byte opcode, string board, bool packed, bool wrap, byte replacement)
    {
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        var pc = wrap ? (ushort)0xFFFF : packed ? (ushort)0xE120 : Start;
        var stride = drive ? 1 : 3;
        State state = new(pc, InitialA, 2, 3, InitialS, 0x61);
        var transfers = new List<Transfer>();
        var elapsed = 0;
        for (var repeat = 0; repeat < 3; repeat++)
        {
            var slot = 1 + elapsed;
            var byteAtPc = replacement != 0 && repeat > 0 ? replacement : opcode;
            if (packed)
                transfers.Add(new(slot, Access.PackedFetch, pc, (uint)(0xC75700 | byteAtPc)));
            else
            {
                transfers.Add(new(slot, Access.MappedFetch, pc, byteAtPc));
                transfers.Add(new(slot + 1, Access.MappedFetch, unchecked((ushort)(pc + 1)), 0x57));
                if (byteAtPc == 0x4C)
                    transfers.Add(new(slot + 2, Access.MappedFetch, unchecked((ushort)(pc + 2)), 0xC7));
            }
            elapsed += stride + (byteAtPc == 0x4C ? 1 : 0);
        }

        return new(new([.. transfers], Enumerable.Repeat(state, elapsed).ToArray(), state), elapsed, opcode, 1, false);
    }
}
