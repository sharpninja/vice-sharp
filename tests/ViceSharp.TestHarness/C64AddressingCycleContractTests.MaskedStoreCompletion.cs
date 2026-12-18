using ViceSharp.Chips.Cpu;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-SHA-INDY-001 ac-pointer/ac-address and
    /// FR-MOS6510-OP-SHA-ABSY-001 ac-address. Fixed independently calculated
    /// provisional and final addresses for page and zero-page boundary cases.
    /// </summary>
    private sealed record MaskedStoreWitness(string Path, ushort Base, byte Index, byte Raw, byte Mask,
        ushort Provisional, ushort Target, byte Pointer);

    private static readonly MaskedStoreWitness[] MaskedStoreWitnesses =
    [
        new("same",         0x4320, 5, 0xA7, 0x04, 0x4325, 0x4325, 0x30),
        new("cross",        0x43FC, 5, 0xA7, 0x04, 0x4301, 0x0401, 0x30),
        new("wrap-address", 0xFFFC, 5, 0xA7, 0x00, 0xFF01, 0x0001, 0x30),
        new("zero-index",   0x4320, 0, 0xA7, 0x04, 0x4320, 0x4320, 0x30),
        new("wide-mask",    0x5AFC, 5, 0xF3, 0x53, 0x5A01, 0x5301, 0x30),
        new("pointer-wrap", 0x43FC, 5, 0xA7, 0x04, 0x4301, 0x0401, 0xFF)
    ];

    /// <summary>
    /// 2026-11-26, TR-CYCLE-001 ac-02/ac-04 and FR-MOS6510-OP-SHA-INDY-001 ac-write.
    /// Include every read and write hold position in the mapped and direct paths.
    /// </summary>
    public static TheoryData<byte, string, string, int, bool> MaskedStoreCompletionCases
    {
        get
        {
            var cases = new TheoryData<byte, string, string, int, bool>();
            foreach (byte opcode in new byte[] { 0x93, 0x9B, 0x9C, 0x9E, 0x9F })
            foreach (var fixture in MaskedStoreWitnesses)
            foreach (var mode in new[] { "mapped", "packed", "wrap" })
            {
                // Pointer high and successor would share RAM at zero in PC-wrap mode.
                if (global::System.String.Equals(fixture.Path, "pointer-wrap", global::System.StringComparison.Ordinal) && (opcode != 0x93 || global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal)))
                    continue;
                cases.Add(opcode, fixture.Path, mode, 0, false);
                for (var hold = 7; hold <= (opcode == 0x93 ? 13 : 12); hold++)
                {
                    cases.Add(opcode, fixture.Path, mode, hold, false);
                    cases.Add(opcode, fixture.Path, mode, hold, true);
                }
            }
            return cases;
        }
    }

    /// <summary>
    /// Use case: Masked Store Completion source assertions reject wrong mocks.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-SHA-INDY-001 ac-pointer/ac-provisional/ac-address/
    /// ac-write/ac-successor and FR-MOS6510-OP-SHS-ABSY-001 ac-successor.
    /// Derive physical reads and writes independently from the initialized bytes,
    /// then prove exact ownership, address, write data and closing state assertions.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-SHA-INDY-001 ac-write.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="path">Unchanged addressing or successor path identity.</param>
    /// <param name="mode">Unchanged theory mode selecting fetch or REU behavior.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="mandatory">Unchanged mandatory-hold case flag.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(MaskedStoreCompletionCases))]
    public void MaskedStoreCompletion_source_assertions_reject_wrong_mocks(byte opcode, string path,
        string mode, int hold, bool mandatory)
    {
        var (pinned, width) = MaskedStoreCompletionFixture(opcode, path, mode, hold, mandatory);
        var start = pinned[0].Cpu;
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var provisionalSlot = (int)pinned[^3].Clock;
        var expected = ReadCompletionOracle(pinned, width, packed, hold);
        var maskState = MaskedStoreLatchCloses(expected, provisionalSlot, hold);
        var ram = PrepareReadCompletionRam(pinned);
        List<ReadCompletionGate> rows = [];
        List<bool> latches = [];
        var clock = 7;
        var slot = 7;
        var indicated = false;
        var cpu = start;

        HoldForRead();
        var packet = packed ? ReadSuccessorPacket(ram, start.Pc) : 0;
        Add(packed ? new(clock, null, (start.Pc, packet), cpu) :
            new(clock, new(Read, start.Pc, ram.Peek(start.Pc)), null, cpu));
        var (indirect, written) = MaskedStoreCompletionScriptBody(opcode, start, width, packed, ram,
            ref clock, ref indicated, ref cpu, InstructionByte, Sample, HoldForRead, Add);
        MaskedStoreCompletionCheckMock(expected, rows, maskState, latches, ram, written, cpu, indirect, hold, Reject);
        byte InstructionByte(int offset)
        {
            return MaskedStoreCompletionInstructionByte(offset, packed, start, packet,
                ref clock, ref cpu, Sample, HoldForRead, Add);
        }

        byte Sample(ushort address, Mos6502.BusCycleAccess access = Read, bool sensitive = false)
        {
            HoldForRead(sensitive);
            var value = ram.Peek(address);
            Add(new(clock, new(access, address, value), null, cpu));
            return value;
        }

        void HoldForRead(bool sensitive = false)
        {
            if (slot != hold)
                return;
            indicated |= sensitive;
            rows.Add(new(clock++, null, null, cpu));
            latches.Add(indicated);
        }

        void Add(ReadCompletionGate row)
        {
            rows.Add(row);
            latches.Add(indicated);
            clock++;
            slot++;
        }

        void Reject(int index, ReadCompletionGate bad)
        {
            var corrupted = rows.ToArray();
            corrupted[index] = bad;
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, corrupted));
        }
    }

    /// <summary>
    /// Use case: Masked Store Completion clocked sequences match source.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-SHA-INDY-001 ac-pointer/ac-provisional/ac-address/
    /// ac-write/ac-successor and FR-MOS6510-OP-SHS-ABSY-001 ac-successor.
    /// Observe the identical ordered physical transfers and the real bypass latch.
    /// </summary>
    [Theory]
    [MemberData(nameof(MaskedStoreCompletionCases))]
    public void MaskedStoreCompletion_clocked_sequences_match_source(byte opcode, string path,
        string mode, int hold, bool mandatory)
    {
        var (pinned, width) = MaskedStoreCompletionFixture(opcode, path, mode, hold, mandatory);
        var packed = global::System.String.Equals(mode, "packed", global::System.StringComparison.Ordinal);
        var expected = ReadCompletionOracle(pinned, width, packed, hold);
        var latches = new List<bool>();
        var actual = CaptureReadCompletion(pinned, pinned[0].Cpu, packed, hold, expected.Length, mandatory,
            engine => latches.Add(engine.CaptureReplayState().HeldSensitiveCycle));
        AssertReadCompletion(expected, actual);
        Assert.Equal(MaskedStoreLatchCloses(expected, (int)pinned[^3].Clock, hold), latches);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-SHA-INDY-001 ac-provisional. Only a held provisional lane sets the latch, which the write consumes.</summary>
    private static bool[] MaskedStoreLatchCloses(ReadCompletionGate[] rows, int provisional, int hold) =>
        rows.Select(row => hold == provisional && (row.Clock == hold || row.Clock == hold + 1)).ToArray();

    /// <summary>2026-11-26, FR-MOS6510-OP-SHA-INDY-001 ac-address/ac-write and FR-MOS6510-OP-SHS-ABSY-001 ac-successor. Build fixed source gate witnesses.</summary>
    private static (Gate[] Gates, int Width) MaskedStoreCompletionFixture(byte opcode, string path,
        string mode, int hold, bool mandatory)
    {
        var fixture = MaskedStoreWitnesses.Single(item => global::System.String.Equals(item.Path, path, global::System.StringComparison.Ordinal));
        var indirect = opcode == 0x93;
        var width = indirect ? 2 : 3;
        var pc = global::System.String.Equals(mode, "wrap", global::System.StringComparison.Ordinal) ? (ushort)(65536 - width) : LogicStartPc;
        var raw = fixture.Raw;
        var x = opcode == 0x9C ? fixture.Index : opcode == 0x9E ? raw :
            (byte)(raw | (raw == 0xA7 ? 0x10 : 0x04));
        var start = LogicStart with { Pc = pc, A = (byte)(raw | 0x08), X = x,
            Y = opcode == 0x9C ? raw : fixture.Index, P = mandatory ? (byte)0x32 : (byte)0xED };
        var low = (byte)fixture.Base;
        var high = (byte)(fixture.Base >> 8);
        List<Gate> rows =
        [
            Row(7, Read, pc, opcode, start),
            Row(8, Read, (ushort)(pc + 1), indirect ? fixture.Pointer : low, start)
        ];
        if (indirect)
        {
            rows.Add(Row(9, Read, fixture.Pointer, low, start));
            rows.Add(Row(10, Read, unchecked((byte)(fixture.Pointer + 1)), high, start));
        }
        else
            rows.Add(Row(9, Read, (ushort)(pc + 2), high, start));
        var provisional = rows.Count + 7;
        rows.Add(Row(provisional, indirect ? Read : DummyRead, fixture.Provisional, 0x71, start));
        rows.Add(Row(provisional + 1, Write, fixture.Target, hold == provisional ? raw : fixture.Mask, start));
        var pcNext = unchecked((ushort)(pc + width));
        rows.Add(Row(provisional + 2, Read, pcNext, 0xEA,
            start with { Pc = pcNext, S = opcode == 0x9B ? raw : start.S }));
        return ([.. rows], width);
    }
    /// <summary>
    /// Run the unchanged masked-store body and successor through the original script callbacks.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-SHA-INDY-001 ac-write.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="opcode">Opcode byte from the unchanged theory case.</param>
    /// <param name="start">Original starting register snapshot.</param>
    /// <param name="width">Unchanged instruction fetch width.</param>
    /// <param name="packed">Whether the unchanged case uses packed instruction fetches.</param>
    /// <param name="ram">The same seeded RAM object used by the original script.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="indicated">Original captured hold-sensitive latch storage, updated in place.</param>
    /// <param name="cpu">Original current CPU or register storage; ref updates preserve the owner capture.</param>
    /// <param name="instructionByte">Original synchronous instruction-byte callback; it is never retained.</param>
    /// <param name="sample">Original synchronous read callback with the unchanged optional access defaults.</param>
    /// <param name="holdForRead">Original synchronous hold callback with its unchanged optional sensitive default.</param>
    /// <param name="add">Original synchronous observation callback; it is never retained.</param>
    /// <returns>The same values computed at the end of the original contiguous block.</returns>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static (bool Indirect, byte Written) MaskedStoreCompletionScriptBody(byte opcode, Registers start,
        int width, bool packed, global::ViceSharp.Core.SimpleRam ram, ref int clock, ref bool indicated, ref Registers cpu,
        Func<int, byte> instructionByte, MaskedStoreCompletionSampleDelegate sample,
        MaskedStoreCompletionHoldDelegate holdForRead, Action<ReadCompletionGate> add)
    {
        var low = instructionByte(1);
        var indirect = opcode == 0x93;
        int baseAddress = indirect
            ? sample(low) + 256 * sample(unchecked((byte)(low + 1)))
            : low + 256 * instructionByte(2);
        var offset = opcode == 0x9C ? start.X : start.Y;
        var effective = baseAddress + offset;
        var provisional = (ushort)(baseAddress / 256 * 256 + effective % 256);
        sample(provisional, indirect ? Read : DummyRead, sensitive: true);

        int raw = opcode switch { 0x9C => start.Y, 0x9E => start.X, _ => start.A & start.X };
        var masked = raw & (baseAddress / 256 + 1);
        var address = (ushort)(baseAddress / 256 == effective / 256
            ? effective : masked * 256 + effective % 256);
        var written = (byte)(indicated ? raw : masked);
        indicated = false;
        ram.Write(address, written);
        add(new(clock, new(Write, address, written), null, cpu));
        cpu = start with { Pc = unchecked((ushort)(start.Pc + width)), S = opcode == 0x9B ? (byte)raw : start.S };
        if (packed)
        {
            holdForRead();
            add(new(clock, null, (cpu.Pc, ReadSuccessorPacket(ram, cpu.Pc)), cpu));
        }
        else
            sample(cpu.Pc);
        return (indirect, written);
    }

    /// <summary>
    /// Check masked-store ownership, latch state, RAM, transfers and every original negative control.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-SHA-INDY-001 ac-write.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <param name="rows">Original ordered scripted observations.</param>
    /// <param name="maskState">Unchanged expected masked-store latch observations.</param>
    /// <param name="latches">Original independently scripted latch observations.</param>
    /// <param name="ram">The same seeded RAM object used by the original script.</param>
    /// <param name="written">Byte written by the unchanged independent script.</param>
    /// <param name="cpu">Original current CPU or register storage; ref updates preserve the owner capture.</param>
    /// <param name="indirect">Whether the original case follows the indirect addressing branch.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="reject">Original synchronous local rejection callback; it is never retained.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void MaskedStoreCompletionCheckMock(ReadCompletionGate[] expected, List<ReadCompletionGate> rows,
        bool[] maskState, List<bool> latches, global::ViceSharp.Core.SimpleRam ram, byte written, Registers cpu, bool indirect,
        int hold, Action<int, ReadCompletionGate> reject)
    {
        AssertReadCompletion(expected, rows);
        Assert.Equal(maskState, latches);
        var writeIndex = rows.FindIndex(row => row.Bus?.Access == Write);
        var write = rows[writeIndex].Bus!.Value;
        Assert.Equal(written, ram.Peek(write.Address));
        reject(writeIndex, rows[writeIndex] with { Bus = write with { Address = (ushort)(write.Address ^ 0x100) } });
        reject(writeIndex, rows[writeIndex] with { Bus = write with { Data = (byte)(write.Data ^ 1) } });
        reject(writeIndex, rows[writeIndex] with { Bus = null });
        reject(writeIndex, rows[writeIndex] with { Cpu = cpu });
        var readIndex = writeIndex - 1;
        var read = rows[readIndex].Bus!.Value;
        reject(readIndex, rows[readIndex] with { Bus = read with { Access = indirect ? DummyRead : Read } });
        reject(readIndex, rows[readIndex] with { Bus = read with { Address = (ushort)(read.Address ^ 0x100) } });
        if (hold != 0)
        {
            var wrong = latches.ToArray();
            wrong[hold - 7] = !wrong[hold - 7];
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(maskState, wrong));
        }
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, rows.Take(rows.Count - 1)));
    }

    /// <summary>
    /// Return the same mapped or packed instruction byte through the existing callbacks.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-SHA-INDY-001 ac-write.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="offset">Original instruction-byte offset.</param>
    /// <param name="packed">Whether the unchanged case uses packed instruction fetches.</param>
    /// <param name="start">Original starting register snapshot.</param>
    /// <param name="packet">Original instruction packet captured in the owning test.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="cpu">Original current CPU or register storage; ref updates preserve the owner capture.</param>
    /// <param name="sample">Original synchronous read callback with the unchanged optional access defaults.</param>
    /// <param name="holdForRead">Original synchronous hold callback with its unchanged optional sensitive default.</param>
    /// <param name="add">Original synchronous observation callback; it is never retained.</param>
    /// <returns>The same values computed at the end of the original contiguous block.</returns>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static byte MaskedStoreCompletionInstructionByte(int offset, bool packed, Registers start,
        uint packet, ref int clock, ref Registers cpu, MaskedStoreCompletionSampleDelegate sample,
        MaskedStoreCompletionHoldDelegate holdForRead, Action<ReadCompletionGate> add)
    {
        if (!packed)
            return sample(unchecked((ushort)(start.Pc + offset)));
        holdForRead();
        add(new(clock, null, null, cpu));
        return (byte)(packet >> (offset * 8));
    }

    /// <summary>Read a masked-store script byte with the original access and sensitivity defaults.</summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-SHA-INDY-001 ac-write. Preserve the local read callback contract.</remarks>
    /// <param name="address">Original mapped read address.</param>
    /// <param name="access">Original ordinary or dummy access kind.</param>
    /// <param name="sensitive">Original hold-sensitive read marker.</param>
    /// <returns>The byte returned by the original synchronous read callback.</returns>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged callback assertion rejects an observation.</exception>
    private delegate byte MaskedStoreCompletionSampleDelegate(ushort address,
        Mos6502.BusCycleAccess access = Read, bool sensitive = false);

    /// <summary>Apply the masked-store script hold with its original sensitivity default.</summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-SHA-INDY-001 ac-write. Preserve the local hold callback contract.</remarks>
    /// <param name="sensitive">Original hold-sensitive read marker.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged callback assertion rejects an observation.</exception>
    private delegate void MaskedStoreCompletionHoldDelegate(bool sensitive = false);

}
