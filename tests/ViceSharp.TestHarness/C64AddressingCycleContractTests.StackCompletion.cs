using ViceSharp.Chips.Cpu;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04, FR-MOS6510-OP-PLP-IMP-001
    /// ac-irq-mask-transition and FR-MOS6510-OP-RTI-IMP-001 ac-restore-status.
    /// Keep the stack data and any return address independent of the program.
    /// </summary>
    private sealed record StackWitness(byte Opcode, Registers Start, byte Data, ushort Target);

    private static readonly Lazy<StackWitness[]> StackWitnesses = new(() =>
    {
        var cases = StackPaths.Where(row => row.Data.Item1 != 0x20).Select(row =>
        {
            var (opcode, sp, flags, a, data, target, pc) = row.Data;
            return new StackWitness(opcode, new(pc, a, 3, 5, sp, flags), data, target);
        }).ToList();
        cases.Add(new(0x48, new(0xFFFF, 0xFF, 3, 5, 0x00, 0x01), 0, 0));
        cases.Add(new(0x28, new(0xFFFF, 0x65, 3, 5, 0xFF, 0xEF), 0x10, 0));
        cases.Add(new(0x40, new(0xFFFF, 0x65, 3, 5, 0xFD, 0xEF), 0x00, 0x9218));
        cases.Add(new(0x60, new(0xFFFF, 0x65, 3, 5, 0xFE, 0x21), 0, 0x9218));
        return [.. cases];
    });

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04. Exercise every conditional or
    /// mandatory hold position with mapped and valid direct instruction fetches.
    /// </summary>
    public static TheoryData<byte, int, bool, int, bool> StackCompletionCases
    {
        get
        {
            var cases = new TheoryData<byte, int, bool, int, bool>();
            for (var index = 0; index < StackWitnesses.Value.Length; index++)
            {
                var fixture = StackWitnesses.Value[index];
                var source = StackOracle(fixture.Opcode, fixture.Start, fixture.Data, fixture.Target);
                foreach (var packed in new[] { false, true })
                {
                    var successor = source[^1].Transfer.Address;
                    if (packed && (fixture.Start.Pc > 0xFFFC || successor is < 0x0200 or > 0xFFFC))
                        continue;
                    cases.Add(fixture.Opcode, index, packed, 0, false);
                    for (var hold = 7; hold <= source[^1].Clock; hold++)
                    {
                        cases.Add(fixture.Opcode, index, packed, hold, false);
                        cases.Add(fixture.Opcode, index, packed, hold, true);
                    }
                }
            }
            return cases;
        }
    }

    /// <summary>
    /// Use case: Stack Completion source assertions reject wrong mocks.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-PLA-IMP-001 ac-stack-peek/ac-stack-data,
    /// FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition, FR-MOS6510-OP-RTI-IMP-001
    /// ac-restore-status/ac-restore-address and FR-MOS6510-OP-RTS-IMP-001 ac-target.
    /// Verify stack access, held preincrement, PC, published registers and IRQ marker
    /// assertions against the independent software stack model and negative controls.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="witness">Unchanged selected fixture index.</param>
    /// <param name="packed">Whether the unchanged case uses packed instruction fetches.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="mandatory">Unchanged mandatory-hold case flag.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(StackCompletionCases))]
    public void StackCompletion_source_assertions_reject_wrong_mocks(byte opcode, int witness, bool packed,
        int hold, bool mandatory)
    {
        // Both requested hold types have identical source behavior for these bus slots.
        Assert.True(!mandatory || hold != 0);
        var fixture = StackWitnesses.Value[witness];
        Assert.Equal(opcode, fixture.Opcode);
        var pinned = StackOracle(opcode, fixture.Start, fixture.Data, fixture.Target);
        var expected = StackCompletionOracle(pinned, opcode, packed, hold);
        var marks = StackCompletionMarkers(pinned, opcode, hold);
        var (bus, writtenRam) = PrepareStoreBus(pinned);
        var packetRam = PrepareReadCompletionRam(pinned);
        var (scripted, stealable) = ModelStack(opcode, fixture.Start, bus);
        List<ReadCompletionGate> mock = [];
        List<(bool Enables, bool Disables)> markers = [];
        var clock = 7;
        for (var index = 0; index < scripted.Length; index++)
        {
            var gate = scripted[index];
            var successor = index == scripted.Length - 1;
            if (hold == gate.Clock && stealable[index])
            {
                var state = index == 0 ? fixture.Start : scripted[index - 1].Cpu;
                if (successor)
                    state = gate.Cpu;
                else if (IsStackCompletionPull(opcode, hold))
                {
                    state = state with { S = (byte)((state.S + 1) % 256) };
                    if (opcode == 0x40 && hold == 11)
                        state = state with { P = (byte)(scripted[index - 1].Transfer.Data | 0x20) };
                }

                mock.Add(new(clock++, null, null, state));
                var iBefore = (fixture.Start.P / 4) % 2;
                var iAfter = (state.P / 4) % 2;
                markers.Add((opcode == 0x28 && successor && iBefore > iAfter,
                    opcode == 0x28 && successor && iBefore < iAfter));
            }

            var packetPhase = packed && (index < 2 || successor);
            var packet = packetPhase && (index == 0 || successor)
                ? ((ushort, uint)?)(gate.Transfer.Address, ReadSuccessorPacket(packetRam, gate.Transfer.Address)) : null;
            mock.Add(new(clock++, packetPhase ? null : gate.Transfer, packet, gate.Cpu));
            markers.Add((false, false));
        }

        AssertReadCompletion(expected, mock);
        Assert.Equal(marks, markers);
        foreach (var gate in mock)
            if (gate.Bus is { Access: Write } write)
                Assert.Equal(write.Data, writtenRam.Peek(write.Address));
        StackCompletionRejectCorruption(mock, scripted, hold, opcode, markers, marks, Reject);
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, mock.Take(mock.Count - 1)));

        void Reject(int index, ReadCompletionGate bad)
        {
            StackCompletionRejectRow(index, bad, mock, expected);
        }
    }

    /// <summary>
    /// Use case: Stack Completion clocked sequences match source.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition and
    /// FR-MOS6510-OP-RTI-IMP-001 ac-restore-status/ac-restore-address.
    /// Bind the stack gate and marker witnesses to the staged CPU and physical bus.
    /// </summary>
    [Theory]
    [MemberData(nameof(StackCompletionCases))]
    public void StackCompletion_clocked_sequences_match_source(byte opcode, int witness, bool packed,
        int hold, bool mandatory)
    {
        var fixture = StackWitnesses.Value[witness];
        Assert.Equal(opcode, fixture.Opcode);
        var pinned = StackOracle(opcode, fixture.Start, fixture.Data, fixture.Target);
        var expected = StackCompletionOracle(pinned, opcode, packed, hold);
        List<(bool Enables, bool Disables)> markers = [];
        var observed = CaptureReadCompletion(pinned, fixture.Start, packed, hold, expected.Length, mandatory, engine =>
        {
            var state = engine.CaptureReplayState();
            markers.Add((state.LastOpcodeEnablesIrq, state.LastOpcodeDisablesIrq));
        });
        AssertReadCompletion(expected, observed);
        Assert.Equal(StackCompletionMarkers(pinned, opcode, hold), markers);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-RTI-IMP-001 ac-restore-address. Select the preincrement lanes only.</summary>
    private static bool IsStackCompletionPull(byte opcode, int hold) =>
        opcode switch
        {
            0x28 or 0x68 => hold == 10,
            0x40 => hold is >= 10 and <= 12,
            0x60 => hold is 10 or 11,
            _ => false
        };

    /// <summary>2026-11-26, FR-MOS6510-OP-RTI-IMP-001 ac-hold and FR-MOS6510-OP-PLA-IMP-001 ac-stack-data. Hold preincremented SP, before PLA's read can publish A.</summary>
    private static ReadCompletionGate[] StackCompletionOracle(Gate[] pinned, byte opcode, bool packed, int hold)
    {
        var rows = ReadCompletionOracle(pinned, 2, packed, hold);
        if (IsStackCompletionPull(opcode, hold))
        {
            var index = hold - 7;
            var stalled = pinned[index].Cpu with { A = pinned[index - 1].Cpu.A };
            rows[index] = rows[index] with { Cpu = stalled };
        }

        if (packed && opcode is 0x40 or 0x60)
        {
            var first = hold == 7 ? 1 : 0;
            // This fixture leaves the unused third byte at the RAM power-on value.
            // Return successors are outside the opcode packet.
            rows[first] = rows[first] with { Packet = (pinned[0].Cpu.Pc, (uint)(opcode | 0xEA00)) };
        }
        return rows;
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition. The held successor exposes PLP's transition; RTI leaves both markers clear.</summary>
    private static (bool Enables, bool Disables)[] StackCompletionMarkers(Gate[] pinned, byte opcode, int hold)
    {
        var length = pinned.Length + (hold != 0 && pinned[hold - 7].Transfer.Access != Write ? 1 : 0);
        var markers = new (bool, bool)[length];
        if (opcode == 0x28 && hold == pinned[^1].Clock)
        {
            var oldI = (pinned[0].Cpu.P & 4) != 0;
            var newI = (pinned[^1].Cpu.P & 4) != 0;
            markers[hold - 7] = (oldI && !newI, !oldI && newI);
        }
        return markers;
    }
    /// <summary>
    /// Reject the same stack, register, bus and held IRQ-marker corruptions in the original order.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="scripted">Original independently modeled source gates.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="markers">Original independently scripted IRQ markers.</param>
    /// <param name="marks">Unchanged source-derived expected marker observations.</param>
    /// <param name="reject">Original synchronous local rejection callback; it is never retained.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void StackCompletionRejectCorruption(List<ReadCompletionGate> mock, Gate[] scripted,
        int hold, byte opcode, List<(bool Enables, bool Disables)> markers,
        (bool Enables, bool Disables)[] marks, Action<int, ReadCompletionGate> reject)
    {
        for (var index = 0; index < mock.Count; index++)
        {
            var row = mock[index];
            reject(index, row with { Cpu = row.Cpu with { S = (byte)(row.Cpu.S ^ 1) } });
            reject(index, row with { Cpu = row.Cpu with { Pc = (ushort)(row.Cpu.Pc ^ 1) } });
            reject(index, row with { Cpu = row.Cpu with { P = (byte)(row.Cpu.P ^ 0x34) } });
            reject(index, row with { Cpu = row.Cpu with { A = (byte)(row.Cpu.A ^ 1) } });
            if (row.Bus is { } transfer)
            {
                reject(index, row with { Bus = transfer with { Address = (ushort)(transfer.Address ^ 0x100) } });
                reject(index, row with { Bus = transfer with { Data = (byte)(transfer.Data ^ 1) } });
                reject(index, row with { Bus = transfer with { Access = transfer.Access == Read ? DummyRead : Read } });
            }
            else
                reject(index, row with { Bus = scripted[0].Transfer });
        }
        if (hold != 0 && opcode is 0x28 or 0x40)
        {
            var wrong = markers.ToArray();
            var held = wrong[hold - 7];
            wrong[hold - 7] = (!held.Enables, held.Disables);
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(marks, wrong));
            wrong[hold - 7] = (held.Enables, !held.Disables);
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(marks, wrong));
        }
    }

    /// <summary>
    /// Apply the original single-row stack rejection through the unchanged assertion seam.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-PLP-IMP-001 ac-irq-mask-transition.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="index">Original observation row index supplied to the local rejection callback.</param>
    /// <param name="bad">The same deliberately corrupted observation supplied to the original rejection callback.</param>
    /// <param name="mock">Original independently scripted observations, in their existing order.</param>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void StackCompletionRejectRow(int index, ReadCompletionGate bad,
        List<ReadCompletionGate> mock, ReadCompletionGate[] expected)
    {
        var wrong = mock.ToArray();
        wrong[index] = bad;
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
    }

}
