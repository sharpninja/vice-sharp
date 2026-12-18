# TEST-Vice-Oracle: Immutable Native VICE Oracle Integrity Gates

## TEST-VICE-001: Immutable native VICE oracle integrity gates

**ID:** TEST-VICE-001  
**Priority:** Critical  
**Status:** Pending  
**Area:** VICE

### Condition

Verify that every native parity oracle uses the pinned unmodified VICE target and that wrapper-only integration fails closed when required target observations are unavailable.

### Acceptance Criteria

1. **AC1:** A clean-target preflight passes for the pinned `native/vice` commit, and a simulated dirty-target fixture is rejected before parity execution.
2. **AC2:** The wrapper integration test proves no tracked `native/vice` file changes across build and execution.
3. **AC3:** Oracle receipts prove native commit identity, clean tracked source, wrapper provenance, exact commands, and failed 0 skipped 0 for the claimed gate.
4. **AC4:** When a required real bus or timing observation is unavailable, the test fails at that first missing observation and does not substitute `PeekBus`, PC inference, fabricated data, or a modified native build.
5. **ac-ordered-reset-bus-extras.** Exercise correctly marked extra reads at ordinary and restored gates in a pinned reference window whose contract permits one transfer, and require an exact-gate failure. Compare the ordered physical reset reads in forced-mapped and default packed mode, including KERNAL, C64GS, and Ultimax. Reject a missing, reordered, or changed read. The packed mock also rejects a spurious mapped opcode or operand read. Compare the two cartridge profiles for the first 100,000 closing gates after reset.
6. **ac-ten-profile-frame-bus-parity.** Run the ten-frame physical bus comparison for all 12 no-cartridge profiles with both the forced-mapped reference and default packed fetch. Validate each pinned trace hash, exact gate and half-cycle counts, and ordered transfers through the final gate.
7. **ac-pieces-of-light-border-write-schedule.** Compare all 93 physical $D020 writes during the 58,968-clock Pieces of Light restore window through the public snapshot service. The shared assertion must reject wrong timing, wrong bytes, missing writes, and extra writes.

### Traceability

- Functional requirement: `FR-VICE-001`
- Technical requirement: `TR-VICE-ORACLE-001`
- Test suite: `C64ExactObserverContractTests`, `X64ScVariantLockstepTests.From_reset_observer_fields_match_pinned_x64sc_for_100000_clocks`, `X64ScVariantLockstepTests.From_reset_observer_fields_match_pinned_x64sc_for_ten_profile_frames`, `C64NativeRasterScheduleTests`

