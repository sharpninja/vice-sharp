using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// Discriminates VIC-20 LDA fetch and addressing observations derived from
/// pinned VICE 6510dtvcore.c:466-678,1239-1244,2462-2572 and vic20cpu.c:114-162.
/// </summary>
/// <remarks>
/// 2026-12-18. Verify ac-mock-controls for all eight LDA encodings.
/// FR-MOS6502-OP-LDA-IMM-001 and TEST-MOS6502-OP-LDA-IMM-001,
/// FR-MOS6502-OP-LDA-ZP-001 and TEST-MOS6502-OP-LDA-ZP-001,
/// FR-MOS6502-OP-LDA-ZPX-001 and TEST-MOS6502-OP-LDA-ZPX-001,
/// FR-MOS6502-OP-LDA-ABS-001 and TEST-MOS6502-OP-LDA-ABS-001,
/// FR-MOS6502-OP-LDA-ABSX-001 and TEST-MOS6502-OP-LDA-ABSX-001,
/// FR-MOS6502-OP-LDA-ABSY-001 and TEST-MOS6502-OP-LDA-ABSY-001,
/// FR-MOS6502-OP-LDA-INDX-001 and TEST-MOS6502-OP-LDA-INDX-001,
/// FR-MOS6502-OP-LDA-INDY-001 and TEST-MOS6502-OP-LDA-INDY-001.
/// </remarks>
public sealed partial class Mos6502LdaSourceContractTests
{
    private const ushort Start = 0x0400;
    private const byte InitialA = 0x12;
    private const byte InitialP = 0x6D;
    private const byte InitialS = 0xE7;

    private enum Access { MappedFetch, PackedFetch, DirectFetch, Read, DummyRead, Write, DummyWrite }

    private sealed record Transfer(int Clock, Access Kind, ushort Address, uint Data);

    private sealed record State(ushort Pc, byte A, byte X, byte Y, byte S, byte P);

    private sealed record Observation(Transfer[] Transfers, State[] ClosingClocks, State Completed);

    private static readonly string[] Paths =
    [
        "immediate", "immediate-fetch-wrap", "zero-first", "zero-last",
        "zero-index-zero", "zero-index-no-wrap", "zero-index-wrap",
        "absolute", "absolute-fetch-wrap",
        "absolute-x-same-page", "absolute-x-cross", "absolute-x-wrap",
        "absolute-y-same-page", "absolute-y-cross", "absolute-y-wrap",
        "indirect-x-same-page", "indirect-x-index-wrap", "indirect-x-pointer-wrap",
        "indirect-y-same-page", "indirect-y-cross", "indirect-y-wrap"
    ];

    /// <summary>
    /// Supplies all eight LDA encodings with address leaves, both translated
    /// fetch representations, mapped fetch, and the three reachable N/Z outcomes.
    /// 2026-12-18. Each row is used by the mock controls for its opcode.
    /// </summary>
    public static IEnumerable<object[]> SourceCases()
    {
        foreach (var path in Paths)
        {
            foreach (var value in new byte[] { 0x00, 0x35, 0x80 })
            {
                yield return [path, "mapped", value];
                if (!path.EndsWith("-fetch-wrap", StringComparison.Ordinal))
                {
                    yield return [path, "packed", value];
                    yield return [path, "direct", value];
                }
            }
        }
    }

    /// <summary>
    /// 2026-12-18. Select the mapped LDA leaves for both VIC-20 models and the
    /// 1541 entry point. The machine bus fixture has no direct bank.
    /// </summary>
    public static IEnumerable<object[]> MappedBoardCases()
    {
        foreach (var row in SourceCases())
        {
            if (!string.Equals((string)row[1], "mapped", StringComparison.Ordinal))
                continue;

            yield return [row[0], row[2], "vic20"];
            yield return [row[0], row[2], "vic20ntsc"];
            yield return [row[0], row[2], "1541"];
        }
    }

    /// <summary>
    /// 2026-12-18. Use the same source rows for both KERNAL profiles.
    /// </summary>
    public static IEnumerable<object[]> TranslatedVic20Cases()
    {
        foreach (var row in SourceCases())
        {
            if (!string.Equals((string)row[1], "packed", StringComparison.Ordinal))
                continue;

            yield return [row[0], row[2], "vic20"];
            yield return [row[0], row[2], "vic20ntsc"];
        }
    }

    /// <summary>
    /// 2026-12-18. LDA ac-mock-controls.
    /// Run the same comparison against a correct scripted trace and perturb
    /// transfer count, order, kind, data, address, clock and visible CPU state.
    /// </summary>
    [Theory]
    [MemberData(nameof(SourceCases))]
    public void Source_assertions_reject_incorrect_Lda_observations(string path, string fetch, byte value)
    {
        var expected = Expected(path, fetch, value);
        Check(expected, new([.. expected.Transfers], [.. expected.ClosingClocks], expected.Completed));
        var first = expected.Transfers[0];
        Reject(expected with { Transfers = [.. expected.Transfers.Skip(1)] });
        Reject(expected with { Transfers = [.. expected.Transfers, first] });
        Reject(WithFirst(first with { Clock = first.Clock + 1 }));
        Reject(WithFirst(first with { Data = first.Data ^ 1 }));
        Reject(WithFirst(first with { Address = unchecked((ushort)(first.Address + 1)) }));
        Reject(WithFirst(first with { Kind = Access.Write }));
        if (expected.Transfers.Length > 1)
        {
            Reject(expected with { Transfers = [expected.Transfers[1], first, .. expected.Transfers.Skip(2)] });
        }

        Reject(expected with { ClosingClocks = [.. expected.ClosingClocks.SkipLast(1)] });
        var lastClock = expected.ClosingClocks[^1];
        Reject(expected with
        {
            ClosingClocks = [.. expected.ClosingClocks.SkipLast(1), lastClock with { A = (byte)(lastClock.A ^ 1) }]
        });
        Reject(expected with { Completed = expected.Completed with { P = (byte)(expected.Completed.P ^ 1) } });
        Reject(expected with { Completed = expected.Completed with { Pc = expected.ClosingClocks[0].Pc } });
        Reject(expected with { Completed = expected.Completed with { X = (byte)(expected.Completed.X ^ 1) } });
        Reject(expected with { Completed = expected.Completed with { Y = (byte)(expected.Completed.Y ^ 1) } });
        Reject(expected with { Completed = expected.Completed with { S = (byte)(expected.Completed.S ^ 1) } });
        return;

        Observation WithFirst(Transfer replacement) =>
            expected with { Transfers = [replacement, .. expected.Transfers.Skip(1)] };
        void Reject(Observation wrong) => Assert.ThrowsAny<XunitException>(() => Check(expected, wrong));
    }

    private static void Check(Observation expected, Observation observed)
    {
        Assert.Equal(expected.Transfers, observed.Transfers);
        Assert.Equal(expected.ClosingClocks, observed.ClosingClocks);
        Assert.Equal(expected.Completed, observed.Completed);
    }

    /// <summary>
    /// 2026-12-18. Project the source contract onto the mapped physical bus
    /// boundary: one address, value and direction for each transfer.
    /// </summary>
    [Theory]
    [MemberData(nameof(SourceCases))]
    public void Mapped_board_assertions_discriminate_physical_reads_and_retirement(string path, string fetch, byte value)
    {
        var expected = Expected(path, fetch, value);
        CheckPhysicalProjection(expected);
        if (string.Equals(fetch, "mapped", StringComparison.Ordinal))
            CheckPhysicalProjection(WithDriveTransferClocks(path, expected));
    }

    private static void CheckPhysicalProjection(Observation expected)
    {
        var physical = expected.Transfers.Select(Physical).ToArray();
        CheckBoard(expected, physical, expected.Completed);
        Assert.ThrowsAny<XunitException>(() => CheckBoard(expected, physical.Skip(1), expected.Completed));
        Assert.ThrowsAny<XunitException>(() => CheckBoard(expected,
            physical.Select(item => item with { Clock = item.Clock + 1 }), expected.Completed));
        Assert.ThrowsAny<XunitException>(() => CheckBoard(expected, physical, expected.ClosingClocks[0]));
    }

    /// <summary>
    /// 2026-12-18. Bind the physical mapped LDA assertions to the shared CPU
    /// reached through the VIC-20 PAL, NTSC and 1541 machine builders.
    /// </summary>
    [Theory]
    [MemberData(nameof(MappedBoardCases))]
    public void Mapped_Lda_runs_through_the_shared_machine_cpu(string path, byte value, string board)
    {
        var expected = Expected(path, "mapped", value);
        var drive = string.Equals(board, "1541", StringComparison.Ordinal);
        if (drive)
            expected = WithDriveTransferClocks(path, expected);

        var opening = expected.ClosingClocks[0];
        var builder = new ArchitectureBuilder(new FixtureRoms());
        var machine = drive
            ? builder.Build(new C1541Descriptor())
            : builder.Build(new Vic20Descriptor(board));
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        cpu.PC = opening.Pc;
        cpu.A = opening.A;
        cpu.X = opening.X;
        cpu.Y = opening.Y;
        cpu.S = opening.S;
        cpu.P = opening.P;

        var memory = new MappedMemory(machine.Clock, expected.Transfers, expected.Completed.Pc);
        machine.Bus.RegisterDevice(memory);
        var closingClocks = new ClosingClockAudit(cpu);
        machine.Clock.Register(closingClocks);
        machine.Clock.Step(expected.ClosingClocks.Length);
        CheckBoard(expected, memory.Transfers, new State(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P));
        Assert.Equal(expected.ClosingClocks, closingClocks.States);
    }

    /// <summary>
    /// 2026-12-18, the eight LDA FRs ac-direct-fetch. Compare the translated
    /// packet, body transfers, and registers while the clock crosses fetch.
    /// </summary>
    [Theory]
    [MemberData(nameof(TranslatedVic20Cases))]
    public void Translated_Lda_uses_the_Vic20_Kernal_fetch_view(string path, byte value, string profile)
    {
        const ushort start = 0xE120;
        var expected = Expected(path, "packed", value, start);
        var machine = BuildTranslatedVic20(profile, expected, out var observed);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var opening = expected.ClosingClocks[0];
        cpu.SetNextInstructionAddress(start);
        cpu.A = opening.A;
        cpu.X = opening.X;
        cpu.Y = opening.Y;
        cpu.S = opening.S;
        cpu.P = opening.P;

        var closingClocks = new ClosingClockAudit(cpu);
        machine.Clock.Register(closingClocks);
        machine.Clock.Step(expected.ClosingClocks.Length);
        var registers = new State(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
        CheckTranslated(expected, new Observation(observed.ToArray(), [.. closingClocks.States], registers));
        Assert.Equal(expected.ClosingClocks, closingClocks.States);
    }

    /// <summary>
    /// 2026-12-18, LDA ac-direct-fetch. Prove the exclusive stock VICE
    /// boundary: FFFC has a complete window and FFFD uses mapped reads.
    /// </summary>
    [Theory]
    [InlineData("vic20", (ushort)0xFFFC, true)]
    [InlineData("vic20", (ushort)0xFFFD, false)]
    [InlineData("vic20ntsc", (ushort)0xFFFC, true)]
    [InlineData("vic20ntsc", (ushort)0xFFFD, false)]
    public void Kernal_translation_has_a_strict_upper_limit(string profile, ushort start, bool packed)
    {
        const byte value = 0x80;
        var seed = Expected("immediate", "packed", value, start);
        var expected = Expected("immediate", packed ? "packed" : "mapped", value, start);
        var machine = BuildTranslatedVic20(profile, seed, out var observed);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        cpu.SetNextInstructionAddress(start);
        cpu.A = InitialA;
        cpu.P = InitialP;
        cpu.S = InitialS;
        cpu.X = 0x0C;
        cpu.Y = 0x21;
        machine.Clock.Step(2);

        CheckTranslated(expected, new Observation(observed.ToArray(), [],
            new State(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P)));
    }

    /// <summary>
    /// 2026-12-18, LDA ac-direct-fetch. A sequential INC_PC from BASIC to
    /// KERNAL does not translate the bank. The previous JUMP selected a
    /// mapped fetch, so both opcodes use the mapped path.
    /// </summary>
    [Theory]
    [InlineData("vic20")]
    [InlineData("vic20ntsc")]
    public void Sequential_PC_across_the_Kernal_start_does_not_translate(string profile)
    {
        byte[] basic = new byte[Vic20ViceRomNames.BasicRomSize];
        basic[^2] = 0xA9;
        basic[^1] = 0x03;
        byte[] kernal = new byte[Vic20ViceRomNames.KernalRomSize];
        kernal[0] = 0xA9;
        kernal[1] = 0x53;
        var transfers = new List<Transfer>();
        FetchAudit? audit = null;
        var builder = new ArchitectureBuilder(new FixtureRoms(kernal, basic));
        var machine = builder.BuildVic20Machine(new Vic20Descriptor(profile), bus => audit = new FetchAudit(bus, transfers));
        Assert.NotNull(audit);
        audit.Clock = machine.Clock;
        audit.Origin = machine.Clock.TotalCycles;
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        StartVic20InstructionFixture(machine);
        cpu.SetNextInstructionAddress(0xDFFE);
        machine.Clock.Step(4);
        Assert.Equal((byte)0x53, cpu.A);
        Assert.Equal((ushort)0xE002, cpu.PC);
        Assert.DoesNotContain(transfers, item => item.Kind == Access.PackedFetch);
        Transfer[] expected =
        [
            new(1, Access.Read, 0xDFFE, 0xA9), new(2, Access.Read, 0xDFFF, 0x03),
            new(3, Access.Read, 0xE000, 0xA9), new(4, Access.Read, 0xE001, 0x53)
        ];
        Assert.Equal(expected, transfers.Select(Physical));
    }

    /// <summary>
    /// 2026-12-18, LDA ac-direct-fetch mock evidence. The physical comparator
    /// retains packed captures as a separate operation and checks their data.
    /// </summary>
    [Theory]
    [InlineData("immediate", (byte)0x12)]
    [InlineData("absolute-x-cross", (byte)0x80)]
    public void Translated_comparator_rejects_a_mapped_fetch_or_wrong_packet(string path, byte value)
    {
        var expected = Expected(path, "packed", value, 0xE120);
        CheckTranslated(expected, expected with { Transfers = [.. expected.Transfers], ClosingClocks = [] });
        var first = expected.Transfers[0];
        Assert.ThrowsAny<XunitException>(() =>
            CheckTranslated(expected, expected with { Transfers = [first with { Kind = Access.Read }, .. expected.Transfers.Skip(1)] }));
        Assert.ThrowsAny<XunitException>(() =>
            CheckTranslated(expected, expected with { Transfers = [first with { Data = first.Data ^ 0x10000 }, .. expected.Transfers.Skip(1)] }));
    }

    private static void CheckTranslated(Observation expected, Observation observed)
    {
        Assert.Equal(expected.Transfers.Select(item => item.Kind == Access.PackedFetch ? item : Physical(item)),
            observed.Transfers.Select(item => item.Kind == Access.PackedFetch ? item : Physical(item)));
        Assert.Equal(expected.Completed, observed.Completed);
    }

    /// <summary>
    /// 2026-12-18, LDA ac-register-result. Sample after the CPU transfer and
    /// before the board clock performs the shared post-clock completion.
    /// 2026-12-18, FR-MOS6502-OP-STA-ZP-001 ac-store-clock-order.
    /// Observe any write that has already reached the bus.
    /// </summary>
    private sealed class ClosingClockAudit(Mos6502 cpu, Action? sampleTransfers = null) : IClockedDevice
    {
        public DeviceId Id => new(0xFF02);
        public string Name => "LDA closing clock audit";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi2;
        public List<State> States { get; } = [];
        public void Tick()
        {
            States.Add(new State(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P));
            sampleTransfers?.Invoke();
        }
        public void Reset() => States.Clear();
    }

    /// <remarks>2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-branch-closing-clocks.
    /// Record a translated control transfer at the same board seam as instruction capture.
    /// Keep the packet's four-byte window owned by KERNAL when the branch reads fall-through.</remarks>
    private static IMachine BuildTranslatedVic20(string profile, Observation expected, out List<Transfer> observed,
        Action<int, ushort>? sampleJump = null)
    {
        var packet = expected.Transfers[0];
        byte[] kernal = new byte[Vic20ViceRomNames.KernalRomSize];
        var offset = packet.Address - 0xE000;
        kernal[offset] = (byte)packet.Data;
        kernal[offset + 1] = (byte)(packet.Data >> 8);
        kernal[offset + 2] = (byte)(packet.Data >> 16);
        var body = new List<Transfer>();
        foreach (var transfer in expected.Transfers.Skip(1))
        {
            var packetOffset = transfer.Address - packet.Address;
            if (packetOffset is < 0 or > 3 || transfer.Kind is Access.Write or Access.DummyWrite)
            {
                body.Add(transfer);
                continue;
            }

            if (packetOffset < 3)
                Assert.Equal((byte)transfer.Data, kernal[offset + packetOffset]);
            else
                kernal[offset + packetOffset] = (byte)transfer.Data;
        }
        var transfers = new List<Transfer>();
        FetchAudit? audit = null;
        var builder = new ArchitectureBuilder(new FixtureRoms(kernal));
        var machine = builder.BuildVic20Machine(new Vic20Descriptor(profile),
            bus => audit = new FetchAudit(bus, transfers, sampleJump));
        Assert.NotNull(audit);
        machine.Bus.RegisterDevice(new MappedMemory(machine.Clock, [.. body], expected.Completed.Pc, claimsAll: false));
        audit.Clock = machine.Clock;
        audit.Origin = machine.Clock.TotalCycles;
        observed = transfers;
        return machine;
    }

    /// <summary>
    /// 2026-12-18. Count actual translated captures separately from the
    /// physical CPU bus callbacks without changing the board's mapping.
    /// 2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-branch-closing-clocks.
    /// Record instruction jump notifications separately from bus transfers.
    /// </summary>
    private sealed class FetchAudit(IBus inner, List<Transfer> transfers, Action<int, ushort>? sampleJump = null) : IBus
    {
        public IClock? Clock { get; set; }
        public long Origin { get; set; }
        /// <summary>2026-12-19, ac-jam-clock-order. Record the drive handler's temporary source clock when requested.</summary>
        public Func<long>? SourceCycle { get; set; }
        public byte Read(ushort address) => Observe(Access.Read, address, inner.Read(address));
        public byte ReadDummy(ushort address) => Observe(Access.DummyRead, address, inner.ReadDummy(address));
        public byte ReadInstruction(ushort instructionAddress, ushort address) =>
            Observe(Access.MappedFetch, address, inner.ReadInstruction(instructionAddress, address));
        public bool CanCapturePackedInstruction(ushort instructionAddress) =>
            inner.CanCapturePackedInstruction(instructionAddress);
        /// <summary>2026-12-19, ac-direct-fetch. Record scalar reads independently of mapped bus callbacks.</summary>
        public bool CanReadScalarInstruction(ushort instructionAddress) => inner.CanReadScalarInstruction(instructionAddress);
        public byte ReadScalarInstruction(ushort address) => Observe(Access.DirectFetch, address, inner.ReadScalarInstruction(address));
        public uint CapturePackedInstruction(ushort instructionAddress)
        {
            var packet = inner.CapturePackedInstruction(instructionAddress);
            if (Clock is not null)
                transfers.Add(new(checked((int)(Clock.TotalCycles - Origin)), Access.PackedFetch, instructionAddress, packet));
            return packet;
        }
        public void NotifyInstructionJump(ushort instructionAddress, bool forceRefresh)
        {
            if (!forceRefresh && Clock is not null)
                sampleJump?.Invoke(checked((int)(Clock.TotalCycles - Origin)), instructionAddress);
            inner.NotifyInstructionJump(instructionAddress, forceRefresh);
        }
        public byte Peek(ushort address) => inner.Peek(address);
        public void RegisterDevice(IAddressSpace device) => inner.RegisterDevice(device);
        public void UnregisterDevice(IAddressSpace device) => inner.UnregisterDevice(device);
        public void Write(ushort address, byte value) => inner.Write(address, Observe(Access.Write, address, value));
        public void WriteDummy(ushort address, byte value) =>
            inner.WriteDummy(address, Observe(Access.DummyWrite, address, value));

        private byte Observe(Access kind, ushort address, byte value)
        {
            if (Clock is not null)
                transfers.Add(new(checked((int)((SourceCycle?.Invoke() ?? Clock.TotalCycles) - Origin)), kind, address, value));
            return value;
        }
    }

    /// <summary>
    /// 2026-12-18. Keep the common addressing and data observations, with
    /// the drive's clock batching from pinned VICE 6510core.c:583-587,
    /// 618-620,640-647,1323-1330,3120-3122,3184-3186 and 3196-3198.
    /// </summary>
    private static Observation WithDriveTransferClocks(string path, Observation expected)
    {
        var slots = path switch
        {
            "zero-index-zero" or "zero-index-no-wrap" or "zero-index-wrap" => new[] { 1, 2, 3, 3 },
            "indirect-x-same-page" or "indirect-x-index-wrap" or "indirect-x-pointer-wrap" => [1, 2, 6, 6, 6, 6],
            "indirect-y-same-page" => [1, 2, 5, 5, 5],
            "indirect-y-cross" or "indirect-y-wrap" => [1, 2, 5, 5, 6, 6],
            _ => null
        };
        if (slots is null)
            return expected;

        var closingClocks = (State[])expected.ClosingClocks.Clone();
        if (path.StartsWith("zero-index-", StringComparison.Ordinal))
            closingClocks[2] = closingClocks[2] with { A = expected.Completed.A };

        return expected with
        {
            Transfers = expected.Transfers.Select((transfer, index) => transfer with { Clock = slots[index] }).ToArray(),
            ClosingClocks = closingClocks
        };
    }

    private static Transfer Physical(Transfer item) =>
        item with { Kind = item.Kind == Access.Write ? Access.Write : Access.Read };

    private static void CheckBoard(Observation expected, IEnumerable<Transfer> transfers, State retired)
    {
        Assert.Equal(expected.Transfers.Select(Physical), transfers);
        Assert.Equal(expected.Completed, retired);
    }

    /// <summary>
    /// 2026-12-18. Supply deterministic CPU-visible bytes independently of
    /// the emulator's reads. Record accesses using the board's own clock.
    /// </summary>
    private sealed class MappedMemory(IClock clock, Transfer[] script, ushort successor, bool claimsAll = true) : IAddressSpace
    {
        private readonly long _origin = clock.TotalCycles;
        private readonly Dictionary<ushort, Queue<byte>> _reads = script.GroupBy(item => item.Address)
            .ToDictionary(group => group.Key, group => new Queue<byte>(group.Select(item => (byte)item.Data)));

        public DeviceId Id => new(0xFF01);
        public string Name => "LDA test memory";
        public List<Transfer> Transfers { get; } = [];
        public bool HandlesAddress(ushort address) => claimsAll || _reads.ContainsKey(address);
        public void Reset() => Transfers.Clear();

        public byte Peek(ushort address) => _reads.TryGetValue(address, out var values) && values.TryPeek(out var value)
            ? value
            : address == successor ? (byte)0xEA : (byte)0xC7;

        public byte Read(ushort address)
        {
            var value = Peek(address);
            if (_reads.TryGetValue(address, out var values))
                values.TryDequeue(out _);
            Transfers.Add(new(checked((int)(clock.TotalCycles - _origin)), Access.Read, address, value));
            return value;
        }

        public void Write(ushort address, byte value) =>
            Transfers.Add(new(checked((int)(clock.TotalCycles - _origin)), Access.Write, address, value));
    }

    /// <summary>2026-12-18. Construct stock board topology without external ROM files.</summary>
    /// <remarks>2026-12-19, ac-drive-disabled-trap-ffff. Allow a caller to supply controlled DOS ROM bytes.</remarks>
    private sealed class FixtureRoms(byte[]? kernal = null, byte[]? basic = null, byte[]? driveDos = null) : IRomProvider
    {
        public bool IsAvailable(string romName, string architecture) => SizeOf(romName) > 0;
        public ReadOnlyMemory<byte> LoadRom(string romName, string architecture) => romName switch
        {
            Vic20ViceRomNames.KernalPal or Vic20ViceRomNames.KernalNtsc when kernal is not null => kernal,
            Vic20ViceRomNames.Basic when basic is not null => basic,
            C1541ViceRomNames.Dos1541 when driveDos is not null => driveDos,
            _ => new byte[SizeOf(romName)]
        };

        private static int SizeOf(string name) => name switch
        {
            C1541ViceRomNames.Dos1541 => 0x4000,
            Vic20ViceRomNames.Basic => Vic20ViceRomNames.BasicRomSize,
            Vic20ViceRomNames.KernalPal or Vic20ViceRomNames.KernalNtsc => Vic20ViceRomNames.KernalRomSize,
            Vic20ViceRomNames.Character => Vic20ViceRomNames.CharacterRomSize,
            _ => 0
        };
    }

    private static Observation Expected(string path, string fetch, byte value, ushort start = Start)
    {
        var (opcode, operand, width, x, y, body) = path switch
        {
            "immediate" or "immediate-fetch-wrap" => (0xA9, (int)value, 2, 0x0C, 0x21, Array.Empty<Transfer>()),
            "zero-first" => (0xA5, 0x00, 2, 0x0C, 0x21, new Transfer[] { new(3, Access.Read, 0x0000, value) }),
            "zero-last" => (0xA5, 0xFF, 2, 0x0C, 0x21, new Transfer[] { new(3, Access.Read, 0x00FF, value) }),
            "zero-index-zero" => (0xB5, 0x50, 2, 0x00, 0x21, ZeroIndexed(0x50, 0x50, value)),
            "zero-index-no-wrap" => (0xB5, 0x50, 2, 0x02, 0x21, ZeroIndexed(0x50, 0x52, value)),
            "zero-index-wrap" => (0xB5, 0xFF, 2, 0x02, 0x21, ZeroIndexed(0xFF, 0x01, value)),
            "absolute" or "absolute-fetch-wrap" => (0xAD, 0x1250, 3, 0x0C, 0x21, new Transfer[] { new(4, Access.Read, 0x1250, value) }),
            "absolute-x-same-page" => (0xBD, 0x12FD, 3, 0x02, 0x21, new Transfer[] { new(4, Access.Read, 0x12FF, value) }),
            "absolute-x-cross" => (0xBD, 0x12FE, 3, 0x02, 0x21, Crossing(4, 0x1200, 0x1300, value)),
            "absolute-x-wrap" => (0xBD, 0xFFFF, 3, 0x02, 0x21, Crossing(4, 0xFF01, 0x0001, value)),
            "absolute-y-same-page" => (0xB9, 0x12FD, 3, 0x0C, 0x02, new Transfer[] { new(4, Access.Read, 0x12FF, value) }),
            "absolute-y-cross" => (0xB9, 0x12FE, 3, 0x0C, 0x02, Crossing(4, 0x1200, 0x1300, value)),
            "absolute-y-wrap" => (0xB9, 0xFFFF, 3, 0x0C, 0x02, Crossing(4, 0xFF01, 0x0001, value)),
            "indirect-x-same-page" => (0xA1, 0x80, 2, 0x02, 0x21, IndirectX(0x80, 0x82, 0x83, value)),
            "indirect-x-index-wrap" => (0xA1, 0xFE, 2, 0x04, 0x21, IndirectX(0xFE, 0x02, 0x03, value)),
            "indirect-x-pointer-wrap" => (0xA1, 0xFD, 2, 0x02, 0x21, IndirectX(0xFD, 0xFF, 0x00, value)),
            "indirect-y-same-page" => (0xB1, 0x80, 2, 0x0C, 0x02,
                new Transfer[] { new(3, Access.Read, 0x80, 0xFD), new(4, Access.Read, 0x81, 0x12), new(5, Access.Read, 0x12FF, value) }),
            "indirect-y-cross" => (0xB1, 0x80, 2, 0x0C, 0x02,
                [new(3, Access.Read, 0x80, 0xFE), new(4, Access.Read, 0x81, 0x12), .. Crossing(5, 0x1200, 0x1300, value)]),
            "indirect-y-wrap" => (0xB1, 0xFF, 2, 0x0C, 0x02,
                [new(3, Access.Read, 0xFF, 0xFF), new(4, Access.Read, 0x00, 0xFF), .. Crossing(5, 0xFF01, 0x0001, value)]),
            _ => throw new ArgumentOutOfRangeException(nameof(path), path, null)
        };
        var pc = path.EndsWith("-fetch-wrap", StringComparison.Ordinal) ? ushort.MaxValue : start;
        var low = unchecked((byte)operand);
        var high = width == 3 ? (byte)(operand >> 8) : (byte)0x57;
        var operandAddress = unchecked((ushort)(pc + 1));
        var highAddress = unchecked((ushort)(pc + 2));
        Transfer[] fetches;
        if (string.Equals(fetch, "packed", StringComparison.Ordinal))
        {
            fetches = [new(1, Access.PackedFetch, pc, (uint)(opcode | (low << 8) | (high << 16)))];
        }
        else
        {
            var kind = string.Equals(fetch, "mapped", StringComparison.Ordinal) ? Access.MappedFetch : Access.DirectFetch;
            fetches = width == 2
                ? [new(1, kind, pc, (byte)opcode), new(2, kind, operandAddress, low)]
                : [new(1, kind, pc, (byte)opcode), new(2, kind, operandAddress, low), new(3, kind, highAddress, high)];
        }

        State opening = new(pc, InitialA, (byte)x, (byte)y, InitialS, InitialP);
        var lastClock = body.Length == 0 ? width : body[^1].Clock;
        var clocks = Enumerable.Repeat(opening, lastClock).ToArray();
        if (body.Length != 0)
        {
            clocks[^1] = opening with { A = value };
        }

        var status = value switch { 0 => (byte)0x6F, 0x80 => (byte)0xED, _ => InitialP };
        var closed = opening with { Pc = unchecked((ushort)(pc + width)), A = value, P = status };
        return new([.. fetches, .. body], clocks, closed);
    }

    private static Transfer[] ZeroIndexed(ushort dummy, ushort effective, byte value) =>
        [new(3, Access.DummyRead, dummy, 0xA3), new(4, Access.Read, effective, value)];

    private static Transfer[] Crossing(int clock, ushort dummy, ushort effective, byte value) =>
        [new(clock, Access.DummyRead, dummy, 0xA3), new(clock + 1, Access.Read, effective, value)];

    private static Transfer[] IndirectX(ushort dummy, ushort low, ushort high, byte value) =>
        [new(3, Access.DummyRead, dummy, 0xA3), new(4, Access.Read, low, 0x30),
            new(5, Access.Read, high, 0x12), new(6, Access.Read, 0x1230, value)];
}
