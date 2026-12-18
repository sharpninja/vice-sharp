using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.Chips.Cpu.Mos6502.BusCycleAccess;

namespace ViceSharp.TestHarness;

public sealed partial class C64AddressingCycleContractTests
{
    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-target/ac-return-address and
    /// TR-CYCLE-001 ac-04. Keep source, independently selected target and stack alias inputs.
    /// </summary>
    private sealed record JsrWitness(ushort Pc, byte Sp, ushort Target, bool StackAlias = false);
    private static readonly JsrWitness[] JsrWitnesses =
    [
        new(0x8000, 0xF8, 0x9218),
        new(0xFFFC, 0x00, 0x837F),
        new(0xFFFE, 0x00, 0x9042),
        new(0xFFFF, 0x7F, 0xA342),
        new(0x8200, 0xFF, 0xFFFF),
        new(0x8200, 0xFF, 0x0000),
        new(0x01FC, 0xFE, 0x0129, StackAlias: true)
    ];

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-fetch/ac-hold/ac-successor.
    /// Offer mapped and direct entry and target fetches independently,
    /// including a forced hold on each available source slot.
    /// </summary>
    public static TheoryData<int, bool, bool, int, bool> JsrCompletionCases
    {
        get
        {
            var data = new TheoryData<int, bool, bool, int, bool>();
            for (var index = 0; index < JsrWitnesses.Length; index++)
            foreach (var directStart in new[] { false, true })
            foreach (var directTarget in new[] { false, true })
            {
                var fixture = JsrWitnesses[index];
                if (directStart && (fixture.Pc > 0xFFFC || fixture.StackAlias) ||
                    directTarget && (fixture.Target is < 0x0200 or > 0xFFFC))
                    continue;
                data.Add(index, directStart, directTarget, 0, false);
                for (var hold = 7; hold <= 13; hold++)
                {
                    data.Add(index, directStart, directTarget, hold, false);
                    data.Add(index, directStart, directTarget, hold, true);
                }
            }
            return data;
        }
    }

    /// <summary>
    /// Use case: Jsr Completion source assertions reject wrong mocks.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-stack-peek/ac-return-address/
    /// ac-target/ac-successor/ac-hold. Validate exact push order, held lanes,
    /// and a live high operand using an independent CPU and memory script.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-JSR-ABS-001 ac-hold.
    /// Factor contiguous private helpers while preserving every existing case, assertion and callback owner.
    /// </remarks>
    /// <param name="witness">Unchanged selected fixture index.</param>
    /// <param name="directStart">Whether this existing case uses a packed entry fetch.</param>
    /// <param name="directTarget">Whether this existing case uses a packed target fetch.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="mandatory">Unchanged mandatory-hold case flag.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion rejects an unexpected observation.</exception>
    [Theory]
    [MemberData(nameof(JsrCompletionCases))]
    public void JsrCompletion_source_assertions_reject_wrong_mocks(int witness, bool directStart,
        bool directTarget, int hold, bool mandatory)
    {
        Assert.True(!mandatory || hold != 0);
        var fixture = JsrWitnesses[witness];
        var pinned = JsrCompletionFixture(fixture);
        var expected = JsrCompletionOracle(pinned, fixture, directStart, directTarget, hold);
        var ram = PrepareJsrRam(pinned, fixture);
        var cpu = pinned[0].Cpu;
        var addressLow = unchecked((ushort)(cpu.Pc + 1));
        var returnPc = unchecked((ushort)(cpu.Pc + 2));
        List<ReadCompletionGate> rows = [];
        var slot = 7;
        var clock = 7;

        var low = JsrCompletionReadEntry(directStart, cpu, addressLow, ram, ref clock, HoldRead, Emit, Sample);
        Sample((ushort)(256 + cpu.S), DummyRead);
        cpu = cpu with { Pc = returnPc };
        Push((byte)(returnPc / 256));
        Push((byte)(returnPc % 256));
        var high = Sample(returnPc);
        cpu = cpu with { Pc = (ushort)(high * 256 + low) };
        if (directTarget)
        {
            HoldRead();
            Emit(new(clock, null, (cpu.Pc, ReadSuccessorPacket(ram, cpu.Pc)), cpu));
        }
        else
            Sample(cpu.Pc);

        JsrCompletionCheckMock(expected, rows, ram, returnPc, fixture, hold, high, cpu, Reject);
        byte Sample(ushort address, Mos6502.BusCycleAccess access = Read)
        {
            return JsrCompletionSampleRead(address, access, ram, ref clock, ref cpu, HoldRead, Emit);
        }

        void Push(byte value)
        {
            JsrCompletionPushByte(value, ref cpu, ram, ref clock, Emit);
        }

        void HoldRead()
        {
            JsrCompletionHoldRead(slot, hold, rows, ref clock, cpu, ram, fixture);
        }

        void Emit(ReadCompletionGate row)
        {
            rows.Add(row);
            PatchJsrOperands(ram, fixture, hold, clock++);
            slot++;
        }

        void Reject(int index, ReadCompletionGate corrupt)
        {
            var wrong = rows.ToArray();
            wrong[index] = corrupt;
            Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, wrong));
        }
    }

    /// <summary>
    /// Use case: Jsr Completion clocked sequences match source.
    /// Acceptance:
    /// 2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-target/ac-successor.
    /// Observe real writes, live late read, and the separately selected target fetch.
    /// </summary>
    [Theory]
    [MemberData(nameof(JsrCompletionCases))]
    public void JsrCompletion_clocked_sequences_match_source(int witness, bool directStart,
        bool directTarget, int hold, bool mandatory)
    {
        var fixture = JsrWitnesses[witness];
        var pinned = JsrCompletionFixture(fixture);
        var expected = JsrCompletionOracle(pinned, fixture, directStart, directTarget, hold);
        var ram = PrepareJsrRam(pinned, fixture);
        var bus = ArchitectureBuilder.CreateMachineBus(null);
        bus.RegisterDevice(ram);
        (ushort, uint)? packet = null;
        bus.ConnectPackedInstructionReader(ram,
            address => directStart && address == fixture.Pc || directTarget && address == fixture.Target,
            address =>
            {
                Assert.Null(packet);
                var data = ReadSuccessorPacket(ram, address);
                packet = (address, data);
                return data;
            });

        var start = pinned[0].Cpu;
        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = start.Pc, A = start.A, X = start.X, Y = start.Y, P = start.P, S = start.S
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        if (hold != 0)
            clock.Register(new HeldOpcodeStealer(clock, hold, mandatory));
        clock.RegisterStagedCpu(new Mos6502.CycleExecution(cpu, typed.Add));

        List<ReadCompletionGate> observed = [];
        for (var index = 0; index < expected.Length; index++)
        {
            packet = null;
            physical.Clear();
            typed.Clear();
            clock.Step();
            Mos6502.BusCycleTransfer? access = null;
            if (typed.Count > 0)
            {
                var transfer = Assert.Single(typed);
                access = transfer;
                Assert.Equal(new C64CpuBusTransfer(transfer.Access == Write, transfer.Address, transfer.Data),
                    Assert.Single(physical));
                if (transfer.Access == Write)
                    Assert.Equal(transfer.Data, ram.Peek(transfer.Address));
            }
            else
                Assert.Empty(physical);
            observed.Add(new(clock.TotalCycles, access, packet, new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P)));
            PatchJsrOperands(ram, fixture, hold, clock.TotalCycles);
        }

        AssertReadCompletion(expected, observed);
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-return-address/ac-target. Force the aliasing stack peek to see the original high operand.</summary>
    private static Gate[] JsrCompletionFixture(JsrWitness fixture)
    {
        var start = LogicStart with { Pc = fixture.Pc, S = fixture.Sp, P = 0xED };
        var rows = StackOracle(0x20, start, 0, fixture.Target);
        if (fixture.StackAlias)
            rows[2] = rows[2] with { Transfer = rows[2].Transfer with { Data = StaleJsrHigh(fixture) } };
        return rows;
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-fetch/ac-target/ac-successor. Project the independent entry and successor packet choices.</summary>
    private static ReadCompletionGate[] JsrCompletionOracle(Gate[] pinned, JsrWitness fixture,
        bool directStart, bool directTarget, int hold)
    {
        var rows = ReadCompletionOracle(pinned, 2, false, hold);
        if (directStart)
        {
            var opcode = hold == 7 ? 1 : 0;
            var operand = hold is 7 or 8 ? 2 : 1;
            var packet = (uint)(0x20 | ((fixture.Target & 0xFF) << 8) | StaleJsrHigh(fixture) << 16);
            rows[opcode] = rows[opcode] with { Bus = null, Packet = (fixture.Pc, packet) };
            rows[operand] = rows[operand] with { Bus = null };
        }
        if (directTarget)
            rows[^1] = rows[^1] with { Bus = null, Packet = (fixture.Target, 0xB65DEAu) };
        return rows;
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-target. Store a high operand distinct from the late bus result.</summary>
    private static byte StaleJsrHigh(JsrWitness fixture) => (byte)((fixture.Target >> 8) ^ 0xFF);

    /// <summary>2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-target. Initialize the bus before the packet or any stack activity.</summary>
    private static SimpleRam PrepareJsrRam(Gate[] pinned, JsrWitness fixture)
    {
        var ram = PrepareReadCompletionRam(pinned);
        ram.Write(unchecked((ushort)(fixture.Pc + 2)), StaleJsrHigh(fixture));
        return ram;
    }

    /// <summary>2026-11-26, FR-MOS6510-OP-JSR-ABS-001 ac-target. Change the low byte after capture and replace the high byte after the pushes or inside a high-byte hold.</summary>
    private static void PatchJsrOperands(SimpleRam ram, JsrWitness fixture, int hold, long clock)
    {
        if (fixture.StackAlias)
            return;
        var capturedLow = hold is 7 or 8 ? 9 : 8;
        var lateReadPending = hold is 7 or 8 or 9 or 12 ? 12 : 11;
        if (clock == capturedLow)
            ram.Write(unchecked((ushort)(fixture.Pc + 1)), (byte)((fixture.Target & 0xFF) ^ 0xFF));
        if (clock == lateReadPending)
            ram.Write(unchecked((ushort)(fixture.Pc + 2)), (byte)(fixture.Target >> 8));
    }
    /// <summary>
    /// Read the mapped or packed JSR entry bytes through the original synchronous script callbacks.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-JSR-ABS-001 ac-hold.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="directStart">Whether this existing case uses a packed entry fetch.</param>
    /// <param name="cpu">Original current CPU or register storage; ref updates preserve the owner capture.</param>
    /// <param name="addressLow">Original address of the low JSR operand.</param>
    /// <param name="ram">The same seeded RAM object used by the original script.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="holdRead">Original synchronous hold callback; it is never retained.</param>
    /// <param name="emit">Original synchronous observation callback; it is never retained.</param>
    /// <param name="sample">Original synchronous read callback with the unchanged optional access defaults.</param>
    /// <returns>The same values computed at the end of the original contiguous block.</returns>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static byte JsrCompletionReadEntry(bool directStart, Registers cpu, ushort addressLow,
        SimpleRam ram, ref int clock, Action holdRead, Action<ReadCompletionGate> emit, JsrCompletionSampleDelegate sample)
    {
        byte low;
        if (directStart)
        {
            holdRead();
            var packet = ReadSuccessorPacket(ram, cpu.Pc);
            emit(new(clock, null, (cpu.Pc, packet), cpu));
            holdRead();
            low = (byte)(packet >> 8);
            emit(new(clock, null, null, cpu));
        }
        else
        {
            sample(cpu.Pc);
            low = sample(addressLow);
        }
        return low;
    }

    /// <summary>
    /// Check the same JSR stack bytes, live high operand, closing states and negative controls.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-JSR-ABS-001 ac-hold.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="expected">Unchanged source-derived expected observations.</param>
    /// <param name="rows">Original ordered scripted observations.</param>
    /// <param name="ram">The same seeded RAM object used by the original script.</param>
    /// <param name="returnPc">Original wrapped JSR return address.</param>
    /// <param name="fixture">Original selected source fixture.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="high">High operand byte sampled by the original script.</param>
    /// <param name="cpu">Original current CPU or register storage; ref updates preserve the owner capture.</param>
    /// <param name="reject">Original synchronous local rejection callback; it is never retained.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void JsrCompletionCheckMock(ReadCompletionGate[] expected, List<ReadCompletionGate> rows,
        SimpleRam ram, ushort returnPc, JsrWitness fixture, int hold, byte high, Registers cpu,
        Action<int, ReadCompletionGate> reject)
    {
        AssertReadCompletion(expected, rows);
        Assert.Equal((byte)(returnPc >> 8), ram.Peek((ushort)(0x100 + fixture.Sp)));
        Assert.Equal((byte)returnPc, ram.Peek((ushort)(0x100 + unchecked((byte)(fixture.Sp - 1)))));
        var highRow = rows.Count - (hold == 13 ? 3 : 2);
        Assert.Equal(high, rows[highRow].Bus!.Value.Data);
        reject(highRow, rows[highRow] with { Bus = rows[highRow].Bus!.Value with { Data = StaleJsrHigh(fixture) } });
        reject(highRow, rows[highRow] with { Cpu = cpu });
        var firstPush = rows.FindIndex(row => row.Bus?.Access == Write);
        reject(firstPush, rows[firstPush] with { Bus = null });
        reject(firstPush, rows[firstPush] with { Cpu = rows[firstPush - 1].Cpu });
        reject(firstPush + 1, rows[firstPush + 1] with { Bus = rows[firstPush].Bus });
        reject(firstPush - 1, rows[firstPush - 1] with { Bus = rows[firstPush - 1].Bus!.Value with { Access = Read } });
        if (hold == 12)
            reject(highRow - 1, rows[highRow - 1] with { Bus = rows[highRow].Bus });
        Assert.ThrowsAny<XunitException>(() => AssertReadCompletion(expected, rows.Take(rows.Count - 1)));
    }

    /// <summary>
    /// Push the original JSR byte and publish the same closing stack state.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-JSR-ABS-001 ac-hold.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="value">The original byte supplied to the JSR stack push.</param>
    /// <param name="cpu">Original current CPU or register storage; ref updates preserve the owner capture.</param>
    /// <param name="ram">The same seeded RAM object used by the original script.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="emit">Original synchronous observation callback; it is never retained.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void JsrCompletionPushByte(byte value, ref Registers cpu, SimpleRam ram,
        ref int clock, Action<ReadCompletionGate> emit)
    {
        var address = (ushort)(256 + cpu.S);
        cpu = cpu with { S = (byte)((cpu.S + 255) % 256) };
        ram.Write(address, value);
        emit(new(clock, new(Write, address, value), null, cpu));
    }

    /// <summary>
    /// Record the original denied JSR read and operand patch at the same clock.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-JSR-ABS-001 ac-hold.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="slot">Original current script slot.</param>
    /// <param name="hold">Unchanged requested hold clock, or zero for no hold.</param>
    /// <param name="rows">Original ordered scripted observations.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="cpu">Original current CPU or register storage; ref updates preserve the owner capture.</param>
    /// <param name="ram">The same seeded RAM object used by the original script.</param>
    /// <param name="fixture">Original selected source fixture.</param>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static void JsrCompletionHoldRead(int slot, int hold, List<ReadCompletionGate> rows,
        ref int clock, Registers cpu, SimpleRam ram, JsrWitness fixture)
    {
        if (slot != hold)
            return;
        rows.Add(new(clock, null, null, cpu));
        PatchJsrOperands(ram, fixture, hold, clock++);
    }

    /// <summary>
    /// Perform the same held JSR read and emit its original observation.
    /// </summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-JSR-ABS-001 ac-hold.
    /// Factor a contiguous block without changing case inputs, observations or assertion order.
    /// </remarks>
    /// <param name="address">Original mapped read address.</param>
    /// <param name="access">Original ordinary or dummy bus access kind.</param>
    /// <param name="ram">The same seeded RAM object used by the original script.</param>
    /// <param name="clock">Original clock object or captured script clock; ref updates keep callback changes visible.</param>
    /// <param name="cpu">Original current CPU or register storage; ref updates preserve the owner capture.</param>
    /// <param name="holdRead">Original synchronous hold callback; it is never retained.</param>
    /// <param name="emit">Original synchronous observation callback; it is never retained.</param>
    /// <returns>The same values computed at the end of the original contiguous block.</returns>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged assertion or callback rejects an unexpected observation.</exception>
    private static byte JsrCompletionSampleRead(ushort address, Mos6502.BusCycleAccess access,
        SimpleRam ram, ref int clock, ref Registers cpu, Action holdRead, Action<ReadCompletionGate> emit)
    {
        holdRead();
        var received = ram.Peek(address);
        emit(new(clock, new(access, address, received), null, cpu));
        return received;
    }

    /// <summary>Read a JSR script byte with the original access default.</summary>
    /// <remarks>2026-12-12, FR-MOS6510-OP-JSR-ABS-001 ac-hold. Preserve the local read callback contract.</remarks>
    /// <param name="address">Original mapped read address.</param>
    /// <param name="access">Original ordinary or dummy access kind.</param>
    /// <returns>The byte returned by the original synchronous read callback.</returns>
    /// <exception cref="Xunit.Sdk.XunitException">An unchanged callback assertion rejects an observation.</exception>
    private delegate byte JsrCompletionSampleDelegate(ushort address, Mos6502.BusCycleAccess access = Read);

}
