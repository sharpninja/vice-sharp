using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, FR-MOS6510-TIMING-001 ac-05, FR-CPU-TRACE-001 and TR-CYCLE-001 ac-04.
/// 2026-11-27, TR-LIB-001 ac-step-after-vic-dma-hold. Verify reset, a held
/// opcode boundary, and instruction completion through the staged C64 machine.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-MOS6510-TIMING-001/ac-05, TR-CYCLE-001/ac-04, TR-LIB-001/ac-step-after-vic-dma-hold. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64StagedRuntimeEntryTests
{
    /// <summary>
    /// 2026-11-26, FR-CPU-TRACE-001 and TR-PUBSUB-CPU-001.
    /// Use case: Reset or step a staged C64 and observe physical reads and completion.
    /// Acceptance: Reject an extra vector, shifted clock, premature successor fetch,
    /// completion before register commit, or an ordinary completion for JAM.
    /// </summary>
    /// <param name="mode">The original mode test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-TIMING-001/ac-05, TR-CYCLE-001/ac-04, TR-LIB-001/ac-step-after-vic-dma-hold. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("steps")]
    [InlineData("clocked")]
    [InlineData("warm")]
    [InlineData("jam")]
    [InlineData("held-step")]
    public void StagedRuntimeEntry_source_assertions_reject_wrong_mocks(string mode)
    {
        var data = CreateStagedEntryMockData(mode);
        long elapsed = 6;
        var observed = new List<string>();
        var low = ReadStagedEntryMockByte(0xFFFC, data, observed, elapsed);
        var pc = (ushort)(low | ReadStagedEntryMockByte(0xFFFD, data, observed, elapsed) << 8);
        var p = string.Equals(mode, "warm", global::System.StringComparison.Ordinal) ? 0xA5 : 0x26;
        if (string.Equals(mode, "warm", global::System.StringComparison.Ordinal))
        {
            observed.Add($"6 state {pc:X4} 31 42 F0 {p:X2}");
        }
        else if (string.Equals(mode, "held-step", global::System.StringComparison.Ordinal))
        {
            elapsed += 3;
            var opcode = ReadStagedEntryMockByte(pc, data, observed, elapsed);
            elapsed++;
            ReadStagedEntryMockByte((ushort)(pc + 1), data, observed, elapsed);
            observed.Add(CompletionRow(elapsed, new CpuInstructionCompletedEvent(pc, opcode, 0, 0, 0, 0, 0x26, 0xE001)));
            Assert.ThrowsAny<XunitException>(() => AssertTrace(mode, observed.Take(2)));
        }
        else
        {
            elapsed++;
            var opcode = ReadStagedEntryMockByte(pc, data, observed, elapsed);
            elapsed++;
            var operand = ReadStagedEntryMockByte((ushort)(pc + 1), data, observed, elapsed);
            if (opcode != 0x12)
            {
                var next = (ushort)(pc + 2);
                if (string.Equals(mode, "clocked", global::System.StringComparison.Ordinal))
                    elapsed++;
                CompleteStagedEntryMockInstruction(pc,opcode,operand,next, observed, elapsed);
                elapsed = 9;
                var successor = ReadStagedEntryMockByte(next, data, observed, elapsed);
                if (string.Equals(mode, "steps", global::System.StringComparison.Ordinal))
                {
                    elapsed++;
                    ReadStagedEntryMockByte((ushort)(next + 1), data, observed, elapsed);
                    CompleteStagedEntryMockInstruction(next,successor,operand,(ushort)(next + 1), observed, elapsed);
                }
            }
            else
            {
                observed.Add($"9 jam {pc:X4}");
            }
        }

        AssertTrace(mode, observed);
        Assert.ThrowsAny<XunitException>(() => AssertTrace(mode, observed.Skip(1)));
        Assert.ThrowsAny<XunitException>(() => AssertTrace(mode, observed.Append("11 R E003 EA")));
        var reordered = observed.ToArray();
        (reordered[^1], reordered[^2]) = (reordered[^2], reordered[^1]);
        Assert.ThrowsAny<XunitException>(() => AssertTrace(mode, reordered));
        Assert.ThrowsAny<XunitException>(() => AssertTrace(mode,
            observed.Select(row => row.Replace("6 R FFFC", "7 R FFFC", StringComparison.Ordinal))));
    }

    /// <summary>Performs the unchanged Complete local-function body for StagedRuntimeEntry_source_assertions_reject_wrong_mocks with explicit stable captures.</summary>
    /// <param name="address">The unchanged address input to the original local function.</param>
    /// <param name="opcode">The unchanged opcode input to the original local function.</param>
    /// <param name="x">The unchanged x input to the original local function.</param>
    /// <param name="next">The unchanged next input to the original local function.</param>
    /// <param name="observed">The original observed fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="elapsed">The original elapsed fixture or observation input, passed without conversion or mutation.</param>
    /// <remarks>2026-12-12: FR-MOS6510-TIMING-001/ac-05. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static void CompleteStagedEntryMockInstruction(ushort address, byte opcode, byte x, ushort next, List<string> observed, long elapsed) =>
            observed.Add(CompletionRow(elapsed, new CpuInstructionCompletedEvent(address, opcode, 0, x, 0, 0, 0xA4, next)));

    /// <summary>Performs the unchanged Read local-function body for StagedRuntimeEntry_source_assertions_reject_wrong_mocks with explicit stable captures.</summary>
    /// <param name="address">The unchanged address input to the original local function.</param>
    /// <param name="data">The original data fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="observed">The original observed fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="elapsed">The original elapsed fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: FR-MOS6510-TIMING-001/ac-05. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static byte ReadStagedEntryMockByte(ushort address, Dictionary<ushort, byte> data, List<string> observed, long elapsed)         {
            var value = data[address];
            observed.Add(BusRow(elapsed, new(false, address, value)));
            return value;
        }


    /// <summary>Creates the unchanged data fixture for StagedRuntimeEntry_source_assertions_reject_wrong_mocks.</summary>
    /// <param name="mode">The original mode fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: FR-MOS6510-TIMING-001/ac-05. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private Dictionary<ushort, byte> CreateStagedEntryMockData(string mode) =>
        new Dictionary<ushort, byte>
        {
            [0xFFFC] = 0x00, [0xFFFD] = 0xE0, [0xE000] = mode switch { "jam" => 0x12, "held-step" => 0xEA, _ => 0xA2 },
            [0xE001] = 0xFF, [0xE002] = 0x78, [0xE003] = 0xEA
        };

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05, FR-CPU-TRACE-001 and TR-PUBSUB-CPU-001.
    /// Use case: Drive a staged CPU on either C64 VIC-II revision, with or without a coordinator.
    /// Acceptance: The mapped board matches the reset, completion, and JAM assertions from the mock gate.
    /// </summary>
    [Theory]
    [InlineData("steps")]
    [InlineData("clocked")]
    [InlineData("warm")]
    [InlineData("jam")]
    [InlineData("held-step")]
    public void StagedRuntimeEntry_preserves_source_order_on_both_C64_revisions(string mode)
    {
        AssertMachineTrace(mode, C64MachineProfiles.C64Pal, coordinated: false);
        AssertMachineTrace(mode, C64MachineProfiles.C64Pal, coordinated: true);
        AssertMachineTrace(mode, C64MachineProfiles.C64CPal, coordinated: false);
        AssertMachineTrace(mode, C64MachineProfiles.C64CPal, coordinated: true);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-CYCLE-001 ac-04.
    /// Bind the same mock-gated observations to a mapped C64 with a synthetic KERNAL.
    /// </summary>
    /// <param name="mode">The original mode test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="profile">The original profile test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="coordinated">The original coordinated test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-TIMING-001/ac-05, TR-CYCLE-001/ac-04, TR-LIB-001/ac-step-after-vic-dma-hold. This source maintenance does not authorize acceptance.</para></remarks>
    private static void AssertMachineTrace(string mode, C64MachineProfile profile, bool coordinated)
    {
        var definition = ((C64SystemCoreDefinition)profile.SystemCore) with { UseStagedCpu = true };
        var descriptor = new C64Descriptor(profile);
        var bus = ArchitectureBuilder.CreateMachineBus(definition);
        var irq = new InterruptLine(InterruptType.Irq);
        var nmi = new InterruptLine(InterruptType.Nmi);
        var cia1 = new Mos6526(bus, irq) { BaseAddress = 0xDC00 };
        var cia2 = new Mos6526(bus, nmi) { BaseAddress = 0xDD00 };
        var pla = new Mos906114(bus) { InputPullUp = 0x17 };
        var vic = profile.VicII == C64VicIIModel.Mos8565 ? new Mos8565(bus, irq) : new Mos6569(bus, irq);
        var memory = new C64MemoryMap(vic, new Sid6581(bus), cia1, cia2, pla, nmiLine: nmi);
        bus.RegisterDevice(memory);
        LoadStagedEntryKernal(memory, mode);

        var observed = new List<string>();
        SystemClock? clock = null;
        var cpu = new Mos6502(new C64CpuBusCapture(bus, transfer => observed.Add(BusRow(clock!.TotalCycles, transfer))));
        clock = new SystemClock(descriptor.MasterClockHz, cpu, irq, nmi);
        ArchitectureBuilder.RegisterC64Cpu(clock, cpu, definition);
        clock.Register(vic);
        clock.Register(cia1);
        clock.Register(cia2);
        clock.Register(pla);
        if (string.Equals(mode, "held-step", global::System.StringComparison.Ordinal))
            clock.Register(new InitialStepHold(clock));

        var pubSub = new LockFreePubSub();
        cpu.ConnectPubSub(pubSub);
        pubSub.Subscribe<CpuInstructionCompletedEvent>(CpuInstructionCompletedEvent.Topic,
            completion => observed.Add(CompletionRow(clock.TotalCycles, completion)));
        var devices = new DeviceRegistry();
        devices.Add(cpu, DeviceRole.Cpu);
        devices.Add(memory, DeviceRole.SystemRam);
        devices.Add(vic, DeviceRole.VideoChip);
        IMachine machine = new Machine(descriptor, bus, clock, devices, cpu, pubSub);
        if (coordinated)
        {
            var coordinator = new SystemCoordinator();
            coordinator.AttachSystem(machine);
            machine = new CoordinatorMachine(machine, coordinator, profile.CyclesPerLine * profile.RasterLines);
        }

        machine.Reset();
        Assert.Equal((byte)0x26, cpu.P);
        Assert.True(cpu.IsInstructionBoundary);
        ExerciseStagedEntryMode(mode, machine, cpu, clock, memory, observed);
        AssertTrace(mode, observed);
    }

    /// <summary>Performs the unchanged contiguous LoadStagedEntryKernal sequence for AssertMachineTrace.</summary>
    /// <param name="memory">The original memory fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="mode">The original mode fixture or observation input, passed without conversion or mutation.</param>
    /// <remarks>2026-12-12: FR-MOS6510-TIMING-001/ac-05. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static void LoadStagedEntryKernal(C64MemoryMap memory, string mode)
    {
        var kernal = new byte[0x2000];
        kernal[0] = mode switch { "jam" => 0x12, "held-step" => 0xEA, _ => 0xA2 };
        kernal[1] = 0xFF;
        kernal[2] = 0x78;
        kernal[3] = 0xEA;
        kernal[0x1FFC] = 0x00;
        kernal[0x1FFD] = 0xE0;
        memory.LoadKernalRom(kernal);
    }

    /// <summary>Performs the unchanged contiguous ExerciseStagedEntryMode sequence for AssertMachineTrace.</summary>
    /// <param name="mode">The original mode fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="machine">The original machine fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="cpu">The original cpu fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="clock">The original clock fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="memory">The original memory fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="observed">The original observed fixture or observation input, passed without conversion or mutation.</param>
    /// <remarks>2026-12-12: FR-MOS6510-TIMING-001/ac-05. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static void ExerciseStagedEntryMode(string mode, IMachine machine, Mos6502 cpu, SystemClock clock, C64MemoryMap memory, List<string> observed)
    {
        switch (mode)
        {
            case "steps":
                machine.StepInstruction();
                Assert.True(cpu.IsInstructionBoundary);
                machine.StepInstruction();
                Assert.True(cpu.IsInstructionBoundary);
                break;
            case "clocked":
                clock.Step(3);
                break;
            case "warm":
                machine.StepInstruction();
                cpu.A = 0x31;
                cpu.X = 0x42;
                cpu.S = 0xF0;
                cpu.P = 0xA1;
                memory.Span[0x8000] = 0x53;
                observed.Clear();
                machine.WarmReset();
                observed.Add($"{clock.TotalCycles} state {cpu.PC:X4} {cpu.A:X2} {cpu.X:X2} {cpu.S:X2} {cpu.P:X2}");
                Assert.Equal((byte)0x53, memory.Span[0x8000]);
                Assert.True(cpu.IsInstructionBoundary);
                break;
            case "jam":
                machine.StepInstruction();
                Assert.True(cpu.ActiveCycleExecution!.IsJammed);
                observed.Add($"{clock.TotalCycles} jam {cpu.PC:X4}");
                break;
            case "held-step":
                machine.StepInstruction();
                Assert.True(cpu.IsInstructionBoundary);
                break;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-TIMING-001 ac-05 and TR-PUBSUB-CPU-001.
    /// Pinned reset vector loads share clock six. The two fetched bytes belong to
    /// the current instruction. Publication occurs after its register commit.
    /// </summary>
    /// <param name="mode">The original mode test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="observed">The original observed test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-TIMING-001/ac-05, TR-CYCLE-001/ac-04, TR-LIB-001/ac-step-after-vic-dma-hold. This source maintenance does not authorize acceptance.</para></remarks>
    private static void AssertTrace(string mode, IEnumerable<string> observed)
    {
        string[] tail = mode switch
        {
            "steps" => ["7 R E000 A2", "8 R E001 FF", "8 C E000 A2 FF E002",
                "9 R E002 78", "10 R E003 EA", "10 C E002 78 FF E003"],
            "clocked" => ["7 R E000 A2", "8 R E001 FF", "9 C E000 A2 FF E002", "9 R E002 78"],
            "warm" => ["6 state E000 31 42 F0 A5"],
            "jam" => ["7 R E000 12", "8 R E001 FF", "9 jam E000"],
            "held-step" => ["9 R E000 EA", "10 R E001 FF", "10 C E000 EA 00 E001"],
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        Assert.Equal(new[] { "6 R FFFC 00", "6 R FFFD E0" }.Concat(tail), observed, global::System.StringComparer.Ordinal);
    }

    /// <summary>2026-11-27, TR-LIB-001 ac-step-after-vic-dma-hold. Hold the first two opcode clocks.</summary>
    private sealed class InitialStepHold(SystemClock clock) : IClockedDevice, ICpuCycleStealer
    {
        public DeviceId Id => new(0x72F1);
        public string Name => "Initial opcode hold";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi1;
        public bool IsCpuCycleStolen => clock.TotalCycles is 7 or 8;
        public bool IsCpuCycleStealMandatory => IsCpuCycleStolen;
        public void Reset() { }
        public void Tick() { }
    }

    /// <summary>2026-11-26, TR-CYCLE-001 ac-04. Retain the clock, direction, address and data.</summary>
    private static string BusRow(long clock, C64CpuBusTransfer transfer) =>
        $"{clock} {(transfer.IsWrite ? 'W' : 'R')} {transfer.Address:X4} {transfer.Data:X2}";

    /// <summary>2026-11-26, TR-PUBSUB-CPU-001. Retain the committed X and next PC in event order.</summary>
    private static string CompletionRow(long clock, CpuInstructionCompletedEvent completion) =>
        $"{clock} C {completion.InstructionAddress:X4} {completion.Opcode:X2} {completion.X:X2} {completion.Pc:X4}";
}
