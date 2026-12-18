# FR-IO-CIA: CIA I/O Chip Functional Requirements

## Document Information

| Field          | Value                          |
|----------------|--------------------------------|
| Subsystem      | I/O (MOS 6526 CIA)             |
| Version        | 0.1.0-draft                    |
| Last Updated   | 2026-05-13 |

---

## FR-CIA-001: Timer A/B with Cascading

**ID:** FR-CIA-001
**Title:** CIA Timer A and Timer B with Cascade Mode
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

Each CIA chip has two 16-bit countdown timers (Timer A and Timer B). Timers can count system clock cycles or external events. Timer B can optionally cascade from Timer A (counting Timer A underflows). Timers can operate in one-shot or continuous mode and generate interrupts on underflow.

### Acceptance Criteria

1. Timer A counts down from its latch value each system clock cycle (when configured for system clock input).
2. Timer B can count system clock cycles or Timer A underflows (cascade mode, selected by bits 5-6 of CRB).
3. `ac-03`. When an update advances COUNT3 and the counter is zero, that same update records the underflow and reloads from the latch. The reload clears COUNT3.
4. One-shot mode (bit 3 of control register) stops the timer after a single underflow.
5. Continuous mode restarts the timer automatically after underflow.
6. `ac-06`. Latch writes leave the running counter unchanged outside an active LOAD gate. During LOAD a low-byte write also updates the counter low byte, and a high-byte write loads the complete latch. While stopped, a high-byte write loads the complete latch.
7. `ac-07`. A force-load write to CRA or CRB bit 4 schedules a counter reload from the latch through the pinned VICE timer pipeline: the first CIA clock advances LOAD1, and the second copies the latch to the counter. The strobe reads clear.
8. Timer underflow toggles the PB6 (Timer A) or PB7 (Timer B) output pin when configured.
9. The 1-cycle delay between timer reaching zero and the interrupt being asserted is modeled.
10. `ac-stopped-timer-b-force-load`. With Timer B stopped on either C64 CIA, writing CRB bit 4 leaves the counter unchanged through the first CIA clock after the write and loads the full latch on the second clock. CRB bit 4 reads clear, the timer stays stopped, and the force-load alone does not raise the timer interrupt flag. Verify on both MOS6526 and MOS6526A.
11. `ac-timer-a-count-source-pipeline`. On either C64 CIA revision, Timer A in stable CNT mode with no CNT step does not decrement on PHI2. A running timer switching CNT to PHI2 retains its counter for the first two CIA clocks and first decrements on the third. A steady PHI2 timer switching to CNT, with the counter above two and no reload pending, decrements on the first two CIA clocks and then holds. With START set, writing the high latch byte during stable CNT operation leaves the counter unchanged while no reload is active.
12. `ac-timer-output-pb6-pb7`. On MOS6526 and MOS6526A, CRA bit 1 gives Timer A control of PB6 and CRB bit 1 gives Timer B control of PB7, independent of DDRB and external input. PRB reads and port updates on PRB, DDRB, CRA or CRB writes use the timer-driven bit. With control bit 2 clear the bit is high on the underflow clock only. With bit 2 set the toggle latch is set high on a stored START transition from zero to one and inverts on each underflow. Clearing bit 1 restores ordinary Port B behavior.

13. `ac-timer-b-clock-and-cascade-pipeline`. Timer B advances its pipeline on every CIA clock. In PHI2 mode COUNT2 primes COUNT3. Switching from PHI2 to CNT drains the already primed counts and then holds. In either Timer A underflow mode of pinned VICE, an underflow queues STEP at its closing gate, primes Timer B COUNT3 one gate later, and decrements a positive Timer B counter on the following gate. With zero already in the counter, the STEP-derived COUNT3 triggers the reload on the priming gate. A force-load progresses even with no Timer A underflow.
14. `ac-timer-one-shot-underflow-window`. On either CIA timer, changing the one-shot control bit immediately before an underflow follows the pinned VICE ONESHOT0 and ONESHOT stages. Setting one-shot one gate before an underflow stops the timer at that underflow. Clearing a settled one-shot one gate before underflow still stops it. Clearing two gates before underflow lets the timer continue.
15. `ac-timer-latch-writes-during-load`. With the timer running, a low latch-byte write updates the current counter low byte during an active LOAD gate. A high latch-byte write during LOAD updates the entire current counter from the new latch. After LOAD clears, a running timer retains its current counter on either latch-byte write.

### Source References

- `native/vice/vice/doc/CIA-README.txt`: CIA timer/alarm behavior.
- Pinned VICE `src/core/ciatimer.c:145-150` progresses the force-load strobe from LOAD1 to LOAD independently of START. `src/core/ciatimer.h:324-334` copies the latch on LOAD and raises OUT only for an eligible zero counter.
- Pinned VICE `src/core/ciatimer.c:134-143` primes COUNT2 from START and PHI2IN and forwards COUNT2 to COUNT3. `src/core/ciatimer.h:321-334,392-400` decrements from the prior COUNT3 and defines when a high-byte write updates the counter.
- Pinned VICE `ciacore.c:250-283,745-782,1014-1017,1068-1071,1187-1210` stores the timer toggle latch, selects it or the underflow pulse, and overlays PB6 and PB7 on ordinary Port B levels.
- Pinned VICE `ciacore.c:1068-1084,1511-1516` selects the cascade source and updates Timer B before queuing STEP. `ciatimer.c:130-160` and `ciatimer.h:321-341,382-417` define the STEP, COUNT3, ONESHOT, and LOAD windows.
- `native/vice/vice/doc/vice.texi`: keyboard, joystick, IEC, and machine-feature behavior involving CIA ports.

### Traceability

- **Interfaces:** `ICia`, `ITimer`
- **Test Suite:** `CiaTimerTests`, `TimerCascadeTests`, `TimerOneShotTests`, `TimerLatchBehaviorTests`
- **Stopped Timer B regression:** `TEST-CIA-001` and `C64CiaTimerForceLoadTests.Stopped_timer_loads_on_second_clock` check both CIA slots and revisions for the Lorenz `loadth` force-load failure.
- **Timer A count-source regression:** `TEST-CIA-001` and `C64CiaTimerCountSourceTests.Timer_A_observes_the_pinned_count_source_windows` cover the `loadth` running-latch check, both `cnto2` transitions, and replay during the pending countdown.
- **Timer Port B regression:** `TEST-CIA-001` and `C64CiaTimerPortBTests.Timer_owns_the_port_b_pin_with_pinned_pulse_and_toggle_timing` cover both CIA revisions, both slots, and both output modes for the Lorenz PB6/PB7 cases.
- **Timer pipeline regression:** `TEST-CIA-001` and `C64CiaTimerPipelineTests` cover the cascade, one-shot, and LOAD windows on both CIA revisions. The cascade test also restores a pending STEP.

---

## FR-CIA-002: Time-of-Day (TOD) Clock

**ID:** FR-CIA-002
**Title:** Time-of-Day Clock
**Priority:** P1 -- Important
**Iteration:** 1

### Description

Each CIA counts BCD tenths, seconds, minutes, and 12-hour time with AM/PM. The configured machine power source drives the TOD divider independently of CRA bit 7. An alarm match can set the TOD interrupt source.

### Acceptance Criteria

1. TOD registers at offsets $08-$0B provide tenths, seconds, minutes, hours in BCD format.
2. `ac-02`. The board supplies power pulses at the configured frequency independently of CRA bit 7. The TOD advances one tenth on the fifth pulse when CRA bit 7 is set and on the sixth when clear. If the six-state divider passes the newly selected match state after a CRA write, it wraps before matching. On PAL C64C, pinned VICE leaves tenths at $05 after one pulse and advances to $06 only on the selected fifth or sixth pulse.
3. `ac-03`. Reset initializes live hours to $01 and stops TOD. A write to live hours stops the counter. A write to live tenths restarts it; the divider resets to zero on restart. Alarm-register writes and the read latch do not stop or restart the live clock.
4. Reading the hours register latches all TOD registers; they unfreeze when tenths is read.
5. A TOD alarm can be set by writing to the same registers with bit 7 of CRB set.
6. When the TOD matches the alarm value, the TOD interrupt bit is set in the ICR.
7. Hours register bit 7 indicates AM (0) or PM (1).
8. `ac-tod-pinned-hours-and-digit-carry`. TOD writes mask tenths to four bits, seconds and minutes to seven, and hours to bits 7 and 0 through 4. A live hours write with low bits $12 toggles bit 7, while an alarm hours write preserves bit 7. The clock toggles AM/PM on the 11-to-12 transition and preserves it on 12-to-1. Each decimal digit uses the pinned VICE equality-based carry, including invalid digits.
9. `ac-tod-alarm-on-changed-value`. An actual change to any TOD time or alarm byte and each tenth increment checks the four live bytes against the four alarm bytes and latches the TOD bit on equality. Rewriting the same value does not retrigger an acknowledged alarm, and completing a power pulse without a tenth update does not set a new TOD alarm flag.
10. `ac-c64-tod-alarm-source-slot`. On the source-ordered C64, the TOD power deadline names the CPU source clock. The closing gate at that number still holds the old TOD and IFR state. Dispatch the due TOD callback after that source-clock CPU access and before the next VIC-II closing gate. The callback uses the original deadline to advance the IFR pipeline. The next TOD deadline is based on the actual dispatch clock. During a VIC-II-held read, wait until the stolen-clock loop returns before dispatching due callbacks.

### Source References

- Pinned VICE `cc67418cba58e71d8e70fd353e9de47199ad2075`. `src/core/ciacore.c:236,651,854-912,1258-1274,1852-2023` and `src/c64/c64model.c:304-316`.
- Pinned VICE `c64/c64cpusc.c:47-51` dispatches before advancing the VIC-II closing clock. `mainc64cpu.c:97-129` dispatches normal and post-steal alarms. `core/ciacore.c:1905,2009-2020` distinguishes the dispatch clock from the original TOD deadline.
- `native/vice/vice/doc/CIA-README.txt`: CIA timer/alarm behavior.
- `native/vice/vice/doc/vice.texi`: keyboard, joystick, IEC, and machine-feature behavior involving CIA ports.

### Traceability

- **Interfaces:** `ICia`, `ITodClock`
- **Test Suite:** `CiaTodPinnedContractTests`, `CiaTodTests`, `CiaTimerInterruptTests`

---

## FR-CIA-003: Keyboard Matrix Scanning

**ID:** FR-CIA-003
**Title:** Keyboard Matrix Scanning via CIA1
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

CIA1 Port A and Port B are connected to the C64 keyboard matrix (8x8 matrix yielding 64 key positions). Port A selects the column (active-low output) and Port B reads the row (active-low input). Multiple keys can be detected simultaneously, including handling of ghosting and the RESTORE key (directly connected to NMI).

### Acceptance Criteria

1. Writing to CIA1 Port A ($DC00) selects which keyboard columns are driven low.
2. Reading CIA1 Port B ($DC01) returns the row state for the selected columns (0 = key pressed).
3. Multiple columns can be selected simultaneously for matrix scanning.
4. Key ghosting behavior matches hardware (pressing 3 keys in an L-shape can ghost a 4th).
5. The RESTORE key is not part of the matrix; it directly triggers NMI via CIA2.
6. The `IKeyboardMatrix` interface allows host-side key press/release events to set matrix state.

### Source References

- `native/vice/vice/doc/CIA-README.txt`: CIA timer/alarm behavior.
- `native/vice/vice/doc/vice.texi`: keyboard, joystick, IEC, and machine-feature behavior involving CIA ports.

### Traceability

- **Interfaces:** `ICia`, `IKeyboardMatrix`
- **Test Suite:** `KeyboardMatrixTests`, `KeyGhostingTests`, `RestoreKeyNmiTests`

---

## FR-CIA-004: Joystick Reading

**ID:** FR-CIA-004
**Title:** Joystick Port Reading via CIA1
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

Joystick port 2 shares CIA1 Port A with the keyboard columns, and joystick port 1 shares CIA1 Port B with the keyboard rows. The joystick signals (up, down, left, right, fire) override keyboard reads when active.

### Acceptance Criteria

1. Joystick port 2 is read from CIA1 Port A ($DC00) bits 0-4 (active low).
2. Joystick port 1 is read from CIA1 Port B ($DC01) bits 0-4 (active low).
3. Bit mapping: 0=Up, 1=Down, 2=Left, 3=Right, 4=Fire.
4. Joystick signals OR with keyboard matrix signals (both active-low, so a joystick direction can interfere with keyboard reading).
5. The `IJoystickPort` interface allows the host to set joystick state (direction + fire).
6. Simultaneous joystick and keyboard reading conflicts are handled as on real hardware.
7. `ac-cia1-joystick-grounds-opposite-matrix-port`. With both CIA1 ports configured as inputs, a digital joystick low propagates through a pressed key to the opposite CIA1 port. With row 0 and column 2 connected, either joystick 2 Up or joystick 1 Left yields PA=$FE and PB=$FB. Releasing the key yields $FE/$FF for joystick 2 Up or $FF/$FB for joystick 1 Left. A held key with both joysticks neutral leaves both input ports high.

### Source References

- `native/vice/vice/doc/CIA-README.txt`: CIA timer/alarm behavior.
- `native/vice/vice/doc/vice.texi`: keyboard, joystick, IEC, and machine-feature behavior involving CIA ports.

### Traceability

- **Interfaces:** `ICia`, `IJoystickPort`
- **Test Suite:** `JoystickReadTests`, `JoystickKeyboardConflictTests`
- **Regression evidence** uses `Cia1JoystickScanTests` under `TEST-CIA-001` and pinned `c64/c64cia1.c` for both read directions.

---

## FR-CIA-005: Serial Port Shift Register

**ID:** FR-CIA-005
**Title:** CIA Serial Port Shift Register
**Priority:** P1 -- Important
**Iteration:** 2

### Description

Each CIA has an 8-bit serial shift register that can transmit or receive data bit-by-bit, clocked by Timer A or an external clock. CIA2's serial port is used for the IEC serial bus connection to disk drives.

### Acceptance Criteria

1. In output mode, each Timer A underflow advances one CNT half-cycle. The SP pin emits one bit on each falling CNT edge, so a full bit period takes two Timer A underflows. In input mode, the register shifts on each rising external CNT edge.
2. Direction is controlled by bit 6 of CRA: 0 = input, 1 = output.
3. After 8 bits are shifted, the SDR interrupt bit is set in the ICR.
4. An SDR write arms or queues transmission only when CRA already selects output mode. The idle byte starts shifting on the first Timer A underflow eligible after VICE's SDR write delay.
5. In input mode, incoming bits are shifted in on rising external CNT edges.
6. The serial data appears on the SP pin and the clock on the CNT pin.

### Source References

- `native/vice/vice/src/core/ciacore.c`: `CIA_SDR` write, `ciacore_intsdr`, and `ciacore_set_cnt` for the pinned VICE serial behavior.
- `native/vice/vice/doc/CIA-README.txt`: CIA timer/alarm behavior.
- `native/vice/vice/doc/vice.texi`: keyboard, joystick, IEC, and machine-feature behavior involving CIA ports.

### Traceability

- **Interfaces:** `ICia`, `ISerialPort`
- **Test Suite:** `SerialShiftRegisterTests`, `SdrInterruptTests`

---

## FR-CIA-006: NMI Generation (CIA2)

**ID:** FR-CIA-006
**Title:** NMI Generation from CIA2
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

CIA2 generates Non-Maskable Interrupts (NMI) to the CPU. NMI sources include Timer A underflow, Timer B underflow, TOD alarm, serial port completion, and the FLAG pin (directly active-low edge from the IEC bus).

### Acceptance Criteria

1. CIA2 interrupt output is connected to the CPU NMI line.
2. Any enabled interrupt source in CIA2 ICR/IMR triggers an NMI.
3. The NMI is edge-triggered: it fires on the transition from no-interrupt to interrupt-pending.
4. Reading the CIA2 ICR ($DD0D) clears all interrupt flags and deasserts the NMI line.
5. The FLAG pin (directly from IEC ATN) can trigger NMI when enabled.
6. Multiple NMI sources can be pending simultaneously; reading ICR reveals which sources fired.

### Source References

- `native/vice/vice/doc/CIA-README.txt`: CIA timer/alarm behavior.
- `native/vice/vice/doc/vice.texi`: keyboard, joystick, IEC, and machine-feature behavior involving CIA ports.

### Traceability

- **Interfaces:** `ICia`, `IInterruptController`
- **Test Suite:** `Cia2NmiTests`, `NmiEdgeTests`, `FlagPinNmiTests`

---

## FR-CIA-007: IRQ Generation (CIA1)

**ID:** FR-CIA-007
**Title:** IRQ Generation from CIA1
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

CIA1 generates Interrupt Requests (IRQ) to the CPU. IRQ sources mirror those of CIA2 (timers, TOD, serial, FLAG) but are connected to the IRQ line instead of NMI.

### Acceptance Criteria

1. CIA1 interrupt output is connected to the CPU IRQ line.
2. Any enabled interrupt source in CIA1 ICR/IMR asserts IRQ.
3. IRQ is level-triggered: it remains asserted as long as any enabled source has its flag set.
4. Reading CIA1 ICR ($DC0D) clears all interrupt flags and deasserts the IRQ line (if no other sources remain).
5. The IRQ mask register ($DC0D write) selects which sources can generate IRQ (bit 7 = set/clear control).
6. Timer A, Timer B, TOD alarm, SDR complete, and FLAG are all independently maskable.
7. `ac-timer-b-cascade-irq-clock`. When Timer A queues a STEP that can underflow a zero Timer B counter, CIA1 schedules Timer B's underflow alarm at the next CIA clock. With only Timer B enabled in the interrupt mask and no preceding ICR read, ICR shows Timer B's source on the underflow clock. The master bit is visible on that clock on MOS6526A and one clock later on MOS6526, even if Timer A has stopped.
8. `ac-c64-cia-idle-ack-after-vicii-steal`. When the C64 VIC-II holds a CPU read across a CIA1 idle-alarm deadline, the idle callback waits until the stolen-clock loop returns. Preserve the raw ICR master bit and delayed acknowledgement if no other CIA access or event advances them. At the first resumed CPU clock, dispatch the overdue idle callback using its original deadline. The callback clears the old-CIA master bit when its acknowledgement becomes due, retains the already released IRQ line, and schedules the following idle callback 5,000 clocks after the original deadline.

### Source References

- `native/vice/vice/doc/CIA-README.txt`: CIA timer/alarm behavior.
- `native/vice/vice/doc/vice.texi`: keyboard, joystick, IEC, and machine-feature behavior involving CIA ports.
- Pinned VICE `mainc64cpu.c:112-127` drains due alarms after VIC-II returns. `viciisc/vicii-cycle.c:628-636` advances stolen clocks without dispatching them. `core/ciacore.c:381-392,2041-2064` defines old-CIA acknowledgement and the idle callback's original-clock rescheduling.

### Traceability

- **Interfaces:** `ICia`, `IInterruptController`
- **Test Suite:** `Cia1IrqTests`, `IrqMaskTests`, `IrqLevelTests`
- **Cascade IRQ regression:** `C64CiaCascadeInterruptTests.Icr_reports_the_pinned_cascade_underflow_clock` covers the original `cia1tab.s` ICR window on both revisions and the alarm with Timer A stopped. Pinned VICE `ciatimer.h:155-223,382-389` schedules the alarm for an armed STEP, and `ciacore.c:1541-1581` advances IFR on that alarm.
