using System.Globalization;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-stack-sequence, TEST-SNP-002.
/// Check restored drive stack reads and writes against the pinned 6502 core.
/// </summary>
public sealed partial class C64Native1541StackSequenceTests
{
    private const long DriveStart = 2_000_000;
    private const ushort RamEntry = 0x0200;
    private const byte InitialA = 0xa5;

    private sealed record StackBytes(byte Zero, byte Fd, byte Fe, byte Ff);
    private sealed record Outcome(ushort Pc, int Cycles, byte Sp, StackBytes Memory, byte A, byte P,
        bool Edge = true, bool Level = false, int RotationClock = 0, int Delay = 18);
    private sealed record StackCase(byte Opcode, byte Sp, byte P, StackBytes Memory, Outcome Expected,
        ushort Start = RamEntry, int Delay = 18, bool Motor = true, bool Edge = true);
    private sealed record Access(int Clock, ushort Address, byte Value, bool Write = false);

    private static readonly StackBytes InitialStack = new(0x7f, 0x24, 0, 0);
    private static readonly StackCase[] Cases =
    [
        new(0x48, 0xff, 0x64, InitialStack, new(0x0201, 3, 0xfe, InitialStack with { Ff = 0xa5 }, 0xa5, 0x64)),
        new(0x68, 0xfe, 0x64, InitialStack with { Ff = 0x80 }, new(0x0201, 4, 0xff, InitialStack with { Ff = 0x80 }, 0x80, 0xe4)),
        new(0x68, 0xfe, 0x64, InitialStack, new(0x0201, 4, 0xff, InitialStack, 0, 0x66)),
        new(0x40, 0xfc, 0x64, new(0x7f, 0x24, 0x34, 4), new(0x0434, 6, 0xff, new(0x7f, 0x24, 0x34, 4), 0xa5, 0x24)),
        new(0x40, 0xfc, 0x24, new(0x7f, 0x64, 0x34, 4), new(0x0434, 6, 0xff, new(0x7f, 0x64, 0x34, 4), 0xa5, 0x64), Motor: false),
        new(0x60, 0xfd, 0x64, new(0x7f, 0x24, 0x33, 4), new(0x0434, 6, 0xff, new(0x7f, 0x24, 0x33, 4), 0xa5, 0x64)),
        new(0x20, 0xff, 0x64, InitialStack, new(0x0434, 6, 0xfd, new(0x7f, 0x24, 2, 2), 0xa5, 0x64)),
        new(0x20, 0xff, 0x64, InitialStack, new(0x0134, 6, 0xfd, new(0x7f, 0x20, 0xff, 1), 0xa5, 0x64), Start: 0x01fd),
        new(0x48, 0, 0x64, InitialStack, new(0x0201, 3, 0xff, InitialStack with { Zero = 0xa5 }, 0xa5, 0x64)),
        new(0x68, 0xff, 0x64, InitialStack, new(0x0201, 4, 0, InitialStack, 0x7f, 0x64)),
        new(0x60, 0xfd, 0x64, new(0x7f, 0x24, 0xff, 4), new(0x0500, 6, 0xff, new(0x7f, 0x24, 0xff, 4), 0xa5, 0x64)),
        new(0x08, 0xff, 0x24, InitialStack, new(0x0201, 3, 0xfe, InitialStack with { Ff = 0x74 }, 0xa5, 0x64,
            Edge: false, Level: true, RotationClock: 2, Delay: 0), Delay: 17, Edge: false),
        new(0x08, 0xff, 0x24, InitialStack, new(0x0201, 3, 0xfe, InitialStack with { Ff = 0x34 }, 0xa5, 0x24,
            Edge: false, RotationClock: 2, Delay: 1), Edge: false),
        new(0x28, 0xfe, 0x64, InitialStack with { Ff = 0x24 }, new(0x0201, 4, 0xff, InitialStack with { Ff = 0x24 }, 0xa5, 0x24), Motor: false)
    ];

    /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Seed identical RAM in the fixture and the drive.</summary>
    private static void SeedMemory(StackCase test, Action<ushort, byte> write)
    {
        write(0x0100, test.Memory.Zero);
        write(0x01fc, 0xea);
        write(0x01fd, test.Memory.Fd);
        write(0x01fe, test.Memory.Fe);
        write(0x01ff, test.Memory.Ff);
        write(0x0433, 0xea);
        write(0x04ff, 0xea);
        write(test.Start, test.Opcode);
        write((ushort)(test.Start + 1), 0x34);
        write((ushort)(test.Start + 2), 4);
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Encode the grouped source transfers with RAM side effects.</summary>
    private static Access[] SourceSequence(StackCase test)
    {
        var memory = new byte[2048];
        SeedMemory(test, (address, value) => memory[address] = value);
        var accesses = new List<Access>();
        Read(0, test.Start);
        Read(1, (ushort)(test.Start + 1));
        ushort current = StackAddress(test.Sp);
        ushort first = StackAddress(test.Sp + 1);
        ushort second = StackAddress(test.Sp + 2);
        switch (test.Opcode)
        {
            case 0x48:
                Write(3, current, InitialA);
                break;
            case 0x08:
                Write(3, current, (byte)(test.Expected.P | 0x30));
                break;
            case 0x28:
                Read(2, current);
                Read(2, first);
                break;
            case 0x68:
                Read(4, current);
                Read(4, first);
                break;
            case 0x40:
                Read(6, current);
                Read(6, first);
                Read(6, second);
                Read(6, StackAddress(test.Sp + 3));
                break;
            case 0x60:
                Read(5, current);
                Read(5, first);
                Read(5, second);
                Read(5, (ushort)(memory[first] | (memory[second] << 8)));
                break;
            case 0x20:
                Read(2, current);
                ushort returnAddress = (ushort)(test.Start + 2);
                Write(5, current, (byte)(returnAddress >> 8));
                Write(5, StackAddress(test.Sp - 1), (byte)returnAddress);
                Read(5, returnAddress);
                break;
        }
        return accesses.ToArray();

        void Read(int clock, ushort address) => accesses.Add(new(clock, address, memory[address]));
        void Write(int clock, ushort address, byte value)
        {
            accesses.Add(new(clock, address, value, true));
            memory[address] = value;
        }
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Wrap the index within page one.</summary>
    private static ushort StackAddress(int sp) => (ushort)(0x0100 | (sp & 0xff));

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock drive stack rejects wrong transfers and cpu state.2026-11-27, ac-c64-native-c1541-stack-sequence. Require every stock outcome and reject altered transfers and state.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_drive_stack_rejects_wrong_transfers_and_cpu_state()
    {
        string[] raw =
        CreateStackMockReplies();
        Assert.Equal(Cases.Length, raw.Length);
        for (int i = 0; i < Cases.Length; i++)
        {
            StackCase test = Cases[i];
            Outcome observed = DecodeStock(raw[i]);
            Access[] trace = SourceSequence(test);
            var memory = new byte[2048];
            SeedMemory(test, (address, value) => memory[address] = value);
            var reply = new List<Access>();
            foreach (Access access in trace)
            {
                if (access.Write)
                {
                    memory[access.Address] = access.Value;
                    reply.Add(access);
                }
                else
                    reply.Add(access with { Value = memory[access.Address] });
            }
            Assert.Equal(observed.Memory, ObserveStack(address => memory[address]));
            Compare(test, observed, reply.ToArray());
            Access last = trace[^1];
            Assert.ThrowsAny<XunitException>(() => Compare(test, observed, trace[..^1]));
            Assert.ThrowsAny<XunitException>(() => Compare(test, observed, [.. trace[..^1], last with { Clock = last.Clock + 1 }]));
            Assert.ThrowsAny<XunitException>(() => Compare(test, observed, [.. trace[..^1], last with { Address = (ushort)(last.Address ^ 1) }]));
            Assert.ThrowsAny<XunitException>(() => Compare(test, observed, [.. trace[..^1], last with { Value = (byte)(last.Value ^ 1) }]));
            Assert.ThrowsAny<XunitException>(() => Compare(test, observed, [.. trace[..^1], last with { Write = !last.Write }]));
            foreach (Outcome wrong in new[]
            {
                observed with { Sp = (byte)(observed.Sp ^ 1) },
                observed with { Pc = (ushort)(observed.Pc ^ 1) },
                observed with { A = (byte)(observed.A ^ 1) },
                observed with { P = (byte)(observed.P ^ 0x40) },
                observed with { Memory = observed.Memory with { Ff = (byte)(observed.Memory.Ff ^ 1) } },
                observed with { Edge = !observed.Edge },
                observed with { Level = !observed.Level },
                observed with { RotationClock = observed.RotationClock + 1 },
                observed with { Delay = observed.Delay + 1 },
                observed with { Cycles = observed.Cycles + 1 }
            })
                Assert.ThrowsAny<XunitException>(() => Compare(test, wrong, trace));
        }

        var overlap = Cases[7];
        Access[] ordered = SourceSequence(overlap);
        Assert.ThrowsAny<XunitException>(() => Compare(overlap, DecodeStock(raw[7]),
            [.. ordered[..3], ordered[5], ordered[3], ordered[4]]));
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Decode one stock VICE register and stack row.</summary>
    private static Outcome DecodeStock(string row)
    {
        int[] f = Array.ConvertAll(row.Split(','), field => int.Parse(field, CultureInfo.InvariantCulture));
        Assert.Equal(13, f.Length);
        return new((ushort)f[0], (int)(f[1] - DriveStart), (byte)f[2], new((byte)f[3], (byte)f[4], (byte)f[5], (byte)f[6]),
            (byte)f[7], (byte)f[8], f[9] != 0, f[10] != 0, (int)(f[11] - DriveStart), f[12]);
    }

    /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Observe the changed and reference stack slots without bus side effects.</summary>
    private static StackBytes ObserveStack(Func<ushort, byte> peek) => new(peek(0x0100), peek(0x01fd), peek(0x01fe), peek(0x01ff));

    /// <summary>2026-11-27, ac-c64-native-c1541-stack-sequence. Compare the same state and transfer assertions in both providers.</summary>
    private static void Compare(StackCase test, Outcome outcome, Access[] transfers)
    {
        Assert.Equal(test.Expected, outcome);
        Assert.Equal(SourceSequence(test), transfers);
    }

    /// <summary>Constructs the original stock stack witness literals without changing the case or control loops.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-stack-sequence. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <returns>The original fixture expression, constructed once at the original call position.</returns>
    private static string[] CreateStackMockReplies()
    {
        return [
            "513,2000003,254,127,36,0,165,165,100,1,0,2000000,18", "513,2000004,255,127,36,0,128,128,228,1,0,2000000,18",
            "513,2000004,255,127,36,0,0,0,102,1,0,2000000,18", "1076,2000006,255,127,36,52,4,165,36,1,0,2000000,18",
            "1076,2000006,255,127,100,52,4,165,100,1,0,2000000,18", "1076,2000006,255,127,36,51,4,165,100,1,0,2000000,18",
            "1076,2000006,253,127,36,2,2,165,100,1,0,2000000,18", "308,2000006,253,127,32,255,1,165,100,1,0,2000000,18",
            "513,2000003,255,165,36,0,0,165,100,1,0,2000000,18", "513,2000004,0,127,36,0,0,127,100,1,0,2000000,18",
            "1280,2000006,255,127,36,255,4,165,100,1,0,2000000,18", "513,2000003,254,127,36,0,116,165,100,0,1,2000002,0",
            "513,2000003,254,127,36,0,52,165,36,0,0,2000002,1", "513,2000004,255,127,36,0,36,165,36,1,0,2000000,18"
        ];
    }
}
