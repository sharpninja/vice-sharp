using ViceSharp.Abstractions;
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
/// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
/// Verify the C64SC ROM trap access predicate across all VICE memory configurations.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-MOS6510-OP-JAM-IMP02-001/ac-trap-admission, FR-MOS6510-OP-JAM-IMP02-001/ac-trap-handled. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64RomTrapAdmissionTests
{
    private static readonly ushort[] ProbeAddresses = [0x0000, 0xDFFF, 0xE000, 0xE120, 0xFFFF];

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
    /// Cover all configurations with active GAME/EXROM pins or passive cartridge mapping.
    /// </summary>
    public static TheoryData<byte, bool> Configurations
    {
        get
        {
            var data = new TheoryData<byte, bool>();
            for (byte config = 0; config < 32; config++)
            {
                data.Add(config, true);
                data.Add(config, false);
            }
            return data;
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
    /// Use case: The CPU checks whether a fetched $02 can invoke a ROM trap.
    /// Acceptance: Every probe distinguishes the result from the opposite mapping or boundary decision.
    /// </summary>
    [Theory]
    [MemberData(nameof(Configurations))]
    public void RomTrapAdmission_source_assertions_reject_wrong_mocks(byte config, bool usePins)
    {
        // For the fixture, the pulled-down GAME and EXROM signals are active.
        var gameHigh = (config & 16) == 0;
        var exromHigh = (config & 8) == 0;
        var hiram = (config & 2) != 0;
        var ultimax = usePins ? !gameHigh && exromHigh : (config / 8) == 2;
        var actual = ProbeAddresses.Select(pc => pc >> 13 == 7 && hiram && !ultimax).ToArray();
        AssertAdmission(config, actual);
        for (var i = 0; i < actual.Length; i++)
        {
            var wrong = (bool[])actual.Clone();
            wrong[i] = !wrong[i];
            Assert.ThrowsAny<XunitException>(() => AssertAdmission(config, wrong));
        }
        Assert.ThrowsAny<XunitException>(() => AssertAdmission(config, actual[..^1]));
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission/ac-trap-handled.
    /// Use case: Fetch $02 through the C64 map with the selected processor and cartridge pins.
    /// Acceptance: Probe the address boundaries and call the trap handler only in the
    /// native permitted mapping. A denied opcode enters JAM with no third bus transfer.
    /// </summary>
    /// <param name="config">The original config test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="usePins">The original usePins test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-OP-JAM-IMP02-001/ac-trap-admission, FR-MOS6510-OP-JAM-IMP02-001/ac-trap-handled. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [MemberData(nameof(Configurations))]
    public void RomTrapAdmission_uses_the_live_c64_map(byte config, bool usePins)
    {
        const ushort opcodeAddress = 0xE120;
        const ushort resumeAddress = 0xC400;
        var bus = new BasicBus();
        var irq = new InterruptLine(InterruptType.Irq);
        var memory = new C64MemoryMap(new Mos6569(bus, irq), new Sid6581(bus), new Mos6526(bus, irq),
            null, new Mos906114(bus), cia2Connected: false);
        bus.RegisterDevice(memory);
        bus.Write(0x0001, (byte)(config & 7));
        bus.Write(0x0000, 7);
        var kernal = new byte[0x2000];
        kernal[opcodeAddress - 0xE000] = 0x02;
        memory.LoadKernalRom(kernal);
        memory.Span[opcodeAddress] = 0x02;
        memory.Span[opcodeAddress + 1] = 0;
        memory.Span[resumeAddress] = 0xEA;
        ConfigureTrapAdmissionCartridge(usePins, config, memory, kernal);

        AssertAdmission(config, ProbeAddresses.Select(memory.AllowsRomTrap).ToArray());
        var physical = new List<C64CpuBusTransfer>();
        var cpu = new Mos6502(new C64CpuBusCapture(bus, physical.Add))
        {
            PC = opcodeAddress,
            RomTrapAdmission = memory.AllowsRomTrap
        };
        var calls = 0;
        var jamPrompts = 0;
        var engine = new Mos6502.CycleExecution(cpu)
        {
            SelectJamHostAction = _ =>
            {
                jamPrompts++;
                return Mos6502.CycleExecution.JamHostAction.Continue;
            },
            HandleRomTrap = trappedCpu =>
            {
                Assert.Equal(opcodeAddress, trappedCpu.PC);
                calls++;
                trappedCpu.PC = resumeAddress;
                return 0;
            }
        };
        var clock = new SystemClock();
        clock.AdoptElapsedCycles(6);
        clock.RegisterStagedCpu(engine);
        clock.Step(3);
        var admitted = ExpectedNativeAdmission(config);
        Assert.Equal(admitted ? 1 : 0, calls);
        Assert.Equal(admitted ? 0 : 1, jamPrompts);
        Assert.Equal(!admitted, engine.IsJammed);
        Assert.Equal(admitted ? resumeAddress : opcodeAddress, cpu.PC);
        C64CpuBusTransfer[] expected = admitted
            ? [new(false, opcodeAddress, 0x02), new(false, opcodeAddress + 1, 0), new(false, resumeAddress, 0xEA)]
            : [new(false, opcodeAddress, 0x02), new(false, opcodeAddress + 1, 0)];
        Assert.Equal(expected, physical);
    }

    /// <summary>Performs the unchanged contiguous ConfigureTrapAdmissionCartridge sequence for RomTrapAdmission_uses_the_live_c64_map.</summary>
    /// <param name="usePins">The original usePins fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="config">The original config fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="memory">The original memory fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="kernal">The original kernal fixture or observation input, passed without conversion or mutation.</param>
    /// <remarks>2026-12-12: FR-MOS6510-OP-JAM-IMP02-001/ac-trap-admission. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private void ConfigureTrapAdmissionCartridge(bool usePins, byte config, C64MemoryMap memory, byte[] kernal)
    {
        if (usePins)
        {
            var pins = CartPortInterSystemBus.Create();
            memory.SetCartPortPinSource(pins.AttachEndpoint("Memory"));
            var cart = pins.AttachEndpoint("Expansion");
            cart.Pull(CartPortInterSystemBus.Game, (config & 16) != 0);
            cart.Pull(CartPortInterSystemBus.ExRom, (config & 8) != 0);
        }
        else
        {
            switch (config / 8)
            {
                case 1:
                    memory.AttachCartridge(new byte[0x2000], CartridgeMappingMode.Standard8K);
                    break;
                case 2:
                    memory.AttachCartridge(kernal, CartridgeMappingMode.Ultimax);
                    break;
                case 3:
                    memory.AttachCartridge(new byte[0x4000], CartridgeMappingMode.Standard16K);
                    break;
            }
        }
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
    /// Expected values are the exact c64memsc.c mem_rom_trap_allowed switch cases.
    /// </summary>
    private static void AssertAdmission(byte config, bool[] actual)
    {
        var allowed = ExpectedNativeAdmission(config);
        Assert.Equal(new[] { false, false, allowed, allowed, allowed }, actual);
    }

    /// <summary>
    /// 2026-11-26, FR-MOS6510-OP-JAM-IMP02-001 ac-trap-admission.
    /// Admission above $DFFF for the pinned source's twelve explicit configurations.
    /// </summary>
    private static bool ExpectedNativeAdmission(byte config) =>
        config is 2 or 3 or 6 or 7 or 10 or 11 or 14 or 15 or 26 or 27 or 30 or 31;
}
