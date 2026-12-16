using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
/// Source witnesses for the five pinned C64 serial registrations, install signature,
/// separate KERNAL fetch view, and enablement independent of the mounted medium.
/// </summary>
public sealed class C64InstalledRomTrapTests
{
    private const ushort Resume = 0xEDAB;
    private const byte RamByte = 0x72;
    private const byte TrapOpcode = 0x02;

    /// <summary>
    /// 2026-11-28, FR-IECVDRIVE-001 ac-c64-clocked-simulated-unit-mode.
    /// Use case: Validate the active IEC resource flags and fetch view for a host session.
    /// Acceptance: Reject a missing unit, a virtual flag on the true-drive path, or a patched data byte.
    /// </summary>
    [Fact]
    public void Mock_host_drive_mode_rejects_missing_flags_and_patched_data()
    {
        AssertHostDriveMode(false, 0x0300, 0x02, 0x20);
        AssertHostDriveMode(true, 0, 0x20, 0x20);
        Assert.ThrowsAny<XunitException>(() => AssertHostDriveMode(false, 0x0100, 0x02, 0x20));
        Assert.ThrowsAny<XunitException>(() => AssertHostDriveMode(false, 0x0300, 0x20, 0x20));
        Assert.ThrowsAny<XunitException>(() => AssertHostDriveMode(false, 0x0300, 0x02, 0x02));
        Assert.ThrowsAny<XunitException>(() => AssertHostDriveMode(true, 0x0100, 0x02, 0x20));
    }

    /// <summary>
    /// 2026-11-28, FR-IECVDRIVE-001 ac-c64-clocked-simulated-unit-mode.
    /// Use case: Create normal PAL host sessions with each drive mode selected.
    /// Acceptance: Only the simulated mode patches qualifying KERNAL fetches. Both read the original data byte.
    /// </summary>
    /// <remarks>2026-12-12: FR-IECVDRIVE-001/ac-c64-clocked-simulated-unit-mode. Real ROM-backed host sessions are registered by C64HostDriveModeIntegrationTests in the separate host integration project. Keep this shared assertion helper and the independent mock controls unchanged; this reclassification adds no acceptance coverage.</remarks>
    /// <remarks>2026-12-13, FR-IECVDRIVE-001/ac-c64-clocked-simulated-unit-mode: keep this shared non-test helper internal to avoid xUnit discovery. Exact friend access lets the separate Host.Integration assembly retain its four original real-ROM rows; helper body and independent mock controls are unchanged.</remarks>
    internal void Host_drive_mode_selects_the_native_trap_view(string modelSelector, bool trueDrive)
    {
        var session = MachineTestFactory.CreateC64RuntimeSession(modelSelector, trueDrive);
        var descriptor = Assert.IsType<C64Descriptor>(session.Machine.Architecture);
        var core = Assert.IsType<C64SystemCoreDefinition>(descriptor.Profile.SystemCore);
        const ushort listen = 0xED24;
        AssertHostDriveMode(trueDrive, core.RomTrapDriveMask, session.Machine.Bus.ReadInstruction(listen, listen),
            session.Machine.Bus.Peek(listen));
    }

    /// <summary>2026-11-28, FR-IECVDRIVE-001 ac-c64-clocked-simulated-unit-mode. Compare profile flags and the independent ROM byte views.</summary>
    private static void AssertHostDriveMode(bool trueDrive, ushort flags, byte fetch, byte data)
    {
        Assert.Equal(trueDrive ? 0 : 0x0300, flags);
        Assert.Equal(trueDrive ? 0x20 : TrapOpcode, fetch);
        Assert.Equal(0x20, data);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission/ac-trap-substitute.
    /// The five installed serial entries from c64.c, examined with each conflicting
    /// signature byte and with trap, KERNAL and Ultimax mapping changes.
    /// </summary>
    public static TheoryData<ushort, uint, string> EntryCases
    {
        get
        {
            var rows = new TheoryData<ushort, uint, string>();
            (ushort Address, uint Signature)[] entries =
            [
                (0xED24, 0xEE9720), (0xED37, 0xEE8E20), (0xED41, 0xEE9720),
                (0xEE14, 0x8500A9), (0xEEA9, 0xDD00AD)
            ];
            foreach (var (address, signature) in entries)
            {
                foreach (var mode in new[] { "decline", "disabled", "wrong-opcode", "wrong-low",
                    "wrong-high", "ram", "ultimax" })
                    rows.Add(address, signature, mode);
            }
            rows.Add(0xED24, 0xEE9720, "service-empty-device");
            rows.Add(0xE100, 0xEA0002, "unregistered");
            return rows;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission/ac-trap-substitute.
    /// Use case: Resolve an enabled or inactive serial trap when its KERNAL address is fetched.
    /// Acceptance: Reject an incorrect fetch byte, patched data view, handler result,
    /// resume address, or status even when the registered device is enabled and empty.
    /// </summary>
    /// <remarks>2026-12-12: FR-MOS6510-OP-JAM-IMP02-001 (existing criteria: ac-trap-admission, ac-trap-substitute). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [MemberData(nameof(EntryCases))]
    public void RomInstallation_source_assertions_reject_wrong_mocks(ushort address, uint signature, string mode)
    {
        var bits = SignatureBits(signature, mode);
        var physical = (byte)bits;
        var ramOrCart = mode is "ram" or "ultimax";
        var disabled = string.Equals(mode, "disabled", StringComparison.Ordinal);
        var registryHasAddress = !string.Equals(mode, "unregistered", StringComparison.Ordinal);
        var activeUnit = string.Equals(mode, "service-empty-device", StringComparison.Ordinal) ? 8 : 9;
        var fetchRom = !string.Equals(mode, "ram", StringComparison.Ordinal) && !string.Equals(mode, "ultimax", StringComparison.Ordinal);
        var visible = ramOrCart ? RamByte : physical;
        var fetched = !disabled && fetchRom && registryHasAddress && bits == signature ? TrapOpcode : visible;
        uint? result = null;
        var pc = address;
        byte status = 0;
        if (fetched == TrapOpcode && fetchRom)
        {
            if (!registryHasAddress)
                result = uint.MaxValue;
            else if (activeUnit != 8)
                result = signature;
            else
            {
                result = 0;
                pc = Resume;
                status = 0x80;
            }
        }
        var actual = new InstallationObservation(fetched, fetched, visible, visible, result, pc, status);
        AssertInstallation(address, signature, mode, actual);
        Reject(actual with { Opcode = (byte)(actual.Opcode ^ 1) });
        Reject(actual with { OperandView = (byte)(actual.OperandView ^ 1) });
        Reject(actual with { Data = (byte)(actual.Data ^ 1) });
        Reject(actual with { Peek = (byte)(actual.Peek ^ 1) });
        Reject(actual with { Dispatch = actual.Dispatch.HasValue ? actual.Dispatch.Value ^ 1 : 0 });
        Reject(actual with { Pc = (ushort)(actual.Pc ^ 1) });
        Reject(actual with { Status = (byte)(actual.Status ^ 1) });

        void Reject(InstallationObservation candidate) =>
            Assert.ThrowsAny<XunitException>(() => AssertInstallation(address, signature, mode, candidate));
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps and FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
    /// Use case: Install the approved patches through the same wiring used by the C64 builder.
    /// Acceptance: Match the mock gate's fetch, data, map, and registry observations,
    /// then check real clocked resume and JAM for the serviced and unmatched outcomes.
    /// </summary>
    /// <remarks>2026-12-12: TEST-MOS6510-OP-JAM-IMP02-001 (existing criteria: ac-mapped-traps). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [MemberData(nameof(EntryCases))]
    public void RomInstallation_clocked_bus_and_registry_match_source(ushort address, uint signature, string mode)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var memory = new C64MemoryMap(new Mos6569(bus, irq), new Sid6581(bus), new Mos6526(bus, irq),
            null, new Mos906114(bus) { InputPullUp = 0x17 }, cia2Connected: false);
        bus.RegisterDevice(memory);
        var physical = new List<C64CpuBusTransfer>();
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = address,
            RomTrapAdmission = memory.AllowsRomTrap
        };
        var traps = ArchitectureBuilder.ConnectC64SerialTraps(bus, memory, cpu, new VirtualDriveServer(_ => null),
            string.Equals(mode, "disabled", StringComparison.Ordinal) ? (ushort)0 : (ushort)(1 << 8));
        var bits = SignatureBits(signature, mode);
        var kernal = new byte[0x2000];
        var offset = address - 0xE000;
        kernal[offset] = (byte)bits;
        kernal[offset + 1] = (byte)(bits >> 8);
        kernal[offset + 2] = (byte)(bits >> 16);
        kernal[Resume - 0xE000] = 0xEA;
        kernal[0xEE97 - 0xE000] = 0xEA;
        memory.LoadKernalRom(kernal);
        memory.Span[address] = RamByte;
        memory.Span[0x0090] = 0;
        memory.Span[0x0095] = string.Equals(mode, "service-empty-device", StringComparison.Ordinal) ? (byte)0x28 : (byte)0x29;
        if (string.Equals(mode, "ram", StringComparison.Ordinal))
        {
            bus.Write(0x0001, 0x34);
            bus.Write(0x0000, 7);
        }
        else if (string.Equals(mode, "ultimax", StringComparison.Ordinal))
        {
            var romHigh = new byte[0x2000];
            romHigh[offset] = RamByte;
            memory.AttachCartridge(romHigh, CartridgeMappingMode.Ultimax);
        }

        var opcode = bus.ReadInstruction(address, address);
        var operand = bus.ReadInstruction((ushort)(address - 1), address);
        var data = bus.Read(address);
        var peek = bus.Peek(address);
        var engine = new Mos6502.CycleExecution(cpu);
        var dispatch = opcode == TrapOpcode && engine.IsRomTrapAllowed!(address)
            ? engine.HandleRomTrap!(cpu)
            : (uint?)null;
        AssertInstallation(address, signature, mode,
            new(opcode, operand, data, peek, dispatch, cpu.PC, memory.Span[0x0090]));

        // Feed the same real registry back through the assembled staged CPU and
        // clock for the trapped service and unregistered JAM outcomes.
        var declinedJsr = string.Equals(mode, "decline", StringComparison.Ordinal) && address == 0xED24;
        if (mode is "service-empty-device" or "unregistered" || declinedJsr)
        {
            cpu.PC = address;
            memory.Span[0x0090] = 0;
            traps.Reset();
            AssertInstalledTrapClockResume(mode, address, bits, physical, cpu, memory, declinedJsr);
        }
        AssertDeclinedTrapOverlay(mode, kernal, offset, address, memory, bus, signature);
    }

    /// <summary>
    /// Use case: Late serial registration source assertions reject missing handler.
    /// Acceptance:
    /// 2026-11-27, FR-MOS6510-OP-JAM-IMP02-001 ac-live-board-rom-trap-binding.
    /// Prove the board-dispatch witness rejects a lost registration and detects the first resumed opcode read.
    /// </summary>
    [Fact]
    public void Late_serial_registration_source_assertions_reject_missing_handler()
    {
        C64CpuBusTransfer[] reads = [new(false, 0xED24, 0x02), new(false, 0xED25, 0x97), new(false, 0xEDAB, 0xEA)];
        AssertLateSerialDispatch(0xEDAB, false, 0x80, reads);
        Assert.ThrowsAny<XunitException>(() => AssertLateSerialDispatch(0xED24, false, 0x80, reads));
        Assert.ThrowsAny<XunitException>(() => AssertLateSerialDispatch(0xEDAB, true, 0x80, reads));
        Assert.ThrowsAny<XunitException>(() => AssertLateSerialDispatch(0xEDAB, false, 0, reads));
        Assert.ThrowsAny<XunitException>(() => AssertLateSerialDispatch(0xEDAB, false, 0x80, reads[..2]));
    }

    /// <summary>
    /// Use case: Late serial registration clocked dispatch uses the real handler.
    /// Acceptance:
    /// 2026-11-27, FR-MOS6510-OP-JAM-IMP02-001 ac-live-board-rom-trap-binding.
    /// Build the staged CPU before connecting the KERNAL registry, as on a production C64.
    /// </summary>
    [Fact]
    public void Late_serial_registration_clocked_dispatch_uses_the_real_handler()
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var memory = new C64MemoryMap(new Mos6569(bus, irq), new Sid6581(bus), new Mos6526(bus, irq),
            null, new Mos906114(bus) { InputPullUp = 0x17 }, cia2Connected: false);
        bus.RegisterDevice(memory);
        var physical = new List<C64CpuBusTransfer>();
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = 0xED24,
            RomTrapAdmission = memory.AllowsRomTrap
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        var execution = new Mos6502.CycleExecution(cpu);
        clock.RegisterStagedCpu(execution);

        var kernal = new byte[0x2000];
        new byte[] { 0x20, 0x97, 0xEE }.CopyTo(kernal, 0x0D24);
        kernal[0x0DAB] = 0xEA;
        memory.LoadKernalRom(kernal);
        memory.Span[0x95] = 0x28;
        memory.Span[0x90] = 0;
        ArchitectureBuilder.ConnectC64SerialTraps(bus, memory, cpu, new VirtualDriveServer(_ => null), 1 << 8);
        clock.Step(3);

        AssertLateSerialDispatch(cpu.PC, execution.IsJammed, memory.Span[0x90], physical);
    }

    /// <summary>
    /// 2026-11-27, ac-live-board-rom-trap-binding. A registered and enabled KERNAL trap
    /// resumes at the ROM continuation even when no virtual disk is mounted.
    /// </summary>
    private static void AssertLateSerialDispatch(ushort pc, bool jammed, byte status, IReadOnlyList<C64CpuBusTransfer> reads)
    {
        Assert.Equal((ushort)0xEDAB, pc);
        Assert.False(jammed);
        Assert.Equal((byte)0x80, status);
        C64CpuBusTransfer[] expected = [new(false, 0xED24, 0x02), new(false, 0xED25, 0x97), new(false, 0xEDAB, 0xEA)];
        Assert.Equal(expected, reads);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission/ac-trap-substitute.
    /// Exact byte and dispatch oracle for the C64 ROM mapping and traps.c.
    /// </summary>
    private static void AssertInstallation(ushort address, uint signature, string mode,
        InstallationObservation actual)
    {
        var original = (byte)signature;
        InstallationObservation expected = mode switch
        {
            "decline" => new(TrapOpcode, TrapOpcode, original, original, signature, address, 0),
            "disabled" or "wrong-low" or "wrong-high" =>
                new(original, original, original, original, null, address, 0),
            "wrong-opcode" => new((byte)(original ^ 1), (byte)(original ^ 1),
                (byte)(original ^ 1), (byte)(original ^ 1), null, address, 0),
            "ram" or "ultimax" => new(RamByte, RamByte, RamByte, RamByte, null, address, 0),
            "service-empty-device" => new(TrapOpcode, TrapOpcode, original, original, 0, Resume, 0x80),
            "unregistered" => new(TrapOpcode, TrapOpcode, TrapOpcode, TrapOpcode, uint.MaxValue, address, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        Assert.Equal(expected, actual);
    }

    private static uint SignatureBits(uint signature, string mode) => mode switch
    {
        "wrong-opcode" => signature ^ 0x000001u,
        "wrong-low" => signature ^ 0x000100u,
        "wrong-high" => signature ^ 0x010000u,
        _ => signature
    };

    private sealed record InstallationObservation(byte Opcode, byte OperandView, byte Data, byte Peek,
        uint? Dispatch, ushort Pc, byte Status);

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-handled/ac-trap-substitute and
    /// TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// Use case: BA holds a read that follows a real registered ROM trap.
    /// Acceptance: Reject a transfer during the held clock, a delayed JSR stack write,
    /// and an out-of-order read after BA releases.
    /// </summary>
    /// <remarks>2026-12-12: FR-MOS6510-OP-JAM-IMP02-001 (existing criteria: ac-trap-handled, ac-trap-substitute). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData("handled", false)]
    [InlineData("handled", true)]
    [InlineData("absolute", false)]
    [InlineData("absolute", true)]
    [InlineData("jsr", false)]
    [InlineData("jsr", true)]
    public void InstalledTrapHolds_source_assertions_reject_wrong_mocks(string outcome, bool mandatory)
    {
        var entry = string.Equals(outcome, "absolute", StringComparison.Ordinal) ? 0xEEA9 : 0xED24;
        var transfers = new Queue<ScheduledAccess>();
        transfers.Enqueue(new(false, (ushort)entry));
        transfers.Enqueue(new(false, (ushort)(entry + 1)));
        if (string.Equals(outcome, "handled", StringComparison.Ordinal))
            transfers.Enqueue(new(false, Resume));
        else if (string.Equals(outcome, "absolute", StringComparison.Ordinal))
        {
            transfers.Enqueue(new(false, 0xDD00));
            transfers.Enqueue(new(false, (ushort)(entry + 3)));
        }
        else
        {
            transfers.Enqueue(new(false, 0x01F8));
            transfers.Enqueue(new(true, 0x01F8));
            transfers.Enqueue(new(true, 0x01F7));
            transfers.Enqueue(new(false, (ushort)(entry + 2)));
            transfers.Enqueue(new(false, 0xEE97));
        }
        var actual = new List<ScheduledAccess?>();
        for (var clock = 7; transfers.Count > 0; clock++)
        {
            var next = transfers.Peek();
            var signal = IsTrapReadHeld(outcome, clock);
            var baLow = signal && !mandatory;
            var dmaHold = signal && mandatory;
            var held = !next.IsWrite && (baLow || dmaHold);
            actual.Add(held ? null : transfers.Dequeue());
        }
        Assert.Equal(TrapHoldOracle(outcome), actual);
        var index = actual.IndexOf(null);
        var wrong = actual.ToArray();
        wrong[index] = actual[index + 1];
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(TrapHoldOracle(outcome), wrong));
        Assert.ThrowsAny<XunitException>(() => Assert.Equal(TrapHoldOracle(outcome), actual.Where(row => row is not null)));
        if (string.Equals(outcome, "jsr", StringComparison.Ordinal))
        {
            wrong = actual.ToArray();
            wrong[3] = null;
            Assert.ThrowsAny<XunitException>(() => Assert.Equal(TrapHoldOracle(outcome), wrong));
        }
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps and
    /// FR-MOS6510-OP-JAM-IMP02-001 ac-trap-handled/ac-trap-substitute.
    /// Use case: The real C64 clock grants and holds reads after installed traps.
    /// Acceptance: Match the validated bus schedule and leave the CPU active.
    /// </summary>
    /// <remarks>2026-12-12: TEST-MOS6510-OP-JAM-IMP02-001 (existing criteria: ac-mapped-traps). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData("handled", false)]
    [InlineData("handled", true)]
    [InlineData("absolute", false)]
    [InlineData("absolute", true)]
    [InlineData("jsr", false)]
    [InlineData("jsr", true)]
    public void InstalledTrapHolds_clocked_sequences_match_source(string outcome, bool mandatory)
    {
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var memory = new C64MemoryMap(new Mos6569(bus, irq), new Sid6581(bus), new Mos6526(bus, irq),
            null, new Mos906114(bus) { InputPullUp = 0x17 }, cia2Connected: false);
        bus.RegisterDevice(memory);
        var entry = string.Equals(outcome, "absolute", StringComparison.Ordinal) ? (ushort)0xEEA9 : (ushort)0xED24;
        var kernel = new byte[0x2000];
        new byte[] { 0x20, 0x97, 0xEE }.CopyTo(kernel, 0xED24 - 0xE000);
        new byte[] { 0xAD, 0x00, 0xDD }.CopyTo(kernel, 0xEEA9 - 0xE000);
        kernel[Resume - 0xE000] = 0xEA;
        kernel[0xEEAC - 0xE000] = 0xEA;
        kernel[0xEE97 - 0xE000] = 0xEA;
        memory.LoadKernalRom(kernel);
        memory.Span[0x95] = string.Equals(outcome, "handled", StringComparison.Ordinal) ? (byte)0x28 : (byte)0x29;
        memory.Span[0x90] = 0;

        var physical = new List<C64CpuBusTransfer>();
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = entry, S = 0xF8, RomTrapAdmission = memory.AllowsRomTrap
        };
        ArchitectureBuilder.ConnectC64SerialTraps(bus, memory, cpu, new VirtualDriveServer(_ => null), 1 << 8);
        var clock = new SystemClock();
        var engine = new Mos6502.CycleExecution(cpu);
        clock.AdoptElapsedCycles(6);
        clock.Register(new InstalledTrapClockHold(() => IsTrapReadHeld(outcome, clock.TotalCycles), mandatory));
        clock.RegisterStagedCpu(engine);

        var expected = TrapHoldOracle(outcome);
        var actual = new List<ScheduledAccess?>();
        for (var i = 0; i < expected.Length; i++)
        {
            clock.Step();
            Assert.Equal(7 + i, clock.TotalCycles);
            if (physical.Count == 0)
                actual.Add(null);
            else
            {
                var next = Assert.Single(physical);
                actual.Add(new(next.IsWrite, next.Address));
                physical.Clear();
            }
        }
        Assert.Equal(expected, actual);
        Assert.False(engine.IsJammed);
        Assert.Equal(string.Equals(outcome, "handled", StringComparison.Ordinal) ? 0x80 : 0, memory.Span[0x90]);
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// Supply a timed conditional BA or forced DMA hold to the normal clock.
    /// </summary>
    private sealed class InstalledTrapClockHold(Func<bool> asserted, bool mandatory) : IClockedDevice, ICpuCycleStealer
    {
        public DeviceId Id => new(0x7703);
        public string Name => "Installed ROM trap bus hold";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => !mandatory && asserted();
        public bool IsCpuCycleStealMandatory => mandatory && asserted();
        public void Tick() { }
        public void Reset() { }
    }

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// The same BA window covers the first successor/absolute read or the two
    /// stack writes and delayed high-operand read of the substituted JSR.
    /// </summary>
    /// <remarks>2026-12-12: TEST-MOS6510-OP-JAM-IMP02-001 (existing criteria: ac-mapped-traps). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static bool IsTrapReadHeld(string outcome, long clock) =>
        string.Equals(outcome, "jsr", StringComparison.Ordinal) ? clock is >= 10 and <= 12 : clock == 9;

    /// <summary>
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// Independently state the VICE bus schedule. A null clock has no CPU transfer.
    /// </summary>
    private static ScheduledAccess?[] TrapHoldOracle(string outcome) => outcome switch
    {
        "handled" => [new(false, 0xED24), new(false, 0xED25), null, new(false, Resume)],
        "absolute" => [new(false, 0xEEA9), new(false, 0xEEAA), null, new(false, 0xDD00), new(false, 0xEEAC)],
        _ => [new(false, 0xED24), new(false, 0xED25), new(false, 0x01F8), new(true, 0x01F8),
            new(true, 0x01F7), null, new(false, 0xED26), new(false, 0xEE97)]
    };

    private sealed record ScheduledAccess(bool IsWrite, ushort Address);

    /// <summary>Executes and checks the original serviced, declined JSR and unregistered JAM clock window.</summary>
    /// <remarks>2026-12-12: FR-MOS6510-OP-JAM-IMP02-001/ac-trap-admission. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="mode">Original mode value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="address">Original address value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="bits">Original bits value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="physical">Original physical value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="cpu">Original cpu value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="memory">Original memory value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="declinedJsr">Original declinedJsr value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertInstalledTrapClockResume(string mode, ushort address, uint bits, List<C64CpuBusTransfer> physical, Mos6502 cpu, C64MemoryMap memory, bool declinedJsr)
{
        var execution = new Mos6502.CycleExecution(cpu);
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        clock.RegisterStagedCpu(execution);
        if (declinedJsr)
        {
            cpu.S = 0xF8;
            memory.Span[0x01F8] = 0x55;
        }
        clock.Step(declinedJsr ? 7 : 3);
        var serviced = string.Equals(mode, "service-empty-device", StringComparison.Ordinal);
        C64CpuBusTransfer[] expected = serviced
            ? [new(false, address, TrapOpcode), new(false, (ushort)(address + 1), (byte)(bits >> 8)),
               new(false, Resume, 0xEA)]
            : declinedJsr
                ? [new(false, 0xED24, 0x02), new(false, 0xED25, 0x97), new(false, 0x01F8, 0x55),
                   new(true, 0x01F8, 0xED), new(true, 0x01F7, 0x26), new(false, 0xED26, 0xEE),
                   new(false, 0xEE97, 0xEA)]
                : [new(false, address, TrapOpcode), new(false, (ushort)(address + 1), (byte)(bits >> 8))];
        Assert.Equal(expected, physical);
        Assert.Equal(serviced ? Resume : declinedJsr ? 0xEE97 : address, cpu.PC);
        Assert.Equal(string.Equals(mode, "unregistered", StringComparison.Ordinal), execution.IsJammed);
        Assert.Equal(serviced ? 0x80 : 0, memory.Span[0x0090]);
}

    /// <summary>Checks the same declined signature mutations and registered RAM overlay in the original order.</summary>
    /// <remarks>2026-12-12: FR-MOS6510-OP-JAM-IMP02-001/ac-trap-admission. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="mode">Original mode value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="kernal">Original kernal value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="offset">Original offset value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="address">Original address value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="memory">Original memory value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="bus">Original bus value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="signature">Original signature value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertDeclinedTrapOverlay(string mode, byte[] kernal, int offset, ushort address, C64MemoryMap memory, BasicBus bus, uint signature)
    {

        if (string.Equals(mode, "decline", StringComparison.Ordinal))
        {
            kernal[offset + 2] ^= 1;
            memory.LoadKernalRom(kernal);
            Assert.Equal((byte)signature, bus.ReadInstruction(address, address));
            kernal[offset + 2] ^= 1;
            memory.LoadKernalRom(kernal);
            Assert.Equal(TrapOpcode, bus.ReadInstruction(address, address));
            var overlay = new SimpleRam();
            overlay.Write(address, RamByte);
            bus.RegisterDevice(overlay);
            Assert.Equal(RamByte, bus.ReadInstruction(address, address));
            bus.UnregisterDevice(overlay);
            Assert.Equal(TrapOpcode, bus.ReadInstruction(address, address));
        }
    }
}
