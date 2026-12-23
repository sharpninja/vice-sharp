# MOS 6502 opcode functional requirements

## FR-MOS6502-OP-LDA-ABS-001 VIC-20 MOS 6502 LDA ABS opcode AD

**ID:** FR-MOS6502-OP-LDA-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2510 and 1239. Additional source anchors: VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2510, helpers 470-472, LD at 1239-1244, and vic20/vic20cpu.c:114-162.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Place the operand in A and preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-mapped-fetch` Outside the translated bank, read the opcode and the low operand on successive clocks, then read the high operand on clock three. Use VICE mapped reads, including the page-zero alias when a fetch crosses the address-space boundary.
- `ac-direct-fetch` Inside the translated bank, read no bytes through mapped handlers. On little-endian builds with unaligned access, capture the three-byte packet before clock one closes. On other builds, capture the opcode before clock one closes and the operand bytes before their corresponding clocks close. Consume 3 fetch clocks in both forms. In the stock VIC-20 map, JUMP or a register import can select the translated KERNAL trap-ROM window ($E000 through $FFFC inclusive), with exclusive limit $FFFD. Sequential INC_PC alone does not translate a previously mapped fetch crossing into KERNAL. The mapped KERNAL data view remains separate. Source: mainviccpu.c:74-80, vic20mem.c:306-328,497-504,527-534, vic20memrom.c:42-45,59-64.
- `ac-register-result` Load A from the selected byte. For memory forms VICE assigns A before the final data clock closes, then sets Z iff A is zero, N from bit seven, and advances PC by the instruction length. For immediate, assign A after the two fetch clocks. Preserve X, Y, S and every other status flag. Issue no writes. If no boundary interrupt is admitted, begin the successor fetch at the committed PC.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDA-ABS-001`.

## FR-MOS6502-OP-LDA-ABSX-001 VIC-20 MOS 6502 LDA ABSX opcode BD

**ID:** FR-MOS6502-OP-LDA-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2570 and 1239. Additional source anchors: VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2570, helpers 491-495,503-506, LD at 1239-1244, and vic20/vic20cpu.c:114-162.

### Acceptance criteria

- `ac-bus` Add original X to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Place the operand in A and preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-mapped-fetch` Outside the translated bank, read the opcode and the low operand on successive clocks, then read the high operand on clock three. Use VICE mapped reads, including the page-zero alias when a fetch crosses the address-space boundary.
- `ac-direct-fetch` Inside the translated bank, read no bytes through mapped handlers. On little-endian builds with unaligned access, capture the three-byte packet before clock one closes. On other builds, capture the opcode before clock one closes and the operand bytes before their corresponding clocks close. Consume 3 fetch clocks in both forms. In the stock VIC-20 map, JUMP or a register import can select the translated KERNAL trap-ROM window ($E000 through $FFFC inclusive), with exclusive limit $FFFD. Sequential INC_PC alone does not translate a previously mapped fetch crossing into KERNAL. The mapped KERNAL data view remains separate. Source: mainviccpu.c:74-80, vic20mem.c:306-328,497-504,527-534, vic20memrom.c:42-45,59-64.
- `ac-register-result` Load A from the selected byte. For memory forms VICE assigns A before the final data clock closes, then sets Z iff A is zero, N from bit seven, and advances PC by the instruction length. For immediate, assign A after the two fetch clocks. Preserve X, Y, S and every other status flag. Issue no writes. If no boundary interrupt is admitted, begin the successor fetch at the committed PC.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDA-ABSX-001`.

## FR-MOS6502-OP-LDA-ABSY-001 VIC-20 MOS 6502 LDA ABSY opcode B9

**ID:** FR-MOS6502-OP-LDA-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2554 and 1239. Additional source anchors: VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2554, helpers 491-495,512-515, LD at 1239-1244, and vic20/vic20cpu.c:114-162.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Place the operand in A and preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-mapped-fetch` Outside the translated bank, read the opcode and the low operand on successive clocks, then read the high operand on clock three. Use VICE mapped reads, including the page-zero alias when a fetch crosses the address-space boundary.
- `ac-direct-fetch` Inside the translated bank, read no bytes through mapped handlers. On little-endian builds with unaligned access, capture the three-byte packet before clock one closes. On other builds, capture the opcode before clock one closes and the operand bytes before their corresponding clocks close. Consume 3 fetch clocks in both forms. In the stock VIC-20 map, JUMP or a register import can select the translated KERNAL trap-ROM window ($E000 through $FFFC inclusive), with exclusive limit $FFFD. Sequential INC_PC alone does not translate a previously mapped fetch crossing into KERNAL. The mapped KERNAL data view remains separate. Source: mainviccpu.c:74-80, vic20mem.c:306-328,497-504,527-534, vic20memrom.c:42-45,59-64.
- `ac-register-result` Load A from the selected byte. For memory forms VICE assigns A before the final data clock closes, then sets Z iff A is zero, N from bit seven, and advances PC by the instruction length. For immediate, assign A after the two fetch clocks. Preserve X, Y, S and every other status flag. Issue no writes. If no boundary interrupt is admitted, begin the successor fetch at the committed PC.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDA-ABSY-001`.

## FR-MOS6502-OP-LDA-IMM-001 VIC-20 6502 LDA immediate ($A9)

**ID:** FR-MOS6502-OP-LDA-IMM-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2494 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636. Additional source anchors: VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2494, helpers 466, LD at 1239-1244, and vic20/vic20cpu.c:114-162.

### Acceptance criteria

- `ac-load` Copy the second instruction byte to A. Issue no separate operand data read in the instruction body.
- `ac-flags` Set N to bit 7 of A and Z iff A is zero. Preserve the other registers and status flags.
- `ac-pc` Advance PC by two, with the next instruction address wrapping at the 16-bit boundary.
- `ac-mapped-fetch` Outside the translated bank, read the opcode and the low operand on successive clocks. Use VICE mapped reads, including the page-zero alias when a fetch crosses the address-space boundary.
- `ac-direct-fetch` Inside the translated bank, read no bytes through mapped handlers. On little-endian builds with unaligned access, capture the three-byte packet before clock one closes. On other builds, capture the opcode before clock one closes and the operand bytes before their corresponding clocks close. Consume 2 fetch clocks in both forms. In the stock VIC-20 map, JUMP or a register import can select the translated KERNAL trap-ROM window ($E000 through $FFFC inclusive), with exclusive limit $FFFD. Sequential INC_PC alone does not translate a previously mapped fetch crossing into KERNAL. The mapped KERNAL data view remains separate. Source: mainviccpu.c:74-80, vic20mem.c:306-328,497-504,527-534, vic20memrom.c:42-45,59-64.
- `ac-register-result` Load A from the selected byte. For memory forms VICE assigns A before the final data clock closes, then sets Z iff A is zero, N from bit seven, and advances PC by the instruction length. For immediate, assign A after the two fetch clocks. Preserve X, Y, S and every other status flag. Issue no writes. If no boundary interrupt is admitted, begin the successor fetch at the committed PC.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDA-IMM-001`.

## FR-MOS6502-OP-LDA-INDX-001 VIC-20 MOS 6502 LDA INDX opcode A1

**ID:** FR-MOS6502-OP-LDA-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2462 and 1239. Additional source anchors: VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2462, helpers 615-628, LD at 1239-1244, and vic20/vic20cpu.c:114-162.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low then high from successive zero-page addresses starting at operand plus original X, with both pointer addresses wrapped modulo 256. Then read data at the resulting 16-bit little-endian address. Advance the clock after each of the four body reads. Issue no writes.
- `ac-state` Place the operand in A and preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 6 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-mapped-fetch` Outside the translated bank, read the opcode and the low operand on successive clocks. Use VICE mapped reads, including the page-zero alias when a fetch crosses the address-space boundary.
- `ac-direct-fetch` Inside the translated bank, read no bytes through mapped handlers. On little-endian builds with unaligned access, capture the three-byte packet before clock one closes. On other builds, capture the opcode before clock one closes and the operand bytes before their corresponding clocks close. Consume 2 fetch clocks in both forms. In the stock VIC-20 map, JUMP or a register import can select the translated KERNAL trap-ROM window ($E000 through $FFFC inclusive), with exclusive limit $FFFD. Sequential INC_PC alone does not translate a previously mapped fetch crossing into KERNAL. The mapped KERNAL data view remains separate. Source: mainviccpu.c:74-80, vic20mem.c:306-328,497-504,527-534, vic20memrom.c:42-45,59-64.
- `ac-register-result` Load A from the selected byte. For memory forms VICE assigns A before the final data clock closes, then sets Z iff A is zero, N from bit seven, and advances PC by the instruction length. For immediate, assign A after the two fetch clocks. Preserve X, Y, S and every other status flag. Issue no writes. If no boundary interrupt is admitted, begin the successor fetch at the committed PC.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDA-INDX-001`.

## FR-MOS6502-OP-LDA-INDY-001 VIC-20 MOS 6502 LDA INDY opcode B1

**ID:** FR-MOS6502-OP-LDA-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2526 and 1239. Additional source anchors: VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2526, helpers 639-648,675-678, LD at 1239-1244, and vic20/vic20cpu.c:114-162.

### Acceptance criteria

- `ac-bus` Read pointer low then high from the zero-page operand address and its successor modulo 256. Add original Y. On low-byte overflow, dummy-read the original pointer high page with the indexed low byte before reading the final data. On the same page, omit that dummy access. Read the final data at the indexed address modulo 65536. Advance one clock after each pointer read and after the crossing dummy read, if any. Issue no writes.
- `ac-state` Place the operand in A and preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 5 intrinsic CPU clocks on the same page or 6 on a crossing. Count machine wait and bus arbitration separately.
- `ac-mapped-fetch` Outside the translated bank, read the opcode and the low operand on successive clocks. Use VICE mapped reads, including the page-zero alias when a fetch crosses the address-space boundary.
- `ac-direct-fetch` Inside the translated bank, read no bytes through mapped handlers. On little-endian builds with unaligned access, capture the three-byte packet before clock one closes. On other builds, capture the opcode before clock one closes and the operand bytes before their corresponding clocks close. Consume 2 fetch clocks in both forms. In the stock VIC-20 map, JUMP or a register import can select the translated KERNAL trap-ROM window ($E000 through $FFFC inclusive), with exclusive limit $FFFD. Sequential INC_PC alone does not translate a previously mapped fetch crossing into KERNAL. The mapped KERNAL data view remains separate. Source: mainviccpu.c:74-80, vic20mem.c:306-328,497-504,527-534, vic20memrom.c:42-45,59-64.
- `ac-register-result` Load A from the selected byte. For memory forms VICE assigns A before the final data clock closes, then sets Z iff A is zero, N from bit seven, and advances PC by the instruction length. For immediate, assign A after the two fetch clocks. Preserve X, Y, S and every other status flag. Issue no writes. If no boundary interrupt is admitted, begin the successor fetch at the committed PC.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDA-INDY-001`.

## FR-MOS6502-OP-LDA-ZP-001 VIC-20 MOS 6502 LDA ZP opcode A5

**ID:** FR-MOS6502-OP-LDA-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2478 and 1239. Additional source anchors: VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2478, helpers 548-550, LD at 1239-1244, and vic20/vic20cpu.c:114-162.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Place the operand in A and preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-mapped-fetch` Outside the translated bank, read the opcode and the low operand on successive clocks. Use VICE mapped reads, including the page-zero alias when a fetch crosses the address-space boundary.
- `ac-direct-fetch` Inside the translated bank, read no bytes through mapped handlers. On little-endian builds with unaligned access, capture the three-byte packet before clock one closes. On other builds, capture the opcode before clock one closes and the operand bytes before their corresponding clocks close. Consume 2 fetch clocks in both forms. In the stock VIC-20 map, JUMP or a register import can select the translated KERNAL trap-ROM window ($E000 through $FFFC inclusive), with exclusive limit $FFFD. Sequential INC_PC alone does not translate a previously mapped fetch crossing into KERNAL. The mapped KERNAL data view remains separate. Source: mainviccpu.c:74-80, vic20mem.c:306-328,497-504,527-534, vic20memrom.c:42-45,59-64.
- `ac-register-result` Load A from the selected byte. For memory forms VICE assigns A before the final data clock closes, then sets Z iff A is zero, N from bit seven, and advances PC by the instruction length. For immediate, assign A after the two fetch clocks. Preserve X, Y, S and every other status flag. Issue no writes. If no boundary interrupt is admitted, begin the successor fetch at the committed PC.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDA-ZP-001`.

## FR-MOS6502-OP-LDA-ZPX-001 VIC-20 MOS 6502 LDA ZPX opcode B5

**ID:** FR-MOS6502-OP-LDA-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2538 and 1239. Additional source anchors: VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2538, helpers 570-580, LD at 1239-1244, and vic20/vic20cpu.c:114-162.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original X modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-state` Place the operand in A and preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-mapped-fetch` Outside the translated bank, read the opcode and the low operand on successive clocks. Use VICE mapped reads, including the page-zero alias when a fetch crosses the address-space boundary.
- `ac-direct-fetch` Inside the translated bank, read no bytes through mapped handlers. On little-endian builds with unaligned access, capture the three-byte packet before clock one closes. On other builds, capture the opcode before clock one closes and the operand bytes before their corresponding clocks close. Consume 2 fetch clocks in both forms. In the stock VIC-20 map, JUMP or a register import can select the translated KERNAL trap-ROM window ($E000 through $FFFC inclusive), with exclusive limit $FFFD. Sequential INC_PC alone does not translate a previously mapped fetch crossing into KERNAL. The mapped KERNAL data view remains separate. Source: mainviccpu.c:74-80, vic20mem.c:306-328,497-504,527-534, vic20memrom.c:42-45,59-64.
- `ac-register-result` Load A from the selected byte. For memory forms VICE assigns A before the final data clock closes, then sets Z iff A is zero, N from bit seven, and advances PC by the instruction length. For immediate, assign A after the two fetch clocks. Preserve X, Y, S and every other status flag. Issue no writes. If no boundary interrupt is admitted, begin the successor fetch at the committed PC.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDA-ZPX-001`.

## FR-MOS6502-OP-NOP-ABS0C-001 VIC-20 MOS 6502 undocumented NOP ABS opcode 0C

**ID:** FR-MOS6502-OP-NOP-ABS0C-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1930, 475 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` Read the little-endian operand address once through the dummy-read path, then add one clock.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 3 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 3 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` Call the dummy handler at the little-endian operand address on clock four. Pinned VICE 6510dtvcore.c:1930, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Call the ordinary read handler for the 16-bit operand address on the fourth clock. Discard the result. Pinned VICE 6510core.c:2549,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ABS0C-001`.

## FR-MOS6502-OP-NOP-ABSX1C-001 VIC-20 MOS 6502 undocumented NOP ABSX opcode 1C

**ID:** FR-MOS6502-OP-NOP-ABSX1C-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2001, 508 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` If base low byte plus X exceeds 255, dummy-read the original page with the wrapped indexed low byte and add one clock. Then dummy-read the final 16-bit indexed address and add one clock. On the same page, issue only the final dummy read and its clock.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use four CPU clocks for a same-page access and five for a page crossing. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 3 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 3 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510dtvcore.c:2001, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510core.c:2623,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ABSX1C-001`.

## FR-MOS6502-OP-NOP-ABSX3C-001 VIC-20 MOS 6502 undocumented NOP ABSX opcode 3C

**ID:** FR-MOS6502-OP-NOP-ABSX3C-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2002, 508 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` If base low byte plus X exceeds 255, dummy-read the original page with the wrapped indexed low byte and add one clock. Then dummy-read the final 16-bit indexed address and add one clock. On the same page, issue only the final dummy read and its clock.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use four CPU clocks for a same-page access and five for a page crossing. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 3 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 3 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510dtvcore.c:2002, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510core.c:2624,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ABSX3C-001`.

## FR-MOS6502-OP-NOP-ABSX5C-001 VIC-20 MOS 6502 undocumented NOP ABSX opcode 5C

**ID:** FR-MOS6502-OP-NOP-ABSX5C-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2003, 508 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` If base low byte plus X exceeds 255, dummy-read the original page with the wrapped indexed low byte and add one clock. Then dummy-read the final 16-bit indexed address and add one clock. On the same page, issue only the final dummy read and its clock.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use four CPU clocks for a same-page access and five for a page crossing. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 3 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 3 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510dtvcore.c:2003, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510core.c:2625,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ABSX5C-001`.

## FR-MOS6502-OP-NOP-ABSX7C-001 VIC-20 MOS 6502 undocumented NOP ABSX opcode 7C

**ID:** FR-MOS6502-OP-NOP-ABSX7C-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2004, 508 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` If base low byte plus X exceeds 255, dummy-read the original page with the wrapped indexed low byte and add one clock. Then dummy-read the final 16-bit indexed address and add one clock. On the same page, issue only the final dummy read and its clock.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use four CPU clocks for a same-page access and five for a page crossing. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 3 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 3 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510dtvcore.c:2004, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510core.c:2626,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ABSX7C-001`.

## FR-MOS6502-OP-NOP-ABSXDC-001 VIC-20 MOS 6502 undocumented NOP ABSX opcode DC

**ID:** FR-MOS6502-OP-NOP-ABSXDC-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2005, 508 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` If base low byte plus X exceeds 255, dummy-read the original page with the wrapped indexed low byte and add one clock. Then dummy-read the final 16-bit indexed address and add one clock. On the same page, issue only the final dummy read and its clock.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use four CPU clocks for a same-page access and five for a page crossing. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 3 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 3 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510dtvcore.c:2005, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510core.c:2627,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ABSXDC-001`.

## FR-MOS6502-OP-NOP-ABSXFC-001 VIC-20 MOS 6502 undocumented NOP ABSX opcode FC

**ID:** FR-MOS6502-OP-NOP-ABSXFC-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2006, 508 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` If base low byte plus X exceeds 255, dummy-read the original page with the wrapped indexed low byte and add one clock. Then dummy-read the final 16-bit indexed address and add one clock. On the same page, issue only the final dummy read and its clock.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use four CPU clocks for a same-page access and five for a page crossing. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 3 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 3 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510dtvcore.c:2006, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` On the fourth clock, dummy-read the indexed address if there is no page carry. On a carry, dummy-read the provisional address on clock four and the corrected address on clock five. Include zero index and 16-bit wrap. Pinned VICE 6510core.c:2628,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ABSXFC-001`.

## FR-MOS6502-OP-NOP-IMM80-001 VIC-20 MOS 6502 undocumented NOP IMM opcode 80

**ID:** FR-MOS6502-OP-NOP-IMM80-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2334, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the immediate byte, discard it and issue no additional data access.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by two. Pinned VICE 6510dtvcore.c:2334, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume two instruction bytes. Pinned VICE 6510core.c:2992,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMM80-001`.

## FR-MOS6502-OP-NOP-IMM82-001 VIC-20 MOS 6502 undocumented NOP IMM opcode 82

**ID:** FR-MOS6502-OP-NOP-IMM82-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2335, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the immediate byte, discard it and issue no additional data access.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by two. Pinned VICE 6510dtvcore.c:2335, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume two instruction bytes. Pinned VICE 6510core.c:2993,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMM82-001`.

## FR-MOS6502-OP-NOP-IMM89-001 VIC-20 MOS 6502 undocumented NOP IMM opcode 89

**ID:** FR-MOS6502-OP-NOP-IMM89-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2336, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the immediate byte, discard it and issue no additional data access.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by two. Pinned VICE 6510dtvcore.c:2336, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume two instruction bytes. Pinned VICE 6510core.c:2994,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMM89-001`.

## FR-MOS6502-OP-NOP-IMMC2-001 VIC-20 MOS 6502 undocumented NOP IMM opcode C2

**ID:** FR-MOS6502-OP-NOP-IMMC2-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2337, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the immediate byte, discard it and issue no additional data access.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by two. Pinned VICE 6510dtvcore.c:2337, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume two instruction bytes. Pinned VICE 6510core.c:2995,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMMC2-001`.

## FR-MOS6502-OP-NOP-IMME2-001 VIC-20 MOS 6502 undocumented NOP IMM opcode E2

**ID:** FR-MOS6502-OP-NOP-IMME2-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2338, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the immediate byte, discard it and issue no additional data access.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by two. Pinned VICE 6510dtvcore.c:2338, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume two instruction bytes. Pinned VICE 6510core.c:2996,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMME2-001`.

## FR-MOS6502-OP-NOP-IMP-001 VIC-20 6502 NOP implied ($EA)

**ID:** FR-MOS6502-OP-NOP-IMP-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1993 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636.

### Acceptance criteria

- `ac-body` Preserve A, X, Y, S and status. After the instruction fetch, issue no additional operand data access or write from the instruction body.
- `ac-pc` Advance PC by one with 16-bit address wrap.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by one. The mapped fetch still reads the following byte at clock two. Pinned VICE 6510dtvcore.c:1993, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume one instruction byte. Pinned VICE 6510core.c:3392,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMP-001`.

## FR-MOS6502-OP-NOP-IMP1A-001 VIC-20 MOS 6502 undocumented NOP IMP opcode 1A

**ID:** FR-MOS6502-OP-NOP-IMP1A-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1987, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After the normal fetch, issue no additional data access.
- `ac-timing` Advance PC by 1 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by one. The mapped fetch still reads the following byte at clock two. Pinned VICE 6510dtvcore.c:1987, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume one instruction byte. Pinned VICE 6510core.c:2610,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMP1A-001`.

## FR-MOS6502-OP-NOP-IMP3A-001 VIC-20 MOS 6502 undocumented NOP IMP opcode 3A

**ID:** FR-MOS6502-OP-NOP-IMP3A-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1988, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After the normal fetch, issue no additional data access.
- `ac-timing` Advance PC by 1 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by one. The mapped fetch still reads the following byte at clock two. Pinned VICE 6510dtvcore.c:1988, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume one instruction byte. Pinned VICE 6510core.c:2611,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMP3A-001`.

## FR-MOS6502-OP-NOP-IMP5A-001 VIC-20 MOS 6502 undocumented NOP IMP opcode 5A

**ID:** FR-MOS6502-OP-NOP-IMP5A-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1989, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After the normal fetch, issue no additional data access.
- `ac-timing` Advance PC by 1 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by one. The mapped fetch still reads the following byte at clock two. Pinned VICE 6510dtvcore.c:1989, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume one instruction byte. Pinned VICE 6510core.c:2612,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMP5A-001`.

## FR-MOS6502-OP-NOP-IMP7A-001 VIC-20 MOS 6502 undocumented NOP IMP opcode 7A

**ID:** FR-MOS6502-OP-NOP-IMP7A-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1990, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After the normal fetch, issue no additional data access.
- `ac-timing` Advance PC by 1 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by one. The mapped fetch still reads the following byte at clock two. Pinned VICE 6510dtvcore.c:1990, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume one instruction byte. Pinned VICE 6510core.c:2613,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMP7A-001`.

## FR-MOS6502-OP-NOP-IMPDA-001 VIC-20 MOS 6502 undocumented NOP IMP opcode DA

**ID:** FR-MOS6502-OP-NOP-IMPDA-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1991, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After the normal fetch, issue no additional data access.
- `ac-timing` Advance PC by 1 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by one. The mapped fetch still reads the following byte at clock two. Pinned VICE 6510dtvcore.c:1991, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume one instruction byte. Pinned VICE 6510core.c:2614,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMPDA-001`.

## FR-MOS6502-OP-NOP-IMPFA-001 VIC-20 MOS 6502 undocumented NOP IMP opcode FA

**ID:** FR-MOS6502-OP-NOP-IMPFA-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1992, 468 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After the normal fetch, issue no additional data access.
- `ac-timing` Advance PC by 1 bytes modulo 65536. Use 2 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After two fetch clocks, retire with no body read and advance PC by one. The mapped fetch still reads the following byte at clock two. Pinned VICE 6510dtvcore.c:1992, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Retire after the two fetch clocks with no body read. Consume one instruction byte. Pinned VICE 6510core.c:2615,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-IMPFA-001`.

## FR-MOS6502-OP-NOP-ZP04-001 VIC-20 MOS 6502 undocumented NOP ZP opcode 04

**ID:** FR-MOS6502-OP-NOP-ZP04-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1895, 555 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the operand byte, issue one dummy read at its zero-page address and add one clock.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After the two fetch clocks, call the dummy handler at the zero-page operand on clock three. Pinned VICE 6510dtvcore.c:1895, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Advance a third clock without a data callback at the zero-page operand address. The dispatch uses NOOP(1, 2), independent of the operand. Pinned VICE 6510core.c:2507,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ZP04-001`.

## FR-MOS6502-OP-NOP-ZP44-001 VIC-20 MOS 6502 undocumented NOP ZP opcode 44

**ID:** FR-MOS6502-OP-NOP-ZP44-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1896, 555 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the operand byte, issue one dummy read at its zero-page address and add one clock.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After the two fetch clocks, call the dummy handler at the zero-page operand on clock three. Pinned VICE 6510dtvcore.c:1896, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Advance a third clock without a data callback at the zero-page operand address. The dispatch uses NOOP(1, 2), independent of the operand. Pinned VICE 6510core.c:2508,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ZP44-001`.

## FR-MOS6502-OP-NOP-ZP64-001 VIC-20 MOS 6502 undocumented NOP ZP opcode 64

**ID:** FR-MOS6502-OP-NOP-ZP64-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1897, 555 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the operand byte, issue one dummy read at its zero-page address and add one clock.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` After the two fetch clocks, call the dummy handler at the zero-page operand on clock three. Pinned VICE 6510dtvcore.c:1897, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Advance a third clock without a data callback at the zero-page operand address. The dispatch uses NOOP(1, 2), independent of the operand. Pinned VICE 6510core.c:2509,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ZP64-001`.

## FR-MOS6502-OP-NOP-ZPX14-001 VIC-20 MOS 6502 undocumented NOP ZPX opcode 14

**ID:** FR-MOS6502-OP-NOP-ZPX14-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1958, 583 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the operand, issue a dummy read at the unindexed zero-page address, add one clock, issue a dummy read at the indexed zero-page address, then add one clock. Wrap the indexed address modulo 256.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` Call the dummy handler at the unindexed operand on clock three and at (operand+X) modulo 256 on clock four. Include X=0, unequal same-page addresses, and wrap. Pinned VICE 6510dtvcore.c:1958, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Call the dummy handler at the unindexed zero-page operand and then at (operand+X) modulo 256, both before the third clock advances. Retire after the fourth clock. Include X=0, unequal same-page addresses, and zero-page wrap. Pinned VICE 6510core.c:2577,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ZPX14-001`.

## FR-MOS6502-OP-NOP-ZPX34-001 VIC-20 MOS 6502 undocumented NOP ZPX opcode 34

**ID:** FR-MOS6502-OP-NOP-ZPX34-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1959, 583 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the operand, issue a dummy read at the unindexed zero-page address, add one clock, issue a dummy read at the indexed zero-page address, then add one clock. Wrap the indexed address modulo 256.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` Call the dummy handler at the unindexed operand on clock three and at (operand+X) modulo 256 on clock four. Include X=0, unequal same-page addresses, and wrap. Pinned VICE 6510dtvcore.c:1959, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Call the dummy handler at the unindexed zero-page operand and then at (operand+X) modulo 256, both before the third clock advances. Retire after the fourth clock. Include X=0, unequal same-page addresses, and zero-page wrap. Pinned VICE 6510core.c:2578,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ZPX34-001`.

## FR-MOS6502-OP-NOP-ZPX54-001 VIC-20 MOS 6502 undocumented NOP ZPX opcode 54

**ID:** FR-MOS6502-OP-NOP-ZPX54-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1960, 583 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the operand, issue a dummy read at the unindexed zero-page address, add one clock, issue a dummy read at the indexed zero-page address, then add one clock. Wrap the indexed address modulo 256.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` Call the dummy handler at the unindexed operand on clock three and at (operand+X) modulo 256 on clock four. Include X=0, unequal same-page addresses, and wrap. Pinned VICE 6510dtvcore.c:1960, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Call the dummy handler at the unindexed zero-page operand and then at (operand+X) modulo 256, both before the third clock advances. Retire after the fourth clock. Include X=0, unequal same-page addresses, and zero-page wrap. Pinned VICE 6510core.c:2579,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ZPX54-001`.

## FR-MOS6502-OP-NOP-ZPX74-001 VIC-20 MOS 6502 undocumented NOP ZPX opcode 74

**ID:** FR-MOS6502-OP-NOP-ZPX74-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1961, 583 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the operand, issue a dummy read at the unindexed zero-page address, add one clock, issue a dummy read at the indexed zero-page address, then add one clock. Wrap the indexed address modulo 256.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` Call the dummy handler at the unindexed operand on clock three and at (operand+X) modulo 256 on clock four. Include X=0, unequal same-page addresses, and wrap. Pinned VICE 6510dtvcore.c:1961, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Call the dummy handler at the unindexed zero-page operand and then at (operand+X) modulo 256, both before the third clock advances. Retire after the fourth clock. Include X=0, unequal same-page addresses, and zero-page wrap. Pinned VICE 6510core.c:2580,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ZPX74-001`.

## FR-MOS6502-OP-NOP-ZPXD4-001 VIC-20 MOS 6502 undocumented NOP ZPX opcode D4

**ID:** FR-MOS6502-OP-NOP-ZPXD4-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1962, 583 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the operand, issue a dummy read at the unindexed zero-page address, add one clock, issue a dummy read at the indexed zero-page address, then add one clock. Wrap the indexed address modulo 256.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` Call the dummy handler at the unindexed operand on clock three and at (operand+X) modulo 256 on clock four. Include X=0, unequal same-page addresses, and wrap. Pinned VICE 6510dtvcore.c:1962, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Call the dummy handler at the unindexed zero-page operand and then at (operand+X) modulo 256, both before the third clock advances. Retire after the fourth clock. Include X=0, unequal same-page addresses, and zero-page wrap. Pinned VICE 6510core.c:2581,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ZPXD4-001`.

## FR-MOS6502-OP-NOP-ZPXF4-001 VIC-20 MOS 6502 undocumented NOP ZPX opcode F4

**ID:** FR-MOS6502-OP-NOP-ZPXF4-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1963, 583 and fetch table 1689.

### Acceptance criteria

- `ac-state` Discard data read by this instruction. Preserve A, X, Y, SP and all status flags. Issue no writes.
- `ac-bus` After fetching the operand, issue a dummy read at the unindexed zero-page address, add one clock, issue a dummy read at the indexed zero-page address, then add one clock. Wrap the indexed address modulo 256.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 CPU clocks. Count intrinsic CPU clocks separately from machine-level wait or bus arbitration.
- `ac-shared-fetch-path` When the VIC-20 does not have a translated window, issue its 2 mapped fetch reads on successive clocks, including the following-byte read for implied NOP. For an active stock KERNAL window below the exclusive FFFD limit, consume the same number of clocks without mapped fetch callbacks. The little-endian VICE packed path captures the three instruction bytes before the opcode clock closes. The scalar VICE path reads direct bytes during their respective clocks. The stock 1541 map for this reference uses zero direct-fetch limits and 2 mapped fetch clocks. Pinned VICE vic20cpu.c:114-162, mainviccpu.c:74-80 and drive/iec/memiec.c:136-174.
- `ac-vic20-nop-body` Call the dummy handler at the unindexed operand on clock three and at (operand+X) modulo 256 on clock four. Include X=0, unequal same-page addresses, and wrap. Pinned VICE 6510dtvcore.c:1963, 466-513,548-588,1348-1354.
- `ac-1541-nop-body` Call the dummy handler at the unindexed zero-page operand and then at (operand+X) modulo 256, both before the third clock advances. Retire after the fourth clock. Include X=0, unequal same-page addresses, and zero-page wrap. Pinned VICE 6510core.c:2582,556-561,622-625,1447-1465.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-NOP-ZPXF4-001`.

## FR-MOS6502-OP-LAS-ABSY-001 VIC-20 MOS 6502 LAS ABSY opcode BB

**ID:** FR-MOS6502-OP-LAS-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2562 and 1222.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Compute original SP AND operand and place the byte in A, X and SP. Preserve Y.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Keep A, X and SP unchanged through the VIC-20 final data clock. After it, assign all three from original SP AND input, then set N/Z and advance PC. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2562,1222-1244 and 1541 6510core.c:3220,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LAS-ABSY-001`.

## FR-MOS6502-OP-LAX-ABS-001 VIC-20 MOS 6502 LAX ABS opcode AF

**ID:** FR-MOS6502-OP-LAX-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2518 and 1231.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Place the operand in both A and X and preserve Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign only X on the VIC-20 final data transfer. After that clock copy X into A, then set N/Z and advance PC. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2518,1222-1244 and 1541 6510core.c:3176,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LAX-ABS-001`.

## FR-MOS6502-OP-LAX-ABSY-001 VIC-20 MOS 6502 LAX ABSY opcode BF

**ID:** FR-MOS6502-OP-LAX-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2578 and 1231.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Place the operand in both A and X and preserve Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign only X on the VIC-20 final data transfer. After that clock copy X into A, then set N/Z and advance PC. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2578,1222-1244 and 1541 6510core.c:3236,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LAX-ABSY-001`.

## FR-MOS6502-OP-LAX-INDX-001 VIC-20 MOS 6502 LAX INDX opcode A3

**ID:** FR-MOS6502-OP-LAX-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2470 and 1231.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low then high from successive zero-page addresses starting at operand plus original X, with both pointer addresses wrapped modulo 256. Then read data at the resulting 16-bit little-endian address. Advance the clock after each of the four body reads. Issue no writes.
- `ac-state` Place the operand in both A and X and preserve Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 6 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign only X on the VIC-20 final data transfer. After that clock copy X into A, then set N/Z and advance PC. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2470,1222-1244 and 1541 6510core.c:3128,1303-1347.
- `ac-drive-read-clocks` In the 1541 core, the four body reads occur in source order in slot six after a grouped advance of three clocks. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LAX-INDX-001`.

## FR-MOS6502-OP-LAX-INDY-001 VIC-20 MOS 6502 LAX INDY opcode B3

**ID:** FR-MOS6502-OP-LAX-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2530 and 1231.

### Acceptance criteria

- `ac-bus` Read pointer low then high from the zero-page operand address and its successor modulo 256. Add original Y. On low-byte overflow, dummy-read the original pointer high page with the indexed low byte before reading the final data. On the same page, omit that dummy access. Read the final data at the indexed address modulo 65536. Advance one clock after each pointer read and after the crossing dummy read, if any. Issue no writes.
- `ac-state` Place the operand in both A and X and preserve Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 5 intrinsic CPU clocks on the same page or 6 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign only X on the VIC-20 final data transfer. After that clock copy X into A, then set N/Z and advance PC. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2530,1222-1244 and 1541 6510core.c:3188,1303-1347.
- `ac-drive-read-clocks` In the 1541 core pointer low and high both read in slot five. On a same-page path the data callback shares that slot. On a carry the provisional dummy and corrected data both occur in slot six. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LAX-INDY-001`.

## FR-MOS6502-OP-LAX-ZP-001 VIC-20 MOS 6502 LAX ZP opcode A7

**ID:** FR-MOS6502-OP-LAX-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2486 and 1231.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Place the operand in both A and X and preserve Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign only X on the VIC-20 final data transfer. After that clock copy X into A, then set N/Z and advance PC. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2486,1222-1244 and 1541 6510core.c:3144,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LAX-ZP-001`.

## FR-MOS6502-OP-LAX-ZPY-001 VIC-20 MOS 6502 LAX ZPY opcode B7

**ID:** FR-MOS6502-OP-LAX-ZPY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2546 and 1231.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original Y modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-state` Place the operand in both A and X and preserve Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign only X on the VIC-20 final data transfer. After that clock copy X into A, then set N/Z and advance PC. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2546,1222-1244 and 1541 6510core.c:3204,1303-1347.
- `ac-drive-read-clocks` The 1541 issues base dummy and wrapped data reads both on slot three and spends the fourth clock before advancing PC. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LAX-ZPY-001`.

## FR-MOS6502-OP-LDX-ABS-001 VIC-20 MOS 6502 LDX ABS opcode AE

**ID:** FR-MOS6502-OP-LDX-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2514 and 1239.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Place the operand in X and preserve A, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign X on the final data transfer on VIC-20. Finish N/Z and PC after that clock. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2514,1222-1244 and 1541 6510core.c:3172,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDX-ABS-001`.

## FR-MOS6502-OP-LDX-ABSY-001 VIC-20 MOS 6502 LDX ABSY opcode BE

**ID:** FR-MOS6502-OP-LDX-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2574 and 1239.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Place the operand in X and preserve A, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign X on the final data transfer on VIC-20. Finish N/Z and PC after that clock. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2574,1222-1244 and 1541 6510core.c:3232,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDX-ABSY-001`.

## FR-MOS6502-OP-LDX-IMM-001 VIC-20 6502 LDX immediate ($A2)

**ID:** FR-MOS6502-OP-LDX-IMM-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2466 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636.

### Acceptance criteria

- `ac-load` Copy the second instruction byte to X. Issue no separate operand data read in the instruction body.
- `ac-flags` Set N to bit 7 of X and Z iff X is zero. Preserve the other registers and status flags.
- `ac-pc` Advance PC by two, with the next instruction address wrapping at the 16-bit boundary.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign X from the fetched operand after the two fetch clocks, then set N/Z and advance PC. Issue no separate data read. The 1541 also commits the immediate result and N/Z after both fetch clocks, without a body read. Pinned VIC-20 6510dtvcore.c:2466,1222-1244 and 1541 6510core.c:3124,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDX-IMM-001`.

## FR-MOS6502-OP-LDX-ZP-001 VIC-20 MOS 6502 LDX ZP opcode A6

**ID:** FR-MOS6502-OP-LDX-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2482 and 1239.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Place the operand in X and preserve A, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign X on the final data transfer on VIC-20. Finish N/Z and PC after that clock. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2482,1222-1244 and 1541 6510core.c:3140,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDX-ZP-001`.

## FR-MOS6502-OP-LDX-ZPY-001 VIC-20 MOS 6502 LDX ZPY opcode B6

**ID:** FR-MOS6502-OP-LDX-ZPY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2542 and 1239.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original Y modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-state` Place the operand in X and preserve A, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign X on the final data transfer on VIC-20. Finish N/Z and PC after that clock. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2542,1222-1244 and 1541 6510core.c:3200,1303-1347.
- `ac-drive-read-clocks` The 1541 issues base dummy and wrapped data reads both on slot three and spends the fourth clock before advancing PC. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDX-ZPY-001`.

## FR-MOS6502-OP-LDY-ABS-001 VIC-20 MOS 6502 LDY ABS opcode AC

**ID:** FR-MOS6502-OP-LDY-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2506 and 1239.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Place the operand in Y and preserve A, X and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign Y on the final data transfer on VIC-20. Finish N/Z and PC after that clock. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2506,1222-1244 and 1541 6510core.c:3164,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDY-ABS-001`.

## FR-MOS6502-OP-LDY-ABSX-001 VIC-20 MOS 6502 LDY ABSX opcode BC

**ID:** FR-MOS6502-OP-LDY-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2566 and 1239.

### Acceptance criteria

- `ac-bus` Add original X to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Place the operand in Y and preserve A, X and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign Y on the final data transfer on VIC-20. Finish N/Z and PC after that clock. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2566,1222-1244 and 1541 6510core.c:3224,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDY-ABSX-001`.

## FR-MOS6502-OP-LDY-IMM-001 VIC-20 6502 LDY immediate ($A0)

**ID:** FR-MOS6502-OP-LDY-IMM-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2458 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636.

### Acceptance criteria

- `ac-load` Copy the second instruction byte to Y. Issue no separate operand data read in the instruction body.
- `ac-flags` Set N to bit 7 of Y and Z iff Y is zero. Preserve the other registers and status flags.
- `ac-pc` Advance PC by two, with the next instruction address wrapping at the 16-bit boundary.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign Y from the fetched operand after the two fetch clocks, then set N/Z and advance PC. Issue no separate data read. The 1541 also commits the immediate result and N/Z after both fetch clocks, without a body read. Pinned VIC-20 6510dtvcore.c:2458,1222-1244 and 1541 6510core.c:3116,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDY-IMM-001`.

## FR-MOS6502-OP-LDY-ZP-001 VIC-20 MOS 6502 LDY ZP opcode A4

**ID:** FR-MOS6502-OP-LDY-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2474 and 1239.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Place the operand in Y and preserve A, X and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign Y on the final data transfer on VIC-20. Finish N/Z and PC after that clock. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2474,1222-1244 and 1541 6510core.c:3132,1303-1347.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDY-ZP-001`.

## FR-MOS6502-OP-LDY-ZPX-001 VIC-20 MOS 6502 LDY ZPX opcode B4

**ID:** FR-MOS6502-OP-LDY-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2534 and 1239.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original X modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-state` Place the operand in Y and preserve A, X and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Assign Y on the final data transfer on VIC-20. Finish N/Z and PC after that clock. On 1541 assign the destination registers and N/Z after the final data callback and before its final CLK_ADD. Advance PC after those clocks. Pinned VIC-20 6510dtvcore.c:2534,1222-1244 and 1541 6510core.c:3192,1303-1347.
- `ac-drive-read-clocks` The 1541 issues base dummy and wrapped data reads both on slot three and spends the fourth clock before advancing PC. Pinned 6510core.c:549-625,1303-1347.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LDY-ZPX-001`.

## FR-MOS6502-OP-AND-ABS-001 VIC-20 MOS 6502 AND ABS opcode 2D

**ID:** FR-MOS6502-OP-AND-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2066 and 781.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Set A to the bitwise AND of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A AND data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2066,781,948,1090,1136,1339 and 1541 6510core.c:2690,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-AND-ABS-001`.

## FR-MOS6502-OP-AND-ABSX-001 VIC-20 MOS 6502 AND ABSX opcode 3D

**ID:** FR-MOS6502-OP-AND-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2114 and 781.

### Acceptance criteria

- `ac-bus` Add original X to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Set A to the bitwise AND of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A AND data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2114,781,948,1090,1136,1339 and 1541 6510core.c:2742,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-AND-ABSX-001`.

## FR-MOS6502-OP-AND-ABSY-001 VIC-20 MOS 6502 AND ABSY opcode 39

**ID:** FR-MOS6502-OP-AND-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2106 and 781.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Set A to the bitwise AND of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A AND data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2106,781,948,1090,1136,1339 and 1541 6510core.c:2734,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-AND-ABSY-001`.

## FR-MOS6502-OP-AND-IMM-001 VIC-20 MOS 6502 AND IMM opcode 29

**ID:** FR-MOS6502-OP-AND-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2054 and 781.

### Acceptance criteria

- `ac-bus` Use the immediate byte from instruction fetch and issue no further data read. Issue no writes.
- `ac-state` Set A to the bitwise AND of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A AND data in A and derive N/Z from that byte. On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. Advance PC by two bytes after the result is committed. Pinned VIC-20 6510dtvcore.c:2054,781,948,1090,1136,1339 and 1541 6510core.c:2678,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-AND-IMM-001`.

## FR-MOS6502-OP-AND-INDX-001 VIC-20 MOS 6502 AND INDX opcode 21

**ID:** FR-MOS6502-OP-AND-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2026 and 781.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low then high from successive zero-page addresses starting at operand plus original X, with both pointer addresses wrapped modulo 256. Then read data at the resulting 16-bit little-endian address. Advance the clock after each of the four body reads. Issue no writes.
- `ac-state` Set A to the bitwise AND of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 6 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A AND data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2026,781,948,1090,1136,1339 and 1541 6510core.c:2648,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` In the 1541 core, the four body reads occur in source order in slot six after a grouped advance of three clocks. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-AND-INDX-001`.

## FR-MOS6502-OP-AND-INDY-001 VIC-20 MOS 6502 AND INDY opcode 31

**ID:** FR-MOS6502-OP-AND-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2082 and 781.

### Acceptance criteria

- `ac-bus` Read pointer low then high from the zero-page operand address and its successor modulo 256. Add original Y. On low-byte overflow, dummy-read the original pointer high page with the indexed low byte before reading the final data. On the same page, omit that dummy access. Read the final data at the indexed address modulo 65536. Advance one clock after each pointer read and after the crossing dummy read, if any. Issue no writes.
- `ac-state` Set A to the bitwise AND of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 5 intrinsic CPU clocks on the same page or 6 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A AND data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2082,781,948,1090,1136,1339 and 1541 6510core.c:2706,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` In the 1541 core pointer low and high both read in slot five. On a same-page path the data callback shares that slot. On a carry the provisional dummy and corrected data both occur in slot six. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-AND-INDY-001`.

## FR-MOS6502-OP-AND-ZP-001 VIC-20 MOS 6502 AND ZP opcode 25

**ID:** FR-MOS6502-OP-AND-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2038 and 781.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Set A to the bitwise AND of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A AND data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2038,781,948,1090,1136,1339 and 1541 6510core.c:2662,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-AND-ZP-001`.

## FR-MOS6502-OP-AND-ZPX-001 VIC-20 MOS 6502 AND ZPX opcode 35

**ID:** FR-MOS6502-OP-AND-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2090 and 781.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original X modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-state` Set A to the bitwise AND of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A AND data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2090,781,948,1090,1136,1339 and 1541 6510core.c:2714,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` The 1541 issues base dummy and wrapped data reads both on slot three and spends the fourth clock before advancing PC. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-AND-ZPX-001`.

## FR-MOS6502-OP-BIT-ABS-001 VIC-20 MOS 6502 BIT ABS opcode 2C

**ID:** FR-MOS6502-OP-BIT-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2062 and 948.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Set N and V from operand bits 7 and 6 and set Z iff original A AND operand is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set N and V from operand bits 7 and 6, and Z iff A AND data is zero. Preserve A and carry. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 apply the flags after its final CLK_ADD. If operand bit 6 is zero, rotate the drive to the current clock and clear the pending byte-ready SO edge through LOCAL_SET_OVERFLOW(0). A set operand bit 6 does not invoke that clearing branch. Pinned VIC-20 6510dtvcore.c:2062,781,948,1090,1136,1339 and 1541 6510core.c:2686,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BIT-ABS-001`.

## FR-MOS6502-OP-BIT-ZP-001 VIC-20 MOS 6502 BIT ZP opcode 24

**ID:** FR-MOS6502-OP-BIT-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2034 and 948.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Set N and V from operand bits 7 and 6 and set Z iff original A AND operand is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set N and V from operand bits 7 and 6, and Z iff A AND data is zero. Preserve A and carry. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 apply the flags after its final CLK_ADD. If operand bit 6 is zero, rotate the drive to the current clock and clear the pending byte-ready SO edge through LOCAL_SET_OVERFLOW(0). A set operand bit 6 does not invoke that clearing branch. Pinned VIC-20 6510dtvcore.c:2034,781,948,1090,1136,1339 and 1541 6510core.c:2658,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BIT-ZP-001`.

## FR-MOS6502-OP-CMP-ABS-001 VIC-20 MOS 6502 CMP ABS opcode CD

**ID:** FR-MOS6502-OP-CMP-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2630 and 1090.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original A for flags only. Set C iff the unsigned A value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when A is at least the data byte, and set N/Z from the low byte of A minus data. Preserve A. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2630,781,948,1090,1136,1339 and 1541 6510core.c:3290,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CMP-ABS-001`.

## FR-MOS6502-OP-CMP-ABSX-001 VIC-20 MOS 6502 CMP ABSX opcode DD

**ID:** FR-MOS6502-OP-CMP-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2678 and 1090.

### Acceptance criteria

- `ac-bus` Add original X to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original A for flags only. Set C iff the unsigned A value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when A is at least the data byte, and set N/Z from the low byte of A minus data. Preserve A. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2678,781,948,1090,1136,1339 and 1541 6510core.c:3342,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CMP-ABSX-001`.

## FR-MOS6502-OP-CMP-ABSY-001 VIC-20 MOS 6502 CMP ABSY opcode D9

**ID:** FR-MOS6502-OP-CMP-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2670 and 1090.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original A for flags only. Set C iff the unsigned A value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when A is at least the data byte, and set N/Z from the low byte of A minus data. Preserve A. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2670,781,948,1090,1136,1339 and 1541 6510core.c:3334,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CMP-ABSY-001`.

## FR-MOS6502-OP-CMP-IMM-001 VIC-20 MOS 6502 CMP IMM opcode C9

**ID:** FR-MOS6502-OP-CMP-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2614 and 1090.

### Acceptance criteria

- `ac-bus` Use the immediate byte from instruction fetch and issue no further data read. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original A for flags only. Set C iff the unsigned A value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when A is at least the data byte, and set N/Z from the low byte of A minus data. Preserve A. On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. Advance PC by two bytes after the result is committed. Pinned VIC-20 6510dtvcore.c:2614,781,948,1090,1136,1339 and 1541 6510core.c:3274,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CMP-IMM-001`.

## FR-MOS6502-OP-CMP-INDX-001 VIC-20 MOS 6502 CMP INDX opcode C1

**ID:** FR-MOS6502-OP-CMP-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2586 and 1090.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low then high from successive zero-page addresses starting at operand plus original X, with both pointer addresses wrapped modulo 256. Then read data at the resulting 16-bit little-endian address. Advance the clock after each of the four body reads. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original A for flags only. Set C iff the unsigned A value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 6 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when A is at least the data byte, and set N/Z from the low byte of A minus data. Preserve A. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2586,781,948,1090,1136,1339 and 1541 6510core.c:3244,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` In the 1541 core, the four body reads occur in source order in slot six after a grouped advance of three clocks. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CMP-INDX-001`.

## FR-MOS6502-OP-CMP-INDY-001 VIC-20 MOS 6502 CMP INDY opcode D1

**ID:** FR-MOS6502-OP-CMP-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2646 and 1090.

### Acceptance criteria

- `ac-bus` Read pointer low then high from the zero-page operand address and its successor modulo 256. Add original Y. On low-byte overflow, dummy-read the original pointer high page with the indexed low byte before reading the final data. On the same page, omit that dummy access. Read the final data at the indexed address modulo 65536. Advance one clock after each pointer read and after the crossing dummy read, if any. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original A for flags only. Set C iff the unsigned A value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 5 intrinsic CPU clocks on the same page or 6 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when A is at least the data byte, and set N/Z from the low byte of A minus data. Preserve A. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2646,781,948,1090,1136,1339 and 1541 6510core.c:3306,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` In the 1541 core pointer low and high both read in slot five. On a same-page path the data callback shares that slot. On a carry the provisional dummy and corrected data both occur in slot six. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CMP-INDY-001`.

## FR-MOS6502-OP-CMP-ZP-001 VIC-20 MOS 6502 CMP ZP opcode C5

**ID:** FR-MOS6502-OP-CMP-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2598 and 1090.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original A for flags only. Set C iff the unsigned A value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when A is at least the data byte, and set N/Z from the low byte of A minus data. Preserve A. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2598,781,948,1090,1136,1339 and 1541 6510core.c:3258,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CMP-ZP-001`.

## FR-MOS6502-OP-CMP-ZPX-001 VIC-20 MOS 6502 CMP ZPX opcode D5

**ID:** FR-MOS6502-OP-CMP-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2654 and 1090.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original X modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original A for flags only. Set C iff the unsigned A value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when A is at least the data byte, and set N/Z from the low byte of A minus data. Preserve A. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2654,781,948,1090,1136,1339 and 1541 6510core.c:3314,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` The 1541 issues base dummy and wrapped data reads both on slot three and spends the fourth clock before advancing PC. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CMP-ZPX-001`.

## FR-MOS6502-OP-CPX-ABS-001 VIC-20 MOS 6502 CPX ABS opcode EC

**ID:** FR-MOS6502-OP-CPX-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2727 and 1090.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original X for flags only. Set C iff the unsigned X value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when X is at least the data byte, and set N/Z from the low byte of X minus data. Preserve X. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2727,781,948,1090,1136,1339 and 1541 6510core.c:3400,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CPX-ABS-001`.

## FR-MOS6502-OP-CPX-IMM-001 VIC-20 MOS 6502 CPX IMM opcode E0

**ID:** FR-MOS6502-OP-CPX-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2690 and 1090.

### Acceptance criteria

- `ac-bus` Use the immediate byte from instruction fetch and issue no further data read. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original X for flags only. Set C iff the unsigned X value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when X is at least the data byte, and set N/Z from the low byte of X minus data. Preserve X. On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. Advance PC by two bytes after the result is committed. Pinned VIC-20 6510dtvcore.c:2690,781,948,1090,1136,1339 and 1541 6510core.c:3354,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CPX-IMM-001`.

## FR-MOS6502-OP-CPX-ZP-001 VIC-20 MOS 6502 CPX ZP opcode E4

**ID:** FR-MOS6502-OP-CPX-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2702 and 1090.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original X for flags only. Set C iff the unsigned X value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when X is at least the data byte, and set N/Z from the low byte of X minus data. Preserve X. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2702,781,948,1090,1136,1339 and 1541 6510core.c:3368,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CPX-ZP-001`.

## FR-MOS6502-OP-CPY-ABS-001 VIC-20 MOS 6502 CPY ABS opcode CC

**ID:** FR-MOS6502-OP-CPY-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2626 and 1090.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original Y for flags only. Set C iff the unsigned Y value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when Y is at least the data byte, and set N/Z from the low byte of Y minus data. Preserve Y. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2626,781,948,1090,1136,1339 and 1541 6510core.c:3286,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CPY-ABS-001`.

## FR-MOS6502-OP-CPY-IMM-001 VIC-20 MOS 6502 CPY IMM opcode C0

**ID:** FR-MOS6502-OP-CPY-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2582 and 1090.

### Acceptance criteria

- `ac-bus` Use the immediate byte from instruction fetch and issue no further data read. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original Y for flags only. Set C iff the unsigned Y value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when Y is at least the data byte, and set N/Z from the low byte of Y minus data. Preserve Y. On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. Advance PC by two bytes after the result is committed. Pinned VIC-20 6510dtvcore.c:2582,781,948,1090,1136,1339 and 1541 6510core.c:3240,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CPY-IMM-001`.

## FR-MOS6502-OP-CPY-ZP-001 VIC-20 MOS 6502 CPY ZP opcode C4

**ID:** FR-MOS6502-OP-CPY-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2594 and 1090.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Preserve A, X, Y and SP.
- `ac-flags` Subtract the operand from original Y for flags only. Set C iff the unsigned Y value is at least the operand. Set N from bit 7 of the low result byte and Z iff that byte is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set carry when Y is at least the data byte, and set N/Z from the low byte of Y minus data. Preserve Y. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2594,781,948,1090,1136,1339 and 1541 6510core.c:3254,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CPY-ZP-001`.

## FR-MOS6502-OP-EOR-ABS-001 VIC-20 MOS 6502 EOR ABS opcode 4D

**ID:** FR-MOS6502-OP-EOR-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2170 and 1136.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Set A to the bitwise XOR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A XOR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2170,781,948,1090,1136,1339 and 1541 6510core.c:2800,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-EOR-ABS-001`.

## FR-MOS6502-OP-EOR-ABSX-001 VIC-20 MOS 6502 EOR ABSX opcode 5D

**ID:** FR-MOS6502-OP-EOR-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2218 and 1136.

### Acceptance criteria

- `ac-bus` Add original X to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Set A to the bitwise XOR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A XOR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2218,781,948,1090,1136,1339 and 1541 6510core.c:2861,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-EOR-ABSX-001`.

## FR-MOS6502-OP-EOR-ABSY-001 VIC-20 MOS 6502 EOR ABSY opcode 59

**ID:** FR-MOS6502-OP-EOR-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2210 and 1136.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Set A to the bitwise XOR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A XOR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2210,781,948,1090,1136,1339 and 1541 6510core.c:2853,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-EOR-ABSY-001`.

## FR-MOS6502-OP-EOR-IMM-001 VIC-20 MOS 6502 EOR IMM opcode 49

**ID:** FR-MOS6502-OP-EOR-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2154 and 1136.

### Acceptance criteria

- `ac-bus` Use the immediate byte from instruction fetch and issue no further data read. Issue no writes.
- `ac-state` Set A to the bitwise XOR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A XOR data in A and derive N/Z from that byte. On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. Advance PC by two bytes after the result is committed. Pinned VIC-20 6510dtvcore.c:2154,781,948,1090,1136,1339 and 1541 6510core.c:2784,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-EOR-IMM-001`.

## FR-MOS6502-OP-EOR-INDX-001 VIC-20 MOS 6502 EOR INDX opcode 41

**ID:** FR-MOS6502-OP-EOR-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2130 and 1136.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low then high from successive zero-page addresses starting at operand plus original X, with both pointer addresses wrapped modulo 256. Then read data at the resulting 16-bit little-endian address. Advance the clock after each of the four body reads. Issue no writes.
- `ac-state` Set A to the bitwise XOR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 6 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A XOR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2130,781,948,1090,1136,1339 and 1541 6510core.c:2758,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` In the 1541 core, the four body reads occur in source order in slot six after a grouped advance of three clocks. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-EOR-INDX-001`.

## FR-MOS6502-OP-EOR-INDY-001 VIC-20 MOS 6502 EOR INDY opcode 51

**ID:** FR-MOS6502-OP-EOR-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2186 and 1136.

### Acceptance criteria

- `ac-bus` Read pointer low then high from the zero-page operand address and its successor modulo 256. Add original Y. On low-byte overflow, dummy-read the original pointer high page with the indexed low byte before reading the final data. On the same page, omit that dummy access. Read the final data at the indexed address modulo 65536. Advance one clock after each pointer read and after the crossing dummy read, if any. Issue no writes.
- `ac-state` Set A to the bitwise XOR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 5 intrinsic CPU clocks on the same page or 6 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A XOR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2186,781,948,1090,1136,1339 and 1541 6510core.c:2825,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` In the 1541 core pointer low and high both read in slot five. On a same-page path the data callback shares that slot. On a carry the provisional dummy and corrected data both occur in slot six. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-EOR-INDY-001`.

## FR-MOS6502-OP-EOR-ZP-001 VIC-20 MOS 6502 EOR ZP opcode 45

**ID:** FR-MOS6502-OP-EOR-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2138 and 1136.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Set A to the bitwise XOR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A XOR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2138,781,948,1090,1136,1339 and 1541 6510core.c:2768,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-EOR-ZP-001`.

## FR-MOS6502-OP-EOR-ZPX-001 VIC-20 MOS 6502 EOR ZPX opcode 55

**ID:** FR-MOS6502-OP-EOR-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2194 and 1136.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original X modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-state` Set A to the bitwise XOR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A XOR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2194,781,948,1090,1136,1339 and 1541 6510core.c:2833,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` The 1541 issues base dummy and wrapped data reads both on slot three and spends the fourth clock before advancing PC. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-EOR-ZPX-001`.

## FR-MOS6502-OP-ORA-ABS-001 VIC-20 MOS 6502 ORA ABS opcode 0D

**ID:** FR-MOS6502-OP-ORA-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1934 and 1339.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-state` Set A to the bitwise OR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A OR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:1934,781,948,1090,1136,1339 and 1541 6510core.c:2553,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ORA-ABS-001`.

## FR-MOS6502-OP-ORA-ABSX-001 VIC-20 MOS 6502 ORA ABSX opcode 1D

**ID:** FR-MOS6502-OP-ORA-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2010 and 1339.

### Acceptance criteria

- `ac-bus` Add original X to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Set A to the bitwise OR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A OR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:2010,781,948,1090,1136,1339 and 1541 6510core.c:2632,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ORA-ABSX-001`.

## FR-MOS6502-OP-ORA-ABSY-001 VIC-20 MOS 6502 ORA ABSY opcode 19

**ID:** FR-MOS6502-OP-ORA-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1983 and 1339.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-state` Set A to the bitwise OR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A OR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:1983,781,948,1090,1136,1339 and 1541 6510core.c:2606,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ORA-ABSY-001`.

## FR-MOS6502-OP-ORA-IMM-001 VIC-20 MOS 6502 ORA IMM opcode 09

**ID:** FR-MOS6502-OP-ORA-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1917 and 1339.

### Acceptance criteria

- `ac-bus` Use the immediate byte from instruction fetch and issue no further data read. Issue no writes.
- `ac-state` Set A to the bitwise OR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A OR data in A and derive N/Z from that byte. On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. Advance PC by two bytes after the result is committed. Pinned VIC-20 6510dtvcore.c:1917,781,948,1090,1136,1339 and 1541 6510core.c:2536,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ORA-IMM-001`.

## FR-MOS6502-OP-ORA-INDX-001 VIC-20 MOS 6502 ORA INDX opcode 01

**ID:** FR-MOS6502-OP-ORA-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1850 and 1339.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low then high from successive zero-page addresses starting at operand plus original X, with both pointer addresses wrapped modulo 256. Then read data at the resulting 16-bit little-endian address. Advance the clock after each of the four body reads. Issue no writes.
- `ac-state` Set A to the bitwise OR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 6 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A OR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:1850,781,948,1090,1136,1339 and 1541 6510core.c:2459,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` In the 1541 core, the four body reads occur in source order in slot six after a grouped advance of three clocks. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ORA-INDX-001`.

## FR-MOS6502-OP-ORA-INDY-001 VIC-20 MOS 6502 ORA INDY opcode 11

**ID:** FR-MOS6502-OP-ORA-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1950 and 1339.

### Acceptance criteria

- `ac-bus` Read pointer low then high from the zero-page operand address and its successor modulo 256. Add original Y. On low-byte overflow, dummy-read the original pointer high page with the indexed low byte before reading the final data. On the same page, omit that dummy access. Read the final data at the indexed address modulo 65536. Advance one clock after each pointer read and after the crossing dummy read, if any. Issue no writes.
- `ac-state` Set A to the bitwise OR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 5 intrinsic CPU clocks on the same page or 6 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A OR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:1950,781,948,1090,1136,1339 and 1541 6510core.c:2569,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` In the 1541 core pointer low and high both read in slot five. On a same-page path the data callback shares that slot. On a carry the provisional dummy and corrected data both occur in slot six. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ORA-INDY-001`.

## FR-MOS6502-OP-ORA-ZP-001 VIC-20 MOS 6502 ORA ZP opcode 05

**ID:** FR-MOS6502-OP-ORA-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1901 and 1339.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-state` Set A to the bitwise OR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A OR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:1901,781,948,1090,1136,1339 and 1541 6510core.c:2513,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ORA-ZP-001`.

## FR-MOS6502-OP-ORA-ZPX-001 VIC-20 MOS 6502 ORA ZPX opcode 15

**ID:** FR-MOS6502-OP-ORA-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1967 and 1339.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original X modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-state` Set A to the bitwise OR of original A and operand. Preserve X, Y and SP.
- `ac-flags` Set N from bit 7 of the result and Z iff it is zero. Preserve all other status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Store A OR data in A and derive N/Z from that byte. On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. On 1541 for this memory form update the result or flags after the last data callback and before the final CLK_ADD, then advance PC after it. Pinned VIC-20 6510dtvcore.c:1967,781,948,1090,1136,1339 and 1541 6510core.c:2586,153,802,965,1067-1099,1166,1438.
- `ac-drive-read-clocks` The 1541 issues base dummy and wrapped data reads both on slot three and spends the fourth clock before advancing PC. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ORA-ZPX-001`.

## FR-MOS6502-OP-ADC-ABS-001 VIC-20 MOS 6502 ADC ABS opcode 6D

**ID:** FR-MOS6502-OP-ADC-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2274 and 739.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-binary` With D clear, add A, operand and carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Binary ADC uses A + operand + carry for A, carry, N/Z and signed overflow. Decimal ADC corrects the low nibble when its sum exceeds nine, uses the binary sum for Z and the intermediate corrected-low sum for N and V, then corrects the high nibble when its masked value exceeds $90. Derive carry from the adjusted result. Exercise valid and invalid BCD digits and each reachable correction pair.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2274,739,885,1521 and 1541 6510core.c:2919,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ADC-ABS-001`.

## FR-MOS6502-OP-ADC-ABSX-001 VIC-20 MOS 6502 ADC ABSX opcode 7D

**ID:** FR-MOS6502-OP-ADC-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2322 and 739.

### Acceptance criteria

- `ac-bus` Add original X to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-binary` With D clear, add A, operand and carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Binary ADC uses A + operand + carry for A, carry, N/Z and signed overflow. Decimal ADC corrects the low nibble when its sum exceeds nine, uses the binary sum for Z and the intermediate corrected-low sum for N and V, then corrects the high nibble when its masked value exceeds $90. Derive carry from the adjusted result. Exercise valid and invalid BCD digits and each reachable correction pair.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2322,739,885,1521 and 1541 6510core.c:2980,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ADC-ABSX-001`.

## FR-MOS6502-OP-ADC-ABSY-001 VIC-20 MOS 6502 ADC ABSY opcode 79

**ID:** FR-MOS6502-OP-ADC-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2314 and 739.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-binary` With D clear, add A, operand and carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Binary ADC uses A + operand + carry for A, carry, N/Z and signed overflow. Decimal ADC corrects the low nibble when its sum exceeds nine, uses the binary sum for Z and the intermediate corrected-low sum for N and V, then corrects the high nibble when its masked value exceeds $90. Derive carry from the adjusted result. Exercise valid and invalid BCD digits and each reachable correction pair.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2314,739,885,1521 and 1541 6510core.c:2972,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ADC-ABSY-001`.

## FR-MOS6502-OP-ADC-IMM-001 VIC-20 MOS 6502 ADC IMM opcode 69

**ID:** FR-MOS6502-OP-ADC-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2258 and 739.

### Acceptance criteria

- `ac-bus` Use the immediate byte from instruction fetch and issue no further data read. Issue no writes.
- `ac-binary` With D clear, add A, operand and carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Binary ADC uses A + operand + carry for A, carry, N/Z and signed overflow. Decimal ADC corrects the low nibble when its sum exceeds nine, uses the binary sum for Z and the intermediate corrected-low sum for N and V, then corrects the high nibble when its masked value exceeds $90. Derive carry from the adjusted result. Exercise valid and invalid BCD digits and each reachable correction pair.
- `ac-register-clock-order` On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Advance PC by two after completing the arithmetic. Pinned VIC-20 6510dtvcore.c:2258,739,885,1521 and 1541 6510core.c:2903,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ADC-IMM-001`.

## FR-MOS6502-OP-ADC-INDX-001 VIC-20 MOS 6502 ADC INDX opcode 61

**ID:** FR-MOS6502-OP-ADC-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2234 and 739.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low then high from successive zero-page addresses starting at operand plus original X, with both pointer addresses wrapped modulo 256. Then read data at the resulting 16-bit little-endian address. Advance the clock after each of the four body reads. Issue no writes.
- `ac-binary` With D clear, add A, operand and carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 6 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Binary ADC uses A + operand + carry for A, carry, N/Z and signed overflow. Decimal ADC corrects the low nibble when its sum exceeds nine, uses the binary sum for Z and the intermediate corrected-low sum for N and V, then corrects the high nibble when its masked value exceeds $90. Derive carry from the adjusted result. Exercise valid and invalid BCD digits and each reachable correction pair.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2234,739,885,1521 and 1541 6510core.c:2877,153,758,896,1704.
- `ac-drive-read-clocks` In the 1541 core, the four body reads occur in source order in slot six after a grouped advance of three clocks. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ADC-INDX-001`.

## FR-MOS6502-OP-ADC-INDY-001 VIC-20 MOS 6502 ADC INDY opcode 71

**ID:** FR-MOS6502-OP-ADC-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2290 and 739.

### Acceptance criteria

- `ac-bus` Read pointer low then high from the zero-page operand address and its successor modulo 256. Add original Y. On low-byte overflow, dummy-read the original pointer high page with the indexed low byte before reading the final data. On the same page, omit that dummy access. Read the final data at the indexed address modulo 65536. Advance one clock after each pointer read and after the crossing dummy read, if any. Issue no writes.
- `ac-binary` With D clear, add A, operand and carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 5 intrinsic CPU clocks on the same page or 6 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Binary ADC uses A + operand + carry for A, carry, N/Z and signed overflow. Decimal ADC corrects the low nibble when its sum exceeds nine, uses the binary sum for Z and the intermediate corrected-low sum for N and V, then corrects the high nibble when its masked value exceeds $90. Derive carry from the adjusted result. Exercise valid and invalid BCD digits and each reachable correction pair.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2290,739,885,1521 and 1541 6510core.c:2944,153,758,896,1704.
- `ac-drive-read-clocks` In the 1541 core pointer low and high both read in slot five. On a same-page path the data callback shares that slot. On a carry the provisional dummy and corrected data both occur in slot six. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ADC-INDY-001`.

## FR-MOS6502-OP-ADC-ZP-001 VIC-20 MOS 6502 ADC ZP opcode 65

**ID:** FR-MOS6502-OP-ADC-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2242 and 739.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-binary` With D clear, add A, operand and carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Binary ADC uses A + operand + carry for A, carry, N/Z and signed overflow. Decimal ADC corrects the low nibble when its sum exceeds nine, uses the binary sum for Z and the intermediate corrected-low sum for N and V, then corrects the high nibble when its masked value exceeds $90. Derive carry from the adjusted result. Exercise valid and invalid BCD digits and each reachable correction pair.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2242,739,885,1521 and 1541 6510core.c:2887,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ADC-ZP-001`.

## FR-MOS6502-OP-ADC-ZPX-001 VIC-20 MOS 6502 ADC ZPX opcode 75

**ID:** FR-MOS6502-OP-ADC-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2298 and 739.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original X modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-binary` With D clear, add A, operand and carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Binary ADC uses A + operand + carry for A, carry, N/Z and signed overflow. Decimal ADC corrects the low nibble when its sum exceeds nine, uses the binary sum for Z and the intermediate corrected-low sum for N and V, then corrects the high nibble when its masked value exceeds $90. Derive carry from the adjusted result. Exercise valid and invalid BCD digits and each reachable correction pair.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2298,739,885,1521 and 1541 6510core.c:2952,153,758,896,1704.
- `ac-drive-read-clocks` The 1541 issues base dummy and wrapped data reads both on slot three and spends the fourth clock before advancing PC. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ADC-ZPX-001`.

## FR-MOS6502-OP-ARR-IMM-001 VIC-20 MOS 6502 ARR IMM opcode 6B

**ID:** FR-MOS6502-OP-ARR-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2266 and vice/src/6510dtvcore.c:885.

### Acceptance criteria

- `ac-binary` With D clear, AND original A with the immediate byte and rotate the result right one through incoming carry. Store the rotated byte in A, set N from bit 7 and Z iff zero, set C from bit 6, and set V to the XOR of result bits 6 and 5.
- `ac-decimal` With D set, let T be original A AND immediate and R be T rotated right through incoming carry. Set N from incoming C, Z iff R is zero, and V from bit 6 of R XOR T. If T low nibble plus T bit 0 exceeds five, add six to R low nibble without carrying into its high nibble. If (T AND $F0) plus (T AND $10) exceeds $50, add $60 to the resulting high nibble with byte wrap and set C. Otherwise clear C. Store the corrected R in A. Apply the thresholds to every input byte.
- `ac-preservation` Preserve X, Y, SP and all flags other than N, V, Z and C.
- `ac-bus` Use the fetched immediate byte and issue no additional body data read or write.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 2 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` AND A with the immediate byte and rotate right through incoming carry. Binary C is raw result bit 6, and V is the XOR of raw bits 6 and 5. Decimal N/Z come from the raw rotate, V from bit 6 of the raw-versus-masked difference, and C from the high correction. Correct the low digit when low(masked) plus bit zero exceeds five. Correct the high digit when the masked high nibble plus bit four exceeds $50. Exercise all four low/high correction combinations, including masking and invalid decimal digits.
- `ac-register-clock-order` On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Advance PC by two after completing the arithmetic. Pinned VIC-20 6510dtvcore.c:2266,739,885,1521 and 1541 6510core.c:2911,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ARR-IMM-001`.

## FR-MOS6502-OP-SBC-ABS-001 VIC-20 MOS 6502 SBC ABS opcode ED

**ID:** FR-MOS6502-OP-SBC-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2731 and 1521.

### Acceptance criteria

- `ac-bus` Read once at the address formed from the little-endian operand word. Issue no writes.
- `ac-binary` With D clear, subtract the operand and 1 minus carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Use binary A minus operand minus (1 minus carry input) for C/N/V/Z in either mode. In decimal mode correct the low digit on borrow, propagate that borrow into the high subtraction, and correct the high digit when its subtraction borrows. Store only the corrected byte in A. Exercise all reachable borrow pairs and invalid BCD digits. The $EB encoding follows the same SBC arithmetic.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2731,739,885,1521 and 1541 6510core.c:3404,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBC-ABS-001`.

## FR-MOS6502-OP-SBC-ABSX-001 VIC-20 MOS 6502 SBC ABSX opcode FD

**ID:** FR-MOS6502-OP-SBC-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2779 and 1521.

### Acceptance criteria

- `ac-bus` Add original X to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-binary` With D clear, subtract the operand and 1 minus carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Use binary A minus operand minus (1 minus carry input) for C/N/V/Z in either mode. In decimal mode correct the low digit on borrow, propagate that borrow into the high subtraction, and correct the high digit when its subtraction borrows. Store only the corrected byte in A. Exercise all reachable borrow pairs and invalid BCD digits. The $EB encoding follows the same SBC arithmetic.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2779,739,885,1521 and 1541 6510core.c:3456,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBC-ABSX-001`.

## FR-MOS6502-OP-SBC-ABSY-001 VIC-20 MOS 6502 SBC ABSY opcode F9

**ID:** FR-MOS6502-OP-SBC-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2771 and 1521.

### Acceptance criteria

- `ac-bus` Add original Y to the little-endian operand address. If the low byte overflows, dummy-read the original high page combined with the indexed low byte and add one clock before reading data at the full indexed address. On the same page, read only at the final address. Wrap the final address to 16 bits. Issue no writes.
- `ac-binary` With D clear, subtract the operand and 1 minus carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Use 4 intrinsic CPU clocks on the same page or 5 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Use binary A minus operand minus (1 minus carry input) for C/N/V/Z in either mode. In decimal mode correct the low digit on borrow, propagate that borrow into the high subtraction, and correct the high digit when its subtraction borrows. Store only the corrected byte in A. Exercise all reachable borrow pairs and invalid BCD digits. The $EB encoding follows the same SBC arithmetic.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2771,739,885,1521 and 1541 6510core.c:3448,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBC-ABSY-001`.

## FR-MOS6502-OP-SBC-IMM-001 VIC-20 MOS 6502 SBC IMM opcode E9

**ID:** FR-MOS6502-OP-SBC-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2722 and 1521.

### Acceptance criteria

- `ac-bus` Use the immediate byte from instruction fetch and issue no further data read. Issue no writes.
- `ac-binary` With D clear, subtract the operand and 1 minus carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Use binary A minus operand minus (1 minus carry input) for C/N/V/Z in either mode. In decimal mode correct the low digit on borrow, propagate that borrow into the high subtraction, and correct the high digit when its subtraction borrows. Store only the corrected byte in A. Exercise all reachable borrow pairs and invalid BCD digits. The $EB encoding follows the same SBC arithmetic.
- `ac-register-clock-order` On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Advance PC by two after completing the arithmetic. Pinned VIC-20 6510dtvcore.c:2722,739,885,1521 and 1541 6510core.c:3388,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBC-IMM-001`.

## FR-MOS6502-OP-SBC-IMMEB-001 VIC-20 MOS 6502 SBC IMM opcode EB

**ID:** FR-MOS6502-OP-SBC-IMMEB-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2723 and 1521.

### Acceptance criteria

- `ac-bus` Use the immediate byte from instruction fetch and issue no further data read. Issue no writes.
- `ac-binary` With D clear, subtract the operand and 1 minus carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 2 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Use binary A minus operand minus (1 minus carry input) for C/N/V/Z in either mode. In decimal mode correct the low digit on borrow, propagate that borrow into the high subtraction, and correct the high digit when its subtraction borrows. Store only the corrected byte in A. Exercise all reachable borrow pairs and invalid BCD digits. The $EB encoding follows the same SBC arithmetic.
- `ac-register-clock-order` On both cores use the already fetched immediate byte and apply the result and flags after the two fetch clocks. Issue no extra body read. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Advance PC by two after completing the arithmetic. Pinned VIC-20 6510dtvcore.c:2723,739,885,1521 and 1541 6510core.c:3396,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBC-IMMEB-001`.

## FR-MOS6502-OP-SBC-INDX-001 VIC-20 MOS 6502 SBC INDX opcode E1

**ID:** FR-MOS6502-OP-SBC-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2694 and 1521.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low then high from successive zero-page addresses starting at operand plus original X, with both pointer addresses wrapped modulo 256. Then read data at the resulting 16-bit little-endian address. Advance the clock after each of the four body reads. Issue no writes.
- `ac-binary` With D clear, subtract the operand and 1 minus carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 6 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Use binary A minus operand minus (1 minus carry input) for C/N/V/Z in either mode. In decimal mode correct the low digit on borrow, propagate that borrow into the high subtraction, and correct the high digit when its subtraction borrows. Store only the corrected byte in A. Exercise all reachable borrow pairs and invalid BCD digits. The $EB encoding follows the same SBC arithmetic.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2694,739,885,1521 and 1541 6510core.c:3358,153,758,896,1704.
- `ac-drive-read-clocks` In the 1541 core, the four body reads occur in source order in slot six after a grouped advance of three clocks. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBC-INDX-001`.

## FR-MOS6502-OP-SBC-INDY-001 VIC-20 MOS 6502 SBC INDY opcode F1

**ID:** FR-MOS6502-OP-SBC-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2747 and 1521.

### Acceptance criteria

- `ac-bus` Read pointer low then high from the zero-page operand address and its successor modulo 256. Add original Y. On low-byte overflow, dummy-read the original pointer high page with the indexed low byte before reading the final data. On the same page, omit that dummy access. Read the final data at the indexed address modulo 65536. Advance one clock after each pointer read and after the crossing dummy read, if any. Issue no writes.
- `ac-binary` With D clear, subtract the operand and 1 minus carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 5 intrinsic CPU clocks on the same page or 6 on a crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Use binary A minus operand minus (1 minus carry input) for C/N/V/Z in either mode. In decimal mode correct the low digit on borrow, propagate that borrow into the high subtraction, and correct the high digit when its subtraction borrows. Store only the corrected byte in A. Exercise all reachable borrow pairs and invalid BCD digits. The $EB encoding follows the same SBC arithmetic.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2747,739,885,1521 and 1541 6510core.c:3420,153,758,896,1704.
- `ac-drive-read-clocks` In the 1541 core pointer low and high both read in slot five. On a same-page path the data callback shares that slot. On a carry the provisional dummy and corrected data both occur in slot six. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBC-INDY-001`.

## FR-MOS6502-OP-SBC-ZP-001 VIC-20 MOS 6502 SBC ZP opcode E5

**ID:** FR-MOS6502-OP-SBC-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2706 and 1521.

### Acceptance criteria

- `ac-bus` Read data once from the zero-page address in the operand byte. Issue no writes.
- `ac-binary` With D clear, subtract the operand and 1 minus carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 3 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Use binary A minus operand minus (1 minus carry input) for C/N/V/Z in either mode. In decimal mode correct the low digit on borrow, propagate that borrow into the high subtraction, and correct the high digit when its subtraction borrows. Store only the corrected byte in A. Exercise all reachable borrow pairs and invalid BCD digits. The $EB encoding follows the same SBC arithmetic.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2706,739,885,1521 and 1541 6510core.c:3372,153,758,896,1704.
- `ac-drive-read-clocks` Keep the source-derived body clock count and ordinary or dummy callback for every active addressing path. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBC-ZP-001`.

## FR-MOS6502-OP-SBC-ZPX-001 VIC-20 MOS 6502 SBC ZPX opcode F5

**ID:** FR-MOS6502-OP-SBC-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2755 and 1521.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page address, then read data from its sum with original X modulo 256. Add one clock between the dummy read and the data read. Issue no writes.
- `ac-binary` With D clear, subtract the operand and 1 minus carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-preservation` Preserve X, Y, SP and status flags other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Use 4 intrinsic CPU clocks. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-arithmetic-leaves` Use binary A minus operand minus (1 minus carry input) for C/N/V/Z in either mode. In decimal mode correct the low digit on borrow, propagate that borrow into the high subtraction, and correct the high digit when its subtraction borrows. Store only the corrected byte in A. Exercise all reachable borrow pairs and invalid BCD digits. The $EB encoding follows the same SBC arithmetic.
- `ac-register-clock-order` On VIC-20 write the result or flags only after the final operand clock closes. Preserve all unlisted status flags and registers, then advance PC by the instruction length. The 1541 also applies arithmetic after the final operand clock has elapsed. If the new V is clear, invoke the drive rotation and byte-ready SO-edge discard once during completion. Preserve the ready level. A set V avoids that clearing branch. Pinned VIC-20 6510dtvcore.c:2755,739,885,1521 and 1541 6510core.c:3428,153,758,896,1704.
- `ac-drive-read-clocks` The 1541 issues base dummy and wrapped data reads both on slot three and spends the fourth clock before advancing PC. Pinned 6510core.c:549-625.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBC-ZPX-001`.

## FR-MOS6502-OP-CLC-IMP-001 VIC-20 6502 CLC implied ($18)

**ID:** FR-MOS6502-OP-CLC-IMP-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1979 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636.

### Acceptance criteria

- `ac-flag` Set C to 0 for either incoming value. Preserve all other status bits and A, X, Y and S.
- `ac-pc` Advance PC by one after the implied instruction fetch. Issue no additional body data access or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Clear C. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:1979 and 1541 6510core.c:2602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CLC-IMP-001`.

## FR-MOS6502-OP-CLD-IMP-001 VIC-20 6502 CLD implied ($D8)

**ID:** FR-MOS6502-OP-CLD-IMP-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2666 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636.

### Acceptance criteria

- `ac-flag` Set D to 0 for either incoming value. Preserve all other status bits and A, X, Y and S.
- `ac-pc` Advance PC by one after the implied instruction fetch. Issue no additional body data access or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Clear D. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2666 and 1541 6510core.c:3330.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CLD-IMP-001`.

## FR-MOS6502-OP-CLI-IMP-001 VIC-20 MOS 6502 CLI IMP opcode 58

**ID:** FR-MOS6502-OP-CLI-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2206 and vice/src/6510dtvcore.c:1073.

### Acceptance criteria

- `ac-irq-state` Clear I. If it was set, record the opcode IRQ-enable transition. Leave the transition indicators clear when I is unchanged. Preserve A, X, Y, SP and all other status bits. Issue no body data access.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 2 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Clear I. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2206 and 1541 6510core.c:2849.
- `ac-irq-admission` When CLI changes I from 1 to 0, OPINFO_ENABLES_IRQ delays an otherwise mature pending IRQ for one following instruction. When I is already clear CLI does not add a delay. Pinned 6510dtvcore.c:1073, mainviccpu.c:530, 6510core.c:1052 and drivecpu.c:344.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CLI-IMP-001`.

## FR-MOS6502-OP-CLV-IMP-001 VIC-20 6502 CLV implied ($B8)

**ID:** FR-MOS6502-OP-CLV-IMP-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2550 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636.

### Acceptance criteria

- `ac-flag` Set V to 0 for either incoming value. Preserve all other status bits and A, X, Y and S.
- `ac-pc` Advance PC by one after the implied instruction fetch. Issue no additional body data access or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Clear V. On 1541, rotate the drive to the current CPU clock and discard the SO edge even when incoming V was already clear. Preserve the ready level. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2550 and 1541 6510core.c:3208.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-CLV-IMP-001`.

## FR-MOS6502-OP-DEX-IMP-001 VIC-20 MOS 6502 DEX implied (CA)

**ID:** FR-MOS6502-OP-DEX-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2618 and macro at line 1122.

### Acceptance criteria

- `ac-result` Subtract one from X modulo 256. Preserve all other registers.
- `ac-status` Set N from bit 7 of the resulting X, and set Z iff the result is zero. Preserve all other status bits.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Decrement X modulo 256 and derive N and Z from the result. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2618 and 1541 6510core.c:3278.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DEX-IMP-001`.

## FR-MOS6502-OP-DEY-IMP-001 VIC-20 MOS 6502 DEY implied (88)

**ID:** FR-MOS6502-OP-DEY-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2366 and macro at line 1129.

### Acceptance criteria

- `ac-result` Subtract one from Y modulo 256. Preserve all other registers.
- `ac-status` Set N from bit 7 of the resulting Y, and set Z iff the result is zero. Preserve all other status bits.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Decrement Y modulo 256 and derive N and Z from the result. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2366 and 1541 6510core.c:3024.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DEY-IMP-001`.

## FR-MOS6502-OP-INX-IMP-001 VIC-20 MOS 6502 INX implied (E8)

**ID:** FR-MOS6502-OP-INX-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2718 and macro at line 1155.

### Acceptance criteria

- `ac-result` Add one to X modulo 256. Preserve all other registers.
- `ac-status` Set N from bit 7 of the resulting X, and set Z iff the result is zero. Preserve all other status bits.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Increment X modulo 256 and derive N and Z from the result. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2718 and 1541 6510core.c:3384.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-INX-IMP-001`.

## FR-MOS6502-OP-INY-IMP-001 VIC-20 MOS 6502 INY implied (C8)

**ID:** FR-MOS6502-OP-INY-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2610 and macro at line 1162.

### Acceptance criteria

- `ac-result` Add one to Y modulo 256. Preserve all other registers.
- `ac-status` Set N from bit 7 of the resulting Y, and set Z iff the result is zero. Preserve all other status bits.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Increment Y modulo 256 and derive N and Z from the result. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2610 and 1541 6510core.c:3270.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-INY-IMP-001`.

## FR-MOS6502-OP-SEC-IMP-001 VIC-20 6502 SEC implied ($38)

**ID:** FR-MOS6502-OP-SEC-IMP-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2102 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636.

### Acceptance criteria

- `ac-flag` Set C to 1 for either incoming value. Preserve all other status bits and A, X, Y and S.
- `ac-pc` Advance PC by one after the implied instruction fetch. Issue no additional body data access or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set C. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2102 and 1541 6510core.c:2730.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SEC-IMP-001`.

## FR-MOS6502-OP-SED-IMP-001 VIC-20 6502 SED implied ($F8)

**ID:** FR-MOS6502-OP-SED-IMP-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2767 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636.

### Acceptance criteria

- `ac-flag` Set D to 1 for either incoming value. Preserve all other status bits and A, X, Y and S.
- `ac-pc` Advance PC by one after the implied instruction fetch. Issue no additional body data access or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set D. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2767 and 1541 6510core.c:3444.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SED-IMP-001`.

## FR-MOS6502-OP-SEI-IMP-001 VIC-20 MOS 6502 SEI IMP opcode 78

**ID:** FR-MOS6502-OP-SEI-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2310 and vice/src/6510dtvcore.c:1574.

### Acceptance criteria

- `ac-irq-state` Set I. If it was clear, record the opcode IRQ-disable transition. Leave the transition indicators clear when I is unchanged. Preserve A, X, Y, SP and all other status bits. Issue no body data access.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 2 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Set I. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2310 and 1541 6510core.c:2968.
- `ac-irq-admission` When SEI changes I from 0 to 1, OPINFO_DISABLES_IRQ still permits an otherwise mature IRQ at the next instruction boundary. Leave the marker clear for I already set. Pinned 6510dtvcore.c:390,1574 and 6510core.c:445,1760.
- `ac-irq-allowance-boundary` Retain an active SEI IRQ allowance across same-boundary execution rollback. When NMI wins that boundary, clear the allowance before the next IRQ admission check, preserving the NMI handler entry. Pinned 6510dtvcore.c:357-391 and 6510core.c:432-478.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SEI-IMP-001`.

## FR-MOS6502-OP-TAX-IMP-001 VIC-20 MOS 6502 TAX implied (AA)

**ID:** FR-MOS6502-OP-TAX-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2498 and macro at line 1645.

### Acceptance criteria

- `ac-result` Copy A into X. Preserve the source and all unrelated registers.
- `ac-status` Set N from bit 7 of the resulting X, and set Z iff the result is zero. Preserve all other status bits.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Copy A to X and derive N and Z from the result. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2498 and 1541 6510core.c:3156.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-TAX-IMP-001`.

## FR-MOS6502-OP-TAY-IMP-001 VIC-20 MOS 6502 TAY implied (A8)

**ID:** FR-MOS6502-OP-TAY-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2490 and macro at line 1652.

### Acceptance criteria

- `ac-result` Copy A into Y. Preserve the source and all unrelated registers.
- `ac-status` Set N from bit 7 of the resulting Y, and set Z iff the result is zero. Preserve all other status bits.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Copy A to Y and derive N and Z from the result. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2490 and 1541 6510core.c:3148.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-TAY-IMP-001`.

## FR-MOS6502-OP-TSX-IMP-001 VIC-20 MOS 6502 TSX implied (BA)

**ID:** FR-MOS6502-OP-TSX-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2558 and macro at line 1659.

### Acceptance criteria

- `ac-result` Copy S into X. Preserve the source and all unrelated registers.
- `ac-status` Set N from bit 7 of the resulting X, and set Z iff the result is zero. Preserve all other status bits.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Copy SP to X and derive N and Z from the result. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2558 and 1541 6510core.c:3216.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-TSX-IMP-001`.

## FR-MOS6502-OP-TXA-IMP-001 VIC-20 MOS 6502 TXA implied (8A)

**ID:** FR-MOS6502-OP-TXA-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2370 and macro at line 1666.

### Acceptance criteria

- `ac-result` Copy X into A. Preserve the source and all unrelated registers.
- `ac-status` Set N from bit 7 of the resulting A, and set Z iff the result is zero. Preserve all other status bits.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Copy X to A and derive N and Z from the result. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2370 and 1541 6510core.c:3028.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-TXA-IMP-001`.

## FR-MOS6502-OP-TXS-IMP-001 VIC-20 MOS 6502 TXS implied (9A)

**ID:** FR-MOS6502-OP-TXS-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2430 and macro at line 1673.

### Acceptance criteria

- `ac-result` Copy X into S. Preserve the source and all unrelated registers.
- `ac-status` Preserve every status bit, even if X is zero or has bit 7 set.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Copy X to SP, preserving all flags. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2430 and 1541 6510core.c:3088.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-TXS-IMP-001`.

## FR-MOS6502-OP-TYA-IMP-001 VIC-20 MOS 6502 TYA implied (98)

**ID:** FR-MOS6502-OP-TYA-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2422 and macro at line 1679.

### Acceptance criteria

- `ac-result` Copy Y into A. Preserve the source and all unrelated registers.
- `ac-status` Set N from bit 7 of the resulting A, and set Z iff the result is zero. Preserve all other status bits.
- `ac-completion` Advance PC by one after the instruction fetch, wrapping at 16 bits. The implied body performs no data read or write.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-register-clock-order` Copy Y to A and derive N and Z from the result. Keep every unlisted register and flag unchanged. Apply the operation only after the second fetch clock has closed. Advance PC by one modulo 65536 and issue no body read or write. Pinned VIC-20 6510dtvcore.c:2422 and 1541 6510core.c:3080.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-TYA-IMP-001`.

## FR-MOS6502-OP-SAX-ABS-001 VIC-20 MOS 6502 SAX ABS opcode 8F

**ID:** FR-MOS6502-OP-SAX-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2390 and 1639.

### Acceptance criteria

- `ac-bus` Write once at the little-endian operand address. Issue no body read.
- `ac-store` Write the bitwise AND of original A and X. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Account for 4 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Write to the two-byte operand address, little endian. No addressing read follows the fetch. Store A AND X. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2390 and 1541 6510core.c:3048.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. After clock four, write. STA advances PC before the final clock. STX, STY and SAX advance PC after it, before the write. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SAX-ABS-001`.

## FR-MOS6502-OP-SAX-INDX-001 VIC-20 MOS 6502 SAX INDX opcode 83

**ID:** FR-MOS6502-OP-SAX-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2346 and 1639.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read the pointer low and high bytes from zero-page addresses starting at operand plus original X, wrapping both pointer addresses at 8 bits. Write once at the pointer address and issue no body read at the destination.
- `ac-store` Write the bitwise AND of original A and X. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 6 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Dummy-read the operand in page zero, then load the low and high pointer bytes at (operand + X) and (operand + X + 1) modulo 256. Write through the resulting address, including wrap of the index and wrap between pointer bytes. Store A AND X. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2346 and 1541 6510core.c:3004.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. After three grouped clocks following FETCH, dummy and both pointer callbacks share clock six. After clock six, write. STA advances PC after the pointer reads and before the last clock, SAX after that clock but before the write. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SAX-INDX-001`.

## FR-MOS6502-OP-SAX-ZP-001 VIC-20 MOS 6502 SAX ZP opcode 87

**ID:** FR-MOS6502-OP-SAX-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2362 and 1639.

### Acceptance criteria

- `ac-bus` Write once at the zero-page operand address. Issue no body read.
- `ac-store` Write the bitwise AND of original A and X. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 3 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Write at the fetched zero-page address. No addressing read follows the operand fetch. Store A AND X. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2362 and 1541 6510core.c:3020.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. Write after clock three, then advance PC. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SAX-ZP-001`.

## FR-MOS6502-OP-SAX-ZPY-001 VIC-20 MOS 6502 SAX ZPY opcode 97

**ID:** FR-MOS6502-OP-SAX-ZPY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2418 and 1639.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand, then write once at its sum with original Y modulo 256. The write happens one cycle after the dummy read on VIC-20. On the shared 8502 and 7501/8501 core, ordinary zero-page stores add the two body clocks before both callbacks, while SAX adds them between its dummy read and write.
- `ac-store` Write the bitwise AND of original A and X. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 4 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Read the unindexed zero-page address as a dummy, then write to (operand + Y) modulo 256. Verify index zero, non-wrap and wrap without modifying page one. Store A AND X. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2418 and 1541 6510core.c:3076.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. Dummy-read at the opening of clock three. After clock four, advance PC and write. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SAX-ZPY-001`.

## FR-MOS6502-OP-SHA-ABSY-001 VIC-20 MOS 6502 SHA ABSY opcode 9F

**ID:** FR-MOS6502-OP-SHA-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2454 and vice/src/6510dtvcore.c:1590.

### Acceptance criteria

- `ac-index-bus` Get the little-endian immediate base word. Always perform a dummy read at the original base high page combined with the low byte of base plus original Y, regardless of page crossing.
- `ac-write-leaves` Compute M as original A AND original X AND (base high byte plus one). Without low-byte overflow, write at base plus Y. On overflow, use M as the write-address high byte and the indexed low byte as its low byte. Write M in the ordinary case. If the opcode IRQ-enable marker signals a steal, consume it and write original A AND original X instead, while still using M for any rewritten address high byte. Issue exactly one data write. Preserve SP. Preserve A, X, Y and flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 5 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Always dummy-read the base high byte combined with (base low + Y) modulo 256, including same-page and zero-index paths. The ordinary write uses the full sixteen-bit sum. Use A AND X as the mask source. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2454 and 1541 6510core.c:3112.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after the final write clock. The 1541 groups its callbacks. Advance PC before the dummy read at the opening of clock four. Write after clock five. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.
- `ac-masked-store-carry` Write the mask source AND (unindexed high byte plus one). On low-byte carry replace the effective write address high byte with that masked result, including the zero mask when the base high byte is FF. Without carry leave the sum intact. Stock VIC-20 LOAD_CHECK_BA_LOW routes through its ordinary read handler and does not set the steal marker. The 1541 macros have no BA branch. Pinned 6510dtvcore.c:700-719,1583-1605, mainviccpu.c:232-240 and 6510core.c:671-712,1769-1824.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SHA-ABSY-001`.

## FR-MOS6502-OP-SHA-INDY-001 VIC-20 MOS 6502 SHA INDY opcode 93

**ID:** FR-MOS6502-OP-SHA-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2402 and vice/src/6510dtvcore.c:1583.

### Acceptance criteria

- `ac-index-bus` Get the little-endian base from zero-page pointer low and high bytes at the operand and its successor modulo 256. Always perform a ordinary read at the original base high page combined with the low byte of base plus original Y, regardless of page crossing.
- `ac-write-leaves` Compute M as original A AND original X AND (base high byte plus one). Without low-byte overflow, write at base plus Y. On overflow, use M as the write-address high byte and the indexed low byte as its low byte. Write M in the ordinary case. If the opcode IRQ-enable marker signals a steal, consume it and write original A AND original X instead, while still using M for any rewritten address high byte. Issue exactly one data write. Preserve SP. Preserve A, X, Y and flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Load both pointer bytes in page zero with wrap, then read the provisional uncorrected address even without a page carry. STA uses a dummy callback. SHA uses the ordinary read callback. The ordinary write uses the full sixteen-bit sum. Use A AND X as the mask source. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2402 and 1541 6510core.c:3060.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after the final write clock. The 1541 groups its callbacks. Both pointer callbacks occur at the opening of clock three. Two grouped clocks later, read the provisional address at the opening of clock five. After two further clocks, advance PC and write. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.
- `ac-masked-store-carry` Write the mask source AND (unindexed high byte plus one). On low-byte carry replace the effective write address high byte with that masked result, including the zero mask when the base high byte is FF. Without carry leave the sum intact. Stock VIC-20 LOAD_CHECK_BA_LOW routes through its ordinary read handler and does not set the steal marker. The 1541 macros have no BA branch. Pinned 6510dtvcore.c:700-719,1583-1605, mainviccpu.c:232-240 and 6510core.c:671-712,1769-1824.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SHA-INDY-001`.

## FR-MOS6502-OP-SHS-ABSY-001 VIC-20 MOS 6502 SHS ABSY opcode 9B

**ID:** FR-MOS6502-OP-SHS-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2434 and vice/src/6510dtvcore.c:1600.

### Acceptance criteria

- `ac-index-bus` Get the little-endian immediate base word. Always perform a dummy read at the original base high page combined with the low byte of base plus original Y, regardless of page crossing.
- `ac-write-leaves` Compute M as original A AND original X AND (base high byte plus one). Without low-byte overflow, write at base plus Y. On overflow, use M as the write-address high byte and the indexed low byte as its low byte. Write M in the ordinary case. If the opcode IRQ-enable marker signals a steal, consume it and write original A AND original X instead, while still using M for any rewritten address high byte. Issue exactly one data write. After the write, set SP to original A AND original X. Preserve A, X, Y and flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 5 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Always dummy-read the base high byte combined with (base low + Y) modulo 256, including same-page and zero-index paths. The ordinary write uses the full sixteen-bit sum. Use A AND X as the mask source and copy that unmasked result to SP after the write. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2434 and 1541 6510core.c:3092.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after the final write clock. The 1541 groups its callbacks. Advance PC before the dummy read at the opening of clock four. Write after clock five. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.
- `ac-masked-store-carry` Write the mask source AND (unindexed high byte plus one). On low-byte carry replace the effective write address high byte with that masked result, including the zero mask when the base high byte is FF. Without carry leave the sum intact. Stock VIC-20 LOAD_CHECK_BA_LOW routes through its ordinary read handler and does not set the steal marker. The 1541 macros have no BA branch. Pinned 6510dtvcore.c:700-719,1583-1605, mainviccpu.c:232-240 and 6510core.c:671-712,1769-1824.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SHS-ABSY-001`.

## FR-MOS6502-OP-SHX-ABSY-001 VIC-20 MOS 6502 SHX ABSY opcode 9E

**ID:** FR-MOS6502-OP-SHX-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2450 and vice/src/6510dtvcore.c:1590.

### Acceptance criteria

- `ac-index-bus` Get the little-endian immediate base word. Always perform a dummy read at the original base high page combined with the low byte of base plus original Y, regardless of page crossing.
- `ac-write-leaves` Compute M as original X AND (base high byte plus one). Without low-byte overflow, write at base plus Y. On overflow, use M as the write-address high byte and the indexed low byte as its low byte. Write M in the ordinary case. If the opcode IRQ-enable marker signals a steal, consume it and write original X instead, while still using M for any rewritten address high byte. Issue exactly one data write. Preserve SP. Preserve A, X, Y and flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 5 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Always dummy-read the base high byte combined with (base low + Y) modulo 256, including same-page and zero-index paths. The ordinary write uses the full sixteen-bit sum. Use X as the mask source. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2450 and 1541 6510core.c:3108.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after the final write clock. The 1541 groups its callbacks. Advance PC before the dummy read at the opening of clock four. Write after clock five. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.
- `ac-masked-store-carry` Write the mask source AND (unindexed high byte plus one). On low-byte carry replace the effective write address high byte with that masked result, including the zero mask when the base high byte is FF. Without carry leave the sum intact. Stock VIC-20 LOAD_CHECK_BA_LOW routes through its ordinary read handler and does not set the steal marker. The 1541 macros have no BA branch. Pinned 6510dtvcore.c:700-719,1583-1605, mainviccpu.c:232-240 and 6510core.c:671-712,1769-1824.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SHX-ABSY-001`.

## FR-MOS6502-OP-SHY-ABSX-001 VIC-20 MOS 6502 SHY ABSX opcode 9C

**ID:** FR-MOS6502-OP-SHY-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2442 and vice/src/6510dtvcore.c:1590.

### Acceptance criteria

- `ac-index-bus` Get the little-endian immediate base word. Always perform a dummy read at the original base high page combined with the low byte of base plus original X, regardless of page crossing.
- `ac-write-leaves` Compute M as original Y AND (base high byte plus one). Without low-byte overflow, write at base plus X. On overflow, use M as the write-address high byte and the indexed low byte as its low byte. Write M in the ordinary case. If the opcode IRQ-enable marker signals a steal, consume it and write original Y instead, while still using M for any rewritten address high byte. Issue exactly one data write. Preserve SP. Preserve A, X, Y and flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 5 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Always dummy-read the base high byte combined with (base low + X) modulo 256, including same-page and zero-index paths. The ordinary write uses the full sixteen-bit sum. Use Y as the mask source. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2442 and 1541 6510core.c:3100.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after the final write clock. The 1541 groups its callbacks. Advance PC before the dummy read at the opening of clock four. Write after clock five. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.
- `ac-masked-store-carry` Write the mask source AND (unindexed high byte plus one). On low-byte carry replace the effective write address high byte with that masked result, including the zero mask when the base high byte is FF. Without carry leave the sum intact. Stock VIC-20 LOAD_CHECK_BA_LOW routes through its ordinary read handler and does not set the steal marker. The 1541 macros have no BA branch. Pinned 6510dtvcore.c:700-719,1583-1605, mainviccpu.c:232-240 and 6510core.c:671-712,1769-1824.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SHY-ABSX-001`.

## FR-MOS6502-OP-STA-ABS-001 VIC-20 MOS 6502 STA ABS opcode 8D

**ID:** FR-MOS6502-OP-STA-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2382 and 1639.

### Acceptance criteria

- `ac-bus` Write once at the little-endian operand address. Issue no body read.
- `ac-store` Write original A. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Account for 4 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Write to the two-byte operand address, little endian. No addressing read follows the fetch. Store A unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2382 and 1541 6510core.c:3040.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. After clock four, write. STA advances PC before the final clock. STX, STY and SAX advance PC after it, before the write. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STA-ABS-001`.

## FR-MOS6502-OP-STA-ABSX-001 VIC-20 MOS 6502 STA ABSX opcode 9D

**ID:** FR-MOS6502-OP-STA-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2446 and 1639.

### Acceptance criteria

- `ac-bus` Add original X to the base word and wrap the final address at 16 bits. Always dummy-read the original high byte combined with the low byte of the sum, even if both addresses are the same. Write once at the final address.
- `ac-store` Write original A. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Account for 5 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Always dummy-read the base high byte combined with (base low + X) modulo 256, including same-page and zero-index paths. The ordinary write uses the full sixteen-bit sum. Store A unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2446 and 1541 6510core.c:3104.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. Advance PC before the dummy read at the opening of clock four. Write after clock five. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STA-ABSX-001`.

## FR-MOS6502-OP-STA-ABSY-001 VIC-20 MOS 6502 STA ABSY opcode 99

**ID:** FR-MOS6502-OP-STA-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2426 and 1639.

### Acceptance criteria

- `ac-bus` Add original Y to the base word and wrap the final address at 16 bits. Always dummy-read the original high byte combined with the low byte of the sum, even if both addresses are the same. Write once at the final address.
- `ac-store` Write original A. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Account for 5 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Always dummy-read the base high byte combined with (base low + Y) modulo 256, including same-page and zero-index paths. The ordinary write uses the full sixteen-bit sum. Store A unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2426 and 1541 6510core.c:3084.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. Advance PC before the dummy read at the opening of clock four. Write after clock five. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STA-ABSY-001`.

## FR-MOS6502-OP-STA-INDX-001 VIC-20 MOS 6502 STA INDX opcode 81

**ID:** FR-MOS6502-OP-STA-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2342 and 1639.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read the pointer low and high bytes from zero-page addresses starting at operand plus original X, wrapping both pointer addresses at 8 bits. Write once at the pointer address and issue no body read at the destination.
- `ac-store` Write original A. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 6 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Dummy-read the operand in page zero, then load the low and high pointer bytes at (operand + X) and (operand + X + 1) modulo 256. Write through the resulting address, including wrap of the index and wrap between pointer bytes. Store A unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2342 and 1541 6510core.c:3000.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. After three grouped clocks following FETCH, dummy and both pointer callbacks share clock six. After clock six, write. STA advances PC after the pointer reads and before the last clock, SAX after that clock but before the write. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STA-INDX-001`.

## FR-MOS6502-OP-STA-INDY-001 VIC-20 MOS 6502 STA INDY opcode 91

**ID:** FR-MOS6502-OP-STA-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2398 and 1639.

### Acceptance criteria

- `ac-bus` Read the pointer low and high bytes from the unindexed zero-page operand and its successor modulo 256. Always dummy-read the original pointer high byte combined with the low byte of pointer plus original Y. Write once at the final indexed address modulo 65536, including when the addition crosses a page.
- `ac-store` Write original A. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 6 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Load both pointer bytes in page zero with wrap, then read the provisional uncorrected address even without a page carry. STA uses a dummy callback. SHA uses the ordinary read callback. The ordinary write uses the full sixteen-bit sum. Store A unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2398 and 1541 6510core.c:3056.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. Both pointer callbacks occur at the opening of clock three. Two grouped clocks later, read the provisional address at the opening of clock five. After two further clocks, advance PC and write. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STA-INDY-001`.

## FR-MOS6502-OP-STA-ZP-001 VIC-20 MOS 6502 STA ZP opcode 85

**ID:** FR-MOS6502-OP-STA-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2354 and 1639.

### Acceptance criteria

- `ac-bus` Write once at the zero-page operand address. Issue no body read.
- `ac-store` Write original A. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 3 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Write at the fetched zero-page address. No addressing read follows the operand fetch. Store A unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2354 and 1541 6510core.c:3012.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. Write after clock three, then advance PC. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STA-ZP-001`.

## FR-MOS6502-OP-STA-ZPX-001 VIC-20 MOS 6502 STA ZPX opcode 95

**ID:** FR-MOS6502-OP-STA-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2410 and 1639.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand, then write once at its sum with original X modulo 256. The write happens one cycle after the dummy read on VIC-20. On the shared 8502 and 7501/8501 core, ordinary zero-page stores add the two body clocks before both callbacks, while SAX adds them between its dummy read and write.
- `ac-store` Write original A. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 4 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Read the unindexed zero-page address as a dummy, then write to (operand + X) modulo 256. Verify index zero, non-wrap and wrap without modifying page one. Store A unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2410 and 1541 6510core.c:3068.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. After clock four, dummy-read and write in order, then advance PC. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STA-ZPX-001`.

## FR-MOS6502-OP-STX-ABS-001 VIC-20 MOS 6502 STX ABS opcode 8E

**ID:** FR-MOS6502-OP-STX-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2386 and 1639.

### Acceptance criteria

- `ac-bus` Write once at the little-endian operand address. Issue no body read.
- `ac-store` Write original X. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Account for 4 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Write to the two-byte operand address, little endian. No addressing read follows the fetch. Store X unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2386 and 1541 6510core.c:3044.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. After clock four, write. STA advances PC before the final clock. STX, STY and SAX advance PC after it, before the write. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STX-ABS-001`.

## FR-MOS6502-OP-STX-ZP-001 VIC-20 MOS 6502 STX ZP opcode 86

**ID:** FR-MOS6502-OP-STX-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2358 and 1639.

### Acceptance criteria

- `ac-bus` Write once at the zero-page operand address. Issue no body read.
- `ac-store` Write original X. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 3 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Write at the fetched zero-page address. No addressing read follows the operand fetch. Store X unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2358 and 1541 6510core.c:3016.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. Write after clock three, then advance PC. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STX-ZP-001`.

## FR-MOS6502-OP-STX-ZPY-001 VIC-20 MOS 6502 STX ZPY opcode 96

**ID:** FR-MOS6502-OP-STX-ZPY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2414 and 1639.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand, then write once at its sum with original Y modulo 256. The write happens one cycle after the dummy read on VIC-20. On the shared 8502 and 7501/8501 core, ordinary zero-page stores add the two body clocks before both callbacks, while SAX adds them between its dummy read and write.
- `ac-store` Write original X. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 4 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Read the unindexed zero-page address as a dummy, then write to (operand + Y) modulo 256. Verify index zero, non-wrap and wrap without modifying page one. Store X unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2414 and 1541 6510core.c:3072.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. After clock four, dummy-read and write in order, then advance PC. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STX-ZPY-001`.

## FR-MOS6502-OP-STY-ABS-001 VIC-20 MOS 6502 STY ABS opcode 8C

**ID:** FR-MOS6502-OP-STY-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2378 and 1639.

### Acceptance criteria

- `ac-bus` Write once at the little-endian operand address. Issue no body read.
- `ac-store` Write original Y. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536. Account for 4 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Write to the two-byte operand address, little endian. No addressing read follows the fetch. Store Y unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2378 and 1541 6510core.c:3036.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. After clock four, write. STA advances PC before the final clock. STX, STY and SAX advance PC after it, before the write. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STY-ABS-001`.

## FR-MOS6502-OP-STY-ZP-001 VIC-20 MOS 6502 STY ZP opcode 84

**ID:** FR-MOS6502-OP-STY-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2350 and 1639.

### Acceptance criteria

- `ac-bus` Write once at the zero-page operand address. Issue no body read.
- `ac-store` Write original Y. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 3 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Write at the fetched zero-page address. No addressing read follows the operand fetch. Store Y unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2350 and 1541 6510core.c:3008.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. Write after clock three, then advance PC. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STY-ZP-001`.

## FR-MOS6502-OP-STY-ZPX-001 VIC-20 MOS 6502 STY ZPX opcode 94

**ID:** FR-MOS6502-OP-STY-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2406 and 1639.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand, then write once at its sum with original X modulo 256. The write happens one cycle after the dummy read on VIC-20. On the shared 8502 and 7501/8501 core, ordinary zero-page stores add the two body clocks before both callbacks, while SAX adds them between its dummy read and write.
- `ac-store` Write original Y. Preserve A, X, Y, SP and all status flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536. Account for 4 intrinsic CPU clocks regardless of any address crossing. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-store-address-and-value` Read the unindexed zero-page address as a dummy, then write to (operand + X) modulo 256. Verify index zero, non-wrap and wrap without modifying page one. Store Y unchanged. Preserve unlisted registers and all flags. Source dispatch pinned at VIC-20 6510dtvcore.c:2406 and 1541 6510core.c:3064.
- `ac-store-clock-order` VIC-20 issues body callbacks on successive clocks and writes before the final clock closes. Advance PC after FETCH and before the first body callback. The 1541 groups its callbacks. After clock four, dummy-read and write in order, then advance PC. Preserve exact callback kind and order when multiple accesses share a clock. Pinned 6510dtvcore.c:479-718,1583-1606,1639-1643 and 6510core.c:651-712,1686-1702,1769-1824,1909-1971.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-STY-ZPX-001`.

## FR-MOS6502-OP-BCC-REL-001 VIC-20 MOS 6502 BCC relative opcode 90

**ID:** FR-MOS6502-OP-BCC-REL-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2394 and 986.

### Acceptance criteria

- `ac-not-taken` With C set, spend two intrinsic CPU clocks. Leave PC at the address after the two-byte instruction. Make no taken-branch dummy access and leave the interrupt-delay indicator clear.
- `ac-taken-same-page` With C clear and the target in the same page as PC after the operand, dummy-read that post-operand PC once and use three intrinsic CPU clocks. Set the interrupt-delay indicator used at the following interrupt check. Set PC to the sum of that address and the signed displacement modulo 65536.
- `ac-taken-cross-page` With C clear and the target in a different page, dummy-read the post-operand PC and then dummy-read its original high page combined with the target low byte. Use four intrinsic CPU clocks and leave the interrupt-delay indicator clear. Set PC to the signed target modulo 65536, including wrapping branches.
- `ac-preservation` Preserve A, X, Y, SP and all status flags in every path. Issue no writes.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-branch-closing-clocks` Keep the opcode PC visible through the closing operand clock. On a taken path expose the fall-through PC during both dummy clocks. Apply JUMP and refresh the instruction fetch view only after the final dummy clock, whereas an untaken branch advances sequentially and issues no JUMP. Both boards use dummy callbacks independently of packed FETCH. Pinned VIC-20 6510dtvcore.c:2394,986-1004, vic20cpu.c:115-162 and 1541 6510core.c:3052,538-542,978-995.
- `ac-relative-boundaries` Test displacement zero, signed endpoints minus 128 and plus 127, forward and backward page crossing, operand fetch wrapping from FFFF to zero and branches that wrap the target in either direction. The provisional high byte always comes from the fall-through PC. Same-page taken includes displacement zero and sets the delay marker.
- `ac-irq-delay-boundary` Set the interrupt-delay marker after the closing dummy clock only for a same-page taken branch. Subsequent IRQ and NMI maturity checks add one clock on that path. A crossing or untaken branch leaves the marker clear. Pinned mainviccpu.c:502,523 and drivecpu.c:316,337.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BCC-REL-001`.

## FR-MOS6502-OP-BCS-REL-001 VIC-20 MOS 6502 BCS relative opcode B0

**ID:** FR-MOS6502-OP-BCS-REL-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2522 and 986.

### Acceptance criteria

- `ac-not-taken` With C clear, spend two intrinsic CPU clocks. Leave PC at the address after the two-byte instruction. Make no taken-branch dummy access and leave the interrupt-delay indicator clear.
- `ac-taken-same-page` With C set and the target in the same page as PC after the operand, dummy-read that post-operand PC once and use three intrinsic CPU clocks. Set the interrupt-delay indicator used at the following interrupt check. Set PC to the sum of that address and the signed displacement modulo 65536.
- `ac-taken-cross-page` With C set and the target in a different page, dummy-read the post-operand PC and then dummy-read its original high page combined with the target low byte. Use four intrinsic CPU clocks and leave the interrupt-delay indicator clear. Set PC to the signed target modulo 65536, including wrapping branches.
- `ac-preservation` Preserve A, X, Y, SP and all status flags in every path. Issue no writes.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-branch-closing-clocks` Keep the opcode PC visible through the closing operand clock. On a taken path expose the fall-through PC during both dummy clocks. Apply JUMP and refresh the instruction fetch view only after the final dummy clock, whereas an untaken branch advances sequentially and issues no JUMP. Both boards use dummy callbacks independently of packed FETCH. Pinned VIC-20 6510dtvcore.c:2522,986-1004, vic20cpu.c:115-162 and 1541 6510core.c:3180,538-542,978-995.
- `ac-relative-boundaries` Test displacement zero, signed endpoints minus 128 and plus 127, forward and backward page crossing, operand fetch wrapping from FFFF to zero and branches that wrap the target in either direction. The provisional high byte always comes from the fall-through PC. Same-page taken includes displacement zero and sets the delay marker.
- `ac-irq-delay-boundary` Set the interrupt-delay marker after the closing dummy clock only for a same-page taken branch. Subsequent IRQ and NMI maturity checks add one clock on that path. A crossing or untaken branch leaves the marker clear. Pinned mainviccpu.c:502,523 and drivecpu.c:316,337.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BCS-REL-001`.

## FR-MOS6502-OP-BEQ-REL-001 VIC-20 MOS 6502 BEQ relative opcode F0

**ID:** FR-MOS6502-OP-BEQ-REL-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2743 and 986.

### Acceptance criteria

- `ac-not-taken` With Z clear, spend two intrinsic CPU clocks. Leave PC at the address after the two-byte instruction. Make no taken-branch dummy access and leave the interrupt-delay indicator clear.
- `ac-taken-same-page` With Z set and the target in the same page as PC after the operand, dummy-read that post-operand PC once and use three intrinsic CPU clocks. Set the interrupt-delay indicator used at the following interrupt check. Set PC to the sum of that address and the signed displacement modulo 65536.
- `ac-taken-cross-page` With Z set and the target in a different page, dummy-read the post-operand PC and then dummy-read its original high page combined with the target low byte. Use four intrinsic CPU clocks and leave the interrupt-delay indicator clear. Set PC to the signed target modulo 65536, including wrapping branches.
- `ac-preservation` Preserve A, X, Y, SP and all status flags in every path. Issue no writes.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-branch-closing-clocks` Keep the opcode PC visible through the closing operand clock. On a taken path expose the fall-through PC during both dummy clocks. Apply JUMP and refresh the instruction fetch view only after the final dummy clock, whereas an untaken branch advances sequentially and issues no JUMP. Both boards use dummy callbacks independently of packed FETCH. Pinned VIC-20 6510dtvcore.c:2743,986-1004, vic20cpu.c:115-162 and 1541 6510core.c:3416,538-542,978-995.
- `ac-relative-boundaries` Test displacement zero, signed endpoints minus 128 and plus 127, forward and backward page crossing, operand fetch wrapping from FFFF to zero and branches that wrap the target in either direction. The provisional high byte always comes from the fall-through PC. Same-page taken includes displacement zero and sets the delay marker.
- `ac-irq-delay-boundary` Set the interrupt-delay marker after the closing dummy clock only for a same-page taken branch. Subsequent IRQ and NMI maturity checks add one clock on that path. A crossing or untaken branch leaves the marker clear. Pinned mainviccpu.c:502,523 and drivecpu.c:316,337.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BEQ-REL-001`.

## FR-MOS6502-OP-BMI-REL-001 VIC-20 MOS 6502 BMI relative opcode 30

**ID:** FR-MOS6502-OP-BMI-REL-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2078 and 986.

### Acceptance criteria

- `ac-not-taken` With N clear, spend two intrinsic CPU clocks. Leave PC at the address after the two-byte instruction. Make no taken-branch dummy access and leave the interrupt-delay indicator clear.
- `ac-taken-same-page` With N set and the target in the same page as PC after the operand, dummy-read that post-operand PC once and use three intrinsic CPU clocks. Set the interrupt-delay indicator used at the following interrupt check. Set PC to the sum of that address and the signed displacement modulo 65536.
- `ac-taken-cross-page` With N set and the target in a different page, dummy-read the post-operand PC and then dummy-read its original high page combined with the target low byte. Use four intrinsic CPU clocks and leave the interrupt-delay indicator clear. Set PC to the signed target modulo 65536, including wrapping branches.
- `ac-preservation` Preserve A, X, Y, SP and all status flags in every path. Issue no writes.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-branch-closing-clocks` Keep the opcode PC visible through the closing operand clock. On a taken path expose the fall-through PC during both dummy clocks. Apply JUMP and refresh the instruction fetch view only after the final dummy clock, whereas an untaken branch advances sequentially and issues no JUMP. Both boards use dummy callbacks independently of packed FETCH. Pinned VIC-20 6510dtvcore.c:2078,986-1004, vic20cpu.c:115-162 and 1541 6510core.c:2702,538-542,978-995.
- `ac-relative-boundaries` Test displacement zero, signed endpoints minus 128 and plus 127, forward and backward page crossing, operand fetch wrapping from FFFF to zero and branches that wrap the target in either direction. The provisional high byte always comes from the fall-through PC. Same-page taken includes displacement zero and sets the delay marker.
- `ac-irq-delay-boundary` Set the interrupt-delay marker after the closing dummy clock only for a same-page taken branch. Subsequent IRQ and NMI maturity checks add one clock on that path. A crossing or untaken branch leaves the marker clear. Pinned mainviccpu.c:502,523 and drivecpu.c:316,337.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BMI-REL-001`.

## FR-MOS6502-OP-BNE-REL-001 VIC-20 MOS 6502 BNE relative opcode D0

**ID:** FR-MOS6502-OP-BNE-REL-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2642 and 986.

### Acceptance criteria

- `ac-not-taken` With Z set, spend two intrinsic CPU clocks. Leave PC at the address after the two-byte instruction. Make no taken-branch dummy access and leave the interrupt-delay indicator clear.
- `ac-taken-same-page` With Z clear and the target in the same page as PC after the operand, dummy-read that post-operand PC once and use three intrinsic CPU clocks. Set the interrupt-delay indicator used at the following interrupt check. Set PC to the sum of that address and the signed displacement modulo 65536.
- `ac-taken-cross-page` With Z clear and the target in a different page, dummy-read the post-operand PC and then dummy-read its original high page combined with the target low byte. Use four intrinsic CPU clocks and leave the interrupt-delay indicator clear. Set PC to the signed target modulo 65536, including wrapping branches.
- `ac-preservation` Preserve A, X, Y, SP and all status flags in every path. Issue no writes.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-branch-closing-clocks` Keep the opcode PC visible through the closing operand clock. On a taken path expose the fall-through PC during both dummy clocks. Apply JUMP and refresh the instruction fetch view only after the final dummy clock, whereas an untaken branch advances sequentially and issues no JUMP. Both boards use dummy callbacks independently of packed FETCH. Pinned VIC-20 6510dtvcore.c:2642,986-1004, vic20cpu.c:115-162 and 1541 6510core.c:3302,538-542,978-995.
- `ac-relative-boundaries` Test displacement zero, signed endpoints minus 128 and plus 127, forward and backward page crossing, operand fetch wrapping from FFFF to zero and branches that wrap the target in either direction. The provisional high byte always comes from the fall-through PC. Same-page taken includes displacement zero and sets the delay marker.
- `ac-irq-delay-boundary` Set the interrupt-delay marker after the closing dummy clock only for a same-page taken branch. Subsequent IRQ and NMI maturity checks add one clock on that path. A crossing or untaken branch leaves the marker clear. Pinned mainviccpu.c:502,523 and drivecpu.c:316,337.
- `ac-live-vic20-nmi` Latch the first live VIC-20 NMI edge with its source clock even if the pin releases before the next clock. At the source fetch boundary require age two, plus one following a same-page taken branch, and inhibit admission after BRK until the next opcode. On admission perform the two dummy reads, three stack writes and FFFA/FFFB vector reads, set I after the vector high clock, and clear the serviced edge. Preserve the pending source stamp in same-process rollback and managed clock snapshots. Pinned mainviccpu.c:488-511, interrupt.h:199-233 and 6510dtvcore.c:355-387.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BNE-REL-001`.

## FR-MOS6502-OP-BPL-REL-001 VIC-20 MOS 6502 BPL relative opcode 10

**ID:** FR-MOS6502-OP-BPL-REL-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1946 and 986.

### Acceptance criteria

- `ac-not-taken` With N set, spend two intrinsic CPU clocks. Leave PC at the address after the two-byte instruction. Make no taken-branch dummy access and leave the interrupt-delay indicator clear.
- `ac-taken-same-page` With N clear and the target in the same page as PC after the operand, dummy-read that post-operand PC once and use three intrinsic CPU clocks. Set the interrupt-delay indicator used at the following interrupt check. Set PC to the sum of that address and the signed displacement modulo 65536.
- `ac-taken-cross-page` With N clear and the target in a different page, dummy-read the post-operand PC and then dummy-read its original high page combined with the target low byte. Use four intrinsic CPU clocks and leave the interrupt-delay indicator clear. Set PC to the signed target modulo 65536, including wrapping branches.
- `ac-preservation` Preserve A, X, Y, SP and all status flags in every path. Issue no writes.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-branch-closing-clocks` Keep the opcode PC visible through the closing operand clock. On a taken path expose the fall-through PC during both dummy clocks. Apply JUMP and refresh the instruction fetch view only after the final dummy clock, whereas an untaken branch advances sequentially and issues no JUMP. Both boards use dummy callbacks independently of packed FETCH. Pinned VIC-20 6510dtvcore.c:1946,986-1004, vic20cpu.c:115-162 and 1541 6510core.c:2565,538-542,978-995.
- `ac-relative-boundaries` Test displacement zero, signed endpoints minus 128 and plus 127, forward and backward page crossing, operand fetch wrapping from FFFF to zero and branches that wrap the target in either direction. The provisional high byte always comes from the fall-through PC. Same-page taken includes displacement zero and sets the delay marker.
- `ac-irq-delay-boundary` Set the interrupt-delay marker after the closing dummy clock only for a same-page taken branch. Subsequent IRQ and NMI maturity checks add one clock on that path. A crossing or untaken branch leaves the marker clear. Pinned mainviccpu.c:502,523 and drivecpu.c:316,337.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BPL-REL-001`.

## FR-MOS6502-OP-BVC-REL-001 VIC-20 MOS 6502 BVC relative opcode 50

**ID:** FR-MOS6502-OP-BVC-REL-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2182 and 986.

### Acceptance criteria

- `ac-not-taken` With V set, spend two intrinsic CPU clocks. Leave PC at the address after the two-byte instruction. Make no taken-branch dummy access and leave the interrupt-delay indicator clear.
- `ac-taken-same-page` With V clear and the target in the same page as PC after the operand, dummy-read that post-operand PC once and use three intrinsic CPU clocks. Set the interrupt-delay indicator used at the following interrupt check. Set PC to the sum of that address and the signed displacement modulo 65536.
- `ac-taken-cross-page` With V clear and the target in a different page, dummy-read the post-operand PC and then dummy-read its original high page combined with the target low byte. Use four intrinsic CPU clocks and leave the interrupt-delay indicator clear. Set PC to the signed target modulo 65536, including wrapping branches.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-branch-closing-clocks` Keep the opcode PC visible through the closing operand clock. On a taken path expose the fall-through PC during both dummy clocks. Apply JUMP and refresh the instruction fetch view only after the final dummy clock, whereas an untaken branch advances sequentially and issues no JUMP. Both boards use dummy callbacks independently of packed FETCH. Pinned VIC-20 6510dtvcore.c:2182,986-1004, vic20cpu.c:115-162 and 1541 6510core.c:2812,538-542,978-995.
- `ac-relative-boundaries` Test displacement zero, signed endpoints minus 128 and plus 127, forward and backward page crossing, operand fetch wrapping from FFFF to zero and branches that wrap the target in either direction. The provisional high byte always comes from the fall-through PC. Same-page taken includes displacement zero and sets the delay marker.
- `ac-irq-delay-boundary` Set the interrupt-delay marker after the closing dummy clock only for a same-page taken branch. Subsequent IRQ and NMI maturity checks add one clock on that path. A crossing or untaken branch leaves the marker clear. Pinned mainviccpu.c:502,523 and drivecpu.c:316,337.
- `ac-preservation` Preserve A, X, Y, SP and all status flags except for the 1541 SO-edge effect on V. Issue no writes.
- `ac-1541-overflow-input` After the operand fetch closes and before evaluating V, sample drive rotation at the second fetch clock's source timestamp. If a byte-ready SO edge is pending, discard the edge but keep the ready level and set V, even if previously set. With no edge preserve V. Use the sampled flag for the branch predicate. The VIC-20 has no equivalent sampling call. Pinned 6510core.c:2812 and 6510dtvcore.c:2182.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BVC-REL-001`.

## FR-MOS6502-OP-BVS-REL-001 VIC-20 MOS 6502 BVS relative opcode 70

**ID:** FR-MOS6502-OP-BVS-REL-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2286 and 986.

### Acceptance criteria

- `ac-not-taken` With V clear, spend two intrinsic CPU clocks. Leave PC at the address after the two-byte instruction. Make no taken-branch dummy access and leave the interrupt-delay indicator clear.
- `ac-taken-same-page` With V set and the target in the same page as PC after the operand, dummy-read that post-operand PC once and use three intrinsic CPU clocks. Set the interrupt-delay indicator used at the following interrupt check. Set PC to the sum of that address and the signed displacement modulo 65536.
- `ac-taken-cross-page` With V set and the target in a different page, dummy-read the post-operand PC and then dummy-read its original high page combined with the target low byte. Use four intrinsic CPU clocks and leave the interrupt-delay indicator clear. Set PC to the signed target modulo 65536, including wrapping branches.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-branch-closing-clocks` Keep the opcode PC visible through the closing operand clock. On a taken path expose the fall-through PC during both dummy clocks. Apply JUMP and refresh the instruction fetch view only after the final dummy clock, whereas an untaken branch advances sequentially and issues no JUMP. Both boards use dummy callbacks independently of packed FETCH. Pinned VIC-20 6510dtvcore.c:2286,986-1004, vic20cpu.c:115-162 and 1541 6510core.c:2931,538-542,978-995.
- `ac-relative-boundaries` Test displacement zero, signed endpoints minus 128 and plus 127, forward and backward page crossing, operand fetch wrapping from FFFF to zero and branches that wrap the target in either direction. The provisional high byte always comes from the fall-through PC. Same-page taken includes displacement zero and sets the delay marker.
- `ac-irq-delay-boundary` Set the interrupt-delay marker after the closing dummy clock only for a same-page taken branch. Subsequent IRQ and NMI maturity checks add one clock on that path. A crossing or untaken branch leaves the marker clear. Pinned mainviccpu.c:502,523 and drivecpu.c:316,337.
- `ac-preservation` Preserve A, X, Y, SP and all status flags except for the 1541 SO-edge effect on V. Issue no writes.
- `ac-1541-overflow-input` After the operand fetch closes and before evaluating V, sample drive rotation at the second fetch clock's source timestamp. If a byte-ready SO edge is pending, discard the edge but keep the ready level and set V, even if previously set. With no edge preserve V. Use the sampled flag for the branch predicate. The VIC-20 has no equivalent sampling call. Pinned 6510core.c:2931 and 6510dtvcore.c:2286.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BVS-REL-001`.

## FR-MOS6502-OP-JMP-ABS-001 VIC-20 MOS 6502 JMP ABS opcode 4C

**ID:** FR-MOS6502-OP-JMP-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2166 and vice/src/6510dtvcore.c:1179.

### Acceptance criteria

- `ac-target` Set PC to the little-endian immediate address and refresh the target fetch mapping. Preserve A, X, Y, SP and status. Issue no body data read or write.
- `ac-timing` Use three intrinsic CPU clocks.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-control-clock-order` Fetch three bytes, then jump to the little-endian operand after slot three. Issue no additional memory callback. Preserve A/X/Y/SP and every status flag. Pinned VIC-20 6510dtvcore.c:2166,1179-1220,1354-1399,1476-1511 and 1541 6510core.c:2796,1262-1301,1467-1512,1657-1686.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JMP-ABS-001`.

## FR-MOS6502-OP-JMP-IND-001 VIC-20 6502 JMP indirect ($6C)

**ID:** FR-MOS6502-OP-JMP-IND-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2270 and vice/src/vic20/vic20cpu.c:165 and mainviccpu.c:636.

### Acceptance criteria

- `ac-low` Read the target low byte from the 16-bit fetched pointer.
- `ac-high` Read the target high byte in the pointer's original page at offset (pointer + 1) modulo 256. A pointer $12FF uses high byte $1200, and $FFFF uses $FF00.
- `ac-transfer` Consume one CPU clock for each pointer read, then use the combined little-endian target as PC. Preserve the other registers and status.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-control-clock-order` Fetch three bytes. Read pointer low byte in slot four and high byte in slot five from the same pointer page, including xxff reading xx00 for high. Jump only after the final read clock. Preserve A/X/Y/SP and every status flag. Pinned VIC-20 6510dtvcore.c:2270,1179-1220,1354-1399,1476-1511 and 1541 6510core.c:2915,1262-1301,1467-1512,1657-1686.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JMP-IND-001`.

## FR-MOS6502-OP-JSR-ABS-001 VIC-20 MOS 6502 JSR ABS opcode 20

**ID:** FR-MOS6502-OP-JSR-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2022 and vice/src/6510dtvcore.c:1201.

### Acceptance criteria

- `ac-stack` After fetching the opcode and low target byte, dummy-read page one plus original SP. Use instruction-start PC plus two as the return address, then push its high byte followed by its low byte, using page one and decrementing SP after each push modulo 256.
- `ac-target` Read the high target byte from instruction-start PC plus two after the stack writes. Set PC to the little-endian target. Preserve A, X, Y and all status bits.
- `ac-timing` Use six intrinsic CPU clocks.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-control-clock-order` Fetch the low operand in slot two and dummy-read the opening stack location in slot three. On VIC-20, publish the return operand PC after slot three, push high and low in slots four and five, then read the high operand in slot six. On 1541, both pushes and the high-operand read follow slot five in that exact order. Both boards latch the low byte before pushing, read the high byte after both writes, and jump after slot six. Preserve these rules if return pushes overwrite either operand. All stack addresses are in page one. The eight-bit SP wraps on increment and decrement, including a push at SP=00 and a pull at SP=FF. Preserve every unlisted register and flag. Pinned VIC-20 6510dtvcore.c:2022,1179-1220,1354-1399,1476-1511 and 1541 6510core.c:2644,1262-1301,1467-1512,1657-1686.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JSR-ABS-001`.

## FR-MOS6502-OP-PHA-IMP-001 VIC-20 MOS 6502 PHA IMP opcode 48

**ID:** FR-MOS6502-OP-PHA-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2150 and vice/src/6510dtvcore.c:1354.

### Acceptance criteria

- `ac-stack` Write original A once at page one plus original SP, then decrement SP modulo 256. Preserve the registers and live status. Issue no additional body read.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 3 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-control-clock-order` Fetch two bytes, use mapped or packed FETCH as selected, and push A in slot three before the clock closes on VIC-20 and after it on 1541. Advance PC by one after the write and preserve flags. All stack addresses are in page one. The eight-bit SP wraps on increment and decrement, including a push at SP=00 and a pull at SP=FF. Preserve every unlisted register and flag. Pinned VIC-20 6510dtvcore.c:2150,1179-1220,1354-1399,1476-1511 and 1541 6510core.c:2780,1262-1301,1467-1512,1657-1686.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-PHA-IMP-001`.

## FR-MOS6502-OP-PHP-IMP-001 VIC-20 MOS 6502 PHP IMP opcode 08

**ID:** FR-MOS6502-OP-PHP-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1913 and vice/src/6510dtvcore.c:1361.

### Acceptance criteria

- `ac-stack` Write the current status with break and the unused bit forced set in the pushed byte once at page one plus original SP, then decrement SP modulo 256. Preserve the registers and live status. Issue no additional body read.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 3 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-control-clock-order` Fetch two bytes, then push exported P with B and bit 5 set. Write in slot three before it closes on VIC-20 and after it closes on 1541. 1541 samples rotation and a pending SO edge after FETCH and before the push, setting V and clearing the edge when present. PC advances by one and the push alone does not modify P. All stack addresses are in page one. The eight-bit SP wraps on increment and decrement, including a push at SP=00 and a pull at SP=FF. Preserve every unlisted register and flag. Pinned VIC-20 6510dtvcore.c:1913,1179-1220,1354-1399,1476-1511 and 1541 6510core.c:2525,1262-1301,1467-1512,1657-1686.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-PHP-IMP-001`.

## FR-MOS6502-OP-PLA-IMP-001 VIC-20 MOS 6502 PLA IMP opcode 68

**ID:** FR-MOS6502-OP-PLA-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2254 and vice/src/6510dtvcore.c:1368.

### Acceptance criteria

- `ac-stack` Dummy-read page one plus original SP, then increment SP modulo 256 and read the byte there. Issue no writes.
- `ac-state` Copy the byte into A, set N from bit 7 and Z iff the byte is zero. Preserve the other status bits, X and Y.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 4 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-control-clock-order` Fetch two bytes. On VIC-20 dummy-read the opening stack in slot three and pull into A in slot four before closing, then derive N/Z. On 1541 both callbacks and A/N/Z changes follow slot four. Advance PC by one and preserve the other flags. All stack addresses are in page one. The eight-bit SP wraps on increment and decrement, including a push at SP=00 and a pull at SP=FF. Preserve every unlisted register and flag. Pinned VIC-20 6510dtvcore.c:2254,1179-1220,1354-1399,1476-1511 and 1541 6510core.c:2899,1262-1301,1467-1512,1657-1686.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-PLA-IMP-001`.

## FR-MOS6502-OP-PLP-IMP-001 VIC-20 MOS 6502 PLP IMP opcode 28

**ID:** FR-MOS6502-OP-PLP-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2050 and vice/src/6510dtvcore.c:1380.

### Acceptance criteria

- `ac-stack` Dummy-read page one plus original SP, then increment SP modulo 256 and read the byte there. Issue no writes.
- `ac-state` Restore status from the pulled byte using bit 7 for N and bit 1 for Z. A later status read includes the forced unused bit. Preserve A, X and Y.
- `ac-interrupt` Record IRQ enable when I changes from set to clear, IRQ disable when it changes from clear to set, and neither transition when I is unchanged.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 4 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-control-clock-order` Fetch two bytes. VIC-20 dummy-reads the opening stack in slot three and pulls P in slot four. 1541 performs both at the opening of slot three. Both boards apply the pulled flags after slot four and advance PC by one. Set IRQ enable only on I changing 1 to 0; set IRQ-disable allowance only on I changing 0 to 1, so an already eligible IRQ still wins the next boundary. Restore stacked B and export bit 5 set. All stack addresses are in page one. The eight-bit SP wraps on increment and decrement, including a push at SP=00 and a pull at SP=FF. Preserve every unlisted register and flag. Pinned VIC-20 6510dtvcore.c:2050,1179-1220,1354-1399,1476-1511 and 1541 6510core.c:2674,1262-1301,1467-1512,1657-1686.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-PLP-IMP-001`.

## FR-MOS6502-OP-RTI-IMP-001 VIC-20 MOS 6502 RTI IMP opcode 40

**ID:** FR-MOS6502-OP-RTI-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2126 and vice/src/6510dtvcore.c:1476.

### Acceptance criteria

- `ac-stack` Dummy-read page one at the old SP. Then pull status, low PC and high PC in that order. Each pull increments SP before reading, wrapping within page one. Restore status before the PC pulls. Issue no writes.
- `ac-state` Restore N from status bit 7 and Z from bit 1, and restore the remaining status bits from the byte with the unused bit forced on subsequent status reads. Do not set the IRQ-enable indicator solely because the pulled I is clear. Set PC to the pulled little-endian word. Preserve A, X and Y.
- `ac-timing` Use six intrinsic CPU clocks.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-control-clock-order` On VIC-20, dummy-read the opening stack in slot three, pull P in slot four and apply it after that clock, then pull PC low and high in slots five and six and jump after six. The 1541 groups the dummy and three pulls after slot six and restores P between the first and second pull. Restore PC without incrementing it. RTI does not set PLP-style IRQ transition markers. All stack addresses are in page one. The eight-bit SP wraps on increment and decrement, including a push at SP=00 and a pull at SP=FF. Preserve every unlisted register and flag. Pinned VIC-20 6510dtvcore.c:2126,1179-1220,1354-1399,1476-1511 and 1541 6510core.c:2754,1262-1301,1467-1512,1657-1686.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RTI-IMP-001`.

## FR-MOS6502-OP-RTS-IMP-001 VIC-20 MOS 6502 RTS IMP opcode 60

**ID:** FR-MOS6502-OP-RTS-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2230 and vice/src/6510dtvcore.c:1495.

### Acceptance criteria

- `ac-stack` Dummy-read page one at old SP. Then pull low and high return bytes, incrementing SP modulo 256 before each read. Read once at the assembled return address after the two pulls.
- `ac-target` Set PC to the pulled little-endian return address plus one modulo 65536. Preserve A, X, Y and flags. Issue no writes.
- `ac-timing` Use six intrinsic CPU clocks.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-control-clock-order` On VIC-20, dummy-read the opening stack in slot three, pull low then high in slots four and five, issue an ordinary read at the pulled address in slot six, then jump to that address plus one. On 1541, those four callbacks occur together in slot six; translate the pulled address before reading it, then advance PC by one after the clock without a second transfer. Include pulled FFFF wrapping to zero. All stack addresses are in page one. The eight-bit SP wraps on increment and decrement, including a push at SP=00 and a pull at SP=FF. Preserve every unlisted register and flag. Pinned VIC-20 6510dtvcore.c:2230,1179-1220,1354-1399,1476-1511 and 1541 6510core.c:2873,1262-1301,1467-1512,1657-1686.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RTS-IMP-001`.

## FR-MOS6502-OP-ASL-ABS-001 VIC-20 MOS 6502 ASL ABS opcode 0E

**ID:** FR-MOS6502-OP-ASL-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1938 and 918.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift left, insert zero, copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:1938,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2557,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ASL-ABS-001`.

## FR-MOS6502-OP-ASL-ABSX-001 VIC-20 MOS 6502 ASL ABSX opcode 1E

**ID:** FR-MOS6502-OP-ASL-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2014 and 918.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift left, insert zero, copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Always dummy-read the provisional low-byte sum with the old high byte in slot four, including same-page and zero-index cases. Read the full 16-bit indexed target in slot five. Dummy-write original data to that target on slot six and write the result there on slot seven. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2014,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2636,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ASL-ABSX-001`.

## FR-MOS6502-OP-ASL-ACC-001 VIC-20 MOS 6502 ASL ACC opcode 0A

**ID:** FR-MOS6502-OP-ASL-ACC-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1921 and 929.

### Acceptance criteria

- `ac-bus` Use original A as the byte to modify. Issue no body memory read or write.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Store the modified byte in A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 2 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift left, insert zero, copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Fetch two bytes (including the unused next byte). Publish A, flags and the one-byte PC advance after the second clock on both boards. Issue no body read or write. Pinned VIC-20 6510dtvcore.c:1921,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2540,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ASL-ACC-001`.

## FR-MOS6502-OP-ASL-ZP-001 VIC-20 MOS 6502 ASL ZP opcode 06

**ID:** FR-MOS6502-OP-ASL-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1905 and 918.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift left, insert zero, copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Use the fetched zero-page byte and read its data in slot three. Write back the original data through the dummy handler on slot four, then write the result on slot five. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:1905,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2517,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ASL-ZP-001`.

## FR-MOS6502-OP-ASL-ZPX-001 VIC-20 MOS 6502 ASL ZPX opcode 16

**ID:** FR-MOS6502-OP-ASL-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1971 and 918.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift left, insert zero, copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page byte in slot three. Read data at (operand + X) modulo 256 in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:1971,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2590,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ASL-ZPX-001`.

## FR-MOS6502-OP-DEC-ABS-001 VIC-20 MOS 6502 DEC ABS opcode CE

**ID:** FR-MOS6502-OP-DEC-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2634 and 1112.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Preserve C. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement modulo 256 and preserve C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2634,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:3294,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DEC-ABS-001`.

## FR-MOS6502-OP-DEC-ABSX-001 VIC-20 MOS 6502 DEC ABSX opcode DE

**ID:** FR-MOS6502-OP-DEC-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2682 and 1112.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Preserve C. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement modulo 256 and preserve C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Always dummy-read the provisional low-byte sum with the old high byte in slot four, including same-page and zero-index cases. Read the full 16-bit indexed target in slot five. Dummy-write original data to that target on slot six and write the result there on slot seven. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2682,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:3346,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DEC-ABSX-001`.

## FR-MOS6502-OP-DEC-ZP-001 VIC-20 MOS 6502 DEC ZP opcode C6

**ID:** FR-MOS6502-OP-DEC-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2602 and 1112.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Preserve C. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement modulo 256 and preserve C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Use the fetched zero-page byte and read its data in slot three. Write back the original data through the dummy handler on slot four, then write the result on slot five. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2602,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:3262,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DEC-ZP-001`.

## FR-MOS6502-OP-DEC-ZPX-001 VIC-20 MOS 6502 DEC ZPX opcode D6

**ID:** FR-MOS6502-OP-DEC-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2658 and 1112.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Preserve C. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement modulo 256 and preserve C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page byte in slot three. Read data at (operand + X) modulo 256 in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2658,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:3318,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DEC-ZPX-001`.

## FR-MOS6502-OP-INC-ABS-001 VIC-20 MOS 6502 INC ABS opcode EE

**ID:** FR-MOS6502-OP-INC-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2735 and 1145.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Preserve C. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment modulo 256 and preserve C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2735,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:3408,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-INC-ABS-001`.

## FR-MOS6502-OP-INC-ABSX-001 VIC-20 MOS 6502 INC ABSX opcode FE

**ID:** FR-MOS6502-OP-INC-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2783 and 1145.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Preserve C. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment modulo 256 and preserve C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Always dummy-read the provisional low-byte sum with the old high byte in slot four, including same-page and zero-index cases. Read the full 16-bit indexed target in slot five. Dummy-write original data to that target on slot six and write the result there on slot seven. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2783,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:3460,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-INC-ABSX-001`.

## FR-MOS6502-OP-INC-ZP-001 VIC-20 MOS 6502 INC ZP opcode E6

**ID:** FR-MOS6502-OP-INC-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2710 and 1145.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Preserve C. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment modulo 256 and preserve C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Use the fetched zero-page byte and read its data in slot three. Write back the original data through the dummy handler on slot four, then write the result on slot five. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2710,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:3376,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-INC-ZP-001`.

## FR-MOS6502-OP-INC-ZPX-001 VIC-20 MOS 6502 INC ZPX opcode F6

**ID:** FR-MOS6502-OP-INC-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2759 and 1145.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Preserve C. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment modulo 256 and preserve C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page byte in slot three. Read data at (operand + X) modulo 256 in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2759,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:3432,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-INC-ZPX-001`.

## FR-MOS6502-OP-LSR-ABS-001 VIC-20 MOS 6502 LSR ABS opcode 4E

**ID:** FR-MOS6502-OP-LSR-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2174 and 1246.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift right, insert zero, copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2174,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2804,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LSR-ABS-001`.

## FR-MOS6502-OP-LSR-ABSX-001 VIC-20 MOS 6502 LSR ABSX opcode 5E

**ID:** FR-MOS6502-OP-LSR-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2222 and 1246.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift right, insert zero, copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Always dummy-read the provisional low-byte sum with the old high byte in slot four, including same-page and zero-index cases. Read the full 16-bit indexed target in slot five. Dummy-write original data to that target on slot six and write the result there on slot seven. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2222,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2865,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LSR-ABSX-001`.

## FR-MOS6502-OP-LSR-ACC-001 VIC-20 MOS 6502 LSR ACC opcode 4A

**ID:** FR-MOS6502-OP-LSR-ACC-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2158 and 1257.

### Acceptance criteria

- `ac-bus` Use original A as the byte to modify. Issue no body memory read or write.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Store the modified byte in A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 2 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift right, insert zero, copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Fetch two bytes (including the unused next byte). Publish A, flags and the one-byte PC advance after the second clock on both boards. Issue no body read or write. Pinned VIC-20 6510dtvcore.c:2158,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2788,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LSR-ACC-001`.

## FR-MOS6502-OP-LSR-ZP-001 VIC-20 MOS 6502 LSR ZP opcode 46

**ID:** FR-MOS6502-OP-LSR-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2142 and 1246.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift right, insert zero, copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Use the fetched zero-page byte and read its data in slot three. Write back the original data through the dummy handler on slot four, then write the result on slot five. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2142,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2772,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LSR-ZP-001`.

## FR-MOS6502-OP-LSR-ZPX-001 VIC-20 MOS 6502 LSR ZPX opcode 56

**ID:** FR-MOS6502-OP-LSR-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2198 and 1246.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift right, insert zero, copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page byte in slot three. Read data at (operand + X) modulo 256 in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2198,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2837,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LSR-ZPX-001`.

## FR-MOS6502-OP-ROL-ABS-001 VIC-20 MOS 6502 ROL ABS opcode 2E

**ID:** FR-MOS6502-OP-ROL-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2070 and 1410.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate left through incoming C and copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2070,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2694,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROL-ABS-001`.

## FR-MOS6502-OP-ROL-ABSX-001 VIC-20 MOS 6502 ROL ABSX opcode 3E

**ID:** FR-MOS6502-OP-ROL-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2118 and 1410.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate left through incoming C and copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Always dummy-read the provisional low-byte sum with the old high byte in slot four, including same-page and zero-index cases. Read the full 16-bit indexed target in slot five. Dummy-write original data to that target on slot six and write the result there on slot seven. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2118,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2746,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROL-ABSX-001`.

## FR-MOS6502-OP-ROL-ACC-001 VIC-20 MOS 6502 ROL ACC opcode 2A

**ID:** FR-MOS6502-OP-ROL-ACC-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2058 and 1421.

### Acceptance criteria

- `ac-bus` Use original A as the byte to modify. Issue no body memory read or write.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Store the modified byte in A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 2 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate left through incoming C and copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Fetch two bytes (including the unused next byte). Publish A, flags and the one-byte PC advance after the second clock on both boards. Issue no body read or write. Pinned VIC-20 6510dtvcore.c:2058,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2682,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROL-ACC-001`.

## FR-MOS6502-OP-ROL-ZP-001 VIC-20 MOS 6502 ROL ZP opcode 26

**ID:** FR-MOS6502-OP-ROL-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2042 and 1410.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate left through incoming C and copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Use the fetched zero-page byte and read its data in slot three. Write back the original data through the dummy handler on slot four, then write the result on slot five. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2042,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2666,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROL-ZP-001`.

## FR-MOS6502-OP-ROL-ZPX-001 VIC-20 MOS 6502 ROL ZPX opcode 36

**ID:** FR-MOS6502-OP-ROL-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2094 and 1410.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate left through incoming C and copy old bit 7 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page byte in slot three. Read data at (operand + X) modulo 256 in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2094,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2718,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROL-ZPX-001`.

## FR-MOS6502-OP-ROR-ABS-001 VIC-20 MOS 6502 ROR ABS opcode 6E

**ID:** FR-MOS6502-OP-ROR-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2278 and 1431.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate right through incoming C and copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2278,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2923,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROR-ABS-001`.

## FR-MOS6502-OP-ROR-ABSX-001 VIC-20 MOS 6502 ROR ABSX opcode 7E

**ID:** FR-MOS6502-OP-ROR-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2326 and 1431.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate right through incoming C and copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Always dummy-read the provisional low-byte sum with the old high byte in slot four, including same-page and zero-index cases. Read the full 16-bit indexed target in slot five. Dummy-write original data to that target on slot six and write the result there on slot seven. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2326,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2984,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROR-ABSX-001`.

## FR-MOS6502-OP-ROR-ACC-001 VIC-20 MOS 6502 ROR ACC opcode 6A

**ID:** FR-MOS6502-OP-ROR-ACC-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2262 and 1446.

### Acceptance criteria

- `ac-bus` Use original A as the byte to modify. Issue no body memory read or write.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Store the modified byte in A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 1 bytes modulo 65536 and use 2 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate right through incoming C and copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Fetch two bytes (including the unused next byte). Publish A, flags and the one-byte PC advance after the second clock on both boards. Issue no body read or write. Pinned VIC-20 6510dtvcore.c:2262,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2907,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROR-ACC-001`.

## FR-MOS6502-OP-ROR-ZP-001 VIC-20 MOS 6502 ROR ZP opcode 66

**ID:** FR-MOS6502-OP-ROR-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2246 and 1431.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate right through incoming C and copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Use the fetched zero-page byte and read its data in slot three. Write back the original data through the dummy handler on slot four, then write the result on slot five. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2246,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2891,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROR-ZP-001`.

## FR-MOS6502-OP-ROR-ZPX-001 VIC-20 MOS 6502 ROR ZPX opcode 76

**ID:** FR-MOS6502-OP-ROR-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2302 and 1431.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Preserve A. Preserve X, Y and SP.
- `ac-flags` Use the modified byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate right through incoming C and copy old bit 0 to C. Set N and Z from the low eight result bits. Preserve all unlisted flags and registers.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page byte in slot three. Read data at (operand + X) modulo 256 in slot four. Dummy-write original data on slot five and write the result on slot six. On VIC-20 publish flags and the instruction-length PC advance after the data read clock and before the dummy write. Both writes occur before their clock closes. On 1541 both writes occur after their respective clocks. Publish flags and PC after the dummy write, before the result write. Preserve A. Pinned VIC-20 6510dtvcore.c:2302,483-545,563-611,918-934,1112-1120,1145-1153,1246-1263,1410-1452 and 1541 6510core.c:2956,657-740,929-953,1137-1150,1175-1188,1348-1373,1550-1602.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ROR-ZPX-001`.

## FR-MOS6502-OP-DCP-ABS-001 VIC-20 MOS 6502 DCP ABS opcode CF

**ID:** FR-MOS6502-OP-DCP-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2638 and 1101.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Compare original A with the decremented byte and preserve A. Preserve X, Y and SP.
- `ac-flags` Use the low byte of original A minus the decremented byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C iff original A is at least the decremented byte as unsigned bytes. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement memory modulo 256, compare A to the resulting byte, set C for unsigned greater-or-equal and N/Z from the modulo-256 difference. Preserve A and ignore D for comparison. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2638,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3298,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DCP-ABS-001`.

## FR-MOS6502-OP-DCP-ABSX-001 VIC-20 MOS 6502 DCP ABSX opcode DF

**ID:** FR-MOS6502-OP-DCP-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2686 and 1101.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Compare original A with the decremented byte and preserve A. Preserve X, Y and SP.
- `ac-flags` Use the low byte of original A minus the decremented byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C iff original A is at least the decremented byte as unsigned bytes. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement memory modulo 256, compare A to the resulting byte, set C for unsigned greater-or-equal and N/Z from the modulo-256 difference. Preserve A and ignore D for comparison. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit X-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2686,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3350,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DCP-ABSX-001`.

## FR-MOS6502-OP-DCP-ABSY-001 VIC-20 MOS 6502 DCP ABSY opcode DB

**ID:** FR-MOS6502-OP-DCP-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2674 and 1101.

### Acceptance criteria

- `ac-bus` Add original Y to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Compare original A with the decremented byte and preserve A. Preserve X, Y and SP.
- `ac-flags` Use the low byte of original A minus the decremented byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C iff original A is at least the decremented byte as unsigned bytes. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement memory modulo 256, compare A to the resulting byte, set C for unsigned greater-or-equal and N/Z from the modulo-256 difference. Preserve A and ignore D for comparison. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit Y-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2674,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3338,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DCP-ABSY-001`.

## FR-MOS6502-OP-DCP-INDX-001 VIC-20 MOS 6502 DCP INDX opcode C3

**ID:** FR-MOS6502-OP-DCP-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2590 and 1101.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low and high bytes at successive zero-page addresses starting at operand plus X, wrapping both at 8 bits. Read the original byte at the resulting 16-bit little-endian pointer. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Compare original A with the decremented byte and preserve A. Preserve X, Y and SP.
- `ac-flags` Use the low byte of original A minus the decremented byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C iff original A is at least the decremented byte as unsigned bytes. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement memory modulo 256, compare A to the resulting byte, set C for unsigned greater-or-equal and N/Z from the modulo-256 difference. Preserve A and ignore D for comparison. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three. Read pointer low and high in slots four and five on VIC-20, and in order at the start of slot four on 1541. X indexes the pointer modulo 256 and the high byte wraps independently. Read target data in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2590,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3248,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DCP-INDX-001`.

## FR-MOS6502-OP-DCP-INDY-001 VIC-20 MOS 6502 DCP INDY opcode D3

**ID:** FR-MOS6502-OP-DCP-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2650 and 1101.

### Acceptance criteria

- `ac-bus` Read pointer low and high from the zero-page operand and its wrapped successor. Always dummy-read the original pointer high page with the indexed low byte, then read the original byte at pointer plus Y modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Compare original A with the decremented byte and preserve A. Preserve X, Y and SP.
- `ac-flags` Use the low byte of original A minus the decremented byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C iff original A is at least the decremented byte as unsigned bytes. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement memory modulo 256, compare A to the resulting byte, set C for unsigned greater-or-equal and N/Z from the modulo-256 difference. Preserve A and ignore D for comparison. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read zero-page pointer low and high in slots three and four on VIC-20 and in order in slot three on 1541. The high-byte address wraps modulo 256. In slot five always dummy-read the provisional low-byte sum with the old high byte, then read the full 16-bit Y-indexed target in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2650,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3310,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DCP-INDY-001`.

## FR-MOS6502-OP-DCP-ZP-001 VIC-20 MOS 6502 DCP ZP opcode C7

**ID:** FR-MOS6502-OP-DCP-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2606 and 1101.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Compare original A with the decremented byte and preserve A. Preserve X, Y and SP.
- `ac-flags` Use the low byte of original A minus the decremented byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C iff original A is at least the decremented byte as unsigned bytes. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement memory modulo 256, compare A to the resulting byte, set C for unsigned greater-or-equal and N/Z from the modulo-256 difference. Preserve A and ignore D for comparison. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the fetched zero-page address in slot three. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2606,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3266,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DCP-ZP-001`.

## FR-MOS6502-OP-DCP-ZPX-001 VIC-20 MOS 6502 DCP ZPX opcode D7

**ID:** FR-MOS6502-OP-DCP-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2662 and 1101.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Decrement the original byte modulo 256. Compare original A with the decremented byte and preserve A. Preserve X, Y and SP.
- `ac-flags` Use the low byte of original A minus the decremented byte for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C iff original A is at least the decremented byte as unsigned bytes. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Decrement memory modulo 256, compare A to the resulting byte, set C for unsigned greater-or-equal and N/Z from the modulo-256 difference. Preserve A and ignore D for comparison. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three; read data at (operand + X) modulo 256 in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2662,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3324,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-DCP-ZPX-001`.

## FR-MOS6502-OP-ISB-ABS-001 VIC-20 MOS 6502 ISB ABS opcode EF

**ID:** FR-MOS6502-OP-ISB-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2739 and 1169.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Execute the SBC result and flag rules using the modified byte as operand and original carry as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, subtract the operand and 1 minus selected carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus selected carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment memory modulo 256 and subtract the incremented byte from A with incoming C. Source A and N/Z/C/V from pinned VICE SBC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2739,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3412,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ISB-ABS-001`.

## FR-MOS6502-OP-ISB-ABSX-001 VIC-20 MOS 6502 ISB ABSX opcode FF

**ID:** FR-MOS6502-OP-ISB-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2787 and 1169.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Execute the SBC result and flag rules using the modified byte as operand and original carry as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, subtract the operand and 1 minus selected carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus selected carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment memory modulo 256 and subtract the incremented byte from A with incoming C. Source A and N/Z/C/V from pinned VICE SBC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit X-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2787,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3464,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ISB-ABSX-001`.

## FR-MOS6502-OP-ISB-ABSY-001 VIC-20 MOS 6502 ISB ABSY opcode FB

**ID:** FR-MOS6502-OP-ISB-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2775 and 1169.

### Acceptance criteria

- `ac-bus` Add original Y to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Execute the SBC result and flag rules using the modified byte as operand and original carry as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, subtract the operand and 1 minus selected carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus selected carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment memory modulo 256 and subtract the incremented byte from A with incoming C. Source A and N/Z/C/V from pinned VICE SBC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit Y-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2775,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3452,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ISB-ABSY-001`.

## FR-MOS6502-OP-ISB-INDX-001 VIC-20 MOS 6502 ISB INDX opcode E3

**ID:** FR-MOS6502-OP-ISB-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2698 and 1169.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low and high bytes at successive zero-page addresses starting at operand plus X, wrapping both at 8 bits. Read the original byte at the resulting 16-bit little-endian pointer. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Execute the SBC result and flag rules using the modified byte as operand and original carry as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, subtract the operand and 1 minus selected carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus selected carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment memory modulo 256 and subtract the incremented byte from A with incoming C. Source A and N/Z/C/V from pinned VICE SBC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three. Read pointer low and high in slots four and five on VIC-20, and in order at the start of slot four on 1541. X indexes the pointer modulo 256 and the high byte wraps independently. Read target data in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2698,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3362,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ISB-INDX-001`.

## FR-MOS6502-OP-ISB-INDY-001 VIC-20 MOS 6502 ISB INDY opcode F3

**ID:** FR-MOS6502-OP-ISB-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2751 and 1169.

### Acceptance criteria

- `ac-bus` Read pointer low and high from the zero-page operand and its wrapped successor. Always dummy-read the original pointer high page with the indexed low byte, then read the original byte at pointer plus Y modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Execute the SBC result and flag rules using the modified byte as operand and original carry as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, subtract the operand and 1 minus selected carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus selected carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment memory modulo 256 and subtract the incremented byte from A with incoming C. Source A and N/Z/C/V from pinned VICE SBC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read zero-page pointer low and high in slots three and four on VIC-20 and in order in slot three on 1541. The high-byte address wraps modulo 256. In slot five always dummy-read the provisional low-byte sum with the old high byte, then read the full 16-bit Y-indexed target in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2751,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3424,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ISB-INDY-001`.

## FR-MOS6502-OP-ISB-ZP-001 VIC-20 MOS 6502 ISB ZP opcode E7

**ID:** FR-MOS6502-OP-ISB-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2714 and 1169.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Execute the SBC result and flag rules using the modified byte as operand and original carry as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, subtract the operand and 1 minus selected carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus selected carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment memory modulo 256 and subtract the incremented byte from A with incoming C. Source A and N/Z/C/V from pinned VICE SBC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the fetched zero-page address in slot three. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2714,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3380,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ISB-ZP-001`.

## FR-MOS6502-OP-ISB-ZPX-001 VIC-20 MOS 6502 ISB ZPX opcode F7

**ID:** FR-MOS6502-OP-ISB-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2763 and 1169.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Increment the original byte modulo 256. Execute the SBC result and flag rules using the modified byte as operand and original carry as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, subtract the operand and 1 minus selected carry-in from A. Store the low byte in A. Set C iff no unsigned borrow occurred, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff original A and operand differ in sign and the low-byte result has a different sign from original A.
- `ac-decimal` With D set, compute the same binary difference and C, N, Z and V as with D clear. Also subtract operand low nibble and 1 minus selected carry-in from original A low nibble. If bit 4 of this signed low difference is set, subtract six from it, retain its low nibble, and OR with the difference of the original high nibbles (bits 7 through 4 in place) minus $10. Otherwise retain the low difference nibble and OR with the unadjusted difference of the high nibbles. If bit 8 of that intermediate is set, subtract $60. Store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Increment memory modulo 256 and subtract the incremented byte from A with incoming C. Source A and N/Z/C/V from pinned VICE SBC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three; read data at (operand + X) modulo 256 in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2763,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:3438,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ISB-ZPX-001`.

## FR-MOS6502-OP-RLA-ABS-001 VIC-20 MOS 6502 RLA ABS opcode 2F

**ID:** FR-MOS6502-OP-RLA-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2074 and 1398.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Set A to original A AND the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory left through incoming C, copy old bit 7 to C, AND the rotated byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2074,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2698,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RLA-ABS-001`.

## FR-MOS6502-OP-RLA-ABSX-001 VIC-20 MOS 6502 RLA ABSX opcode 3F

**ID:** FR-MOS6502-OP-RLA-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2122 and 1398.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Set A to original A AND the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory left through incoming C, copy old bit 7 to C, AND the rotated byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit X-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2122,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2750,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RLA-ABSX-001`.

## FR-MOS6502-OP-RLA-ABSY-001 VIC-20 MOS 6502 RLA ABSY opcode 3B

**ID:** FR-MOS6502-OP-RLA-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2110 and 1398.

### Acceptance criteria

- `ac-bus` Add original Y to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Set A to original A AND the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory left through incoming C, copy old bit 7 to C, AND the rotated byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit Y-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2110,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2738,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RLA-ABSY-001`.

## FR-MOS6502-OP-RLA-INDX-001 VIC-20 MOS 6502 RLA INDX opcode 23

**ID:** FR-MOS6502-OP-RLA-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2030 and 1398.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low and high bytes at successive zero-page addresses starting at operand plus X, wrapping both at 8 bits. Read the original byte at the resulting 16-bit little-endian pointer. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Set A to original A AND the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory left through incoming C, copy old bit 7 to C, AND the rotated byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three. Read pointer low and high in slots four and five on VIC-20, and in order at the start of slot four on 1541. X indexes the pointer modulo 256 and the high byte wraps independently. Read target data in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2030,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2652,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RLA-INDX-001`.

## FR-MOS6502-OP-RLA-INDY-001 VIC-20 MOS 6502 RLA INDY opcode 33

**ID:** FR-MOS6502-OP-RLA-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2086 and 1398.

### Acceptance criteria

- `ac-bus` Read pointer low and high from the zero-page operand and its wrapped successor. Always dummy-read the original pointer high page with the indexed low byte, then read the original byte at pointer plus Y modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Set A to original A AND the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory left through incoming C, copy old bit 7 to C, AND the rotated byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read zero-page pointer low and high in slots three and four on VIC-20 and in order in slot three on 1541. The high-byte address wraps modulo 256. In slot five always dummy-read the provisional low-byte sum with the old high byte, then read the full 16-bit Y-indexed target in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2086,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2710,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RLA-INDY-001`.

## FR-MOS6502-OP-RLA-ZP-001 VIC-20 MOS 6502 RLA ZP opcode 27

**ID:** FR-MOS6502-OP-RLA-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2046 and 1398.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Set A to original A AND the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory left through incoming C, copy old bit 7 to C, AND the rotated byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the fetched zero-page address in slot three. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2046,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2670,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RLA-ZP-001`.

## FR-MOS6502-OP-RLA-ZPX-001 VIC-20 MOS 6502 RLA ZPX opcode 37

**ID:** FR-MOS6502-OP-RLA-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2098 and 1398.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one and insert original carry into bit 0. Retain the low byte. Set A to original A AND the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory left through incoming C, copy old bit 7 to C, AND the rotated byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three; read data at (operand + X) modulo 256 in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2098,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2724,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RLA-ZPX-001`.

## FR-MOS6502-OP-RRA-ABS-001 VIC-20 MOS 6502 RRA ABS opcode 6F

**ID:** FR-MOS6502-OP-RRA-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2282 and 1456.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Execute the ADC result and flag rules using the modified byte as operand and original memory bit 0 as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, add A, operand and selected carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and selected carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory right through incoming C. Add the rotated byte to A using old memory bit 0 as ADC carry-in, sourcing A and N/Z/C/V from pinned VICE ADC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2282,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2927,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RRA-ABS-001`.

## FR-MOS6502-OP-RRA-ABSX-001 VIC-20 MOS 6502 RRA ABSX opcode 7F

**ID:** FR-MOS6502-OP-RRA-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2330 and 1456.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Execute the ADC result and flag rules using the modified byte as operand and original memory bit 0 as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, add A, operand and selected carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and selected carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory right through incoming C. Add the rotated byte to A using old memory bit 0 as ADC carry-in, sourcing A and N/Z/C/V from pinned VICE ADC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit X-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2330,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2988,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RRA-ABSX-001`.

## FR-MOS6502-OP-RRA-ABSY-001 VIC-20 MOS 6502 RRA ABSY opcode 7B

**ID:** FR-MOS6502-OP-RRA-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2318 and 1456.

### Acceptance criteria

- `ac-bus` Add original Y to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Execute the ADC result and flag rules using the modified byte as operand and original memory bit 0 as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, add A, operand and selected carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and selected carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory right through incoming C. Add the rotated byte to A using old memory bit 0 as ADC carry-in, sourcing A and N/Z/C/V from pinned VICE ADC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit Y-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2318,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2976,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RRA-ABSY-001`.

## FR-MOS6502-OP-RRA-INDX-001 VIC-20 MOS 6502 RRA INDX opcode 63

**ID:** FR-MOS6502-OP-RRA-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2238 and 1456.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low and high bytes at successive zero-page addresses starting at operand plus X, wrapping both at 8 bits. Read the original byte at the resulting 16-bit little-endian pointer. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Execute the ADC result and flag rules using the modified byte as operand and original memory bit 0 as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, add A, operand and selected carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and selected carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory right through incoming C. Add the rotated byte to A using old memory bit 0 as ADC carry-in, sourcing A and N/Z/C/V from pinned VICE ADC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three. Read pointer low and high in slots four and five on VIC-20, and in order at the start of slot four on 1541. X indexes the pointer modulo 256 and the high byte wraps independently. Read target data in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2238,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2881,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RRA-INDX-001`.

## FR-MOS6502-OP-RRA-INDY-001 VIC-20 MOS 6502 RRA INDY opcode 73

**ID:** FR-MOS6502-OP-RRA-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2294 and 1456.

### Acceptance criteria

- `ac-bus` Read pointer low and high from the zero-page operand and its wrapped successor. Always dummy-read the original pointer high page with the indexed low byte, then read the original byte at pointer plus Y modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Execute the ADC result and flag rules using the modified byte as operand and original memory bit 0 as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, add A, operand and selected carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and selected carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory right through incoming C. Add the rotated byte to A using old memory bit 0 as ADC carry-in, sourcing A and N/Z/C/V from pinned VICE ADC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read zero-page pointer low and high in slots three and four on VIC-20 and in order in slot three on 1541. The high-byte address wraps modulo 256. In slot five always dummy-read the provisional low-byte sum with the old high byte, then read the full 16-bit Y-indexed target in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2294,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2948,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RRA-INDY-001`.

## FR-MOS6502-OP-RRA-ZP-001 VIC-20 MOS 6502 RRA ZP opcode 67

**ID:** FR-MOS6502-OP-RRA-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2250 and 1456.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Execute the ADC result and flag rules using the modified byte as operand and original memory bit 0 as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, add A, operand and selected carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and selected carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory right through incoming C. Add the rotated byte to A using old memory bit 0 as ADC carry-in, sourcing A and N/Z/C/V from pinned VICE ADC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the fetched zero-page address in slot three. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2250,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2895,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RRA-ZP-001`.

## FR-MOS6502-OP-RRA-ZPX-001 VIC-20 MOS 6502 RRA ZPX opcode 77

**ID:** FR-MOS6502-OP-RRA-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2306 and 1456.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one and insert original carry into bit 7. Execute the ADC result and flag rules using the modified byte as operand and original memory bit 0 as carry-in. Preserve X, Y and SP.
- `ac-binary` With D clear, add A, operand and selected carry-in. Store the low byte in A. Set C iff the sum exceeds $FF, N from bit 7 of the low byte, Z iff the low byte is zero, and V iff inputs share a sign and the low-byte result differs in sign.
- `ac-decimal` With D set, add the two low nibbles and selected carry-in. Add six if this exceeds nine. Form an intermediate sum from its low nibble plus both input high nibbles, adding $10 if the corrected low sum is greater than $0F. Set Z from the low byte of the uncorrected binary sum. Set N from intermediate bit 7. Set V iff original A and the operand have the same sign and intermediate bit 7 differs from A bit 7. If the intermediate masked with $1F0 exceeds $90, add $60. Set C iff the corrected intermediate masked with $FF0 exceeds $F0, and store its low byte in A. Apply these rules to every operand byte including non-BCD digits.
- `ac-flag-preservation` Preserve D, I and all status bits other than C, N, Z and V.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Rotate memory right through incoming C. Add the rotated byte to A using old memory bit 0 as ADC carry-in, sourcing A and N/Z/C/V from pinned VICE ADC for binary and decimal inputs, including invalid BCD digits. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three; read data at (operand + X) modulo 256 in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2306,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2962,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-RRA-ZPX-001`.

## FR-MOS6502-OP-SLO-ABS-001 VIC-20 MOS 6502 SLO ABS opcode 0F

**ID:** FR-MOS6502-OP-SLO-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1942 and 1613.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Set A to original A OR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory left modulo 256, copy old bit 7 to C, OR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:1942,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2561,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SLO-ABS-001`.

## FR-MOS6502-OP-SLO-ABSX-001 VIC-20 MOS 6502 SLO ABSX opcode 1F

**ID:** FR-MOS6502-OP-SLO-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2018 and 1613.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Set A to original A OR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory left modulo 256, copy old bit 7 to C, OR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit X-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2018,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2640,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SLO-ABSX-001`.

## FR-MOS6502-OP-SLO-ABSY-001 VIC-20 MOS 6502 SLO ABSY opcode 1B

**ID:** FR-MOS6502-OP-SLO-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1997 and 1613.

### Acceptance criteria

- `ac-bus` Add original Y to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Set A to original A OR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory left modulo 256, copy old bit 7 to C, OR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit Y-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:1997,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2619,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SLO-ABSY-001`.

## FR-MOS6502-OP-SLO-INDX-001 VIC-20 MOS 6502 SLO INDX opcode 03

**ID:** FR-MOS6502-OP-SLO-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1891 and 1613.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low and high bytes at successive zero-page addresses starting at operand plus X, wrapping both at 8 bits. Read the original byte at the resulting 16-bit little-endian pointer. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Set A to original A OR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory left modulo 256, copy old bit 7 to C, OR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three. Read pointer low and high in slots four and five on VIC-20, and in order at the start of slot four on 1541. X indexes the pointer modulo 256 and the high byte wraps independently. Read target data in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:1891,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2501,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SLO-INDX-001`.

## FR-MOS6502-OP-SLO-INDY-001 VIC-20 MOS 6502 SLO INDY opcode 13

**ID:** FR-MOS6502-OP-SLO-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1954 and 1613.

### Acceptance criteria

- `ac-bus` Read pointer low and high from the zero-page operand and its wrapped successor. Always dummy-read the original pointer high page with the indexed low byte, then read the original byte at pointer plus Y modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Set A to original A OR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory left modulo 256, copy old bit 7 to C, OR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read zero-page pointer low and high in slots three and four on VIC-20 and in order in slot three on 1541. The high-byte address wraps modulo 256. In slot five always dummy-read the provisional low-byte sum with the old high byte, then read the full 16-bit Y-indexed target in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:1954,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2573,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SLO-INDY-001`.

## FR-MOS6502-OP-SLO-ZP-001 VIC-20 MOS 6502 SLO ZP opcode 07

**ID:** FR-MOS6502-OP-SLO-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1909 and 1613.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Set A to original A OR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory left modulo 256, copy old bit 7 to C, OR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the fetched zero-page address in slot three. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:1909,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2521,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SLO-ZP-001`.

## FR-MOS6502-OP-SLO-ZPX-001 VIC-20 MOS 6502 SLO ZPX opcode 17

**ID:** FR-MOS6502-OP-SLO-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1975 and 1613.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte left one, inserting zero in bit 0. Retain the low byte. Set A to original A OR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 7 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory left modulo 256, copy old bit 7 to C, OR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three; read data at (operand + X) modulo 256 in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:1975,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2596,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SLO-ZPX-001`.

## FR-MOS6502-OP-SRE-ABS-001 VIC-20 MOS 6502 SRE ABS opcode 4F

**ID:** FR-MOS6502-OP-SRE-ABS-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2178 and 1626.

### Acceptance criteria

- `ac-bus` Read the original byte from the little-endian operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Set A to original A XOR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory right, copy old bit 0 to C, XOR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the little-endian effective address in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2178,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2808,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SRE-ABS-001`.

## FR-MOS6502-OP-SRE-ABSX-001 VIC-20 MOS 6502 SRE ABSX opcode 5F

**ID:** FR-MOS6502-OP-SRE-ABSX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2226 and 1626.

### Acceptance criteria

- `ac-bus` Add original X to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Set A to original A XOR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory right, copy old bit 0 to C, XOR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit X-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2226,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2869,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SRE-ABSX-001`.

## FR-MOS6502-OP-SRE-ABSY-001 VIC-20 MOS 6502 SRE ABSY opcode 5B

**ID:** FR-MOS6502-OP-SRE-ABSY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2214 and 1626.

### Acceptance criteria

- `ac-bus` Add original Y to the base address. Always dummy-read the original high page combined with the indexed low byte, then read the original byte at the full indexed address modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Set A to original A XOR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 3 bytes modulo 65536 and use 7 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 3 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 3 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory right, copy old bit 0 to C, XOR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` In slot four always dummy-read the provisional low-byte sum with the old high byte. Read the full 16-bit Y-indexed target in slot five. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2214,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2857,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SRE-ABSY-001`.

## FR-MOS6502-OP-SRE-INDX-001 VIC-20 MOS 6502 SRE INDX opcode 43

**ID:** FR-MOS6502-OP-SRE-INDX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2134 and 1626.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Read pointer low and high bytes at successive zero-page addresses starting at operand plus X, wrapping both at 8 bits. Read the original byte at the resulting 16-bit little-endian pointer. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Set A to original A XOR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory right, copy old bit 0 to C, XOR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three. Read pointer low and high in slots four and five on VIC-20, and in order at the start of slot four on 1541. X indexes the pointer modulo 256 and the high byte wraps independently. Read target data in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2134,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2762,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SRE-INDX-001`.

## FR-MOS6502-OP-SRE-INDY-001 VIC-20 MOS 6502 SRE INDY opcode 53

**ID:** FR-MOS6502-OP-SRE-INDY-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2190 and 1626.

### Acceptance criteria

- `ac-bus` Read pointer low and high from the zero-page operand and its wrapped successor. Always dummy-read the original pointer high page with the indexed low byte, then read the original byte at pointer plus Y modulo 65536. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Set A to original A XOR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 8 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory right, copy old bit 0 to C, XOR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read zero-page pointer low and high in slots three and four on VIC-20 and in order in slot three on 1541. The high-byte address wraps modulo 256. In slot five always dummy-read the provisional low-byte sum with the old high byte, then read the full 16-bit Y-indexed target in slot six. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2190,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2829,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SRE-INDY-001`.

## FR-MOS6502-OP-SRE-ZP-001 VIC-20 MOS 6502 SRE ZP opcode 47

**ID:** FR-MOS6502-OP-SRE-ZP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2146 and 1626.

### Acceptance criteria

- `ac-bus` Read the original byte at the zero-page operand address. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Set A to original A XOR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 5 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory right, copy old bit 0 to C, XOR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Read the fetched zero-page address in slot three. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2146,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2776,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SRE-ZP-001`.

## FR-MOS6502-OP-SRE-ZPX-001 VIC-20 MOS 6502 SRE ZPX opcode 57

**ID:** FR-MOS6502-OP-SRE-ZPX-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2202 and 1626.

### Acceptance criteria

- `ac-bus` Dummy-read the unindexed zero-page operand. Then read the original byte at operand plus X modulo 256. After the read and CPU state update, dummy-write the original byte and then normally write the modified byte at the same address.
- `ac-result` Shift the original byte right one, inserting zero in bit 7. Set A to original A XOR the modified byte. Preserve X, Y and SP.
- `ac-flags` Use the new A for N and Z. Set N from bit 7 and Z iff that byte is zero. Set C to bit 0 of the original byte. Preserve all remaining flags.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 6 intrinsic CPU clocks for every addressing leaf. Count machine wait and bus arbitration separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-modify-flags` Shift memory right, copy old bit 0 to C, XOR the shifted byte into A and derive N/Z from A. Preserve all unlisted flags and registers except for independent external signal delivery.
- `ac-modify-clock-order` Dummy-read the unindexed zero-page address in slot three; read data at (operand + X) modulo 256 in slot four. Follow the data read with an original-byte dummy write and a result write to the same target on the next two clocks. VIC-20 publishes A, flags and advanced PC after the data read clock, and invokes both writes before their clocks close. 1541 invokes the writes after their respective clocks, and publishes A, flags and advanced PC between the writes. Pinned VIC-20 6510dtvcore.c:2202,483-698,739-789,1101-1110,1169-1177,1398-1408,1456-1470,1521-1568,1613-1637 and 1541 6510core.c:2843,563-578,758-815,1100-1135,1204-1237,1509-1548,1606-1650,1704-1755,1824-1907 and drive/drivecpu.c:132-141.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SRE-ZPX-001`.

## FR-MOS6502-OP-ANC-IMM0B-001 VIC-20 MOS 6502 ANC IMM0B opcode 0B

**ID:** FR-MOS6502-OP-ANC-IMM0B-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1925 and vice/src/6510dtvcore.c:773.

### Acceptance criteria

- `ac-state` Store original A AND the immediate byte in A. Set N and C from result bit 7 and Z iff the result is zero. Preserve X, Y, SP and all other flags.
- `ac-bus` Use the fetched immediate byte and issue no additional body data read or write.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 2 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-immediate-result` AND A and the fetched byte, write A, set N/Z from A, and copy result bit 7 to C. Both immediate encodings perform this operation. Preserve every unlisted flag and register. D does not change these operations.
- `ac-immediate-clock-order` Close two fetch clocks with opening registers and PC visible, then publish the ALU changes and advance PC by two modulo 65536 before the following clock. Consume no data reads, dummy reads or writes after fetch. Pinned VIC-20 6510dtvcore.c:1925,131-149,773-779,825-882,937-946,1280-1337,1551-1559,1842 and 1541 6510core.c:2544,793-800,847-893,955-963,1389-1436,1735-1745.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ANC-IMM0B-001`.

## FR-MOS6502-OP-ANC-IMM2B-001 VIC-20 MOS 6502 ANC IMM2B opcode 2B

**ID:** FR-MOS6502-OP-ANC-IMM2B-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1926 and vice/src/6510dtvcore.c:773.

### Acceptance criteria

- `ac-state` Store original A AND the immediate byte in A. Set N and C from result bit 7 and Z iff the result is zero. Preserve X, Y, SP and all other flags.
- `ac-bus` Use the fetched immediate byte and issue no additional body data read or write.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 2 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-immediate-result` AND A and the fetched byte, write A, set N/Z from A, and copy result bit 7 to C. Both immediate encodings perform this operation. Preserve every unlisted flag and register. D does not change these operations.
- `ac-immediate-clock-order` Close two fetch clocks with opening registers and PC visible, then publish the ALU changes and advance PC by two modulo 65536 before the following clock. Consume no data reads, dummy reads or writes after fetch. Pinned VIC-20 6510dtvcore.c:1926,131-149,773-779,825-882,937-946,1280-1337,1551-1559,1842 and 1541 6510core.c:2545,793-800,847-893,955-963,1389-1436,1735-1745.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ANC-IMM2B-001`.

## FR-MOS6502-OP-ANE-IMM-001 VIC-20 MOS 6502 ANE IMM opcode 8B

**ID:** FR-MOS6502-OP-ANE-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2374 and vice/src/6510dtvcore.c:864.

### Acceptance criteria

- `ac-state` Store (original A OR $EF) AND original X AND the immediate byte in A. If the opcode IRQ-enable marker signals a fetch steal, consume that marker and use $EE in place of $EF. Set last-opcode information to $80 after executing the operation. Set N from result bit 7 and Z iff the result is zero. Preserve X, Y and SP. Preserve the other status bits.
- `ac-bus` Use the fetched immediate byte and issue no additional body data read or write.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 2 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-immediate-result` On stock VIC-20 and 1541, write (A OR EF) AND X AND the fetched byte to A, then derive N/Z from A. VIC-20 clears prior opcode-info at dispatch; its alternate EE branch needs a first-fetch steal signal that the stock VIC-20 does not supply. The compiled DRIVE_CPU branch selects EF directly. In the VIC-20 core ANE records opcode-info 80 after publishing the result. Preserve every unlisted flag and register. D does not change these operations.
- `ac-immediate-clock-order` Close two fetch clocks with opening registers and PC visible, then publish the ALU changes and advance PC by two modulo 65536 before the following clock. Consume no data reads, dummy reads or writes after fetch. Pinned VIC-20 6510dtvcore.c:2374,131-149,773-779,825-882,937-946,1280-1337,1551-1559,1842 and 1541 6510core.c:3032,793-800,847-893,955-963,1389-1436,1735-1745.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ANE-IMM-001`.

## FR-MOS6502-OP-ASR-IMM-001 VIC-20 MOS 6502 ASR IMM opcode 4B

**ID:** FR-MOS6502-OP-ASR-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2162 and vice/src/6510dtvcore.c:937.

### Acceptance criteria

- `ac-state` Compute original A AND the immediate byte. Set C from bit 0 of that intermediate and store its logical right shift by one in A. Clear N and set Z iff the shifted result is zero. Preserve X, Y, SP and all other flags.
- `ac-bus` Use the fetched immediate byte and issue no additional body data read or write.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 2 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-immediate-result` AND A and the fetched byte, copy bit 0 of that intermediate byte to C, write its logical right shift to A, and derive N/Z from A. Preserve every unlisted flag and register. D does not change these operations.
- `ac-immediate-clock-order` Close two fetch clocks with opening registers and PC visible, then publish the ALU changes and advance PC by two modulo 65536 before the following clock. Consume no data reads, dummy reads or writes after fetch. Pinned VIC-20 6510dtvcore.c:2162,131-149,773-779,825-882,937-946,1280-1337,1551-1559,1842 and 1541 6510core.c:2792,793-800,847-893,955-963,1389-1436,1735-1745.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-ASR-IMM-001`.

## FR-MOS6502-OP-LXA-IMM-001 VIC-20 MOS 6502 LXA IMM opcode AB

**ID:** FR-MOS6502-OP-LXA-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2502 and vice/src/6510dtvcore.c:1319.

### Acceptance criteria

- `ac-state` Store (original A OR $EE) AND the immediate byte into A and X. Consume the steal marker if present. Both branches use $EE. Set last-opcode information to $80 after executing the operation. Set N from result bit 7 and Z iff the result is zero. Preserve Y and SP. Preserve the other status bits.
- `ac-bus` Use the fetched immediate byte and issue no additional body data read or write.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 2 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-immediate-result` Write (A OR EE) AND the fetched byte to both A and X and derive N/Z from the result. VIC-20 uses EE in both source branches and records opcode-info 80 after publishing the result. Stock VIC-20 does not supply the first-fetch steal signal; DRIVE_CPU selects the unconditional branch. Preserve every unlisted flag and register. D does not change these operations.
- `ac-immediate-clock-order` Close two fetch clocks with opening registers and PC visible, then publish the ALU changes and advance PC by two modulo 65536 before the following clock. Consume no data reads, dummy reads or writes after fetch. Pinned VIC-20 6510dtvcore.c:2502,131-149,773-779,825-882,937-946,1280-1337,1551-1559,1842 and 1541 6510core.c:3160,793-800,847-893,955-963,1389-1436,1735-1745.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-LXA-IMM-001`.

## FR-MOS6502-OP-SBX-IMM-001 VIC-20 MOS 6502 SBX IMM opcode CB

**ID:** FR-MOS6502-OP-SBX-IMM-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2622 and vice/src/6510dtvcore.c:1551.

### Acceptance criteria

- `ac-state` Subtract the immediate byte from (original A AND original X). Store the low difference byte in X. Set C iff there is no unsigned borrow, set N from result bit 7, and set Z iff the result is zero. Preserve A, Y, SP and all other status bits. Apply the same subtraction when decimal mode is set.
- `ac-bus` Use the fetched immediate byte and issue no additional body data read or write.
- `ac-timing` Advance PC by 2 bytes modulo 65536 and use 2 intrinsic CPU clocks. Count machine-level wait separately.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-immediate-result` Subtract the immediate byte from A AND X, write the low byte to X, set C when no unsigned borrow occurred, and derive N/Z from X. Preserve A. Preserve every unlisted flag and register. D does not change these operations.
- `ac-immediate-clock-order` Close two fetch clocks with opening registers and PC visible, then publish the ALU changes and advance PC by two modulo 65536 before the following clock. Consume no data reads, dummy reads or writes after fetch. Pinned VIC-20 6510dtvcore.c:2622,131-149,773-779,825-882,937-946,1280-1337,1551-1559,1842 and 1541 6510core.c:3282,793-800,847-893,955-963,1389-1436,1735-1745.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-SBX-IMM-001`.

## FR-MOS6502-OP-BRK-IMP-001 VIC-20 MOS 6502 BRK IMP opcode 00

**ID:** FR-MOS6502-OP-BRK-IMP-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1846 and vice/src/6510dtvcore.c:1009.

### Acceptance criteria

- `ac-stack` Export registers, advance the return PC by two modulo 65536, set the internal break bit, then push return high byte, return low byte and status in that order. The pushed status has break and the unused bit set and reflects the I value before interrupt entry sets it. Use page one and decrement the 8-bit stack pointer after every push.
- `ac-nmi` After the stack writes and alarm processing, take a pending NMI that has reached its interrupt-delay threshold. Acknowledge it, set I, read the little-endian vector at $FFFA and $FFFB, and load it into PC.
- `ac-default-vector` When no higher-priority eligible interrupt changes the vector selection, set I and read the little-endian BRK vector at $FFFE and $FFFF. Load that address into PC. Preserve A, X, Y and D.
- `ac-timing` Use seven intrinsic CPU clocks before any machine-level wait.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-brk-stack-and-status` Before the first push advance guest PC by two modulo 65536 and set B. Push PCH, PCL, then the original status with B and U set to page one, decrementing S modulo 256 after each. After pushing status set I and preserve A, X, Y, decimal and the remaining result flags.
- `ac-brk-clock-order` After two fetch clocks VIC-20 writes PCH, PCL, and status individually in slots three to five, reads low then high vector bytes in slots six and seven, and publishes the handler PC after slot seven. On 1541 PCH and PCL write callbacks are grouped in slot three, status writes in slot five, and both vector reads and handler PC publication are grouped in slot six before its closing clock. Slot seven has no bus callback. No path inserts interrupt-entry dummy callbacks in place of the two BRK fetches. Pinned VIC-20 6510dtvcore.c:1846,314-349,1009-1017,1842-1848 and 1541 6510core.c:2455,371,998-1038,2452-2457, drive/drivecpu.c:132-134 and mainviccpu.c:489-515.
- `ac-brk-vector-arbitration` Select FFFE/FFFF normally. On VIC-20 arbitrate just after the status push closes: an NMI at least two source clocks old selects FFFA/FFFB, acknowledges the pending edge and retains the BRK stack frame. An NMI younger than two source clocks stays pending, and the retained BRK opcode-info defers ordinary NMI entry until after the first handler opcode. Stock 1541 has no wired NMI. Its matured, unmasked IRQ branch uses the same FFFE/FFFF vector and clears the native IRQ-pending credit without lowering the physical IRQ input.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-BRK-IMP-001`.

## FR-MOS6502-OP-JAM-IMP02-001 VIC-20 MOS 6502 JAM IMP02 opcode 02

**ID:** FR-MOS6502-OP-JAM-IMP02-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1854 and vice/src/6510dtvcore.c:1022.

### Acceptance criteria

- `ac-rom-disallowed` If the current mapped address disallows ROM traps, do not invoke the trap handler. Set the jammed state and take the JAM action.
- `ac-rom-miss` If ROM traps are allowed but the handler returns unsigned $FFFFFFFF, set the jammed state and take the JAM action.
- `ac-rom-handled` If the handler returns zero, import the handler-updated registers and continue from the handler-installed resume PC. Do not jam and do not rewind the fetch.
- `ac-rom-replace` If the handler returns a nonzero value other than unsigned $FFFFFFFF, rewind the fetch, install the returned packed original instruction bytes, import registers, and redispatch without fetching a new instruction. The VIC-20 rewind macro leaves the elapsed fetch clocks in place.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.
- `ac-jam-rom-trap-admission` Only byte 02 tests ROM trap admission. VIC-20 permits a trap only at E000 or higher. The handler returns FFFFFFFF when unmatched, producing ordinary JAM. A matching handled patch imports the resumed PC and registers without setting JAM. A matching declined patch supplies the original opcode packet and redispatches without refetch. VIC-20 does not rewind its fetch clocks. Source vic20mem.c:592-595, traps.c:357-383 and 6510dtvcore.c:1019-1040.
- `ac-drive-rom-idle-trap` 1541 checks the configured drive trap address on byte 02. On a match it sets the continuation PC and, for trap-idle mode only, changes the drive clock to the earlier of the next alarm and stop clock. It returns zero without entering JAM; an unmatched trap returns FFFFFFFF and uses the ordinary rewind and JAM path. Source drive/drivecpu.c:271-290,411-415 and 6510core.c:1242-1260.
- `ac-drive-disabled-trap-ffff` In factory no-idle mode, both the trap address and continuation are -1. The 1541 handler casts them to 16 bits. A byte 02 fetched at FFFF therefore reads the wrapped operand at 0000, retains both fetch clocks, and resumes at FFFF without setting the JAM flag or selecting a host action. Byte 02 at another address and other JAM bytes at FFFF use ordinary JAM. For a valid optional EC9B patch, the 1541 ROM mapping still uses ordinary reads of the original bytes because its direct fetch limit is zero. Keep the raw JMP visible on that path. Pinned drive/drive-resources.c:393, drive/driverom.c:236-259,295-308, drive/drivecpu.c:271-290, drive/iec/memiec.c:54-65,169-176, drive/drivemem.c:177-181,235-237 and 6510core.c:1242-1260,2187-2240.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMP02-001`.

## FR-MOS6502-OP-JAM-IMP12-001 VIC-20 MOS 6502 JAM IMP12 opcode 12

**ID:** FR-MOS6502-OP-JAM-IMP12-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1868 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector 12, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMP12-001`.

## FR-MOS6502-OP-JAM-IMP22-001 VIC-20 MOS 6502 JAM IMP22 opcode 22

**ID:** FR-MOS6502-OP-JAM-IMP22-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1859 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector 22, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMP22-001`.

## FR-MOS6502-OP-JAM-IMP32-001 VIC-20 MOS 6502 JAM IMP32 opcode 32

**ID:** FR-MOS6502-OP-JAM-IMP32-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1869 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector 32, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMP32-001`.

## FR-MOS6502-OP-JAM-IMP42-001 VIC-20 MOS 6502 JAM IMP42 opcode 42

**ID:** FR-MOS6502-OP-JAM-IMP42-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1870 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector 42, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMP42-001`.

## FR-MOS6502-OP-JAM-IMP52-001 VIC-20 MOS 6502 JAM IMP52 opcode 52

**ID:** FR-MOS6502-OP-JAM-IMP52-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1860 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector 52, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMP52-001`.

## FR-MOS6502-OP-JAM-IMP62-001 VIC-20 MOS 6502 JAM IMP62 opcode 62

**ID:** FR-MOS6502-OP-JAM-IMP62-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1861 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector 62, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMP62-001`.

## FR-MOS6502-OP-JAM-IMP72-001 VIC-20 MOS 6502 JAM IMP72 opcode 72

**ID:** FR-MOS6502-OP-JAM-IMP72-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1862 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector 72, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMP72-001`.

## FR-MOS6502-OP-JAM-IMP92-001 VIC-20 MOS 6502 JAM IMP92 opcode 92

**ID:** FR-MOS6502-OP-JAM-IMP92-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1863 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector 92, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMP92-001`.

## FR-MOS6502-OP-JAM-IMPB2-001 VIC-20 MOS 6502 JAM IMPB2 opcode B2

**ID:** FR-MOS6502-OP-JAM-IMPB2-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1864 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector B2, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMPB2-001`.

## FR-MOS6502-OP-JAM-IMPD2-001 VIC-20 MOS 6502 JAM IMPD2 opcode D2

**ID:** FR-MOS6502-OP-JAM-IMPD2-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1865 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector D2, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMPD2-001`.

## FR-MOS6502-OP-JAM-IMPF2-001 VIC-20 MOS 6502 JAM IMPF2 opcode F2

**ID:** FR-MOS6502-OP-JAM-IMPF2-001

Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:1866 and vice/src/mainviccpu.c:607.

### Acceptance criteria

- `ac-decode` On selector F2, set the jammed state without calling the ROM trap handler. Preserve the instruction PC when entering JAM.
- `ac-jam-entry` Rewind the initial fetch before taking the machine JAM action. The VIC-20 rewind macro leaves the elapsed fetch clocks in place. While the CPU remains jammed, continue the core fetch path but force the saved jam-causing opcode. Clear pending IRQ and NMI in the jam check and clear the jam state when reset is pending.
- `ac-machine-action` Export the CPU registers for the machine callback. On CPU-reset action, run the reset interrupt path. On power-cycle action, power up the machine before reset. On monitor action, start the monitor and re-import registers. On the default action, add one clock after the rewind path.
- `ac-shared-fetch-path` Issue 2 mapped instruction reads on successive clocks. VIC-20 uses the selected translated KERNAL view below FFFD when JUMP or register import selected that window. Packed VICE reads three bytes at the opcode clock and scalar VICE reads direct bytes during their corresponding clocks. Both consume 2 fetch clocks. An INC_PC crossing into KERNAL alone does not open the window. Stock 1541 uses mapped reads. Pinned vic20cpu.c:114-162, mainviccpu.c:74-80, vic20mem.c:497-504 and drive/iec/memiec.c:136-174.
- `ac-jam-clock-order` VIC-20 does not rewind FETCH, so continuing JAM uses two fetch clocks and one idle clock with no extra bus access. 1541 rewinds the source clock by two after FETCH and advances it once on continued JAM; the ordered mapped reads are still performed. Preserve the first JAM opcode across repeated fetches even if memory at PC changes. A continued JAM preserves the instruction PC and all CPU registers. Source 6510dtvcore.c:1721-1745,1792-1814,1854-1875, vic20cpu.c:41-49, mainviccpu.c:607-628; 6510core.c:122,2308-2319,2375-2394,2463-2484 and drive/drivecpu.c:521-538.
- `ac-jam-latch-and-interrupts` While jammed, discard outstanding IRQ and NMI for instruction admission. Reset removes the JAM latch. Continuing leaves the latch set and selects no second host action, irrespective of the value subsequently fetched at the jam address.
- `ac-jam-host-action` Honor the selected first-JAM machine action at its source boundary. VIC-20 reset enters CPU reset, power cycle invokes machine power-up before reset, monitor enters monitor and imports the register state. The drive sets PC to EAA0, refreshes the mapped window and requests host reset or host power cycle; monitor enters the drive monitor. Repeated JAM calls use the continue action. Host action source machine.c:103-164, drive/drive.c:613-677, mainviccpu.c:607-628 and drive/drivecpu.c:521-538.

Traceability includes `TR-CPU-TICK-001`, `TR-VICE-ORACLE-001`, and `TEST-MOS6502-OP-JAM-IMPF2-001`.
