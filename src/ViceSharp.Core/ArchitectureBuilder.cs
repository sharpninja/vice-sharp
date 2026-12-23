using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Vic;
using ViceSharp.Chips.VicIi;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.Tape;
using ViceSharp.Core.Vic20;
using ViceSharp.Core.Wiring;
using ViceSharp.Peripherals.C64;
using ViceSharp.RomFetch;

namespace ViceSharp.Core;

/// <summary>
/// Default implementation of IArchitectureBuilder that constructs
/// a running IMachine instance from an IArchitectureDescriptor.
/// </summary>
public sealed class ArchitectureBuilder : IArchitectureBuilder
{
    private readonly IRomProvider? _romProvider;
    private readonly IAudioBackend? _audioBackend;

    public ArchitectureBuilder() { }

    public ArchitectureBuilder(IAudioBackend? audioBackend)
    {
        _audioBackend = audioBackend;
    }

    public ArchitectureBuilder(IRomProvider romProvider, IAudioBackend? audioBackend = null)
    {
        _romProvider = romProvider;
        _audioBackend = audioBackend;
    }

    /// <inheritdoc />
    public IMachine Build(IArchitectureDescriptor descriptor)
    {
        if (IsC1541Machine(descriptor))
            return BuildC1541Machine(descriptor);

        // VIC-20 before C64: both expose VideoChip; Vic20 is identified by Via1/Via2
        // (or xvic family profile), not by CIA/PLA roles.
        if (IsVic20Machine(descriptor))
            return BuildVic20Machine(descriptor);

        if (IsC64Machine(descriptor))
            return BuildC64Machine(descriptor);

        return BuildMinimalMachine(descriptor);
    }

    private IMachine BuildMinimalMachine(IArchitectureDescriptor descriptor)
    {
        var bus = new BasicBus();
        var deviceRegistry = new DeviceRegistry();
        var ram = new SimpleRam();
        var irqLine = new InterruptLine(InterruptType.Irq);
        var cpu = new Mos6502(bus);
        var clock = new SystemClock(descriptor.MasterClockHz, cpu, irqLine);

        ram.InitializeC64();
        bus.RegisterDevice(ram);
        clock.Register(cpu);
        deviceRegistry.Add(ram, DeviceRole.SystemRam);
        deviceRegistry.Add(cpu, DeviceRole.Cpu);

        var pubSub = ConnectMachinePubSub(bus, cpu);
        var machine = new Machine(descriptor, bus, clock, deviceRegistry, cpu, pubSub);
        machine.Reset();
        return machine;
    }

    // Wire one machine pub/sub: the CPU publishes instruction-completed events and the bus
    // publishes memory-write events on it, both gated on a live subscriber. The host's
    // tick-history recorder subscribes for the time-travel debugger.
    private static LockFreePubSub ConnectMachinePubSub(BasicBus bus, Mos6502 cpu)
    {
        var pubSub = new LockFreePubSub();
        cpu.ConnectPubSub(pubSub);
        bus.ConnectPubSub(pubSub);
        return pubSub;
    }

    /// <summary>
    /// Build a shared bus from typed machine parameters and the attached expansion trigger.
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its RMW siblings.
    /// </summary>
    /// <param name="definition">Machine metadata selecting the DMA trigger address.</param>
    /// <param name="startExpansionDma">Optional device callback indicating whether pending DMA starts.</param>
    /// <returns>A shared bus configured for the hardware present.</returns>
    internal static BasicBus CreateMachineBus(ISystemCoreDefinition? definition, Func<bool>? startExpansionDma = null)
    {
        if (definition?.CpuDmaTriggerAddress is not ushort address || startExpansionDma is null)
            return new BasicBus();

        return new BasicBus(new Dictionary<ushort, Func<CpuWriteEffect>>
        {
            [address] = () => startExpansionDma() ? CpuWriteEffect.SuppressRmwResult : CpuWriteEffect.None
        });
    }

    /// <summary>
    /// Builds the C64 using the machine bus. An optional CPU bus decorator
    /// observes executed transfers while all other devices keep the machine bus.
    /// 2026-11-24, FR-VICE-001 ac-04, TEST-VICE-001 ac-04 and TR-CYCLE-001 ac-04.
    /// 2026-11-26, FR-MOS6510-OP-ASL-ABS-001 ac-reu-write-effect and its RMW siblings.
    /// Bind the optional expansion device to its address from the machine metadata.
    /// 2026-11-26, TR-REU1764-C64-001 ac-composition. Resolve the selected C64
    /// expansion from the family catalog and connect its board port.
    /// 2026-11-26, TR-DET-001 ac-vice-random-stream. Resolve the seed at
    /// machine creation and initialize the stream before the first power-on reset.
    /// 2026-12-12, TR-CYCLE-001 ac-04 and TR-DET-001 ac-vice-random-stream.
    /// Factor ordered board setup into private helpers without changing seed resolution or reset order.
    /// </summary>
    internal IMachine BuildC64Machine(IArchitectureDescriptor descriptor, Func<IBus, IBus>? decorateCpuBus = null)
    {
        ValidateMachineRoms(descriptor);

        var profile = (descriptor as IProfiledArchitectureDescriptor)?.MachineProfile;
        var definition = profile?.SystemCore;
        C64PeripheralRegistration? expansion = null;
        if (definition?.ExpansionCartridgeSelector is int selector)
        {
            expansion = C64PeripheralCatalog.Resolve(selector)
                ?? throw new ArgumentException($"Unknown C64 expansion cartridge selector {selector}.", nameof(descriptor));
        }
        Reu1764Controller? reu = null;
        // 2026-11-27, ac-c64-native-memhacks-board-map. The active RAM decoder
        // decides whether the configured FF00 write reaches the DMA trigger.
        C64MemoryMap? cpuMemory = null;
        var bus = CreateMachineBus(definition,
            expansion is null ? null : () => cpuMemory!.AllowsFf00Dma && reu!.TriggerFromCpuWrite());
        var deviceRegistry = new DeviceRegistry();
        var irqLine = new InterruptLine(InterruptType.Irq);
        var nmiLine = new InterruptLine(InterruptType.Nmi);
        var cpu = new Mos6502(decorateCpuBus is null ? bus : decorateCpuBus(bus));
        var clock = new SystemClock(descriptor.MasterClockHz, cpu, irqLine, nmiLine);
        var systemCore = profile is null ? null : new SystemCore(profile.SystemCore);
        var (memory, vic, cia1, cia2, pla, sid, cia2Connected, sx64Board) =
            CreateC64Memory(bus, irqLine, nmiLine, cpu, descriptor, profile);
        cpuMemory = memory;
        ConnectC64StartupRandom(memory, clock, cia1, cia2, descriptor, profile, definition, sx64Board);
        var reuPort = ConnectC64Expansion(expansion, memory, irqLine, clock, vic, cpu, deviceRegistry, ref reu);
        var (drive8, drive9, iecBus, cia2Interface, datasette, datasetteCia1FlagBinding, romTrapDriveMask) =
            ConnectC64Io(cpu, memory, profile, definition, cia2Connected, cia1, cia2, clock);
        bus.RegisterDevice(memory);
        ConnectC64PackedInstructionFetch(bus, memory, profile?.SystemCore);
        LoadC64Roms(descriptor, profile, bus, memory);
        ConfigureC64Clock(clock, cpu, definition, memory, vic, cia1, cia2, reuPort, datasette, datasetteCia1FlagBinding);
        RegisterC64Clocks(clock, reuPort, vic, cia1, cia2, sid, pla, drive8, drive9, datasetteCia1FlagBinding);
        RegisterC64Devices(deviceRegistry, systemCore, memory, cpu, vic, cia1, cia2, cia2Interface, iecBus,
            pla, sid, bus, clock, descriptor, drive8, drive9, datasette, datasetteCia1FlagBinding);
        return FinishC64Machine(descriptor, bus, memory, cpu, clock, deviceRegistry, drive8, drive9, romTrapDriveMask);
    }

    /// <summary>
    /// Bind the CPU timing engine selected by the C64 machine profile.
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
    /// Start a staged CPU with the native power-on status before applying reset.
    /// 2026-11-26, FR-REU1764-BUS-001 ac-cpu-grant. A board with DMA needs
    /// the staged CPU's read and write grant boundaries.
    /// </summary>
    internal static void RegisterC64Cpu(SystemClock clock, Mos6502 cpu, ISystemCoreDefinition? definition,
        bool requireStagedCpu = false)
    {
        if (requireStagedCpu || definition?.UseStagedCpu == true)
        {
            cpu.P = 0x22;
            clock.RegisterStagedCpu(new Mos6502.CycleExecution(cpu));
        }
        else
        {
            clock.Register(cpu);
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05. Bind the optional stock
    /// translated memory view selected by the staged C64 profile.
    /// </summary>
    internal static void ConnectC64PackedInstructionFetch(BasicBus bus, C64MemoryMap memory, ISystemCoreDefinition? definition)
    {
        if (definition is { UseStagedCpu: true, UsePackedInstructionFetch: true })
            memory.ConnectPackedInstructionFetch(bus);
    }

    /// <summary>
    /// Configure the C64 serial registration and its optional native-style instruction ROM view.
    /// 2026-11-26, TEST-MOS6510-OP-JAM-IMP02-001 ac-mapped-traps.
    /// </summary>
    internal static KernalSerialTrap ConnectC64SerialTraps(BasicBus bus, C64MemoryMap memory, Mos6502 cpu,
        VirtualDriveServer virtualDrives, ushort trapDriveMask)
    {
        var traps = new KernalSerialTrap(cpu, bus, virtualDrives, trapDriveMask);
        // 2026-11-27, ac-c64-native-fsdrive-filename. The bridge and trap share the same state owner.
        memory.SerialDrive = virtualDrives;
        memory.SerialTrap = traps;
        cpu.SerialTrapHook = traps.TryHandle;
        cpu.RomTrapHandler = processor => traps.DispatchRomTrap(processor.PC);
        // 2026-11-27, FR-MOS6510-OP-JAM-IMP02-001 ac-live-board-rom-trap-binding.
        // The production clock registers its staged CPU before the serial devices.
        if (cpu.ActiveCycleExecution is { } execution)
            execution.HandleRomTrap = cpu.RomTrapHandler;
        if ((trapDriveMask & 0x0F00) != 0)
        {
            memory.ConnectKernalFetchPatches(traps.InstallRomPatches);
            bus.ConnectInstructionReader(memory, memory.ReadInstruction);
        }
        return traps;
    }

    private static bool IsC64Machine(IArchitectureDescriptor descriptor)
    {
        var roles = descriptor.Devices.Select(x => x.Role).ToHashSet();
        return roles.Contains(DeviceRole.VideoChip)
            || roles.Contains(DeviceRole.Cia1)
            || roles.Contains(DeviceRole.Cia2)
            || roles.Contains(DeviceRole.Pla)
            || roles.Contains(DeviceRole.AudioChip);
    }

    private static bool IsVic20Machine(IArchitectureDescriptor descriptor)
    {
        if (descriptor is IProfiledArchitectureDescriptor profiled
            && string.Equals(profiled.MachineProfile.Family, "xvic", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var roles = descriptor.Devices.Select(x => x.Role).ToHashSet();
        return roles.Contains(DeviceRole.Via1) && roles.Contains(DeviceRole.Via2);
    }

    private static bool IsC1541Machine(IArchitectureDescriptor descriptor)
    {
        var roles = descriptor.Devices.Select(x => x.Role).ToHashSet();
        return roles.Contains(DeviceRole.DriveCpu) && roles.Contains(DeviceRole.DriveRom);
    }

    /// <summary>
    /// Build a VIC-20: Mos6502, dual Via6522 ($9110 NMI / $9120 IRQ), Mos6561 VIC-I,
    /// base + expansion RAM, BASIC/KERNAL/chargen, keyboard matrix, optional cart.
    /// 2026-11-28, ac-vic20-native-ready-host-branch-clocks. The optional
    /// CPU bus decorator observes transfers without replacing any ROM mapping.
    /// </summary>
    /// <remarks>
    /// FR-PRF-005, FR-VIC20-001..006.
    /// 2026-12-12, FR-VIC20-001 and TR-CYCLE-001 ac-04. Factor ordered board setup into private helpers.
    /// 2026-12-18, FR-VIC20-002/ac-blk0-open-video-bus. Bind unmapped BLK0 to the VIC-I latches and color RAM.
    /// 2026-12-18, FR-VIC20-002/ac-cpu-video-latch-refresh. Supply the unclaimed I/O window and physical color sampler.
    /// </remarks>
    internal IMachine BuildVic20Machine(IArchitectureDescriptor descriptor, Func<IBus, IBus>? decorateCpuBus = null,
        bool? usePackedKernalFetch = null)
    {
        ValidateMachineRoms(descriptor);

        var bus = new BasicBus();
        var deviceRegistry = new DeviceRegistry();
        var irqLine = new InterruptLine(InterruptType.Irq);
        var nmiLine = new InterruptLine(InterruptType.Nmi);
        // 2026-11-28, TR-LOCKSTEP-VSF-001 ac-vic20-native-ready-host-branch-clocks.
        // xvic and the 1541 share the branch transfers. Their interrupt wiring differs.
        // 2026-12-18, FR-MOS6502-OP-LDA-IMM-001 ac-mapped-fetch and the mapped LDA variants.
        // Use the shared load phases with VIC-20's separate transfer clocks.
        var cpu = new Mos6502(decorateCpuBus is null ? bus : decorateCpuBus(bus),
            useDriveInstructionCoreTiming: false, useSharedInstructionCoreTiming: true);
        var clock = new SystemClock(descriptor.MasterClockHz, cpu, irqLine, nmiLine);
        var profile = (descriptor as IProfiledArchitectureDescriptor)?.MachineProfile;
        var ram = RegisterVic20Ram(descriptor, profile, bus, deviceRegistry);
        clock.Vic20PowerRam = ram;
        var chargenRom = RegisterVic20Roms(descriptor, profile, ram, bus, deviceRegistry);

        // Color RAM at $9400-$97FF: 4-bit cells + open-bus high nibble
        // (VICE colorram_read/store). Full-byte RAM regressed LDA (zp),Y of
        // color cells (c=577850 mA=$01 nA=$91 at $966E).
        var colorRam = new Vic20ColorRam(bus);
        bus.RegisterDevice(colorRam);
        bus.ConfigureCpuVideoBus((Vic20MemoryLayout.Exp3KStart, Vic20MemoryLayout.Exp3KEnd), (0x9000, 0x9FFF),
            address => colorRam.Span[address & 0x03FF]);

        var (via1, via2) = RegisterVic20Vias(bus, nmiLine, irqLine, clock, deviceRegistry);

        // VICE vic20iec.c / vic20via1.c: VIA1 PA0/PA1/PA7 are IEC CLK in / DATA
        // in / ATN out. Idle open bus reads $7E (not $FF). Without this, every-
        // cycle lockstep fails on LDA $911F (c=522370 m=$7F n=$7E).
        Vic20IecPort.AttachIdleVia1PortA(via1);

        var keyboard = new Vic20KeyboardMatrix();
        keyboard.Connect(via2, via1);
        keyboard.AttachOutputLatches(via2);
        deviceRegistry.Add(keyboard);

        var tapeRead = ConnectVic20Tape(profile, via1, via2, clock, deviceRegistry);
        ConnectVic20Ports(descriptor, via1, bus, deviceRegistry);
        var vic = RegisterVic20Video(descriptor, profile, bus, irqLine, colorRam, chargenRom, ram, keyboard, via1);
        // 2026-12-22, FR-VIC20-001 ac-vici-native-raster-register-counter. Use the source clock for CPU reads and peeks.
        vic.ReadBoardSourceClock = () => clock.CpuBusSourceClock;
        RegisterVic20Devices(descriptor, profile, bus, clock, deviceRegistry, cpu, vic, tapeRead, usePackedKernalFetch);

        var pubSub = ConnectMachinePubSub(bus, cpu);
        var machine = new Machine(descriptor, bus, clock, deviceRegistry, cpu, pubSub);
        // 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-host-action.
        clock.ResetVic20Board = machine.ResetVic20Board;
        machine.InitializeVic20Startup();
        return machine;
    }

    /// <summary>
    /// 2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-entry.
    /// Build the drive with ordered private setup helpers, preserving reset and SO callback wiring.
    /// 2026-12-18, TEST-MOS6502-OP-NOP-ZP04-001 ac-shared-binding.
    /// An optional CPU bus decorator observes transfers on the same 1541 board.
    /// </summary>
    internal IMachine BuildC1541Machine(IArchitectureDescriptor descriptor, Func<IBus, IBus>? decorateCpuBus = null)
    {
        ValidateMachineRoms(descriptor);

        // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector.
        // Mapped drive ROM reads put their result on the data bus.
        var bus = new BasicBus(romReadsDriveDataLatch: true);
        var deviceRegistry = new DeviceRegistry();
        var irqLine = new InterruptLine(InterruptType.Irq);
        // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-entry.
        // The stock drive pairs mapped return-address writes before advancing its clock.
        // 2026-11-27, ac-c64-native-c1541-taken-branch-resume. The same core clocks each mapped branch read.
        var cpu = new Mos6502(decorateCpuBus is null ? bus : decorateCpuBus(bus), useDriveInstructionCoreTiming: true);
        var clock = new SystemClock(descriptor.MasterClockHz, cpu, irqLine);

        RegisterC1541Ram(descriptor, bus, deviceRegistry);
        RegisterC1541Vias(descriptor, bus, irqLine, clock, deviceRegistry);
        var rom = RegisterC1541Rom(descriptor, bus, deviceRegistry);
        if (descriptor is IDriveArchitectureDescriptor { TrapIdle: true })
            BindC1541IdleTrap(cpu, clock, deviceRegistry, rom);

        clock.Register(cpu);
        deviceRegistry.Add(cpu, DeviceRole.DriveCpu);

        ConnectC1541Mechanism(descriptor, cpu, clock, deviceRegistry);

        var machine = new Machine(descriptor, bus, clock, deviceRegistry, cpu);
        machine.Reset();
        return machine;
    }

    /// <summary>
    /// 2026-12-12, TR-CYCLE-001 ac-04. Preserve ROM validation before board construction.
    /// </summary>
    private void ValidateMachineRoms(IArchitectureDescriptor descriptor)
    {
        if (_romProvider is null)
            throw new InvalidOperationException($"{descriptor.MachineName} requires an IRomProvider.");

        if (descriptor.RequiredRoms is not null && !descriptor.RequiredRoms.IsComplete(_romProvider))
            throw new InvalidOperationException($"Required ROM set for {descriptor.MachineName} is missing or invalid.");

    }

    /// <summary>
    /// 2026-12-12, TR-CYCLE-001 ac-04 and FR-MOS6510-PORT-001 ac-05/ac-06. Construct chips and memory in board order.
    /// </summary>
    private (C64MemoryMap Memory, Mos6569 Vic, Mos6526 Cia1, Mos6526? Cia2,
        Mos906114 Pla, Sid6581 Sid, bool Cia2Connected, bool Sx64Board) CreateC64Memory(
        BasicBus bus, InterruptLine irqLine, InterruptLine nmiLine, Mos6502 cpu,
        IArchitectureDescriptor descriptor, IMachineProfile? profile)
    {
        var vic = CreateVicII(bus, irqLine, descriptor, profile);
        // FR-CIA-005 ac-03, FR-CIA-007 (2026-11-24): VICE c64scmodel.c
        // selects the 6526A for C64C PAL, C64C NTSC, and C64GS.
        var ciaRevision = profile?.BoardModel is "C64C" or "C64GS"
            ? Mos6526.ChipRevision.Mos6526A
            : Mos6526.ChipRevision.Mos6526;
        var cia1 = CreateC64Cia(bus, irqLine, 0xDC00, descriptor.MasterClockHz, ciaRevision);
        var cia2Connected = profile?.SystemCore.Cia2Connected ?? true;
        var cia2 = cia2Connected ? CreateC64Cia(bus, nmiLine, 0xDD00, descriptor.MasterClockHz, ciaRevision) : null;
        var sx64Board = string.Equals(profile?.BoardModel, "SX64", StringComparison.Ordinal);
        var pla = new Mos906114(bus)
        {
            // VICE c64memsc.c mem_pla_config_changed: c64pla_config_changed(..., pullup=0x17)
            // on a standard C64 (not SX64). Bit 4 is cassette sense; idle (tape_sense=0)
            // leaves it pulled up so KERNAL LDA $01 / AND #$10 sees $10.
            // 2026-11-25, FR-MOS6510-PORT-001 ac-02/ac-06. SX-64 has no datasette
            // sense pull-up. Both boards pull up the three banking pins.
            InputPullUp = sx64Board ? (byte)0x07 : (byte)0x17
        };
        var sid = CreateSid(bus, profile, _audioBackend, descriptor.MasterClockHz);
        var defaultCartridgeMappingMode = ResolveDefaultCartridgeMappingMode(profile);
        var cia2PortAInputMask = ResolveCia2PortAInputMask(profile);
        var memory = new C64MemoryMap(
            vic,
            sid,
            cia1,
            cia2,
            pla,
            profile?.KeyboardEnabled ?? true,
            cia2PortAInputMask: cia2PortAInputMask,
            cia2Connected: cia2Connected,
            defaultCartridgeMappingMode: defaultCartridgeMappingMode,
            cpuPcReader: () => cpu.PC,
            nmiLine: nmiLine,
            // 2026-11-25, FR-MOS6510-PORT-001 ac-05/ac-06. VICE masks the SX-64
            // disconnected pins before the memory handler applies charge.
            processorPortInputMask: sx64Board ? (byte)0xC7 : (byte)0xDF);
        return (memory, vic, cia1, cia2, pla, sid, cia2Connected, sx64Board);
    }

    /// <summary>
    /// 2026-12-12, TR-DET-001 ac-vice-random-stream. Resolve the seed after memory construction and before expansion attachment.
    /// </summary>
    private static void ConnectC64StartupRandom(C64MemoryMap memory, SystemClock clock,
        Mos6526 cia1, Mos6526? cia2, IArchitectureDescriptor descriptor, IMachineProfile? profile,
        ISystemCoreDefinition? definition, bool sx64Board)
    {
        // VICE lib_init selects Unix time at host startup if the caller
        // has not supplied -seed. The board itself receives a concrete seed.
        var startupSeed = definition?.StartupRandomSeed ?? (ulong)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var random = new C64StartupRandom(startupSeed);
        memory.ConnectStartupRandom(random, () => clock.CpuBusSourceClock, sx64Board);
        // 2026-11-26, FR-CIA-002 ac-02 and TR-DET-001 ac-vice-random-stream.
        int powerHz = profile?.CiaTodPowerFrequencyHz
            ?? (descriptor.VideoStandard == VideoStandard.Ntsc || sx64Board ? 60 : 50);
        cia1.ConfigureTodPowerSource((int)descriptor.MasterClockHz, powerHz, random.NextInclusive);
        cia2?.ConfigureTodPowerSource((int)descriptor.MasterClockHz, powerHz, random.NextInclusive);
    }

    /// <summary>
    /// 2026-12-12, TR-REU1764-C64-001 ac-composition. Assign the captured controller before its attachment and board-port construction.
    /// </summary>
    private static C64Reu1764Port? ConnectC64Expansion(C64PeripheralRegistration? expansion,
        C64MemoryMap memory, InterruptLine irqLine, SystemClock clock, Mos6569 vic,
        Mos6502 cpu, DeviceRegistry deviceRegistry, ref Reu1764Controller? reu)
    {
        C64Reu1764Port? reuPort = null;
        if (expansion is not null)
        {
            reu = new Reu1764Controller(new byte[Reu1764Controller.Capacity],
                memory.ReadDma, memory.WriteDma, irqLine, () => clock.TotalCycles);
            reu.Attach();
            // Pinned c64carthooks.c:1418-1463. CARTRIDGE_REU is in neither
            // conflict list, so enabling it preserves the main-slot cartridge.
            if (!reu.IsAttached)
                throw new InvalidOperationException("The selected 1764 could not attach to the C64.");
            reuPort = new C64Reu1764Port(reu, expansion, vic,
                () => cpu.ActiveCycleExecution?.CanForceStealCurrentCycle == true);
            memory.ConnectCartridgeIo2(reuPort);
            deviceRegistry.Add(reu);
        }
        return reuPort;
    }

    /// <summary>
    /// 2026-12-12, TR-CYCLE-001 ac-04 and FR-RUNTIME-TAPE-002 ac-02/ac-07. Preserve CPU hooks and serial/tape wiring order.
    /// </summary>
    private static (IecDrive? Drive8, IecDrive? Drive9, IInterSystemBus? IecBus,
        C64Cia2InterfaceDevice? Cia2Interface, Datasette? Datasette,
        DatasetteCia1FlagBinding? TapeBinding, ushort RomTrapDriveMask) ConnectC64Io(
        Mos6502 cpu, C64MemoryMap memory, IMachineProfile? profile, ISystemCoreDefinition? definition,
        bool cia2Connected, Mos6526 cia1, Mos6526? cia2, SystemClock clock)
    {
        cpu.ShouldDeferAbsoluteStore = memory.ShouldDeferCpuAbsoluteStore;
        cpu.ShouldDelayNextFetchAfterWrite = memory.ShouldDelayCpuFetchAfterWrite;
        // 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
        cpu.RomTrapAdmission = memory.AllowsRomTrap;
        var iecBusConnected = profile?.SystemCore.IecBusConnected ?? true;
        var cia2Interface = cia2Connected ? new C64Cia2InterfaceDevice() : null;
        ushort romTrapDriveMask = definition?.RomTrapDriveMask ?? 0;
        var drive8 = iecBusConnected ? new IecDrive(8) : null;
        var drive9 = iecBusConnected ? new IecDrive(9) : null;
        // 2026-11-27, ac-c64-native-cia2-fast-iec-loopback. The standalone
        // virtual-drive profile uses the no-drive feedback on declined traps.
        if (iecBusConnected && (romTrapDriveMask & 0x0F00) != 0 && cia2 is not null)
            cia2Interface!.ConnectFastIec(cia2);

        // DD-IEC-1: the IEC serial bus is always present on a C64 (it hangs off
        // CIA2), independent of whether a drive is attached. Create it once and
        // attach the drives so the bus, spy and activity monitor observe the
        // real machine bus. CIA2 is intentionally NOT routed to the live bus
        // here - that read (with the faithful electrical model) is parity-gated
        // and lands separately; until then CIA2 keeps its native-matching mask.
        var iecBus = iecBusConnected ? IecInterSystemBus.Create() : null;
        if (iecBus is not null)
        {
            drive8?.ConnectIecBus(iecBus);
            drive9?.ConnectIecBus(iecBus);
        }
        var datasette = profile?.SystemCore.TapePortConnected == false ? null : new Datasette();
        // 2026-11-27, ac-c64-native-empty-datasette-motor-stop. The input and alarms share source clocks.
        var datasetteCia1FlagBinding = datasette is null
            ? null
            : new DatasetteCia1FlagBinding(datasette, cia1) { MountedCallbackClock = () => (ulong)clock.TotalCycles };
        memory.ConnectDatasette(datasette, () => clock.CpuBusSourceClock,
            () => datasetteCia1FlagBinding?.ReadAlarmPending == true);
        return (drive8, drive9, iecBus, cia2Interface, datasette, datasetteCia1FlagBinding, romTrapDriveMask);
    }

    /// <summary>
    /// 2026-12-12, TR-CYCLE-001 ac-04. Retain ROM load order and the begin/finally/end load boundary.
    /// </summary>
    private void LoadC64Roms(IArchitectureDescriptor descriptor, IMachineProfile? profile,
        BasicBus bus, C64MemoryMap memory)
    {
        var romLoader = new C64RomLoader(bus);
        var basicRomName = profile?.BasicRomName ?? "basic";
        var kernalRomName = profile?.KernalRomName ?? "kernal";
        var characterRomName = profile?.CharacterRomName ?? "characters";
        var basic = _romProvider!.LoadRom(basicRomName, "C64").Span;
        var kernal = IsKernalRomRequired(kernalRomName)
            ? _romProvider!.LoadRom(kernalRomName, "C64").Span
            : ReadOnlySpan<byte>.Empty;
        var character = _romProvider!.LoadRom(characterRomName, "C64").Span;

        memory.BeginRomLoad();
        try
        {
            if (!romLoader.LoadAllRoms(basic, kernal, character, basicRomName, kernalRomName, characterRomName))
            {
                throw new InvalidOperationException($"{descriptor.MachineName} ROM set is invalid or missing expected checksum entries.");
            }
        }
        finally
        {
            memory.EndRomLoad();
        }

    }

    /// <summary>
    /// 2026-12-12, TR-CYCLE-001 ac-02/ac-04 and FR-MOS6510-INTERRUPT-001 ac-06. Preserve source-clock callback installation.
    /// </summary>
    private static void ConfigureC64Clock(SystemClock clock, Mos6502 cpu, ISystemCoreDefinition? definition,
        C64MemoryMap memory, Mos6569 vic, Mos6526 cia1, Mos6526? cia2,
        C64Reu1764Port? reuPort, Datasette? datasette, DatasetteCia1FlagBinding? datasetteCia1FlagBinding)
    {
        RegisterC64Cpu(clock, cpu, definition, requireStagedCpu: reuPort is not null);
        // 2026-11-26, TR-CYCLE-001 ac-02/ac-04. x64sc STORE runs before
        // CLK_INC advances the VIC. CPU reads sample the VIC's current BA.
        if (cpu.ActiveCycleExecution is not null)
        {
            // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-glue-bank-alarm.
            memory.ConnectVicBankClock(() => clock.CpuBusSourceClock);
            clock.ConfigureSourceOrderedBus(vic, () => vic.NativeBaLow, reuPort is null ? null : reuPort.TryOccupyBus,
                sourceClock =>
                {
                    memory.DispatchVicBankAlarm(sourceClock);
                    datasette?.DispatchEmptyMotorAlarm((ulong)sourceClock);
                });
            // 2026-11-26, FR-MOS6510-INTERRUPT-001 ac-06. VIC and CIA
            // line changes keep the board clock seen by the source.
            Func<long> readClock = () => (long)clock.CpuBusSourceClock;
            vic.ReadBoardSourceClock = readClock;
            cia1.ReadBoardSourceClock = readClock;
            if (cia2 is not null)
                cia2.ReadBoardSourceClock = readClock;
        }
        else if (datasetteCia1FlagBinding is not null)
        {
            datasetteCia1FlagBinding.EmptyTransportClock = () => clock.CpuBusSourceClock;
        }
    }

    /// <summary>
    /// 2026-12-12, TR-CYCLE-001 ac-02/ac-04. Preserve CPU-adjacent peripheral clock registration order.
    /// </summary>
    private static void RegisterC64Clocks(SystemClock clock, C64Reu1764Port? reuPort,
        Mos6569 vic, Mos6526 cia1, Mos6526? cia2, Sid6581 sid, Mos906114 pla,
        IecDrive? drive8, IecDrive? drive9, DatasetteCia1FlagBinding? datasetteCia1FlagBinding)
    {
        if (reuPort is not null)
            clock.Register(reuPort.BeforeVideo);
        clock.Register(vic);
        clock.Register(cia1);
        if (cia2 is not null)
            clock.Register(cia2);
        clock.Register(sid);
        clock.Register(pla);
        if (drive8 is not null)
            clock.Register(drive8);
        if (drive9 is not null)
            clock.Register(drive9);
        if (datasetteCia1FlagBinding is not null)
            clock.Register(datasetteCia1FlagBinding);

    }

    /// <summary>
    /// 2026-12-12, TR-CYCLE-001 ac-04. Preserve device registry order and SID model-switch binding position.
    /// </summary>
    private void RegisterC64Devices(DeviceRegistry deviceRegistry, SystemCore? systemCore,
        C64MemoryMap memory, Mos6502 cpu, Mos6569 vic, Mos6526 cia1, Mos6526? cia2,
        C64Cia2InterfaceDevice? cia2Interface, IInterSystemBus? iecBus, Mos906114 pla, Sid6581 sid,
        BasicBus bus, SystemClock clock, IArchitectureDescriptor descriptor, IecDrive? drive8,
        IecDrive? drive9, Datasette? datasette, DatasetteCia1FlagBinding? datasetteCia1FlagBinding)
    {
        if (systemCore is not null)
            deviceRegistry.Add(systemCore, DeviceRole.SystemCore);

        deviceRegistry.Add(memory, DeviceRole.SystemRam, DeviceRole.CartridgePort);
        deviceRegistry.Add(cpu, DeviceRole.Cpu);
        deviceRegistry.Add(vic, DeviceRole.VideoChip);
        deviceRegistry.Add(cia1, DeviceRole.Cia1);
        if (cia2 is not null)
            deviceRegistry.Add(cia2, DeviceRole.Cia2);
        if (cia2Interface is not null)
        {
            deviceRegistry.Add(cia2Interface);
            // 2026-11-27, ac-native-userport-selection. Register the actual CIA2 gate for snapshot transfer.
            deviceRegistry.Add(cia2Interface.UserPort);
        }
        if (iecBus is not null)
            deviceRegistry.Add(new IecBusDevice(iecBus));
        deviceRegistry.Add(pla, DeviceRole.Pla);
        deviceRegistry.Add(sid, DeviceRole.AudioChip);
        if (_audioBackend is not null)
            ConnectC64SidSoundBoundary(vic, sid, clock);
        WireSidModelSwitch(sid, vic, bus, memory, deviceRegistry, clock, _audioBackend, descriptor.MasterClockHz);
        if (drive8 is not null)
            deviceRegistry.Add(drive8);
        if (drive9 is not null)
            deviceRegistry.Add(drive9);
        // Host-backed IEC filesystem (uIEC/fsdevice-style) for all IEC machines.
        var c64FsIec = new ViceSharp.Core.Iec.FileSystemIecDevice(unitNumber: 9);
        deviceRegistry.Add(c64FsIec);
        if (datasette is not null)
            deviceRegistry.Add(datasette);
        if (datasetteCia1FlagBinding is not null)
            deviceRegistry.Add(datasetteCia1FlagBinding);

    }

    /// <summary>
    /// 2026-12-12, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action. Preserve serial, pub/sub, reset and JAM callback order.
    /// </summary>
    private static IMachine FinishC64Machine(IArchitectureDescriptor descriptor, BasicBus bus,
        C64MemoryMap memory, Mos6502 cpu, SystemClock clock, DeviceRegistry deviceRegistry,
        IecDrive? drive8, IecDrive? drive9, ushort romTrapDriveMask)
    {
        // KERNAL serial-bus traps (VICE virtual device traps): service LOAD/$ on
        // the simulated drive when True Drive is OFF. The hook declines unless the
        // addressed drive has a disk, so it is inert on parity rigs and on the
        // true-drive host C64 (whose disk lives in the emulated 1541, not here).
        KernalSerialTrap? serialTrap = null;
        // 2026-11-27, ac-c64-native-fsdrive-filename. Keep the shared serial state on
        // profiles without IEC too. The existing profile still controls trap admission.
        var virtualDrives = new VirtualDriveServer(device => device switch
        {
            8 => drive8?.DiskImage,
            9 => drive9?.DiskImage,
            _ => null
        });
        if (drive8 is not null || drive9 is not null)
            serialTrap = ConnectC64SerialTraps(bus, memory, cpu, virtualDrives, romTrapDriveMask);
        else
            memory.SerialDrive = virtualDrives;

        var pubSub = ConnectMachinePubSub(bus, cpu);
        var machine = new Machine(descriptor, bus, clock, deviceRegistry, cpu, pubSub);
        machine.Reset();
        serialTrap?.Reset();
        // 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-host-action.
        clock.ResetBoardAfterJam = (deferredCpu, powerUp) =>
        {
            machine.PrepareC64JamReset(deferredCpu, powerUp);
            serialTrap?.Reset();
        };
        return machine;
    }

    /// <summary>
    /// 2026-12-12, FR-VIC20-002. Preserve RAM selection, construction and registration order.
    /// </summary>
    private static Vic20SystemRam RegisterVic20Ram(IArchitectureDescriptor descriptor,
        IMachineProfile? profile, BasicBus bus, DeviceRegistry deviceRegistry)
    {
        // Prefer explicit xvic RAM block override (settings); else BoardModel preset.
        var ramBlocks = descriptor is IVic20RamConfiguration { RamBlocksOverride: { } overrideBlocks }
            ? overrideBlocks
            : Vic20MemoryLayout.ToBlocks(Vic20MemoryLayout.ParseBoardModel(profile?.BoardModel));

        // Expansion-aware system RAM: only installed BLKs claim the bus.
        // Uninstalled regions fall through to BasicBus last-data open bus
        // (VICE vic20_cpu_last_data). ROMs and I/O overlay via register order.
        var ram = new Vic20SystemRam(ramBlocks);
        // 2026-12-19, TR-DET-001 ac-vic20-seeded-power-up-ram.
        var seed = profile?.SystemCore.StartupRandomSeed ?? (ulong)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        ram.ConnectStartupRandom(seed);
        bus.RegisterDevice(ram);
        deviceRegistry.Add(ram, DeviceRole.SystemRam);

        return ram;
    }

    /// <summary>
    /// 2026-12-12, FR-VIC20-002. Retain ROM loading, RAM mirrors and overlay registration order.
    /// </summary>
    private RomDevice RegisterVic20Roms(IArchitectureDescriptor descriptor, IMachineProfile? profile,
        Vic20SystemRam ram, BasicBus bus, DeviceRegistry deviceRegistry)
    {
        var architectureKey = descriptor.RequiredRoms?.Architecture ?? "VIC20";
        var basicName = profile?.BasicRomName ?? "basic-901486-01.bin";
        var kernalName = profile?.KernalRomName ?? "kernal.901486-07.bin";
        var characterName = profile?.CharacterRomName ?? "chargen-901460-03.bin";

        var basic = _romProvider!.LoadRom(basicName, architectureKey).ToArray();
        var kernal = _romProvider!.LoadRom(kernalName, architectureKey).ToArray();
        var character = _romProvider!.LoadRom(characterName, architectureKey).ToArray();

        // ROM images also live under RomDevice overlays; mirror into RAM store only
        // for any peek path that falls through (not used for C000/E000/8000 once ROMs register).
        ram.LoadBytes(0xC000, basic);
        ram.LoadBytes(0xE000, kernal);
        ram.LoadBytes(0x8000, character);

        var basicRom = new RomDevice(0xC000, 0xDFFF, basic);
        var kernalRom = new RomDevice(0xE000, 0xFFFF, kernal);
        var chargenRom = new RomDevice(0x8000, 0x8FFF, character);
        bus.RegisterDevice(basicRom);
        bus.RegisterDevice(kernalRom);
        bus.RegisterDevice(chargenRom);
        deviceRegistry.Add(basicRom, DeviceRole.BasicRom);
        deviceRegistry.Add(kernalRom, DeviceRole.KernalRom);
        deviceRegistry.Add(chargenRom, DeviceRole.ChargenRom);

        return chargenRom;
    }

    /// <summary>
    /// 2026-12-12, FR-VIC20-003 and TR-CYCLE-001 ac-04. Preserve VIA interrupt, clock and device registration order.
    /// 2026-12-19, ac-vic20-live-via-timer1-interrupt. A Timer 1 alarm stamps
    /// the CPU edge one source clock after the flag.
    /// </summary>
    private static (Via6522 Via1, Via6522 Via2) RegisterVic20Vias(BasicBus bus,
        InterruptLine nmiLine, InterruptLine irqLine, SystemClock clock, DeviceRegistry deviceRegistry)
    {
        // VIA1 @ $9110 -> NMI, VIA2 @ $9120 -> IRQ (VIC-20 board wiring).
        var via1 = new Via6522(bus, nmiLine)
        {
            Id = new DeviceId(0x0005),
            Name = "VIA1",
            SourceId = new DeviceId(0x0005),
            BaseAddress = 0x9110,
            Size = 0x0010,
            Timer1InterruptSourceClock = () => clock.TotalCycles,
        };
        // 2026-12-19, FR-VIC20-003 ac-vic20-live-via-timer1-interrupt:
        // bind the IRQ timestamp to the board clock for each VIA.
        var via2 = new Via6522(bus, irqLine)
        {
            Id = new DeviceId(0x0006),
            Name = "VIA2",
            SourceId = new DeviceId(0x0006),
            BaseAddress = 0x9120,
            Size = 0x0010,
            Timer1InterruptSourceClock = () => clock.TotalCycles,
        };
        bus.RegisterDevice(via1);
        bus.RegisterDevice(via2);
        // Phi2 order: VIA then CPU then VIC. End-of-cycle T1 peeks match VICE
        // export after CLK_INC; Via6522 presents pre-Tick counters on CPU Read
        // so LOAD matches VICE access at maincpu_clk before that advance.
        clock.Register(via1);
        clock.Register(via2);
        deviceRegistry.Add(via1, DeviceRole.Via1);
        deviceRegistry.Add(via2, DeviceRole.Via2);

        return (via1, via2);
    }

    /// <summary>
    /// 2026-12-12, FR-RUNTIME-TAPE-002 ac-02/ac-07 and ac-vic20-pcr-motor-and-ca1. Preserve board callback capture and wiring order.
    /// </summary>
    private static DatasetteReadBinding? ConnectVic20Tape(IMachineProfile? profile,
        Via6522 via1, Via6522 via2, SystemClock clock, DeviceRegistry deviceRegistry)
    {
        // 2026-11-27, FR-RUNTIME-TAPE-002 ac-02/ac-07 and ac-vic20-pcr-motor-and-ca1.
        // Pinned vic20via1.c and vic20datasette.c. The VIA callbacks carry the
        // physical signals while the shared Datasette owns transport timing.
        DatasetteReadBinding? tapeRead = null;
        if (profile?.SystemCore.TapePortConnected != false)
        {
            var datasette = new Datasette();
            var read = new DatasetteReadBinding(datasette, () => via2.TriggerCa1(rising: false))
            {
                EmptyTransportClock = () => (ulong)clock.TotalCycles,
                MountedCallbackClock = () => (ulong)clock.TotalCycles
            };
            var previousInput = via1.PortAInput;
            via1.PortAInput = () =>
            {
                byte input = previousInput?.Invoke() ?? 0xFF;
                return datasette.IsAttached && !datasette.SenseLine ? (byte)(input & ~0x40) : input;
            };
            via1.PeripheralControlWriting = pcr =>
            {
                if (datasette.IsAttached && pcr != via1.Peek(0x911C))
                    datasette.ApplyMotorSignal((pcr & 0x02) == 0, clock.CpuBusSourceClock, read.ReadAlarmPending);
            };
            // 2026-11-28, ac-native-tape-record-write-pin. Pinned vic20via2.c
            // routes the VIA's effective PB3 level to the Datasette WRITE input.
            via2.PortBOutputChanged += pins => datasette.PublishWritePin((pins & 8) != 0, clock.CpuBusSourceClock);
            deviceRegistry.Add(datasette);
            deviceRegistry.Add(read);
            tapeRead = read;
        }

        return tapeRead;
    }

    /// <summary>
    /// 2026-12-12, FR-VIC20-003 and FR-VIC20-005. Preserve user-port and optional cartridge registration before video construction.
    /// </summary>
    private static void ConnectVic20Ports(IArchitectureDescriptor descriptor, Via6522 via1,
        BasicBus bus, DeviceRegistry deviceRegistry)
    {
        // 2026-11-27, ac-native-userport-selection. VIA1 uses the same port gate as CIA2 on the C64.
        var userPort = new UserPortBinding();
        userPort.ConnectVic20Via(via1);
        deviceRegistry.Add(userPort);

        // Optional MVP cart: descriptor may expose a Vic20Cartridge via IDevice on Devices
        // list is declarative only; runtime attach uses WithCartridge extension on profiled
        // descriptors that implement IVic20CartridgeHost (checked by reflection-free type).
        if (descriptor is IVic20CartridgeHost cartHost && cartHost.Cartridge is not null)
        {
            bus.RegisterDevice(cartHost.Cartridge);
            deviceRegistry.Add(cartHost.Cartridge, DeviceRole.CartridgePort);
        }

    }

    /// <summary>
    /// 2026-12-12, FR-VIC20-002 ac-vici-fetch-physical-open-bus and FR-VIC20-001 ac-vici-via1-pa5-pen-schedule. Preserve physical fetch closure and video setup order.
    /// </summary>
    private Mos6561 RegisterVic20Video(IArchitectureDescriptor descriptor, IMachineProfile? profile,
        BasicBus bus, InterruptLine irqLine, Vic20ColorRam colorRam, RomDevice chargenRom,
        Vic20SystemRam ram, Vic20KeyboardMatrix keyboard, Via6522 via1)
    {
        var vic = new Mos6561(irqLine, _audioBackend)
        {
            Id = new DeviceId(0x0003),
            Name = "VIC-I",
            SourceId = new DeviceId(0x0003),
            BaseAddress = 0x9000,
            Size = 0x0010,
            // Retain the public peek seam for callers of the chip.
            MemoryPeek = addr => bus.Peek(addr),
            VideoMemoryRead = ReadVideoMemory,
            VBusFetch = bus.NoteVicDisplayFetch,
            CharacterRomBase = 0x8000,
        };
        var cyclesPerLine = profile?.CyclesPerLine ?? 71;
        var rasterLines = profile?.RasterLines ?? 312;
        var visibleLines = profile?.VideoStandard == VideoStandard.Ntsc ? 234 : 284;
        vic.ConfigureTiming(cyclesPerLine, rasterLines, visibleLines, columns: 22, rows: 23);
        vic.ConfigureAudioClock(44_100, checked((int)descriptor.MasterClockHz));
        // 2026-11-28, FR-VIC20-001 ac-vici-via1-pa5-pen-schedule. Wire the board's VIA1 pen input.
        keyboard.ConnectLightPen(via1, vic.SetLightPenInput);
        bus.RegisterDevice(vic);
        return vic;

        // 2026-11-27, FR-VIC20-002 ac-vici-fetch-physical-open-bus.
        // Pinned vic-cycle.c vic_cycle_do_fetch with VFLI disabled. The board
        // supplies its physical video map to the chip on the existing bus.
        (byte Data, byte Color) ReadVideoMemory(ushort address)
        {
            byte color = colorRam.Span[address & 0x03FF];
            byte data = address switch
            {
                >= 0x8000 and < 0x9000 => chargenRom.Peek(address),
                < 0x0400 or >= 0x1000 and < 0x2000 => ram.Read(address),
                >= 0x9400 and < 0x9800 => color,
                _ => (byte)(bus.VBusLastData & (0xF0 | bus.Vic20VideoBusHigh))
            };
            return (data, color);
        }
    }

    /// <summary>
    /// 2026-12-12, TR-CYCLE-001 ac-04 and TR-LOCKSTEP-VSF-001 ac-vic20-native-fsdrive-filename. Preserve CPU/video, expansion and serial registration order.
    /// </summary>
    private static void RegisterVic20Devices(IArchitectureDescriptor descriptor, IMachineProfile? profile,
        BasicBus bus, SystemClock clock, DeviceRegistry deviceRegistry, Mos6502 cpu,
        Mos6561 vic, DatasetteReadBinding? tapeRead, bool? usePackedKernalFetch)
    {
        // VICE CLK_INC: CPU bus access first, then vic_cycle() (vic20cpu.c).
        // Register CPU before VIC so Phi2 tick order matches that interleave;
        // VIC-before-CPU made color RAM LDA (zp),Y see the same-cycle matrix
        // V-bus high (mA=$21 nA=$01 at c=1316731).
        clock.Register(cpu);
        deviceRegistry.Add(cpu, DeviceRole.Cpu);
        clock.Register(vic);
        deviceRegistry.Add(vic, DeviceRole.VideoChip, DeviceRole.AudioChip);
        if (tapeRead is not null)
            clock.Register(tapeRead);

        if (profile is not null)
            deviceRegistry.Add(new SystemCore(profile.SystemCore), DeviceRole.SystemCore);

        // FE3 / Ultimem / Mega-Cart attach port (empty until media attaches).
        // CartridgePort role is shared with MVP Vic20Cartridge host; both register.
        var expansionCartPort = new Vic20ExpansionCartPort(bus);
        clock.Register(expansionCartPort);
        deviceRegistry.Add(expansionCartPort, DeviceRole.CartridgePort);

        // Host-backed IEC filesystem device (uIEC/fsdevice-style); default unit 9
        // so unit 8 remains free for true-drive 1540 when attached.
        var fsIec = new ViceSharp.Core.Iec.FileSystemIecDevice(unitNumber: 9);
        deviceRegistry.Add(fsIec);

        // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-fsdrive-filename.
        // The virtual media slots are registered for media service attachment.
        // Their shared server and board ROM sites own the live filename state.
        var drive8 = new IecDrive(8);
        var drive9 = new IecDrive(9);
        deviceRegistry.Add(drive8);
        deviceRegistry.Add(drive9);
        var serial = new Vic20SerialPort(cpu, bus, drive8, drive9);
        deviceRegistry.Add(serial);
        var kernal = (RomDevice)deviceRegistry.GetByRole(DeviceRole.KernalRom)!;
        serial.ConnectKernalFetch(bus, kernal, cpu, usePackedKernalFetch);

    }

    /// <summary>
    /// 2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector. Preserve descriptor-driven drive RAM mapping.
    /// </summary>
    private static void RegisterC1541Ram(IArchitectureDescriptor descriptor, BasicBus bus, DeviceRegistry deviceRegistry)
    {
        // 2KB drive RAM at $0000-$07FF.
        var ramDescriptor = descriptor.Devices.First(d => d.Role == DeviceRole.DriveRam);
        var ramBytes = new byte[ramDescriptor.Size];
        var ram = new RamDevice(
            ramDescriptor.BaseAddress,
            (ushort)(ramDescriptor.BaseAddress + ramDescriptor.Size - 1),
            ramBytes);
        bus.RegisterDevice(ram);
        deviceRegistry.Add(ram, DeviceRole.DriveRam);

    }

    /// <summary>
    /// 2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-entry. Preserve VIA enumeration and registration order.
    /// </summary>
    private static void RegisterC1541Vias(IArchitectureDescriptor descriptor, BasicBus bus,
        InterruptLine irqLine, SystemClock clock, DeviceRegistry deviceRegistry)
    {
        // Two VIAs at $1800 and $1C00 (each with 1KB mirror window).
        var viaDescriptors = descriptor.Devices.Where(d => d.Role == DeviceRole.DriveVia).ToArray();
        var vias = new List<ViceSharp.Chips.IEC.Via6522>(viaDescriptors.Length);
        foreach (var v in viaDescriptors)
        {
            var via = new ViceSharp.Chips.IEC.Via6522(bus, irqLine)
            {
                Id = v.Id,
                Name = v.Name,
                SourceId = v.Id,
                BaseAddress = v.BaseAddress,
                Size = (ushort)v.Size,
            };
            bus.RegisterDevice(via);
            clock.Register(via);
            deviceRegistry.Add(via, DeviceRole.DriveVia);
            vias.Add(via);
        }

    }

    /// <summary>
    /// 2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-vector. Retain DOS ROM selection and mapped registration.
    /// 2026-12-19, ac-drive-rom-idle-trap. Return the live ROM so trap eligibility follows ROM replacement.
    /// </summary>
    private RomDevice RegisterC1541Rom(IArchitectureDescriptor descriptor, BasicBus bus, DeviceRegistry deviceRegistry)
    {
        // 16KB drive DOS ROM at $C000-$FFFF.
        var romDescriptor = descriptor.Devices.First(d => d.Role == DeviceRole.DriveRom);
        var dosRomName = ResolveC1541DosRomName(descriptor);
        var romBytes = _romProvider!.LoadRom(
            dosRomName,
            descriptor.RequiredRoms?.Architecture ?? "DRIVES").ToArray();
        var rom = new RomDevice(
            romDescriptor.BaseAddress,
            (ushort)(romDescriptor.BaseAddress + romDescriptor.Size - 1),
            romBytes);
        bus.RegisterDevice(rom);
        deviceRegistry.Add(rom, DeviceRole.DriveRom);
        return rom;
    }

    /// <summary>
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-drive-rom-idle-trap.
    /// The pinned 1541 ROM mapping reads the original JMP. Its signature
    /// configures the handler address and continuation without patching mapped bytes.
    /// </summary>
    private static void BindC1541IdleTrap(Mos6502 cpu, SystemClock clock, DeviceRegistry devices, RomDevice rom)
    {
        const ushort trapAddress = 0xEC9B;
        const ushort continuation = 0xEBFF;
        cpu.ResolveDriveIdleTrap = pc =>
        {
            if (pc is not (trapAddress or ushort.MaxValue))
                return null;
            bool valid = rom.Peek(trapAddress) == 0x4C && rom.Peek(trapAddress + 1) == 0xFF
                && rom.Peek(trapAddress + 2) == 0xEB;
            var match = valid ? trapAddress : ushort.MaxValue;
            return pc == match ? valid ? continuation : ushort.MaxValue : null;
        };
        cpu.RequestDriveIdleAdvance = clock.RequestDriveIdleAdvance;
        foreach (var via in devices.GetAll<Via6522>())
            via.TrackDriveIdleAlarms = true;
    }

    /// <summary>
    /// 2026-12-12, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation. Preserve media, IEC, SO callback and mechanism registration order.
    /// </summary>
    private static void ConnectC1541Mechanism(IArchitectureDescriptor descriptor,
        Mos6502 cpu, SystemClock clock, DeviceRegistry deviceRegistry)
    {
        // Optional D64 disk image mount.
        D64DiskImageDevice? disk = null;
        if (descriptor is IDriveArchitectureDescriptor drive && !string.IsNullOrWhiteSpace(drive.DiskImagePath))
        {
            disk = D64DiskImageDevice.LoadFromFile(drive.DiskImagePath!);
            deviceRegistry.Add(disk, DeviceRole.DriveDisk);
        }

        var deviceNumber = descriptor is IDriveArchitectureDescriptor driveDescriptor
            ? driveDescriptor.DeviceNumber
            : 8;
        deviceRegistry.Add(new C1541IecInterfaceDevice(deviceNumber));

        // 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation.
        // VIA2 accesses advance the drive mechanism against this drive's source clock.
        var driveMechanism = new C1541DriveMechanismDevice(disk, cpu) { SourceClock = clock };
        // 2026-11-27, ac-c64-native-c1541-branch-so. Bind the drive CPU's SO sampling point.
        // 2026-11-27, ac-c64-native-c1541-status-so. Bind the PHP sample and CLV edge discard.
        cpu.SampleDriveOverflowInput = driveMechanism.SampleNativeOverflowInput;
        cpu.DiscardDriveOverflowEdge = driveMechanism.DiscardNativeOverflowEdge;
        clock.Register(driveMechanism);
        deviceRegistry.Add(driveMechanism);

    }

    private static string ResolveC1541DosRomName(IArchitectureDescriptor descriptor)
        => descriptor is IDriveArchitectureDescriptor d && !string.IsNullOrWhiteSpace(d.DosRomName)
            ? d.DosRomName
            : "dos1541-325302-01+901229-05.bin";

    private static bool IsKernalRomRequired(string kernalRomName)
        => !string.Equals(kernalRomName, "kernal-none.bin", StringComparison.OrdinalIgnoreCase);

    private static CartridgeMappingMode ResolveDefaultCartridgeMappingMode(IMachineProfile? profile)
    {
        if (profile is null)
            return CartridgeMappingMode.Auto;

        if (string.Equals(profile.SystemCore.AddressDecoderPolicy, "Ultimax", StringComparison.OrdinalIgnoreCase))
            return CartridgeMappingMode.Ultimax;

        if (string.Equals(profile.BoardModel, "C64GS", StringComparison.OrdinalIgnoreCase))
            return CartridgeMappingMode.GameSystem;

        return CartridgeMappingMode.Auto;
    }

    private static byte ResolveCia2PortAInputMask(IMachineProfile? profile)
    {
        if (profile is null)
            return 0x7F;

        return profile.SystemCore.BusPolicy switch
        {
            "GameSystem" or "Max" => 0x3F,
            _ => 0x7F
        };
    }

    /// <summary>2026-11-24, FR-CIA-005 ac-03 and FR-CIA-007. Configure each connected CIA with its board revision.</summary>
    private static Mos6526 CreateC64Cia(
        IBus bus, IInterruptLine line, ushort baseAddress, long masterClockHz, Mos6526.ChipRevision revision)
    {
        return new Mos6526(bus, line)
        {
            BaseAddress = baseAddress,
            Revision = revision,
            TodCyclesPer50HzTick = (int)(masterClockHz / 50),
            TodCyclesPer60HzTick = (int)(masterClockHz / 60)
        };
    }

    private static Mos6569 CreateVicII(
        IBus bus,
        IInterruptLine irqLine,
        IArchitectureDescriptor descriptor,
        IMachineProfile? profile)
    {
        var vic = profile?.VicIIModel switch
        {
            "Mos6569R1" => new Mos6569R1(bus, irqLine),
            "Mos6567R56A" => new Mos6567R56A(bus, irqLine),
            "Mos6567R8" => new Mos6567(bus, irqLine),
            "Mos6572" => new Mos6572(bus, irqLine),
            "Mos8562" => new Mos8562(bus, irqLine),
            "Mos8565" => new Mos8565(bus, irqLine),
            _ => descriptor.VideoStandard == VideoStandard.Ntsc
                ? new Mos6567(bus, irqLine)
                : new Mos6569(bus, irqLine)
        };

        if (profile is null)
            return vic;

        var system = profile.VideoStandard == VideoStandard.Ntsc
            ? Mos6569.TvSystem.NTSC
            : string.Equals(profile.VicIIModel, "Mos6572", StringComparison.OrdinalIgnoreCase)
                ? Mos6569.TvSystem.PALN
                : Mos6569.TvSystem.PAL;

        var visibleLines = profile.VideoStandard == VideoStandard.Ntsc
            ? Mos6569.NtscVisibleLines
            : Mos6569.PalVisibleLines;
        vic.ConfigureTiming(
            system,
            profile.CyclesPerLine,
            visibleLines,
            profile.RasterLines,
            profile.RefreshRateHz);
        return vic;
    }

    private static Sid6581 CreateSid(IBus bus, IMachineProfile? profile, IAudioBackend? audioBackend, double masterClockHz)
        // PLAN-VICEPARITY-001 P0-7: single canonical construction path shared
        // with every other machine (see SidFactory).
        => SidFactory.Create(bus, profile, audioBackend, masterClockHz);

    /// <summary>
    /// 2026-12-15, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close.
    /// Apply requested speed after the last SID tick of the current raster line.
    /// </summary>
    internal static void ConnectC64SidSoundBoundary(Mos6569 vic, Sid6581 sid, SystemClock clock)
    {
        sid.UseRasterBoundaryForLiveRetune(rasterBoundaryBeforeSidTick: !clock.UsesSourceOrderedBus);
        vic.RasterDrawBoundary += sid.OnLiveSoundRasterBoundary;
    }

    /// <summary>
    /// 2026-12-15, TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close.
    /// Transfer the selected rate and raster listener when the machine replaces its SID model.
    /// </summary>
    private static void WireSidModelSwitch(
        Sid6581 sid,
        Mos6569 vic,
        IBus bus,
        C64MemoryMap memory,
        DeviceRegistry devices,
        SystemClock clock,
        IAudioBackend? audioBackend,
        double masterClockHz)
    {
        sid.ModelSwitch = model =>
        {
            var current = devices.GetByRole(DeviceRole.AudioChip) as Sid6581 ?? sid;
            var want8580 = model.Contains("8580", StringComparison.OrdinalIgnoreCase);
            if (want8580 && current is Sid8580)
                return;
            if (!want8580 && current is not Sid8580)
                return;

            Sid6581 next = want8580
                ? new Sid8580(bus, audioBackend) { BaseAddress = SidFactory.C64BaseAddress }
                : new Sid6581(bus, audioBackend) { BaseAddress = SidFactory.C64BaseAddress };
            if (audioBackend is not null)
            {
                next.SetRelativeSpeed(current.RequestedLiveSpeedPercent);
                next.ConfigureAudioClock(masterClockHz);
                vic.RasterDrawBoundary -= current.OnLiveSoundRasterBoundary;
                ConnectC64SidSoundBoundary(vic, next, clock);
            }

            next.ModelSwitch = current.ModelSwitch;
            devices.Replace(DeviceRole.AudioChip, next);
            memory.ReplaceAudioChip(next);
            clock.Unregister(current);
            clock.Register(next);
        };
    }
}
