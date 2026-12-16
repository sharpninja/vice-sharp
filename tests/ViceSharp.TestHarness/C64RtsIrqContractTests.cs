using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.C64ObserverAccess;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, FR-MOS6510-INTERRUPT-001, TR-CYCLE-001 ac-04 and TEST-CPU-001 ac-12.
/// Pin the observed RTS return and CIA1 IRQ boundaries on the C64.
/// </summary>
/// <remarks>2026-12-12: FR-MOS6510-INTERRUPT-001 (ac-04); TEST-CPU-001 (ac-04, ac-12); TR-CYCLE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64RtsIrqContractTests
{
    /// <summary>Retains the existing Transfer contract declaration and behavior.</summary>
    /// <param name="Kind">The existing Kind input.</param>
    /// <param name="Address">The existing Address input.</param>
    /// <param name="Data">The existing Data input.</param>
    /// <remarks>2026-12-12: FR-CIA-007 (ac-01, ac-04, ac-05); FR-MOS6510-INTERRUPT-001 (ac-01, ac-04, ac-05); TEST-CPU-001 (ac-01, ac-04, ac-05, ac-12); TR-CYCLE-001 (ac-01, ac-04, ac-05). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Transfer(C64ObserverAccess Kind, ushort Address, byte Data);
    private sealed record Fixture(int? FirstIrqGateOffset, Transfer[] Transfers);

    private const ulong FirstGate = 89;
    private const byte IrqPending = 2;
    private const ushort SetupStart = 0x8100;
    private const string TestBasic = "rts-irq-test-basic";
    private const string TestKernal = "rts-irq-test-kernal";
    private const string TestCharacter = "rts-irq-test-character";

    private static readonly Transfer[] Rts =
    [
        new(Read, 0x8000, 0x60),
        new(Read, 0x8001, 0xEA),
        new(DummyRead, 0x01FD, 0x20),
        new(Read, 0x01FE, 0x02),
        new(Read, 0x01FF, 0x80),
        new(Read, 0x8002, 0xEA)
    ];

    private static readonly Transfer[] Lda = [new(Read, 0x8003, 0xA9), new(Read, 0x8004, 0x20)];

    private static Transfer[] Interrupt(ushort pc, byte interruptedA) =>
    [
        new(Write, 0x01FF, 0x80), new(Write, 0x01FE, (byte)pc), new(Write, 0x01FD, 0x20),
        new(Read, 0xFFFE, 0x00), new(Read, 0xFFFF, 0x90),
        new(Read, 0x9000, 0x8D), new(Read, 0x9001, 0x00), new(Read, 0x9002, 0xC0),
        new(Write, 0xC000, interruptedA)
    ];

    private static Fixture Case(string name) => name switch
    {
        "rts-no-irq" => new(null, [.. Rts, .. Lda, new(Read, 0x8005, 0xEA)]),
        "irq-on-rts-last" => new(5, [.. Rts, .. Lda, new(DummyRead, 0x8005, 0xEA), new(DummyRead, 0x8005, 0xEA),
            .. Interrupt(0x8005, 0x20)]),
        "irq-on-lda-last" => new(7, [.. Rts, .. Lda, new(Read, 0x8005, 0xEA), new(Read, 0x8006, 0xEA),
            new(DummyRead, 0x8006, 0xEA), new(DummyRead, 0x8006, 0xEA), .. Interrupt(0x8006, 0x20)]),
        "early-fast-cia" => new(4, [.. Rts, new(DummyRead, 0x8003, 0xA9), new(DummyRead, 0x8003, 0xA9),
            .. Interrupt(0x8003, 0x00)]),
        "early-slow-cia" => Case("irq-on-rts-last") with { FirstIrqGateOffset = 4 },
        "intermediate-fast-cia" => Case("irq-on-rts-last") with { FirstIrqGateOffset = 6 },
        "intermediate-slow-cia" => Case("irq-on-lda-last") with { FirstIrqGateOffset = 6 },
        _ => throw new ArgumentOutOfRangeException(nameof(name))
    };

    /// <summary>2026-11-24, TR-CYCLE-001 ac-04. Select the measured RTS and late/early CIA IRQ cases.</summary>
    public static TheoryData<string> Cases => new()
    {
        "rts-no-irq", "irq-on-rts-last", "irq-on-lda-last", "early-fast-cia", "early-slow-cia",
        "intermediate-fast-cia", "intermediate-slow-cia"
    };

    /// <summary>
    /// 2026-11-24, FR-MOS6510-INTERRUPT-001 and TR-CYCLE-001 ac-04.
    /// Use case: Verify the exact RTS and IRQ assertions with correct and wrong mock transfers.
    /// Acceptance: A wrong clock, address, byte, direction, IRQ gate or missing transfer is rejected.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Raw_Rts_Irq_assertions_reject_wrong_mock_transfers(string name)
    {
        var fixture = Case(name);
        C64ObserverRecord[] mock = fixture.Transfers.Select((transfer, index) =>
            new C64ObserverRecord(index * 2 + 1, ClockPhase.Phi2, true, true, transfer.Kind, transfer.Address,
                transfer.Data, fixture.FirstIrqGateOffset is { } irq && index >= irq ? IrqPending : (byte)0,
                false, FirstGate + (ulong)index)).ToArray();

        AssertReference(name, mock);
        Reject(1, mock[1] with { Clock = FirstGate + 2 });
        Reject(1, mock[1] with { Address = 0x8002 });
        Reject(1, mock[1] with { Data = 0 });
        Reject(2, mock[2] with { Access = DummyWrite });
        Reject(0, mock[0] with { InterruptMask = IrqPending });
        Assert.ThrowsAny<XunitException>(() => AssertReference(name, mock.Skip(1)));

        void Reject(int index, C64ObserverRecord replacement)
        {
            var wrong = (C64ObserverRecord[])mock.Clone();
            wrong[index] = replacement;
            Assert.ThrowsAny<XunitException>(() => AssertReference(name, wrong));
        }
    }

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-CPU-001 ac-12.
    /// Apply the same assertions to mock rows and pinned native capture rows.
    /// </summary>
    internal static void AssertReference(string name, IEnumerable<C64ObserverRecord> rows)
    {
        var fixture = Case(name);
        var phi2 = rows.Where(row => row.Phase == ClockPhase.Phi2).ToArray();
        Assert.Equal(fixture.Transfers.Length, phi2.Length);
        var firstIrq = Array.FindIndex(phi2, row => (row.InterruptMask & IrqPending) != 0);
        Assert.Equal(fixture.FirstIrqGateOffset ?? -1, firstIrq);
        for (int index = 0; index < phi2.Length; index++)
        {
            var row = phi2[index];
            var expected = fixture.Transfers[index];
            Assert.Equal(FirstGate + (ulong)index, row.Clock);
            Assert.Equal(index * 2 + 1L, row.HalfCycle);
            Assert.Equal(expected.Kind, row.Access);
            Assert.Equal(expected.Address, row.Address);
            Assert.Equal(expected.Data, row.Data);
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-05 and TEST-CPU-001 ac-12.
    /// CIA1 timer configurations retained in the R9 monitor captures.
    /// </summary>
    public static TheoryData<string, bool, int> CiaBindings => new()
    {
        { "rts-no-irq", false, -1 }, { "rts-no-irq", true, -1 },
        { "early-slow-cia", false, 16 }, { "early-fast-cia", true, 16 },
        { "irq-on-rts-last", false, 17 }, { "irq-on-rts-last", true, 17 },
        { "intermediate-slow-cia", false, 18 }, { "intermediate-fast-cia", true, 18 },
        { "irq-on-lda-last", false, 19 }, { "irq-on-lda-last", true, 19 }
    };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-01/ac-05, FR-CIA-007 ac-01 and TEST-CPU-001 ac-12.
    /// Use case: Bind the native RTS and IRQ fixtures to the actual CPU, CIA1 and combined line.
    /// Acceptance: Match the physical transfers, first pending IRQ gate and handler write under both CIA revisions.
    /// </summary>
    [Theory]
    [MemberData(nameof(CiaBindings))]
    public void Real_cia_and_clocked_cpu_match_recorded_rts_irq_boundaries(string name, bool fastCia, int timer)
    {
        var irq = new InterruptLine(InterruptType.Irq);
        var nmi = new InterruptLine(InterruptType.Nmi);
        var bus = new BasicBus();
        var ram = new SimpleRam();
        bus.RegisterDevice(ram);
        var cia = new Mos6526(bus, irq)
        {
            BaseAddress = 0xDC00,
            Revision = fastCia ? Mos6526.ChipRevision.Mos6526A : Mos6526.ChipRevision.Mos6526
        };
        bus.RegisterDevice(cia);
        cia.Reset();
        for (var i = 0; i < 6; i++)
            cia.Tick();

        LoadProgram(timer, ram.Write);

        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add)) { PC = SetupStart, S = 0xFD, P = 0x24 };
        var clock = new SystemClock(985248, cpu, irq, nmi);
        clock.AdoptElapsedCycles(6);
        clock.RegisterStagedCpu(new Mos6502.CycleExecution(cpu, typed.Add));
        clock.Register(cia);
        AssertClockedFixture(name, clock, physical, typed, () => irq.IsAsserted, ram.Peek);
    }

    /// <summary>
    /// 2026-11-27, FR-MOS6510-INTERRUPT-001 ac-01/ac-05 and TEST-CPU-001 ac-12.
    /// Use case: Run the same native windows through the production PAL
    /// board with each board's VIC-II and CIA1 revisions.
    /// Acceptance: The mapped bus has the captured clock, direction, address,
    /// data and first IRQ gate, including the handler's accumulator write.
    /// </summary>
    [Theory]
    [MemberData(nameof(CiaBindings))]
    public void Board_factory_preserves_RTS_and_IRQ_boundaries(string name, bool fastCia, int timer) =>
        VerifyBoardTiming(name, fastCia, timer);

    /// <summary>2026-11-28, TEST-CPU-001 ac-12. Share the strict PAL RTS/IRQ binding with the baseline regression cases.</summary>
    internal static void VerifyBoardTiming(string name, bool fastCia, int timer)
    {
        var profile = fastCia ? C64MachineProfiles.C64CPal : C64MachineProfiles.C64Pal;
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        var descriptor = new C64Descriptor(profile with
        {
            BasicRomName = TestBasic,
            KernalRomName = TestKernal,
            CharacterRomName = TestCharacter,
            CoreDefinition = core with { UseStagedCpu = true, UsePackedInstructionFetch = false, StartupRandomSeed = 1 }
        });

        List<C64CpuBusTransfer> physical = [];
        List<Mos6502.BusCycleTransfer> typed = [];
        var machine = new ArchitectureBuilder(new FixtureRoms())
            .BuildC64Machine(descriptor, bus => new C64CpuBusCapture(bus, physical.Add));
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var memory = Assert.IsType<C64MemoryMap>(machine.Devices.GetByRole(DeviceRole.SystemRam));
        var video = machine.Devices.GetByRole(DeviceRole.VideoChip);
        if (fastCia)
            Assert.IsType<Mos8565>(video);
        else
            Assert.IsType<Mos6569>(video);

        Assert.Equal((long)6, clock.TotalCycles);
        Assert.Equal(SetupStart, cpu.PC);
        cpu.S = 0xFD;
        cpu.P = 0x24;
        LoadProgram(timer, (address, data) => memory.Span[address] = data);

        physical.Clear();
        Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution).TransferObserver = typed.Add;
        AssertClockedFixture(name, clock, physical, typed, () => clock.LiveIrqAsserted, machine.Bus.Peek);
    }

    /// <summary>
    /// 2026-11-27, TR-CYCLE-001 ac-04 and TEST-CPU-001 ac-12.
    /// Bind one fixture to both timed and physical observations through the handler write.
    /// </summary>
    private static void AssertClockedFixture(string name, SystemClock clock, List<C64CpuBusTransfer> physical,
        List<Mos6502.BusCycleTransfer> typed, Func<bool> irqAsserted, Func<ushort, byte> peek)
    {
        var fixture = Case(name);
        List<C64ObserverRecord> observed = [];
        var finalGate = FirstGate + (ulong)fixture.Transfers.Length - 1;
        for (ulong gate = 7; gate <= finalGate; gate++)
        {
            clock.Step();
            var transfer = Assert.Single(typed);
            Assert.Equal(new C64CpuBusTransfer(transfer.Access == Mos6502.BusCycleAccess.Write, transfer.Address, transfer.Data),
                Assert.Single(physical));
            if (gate >= FirstGate)
            {
                var access = transfer.Access switch
                {
                    Mos6502.BusCycleAccess.Read => Read,
                    Mos6502.BusCycleAccess.DummyRead => DummyRead,
                    Mos6502.BusCycleAccess.Write => Write,
                    _ => throw new InvalidOperationException($"Unexpected transfer {transfer.Access}.")
                };
                observed.Add(new((long)(gate - FirstGate) * 2 + 1, ClockPhase.Phi2, true, true, access,
                    transfer.Address, transfer.Data, irqAsserted() ? IrqPending : (byte)0, false, (ulong)clock.TotalCycles));
            }
            typed.Clear();
            physical.Clear();
        }
        AssertReference(name, observed);
        if (fixture.FirstIrqGateOffset.HasValue)
            Assert.Equal(fixture.Transfers[^1].Data, peek(0xC000));
    }

    /// <summary>
    /// 2026-11-27, TEST-CPU-001 ac-12. Install the exact R9 monitor setup
    /// bytes with the selected CIA timer latch in both target memories.
    /// </summary>
    private static void LoadProgram(int timer, Action<ushort, byte> write)
    {
        WriteBytes(0x01FE, "0280");
        WriteBytes(0x8000, "60EAEAA920EAEA4C0780");
        var latch = timer < 0 ? 0x14 : timer;
        var control = timer < 0 ? 0x18 : 0x19;
        WriteBytes(SetupStart, "78A92F8500A9358501A9008D1AD08D0EDCA97F8D0DDC8D0DDDA9008DFEFFA9908DFFFF" +
            $"A9{latch:X2}8D04DCA9008D05DCA9818D0DDCA9{control:X2}8D0EDCA92048A900284C0080");
        WriteBytes(0x9000, "8D00C0AD0DDC40");

        void WriteBytes(ushort address, string bytes)
        {
            foreach (var value in Convert.FromHexString(bytes))
                write(address++, value);
        }
    }

    /// <summary>
    /// 2026-11-27, TEST-CPU-001 ac-12. Supply reset vector bytes pointing
    /// directly to the independently captured monitor setup.
    /// </summary>
    private sealed class FixtureRoms : IRomProvider
    {
        /// <inheritdoc />
        public bool IsAvailable(string romName, string architecture) =>
            romName is TestBasic or TestKernal or TestCharacter;

        /// <inheritdoc />
        /// <summary>Runs the existing LoadRom contract operation while retaining its inputs and assertions.</summary>
        /// <param name="romName">The existing romName input.</param>
        /// <param name="architecture">The existing architecture input.</param>
        /// <returns>The original contract result, with values and ordering unchanged.</returns>
        /// <remarks>2026-12-12: FR-CIA-007 (ac-01, ac-04, ac-05); FR-MOS6510-INTERRUPT-001 (ac-01, ac-04, ac-05); TEST-CPU-001 (ac-01, ac-04, ac-05, ac-12); TR-CYCLE-001 (ac-01, ac-04, ac-05). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
        public ReadOnlyMemory<byte> LoadRom(string romName, string architecture)
        {
            var rom = new byte[string.Equals(romName, TestCharacter, global::System.StringComparison.Ordinal) ? 0x1000 : 0x2000];
            if (string.Equals(romName, TestKernal, global::System.StringComparison.Ordinal))
            {
                rom[0x1FFC] = (byte)(SetupStart & 0xFF);
                rom[0x1FFD] = (byte)(SetupStart >> 8);
            }

            return rom;
        }
    }
}
