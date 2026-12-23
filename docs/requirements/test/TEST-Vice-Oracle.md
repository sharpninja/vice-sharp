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

8. `ac-vic20-startup-reset-order`. For PAL and NTSC, apply the same ordered startup assertion to a scripted pinned-VICE observation and the managed VIC-20 board with mapped fetches. Reject a missing second reset, wrong clock, cleared X on the second opcode fetch, and a missing, extra, reordered, wrong-direction, or wrong-byte reset-group transfer. Use portable KERNAL fixture bytes for the managed test. The product contract is TR-SYSTEM-CORE-001/ac-vic20-startup-reset-order.

9. `ac-vic20-seeded-power-up-ram`. Verify TR-DET-001/ac-vic20-seeded-power-up-ram on PAL and NTSC. Use independent pinned seed-1 RAM and continuation fixtures for the mock gate, including wrong initial bytes, wrong stream order, an erroneous extra same-clock fill, and loss of continuation on restore. Apply the same assertions at the managed board boundary and compare the real xvic mapped read of $0338 at its original clock.

10. `ac-vic20-live-via-timer1-interrupt`. Against independent pinned xvic observations, exercise separate VIA1 Timer 1 NMI and VIA2 Timer 1 IRQ on PAL and NTSC. Use the same expectations with scripted observations before binding the managed machine. Reject an early source stamp, early admission, an ordinary access substituted for a dummy, an omitted second dummy, early stack writes, wrong vector bytes or direction, early or late I publication, and incorrect handler or interrupted PC. Verify the full ordered entry from the first regular mapped fetch through the handler fetch. Product contracts: FR-VIC20-003 and TR-SYSTEM-CORE-001, ac-vic20-live-via-timer1-interrupt.

### Traceability

- Functional requirement: `FR-VICE-001`
- Technical requirement: `TR-VICE-ORACLE-001`
- Test suite: `C64ExactObserverContractTests`, `X64ScVariantLockstepTests.From_reset_observer_fields_match_pinned_x64sc_for_100000_clocks`, `X64ScVariantLockstepTests.From_reset_observer_fields_match_pinned_x64sc_for_ten_profile_frames`, `C64NativeRasterScheduleTests`

