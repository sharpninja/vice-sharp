# MOS 6510 opcode unit-test requirements

Source pin `cc67418cba58e71d8e70fd353e9de47199ad2075`.

## TEST-MOS6510-OP-JMP-ABS-001 MOS 6510 $4C JMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-JMP-ABS-001

Independently validate the source-derived cases for FR-MOS6510-OP-JMP-ABS-001, then bind the same clock, transfer and register assertions to the staged CPU in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs. Use the case rows for $4C in Jump_source_assertions_reject_wrong_mocks and Jump_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` In Jump_source_assertions_reject_wrong_mocks, accept the independent source fixture for $4C and reject each deliberate clock, transfer or register perturbation. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JumpCompletion_source_assertions_reject_wrong_mocks for this byte. Verify the exact pointer bytes, target and fetch mode under the held and granted cases.
- `ac-bound-source-cases` In Jump_clocked_sequences_match_source, match the pinned source clock, access kind, address, data and register assertions for $4C using the real CPU and an independent bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind JumpCompletion_clocked_sequences_match_source for this byte. Match the physical pointer accesses where applicable and the first granted mapped or packed target fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JMP-ABS-001`.

## TEST-MOS6510-OP-JMP-IND-001 MOS 6510 $6C JMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-JMP-IND-001

Independently validate the source-derived cases for FR-MOS6510-OP-JMP-IND-001, then bind the same clock, transfer and register assertions to the staged CPU in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs. Use the case rows for $6C in Jump_source_assertions_reject_wrong_mocks and Jump_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` In Jump_source_assertions_reject_wrong_mocks, accept the independent source fixture for $6C and reject each deliberate clock, transfer or register perturbation. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run SuccessorFetch_source_assertions_reject_wrong_mocks with jump in C64AddressingCycleContractTests.SuccessorFetch.cs to reject a premature, missing, wrong-path or wrong-address successor fetch. Run JumpCompletion_source_assertions_reject_wrong_mocks for this byte. Verify the exact pointer bytes, target and fetch mode under the held and granted cases.
- `ac-bound-source-cases` In Jump_clocked_sequences_match_source, match the pinned source clock, access kind, address, data and register assertions for $6C using the real CPU and an independent bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind SuccessorFetch_clocked_sequences_match_source with jump to verify the committed CPU state, BA hold, and granted mapped read or direct capture at the selected successor. Bind JumpCompletion_clocked_sequences_match_source for this byte. Match the physical pointer accesses where applicable and the first granted mapped or packed target fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JMP-IND-001`.

## TEST-MOS6510-OP-DEY-IMP-001 MOS 6510 $88 DEY source-leaf unit tests

**ID:** TEST-MOS6510-OP-DEY-IMP-001

Independently validate the source-derived cases for FR-MOS6510-OP-DEY-IMP-001, then bind the same clock, transfer and register assertions to the staged CPU in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs. Use the case rows for $88 in Index_source_assertions_reject_wrong_mocks and Index_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` In Index_source_assertions_reject_wrong_mocks, accept the independent source fixture for $88 and reject each deliberate clock, transfer or register perturbation. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run SuccessorFetch_source_assertions_reject_wrong_mocks with implied, wrap in C64AddressingCycleContractTests.SuccessorFetch.cs to reject a premature, missing, wrong-path or wrong-address successor fetch. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Index_clocked_sequences_match_source, match the pinned source clock, access kind, address, data and register assertions for $88 using the real CPU and an independent bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind SuccessorFetch_clocked_sequences_match_source with implied, wrap to verify the committed CPU state, BA hold, and granted mapped read or direct capture at the selected successor. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DEY-IMP-001`.

## TEST-MOS6510-OP-INY-IMP-001 MOS 6510 $C8 INY source-leaf unit tests

**ID:** TEST-MOS6510-OP-INY-IMP-001

Independently validate the source-derived cases for FR-MOS6510-OP-INY-IMP-001, then bind the same clock, transfer and register assertions to the staged CPU in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs. Use the case rows for $C8 in Index_source_assertions_reject_wrong_mocks and Index_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` In Index_source_assertions_reject_wrong_mocks, accept the independent source fixture for $C8 and reject each deliberate clock, transfer or register perturbation. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Index_clocked_sequences_match_source, match the pinned source clock, access kind, address, data and register assertions for $C8 using the real CPU and an independent bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-INY-IMP-001`.

## TEST-MOS6510-OP-DEX-IMP-001 MOS 6510 $CA DEX source-leaf unit tests

**ID:** TEST-MOS6510-OP-DEX-IMP-001

Independently validate the source-derived cases for FR-MOS6510-OP-DEX-IMP-001, then bind the same clock, transfer and register assertions to the staged CPU in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs. Use the case rows for $CA in Index_source_assertions_reject_wrong_mocks and Index_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` In Index_source_assertions_reject_wrong_mocks, accept the independent source fixture for $CA and reject each deliberate clock, transfer or register perturbation. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Index_clocked_sequences_match_source, match the pinned source clock, access kind, address, data and register assertions for $CA using the real CPU and an independent bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DEX-IMP-001`.

## TEST-MOS6510-OP-INX-IMP-001 MOS 6510 $E8 INX source-leaf unit tests

**ID:** TEST-MOS6510-OP-INX-IMP-001

Independently validate the source-derived cases for FR-MOS6510-OP-INX-IMP-001, then bind the same clock, transfer and register assertions to the staged CPU in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs. Use the case rows for $E8 in Index_source_assertions_reject_wrong_mocks and Index_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` In Index_source_assertions_reject_wrong_mocks, accept the independent source fixture for $E8 and reject each deliberate clock, transfer or register perturbation. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Index_clocked_sequences_match_source, match the pinned source clock, access kind, address, data and register assertions for $E8 using the real CPU and an independent bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-INX-IMP-001`.

## TEST-MOS6510-OP-ORA-INDX-001 MOS 6510 $01 ORA source-leaf unit tests

**ID:** TEST-MOS6510-OP-ORA-INDX-001

Prove the ordered CPU observations for FR-MOS6510-OP-ORA-INDX-001 using the $01 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $01 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $01 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ORA-INDX-001`.

## TEST-MOS6510-OP-ORA-ZP-001 MOS 6510 $05 ORA source-leaf unit tests

**ID:** TEST-MOS6510-OP-ORA-ZP-001

Prove the ordered CPU observations for FR-MOS6510-OP-ORA-ZP-001 using the $05 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $05 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $05 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ORA-ZP-001`.

## TEST-MOS6510-OP-ORA-IMM-001 MOS 6510 $09 ORA source-leaf unit tests

**ID:** TEST-MOS6510-OP-ORA-IMM-001

Prove the ordered CPU observations for FR-MOS6510-OP-ORA-IMM-001 using the $09 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $09 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $09 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ORA-IMM-001`.

## TEST-MOS6510-OP-ORA-ABS-001 MOS 6510 $0D ORA source-leaf unit tests

**ID:** TEST-MOS6510-OP-ORA-ABS-001

Prove the ordered CPU observations for FR-MOS6510-OP-ORA-ABS-001 using the $0D rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $0D and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $0D through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ORA-ABS-001`.

## TEST-MOS6510-OP-ORA-INDY-001 MOS 6510 $11 ORA source-leaf unit tests

**ID:** TEST-MOS6510-OP-ORA-INDY-001

Prove the ordered CPU observations for FR-MOS6510-OP-ORA-INDY-001 using the $11 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $11 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $11 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ORA-INDY-001`.

## TEST-MOS6510-OP-ORA-ZPX-001 MOS 6510 $15 ORA source-leaf unit tests

**ID:** TEST-MOS6510-OP-ORA-ZPX-001

Prove the ordered CPU observations for FR-MOS6510-OP-ORA-ZPX-001 using the $15 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $15 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $15 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ORA-ZPX-001`.

## TEST-MOS6510-OP-ORA-ABSY-001 MOS 6510 $19 ORA source-leaf unit tests

**ID:** TEST-MOS6510-OP-ORA-ABSY-001

Prove the ordered CPU observations for FR-MOS6510-OP-ORA-ABSY-001 using the $19 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $19 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $19 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ORA-ABSY-001`.

## TEST-MOS6510-OP-ORA-ABSX-001 MOS 6510 $1D ORA source-leaf unit tests

**ID:** TEST-MOS6510-OP-ORA-ABSX-001

Prove the ordered CPU observations for FR-MOS6510-OP-ORA-ABSX-001 using the $1D rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $1D and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $1D through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ORA-ABSX-001`.

## TEST-MOS6510-OP-AND-INDX-001 MOS 6510 $21 AND source-leaf unit tests

**ID:** TEST-MOS6510-OP-AND-INDX-001

Prove the ordered CPU observations for FR-MOS6510-OP-AND-INDX-001 using the $21 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $21 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $21 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-AND-INDX-001`.

## TEST-MOS6510-OP-AND-ZP-001 MOS 6510 $25 AND source-leaf unit tests

**ID:** TEST-MOS6510-OP-AND-ZP-001

Prove the ordered CPU observations for FR-MOS6510-OP-AND-ZP-001 using the $25 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $25 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $25 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-AND-ZP-001`.

## TEST-MOS6510-OP-AND-IMM-001 MOS 6510 $29 AND source-leaf unit tests

**ID:** TEST-MOS6510-OP-AND-IMM-001

Prove the ordered CPU observations for FR-MOS6510-OP-AND-IMM-001 using the $29 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $29 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $29 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-AND-IMM-001`.

## TEST-MOS6510-OP-AND-ABS-001 MOS 6510 $2D AND source-leaf unit tests

**ID:** TEST-MOS6510-OP-AND-ABS-001

Prove the ordered CPU observations for FR-MOS6510-OP-AND-ABS-001 using the $2D rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $2D and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $2D through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-AND-ABS-001`.

## TEST-MOS6510-OP-AND-INDY-001 MOS 6510 $31 AND source-leaf unit tests

**ID:** TEST-MOS6510-OP-AND-INDY-001

Prove the ordered CPU observations for FR-MOS6510-OP-AND-INDY-001 using the $31 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $31 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $31 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-AND-INDY-001`.

## TEST-MOS6510-OP-AND-ZPX-001 MOS 6510 $35 AND source-leaf unit tests

**ID:** TEST-MOS6510-OP-AND-ZPX-001

Prove the ordered CPU observations for FR-MOS6510-OP-AND-ZPX-001 using the $35 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $35 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $35 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-AND-ZPX-001`.

## TEST-MOS6510-OP-AND-ABSY-001 MOS 6510 $39 AND source-leaf unit tests

**ID:** TEST-MOS6510-OP-AND-ABSY-001

Prove the ordered CPU observations for FR-MOS6510-OP-AND-ABSY-001 using the $39 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $39 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $39 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-AND-ABSY-001`.

## TEST-MOS6510-OP-AND-ABSX-001 MOS 6510 $3D AND source-leaf unit tests

**ID:** TEST-MOS6510-OP-AND-ABSX-001

Prove the ordered CPU observations for FR-MOS6510-OP-AND-ABSX-001 using the $3D rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $3D and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $3D through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-AND-ABSX-001`.

## TEST-MOS6510-OP-EOR-INDX-001 MOS 6510 $41 EOR source-leaf unit tests

**ID:** TEST-MOS6510-OP-EOR-INDX-001

Prove the ordered CPU observations for FR-MOS6510-OP-EOR-INDX-001 using the $41 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $41 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $41 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-EOR-INDX-001`.

## TEST-MOS6510-OP-EOR-ZP-001 MOS 6510 $45 EOR source-leaf unit tests

**ID:** TEST-MOS6510-OP-EOR-ZP-001

Prove the ordered CPU observations for FR-MOS6510-OP-EOR-ZP-001 using the $45 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $45 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $45 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-EOR-ZP-001`.

## TEST-MOS6510-OP-EOR-IMM-001 MOS 6510 $49 EOR source-leaf unit tests

**ID:** TEST-MOS6510-OP-EOR-IMM-001

Prove the ordered CPU observations for FR-MOS6510-OP-EOR-IMM-001 using the $49 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $49 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $49 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-EOR-IMM-001`.

## TEST-MOS6510-OP-EOR-ABS-001 MOS 6510 $4D EOR source-leaf unit tests

**ID:** TEST-MOS6510-OP-EOR-ABS-001

Prove the ordered CPU observations for FR-MOS6510-OP-EOR-ABS-001 using the $4D rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $4D and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $4D through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-EOR-ABS-001`.

## TEST-MOS6510-OP-EOR-INDY-001 MOS 6510 $51 EOR source-leaf unit tests

**ID:** TEST-MOS6510-OP-EOR-INDY-001

Prove the ordered CPU observations for FR-MOS6510-OP-EOR-INDY-001 using the $51 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $51 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $51 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-EOR-INDY-001`.

## TEST-MOS6510-OP-EOR-ZPX-001 MOS 6510 $55 EOR source-leaf unit tests

**ID:** TEST-MOS6510-OP-EOR-ZPX-001

Prove the ordered CPU observations for FR-MOS6510-OP-EOR-ZPX-001 using the $55 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $55 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $55 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-EOR-ZPX-001`.

## TEST-MOS6510-OP-EOR-ABSY-001 MOS 6510 $59 EOR source-leaf unit tests

**ID:** TEST-MOS6510-OP-EOR-ABSY-001

Prove the ordered CPU observations for FR-MOS6510-OP-EOR-ABSY-001 using the $59 rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $59 and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $59 through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-EOR-ABSY-001`.

## TEST-MOS6510-OP-EOR-ABSX-001 MOS 6510 $5D EOR source-leaf unit tests

**ID:** TEST-MOS6510-OP-EOR-ABSX-001

Prove the ordered CPU observations for FR-MOS6510-OP-EOR-ABSX-001 using the $5D rows in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Logic.cs.

### Acceptance criteria

- `ac-mock-controls` In Logic_source_assertions_reject_wrong_mocks, accept the independent source fixture for $5D and reject missing gates and deliberate changes to clock, direction, address, data, A, P or PC. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Logic_clocked_sequences_match_source, match the fixture for $5D through the real CPU and independent bus tap, including the applicable wrap and same-page or crossing paths. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-EOR-ABSX-001`.

## TEST-MOS6510-OP-NOP-ZP04-001 MOS 6510 $04 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ZP04-001

Drive the source-defined FR-MOS6510-OP-NOP-ZP04-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $04 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $04 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ZP04-001`.

## TEST-MOS6510-OP-NOP-ABS-001 MOS 6510 $0C NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ABS-001

Drive the source-defined FR-MOS6510-OP-NOP-ABS-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $0C and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $0C from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ABS-001`.

## TEST-MOS6510-OP-NOP-ZPX14-001 MOS 6510 $14 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ZPX14-001

Drive the source-defined FR-MOS6510-OP-NOP-ZPX14-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $14 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $14 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ZPX14-001`.

## TEST-MOS6510-OP-NOP-IMP1A-001 MOS 6510 $1A NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMP1A-001

Drive the source-defined FR-MOS6510-OP-NOP-IMP1A-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $1A and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $1A from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMP1A-001`.

## TEST-MOS6510-OP-NOP-ABSX1C-001 MOS 6510 $1C NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ABSX1C-001

Drive the source-defined FR-MOS6510-OP-NOP-ABSX1C-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $1C and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $1C from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ABSX1C-001`.

## TEST-MOS6510-OP-NOP-ZPX34-001 MOS 6510 $34 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ZPX34-001

Drive the source-defined FR-MOS6510-OP-NOP-ZPX34-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $34 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $34 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ZPX34-001`.

## TEST-MOS6510-OP-NOP-IMP3A-001 MOS 6510 $3A NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMP3A-001

Drive the source-defined FR-MOS6510-OP-NOP-IMP3A-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $3A and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $3A from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMP3A-001`.

## TEST-MOS6510-OP-NOP-ABSX3C-001 MOS 6510 $3C NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ABSX3C-001

Drive the source-defined FR-MOS6510-OP-NOP-ABSX3C-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $3C and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $3C from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ABSX3C-001`.

## TEST-MOS6510-OP-NOP-ZP44-001 MOS 6510 $44 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ZP44-001

Drive the source-defined FR-MOS6510-OP-NOP-ZP44-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $44 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $44 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ZP44-001`.

## TEST-MOS6510-OP-NOP-ZPX54-001 MOS 6510 $54 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ZPX54-001

Drive the source-defined FR-MOS6510-OP-NOP-ZPX54-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $54 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $54 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ZPX54-001`.

## TEST-MOS6510-OP-NOP-IMP5A-001 MOS 6510 $5A NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMP5A-001

Drive the source-defined FR-MOS6510-OP-NOP-IMP5A-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $5A and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $5A from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMP5A-001`.

## TEST-MOS6510-OP-NOP-ABSX5C-001 MOS 6510 $5C NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ABSX5C-001

Drive the source-defined FR-MOS6510-OP-NOP-ABSX5C-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $5C and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $5C from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ABSX5C-001`.

## TEST-MOS6510-OP-NOP-ZP64-001 MOS 6510 $64 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ZP64-001

Drive the source-defined FR-MOS6510-OP-NOP-ZP64-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $64 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $64 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ZP64-001`.

## TEST-MOS6510-OP-NOP-ZPX74-001 MOS 6510 $74 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ZPX74-001

Drive the source-defined FR-MOS6510-OP-NOP-ZPX74-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $74 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $74 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ZPX74-001`.

## TEST-MOS6510-OP-NOP-IMP7A-001 MOS 6510 $7A NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMP7A-001

Drive the source-defined FR-MOS6510-OP-NOP-IMP7A-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $7A and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $7A from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMP7A-001`.

## TEST-MOS6510-OP-NOP-ABSX7C-001 MOS 6510 $7C NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ABSX7C-001

Drive the source-defined FR-MOS6510-OP-NOP-ABSX7C-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $7C and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $7C from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ABSX7C-001`.

## TEST-MOS6510-OP-NOP-IMM80-001 MOS 6510 $80 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMM80-001

Drive the source-defined FR-MOS6510-OP-NOP-IMM80-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $80 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $80 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMM80-001`.

## TEST-MOS6510-OP-NOP-IMM82-001 MOS 6510 $82 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMM82-001

Drive the source-defined FR-MOS6510-OP-NOP-IMM82-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $82 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $82 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMM82-001`.

## TEST-MOS6510-OP-NOP-IMM89-001 MOS 6510 $89 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMM89-001

Drive the source-defined FR-MOS6510-OP-NOP-IMM89-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $89 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $89 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMM89-001`.

## TEST-MOS6510-OP-TXA-IMP-001 MOS 6510 $8A TXA source-leaf unit tests

**ID:** TEST-MOS6510-OP-TXA-IMP-001

Drive the source-defined FR-MOS6510-OP-TXA-IMP-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Transfers.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Transfer_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $8A and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Transfer_clocked_sequences_match_source, match the applicable closing gates for $8A from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-TXA-IMP-001`.

## TEST-MOS6510-OP-TYA-IMP-001 MOS 6510 $98 TYA source-leaf unit tests

**ID:** TEST-MOS6510-OP-TYA-IMP-001

Drive the source-defined FR-MOS6510-OP-TYA-IMP-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Transfers.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Transfer_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $98 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Transfer_clocked_sequences_match_source, match the applicable closing gates for $98 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-TYA-IMP-001`.

## TEST-MOS6510-OP-TXS-IMP-001 MOS 6510 $9A TXS source-leaf unit tests

**ID:** TEST-MOS6510-OP-TXS-IMP-001

Drive the source-defined FR-MOS6510-OP-TXS-IMP-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Transfers.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Transfer_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $9A and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Transfer_clocked_sequences_match_source, match the applicable closing gates for $9A from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-TXS-IMP-001`.

## TEST-MOS6510-OP-TAY-IMP-001 MOS 6510 $A8 TAY source-leaf unit tests

**ID:** TEST-MOS6510-OP-TAY-IMP-001

Drive the source-defined FR-MOS6510-OP-TAY-IMP-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Transfers.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Transfer_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $A8 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Transfer_clocked_sequences_match_source, match the applicable closing gates for $A8 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-TAY-IMP-001`.

## TEST-MOS6510-OP-TAX-IMP-001 MOS 6510 $AA TAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-TAX-IMP-001

Drive the source-defined FR-MOS6510-OP-TAX-IMP-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Transfers.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Transfer_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $AA and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Transfer_clocked_sequences_match_source, match the applicable closing gates for $AA from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-TAX-IMP-001`.

## TEST-MOS6510-OP-TSX-IMP-001 MOS 6510 $BA TSX source-leaf unit tests

**ID:** TEST-MOS6510-OP-TSX-IMP-001

Drive the source-defined FR-MOS6510-OP-TSX-IMP-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Transfers.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Transfer_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $BA and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Transfer_clocked_sequences_match_source, match the applicable closing gates for $BA from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-TSX-IMP-001`.

## TEST-MOS6510-OP-NOP-IMMC2-001 MOS 6510 $C2 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMMC2-001

Drive the source-defined FR-MOS6510-OP-NOP-IMMC2-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $C2 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $C2 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMMC2-001`.

## TEST-MOS6510-OP-NOP-ZPXD4-001 MOS 6510 $D4 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ZPXD4-001

Drive the source-defined FR-MOS6510-OP-NOP-ZPXD4-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $D4 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $D4 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ZPXD4-001`.

## TEST-MOS6510-OP-NOP-IMPDA-001 MOS 6510 $DA NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMPDA-001

Drive the source-defined FR-MOS6510-OP-NOP-IMPDA-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $DA and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $DA from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMPDA-001`.

## TEST-MOS6510-OP-NOP-ABSXDC-001 MOS 6510 $DC NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ABSXDC-001

Drive the source-defined FR-MOS6510-OP-NOP-ABSXDC-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $DC and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $DC from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ABSXDC-001`.

## TEST-MOS6510-OP-NOP-IMME2-001 MOS 6510 $E2 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMME2-001

Drive the source-defined FR-MOS6510-OP-NOP-IMME2-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $E2 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $E2 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMME2-001`.

## TEST-MOS6510-OP-NOP-IMPEA-001 MOS 6510 $EA NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMPEA-001

Drive the source-defined FR-MOS6510-OP-NOP-IMPEA-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $EA and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $EA from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMPEA-001`.

## TEST-MOS6510-OP-NOP-ZPXF4-001 MOS 6510 $F4 NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ZPXF4-001

Drive the source-defined FR-MOS6510-OP-NOP-ZPXF4-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $F4 and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $F4 from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ZPXF4-001`.

## TEST-MOS6510-OP-NOP-IMPFA-001 MOS 6510 $FA NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-IMPFA-001

Drive the source-defined FR-MOS6510-OP-NOP-IMPFA-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $FA and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $FA from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-IMPFA-001`.

## TEST-MOS6510-OP-NOP-ABSXFC-001 MOS 6510 $FC NOP source-leaf unit tests

**ID:** TEST-MOS6510-OP-NOP-ABSXFC-001

Drive the source-defined FR-MOS6510-OP-NOP-ABSXFC-001 cases in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.SourcePaths.cs against mock and CPU providers.

### Acceptance criteria

- `ac-mock-controls` In Noop_source_assertions_reject_wrong_mocks, accept the expected ordered rows for $FC and reject the deliberate changes in the clocked register and access observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Noop_clocked_sequences_match_source, match the applicable closing gates for $FC from opcode fetch to successor with an independent physical bus tap. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-NOP-ABSXFC-001`.

## TEST-MOS6510-OP-LDY-IMM-001 MOS 6510 $A0 LDY source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDY-IMM-001

Apply the independent source expectations for FR-MOS6510-OP-LDY-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $A0 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $A0 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDY-IMM-001`.

## TEST-MOS6510-OP-LDA-INDX-001 MOS 6510 $A1 LDA source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDA-INDX-001

Apply the independent source expectations for FR-MOS6510-OP-LDA-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $A1 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $A1 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDA-INDX-001`.

## TEST-MOS6510-OP-LDY-ZP-001 MOS 6510 $A4 LDY source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDY-ZP-001

Apply the independent source expectations for FR-MOS6510-OP-LDY-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $A4 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $A4 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDY-ZP-001`.

## TEST-MOS6510-OP-LDA-ZP-001 MOS 6510 $A5 LDA source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDA-ZP-001

Apply the independent source expectations for FR-MOS6510-OP-LDA-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $A5 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $A5 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDA-ZP-001`.

## TEST-MOS6510-OP-LDX-ZP-001 MOS 6510 $A6 LDX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDX-ZP-001

Apply the independent source expectations for FR-MOS6510-OP-LDX-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $A6 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $A6 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDX-ZP-001`.

## TEST-MOS6510-OP-LDA-INDY-001 MOS 6510 $B1 LDA source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDA-INDY-001

Apply the independent source expectations for FR-MOS6510-OP-LDA-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $B1 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $B1 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDA-INDY-001`.

## TEST-MOS6510-OP-LDY-ZPX-001 MOS 6510 $B4 LDY source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDY-ZPX-001

Apply the independent source expectations for FR-MOS6510-OP-LDY-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $B4 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $B4 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDY-ZPX-001`.

## TEST-MOS6510-OP-LDA-ZPX-001 MOS 6510 $B5 LDA source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDA-ZPX-001

Apply the independent source expectations for FR-MOS6510-OP-LDA-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $B5 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $B5 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDA-ZPX-001`.

## TEST-MOS6510-OP-LDX-ZPY-001 MOS 6510 $B6 LDX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDX-ZPY-001

Apply the independent source expectations for FR-MOS6510-OP-LDX-ZPY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $B6 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $B6 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDX-ZPY-001`.

## TEST-MOS6510-OP-CPY-IMM-001 MOS 6510 $C0 CPY source-leaf unit tests

**ID:** TEST-MOS6510-OP-CPY-IMM-001

Apply the independent source expectations for FR-MOS6510-OP-CPY-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $C0 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $C0 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CPY-IMM-001`.

## TEST-MOS6510-OP-CMP-INDX-001 MOS 6510 $C1 CMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-CMP-INDX-001

Apply the independent source expectations for FR-MOS6510-OP-CMP-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $C1 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $C1 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CMP-INDX-001`.

## TEST-MOS6510-OP-CPY-ZP-001 MOS 6510 $C4 CPY source-leaf unit tests

**ID:** TEST-MOS6510-OP-CPY-ZP-001

Apply the independent source expectations for FR-MOS6510-OP-CPY-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $C4 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $C4 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CPY-ZP-001`.

## TEST-MOS6510-OP-CMP-ZP-001 MOS 6510 $C5 CMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-CMP-ZP-001

Apply the independent source expectations for FR-MOS6510-OP-CMP-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $C5 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $C5 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CMP-ZP-001`.

## TEST-MOS6510-OP-CMP-IMM-001 MOS 6510 $C9 CMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-CMP-IMM-001

Apply the independent source expectations for FR-MOS6510-OP-CMP-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $C9 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $C9 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CMP-IMM-001`.

## TEST-MOS6510-OP-CMP-INDY-001 MOS 6510 $D1 CMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-CMP-INDY-001

Apply the independent source expectations for FR-MOS6510-OP-CMP-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $D1 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $D1 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CMP-INDY-001`.

## TEST-MOS6510-OP-CMP-ZPX-001 MOS 6510 $D5 CMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-CMP-ZPX-001

Apply the independent source expectations for FR-MOS6510-OP-CMP-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $D5 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $D5 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CMP-ZPX-001`.

## TEST-MOS6510-OP-CPX-IMM-001 MOS 6510 $E0 CPX source-leaf unit tests

**ID:** TEST-MOS6510-OP-CPX-IMM-001

Apply the independent source expectations for FR-MOS6510-OP-CPX-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $E0 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $E0 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CPX-IMM-001`.

## TEST-MOS6510-OP-CPX-ZP-001 MOS 6510 $E4 CPX source-leaf unit tests

**ID:** TEST-MOS6510-OP-CPX-ZP-001

Apply the independent source expectations for FR-MOS6510-OP-CPX-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $E4 mock path to match and reject missing or altered transfers and early or late register observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the $E4 CPU-bound path to match the pinned gates, access kind, address, data and register behavior through the successor fetch. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CPX-ZP-001`.

## TEST-MOS6510-OP-STA-INDX-001 MOS 6510 $81 STA source-leaf unit tests

**ID:** TEST-MOS6510-OP-STA-INDX-001

Check the CPU store path for FR-MOS6510-OP-STA-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $81 source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $81 typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STA-INDX-001`.

## TEST-MOS6510-OP-STY-ZP-001 MOS 6510 $84 STY source-leaf unit tests

**ID:** TEST-MOS6510-OP-STY-ZP-001

Check the CPU store path for FR-MOS6510-OP-STY-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $84 source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $84 typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STY-ZP-001`.

## TEST-MOS6510-OP-STA-ZP-001 MOS 6510 $85 STA source-leaf unit tests

**ID:** TEST-MOS6510-OP-STA-ZP-001

Check the CPU store path for FR-MOS6510-OP-STA-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $85 source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $85 typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STA-ZP-001`.

## TEST-MOS6510-OP-STX-ZP-001 MOS 6510 $86 STX source-leaf unit tests

**ID:** TEST-MOS6510-OP-STX-ZP-001

Check the CPU store path for FR-MOS6510-OP-STX-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $86 source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $86 typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STX-ZP-001`.

## TEST-MOS6510-OP-STY-ABS-001 MOS 6510 $8C STY source-leaf unit tests

**ID:** TEST-MOS6510-OP-STY-ABS-001

Check the CPU store path for FR-MOS6510-OP-STY-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $8C source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $8C typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STY-ABS-001`.

## TEST-MOS6510-OP-STA-ABS-001 MOS 6510 $8D STA source-leaf unit tests

**ID:** TEST-MOS6510-OP-STA-ABS-001

Check the CPU store path for FR-MOS6510-OP-STA-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $8D source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run SuccessorFetch_source_assertions_reject_wrong_mocks with store in C64AddressingCycleContractTests.SuccessorFetch.cs to reject a premature, missing, wrong-path or wrong-address successor fetch. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $8D typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind SuccessorFetch_clocked_sequences_match_source with store to verify the committed CPU state, BA hold, and granted mapped read or direct capture at the selected successor. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STA-ABS-001`.

## TEST-MOS6510-OP-STX-ABS-001 MOS 6510 $8E STX source-leaf unit tests

**ID:** TEST-MOS6510-OP-STX-ABS-001

Check the CPU store path for FR-MOS6510-OP-STX-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $8E source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $8E typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STX-ABS-001`.

## TEST-MOS6510-OP-STA-INDY-001 MOS 6510 $91 STA source-leaf unit tests

**ID:** TEST-MOS6510-OP-STA-INDY-001

Check the CPU store path for FR-MOS6510-OP-STA-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $91 source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $91 typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STA-INDY-001`.

## TEST-MOS6510-OP-STY-ZPX-001 MOS 6510 $94 STY source-leaf unit tests

**ID:** TEST-MOS6510-OP-STY-ZPX-001

Check the CPU store path for FR-MOS6510-OP-STY-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $94 source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $94 typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STY-ZPX-001`.

## TEST-MOS6510-OP-STA-ZPX-001 MOS 6510 $95 STA source-leaf unit tests

**ID:** TEST-MOS6510-OP-STA-ZPX-001

Check the CPU store path for FR-MOS6510-OP-STA-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $95 source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $95 typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STA-ZPX-001`.

## TEST-MOS6510-OP-STX-ZPY-001 MOS 6510 $96 STX source-leaf unit tests

**ID:** TEST-MOS6510-OP-STX-ZPY-001

Check the CPU store path for FR-MOS6510-OP-STX-ZPY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $96 source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $96 typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STX-ZPY-001`.

## TEST-MOS6510-OP-STA-ABSY-001 MOS 6510 $99 STA source-leaf unit tests

**ID:** TEST-MOS6510-OP-STA-ABSY-001

Check the CPU store path for FR-MOS6510-OP-STA-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $99 source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $99 typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STA-ABSY-001`.

## TEST-MOS6510-OP-STA-ABSX-001 MOS 6510 $9D STA source-leaf unit tests

**ID:** TEST-MOS6510-OP-STA-ABSX-001

Check the CPU store path for FR-MOS6510-OP-STA-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs. The unit bus exercises CPU address and data behavior and does not emulate expansion-device side effects.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, require the $9D source fixture to match the scripted bus and reject missing or altered accesses and wrong state timing. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, require the $9D typed bus, physical bus, write data, closing state and per-transfer steal eligibility to match the source. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-STA-ABSX-001`.

## TEST-MOS6510-OP-ADC-INDX-001 MOS 6510 $61 ADC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ADC-INDX-001

Check the FR-MOS6510-OP-ADC-INDX-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $61's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $61 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ADC-INDX-001`.

## TEST-MOS6510-OP-ADC-ZP-001 MOS 6510 $65 ADC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ADC-ZP-001

Check the FR-MOS6510-OP-ADC-ZP-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $65's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $65 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ADC-ZP-001`.

## TEST-MOS6510-OP-ADC-IMM-001 MOS 6510 $69 ADC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ADC-IMM-001

Check the FR-MOS6510-OP-ADC-IMM-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $69's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $69 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ADC-IMM-001`.

## TEST-MOS6510-OP-ADC-ABS-001 MOS 6510 $6D ADC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ADC-ABS-001

Check the FR-MOS6510-OP-ADC-ABS-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $6D's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $6D address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ADC-ABS-001`.

## TEST-MOS6510-OP-ADC-INDY-001 MOS 6510 $71 ADC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ADC-INDY-001

Check the FR-MOS6510-OP-ADC-INDY-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $71's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $71 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ADC-INDY-001`.

## TEST-MOS6510-OP-ADC-ZPX-001 MOS 6510 $75 ADC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ADC-ZPX-001

Check the FR-MOS6510-OP-ADC-ZPX-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $75's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $75 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ADC-ZPX-001`.

## TEST-MOS6510-OP-ADC-ABSY-001 MOS 6510 $79 ADC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ADC-ABSY-001

Check the FR-MOS6510-OP-ADC-ABSY-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $79's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $79 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ADC-ABSY-001`.

## TEST-MOS6510-OP-ADC-ABSX-001 MOS 6510 $7D ADC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ADC-ABSX-001

Check the FR-MOS6510-OP-ADC-ABSX-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $7D's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $7D address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ADC-ABSX-001`.

## TEST-MOS6510-OP-SBC-INDX-001 MOS 6510 $E1 SBC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBC-INDX-001

Check the FR-MOS6510-OP-SBC-INDX-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $E1's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $E1 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBC-INDX-001`.

## TEST-MOS6510-OP-SBC-ZP-001 MOS 6510 $E5 SBC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBC-ZP-001

Check the FR-MOS6510-OP-SBC-ZP-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $E5's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $E5 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBC-ZP-001`.

## TEST-MOS6510-OP-SBC-IMME9-001 MOS 6510 $E9 SBC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBC-IMME9-001

Check the FR-MOS6510-OP-SBC-IMME9-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $E9's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $E9 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBC-IMME9-001`.

## TEST-MOS6510-OP-SBC-IMMEB-001 MOS 6510 $EB SBC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBC-IMMEB-001

Check the FR-MOS6510-OP-SBC-IMMEB-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $EB's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $EB address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBC-IMMEB-001`.

## TEST-MOS6510-OP-SBC-ABS-001 MOS 6510 $ED SBC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBC-ABS-001

Check the FR-MOS6510-OP-SBC-ABS-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $ED's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $ED address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBC-ABS-001`.

## TEST-MOS6510-OP-SBC-INDY-001 MOS 6510 $F1 SBC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBC-INDY-001

Check the FR-MOS6510-OP-SBC-INDY-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $F1's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $F1 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBC-INDY-001`.

## TEST-MOS6510-OP-SBC-ZPX-001 MOS 6510 $F5 SBC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBC-ZPX-001

Check the FR-MOS6510-OP-SBC-ZPX-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $F5's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $F5 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBC-ZPX-001`.

## TEST-MOS6510-OP-SBC-ABSY-001 MOS 6510 $F9 SBC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBC-ABSY-001

Check the FR-MOS6510-OP-SBC-ABSY-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $F9's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $F9 address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBC-ABSY-001`.

## TEST-MOS6510-OP-SBC-ABSX-001 MOS 6510 $FD SBC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBC-ABSX-001

Check the FR-MOS6510-OP-SBC-ABSX-001 witnesses and all binary/decimal ALU states with the shared matrix in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Arithmetic.cs.

### Acceptance criteria

- `ac-mock-controls` In Arithmetic_source_assertions_reject_wrong_mocks, match $FD's source witnesses against the independent test double and reject altered register, access and flag observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ArithmeticCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ArithmeticCompletion.cs. Reject altered body reads, early register updates, incorrect PC wrap, and transfers in held slots.
- `ac-bound-source-cases` In Arithmetic_clocked_sequences_match_source, match the exact $FD address and completion cases against the real clocked CPU. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact mapped, packed, and wrapped cases in ArithmeticCompletion_clocked_sequences_match_source for this byte. Independently hold each applicable body and successor read. Check the whole register state including changed inputs for I and B, and verify the first granted successor transfer or capture.
- `ac-exhaustive-shared-alu` The memory-form clocked ADC/SBC paths must match the independent source matrix for all 524,288 A, operand, C and D tuples, including invalid BCD values. Use the same ALU for all variants.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBC-ABSX-001`.

## TEST-MOS6510-OP-ASL-ZP-001 MOS 6510 $06 ASL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ASL-ZP-001

Exercise the $06 rows for FR-MOS6510-OP-ASL-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ASL-ZP-001`.

## TEST-MOS6510-OP-ASL-ACC-001 MOS 6510 $0A ASL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ASL-ACC-001

Exercise the $0A rows for FR-MOS6510-OP-ASL-ACC-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ASL-ACC-001`.

## TEST-MOS6510-OP-ASL-ABS-001 MOS 6510 $0E ASL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ASL-ABS-001

Exercise the $0E rows for FR-MOS6510-OP-ASL-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ASL-ABS-001`.

## TEST-MOS6510-OP-ASL-ZPX-001 MOS 6510 $16 ASL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ASL-ZPX-001

Exercise the $16 rows for FR-MOS6510-OP-ASL-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ASL-ZPX-001`.

## TEST-MOS6510-OP-ASL-ABSX-001 MOS 6510 $1E ASL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ASL-ABSX-001

Exercise the $1E rows for FR-MOS6510-OP-ASL-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ASL-ABSX-001`.

## TEST-MOS6510-OP-ROL-ZP-001 MOS 6510 $26 ROL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROL-ZP-001

Exercise the $26 rows for FR-MOS6510-OP-ROL-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROL-ZP-001`.

## TEST-MOS6510-OP-ROL-ACC-001 MOS 6510 $2A ROL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROL-ACC-001

Exercise the $2A rows for FR-MOS6510-OP-ROL-ACC-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROL-ACC-001`.

## TEST-MOS6510-OP-ROL-ABS-001 MOS 6510 $2E ROL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROL-ABS-001

Exercise the $2E rows for FR-MOS6510-OP-ROL-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROL-ABS-001`.

## TEST-MOS6510-OP-ROL-ZPX-001 MOS 6510 $36 ROL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROL-ZPX-001

Exercise the $36 rows for FR-MOS6510-OP-ROL-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROL-ZPX-001`.

## TEST-MOS6510-OP-ROL-ABSX-001 MOS 6510 $3E ROL source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROL-ABSX-001

Exercise the $3E rows for FR-MOS6510-OP-ROL-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROL-ABSX-001`.

## TEST-MOS6510-OP-LSR-ZP-001 MOS 6510 $46 LSR source-leaf unit tests

**ID:** TEST-MOS6510-OP-LSR-ZP-001

Exercise the $46 rows for FR-MOS6510-OP-LSR-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LSR-ZP-001`.

## TEST-MOS6510-OP-LSR-ACC-001 MOS 6510 $4A LSR source-leaf unit tests

**ID:** TEST-MOS6510-OP-LSR-ACC-001

Exercise the $4A rows for FR-MOS6510-OP-LSR-ACC-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LSR-ACC-001`.

## TEST-MOS6510-OP-LSR-ABS-001 MOS 6510 $4E LSR source-leaf unit tests

**ID:** TEST-MOS6510-OP-LSR-ABS-001

Exercise the $4E rows for FR-MOS6510-OP-LSR-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LSR-ABS-001`.

## TEST-MOS6510-OP-LSR-ZPX-001 MOS 6510 $56 LSR source-leaf unit tests

**ID:** TEST-MOS6510-OP-LSR-ZPX-001

Exercise the $56 rows for FR-MOS6510-OP-LSR-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LSR-ZPX-001`.

## TEST-MOS6510-OP-LSR-ABSX-001 MOS 6510 $5E LSR source-leaf unit tests

**ID:** TEST-MOS6510-OP-LSR-ABSX-001

Exercise the $5E rows for FR-MOS6510-OP-LSR-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LSR-ABSX-001`.

## TEST-MOS6510-OP-ROR-ZP-001 MOS 6510 $66 ROR source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROR-ZP-001

Exercise the $66 rows for FR-MOS6510-OP-ROR-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROR-ZP-001`.

## TEST-MOS6510-OP-ROR-ACC-001 MOS 6510 $6A ROR source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROR-ACC-001

Exercise the $6A rows for FR-MOS6510-OP-ROR-ACC-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROR-ACC-001`.

## TEST-MOS6510-OP-ROR-ABS-001 MOS 6510 $6E ROR source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROR-ABS-001

Exercise the $6E rows for FR-MOS6510-OP-ROR-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROR-ABS-001`.

## TEST-MOS6510-OP-ROR-ZPX-001 MOS 6510 $76 ROR source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROR-ZPX-001

Exercise the $76 rows for FR-MOS6510-OP-ROR-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROR-ZPX-001`.

## TEST-MOS6510-OP-ROR-ABSX-001 MOS 6510 $7E ROR source-leaf unit tests

**ID:** TEST-MOS6510-OP-ROR-ABSX-001

Exercise the $7E rows for FR-MOS6510-OP-ROR-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ROR-ABSX-001`.

## TEST-MOS6510-OP-DEC-ZP-001 MOS 6510 $C6 DEC source-leaf unit tests

**ID:** TEST-MOS6510-OP-DEC-ZP-001

Exercise the $C6 rows for FR-MOS6510-OP-DEC-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DEC-ZP-001`.

## TEST-MOS6510-OP-DEC-ABS-001 MOS 6510 $CE DEC source-leaf unit tests

**ID:** TEST-MOS6510-OP-DEC-ABS-001

Exercise the $CE rows for FR-MOS6510-OP-DEC-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DEC-ABS-001`.

## TEST-MOS6510-OP-DEC-ZPX-001 MOS 6510 $D6 DEC source-leaf unit tests

**ID:** TEST-MOS6510-OP-DEC-ZPX-001

Exercise the $D6 rows for FR-MOS6510-OP-DEC-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DEC-ZPX-001`.

## TEST-MOS6510-OP-DEC-ABSX-001 MOS 6510 $DE DEC source-leaf unit tests

**ID:** TEST-MOS6510-OP-DEC-ABSX-001

Exercise the $DE rows for FR-MOS6510-OP-DEC-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DEC-ABSX-001`.

## TEST-MOS6510-OP-INC-ZP-001 MOS 6510 $E6 INC source-leaf unit tests

**ID:** TEST-MOS6510-OP-INC-ZP-001

Exercise the $E6 rows for FR-MOS6510-OP-INC-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-INC-ZP-001`.

## TEST-MOS6510-OP-INC-ABS-001 MOS 6510 $EE INC source-leaf unit tests

**ID:** TEST-MOS6510-OP-INC-ABS-001

Exercise the $EE rows for FR-MOS6510-OP-INC-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-INC-ABS-001`.

## TEST-MOS6510-OP-INC-ZPX-001 MOS 6510 $F6 INC source-leaf unit tests

**ID:** TEST-MOS6510-OP-INC-ZPX-001

Exercise the $F6 rows for FR-MOS6510-OP-INC-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-INC-ZPX-001`.

## TEST-MOS6510-OP-INC-ABSX-001 MOS 6510 $FE INC source-leaf unit tests

**ID:** TEST-MOS6510-OP-INC-ABSX-001

Exercise the $FE rows for FR-MOS6510-OP-INC-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.ReadModifyWrite.cs.

### Acceptance criteria

- `ac-mock-controls` Match the independent model in ReadModifyWrite_source_assertions_reject_wrong_mocks and reject altered samples and incorrectly held writes. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` Match the ordered closing observations in ReadModifyWrite_clocked_sequences_match_source. Exercise the applicable normal, crossing and wrap lanes on the unit bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` On the mapped C64 write path at FF00, exercise both dummy-write DMA return values, physical-write suppression, and trigger clearing with an independent REU test double before binding to the machine. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-INC-ABSX-001`.

## TEST-MOS6510-OP-SLO-INDX-001 MOS 6510 $03 SLO source-leaf unit tests

**ID:** TEST-MOS6510-OP-SLO-INDX-001

Exercise FR-MOS6510-OP-SLO-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $03 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $03 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SLO-INDX-001`.

## TEST-MOS6510-OP-SLO-ZP-001 MOS 6510 $07 SLO source-leaf unit tests

**ID:** TEST-MOS6510-OP-SLO-ZP-001

Exercise FR-MOS6510-OP-SLO-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $07 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $07 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SLO-ZP-001`.

## TEST-MOS6510-OP-SLO-ABS-001 MOS 6510 $0F SLO source-leaf unit tests

**ID:** TEST-MOS6510-OP-SLO-ABS-001

Exercise FR-MOS6510-OP-SLO-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $0F fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $0F unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SLO-ABS-001`.

## TEST-MOS6510-OP-SLO-INDY-001 MOS 6510 $13 SLO source-leaf unit tests

**ID:** TEST-MOS6510-OP-SLO-INDY-001

Exercise FR-MOS6510-OP-SLO-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $13 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $13 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SLO-INDY-001`.

## TEST-MOS6510-OP-SLO-ZPX-001 MOS 6510 $17 SLO source-leaf unit tests

**ID:** TEST-MOS6510-OP-SLO-ZPX-001

Exercise FR-MOS6510-OP-SLO-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $17 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $17 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SLO-ZPX-001`.

## TEST-MOS6510-OP-SLO-ABSY-001 MOS 6510 $1B SLO source-leaf unit tests

**ID:** TEST-MOS6510-OP-SLO-ABSY-001

Exercise FR-MOS6510-OP-SLO-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $1B fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $1B unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SLO-ABSY-001`.

## TEST-MOS6510-OP-SLO-ABSX-001 MOS 6510 $1F SLO source-leaf unit tests

**ID:** TEST-MOS6510-OP-SLO-ABSX-001

Exercise FR-MOS6510-OP-SLO-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $1F fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $1F unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SLO-ABSX-001`.

## TEST-MOS6510-OP-RLA-INDX-001 MOS 6510 $23 RLA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RLA-INDX-001

Exercise FR-MOS6510-OP-RLA-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $23 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $23 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RLA-INDX-001`.

## TEST-MOS6510-OP-RLA-ZP-001 MOS 6510 $27 RLA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RLA-ZP-001

Exercise FR-MOS6510-OP-RLA-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $27 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $27 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RLA-ZP-001`.

## TEST-MOS6510-OP-RLA-ABS-001 MOS 6510 $2F RLA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RLA-ABS-001

Exercise FR-MOS6510-OP-RLA-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $2F fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $2F unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RLA-ABS-001`.

## TEST-MOS6510-OP-RLA-INDY-001 MOS 6510 $33 RLA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RLA-INDY-001

Exercise FR-MOS6510-OP-RLA-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $33 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $33 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RLA-INDY-001`.

## TEST-MOS6510-OP-RLA-ZPX-001 MOS 6510 $37 RLA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RLA-ZPX-001

Exercise FR-MOS6510-OP-RLA-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $37 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $37 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RLA-ZPX-001`.

## TEST-MOS6510-OP-RLA-ABSY-001 MOS 6510 $3B RLA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RLA-ABSY-001

Exercise FR-MOS6510-OP-RLA-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $3B fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $3B unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RLA-ABSY-001`.

## TEST-MOS6510-OP-RLA-ABSX-001 MOS 6510 $3F RLA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RLA-ABSX-001

Exercise FR-MOS6510-OP-RLA-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $3F fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $3F unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RLA-ABSX-001`.

## TEST-MOS6510-OP-SRE-INDX-001 MOS 6510 $43 SRE source-leaf unit tests

**ID:** TEST-MOS6510-OP-SRE-INDX-001

Exercise FR-MOS6510-OP-SRE-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $43 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $43 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SRE-INDX-001`.

## TEST-MOS6510-OP-SRE-ZP-001 MOS 6510 $47 SRE source-leaf unit tests

**ID:** TEST-MOS6510-OP-SRE-ZP-001

Exercise FR-MOS6510-OP-SRE-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $47 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $47 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SRE-ZP-001`.

## TEST-MOS6510-OP-SRE-ABS-001 MOS 6510 $4F SRE source-leaf unit tests

**ID:** TEST-MOS6510-OP-SRE-ABS-001

Exercise FR-MOS6510-OP-SRE-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $4F fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $4F unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SRE-ABS-001`.

## TEST-MOS6510-OP-SRE-INDY-001 MOS 6510 $53 SRE source-leaf unit tests

**ID:** TEST-MOS6510-OP-SRE-INDY-001

Exercise FR-MOS6510-OP-SRE-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $53 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $53 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SRE-INDY-001`.

## TEST-MOS6510-OP-SRE-ZPX-001 MOS 6510 $57 SRE source-leaf unit tests

**ID:** TEST-MOS6510-OP-SRE-ZPX-001

Exercise FR-MOS6510-OP-SRE-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $57 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $57 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SRE-ZPX-001`.

## TEST-MOS6510-OP-SRE-ABSY-001 MOS 6510 $5B SRE source-leaf unit tests

**ID:** TEST-MOS6510-OP-SRE-ABSY-001

Exercise FR-MOS6510-OP-SRE-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $5B fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $5B unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SRE-ABSY-001`.

## TEST-MOS6510-OP-SRE-ABSX-001 MOS 6510 $5F SRE source-leaf unit tests

**ID:** TEST-MOS6510-OP-SRE-ABSX-001

Exercise FR-MOS6510-OP-SRE-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $5F fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $5F unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SRE-ABSX-001`.

## TEST-MOS6510-OP-RRA-INDX-001 MOS 6510 $63 RRA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RRA-INDX-001

Exercise FR-MOS6510-OP-RRA-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $63 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $63 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RRA-INDX-001`.

## TEST-MOS6510-OP-RRA-ZP-001 MOS 6510 $67 RRA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RRA-ZP-001

Exercise FR-MOS6510-OP-RRA-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $67 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $67 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RRA-ZP-001`.

## TEST-MOS6510-OP-RRA-ABS-001 MOS 6510 $6F RRA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RRA-ABS-001

Exercise FR-MOS6510-OP-RRA-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $6F fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $6F unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RRA-ABS-001`.

## TEST-MOS6510-OP-RRA-INDY-001 MOS 6510 $73 RRA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RRA-INDY-001

Exercise FR-MOS6510-OP-RRA-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $73 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $73 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RRA-INDY-001`.

## TEST-MOS6510-OP-RRA-ZPX-001 MOS 6510 $77 RRA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RRA-ZPX-001

Exercise FR-MOS6510-OP-RRA-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $77 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $77 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RRA-ZPX-001`.

## TEST-MOS6510-OP-RRA-ABSY-001 MOS 6510 $7B RRA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RRA-ABSY-001

Exercise FR-MOS6510-OP-RRA-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $7B fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $7B unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RRA-ABSY-001`.

## TEST-MOS6510-OP-RRA-ABSX-001 MOS 6510 $7F RRA source-leaf unit tests

**ID:** TEST-MOS6510-OP-RRA-ABSX-001

Exercise FR-MOS6510-OP-RRA-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $7F fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $7F unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RRA-ABSX-001`.

## TEST-MOS6510-OP-DCP-INDX-001 MOS 6510 $C3 DCP source-leaf unit tests

**ID:** TEST-MOS6510-OP-DCP-INDX-001

Exercise FR-MOS6510-OP-DCP-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $C3 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $C3 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DCP-INDX-001`.

## TEST-MOS6510-OP-DCP-ZP-001 MOS 6510 $C7 DCP source-leaf unit tests

**ID:** TEST-MOS6510-OP-DCP-ZP-001

Exercise FR-MOS6510-OP-DCP-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $C7 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $C7 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DCP-ZP-001`.

## TEST-MOS6510-OP-DCP-ABS-001 MOS 6510 $CF DCP source-leaf unit tests

**ID:** TEST-MOS6510-OP-DCP-ABS-001

Exercise FR-MOS6510-OP-DCP-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $CF fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $CF unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DCP-ABS-001`.

## TEST-MOS6510-OP-DCP-INDY-001 MOS 6510 $D3 DCP source-leaf unit tests

**ID:** TEST-MOS6510-OP-DCP-INDY-001

Exercise FR-MOS6510-OP-DCP-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $D3 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $D3 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DCP-INDY-001`.

## TEST-MOS6510-OP-DCP-ZPX-001 MOS 6510 $D7 DCP source-leaf unit tests

**ID:** TEST-MOS6510-OP-DCP-ZPX-001

Exercise FR-MOS6510-OP-DCP-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $D7 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $D7 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DCP-ZPX-001`.

## TEST-MOS6510-OP-DCP-ABSY-001 MOS 6510 $DB DCP source-leaf unit tests

**ID:** TEST-MOS6510-OP-DCP-ABSY-001

Exercise FR-MOS6510-OP-DCP-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $DB fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $DB unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DCP-ABSY-001`.

## TEST-MOS6510-OP-DCP-ABSX-001 MOS 6510 $DF DCP source-leaf unit tests

**ID:** TEST-MOS6510-OP-DCP-ABSX-001

Exercise FR-MOS6510-OP-DCP-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $DF fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $DF unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-DCP-ABSX-001`.

## TEST-MOS6510-OP-ISB-INDX-001 MOS 6510 $E3 ISB source-leaf unit tests

**ID:** TEST-MOS6510-OP-ISB-INDX-001

Exercise FR-MOS6510-OP-ISB-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $E3 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $E3 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ISB-INDX-001`.

## TEST-MOS6510-OP-ISB-ZP-001 MOS 6510 $E7 ISB source-leaf unit tests

**ID:** TEST-MOS6510-OP-ISB-ZP-001

Exercise FR-MOS6510-OP-ISB-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $E7 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $E7 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ISB-ZP-001`.

## TEST-MOS6510-OP-ISB-ABS-001 MOS 6510 $EF ISB source-leaf unit tests

**ID:** TEST-MOS6510-OP-ISB-ABS-001

Exercise FR-MOS6510-OP-ISB-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $EF fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $EF unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ISB-ABS-001`.

## TEST-MOS6510-OP-ISB-INDY-001 MOS 6510 $F3 ISB source-leaf unit tests

**ID:** TEST-MOS6510-OP-ISB-INDY-001

Exercise FR-MOS6510-OP-ISB-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $F3 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $F3 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ISB-INDY-001`.

## TEST-MOS6510-OP-ISB-ZPX-001 MOS 6510 $F7 ISB source-leaf unit tests

**ID:** TEST-MOS6510-OP-ISB-ZPX-001

Exercise FR-MOS6510-OP-ISB-ZPX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $F7 fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $F7 unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ISB-ZPX-001`.

## TEST-MOS6510-OP-ISB-ABSY-001 MOS 6510 $FB ISB source-leaf unit tests

**ID:** TEST-MOS6510-OP-ISB-ABSY-001

Exercise FR-MOS6510-OP-ISB-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $FB fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $FB unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ISB-ABSY-001`.

## TEST-MOS6510-OP-ISB-ABSX-001 MOS 6510 $FF ISB source-leaf unit tests

**ID:** TEST-MOS6510-OP-ISB-ABSX-001

Exercise FR-MOS6510-OP-ISB-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.CombinedRmw.cs.

### Acceptance criteria

- `ac-mock-controls` In CombinedRmw_source_assertions_reject_wrong_mocks, require the $FF fixed source fixture to match the independent address and arithmetic simulation and reject incorrect timing, writes, flags and accumulator results. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RmwCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.RmwCompletion.cs. Use the fixtures for this byte and verify each ordinary or dummy transfer, prewrite result state, and BA control.
- `ac-bound-source-cases` In CombinedRmw_clocked_sequences_match_source, require each $FF unit case to match the clocked CPU and physical bus, including ordered old and new writes and both write hold queries. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same opcode in RmwCompletion_clocked_sequences_match_source. Check both fetch paths, wrapped instruction PC, and requests on each body or successor gate. For memory forms, check both write clocks and the RAM bytes after the writes.
- `ac-reu-bus` Prove both mapped C64 FF00 DMA-return outcomes with a mocked REU and the same checked old/new write semantics after machine-bus binding. Exercise disabled, unarmed, dummy-triggered and result-triggered sequences with ReuTriggerLifecycle_source_assertions_reject_wrong_mocks and ReuTriggerLifecycle_clocked_sequences_match_source. Check the two reserved CPU clocks, a fixture-owned BA hold on the next read, and the following STA. Bind the same assertions to the real Commodore 1764 in ReuTriggerLifecycle_with_1764_and_MOS6569_matches_source and ReuTriggerLifecycle_with_1764_and_MOS8565_matches_source. Observe the actual IO2 command, deferred REU read byte and CPU transfer clocks on each VIC-II variant.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ISB-ABSX-001`.

## TEST-MOS6510-OP-CLC-IMP-001 MOS 6510 $18 CLC source-leaf unit tests

**ID:** TEST-MOS6510-OP-CLC-IMP-001

Exercise FR-MOS6510-OP-CLC-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Status.cs.

### Acceptance criteria

- `ac-mock-controls` In Status_source_assertions_reject_wrong_mocks match the independent fixture and reject early flag changes, unrelated flag modifications and missing transfer rows. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Status_clocked_sequences_match_source match that source fixture against the real CPU and physical bus through the successor. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CLC-IMP-001`.

## TEST-MOS6510-OP-BIT-ZP-001 MOS 6510 $24 BIT source-leaf unit tests

**ID:** TEST-MOS6510-OP-BIT-ZP-001

Exercise FR-MOS6510-OP-BIT-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Status.cs.

### Acceptance criteria

- `ac-mock-controls` In Bit_source_assertions_reject_wrong_mocks match the independent fixture and reject early flag changes, unrelated flag modifications and missing transfer rows. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Bit_clocked_sequences_match_source match that source fixture against the real CPU and physical bus through the successor. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BIT-ZP-001`.

## TEST-MOS6510-OP-BIT-ABS-001 MOS 6510 $2C BIT source-leaf unit tests

**ID:** TEST-MOS6510-OP-BIT-ABS-001

Exercise FR-MOS6510-OP-BIT-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Status.cs.

### Acceptance criteria

- `ac-mock-controls` In Bit_source_assertions_reject_wrong_mocks match the independent fixture and reject early flag changes, unrelated flag modifications and missing transfer rows. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In Bit_clocked_sequences_match_source match that source fixture against the real CPU and physical bus through the successor. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BIT-ABS-001`.

## TEST-MOS6510-OP-SEC-IMP-001 MOS 6510 $38 SEC source-leaf unit tests

**ID:** TEST-MOS6510-OP-SEC-IMP-001

Exercise FR-MOS6510-OP-SEC-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Status.cs.

### Acceptance criteria

- `ac-mock-controls` In Status_source_assertions_reject_wrong_mocks match the independent fixture and reject early flag changes, unrelated flag modifications and missing transfer rows. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Status_clocked_sequences_match_source match that source fixture against the real CPU and physical bus through the successor. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SEC-IMP-001`.

## TEST-MOS6510-OP-CLV-IMP-001 MOS 6510 $B8 CLV source-leaf unit tests

**ID:** TEST-MOS6510-OP-CLV-IMP-001

Exercise FR-MOS6510-OP-CLV-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Status.cs.

### Acceptance criteria

- `ac-mock-controls` In Status_source_assertions_reject_wrong_mocks match the independent fixture and reject early flag changes, unrelated flag modifications and missing transfer rows. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Status_clocked_sequences_match_source match that source fixture against the real CPU and physical bus through the successor. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CLV-IMP-001`.

## TEST-MOS6510-OP-CLD-IMP-001 MOS 6510 $D8 CLD source-leaf unit tests

**ID:** TEST-MOS6510-OP-CLD-IMP-001

Exercise FR-MOS6510-OP-CLD-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Status.cs.

### Acceptance criteria

- `ac-mock-controls` In Status_source_assertions_reject_wrong_mocks match the independent fixture and reject early flag changes, unrelated flag modifications and missing transfer rows. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Status_clocked_sequences_match_source match that source fixture against the real CPU and physical bus through the successor. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CLD-IMP-001`.

## TEST-MOS6510-OP-SED-IMP-001 MOS 6510 $F8 SED source-leaf unit tests

**ID:** TEST-MOS6510-OP-SED-IMP-001

Exercise FR-MOS6510-OP-SED-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Status.cs.

### Acceptance criteria

- `ac-mock-controls` In Status_source_assertions_reject_wrong_mocks match the independent fixture and reject early flag changes, unrelated flag modifications and missing transfer rows. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run RegisterCompletion_source_assertions_reject_wrong_mocks for this byte. Reject wrong state, early effects, a transfer while BA holds the successor, and a missing grant across valid fetch modes and PC wrap.
- `ac-bound-source-cases` In Status_clocked_sequences_match_source match that source fixture against the real CPU and physical bus through the successor. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind RegisterCompletion_clocked_sequences_match_source for this byte. Verify full CPU state, a physical read or direct capture only on the granted successor, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SED-IMP-001`.

## TEST-MOS6510-OP-PHP-IMP-001 MOS 6510 $08 PHP source-leaf unit tests

**ID:** TEST-MOS6510-OP-PHP-IMP-001

Check the $08 rows for FR-MOS6510-OP-PHP-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stack.cs. Use Stack_source_assertions_reject_wrong_mocks and Stack_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` Accept the fixed stack rows against the independent bus model and reject altered transfer kinds, clock, address, data, SP, PC, A, P or hold eligibility. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StackCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect stack addresses or bytes, wrong clock-state or IRQ markers, a withheld obligatory write, and a missing successor.
- `ac-bound-source-cases` Bind those rows to the clocked CPU with a physical bus tap, including stack wrap and final RAM bytes for each write. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind StackCompletion_clocked_sequences_match_source for this byte. Verify exact stack gate state, physical transfers, wrapped PC/SP, temporary markers and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-PHP-IMP-001`.

## TEST-MOS6510-OP-JSR-ABS-001 MOS 6510 $20 JSR source-leaf unit tests

**ID:** TEST-MOS6510-OP-JSR-ABS-001

Check the $20 rows for FR-MOS6510-OP-JSR-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stack.cs. Use Stack_source_assertions_reject_wrong_mocks and Stack_clocked_sequences_match_source.
Use `Mos6502DirectJsrTests` for `ac-execute-instruction-late-high`. Its mock and public CPU API cases check the six mapped accesses in order, the late high operand, normal and overlapping targets, PC and stack wrap, and the completion notification.

### Acceptance criteria

- `ac-mock-controls` Accept the fixed stack rows against the independent bus model and reject altered transfer kinds, clock, address, data, SP, PC, A, P or hold eligibility. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JsrCompletion_source_assertions_reject_wrong_mocks for this byte. Reject stale high-byte data, early jump, incorrect dummy or stack writes, a transfer while BA holds the late read, and a missing successor.
- `ac-bound-source-cases` Bind those rows to the clocked CPU with a physical bus tap, including stack wrap and final RAM bytes for each write. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind JsrCompletion_clocked_sequences_match_source for this byte. Verify separate low and live high operands, a stack/operand alias, exact write order and data, wrapped PC/SP, and the granted target fetch in either valid path.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JSR-ABS-001`.

## TEST-MOS6510-OP-PLP-IMP-001 MOS 6510 $28 PLP source-leaf unit tests

**ID:** TEST-MOS6510-OP-PLP-IMP-001

Check the $28 rows for FR-MOS6510-OP-PLP-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stack.cs. Use Stack_source_assertions_reject_wrong_mocks and Stack_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` Accept the fixed stack rows against the independent bus model and reject altered transfer kinds, clock, address, data, SP, PC, A, P or hold eligibility. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StackCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect stack addresses or bytes, wrong clock-state or IRQ markers, a withheld obligatory write, and a missing successor.
- `ac-bound-source-cases` Bind those rows to the clocked CPU with a physical bus tap, including stack wrap and final RAM bytes for each write. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind StackCompletion_clocked_sequences_match_source for this byte. Verify exact stack gate state, physical transfers, wrapped PC/SP, temporary markers and the granted successor across mapped or direct fetch.
- `ac-interrupt-boundary` Exercise I bit changes in both directions and unchanged I with a pending IRQ. Check the opcode marker and observable dispatch boundary with independent IRQ timing doubles before binding.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-PLP-IMP-001`.

## TEST-MOS6510-OP-RTI-IMP-001 MOS 6510 $40 RTI source-leaf unit tests

**ID:** TEST-MOS6510-OP-RTI-IMP-001

Check the $40 rows for FR-MOS6510-OP-RTI-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stack.cs. Use Stack_source_assertions_reject_wrong_mocks and Stack_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` Accept the fixed stack rows against the independent bus model and reject altered transfer kinds, clock, address, data, SP, PC, A, P or hold eligibility. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StackCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect stack addresses or bytes, wrong clock-state or IRQ markers, a withheld obligatory write, and a missing successor.
- `ac-bound-source-cases` Bind those rows to the clocked CPU with a physical bus tap, including stack wrap and final RAM bytes for each write. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind StackCompletion_clocked_sequences_match_source for this byte. Verify exact stack gate state, physical transfers, wrapped PC/SP, temporary markers and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RTI-IMP-001`.

## TEST-MOS6510-OP-PHA-IMP-001 MOS 6510 $48 PHA source-leaf unit tests

**ID:** TEST-MOS6510-OP-PHA-IMP-001

Check the $48 rows for FR-MOS6510-OP-PHA-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stack.cs. Use Stack_source_assertions_reject_wrong_mocks and Stack_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` Accept the fixed stack rows against the independent bus model and reject altered transfer kinds, clock, address, data, SP, PC, A, P or hold eligibility. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StackCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect stack addresses or bytes, wrong clock-state or IRQ markers, a withheld obligatory write, and a missing successor.
- `ac-bound-source-cases` Bind those rows to the clocked CPU with a physical bus tap, including stack wrap and final RAM bytes for each write. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind StackCompletion_clocked_sequences_match_source for this byte. Verify exact stack gate state, physical transfers, wrapped PC/SP, temporary markers and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-PHA-IMP-001`.

## TEST-MOS6510-OP-RTS-IMP-001 MOS 6510 $60 RTS source-leaf unit tests

**ID:** TEST-MOS6510-OP-RTS-IMP-001

Check the $60 rows for FR-MOS6510-OP-RTS-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stack.cs. Use Stack_source_assertions_reject_wrong_mocks and Stack_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` Accept the fixed stack rows against the independent bus model and reject altered transfer kinds, clock, address, data, SP, PC, A, P or hold eligibility. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StackCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect stack addresses or bytes, wrong clock-state or IRQ markers, a withheld obligatory write, and a missing successor.
- `ac-bound-source-cases` Bind those rows to the clocked CPU with a physical bus tap, including stack wrap and final RAM bytes for each write. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind StackCompletion_clocked_sequences_match_source for this byte. Verify exact stack gate state, physical transfers, wrapped PC/SP, temporary markers and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-RTS-IMP-001`.

## TEST-MOS6510-OP-PLA-IMP-001 MOS 6510 $68 PLA source-leaf unit tests

**ID:** TEST-MOS6510-OP-PLA-IMP-001

Check the $68 rows for FR-MOS6510-OP-PLA-IMP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stack.cs. Use Stack_source_assertions_reject_wrong_mocks and Stack_clocked_sequences_match_source.

### Acceptance criteria

- `ac-mock-controls` Accept the fixed stack rows against the independent bus model and reject altered transfer kinds, clock, address, data, SP, PC, A, P or hold eligibility. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StackCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect stack addresses or bytes, wrong clock-state or IRQ markers, a withheld obligatory write, and a missing successor.
- `ac-bound-source-cases` Bind those rows to the clocked CPU with a physical bus tap, including stack wrap and final RAM bytes for each write. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind StackCompletion_clocked_sequences_match_source for this byte. Verify exact stack gate state, physical transfers, wrapped PC/SP, temporary markers and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-PLA-IMP-001`.

## TEST-MOS6510-OP-ANC-IMM0B-001 MOS 6510 $0B ANC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ANC-IMM0B-001

Check FR-MOS6510-OP-ANC-IMM0B-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedImmediate_source_assertions_reject_wrong_mocks, accept the fixed $0B fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ImmediateCompletion_source_assertions_reject_wrong_mocks for this byte. Reject early effects, incorrect status or result, a misplaced hold or stale opcode marker, and a missing successor.
- `ac-bound-source-cases` In UndocumentedImmediate_clocked_sequences_match_source, match $0B's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind ImmediateCompletion_clocked_sequences_match_source for this byte. Verify the full CPU state from opcode through successor, held fetches and marker transitions, both fetch modes, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ANC-IMM0B-001`.

## TEST-MOS6510-OP-ANC-IMM2B-001 MOS 6510 $2B ANC source-leaf unit tests

**ID:** TEST-MOS6510-OP-ANC-IMM2B-001

Check FR-MOS6510-OP-ANC-IMM2B-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedImmediate_source_assertions_reject_wrong_mocks, accept the fixed $2B fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ImmediateCompletion_source_assertions_reject_wrong_mocks for this byte. Reject early effects, incorrect status or result, a misplaced hold or stale opcode marker, and a missing successor.
- `ac-bound-source-cases` In UndocumentedImmediate_clocked_sequences_match_source, match $2B's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind ImmediateCompletion_clocked_sequences_match_source for this byte. Verify the full CPU state from opcode through successor, held fetches and marker transitions, both fetch modes, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ANC-IMM2B-001`.

## TEST-MOS6510-OP-ASR-IMM-001 MOS 6510 $4B ASR source-leaf unit tests

**ID:** TEST-MOS6510-OP-ASR-IMM-001

Check FR-MOS6510-OP-ASR-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedImmediate_source_assertions_reject_wrong_mocks, accept the fixed $4B fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ImmediateCompletion_source_assertions_reject_wrong_mocks for this byte. Reject early effects, incorrect status or result, a misplaced hold or stale opcode marker, and a missing successor.
- `ac-bound-source-cases` In UndocumentedImmediate_clocked_sequences_match_source, match $4B's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind ImmediateCompletion_clocked_sequences_match_source for this byte. Verify the full CPU state from opcode through successor, held fetches and marker transitions, both fetch modes, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ASR-IMM-001`.

## TEST-MOS6510-OP-ARR-IMM-001 MOS 6510 $6B ARR source-leaf unit tests

**ID:** TEST-MOS6510-OP-ARR-IMM-001

Check FR-MOS6510-OP-ARR-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedImmediate_source_assertions_reject_wrong_mocks, accept the fixed $6B fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ImmediateCompletion_source_assertions_reject_wrong_mocks for this byte. Reject early effects, incorrect status or result, a misplaced hold or stale opcode marker, and a missing successor.
- `ac-bound-source-cases` In UndocumentedImmediate_clocked_sequences_match_source, match $6B's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind ImmediateCompletion_clocked_sequences_match_source for this byte. Verify the full CPU state from opcode through successor, held fetches and marker transitions, both fetch modes, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ARR-IMM-001`.

## TEST-MOS6510-OP-SAX-INDX-001 MOS 6510 $83 SAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-SAX-INDX-001

Check FR-MOS6510-OP-SAX-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, accept the fixed $83 fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, match $83's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SAX-INDX-001`.

## TEST-MOS6510-OP-SAX-ZP-001 MOS 6510 $87 SAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-SAX-ZP-001

Check FR-MOS6510-OP-SAX-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, accept the fixed $87 fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, match $87's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SAX-ZP-001`.

## TEST-MOS6510-OP-SAX-ABS-001 MOS 6510 $8F SAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-SAX-ABS-001

Check FR-MOS6510-OP-SAX-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, accept the fixed $8F fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, match $8F's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SAX-ABS-001`.

## TEST-MOS6510-OP-SAX-ZPY-001 MOS 6510 $97 SAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-SAX-ZPY-001

Check FR-MOS6510-OP-SAX-ZPY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Stores.cs.

### Acceptance criteria

- `ac-mock-controls` In Store_source_assertions_reject_wrong_mocks, accept the fixed $97 fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run StoreNoopCompletion_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.StoreNoopCompletion.cs. Reject missing or premature transfers, incorrect PC or flags, and wrong data or access kind.
- `ac-bound-source-cases` In Store_clocked_sequences_match_source, match $97's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind this byte in StoreNoopCompletion_clocked_sequences_match_source. Check the exact mapped or packed successor, PC wrap, and BA on each applicable body gate. For stores, check the data in RAM after the mandatory write.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SAX-ZPY-001`.

## TEST-MOS6510-OP-LAX-INDX-001 MOS 6510 $A3 LAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LAX-INDX-001

Check FR-MOS6510-OP-LAX-INDX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedLoad_source_assertions_reject_wrong_mocks, accept the fixed $A3 fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run UndocumentedLoadCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect data and addressing, early LAX A or LAS A/X/S, flag corruption, and an extra read or missing successor under BA.
- `ac-bound-source-cases` In UndocumentedLoad_clocked_sequences_match_source, match $A3's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind UndocumentedLoadCompletion_clocked_sequences_match_source for this byte. Verify the operand and intermediate X, full committed state, a granted mapped read or packed capture, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LAX-INDX-001`.

## TEST-MOS6510-OP-LAX-ZP-001 MOS 6510 $A7 LAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LAX-ZP-001

Check FR-MOS6510-OP-LAX-ZP-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedLoad_source_assertions_reject_wrong_mocks, accept the fixed $A7 fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run UndocumentedLoadCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect data and addressing, early LAX A or LAS A/X/S, flag corruption, and an extra read or missing successor under BA.
- `ac-bound-source-cases` In UndocumentedLoad_clocked_sequences_match_source, match $A7's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind UndocumentedLoadCompletion_clocked_sequences_match_source for this byte. Verify the operand and intermediate X, full committed state, a granted mapped read or packed capture, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LAX-ZP-001`.

## TEST-MOS6510-OP-LAX-ABS-001 MOS 6510 $AF LAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LAX-ABS-001

Check FR-MOS6510-OP-LAX-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedLoad_source_assertions_reject_wrong_mocks, accept the fixed $AF fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run UndocumentedLoadCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect data and addressing, early LAX A or LAS A/X/S, flag corruption, and an extra read or missing successor under BA.
- `ac-bound-source-cases` In UndocumentedLoad_clocked_sequences_match_source, match $AF's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind UndocumentedLoadCompletion_clocked_sequences_match_source for this byte. Verify the operand and intermediate X, full committed state, a granted mapped read or packed capture, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LAX-ABS-001`.

## TEST-MOS6510-OP-LAX-INDY-001 MOS 6510 $B3 LAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LAX-INDY-001

Check FR-MOS6510-OP-LAX-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedLoad_source_assertions_reject_wrong_mocks, accept the fixed $B3 fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run UndocumentedLoadCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect data and addressing, early LAX A or LAS A/X/S, flag corruption, and an extra read or missing successor under BA.
- `ac-bound-source-cases` In UndocumentedLoad_clocked_sequences_match_source, match $B3's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind UndocumentedLoadCompletion_clocked_sequences_match_source for this byte. Verify the operand and intermediate X, full committed state, a granted mapped read or packed capture, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LAX-INDY-001`.

## TEST-MOS6510-OP-LAX-ZPY-001 MOS 6510 $B7 LAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LAX-ZPY-001

Check FR-MOS6510-OP-LAX-ZPY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedLoad_source_assertions_reject_wrong_mocks, accept the fixed $B7 fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run UndocumentedLoadCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect data and addressing, early LAX A or LAS A/X/S, flag corruption, and an extra read or missing successor under BA.
- `ac-bound-source-cases` In UndocumentedLoad_clocked_sequences_match_source, match $B7's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind UndocumentedLoadCompletion_clocked_sequences_match_source for this byte. Verify the operand and intermediate X, full committed state, a granted mapped read or packed capture, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LAX-ZPY-001`.

## TEST-MOS6510-OP-LAS-ABSY-001 MOS 6510 $BB LAS source-leaf unit tests

**ID:** TEST-MOS6510-OP-LAS-ABSY-001

Check FR-MOS6510-OP-LAS-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedLoad_source_assertions_reject_wrong_mocks, accept the fixed $BB fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run UndocumentedLoadCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect data and addressing, early LAX A or LAS A/X/S, flag corruption, and an extra read or missing successor under BA.
- `ac-bound-source-cases` In UndocumentedLoad_clocked_sequences_match_source, match $BB's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind UndocumentedLoadCompletion_clocked_sequences_match_source for this byte. Verify the operand and intermediate X, full committed state, a granted mapped read or packed capture, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LAS-ABSY-001`.

## TEST-MOS6510-OP-LAX-ABSY-001 MOS 6510 $BF LAX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LAX-ABSY-001

Check FR-MOS6510-OP-LAX-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedLoad_source_assertions_reject_wrong_mocks, accept the fixed $BF fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run UndocumentedLoadCompletion_source_assertions_reject_wrong_mocks for this byte. Reject incorrect data and addressing, early LAX A or LAS A/X/S, flag corruption, and an extra read or missing successor under BA.
- `ac-bound-source-cases` In UndocumentedLoad_clocked_sequences_match_source, match $BF's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind UndocumentedLoadCompletion_clocked_sequences_match_source for this byte. Verify the operand and intermediate X, full committed state, a granted mapped read or packed capture, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LAX-ABSY-001`.

## TEST-MOS6510-OP-SBX-IMM-001 MOS 6510 $CB SBX source-leaf unit tests

**ID:** TEST-MOS6510-OP-SBX-IMM-001

Check FR-MOS6510-OP-SBX-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Undocumented.cs.

### Acceptance criteria

- `ac-mock-controls` In UndocumentedImmediate_source_assertions_reject_wrong_mocks, accept the fixed $CB fixture and reject altered access or register state. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ImmediateCompletion_source_assertions_reject_wrong_mocks for this byte. Reject early effects, incorrect status or result, a misplaced hold or stale opcode marker, and a missing successor.
- `ac-bound-source-cases` In UndocumentedImmediate_clocked_sequences_match_source, match $CB's source-specific gates and state against the clocked CPU and physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind ImmediateCompletion_clocked_sequences_match_source for this byte. Verify the full CPU state from opcode through successor, held fetches and marker transitions, both fetch modes, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SBX-IMM-001`.

## TEST-MOS6510-OP-JAM-IMP02-001 MOS 6510 $02 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMP02-001

Check FR-MOS6510-OP-JAM-IMP02-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $02 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $02 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.
- `ac-trap-outcomes` Check disallowed, unmatched, handled and substituted opcode results against the independent script and clocked CPU. For a declined patched JSR, prove two initial fetches, the dummy stack read, both return-address writes and the late live high-operand read. Use a packed high byte different from the live byte.
- `ac-mapped-traps` Check the actual C64 ROM map admission and registry and the installed traps through the scheduler and machine bus. Any successor or replacement memory read still observes its own BA rules.
- For `FR-MOS6510-OP-JAM-IMP02-001/ac-live-board-rom-trap-binding`, use `C64InstalledRomTrapTests.Late_serial_registration_source_assertions_reject_missing_handler` and `Late_serial_registration_clocked_dispatch_uses_the_real_handler`. The public `C64NativeFsDriveSnapshotTests` cases verify the installed handler after load on both PAL boards.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMP02-001`.

## TEST-MOS6510-OP-JAM-IMP12-001 MOS 6510 $12 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMP12-001

Check FR-MOS6510-OP-JAM-IMP12-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $12 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $12 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMP12-001`.

## TEST-MOS6510-OP-JAM-IMP22-001 MOS 6510 $22 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMP22-001

Check FR-MOS6510-OP-JAM-IMP22-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $22 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $22 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMP22-001`.

## TEST-MOS6510-OP-JAM-IMP32-001 MOS 6510 $32 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMP32-001

Check FR-MOS6510-OP-JAM-IMP32-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $32 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $32 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMP32-001`.

## TEST-MOS6510-OP-JAM-IMP42-001 MOS 6510 $42 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMP42-001

Check FR-MOS6510-OP-JAM-IMP42-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $42 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $42 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMP42-001`.

## TEST-MOS6510-OP-JAM-IMP52-001 MOS 6510 $52 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMP52-001

Check FR-MOS6510-OP-JAM-IMP52-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $52 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $52 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMP52-001`.

## TEST-MOS6510-OP-JAM-IMP62-001 MOS 6510 $62 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMP62-001

Check FR-MOS6510-OP-JAM-IMP62-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $62 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $62 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMP62-001`.

## TEST-MOS6510-OP-JAM-IMP72-001 MOS 6510 $72 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMP72-001

Check FR-MOS6510-OP-JAM-IMP72-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $72 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $72 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMP72-001`.

## TEST-MOS6510-OP-JAM-IMP92-001 MOS 6510 $92 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMP92-001

Check FR-MOS6510-OP-JAM-IMP92-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $92 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $92 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMP92-001`.

## TEST-MOS6510-OP-JAM-IMPB2-001 MOS 6510 $B2 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMPB2-001

Check FR-MOS6510-OP-JAM-IMPB2-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $B2 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $B2 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMPB2-001`.

## TEST-MOS6510-OP-JAM-IMPD2-001 MOS 6510 $D2 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMPD2-001

Check FR-MOS6510-OP-JAM-IMPD2-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $D2 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $D2 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMPD2-001`.

## TEST-MOS6510-OP-JAM-IMPF2-001 MOS 6510 $F2 JAM source-leaf unit tests

**ID:** TEST-MOS6510-OP-JAM-IMPF2-001

Check FR-MOS6510-OP-JAM-IMPF2-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Jam.cs. Use machine-bus and IRQ doubles for action and mapping leaves.

### Acceptance criteria

- `ac-mock-controls` In Jam_source_assertions_reject_wrong_mocks, accept the independent $F2 script and reject the wrong latch, extra transfer, held idle clock, altered PC or wrong reset sequence. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run JamPacked_source_assertions_reject_wrong_mocks in C64AddressingCycleContractTests.JamPacked.cs for the source byte. Cover the unchanged byte and both replacement widths with the refetch initially granted, initially held, or held after capture. Exercise two- and three-clock monitor-relocated mapped or direct refetch and reject a lost saved JAM byte or repeated host action using JamRelocation_source_assertions_reject_wrong_mocks.
- `ac-bound-cpu` In Jam_clocked_sequences_match_source, check $F2 against the CPU and physical bus. Change the instruction in RAM during JAM and exercise both two-byte and three-byte refetches and reset. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the same packed cases in JamPacked_clocked_sequences_match_source. Preserve the saved JAM, registers and elapsed clocks, and observe one live capture for each fetch without a mapped transfer. Bind JamRelocation_clocked_sequences_match_source to the monitor-imported PC and Hardware_entry_matches_clocked_cpu to each saved JAM with pending real IRQ/NMI lines.
- `ac-machine-behavior` Prove the configured JAM action and suppressed IRQ/NMI with machine and interrupt doubles, then bind them to the real C64 engine.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-JAM-IMPF2-001`.

## TEST-MOS6510-OP-ANE-IMM-001 MOS 6510 $8B ANE source-leaf unit tests

**ID:** TEST-MOS6510-OP-ANE-IMM-001

Check FR-MOS6510-OP-ANE-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Held.cs.

### Acceptance criteria

- `ac-mock-controls` In HeldOpcode_source_assertions_reject_wrong_mocks, check each fixed $8B fixture against an independent scheduler script and reject wrong address, mask, state or hold observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ImmediateCompletion_source_assertions_reject_wrong_mocks for this byte. Reject early effects, incorrect status or result, a misplaced hold or stale opcode marker, and a missing successor.
- `ac-bound-source-cases` In HeldOpcode_clocked_sequences_match_source, check the same $8B fixtures on the real clocked CPU and independent physical bus. Include conditional and mandatory holds on the sensitive cycle, controls for other holds and all relevant wrap and mask cases. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind ImmediateCompletion_clocked_sequences_match_source for this byte. Verify the full CPU state from opcode through successor, held fetches and marker transitions, both fetch modes, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-ANE-IMM-001`.

## TEST-MOS6510-OP-SHA-INDY-001 MOS 6510 $93 SHA source-leaf unit tests

**ID:** TEST-MOS6510-OP-SHA-INDY-001

Check FR-MOS6510-OP-SHA-INDY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Held.cs.

### Acceptance criteria

- `ac-mock-controls` In HeldOpcode_source_assertions_reject_wrong_mocks, check each fixed $93 fixture against an independent scheduler script and reject wrong address, mask, state or hold observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run MaskedStoreCompletion_source_assertions_reject_wrong_mocks for this byte. Reject an incorrect provisional read or bypass latch, wrong write target or data, a withheld obligatory write, and premature or missing successor state.
- `ac-bound-source-cases` In HeldOpcode_clocked_sequences_match_source, check the same $93 fixtures on the real clocked CPU and independent physical bus. Include conditional and mandatory holds on the sensitive cycle, controls for other holds and all relevant wrap and mask cases. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind MaskedStoreCompletion_clocked_sequences_match_source for this byte. Verify the physical read and write, latch lifetime, final byte in RAM, closing PC/SP and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SHA-INDY-001`.

## TEST-MOS6510-OP-SHS-ABSY-001 MOS 6510 $9B SHS source-leaf unit tests

**ID:** TEST-MOS6510-OP-SHS-ABSY-001

Check FR-MOS6510-OP-SHS-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Held.cs.

### Acceptance criteria

- `ac-mock-controls` In HeldOpcode_source_assertions_reject_wrong_mocks, check each fixed $9B fixture against an independent scheduler script and reject wrong address, mask, state or hold observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run MaskedStoreCompletion_source_assertions_reject_wrong_mocks for this byte. Reject an incorrect provisional read or bypass latch, wrong write target or data, a withheld obligatory write, and premature or missing successor state.
- `ac-bound-source-cases` In HeldOpcode_clocked_sequences_match_source, check the same $9B fixtures on the real clocked CPU and independent physical bus. Include conditional and mandatory holds on the sensitive cycle, controls for other holds and all relevant wrap and mask cases. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind MaskedStoreCompletion_clocked_sequences_match_source for this byte. Verify the physical read and write, latch lifetime, final byte in RAM, closing PC/SP and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SHS-ABSY-001`.

## TEST-MOS6510-OP-SHY-ABSX-001 MOS 6510 $9C SHY source-leaf unit tests

**ID:** TEST-MOS6510-OP-SHY-ABSX-001

Check FR-MOS6510-OP-SHY-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Held.cs.

### Acceptance criteria

- `ac-mock-controls` In HeldOpcode_source_assertions_reject_wrong_mocks, check each fixed $9C fixture against an independent scheduler script and reject wrong address, mask, state or hold observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run MaskedStoreCompletion_source_assertions_reject_wrong_mocks for this byte. Reject an incorrect provisional read or bypass latch, wrong write target or data, a withheld obligatory write, and premature or missing successor state.
- `ac-bound-source-cases` In HeldOpcode_clocked_sequences_match_source, check the same $9C fixtures on the real clocked CPU and independent physical bus. Include conditional and mandatory holds on the sensitive cycle, controls for other holds and all relevant wrap and mask cases. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind MaskedStoreCompletion_clocked_sequences_match_source for this byte. Verify the physical read and write, latch lifetime, final byte in RAM, closing PC/SP and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SHY-ABSX-001`.

## TEST-MOS6510-OP-SHX-ABSY-001 MOS 6510 $9E SHX source-leaf unit tests

**ID:** TEST-MOS6510-OP-SHX-ABSY-001

Check FR-MOS6510-OP-SHX-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Held.cs.

### Acceptance criteria

- `ac-mock-controls` In HeldOpcode_source_assertions_reject_wrong_mocks, check each fixed $9E fixture against an independent scheduler script and reject wrong address, mask, state or hold observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run MaskedStoreCompletion_source_assertions_reject_wrong_mocks for this byte. Reject an incorrect provisional read or bypass latch, wrong write target or data, a withheld obligatory write, and premature or missing successor state.
- `ac-bound-source-cases` In HeldOpcode_clocked_sequences_match_source, check the same $9E fixtures on the real clocked CPU and independent physical bus. Include conditional and mandatory holds on the sensitive cycle, controls for other holds and all relevant wrap and mask cases. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind MaskedStoreCompletion_clocked_sequences_match_source for this byte. Verify the physical read and write, latch lifetime, final byte in RAM, closing PC/SP and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SHX-ABSY-001`.

## TEST-MOS6510-OP-SHA-ABSY-001 MOS 6510 $9F SHA source-leaf unit tests

**ID:** TEST-MOS6510-OP-SHA-ABSY-001

Check FR-MOS6510-OP-SHA-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Held.cs.

### Acceptance criteria

- `ac-mock-controls` In HeldOpcode_source_assertions_reject_wrong_mocks, check each fixed $9F fixture against an independent scheduler script and reject wrong address, mask, state or hold observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run MaskedStoreCompletion_source_assertions_reject_wrong_mocks for this byte. Reject an incorrect provisional read or bypass latch, wrong write target or data, a withheld obligatory write, and premature or missing successor state.
- `ac-bound-source-cases` In HeldOpcode_clocked_sequences_match_source, check the same $9F fixtures on the real clocked CPU and independent physical bus. Include conditional and mandatory holds on the sensitive cycle, controls for other holds and all relevant wrap and mask cases. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind MaskedStoreCompletion_clocked_sequences_match_source for this byte. Verify the physical read and write, latch lifetime, final byte in RAM, closing PC/SP and the granted successor across mapped or direct fetch.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SHA-ABSY-001`.

## TEST-MOS6510-OP-LXA-IMM-001 MOS 6510 $AB LXA source-leaf unit tests

**ID:** TEST-MOS6510-OP-LXA-IMM-001

Check FR-MOS6510-OP-LXA-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.Held.cs.

### Acceptance criteria

- `ac-mock-controls` In HeldOpcode_source_assertions_reject_wrong_mocks, check each fixed $AB fixture against an independent scheduler script and reject wrong address, mask, state or hold observations. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ImmediateCompletion_source_assertions_reject_wrong_mocks for this byte. Reject early effects, incorrect status or result, a misplaced hold or stale opcode marker, and a missing successor.
- `ac-bound-source-cases` In HeldOpcode_clocked_sequences_match_source, check the same $AB fixtures on the real clocked CPU and independent physical bus. Include conditional and mandatory holds on the sensitive cycle, controls for other holds and all relevant wrap and mask cases. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind ImmediateCompletion_clocked_sequences_match_source for this byte. Verify the full CPU state from opcode through successor, held fetches and marker transitions, both fetch modes, and modulo-65536 PC advance.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LXA-IMM-001`.

## TEST-MOS6510-OP-LDX-IMM-001 MOS 6510 $A2 LDX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDX-IMM-001

Exercise FR-MOS6510-OP-LDX-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $A2 mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $A2 paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDX-IMM-001`.

## TEST-MOS6510-OP-LDA-IMM-001 MOS 6510 $A9 LDA source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDA-IMM-001

Exercise FR-MOS6510-OP-LDA-IMM-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $A9 mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run SuccessorFetch_source_assertions_reject_wrong_mocks with immediate in C64AddressingCycleContractTests.SuccessorFetch.cs to reject a premature, missing, wrong-path or wrong-address successor fetch. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $A9 paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind SuccessorFetch_clocked_sequences_match_source with immediate to verify the committed CPU state, BA hold, and granted mapped read or direct capture at the selected successor. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDA-IMM-001`.

## TEST-MOS6510-OP-LDY-ABS-001 MOS 6510 $AC LDY source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDY-ABS-001

Exercise FR-MOS6510-OP-LDY-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $AC mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $AC paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDY-ABS-001`.

## TEST-MOS6510-OP-LDA-ABS-001 MOS 6510 $AD LDA source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDA-ABS-001

Exercise FR-MOS6510-OP-LDA-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam. Use tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.PackedFetch.cs for direct and mapped fetch selection, held slots, and a changing ROML bank.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $AD mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. In PackedFetch_source_assertions_reject_wrong_mocks, reject a reselected fetch branch, a recaptured packet, an extra mapped read, incorrect readiness and the wrong LDA effective address. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $AD paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. In PackedFetch_clocked_sequences_match_source, bind the same direct and mapped rows to the shared bus and staged clock. Preserve the selected branch and packed bytes through replay at the first fetch clock. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDA-ABS-001`.

## TEST-MOS6510-OP-LDX-ABS-001 MOS 6510 $AE LDX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDX-ABS-001

Exercise FR-MOS6510-OP-LDX-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $AE mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $AE paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDX-ABS-001`.

## TEST-MOS6510-OP-LDA-ABSY-001 MOS 6510 $B9 LDA source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDA-ABSY-001

Exercise FR-MOS6510-OP-LDA-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $B9 mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $B9 paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDA-ABSY-001`.

## TEST-MOS6510-OP-LDY-ABSX-001 MOS 6510 $BC LDY source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDY-ABSX-001

Exercise FR-MOS6510-OP-LDY-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $BC mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $BC paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDY-ABSX-001`.

## TEST-MOS6510-OP-LDA-ABSX-001 MOS 6510 $BD LDA source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDA-ABSX-001

Exercise FR-MOS6510-OP-LDA-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $BD mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $BD paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDA-ABSX-001`.

## TEST-MOS6510-OP-LDX-ABSY-001 MOS 6510 $BE LDX source-leaf unit tests

**ID:** TEST-MOS6510-OP-LDX-ABSY-001

Exercise FR-MOS6510-OP-LDX-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $BE mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $BE paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-LDX-ABSY-001`.

## TEST-MOS6510-OP-CPY-ABS-001 MOS 6510 $CC CPY source-leaf unit tests

**ID:** TEST-MOS6510-OP-CPY-ABS-001

Exercise FR-MOS6510-OP-CPY-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $CC mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $CC paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CPY-ABS-001`.

## TEST-MOS6510-OP-CMP-ABS-001 MOS 6510 $CD CMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-CMP-ABS-001

Exercise FR-MOS6510-OP-CMP-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $CD mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $CD paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CMP-ABS-001`.

## TEST-MOS6510-OP-CMP-ABSY-001 MOS 6510 $D9 CMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-CMP-ABSY-001

Exercise FR-MOS6510-OP-CMP-ABSY-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $D9 mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $D9 paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CMP-ABSY-001`.

## TEST-MOS6510-OP-CMP-ABSX-001 MOS 6510 $DD CMP source-leaf unit tests

**ID:** TEST-MOS6510-OP-CMP-ABSX-001

Exercise FR-MOS6510-OP-CMP-ABSX-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $DD mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $DD paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CMP-ABSX-001`.

## TEST-MOS6510-OP-CPX-ABS-001 MOS 6510 $EC CPX source-leaf unit tests

**ID:** TEST-MOS6510-OP-CPX-ABS-001

Exercise FR-MOS6510-OP-CPX-ABS-001 in tests/ViceSharp.TestHarness/C64AddressingCycleContractTests.LoadCompare.cs with independent expected rows and the clocked bus seam.

### Acceptance criteria

- `ac-mock-controls` In LoadCompare_source_assertions_reject_wrong_mocks, require the $EC mock paths to match and reject missing, shifted or altered transfers and early data-register, PC or status updates. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run ReadFamilyCompletion_source_assertions_reject_wrong_mocks with the source byte in C64AddressingCycleContractTests.ReadFamily.cs. Reject a wrong or missing read, early destination or status update, or a completed transfer on a held gate.
- `ac-bound-source-cases` In LoadCompare_clocked_sequences_match_source, require the same $EC paths to match the actual typed and physical bus, register timing, flags and successor PC. Include PC wrap, the opcode's applicable address paths and load or compare outcomes. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind the exact decoded cases in ReadFamilyCompletion_clocked_sequences_match_source for this byte. Check both fetch modes, PC wrap, each applicable held read, and all registers at the operand and successor gates.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CPX-ABS-001`.

## TEST-MOS6510-OP-BPL-REL-001 MOS 6510 $10 BPL source-leaf unit tests

**ID:** TEST-MOS6510-OP-BPL-REL-001

Exercise FR-MOS6510-OP-BPL-REL-001 with fixed source-derived rows and a separate clocked bus and branch double in C64BranchBusContractTests.CycleOwnership.cs. Retain the original two-VIC-II native capture cases.

### Acceptance criteria

- `ac-mock-controls` In Branch_source_assertions_reject_incorrect_mocks, prove the $10 mock condition, branch clocks, address wrapping and boundary marker. Reject altered transfers, PCs, holds and markers. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run BranchPacked_source_assertions_reject_wrong_mocks for this byte. Reject an early or missing direct capture and a wrong interrupt-delay bit through each eligible hold.
- `ac-bound-source-cases` In Branch_source_gates_match_clocked_cpu, prove the same $10 cases and assertions on the clocked CPU and physical bus. Include untaken, same-page, forward and backward crossing, signed and address boundaries, and held reads. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind BranchPacked_clocked_sequences_match_source for this byte. Match physical reads, selected capture, closing PCs and the delay bit during a held successor.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BPL-REL-001`.

## TEST-MOS6510-OP-BMI-REL-001 MOS 6510 $30 BMI source-leaf unit tests

**ID:** TEST-MOS6510-OP-BMI-REL-001

Exercise FR-MOS6510-OP-BMI-REL-001 with fixed source-derived rows and a separate clocked bus and branch double in C64BranchBusContractTests.CycleOwnership.cs. Retain the original two-VIC-II native capture cases.

### Acceptance criteria

- `ac-mock-controls` In Branch_source_assertions_reject_incorrect_mocks, prove the $30 mock condition, branch clocks, address wrapping and boundary marker. Reject altered transfers, PCs, holds and markers. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run BranchPacked_source_assertions_reject_wrong_mocks for this byte. Reject an early or missing direct capture and a wrong interrupt-delay bit through each eligible hold.
- `ac-bound-source-cases` In Branch_source_gates_match_clocked_cpu, prove the same $30 cases and assertions on the clocked CPU and physical bus. Include untaken, same-page, forward and backward crossing, signed and address boundaries, and held reads. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind BranchPacked_clocked_sequences_match_source for this byte. Match physical reads, selected capture, closing PCs and the delay bit during a held successor.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BMI-REL-001`.

## TEST-MOS6510-OP-BVC-REL-001 MOS 6510 $50 BVC source-leaf unit tests

**ID:** TEST-MOS6510-OP-BVC-REL-001

Exercise FR-MOS6510-OP-BVC-REL-001 with fixed source-derived rows and a separate clocked bus and branch double in C64BranchBusContractTests.CycleOwnership.cs. Retain the original two-VIC-II native capture cases.

### Acceptance criteria

- `ac-mock-controls` In Branch_source_assertions_reject_incorrect_mocks, prove the $50 mock condition, branch clocks, address wrapping and boundary marker. Reject altered transfers, PCs, holds and markers. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run BranchPacked_source_assertions_reject_wrong_mocks for this byte. Reject an early or missing direct capture and a wrong interrupt-delay bit through each eligible hold.
- `ac-bound-source-cases` In Branch_source_gates_match_clocked_cpu, prove the same $50 cases and assertions on the clocked CPU and physical bus. Include untaken, same-page, forward and backward crossing, signed and address boundaries, and held reads. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind BranchPacked_clocked_sequences_match_source for this byte. Match physical reads, selected capture, closing PCs and the delay bit during a held successor.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BVC-REL-001`.

## TEST-MOS6510-OP-BVS-REL-001 MOS 6510 $70 BVS source-leaf unit tests

**ID:** TEST-MOS6510-OP-BVS-REL-001

Exercise FR-MOS6510-OP-BVS-REL-001 with fixed source-derived rows and a separate clocked bus and branch double in C64BranchBusContractTests.CycleOwnership.cs. Retain the original two-VIC-II native capture cases.

### Acceptance criteria

- `ac-mock-controls` In Branch_source_assertions_reject_incorrect_mocks, prove the $70 mock condition, branch clocks, address wrapping and boundary marker. Reject altered transfers, PCs, holds and markers. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run BranchPacked_source_assertions_reject_wrong_mocks for this byte. Reject an early or missing direct capture and a wrong interrupt-delay bit through each eligible hold.
- `ac-bound-source-cases` In Branch_source_gates_match_clocked_cpu, prove the same $70 cases and assertions on the clocked CPU and physical bus. Include untaken, same-page, forward and backward crossing, signed and address boundaries, and held reads. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind BranchPacked_clocked_sequences_match_source for this byte. Match physical reads, selected capture, closing PCs and the delay bit during a held successor.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BVS-REL-001`.

## TEST-MOS6510-OP-BCC-REL-001 MOS 6510 $90 BCC source-leaf unit tests

**ID:** TEST-MOS6510-OP-BCC-REL-001

Exercise FR-MOS6510-OP-BCC-REL-001 with fixed source-derived rows and a separate clocked bus and branch double in C64BranchBusContractTests.CycleOwnership.cs. Retain the original two-VIC-II native capture cases.

### Acceptance criteria

- `ac-mock-controls` In Branch_source_assertions_reject_incorrect_mocks, prove the $90 mock condition, branch clocks, address wrapping and boundary marker. Reject altered transfers, PCs, holds and markers. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run BranchPacked_source_assertions_reject_wrong_mocks for this byte. Reject an early or missing direct capture and a wrong interrupt-delay bit through each eligible hold.
- `ac-bound-source-cases` In Branch_source_gates_match_clocked_cpu, prove the same $90 cases and assertions on the clocked CPU and physical bus. Include untaken, same-page, forward and backward crossing, signed and address boundaries, and held reads. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind BranchPacked_clocked_sequences_match_source for this byte. Match physical reads, selected capture, closing PCs and the delay bit during a held successor.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BCC-REL-001`.

## TEST-MOS6510-OP-BCS-REL-001 MOS 6510 $B0 BCS source-leaf unit tests

**ID:** TEST-MOS6510-OP-BCS-REL-001

Exercise FR-MOS6510-OP-BCS-REL-001 with fixed source-derived rows and a separate clocked bus and branch double in C64BranchBusContractTests.CycleOwnership.cs. Retain the original two-VIC-II native capture cases.

### Acceptance criteria

- `ac-mock-controls` In Branch_source_assertions_reject_incorrect_mocks, prove the $B0 mock condition, branch clocks, address wrapping and boundary marker. Reject altered transfers, PCs, holds and markers. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run BranchPacked_source_assertions_reject_wrong_mocks for this byte. Reject an early or missing direct capture and a wrong interrupt-delay bit through each eligible hold.
- `ac-bound-source-cases` In Branch_source_gates_match_clocked_cpu, prove the same $B0 cases and assertions on the clocked CPU and physical bus. Include untaken, same-page, forward and backward crossing, signed and address boundaries, and held reads. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind BranchPacked_clocked_sequences_match_source for this byte. Match physical reads, selected capture, closing PCs and the delay bit during a held successor.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BCS-REL-001`.

## TEST-MOS6510-OP-BNE-REL-001 MOS 6510 $D0 BNE source-leaf unit tests

**ID:** TEST-MOS6510-OP-BNE-REL-001

Exercise FR-MOS6510-OP-BNE-REL-001 with fixed source-derived rows and a separate clocked bus and branch double in C64BranchBusContractTests.CycleOwnership.cs. Retain the original two-VIC-II native capture cases.

### Acceptance criteria

- `ac-mock-controls` In Branch_source_assertions_reject_incorrect_mocks, prove the $D0 mock condition, branch clocks, address wrapping and boundary marker. Reject altered transfers, PCs, holds and markers. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run SuccessorFetch_source_assertions_reject_wrong_mocks with branch-not-taken, branch-same-page, branch-cross-page in C64AddressingCycleContractTests.SuccessorFetch.cs to reject a premature, missing, wrong-path or wrong-address successor fetch. Run BranchPacked_source_assertions_reject_wrong_mocks for this byte. Reject an early or missing direct capture and a wrong interrupt-delay bit through each eligible hold.
- `ac-bound-source-cases` In Branch_source_gates_match_clocked_cpu, prove the same $D0 cases and assertions on the clocked CPU and physical bus. Include untaken, same-page, forward and backward crossing, signed and address boundaries, and held reads. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind SuccessorFetch_clocked_sequences_match_source with branch-not-taken, branch-same-page, branch-cross-page to verify the committed CPU state, BA hold, and granted mapped read or direct capture at the selected successor. Bind BranchPacked_clocked_sequences_match_source for this byte. Match physical reads, selected capture, closing PCs and the delay bit during a held successor.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BNE-REL-001`.

## TEST-MOS6510-OP-BEQ-REL-001 MOS 6510 $F0 BEQ source-leaf unit tests

**ID:** TEST-MOS6510-OP-BEQ-REL-001

Exercise FR-MOS6510-OP-BEQ-REL-001 with fixed source-derived rows and a separate clocked bus and branch double in C64BranchBusContractTests.CycleOwnership.cs. Retain the original two-VIC-II native capture cases.

### Acceptance criteria

- `ac-mock-controls` In Branch_source_assertions_reject_incorrect_mocks, prove the $F0 mock condition, branch clocks, address wrapping and boundary marker. Reject altered transfers, PCs, holds and markers. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Run BranchPacked_source_assertions_reject_wrong_mocks for this byte. Reject an early or missing direct capture and a wrong interrupt-delay bit through each eligible hold.
- `ac-bound-source-cases` In Branch_source_gates_match_clocked_cpu, prove the same $F0 cases and assertions on the clocked CPU and physical bus. Include untaken, same-page, forward and backward crossing, signed and address boundaries, and held reads. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind BranchPacked_clocked_sequences_match_source for this byte. Match physical reads, selected capture, closing PCs and the delay bit during a held successor.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BEQ-REL-001`.

## TEST-MOS6510-OP-BRK-IMP-001 MOS 6510 $00 BRK source-leaf unit tests

**ID:** TEST-MOS6510-OP-BRK-IMP-001

Exercise FR-MOS6510-OP-BRK-IMP-001 in C64InterruptOpcodeContractTests and the Phase E interrupt boundary tests.

### Acceptance criteria

- `ac-mock-controls` In Brk_source_assertions_reject_wrong_mocks, require the $00 source-derived gate order and reject incorrect side effects, early register updates or hold behavior. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Exercise mapped and available direct packets, frame and vector holds, exact NMI cutoff and late pending NMI using Brk_source_assertions_reject_wrong_mocks.
- `ac-bound-source-cases` In Brk_source_gates_match_clocked_cpu, use the same $00 fixtures and assertions on real clocked execution and the physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind Brk_source_gates_match_clocked_cpu to the real interrupt line and verify NMI retention at the first handler opcode, with exact vector and mapped or packed fetch.
- `ac-interrupt-admission` Verify eligible and ineligible external IRQ and NMI transitions through the real interrupt admission boundary, including edge age, hold handling and the opcode-specific exceptions.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-BRK-IMP-001`.

## TEST-MOS6510-OP-CLI-IMP-001 MOS 6510 $58 CLI source-leaf unit tests

**ID:** TEST-MOS6510-OP-CLI-IMP-001

Exercise FR-MOS6510-OP-CLI-IMP-001 in C64InterruptOpcodeContractTests and the Phase E interrupt boundary tests.

### Acceptance criteria

- `ac-mock-controls` In Irq_flag_source_assertions_reject_wrong_mocks, require the $58 source-derived gate order and reject incorrect side effects, early register updates or hold behavior. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Exercise mapped and direct hold and marker timing using Irq_flag_source_assertions_reject_wrong_mocks, including NMI priority through the hardware entry fixtures.
- `ac-bound-source-cases` In Irq_flag_source_gates_match_clocked_cpu, use the same $58 fixtures and assertions on real clocked execution and the physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind Irq_flag_source_gates_match_clocked_cpu to both instruction fetch paths and Hardware_entry_matches_clocked_cpu to real priority and held-read timing.
- `ac-interrupt-admission` Verify eligible and ineligible external IRQ and NMI transitions through the real interrupt admission boundary, including edge age, hold handling and the opcode-specific exceptions.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-CLI-IMP-001`.

## TEST-MOS6510-OP-SEI-IMP-001 MOS 6510 $78 SEI source-leaf unit tests

**ID:** TEST-MOS6510-OP-SEI-IMP-001

Exercise FR-MOS6510-OP-SEI-IMP-001 in C64InterruptOpcodeContractTests and the Phase E interrupt boundary tests.

### Acceptance criteria

- `ac-mock-controls` In Irq_flag_source_assertions_reject_wrong_mocks, require the $78 source-derived gate order and reject incorrect side effects, early register updates or hold behavior. Run MappedFetch_source_assertions_reject_wrong_mocks and StockFetchCoverage_source_assertions_reject_wrong_mocks for this byte. Require the pinned fetch width and gate order, and reject extra accesses, wrong data, and incorrect readiness under BA. Exercise mapped and direct hold and marker timing using Irq_flag_source_assertions_reject_wrong_mocks, including NMI priority through the hardware entry fixtures.
- `ac-bound-source-cases` In Irq_flag_source_gates_match_clocked_cpu, use the same $78 fixtures and assertions on real clocked execution and the physical bus. Bind MappedFetch_clocked_sequences_match_source and StockFetchCoverage_clocked_sequences_match_source for this byte. Verify the actual shared-bus transfers or direct packet, the fetched bytes, and the closing CPU state under the granted and held slots. Bind Irq_flag_source_gates_match_clocked_cpu to both instruction fetch paths and Hardware_entry_matches_clocked_cpu to real priority and held-read timing.
- `ac-interrupt-admission` Verify eligible and ineligible external IRQ and NMI transitions through the real interrupt admission boundary, including edge age, hold handling and the opcode-specific exceptions.

Traceability includes `TR-CYCLE-001` and `FR-MOS6510-OP-SEI-IMP-001`.
