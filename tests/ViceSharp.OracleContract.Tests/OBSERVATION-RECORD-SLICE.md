# Observation record contract (Phase C step 1)

Scope: the record an external wrapper reports for each half-cycle of the immutable VICE oracle, before any comparison. Mock-first; no validator, wrapper or C code exists yet. Serves FR-VICE-001 AC4, TR-VICE-ORACLE-001 AC3 and AC5, TEST-VICE-001 AC4.

## Fields (`ObservationWire`, all nullable)

1. `HalfCycle`: zero-based half-cycle index since the observed reset; malformed when negative.
2. `Phase`: `PHI1` or `PHI2`, exact case.
3. `Aec`: AEC line level.
4. `Ba`: BA line level.
5. `Access`: `read`, `write`, `idle` or `dummy`, exact case.
6. `Address`: 0 to 0xFFFF.
7. `Data`: 0 to 0xFF, required for every access kind. Missing data fails closed; it is never inferred, not even for idle half-cycles.
8. `InterruptMask`: VICE `enum cpu_int` pending mask from `vice/src/interrupt.h` (IK_NMI 1, IK_IRQ 2, IK_RESET 4, IK_TRAP 8, IK_MONITOR 16, IK_DMA 32, IK_IRQPEND 64), so 0 to 0x7F. The plan's "interrupt stage" is recorded in VICE's own representation instead of invented stage names.
9. `StolenCycle`: the CPU is held off the bus in this half-cycle.
10. `Clock`: VICE `CLOCK`, `uint64_t` in `vice/src/types.h`; the whole range is valid, so it can only be missing.

## Per-machine applicability and amendments (PLAN-OBSERVER-001 S4b, 2026-10-20)

- D15 (Payton, 2026-10-20T09:07, "Not applicable: constant 0"): the VIC-20 has no BA line and its CPU core carries no BA state (`vic20cpu.o` lacks `maincpu_ba_low_flags`; VICE `vic20cpu.c` 43 `CLK_INC` calls `vic_cycle` with no bus arbitration), so xvic records carry `Ba` 0, `Aec` 1 and `StolenCycle` 0 as constants under this table; x64sc records carry the real values (`Ba` from the flags `vicii_cycle` returns, `StolenCycle` from the wrapped `vicii_steal_cycles`).
- A1 (proposed 2026-10-20T09:28; approved by Payton 2026-10-20T10:40, "Approve A1"): on PHI1 the CPU is off the bus, so `Access` is `idle` and `Address` is 0 under this table; `Data` is the PHI1 bus value VICE exposes (`vicii_read_phi1()` on x64sc, `vic.vbuf` on xvic). A PHI2 record for a cycle without a CPU access (a stolen cycle, or VICE's own non-cycle reset reads) is `idle` with an empty `Data` column, which fails closed as `Missing:Data` and is counted by the trace validator, never filled in.
- A2 (amended by Payton on 2026-11-24, "Amend A2 to match VICE"): x64sc `Aec` is low on PHI1. On PHI2 it is high while BA is high or the pinned VIC-II prefetch count is positive. It is low when BA is low and that count is zero. Sample `vicii.prefetch_cycles` after `vicii_cycle()`. VICE uses the first three BA-low clocks as warning clocks and restores the countdown from snapshots. BA and the stolen flag are independent observations. [Phase E A2 plan](../../docs/plans/PLAN-PHASE-E-A2.md).
- Historical A2 (approved 2026-10-20 at 10:40 local): the observer derived AEC from a separate BA history and set it low on the third BA-low clock. Historical captures and their hashes preserve that formula. The retained display-on x64sc capture revealed eight stack writes with AEC labeled low one clock early.

## Decisions

A validator returns the shared `Decision`: accepted at the record's half-cycle, or rejected with `Missing:<Field>` or `Malformed:<Field>` and the record's half-cycle (null when `HalfCycle` itself is missing).

## Mock gate (`ObservationRecordContractTests`)

10 valid records, 10 missing-field controls, 13 malformed-value controls, 10 lenient-validator controls (accepting a missing field must fail), 10 wrong-field-name controls, and a coverage guard. `ProveDecision` additionally rejects a flipped acceptance, a wrong reason and a wrong half-cycle for every case. Real binding comes in Phase C steps 2 to 4 with the same fixtures and assertions.
