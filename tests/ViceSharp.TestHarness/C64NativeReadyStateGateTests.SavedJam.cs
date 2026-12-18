using System.Buffers.Binary;
using System.Globalization;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64NativeReadyStateGateTests
{
    private const int SavedJamClocks = 16;

    /// <summary>
    /// 2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Compare a sampled closing
    /// gate with the ordered transfer and state exported by pinned x64sc.
    /// </summary>
    private readonly record struct SavedJamGate(long Clock, ushort Pc, byte A, byte X, byte Y, byte S, byte P,
        byte PortDirection, byte PortData, byte PortRead, byte Ram0, byte Ram1, bool Jammed, byte Interrupts,
        C64ObserverRawAccess Transfer);

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002 ac-c64-native-saved-jam.
    /// Use case: Compare scripted PAL READY continuations with and without saved JAM.
    /// Acceptance: The matching gates pass and lost latches, operands and transfers are rejected.
    /// </summary>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    [InlineData("c64c", true)]
    public void Mock_saved_jam_rejects_changed_closing_gate(string model, bool jammed)
    {
        var gates = SavedJamPrefix(model, jammed);
        var (state, bus) = MockSavedJamRows(model, jammed);
        Assert.Equal(gates, ReadSavedJamGates(state, bus));
        Assert.ThrowsAny<XunitException>(() => ReadSavedJamGates(state[..^1], bus));
        Assert.ThrowsAny<XunitException>(() => ReadSavedJamGates(state, [bus[1], bus[0], bus[2]]));
        Assert.ThrowsAny<XunitException>(() => ReadSavedJamGates(state,
            [bus[0], bus[1], bus[2] with { ResetTransfers = [new(C64ObserverAccess.Read, 0, 0)] }]));

        var third = gates[2];
        Reject(third with { Clock = third.Clock + 1 });
        Reject(third with { Pc = (ushort)(third.Pc + 1) });
        Reject(third with { A = (byte)(third.A ^ 1) });
        Reject(third with { X = (byte)(third.X ^ 1) });
        Reject(third with { Y = (byte)(third.Y ^ 1) });
        Reject(third with { S = (byte)(third.S ^ 1) });
        Reject(third with { P = (byte)(third.P ^ 1) });
        Reject(third with { Jammed = !third.Jammed });
        Reject(third with { Interrupts = (byte)(third.Interrupts ^ 1) });
        Reject(third with { PortDirection = (byte)(third.PortDirection ^ 1) });
        Reject(third with { PortData = (byte)(third.PortData ^ 1) });
        Reject(third with { PortRead = (byte)(third.PortRead ^ 1) });
        Reject(third with { Ram0 = (byte)(third.Ram0 ^ 1) });
        Reject(third with { Ram1 = (byte)(third.Ram1 ^ 1) });
        Reject(third with { Transfer = new(C64ObserverAccess.Read, third.Transfer.Address, third.Transfer.Data) });
        Reject(third with { Transfer = third.Transfer with { Address = (ushort)(third.Transfer.Address ^ 1) } });
        Reject(third with { Transfer = third.Transfer with { Data = (byte)(third.Transfer.Data ^ 1) } });
        if (jammed)
            Reject(third with { Transfer = SavedJamPrefix(model, false)[2].Transfer });

        void Reject(SavedJamGate wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertSavedJamGate(third, wrong));
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001 and TEST-SNP-002 ac-c64-native-saved-jam.
    /// Use case: Restore the native PAL fixtures with the measured receiving STA opcode.
    /// Acceptance: The restored JAM latch and first 16 closing gates match pinned VICE.
    /// </summary>
    [Theory]
    [InlineData("c64", false)]
    [InlineData("c64", true)]
    [InlineData("c64c", false)]
    [InlineData("c64c", true)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task PalPublicReadyRestoreMatchesSavedJamContinuation(string model, bool jammed)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string scratch = RequiredPath("VICESHARP_C64_SAVED_JAM_EVIDENCE_ROOT");
        string variant = jammed ? "savedjam" : "control";
        string directory = Path.Combine(scratch, $"phase-e-ready-jam-r1-{model}-{variant}", model);
        using var receipt = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(directory, "result.json"), cancellation));
        var native = receipt.RootElement;
        Assert.True(native.GetProperty("Complete").GetBoolean());
        Assert.Equal(model, native.GetProperty("Model").GetString());
        Assert.Equal(SavedJamClocks, native.GetProperty("Captured").GetInt32());
        ulong firstGate = native.GetProperty("FirstGate").GetUInt64();
        string state = ReadHashedInput(native, "StateFile", "StateSHA256");
        string bus = ReadHashedInput(native, "NativeStderr", "NativeStderrSHA256");
        string fixture = Path.Combine(directory, "prepared.vsf");
        AssertFileHash(fixture, native.GetProperty("PreparedFixtureSHA256").GetString());
        byte[] payload = await File.ReadAllBytesAsync(fixture, cancellation);
        Assert.Equal(jammed ? 1u : 0u, BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(107)));

        var nativeBus = LockstepValidator.ReadC64ExactObserverTrace(File.ReadLines(bus), 2 * SavedJamClocks,
            firstGate, waitForResume: true, expectedResetExtras: 0).Where(row => row.Phase == ClockPhase.Phi2).ToArray();
        Assert.Equal(SavedJamClocks, nativeBus.Length);
        var expected = ReadSavedJamGates(File.ReadAllLines(state), nativeBus);
        var prefix = SavedJamPrefix(model, jammed);
        for (int i = 0; i < prefix.Length; ++i)
            AssertSavedJamGate(prefix[i], expected[i]);

        var board = await RestorePublicReady(model, payload, (long)firstGate - 1, cancellation, PalOraclePower,
            prepareReceiver: PrepareReceivingSta);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var pla = Assert.IsType<Mos906114>(board.Devices.GetByRole(DeviceRole.Pla));
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        Assert.Equal(jammed, execution.IsJammed);
        int index = 0;
        foreach (var row in C64NativeSnapshotRuntimeBindingTests.ObserveManagedBoard(board, clock, vic, SavedJamClocks))
        {
            if (row.Phase != ClockPhase.Phi2)
                continue;
            var actual = new SavedJamGate(clock.TotalCycles, cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P,
                pla.DataDirection, pla.DataRegister, board.Bus.Peek(1), ram.Span[0], ram.Span[1],
                execution.IsJammed, row.InterruptMask, SingleSavedJamAccess(row));
            AssertSavedJamGate(expected[index++], actual);
        }
        Assert.Equal(SavedJamClocks, index);
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Establish the receiving opcode through real CPU clocks.</summary>
    private static void PrepareReceivingSta(IMachine board)
    {
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        new byte[] { 0x85, 0x12 }.CopyTo(ram.Span[0x0200..]);
        var cpu = Assert.IsAssignableFrom<Mos6502>(board.PrimaryCpu);
        cpu.SetNextInstructionAddress(0x0200);
        board.Clock.Step(3);
        Assert.Equal((byte)0x85, Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution).LastOpcode);
        Assert.Equal((ushort)0x0202, cpu.PC);
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Join the two native observations by closing clock.</summary>
    private static SavedJamGate[] ReadSavedJamGates(string[] lines, C64ObserverRecord[] nativeBus)
    {
        var columns = lines[0].Split(',').Select((name, index) => (name, index))
            .ToDictionary(column => column.name, column => column.index, StringComparer.Ordinal);
        Assert.Equal(nativeBus.Length + 1, lines.Length);
        return [.. nativeBus.Select((row, index) =>
        {
            var values = lines[index + 1].Split(',');
            long clock = long.Parse(values[columns["Clock"]], CultureInfo.InvariantCulture);
            Assert.Equal(row.Clock, (ulong)clock);
            Assert.Equal(row.InterruptMask, Read("Interrupts"));
            return new SavedJamGate(clock, ushort.Parse(values[columns["PC"]], CultureInfo.InvariantCulture),
                Read("A"), Read("X"), Read("Y"), Read("SP"), Read("P"), Read("PortDirection"), Read("PortData"),
                Read("PortDataRead"), Read("Ram0"), Read("Ram1"), Read("CpuJammed") != 0,
                row.InterruptMask, SingleSavedJamAccess(row));

            byte Read(string field) => byte.Parse(values[columns[field]], CultureInfo.InvariantCulture);
        })];
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Every measured closing gate has one physical transfer.</summary>
    private static C64ObserverRawAccess SingleSavedJamAccess(C64ObserverRecord row)
    {
        Assert.Null(row.ResetTransfers);
        return new(row.Access, row.Address, Assert.IsType<byte>(row.Data));
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Check the entire sampled gate.</summary>
    private static void AssertSavedJamGate(SavedJamGate expected, SavedJamGate actual) =>
        Assert.Equal(expected, actual);

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. Script separate native state and physical bus feeds.</summary>
    /// <remarks>2026-12-12: TEST-SNP-002 (existing criteria: ac-c64-native-saved-jam). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static (string[] State, C64ObserverRecord[] Bus) MockSavedJamRows(string model, bool jammed)
    {
        const string header = "Clock,PC,A,X,Y,SP,P,PortDirection,PortData,PortDataRead,Ram0,Ram1,CpuJammed,Interrupts";
        if (string.Equals(model, "c64", StringComparison.Ordinal))
        {
            string mark = jammed ? "1" : "0";
            string last = jammed ? "2142509,58833,0,0,10,243,50,0,55,23,255,0,1,0"
                : "2142509,58833,0,0,10,243,50,47,55,55,0,0,0,0";
            return ([header, $"2142507,58831,0,0,10,243,50,47,55,55,0,0,{mark},0",
                $"2142508,58831,0,0,10,243,50,47,55,55,0,0,{mark},0", last],
                [Bus(2142507, C64ObserverAccess.Read, 58831, 133),
                    Bus(2142508, C64ObserverAccess.Read, 58832, 204),
                    Bus(2142509, C64ObserverAccess.Write, jammed ? (ushort)0 : (ushort)204, 0)]);
        }

        string flag = jammed ? "1" : "0";
        string final = jammed ? "109163949,22379,194,2,0,250,160,194,231,215,0,0,1,0"
            : "109163949,22379,194,2,0,250,160,47,231,55,48,0,0,0";
        return ([header, $"109163947,22377,194,2,0,250,160,47,231,55,48,0,{flag},0",
            $"109163948,22377,194,2,0,250,160,47,231,55,48,0,{flag},0", final],
            [Bus(109163947, C64ObserverAccess.Read, 22377, 208),
                Bus(109163948, C64ObserverAccess.Read, 22378, 251),
                jammed ? Bus(109163949, C64ObserverAccess.Write, 0, 194)
                    : Bus(109163949, C64ObserverAccess.DummyRead, 22379, 96)]);

        static C64ObserverRecord Bus(ulong clock, C64ObserverAccess access, ushort address, byte data) =>
            new(0, ClockPhase.Phi2, true, true, access, address, data, 0, false, clock);
    }

    /// <summary>2026-11-28, TEST-SNP-002/ac-c64-native-saved-jam. First three pinned gates for the four input witnesses.</summary>
    /// <remarks>2026-12-12: TEST-SNP-002 (existing criteria: ac-c64-native-saved-jam). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static SavedJamGate[] SavedJamPrefix(string model, bool jammed)
    {
        if (string.Equals(model, "c64", StringComparison.Ordinal))
        {
            var first = new SavedJamGate(2142507, 0xe5cf, 0, 0, 10, 0xf3, 0x32, 0x2f, 0x37, 0x37, 0, 0, jammed, 0,
                new(C64ObserverAccess.Read, 0xe5cf, 0x85));
            var second = first with { Clock = first.Clock + 1, Transfer = new(C64ObserverAccess.Read, 0xe5d0, 0xcc) };
            var third = second with { Clock = first.Clock + 2, Pc = 0xe5d1, Transfer = new(C64ObserverAccess.Write, 0x00cc, 0) };
            if (jammed)
                third = third with { PortDirection = 0, PortRead = 0x17, Ram0 = 0xff, Transfer = new(C64ObserverAccess.Write, 0, 0) };
            return [first, second, third];
        }

        var start = new SavedJamGate(109163947, 0x5769, 0xc2, 2, 0, 0xfa, 0xa0, 0x2f, 0xe7, 0x37, 0x30, 0, jammed, 0,
            new(C64ObserverAccess.Read, 0x5769, 0xd0));
        var operand = start with { Clock = start.Clock + 1, Transfer = new(C64ObserverAccess.Read, 0x576a, 0xfb) };
        var end = operand with { Clock = start.Clock + 2, Pc = 0x576b, Transfer = new(C64ObserverAccess.DummyRead, 0x576b, 0x60) };
        if (jammed)
            end = end with { PortDirection = 0xc2, PortRead = 0xd7, Ram0 = 0, Transfer = new(C64ObserverAccess.Write, 0, 0xc2) };
        return [start, operand, end];
    }
}
