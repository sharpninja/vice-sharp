# MOS 6510 opcode functional requirements

Source pin `cc67418cba58e71d8e70fd353e9de47199ad2075`.

## FR-MOS6510-OP-JMP-ABS-001 MOS 6510 $4C JMP Absolute

**ID:** FR-MOS6510-OP-JMP-ABS-001

Execute MOS 6510 JMP Absolute ($4C) with the clock and bus behavior of Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2166. Opcode fetch uses c64/c64cpusc.c:124-179. JUMP applies the target using mainc64cpu.c:85-91.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and two address bytes on three successive available CPU clocks, modulo 65536. The instruction PC and registers remain visible through all three closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-direct-target` Use the two fetched bytes as the little-endian target. Apply the target after the high operand fetch closes. When no interrupt is admitted, begin the target opcode fetch at the committed PC on the next CPU clock. There is no intervening pointer or dummy access. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-registers` Preserve A, X, Y, S and all status flags from opcode fetch through application of the target.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JMP-ABS-001`.

## FR-MOS6510-OP-JMP-IND-001 MOS 6510 $6C JMP Indirect

**ID:** FR-MOS6510-OP-JMP-IND-001

Execute MOS 6510 JMP Indirect ($6C) with the clock and bus behavior of Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2270. Opcode fetch uses c64/c64cpusc.c:124-179. JUMP applies the target using mainc64cpu.c:85-91.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and two address bytes on three successive available CPU clocks, modulo 65536. The instruction PC and registers remain visible through all three closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pointer-low` After the high operand fetch closes, issue one ordinary low target-byte read at the 16-bit operand pointer. The pointer low and high byte reads use distinct CPU clocks.
- `ac-pointer-same-page` If the operand pointer low byte is less than 255, read the high target byte from the next address in the same page.
- `ac-pointer-wrap` If the operand pointer low byte is 255, read the high target byte from offset zero in that same page. For pointer FFFF this read is at FF00.
- `ac-indirect-target` Apply the little-endian target after the high pointer read closes. When no interrupt intervenes, fetch the target opcode on the next available CPU clock.
- `ac-registers` Preserve A, X, Y, S and all status flags from opcode fetch through application of the target.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JMP-IND-001`.

## FR-MOS6510-OP-DEY-IMP-001 MOS 6510 $88 DEY Implied

**ID:** FR-MOS6510-OP-DEY-IMP-001

Execute MOS 6510 DEY ($88) with the register and bus behavior of Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2366. The corresponding implied instruction macro follows the two-byte x64sc fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following byte on separate available CPU clocks. Preserve pre-operation PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-index-update` After the second fetch gate, decrement Y by one with byte wrap.
- `ac-index-flags` Set Z iff the resulting Y is zero, and N from bit 7 of the result. Preserve the remaining status bits and the other registers.
- `ac-next-opcode` Advance PC by one modulo 65536 before the next opcode fetch. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. There is no intervening operand or dummy clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DEY-IMP-001`.

## FR-MOS6510-OP-INY-IMP-001 MOS 6510 $C8 INY Implied

**ID:** FR-MOS6510-OP-INY-IMP-001

Execute MOS 6510 INY ($C8) with the register and bus behavior of Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2610. The corresponding implied instruction macro follows the two-byte x64sc fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following byte on separate available CPU clocks. Preserve pre-operation PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-index-update` After the second fetch gate, increment Y by one with byte wrap.
- `ac-index-flags` Set Z iff the resulting Y is zero, and N from bit 7 of the result. Preserve the remaining status bits and the other registers.
- `ac-next-opcode` Advance PC by one modulo 65536 before the next opcode fetch. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. There is no intervening operand or dummy clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-INY-IMP-001`.

## FR-MOS6510-OP-DEX-IMP-001 MOS 6510 $CA DEX Implied

**ID:** FR-MOS6510-OP-DEX-IMP-001

Execute MOS 6510 DEX ($CA) with the register and bus behavior of Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2618. The corresponding implied instruction macro follows the two-byte x64sc fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following byte on separate available CPU clocks. Preserve pre-operation PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-index-update` After the second fetch gate, decrement X by one with byte wrap.
- `ac-index-flags` Set Z iff the resulting X is zero, and N from bit 7 of the result. Preserve the remaining status bits and the other registers.
- `ac-next-opcode` Advance PC by one modulo 65536 before the next opcode fetch. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. There is no intervening operand or dummy clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DEX-IMP-001`.

## FR-MOS6510-OP-INX-IMP-001 MOS 6510 $E8 INX Implied

**ID:** FR-MOS6510-OP-INX-IMP-001

Execute MOS 6510 INX ($E8) with the register and bus behavior of Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, vice/src/6510dtvcore.c:2718. The corresponding implied instruction macro follows the two-byte x64sc fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following byte on separate available CPU clocks. Preserve pre-operation PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-index-update` After the second fetch gate, increment X by one with byte wrap.
- `ac-index-flags` Set Z iff the resulting X is zero, and N from bit 7 of the result. Preserve the remaining status bits and the other registers.
- `ac-next-opcode` Advance PC by one modulo 65536 before the next opcode fetch. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. There is no intervening operand or dummy clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-INX-IMP-001`.

## FR-MOS6510-OP-ORA-INDX-001 MOS 6510 $01 ORA INDX

**ID:** FR-MOS6510-OP-ORA-INDX-001

Match ORA and INDX in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1850, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the zero-extended second fetch byte. Compute the pointer by adding X to that byte modulo 256.
- `ac-operand-2` Read the pointer low and high bytes on consecutive available clocks. Read the high byte at pointer plus one modulo 256, including the FF-to-00 wrap.
- `ac-operand-3` Read the operand once from the resulting little-endian target on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise inclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ORA-INDX-001`.

## FR-MOS6510-OP-ORA-ZP-001 MOS 6510 $05 ORA ZP

**ID:** FR-MOS6510-OP-ORA-ZP-001

Match ORA and ZP in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1901, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` After the two fetches, read the operand once at the zero-extended second fetch byte.
- `ac-registers` After the final operand clock, replace A with the bitwise inclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ORA-ZP-001`.

## FR-MOS6510-OP-ORA-IMM-001 MOS 6510 $09 ORA IMM

**ID:** FR-MOS6510-OP-ORA-IMM-001

Match ORA and IMM in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1917, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte as the operand without issuing a separate data transfer.
- `ac-registers` After the final operand clock, replace A with the bitwise inclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ORA-IMM-001`.

## FR-MOS6510-OP-ORA-ABS-001 MOS 6510 $0D ORA ABS

**ID:** FR-MOS6510-OP-ORA-ABS-001

Match ORA and ABS in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1934, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` After the three fetches, read the operand once at the little-endian address from the second and third fetch bytes.
- `ac-registers` After the final operand clock, replace A with the bitwise inclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 3 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ORA-ABS-001`.

## FR-MOS6510-OP-ORA-INDY-001 MOS 6510 $11 ORA INDY

**ID:** FR-MOS6510-OP-ORA-INDY-001

Match ORA and INDY in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1950, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the pointer low and high bytes at the second fetch byte and that byte plus one modulo 256, on separate available clocks. The high byte uses address 00 when the second fetch byte is FF.
- `ac-operand-2` Add Y to the resulting pointer modulo 65536. Within the same page, read the final address without a dummy cycle.
- `ac-operand-3` On a page crossing, including address-space wrap, dummy-read the original page with the effective low byte, then read the corrected address on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise inclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ORA-INDY-001`.

## FR-MOS6510-OP-ORA-ZPX-001 MOS 6510 $15 ORA ZPX

**ID:** FR-MOS6510-OP-ORA-ZPX-001

Match ORA and ZPX in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1967, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` After the two fetches, issue a dummy read at the zero-extended second fetch byte.
- `ac-operand-2` On the next available clock, read the operand at the second fetch byte plus X modulo 256. The address wraps in zero page when the sum exceeds 255.
- `ac-registers` After the final operand clock, replace A with the bitwise inclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ORA-ZPX-001`.

## FR-MOS6510-OP-ORA-ABSY-001 MOS 6510 $19 ORA ABSY

**ID:** FR-MOS6510-OP-ORA-ABSY-001

Match ORA and ABSY in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1983, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add Y to the fetched little-endian address modulo 65536. Within the same page, read the final address without a dummy cycle.
- `ac-operand-2` On a page crossing, including a wrap through FFFF to page zero, read the original high page with the effective low byte as a dummy, then read the corrected address on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise inclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 3 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ORA-ABSY-001`.

## FR-MOS6510-OP-ORA-ABSX-001 MOS 6510 $1D ORA ABSX

**ID:** FR-MOS6510-OP-ORA-ABSX-001

Match ORA and ABSX in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2010, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add X to the fetched little-endian address modulo 65536. Within the same page, read the final address without a dummy cycle.
- `ac-operand-2` On a page crossing, including a wrap through FFFF to page zero, read the original high page with the effective low byte as a dummy, then read the corrected address on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise inclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 3 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ORA-ABSX-001`.

## FR-MOS6510-OP-AND-INDX-001 MOS 6510 $21 AND INDX

**ID:** FR-MOS6510-OP-AND-INDX-001

Match AND and INDX in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2026, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the zero-extended second fetch byte. Compute the pointer by adding X to that byte modulo 256.
- `ac-operand-2` Read the pointer low and high bytes on consecutive available clocks. Read the high byte at pointer plus one modulo 256, including the FF-to-00 wrap.
- `ac-operand-3` Read the operand once from the resulting little-endian target on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise AND of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-AND-INDX-001`.

## FR-MOS6510-OP-AND-ZP-001 MOS 6510 $25 AND ZP

**ID:** FR-MOS6510-OP-AND-ZP-001

Match AND and ZP in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2038, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` After the two fetches, read the operand once at the zero-extended second fetch byte.
- `ac-registers` After the final operand clock, replace A with the bitwise AND of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-AND-ZP-001`.

## FR-MOS6510-OP-AND-IMM-001 MOS 6510 $29 AND IMM

**ID:** FR-MOS6510-OP-AND-IMM-001

Match AND and IMM in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2054, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte as the operand without issuing a separate data transfer.
- `ac-registers` After the final operand clock, replace A with the bitwise AND of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-AND-IMM-001`.

## FR-MOS6510-OP-AND-ABS-001 MOS 6510 $2D AND ABS

**ID:** FR-MOS6510-OP-AND-ABS-001

Match AND and ABS in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2066, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` After the three fetches, read the operand once at the little-endian address from the second and third fetch bytes.
- `ac-registers` After the final operand clock, replace A with the bitwise AND of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 3 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-AND-ABS-001`.

## FR-MOS6510-OP-AND-INDY-001 MOS 6510 $31 AND INDY

**ID:** FR-MOS6510-OP-AND-INDY-001

Match AND and INDY in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2082, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the pointer low and high bytes at the second fetch byte and that byte plus one modulo 256, on separate available clocks. The high byte uses address 00 when the second fetch byte is FF.
- `ac-operand-2` Add Y to the resulting pointer modulo 65536. Within the same page, read the final address without a dummy cycle.
- `ac-operand-3` On a page crossing, including address-space wrap, dummy-read the original page with the effective low byte, then read the corrected address on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise AND of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-AND-INDY-001`.

## FR-MOS6510-OP-AND-ZPX-001 MOS 6510 $35 AND ZPX

**ID:** FR-MOS6510-OP-AND-ZPX-001

Match AND and ZPX in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2090, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` After the two fetches, issue a dummy read at the zero-extended second fetch byte.
- `ac-operand-2` On the next available clock, read the operand at the second fetch byte plus X modulo 256. The address wraps in zero page when the sum exceeds 255.
- `ac-registers` After the final operand clock, replace A with the bitwise AND of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-AND-ZPX-001`.

## FR-MOS6510-OP-AND-ABSY-001 MOS 6510 $39 AND ABSY

**ID:** FR-MOS6510-OP-AND-ABSY-001

Match AND and ABSY in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2106, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add Y to the fetched little-endian address modulo 65536. Within the same page, read the final address without a dummy cycle.
- `ac-operand-2` On a page crossing, including a wrap through FFFF to page zero, read the original high page with the effective low byte as a dummy, then read the corrected address on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise AND of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 3 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-AND-ABSY-001`.

## FR-MOS6510-OP-AND-ABSX-001 MOS 6510 $3D AND ABSX

**ID:** FR-MOS6510-OP-AND-ABSX-001

Match AND and ABSX in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2114, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add X to the fetched little-endian address modulo 65536. Within the same page, read the final address without a dummy cycle.
- `ac-operand-2` On a page crossing, including a wrap through FFFF to page zero, read the original high page with the effective low byte as a dummy, then read the corrected address on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise AND of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 3 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-AND-ABSX-001`.

## FR-MOS6510-OP-EOR-INDX-001 MOS 6510 $41 EOR INDX

**ID:** FR-MOS6510-OP-EOR-INDX-001

Match EOR and INDX in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2130, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the zero-extended second fetch byte. Compute the pointer by adding X to that byte modulo 256.
- `ac-operand-2` Read the pointer low and high bytes on consecutive available clocks. Read the high byte at pointer plus one modulo 256, including the FF-to-00 wrap.
- `ac-operand-3` Read the operand once from the resulting little-endian target on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise exclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-EOR-INDX-001`.

## FR-MOS6510-OP-EOR-ZP-001 MOS 6510 $45 EOR ZP

**ID:** FR-MOS6510-OP-EOR-ZP-001

Match EOR and ZP in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2138, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` After the two fetches, read the operand once at the zero-extended second fetch byte.
- `ac-registers` After the final operand clock, replace A with the bitwise exclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-EOR-ZP-001`.

## FR-MOS6510-OP-EOR-IMM-001 MOS 6510 $49 EOR IMM

**ID:** FR-MOS6510-OP-EOR-IMM-001

Match EOR and IMM in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2154, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte as the operand without issuing a separate data transfer.
- `ac-registers` After the final operand clock, replace A with the bitwise exclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-EOR-IMM-001`.

## FR-MOS6510-OP-EOR-ABS-001 MOS 6510 $4D EOR ABS

**ID:** FR-MOS6510-OP-EOR-ABS-001

Match EOR and ABS in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2170, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` After the three fetches, read the operand once at the little-endian address from the second and third fetch bytes.
- `ac-registers` After the final operand clock, replace A with the bitwise exclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 3 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-EOR-ABS-001`.

## FR-MOS6510-OP-EOR-INDY-001 MOS 6510 $51 EOR INDY

**ID:** FR-MOS6510-OP-EOR-INDY-001

Match EOR and INDY in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2186, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the pointer low and high bytes at the second fetch byte and that byte plus one modulo 256, on separate available clocks. The high byte uses address 00 when the second fetch byte is FF.
- `ac-operand-2` Add Y to the resulting pointer modulo 65536. Within the same page, read the final address without a dummy cycle.
- `ac-operand-3` On a page crossing, including address-space wrap, dummy-read the original page with the effective low byte, then read the corrected address on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise exclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-EOR-INDY-001`.

## FR-MOS6510-OP-EOR-ZPX-001 MOS 6510 $55 EOR ZPX

**ID:** FR-MOS6510-OP-EOR-ZPX-001

Match EOR and ZPX in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2194, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` After the two fetches, issue a dummy read at the zero-extended second fetch byte.
- `ac-operand-2` On the next available clock, read the operand at the second fetch byte plus X modulo 256. The address wraps in zero page when the sum exceeds 255.
- `ac-registers` After the final operand clock, replace A with the bitwise exclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 2 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-EOR-ZPX-001`.

## FR-MOS6510-OP-EOR-ABSY-001 MOS 6510 $59 EOR ABSY

**ID:** FR-MOS6510-OP-EOR-ABSY-001

Match EOR and ABSY in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2210, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add Y to the fetched little-endian address modulo 65536. Within the same page, read the final address without a dummy cycle.
- `ac-operand-2` On a page crossing, including a wrap through FFFF to page zero, read the original high page with the effective low byte as a dummy, then read the corrected address on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise exclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 3 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-EOR-ABSY-001`.

## FR-MOS6510-OP-EOR-ABSX-001 MOS 6510 $5D EOR ABSX

**ID:** FR-MOS6510-OP-EOR-ABSX-001

Match EOR and ABSX in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2218, including the selected GET macro and the c64/c64cpusc.c FETCH_OPCODE sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available CPU clocks, wrapping addresses at 65536. Preserve the visible PC, accumulator and status through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add X to the fetched little-endian address modulo 65536. Within the same page, read the final address without a dummy cycle.
- `ac-operand-2` On a page crossing, including a wrap through FFFF to page zero, read the original high page with the effective low byte as a dummy, then read the corrected address on the next available clock.
- `ac-registers` After the final operand clock, replace A with the bitwise exclusive OR of A and the observed operand. Set Z exactly for a zero result and N from bit 7. Preserve X, Y, S and the other status bits.
- `ac-successor` Apply the PC increment of 3 modulo 65536 after the final operand clock. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-EOR-ABSX-001`.

## FR-MOS6510-OP-NOP-ZP04-001 MOS 6510 $04 NOP ZP

**ID:** FR-MOS6510-OP-NOP-ZP04-001

Match opcode $04 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1895, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` After the operand fetch, dummy-read the zero-extended operand address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ZP04-001`.

## FR-MOS6510-OP-NOP-ABS-001 MOS 6510 $0C NOP ABS

**ID:** FR-MOS6510-OP-NOP-ABS-001

Match opcode $0C at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1930, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` After the high operand fetch, dummy-read the fetched little-endian address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ABS-001`.

## FR-MOS6510-OP-NOP-ZPX14-001 MOS 6510 $14 NOP ZPX

**ID:** FR-MOS6510-OP-NOP-ZPX14-001

Match opcode $14 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1958, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Dummy-read the zero-extended operand address, then dummy-read the address plus X modulo 256 on the next available clock. Keep both reads on zero page even when addition wraps.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ZPX14-001`.

## FR-MOS6510-OP-NOP-IMP1A-001 MOS 6510 $1A NOP IMP

**ID:** FR-MOS6510-OP-NOP-IMP1A-001

Match opcode $1A at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1987, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. No additional operand or dummy access belongs to the current instruction.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMP1A-001`.

## FR-MOS6510-OP-NOP-ABSX1C-001 MOS 6510 $1C NOP ABSX

**ID:** FR-MOS6510-OP-NOP-ABSX1C-001

Match opcode $1C at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2001, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Add X to the fetched little-endian base modulo 65536. If the page stays the same, issue one dummy read at the effective address.
- `ac-body-2` When the page changes, including wrap past FFFF, first dummy-read the original page with the effective low byte. Dummy-read the corrected effective address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ABSX1C-001`.

## FR-MOS6510-OP-NOP-ZPX34-001 MOS 6510 $34 NOP ZPX

**ID:** FR-MOS6510-OP-NOP-ZPX34-001

Match opcode $34 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1959, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Dummy-read the zero-extended operand address, then dummy-read the address plus X modulo 256 on the next available clock. Keep both reads on zero page even when addition wraps.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ZPX34-001`.

## FR-MOS6510-OP-NOP-IMP3A-001 MOS 6510 $3A NOP IMP

**ID:** FR-MOS6510-OP-NOP-IMP3A-001

Match opcode $3A at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1988, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. No additional operand or dummy access belongs to the current instruction.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMP3A-001`.

## FR-MOS6510-OP-NOP-ABSX3C-001 MOS 6510 $3C NOP ABSX

**ID:** FR-MOS6510-OP-NOP-ABSX3C-001

Match opcode $3C at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2002, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Add X to the fetched little-endian base modulo 65536. If the page stays the same, issue one dummy read at the effective address.
- `ac-body-2` When the page changes, including wrap past FFFF, first dummy-read the original page with the effective low byte. Dummy-read the corrected effective address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ABSX3C-001`.

## FR-MOS6510-OP-NOP-ZP44-001 MOS 6510 $44 NOP ZP

**ID:** FR-MOS6510-OP-NOP-ZP44-001

Match opcode $44 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1896, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` After the operand fetch, dummy-read the zero-extended operand address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ZP44-001`.

## FR-MOS6510-OP-NOP-ZPX54-001 MOS 6510 $54 NOP ZPX

**ID:** FR-MOS6510-OP-NOP-ZPX54-001

Match opcode $54 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1960, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Dummy-read the zero-extended operand address, then dummy-read the address plus X modulo 256 on the next available clock. Keep both reads on zero page even when addition wraps.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ZPX54-001`.

## FR-MOS6510-OP-NOP-IMP5A-001 MOS 6510 $5A NOP IMP

**ID:** FR-MOS6510-OP-NOP-IMP5A-001

Match opcode $5A at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1989, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. No additional operand or dummy access belongs to the current instruction.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMP5A-001`.

## FR-MOS6510-OP-NOP-ABSX5C-001 MOS 6510 $5C NOP ABSX

**ID:** FR-MOS6510-OP-NOP-ABSX5C-001

Match opcode $5C at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2003, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Add X to the fetched little-endian base modulo 65536. If the page stays the same, issue one dummy read at the effective address.
- `ac-body-2` When the page changes, including wrap past FFFF, first dummy-read the original page with the effective low byte. Dummy-read the corrected effective address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ABSX5C-001`.

## FR-MOS6510-OP-NOP-ZP64-001 MOS 6510 $64 NOP ZP

**ID:** FR-MOS6510-OP-NOP-ZP64-001

Match opcode $64 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1897, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` After the operand fetch, dummy-read the zero-extended operand address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ZP64-001`.

## FR-MOS6510-OP-NOP-ZPX74-001 MOS 6510 $74 NOP ZPX

**ID:** FR-MOS6510-OP-NOP-ZPX74-001

Match opcode $74 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1961, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Dummy-read the zero-extended operand address, then dummy-read the address plus X modulo 256 on the next available clock. Keep both reads on zero page even when addition wraps.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ZPX74-001`.

## FR-MOS6510-OP-NOP-IMP7A-001 MOS 6510 $7A NOP IMP

**ID:** FR-MOS6510-OP-NOP-IMP7A-001

Match opcode $7A at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1990, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. No additional operand or dummy access belongs to the current instruction.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMP7A-001`.

## FR-MOS6510-OP-NOP-ABSX7C-001 MOS 6510 $7C NOP ABSX

**ID:** FR-MOS6510-OP-NOP-ABSX7C-001

Match opcode $7C at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2004, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Add X to the fetched little-endian base modulo 65536. If the page stays the same, issue one dummy read at the effective address.
- `ac-body-2` When the page changes, including wrap past FFFF, first dummy-read the original page with the effective low byte. Dummy-read the corrected effective address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ABSX7C-001`.

## FR-MOS6510-OP-NOP-IMM80-001 MOS 6510 $80 NOP IMM

**ID:** FR-MOS6510-OP-NOP-IMM80-001

Match opcode $80 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2334, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch consumes the immediate byte. No data read or dummy read follows it.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMM80-001`.

## FR-MOS6510-OP-NOP-IMM82-001 MOS 6510 $82 NOP IMM

**ID:** FR-MOS6510-OP-NOP-IMM82-001

Match opcode $82 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2335, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch consumes the immediate byte. No data read or dummy read follows it.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMM82-001`.

## FR-MOS6510-OP-NOP-IMM89-001 MOS 6510 $89 NOP IMM

**ID:** FR-MOS6510-OP-NOP-IMM89-001

Match opcode $89 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2336, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch consumes the immediate byte. No data read or dummy read follows it.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMM89-001`.

## FR-MOS6510-OP-TXA-IMP-001 MOS 6510 $8A TXA IMP

**ID:** FR-MOS6510-OP-TXA-IMP-001

Match opcode $8A at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2370, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-transfer` Copy X into A after the second fetch gate. Preserve the source and other registers and perform no additional operand, dummy, or write operation.
- `ac-flags` Set Z if and only if A is zero and N from bit 7 of A. Preserve all other status bits.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-TXA-IMP-001`.

## FR-MOS6510-OP-TYA-IMP-001 MOS 6510 $98 TYA IMP

**ID:** FR-MOS6510-OP-TYA-IMP-001

Match opcode $98 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2422, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-transfer` Copy Y into A after the second fetch gate. Preserve the source and other registers and perform no additional operand, dummy, or write operation.
- `ac-flags` Set Z if and only if A is zero and N from bit 7 of A. Preserve all other status bits.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-TYA-IMP-001`.

## FR-MOS6510-OP-TXS-IMP-001 MOS 6510 $9A TXS IMP

**ID:** FR-MOS6510-OP-TXS-IMP-001

Match opcode $9A at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2430, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-transfer` Copy X into S after the second fetch gate. Preserve the source and other registers and perform no additional operand, dummy, or write operation.
- `ac-flags` Preserve every status bit for every copied value.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-TXS-IMP-001`.

## FR-MOS6510-OP-TAY-IMP-001 MOS 6510 $A8 TAY IMP

**ID:** FR-MOS6510-OP-TAY-IMP-001

Match opcode $A8 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2490, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-transfer` Copy A into Y after the second fetch gate. Preserve the source and other registers and perform no additional operand, dummy, or write operation.
- `ac-flags` Set Z if and only if Y is zero and N from bit 7 of Y. Preserve all other status bits.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-TAY-IMP-001`.

## FR-MOS6510-OP-TAX-IMP-001 MOS 6510 $AA TAX IMP

**ID:** FR-MOS6510-OP-TAX-IMP-001

Match opcode $AA at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2498, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-transfer` Copy A into X after the second fetch gate. Preserve the source and other registers and perform no additional operand, dummy, or write operation.
- `ac-flags` Set Z if and only if X is zero and N from bit 7 of X. Preserve all other status bits.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-TAX-IMP-001`.

## FR-MOS6510-OP-TSX-IMP-001 MOS 6510 $BA TSX IMP

**ID:** FR-MOS6510-OP-TSX-IMP-001

Match opcode $BA at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2558, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-transfer` Copy S into X after the second fetch gate. Preserve the source and other registers and perform no additional operand, dummy, or write operation.
- `ac-flags` Set Z if and only if X is zero and N from bit 7 of X. Preserve all other status bits.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-TSX-IMP-001`.

## FR-MOS6510-OP-NOP-IMMC2-001 MOS 6510 $C2 NOP IMM

**ID:** FR-MOS6510-OP-NOP-IMMC2-001

Match opcode $C2 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2337, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch consumes the immediate byte. No data read or dummy read follows it.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMMC2-001`.

## FR-MOS6510-OP-NOP-ZPXD4-001 MOS 6510 $D4 NOP ZPX

**ID:** FR-MOS6510-OP-NOP-ZPXD4-001

Match opcode $D4 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1962, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Dummy-read the zero-extended operand address, then dummy-read the address plus X modulo 256 on the next available clock. Keep both reads on zero page even when addition wraps.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ZPXD4-001`.

## FR-MOS6510-OP-NOP-IMPDA-001 MOS 6510 $DA NOP IMP

**ID:** FR-MOS6510-OP-NOP-IMPDA-001

Match opcode $DA at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1991, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. No additional operand or dummy access belongs to the current instruction.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMPDA-001`.

## FR-MOS6510-OP-NOP-ABSXDC-001 MOS 6510 $DC NOP ABSX

**ID:** FR-MOS6510-OP-NOP-ABSXDC-001

Match opcode $DC at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2005, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Add X to the fetched little-endian base modulo 65536. If the page stays the same, issue one dummy read at the effective address.
- `ac-body-2` When the page changes, including wrap past FFFF, first dummy-read the original page with the effective low byte. Dummy-read the corrected effective address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ABSXDC-001`.

## FR-MOS6510-OP-NOP-IMME2-001 MOS 6510 $E2 NOP IMM

**ID:** FR-MOS6510-OP-NOP-IMME2-001

Match opcode $E2 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2338, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch consumes the immediate byte. No data read or dummy read follows it.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMME2-001`.

## FR-MOS6510-OP-NOP-IMPEA-001 MOS 6510 $EA NOP IMP

**ID:** FR-MOS6510-OP-NOP-IMPEA-001

Match opcode $EA at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1993, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. No additional operand or dummy access belongs to the current instruction.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMPEA-001`.

## FR-MOS6510-OP-NOP-ZPXF4-001 MOS 6510 $F4 NOP ZPX

**ID:** FR-MOS6510-OP-NOP-ZPXF4-001

Match opcode $F4 at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1963, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Dummy-read the zero-extended operand address, then dummy-read the address plus X modulo 256 on the next available clock. Keep both reads on zero page even when addition wraps.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ZPXF4-001`.

## FR-MOS6510-OP-NOP-IMPFA-001 MOS 6510 $FA NOP IMP

**ID:** FR-MOS6510-OP-NOP-IMPFA-001

Match opcode $FA at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1992, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. No additional operand or dummy access belongs to the current instruction.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 1 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-IMPFA-001`.

## FR-MOS6510-OP-NOP-ABSXFC-001 MOS 6510 $FC NOP ABSX

**ID:** FR-MOS6510-OP-NOP-ABSXFC-001

Match opcode $FC at native VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2006, with the c64/c64cpusc.c instruction fetch.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, from the instruction PC, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, modulo 65536. Preserve the visible PC and registers at each fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-body-1` Add X to the fetched little-endian base modulo 65536. If the page stays the same, issue one dummy read at the effective address.
- `ac-body-2` When the page changes, including wrap past FFFF, first dummy-read the original page with the effective low byte. Dummy-read the corrected effective address on the next available clock.
- `ac-preserve` Preserve A, X, Y, S and every status bit. Perform no writes.
- `ac-successor` After the final gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-NOP-ABSXFC-001`.

## FR-MOS6510-OP-LDY-IMM-001 MOS 6510 $A0 LDY IMM

**ID:** FR-MOS6510-OP-LDY-IMM-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2458.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte directly and issue no separate data read.
- `ac-load` After the final fetch closes, write the observed operand to Y. Preserve the other registers.
- `ac-flags` After the final operand or fetch clock, set Z iff the loaded byte is zero and N from its bit 7. Preserve the other flags.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDY-IMM-001`.

## FR-MOS6510-OP-LDA-INDX-001 MOS 6510 $A1 LDA INDX

**ID:** FR-MOS6510-OP-LDA-INDX-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2462.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the original zero-page pointer operand and add X modulo 256.
- `ac-operand-2` Read the low pointer byte and then the high byte one address later modulo 256 on separate clocks, including high-byte wrap from FF to 00.
- `ac-operand-3` Read the final operand at the resulting little-endian 16-bit pointer on the following clock.
- `ac-load` On the final memory read before the data gate closes, write the observed operand to A. Preserve the other registers.
- `ac-flags` After the final operand or fetch clock, set Z iff the loaded byte is zero and N from its bit 7. Preserve the other flags.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDA-INDX-001`.

## FR-MOS6510-OP-LDY-ZP-001 MOS 6510 $A4 LDY ZP

**ID:** FR-MOS6510-OP-LDY-ZP-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2474.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand once from the zero-extended second fetch byte on the clock after fetch.
- `ac-load` On the final memory read before the data gate closes, write the observed operand to Y. Preserve the other registers.
- `ac-flags` After the final operand or fetch clock, set Z iff the loaded byte is zero and N from its bit 7. Preserve the other flags.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDY-ZP-001`.

## FR-MOS6510-OP-LDA-ZP-001 MOS 6510 $A5 LDA ZP

**ID:** FR-MOS6510-OP-LDA-ZP-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2478.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand once from the zero-extended second fetch byte on the clock after fetch.
- `ac-load` On the final memory read before the data gate closes, write the observed operand to A. Preserve the other registers.
- `ac-flags` After the final operand or fetch clock, set Z iff the loaded byte is zero and N from its bit 7. Preserve the other flags.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDA-ZP-001`.

## FR-MOS6510-OP-LDX-ZP-001 MOS 6510 $A6 LDX ZP

**ID:** FR-MOS6510-OP-LDX-ZP-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2482.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand once from the zero-extended second fetch byte on the clock after fetch.
- `ac-load` On the final memory read before the data gate closes, write the observed operand to X. Preserve the other registers.
- `ac-flags` After the final operand or fetch clock, set Z iff the loaded byte is zero and N from its bit 7. Preserve the other flags.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDX-ZP-001`.

## FR-MOS6510-OP-LDA-INDY-001 MOS 6510 $B1 LDA INDY

**ID:** FR-MOS6510-OP-LDA-INDY-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2526.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the address low byte at the zero-page operand and its high byte at the successor within zero page. Each uses its own clock.
- `ac-operand-2` Add Y to the little-endian address modulo 65536. When the page stays the same, read the final operand without a dummy read.
- `ac-operand-3` When the page changes, including a wrap from FFFF, issue a dummy read on the original page with the effective low byte. Read the operand at the corrected address on the next available clock.
- `ac-load` On the final memory read before the data gate closes, write the observed operand to A. Preserve the other registers.
- `ac-flags` After the final operand or fetch clock, set Z iff the loaded byte is zero and N from its bit 7. Preserve the other flags.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDA-INDY-001`.

## FR-MOS6510-OP-LDY-ZPX-001 MOS 6510 $B4 LDY ZPX

**ID:** FR-MOS6510-OP-LDY-ZPX-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2534.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the zero-extended second fetch byte, then read the operand at that byte plus X modulo 256. Both reads use zero page, including when addition wraps.
- `ac-load` On the final memory read before the data gate closes, write the observed operand to Y. Preserve the other registers.
- `ac-flags` After the final operand or fetch clock, set Z iff the loaded byte is zero and N from its bit 7. Preserve the other flags.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDY-ZPX-001`.

## FR-MOS6510-OP-LDA-ZPX-001 MOS 6510 $B5 LDA ZPX

**ID:** FR-MOS6510-OP-LDA-ZPX-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2538.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the zero-extended second fetch byte, then read the operand at that byte plus X modulo 256. Both reads use zero page, including when addition wraps.
- `ac-load` On the final memory read before the data gate closes, write the observed operand to A. Preserve the other registers.
- `ac-flags` After the final operand or fetch clock, set Z iff the loaded byte is zero and N from its bit 7. Preserve the other flags.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDA-ZPX-001`.

## FR-MOS6510-OP-LDX-ZPY-001 MOS 6510 $B6 LDX ZPY

**ID:** FR-MOS6510-OP-LDX-ZPY-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2542.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the zero-extended second fetch byte, then read the operand at that byte plus Y modulo 256. Both reads use zero page, including when addition wraps.
- `ac-load` On the final memory read before the data gate closes, write the observed operand to X. Preserve the other registers.
- `ac-flags` After the final operand or fetch clock, set Z iff the loaded byte is zero and N from its bit 7. Preserve the other flags.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDX-ZPY-001`.

## FR-MOS6510-OP-CPY-IMM-001 MOS 6510 $C0 CPY IMM

**ID:** FR-MOS6510-OP-CPY-IMM-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2582.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte directly and issue no separate data read.
- `ac-compare` After the final read or immediate fetch, compute the byte difference of Y minus the operand. Set C iff the unsigned register value is at least the operand, Z iff the difference is zero, and N from bit 7 of the wrapped difference. Preserve all registers and the remaining status bits.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CPY-IMM-001`.

## FR-MOS6510-OP-CMP-INDX-001 MOS 6510 $C1 CMP INDX

**ID:** FR-MOS6510-OP-CMP-INDX-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2586.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the original zero-page pointer operand and add X modulo 256.
- `ac-operand-2` Read the low pointer byte and then the high byte one address later modulo 256 on separate clocks, including high-byte wrap from FF to 00.
- `ac-operand-3` Read the final operand at the resulting little-endian 16-bit pointer on the following clock.
- `ac-compare` After the final read or immediate fetch, compute the byte difference of A minus the operand. Set C iff the unsigned register value is at least the operand, Z iff the difference is zero, and N from bit 7 of the wrapped difference. Preserve all registers and the remaining status bits.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CMP-INDX-001`.

## FR-MOS6510-OP-CPY-ZP-001 MOS 6510 $C4 CPY ZP

**ID:** FR-MOS6510-OP-CPY-ZP-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2594.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand once from the zero-extended second fetch byte on the clock after fetch.
- `ac-compare` After the final read or immediate fetch, compute the byte difference of Y minus the operand. Set C iff the unsigned register value is at least the operand, Z iff the difference is zero, and N from bit 7 of the wrapped difference. Preserve all registers and the remaining status bits.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CPY-ZP-001`.

## FR-MOS6510-OP-CMP-ZP-001 MOS 6510 $C5 CMP ZP

**ID:** FR-MOS6510-OP-CMP-ZP-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2598.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand once from the zero-extended second fetch byte on the clock after fetch.
- `ac-compare` After the final read or immediate fetch, compute the byte difference of A minus the operand. Set C iff the unsigned register value is at least the operand, Z iff the difference is zero, and N from bit 7 of the wrapped difference. Preserve all registers and the remaining status bits.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CMP-ZP-001`.

## FR-MOS6510-OP-CMP-IMM-001 MOS 6510 $C9 CMP IMM

**ID:** FR-MOS6510-OP-CMP-IMM-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2614.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte directly and issue no separate data read.
- `ac-compare` After the final read or immediate fetch, compute the byte difference of A minus the operand. Set C iff the unsigned register value is at least the operand, Z iff the difference is zero, and N from bit 7 of the wrapped difference. Preserve all registers and the remaining status bits.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CMP-IMM-001`.

## FR-MOS6510-OP-CMP-INDY-001 MOS 6510 $D1 CMP INDY

**ID:** FR-MOS6510-OP-CMP-INDY-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2646.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the address low byte at the zero-page operand and its high byte at the successor within zero page. Each uses its own clock.
- `ac-operand-2` Add Y to the little-endian address modulo 65536. When the page stays the same, read the final operand without a dummy read.
- `ac-operand-3` When the page changes, including a wrap from FFFF, issue a dummy read on the original page with the effective low byte. Read the operand at the corrected address on the next available clock.
- `ac-compare` After the final read or immediate fetch, compute the byte difference of A minus the operand. Set C iff the unsigned register value is at least the operand, Z iff the difference is zero, and N from bit 7 of the wrapped difference. Preserve all registers and the remaining status bits.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CMP-INDY-001`.

## FR-MOS6510-OP-CMP-ZPX-001 MOS 6510 $D5 CMP ZPX

**ID:** FR-MOS6510-OP-CMP-ZPX-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2654.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the zero-extended second fetch byte, then read the operand at that byte plus X modulo 256. Both reads use zero page, including when addition wraps.
- `ac-compare` After the final read or immediate fetch, compute the byte difference of A minus the operand. Set C iff the unsigned register value is at least the operand, Z iff the difference is zero, and N from bit 7 of the wrapped difference. Preserve all registers and the remaining status bits.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CMP-ZPX-001`.

## FR-MOS6510-OP-CPX-IMM-001 MOS 6510 $E0 CPX IMM

**ID:** FR-MOS6510-OP-CPX-IMM-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2690.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte directly and issue no separate data read.
- `ac-compare` After the final read or immediate fetch, compute the byte difference of X minus the operand. Set C iff the unsigned register value is at least the operand, Z iff the difference is zero, and N from bit 7 of the wrapped difference. Preserve all registers and the remaining status bits.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CPX-IMM-001`.

## FR-MOS6510-OP-CPX-ZP-001 MOS 6510 $E4 CPX ZP

**ID:** FR-MOS6510-OP-CPX-ZP-001

Match dispatch and the operand helper at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2702.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and one following byte on separate available CPU clocks, modulo 65536. Preserve visible PC and registers at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand once from the zero-extended second fetch byte on the clock after fetch.
- `ac-compare` After the final read or immediate fetch, compute the byte difference of X minus the operand. Set C iff the unsigned register value is at least the operand, Z iff the difference is zero, and N from bit 7 of the wrapped difference. Preserve all registers and the remaining status bits.
- `ac-successor` Advance PC by two modulo 65536 after the last operand or fetch gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CPX-ZP-001`.

## FR-MOS6510-OP-STA-INDX-001 MOS 6510 $81 STA INDX

**ID:** FR-MOS6510-OP-STA-INDX-001

Match the ST and SET address path for this $81 dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2342. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 2 modulo 65536 before the first access from the store body.
- `ac-address-1` Dummy-read the original zero-page operand, then form the zero-page pointer from the operand plus X modulo 256.
- `ac-address-2` Read the low and high pointer bytes on separate available clocks. Read the high byte at pointer plus one modulo 256, including FF to 00.
- `ac-address-3` Write to the resulting little-endian address without a target dummy read.
- `ac-write` Emit one ordinary write of A at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STA-INDX-001`.

## FR-MOS6510-OP-STY-ZP-001 MOS 6510 $84 STY ZP

**ID:** FR-MOS6510-OP-STY-ZP-001

Match the ST and SET address path for this $84 dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2350. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 2 modulo 65536 before the first access from the store body.
- `ac-address-1` Zero-extend the second fetch byte as the write address. Perform no intervening dummy or data read.
- `ac-write` Emit one ordinary write of Y at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STY-ZP-001`.

## FR-MOS6510-OP-STA-ZP-001 MOS 6510 $85 STA ZP

**ID:** FR-MOS6510-OP-STA-ZP-001

Match the ST and SET address path for this $85 dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2354. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 2 modulo 65536 before the first access from the store body.
- `ac-address-1` Zero-extend the second fetch byte as the write address. Perform no intervening dummy or data read.
- `ac-write` Emit one ordinary write of A at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STA-ZP-001`.

## FR-MOS6510-OP-STX-ZP-001 MOS 6510 $86 STX ZP

**ID:** FR-MOS6510-OP-STX-ZP-001

Match the ST and SET address path for this $86 dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2358. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 2 modulo 65536 before the first access from the store body.
- `ac-address-1` Zero-extend the second fetch byte as the write address. Perform no intervening dummy or data read.
- `ac-write` Emit one ordinary write of X at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STX-ZP-001`.

## FR-MOS6510-OP-STY-ABS-001 MOS 6510 $8C STY ABS

**ID:** FR-MOS6510-OP-STY-ABS-001

Match the ST and SET address path for this $8C dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2378. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 3 modulo 65536 before the first access from the store body.
- `ac-address-1` Use the second and third fetch bytes as the little-endian write address. Perform no intervening dummy or data read.
- `ac-write` Emit one ordinary write of Y at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STY-ABS-001`.

## FR-MOS6510-OP-STA-ABS-001 MOS 6510 $8D STA ABS

**ID:** FR-MOS6510-OP-STA-ABS-001

Match the ST and SET address path for this $8D dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2382. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 3 modulo 65536 before the first access from the store body.
- `ac-address-1` Use the second and third fetch bytes as the little-endian write address. Perform no intervening dummy or data read.
- `ac-write` Emit one ordinary write of A at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STA-ABS-001`.

## FR-MOS6510-OP-STX-ABS-001 MOS 6510 $8E STX ABS

**ID:** FR-MOS6510-OP-STX-ABS-001

Match the ST and SET address path for this $8E dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2386. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 3 modulo 65536 before the first access from the store body.
- `ac-address-1` Use the second and third fetch bytes as the little-endian write address. Perform no intervening dummy or data read.
- `ac-write` Emit one ordinary write of X at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STX-ABS-001`.

## FR-MOS6510-OP-STA-INDY-001 MOS 6510 $91 STA INDY

**ID:** FR-MOS6510-OP-STA-INDY-001

Match the ST and SET address path for this $91 dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2398. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 2 modulo 65536 before the first access from the store body.
- `ac-address-1` Read the low byte at the original zero-page operand and the high byte at the next zero-page address modulo 256, on separate clocks.
- `ac-address-2` Add Y to the resulting address modulo 65536. Always dummy-read the original high page with the effective low byte, including zero index, same-page, page crossing and full wrap.
- `ac-address-3` Write at the full effective address on the clock after the dummy read.
- `ac-write` Emit one ordinary write of A at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STA-INDY-001`.

## FR-MOS6510-OP-STY-ZPX-001 MOS 6510 $94 STY ZPX

**ID:** FR-MOS6510-OP-STY-ZPX-001

Match the ST and SET address path for this $94 dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2406. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 2 modulo 65536 before the first access from the store body.
- `ac-address-1` Dummy-read the original operand address in zero page. Write at the operand byte plus X modulo 256 on the next CPU clock, including wrap.
- `ac-write` Emit one ordinary write of Y at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STY-ZPX-001`.

## FR-MOS6510-OP-STA-ZPX-001 MOS 6510 $95 STA ZPX

**ID:** FR-MOS6510-OP-STA-ZPX-001

Match the ST and SET address path for this $95 dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2410. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 2 modulo 65536 before the first access from the store body.
- `ac-address-1` Dummy-read the original operand address in zero page. Write at the operand byte plus X modulo 256 on the next CPU clock, including wrap.
- `ac-write` Emit one ordinary write of A at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STA-ZPX-001`.

## FR-MOS6510-OP-STX-ZPY-001 MOS 6510 $96 STX ZPY

**ID:** FR-MOS6510-OP-STX-ZPY-001

Match the ST and SET address path for this $96 dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2414. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 2 modulo 65536 before the first access from the store body.
- `ac-address-1` Dummy-read the original operand address in zero page. Write at the operand byte plus Y modulo 256 on the next CPU clock, including wrap.
- `ac-write` Emit one ordinary write of X at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STX-ZPY-001`.

## FR-MOS6510-OP-STA-ABSY-001 MOS 6510 $99 STA ABSY

**ID:** FR-MOS6510-OP-STA-ABSY-001

Match the ST and SET address path for this $99 dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2426. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 3 modulo 65536 before the first access from the store body.
- `ac-address-1` Add Y to the fetched address modulo 65536. Always dummy-read the original high page with the effective low byte before writing, including when Y is zero or the page stays the same.
- `ac-address-2` Write at the full effective address on its own clock, including page crossing and wrap past FFFF.
- `ac-write` Emit one ordinary write of A at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STA-ABSY-001`.

## FR-MOS6510-OP-STA-ABSX-001 MOS 6510 $9D STA ABSX

**ID:** FR-MOS6510-OP-STA-ABSX-001

Match the ST and SET address path for this $9D dispatch at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2446. C64 BA behavior follows mainc64cpu.c read and write helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 distinct available CPU clocks, modulo 65536. Preserve PC and register values through each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pc` Advance PC by 3 modulo 65536 before the first access from the store body.
- `ac-address-1` Add X to the fetched address modulo 65536. Always dummy-read the original high page with the effective low byte before writing, including when X is zero or the page stays the same.
- `ac-address-2` Write at the full effective address on its own clock, including page crossing and wrap past FFFF.
- `ac-write` Emit one ordinary write of A at the final CPU address. Preserve A, X, Y, S, and every flag. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-bus-hold` The C64 BA-based hold can defer an ordinary or dummy read clock. It cannot defer the pending final store write.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-STA-ABSX-001`.

## FR-MOS6510-OP-ADC-INDX-001 MOS 6510 $61 ADC INDX

**ID:** FR-MOS6510-OP-ADC-INDX-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2234, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the original zero-page operand. Add X modulo 256 to obtain the pointer.
- `ac-operand-2` Read consecutive low and high pointer bytes on separate clocks with high-byte wrap from FF to 00, then read once at the resulting little-endian address.
- `ac-binary` With D clear, store the low byte of A plus operand plus C. Set C on a sum greater than 255, Z on a zero low byte, N from bit 7, and V when both inputs have equal signs and the result has the opposite sign.
- `ac-decimal-low` With D set, add the low nibbles and C. Add six to a low sum greater than nine, keep its low nibble and add 16 to the high-nibble sum if the adjusted low sum exceeds 15.
- `ac-decimal-flags` Use zero from the unadjusted binary low byte. Compute N from bit 7 of the intermediate decimal sum after the low adjustment. Set V if the input signs match and the intermediate sign differs from A.
- `ac-decimal-result` Add 96 if bits 4 through 8 of the intermediate decimal sum exceed hexadecimal 90. Set C if the corrected sum has a carry past bit 7, and store its low byte in A. Apply these tests to all input bytes, including non-BCD digits.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ADC-INDX-001`.

## FR-MOS6510-OP-ADC-ZP-001 MOS 6510 $65 ADC ZP

**ID:** FR-MOS6510-OP-ADC-ZP-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2242, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand once at the zero-extended second fetch byte.
- `ac-binary` With D clear, store the low byte of A plus operand plus C. Set C on a sum greater than 255, Z on a zero low byte, N from bit 7, and V when both inputs have equal signs and the result has the opposite sign.
- `ac-decimal-low` With D set, add the low nibbles and C. Add six to a low sum greater than nine, keep its low nibble and add 16 to the high-nibble sum if the adjusted low sum exceeds 15.
- `ac-decimal-flags` Use zero from the unadjusted binary low byte. Compute N from bit 7 of the intermediate decimal sum after the low adjustment. Set V if the input signs match and the intermediate sign differs from A.
- `ac-decimal-result` Add 96 if bits 4 through 8 of the intermediate decimal sum exceed hexadecimal 90. Set C if the corrected sum has a carry past bit 7, and store its low byte in A. Apply these tests to all input bytes, including non-BCD digits.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ADC-ZP-001`.

## FR-MOS6510-OP-ADC-IMM-001 MOS 6510 $69 ADC IMM

**ID:** FR-MOS6510-OP-ADC-IMM-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2258, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte directly. Issue no additional operand transfer.
- `ac-binary` With D clear, store the low byte of A plus operand plus C. Set C on a sum greater than 255, Z on a zero low byte, N from bit 7, and V when both inputs have equal signs and the result has the opposite sign.
- `ac-decimal-low` With D set, add the low nibbles and C. Add six to a low sum greater than nine, keep its low nibble and add 16 to the high-nibble sum if the adjusted low sum exceeds 15.
- `ac-decimal-flags` Use zero from the unadjusted binary low byte. Compute N from bit 7 of the intermediate decimal sum after the low adjustment. Set V if the input signs match and the intermediate sign differs from A.
- `ac-decimal-result` Add 96 if bits 4 through 8 of the intermediate decimal sum exceed hexadecimal 90. Set C if the corrected sum has a carry past bit 7, and store its low byte in A. Apply these tests to all input bytes, including non-BCD digits.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ADC-IMM-001`.

## FR-MOS6510-OP-ADC-ABS-001 MOS 6510 $6D ADC ABS

**ID:** FR-MOS6510-OP-ADC-ABS-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2274, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand at the little-endian address from the second and third fetch bytes.
- `ac-binary` With D clear, store the low byte of A plus operand plus C. Set C on a sum greater than 255, Z on a zero low byte, N from bit 7, and V when both inputs have equal signs and the result has the opposite sign.
- `ac-decimal-low` With D set, add the low nibbles and C. Add six to a low sum greater than nine, keep its low nibble and add 16 to the high-nibble sum if the adjusted low sum exceeds 15.
- `ac-decimal-flags` Use zero from the unadjusted binary low byte. Compute N from bit 7 of the intermediate decimal sum after the low adjustment. Set V if the input signs match and the intermediate sign differs from A.
- `ac-decimal-result` Add 96 if bits 4 through 8 of the intermediate decimal sum exceed hexadecimal 90. Set C if the corrected sum has a carry past bit 7, and store its low byte in A. Apply these tests to all input bytes, including non-BCD digits.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ADC-ABS-001`.

## FR-MOS6510-OP-ADC-INDY-001 MOS 6510 $71 ADC INDY

**ID:** FR-MOS6510-OP-ADC-INDY-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2290, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the low pointer byte at the zero-page operand and the high byte at the next address modulo 256, on separate clocks.
- `ac-operand-2` Add Y to the resulting base modulo 65536 and read the resulting address. For a page crossing or address-space wrap, first dummy-read the original high page with the effective low byte.
- `ac-binary` With D clear, store the low byte of A plus operand plus C. Set C on a sum greater than 255, Z on a zero low byte, N from bit 7, and V when both inputs have equal signs and the result has the opposite sign.
- `ac-decimal-low` With D set, add the low nibbles and C. Add six to a low sum greater than nine, keep its low nibble and add 16 to the high-nibble sum if the adjusted low sum exceeds 15.
- `ac-decimal-flags` Use zero from the unadjusted binary low byte. Compute N from bit 7 of the intermediate decimal sum after the low adjustment. Set V if the input signs match and the intermediate sign differs from A.
- `ac-decimal-result` Add 96 if bits 4 through 8 of the intermediate decimal sum exceed hexadecimal 90. Set C if the corrected sum has a carry past bit 7, and store its low byte in A. Apply these tests to all input bytes, including non-BCD digits.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ADC-INDY-001`.

## FR-MOS6510-OP-ADC-ZPX-001 MOS 6510 $75 ADC ZPX

**ID:** FR-MOS6510-OP-ADC-ZPX-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2298, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the original zero-page operand byte, then read the address plus X modulo 256 on its own clock.
- `ac-binary` With D clear, store the low byte of A plus operand plus C. Set C on a sum greater than 255, Z on a zero low byte, N from bit 7, and V when both inputs have equal signs and the result has the opposite sign.
- `ac-decimal-low` With D set, add the low nibbles and C. Add six to a low sum greater than nine, keep its low nibble and add 16 to the high-nibble sum if the adjusted low sum exceeds 15.
- `ac-decimal-flags` Use zero from the unadjusted binary low byte. Compute N from bit 7 of the intermediate decimal sum after the low adjustment. Set V if the input signs match and the intermediate sign differs from A.
- `ac-decimal-result` Add 96 if bits 4 through 8 of the intermediate decimal sum exceed hexadecimal 90. Set C if the corrected sum has a carry past bit 7, and store its low byte in A. Apply these tests to all input bytes, including non-BCD digits.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ADC-ZPX-001`.

## FR-MOS6510-OP-ADC-ABSY-001 MOS 6510 $79 ADC ABSY

**ID:** FR-MOS6510-OP-ADC-ABSY-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2314, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add Y to the fetched little-endian base modulo 65536. When the page is unchanged, use the final address without a dummy read.
- `ac-operand-2` On a page crossing or address-space wrap, dummy-read the original page with the effective low byte. Read the corrected address on the next available clock.
- `ac-binary` With D clear, store the low byte of A plus operand plus C. Set C on a sum greater than 255, Z on a zero low byte, N from bit 7, and V when both inputs have equal signs and the result has the opposite sign.
- `ac-decimal-low` With D set, add the low nibbles and C. Add six to a low sum greater than nine, keep its low nibble and add 16 to the high-nibble sum if the adjusted low sum exceeds 15.
- `ac-decimal-flags` Use zero from the unadjusted binary low byte. Compute N from bit 7 of the intermediate decimal sum after the low adjustment. Set V if the input signs match and the intermediate sign differs from A.
- `ac-decimal-result` Add 96 if bits 4 through 8 of the intermediate decimal sum exceed hexadecimal 90. Set C if the corrected sum has a carry past bit 7, and store its low byte in A. Apply these tests to all input bytes, including non-BCD digits.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ADC-ABSY-001`.

## FR-MOS6510-OP-ADC-ABSX-001 MOS 6510 $7D ADC ABSX

**ID:** FR-MOS6510-OP-ADC-ABSX-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2322, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add X to the fetched little-endian base modulo 65536. When the page is unchanged, use the final address without a dummy read.
- `ac-operand-2` On a page crossing or address-space wrap, dummy-read the original page with the effective low byte. Read the corrected address on the next available clock.
- `ac-binary` With D clear, store the low byte of A plus operand plus C. Set C on a sum greater than 255, Z on a zero low byte, N from bit 7, and V when both inputs have equal signs and the result has the opposite sign.
- `ac-decimal-low` With D set, add the low nibbles and C. Add six to a low sum greater than nine, keep its low nibble and add 16 to the high-nibble sum if the adjusted low sum exceeds 15.
- `ac-decimal-flags` Use zero from the unadjusted binary low byte. Compute N from bit 7 of the intermediate decimal sum after the low adjustment. Set V if the input signs match and the intermediate sign differs from A.
- `ac-decimal-result` Add 96 if bits 4 through 8 of the intermediate decimal sum exceed hexadecimal 90. Set C if the corrected sum has a carry past bit 7, and store its low byte in A. Apply these tests to all input bytes, including non-BCD digits.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ADC-ABSX-001`.

## FR-MOS6510-OP-SBC-INDX-001 MOS 6510 $E1 SBC INDX

**ID:** FR-MOS6510-OP-SBC-INDX-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2694, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the original zero-page operand. Add X modulo 256 to obtain the pointer.
- `ac-operand-2` Read consecutive low and high pointer bytes on separate clocks with high-byte wrap from FF to 00, then read once at the resulting little-endian address.
- `ac-subtract-flags` In either D mode, subtract the operand and 1 minus C from A. Set C when the subtraction does not borrow, Z on a zero low byte, N from its bit 7, and V when the input signs differ and the binary result sign differs from A.
- `ac-binary` When D is clear, store the low byte of the subtraction in A.
- `ac-decimal-low` When D is set, subtract the low nibbles and 1 minus C. On a low borrow, subtract six from the low difference and one high nibble from the high difference. Keep the low nibble and combine it with the high difference.
- `ac-decimal-result` Subtract 96 when bit 8 of the combined decimal difference is set and store its low byte in A. Apply this rule for invalid as well as valid BCD bytes.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBC-INDX-001`.

## FR-MOS6510-OP-SBC-ZP-001 MOS 6510 $E5 SBC ZP

**ID:** FR-MOS6510-OP-SBC-ZP-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2706, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand once at the zero-extended second fetch byte.
- `ac-subtract-flags` In either D mode, subtract the operand and 1 minus C from A. Set C when the subtraction does not borrow, Z on a zero low byte, N from its bit 7, and V when the input signs differ and the binary result sign differs from A.
- `ac-binary` When D is clear, store the low byte of the subtraction in A.
- `ac-decimal-low` When D is set, subtract the low nibbles and 1 minus C. On a low borrow, subtract six from the low difference and one high nibble from the high difference. Keep the low nibble and combine it with the high difference.
- `ac-decimal-result` Subtract 96 when bit 8 of the combined decimal difference is set and store its low byte in A. Apply this rule for invalid as well as valid BCD bytes.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBC-ZP-001`.

## FR-MOS6510-OP-SBC-IMME9-001 MOS 6510 $E9 SBC IMM

**ID:** FR-MOS6510-OP-SBC-IMME9-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2722, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte directly. Issue no additional operand transfer.
- `ac-subtract-flags` In either D mode, subtract the operand and 1 minus C from A. Set C when the subtraction does not borrow, Z on a zero low byte, N from its bit 7, and V when the input signs differ and the binary result sign differs from A.
- `ac-binary` When D is clear, store the low byte of the subtraction in A.
- `ac-decimal-low` When D is set, subtract the low nibbles and 1 minus C. On a low borrow, subtract six from the low difference and one high nibble from the high difference. Keep the low nibble and combine it with the high difference.
- `ac-decimal-result` Subtract 96 when bit 8 of the combined decimal difference is set and store its low byte in A. Apply this rule for invalid as well as valid BCD bytes.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBC-IMME9-001`.

## FR-MOS6510-OP-SBC-IMMEB-001 MOS 6510 $EB SBC IMM

**ID:** FR-MOS6510-OP-SBC-IMMEB-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2723, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Use the second fetch byte directly. Issue no additional operand transfer.
- `ac-subtract-flags` In either D mode, subtract the operand and 1 minus C from A. Set C when the subtraction does not borrow, Z on a zero low byte, N from its bit 7, and V when the input signs differ and the binary result sign differs from A.
- `ac-binary` When D is clear, store the low byte of the subtraction in A.
- `ac-decimal-low` When D is set, subtract the low nibbles and 1 minus C. On a low borrow, subtract six from the low difference and one high nibble from the high difference. Keep the low nibble and combine it with the high difference.
- `ac-decimal-result` Subtract 96 when bit 8 of the combined decimal difference is set and store its low byte in A. Apply this rule for invalid as well as valid BCD bytes.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBC-IMMEB-001`.

## FR-MOS6510-OP-SBC-ABS-001 MOS 6510 $ED SBC ABS

**ID:** FR-MOS6510-OP-SBC-ABS-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2731, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the operand at the little-endian address from the second and third fetch bytes.
- `ac-subtract-flags` In either D mode, subtract the operand and 1 minus C from A. Set C when the subtraction does not borrow, Z on a zero low byte, N from its bit 7, and V when the input signs differ and the binary result sign differs from A.
- `ac-binary` When D is clear, store the low byte of the subtraction in A.
- `ac-decimal-low` When D is set, subtract the low nibbles and 1 minus C. On a low borrow, subtract six from the low difference and one high nibble from the high difference. Keep the low nibble and combine it with the high difference.
- `ac-decimal-result` Subtract 96 when bit 8 of the combined decimal difference is set and store its low byte in A. Apply this rule for invalid as well as valid BCD bytes.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBC-ABS-001`.

## FR-MOS6510-OP-SBC-INDY-001 MOS 6510 $F1 SBC INDY

**ID:** FR-MOS6510-OP-SBC-INDY-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2747, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Read the low pointer byte at the zero-page operand and the high byte at the next address modulo 256, on separate clocks.
- `ac-operand-2` Add Y to the resulting base modulo 65536 and read the resulting address. For a page crossing or address-space wrap, first dummy-read the original high page with the effective low byte.
- `ac-subtract-flags` In either D mode, subtract the operand and 1 minus C from A. Set C when the subtraction does not borrow, Z on a zero low byte, N from its bit 7, and V when the input signs differ and the binary result sign differs from A.
- `ac-binary` When D is clear, store the low byte of the subtraction in A.
- `ac-decimal-low` When D is set, subtract the low nibbles and 1 minus C. On a low borrow, subtract six from the low difference and one high nibble from the high difference. Keep the low nibble and combine it with the high difference.
- `ac-decimal-result` Subtract 96 when bit 8 of the combined decimal difference is set and store its low byte in A. Apply this rule for invalid as well as valid BCD bytes.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBC-INDY-001`.

## FR-MOS6510-OP-SBC-ZPX-001 MOS 6510 $F5 SBC ZPX

**ID:** FR-MOS6510-OP-SBC-ZPX-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2755, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Dummy-read the original zero-page operand byte, then read the address plus X modulo 256 on its own clock.
- `ac-subtract-flags` In either D mode, subtract the operand and 1 minus C from A. Set C when the subtraction does not borrow, Z on a zero low byte, N from its bit 7, and V when the input signs differ and the binary result sign differs from A.
- `ac-binary` When D is clear, store the low byte of the subtraction in A.
- `ac-decimal-low` When D is set, subtract the low nibbles and 1 minus C. On a low borrow, subtract six from the low difference and one high nibble from the high difference. Keep the low nibble and combine it with the high difference.
- `ac-decimal-result` Subtract 96 when bit 8 of the combined decimal difference is set and store its low byte in A. Apply this rule for invalid as well as valid BCD bytes.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBC-ZPX-001`.

## FR-MOS6510-OP-SBC-ABSY-001 MOS 6510 $F9 SBC ABSY

**ID:** FR-MOS6510-OP-SBC-ABSY-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2771, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add Y to the fetched little-endian base modulo 65536. When the page is unchanged, use the final address without a dummy read.
- `ac-operand-2` On a page crossing or address-space wrap, dummy-read the original page with the effective low byte. Read the corrected address on the next available clock.
- `ac-subtract-flags` In either D mode, subtract the operand and 1 minus C from A. Set C when the subtraction does not borrow, Z on a zero low byte, N from its bit 7, and V when the input signs differ and the binary result sign differs from A.
- `ac-binary` When D is clear, store the low byte of the subtraction in A.
- `ac-decimal-low` When D is set, subtract the low nibbles and 1 minus C. On a low borrow, subtract six from the low difference and one high nibble from the high difference. Keep the low nibble and combine it with the high difference.
- `ac-decimal-result` Subtract 96 when bit 8 of the combined decimal difference is set and store its low byte in A. Apply this rule for invalid as well as valid BCD bytes.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBC-ABSY-001`.

## FR-MOS6510-OP-SBC-ABSX-001 MOS 6510 $FD SBC ABSX

**ID:** FR-MOS6510-OP-SBC-ABSX-001

Match the pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 dispatch in 6510dtvcore.c:2779, including its operand path and the NMOS arithmetic and completion macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 distinct available CPU clocks, wrapping at 65536. Preserve the instruction PC and registers at those closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand-1` Add X to the fetched little-endian base modulo 65536. When the page is unchanged, use the final address without a dummy read.
- `ac-operand-2` On a page crossing or address-space wrap, dummy-read the original page with the effective low byte. Read the corrected address on the next available clock.
- `ac-subtract-flags` In either D mode, subtract the operand and 1 minus C from A. Set C when the subtraction does not borrow, Z on a zero low byte, N from its bit 7, and V when the input signs differ and the binary result sign differs from A.
- `ac-binary` When D is clear, store the low byte of the subtraction in A.
- `ac-decimal-low` When D is set, subtract the low nibbles and 1 minus C. On a low borrow, subtract six from the low difference and one high nibble from the high difference. Keep the low nibble and combine it with the high difference.
- `ac-decimal-result` Subtract 96 when bit 8 of the combined decimal difference is set and store its low byte in A. Apply this rule for invalid as well as valid BCD bytes.
- `ac-completion` Update A and C/N/V/Z after the final read or immediate fetch gate. Preserve X, Y, S and all other flags. Advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBC-ABSX-001`.

## FR-MOS6510-OP-ASL-ZP-001 MOS 6510 $06 ASL ZP

**ID:** FR-MOS6510-OP-ASL-ZP-001

Match opcode $06 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1905, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the zero-extended second fetch byte with no additional address cycle.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Shift the old byte left one bit and enter zero at bit 0. Set C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ASL-ZP-001`.

## FR-MOS6510-OP-ASL-ACC-001 MOS 6510 $0A ASL ACC

**ID:** FR-MOS6510-OP-ASL-ACC-001

Match opcode $0A in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1921, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-accumulator` Use A as the old byte and store the result back into A after the second fetch closes. The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. There is no memory operand or write.
- `ac-transform` Shift the old byte left one bit and enter zero at bit 0. Set C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 1 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ASL-ACC-001`.

## FR-MOS6510-OP-ASL-ABS-001 MOS 6510 $0E ASL ABS

**ID:** FR-MOS6510-OP-ASL-ABS-001

Match opcode $0E in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1938, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the little-endian address supplied by the second and third fetch bytes.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Shift the old byte left one bit and enter zero at bit 0. Set C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ASL-ABS-001`.

## FR-MOS6510-OP-ASL-ZPX-001 MOS 6510 $16 ASL ZPX

**ID:** FR-MOS6510-OP-ASL-ZPX-001

Match opcode $16 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1971, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page address. Read the old byte at the second fetch byte plus X modulo 256 on the next available clock.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Shift the old byte left one bit and enter zero at bit 0. Set C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ASL-ZPX-001`.

## FR-MOS6510-OP-ASL-ABSX-001 MOS 6510 $1E ASL ABSX

**ID:** FR-MOS6510-OP-ASL-ABSX-001

Match opcode $1E in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2014, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Add X to the little-endian operand modulo 65536. Always dummy-read the original high page with the effective low byte, including same-page and zero-index input. Read the old value at the final address on the next available clock, including page and address-space wrap.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Shift the old byte left one bit and enter zero at bit 0. Set C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ASL-ABSX-001`.

## FR-MOS6510-OP-ROL-ZP-001 MOS 6510 $26 ROL ZP

**ID:** FR-MOS6510-OP-ROL-ZP-001

Match opcode $26 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2042, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the zero-extended second fetch byte with no additional address cycle.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Shift the old byte left one bit. Enter the incoming C at bit 0 and set the new C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROL-ZP-001`.

## FR-MOS6510-OP-ROL-ACC-001 MOS 6510 $2A ROL ACC

**ID:** FR-MOS6510-OP-ROL-ACC-001

Match opcode $2A in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2058, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-accumulator` Use A as the old byte and store the result back into A after the second fetch closes. The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. There is no memory operand or write.
- `ac-transform` Shift the old byte left one bit. Enter the incoming C at bit 0 and set the new C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 1 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROL-ACC-001`.

## FR-MOS6510-OP-ROL-ABS-001 MOS 6510 $2E ROL ABS

**ID:** FR-MOS6510-OP-ROL-ABS-001

Match opcode $2E in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2070, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the little-endian address supplied by the second and third fetch bytes.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Shift the old byte left one bit. Enter the incoming C at bit 0 and set the new C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROL-ABS-001`.

## FR-MOS6510-OP-ROL-ZPX-001 MOS 6510 $36 ROL ZPX

**ID:** FR-MOS6510-OP-ROL-ZPX-001

Match opcode $36 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2094, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page address. Read the old byte at the second fetch byte plus X modulo 256 on the next available clock.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Shift the old byte left one bit. Enter the incoming C at bit 0 and set the new C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROL-ZPX-001`.

## FR-MOS6510-OP-ROL-ABSX-001 MOS 6510 $3E ROL ABSX

**ID:** FR-MOS6510-OP-ROL-ABSX-001

Match opcode $3E in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2118, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Add X to the little-endian operand modulo 65536. Always dummy-read the original high page with the effective low byte, including same-page and zero-index input. Read the old value at the final address on the next available clock, including page and address-space wrap.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Shift the old byte left one bit. Enter the incoming C at bit 0 and set the new C from the old bit 7. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROL-ABSX-001`.

## FR-MOS6510-OP-LSR-ZP-001 MOS 6510 $46 LSR ZP

**ID:** FR-MOS6510-OP-LSR-ZP-001

Match opcode $46 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2142, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the zero-extended second fetch byte with no additional address cycle.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Shift the old byte right one bit and enter zero at bit 7. Set C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LSR-ZP-001`.

## FR-MOS6510-OP-LSR-ACC-001 MOS 6510 $4A LSR ACC

**ID:** FR-MOS6510-OP-LSR-ACC-001

Match opcode $4A in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2158, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-accumulator` Use A as the old byte and store the result back into A after the second fetch closes. The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. There is no memory operand or write.
- `ac-transform` Shift the old byte right one bit and enter zero at bit 7. Set C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 1 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LSR-ACC-001`.

## FR-MOS6510-OP-LSR-ABS-001 MOS 6510 $4E LSR ABS

**ID:** FR-MOS6510-OP-LSR-ABS-001

Match opcode $4E in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2174, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the little-endian address supplied by the second and third fetch bytes.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Shift the old byte right one bit and enter zero at bit 7. Set C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LSR-ABS-001`.

## FR-MOS6510-OP-LSR-ZPX-001 MOS 6510 $56 LSR ZPX

**ID:** FR-MOS6510-OP-LSR-ZPX-001

Match opcode $56 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2198, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page address. Read the old byte at the second fetch byte plus X modulo 256 on the next available clock.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Shift the old byte right one bit and enter zero at bit 7. Set C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LSR-ZPX-001`.

## FR-MOS6510-OP-LSR-ABSX-001 MOS 6510 $5E LSR ABSX

**ID:** FR-MOS6510-OP-LSR-ABSX-001

Match opcode $5E in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2222, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Add X to the little-endian operand modulo 65536. Always dummy-read the original high page with the effective low byte, including same-page and zero-index input. Read the old value at the final address on the next available clock, including page and address-space wrap.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Shift the old byte right one bit and enter zero at bit 7. Set C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LSR-ABSX-001`.

## FR-MOS6510-OP-ROR-ZP-001 MOS 6510 $66 ROR ZP

**ID:** FR-MOS6510-OP-ROR-ZP-001

Match opcode $66 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2246, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the zero-extended second fetch byte with no additional address cycle.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Shift the old byte right one bit. Enter the incoming C at bit 7 and set the new C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROR-ZP-001`.

## FR-MOS6510-OP-ROR-ACC-001 MOS 6510 $6A ROR ACC

**ID:** FR-MOS6510-OP-ROR-ACC-001

Match opcode $6A in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2262, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-accumulator` Use A as the old byte and store the result back into A after the second fetch closes. The second fetch slot belongs to the current instruction and addresses the successor. The mapped path reads that address on this clock. The translated path closes the slot using the packet captured at the opcode clock. There is no memory operand or write.
- `ac-transform` Shift the old byte right one bit. Enter the incoming C at bit 7 and set the new C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 1 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROR-ACC-001`.

## FR-MOS6510-OP-ROR-ABS-001 MOS 6510 $6E ROR ABS

**ID:** FR-MOS6510-OP-ROR-ABS-001

Match opcode $6E in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2278, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the little-endian address supplied by the second and third fetch bytes.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Shift the old byte right one bit. Enter the incoming C at bit 7 and set the new C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROR-ABS-001`.

## FR-MOS6510-OP-ROR-ZPX-001 MOS 6510 $76 ROR ZPX

**ID:** FR-MOS6510-OP-ROR-ZPX-001

Match opcode $76 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2302, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page address. Read the old byte at the second fetch byte plus X modulo 256 on the next available clock.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Shift the old byte right one bit. Enter the incoming C at bit 7 and set the new C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROR-ZPX-001`.

## FR-MOS6510-OP-ROR-ABSX-001 MOS 6510 $7E ROR ABSX

**ID:** FR-MOS6510-OP-ROR-ABSX-001

Match opcode $7E in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2326, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Add X to the little-endian operand modulo 65536. Always dummy-read the original high page with the effective low byte, including same-page and zero-index input. Read the old value at the final address on the next available clock, including page and address-space wrap.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Shift the old byte right one bit. Enter the incoming C at bit 7 and set the new C from the old bit 0. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ROR-ABSX-001`.

## FR-MOS6510-OP-DEC-ZP-001 MOS 6510 $C6 DEC ZP

**ID:** FR-MOS6510-OP-DEC-ZP-001

Match opcode $C6 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2602, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the zero-extended second fetch byte with no additional address cycle.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Subtract one from the old byte modulo 256. Preserve C. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DEC-ZP-001`.

## FR-MOS6510-OP-DEC-ABS-001 MOS 6510 $CE DEC ABS

**ID:** FR-MOS6510-OP-DEC-ABS-001

Match opcode $CE in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2634, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the little-endian address supplied by the second and third fetch bytes.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Subtract one from the old byte modulo 256. Preserve C. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DEC-ABS-001`.

## FR-MOS6510-OP-DEC-ZPX-001 MOS 6510 $D6 DEC ZPX

**ID:** FR-MOS6510-OP-DEC-ZPX-001

Match opcode $D6 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2658, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page address. Read the old byte at the second fetch byte plus X modulo 256 on the next available clock.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Subtract one from the old byte modulo 256. Preserve C. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DEC-ZPX-001`.

## FR-MOS6510-OP-DEC-ABSX-001 MOS 6510 $DE DEC ABSX

**ID:** FR-MOS6510-OP-DEC-ABSX-001

Match opcode $DE in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2682, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Add X to the little-endian operand modulo 65536. Always dummy-read the original high page with the effective low byte, including same-page and zero-index input. Read the old value at the final address on the next available clock, including page and address-space wrap.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Subtract one from the old byte modulo 256. Preserve C. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DEC-ABSX-001`.

## FR-MOS6510-OP-INC-ZP-001 MOS 6510 $E6 INC ZP

**ID:** FR-MOS6510-OP-INC-ZP-001

Match opcode $E6 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2710, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the zero-extended second fetch byte with no additional address cycle.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Add one to the old byte modulo 256. Preserve C. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-INC-ZP-001`.

## FR-MOS6510-OP-INC-ABS-001 MOS 6510 $EE INC ABS

**ID:** FR-MOS6510-OP-INC-ABS-001

Match opcode $EE in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2735, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte from the little-endian address supplied by the second and third fetch bytes.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Add one to the old byte modulo 256. Preserve C. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-INC-ABS-001`.

## FR-MOS6510-OP-INC-ZPX-001 MOS 6510 $F6 INC ZPX

**ID:** FR-MOS6510-OP-INC-ZPX-001

Match opcode $F6 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2759, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 2 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page address. Read the old byte at the second fetch byte plus X modulo 256 on the next available clock.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 2 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock.
- `ac-transform` Add one to the old byte modulo 256. Preserve C. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 2 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-INC-ZPX-001`.

## FR-MOS6510-OP-INC-ABSX-001 MOS 6510 $FE INC ABSX

**ID:** FR-MOS6510-OP-INC-ABSX-001

Match opcode $FE in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2783, using the selected NMOS GET and SET paths and the C64SC bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and following fetch bytes on 3 separate available CPU clocks, modulo 65536. Preserve registers and instruction PC through those closing gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Add X to the little-endian operand modulo 65536. Always dummy-read the original high page with the effective low byte, including same-page and zero-index input. Read the old value at the final address on the next available clock, including page and address-space wrap.
- `ac-write-old` After the old read closes, apply the result flags and advance PC by 3 modulo 65536. Issue a dummy write of the original byte to the effective address on the next clock. Preserve A, X, Y and S.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock.
- `ac-reu-write-effect` At effective address FF00, when the C64 REU executes a pending DMA triggered by the old dummy write and reports nonzero, the C64 final STORE suppresses its physical write and clears the trigger latch. If the return is zero, the final write is delivered normally. The CPU still consumes both write clocks.
- `ac-transform` Add one to the old byte modulo 256. Preserve C. Set Z iff the result is zero and N from bit 7. Preserve the other status bits.
- `ac-successor` When no interrupt is admitted, start the next opcode fetch at the original instruction PC plus 3 modulo 65536. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-INC-ABSX-001`.

## FR-MOS6510-OP-SLO-INDX-001 MOS 6510 $03 SLO INDX

**ID:** FR-MOS6510-OP-SLO-INDX-001

Match the combined opcode $03 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1891, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand. Add X modulo 256, then read the pointer low byte and high byte on separate clocks, wrapping the high address from FF to 00. Read the old value at the resulting pointer without a target dummy read.
- `ac-transform` Shift the memory byte left, with zero entering bit 0 and C receiving old bit 7. Store the low byte of the shift in memory and OR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SLO-INDX-001`.

## FR-MOS6510-OP-SLO-ZP-001 MOS 6510 $07 SLO ZP

**ID:** FR-MOS6510-OP-SLO-ZP-001

Match the combined opcode $07 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1909, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte directly at the zero-extended operand.
- `ac-transform` Shift the memory byte left, with zero entering bit 0 and C receiving old bit 7. Store the low byte of the shift in memory and OR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SLO-ZP-001`.

## FR-MOS6510-OP-SLO-ABS-001 MOS 6510 $0F SLO ABS

**ID:** FR-MOS6510-OP-SLO-ABS-001

Match the combined opcode $0F at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1942, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte at the fetched little-endian address.
- `ac-transform` Shift the memory byte left, with zero entering bit 0 and C receiving old bit 7. Store the low byte of the shift in memory and OR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SLO-ABS-001`.

## FR-MOS6510-OP-SLO-INDY-001 MOS 6510 $13 SLO INDY

**ID:** FR-MOS6510-OP-SLO-INDY-001

Match the combined opcode $13 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1954, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the low and high pointer bytes on separate clocks at consecutive zero-page locations, including high-byte wrap to 00. Add Y to the 16-bit pointer modulo 65536. Always dummy-read the original pointer page with the effective low byte, then read the old value at the corrected address.
- `ac-transform` Shift the memory byte left, with zero entering bit 0 and C receiving old bit 7. Store the low byte of the shift in memory and OR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SLO-INDY-001`.

## FR-MOS6510-OP-SLO-ZPX-001 MOS 6510 $17 SLO ZPX

**ID:** FR-MOS6510-OP-SLO-ZPX-001

Match the combined opcode $17 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1975, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the unindexed zero-page operand, then read the old byte at the operand plus X modulo 256 on its own clock.
- `ac-transform` Shift the memory byte left, with zero entering bit 0 and C receiving old bit 7. Store the low byte of the shift in memory and OR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SLO-ZPX-001`.

## FR-MOS6510-OP-SLO-ABSY-001 MOS 6510 $1B SLO ABSY

**ID:** FR-MOS6510-OP-SLO-ABSY-001

Match the combined opcode $1B at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1997, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus Y. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when Y is zero or no page changes.
- `ac-transform` Shift the memory byte left, with zero entering bit 0 and C receiving old bit 7. Store the low byte of the shift in memory and OR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SLO-ABSY-001`.

## FR-MOS6510-OP-SLO-ABSX-001 MOS 6510 $1F SLO ABSX

**ID:** FR-MOS6510-OP-SLO-ABSX-001

Match the combined opcode $1F at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2018, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus X. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when X is zero or no page changes.
- `ac-transform` Shift the memory byte left, with zero entering bit 0 and C receiving old bit 7. Store the low byte of the shift in memory and OR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SLO-ABSX-001`.

## FR-MOS6510-OP-RLA-INDX-001 MOS 6510 $23 RLA INDX

**ID:** FR-MOS6510-OP-RLA-INDX-001

Match the combined opcode $23 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2030, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand. Add X modulo 256, then read the pointer low byte and high byte on separate clocks, wrapping the high address from FF to 00. Read the old value at the resulting pointer without a target dummy read.
- `ac-transform` Rotate the memory byte left, with incoming C entering bit 0 and new C receiving old bit 7. Store the low byte of the rotate in memory and AND it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RLA-INDX-001`.

## FR-MOS6510-OP-RLA-ZP-001 MOS 6510 $27 RLA ZP

**ID:** FR-MOS6510-OP-RLA-ZP-001

Match the combined opcode $27 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2046, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte directly at the zero-extended operand.
- `ac-transform` Rotate the memory byte left, with incoming C entering bit 0 and new C receiving old bit 7. Store the low byte of the rotate in memory and AND it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RLA-ZP-001`.

## FR-MOS6510-OP-RLA-ABS-001 MOS 6510 $2F RLA ABS

**ID:** FR-MOS6510-OP-RLA-ABS-001

Match the combined opcode $2F at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2074, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte at the fetched little-endian address.
- `ac-transform` Rotate the memory byte left, with incoming C entering bit 0 and new C receiving old bit 7. Store the low byte of the rotate in memory and AND it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RLA-ABS-001`.

## FR-MOS6510-OP-RLA-INDY-001 MOS 6510 $33 RLA INDY

**ID:** FR-MOS6510-OP-RLA-INDY-001

Match the combined opcode $33 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2086, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the low and high pointer bytes on separate clocks at consecutive zero-page locations, including high-byte wrap to 00. Add Y to the 16-bit pointer modulo 65536. Always dummy-read the original pointer page with the effective low byte, then read the old value at the corrected address.
- `ac-transform` Rotate the memory byte left, with incoming C entering bit 0 and new C receiving old bit 7. Store the low byte of the rotate in memory and AND it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RLA-INDY-001`.

## FR-MOS6510-OP-RLA-ZPX-001 MOS 6510 $37 RLA ZPX

**ID:** FR-MOS6510-OP-RLA-ZPX-001

Match the combined opcode $37 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2098, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the unindexed zero-page operand, then read the old byte at the operand plus X modulo 256 on its own clock.
- `ac-transform` Rotate the memory byte left, with incoming C entering bit 0 and new C receiving old bit 7. Store the low byte of the rotate in memory and AND it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RLA-ZPX-001`.

## FR-MOS6510-OP-RLA-ABSY-001 MOS 6510 $3B RLA ABSY

**ID:** FR-MOS6510-OP-RLA-ABSY-001

Match the combined opcode $3B at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2110, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus Y. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when Y is zero or no page changes.
- `ac-transform` Rotate the memory byte left, with incoming C entering bit 0 and new C receiving old bit 7. Store the low byte of the rotate in memory and AND it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RLA-ABSY-001`.

## FR-MOS6510-OP-RLA-ABSX-001 MOS 6510 $3F RLA ABSX

**ID:** FR-MOS6510-OP-RLA-ABSX-001

Match the combined opcode $3F at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2122, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus X. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when X is zero or no page changes.
- `ac-transform` Rotate the memory byte left, with incoming C entering bit 0 and new C receiving old bit 7. Store the low byte of the rotate in memory and AND it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RLA-ABSX-001`.

## FR-MOS6510-OP-SRE-INDX-001 MOS 6510 $43 SRE INDX

**ID:** FR-MOS6510-OP-SRE-INDX-001

Match the combined opcode $43 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2134, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand. Add X modulo 256, then read the pointer low byte and high byte on separate clocks, wrapping the high address from FF to 00. Read the old value at the resulting pointer without a target dummy read.
- `ac-transform` Shift the memory byte right, with zero entering bit 7 and C receiving old bit 0. Store the shifted byte in memory and XOR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SRE-INDX-001`.

## FR-MOS6510-OP-SRE-ZP-001 MOS 6510 $47 SRE ZP

**ID:** FR-MOS6510-OP-SRE-ZP-001

Match the combined opcode $47 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2146, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte directly at the zero-extended operand.
- `ac-transform` Shift the memory byte right, with zero entering bit 7 and C receiving old bit 0. Store the shifted byte in memory and XOR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SRE-ZP-001`.

## FR-MOS6510-OP-SRE-ABS-001 MOS 6510 $4F SRE ABS

**ID:** FR-MOS6510-OP-SRE-ABS-001

Match the combined opcode $4F at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2178, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte at the fetched little-endian address.
- `ac-transform` Shift the memory byte right, with zero entering bit 7 and C receiving old bit 0. Store the shifted byte in memory and XOR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SRE-ABS-001`.

## FR-MOS6510-OP-SRE-INDY-001 MOS 6510 $53 SRE INDY

**ID:** FR-MOS6510-OP-SRE-INDY-001

Match the combined opcode $53 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2190, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the low and high pointer bytes on separate clocks at consecutive zero-page locations, including high-byte wrap to 00. Add Y to the 16-bit pointer modulo 65536. Always dummy-read the original pointer page with the effective low byte, then read the old value at the corrected address.
- `ac-transform` Shift the memory byte right, with zero entering bit 7 and C receiving old bit 0. Store the shifted byte in memory and XOR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SRE-INDY-001`.

## FR-MOS6510-OP-SRE-ZPX-001 MOS 6510 $57 SRE ZPX

**ID:** FR-MOS6510-OP-SRE-ZPX-001

Match the combined opcode $57 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2202, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the unindexed zero-page operand, then read the old byte at the operand plus X modulo 256 on its own clock.
- `ac-transform` Shift the memory byte right, with zero entering bit 7 and C receiving old bit 0. Store the shifted byte in memory and XOR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SRE-ZPX-001`.

## FR-MOS6510-OP-SRE-ABSY-001 MOS 6510 $5B SRE ABSY

**ID:** FR-MOS6510-OP-SRE-ABSY-001

Match the combined opcode $5B at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2214, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus Y. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when Y is zero or no page changes.
- `ac-transform` Shift the memory byte right, with zero entering bit 7 and C receiving old bit 0. Store the shifted byte in memory and XOR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SRE-ABSY-001`.

## FR-MOS6510-OP-SRE-ABSX-001 MOS 6510 $5F SRE ABSX

**ID:** FR-MOS6510-OP-SRE-ABSX-001

Match the combined opcode $5F at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2226, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus X. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when X is zero or no page changes.
- `ac-transform` Shift the memory byte right, with zero entering bit 7 and C receiving old bit 0. Store the shifted byte in memory and XOR it with A. Set N/Z from A and preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SRE-ABSX-001`.

## FR-MOS6510-OP-RRA-INDX-001 MOS 6510 $63 RRA INDX

**ID:** FR-MOS6510-OP-RRA-INDX-001

Match the combined opcode $63 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2238, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand. Add X modulo 256, then read the pointer low byte and high byte on separate clocks, wrapping the high address from FF to 00. Read the old value at the resulting pointer without a target dummy read.
- `ac-transform` Rotate memory right through the incoming C. Use old memory bit 0 as the carry into ADC and add the rotated byte to A. Apply the binary or decimal NMOS ADC rules and flags of FR-MOS6510-OP-ADC-IMM-001. Write the rotated byte to memory. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RRA-INDX-001`.

## FR-MOS6510-OP-RRA-ZP-001 MOS 6510 $67 RRA ZP

**ID:** FR-MOS6510-OP-RRA-ZP-001

Match the combined opcode $67 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2250, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte directly at the zero-extended operand.
- `ac-transform` Rotate memory right through the incoming C. Use old memory bit 0 as the carry into ADC and add the rotated byte to A. Apply the binary or decimal NMOS ADC rules and flags of FR-MOS6510-OP-ADC-IMM-001. Write the rotated byte to memory. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RRA-ZP-001`.

## FR-MOS6510-OP-RRA-ABS-001 MOS 6510 $6F RRA ABS

**ID:** FR-MOS6510-OP-RRA-ABS-001

Match the combined opcode $6F at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2282, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte at the fetched little-endian address.
- `ac-transform` Rotate memory right through the incoming C. Use old memory bit 0 as the carry into ADC and add the rotated byte to A. Apply the binary or decimal NMOS ADC rules and flags of FR-MOS6510-OP-ADC-IMM-001. Write the rotated byte to memory. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RRA-ABS-001`.

## FR-MOS6510-OP-RRA-INDY-001 MOS 6510 $73 RRA INDY

**ID:** FR-MOS6510-OP-RRA-INDY-001

Match the combined opcode $73 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2294, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the low and high pointer bytes on separate clocks at consecutive zero-page locations, including high-byte wrap to 00. Add Y to the 16-bit pointer modulo 65536. Always dummy-read the original pointer page with the effective low byte, then read the old value at the corrected address.
- `ac-transform` Rotate memory right through the incoming C. Use old memory bit 0 as the carry into ADC and add the rotated byte to A. Apply the binary or decimal NMOS ADC rules and flags of FR-MOS6510-OP-ADC-IMM-001. Write the rotated byte to memory. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RRA-INDY-001`.

## FR-MOS6510-OP-RRA-ZPX-001 MOS 6510 $77 RRA ZPX

**ID:** FR-MOS6510-OP-RRA-ZPX-001

Match the combined opcode $77 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2306, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the unindexed zero-page operand, then read the old byte at the operand plus X modulo 256 on its own clock.
- `ac-transform` Rotate memory right through the incoming C. Use old memory bit 0 as the carry into ADC and add the rotated byte to A. Apply the binary or decimal NMOS ADC rules and flags of FR-MOS6510-OP-ADC-IMM-001. Write the rotated byte to memory. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RRA-ZPX-001`.

## FR-MOS6510-OP-RRA-ABSY-001 MOS 6510 $7B RRA ABSY

**ID:** FR-MOS6510-OP-RRA-ABSY-001

Match the combined opcode $7B at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2318, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus Y. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when Y is zero or no page changes.
- `ac-transform` Rotate memory right through the incoming C. Use old memory bit 0 as the carry into ADC and add the rotated byte to A. Apply the binary or decimal NMOS ADC rules and flags of FR-MOS6510-OP-ADC-IMM-001. Write the rotated byte to memory. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RRA-ABSY-001`.

## FR-MOS6510-OP-RRA-ABSX-001 MOS 6510 $7F RRA ABSX

**ID:** FR-MOS6510-OP-RRA-ABSX-001

Match the combined opcode $7F at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2330, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus X. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when X is zero or no page changes.
- `ac-transform` Rotate memory right through the incoming C. Use old memory bit 0 as the carry into ADC and add the rotated byte to A. Apply the binary or decimal NMOS ADC rules and flags of FR-MOS6510-OP-ADC-IMM-001. Write the rotated byte to memory. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RRA-ABSX-001`.

## FR-MOS6510-OP-DCP-INDX-001 MOS 6510 $C3 DCP INDX

**ID:** FR-MOS6510-OP-DCP-INDX-001

Match the combined opcode $C3 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2590, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand. Add X modulo 256, then read the pointer low byte and high byte on separate clocks, wrapping the high address from FF to 00. Read the old value at the resulting pointer without a target dummy read.
- `ac-transform` Decrement the memory byte modulo 256. Compare unchanged A with that decremented byte, setting C iff A is at least the byte unsigned. Set Z on equality and N from bit 7 of the wrapped difference. Preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DCP-INDX-001`.

## FR-MOS6510-OP-DCP-ZP-001 MOS 6510 $C7 DCP ZP

**ID:** FR-MOS6510-OP-DCP-ZP-001

Match the combined opcode $C7 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2606, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte directly at the zero-extended operand.
- `ac-transform` Decrement the memory byte modulo 256. Compare unchanged A with that decremented byte, setting C iff A is at least the byte unsigned. Set Z on equality and N from bit 7 of the wrapped difference. Preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DCP-ZP-001`.

## FR-MOS6510-OP-DCP-ABS-001 MOS 6510 $CF DCP ABS

**ID:** FR-MOS6510-OP-DCP-ABS-001

Match the combined opcode $CF at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2638, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte at the fetched little-endian address.
- `ac-transform` Decrement the memory byte modulo 256. Compare unchanged A with that decremented byte, setting C iff A is at least the byte unsigned. Set Z on equality and N from bit 7 of the wrapped difference. Preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DCP-ABS-001`.

## FR-MOS6510-OP-DCP-INDY-001 MOS 6510 $D3 DCP INDY

**ID:** FR-MOS6510-OP-DCP-INDY-001

Match the combined opcode $D3 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2650, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the low and high pointer bytes on separate clocks at consecutive zero-page locations, including high-byte wrap to 00. Add Y to the 16-bit pointer modulo 65536. Always dummy-read the original pointer page with the effective low byte, then read the old value at the corrected address.
- `ac-transform` Decrement the memory byte modulo 256. Compare unchanged A with that decremented byte, setting C iff A is at least the byte unsigned. Set Z on equality and N from bit 7 of the wrapped difference. Preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DCP-INDY-001`.

## FR-MOS6510-OP-DCP-ZPX-001 MOS 6510 $D7 DCP ZPX

**ID:** FR-MOS6510-OP-DCP-ZPX-001

Match the combined opcode $D7 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2662, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the unindexed zero-page operand, then read the old byte at the operand plus X modulo 256 on its own clock.
- `ac-transform` Decrement the memory byte modulo 256. Compare unchanged A with that decremented byte, setting C iff A is at least the byte unsigned. Set Z on equality and N from bit 7 of the wrapped difference. Preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DCP-ZPX-001`.

## FR-MOS6510-OP-DCP-ABSY-001 MOS 6510 $DB DCP ABSY

**ID:** FR-MOS6510-OP-DCP-ABSY-001

Match the combined opcode $DB at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2674, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus Y. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when Y is zero or no page changes.
- `ac-transform` Decrement the memory byte modulo 256. Compare unchanged A with that decremented byte, setting C iff A is at least the byte unsigned. Set Z on equality and N from bit 7 of the wrapped difference. Preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DCP-ABSY-001`.

## FR-MOS6510-OP-DCP-ABSX-001 MOS 6510 $DF DCP ABSX

**ID:** FR-MOS6510-OP-DCP-ABSX-001

Match the combined opcode $DF at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2686, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus X. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when X is zero or no page changes.
- `ac-transform` Decrement the memory byte modulo 256. Compare unchanged A with that decremented byte, setting C iff A is at least the byte unsigned. Set Z on equality and N from bit 7 of the wrapped difference. Preserve V. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-DCP-ABSX-001`.

## FR-MOS6510-OP-ISB-INDX-001 MOS 6510 $E3 ISB INDX

**ID:** FR-MOS6510-OP-ISB-INDX-001

Match the combined opcode $E3 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2698, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand. Add X modulo 256, then read the pointer low byte and high byte on separate clocks, wrapping the high address from FF to 00. Read the old value at the resulting pointer without a target dummy read.
- `ac-transform` Increment the memory byte modulo 256. Use that incremented byte and the incoming C to compute binary or decimal NMOS SBC as in FR-MOS6510-OP-SBC-IMME9-001. Write the incremented byte to memory and apply the subtraction result and flags to the CPU. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ISB-INDX-001`.

## FR-MOS6510-OP-ISB-ZP-001 MOS 6510 $E7 ISB ZP

**ID:** FR-MOS6510-OP-ISB-ZP-001

Match the combined opcode $E7 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2714, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte directly at the zero-extended operand.
- `ac-transform` Increment the memory byte modulo 256. Use that incremented byte and the incoming C to compute binary or decimal NMOS SBC as in FR-MOS6510-OP-SBC-IMME9-001. Write the incremented byte to memory and apply the subtraction result and flags to the CPU. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ISB-ZP-001`.

## FR-MOS6510-OP-ISB-ABS-001 MOS 6510 $EF ISB ABS

**ID:** FR-MOS6510-OP-ISB-ABS-001

Match the combined opcode $EF at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2739, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the old byte at the fetched little-endian address.
- `ac-transform` Increment the memory byte modulo 256. Use that incremented byte and the incoming C to compute binary or decimal NMOS SBC as in FR-MOS6510-OP-SBC-IMME9-001. Write the incremented byte to memory and apply the subtraction result and flags to the CPU. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ISB-ABS-001`.

## FR-MOS6510-OP-ISB-INDY-001 MOS 6510 $F3 ISB INDY

**ID:** FR-MOS6510-OP-ISB-INDY-001

Match the combined opcode $F3 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2751, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the low and high pointer bytes on separate clocks at consecutive zero-page locations, including high-byte wrap to 00. Add Y to the 16-bit pointer modulo 65536. Always dummy-read the original pointer page with the effective low byte, then read the old value at the corrected address.
- `ac-transform` Increment the memory byte modulo 256. Use that incremented byte and the incoming C to compute binary or decimal NMOS SBC as in FR-MOS6510-OP-SBC-IMME9-001. Write the incremented byte to memory and apply the subtraction result and flags to the CPU. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ISB-INDY-001`.

## FR-MOS6510-OP-ISB-ZPX-001 MOS 6510 $F7 ISB ZPX

**ID:** FR-MOS6510-OP-ISB-ZPX-001

Match the combined opcode $F7 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2763, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the unindexed zero-page operand, then read the old byte at the operand plus X modulo 256 on its own clock.
- `ac-transform` Increment the memory byte modulo 256. Use that incremented byte and the incoming C to compute binary or decimal NMOS SBC as in FR-MOS6510-OP-SBC-IMME9-001. Write the incremented byte to memory and apply the subtraction result and flags to the CPU. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 2 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ISB-ZPX-001`.

## FR-MOS6510-OP-ISB-ABSY-001 MOS 6510 $FB ISB ABSY

**ID:** FR-MOS6510-OP-ISB-ABSY-001

Match the combined opcode $FB at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2775, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus Y. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when Y is zero or no page changes.
- `ac-transform` Increment the memory byte modulo 256. Use that incremented byte and the incoming C to compute binary or decimal NMOS SBC as in FR-MOS6510-OP-SBC-IMME9-001. Write the incremented byte to memory and apply the subtraction result and flags to the CPU. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ISB-ABSY-001`.

## FR-MOS6510-OP-ISB-ABSX-001 MOS 6510 $FF ISB ABSX

**ID:** FR-MOS6510-OP-ISB-ABSX-001

Match the combined opcode $FF at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2787, through the selected GET, ALU and SET sequence.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the initial registers and PC through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Always dummy-read the high page of the fetched address with the low byte of the address plus X. Then read the old value at the full corrected address modulo 65536. The dummy cycle occurs even when X is zero or no page changes.
- `ac-transform` Increment the memory byte modulo 256. Use that incremented byte and the incoming C to compute binary or decimal NMOS SBC as in FR-MOS6510-OP-SBC-IMME9-001. Write the incremented byte to memory and apply the subtraction result and flags to the CPU. Preserve X, Y, S and the non-result status bits.
- `ac-write-old` Leave the original CPU state visible through the final memory read. Advance PC by 3 modulo 65536 and apply the accumulator and flag result after it closes, before the old-byte dummy write to the effective address.
- `ac-write-new` On the next clock, write the transformed byte to the same effective address as an ordinary write unless the mapped effect in ac-reu-write-effect suppresses the transfer. The result clock still elapses. BA can defer a read and cannot defer either pending write clock. When no interrupt is admitted, begin the successor fetch at the advanced PC on the next CPU clock. On its first grant, perform the mapped read or direct packed capture under FR-MOS6510-TIMING-001 ac-05.
- `ac-reu-write-effect` At effective address FF00, if the old dummy write triggers a pending C64 REU transfer and the DMA call returns nonzero, suppress the final physical write, clear the trigger latch, and consume both CPU write clocks. If it returns zero, deliver the final write normally.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ISB-ABSX-001`.

## FR-MOS6510-OP-CLC-IMP-001 MOS 6510 $18 CLC IMP

**ID:** FR-MOS6510-OP-CLC-IMP-001

Match $18 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1979, using that opcode's source macro and the C64SC fetch order.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following fetch bytes on 2 distinct available clocks, modulo 65536. Preserve visible PC and registers through those gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-flag` Clear C. Apply the result after the second fetch regardless of the initial flag value. Preserve all unrelated state except the PC increment. Issue no extra operand, dummy or write cycle.
- `ac-successor` Advance PC by 1 modulo 65536 after the final input gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CLC-IMP-001`.

## FR-MOS6510-OP-BIT-ZP-001 MOS 6510 $24 BIT ZP

**ID:** FR-MOS6510-OP-BIT-ZP-001

Match $24 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2034, using that opcode's source macro and the C64SC fetch order.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following fetch bytes on 2 distinct available clocks, modulo 65536. Preserve visible PC and registers through those gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand` After fetch, read at the zero-extended second fetch byte once on its own clock with no intervening dummy cycle. Keep the original PC, A and P visible at the data gate.
- `ac-bit-flags` After the operand gate, set N from operand bit 7, V from operand bit 6, and Z iff the masked value A AND operand is zero. Preserve other flags, A, X, Y and S.
- `ac-successor` Advance PC by 2 modulo 65536 after the final input gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BIT-ZP-001`.

## FR-MOS6510-OP-BIT-ABS-001 MOS 6510 $2C BIT ABS

**ID:** FR-MOS6510-OP-BIT-ABS-001

Match $2C at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2062, using that opcode's source macro and the C64SC fetch order.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following fetch bytes on 3 distinct available clocks, modulo 65536. Preserve visible PC and registers through those gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand` After fetch, read at the little-endian address of the second and third fetch bytes once on its own clock with no intervening dummy cycle. Keep the original PC, A and P visible at the data gate.
- `ac-bit-flags` After the operand gate, set N from operand bit 7, V from operand bit 6, and Z iff the masked value A AND operand is zero. Preserve other flags, A, X, Y and S.
- `ac-successor` Advance PC by 3 modulo 65536 after the final input gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BIT-ABS-001`.

## FR-MOS6510-OP-SEC-IMP-001 MOS 6510 $38 SEC IMP

**ID:** FR-MOS6510-OP-SEC-IMP-001

Match $38 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2102, using that opcode's source macro and the C64SC fetch order.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following fetch bytes on 2 distinct available clocks, modulo 65536. Preserve visible PC and registers through those gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-flag` Set C. Apply the result after the second fetch regardless of the initial flag value. Preserve all unrelated state except the PC increment. Issue no extra operand, dummy or write cycle.
- `ac-successor` Advance PC by 1 modulo 65536 after the final input gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SEC-IMP-001`.

## FR-MOS6510-OP-CLV-IMP-001 MOS 6510 $B8 CLV IMP

**ID:** FR-MOS6510-OP-CLV-IMP-001

Match $B8 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2550, using that opcode's source macro and the C64SC fetch order.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following fetch bytes on 2 distinct available clocks, modulo 65536. Preserve visible PC and registers through those gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-flag` Clear V. Apply the result after the second fetch regardless of the initial flag value. Preserve all unrelated state except the PC increment. Issue no extra operand, dummy or write cycle.
- `ac-successor` Advance PC by 1 modulo 65536 after the final input gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CLV-IMP-001`.

## FR-MOS6510-OP-CLD-IMP-001 MOS 6510 $D8 CLD IMP

**ID:** FR-MOS6510-OP-CLD-IMP-001

Match $D8 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2666, using that opcode's source macro and the C64SC fetch order.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following fetch bytes on 2 distinct available clocks, modulo 65536. Preserve visible PC and registers through those gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-flag` Clear D. Apply the result after the second fetch regardless of the initial flag value. Preserve all unrelated state except the PC increment. Issue no extra operand, dummy or write cycle.
- `ac-successor` Advance PC by 1 modulo 65536 after the final input gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CLD-IMP-001`.

## FR-MOS6510-OP-SED-IMP-001 MOS 6510 $F8 SED IMP

**ID:** FR-MOS6510-OP-SED-IMP-001

Match $F8 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2767, using that opcode's source macro and the C64SC fetch order.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the following fetch bytes on 2 distinct available clocks, modulo 65536. Preserve visible PC and registers through those gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-flag` Set D. Apply the result after the second fetch regardless of the initial flag value. Preserve all unrelated state except the PC increment. Issue no extra operand, dummy or write cycle.
- `ac-successor` Advance PC by 1 modulo 65536 after the final input gate. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SED-IMP-001`.

## FR-MOS6510-OP-PHP-IMP-001 MOS 6510 $08 PHP IMP

**ID:** FR-MOS6510-OP-PHP-IMP-001

Match $08 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1913, and the C64SC PUSH, PULL and STACK_PEEK bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the byte at the instruction address plus one modulo 65536 on distinct available clocks. Keep the original PC and registers through these two fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-stack-data` Write P with bits 4 and 5 set to 0100 plus the original S on the third clock. Decrement S modulo 256 before the write gate closes. The PC and all other registers stay unchanged through that gate.
- `ac-successor` After the write closes, advance PC by one modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-hold` BA can defer fetches and stack or target reads. A pending stack write completes in its write slot.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-PHP-IMP-001`.

## FR-MOS6510-OP-JSR-ABS-001 MOS 6510 $20 JSR ABS

**ID:** FR-MOS6510-OP-JSR-ABS-001

Match $20 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2022, and the C64SC PUSH, PULL and STACK_PEEK bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low target byte on distinct available clocks. The high target byte is read later, after both pushes. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05. The high target byte always comes from the later live bus read after both pushes.
- `ac-stack-peek` After the second fetch, dummy-read 0100 plus the current S on a separate clock without changing S.
- `ac-return-address` Advance PC by two modulo 65536 after the stack dummy read. Push the high byte of that PC, then the low byte, on distinct clocks at 0100 plus the current S. Decrement S modulo 256 before each write gate closes.
- `ac-target` On the next available read clock, read the high target byte at the advanced PC. Apply the resulting little-endian target after that gate closes.
- `ac-successor` When no interrupt is admitted, start the successor opcode fetch at the committed successor or return target on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-hold` BA can defer fetches and stack or target reads. A pending stack write completes in its write slot.
- `ac-execute-instruction-late-high` On the mapped instruction-at-a-time API, JSR reads the opcode, latches the low target byte, and dummy-reads the current page-one stack address. It writes PC plus two modulo 65536 high byte first and low byte second, then reads the live high byte at PC plus two. When the instruction starts at $01FD with S=$FF and operand bytes $34,$04, it must jump to $0134 and retain stack bytes $01,$FF. The normal and program-counter wrap cases keep the six-cycle return value and report the correct successor return address.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JSR-ABS-001`.

## FR-MOS6510-OP-PLP-IMP-001 MOS 6510 $28 PLP IMP

**ID:** FR-MOS6510-OP-PLP-IMP-001

Match $28 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2050, and the C64SC PUSH, PULL and STACK_PEEK bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the byte at the instruction address plus one modulo 65536 on distinct available clocks. Keep the original PC and registers through these two fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-stack-peek` After the second fetch, dummy-read 0100 plus the current S on a separate clock without changing S.
- `ac-stack-data` Increment S modulo 256, then read 0100 plus S on the next available clock. Keep old P and PC through that gate. After it, load P with the read byte and bit 5 forced high, including the pulled B bit, and advance PC by one.
- `ac-irq-mask-transition` In the boundary opcode information, mark IRQ enabling iff I changes from one to zero, IRQ disabling iff I changes from zero to one, and neither when I is unchanged. Apply the C64SC interrupt-delay and pending-IRQ scan using this information before the next opcode fetch.
- `ac-successor` When no interrupt is admitted, start the successor opcode fetch at the committed successor or return target on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-hold` BA can defer fetches and stack or target reads. A pending stack write completes in its write slot.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-PLP-IMP-001`.

## FR-MOS6510-OP-RTI-IMP-001 MOS 6510 $40 RTI IMP

**ID:** FR-MOS6510-OP-RTI-IMP-001

Match $40 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2126, and the C64SC PUSH, PULL and STACK_PEEK bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the byte at the instruction address plus one modulo 65536 on distinct available clocks. Keep the original PC and registers through these two fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-stack-peek` After the second fetch, dummy-read 0100 plus the current S on a separate clock without changing S.
- `ac-restore-status` Pull status first. Increment S modulo 256 before the read and apply the byte with bit 5 set after its closing gate, before the address-low pull. Unlike PLP, RTI does not set an IRQ enable or disable marker.
- `ac-restore-address` Pull address low and then address high on separate available clocks. Before each read increment S modulo 256. Keep old PC through the final pull and use the little-endian target unchanged.
- `ac-successor` When no interrupt is admitted, start the successor opcode fetch at the committed successor or return target on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-hold` BA can defer fetches and stack or target reads. A pending stack write completes in its write slot.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RTI-IMP-001`.

## FR-MOS6510-OP-PHA-IMP-001 MOS 6510 $48 PHA IMP

**ID:** FR-MOS6510-OP-PHA-IMP-001

Match $48 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2150, and the C64SC PUSH, PULL and STACK_PEEK bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the byte at the instruction address plus one modulo 65536 on distinct available clocks. Keep the original PC and registers through these two fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-stack-data` Write A to 0100 plus the original S on the third clock. Decrement S modulo 256 before the write gate closes. The PC and all other registers stay unchanged through that gate.
- `ac-successor` After the write closes, advance PC by one modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-hold` BA can defer fetches and stack or target reads. A pending stack write completes in its write slot.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-PHA-IMP-001`.

## FR-MOS6510-OP-RTS-IMP-001 MOS 6510 $60 RTS IMP

**ID:** FR-MOS6510-OP-RTS-IMP-001

Match $60 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2230, and the C64SC PUSH, PULL and STACK_PEEK bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the byte at the instruction address plus one modulo 65536 on distinct available clocks. Keep the original PC and registers through these two fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-stack-peek` After the second fetch, dummy-read 0100 plus the current S on a separate clock without changing S.
- `ac-restore-address` Pull address low then high on distinct available clocks. Increment S modulo 256 before each read. Make one ordinary read of the pulled address while PC is still at RTS.
- `ac-target` After the target read closes, apply the pulled address plus one modulo 65536 as PC.
- `ac-successor` When no interrupt is admitted, start the successor opcode fetch at the committed successor or return target on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-hold` BA can defer fetches and stack or target reads. A pending stack write completes in its write slot.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-RTS-IMP-001`.

## FR-MOS6510-OP-PLA-IMP-001 MOS 6510 $68 PLA IMP

**ID:** FR-MOS6510-OP-PLA-IMP-001

Match $68 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2254, and the C64SC PUSH, PULL and STACK_PEEK bus helpers in mainc64cpu.c.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the byte at the instruction address plus one modulo 65536 on distinct available clocks. Keep the original PC and registers through these two fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-stack-peek` After the second fetch, dummy-read 0100 plus the current S on a separate clock without changing S.
- `ac-stack-data` Increment S modulo 256, then read 0100 plus S on the next available clock. Make the read byte visible in A on the closing read gate. Update N/Z from A and advance PC by one after that gate. Preserve other flags and registers.
- `ac-successor` When no interrupt is admitted, start the successor opcode fetch at the committed successor or return target on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-hold` BA can defer fetches and stack or target reads. A pending stack write completes in its write slot.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-PLA-IMP-001`.

## FR-MOS6510-OP-ANC-IMM0B-001 MOS 6510 $0B ANC IMM

**ID:** FR-MOS6510-OP-ANC-IMM0B-001

Match $0B in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:1925, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-immediate` Use the latched second fetch byte. Apply the result after its closing gate without another operand or dummy access.
- `ac-result` Assign A AND operand to A. Set Z iff the result is zero and set both N and C from its bit 7. Preserve all other status bits, X, Y and S.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ANC-IMM0B-001`.

## FR-MOS6510-OP-ANC-IMM2B-001 MOS 6510 $2B ANC IMM

**ID:** FR-MOS6510-OP-ANC-IMM2B-001

Match $2B in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:1926, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-immediate` Use the latched second fetch byte. Apply the result after its closing gate without another operand or dummy access.
- `ac-result` Assign A AND operand to A. Set Z iff the result is zero and set both N and C from its bit 7. Preserve all other status bits, X, Y and S.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ANC-IMM2B-001`.

## FR-MOS6510-OP-ASR-IMM-001 MOS 6510 $4B ASR IMM

**ID:** FR-MOS6510-OP-ASR-IMM-001

Match $4B in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2162, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-immediate` Use the latched second fetch byte. Apply the result after its closing gate without another operand or dummy access.
- `ac-result` Compute A AND operand, set C from bit 0 of that value, then shift right one bit with zero entering bit 7. Write to A and set N/Z from the shifted byte. Preserve other flags and registers.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ASR-IMM-001`.

## FR-MOS6510-OP-ARR-IMM-001 MOS 6510 $6B ARR IMM

**ID:** FR-MOS6510-OP-ARR-IMM-001

Match $6B in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2266, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-immediate` Use the latched second fetch byte. Apply the result after its closing gate without another operand or dummy access.
- `ac-rotate` Mask A with the immediate operand and rotate right through incoming C. The unadjusted rotate establishes N and Z in both modes.
- `ac-binary` With D clear, A receives the unadjusted rotated byte. Set C from rotated bit 6 and V from rotated bit 6 XOR bit 5.
- `ac-decimal` With D set, set V on a difference between bit 6 of the masked and unadjusted rotated bytes. If masked low nibble plus masked bit 0 exceeds five, add six in the low nibble only. If masked high nibble plus masked bit 4 exceeds hexadecimal 50, add hexadecimal 60 in the high nibble and set C. Otherwise clear C. The adjusted result becomes A, preserving N/Z from the unadjusted byte and all unrelated state.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ARR-IMM-001`.

## FR-MOS6510-OP-SAX-INDX-001 MOS 6510 $83 SAX INDX

**ID:** FR-MOS6510-OP-SAX-INDX-001

Match $83 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2346, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand. Read the pointer low byte and high byte at operand plus X and the next zero-page address, on distinct clocks. Both pointer locations are modulo 256. Use the resulting little-endian pointer.
- `ac-store` Before the first address or write body clock, advance PC by 2 modulo 65536. Write A AND X once at the effective address, preserving all other registers and all flags. BA can defer read clocks and cannot defer the final write.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SAX-INDX-001`.

## FR-MOS6510-OP-SAX-ZP-001 MOS 6510 $87 SAX ZP

**ID:** FR-MOS6510-OP-SAX-ZP-001

Match $87 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2362, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Use the zero-extended second fetch byte as the effective address.
- `ac-store` Before the first address or write body clock, advance PC by 2 modulo 65536. Write A AND X once at the effective address, preserving all other registers and all flags. BA can defer read clocks and cannot defer the final write.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SAX-ZP-001`.

## FR-MOS6510-OP-SAX-ABS-001 MOS 6510 $8F SAX ABS

**ID:** FR-MOS6510-OP-SAX-ABS-001

Match $8F in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2390, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Use the little-endian address from the second and third fetch bytes.
- `ac-store` Before the first address or write body clock, advance PC by 3 modulo 65536. Write A AND X once at the effective address, preserving all other registers and all flags. BA can defer read clocks and cannot defer the final write.
- `ac-successor` Advance PC by 3 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SAX-ABS-001`.

## FR-MOS6510-OP-SAX-ZPY-001 MOS 6510 $97 SAX ZPY

**ID:** FR-MOS6510-OP-SAX-ZPY-001

Match $97 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2418, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand, then access the operand plus Y modulo 256, including wrap.
- `ac-store` Before the first address or write body clock, advance PC by 2 modulo 65536. Write A AND X once at the effective address, preserving all other registers and all flags. BA can defer read clocks and cannot defer the final write.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SAX-ZPY-001`.

## FR-MOS6510-OP-LAX-INDX-001 MOS 6510 $A3 LAX INDX

**ID:** FR-MOS6510-OP-LAX-INDX-001

Match $A3 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2470, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand. Read the pointer low byte and high byte at operand plus X and the next zero-page address, on distinct clocks. Both pointer locations are modulo 256. Use the resulting little-endian pointer.
- `ac-registers` Read the operand once and make the result visible in X on the data gate, while A, flags and PC remain unchanged. After that gate set A to X, set N/Z from A and preserve other state except the PC increment.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LAX-INDX-001`.

## FR-MOS6510-OP-LAX-ZP-001 MOS 6510 $A7 LAX ZP

**ID:** FR-MOS6510-OP-LAX-ZP-001

Match $A7 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2486, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Use the zero-extended second fetch byte as the effective address.
- `ac-registers` Read the operand once and make the result visible in X on the data gate, while A, flags and PC remain unchanged. After that gate set A to X, set N/Z from A and preserve other state except the PC increment.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LAX-ZP-001`.

## FR-MOS6510-OP-LAX-ABS-001 MOS 6510 $AF LAX ABS

**ID:** FR-MOS6510-OP-LAX-ABS-001

Match $AF in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2518, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Use the little-endian address from the second and third fetch bytes.
- `ac-registers` Read the operand once and make the result visible in X on the data gate, while A, flags and PC remain unchanged. After that gate set A to X, set N/Z from A and preserve other state except the PC increment.
- `ac-successor` Advance PC by 3 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LAX-ABS-001`.

## FR-MOS6510-OP-LAX-INDY-001 MOS 6510 $B3 LAX INDY

**ID:** FR-MOS6510-OP-LAX-INDY-001

Match $B3 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2530, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Read the pointer low and high bytes at the zero-page operand and its successor modulo 256 on distinct clocks. Add Y modulo 65536. If the page changes, dummy-read the original high page with the effective low byte before reading the corrected target.
- `ac-registers` Read the operand once and make the result visible in X on the data gate, while A, flags and PC remain unchanged. After that gate set A to X, set N/Z from A and preserve other state except the PC increment.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LAX-INDY-001`.

## FR-MOS6510-OP-LAX-ZPY-001 MOS 6510 $B7 LAX ZPY

**ID:** FR-MOS6510-OP-LAX-ZPY-001

Match $B7 in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2546, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Dummy-read the original zero-page operand, then access the operand plus Y modulo 256, including wrap.
- `ac-registers` Read the operand once and make the result visible in X on the data gate, while A, flags and PC remain unchanged. After that gate set A to X, set N/Z from A and preserve other state except the PC increment.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LAX-ZPY-001`.

## FR-MOS6510-OP-LAS-ABSY-001 MOS 6510 $BB LAS ABSY

**ID:** FR-MOS6510-OP-LAS-ABSY-001

Match $BB in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2562, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Add Y to the little-endian address modulo 65536. Issue a provisional dummy read at the original high page with the effective low byte only if the page changes. Read the corrected address on its own clock.
- `ac-registers` Read the operand once. After the data gate, assign original S AND operand to A, X and S together, set N/Z from that result and preserve other flags and Y.
- `ac-successor` Advance PC by 3 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LAS-ABSY-001`.

## FR-MOS6510-OP-LAX-ABSY-001 MOS 6510 $BF LAX ABSY

**ID:** FR-MOS6510-OP-LAX-ABSY-001

Match $BF in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2578, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 3 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-address` Add Y to the little-endian address modulo 65536. Issue a provisional dummy read at the original high page with the effective low byte only if the page changes. Read the corrected address on its own clock.
- `ac-registers` Read the operand once and make the result visible in X on the data gate, while A, flags and PC remain unchanged. After that gate set A to X, set N/Z from A and preserve other state except the PC increment.
- `ac-successor` Advance PC by 3 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LAX-ABSY-001`.

## FR-MOS6510-OP-SBX-IMM-001 MOS 6510 $CB SBX IMM

**ID:** FR-MOS6510-OP-SBX-IMM-001

Match $CB in pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 at 6510dtvcore.c:2622, following the source's addressing and register macros.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining bytes on 2 separate available clocks modulo 65536. Preserve the visible PC and registers through the fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-immediate` Use the latched second fetch byte. Apply the result after its closing gate without another operand or dummy access.
- `ac-result` Subtract the operand from A AND X without using the incoming C or D. Keep the low byte in X. Set C when there is no borrow and N/Z from X. Preserve A, Y, S and the other flags.
- `ac-successor` Advance PC by 2 modulo 65536 at the opcode's defined completion boundary. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SBX-IMM-001`.

## FR-MOS6510-OP-JAM-IMP02-001 MOS 6510 $02 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMP02-001

Match $02 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1854, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset. For the saved $02 opcode, check the current ROM trap admission and result before entering JAM again.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.
- `ac-trap-admission` Check the active ROM mapping first. C64SC permits a trap only at E000 or higher and with mem_config 2, 3, 6, 7, 10, 11, 14, 15, 26, 27, 30 or 31. Disallowed mappings never call the handler. An allowed, unmatched trap returning FFFFFFFF enters ordinary JAM.
- `ac-trap-handled` For a zero handler result, import register changes and resume at the handler resume address without dispatching JAM or issuing its idle clock.
- `ac-trap-substitute` For any other handler result, import the changed state and replace the opcode and operand latches from the packed low three bytes. Do not repeat FETCH_OPCODE. Perform the substituted instruction body normally. A substituted JSR uses the packed low operand and reads the high operand at imported PC plus two after its dummy stack read and both return-address writes.
- `ac-live-board-rom-trap-binding` On a staged C64, enabling KERNAL trap device 8 installs the same serial handler on the active CPU engine even when the engine was registered before the serial device. A ROM-mapped fetch at $ED24 for LISTEN unit 8 sees the patched $02 and operand $97 at $ED25, sets KERNAL status $80 for the empty drive, and reads the first resumed opcode $EA at $EDAB on the third clock of the test witness. It does not enter JAM. The same installed handler services stock LISTEN, SECOND and CIOUT after a public FSDRIVE snapshot restore.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMP02-001`.

## FR-MOS6510-OP-JAM-IMP12-001 MOS 6510 $12 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMP12-001

Match $12 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1868, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMP12-001`.

## FR-MOS6510-OP-JAM-IMP22-001 MOS 6510 $22 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMP22-001

Match $22 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1859, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMP22-001`.

## FR-MOS6510-OP-JAM-IMP32-001 MOS 6510 $32 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMP32-001

Match $32 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1869, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMP32-001`.

## FR-MOS6510-OP-JAM-IMP42-001 MOS 6510 $42 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMP42-001

Match $42 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1870, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMP42-001`.

## FR-MOS6510-OP-JAM-IMP52-001 MOS 6510 $52 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMP52-001

Match $52 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1860, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMP52-001`.

## FR-MOS6510-OP-JAM-IMP62-001 MOS 6510 $62 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMP62-001

Match $62 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1861, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMP62-001`.

## FR-MOS6510-OP-JAM-IMP72-001 MOS 6510 $72 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMP72-001

Match $72 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1862, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMP72-001`.

## FR-MOS6510-OP-JAM-IMP92-001 MOS 6510 $92 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMP92-001

Match $92 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1863, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMP92-001`.

## FR-MOS6510-OP-JAM-IMPB2-001 MOS 6510 $B2 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMPB2-001

Match $B2 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1864, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMPB2-001`.

## FR-MOS6510-OP-JAM-IMPD2-001 MOS 6510 $D2 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMPD2-001

Match $D2 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1865, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMPD2-001`.

## FR-MOS6510-OP-JAM-IMPF2-001 MOS 6510 $F2 JAM IMP

**ID:** FR-MOS6510-OP-JAM-IMPF2-001

Match $F2 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1866, and the C64SC fetch, JAM and trap helpers.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch the opcode at PC and the byte at PC plus one modulo 65536 on separate clocks. The C64SC REWIND_FETCH_OPCODE macro leaves those clocks elapsed. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-jam-latch` On an ordinary JAM, retain the jam operation and instruction PC with A, X, Y, S and status unchanged. If the selected host action is to continue, advance one elapsed clock with no CPU bus transfer.
- `ac-repeat` While jammed, refetch at the current CPU PC, including a PC changed by the monitor. The live opcode determines whether the fetch reads a third byte. Select the saved JAM opcode after the fetch. After the first host action, machine_jam returns continue until reset.
- `ac-reset-and-interrupts` Do not dispatch maskable IRQ or NMI while jammed. Clear the jam latch on reset, read the reset vector low then high and resume fetch at the vector target.
- `ac-host-action` Use the mapped machine JAM action. Reset clears the latch through CPU reset, power cycle performs power-up before reset, and the monitor action imports the returned register state. Continuing consumes one idle clock.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-JAM-IMPF2-001`.

## FR-MOS6510-OP-ANE-IMM-001 MOS 6510 $8B ANE IMM

**ID:** FR-MOS6510-OP-ANE-IMM-001

Match $8B at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2374 and the x64sc hold markers in mainc64cpu.c. The C64DTV SHS alias is outside this NMOS target.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available clocks, modulo 65536. Preserve PC and registers through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-rdy` Only a bus hold between the opcode and immediate operand fetches sets the marker used by the operation. A hold before the opcode or at the successor fetch does not set it for this instruction. Clear the temporary marker after use.
- `ac-result` Set A to (A OR EF) AND X AND the fetched immediate for the free case. Use EE instead of EF if the marked fetch was held. Set N/Z from A and preserve all other status bits and registers.
- `ac-successor` Advance PC by two and finish with the source NOP immediate opcode marker before the successor fetch can be held. Fetch the successor at the advanced PC when available.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-ANE-IMM-001`.

## FR-MOS6510-OP-SHA-INDY-001 MOS 6510 $93 SHA INDY

**ID:** FR-MOS6510-OP-SHA-INDY-001

Match $93 at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2402 and the x64sc hold markers in mainc64cpu.c. The C64DTV SHS alias is outside this NMOS target.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available clocks, modulo 65536. Preserve PC and registers through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-pointer` After the zero-page operand fetch, read pointer low and then high on separate clocks. Wrap the pointer high address within zero page, including FF to 00.
- `ac-provisional` Always issue the ordinary read at the original base high page with the low byte of base plus Y. A hold of this read sets the mask-bypass flag. Earlier holds do not set it.
- `ac-address` Let the masked value equal A AND X AND (base high byte plus one). If the low byte addition with Y crosses a page, use the masked value as the final write address high byte and the effective low byte. Otherwise use the unchanged base high page with the effective low byte. The address rule is the same with and without the hold flag.
- `ac-write` Write the masked value normally and A AND X when the provisional read was held. The write completes in its own slot even when BA is low. Keep the original PC and S visible through its gate and preserve flags.
- `ac-successor` After the write gate, advance PC by 2 modulo 65536 before attempting the successor fetch. Preserve S.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SHA-INDY-001`.

## FR-MOS6510-OP-SHS-ABSY-001 MOS 6510 $9B SHS ABSY

**ID:** FR-MOS6510-OP-SHS-ABSY-001

Match $9B at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2434 and the x64sc hold markers in mainc64cpu.c. The C64DTV SHS alias is outside this NMOS target.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available clocks, modulo 65536. Preserve PC and registers through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-provisional` Always issue the dummy read at the original base high page with the low byte of base plus Y. A hold of this read sets the mask-bypass flag. Earlier holds do not set it.
- `ac-address` Let the masked value equal A AND X AND (base high byte plus one). If the low byte addition with Y crosses a page, use the masked value as the final write address high byte and the effective low byte. Otherwise use the unchanged base high page with the effective low byte. The address rule is the same with and without the hold flag.
- `ac-write` Write the masked value normally and A AND X when the provisional read was held. The write completes in its own slot even when BA is low. Keep the original PC and S visible through its gate and preserve flags.
- `ac-successor` After the write gate, advance PC by 3 modulo 65536 before attempting the successor fetch. Assign A AND X to S at this boundary.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SHS-ABSY-001`.

## FR-MOS6510-OP-SHY-ABSX-001 MOS 6510 $9C SHY ABSX

**ID:** FR-MOS6510-OP-SHY-ABSX-001

Match $9C at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2442 and the x64sc hold markers in mainc64cpu.c. The C64DTV SHS alias is outside this NMOS target.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available clocks, modulo 65536. Preserve PC and registers through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-provisional` Always issue the dummy read at the original base high page with the low byte of base plus X. A hold of this read sets the mask-bypass flag. Earlier holds do not set it.
- `ac-address` Let the masked value equal Y AND (base high byte plus one). If the low byte addition with X crosses a page, use the masked value as the final write address high byte and the effective low byte. Otherwise use the unchanged base high page with the effective low byte. The address rule is the same with and without the hold flag.
- `ac-write` Write the masked value normally and Y when the provisional read was held. The write completes in its own slot even when BA is low. Keep the original PC and S visible through its gate and preserve flags.
- `ac-successor` After the write gate, advance PC by 3 modulo 65536 before attempting the successor fetch. Preserve S.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SHY-ABSX-001`.

## FR-MOS6510-OP-SHX-ABSY-001 MOS 6510 $9E SHX ABSY

**ID:** FR-MOS6510-OP-SHX-ABSY-001

Match $9E at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2450 and the x64sc hold markers in mainc64cpu.c. The C64DTV SHS alias is outside this NMOS target.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available clocks, modulo 65536. Preserve PC and registers through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-provisional` Always issue the dummy read at the original base high page with the low byte of base plus Y. A hold of this read sets the mask-bypass flag. Earlier holds do not set it.
- `ac-address` Let the masked value equal X AND (base high byte plus one). If the low byte addition with Y crosses a page, use the masked value as the final write address high byte and the effective low byte. Otherwise use the unchanged base high page with the effective low byte. The address rule is the same with and without the hold flag.
- `ac-write` Write the masked value normally and X when the provisional read was held. The write completes in its own slot even when BA is low. Keep the original PC and S visible through its gate and preserve flags.
- `ac-successor` After the write gate, advance PC by 3 modulo 65536 before attempting the successor fetch. Preserve S.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SHX-ABSY-001`.

## FR-MOS6510-OP-SHA-ABSY-001 MOS 6510 $9F SHA ABSY

**ID:** FR-MOS6510-OP-SHA-ABSY-001

Match $9F at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2454 and the x64sc hold markers in mainc64cpu.c. The C64DTV SHS alias is outside this NMOS target.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 3 separate available clocks, modulo 65536. Preserve PC and registers through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-provisional` Always issue the dummy read at the original base high page with the low byte of base plus Y. A hold of this read sets the mask-bypass flag. Earlier holds do not set it.
- `ac-address` Let the masked value equal A AND X AND (base high byte plus one). If the low byte addition with Y crosses a page, use the masked value as the final write address high byte and the effective low byte. Otherwise use the unchanged base high page with the effective low byte. The address rule is the same with and without the hold flag.
- `ac-write` Write the masked value normally and A AND X when the provisional read was held. The write completes in its own slot even when BA is low. Keep the original PC and S visible through its gate and preserve flags.
- `ac-successor` After the write gate, advance PC by 3 modulo 65536 before attempting the successor fetch. Preserve S.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SHA-ABSY-001`.

## FR-MOS6510-OP-LXA-IMM-001 MOS 6510 $AB LXA IMM

**ID:** FR-MOS6510-OP-LXA-IMM-001

Match $AB at pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2502 and the x64sc hold markers in mainc64cpu.c. The C64DTV SHS alias is outside this NMOS target.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and remaining fetch bytes on 2 separate available clocks, modulo 65536. Preserve PC and registers through the closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-rdy` Only a bus hold between the opcode and immediate operand fetches sets the marker used by the operation. A hold before the opcode or at the successor fetch does not set it for this instruction. Clear the temporary marker after use.
- `ac-result` Set both A and X to (A OR EE) AND the fetched immediate on either hold path. Set N/Z from the result and preserve all other status bits and registers.
- `ac-successor` Advance PC by two and finish with the source NOP immediate opcode marker before the successor fetch can be held. Fetch the successor at the advanced PC when available.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LXA-IMM-001`.

## FR-MOS6510-OP-LDX-IMM-001 MOS 6510 $A2 LDX IMM

**ID:** FR-MOS6510-OP-LDX-IMM-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2466, LD at 1239 and GET_IMM at 466 in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the operand byte on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand` Use the second fetch byte directly. Issue no separate data read.
- `ac-load` Set X from the fetched operand after that fetch closes, preserving the other registers.
- `ac-flags` After the final operand gate, set Z iff the operand is zero and set N to bit 7. Preserve all other flags.
- `ac-successor` After the final operand gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDX-IMM-001`.

## FR-MOS6510-OP-LDA-IMM-001 MOS 6510 $A9 LDA IMM

**ID:** FR-MOS6510-OP-LDA-IMM-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2494, LD at 1239 and GET_IMM at 466 in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the operand byte on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand` Use the second fetch byte directly. Issue no separate data read.
- `ac-load` Set A from the fetched operand after that fetch closes, preserving the other registers.
- `ac-flags` After the final operand gate, set Z iff the operand is zero and set N to bit 7. Preserve all other flags.
- `ac-successor` After the final operand gate, advance PC by 2 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDA-IMM-001`.

## FR-MOS6510-OP-LDY-ABS-001 MOS 6510 $AC LDY ABS

**ID:** FR-MOS6510-OP-LDY-ABS-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2506, LD at 1239 and GET_ABS at 470 in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand` Issue one ordinary read at the fetched absolute address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-load` Set Y to the returned data at the closing ordinary operand-read gate. Preserve the other registers.
- `ac-flags` After the final operand gate, set Z iff the operand is zero and set N to bit 7. Preserve all other flags.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDY-ABS-001`.

## FR-MOS6510-OP-LDA-ABS-001 MOS 6510 $AD LDA ABS

**ID:** FR-MOS6510-OP-LDA-ABS-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2510, LD at 1239 and GET_ABS at 470 in the non-DTV build.

### Acceptance criteria

- `ac-fetch` Close three available fetch clocks while preserving PC and registers at each closing gate. In the mapped VICE path, read the opcode and both address bytes through the live map, in order with 16-bit address wrap. In the stock translated x86-64 path, latch the opcode and both operand bytes on the opcode grant and retain them through any bank change or BA hold before the final fetch gate.
- `ac-operand` Issue one ordinary read at the fetched absolute address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-load` Set A to the returned data at the closing ordinary operand-read gate. Preserve the other registers.
- `ac-flags` After the final operand gate, set Z iff the operand is zero and set N to bit 7. Preserve all other flags.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDA-ABS-001`.

## FR-MOS6510-OP-LDX-ABS-001 MOS 6510 $AE LDX ABS

**ID:** FR-MOS6510-OP-LDX-ABS-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2514, LD at 1239 and GET_ABS at 470 in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand` Issue one ordinary read at the fetched absolute address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-load` Set X to the returned data at the closing ordinary operand-read gate. Preserve the other registers.
- `ac-flags` After the final operand gate, set Z iff the operand is zero and set N to bit 7. Preserve all other flags.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDX-ABS-001`.

## FR-MOS6510-OP-LDA-ABSY-001 MOS 6510 $B9 LDA ABSY

**ID:** FR-MOS6510-OP-LDA-ABSY-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2554, LD at 1239 and INT_ABS_I_R at 490 and GET_ABS_Y in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-page` Add Y to the fetched 16-bit base. If the low-byte addition carries, dummy-read the original high byte combined with the summed low byte. Then read the effective address modulo 65536. If the low-byte addition has no carry, including index zero, skip the dummy read.
- `ac-operand` Issue one ordinary read at the final effective address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-load` Set A to the returned data at the closing ordinary operand-read gate. Preserve the other registers.
- `ac-flags` After the final operand gate, set Z iff the operand is zero and set N to bit 7. Preserve all other flags.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDA-ABSY-001`.

## FR-MOS6510-OP-LDY-ABSX-001 MOS 6510 $BC LDY ABSX

**ID:** FR-MOS6510-OP-LDY-ABSX-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2566, LD at 1239 and INT_ABS_I_R at 490 and GET_ABS_X in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-page` Add X to the fetched 16-bit base. If the low-byte addition carries, dummy-read the original high byte combined with the summed low byte. Then read the effective address modulo 65536. If the low-byte addition has no carry, including index zero, skip the dummy read.
- `ac-operand` Issue one ordinary read at the final effective address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-load` Set Y to the returned data at the closing ordinary operand-read gate. Preserve the other registers.
- `ac-flags` After the final operand gate, set Z iff the operand is zero and set N to bit 7. Preserve all other flags.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDY-ABSX-001`.

## FR-MOS6510-OP-LDA-ABSX-001 MOS 6510 $BD LDA ABSX

**ID:** FR-MOS6510-OP-LDA-ABSX-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2570, LD at 1239 and INT_ABS_I_R at 490 and GET_ABS_X in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-page` Add X to the fetched 16-bit base. If the low-byte addition carries, dummy-read the original high byte combined with the summed low byte. Then read the effective address modulo 65536. If the low-byte addition has no carry, including index zero, skip the dummy read.
- `ac-operand` Issue one ordinary read at the final effective address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-load` Set A to the returned data at the closing ordinary operand-read gate. Preserve the other registers.
- `ac-flags` After the final operand gate, set Z iff the operand is zero and set N to bit 7. Preserve all other flags.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDA-ABSX-001`.

## FR-MOS6510-OP-LDX-ABSY-001 MOS 6510 $BE LDX ABSY

**ID:** FR-MOS6510-OP-LDX-ABSY-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2574, LD at 1239 and INT_ABS_I_R at 490 and GET_ABS_Y in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-page` Add Y to the fetched 16-bit base. If the low-byte addition carries, dummy-read the original high byte combined with the summed low byte. Then read the effective address modulo 65536. If the low-byte addition has no carry, including index zero, skip the dummy read.
- `ac-operand` Issue one ordinary read at the final effective address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-load` Set X to the returned data at the closing ordinary operand-read gate. Preserve the other registers.
- `ac-flags` After the final operand gate, set Z iff the operand is zero and set N to bit 7. Preserve all other flags.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-LDX-ABSY-001`.

## FR-MOS6510-OP-CPY-ABS-001 MOS 6510 $CC CPY ABS

**ID:** FR-MOS6510-OP-CPY-ABS-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2626, CP at 1090 and GET_ABS at 470 in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand` Issue one ordinary read at the fetched absolute address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-compare` After the ordinary operand-read gate, calculate Y minus the operand modulo 256. Set C iff the unsigned comparison has no borrow, Z iff the difference byte is zero, and N from bit 7 of the difference byte. Preserve all other flags and all data registers.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CPY-ABS-001`.

## FR-MOS6510-OP-CMP-ABS-001 MOS 6510 $CD CMP ABS

**ID:** FR-MOS6510-OP-CMP-ABS-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2630, CP at 1090 and GET_ABS at 470 in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand` Issue one ordinary read at the fetched absolute address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-compare` After the ordinary operand-read gate, calculate A minus the operand modulo 256. Set C iff the unsigned comparison has no borrow, Z iff the difference byte is zero, and N from bit 7 of the difference byte. Preserve all other flags and all data registers.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CMP-ABS-001`.

## FR-MOS6510-OP-CMP-ABSY-001 MOS 6510 $D9 CMP ABSY

**ID:** FR-MOS6510-OP-CMP-ABSY-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2670, CP at 1090 and INT_ABS_I_R at 490 and GET_ABS_Y in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-page` Add Y to the fetched 16-bit base. If the low-byte addition carries, dummy-read the original high byte combined with the summed low byte. Then read the effective address modulo 65536. If the low-byte addition has no carry, including index zero, skip the dummy read.
- `ac-operand` Issue one ordinary read at the final effective address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-compare` After the ordinary operand-read gate, calculate A minus the operand modulo 256. Set C iff the unsigned comparison has no borrow, Z iff the difference byte is zero, and N from bit 7 of the difference byte. Preserve all other flags and all data registers.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CMP-ABSY-001`.

## FR-MOS6510-OP-CMP-ABSX-001 MOS 6510 $DD CMP ABSX

**ID:** FR-MOS6510-OP-CMP-ABSX-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2678, CP at 1090 and INT_ABS_I_R at 490 and GET_ABS_X in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-page` Add X to the fetched 16-bit base. If the low-byte addition carries, dummy-read the original high byte combined with the summed low byte. Then read the effective address modulo 65536. If the low-byte addition has no carry, including index zero, skip the dummy read.
- `ac-operand` Issue one ordinary read at the final effective address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-compare` After the ordinary operand-read gate, calculate A minus the operand modulo 256. Set C iff the unsigned comparison has no borrow, Z iff the difference byte is zero, and N from bit 7 of the difference byte. Preserve all other flags and all data registers.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CMP-ABSX-001`.

## FR-MOS6510-OP-CPX-ABS-001 MOS 6510 $EC CPX ABS

**ID:** FR-MOS6510-OP-CPX-ABS-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2727, CP at 1090 and GET_ABS at 470 in the non-DTV build.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and the low and high address bytes, in order on separate available clocks, wrapping the fetch addresses at 65536. Preserve PC and registers at each closing fetch gate. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 3 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-operand` Issue one ordinary read at the fetched absolute address on its own clock. Use its returned data, preserving the input PC and flags at the closing read gate.
- `ac-compare` After the ordinary operand-read gate, calculate X minus the operand modulo 256. Set C iff the unsigned comparison has no borrow, Z iff the difference byte is zero, and N from bit 7 of the difference byte. Preserve all other flags and all data registers.
- `ac-successor` After the final operand gate, advance PC by 3 modulo 65536. When no interrupt is admitted, start the successor opcode fetch at the committed PC on the next CPU clock. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05. The successor fetch observes the updated register state.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CPX-ABS-001`.

## FR-MOS6510-OP-BPL-REL-001 MOS 6510 $10 BPL REL

**ID:** FR-MOS6510-OP-BPL-REL-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1946 and non-DTV BRANCH at 986; c64cpusc.c FETCH_OPCODE and mainc64cpu.c interrupt_check_nmi_delay/interrupt_check_irq_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch opcode and displacement on separate available clocks at PC and PC+1 modulo 65536. The closing fetch gates retain the instruction PC and registers. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-condition` Advance PC by two modulo 65536 once both fetches close. Take the branch only when N is clear. An untaken branch issues no dummy read and keeps the resulting fallthrough PC.
- `ac-target` For a taken branch, sign-extend the displacement byte, add it to the fallthrough PC modulo 65536, and dummy-read the fallthrough on its own available clock. Preserve A, X, Y, S and P throughout.
- `ac-page` For a taken branch that crosses a page, issue a second dummy read using the fallthrough high byte and target low byte. Preserve fallthrough PC through both dummy reads. A same-page taken branch issues only the fallthrough dummy read.
- `ac-delay` At the boundary after the final branch read, mark the extra IRQ and NMI delay only for a taken branch with no page crossing. Keep that marker while the successor fetch is held. Replace it when the new opcode is read from the map or sampled from the direct packet.
- `ac-hold` A BA hold produces neither a mapped CPU transfer nor a packed capture. A fetch hold retains the instruction PC. A branch dummy-read hold retains the already advanced fallthrough PC. A successor-fetch hold retains the selected successor PC. After a hold, perform each pending branch dummy read once and resume the selected fetch under FR-MOS6510-TIMING-001 ac-05.
- `ac-successor` When no interrupt is admitted, begin the successor opcode fetch on the next CPU clock at the fallthrough PC for an untaken branch or the target PC for a taken branch. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BPL-REL-001`.

## FR-MOS6510-OP-BMI-REL-001 MOS 6510 $30 BMI REL

**ID:** FR-MOS6510-OP-BMI-REL-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2078 and non-DTV BRANCH at 986; c64cpusc.c FETCH_OPCODE and mainc64cpu.c interrupt_check_nmi_delay/interrupt_check_irq_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch opcode and displacement on separate available clocks at PC and PC+1 modulo 65536. The closing fetch gates retain the instruction PC and registers. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-condition` Advance PC by two modulo 65536 once both fetches close. Take the branch only when N is set. An untaken branch issues no dummy read and keeps the resulting fallthrough PC.
- `ac-target` For a taken branch, sign-extend the displacement byte, add it to the fallthrough PC modulo 65536, and dummy-read the fallthrough on its own available clock. Preserve A, X, Y, S and P throughout.
- `ac-page` For a taken branch that crosses a page, issue a second dummy read using the fallthrough high byte and target low byte. Preserve fallthrough PC through both dummy reads. A same-page taken branch issues only the fallthrough dummy read.
- `ac-delay` At the boundary after the final branch read, mark the extra IRQ and NMI delay only for a taken branch with no page crossing. Keep that marker while the successor fetch is held. Replace it when the new opcode is read from the map or sampled from the direct packet.
- `ac-hold` A BA hold produces neither a mapped CPU transfer nor a packed capture. A fetch hold retains the instruction PC. A branch dummy-read hold retains the already advanced fallthrough PC. A successor-fetch hold retains the selected successor PC. After a hold, perform each pending branch dummy read once and resume the selected fetch under FR-MOS6510-TIMING-001 ac-05.
- `ac-successor` When no interrupt is admitted, begin the successor opcode fetch on the next CPU clock at the fallthrough PC for an untaken branch or the target PC for a taken branch. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BMI-REL-001`.

## FR-MOS6510-OP-BVC-REL-001 MOS 6510 $50 BVC REL

**ID:** FR-MOS6510-OP-BVC-REL-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2182 and non-DTV BRANCH at 986; c64cpusc.c FETCH_OPCODE and mainc64cpu.c interrupt_check_nmi_delay/interrupt_check_irq_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch opcode and displacement on separate available clocks at PC and PC+1 modulo 65536. The closing fetch gates retain the instruction PC and registers. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-condition` Advance PC by two modulo 65536 once both fetches close. Take the branch only when V is clear. An untaken branch issues no dummy read and keeps the resulting fallthrough PC.
- `ac-target` For a taken branch, sign-extend the displacement byte, add it to the fallthrough PC modulo 65536, and dummy-read the fallthrough on its own available clock. Preserve A, X, Y, S and P throughout.
- `ac-page` For a taken branch that crosses a page, issue a second dummy read using the fallthrough high byte and target low byte. Preserve fallthrough PC through both dummy reads. A same-page taken branch issues only the fallthrough dummy read.
- `ac-delay` At the boundary after the final branch read, mark the extra IRQ and NMI delay only for a taken branch with no page crossing. Keep that marker while the successor fetch is held. Replace it when the new opcode is read from the map or sampled from the direct packet.
- `ac-hold` A BA hold produces neither a mapped CPU transfer nor a packed capture. A fetch hold retains the instruction PC. A branch dummy-read hold retains the already advanced fallthrough PC. A successor-fetch hold retains the selected successor PC. After a hold, perform each pending branch dummy read once and resume the selected fetch under FR-MOS6510-TIMING-001 ac-05.
- `ac-successor` When no interrupt is admitted, begin the successor opcode fetch on the next CPU clock at the fallthrough PC for an untaken branch or the target PC for a taken branch. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BVC-REL-001`.

## FR-MOS6510-OP-BVS-REL-001 MOS 6510 $70 BVS REL

**ID:** FR-MOS6510-OP-BVS-REL-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2286 and non-DTV BRANCH at 986; c64cpusc.c FETCH_OPCODE and mainc64cpu.c interrupt_check_nmi_delay/interrupt_check_irq_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch opcode and displacement on separate available clocks at PC and PC+1 modulo 65536. The closing fetch gates retain the instruction PC and registers. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-condition` Advance PC by two modulo 65536 once both fetches close. Take the branch only when V is set. An untaken branch issues no dummy read and keeps the resulting fallthrough PC.
- `ac-target` For a taken branch, sign-extend the displacement byte, add it to the fallthrough PC modulo 65536, and dummy-read the fallthrough on its own available clock. Preserve A, X, Y, S and P throughout.
- `ac-page` For a taken branch that crosses a page, issue a second dummy read using the fallthrough high byte and target low byte. Preserve fallthrough PC through both dummy reads. A same-page taken branch issues only the fallthrough dummy read.
- `ac-delay` At the boundary after the final branch read, mark the extra IRQ and NMI delay only for a taken branch with no page crossing. Keep that marker while the successor fetch is held. Replace it when the new opcode is read from the map or sampled from the direct packet.
- `ac-hold` A BA hold produces neither a mapped CPU transfer nor a packed capture. A fetch hold retains the instruction PC. A branch dummy-read hold retains the already advanced fallthrough PC. A successor-fetch hold retains the selected successor PC. After a hold, perform each pending branch dummy read once and resume the selected fetch under FR-MOS6510-TIMING-001 ac-05.
- `ac-successor` When no interrupt is admitted, begin the successor opcode fetch on the next CPU clock at the fallthrough PC for an untaken branch or the target PC for a taken branch. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BVS-REL-001`.

## FR-MOS6510-OP-BCC-REL-001 MOS 6510 $90 BCC REL

**ID:** FR-MOS6510-OP-BCC-REL-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2394 and non-DTV BRANCH at 986; c64cpusc.c FETCH_OPCODE and mainc64cpu.c interrupt_check_nmi_delay/interrupt_check_irq_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch opcode and displacement on separate available clocks at PC and PC+1 modulo 65536. The closing fetch gates retain the instruction PC and registers. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-condition` Advance PC by two modulo 65536 once both fetches close. Take the branch only when C is clear. An untaken branch issues no dummy read and keeps the resulting fallthrough PC.
- `ac-target` For a taken branch, sign-extend the displacement byte, add it to the fallthrough PC modulo 65536, and dummy-read the fallthrough on its own available clock. Preserve A, X, Y, S and P throughout.
- `ac-page` For a taken branch that crosses a page, issue a second dummy read using the fallthrough high byte and target low byte. Preserve fallthrough PC through both dummy reads. A same-page taken branch issues only the fallthrough dummy read.
- `ac-delay` At the boundary after the final branch read, mark the extra IRQ and NMI delay only for a taken branch with no page crossing. Keep that marker while the successor fetch is held. Replace it when the new opcode is read from the map or sampled from the direct packet.
- `ac-hold` A BA hold produces neither a mapped CPU transfer nor a packed capture. A fetch hold retains the instruction PC. A branch dummy-read hold retains the already advanced fallthrough PC. A successor-fetch hold retains the selected successor PC. After a hold, perform each pending branch dummy read once and resume the selected fetch under FR-MOS6510-TIMING-001 ac-05.
- `ac-successor` When no interrupt is admitted, begin the successor opcode fetch on the next CPU clock at the fallthrough PC for an untaken branch or the target PC for a taken branch. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BCC-REL-001`.

## FR-MOS6510-OP-BCS-REL-001 MOS 6510 $B0 BCS REL

**ID:** FR-MOS6510-OP-BCS-REL-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2522 and non-DTV BRANCH at 986; c64cpusc.c FETCH_OPCODE and mainc64cpu.c interrupt_check_nmi_delay/interrupt_check_irq_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch opcode and displacement on separate available clocks at PC and PC+1 modulo 65536. The closing fetch gates retain the instruction PC and registers. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-condition` Advance PC by two modulo 65536 once both fetches close. Take the branch only when C is set. An untaken branch issues no dummy read and keeps the resulting fallthrough PC.
- `ac-target` For a taken branch, sign-extend the displacement byte, add it to the fallthrough PC modulo 65536, and dummy-read the fallthrough on its own available clock. Preserve A, X, Y, S and P throughout.
- `ac-page` For a taken branch that crosses a page, issue a second dummy read using the fallthrough high byte and target low byte. Preserve fallthrough PC through both dummy reads. A same-page taken branch issues only the fallthrough dummy read.
- `ac-delay` At the boundary after the final branch read, mark the extra IRQ and NMI delay only for a taken branch with no page crossing. Keep that marker while the successor fetch is held. Replace it when the new opcode is read from the map or sampled from the direct packet.
- `ac-hold` A BA hold produces neither a mapped CPU transfer nor a packed capture. A fetch hold retains the instruction PC. A branch dummy-read hold retains the already advanced fallthrough PC. A successor-fetch hold retains the selected successor PC. After a hold, perform each pending branch dummy read once and resume the selected fetch under FR-MOS6510-TIMING-001 ac-05.
- `ac-successor` When no interrupt is admitted, begin the successor opcode fetch on the next CPU clock at the fallthrough PC for an untaken branch or the target PC for a taken branch. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BCS-REL-001`.

## FR-MOS6510-OP-BNE-REL-001 MOS 6510 $D0 BNE REL

**ID:** FR-MOS6510-OP-BNE-REL-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2642 and non-DTV BRANCH at 986; c64cpusc.c FETCH_OPCODE and mainc64cpu.c interrupt_check_nmi_delay/interrupt_check_irq_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch opcode and displacement on separate available clocks at PC and PC+1 modulo 65536. The closing fetch gates retain the instruction PC and registers. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-condition` Advance PC by two modulo 65536 once both fetches close. Take the branch only when Z is clear. An untaken branch issues no dummy read and keeps the resulting fallthrough PC.
- `ac-target` For a taken branch, sign-extend the displacement byte, add it to the fallthrough PC modulo 65536, and dummy-read the fallthrough on its own available clock. Preserve A, X, Y, S and P throughout.
- `ac-page` For a taken branch that crosses a page, issue a second dummy read using the fallthrough high byte and target low byte. Preserve fallthrough PC through both dummy reads. A same-page taken branch issues only the fallthrough dummy read.
- `ac-delay` At the boundary after the final branch read, mark the extra IRQ and NMI delay only for a taken branch with no page crossing. Keep that marker while the successor fetch is held. Replace it when the new opcode is read from the map or sampled from the direct packet.
- `ac-hold` A BA hold produces neither a mapped CPU transfer nor a packed capture. A fetch hold retains the instruction PC. A branch dummy-read hold retains the already advanced fallthrough PC. A successor-fetch hold retains the selected successor PC. After a hold, perform each pending branch dummy read once and resume the selected fetch under FR-MOS6510-TIMING-001 ac-05.
- `ac-successor` When no interrupt is admitted, begin the successor opcode fetch on the next CPU clock at the fallthrough PC for an untaken branch or the target PC for a taken branch. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

- `ac-r9-badline-resumed-fetch` In the pinned PAL R9 program, with the original raster and CPU program, both MOS6569 and MOS8565 fetch $8119=$D0 at closing gate 3224. With display DMA enabled, 43 closing gates 3225 through 3267 hold the read with PC $8119 and no CPU transfer. Read $811A=$05 at 3268 with PC $8119, dummy-read $811B=$00 at 3269 with PC $811B, then fetch $8120=$EA at 3270 with PC $8120. With display DMA disabled, the same four accesses occupy gates 3224 through 3227 consecutively. Compare the pinned PHI2 BA, AEC and stolen indicators where captured. Source is `c64/c64cpusc.c FETCH_OPCODE` and `6510dtvcore.c BRANCH`.

Traceability includes `TR-CYCLE-001`, `TEST-MOS6510-OP-BNE-REL-001` and `TEST-CPU-001/ac-r9-wait-and-hold-reference`.

## FR-MOS6510-OP-BEQ-REL-001 MOS 6510 $F0 BEQ REL

**ID:** FR-MOS6510-OP-BEQ-REL-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2743 and non-DTV BRANCH at 986; c64cpusc.c FETCH_OPCODE and mainc64cpu.c interrupt_check_nmi_delay/interrupt_check_irq_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, fetch opcode and displacement on separate available clocks at PC and PC+1 modulo 65536. The closing fetch gates retain the instruction PC and registers. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-condition` Advance PC by two modulo 65536 once both fetches close. Take the branch only when Z is set. An untaken branch issues no dummy read and keeps the resulting fallthrough PC.
- `ac-target` For a taken branch, sign-extend the displacement byte, add it to the fallthrough PC modulo 65536, and dummy-read the fallthrough on its own available clock. Preserve A, X, Y, S and P throughout.
- `ac-page` For a taken branch that crosses a page, issue a second dummy read using the fallthrough high byte and target low byte. Preserve fallthrough PC through both dummy reads. A same-page taken branch issues only the fallthrough dummy read.
- `ac-delay` At the boundary after the final branch read, mark the extra IRQ and NMI delay only for a taken branch with no page crossing. Keep that marker while the successor fetch is held. Replace it when the new opcode is read from the map or sampled from the direct packet.
- `ac-hold` A BA hold produces neither a mapped CPU transfer nor a packed capture. A fetch hold retains the instruction PC. A branch dummy-read hold retains the already advanced fallthrough PC. A successor-fetch hold retains the selected successor PC. After a hold, perform each pending branch dummy read once and resume the selected fetch under FR-MOS6510-TIMING-001 ac-05.
- `ac-successor` When no interrupt is admitted, begin the successor opcode fetch on the next CPU clock at the fallthrough PC for an untaken branch or the target PC for a taken branch. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BEQ-REL-001`.

## FR-MOS6510-OP-BRK-IMP-001 MOS 6510 $00 BRK IMP

**ID:** FR-MOS6510-OP-BRK-IMP-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:1846, BRK at 1009 and DO_IRQBRK at 314; mainc64cpu.c interrupt_check_nmi_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and PC+1 modulo 65536 on separate available clocks. Preserve the input PC, S and status at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-frame` After the signature byte read, advance PC by two modulo 65536 and set B. Push return PCH, return PCL, and the old status with B and unused bits set, in that order on three separate clocks. Each write uses the current stack address in page one and decrements S modulo 256. Preserve the old I in the pushed byte.
- `ac-vector` After the status write and before checking bus ownership for the vector read, choose $FFFE by default or $FFFA if NMI is pending and its source-clock stamp is at least two clocks old. Acknowledge that NMI once only if it hijacks the vector. Set live I, then read the selected vector low and high on separate clocks. Do not reselect on a held vector read.
- `ac-hold` Keep opcode, signature, vector and handler reads pending across holds without a transfer. Complete all three writes even when either kind of hold is requested. Retain the prepared PC and I while the vector or handler read is held.
- `ac-successor` After the high vector byte closes, set PC from the selected vector and issue the first handler opcode read at that PC. Preserve A, X, Y and the other status bits.
- `ac-interrupt-admission` At the first handler boundary after BRK, defer any NMI that did not hijack. Retain its pending state so normal eligibility can be evaluated after the next instruction.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-BRK-IMP-001`.

## FR-MOS6510-OP-CLI-IMP-001 MOS 6510 $58 CLI IMP

**ID:** FR-MOS6510-OP-CLI-IMP-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2206, CLI at 1056; c64cpusc.c FETCH_OPCODE and mainc64cpu.c maincpu_steal_cycles and interrupt_check_irq_delay.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and PC+1 modulo 65536 on separate available clocks. Preserve the input PC, S and status at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-marker` Clear I after the second read. Set the boundary IRQ-enable marker only if I was set and no hold occurred between opcode and second read. A hold in that window sets a signal that CLI consumes to suppress the normal enable marker.
- `ac-hold` Retain both fetches when held. A subsequent fetch hold may set the raw last-opcode CLI marker after boundary sampling, but must not alter the boundary decision already made. The successful successor opcode fetch installs new opcode information.
- `ac-successor` After the second read, advance PC by one modulo 65536 before dispatching any eligible interrupt or starting the successor opcode fetch. Change only I in live status and preserve A, X, Y and S. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-interrupt-admission` If an IRQ otherwise qualifies at the CLI boundary with the IRQ-enable marker set, retain the pending IRQ and execute the next instruction. If the marker is clear, use normal IRQ eligibility with the new I. Preserve normal NMI priority.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-CLI-IMP-001`.

## FR-MOS6510-OP-SEI-IMP-001 MOS 6510 $78 SEI IMP

**ID:** FR-MOS6510-OP-SEI-IMP-001

Match pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:2310, SEI at 1574; DO_INTERRUPT at 354 and mainc64cpu.c maincpu_steal_cycles.

### Acceptance criteria

- `ac-fetch` In the mapped VICE path, read the opcode and PC+1 modulo 65536 on separate available clocks. Preserve the input PC, S and status at both closing fetch gates. In the stock translated x86-64 path, latch the opcode and operand packet from the current direct bank at the granted opcode clock. Close 2 granted fetch clocks in total using the packet and preserve the closing CPU state described above. A BA hold adds no mapped read and does not replace the captured packet. Follow FR-MOS6510-TIMING-001 ac-05.
- `ac-marker` Set I after the second read. Set the last-opcode IRQ-disable marker only when I was previously clear. Retain it until successful fetch replaces the opcode information.
- `ac-hold` Retain both fetches when held. When the last fetched opcode is SEI, omit the stolen-cycle IRQ delay correction but retain the equivalent NMI correction. Neither rule suppresses delay counting on an actual CPU access clock.
- `ac-successor` After the second read, advance PC by one modulo 65536 before dispatching any eligible interrupt or starting the successor opcode fetch. Change only I in live status and preserve A, X, Y and S. On the first granted clock, issue the mapped opcode read or capture the direct packet under FR-MOS6510-TIMING-001 ac-05.
- `ac-interrupt-admission` At the boundary where SEI changed I from clear to set, an otherwise eligible IRQ can still dispatch. If I was already set, this exception does not apply. Preserve normal NMI priority.

Traceability includes `TR-CYCLE-001` and `TEST-MOS6510-OP-SEI-IMP-001`.
