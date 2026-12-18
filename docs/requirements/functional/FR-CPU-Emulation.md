# FR-CPU-Emulation: CPU Emulation Functional Requirements

Use `FR-MOS6510-` for MOS 6510 functional requirements, including
`FR-MOS6510-OP-<mnemonic>-<variant>-001` for individual opcode bytes.
Use `FR-MOS6502-`, `FR-MOS8502-`, and `FR-Z80-` for the corresponding
processor families.

See [MOS 6510 opcode functional requirements](FR-MOS6510-Opcodes.md)
for the requirements tied to individual opcode bytes.

## Document Information

| Field          | Value                          |
|----------------|--------------------------------|
| Subsystem      | CPU                            |
| Version        | 0.1.0-draft                    |
| Last Updated   | 2026-05-13 |

---

## FR-MOS6510-ISA-001: Full 6502/6510 Instruction Set Including Undocumented Opcodes

**ID:** FR-MOS6510-ISA-001
**Title:** Full 6502/6510 Instruction Set Including Undocumented Opcodes
**Priority:** P0 -- Critical
**Iteration:** 0

### Description

The CPU emulation shall implement the complete MOS 6502/6510 instruction set, including all 256 opcode entries. This encompasses the 151 official opcodes as well as all undocumented/illegal opcodes (LAX, SAX, DCP, ISC, SLO, RLA, SRE, RRA, ANC, ALR, ARR, SBX, LAS, SHA, SHX, SHY, TAS, NOP variants, JAM/KIL). Behavior of undocumented opcodes shall match the known behavior documented by the VICE team and confirmed by hardware testing.

### Acceptance Criteria

1. All 151 official 6502 opcodes execute with correct results for all addressing modes.
2. All undocumented opcodes produce results matching the Lorenz test suite (C64 Tester) pass criteria.
3. The BCD flag affects ADC/SBC results correctly when the decimal flag is set (6502 mode) and is a no-op on the 6510 in CMOS variants.
4. All addressing modes are implemented: Immediate, Zero Page, Zero Page X/Y, Absolute, Absolute X/Y, Indirect, (Indirect,X), (Indirect),Y, Relative, Implied, Accumulator.
5. JAM/KIL opcodes halt the CPU and raise a diagnostic event on `ICpu.Jammed`.

### Source References

- `native/vice/vice/doc/vice.texi`: emulator feature sections for C64/C128/SCPU64 CPU compatibility and monitor-visible execution behavior.

### Traceability

- **Interfaces:** `ICpu`, `IInstructionDecoder`
- **Test Suite:** `Cpu6502Tests`, `IllegalOpcodeTests`, `LorenzTestSuiteRunner`

---

## FR-MOS6510-TIMING-001: Cycle-Accurate Execution Timing

**ID:** FR-MOS6510-TIMING-001
**Title:** Cycle-Accurate Execution Timing
**Priority:** P0 -- Critical
**Iteration:** 0

### Description

Each instruction shall consume the exact number of clock cycles as the real MOS 6510, including the extra cycle for page-boundary crossings on indexed addressing modes, the extra cycle for taken branches, and the additional cycle for page-crossing branches. The CPU fetch, decode, and execute sub-cycles shall match VICE x64sc so other devices observe and react at sub-instruction granularity.

### Acceptance Criteria

1. Every opcode consumes exactly the documented cycle count (per the "MOS 6510 Unintended Opcodes" reference and 64doc.txt).
2. Page-boundary crossing adds exactly one cycle for absolute indexed reads (LDA abs,X / LDA abs,Y / LDA (zp),Y).
3. Page-boundary crossing on write instructions (STA abs,X) always takes the extra cycle regardless of whether a page boundary is actually crossed.
4. Taken branches add one cycle; taken branches crossing a page boundary add two cycles.
5. Each clock phase advances once and the fetch, decode, and execute state matches pinned VICE x64sc. In the stock little-endian x86-64 FETCH_OPCODE path, select the direct or mapped branch before the first BA check. If direct, latch the opcode and next two bytes from the current translated bank after the opcode grant. Retain the packet across the remaining fetch slots and BA holds without mapped reads. If mapped, sample each requested byte through the live mapping on its own granted clock. Use fetch_tab to determine whether the third clock is required.
6. The CIA/VIC-II timing interleave passes the VICE timing test suite.
7. `ac-c64-coordinator-reset-epoch`. Attaching, cold-resetting, or warm-resetting the native-cycle PAL C64 leaves the board and coordinator clocks at 6 and the PC at the pinned KERNAL reset vector $FCE2. The next coordinator tick advances both clocks to 7. This is the reset clock established in pinned `mainc64cpu.c:643`. Evidence is in `CoordinatorRealMachineIntegrationTests` and traces to `TR-CYCLE-001`.
8. `ac-c64-cartridge-packed-banks`. With a C64GS cartridge in the stock 8 KiB mapping, select the KERNAL packed window from $E000 to the exclusive limit $FFFD when HIRAM is set. ROML goes through the mapped handler when selected, and the native direct limit for $A000-$BFFF is zero when HIRAM is set. On the Ultimax board with the generic cartridge attached, select packed RAM at $0002-$07FC, ROML at $8000-$9FFC when the image supplies it, and the same ROMH bank at $A000-$BFFC and $E000-$FFFC. Outside the direct ranges use the mapped fetch path. Both retained cartridge fixtures issue only the two mapped reset-vector reads at source clock 6 and capture the first opcode packet from the translated bank. Pinned VICE source is `c64memsc.c:931`, `c64memlimit.c`, `c64meminit.c`, `cart/gs.c:125`, and `cart/c64-generic.c:123`.

### Source References

- `native/vice/vice/doc/vice.texi`: emulator feature sections for C64/C128/SCPU64 CPU compatibility and monitor-visible execution behavior.

### Traceability

- **Interfaces:** `ICpu`, `IClockedDevice`
- **Test Suite:** `CycleTimingTests`, `ViceTimingComparisonTests`

---

## FR-MOS6510-INTERRUPT-001: Interrupt Handling with Correct Timing

**ID:** FR-MOS6510-INTERRUPT-001
**Title:** Interrupt Handling with Correct Timing
**Priority:** P0 -- Critical
**Iteration:** 0

### Description

Match IRQ, NMI and BRK in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, including interrupt.h line transitions, mainc64cpu.c delay and bus holds, and 6510dtvcore.c DO_INTERRUPT and DO_IRQBRK.

### Acceptance Criteria

1. At an opcode boundary, sample the combined IRQ level or its retained request. A line assertion sets both and resets the delay count. The delay threshold is two, or three after a taken same-page branch. Count CPU clock increments whose source clock is at or after the assertion. After a stolen interval add one correction if the count is zero and the assertion precedes the resumed clock. SEI suppresses that correction. Admit a qualifying IRQ if I is clear or the previous opcode marked a clear-to-set I transition. A set-to-clear transition marker defers a qualifying IRQ. A release clears the level and gives the retained request an expiry of release clock plus three. Drop an expired request before boundary evaluation. If the level is clear, drop any unserved retained request after that evaluation. Acknowledgement clears the retained request and preserves the physical line.
2. Latch the first pending active-low NMI edge at its source clock, even when the line releases before sampling. At an opcode boundary give eligible NMI priority over IRQ regardless of I. Apply the two-count threshold, three after a taken same-page branch, and the one-opcode deferral when last opcode information is zero after BRK or hardware interrupt entry. Clear the latched request when acknowledged.
3. BRK reads its following byte, advances the return PC by two modulo 65536 and pushes its high byte, low byte and the old status with B and the unused bit set. Preserve the old interrupt-mask bit in the stack frame.
4. After the status push in IRQ or BRK, and before arbitrating the low vector read, use the NMI vector if an NMI is still pending and its source-clock stamp is at least two clocks old. Acknowledge that NMI once. Keep the selected vector through held reads and preserve the original IRQ or BRK stack frame.
5. Consume seven CPU access clocks for interrupt entry. IRQ and NMI start with two dummy reads at current PC and push PCH, PCL and status with B clear. BRK starts with two ordinary instruction reads and pushes its software frame. Then read the selected vector low and high and fetch at the resulting PC on the next available clock. Set I before the IRQ or BRK vector reads and after the NMI vector high clock. Holds defer reads without repeating transfers or stopping stack writes.
6. Combine independently asserted sources through the IRQ and NMI lines. On IRQ, retain the first assertion clock until the last source releases and record the release clock for the retained-pending interval. On NMI, a further source edge cannot replace an unacknowledged edge. A line pulse between two clock observations retains its source stamp.
7. Passes the Lorenz CIA interrupt timing tests.
8. `ac-r9-masked-wait-clock`. In the pinned PAL wait-loop program with I set at the starting boundary, the two whole loop iterations each take 13 clocks, including the BEQ fall-through dummy read. At closing gates 86, 99 and 112 the PC is $8009. With CIA1 Timer A stopped, the IRQ and retained-pending bits are clear and the delay counts are 80, 93 and 106. With Timer A one-shot enabled, both bits are set and the counts are 12, 25 and 38 on MOS6569 with MOS6526, and 13, 26 and 39 on MOS8565 with MOS6526A. Counting uses the native clock stamp even before the first assertion and does not create an IRQ request. Pinned `interrupt.c` reset and `mainc64cpu.c interrupt_delay`.

### Source References

- `native/vice/vice/src/interrupt.h:141`: IRQ and NMI combined sources, source clocks and pending state.
- `native/vice/vice/src/mainc64cpu.c:96`: delay counters and held reads. Lines 663 and 690 check boundary thresholds.
- `native/vice/vice/src/6510dtvcore.c:314`: vector selection. Line 354 runs hardware interrupt entry. Line 1738 handles JAM and IRQ-pending expiry.

### Traceability

- **Interfaces:** `ICpu`, `IInterruptLine`, `ICpuCycleStealTarget`
- **Tests:** `C64InterruptSourceClockTests`, `C64InterruptOpcodeContractTests`, `C64IrqBoundaryContractTests`, `C64R9ChainTimingTests`

---

## FR-MOS6510-PORT-001: 6510 I/O Port at Addresses $0000/$0001

**ID:** FR-MOS6510-PORT-001
**Title:** 6510 I/O Port at Addresses $0000/$0001
**Priority:** P0 -- Critical
**Iteration:** 0

### Description

The MOS 6510 processor's built-in I/O port at addresses $0000 (data direction register) and $0001 (data port) shall be emulated. This port controls the PLA memory banking configuration (LORAM, HIRAM, CHAREN bits), the cassette motor, and the cassette sense line. The data port shall exhibit the correct behavior with pull-up/pull-down resistors and the capacitive discharge timing that affects reads of floating input pins.

### Acceptance Criteria

1. Address $0000 is the Data Direction Register (DDR); bits set to 1 configure the corresponding $0001 bit as output.
2. Address $0001 bits 0-2 (LORAM, HIRAM, CHAREN) control PLA banking and are reflected immediately in the address space configuration.
3. On C64, the cassette motor output is active low from DDR-masked bit 5, !(DDR & DATA & 0x20), and the cassette write output is bit 3, (~DDR | DATA) & 0x08. Match pinned VICE's changed-effective-output detection for data and DDR writes, including input/output transitions and repeated writes. Do not exchange the motor and write bits.
4. Bit 4 reads the cassette switch sense (active low).
5. On the C64 board, reading $0001 with DDR bit 5 clear returns bit 5 clear; with DDR bit 5 set, its output readback follows pinned VICE's port data/DDR calculation. Bit 5 is the motor-control bit, not an unused pin. Exercise both data levels, both DDR directions, and direction changes; do not substitute SX-64 floating-pin behavior for C64 behavior.
6. Unused CPU-port pins reproduce the pinned VICE C64/SX-64 charge and decay behavior: bits 6 and 7 on both boards use a deadline of the current CPU clock plus 350000 cycles plus an inclusive random value from 0 through 70000; SX-64 bits 3, 4 and 5 use 1500000 plus an inclusive 0 through 300000. Writing a pin while configured as output, including a repeated identical data write, or changing it from output to input captures its data bit and sets its deadline. Other DDR transitions do not reset that deadline. Reads of $0001 clear active retained charge only when the deadline is strictly less than the current CPU clock, and substitute retained charge only for pins configured as input; reads of $0000 do not perform this discharge. Preserve native board selection, random-state consumption order, unsigned 64-bit clock arithmetic and reset behavior. Do not replace the executed behavior with a fixed 350-microsecond delay, an unused 8500 constant, or host-time expiration.
7. The `IMemoryMappedDevice` interface exposes the port to the address decoder.
8. `ac-floating-input-sequential-discharge`. On both PAL C64 variants, replay the pinned seed-1 high-port write sequence through the mapped CPU port on one board per variant. After release of input bits 6 and 7, the successive reads at 394529, 394530, 394531, 411930, 411931 and 411932 return $DF, $DF, $9F, $9F, $9F and $1F respectively. Each pin retains charge through its own deadline and clears on the first overdue data read. Reading the DDR or peeking the data does not clear charge, including on the overdue clock. Match the pinned deadlines and seeded draw state, including that no reads consume additional draws.
9. `ac-port-motor-stop-deadline`. On an attached C64 datasette in STOP, the active-low motor transition from the DDR-masked processor port starts the motor. Deasserting the source input at clock C keeps the motor enabled until the scheduled callback at C+32,000. Repeating an input level does not create an additional transition. Pinned VICE `datasette/datasette.c:729–767,1172–1205` and `FrCpu004AcceptanceTests.PortBit5_ControlsTheCassetteMotorOnChangedEffectiveOutput`.

### Source References

- `native/vice/vice/doc/vice.texi`: emulator feature sections for C64/C128/SCPU64 CPU compatibility and monitor-visible execution behavior.

### Traceability

- **Interfaces:** `ICpu`, `IMemoryMappedDevice`
- **Test Suite:** `IoPortTests`, `BankingConfigTests`, `CapacitiveDischargeTests`

---

## FR-CPU-005: 8502 2MHz Mode Support (C128)

**ID:** FR-CPU-005
**Title:** 8502 2MHz Mode Support for C128
**Priority:** P2 -- Enhancement
**Iteration:** 3

### Description

For C128 machine profile support, the CPU shall implement the MOS 8502 processor's ability to switch between 1MHz and 2MHz operation. In 2MHz mode, the VIC-II cannot access the bus, so the display shows a static pattern. The clock speed is controlled by bit 0 of the VIC-II register at $D030.

### Acceptance Criteria

1. Writing bit 0 of $D030 switches the CPU clock between 1MHz (0) and 2MHz (1).
2. In 2MHz mode, the CPU executes instructions at double speed (halved cycle duration).
3. In 2MHz mode, VIC-II DMA does not occur and the screen displays the characteristic "static" pattern.
4. I/O chip access (CIAs, SID, VIC-II registers) forces the clock back to 1MHz for the duration of the access.
5. The `IClockController` interface exposes the current clock rate and allows mode transitions.
6. CIA timers and SID continue to operate at their expected rates relative to the system clock.

### Source References

- `native/vice/vice/doc/vice.texi`: emulator feature sections for C64/C128/SCPU64 CPU compatibility and monitor-visible execution behavior.

### Traceability

- **Interfaces:** `ICpu`, `IClockController`
- **Test Suite:** `C128ClockModeTests`, `DualSpeedTimingTests`
