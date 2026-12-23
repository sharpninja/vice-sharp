# MOS 6502 opcode unit-test requirements

## TEST-MOS6502-OP-LDA-ABS-001 MOS 6502 0xAD LDA ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDA-ABS-001

Verify FR-MOS6502-OP-LDA-ABS-001 from independent pinned VICE observations.

### Acceptance criteria

- `ac-mock-controls` Use independent fixtures for ac-bus, ac-state, ac-flags, ac-timing, ac-mapped-fetch, ac-direct-fetch, ac-register-result. Prove the assertions reject added, missing or reordered transfers, the wrong addressing or fetch leaf, and incorrect clock or register results.
- `ac-bound-source-cases` Bind the same applicable inputs and assertions to the shared Mos6502 code through the VIC-20 and 1541 entry points. Use the VIC-20 source contract for VIC-20 clock-gating, and the drive core clock contract for 1541. Keep both entry points and their separate board interactions observable. Observe a translated KERNAL capture and the mapped upper-limit fallback on both VIC-20 profiles. Probe sequential entry from BASIC through the mapped path.
- `ac-drive-transfer-clocks` Pinned VICE 6510core.c:3168 after drive/drivecpu.c:440. Read the low and high address bytes on CPU slots two and three, then load the mapped byte on slot four. Each slot is clock-before-read relative to instruction start plus one. The stock 1541 map supplies zero direct-fetch limits in drive/iec/memiec.c:136-174. Use the mapped instruction reads even for DOS ROM in that configuration.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDA-ABS-001`.

## TEST-MOS6502-OP-LDA-ABSX-001 MOS 6502 0xBD LDA ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDA-ABSX-001

Verify FR-MOS6502-OP-LDA-ABSX-001 from independent pinned VICE observations.

### Acceptance criteria

- `ac-mock-controls` Use independent fixtures for ac-bus, ac-state, ac-flags, ac-timing, ac-mapped-fetch, ac-direct-fetch, ac-register-result. Prove the assertions reject added, missing or reordered transfers, the wrong addressing or fetch leaf, and incorrect clock or register results.
- `ac-bound-source-cases` Bind the same applicable inputs and assertions to the shared Mos6502 code through the VIC-20 and 1541 entry points. Use the VIC-20 source contract for VIC-20 clock-gating, and the drive core clock contract for 1541. Keep both entry points and their separate board interactions observable. Observe a translated KERNAL capture and the mapped upper-limit fallback on both VIC-20 profiles. Probe sequential entry from BASIC through the mapped path.
- `ac-drive-transfer-clocks` Pinned VICE 6510core.c:3228 after drive/drivecpu.c:440. Read both address bytes on CPU slots two and three. Read the effective address at slot four on the same page, or read the provisional address at slot four and the corrected target at slot five on a carry. Each slot is clock-before-read relative to instruction start plus one. The stock 1541 map supplies zero direct-fetch limits in drive/iec/memiec.c:136-174. Use the mapped instruction reads even for DOS ROM in that configuration.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDA-ABSX-001`.

## TEST-MOS6502-OP-LDA-ABSY-001 MOS 6502 0xB9 LDA ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDA-ABSY-001

Verify FR-MOS6502-OP-LDA-ABSY-001 from independent pinned VICE observations.

### Acceptance criteria

- `ac-mock-controls` Use independent fixtures for ac-bus, ac-state, ac-flags, ac-timing, ac-mapped-fetch, ac-direct-fetch, ac-register-result. Prove the assertions reject added, missing or reordered transfers, the wrong addressing or fetch leaf, and incorrect clock or register results.
- `ac-bound-source-cases` Bind the same applicable inputs and assertions to the shared Mos6502 code through the VIC-20 and 1541 entry points. Use the VIC-20 source contract for VIC-20 clock-gating, and the drive core clock contract for 1541. Keep both entry points and their separate board interactions observable. Observe a translated KERNAL capture and the mapped upper-limit fallback on both VIC-20 profiles. Probe sequential entry from BASIC through the mapped path.
- `ac-drive-transfer-clocks` Pinned VICE 6510core.c:3212 after drive/drivecpu.c:440. Read both address bytes on CPU slots two and three. Read the effective address at slot four on the same page, or read the provisional address at slot four and the corrected target at slot five on a carry. Each slot is clock-before-read relative to instruction start plus one. The stock 1541 map supplies zero direct-fetch limits in drive/iec/memiec.c:136-174. Use the mapped instruction reads even for DOS ROM in that configuration.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDA-ABSY-001`.

## TEST-MOS6502-OP-LDA-IMM-001 MOS 6502 0xA9 LDA IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDA-IMM-001

Verify FR-MOS6502-OP-LDA-IMM-001 from independent pinned VICE observations.

### Acceptance criteria

- `ac-mock-controls` Use independent fixtures for ac-load, ac-flags, ac-pc, ac-mapped-fetch, ac-direct-fetch, ac-register-result. Prove the assertions reject added, missing or reordered transfers, the wrong addressing or fetch leaf, and incorrect clock or register results.
- `ac-bound-source-cases` Bind the same applicable inputs and assertions to the shared Mos6502 code through the VIC-20 and 1541 entry points. Use the VIC-20 source contract for VIC-20 clock-gating, and the drive core clock contract for 1541. Keep both entry points and their separate board interactions observable. Observe a translated KERNAL capture and the mapped upper-limit fallback on both VIC-20 profiles. Probe sequential entry from BASIC through the mapped path.
- `ac-drive-transfer-clocks` Pinned VICE 6510core.c:3152 after drive/drivecpu.c:440. Read the operand on the second mapped CPU slot and complete from the fetched byte without a body read. Each slot is clock-before-read relative to instruction start plus one. The stock 1541 map supplies zero direct-fetch limits in drive/iec/memiec.c:136-174. Use the mapped instruction reads even for DOS ROM in that configuration.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDA-IMM-001`.

## TEST-MOS6502-OP-LDA-INDX-001 MOS 6502 0xA1 LDA INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDA-INDX-001

Verify FR-MOS6502-OP-LDA-INDX-001 from independent pinned VICE observations.

### Acceptance criteria

- `ac-mock-controls` Use independent fixtures for ac-bus, ac-state, ac-flags, ac-timing, ac-mapped-fetch, ac-direct-fetch, ac-register-result. Prove the assertions reject added, missing or reordered transfers, the wrong addressing or fetch leaf, and incorrect clock or register results.
- `ac-bound-source-cases` Bind the same applicable inputs and assertions to the shared Mos6502 code through the VIC-20 and 1541 entry points. Use the VIC-20 source contract for VIC-20 clock-gating, and the drive core clock contract for 1541. Keep both entry points and their separate board interactions observable. Observe a translated KERNAL capture and the mapped upper-limit fallback on both VIC-20 profiles. Probe sequential entry from BASIC through the mapped path.
- `ac-drive-transfer-clocks` Pinned VICE 6510core.c:3120 after drive/drivecpu.c:440. After the two mapped fetch clocks, advance three clocks before the four body reads. At the sixth one-based CPU slot read the unindexed zero-page dummy, indexed pointer low, wrapped pointer high, and target in order. Advance one clock after the target read. Each slot is clock-before-read relative to instruction start plus one. The stock 1541 map supplies zero direct-fetch limits in drive/iec/memiec.c:136-174. Use the mapped instruction reads even for DOS ROM in that configuration.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDA-INDX-001`.

## TEST-MOS6502-OP-LDA-INDY-001 MOS 6502 0xB1 LDA INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDA-INDY-001

Verify FR-MOS6502-OP-LDA-INDY-001 from independent pinned VICE observations.

### Acceptance criteria

- `ac-mock-controls` Use independent fixtures for ac-bus, ac-state, ac-flags, ac-timing, ac-mapped-fetch, ac-direct-fetch, ac-register-result. Prove the assertions reject added, missing or reordered transfers, the wrong addressing or fetch leaf, and incorrect clock or register results.
- `ac-bound-source-cases` Bind the same applicable inputs and assertions to the shared Mos6502 code through the VIC-20 and 1541 entry points. Use the VIC-20 source contract for VIC-20 clock-gating, and the drive core clock contract for 1541. Keep both entry points and their separate board interactions observable. Observe a translated KERNAL capture and the mapped upper-limit fallback on both VIC-20 profiles. Probe sequential entry from BASIC through the mapped path.
- `ac-drive-transfer-clocks` Pinned VICE 6510core.c:3184 after drive/drivecpu.c:440. Read the pointer low then wrapped high at slot five. For same-page indexing read the target in that slot. For page crossing advance one clock, then dummy-read the provisional address and read the corrected target in order at slot six. Each slot is clock-before-read relative to instruction start plus one. The stock 1541 map supplies zero direct-fetch limits in drive/iec/memiec.c:136-174. Use the mapped instruction reads even for DOS ROM in that configuration.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDA-INDY-001`.

## TEST-MOS6502-OP-LDA-ZP-001 MOS 6502 0xA5 LDA ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDA-ZP-001

Verify FR-MOS6502-OP-LDA-ZP-001 from independent pinned VICE observations.

### Acceptance criteria

- `ac-mock-controls` Use independent fixtures for ac-bus, ac-state, ac-flags, ac-timing, ac-mapped-fetch, ac-direct-fetch, ac-register-result. Prove the assertions reject added, missing or reordered transfers, the wrong addressing or fetch leaf, and incorrect clock or register results.
- `ac-bound-source-cases` Bind the same applicable inputs and assertions to the shared Mos6502 code through the VIC-20 and 1541 entry points. Use the VIC-20 source contract for VIC-20 clock-gating, and the drive core clock contract for 1541. Keep both entry points and their separate board interactions observable. Observe a translated KERNAL capture and the mapped upper-limit fallback on both VIC-20 profiles. Probe sequential entry from BASIC through the mapped path.
- `ac-drive-transfer-clocks` Pinned VICE 6510core.c:3136 after drive/drivecpu.c:440. On the third CPU slot read the zero-page operand and load A before advancing the final clock. Each slot is clock-before-read relative to instruction start plus one. The stock 1541 map supplies zero direct-fetch limits in drive/iec/memiec.c:136-174. Use the mapped instruction reads even for DOS ROM in that configuration.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDA-ZP-001`.

## TEST-MOS6502-OP-LDA-ZPX-001 MOS 6502 0xB5 LDA ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDA-ZPX-001

Verify FR-MOS6502-OP-LDA-ZPX-001 from independent pinned VICE observations.

### Acceptance criteria

- `ac-mock-controls` Use independent fixtures for ac-bus, ac-state, ac-flags, ac-timing, ac-mapped-fetch, ac-direct-fetch, ac-register-result. Prove the assertions reject added, missing or reordered transfers, the wrong addressing or fetch leaf, and incorrect clock or register results.
- `ac-bound-source-cases` Bind the same applicable inputs and assertions to the shared Mos6502 code through the VIC-20 and 1541 entry points. Use the VIC-20 source contract for VIC-20 clock-gating, and the drive core clock contract for 1541. Keep both entry points and their separate board interactions observable. Observe a translated KERNAL capture and the mapped upper-limit fallback on both VIC-20 profiles. Probe sequential entry from BASIC through the mapped path.
- `ac-drive-transfer-clocks` Pinned VICE 6510core.c:3196 after drive/drivecpu.c:440. Read the unindexed zero-page dummy and then the wrapped indexed address, both at slot three. Keep both elapsed body clocks and retire after slot four. Each slot is clock-before-read relative to instruction start plus one. The stock 1541 map supplies zero direct-fetch limits in drive/iec/memiec.c:136-174. Use the mapped instruction reads even for DOS ROM in that configuration.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDA-ZPX-001`.

## TEST-MOS6502-OP-NOP-ABS0C-001 MOS6502 0x0C NOP ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ABS0C-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ABS0C-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ABS0C-001`.

## TEST-MOS6502-OP-NOP-ABSX1C-001 MOS6502 0x1C NOP ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ABSX1C-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ABSX1C-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ABSX1C-001`.

## TEST-MOS6502-OP-NOP-ABSX3C-001 MOS6502 0x3C NOP ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ABSX3C-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ABSX3C-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ABSX3C-001`.

## TEST-MOS6502-OP-NOP-ABSX5C-001 MOS6502 0x5C NOP ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ABSX5C-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ABSX5C-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ABSX5C-001`.

## TEST-MOS6502-OP-NOP-ABSX7C-001 MOS6502 0x7C NOP ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ABSX7C-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ABSX7C-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ABSX7C-001`.

## TEST-MOS6502-OP-NOP-ABSXDC-001 MOS6502 0xDC NOP ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ABSXDC-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ABSXDC-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ABSXDC-001`.

## TEST-MOS6502-OP-NOP-ABSXFC-001 MOS6502 0xFC NOP ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ABSXFC-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ABSXFC-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ABSXFC-001`.

## TEST-MOS6502-OP-NOP-IMM80-001 MOS6502 0x80 NOP IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMM80-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMM80-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMM80-001`.

## TEST-MOS6502-OP-NOP-IMM82-001 MOS6502 0x82 NOP IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMM82-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMM82-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMM82-001`.

## TEST-MOS6502-OP-NOP-IMM89-001 MOS6502 0x89 NOP IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMM89-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMM89-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMM89-001`.

## TEST-MOS6502-OP-NOP-IMMC2-001 MOS6502 0xC2 NOP IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMMC2-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMMC2-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMMC2-001`.

## TEST-MOS6502-OP-NOP-IMME2-001 MOS6502 0xE2 NOP IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMME2-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMME2-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMME2-001`.

## TEST-MOS6502-OP-NOP-IMP-001 MOS6502 0xEA NOP IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMP-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMP-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-body, ac-pc, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMP-001`.

## TEST-MOS6502-OP-NOP-IMP1A-001 MOS6502 0x1A NOP IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMP1A-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMP1A-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMP1A-001`.

## TEST-MOS6502-OP-NOP-IMP3A-001 MOS6502 0x3A NOP IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMP3A-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMP3A-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMP3A-001`.

## TEST-MOS6502-OP-NOP-IMP5A-001 MOS6502 0x5A NOP IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMP5A-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMP5A-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMP5A-001`.

## TEST-MOS6502-OP-NOP-IMP7A-001 MOS6502 0x7A NOP IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMP7A-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMP7A-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMP7A-001`.

## TEST-MOS6502-OP-NOP-IMPDA-001 MOS6502 0xDA NOP IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMPDA-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMPDA-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMPDA-001`.

## TEST-MOS6502-OP-NOP-IMPFA-001 MOS6502 0xFA NOP IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-IMPFA-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-IMPFA-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-IMPFA-001`.

## TEST-MOS6502-OP-NOP-ZP04-001 MOS6502 0x04 NOP ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ZP04-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ZP04-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ZP04-001`.

## TEST-MOS6502-OP-NOP-ZP44-001 MOS6502 0x44 NOP ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ZP44-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ZP44-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ZP44-001`.

## TEST-MOS6502-OP-NOP-ZP64-001 MOS6502 0x64 NOP ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ZP64-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ZP64-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ZP64-001`.

## TEST-MOS6502-OP-NOP-ZPX14-001 MOS6502 0x14 NOP ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ZPX14-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ZPX14-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ZPX14-001`.

## TEST-MOS6502-OP-NOP-ZPX34-001 MOS6502 0x34 NOP ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ZPX34-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ZPX34-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ZPX34-001`.

## TEST-MOS6502-OP-NOP-ZPX54-001 MOS6502 0x54 NOP ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ZPX54-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ZPX54-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ZPX54-001`.

## TEST-MOS6502-OP-NOP-ZPX74-001 MOS6502 0x74 NOP ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ZPX74-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ZPX74-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ZPX74-001`.

## TEST-MOS6502-OP-NOP-ZPXD4-001 MOS6502 0xD4 NOP ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ZPXD4-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ZPXD4-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ZPXD4-001`.

## TEST-MOS6502-OP-NOP-ZPXF4-001 MOS6502 0xF4 NOP ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-NOP-ZPXF4-001

Validate pinned VICE behavior for FR-MOS6502-OP-NOP-ZPXF4-001 through the VIC-20 and 1541 entry points.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-vic20-nop-body, ac-1541-nop-body reject wrong clock, transfer count, address, operation, or retired register state.
- `ac-shared-binding` Bind the same fixtures to shared production MOS6502 through VIC-20 PAL, NTSC and 1541. Check the mapped physical bus, dummy callback selection, the translated KERNAL packet where applicable, the end of the final clock, and the committed registers.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-NOP-ZPXF4-001`.

## TEST-MOS6502-OP-LAS-ABSY-001 MOS6502 0xBB LAS ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-LAS-ABSY-001

Validate FR-MOS6502-OP-LAS-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LAS-ABSY-001`.

## TEST-MOS6502-OP-LAX-ABS-001 MOS6502 0xAF LAX ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-LAX-ABS-001

Validate FR-MOS6502-OP-LAX-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LAX-ABS-001`.

## TEST-MOS6502-OP-LAX-ABSY-001 MOS6502 0xBF LAX ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-LAX-ABSY-001

Validate FR-MOS6502-OP-LAX-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LAX-ABSY-001`.

## TEST-MOS6502-OP-LAX-INDX-001 MOS6502 0xA3 LAX INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-LAX-INDX-001

Validate FR-MOS6502-OP-LAX-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LAX-INDX-001`.

## TEST-MOS6502-OP-LAX-INDY-001 MOS6502 0xB3 LAX INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-LAX-INDY-001

Validate FR-MOS6502-OP-LAX-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LAX-INDY-001`.

## TEST-MOS6502-OP-LAX-ZP-001 MOS6502 0xA7 LAX ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-LAX-ZP-001

Validate FR-MOS6502-OP-LAX-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LAX-ZP-001`.

## TEST-MOS6502-OP-LAX-ZPY-001 MOS6502 0xB7 LAX ZPY source-leaf unit tests

**ID:** TEST-MOS6502-OP-LAX-ZPY-001

Validate FR-MOS6502-OP-LAX-ZPY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LAX-ZPY-001`.

## TEST-MOS6502-OP-LDX-ABS-001 MOS6502 0xAE LDX ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDX-ABS-001

Validate FR-MOS6502-OP-LDX-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDX-ABS-001`.

## TEST-MOS6502-OP-LDX-ABSY-001 MOS6502 0xBE LDX ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDX-ABSY-001

Validate FR-MOS6502-OP-LDX-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDX-ABSY-001`.

## TEST-MOS6502-OP-LDX-IMM-001 MOS6502 0xA2 LDX IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDX-IMM-001

Validate FR-MOS6502-OP-LDX-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-load, ac-flags, ac-pc, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDX-IMM-001`.

## TEST-MOS6502-OP-LDX-ZP-001 MOS6502 0xA6 LDX ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDX-ZP-001

Validate FR-MOS6502-OP-LDX-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDX-ZP-001`.

## TEST-MOS6502-OP-LDX-ZPY-001 MOS6502 0xB6 LDX ZPY source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDX-ZPY-001

Validate FR-MOS6502-OP-LDX-ZPY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDX-ZPY-001`.

## TEST-MOS6502-OP-LDY-ABS-001 MOS6502 0xAC LDY ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDY-ABS-001

Validate FR-MOS6502-OP-LDY-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDY-ABS-001`.

## TEST-MOS6502-OP-LDY-ABSX-001 MOS6502 0xBC LDY ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDY-ABSX-001

Validate FR-MOS6502-OP-LDY-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDY-ABSX-001`.

## TEST-MOS6502-OP-LDY-IMM-001 MOS6502 0xA0 LDY IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDY-IMM-001

Validate FR-MOS6502-OP-LDY-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-load, ac-flags, ac-pc, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDY-IMM-001`.

## TEST-MOS6502-OP-LDY-ZP-001 MOS6502 0xA4 LDY ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDY-ZP-001

Validate FR-MOS6502-OP-LDY-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDY-ZP-001`.

## TEST-MOS6502-OP-LDY-ZPX-001 MOS6502 0xB4 LDY ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-LDY-ZPX-001

Validate FR-MOS6502-OP-LDY-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LDY-ZPX-001`.

## TEST-MOS6502-OP-AND-ABS-001 MOS6502 0x2D AND ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-AND-ABS-001

Validate FR-MOS6502-OP-AND-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-AND-ABS-001`.

## TEST-MOS6502-OP-AND-ABSX-001 MOS6502 0x3D AND ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-AND-ABSX-001

Validate FR-MOS6502-OP-AND-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-AND-ABSX-001`.

## TEST-MOS6502-OP-AND-ABSY-001 MOS6502 0x39 AND ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-AND-ABSY-001

Validate FR-MOS6502-OP-AND-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-AND-ABSY-001`.

## TEST-MOS6502-OP-AND-IMM-001 MOS6502 0x29 AND IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-AND-IMM-001

Validate FR-MOS6502-OP-AND-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-AND-IMM-001`.

## TEST-MOS6502-OP-AND-INDX-001 MOS6502 0x21 AND INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-AND-INDX-001

Validate FR-MOS6502-OP-AND-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-AND-INDX-001`.

## TEST-MOS6502-OP-AND-INDY-001 MOS6502 0x31 AND INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-AND-INDY-001

Validate FR-MOS6502-OP-AND-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-AND-INDY-001`.

## TEST-MOS6502-OP-AND-ZP-001 MOS6502 0x25 AND ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-AND-ZP-001

Validate FR-MOS6502-OP-AND-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-AND-ZP-001`.

## TEST-MOS6502-OP-AND-ZPX-001 MOS6502 0x35 AND ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-AND-ZPX-001

Validate FR-MOS6502-OP-AND-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-AND-ZPX-001`.

## TEST-MOS6502-OP-BIT-ABS-001 MOS6502 0x2C BIT ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-BIT-ABS-001

Validate FR-MOS6502-OP-BIT-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BIT-ABS-001`.

## TEST-MOS6502-OP-BIT-ZP-001 MOS6502 0x24 BIT ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-BIT-ZP-001

Validate FR-MOS6502-OP-BIT-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BIT-ZP-001`.

## TEST-MOS6502-OP-CMP-ABS-001 MOS6502 0xCD CMP ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-CMP-ABS-001

Validate FR-MOS6502-OP-CMP-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CMP-ABS-001`.

## TEST-MOS6502-OP-CMP-ABSX-001 MOS6502 0xDD CMP ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-CMP-ABSX-001

Validate FR-MOS6502-OP-CMP-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CMP-ABSX-001`.

## TEST-MOS6502-OP-CMP-ABSY-001 MOS6502 0xD9 CMP ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-CMP-ABSY-001

Validate FR-MOS6502-OP-CMP-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CMP-ABSY-001`.

## TEST-MOS6502-OP-CMP-IMM-001 MOS6502 0xC9 CMP IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-CMP-IMM-001

Validate FR-MOS6502-OP-CMP-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CMP-IMM-001`.

## TEST-MOS6502-OP-CMP-INDX-001 MOS6502 0xC1 CMP INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-CMP-INDX-001

Validate FR-MOS6502-OP-CMP-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CMP-INDX-001`.

## TEST-MOS6502-OP-CMP-INDY-001 MOS6502 0xD1 CMP INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-CMP-INDY-001

Validate FR-MOS6502-OP-CMP-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CMP-INDY-001`.

## TEST-MOS6502-OP-CMP-ZP-001 MOS6502 0xC5 CMP ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-CMP-ZP-001

Validate FR-MOS6502-OP-CMP-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CMP-ZP-001`.

## TEST-MOS6502-OP-CMP-ZPX-001 MOS6502 0xD5 CMP ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-CMP-ZPX-001

Validate FR-MOS6502-OP-CMP-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CMP-ZPX-001`.

## TEST-MOS6502-OP-CPX-ABS-001 MOS6502 0xEC CPX ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-CPX-ABS-001

Validate FR-MOS6502-OP-CPX-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CPX-ABS-001`.

## TEST-MOS6502-OP-CPX-IMM-001 MOS6502 0xE0 CPX IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-CPX-IMM-001

Validate FR-MOS6502-OP-CPX-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CPX-IMM-001`.

## TEST-MOS6502-OP-CPX-ZP-001 MOS6502 0xE4 CPX ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-CPX-ZP-001

Validate FR-MOS6502-OP-CPX-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CPX-ZP-001`.

## TEST-MOS6502-OP-CPY-ABS-001 MOS6502 0xCC CPY ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-CPY-ABS-001

Validate FR-MOS6502-OP-CPY-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CPY-ABS-001`.

## TEST-MOS6502-OP-CPY-IMM-001 MOS6502 0xC0 CPY IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-CPY-IMM-001

Validate FR-MOS6502-OP-CPY-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CPY-IMM-001`.

## TEST-MOS6502-OP-CPY-ZP-001 MOS6502 0xC4 CPY ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-CPY-ZP-001

Validate FR-MOS6502-OP-CPY-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CPY-ZP-001`.

## TEST-MOS6502-OP-EOR-ABS-001 MOS6502 0x4D EOR ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-EOR-ABS-001

Validate FR-MOS6502-OP-EOR-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-EOR-ABS-001`.

## TEST-MOS6502-OP-EOR-ABSX-001 MOS6502 0x5D EOR ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-EOR-ABSX-001

Validate FR-MOS6502-OP-EOR-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-EOR-ABSX-001`.

## TEST-MOS6502-OP-EOR-ABSY-001 MOS6502 0x59 EOR ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-EOR-ABSY-001

Validate FR-MOS6502-OP-EOR-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-EOR-ABSY-001`.

## TEST-MOS6502-OP-EOR-IMM-001 MOS6502 0x49 EOR IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-EOR-IMM-001

Validate FR-MOS6502-OP-EOR-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-EOR-IMM-001`.

## TEST-MOS6502-OP-EOR-INDX-001 MOS6502 0x41 EOR INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-EOR-INDX-001

Validate FR-MOS6502-OP-EOR-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-EOR-INDX-001`.

## TEST-MOS6502-OP-EOR-INDY-001 MOS6502 0x51 EOR INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-EOR-INDY-001

Validate FR-MOS6502-OP-EOR-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-EOR-INDY-001`.

## TEST-MOS6502-OP-EOR-ZP-001 MOS6502 0x45 EOR ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-EOR-ZP-001

Validate FR-MOS6502-OP-EOR-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-EOR-ZP-001`.

## TEST-MOS6502-OP-EOR-ZPX-001 MOS6502 0x55 EOR ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-EOR-ZPX-001

Validate FR-MOS6502-OP-EOR-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-EOR-ZPX-001`.

## TEST-MOS6502-OP-ORA-ABS-001 MOS6502 0x0D ORA ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-ORA-ABS-001

Validate FR-MOS6502-OP-ORA-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ORA-ABS-001`.

## TEST-MOS6502-OP-ORA-ABSX-001 MOS6502 0x1D ORA ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ORA-ABSX-001

Validate FR-MOS6502-OP-ORA-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ORA-ABSX-001`.

## TEST-MOS6502-OP-ORA-ABSY-001 MOS6502 0x19 ORA ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-ORA-ABSY-001

Validate FR-MOS6502-OP-ORA-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ORA-ABSY-001`.

## TEST-MOS6502-OP-ORA-IMM-001 MOS6502 0x09 ORA IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-ORA-IMM-001

Validate FR-MOS6502-OP-ORA-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ORA-IMM-001`.

## TEST-MOS6502-OP-ORA-INDX-001 MOS6502 0x01 ORA INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ORA-INDX-001

Validate FR-MOS6502-OP-ORA-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ORA-INDX-001`.

## TEST-MOS6502-OP-ORA-INDY-001 MOS6502 0x11 ORA INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-ORA-INDY-001

Validate FR-MOS6502-OP-ORA-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ORA-INDY-001`.

## TEST-MOS6502-OP-ORA-ZP-001 MOS6502 0x05 ORA ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-ORA-ZP-001

Validate FR-MOS6502-OP-ORA-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ORA-ZP-001`.

## TEST-MOS6502-OP-ORA-ZPX-001 MOS6502 0x15 ORA ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ORA-ZPX-001

Validate FR-MOS6502-OP-ORA-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-state, ac-flags, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ORA-ZPX-001`.

## TEST-MOS6502-OP-ADC-ABS-001 MOS6502 0x6D ADC ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-ADC-ABS-001

Validate FR-MOS6502-OP-ADC-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ADC-ABS-001`.

## TEST-MOS6502-OP-ADC-ABSX-001 MOS6502 0x7D ADC ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ADC-ABSX-001

Validate FR-MOS6502-OP-ADC-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ADC-ABSX-001`.

## TEST-MOS6502-OP-ADC-ABSY-001 MOS6502 0x79 ADC ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-ADC-ABSY-001

Validate FR-MOS6502-OP-ADC-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ADC-ABSY-001`.

## TEST-MOS6502-OP-ADC-IMM-001 MOS6502 0x69 ADC IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-ADC-IMM-001

Validate FR-MOS6502-OP-ADC-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ADC-IMM-001`.

## TEST-MOS6502-OP-ADC-INDX-001 MOS6502 0x61 ADC INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ADC-INDX-001

Validate FR-MOS6502-OP-ADC-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ADC-INDX-001`.

## TEST-MOS6502-OP-ADC-INDY-001 MOS6502 0x71 ADC INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-ADC-INDY-001

Validate FR-MOS6502-OP-ADC-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ADC-INDY-001`.

## TEST-MOS6502-OP-ADC-ZP-001 MOS6502 0x65 ADC ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-ADC-ZP-001

Validate FR-MOS6502-OP-ADC-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ADC-ZP-001`.

## TEST-MOS6502-OP-ADC-ZPX-001 MOS6502 0x75 ADC ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ADC-ZPX-001

Validate FR-MOS6502-OP-ADC-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ADC-ZPX-001`.

## TEST-MOS6502-OP-ARR-IMM-001 MOS6502 0x6B ARR IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-ARR-IMM-001

Validate FR-MOS6502-OP-ARR-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-binary, ac-decimal, ac-preservation, ac-bus, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ARR-IMM-001`.

## TEST-MOS6502-OP-SBC-ABS-001 MOS6502 0xED SBC ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBC-ABS-001

Validate FR-MOS6502-OP-SBC-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBC-ABS-001`.

## TEST-MOS6502-OP-SBC-ABSX-001 MOS6502 0xFD SBC ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBC-ABSX-001

Validate FR-MOS6502-OP-SBC-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBC-ABSX-001`.

## TEST-MOS6502-OP-SBC-ABSY-001 MOS6502 0xF9 SBC ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBC-ABSY-001

Validate FR-MOS6502-OP-SBC-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBC-ABSY-001`.

## TEST-MOS6502-OP-SBC-IMM-001 MOS6502 0xE9 SBC IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBC-IMM-001

Validate FR-MOS6502-OP-SBC-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBC-IMM-001`.

## TEST-MOS6502-OP-SBC-IMMEB-001 MOS6502 0xEB USBC IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBC-IMMEB-001

Validate FR-MOS6502-OP-SBC-IMMEB-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBC-IMMEB-001`.

## TEST-MOS6502-OP-SBC-INDX-001 MOS6502 0xE1 SBC INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBC-INDX-001

Validate FR-MOS6502-OP-SBC-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBC-INDX-001`.

## TEST-MOS6502-OP-SBC-INDY-001 MOS6502 0xF1 SBC INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBC-INDY-001

Validate FR-MOS6502-OP-SBC-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBC-INDY-001`.

## TEST-MOS6502-OP-SBC-ZP-001 MOS6502 0xE5 SBC ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBC-ZP-001

Validate FR-MOS6502-OP-SBC-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBC-ZP-001`.

## TEST-MOS6502-OP-SBC-ZPX-001 MOS6502 0xF5 SBC ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBC-ZPX-001

Validate FR-MOS6502-OP-SBC-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-binary, ac-decimal, ac-preservation, ac-timing, ac-shared-fetch-path, ac-arithmetic-leaves, ac-register-clock-order, ac-drive-read-clocks reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBC-ZPX-001`.

## TEST-MOS6502-OP-CLC-IMP-001 MOS6502 0x18 CLC IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-CLC-IMP-001

Validate FR-MOS6502-OP-CLC-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-flag, ac-pc, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CLC-IMP-001`.

## TEST-MOS6502-OP-CLD-IMP-001 MOS6502 0xD8 CLD IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-CLD-IMP-001

Validate FR-MOS6502-OP-CLD-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-flag, ac-pc, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CLD-IMP-001`.

## TEST-MOS6502-OP-CLI-IMP-001 MOS6502 0x58 CLI IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-CLI-IMP-001

Validate FR-MOS6502-OP-CLI-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-irq-state, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-irq-admission reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CLI-IMP-001`.

## TEST-MOS6502-OP-CLV-IMP-001 MOS6502 0xB8 CLV IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-CLV-IMP-001

Validate FR-MOS6502-OP-CLV-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-flag, ac-pc, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-CLV-IMP-001`.

## TEST-MOS6502-OP-DEX-IMP-001 MOS6502 0xCA DEX IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-DEX-IMP-001

Validate FR-MOS6502-OP-DEX-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DEX-IMP-001`.

## TEST-MOS6502-OP-DEY-IMP-001 MOS6502 0x88 DEY IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-DEY-IMP-001

Validate FR-MOS6502-OP-DEY-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DEY-IMP-001`.

## TEST-MOS6502-OP-INX-IMP-001 MOS6502 0xE8 INX IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-INX-IMP-001

Validate FR-MOS6502-OP-INX-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-INX-IMP-001`.

## TEST-MOS6502-OP-INY-IMP-001 MOS6502 0xC8 INY IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-INY-IMP-001

Validate FR-MOS6502-OP-INY-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-INY-IMP-001`.

## TEST-MOS6502-OP-SEC-IMP-001 MOS6502 0x38 SEC IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-SEC-IMP-001

Validate FR-MOS6502-OP-SEC-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-flag, ac-pc, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SEC-IMP-001`.

## TEST-MOS6502-OP-SED-IMP-001 MOS6502 0xF8 SED IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-SED-IMP-001

Validate FR-MOS6502-OP-SED-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-flag, ac-pc, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SED-IMP-001`.

## TEST-MOS6502-OP-SEI-IMP-001 MOS6502 0x78 SEI IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-SEI-IMP-001

Validate FR-MOS6502-OP-SEI-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-irq-state, ac-timing, ac-shared-fetch-path, ac-register-clock-order, ac-irq-admission reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SEI-IMP-001`.

## TEST-MOS6502-OP-TAX-IMP-001 MOS6502 0xAA TAX IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-TAX-IMP-001

Validate FR-MOS6502-OP-TAX-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-TAX-IMP-001`.

## TEST-MOS6502-OP-TAY-IMP-001 MOS6502 0xA8 TAY IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-TAY-IMP-001

Validate FR-MOS6502-OP-TAY-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-TAY-IMP-001`.

## TEST-MOS6502-OP-TSX-IMP-001 MOS6502 0xBA TSX IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-TSX-IMP-001

Validate FR-MOS6502-OP-TSX-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-TSX-IMP-001`.

## TEST-MOS6502-OP-TXA-IMP-001 MOS6502 0x8A TXA IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-TXA-IMP-001

Validate FR-MOS6502-OP-TXA-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-TXA-IMP-001`.

## TEST-MOS6502-OP-TXS-IMP-001 MOS6502 0x9A TXS IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-TXS-IMP-001

Validate FR-MOS6502-OP-TXS-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-TXS-IMP-001`.

## TEST-MOS6502-OP-TYA-IMP-001 MOS6502 0x98 TYA IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-TYA-IMP-001

Validate FR-MOS6502-OP-TYA-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-result, ac-status, ac-completion, ac-shared-fetch-path, ac-register-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, closing clock register values and the retired state. Where applicable compare IRQ boundary admission or drive SO-edge handling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-TYA-IMP-001`.

## TEST-MOS6502-OP-SAX-ABS-001 MOS6502 0x8F SAX ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-SAX-ABS-001

Validate FR-MOS6502-OP-SAX-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SAX-ABS-001`.

## TEST-MOS6502-OP-SAX-INDX-001 MOS6502 0x83 SAX INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SAX-INDX-001

Validate FR-MOS6502-OP-SAX-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SAX-INDX-001`.

## TEST-MOS6502-OP-SAX-ZP-001 MOS6502 0x87 SAX ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-SAX-ZP-001

Validate FR-MOS6502-OP-SAX-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SAX-ZP-001`.

## TEST-MOS6502-OP-SAX-ZPY-001 MOS6502 0x97 SAX ZPY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SAX-ZPY-001

Validate FR-MOS6502-OP-SAX-ZPY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SAX-ZPY-001`.

## TEST-MOS6502-OP-SHA-ABSY-001 MOS6502 0x9F SHA ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SHA-ABSY-001

Validate FR-MOS6502-OP-SHA-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-index-bus, ac-write-leaves, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order, ac-masked-store-carry reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SHA-ABSY-001`.

## TEST-MOS6502-OP-SHA-INDY-001 MOS6502 0x93 SHA INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SHA-INDY-001

Validate FR-MOS6502-OP-SHA-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-index-bus, ac-write-leaves, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order, ac-masked-store-carry reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SHA-INDY-001`.

## TEST-MOS6502-OP-SHS-ABSY-001 MOS6502 0x9B SHS ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SHS-ABSY-001

Validate FR-MOS6502-OP-SHS-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-index-bus, ac-write-leaves, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order, ac-masked-store-carry reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SHS-ABSY-001`.

## TEST-MOS6502-OP-SHX-ABSY-001 MOS6502 0x9E SHX ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SHX-ABSY-001

Validate FR-MOS6502-OP-SHX-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-index-bus, ac-write-leaves, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order, ac-masked-store-carry reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SHX-ABSY-001`.

## TEST-MOS6502-OP-SHY-ABSX-001 MOS6502 0x9C SHY ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SHY-ABSX-001

Validate FR-MOS6502-OP-SHY-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-index-bus, ac-write-leaves, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order, ac-masked-store-carry reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SHY-ABSX-001`.

## TEST-MOS6502-OP-STA-ABS-001 MOS6502 0x8D STA ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-STA-ABS-001

Validate FR-MOS6502-OP-STA-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STA-ABS-001`.

## TEST-MOS6502-OP-STA-ABSX-001 MOS6502 0x9D STA ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-STA-ABSX-001

Validate FR-MOS6502-OP-STA-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STA-ABSX-001`.

## TEST-MOS6502-OP-STA-ABSY-001 MOS6502 0x99 STA ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-STA-ABSY-001

Validate FR-MOS6502-OP-STA-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STA-ABSY-001`.

## TEST-MOS6502-OP-STA-INDX-001 MOS6502 0x81 STA INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-STA-INDX-001

Validate FR-MOS6502-OP-STA-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STA-INDX-001`.

## TEST-MOS6502-OP-STA-INDY-001 MOS6502 0x91 STA INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-STA-INDY-001

Validate FR-MOS6502-OP-STA-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STA-INDY-001`.

## TEST-MOS6502-OP-STA-ZP-001 MOS6502 0x85 STA ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-STA-ZP-001

Validate FR-MOS6502-OP-STA-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STA-ZP-001`.

## TEST-MOS6502-OP-STA-ZPX-001 MOS6502 0x95 STA ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-STA-ZPX-001

Validate FR-MOS6502-OP-STA-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STA-ZPX-001`.

## TEST-MOS6502-OP-STX-ABS-001 MOS6502 0x8E STX ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-STX-ABS-001

Validate FR-MOS6502-OP-STX-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STX-ABS-001`.

## TEST-MOS6502-OP-STX-ZP-001 MOS6502 0x86 STX ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-STX-ZP-001

Validate FR-MOS6502-OP-STX-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STX-ZP-001`.

## TEST-MOS6502-OP-STX-ZPY-001 MOS6502 0x96 STX ZPY source-leaf unit tests

**ID:** TEST-MOS6502-OP-STX-ZPY-001

Validate FR-MOS6502-OP-STX-ZPY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STX-ZPY-001`.

## TEST-MOS6502-OP-STY-ABS-001 MOS6502 0x8C STY ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-STY-ABS-001

Validate FR-MOS6502-OP-STY-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STY-ABS-001`.

## TEST-MOS6502-OP-STY-ZP-001 MOS6502 0x84 STY ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-STY-ZP-001

Validate FR-MOS6502-OP-STY-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STY-ZP-001`.

## TEST-MOS6502-OP-STY-ZPX-001 MOS6502 0x94 STY ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-STY-ZPX-001

Validate FR-MOS6502-OP-STY-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-store, ac-timing, ac-shared-fetch-path, ac-store-address-and-value, ac-store-clock-order reject a wrong bus callback, clock, dropped transfer, or incorrect register update.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, ordered pointer and dummy callbacks, the write address, its byte and clock, PC publication, and the retired state.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-STY-ZPX-001`.

## TEST-MOS6502-OP-BCC-REL-001 MOS6502 0x90 BCC REL source-leaf unit tests

**ID:** TEST-MOS6502-OP-BCC-REL-001

Validate FR-MOS6502-OP-BCC-REL-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-not-taken, ac-taken-same-page, ac-taken-cross-page, ac-preservation, ac-shared-fetch-path, ac-branch-closing-clocks, ac-relative-boundaries, ac-irq-delay-boundary reject a wrong bus callback or clock, omitted or extra dummy read, early PC change, incorrect delay or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, opcode/displacement fetches, both dummy addresses and PC publication, the interrupt delay marker, and the 1541 SO sampling inputs.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BCC-REL-001`.

## TEST-MOS6502-OP-BCS-REL-001 MOS6502 0xB0 BCS REL source-leaf unit tests

**ID:** TEST-MOS6502-OP-BCS-REL-001

Validate FR-MOS6502-OP-BCS-REL-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-not-taken, ac-taken-same-page, ac-taken-cross-page, ac-preservation, ac-shared-fetch-path, ac-branch-closing-clocks, ac-relative-boundaries, ac-irq-delay-boundary reject a wrong bus callback or clock, omitted or extra dummy read, early PC change, incorrect delay or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, opcode/displacement fetches, both dummy addresses and PC publication, the interrupt delay marker, and the 1541 SO sampling inputs.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BCS-REL-001`.

## TEST-MOS6502-OP-BEQ-REL-001 MOS6502 0xF0 BEQ REL source-leaf unit tests

**ID:** TEST-MOS6502-OP-BEQ-REL-001

Validate FR-MOS6502-OP-BEQ-REL-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-not-taken, ac-taken-same-page, ac-taken-cross-page, ac-preservation, ac-shared-fetch-path, ac-branch-closing-clocks, ac-relative-boundaries, ac-irq-delay-boundary reject a wrong bus callback or clock, omitted or extra dummy read, early PC change, incorrect delay or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, opcode/displacement fetches, both dummy addresses and PC publication, the interrupt delay marker, and the 1541 SO sampling inputs.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BEQ-REL-001`.

## TEST-MOS6502-OP-BMI-REL-001 MOS6502 0x30 BMI REL source-leaf unit tests

**ID:** TEST-MOS6502-OP-BMI-REL-001

Validate FR-MOS6502-OP-BMI-REL-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-not-taken, ac-taken-same-page, ac-taken-cross-page, ac-preservation, ac-shared-fetch-path, ac-branch-closing-clocks, ac-relative-boundaries, ac-irq-delay-boundary reject a wrong bus callback or clock, omitted or extra dummy read, early PC change, incorrect delay or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, opcode/displacement fetches, both dummy addresses and PC publication, the interrupt delay marker, and the 1541 SO sampling inputs.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BMI-REL-001`.

## TEST-MOS6502-OP-BNE-REL-001 MOS6502 0xD0 BNE REL source-leaf unit tests

**ID:** TEST-MOS6502-OP-BNE-REL-001

Validate FR-MOS6502-OP-BNE-REL-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-not-taken, ac-taken-same-page, ac-taken-cross-page, ac-preservation, ac-shared-fetch-path, ac-branch-closing-clocks, ac-relative-boundaries, ac-irq-delay-boundary reject a wrong bus callback or clock, omitted or extra dummy read, early PC change, incorrect delay or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, opcode/displacement fetches, both dummy addresses and PC publication, the interrupt delay marker, and the 1541 SO sampling inputs.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BNE-REL-001`.

## TEST-MOS6502-OP-BPL-REL-001 MOS6502 0x10 BPL REL source-leaf unit tests

**ID:** TEST-MOS6502-OP-BPL-REL-001

Validate FR-MOS6502-OP-BPL-REL-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-not-taken, ac-taken-same-page, ac-taken-cross-page, ac-preservation, ac-shared-fetch-path, ac-branch-closing-clocks, ac-relative-boundaries, ac-irq-delay-boundary reject a wrong bus callback or clock, omitted or extra dummy read, early PC change, incorrect delay or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, opcode/displacement fetches, both dummy addresses and PC publication, the interrupt delay marker, and the 1541 SO sampling inputs.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BPL-REL-001`.

## TEST-MOS6502-OP-BVC-REL-001 MOS6502 0x50 BVC REL source-leaf unit tests

**ID:** TEST-MOS6502-OP-BVC-REL-001

Validate FR-MOS6502-OP-BVC-REL-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-not-taken, ac-taken-same-page, ac-taken-cross-page, ac-shared-fetch-path, ac-branch-closing-clocks, ac-relative-boundaries, ac-irq-delay-boundary, ac-preservation, ac-1541-overflow-input reject a wrong bus callback or clock, omitted or extra dummy read, early PC change, incorrect delay or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, opcode/displacement fetches, both dummy addresses and PC publication, the interrupt delay marker, and the 1541 SO sampling inputs.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BVC-REL-001`.

## TEST-MOS6502-OP-BVS-REL-001 MOS6502 0x70 BVS REL source-leaf unit tests

**ID:** TEST-MOS6502-OP-BVS-REL-001

Validate FR-MOS6502-OP-BVS-REL-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-not-taken, ac-taken-same-page, ac-taken-cross-page, ac-shared-fetch-path, ac-branch-closing-clocks, ac-relative-boundaries, ac-irq-delay-boundary, ac-preservation, ac-1541-overflow-input reject a wrong bus callback or clock, omitted or extra dummy read, early PC change, incorrect delay or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, opcode/displacement fetches, both dummy addresses and PC publication, the interrupt delay marker, and the 1541 SO sampling inputs.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BVS-REL-001`.

## TEST-MOS6502-OP-JMP-ABS-001 MOS6502 0x4C JMP ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-JMP-ABS-001

Validate FR-MOS6502-OP-JMP-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-target, ac-timing, ac-shared-fetch-path, ac-control-clock-order reject a wrong bus callback or clock, an altered stack byte or address, omitted dummy reads, wrong stack register visibility, early PC change, or incorrect IRQ or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, fetch width, stack accesses and page wrap, direct/indirect targets and PC publication, and PLP IRQ markers or PHP SO sampling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JMP-ABS-001`.

## TEST-MOS6502-OP-JMP-IND-001 MOS6502 0x6C JMP IND source-leaf unit tests

**ID:** TEST-MOS6502-OP-JMP-IND-001

Validate FR-MOS6502-OP-JMP-IND-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-low, ac-high, ac-transfer, ac-shared-fetch-path, ac-control-clock-order reject a wrong bus callback or clock, an altered stack byte or address, omitted dummy reads, wrong stack register visibility, early PC change, or incorrect IRQ or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, fetch width, stack accesses and page wrap, direct/indirect targets and PC publication, and PLP IRQ markers or PHP SO sampling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JMP-IND-001`.

## TEST-MOS6502-OP-JSR-ABS-001 MOS6502 0x20 JSR ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-JSR-ABS-001

Validate FR-MOS6502-OP-JSR-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-stack, ac-target, ac-timing, ac-shared-fetch-path, ac-control-clock-order reject a wrong bus callback or clock, an altered stack byte or address, omitted dummy reads, wrong stack register visibility, early PC change, or incorrect IRQ or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, fetch width, stack accesses and page wrap, direct/indirect targets and PC publication, and PLP IRQ markers or PHP SO sampling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JSR-ABS-001`.

## TEST-MOS6502-OP-PHA-IMP-001 MOS6502 0x48 PHA IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-PHA-IMP-001

Validate FR-MOS6502-OP-PHA-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-stack, ac-timing, ac-shared-fetch-path, ac-control-clock-order reject a wrong bus callback or clock, an altered stack byte or address, omitted dummy reads, wrong stack register visibility, early PC change, or incorrect IRQ or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, fetch width, stack accesses and page wrap, direct/indirect targets and PC publication, and PLP IRQ markers or PHP SO sampling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-PHA-IMP-001`.

## TEST-MOS6502-OP-PHP-IMP-001 MOS6502 0x08 PHP IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-PHP-IMP-001

Validate FR-MOS6502-OP-PHP-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-stack, ac-timing, ac-shared-fetch-path, ac-control-clock-order reject a wrong bus callback or clock, an altered stack byte or address, omitted dummy reads, wrong stack register visibility, early PC change, or incorrect IRQ or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, fetch width, stack accesses and page wrap, direct/indirect targets and PC publication, and PLP IRQ markers or PHP SO sampling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-PHP-IMP-001`.

## TEST-MOS6502-OP-PLA-IMP-001 MOS6502 0x68 PLA IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-PLA-IMP-001

Validate FR-MOS6502-OP-PLA-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-stack, ac-state, ac-timing, ac-shared-fetch-path, ac-control-clock-order reject a wrong bus callback or clock, an altered stack byte or address, omitted dummy reads, wrong stack register visibility, early PC change, or incorrect IRQ or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, fetch width, stack accesses and page wrap, direct/indirect targets and PC publication, and PLP IRQ markers or PHP SO sampling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-PLA-IMP-001`.

## TEST-MOS6502-OP-PLP-IMP-001 MOS6502 0x28 PLP IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-PLP-IMP-001

Validate FR-MOS6502-OP-PLP-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-stack, ac-state, ac-interrupt, ac-timing, ac-shared-fetch-path, ac-control-clock-order reject a wrong bus callback or clock, an altered stack byte or address, omitted dummy reads, wrong stack register visibility, early PC change, or incorrect IRQ or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, fetch width, stack accesses and page wrap, direct/indirect targets and PC publication, and PLP IRQ markers or PHP SO sampling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-PLP-IMP-001`.

## TEST-MOS6502-OP-RTI-IMP-001 MOS6502 0x40 RTI IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-RTI-IMP-001

Validate FR-MOS6502-OP-RTI-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-stack, ac-state, ac-timing, ac-shared-fetch-path, ac-control-clock-order reject a wrong bus callback or clock, an altered stack byte or address, omitted dummy reads, wrong stack register visibility, early PC change, or incorrect IRQ or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, fetch width, stack accesses and page wrap, direct/indirect targets and PC publication, and PLP IRQ markers or PHP SO sampling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RTI-IMP-001`.

## TEST-MOS6502-OP-RTS-IMP-001 MOS6502 0x60 RTS IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-RTS-IMP-001

Validate FR-MOS6502-OP-RTS-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-stack, ac-target, ac-timing, ac-shared-fetch-path, ac-control-clock-order reject a wrong bus callback or clock, an altered stack byte or address, omitted dummy reads, wrong stack register visibility, early PC change, or incorrect IRQ or SO sampling.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, fetch width, stack accesses and page wrap, direct/indirect targets and PC publication, and PLP IRQ markers or PHP SO sampling.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RTS-IMP-001`.

## TEST-MOS6502-OP-ASL-ABS-001 MOS6502 0x0E ASL ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-ASL-ABS-001

Validate FR-MOS6502-OP-ASL-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ASL-ABS-001`.

## TEST-MOS6502-OP-ASL-ABSX-001 MOS6502 0x1E ASL ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ASL-ABSX-001

Validate FR-MOS6502-OP-ASL-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ASL-ABSX-001`.

## TEST-MOS6502-OP-ASL-ACC-001 MOS6502 0x0A ASL ACC source-leaf unit tests

**ID:** TEST-MOS6502-OP-ASL-ACC-001

Validate FR-MOS6502-OP-ASL-ACC-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ASL-ACC-001`.

## TEST-MOS6502-OP-ASL-ZP-001 MOS6502 0x06 ASL ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-ASL-ZP-001

Validate FR-MOS6502-OP-ASL-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ASL-ZP-001`.

## TEST-MOS6502-OP-ASL-ZPX-001 MOS6502 0x16 ASL ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ASL-ZPX-001

Validate FR-MOS6502-OP-ASL-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ASL-ZPX-001`.

## TEST-MOS6502-OP-DEC-ABS-001 MOS6502 0xCE DEC ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-DEC-ABS-001

Validate FR-MOS6502-OP-DEC-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DEC-ABS-001`.

## TEST-MOS6502-OP-DEC-ABSX-001 MOS6502 0xDE DEC ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-DEC-ABSX-001

Validate FR-MOS6502-OP-DEC-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DEC-ABSX-001`.

## TEST-MOS6502-OP-DEC-ZP-001 MOS6502 0xC6 DEC ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-DEC-ZP-001

Validate FR-MOS6502-OP-DEC-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DEC-ZP-001`.

## TEST-MOS6502-OP-DEC-ZPX-001 MOS6502 0xD6 DEC ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-DEC-ZPX-001

Validate FR-MOS6502-OP-DEC-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DEC-ZPX-001`.

## TEST-MOS6502-OP-INC-ABS-001 MOS6502 0xEE INC ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-INC-ABS-001

Validate FR-MOS6502-OP-INC-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-INC-ABS-001`.

## TEST-MOS6502-OP-INC-ABSX-001 MOS6502 0xFE INC ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-INC-ABSX-001

Validate FR-MOS6502-OP-INC-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-INC-ABSX-001`.

## TEST-MOS6502-OP-INC-ZP-001 MOS6502 0xE6 INC ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-INC-ZP-001

Validate FR-MOS6502-OP-INC-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-INC-ZP-001`.

## TEST-MOS6502-OP-INC-ZPX-001 MOS6502 0xF6 INC ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-INC-ZPX-001

Validate FR-MOS6502-OP-INC-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-INC-ZPX-001`.

## TEST-MOS6502-OP-LSR-ABS-001 MOS6502 0x4E LSR ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-LSR-ABS-001

Validate FR-MOS6502-OP-LSR-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LSR-ABS-001`.

## TEST-MOS6502-OP-LSR-ABSX-001 MOS6502 0x5E LSR ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-LSR-ABSX-001

Validate FR-MOS6502-OP-LSR-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LSR-ABSX-001`.

## TEST-MOS6502-OP-LSR-ACC-001 MOS6502 0x4A LSR ACC source-leaf unit tests

**ID:** TEST-MOS6502-OP-LSR-ACC-001

Validate FR-MOS6502-OP-LSR-ACC-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LSR-ACC-001`.

## TEST-MOS6502-OP-LSR-ZP-001 MOS6502 0x46 LSR ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-LSR-ZP-001

Validate FR-MOS6502-OP-LSR-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LSR-ZP-001`.

## TEST-MOS6502-OP-LSR-ZPX-001 MOS6502 0x56 LSR ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-LSR-ZPX-001

Validate FR-MOS6502-OP-LSR-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LSR-ZPX-001`.

## TEST-MOS6502-OP-ROL-ABS-001 MOS6502 0x2E ROL ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROL-ABS-001

Validate FR-MOS6502-OP-ROL-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROL-ABS-001`.

## TEST-MOS6502-OP-ROL-ABSX-001 MOS6502 0x3E ROL ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROL-ABSX-001

Validate FR-MOS6502-OP-ROL-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROL-ABSX-001`.

## TEST-MOS6502-OP-ROL-ACC-001 MOS6502 0x2A ROL ACC source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROL-ACC-001

Validate FR-MOS6502-OP-ROL-ACC-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROL-ACC-001`.

## TEST-MOS6502-OP-ROL-ZP-001 MOS6502 0x26 ROL ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROL-ZP-001

Validate FR-MOS6502-OP-ROL-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROL-ZP-001`.

## TEST-MOS6502-OP-ROL-ZPX-001 MOS6502 0x36 ROL ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROL-ZPX-001

Validate FR-MOS6502-OP-ROL-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROL-ZPX-001`.

## TEST-MOS6502-OP-ROR-ABS-001 MOS6502 0x6E ROR ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROR-ABS-001

Validate FR-MOS6502-OP-ROR-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROR-ABS-001`.

## TEST-MOS6502-OP-ROR-ABSX-001 MOS6502 0x7E ROR ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROR-ABSX-001

Validate FR-MOS6502-OP-ROR-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROR-ABSX-001`.

## TEST-MOS6502-OP-ROR-ACC-001 MOS6502 0x6A ROR ACC source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROR-ACC-001

Validate FR-MOS6502-OP-ROR-ACC-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROR-ACC-001`.

## TEST-MOS6502-OP-ROR-ZP-001 MOS6502 0x66 ROR ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROR-ZP-001

Validate FR-MOS6502-OP-ROR-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROR-ZP-001`.

## TEST-MOS6502-OP-ROR-ZPX-001 MOS6502 0x76 ROR ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ROR-ZPX-001

Validate FR-MOS6502-OP-ROR-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ROR-ZPX-001`.

## TEST-MOS6502-OP-DCP-ABS-001 MOS6502 0xCF DCP ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-DCP-ABS-001

Validate FR-MOS6502-OP-DCP-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DCP-ABS-001`.

## TEST-MOS6502-OP-DCP-ABSX-001 MOS6502 0xDF DCP ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-DCP-ABSX-001

Validate FR-MOS6502-OP-DCP-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DCP-ABSX-001`.

## TEST-MOS6502-OP-DCP-ABSY-001 MOS6502 0xDB DCP ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-DCP-ABSY-001

Validate FR-MOS6502-OP-DCP-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DCP-ABSY-001`.

## TEST-MOS6502-OP-DCP-INDX-001 MOS6502 0xC3 DCP INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-DCP-INDX-001

Validate FR-MOS6502-OP-DCP-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DCP-INDX-001`.

## TEST-MOS6502-OP-DCP-INDY-001 MOS6502 0xD3 DCP INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-DCP-INDY-001

Validate FR-MOS6502-OP-DCP-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DCP-INDY-001`.

## TEST-MOS6502-OP-DCP-ZP-001 MOS6502 0xC7 DCP ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-DCP-ZP-001

Validate FR-MOS6502-OP-DCP-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DCP-ZP-001`.

## TEST-MOS6502-OP-DCP-ZPX-001 MOS6502 0xD7 DCP ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-DCP-ZPX-001

Validate FR-MOS6502-OP-DCP-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-DCP-ZPX-001`.

## TEST-MOS6502-OP-ISB-ABS-001 MOS6502 0xEF ISB ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-ISB-ABS-001

Validate FR-MOS6502-OP-ISB-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ISB-ABS-001`.

## TEST-MOS6502-OP-ISB-ABSX-001 MOS6502 0xFF ISB ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ISB-ABSX-001

Validate FR-MOS6502-OP-ISB-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ISB-ABSX-001`.

## TEST-MOS6502-OP-ISB-ABSY-001 MOS6502 0xFB ISB ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-ISB-ABSY-001

Validate FR-MOS6502-OP-ISB-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ISB-ABSY-001`.

## TEST-MOS6502-OP-ISB-INDX-001 MOS6502 0xE3 ISB INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ISB-INDX-001

Validate FR-MOS6502-OP-ISB-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ISB-INDX-001`.

## TEST-MOS6502-OP-ISB-INDY-001 MOS6502 0xF3 ISB INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-ISB-INDY-001

Validate FR-MOS6502-OP-ISB-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ISB-INDY-001`.

## TEST-MOS6502-OP-ISB-ZP-001 MOS6502 0xE7 ISB ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-ISB-ZP-001

Validate FR-MOS6502-OP-ISB-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ISB-ZP-001`.

## TEST-MOS6502-OP-ISB-ZPX-001 MOS6502 0xF7 ISB ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-ISB-ZPX-001

Validate FR-MOS6502-OP-ISB-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ISB-ZPX-001`.

## TEST-MOS6502-OP-RLA-ABS-001 MOS6502 0x2F RLA ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-RLA-ABS-001

Validate FR-MOS6502-OP-RLA-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RLA-ABS-001`.

## TEST-MOS6502-OP-RLA-ABSX-001 MOS6502 0x3F RLA ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-RLA-ABSX-001

Validate FR-MOS6502-OP-RLA-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RLA-ABSX-001`.

## TEST-MOS6502-OP-RLA-ABSY-001 MOS6502 0x3B RLA ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-RLA-ABSY-001

Validate FR-MOS6502-OP-RLA-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RLA-ABSY-001`.

## TEST-MOS6502-OP-RLA-INDX-001 MOS6502 0x23 RLA INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-RLA-INDX-001

Validate FR-MOS6502-OP-RLA-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RLA-INDX-001`.

## TEST-MOS6502-OP-RLA-INDY-001 MOS6502 0x33 RLA INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-RLA-INDY-001

Validate FR-MOS6502-OP-RLA-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RLA-INDY-001`.

## TEST-MOS6502-OP-RLA-ZP-001 MOS6502 0x27 RLA ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-RLA-ZP-001

Validate FR-MOS6502-OP-RLA-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RLA-ZP-001`.

## TEST-MOS6502-OP-RLA-ZPX-001 MOS6502 0x37 RLA ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-RLA-ZPX-001

Validate FR-MOS6502-OP-RLA-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RLA-ZPX-001`.

## TEST-MOS6502-OP-RRA-ABS-001 MOS6502 0x6F RRA ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-RRA-ABS-001

Validate FR-MOS6502-OP-RRA-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RRA-ABS-001`.

## TEST-MOS6502-OP-RRA-ABSX-001 MOS6502 0x7F RRA ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-RRA-ABSX-001

Validate FR-MOS6502-OP-RRA-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RRA-ABSX-001`.

## TEST-MOS6502-OP-RRA-ABSY-001 MOS6502 0x7B RRA ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-RRA-ABSY-001

Validate FR-MOS6502-OP-RRA-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RRA-ABSY-001`.

## TEST-MOS6502-OP-RRA-INDX-001 MOS6502 0x63 RRA INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-RRA-INDX-001

Validate FR-MOS6502-OP-RRA-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RRA-INDX-001`.

## TEST-MOS6502-OP-RRA-INDY-001 MOS6502 0x73 RRA INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-RRA-INDY-001

Validate FR-MOS6502-OP-RRA-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RRA-INDY-001`.

## TEST-MOS6502-OP-RRA-ZP-001 MOS6502 0x67 RRA ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-RRA-ZP-001

Validate FR-MOS6502-OP-RRA-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RRA-ZP-001`.

## TEST-MOS6502-OP-RRA-ZPX-001 MOS6502 0x77 RRA ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-RRA-ZPX-001

Validate FR-MOS6502-OP-RRA-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-binary, ac-decimal, ac-flag-preservation, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-RRA-ZPX-001`.

## TEST-MOS6502-OP-SLO-ABS-001 MOS6502 0x0F SLO ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-SLO-ABS-001

Validate FR-MOS6502-OP-SLO-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SLO-ABS-001`.

## TEST-MOS6502-OP-SLO-ABSX-001 MOS6502 0x1F SLO ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SLO-ABSX-001

Validate FR-MOS6502-OP-SLO-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SLO-ABSX-001`.

## TEST-MOS6502-OP-SLO-ABSY-001 MOS6502 0x1B SLO ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SLO-ABSY-001

Validate FR-MOS6502-OP-SLO-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SLO-ABSY-001`.

## TEST-MOS6502-OP-SLO-INDX-001 MOS6502 0x03 SLO INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SLO-INDX-001

Validate FR-MOS6502-OP-SLO-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SLO-INDX-001`.

## TEST-MOS6502-OP-SLO-INDY-001 MOS6502 0x13 SLO INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SLO-INDY-001

Validate FR-MOS6502-OP-SLO-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SLO-INDY-001`.

## TEST-MOS6502-OP-SLO-ZP-001 MOS6502 0x07 SLO ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-SLO-ZP-001

Validate FR-MOS6502-OP-SLO-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SLO-ZP-001`.

## TEST-MOS6502-OP-SLO-ZPX-001 MOS6502 0x17 SLO ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SLO-ZPX-001

Validate FR-MOS6502-OP-SLO-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SLO-ZPX-001`.

## TEST-MOS6502-OP-SRE-ABS-001 MOS6502 0x4F SRE ABS source-leaf unit tests

**ID:** TEST-MOS6502-OP-SRE-ABS-001

Validate FR-MOS6502-OP-SRE-ABS-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SRE-ABS-001`.

## TEST-MOS6502-OP-SRE-ABSX-001 MOS6502 0x5F SRE ABSX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SRE-ABSX-001

Validate FR-MOS6502-OP-SRE-ABSX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SRE-ABSX-001`.

## TEST-MOS6502-OP-SRE-ABSY-001 MOS6502 0x5B SRE ABSY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SRE-ABSY-001

Validate FR-MOS6502-OP-SRE-ABSY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SRE-ABSY-001`.

## TEST-MOS6502-OP-SRE-INDX-001 MOS6502 0x43 SRE INDX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SRE-INDX-001

Validate FR-MOS6502-OP-SRE-INDX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SRE-INDX-001`.

## TEST-MOS6502-OP-SRE-INDY-001 MOS6502 0x53 SRE INDY source-leaf unit tests

**ID:** TEST-MOS6502-OP-SRE-INDY-001

Validate FR-MOS6502-OP-SRE-INDY-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SRE-INDY-001`.

## TEST-MOS6502-OP-SRE-ZP-001 MOS6502 0x47 SRE ZP source-leaf unit tests

**ID:** TEST-MOS6502-OP-SRE-ZP-001

Validate FR-MOS6502-OP-SRE-ZP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SRE-ZP-001`.

## TEST-MOS6502-OP-SRE-ZPX-001 MOS6502 0x57 SRE ZPX source-leaf unit tests

**ID:** TEST-MOS6502-OP-SRE-ZPX-001

Validate FR-MOS6502-OP-SRE-ZPX-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-bus, ac-result, ac-flags, ac-timing, ac-shared-fetch-path, ac-modify-flags, ac-modify-clock-order reject a wrong bus callback, reordered or missing writes, wrong address or data, or PC and flags committed at the wrong clock.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, addressing and provisional reads, the dummy write of original data, the result write, and clocked register results through both machine entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SRE-ZPX-001`.

## TEST-MOS6502-OP-ANC-IMM0B-001 MOS6502 0x0B ANC IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-ANC-IMM0B-001

Validate FR-MOS6502-OP-ANC-IMM0B-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-immediate-result, ac-immediate-clock-order reject wrong fetch type, addresses, data, clock or early PC/register changes, and wrong final register or flag values.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, absence of body callbacks, and clocked register results through both entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ANC-IMM0B-001`.

## TEST-MOS6502-OP-ANC-IMM2B-001 MOS6502 0x2B ANC IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-ANC-IMM2B-001

Validate FR-MOS6502-OP-ANC-IMM2B-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-immediate-result, ac-immediate-clock-order reject wrong fetch type, addresses, data, clock or early PC/register changes, and wrong final register or flag values.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, absence of body callbacks, and clocked register results through both entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ANC-IMM2B-001`.

## TEST-MOS6502-OP-ANE-IMM-001 MOS6502 0x8B ANE IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-ANE-IMM-001

Validate FR-MOS6502-OP-ANE-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-immediate-result, ac-immediate-clock-order reject wrong fetch type, addresses, data, clock or early PC/register changes, and wrong final register or flag values.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, absence of body callbacks, and clocked register results through both entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ANE-IMM-001`.

## TEST-MOS6502-OP-ASR-IMM-001 MOS6502 0x4B ASR IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-ASR-IMM-001

Validate FR-MOS6502-OP-ASR-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-immediate-result, ac-immediate-clock-order reject wrong fetch type, addresses, data, clock or early PC/register changes, and wrong final register or flag values.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, absence of body callbacks, and clocked register results through both entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-ASR-IMM-001`.

## TEST-MOS6502-OP-LXA-IMM-001 MOS6502 0xAB LXA IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-LXA-IMM-001

Validate FR-MOS6502-OP-LXA-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-immediate-result, ac-immediate-clock-order reject wrong fetch type, addresses, data, clock or early PC/register changes, and wrong final register or flag values.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, absence of body callbacks, and clocked register results through both entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-LXA-IMM-001`.

## TEST-MOS6502-OP-SBX-IMM-001 MOS6502 0xCB SBX IMM source-leaf unit tests

**ID:** TEST-MOS6502-OP-SBX-IMM-001

Validate FR-MOS6502-OP-SBX-IMM-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-state, ac-bus, ac-timing, ac-shared-fetch-path, ac-immediate-result, ac-immediate-clock-order reject wrong fetch type, addresses, data, clock or early PC/register changes, and wrong final register or flag values.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare mapped transfers, applicable translated packet fetches, absence of body callbacks, and clocked register results through both entry points.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-SBX-IMM-001`.

## TEST-MOS6502-OP-BRK-IMP-001 MOS6502 0x00 BRK IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-BRK-IMP-001

Validate FR-MOS6502-OP-BRK-IMP-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-stack, ac-nmi, ac-default-vector, ac-timing, ac-shared-fetch-path, ac-brk-stack-and-status, ac-brk-clock-order, ac-brk-vector-arbitration reject incorrect fetches, stack or vector callback kind, slots, wrapped addresses, pushed values, PC publication and interrupt disposition.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare fetch clock, stack wrap, pushed PC and status, the normal and NMI vectors, pending NMI age, closing registers and jump notification. Bind late unmasked and masked IRQ behavior on stock 1541.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-BRK-IMP-001`.

## TEST-MOS6502-OP-JAM-IMP02-001 MOS6502 0x02 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMP02-001

Validate FR-MOS6502-OP-JAM-IMP02-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-rom-disallowed, ac-rom-miss, ac-rom-handled, ac-rom-replace, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action, ac-jam-rom-trap-admission, ac-drive-rom-idle-trap, ac-drive-disabled-trap-ffff reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMP02-001`.

## TEST-MOS6502-OP-JAM-IMP12-001 MOS6502 0x12 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMP12-001

Validate FR-MOS6502-OP-JAM-IMP12-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMP12-001`.

## TEST-MOS6502-OP-JAM-IMP22-001 MOS6502 0x22 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMP22-001

Validate FR-MOS6502-OP-JAM-IMP22-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMP22-001`.

## TEST-MOS6502-OP-JAM-IMP32-001 MOS6502 0x32 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMP32-001

Validate FR-MOS6502-OP-JAM-IMP32-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMP32-001`.

## TEST-MOS6502-OP-JAM-IMP42-001 MOS6502 0x42 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMP42-001

Validate FR-MOS6502-OP-JAM-IMP42-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMP42-001`.

## TEST-MOS6502-OP-JAM-IMP52-001 MOS6502 0x52 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMP52-001

Validate FR-MOS6502-OP-JAM-IMP52-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMP52-001`.

## TEST-MOS6502-OP-JAM-IMP62-001 MOS6502 0x62 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMP62-001

Validate FR-MOS6502-OP-JAM-IMP62-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMP62-001`.

## TEST-MOS6502-OP-JAM-IMP72-001 MOS6502 0x72 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMP72-001

Validate FR-MOS6502-OP-JAM-IMP72-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMP72-001`.

## TEST-MOS6502-OP-JAM-IMP92-001 MOS6502 0x92 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMP92-001

Validate FR-MOS6502-OP-JAM-IMP92-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMP92-001`.

## TEST-MOS6502-OP-JAM-IMPB2-001 MOS6502 0xB2 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMPB2-001

Validate FR-MOS6502-OP-JAM-IMPB2-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMPB2-001`.

## TEST-MOS6502-OP-JAM-IMPD2-001 MOS6502 0xD2 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMPD2-001

Validate FR-MOS6502-OP-JAM-IMPD2-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMPD2-001`.

## TEST-MOS6502-OP-JAM-IMPF2-001 MOS6502 0xF2 JAM IMP source-leaf unit tests

**ID:** TEST-MOS6502-OP-JAM-IMPF2-001

Validate FR-MOS6502-OP-JAM-IMPF2-001 at the shared MOS6502 bus and closing-clock boundaries.

### Acceptance criteria

- `ac-mock-controls` Prove the assertions for ac-decode, ac-jam-entry, ac-machine-action, ac-shared-fetch-path, ac-jam-clock-order, ac-jam-latch-and-interrupts, ac-jam-host-action reject incorrect fetches, clock advancement, opcode latch, host action, register preservation, reset, or ROM trap outcome.
- `ac-shared-binding` Bind the same independent fixtures through VIC-20 PAL, NTSC and 1541. Compare actual fetch callbacks, repeated JAM, clock advancement, IRQ and NMI suppression and reset. Exercise the mapped host action and byte 02 ROM trap behavior via each board entry point.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `FR-MOS6502-OP-JAM-IMPF2-001`.
