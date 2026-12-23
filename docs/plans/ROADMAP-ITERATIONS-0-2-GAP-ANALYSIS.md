# ViceSharp gap analysis for roadmap Iterations 0 through 2

Baseline: `develop` at `5fc02e0d409b8adedc2d8c03b529df2acb56e5b6`, as inspected on 2026-12-23. This report correlates the product roadmap, plan obligations, current source, retained evidence, and live QBrain completion flags. It is an analysis and handoff input. Coverage suggestions below are verification work against existing requirements.

## Findings at a glance

- **Iteration 0, Foundations.** The roadmap records a historical foundation milestone and lists no residual implementation task. Its original full acceptance gate was not rerun for this audit. The separate immutable-oracle Phase 0 is accepted in QBrain. [Roadmap](../Iteration-Roadmap.md#iteration-0-foundations-historical-milestone) · [Oracle preservation plan](PLAN-VICE-IMMUTABLE-001.md#phase-0-quarantine-and-preserve-the-existing-delta)
- **Iteration 1, C64.** Phase E accepted a defined C64 scope. Whole-machine parity and canonical native snapshot support still have open acceptance obligations. [C64 roadmap](../Iteration-Roadmap.md#iteration-1-c64-mvp) · [Phase E handoff](../../HANDOFF.md#2026-12-16-phase-e-acceptance)
- **Iteration 2, VIC-20.** Phase F accepted native-to-managed restore and deterministic continuation for supported PAL and NTSC checkpoints. Managed-to-native capture, canonical routing, round trips, and the full VIC-20 exit remain open. [VIC-20 roadmap](../Iteration-Roadmap.md#iteration-2-vic-20) · [Phase F handoff](../../HANDOFF.md#2026-12-22-phase-f-acceptance)
- **Immutable VICE oracle plan.** QBrain marks the first task accepted and the next two open. The later wrapper migration task is accepted. The order of those flags calls for evidence reconciliation before assuming the earlier tasks need new implementations. [Oracle plan](PLAN-VICE-IMMUTABLE-001.md)

## 1. C64 parity and native snapshot product completion

### C64-1. Reconcile the Phase E exit with the whole-machine parity requirements

**Evidence in hand.** Phase E accepted candidate `337c3a1a9f75984ed7317e66497267b56cc21b42`. Its independent review recorded AGREE, 100% accuracy, 100% completeness, 19 PASS, zero FAIL, and zero UNKNOWN. The scoped evidence includes opcode cases, native snapshot continuation, READY checkpoints, and selected workloads. The current source includes the C64 production restore bridge. [Phase E handoff](../../HANDOFF.md#2026-12-16-phase-e-acceptance) · [Verdict](../receipts/hv/20261216T160025-phase-e-exit-grok/verdict.md) · [C64 restore bridge](../../src/ViceSharp.Core/Snapshots/C64ViceSnapshotStateBridge.cs)

**Gap.** The roadmap calls for CPU, bus, VIC-II, CIA, SID, IEC/drive, tape, cartridge, input, timing and host coverage. Named Phase E cases do not establish this full matrix. QBrain still records `TR-CYCLE-001` in progress with **0/8** criteria satisfied, including `ac-ten-profile-frame-bus-parity`. The umbrella task for `REAL-C64-PHI2-AEC-001` remains open even though later evidence includes relevant Phase E coverage. The present Phase E handoff also records six reviewed C64 criteria as accepted. A criterion-by-criterion join is needed across these scopes and the currently displayed flags.

**Closure evidence.** Inventory each open owning FR/TR/TEST and its exact AC, target profile, workload, observable, evidence and remaining work. Start with the accepted Phase E artifacts and the current `TR-CYCLE-001` wording, including BA and PHI2 bus ownership as observed by pinned VICE. For any genuinely uncovered criterion, derive the expected behavior from pinned x64sc, prove the same assertions on valid mocks and discriminating wrong data, then bind the tests to ViceSharp. Include source-derived expectations and the exact first divergent half-cycle for relevant bus cases. Complete the roadmap-level workload set, including commercial software, Klaus Dormann coverage, audio, media, and deterministic save/load where identified by controlling requirements. Record platform applicability and obtain the required full exit suite and independent acceptance. [Roadmap exit](../Iteration-Roadmap.md#iteration-1-c64-mvp) · [CPU and bus plan](PLAN-PHASE-E-CPU-CYCLES.md)

### C64-2. Finish native capture, then canonical product routing

**Evidence in hand.** The public host recognizes native `.vsf` restore. Its capture method currently returns `vice-sharp.runtime-snapshot.v1` for the runtime snapshot path. A VICE writer entry point exists, but the product must first inject complete managed state into the matching native instance. [Capture and restore dispatch](../../src/ViceSharp.Host.InProcess/Services/SnapshotServiceHost.cs#L53) · [Native format](../../src/ViceSharp.Host.InProcess/Services/SnapshotServiceHost.Native.cs)

**Gap.** A user still cannot rely on native VICE format as the default for public host capture, protocol, desktop file saves, and quick or named slots. QBrain reports `FR-SNP-005` **1/9** satisfied and `TEST-SNP-002` **0/14** satisfied in the live record. Its VSF plan tasks for C64 production staging and complete C64 transfer are open despite the scoped Phase E evidence. Resolve the evidence-to-task discrepancy without reopening accepted C64 cases by default.

**Closure evidence.** Complete the reverse transfer and shared failure tests in VSF task 6, then exercise canonical routing and installed packaging in task 7. Preserve a single production snapshot route and explicit legacy import. Confirm no legacy fallback after native acquisition or write failure. Verify exact native format identifiers and cycle/payload agreement across host, protocol and desktop. Verify atomic quick and named slot behavior. Prove the win-x64 installed path with the prescribed native dependencies and license inventory and ROM exclusion. [Native writer](PLAN-VSFLOCKSTEP-001.md#slice-5-write-native-vsf-from-managed-c64-and-vic-20-state) · [Canonical product routing](PLAN-VSFLOCKSTEP-001.md#slice-6-make-native-vsf-the-canonical-product-snapshot-format)

## 2. VIC-20 capture, round trips, and product exit

### VIC20-1. Transfer managed state into VICE and write the native file

**Evidence in hand.** Phase F replayed **100,000 cycles** for each accepted PAL and NTSC READY and combined cartridge, tape, and drive restore checkpoint. The accepted Linux gates recorded 114,626 ordinary tests and 345 cumulative compatibility cases with no failures or skips. Grok returned AGREE, 99% accuracy, 99% completeness, 34 PASS, zero FAIL, and zero UNKNOWN. QBrain task 5 is done and the handoff records 19 scoped criteria accepted. [Phase F acceptance](../../HANDOFF.md#2026-12-22-phase-f-acceptance) · [VIC-20 production restore](../../src/ViceSharp.Host.InProcess/Services/SnapshotServiceHost.NativeVic20.cs) · [Final candidate evidence inventory](/mnt/dev/local/state/vice-sharp/phase-f-mos6502/phase-f-supported-vic20-final-review-inventory.json)

**Gap.** The accepted direction is xvic to ViceSharp. Complete state transfer in the reverse direction and native capture are live VSF task 6, currently open. A working VICE snapshot writer by itself cannot establish correctness of the imported state.

**Closure evidence.** Map every write-side field to the approved state manifest, including CPU and interrupt continuation, RAM and banking, VIC-I and VIA state, clock and audio, and represented cartridge, tape, IEC and drive state. The same writer group covers C64, including VIC-II, CIA and SID state. Test native acquisition after managed session lock release, complete import before the write call, exact failure and cancellation results, temporary-artifact disposal, and zero emitted payload on failure. Then demonstrate that stock xvic and x64sc each load their respective produced snapshot and resume for the required scope. Reuse the production adapters and VICE serializer. [Writer plan](PLAN-VSFLOCKSTEP-001.md#slice-5-write-native-vsf-from-managed-c64-and-vic-20-state) · [State coverage manifest](PLAN-VSFLOCKSTEP-001.md#state-coverage-manifest)

### VIC20-2. Prove bidirectional round trips and full xvic acceptance

**Gap.** The accepted Phase F scenarios do not cover the four mandated bidirectional round trips, full snapshot corruption and transaction behavior, or the roadmap's entire model, checkpoint, input, media, launcher/runtime and exit coverage. Stock VICE compatibility across the supported product paths remains a shared C64/VIC-20 outcome.

**Closure evidence.** Execute native → managed → native and managed → native → managed for both machines, including deterministic continuation and retained state checks. Exercise truncated, oversized, wrong-machine, missing/duplicate module, native read/write, state apply and cancellation cases according to the approved error contract. Verify no partial apply before validation, rollback after partial application, and prescribed faulted-session behavior if rollback fails. Where the envelope cannot determine corruption, defer the verdict to VICE as specified. Complete the VIC-20 roadmap coverage ledger, including PAL and NTSC profiles, inputs and declared media workflows, then execute the applicable cumulative gates with zero failed, skipped or aborted cases and obtain independent acceptance. [Final compatibility gates](PLAN-VSFLOCKSTEP-001.md#slice-7-bidirectional-round-trip-corruption-matrix-and-final-gates) · [VIC-20 roadmap exit](../Iteration-Roadmap.md#iteration-2-vic-20)

## 3. Immutable VICE oracle Phases 1 and 2

### ORACLE-1. Close the mock-contract acceptance record

**Evidence in hand.** The standalone contract suite recorded **82/82 passed**, zero failed, skipped or aborted, with native inventory unchanged. The plan records the original independent reviewer hitting quota before a verdict. Later wrapper and Phase E/F acceptance cover related but differently scoped tasks. [82-case receipt](../receipts/native-vice/20261008T070900-0500-phase1-mocks/full-tests-02-result.json) · [Phase 1 contract scope](PLAN-VICE-IMMUTABLE-001.md#phase-1-mock-validated-green-integrity-tests)

**Gap.** Live umbrella task 2 is open. All six test groups need a traceable assertion-to-AC record and an independent verdict for the approved scope. Current `FR-VICE-001` is completed **4/4**, which is a requirement disposition with a different scope from the task.

**Closure evidence.** Reconcile the 82-case receipt with the approved six groups, negative control behavior, native-independent project graph and unchanged pre/post inventory. Compare the Phase 1 historical AC wording with the live bus ownership criteria and use the approved current behavior for any new validation. Locate any qualifying follow-up review and recover its full verdict before commissioning another. If the pinned accepted evidence leaves holes, rerun the entire applicable mock-contract gate with exact TRX, before/after inventories and missing/invalid event controls. Retain original chronology and record any new result as new evidence. [AC-to-contract coverage](PLAN-VICE-IMMUTABLE-001.md#ac-to-contract-coverage)

### ORACLE-2. Close wrapper feasibility and legacy MAINCPU compatibility

**Evidence in hand.** The feasibility work recorded 38 mock cases and 77 combined adapter cases, scoped stock VICE monitor recovery, and successful external cycle-control experiments. Phase D later accepted wrapper migration and native-safe harness builds. The live legacy resume TR is completed **2/2**. Phase E and Phase F subsequently accepted specific half-cycle and restore gates. [Feasibility history](PLAN-VICE-IMMUTABLE-001.md) · [Phase D accepted scope](../receipts/handoff/HANDOFF.lockstep-plan.v3.md#2026-11-23-phase-d-acceptance)

**Gap.** Live umbrella task 3 remains open. Existing receipts need to be joined to each wrapper-feasibility obligation. Narrow successful checkpoint or clock probes do not by themselves establish full real/dummy CPU access classification, interrupt stage, stolen cycles, cycle-boundary control or every legacy module case. A retained stalled reset-boundary xvic probe needs explicit disposition from later evidence.

**Closure evidence.** For each required real observation, identify the exact pinned x64sc/xvic build, observer mechanism, event field and retained native evidence. Verify all original tracked source bytes and gitlink are unchanged and generated materialization artifacts are separately inventoried. For legacy `MAINCPU`, map v1.2 normalization to v1.3/v1.4 additions, v1.3 to v1.4 addition, and unchanged v1.4 through the supported external path. Verify following bytes and module ordering, plus fail-closed malformed inputs before native load. Run any missing full applicable proof and obtain a task-specific independent verdict. Identify a named blocker if immutable VICE cannot expose a required observation through an allowed mechanism. [Phase 2 exit](PLAN-VICE-IMMUTABLE-001.md#phase-2-wrapper-only-feasibility-proof)

## 4. Dependency order and evidence disposition

1. **Reconcile the records first.** Map accepted Phase D, E and F receipts to specific current task and AC identities. Classify each open record as evidence exists, acceptance missing, an actual implementation gap, or independently scoped work. The live VSF task sequence was Gate 0 done, tasks 2–4 open, task 5 done, and tasks 6–8 open. In particular, Phase D support for task 2 and Phase E support for tasks 3–4 should be reconciled before rerunning them. Task numbers here are the one-based QBrain implementation-task positions.
2. **Allow independent preparation.** The oracle evidence reconciliation, C64 coverage ledger and reverse snapshot field inventory can proceed in parallel as read-only work. After the source-derived checks and mock gates are ready, coordinate C64 and VIC-20 adapters against one shared writer contract. Use separately reviewable PRs and keep the shared route changes with an explicit owner.
3. **Sequence execution by dependency.** Native write for both models precedes canonical capture routing and installation checks. Bidirectional round trips and the final product gate follow routing. C64 and VIC-20 parity rows with no writer dependency can advance independently after their own prerequisites.
4. **Close only on matching evidence.** Use Linux for emulator-core validation and both supported environments for desktop changes per the workspace rule. Keep platform-specific integration selection explicit. Retain TRX, commands, exact revisions and hashes, per-model counts, raw traces and first divergence details. Catch failures with criterion-owned mock-first tests. Send the independent reviewer the full applicable gate evidence and persist the exact qualifying review before any done-state mutation.

## Live readback references

- `PLAN-VICEORACLE-001` — `req-20261223T192520Z-192d`.
- `PLAN-VSFLOCKSTEP-001` — `req-20261223T192522Z-62c7`.
- `FR-VICE-001` — `req-20261223T192734Z-7ab4`.
- `TR-CYCLE-001` — `req-20261223T192735Z-6a7e`.
- `FR-SNP-005` — `req-20261223T192737Z-7db0`.
- `TEST-SNP-002` — `req-20261223T192739Z-bbe6`.
- `TR-LOCKSTEP-VSF-001` — `req-20261223T192741Z-d27d`.
- `TR-VSFLOCKSTEP-RESUME-001` — `req-20261223T192743Z-99a0`.

The counts above describe live acceptance flags at readback time. The report did not rerun an emulator or alter any requirement, criterion, mapping or acceptance flag.
