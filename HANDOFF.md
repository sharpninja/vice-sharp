# ViceSharp handoff

## 2026-12-22 Phase F acceptance

The public VIC-20 native restore path is accepted for the supported snapshot
configurations. PAL and NTSC each matched pinned xvic for 100,000 cycles
after READY restore and after a combined cartridge, tape, and drive restore.
The final Linux gates passed 114,626 ordinary tests and 345 cumulative
compatibility cases with zero failures or skips.

Independent Grok review returned AGREE at 99% accuracy and 99% completeness,
with 34 PASS, 0 FAIL, and 0 UNKNOWN. QBrain reviewer turn 143225 contains the
full verdict. PLAN-VSFLOCKSTEP-001 task 5 and 19 scoped acceptance criteria
were verified after update. The next native snapshot task is managed-to-VICE
state transfer for native VSF capture.

## 2026-12-16 Phase E acceptance

Phase E is accepted at `337c3a1a9f75984ed7317e66497267b56cc21b42`.
Grok 4.7 High returned **AGREE** at 100% accuracy and 100% completeness with
19 PASS, 0 FAIL, and 0 UNKNOWN. Task 5 passed 12 of 12 checks. Tasks 1 through 4
had no regressions. The continuation completed both plan reads on the same
immutable packet. Codex verified the full verdict byte for byte in the parent
session log and read back Task 5 completion, Phase E acceptance, and all six
reviewed C64 criteria in QBrain. The umbrella plan remains open for later work.

- [Final verdict](docs/receipts/hv/20261216T160025-phase-e-exit-grok/verdict.md)
- [Full plan read coverage](docs/receipts/hv/20261216T160025-phase-e-exit-grok/plan-read-coverage.json)
- [QBrain acceptance readback](docs/receipts/hv/20261216T160025-phase-e-exit-grok/phase-e-final-acceptance-readback.json)
- [Exact final Linux evidence index](/mnt/dev/local/state/vice-sharp/phase-e-forward-exit-index-20261216T142326.json)

The post-acceptance DRY audit covers chip execution, snapshot and Host restore,
and tests and selectors. The restore and fixture remediation is local commit
`2259ae87`. The same 46 managed cases passed before and after the edits, plus
28 native C64 cases and both VIC-20 cases after the edits. The chip findings
remain recorded for follow-up.
[DRY remediation and test evidence](docs/receipts/phase-e-dry-audit-337c3a1a/restore-remediation.md)

The read-only integration preview
at `337c3a1a` has the same 38 conflicts against `origin/develop`
`da032b9a1dda64687140aa78a3d924906d9947dc`. The integration worktree and PR
ownership and build prerequisites are documented. Preserve the accepted
candidate and its evidence through integration and cleanup.
[Current integration preview](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/develop-integration-preview-337c3a1a-da032b9a.json)
[PR ownership](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/develop-integration-pr-ownership.md)

## 2026-12-16 Phase E checkpoint

The Phase E exit remains open. The reviewed candidate is
`ae4baae1ef7265f14c7a25ce59c37c27fb0b0c63`, a test-only child of
`e9de7fa936408eac7a5faaf3b76d6cb90ac69fff`. Pinned VICE remains
`cc67418cba58e71d8e70fd353e9de47199ad2075`.

- The Linux ordinary suite passed 59,880/59,880 on the child. Host integration
  passed 108/108 and build tests passed 116/116. Retained native evidence on the
  parent includes 54,213 opcode cases, 298 cumulative snapshot cases, two
  scheduled READY comparisons, 314 Lorenz matches and six workload matches.
  The two earlier pacing failures and the 19-case focused warp run stay in the
  evidence. [Exit inventory](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/exit-current-inventory-20261216T061400.json)
- Grok on LAB-OMARCHY returned **DISAGREE**, 88.24% accuracy, 100% reported
  completeness, 45 PASS, 6 FAIL and 0 UNKNOWN. It closed E4.F4 and E5.F2 and
  found no regression in Tasks 1 and 3. Tasks 2, 4 and 5 stayed open. The six
  remaining findings are E2.F1, E4.F1, E4.F2, E5.F1, E5.F3 and X.F1. The
  reviewer reported that it did not read the middle of both plans end to end.
  [Verdict](docs/receipts/hv/20261216T064702-phase-e-exit-grok/verdict.md)
- The holistic follow-up read both plans end to end and returned **DISAGREE**
  at 88.24% accuracy and 100% completeness, with the same 45 PASS, 6 FAIL,
  and 0 UNKNOWN. The review omitted the separately staged six-workload
  result from its evidence conclusion. The pinned current source join and
  raw workload result are reconciled in the follow-up receipt.
  [Holistic verdict](docs/receipts/hv/20261216T070426-phase-e-exit-grok/verdict.md)
  · [Workload reconciliation](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/holistic-verdict-workload-reconciliation.md)
- The approved prospective recovery preserved the historical record and the
  98/98 gate. Grok counted all six historical findings in the current verdict.
  Apply the established HV scope rules using current plan obligations and
  exact authority. Preserve the original verdicts and every finding, and
  require the qualified independent verdict before changing Phase E
  acceptance. The DRY audit follows acceptance and precedes Phase F.
  [Recovery decision](docs/receipts/phase-e-resume/20261212T174819/prospective-recovery-operator-decision.json)
  · [Current prerequisite order](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/prospective-prerequisite-order.json)
- The prospective test-only follow-up is `6ec1210571d98cce4bb6af9a2b775b460ff973c2`.
  It strengthens the R9 wait and resumed-fetch assertions and the cold VIC-II
  PHI2 latch assertions. All 10 mock cases finished before the 10 bound cases.
  Both sets passed across the two PAL boards. The full gate set and independent
  review are pending for the follow-up.
  [Focused test and commit evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/forward-cpu-vicii-evidence-freeze.json)
- The next local commit, `bf86fcf1e171fd0481ba628b04e15c2ef5dca53b`, checks
  the exact C64 reader-unit roster, including 18 mandatory units and the
  optional `EVENT` unit. One scripted case and both fixture-bound cases passed
  after the absent stock snapshots were staged and verified against the
  manifest. The follow-up also corrects the description of current restore
  order. The evidence is limited to classification and mapping.
  [VSF test and commit evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/forward-vsf-manifest-freeze.json)
- Current local candidate `c3c6502a4ccfec85fb7893bf1bb6d12e55788d6a` adds
  live state assertions for nine more C64 restore boundaries. Five scripted
  cases passed before six bound cases passed. The source commit changes tests
  only. Linux passed 59,885 ordinary cases, including six pacing cases,
  108 host integration cases, 116 build cases, and all 298 cumulative native
  snapshot cases at this head. The current ordinary report carries all
  54,213 accepted opcode cases. Phase E remains open for independent review.
  [Final gate inventory](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/forward-exit-inventory.json)
  [Stage evidence and scope](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/forward-restore-stage-coverage.md)
- The forward exit review of `c3c6502a` returned **DISAGREE**, 88.24% accuracy,
  100% completeness, 45 PASS, 6 FAIL, and 0 UNKNOWN. It recorded no regression
  in Tasks 1 or 3. It cited the earlier evidence map for two claims about the
  current snapshot tests. The current Git blobs and raw reports verify the
  mandatory flag checks and the nine extra live stage observations. The new
  crosswalk joins each Task 2 transaction scenario to its exact mock and bound
  result. All historic findings and the independent acceptance requirement
  remain in force. [Forward verdict](docs/receipts/hv/20261216T085800-phase-e-exit-grok/verdict.md)
  [Verified reconciliation](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/forward-exit-verdict-reconciliation.md)
- The subsequent independent review of the same candidate returned **DISAGREE**,
  96.08% accuracy, 100% completeness, 49 PASS, 2 FAIL, and 0 UNKNOWN. Tasks 2
  and 4 each received **AGREE** at 100% accuracy and completeness, with 6/6
  and 11/11 passing checks respectively. Both task completions were verified
  in QBrain. The remaining review findings were `X.ORD` and `E5.F3`.
  [Verdict](docs/receipts/hv/20261216T092400-phase-e-exit-grok/verdict.md)
  [QBrain task readback](docs/receipts/hv/20261216T092400-phase-e-exit-grok/accepted-cpu-task-readback.json)
- The `X.ORD` evidence now includes all 59,885 current ordinary cases from
  13 raw reports and a separate exact join for all 54,213 accepted opcode
  cases. The ledgers carry method, display name, and current run and case
  identities. They are ready for independent review. Task 5 still needs
  evidence for each mandatory restore field and each in-flight pipeline
  state imported or proven equivalent to pinned VICE.
  [Current case ledger verification](/mnt/dev/local/state/vice-sharp/phase-e-forward-case-ledger-20261216T094400/result.json)
- The forward worktree now has local commit `9a3a0189`. It restores the normal
  PAL VIC-II raster canvas and its independent cursor, preserves the complete
  continuation on admitted VIC-II 1.x minors, and preserves both CIA timers'
  live START state from the loaded timer words. The grouped run
  passed nine mocks before production edits and 29 bindings afterward, with
  zero failures or skips. Both 100,000-cycle READY windows passed again.
  Remaining work includes active CIA2 TOD and IRQ witnesses, first-close CIA
  serial comparison, and the complete pre-clock VIC-II field proof.
  [Focused runs and commit](/mnt/dev/local/state/vice-sharp/phase-e-forward-stages-20261216T101549/forward-c64-mandatory-field-freeze.json)
  [Task 5 field evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/e5-f3-mandatory-c64-forward-work.md)
- The next local commit, `be48119c`, aligns the CIA serial restore deadline
  and Timer A dispatch with exact pinned VICE closing clocks. It also adds
  pre-clock VIC-II field checks and active CIA2 TOD and interrupt witnesses.
  Nine mocks passed before implementation. The first production run passed
  20 of 22 and exposed a one-clock early Timer A serial event on both PAL
  models. The corrected run passed all 22 with zero failures or skips.
  The full exit gates and independent Task 5 verdict remain open.
  [Focused runs and commit](/mnt/dev/local/state/vice-sharp/phase-e-forward-stages-20261216T104553/forward-c64-mandatory-field-freeze.json)
- Commit `c711b1bb` adds 23 exact CIA1, CIA2 and VIC-II test mappings to the
  restore manifest and plan. All original fixture pins and the module order
  still match. [Traceability freeze](/mnt/dev/local/state/vice-sharp/phase-e-forward-stages-20261216T104553/field-traceability-freeze.json)
- Stock VICE saved and reloaded a warm VIC-II reset window on both PAL
  models with current flags zero and retained draw flags `$00498500`.
  The current ViceSharp candidate rejects that pair. The pending regression
  criterion is `TR-LOCKSTEP-VSF-001/ac-c64-native-vic-reset-cycle-flags`,
  mapped to `TEST-SNP-002`. A second fixture confirms a CIA2 Port B pulse
  through the first guest read. Commit `fe3e2872` repairs the VIC-II
  restore and records both witnesses. All 12 mocks passed before the
  production edits. The first production group passed 11 of 13. Both
  remaining results reached the right CIA2 value and clock, then sampled
  PC before the instruction committed. The corrected adapter preserved
  the expected clock and all 13 production bindings passed, including
  both PAL READY windows.
  [Focused runs and commit](/mnt/dev/local/state/vice-sharp/phase-e-forward-stages-20261216T112730/reset-window-freeze.json)
  [VIC-II witness](docs/receipts/phase-e-task5-vicii-reset-window-20261216/REPORT.md)
  [CIA2 witness](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/cia2-portb-stock-20261216T171320Z/README.md)
- The first ordinary run at `fe3e2872` passed 59,920 of 59,921 cases. Its
  251% live-audio case measured 185.0% against the 200% minimum. The same
  six-case pacing group measured 193.9% on `fe3e2872` and 196.9% on the
  earlier `ae4baae1` build. Both sampled workers spent over 96% of the
  window on CPU. All six pacing cases passed at the start of the unchanged
  ordinary retry. At the same revision all 59,921 ordinary cases passed
  with zero failures or skips. The exact roster adds 36 planned cases and
  joins all 54,213 accepted opcode cases without duplicates or misses.
  Traceability shows the same 1,076 historical exception IDs. The final
  cumulative snapshot gate passed 298 cases across 71 reports with the
  exact prior case roster. Eight separate native cohorts also matched their
  exact prior rosters with 192 passing results.
  [Paired pacing evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/pacing-fe3e2872-paired-control.json)
  [Ordinary result](/mnt/dev/local/state/vice-sharp/phase-e-forward-ordinary-20261216T113814/result.json)
  [Case ledger](/mnt/dev/local/state/vice-sharp/phase-e-forward-case-ledger-20261216T113814/result.json)
  [Cumulative gate](/mnt/dev/local/state/vice-sharp/phase-e-forward-cumulative-20261216T114400/result.json)
  [Separate native gates](/mnt/dev/local/state/vice-sharp/phase-e-forward-native-exit-20261216T114400)
  [Runtime results](/mnt/dev/local/state/vice-sharp/phase-e-current-lorenz-workloads-20261216T114400/lorenz314/results.jsonl)
- All 314 Lorenz cases matched the pinned VICE exit results, and six
  workloads matched, including both zero-difference PAL images. Both child
  processes exited 0. The original wrapper stopped on extra stream-copy
  return values. The independent join verified the child receipts, case
  identities, and 384 private execution files, preserving the failed wrapper
  summary.
  [Runtime verification](/mnt/dev/local/state/vice-sharp/phase-e-forward-runtime-20261216T114400.json)
- The host run on `fe3e2872` failed nine of 108. The eight ownership rows
  called the live VIC-II renderer a retained prior object. The XML convention
  check identified 16 incomplete method comments. The grouped repair
  passed all 108. Each of the eight rows still tracks the separate owned
  frame and canvas arrays. Local commit `337c3a1a` contains seven test files
  and no product code changes. Its final Linux gates and independent review
  remain in progress.
  [Failed host gate](/mnt/dev/local/state/vice-sharp/phase-e-forward-host-20261216T114400/result.json)
  [Passing grouped gate](/mnt/dev/local/state/vice-sharp/phase-e-forward-host-20261216T141224/host-convention-freeze.json)
- On `337c3a1a`, all 59,921 ordinary cases passed and all 54,213 accepted
  opcode identities matched. Traceability retained the existing historical
  exception set. After that exact join, the cumulative gate passed all
  298 cases across 71 reports. Eight native cohorts passed 192 results
  with their prior rosters. Runtime assembly hashes differ from the earlier
  run. The fresh runtime first stopped on the predecessor launcher hash,
  before executing any cases. The updated packet pins the current launcher.
  Four independent Lorenz ranges completed under run `20261216T150020`.
  The exact join found all 314 exit matches. The six workloads also passed,
  including both zero-difference PAL images. The final Host gate passed
  108 cases on the same commit. Build and independent review remain open.
  [Current ordinary and opcode ledger](/mnt/dev/local/state/vice-sharp/phase-e-forward-case-ledger-20261216T141510/result.json)
  [Current cumulative gate](/mnt/dev/local/state/vice-sharp/phase-e-forward-cumulative-20261216T142326/result.json)
  [Current native cohorts](/mnt/dev/local/state/vice-sharp/phase-e-forward-native-exit-20261216T142326)
  [Final runtime join](/mnt/dev/local/state/vice-sharp/phase-e-forward-runtime-20261216T150020.json)
  [Final Host result](/mnt/dev/local/state/vice-sharp/phase-e-forward-host-20261216T142326/result.json)
- The current QBrain readback confirms Tasks 1–4 are accepted, Task 5
  remains open, and the six C64 field criteria are pending. The full-plan
  reads map shared requirements to regression checks for earlier tasks.
  [Current task states](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/final-live-task-states-fe3e2872.json)
  [CPU plan read](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/cpu-plan-preflight-fe3e2872-20261216T114704.md)
  [Native snapshot plan read](docs/receipts/phase-e-task5-prehv-plan-read-20261216/REPORT.md)
- The simulated merge of `fe3e2872` into live `origin/develop` at `da032b9a`
  found the same 38 conflict paths. Each path has one owner across seven
  proposed PR groups. Refresh `develop` before integration. Keep the current
  worktrees and retained evidence available for follow-up review.
  [Current merge preview](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/develop-integration-preview-fe3e2872-da032b9a.json)
  [PR ownership](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/develop-integration-pr-ownership.md)

## 2026-12-15 Phase E checkpoint

The Phase E goal is active. Resume in `.worktrees/phase-e-c64` on
`codex/phase-e-c64`, based on `34a630e1693b5fe3b3c79b689098d4bf77c9fa92`.
The candidate includes the tested worktree changes. Pinned VICE remains
`cc67418cba58e71d8e70fd353e9de47199ad2075`.

- Grok on LAB-OMARCHY returned **AGREE**, accuracy 99%, completeness 98%, for
  the MOS 6510 opcode prerequisite. QBrain readback confirmed 1,352 FR
  criteria and 589 TEST criteria across 512 records.
  [Opcode acceptance](docs/receipts/hv/20261215T164623-phase-e-opcode-grok/opcode-acceptance-verified.json)
- After opcode acceptance, Linux passed all 54 reset and live-register cases
  and both 100,000-cycle public READY restores for MOS6569 and MOS8565. The
  result includes raw TRX paths and source, binary, and native input checks.
  [Lockstep evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/lockstep-runtime-20261215T173225.json)
- The current trace draft links 40 Lorenz CIA interrupt programs and 71
  undocumented-opcode programs to their exact current criteria. The trace
  ledger lists five remaining snapshot rows. Task and criterion dispositions
  still require their own applicable acceptance evidence.
  [Trace draft receipt](docs/receipts/phase-e-resume/20261212T174819/phase-e-plan-reconciliation/lorenz-trace-draft-20261215T174008/trace-readback.json)
- The cumulative snapshot gate through VSF Task 3 passed all 295 cases with
  zero failures and skips. The 71 raw TRX files match the prior passing case
  roster. The source, binaries and native inputs retained their hashes.
  [Cumulative roster](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/cumulative-roster-20261215T173842.json)
- The Gate 0 audit identified two stale shim references in `TEST-SNP-002`.
  QBrain confirmed the two revised criteria and their unsatisfied flags. The
  matching plan and test documentation were applied after the terminal source
  check.
  [QBrain readback](docs/receipts/phase-e-resume/20261212T174819/vsf-gate-zero-20261215T172933/runtime-test-contract-20261215T175123/result.json)
  · [Applied documentation](docs/receipts/phase-e-resume/20261212T174819/vsf-gate-zero-20261215T172933/runtime-test-contract-20261215T175123/candidate-docs-applied.json)
- The immutable local review commit is
  `80cfea5de1d91d0280b6ad31ec29423bb367db9b` on
  `codex/phase-e-immutable-20261215T182040`. Grok's Gate 0 review of its
  parent returned **DISAGREE**, 97.92% accuracy and 100% completeness,
  with 47 PASS, 1 FAIL and 0 UNKNOWN. The one finding was contradictory
  requirement status prose. The follow-up commit updates four
  documentation files to match all six current QBrain statuses. The re-review
  returned **AGREE**, 100% accuracy and 100% completeness, with 48 PASS,
  0 FAIL and 0 UNKNOWN. QBrain readback confirms that Gate 0 is done and the
  parent VSF plan and its other task states were preserved.
  [Previous verdict](docs/receipts/hv/20261215T181020-phase-e-vsf-gate-zero-grok/verdict.md)
  · [Commit receipt](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-immutable-20261215T182040/result.json)
  · [Gate 0 verdict](docs/receipts/hv/20261215T182131-phase-e-vsf-gate-zero-grok/verdict.md)
  · [Gate 0 task readback](docs/receipts/hv/20261215T182131-phase-e-vsf-gate-zero-grok/todo-gate-zero-readback.json)
- The Phase E exit inventory pins 104 raw test reports and the evidence for
  17 prior review findings. The supplemental run passed all 64 cases,
  including the expanded READY-state, interrupt, and physical raster checks.
  [Exit inventory](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/exit-raw-trx-inventory-20261215T182338.json)
  · [Supplement result](</mnt/dev/local/state/vice-sharp/phase-e-supplement-reviewed-20261215T181139/result.json>)
- Grok on LAB-OMARCHY returned **DISAGREE** for the Phase E exit, 84.31%
  accuracy and 100% completeness, with 43 PASS, 8 FAIL and 0 UNKNOWN.
  Tasks 1 and 3 each received **AGREE** at 100% accuracy and completeness.
  Tasks 2, 4 and 5 received **DISAGREE**. The verdict preserved E2.F1,
  E4.F1, E4.F2, E5.F1, E5.F3 and X.F1 as historical findings. It also
  cites the opcode ledger denominator (E4.F4) and missing READY-window
  assertions (E5.F2).
  [Phase E exit request](docs/receipts/hv/20261215T183450-phase-e-exit-grok/request.jsonl)
  · [Phase E response stream](docs/receipts/hv/20261215T183450-phase-e-exit-grok/response.jsonl)
- QBrain readback confirms Phase E Task 1 is done and Task 3's acceptance is
  recorded on `PLAN-VICBA-001`. The broader VIC-II plan stays open.
  [Task readback](docs/receipts/hv/20261215T183450-phase-e-exit-grok/task-acceptance-readback.json)
- An exact join of the opcode criterion ledger to the passing raw TRX
  reconciled E4.F4. The 49,892 `VerifiedRows` identities are a subset of
  the 50,564 ledger identities. `HardwareReuRows` and `LifecycleRows` supply
  the 672 additional identities after deduplication. All 54,213 required
  selector identities still resolve to one passing raw result each.
  [Opcode ledger reconciliation](docs/receipts/hv/20261215T183450-phase-e-exit-grok/opcode-ledger-count-reconciliation.json)
- Task 2's twenty original CPU regressions now have an exact direct join to
  the current ordinary raw TRX. Every result passed and resolved to the
  same fully qualified test method. E2.F1's historical chronology remains open.
  [Task 2 roster](docs/receipts/hv/20261215T183450-phase-e-exit-grok/task-two-regression-roster.json)
- For E5.F2, the debugger observer captured 100,000 closing gates per model
  from pinned x64sc for MOS6569 and MOS8565. The focused mock passed and
  rejects each of the ten perturbed VIC-II latch and CIA deadline values.
  Both public restores then passed the new VIC-II latch, CIA deadline, and
  exact physical bus comparisons at all 100,000 clocks per model.
  [Native capture](TestResults/phase-e-ready-observer-probe-20261215T185852/result.json)
  · [Mock gate](TestResults/phase-e-ready-scheduled-mock-20261215T190708/result.json)
  · [Public restore results](TestResults/phase-e-ready-scheduled-public-20261215T191430/result.json)
  · [Source and test contract](docs/receipts/hv/20261215T183450-phase-e-exit-grok/ready-continuation-follow-up.md)
- Local follow-up candidate `945c3a0d5747797416bb8985daa41fba18c3808f`
  adds only the scheduled continuation test file to the exit-reviewed
  candidate. The freeze verified 2,083 pre-existing authored paths and
  matched the compiled harness to both focused public runs. The ordinary Linux
  gate failed the 251% pacing case at 161.5%. The other 58,969 harness cases
  outside the pacing run passed. A focused rerun failed five of six pacing
  cases. The pinned predecessor control failed three of six, including the
  251% case. These runs establish the shortfall on both revisions. The
  underlying cause still needs evidence.
  [Follow-up candidate](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/result.json)
  · [Ordinary gate](</mnt/dev/local/state/vice-sharp/phase-e-ordinary-20261215T192900-ready-followup/result.json>)
  · [Focused pacing](TestResults/phase-e-ready-pacing-20261215T193600/result.json)
  · [Pacing control](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/pacing-control.md)
- The follow-up raw harness report independently matched all 54,213 passing
  opcode test identities and definition methods. The cumulative VSF gate
  passed all 295 cases with zero failures and skips on the same follow-up.
  The 71 raw TRX files match the prior passing roster. The evidence stage
  carries the failed ordinary gate and the passing opcode and READY evidence.
  [Opcode join](</mnt/dev/local/state/vice-sharp/phase-e-ordinary-20261215T192900-ready-followup/opcode-selector-readback.json>)
  · [Cumulative roster](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/cumulative-roster.json)
  · [Evidence stage](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/evidence-stage-20261215T202300.json)
- Scheduler accounting recorded 3.937 CPU seconds of the 4.011 sampled
  seconds on the failing 251% worker, with 0.021 seconds of runnable wait.
  A separate profile confirmed that the worker selects vsync and spends most
  samples advancing emulation. See the pacing control for the active
  SystemClock, VIC-II, and SID sample counts.
- A bit-exact SID FIR experiment passed its mock and production assertion
  bindings. The unchanged 251% test measured 152.1% on the original build
  and 140.6% with the experiment. Reversing the run order measured 169.2%
  with the experiment and 168.8% on the original. All four fell short of
  200%. The original SID source is restored and hash-verified against
  `945c3a0d`. The experiment and four raw test reports are retained.
  [FIR trial](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/fir-pacing-trial/result.json)
- A separate diagnostic ran the original Linux host for four four-second
  windows per setup. With a verified SDL dummy sink, rates ranged from
  151.34% to 175.78%. With no sink, rates ranged from 147.31% to 203.94%.
  The late windows still varied substantially. These measurements leave
  audio and host load as possible contributors and do not clear the gate.
  [Dummy sink](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/fir-pacing-trial/phase-e-warmed-pacing-20261215T204750-Dummy.json)
  · [No sink](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/fir-pacing-trial/phase-e-warmed-pacing-20261215T204810-Silent.json)
- On the retained Linux binaries with a verified SDL dummy sink, both
  orderings of the pacing control stayed below 200% in every window. Peaks
  were 129.69% with the limiter, 163.60% in host warp, and 179.00% stepping
  the machine directly. Pinned x64sc measured 194.33% limited and 516.66%
  uncapped from startup through a native cycle-limit stop. The timings use
  different windows and host CPU pressure varied. The managed direct loop
  was also slow, so changing the host regulator alone has no demonstrated path
  to the required rate.
  [Matched setup and raw timings](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/clock-ceiling/diagnostic-index.json)
- The experimental clock dispatcher hint preserved the scripted callback
  sequences in both configurations. The two unchanged pacing pairs measured
  147.9% → 188.0% and 156.6% → 151.0% in original-first and experiment-first
  order. The hint is a local experiment. Every result remains below 200%.
  [Clock trial](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/clock-specialization/result.json)
- `TR-AUDIO-SPEED-001` owns a verified cadence discrepancy. At a 251%
  limiter and a 44,100 Hz output device, pinned VICE configured reSID at
  17,569 Hz. The managed SID uses its 200% cap, which schedules about 22,050
  samples per emulated second while the live output leaf is suspended.
  `TR-AUDIO-WARP-001` owns that leaf suspension. The cadence difference
  increases scheduled convolution work by about 25.5% at this setting.
  Its effect on host throughput still needs proof. The native dummy backend
  logged overflow, so the startup rates do not compare equal audio work.
  [Source and runtime cadence evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-cadence/comparison.json)
- The worktree now derives the fixed-point SID cadence from VICE's integer
  engine rate. The new criterion `TR-AUDIO-SPEED-001/ac-vice-limited-sid-cadence`
  is pending. The mock rejected the old cap and wrong fixed-point steps.
  The production group passed 13/13 across both SID models, the live
  resampler, and live output suspension. With the clock hint also applied,
  the six-case pacing group had three failures at 251% (183.6%, minimum
  200%), 150% (133.5%, range 135%–170%), and warp (147.2%, minimum 150%).
  The worktree edits have not been frozen as a new Phase E candidate.
  [Exact binding and pacing results](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-cadence/binding-and-pacing.json)
  · [Production cadence readback](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-cadence/production-cadence-readback.json)
  · [Pending test and requirement mapping](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-cadence/test-mapping-readback.json)
- The unchanged six-case test ran serially. A later diagnostic confined its
  process to four physical cores selected by measured occupancy. The 251%
  worker reached 133.0% despite receiving 3.485 CPU seconds in a 3.631-second
  sampled window. The true-drive case reached 83.3% and also received over
  95% of its sampled window on CPU. Four cases passed. A separate profiled
  run at 70.3% had only 57.1% CPU residency, showing that host contention
  can worsen the shortfall. Both observations keep the emulation loop in scope.
  [Four-core test and scheduler accounting](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/worker-residency/summary.json)
- The VIC-II sprite mask trial passed eight checks, including 130,560
  comparisons across both PAL variants and both NTSC timings. In the
  before/after pacing pair, 251% fast-forward measured 115.2% and 132.4%.
  Worker CPU residency differed across the pair. A separate CPU-time
  benchmark ran 9,828,000 cycles per trial and reached identical terminal
  CPU state each time. The original produced 1.731–1.738 million cycles
  per worker CPU second, and the mask trial produced 1.622–1.757 million.
  I restored the original VIC-II source after finding no repeatable speed
  gain. Use the previously verified SID cadence build for further pacing
  diagnostics. The experimental VIC-II binaries and source remain in evidence.
  [Mock, binding, and pacing results](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-dma-mask/result.json)
  · [CPU-time comparison](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-dma-mask/cpu-cost-report.json)
- A true-drive profile on the retained SID-cadence build measured 55.2%
  of real time with 65.4% worker CPU residency. All 2,331 named samples were
  in the vsync advance path. The clock dispatcher, VIC-II, drive CPU, and
  coordinator were the four largest sampled leaf costs. The previous cold
  coordinator advanced ordinary drives on every host tick. Stock VICE advances drives
  through IEC and VSYNC catch-up points. The existing managed catch-up policy
  handles restored schedules.
  [True-drive profile](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/worker-residency/true-drive-worker-profile-summary.json)
  · [VICE IEC synchronization](native/vice/vice/src/iecbus/iecbus.c#L221)
  · [VICE drive VSYNC](native/vice/vice/src/drive/drive.c#L1025)
- The C64 true-drive rig now uses that schedule from cold reset. The 1541
  remains at clock zero until the first IEC request, then catches up by
  complete drive instructions. The drive CPU also retires implied instructions
  on their final fetch cycle, as VICE does. Both PAL profiles matched the
  observed native clocks, targets and fractional carry at the first three
  IEC requests and first two VSYNCs. The earliest cold PC observation remains
  different before the first catch-up. The host integration run passed
  108/108, and the focused native and managed regression run passed 10/10.
  The pending criterion is `FR-DRVTRUE-001/ac-c64-cold-1541-iec-vsync`,
  linked to `TEST-DRVTRUE-002`.
  [Native comparison](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/cold-1541-clock/comparison.json)
  · [Bindings and raw pacing evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/cold-1541-clock/binding-and-pacing.json)
- The unchanged Linux pacing group passed two of six cases. The four
  failures measured 140.8% at warp, 118.5% with the 150% audio limiter,
  112.0% at warp with audio, and 120.1% with the 251% audio limiter.
  [Pacing results](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/cold-1541-clock/pacing-result.json)
- The 251% case alone measured 119.2% in a diagnostic run with 85.2% pump
  thread CPU residency. All 3,153 named worker samples were taken inside
  the vsync advance path. The largest leaf counts were PHI2 dispatch
  (649), VIC-II tick (545), VIC-II phase 2 (257), and SID resampling (250).
  Inspect those emulation paths with VICE as the ordering reference. The
  profile did not change the test threshold or establish a pacing pass.
  [Worker profile](TestResults/phase-e-ready-pacing-20261215T220715/worker-profile-summary.json)
  · [Scheduler samples](TestResults/phase-e-ready-pacing-20261215T220715/worker-schedstat.json)
- The direct BA dispatch trial passed its mock and all five binding cases.
  Both PAL profiles reached the same terminal CPU state after 9,828,000
  measured cycles in each comparison. The initial CPU-time gain did not
  reproduce. On the same logical CPU, the candidate was 8.9% slower on
  C64 and 2.28% faster on C64C. Restored the prior dispatcher byte for byte.
  The candidate pacing run passed four of six, with the 150% and 251% audio
  cases still below their floors at 127.6% and 120.7%. This was a trial on
  the discarded candidate. The retained build's most recent pacing result
  remains two of six. The next source comparison is the VIC-II drawing loop,
  including piped graphics mode edges and collision timing in both PAL models.
  [Clock arbitration evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/clock-arbitration/result.json)
- The VIC-II drawing audit found a separate parity defect in Extended Color
  Mode. Pinned VICE carries the selected `$D021` through `$D024` code to the
  palette stage. ViceSharp had resolved the live register in the graphics
  stage. The correction preserves the MOS6569's prior first-pixel lookup
  and the MOS8565 grey dot when the selected register is written. The
  independent mock passed before implementation, all eight baseline
  bindings exposed the early lookup, and the corrected build passed
  all eight bindings, the mock, and ten native draw continuation cases.
  `FR-VIC-002` and `TEST-VIC-001` carry the pending
  `ac-ecm-background-color-lookup` criterion.
  [Pinned drawing source](native/vice/vice/src/viciisc/vicii-draw-cycle.c#L216)
  · [Mock, baseline and binding evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-ecm-color/result.json)
- The corrected build's unchanged Linux pacing group passed four of six.
  The 150% audio case measured 124.1% against a 135% floor, and the 251%
  audio case measured 143.6% against a 200% floor.
  [Current managed and native pacing results](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-ecm-color/pacing-comparison.json)
- The original native dummy-output control ran with zero mixer output
  channels on this pinned build. GDB showed one SID chip, zero output
  channels, and all 63 requested SID clocks left over at each of eight
  warmed scanlines per model at 251%, and on C64 at 150%. The dummy device
  has no initializer, and `sound_open` populates the mixer output count
  inside the initializer branch. The replacement native control uses VICE's
  built-in mono dump backend. GDB observed the actual reSID ring advancing
  63 positions at consecutive scanlines. Including startup across 24,631,200
  cycles, native PAL C64 ran at 240.4% and PAL C64C at 240.3% with zero
  overflow warnings.
- The managed build used the same Linux worker CPU for direct-frame and
  instruction-pump diagnostics after 400 warmup frames. Over the next
  500 frames, C64 measured 166.8% direct and 158.9% through the pump.
  C64C measured 148.0% direct and 147.1% through the pump. All four runs
  spent at least 92.6% of wall time on CPU. The shared core's throughput
  is below the pacing floor even with the host regulator out of the path.
  Keep the managed pacing criteria and audio behavior in place.
  [CPU and native mixer evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/native-audio-control/result.json)
- For the 8565 palette path, the retained local change resolves the previous
  symbols into the line and copies the next eight symbols together. The
  6569 keeps its original delayed palette loop. The final local build passed
  23 focused tests, including both PAL palette contracts, the ECM cases, and
  ten native draw continuation cases. Matching PAL C64C frame workloads
  improved by 10.05% and 8.57% per worker CPU second with run order reversed.
  C64 timings varied with either binary, so the measurements establish a
  gain only for C64C. The optimization has not run the ordinary pace group.
  [Model-specific palette trial](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-palette-cost-8565/result.json)
- The FIR trial now has a matched CPU-time comparison. Pinned x64sc already
  vectorizes the signed-word sums in reSID `clock_resample`. The managed
  trial passed six focused cases with AVX2 enabled and six with AVX2 disabled.
  PAL C64's fixed-work CPU rate improved 29.26% and 8.15%; C64C measured
  +3.80% and -16.27%. The FIR code remains provisional. The unchanged
  pacing group passed four of six. It reached 83.9% at the 251% limiter and
  143.9% at audio warp. This run also began under higher host CPU pressure
  than the preceding candidate's run, so it does not isolate a FIR cost
  regression. An initial binding run used an older DLL because the archived
  input timestamp was older than the output. The subsequent run rebuilt
  the source and used the current stock SID continuations.
  [FIR source, paired timings, and test results](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-cpu-cost/result.json)
- The SID FIR parity discrepancy was reproduced on both PAL models. At 44.1 kHz
  host output, managed and pinned VICE use the same 16.16 sample period at
  100%, 150%, and 251%. VICE rebuilds the live FIR from its effective engine
  rate, producing 1387 taps and 16 phase tables at 100%, 2079/16 at 150%,
  and 3477/8 at 251%. ViceSharp keeps 1387/16 at every rate. QBrain now
  tracks `TR-SID-RESAMPLE-001/ac-live-fir-uses-effective-sample-rate` and
  `TEST-AUDIO-SPEED-001/ac-live-fir-uses-effective-sample-rate` as pending.
  At 150% the original managed bindings measured 1387 taps where VICE uses
  2079. Three pinned VICE debugger captures showed that `sound_flush`
  finishes the 63-cycle line with the old rate, then resets the ring and
  sample phase for the next line. Both PAL variants reproduced the 100%
  to 150% transition. The C64 also reproduced 150% to 251%.
  [Original geometry discrepancy](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/result.json)
  · [PAL C64C transition](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/transition-20261215T231930-c64c-150.json)
- The C64 live SID now applies the VICE effective rate to both sample
  cadence and FIR geometry. The existing VIC-II draw boundary applies the
  retune after the current line's last SID tick. Queued PCM stays available,
  and managed checkpoints restore the active FIR before restoring the
  ring and phase. QBrain read back the new pending
  `TR-SID-RESAMPLE-001/ac-live-fir-retunes-at-line-close` criterion and
  its `TEST-AUDIO-SPEED-001` mapping. The three mock tests passed before
  product edits. The grouped Linux binding passed all 29 checks, including
  both PAL variants, both local clock orders, and adjacent SID snapshot
  and drive VSYNC checks.
  [Mock and production evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/transition-binding.json)
  · [QBrain criterion](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/transition-Tr-readback.json)
- The same candidate failed all six Linux pacing checks. Measured rates
  were 67.0% limited, 51.4% true-drive limited, 112.0% warp, 32.5% at
  the 150% audio limiter, 77.8% at the 251% audio limiter, and 63.9% in
  audio warp. The immutable predecessor also missed the 150% and 251%
  audio targets and true-drive real time, while passing the other three.
  Two fixed-work pairs per PAL model each completed 9,828,000 cycles
  with identical terminal CPU state. The current build's speed per CPU
  second changed by -0.37% and -10.75% on C64 and +18.36% and -8.33%
  on C64C. These measurements do not establish a repeatable cost change
  across both models.
  [Pacing report](TestResults/phase-e-ready-pacing-20261215T233900/result.json)
  · [Predecessor control](TestResults/phase-e-ready-pacing-20261215T234145/result.json)
  · [Matched CPU work](TestResults/phase-e-sid-fir-rate-cost-20261215T234554.json)
- Pinned VICE keeps reSID at the selected 150% engine rate when warp
  starts. Both PAL variants retained period 2,196,232, 2,079 taps, 16
  phase tables, and a running ring index across the first eight closes.
  The managed host previously forced the SID to 200% in warp. QBrain
  tracks pending `TR-AUDIO-WARP-001/ac-c64-warp-keeps-selected-sid-rate`
  and its test mapping. The C64 SID now keeps the selected 150% through
  warp entry and exit. The mock passed before the host edit, then all
  six grouped Linux checks passed. The production tests verify sample
  history and the independent playback and recorder destinations on
  both PAL SID models.
  [PAL C64 warp entry](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/warp-entry-20261215T234230-c64-150-result.json)
  · [PAL C64C warp entry](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/warp-entry-20261215T234231-c64c-150-result.json)
  · [QBrain warp criterion](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/warp-cadence-Tr-readback.json)
  · [Warp cadence binding](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/warp-cadence-binding.json)
- Pinned VICE discards queued PCM at the sound boundary in warp when there
  is no recorder. On both PAL models, the managed control kept three
  pending samples after two warp lines and through playback resume. The
  new path discards PCM when playback and recording are both inactive,
  preserving the running SID and resampler state. The one mock case ran
  before implementation and all 17 Linux boundary, playback, and recording
  checks passed afterward. QBrain retains the pending criterion
  `TR-AUDIO-WARP-001/ac-c64-warp-discards-unconsumed-pcm` and test mapping.
  [Pre-fix PAL C64 observation](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/phase-e-warp-pending-pcm-20261215T235700-c64.json)
  · [Discard binding](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-fir-geometry/warp-discard-binding.json)
  · [Post-fix PAL C64C observation](TestResults/phase-e-warp-pending-pcm-20261216T000401-c64c.json)
- The latest Linux pacing run passed four of six. The 150% audio limiter
  measured 128.2% against its 135% floor, and 251% fast-forward measured
  131.0% against its 200% floor. Worker residency for those cases was
  90.58% and 91.15% in sampled windows spanning their warm-up and
  measurement. The subsequent 251% worker trace had no FIR convolution
  samples. The clock dispatcher and VIC-II draw path were the largest
  sampled costs in both traces. The fixed-work C64 run sustained
  1.851 million cycles per worker CPU second over 9,828,000 cycles.
  [Pacing report](TestResults/phase-e-ready-pacing-20261216T000230/result.json)
  · [Worker residency](TestResults/phase-e-ready-pacing-20261216T000230/case-worker-residency.json)
  · [251% profile](TestResults/phase-e-ready-pacing-20261216T000425/worker-profile-summary.json)
  · [150% profile](TestResults/phase-e-ready-pacing-20261216T000530/worker-profile-summary.json)
  · [Fixed-work C64 run](TestResults/phase-e-frame-or-instruction-20261216T000850-c64-Frame.json)
- A guarded VIC-II raster-index trial passed three mocks before the edit
  and 20 grouped checks afterward. Fixed-work comparisons on the same CPU
  changed throughput by -21.67% and +6.98% on C64 and -6.58% and +7.57%
  on C64C. I restored the original raster index implementation after
  finding no repeatable gain. The test still covers both bus phases
  through the line wrap on five VIC-II models. All 20 grouped checks
  passed again after the restore.
  [Raster-index trial](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-raster-index/result.json)
  · [Restored binding](TestResults/phase-e-vic-raster-index-binding-20261216T001728/result.json)
- The four successive 251% app-pump windows on the retained SID build
  measured 127.90%, 109.19%, 112.23%, and 148.43%. The shortfall
  persisted after the first window. A separate diagnostic with tiered
  compilation disabled passed one of six pacing cases.
  [Warmed pacing](TestResults/phase-e-warmed-pacing-20261216T001950-Dummy.json)
  · [Non-default JIT diagnostic](TestResults/phase-e-ready-pacing-20261216T001740/result.json)
- A registration-time clock-dispatch trial passed six existing mocks and
  29 source-order, VIC-II, SID and native drive checks. The two PAL C64 pairs
  lost 10.24% and 5.41% of throughput per worker CPU second. The C64C pairs
  lost 7.47% and 6.74%. Each run advanced 9,828,000 cycles and ended in the
  same CPU state as its comparison. I restored the original dispatcher.
  [Clock-dispatch trial](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/source-clock-dispatch-entries/result.json)
- The provisional VIC-II sprite scan compares positions only for sprites
  that can be pending before or after the pixel-four display latch.
  All 13 Linux checks passed, including eight stock VICE sprite
  continuations. The default pacing run passed five of six. The 150%
  audio check passed and 251% fast-forward reached 165.1% against its
  200% floor. Both matched-work series reversed direction between
  pairs even when the Linux frequency counters reported the same
  3.7 GHz state throughout each measured window. The timings do not
  isolate a repeatable gain from the sprite change.
  [Sprite-scan evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sprite-trigger-candidate-cost/result.json)
  · [Pacing report](TestResults/phase-e-ready-pacing-20261216T003717/result.json)
- The provisional blank standard-text path passed two independent mocks
  before the source edit and 22 grouped Linux checks afterward, including
  both PAL models and pinned VICE draw continuations. Over paired work of
  9,828,000 cycles, C64 worker CPU throughput changed by +23.31% and
  +3.85%. C64C changed by -0.93% and +2.19%. The unchanged pacing group
  passed five of six. The 251% lane reached 138.9% grouped and 162.6%
  alone, below its 200% floor. A further paired measurement found that
  direct frame advancement was 3.5% to 6.0% faster than instruction-driven
  advancement on C64C per worker CPU second. C64 results changed direction
  between pairs as sibling CPU activity varied. The direct path itself
  reached the pacing floor in only one of four diagnostic runs.
  [Blank-text evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-blank-text-cost/result.json)
  · [Paired frame and pump runs](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-blank-text-cost/frame-and-pump.json)
- A uniform palette-tail trial preserved the 6569's carried first pixel and
  the 8565's grey dot. Two mocks passed before the edit. All 20 binding
  cases passed, including ten stock VICE snapshot continuations. Initial
  timings reversed as sibling CPU activity varied. With the sibling busy
  for every window and the reported clock at 3.7 GHz, matched throughput
  changed by +0.73% and -2.21% on C64 and -0.23% and -1.08% on C64C.
  Restore the prior `PixelSequencer.cs`, verified by SHA-256, and keep the
  expanded model coverage. All 20 binding cases passed again after restore.
  The 251% limiter remains the pacing failure.
  [Trial and measured work](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-uniform-palette-cost/result.json)
  · [Restored binding](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/vic-uniform-palette-cost/restored/result.json)
- The SID now derives debugger envelope fields from the live envelope after a
  single-cycle clock. Writes, batched clocks, and managed restore preserve
  the existing capture boundaries. Eight pre-edit checks passed, including
  the discriminating mocks, and the same eight passed with the change,
  including both stock VICE SID continuations. In matched CPU measurements,
  C64 changed by +1.52% and -1.07% and C64C by +7.23% and +2.73%. The
  unchanged six-case Linux pacing group passed, including the 251% limiter.
  Keep this candidate for the full Phase E exit gates.
  [SID source, test, and pacing evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-envelope-projection-cost/result.json)
- The frozen current opcode run passed 54,213/54,213 with unchanged source and
  binary hashes. The current full Linux Nuke `Test` run passed 59,858 cases,
  failed six and skipped zero. The 251% limiter reached 168.5% against its
  200% floor. Both PAL models allocated 304 bytes in the true-drive step
  window. Unit 8 and 9 snapshot restores recovered the captured clocks, but
  the assertion that the drive advances on the next host clock failed. The
  rollback test recovered the actual saved drive clock 33 while its old
  fixture expected 37. All five true-drive failures reproduced on both SID
  builds in one matched test group. Investigate the allocation and reconcile
  the snapshot and rollback assertions against pinned VICE's IEC and VSYNC
  schedule before refreshing the cumulative evidence and exit review.
  [Full gate and grouped failure receipts](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/sid-envelope-projection-cost/ordinary-gate-result.json)
- The first idle 1541 catch-up at host clock 19,656 accounted for every
  observed allocation in the original step window. Both PAL rigs recorded
  zero bytes over the following 20,000 instructions. The allocation check
  now warms the drive through that boundary and retains its zero-byte and
  50,000-clock assertions. The clock round-trip checks cover units 8 and 9 on
  both PAL models, verifying that the idle host tick leaves the drive clock
  at zero and the following CIA2 read resumes the uninterrupted schedule.
  Rollback now checks the complete saved and resumed clock schedule against
  a separately configured rig that never ran the failed transaction. The
  grouped Linux check passed all 18 cases, including the pinned VSYNC tests.
  [Allocation timing](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/ordinary-true-drive-regressions/allocation-diagnostic/ViceSharp.TestHarness.native-batch.trx)
  · [Corrected true-drive group](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/ordinary-true-drive-regressions/corrected-group/result.json)
- On the corrected build, the fresh opcode run passed 54,213/54,213 and the
  full Linux run passed 59,865, failed two, and skipped zero. No true-drive
  failures remained. Audio warp reached 102.4% (150% minimum) and the 251%
  limiter reached 104.7% (200% minimum). Focused pacing on the same binaries
  passed all six. The full run executed the non-audio cases first, while the
  focused run executed the audio cases first. The two timings alone do not
  establish that case order caused the failures. Source and binaries stayed
  unchanged across the full gate. Phase E exit remains open.
  [Full and focused pacing results](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/ordinary-true-drive-regressions/corrected-group/ordinary-gate-result.json)
- Across 25 retained six-case reports, the 251% limiter passed 0 of 13
  times with the non-audio tests first and 5 of 12 with the audio tests
  first. That difference appears in both Nuke launch modes. The reports mix
  build and host conditions, so run both orders on the same build before
  attributing the failures to test order. Keep the exit thresholds fixed.
  [Raw report identities and outcomes](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/ordinary-true-drive-regressions/corrected-group/pacing-order-history.json)
- The cumulative native snapshot gate through VSF Task 3 passed 298 cases
  across 71 TRX files with zero failures and skips. The only roster change
  expands the two true-drive restore cases into all four combinations of
  PAL model and drive unit, plus a clock-schedule negative control. The
  source, compiled binaries, runner and pinned native inputs retained their
  hashes throughout the gate. The remaining ordinary exit failures are the
  two pacing cases above.
  [Cumulative result](</mnt/dev/local/state/vice-sharp/phase-e-cumulative-20261216T020715/result.json>)
  · [Case roster and delta](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/cumulative-roster-20261216T020715.json)
- The isolated pacing comparison ran all six original checks in each of
  four fresh processes against one compiled diagnostic assembly. The 251%
  case missed the 200% floor in both orders. It measured 168.7%, 151.4%,
  169.9%, and 185.1% in audio-first, core-first, core-first, audio-first
  order. Corresponding worker CPU occupancy was 94.35%, 91.38%, 97.34%,
  and 95.77%. All other assertions passed, including audio warp four of
  four. Even scaling the measured rates to full CPU occupancy leaves all
  four below the floor. Test order alone cannot explain the failure. The
  original exit thresholds and ordinary gate results still apply.
  [Raw comparison and worker counters](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/phase-e-ready-followup-20261215T192700/ordinary-true-drive-regressions/corrected-group/pacing-order-comparison/result.json)
- The pacing profile led to a separate SID parity defect. Combined saw on
  MOS6581 could clear accumulator bit 23 after ViceSharp had sampled it for
  the pulse comparison. Pinned reSID compares the committed phase. The
  source-derived mock rejected the stale pulse. The unchanged chip failed
  both MOS6581 combined cases with `$FFF` instead of `$000`. The corrected
  chip passed nine focused cases, including both stock PAL SID snapshot
  continuations. `FR-SID-003/ac-combined-saw-pulse-writeback`, the matching
  TEST criterion, and the corrected comparator text in `FR-SID-002/ac-03`
  have verified QBrain readbacks and remain pending acceptance. The previous
  ordinary and cumulative reports cover the pre-correction binary.
  [Source, mock, baseline and binding evidence](docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/sid-combined-pulse-20261216T030115/result.json)
- SID waveform output now resolves the model's DAC tables and zero level
  once per clock. The same five pre-edit and post-edit cases verify the
  three signed voice outputs and the stock PAL snapshot continuations.
  At matched work and 3.7 GHz, C64 throughput changed by +4.32% and -2.60%
  across two pairs. C64C improved by 8.68% and 9.31%. Focused pacing then
  measured 195.3% at the 251% limiter, below the unchanged 200% floor.
  [Fixed-work results](TestResults/phase-e-sid-voice-output-model-cost-20261216T032739.json)
- Both PAL VIC-II models now skip collision bookkeeping on draws with
  neither fresh collisions nor a pending clear. Sprite, border, and color
  drawing still run. The same 22 focused cases passed before and after,
  including the stock checkpoint continuations and the quiet-clear controls.
  All six unchanged pacing cases passed on the combined candidate. The
  frozen opcode and full ordinary reruns started at `20261216T034301`.
  [Focused collision result](TestResults/phase-e-vic-quiet-collision-20261216T033919/result.json)
  · [Focused pacing result](TestResults/phase-e-ready-pacing-20261216T034100/result.json)
  · [Ordinary gate output](</mnt/dev/local/state/vice-sharp/phase-e-ordinary-20261216T034301/stdout.log>)

### 2026-12-16 Worktree cleanup

The root `develop` checkout and active `codex/phase-e-c64` worktree are the
only remaining checkouts. Four clean integrated checkouts were retired after
verifying branch ancestry and preserving deployment output. The detached
Phase E unit-path worktree was retired after the independent file comparison
found its changes retained or superseded in the active candidate. Its source
patch applies to the original base. The archive preserves the untracked
files, raw test output, and all 16 pinned unit assemblies and symbol files.
[Integrated checkout cleanup](</mnt/dev/local/state/vice-sharp/worktree-cleanup-20261216T032449/result.json>)
· [Detached worktree retirement](</mnt/dev/local/state/vice-sharp/phase-e-unit-path-worktree-preservation-20261216T034008/retirement.json>)

The Retro IDE checkout was archived and removed. Local branch
`retro-ide-guest-isolation` retains `30ff4c10`. Its `Faulted` session stays
registered and can be reset, while `develop` detaches the damaged session
and rejects requests using its old handle. The lifecycle conflict remains
open. GitHub retains `main`, `develop`, and the intentional benchmark anchor.
[Retro IDE archive](</mnt/dev/local/state/vice-sharp/retro-ide-guest-checkout-20261216T033725/result.json>)
· [Superseded branch archives](</mnt/dev/local/state/vice-sharp/superseded-branches-20261216T033116/result.json>)
· [Closed PR 8 archive](</mnt/dev/local/state/vice-sharp/pr7-branch-cleanup-20261216T033459/result.json>)

Preserve the historical chronology findings and the approved prospective recovery.
Phase E exit remains open. After Phase E acceptance, complete the requested
DRY audit before starting Phase F.

## 2026-12-12 Phase E handoff

At this checkpoint, Phase E and VSF Gate 0 were awaiting acceptance. The Codex
goal was marked `blocked`. The candidate was `.worktrees/phase-e-c64` on
`codex/phase-e-c64`.
Its HEAD is `34a630e1693b5fe3b3c79b689098d4bf77c9fa92`, with substantial
tracked and untracked candidate changes. Preserve that worktree and the
separate pending changes in the root `develop` checkout at `63711e69`.
The pinned VICE revision is `cc67418cba58e71d8e70fd353e9de47199ad2075`.
[Phase E CPU plan](.worktrees/phase-e-c64/docs/plans/PLAN-PHASE-E-CPU-CYCLES.md) ·
[VSF plan](.worktrees/phase-e-c64/docs/plans/PLAN-VSFLOCKSTEP-001.md) ·
[Phase E exit criteria](.worktrees/phase-e-c64/docs/receipts/handoff/HANDOFF.lockstep-plan.md#phase-e-c64-half-cycle-lockstep-against-the-immutable-oracle)

### Verified checkpoints

- The latest retained verdict is R2 from November 28. Phase E was
  **DISAGREE**, with 74.00% accuracy, 98.04% completeness, 37 PASS, 13 FAIL,
  and 1 UNKNOWN. VSF Gate 0 was independently **DISAGREE**, with 66.67%
  accuracy, 100.00% completeness, 6 PASS, 3 FAIL, and 0 UNKNOWN. The
  receipt names each finding and the reviewer session and turn.
  [R2 verdict](.worktrees/phase-e-c64/docs/receipts/hv/20261128T143655-vice-sharp-phase-e-exit-r2.verdict-summary.md)
- R2 credited 256 opcode FR/TEST pairs, 1,352 leaves, and the corrected
  54,213-case opcode cohort. It also credited the later 100,000-clock READY
  comparisons on both PAL VIC-II variants. The earlier lockstep runs
  predated the complete opcode cohort and remain a review finding.
  [Opcode and reset verification](.worktrees/phase-e-c64/docs/plans/PLAN-PHASE-E-CPU-CYCLES.md#per-opcode-verification)
- The prepared R3 bundle records an earlier candidate with 59,987 ordinary
  cases. After it was staged, the November 28 analyzer-related changes
  compiled with zero warnings or errors in the focused run, and
  `NativeRestoreRegressionTest` passed 50,015 cases with zero failures or
  skips. Full applicable gate results at the final candidate are still
  needed.
  [R3 bundle receipt](</mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-review-r3-current-evidence.verified.json>) ·
  [Focused run log](</mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-analyzer-group-r1.log>) ·
  [Focused TRX](</mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-analyzer-group-r1/ViceSharp.TestHarness.trx>)

### Resume here

1. Reconcile the R2 findings against the actual candidate and the prepared
   R3 evidence. Establish dated pre-edit mock-to-binding evidence for the
   remaining CPU/chip and VSF cohorts where it exists. Keep the historical
   opcode and VSF Gate 0 sequence findings explicit and obtain an operator
   disposition if the required approval sequence cannot be established.
   Verify that the packed replay covers the full-field reset contract and
   reconcile the authoritative VSF criteria and current GitHub wiki export.
   [R3 finding index](</mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-review-r3-finding-index.json>)
2. Confirm the complete opcode FR/AC inventory and a 100% passing opcode
   TDD cohort for the current candidate before any further lockstep runs.
   Resolve product failures from pinned VICE source and add a regression
   AC and test to the responsible requirement. Test related fixes as a
   group. Run the applicable Phase E exit gates once at the final candidate
   and retain the TRX and raw oracle evidence.
3. Validate emulator-core changes on Linux. Validate desktop changes on
   both hosts with host-appropriate integration selection. Use SSH for
   LEGION2, stage Linux-built Windows binaries there for execution, and
   keep large Windows outputs on C: or E:.
4. Submit the current evidence for independent review under the active
   operator profile. Keep Phase E, Gate 0, and the affected tasks open
   until the applicable verdicts meet the 98/98 threshold. After Phase E
   acceptance, perform the DRY audit and remediation before Phase F.

The November 29 cleanup removed 2,486 verified loose copies and retained
1,133 gzip objects. All 198 indexed next-review inputs under `TestResults`
remained in place with matching sizes and timestamps.
[Cleanup receipt](</mnt/dev/local/state/vice-sharp/test-results-gzip-20261129T100050/loose-copy-cleanup.json>) ·
[Archive index](</mnt/dev/local/state/vice-sharp/test-results-gzip-20261129T100050/files.jsonl>)

## 2026-10-21T11:22 Phase D handoff pointer

The [forward handoff](docs/receipts/handoff/HANDOFF.lockstep-plan.v3.md) records Phase D acceptance at `c6b71cb8` and the remaining Phase E work. `HANDOFF.lockstep-plan.v2.md` is retired and kept as the chronological record. Every entry below this one is historical.

## 2026-10-16T12:36:10 documentation refresh

The operator requested refresh-docs followed by wrap-up. Current RomM desktop
guides, test commands and wiki navigation were refreshed. The supported MCP wiki
export and checks are recorded in
[the documentation receipt](docs/receipts/docs-refresh/20261016T123233/README.md).
No further HV, requirement application, product code or native VICE edits were
performed. R0 remains paused. The receipt records the exporter-relative-link
limitation and failed Nuke help probe without hiding either behind the successful
46-test mock command. Commit and origin push results are recorded in the MCP turn.

## 2026-10-16T12:07:39 operational update

The later operator request authorizes integrating the remaining non-Xbox RomM work,
validating it on Windows, committing/pushing main to origin, then removing both linked
worktrees after preserving excluded work. Latest correction: **"no more HV."** The
running review was stopped. Do not launch another reviewer for this integration.

The [integration receipt](docs/receipts/worktree-integration/20261016T102915-review.md)
records scope, rejected/partial review history, corrected regressions, chronological
mock-first evidence and preservation/recovery instructions. Latest Nuke validation:
46 mock-contract tests; then 61 Heads plus 201 Library tests, zero failures/skips.
The operator approved exclusion of the 13 explicitly Linux-only tests on Windows.
R2 was canceled, not AGREE. No native VICE edits, broader emulator gate or requirement
done-state change is authorized. The original R0 work below remains paused.

Private verified snapshots and incremental bundles for both worktrees are retained at
`F:\GitHub\vice-sharp\.local-preservation\worktrees-20261016T101333`.
Keep the branches and backups after worktree removal. Do not delete excluded Xbox work.
Completed at 2026-10-16T12:17:34: integration commit
`8a5ca856e63ff05b971a596d0655d647db66db70` pushed to origin/main with matching remote
readback. Both linked worktrees removed after fresh full-file hash and Git-bundle
verification. Only the main checkout remains registered. Both original branches,
snapshots and bundles remain recoverable. See
[commit-push-removal.json](docs/receipts/worktree-integration/commit-push-removal.json).
The subsequent documentation-only closeout commit does not change tested product code.

## Earlier R0/checkpoint handoff (preserved scope and history)

Updated by Codex on PAYTON-LEGION2, 2026-10-16T09:45:45. Operational handoff and Git checkpoint requested and approved by the operator. Development remains paused after accepted R0 remediation HV. The full goal remains incomplete. No requirement application or implementation is authorized by the handoff, review result or commit.

## Current checkpoint and authority

Latest order: "write detailed handoff (clean up any existing) and then commit and sync origin." The operator answered "Proceed with that scope" to committing all dirty parent-repository files and pushing `main` to `origin`, while preserving `native/vice` unchanged and excluding credentials, dumps and protected raw review streams. That approval is for this checkpoint, not a new review, implementation, requirement apply or completion claim. No further HV is requested for this operational action. Remain paused after sync.

This root file is the single canonical handoff. The exact previous version is retained as [HANDOFF.before.md](docs/receipts/handoff/20261016T092300-handoff-sync/HANDOFF.before.md), SHA256 `EA2737B0084B411D9E927227E183596A5779345D809E46B2C968F53A327A9579`. Historical receipt copies are evidence, not competing current instructions. The [checkpoint receipt](docs/receipts/handoff/20261016T092300-handoff-sync/README.md) records checks and limitations; commit/push results are recorded in the current MCP turn and final response after the Git actions, not predicted here.

Publication screening found historical workspace credentials in 37 files, including the previously tracked `docs/grok/2026-08-11-vic20-exact-session/session/updates.jsonl.gz`. Five additional raw transcript files have unresolved credential-shaped fields and are conservatively kept local. Protected raw HV requests, responses, stderr and CLIXML are also kept local, together with three unrelated private phone screenshots. Exact paths, original hashes, reasons and prior tracking are in [exclusions.json](docs/receipts/handoff/20261016T092300-handoff-sync/exclusions.json). There are 465 inventoried exclusions, of which 113 were tracked. Only index tracking is removed; original bytes are retained and ignored. Existing Git history is not rewritten, credentials are not rotated by this task, and older published exposure is not claimed resolved. Verified redacted copies and complete verdict files remain publishable. A fresh clone will not include protected raw evidence; use retained local paths or MCP full-verdict readback instead of fabricating missing receipts.

The local checkpoint is commit `c01e6d32e8927ae5e3a8de5e28a1efa32c383a5d`, containing 2,499 changed files. Sync also requires integrating remote `6530196ffa98e2fda691423f7d29d0f48b2d43df`. Five merge conflicts were resolved: HANDOFF.md, README.md, docs/USER-GUIDE.md, docs/wiki.yaml and src/ViceSharp.Core/InterruptLine.cs. The code resolution retains local `AcknowledgeRisingEdge` and all remote snapshot methods unchanged. Documentation retains Linux deployment/runtime additions and the stricter immutable-reference and zero-failure gate caveats. The YAML manifest was deserialized, merged by document ID and serialized, retaining both plan entries and RomM documentation. No native/vice content or gitlink is part of the merge. Commit/push completion is verified separately in the MCP turn.

## Parallel origin work retained during sync

The exact incoming handoff is preserved as [HANDOFF.origin-main-6530196.md](docs/receipts/handoff/20261016T092300-handoff-sync/HANDOFF.origin-main-6530196.md), Git blob `07657a6cf61d3c2d3622fc1dbc2f00848cb25ae9`. It contains the other local workspace's October 15 Linux ROM/audio/user-local deployment work and October 16 PR7 regression work. The remote handoff's claims are retained as attributed history, not re-run or accepted by this chat. In particular, it reports 487 focused PR7 regression passes, five preexisting CPU/NMI failures, an earlier audio-throughput failure and unconfirmed restored-game continuity. `DIAG-SNAPSHOT-001`, `DIAG-AUDIO-001` and `DIAG-DRIVERO-001` remain its stated follow-ups. Its receipt paths are on that other workspace and are not assumed present here.

The remote snapshot-clock fixes describe versioned runtime snapshots. Integrating them does not waive the day-one canonical VICE VSF requirement or prove end-to-end snapshot parity. Its historical RED/GREEN wording does not supersede this operator's mocks-first BDPv4 directive. Its separate PR7 merge/develop-branch instruction does not authorize changing this chat from the expressly approved main-to-origin checkpoint. No PR action, deployment, app restart or additional machine work is performed here. The merge is not a new HV or full implementation gate. Before future implementation, refresh evidence pins and reconcile relevant incoming changes against the accepted frozen R0 packet; do not claim all 324 pins still match the merged tree.

## Resume here

Operator: "Resume. Remediate both HV failures, rerun HV with Opus 5.5 max. Iterate to HV agree then pause." That bounded request is fulfilled. Latest [Opus 5.5 max verdict](docs/receipts/hv/20261013T232143-r0-anchor-opus/verdict.md): **AGREE, accuracy 99, completeness 98; 49 PASS, 0 FAIL, 0 UNKNOWN, 1 N/A**. Both original blocking findings and the subsequent anchor-sweep finding are resolved for the [sole current 16-record R0 candidate](docs/receipts/requirements-recovery/20261013T231703-r0-anchor-remediation/README.md). Seven nonblocking information/optional findings remain preserved in the verdict, not silently fixed. Do not launch another reviewer, apply requirements or implement the application coordinator without a new operator instruction.

The reviewer completed its own MCP turn `ClaudeCode-20261014T042517Z-plugin-session` / `req-20261014T042520Z-prompt-6807`. [Full persistence receipt](docs/receipts/hv/20261013T232143-r0-anchor-opus/verdict.persistence.json): authoritative Markdown V2 (6 chunks) and JSON (3 chunks) read back exactly. Parent independently confirmed this and all 324 pinned inputs at 2026-10-13T23:49:18. [Terminal receipt](docs/receipts/hv/20261013T232143-r0-anchor-opus/terminal-result.json): process exit 0, 1,134 valid JSONL events, zero malformed lines, empty stderr; streams flushed and closed at 2026-10-13T23:50:26. The pre-completion handoff is copied and hash-verified as [HANDOFF.reviewed.md](docs/receipts/hv/20261013T232143-r0-anchor-opus/HANDOFF.reviewed.md), SHA256 `AFB26B6BDDDDA97A9C951102A668C0D8A7AC14F84731150AD20045884D70FD86`. On October 16 the candidate and verdict hashes still matched and the reviewer turn was independently queried as completed with 23 dialog items. This does not revalidate all 324 current inputs: the live marker has regenerated and this handoff is being updated. The exact delta remains UNAPPROVED and UNAPPLIED; all mock, implementation and real-emulator gates remain mandatory.

Preparation update, 2026-10-13T23:21:05: round3 preserves the16record payloads from round2 (including unchanged original14) and all9mapping rows. Only coverage anchors and receipt metadata change. It has104unsatisfied AC/117named groups,6changed+3unchanged mapping rows,13added/0removed references.178document checks pass, plus10independent expected-rejection controls, including missing CIA and VIA anchors. These are not emulator or coordinator mock gates. The exact anchor set is FR-RUNTIME-TAPE-002/ac-02; TR-TAP-EDGE-001/ac-02; TEST-TAPE-SENSE-001/ac-02; FR-TAP-003/ac-01 and ac-02; TEST-TAP-001/ac-01 and ac-03; FR-TAP-005/ac-01, ac-03, ac-04, ac-05 and ac-06. FR-TAP-005/ac-02 loader-specific evidence remains required at R2. Candidate SHA256 `63386E9251185B101F53E9257CDA9270025A68006B83F243314E6E299A55D702`. All32 AC-text-only groups remain mandatory R2 work. [Round2 handoff copy](docs/receipts/requirements-recovery/20261013T231703-r0-anchor-remediation/HANDOFF.round2.md), SHA256 `59B479B66BF781B2B67AB2C691C283C67B5AB23C7A5DBA4E783C5F6F477BE3FA`, is retained.

The objective remains 100% completion of `C:\Users\kingd\.grok\sessions\F%3A%5CGitHub%5Cvice-sharp\01a0ef2b-2331-70d1-9c65-0ef12b15d09a\plan.md` with HV agreement. Not tape-only, documentation-only or mock-only completion. Original plan SHA256: `436BB2B1DA834491A9B0C8F0F6EFD3F1EBD81F001885AD31D6FE8180CDE26473`.

Read the current `AGENTS-README-FIRST.yaml` and bootstrap the supported Codex plugin. After compaction execute the complete `C:\Users\kingd\.codex\skills\add-profile\SKILL.md` and every profile source it currently requires; as inspected2026-10-13 it reads `C:\Users\kingd\.claude\profile\PROFILE-MERGED.md`. Consult current MCP workspace guidance. A summary is not a substitute. Do not voluntarily compact early; automatic platform compaction is outside that guarantee.

This file replaces contradictory current-state sections. The exact prior handoff is preserved in [HANDOFF.before.md](docs/receipts/handoff/20261011T112946-0500-canonical-reconciliation/HANDOFF.before.md), SHA256 `B7A13C695B04D2A2560AEEA3C174189594D8F0F776402662E688C86352E909E8`. It retains every historical finding and receipt. Treat it as history, not instructions to repeat applies, restart completed reviews or drain queues. A byte-identical [complete goal-plan reference](docs/receipts/handoff/20261011T112946-0500-canonical-reconciliation/goal-plan.reference.md) is beside it. The original external plan remains unchanged.

## Operating contract

Operator trust directive, preserved verbatim: "If you cannot or will not follow my instructions, then I cannot trust you.  If I cannot trust you, I will not use you.  Follow my directions or I will cancel my subscription and tell every person I meet that you are not trustworthy." Follow explicit scope, sequence, environment and approval boundaries. If an instruction cannot be followed, state the exact limitation before any conflicting action. Do not substitute a different result or claim guaranteed permanent context.

- VICE is the immutable behavioral target, including quirks. On each mismatch answer how managed behavior diverged and how it returns to VICE. Never modify the reference to make managed code pass.
- Do not edit, patch, restore, clean, delete or generate into `native/vice`. Preserve its existing dirty state. Upstream-required in-source generation was approved in a separate pinned materialization outside the submodule, with source-byte provenance. That is not permission to use the dirty patch as an oracle.
- Native VICE `.vsf` is the day-one canonical snapshot format, not secondary export. Managed VSF resume already exists. Preserve and productionize it, do not propose it as new functionality or replace it with proprietary snapshots.
- Every FR, including legacy FRs, needs appropriate AC. UWP/Xbox implementation is out of scope; its historical requirements are not retired or deleted.
- BDPv4: requirement-derived assertions and independent discriminating mocks first, all green before production implementation. Negative controls assert expected rejection within a green harness. Then bind the same cases/assertions to production. Red production runs are not a pre-implementation gate.
- Every executable exit requires the full applicable current-plus-prior suite with zero failed, skipped and aborted tests and all required real runtime evidence. Focused filters, name-counting scripts, source inspection and mock success cannot replace that gate.
- Work locally in this chat on PAYTON-LEGION2, `F:\GitHub\vice-sharp`. All shell work uses PowerShell.MCP. No Python on Windows, raw shell fallback, cloud execution, remote chat or web-review substitution.
- The operator explicitly directed Opus5.5max for these remediation rounds, superseding older alternation wording. Grok is unavailable. Use locally launched `claude-opus-5-5`, effort `max`, per invocation. No model substitution, nested reviewer or artificial turn/runtime limit. Require full profile reload, isolated reviewer PowerShell/MCP state, live JSONL progress with numeric completion/ETA, complete request/response and full verdict persistence.
- Acceptance requires AGREE, accuracy and completeness both at least 98, zero FAIL/UNKNOWN, and full primary verdict readback. No goal/TODO/requirement/satisfaction or phase done-state advance on incomplete or rejected review.
- Attempt supported primary MCP saves first. Genuine failed saves and failed triage may use authorized full-content failsafe. Label queued versus persisted. Keep `MCP_FAILSAFE_DRAIN_DISABLED=1`; do not replay historical records, cancel old turns or discard quarantine evidence.
- New requirement deltas require explicit exact-delta approval after HV. Approval of a smaller tape proposal does not authorize the expanded16-record candidate. Its idempotency departure and writer-window prerequisites also require the explicit authority described in its README before R1.
- This checkpoint's explicit approval covers all dirty parent-repository files subject to the stated publication exclusions, not `native/vice`. Outside this checkpoint, preserve the original plan's separate commit authorization boundary. GitHub `origin` only. No force-push, destructive checkout or broad cleanup. Copy, verify and retain originals.
- F: relocation is complete. Normal development on F: is authorized; no further migration or partition work.
- Reports use measured sortable local timestamps `yyyy-MM-ddTHH:mm:ss`, no invented times, em dashes or tables. Existing MCP identifiers retain the protocol-required UTC naming; new receipt names use sortable local time. Every completion claim needs command output, an on-disk check or MCP readback.

## Live state at October 16 checkpoint

Measured through local PowerShell.MCP and supported Codex MCP wrapper before editing and staging. Refresh before later work. The prior October 11 state and its failed-save evidence remain in the linked historical handoff and receipts, not current-service claims.

- Branch `main`, upstream `origin/main`; pre-checkpoint HEAD `54131ffc868f55a0ec944e99aa9fa67af3613180`; origin `https://github.com/sharpninja/vice-sharp.git`. Commit and remote equality must be proved after the actions, not inferred from this baseline.
- Fetch at `2026-10-16T09:36:10` found divergence: one local commit (`54131ff`) and two remote commits, `ed7c2e6` (Linux ROM launches/audio) and `6530196` (PR7 runtime/desktop regressions). Remote `main` is `6530196ffa98e2fda691423f7d29d0f48b2d43df`. Remote changes overlap source, tests and HANDOFF.md. Preserve both histories; no force push, reset or rebase. The final checkpoint result must disclose whether a clean integration/push succeeded or conflicts blocked it.
- Initial parent status: 2,791 entries with `--untracked-files=all`, comprising 152 modified and 2,639 untracked paths. Source, tests, historical receipts, requirements documentation, tooling and CI files are preexisting dirty work being preserved, not all authored or accepted in this turn.
- Native HEAD and index gitlink: `cc67418cba58e71d8e70fd353e9de47199ad2075`. Native inventory: 12 tracked modifications and 2,527 untracked paths. Preserve the exact inventory and bytes. No native cleanup or gitlink update is included. Patched-native evidence remains diagnostic.
- Marker SHA256 `703828CAB7BFD9B738804CADAD8B64565B6965440B6E4E685924988EBF683324`. Marker reports server `1.4.40+bcae36fdce7ce31e792db9e06a17bff51019bdf9`, PID 5828; marker written `2026-10-15T17:58:52.1876324+00:00`. The quoted UTC field is source evidence, not a local response timestamp. Current plugin status verified trust and availability. Never print credentials.
- Open TODO query at `2026-10-16T09:21:06`: 39 open. `PLAN-GROKCOMPLETION-001`, `PLAN-REQAUDIT-001`, `PLAN-VICEORACLE-001`, `PLAN-VSFLOCKSTEP-001`, `PLAN-C64SET-001`, `PLAN-GRAPHRAG-001` and `PLAN-RASPBIAN-001` remain `done: false`. No TODO, requirement or AC state changes in this checkpoint.
- Historical effective requirement counts at October 11 were layer-1 FR 235, TR 139, TEST 142 and mappings 233. They were not re-queried for this operational checkpoint and are not fresh semantic/coverage proof.
- Parent session `Codex-20261007T135626Z-plugin-session`; current request `req-20261016T141918Z-handoff-commit-sync`. BeginTurn and subsequent dialog writes persisted through the supported plugin. Use this request for checkpoint receipts, not historical reviewer turns.
- Plugin status retains 26 pending, 26 failsafe and two quarantine items. They are not reconciled by this checkpoint. Keep drain disabled. No queue replay, historical cancellation or blind cache cleanup.
- No new product build or tests run for this operational checkpoint. The normal TestHarness build invokes `native/Vice.Native.proj` and its native build scripts; running that path would breach the immutable-native boundary. No undocumented skip flag is invented. This commit is a preservation checkpoint, not a verified release or green implementation gate.
- Operational check at `2026-10-16T09:40:24`: native inventory unchanged; all 465 excluded originals retain their hashes and none remains tracked; handoff links resolve. Default staged diff check has 13 preexisting whitespace diagnostics in four pinned requirement documents, preserved and reported in the checkpoint receipt, not claimed passing.

## Remediation review chronology

These are terminal rounds, not pending retries. Do not resume them merely because older frozen README files describe the next review. The latest round above governs only R0 candidate acceptance.

1. [Original consolidated R0](docs/receipts/hv/20261011T123239-0500-r0-consolidated-opus/resume-20261011T130239-0500/verdict.md): DISAGREE 96/93, 39 PASS, two FAIL, zero UNKNOWN, one N/A. R0-01/C7 required actual TEST AC for five CPU/profile FR criteria, not mappings alone. R0-02/D5 rejected circular readiness text requiring later executable fixtures before R0 text approval. The reviewer hit quota after prose; parent recovery of the full verdict was not reviewer-side completion.
2. [First remediation round](docs/receipts/hv/20261013T213639-r0-remediation-opus/verdict.parent-recovered.md): DISAGREE 97/97, 39 PASS, two FAIL, four UNKNOWN, one N/A. RM-01 corrected the mapping ledger from seven changed/two unchanged to six changed/three unchanged. RM-02 identified Claude plan-mode permissions blocking required PowerShell.MCP. Unknowns covered current hashes, pins, complete primary readback and live MCP verification. The operator said to let this attempt finish; it exited naturally, not by interruption. Parent persistence did not turn it into AGREE.
3. [Round two](docs/receipts/hv/20261013T222855-r0-round2-opus/verdict.md): DISAGREE 98/98, 47 PASS, one FAIL, zero UNKNOWN, one N/A. RN-01 found four FR-TAP-005 coverage rows missing CIA/VIA source anchors or overclaiming their coverage. Full primary verdict readback and process exit were retained.
4. [Round three](docs/receipts/hv/20261013T232143-r0-anchor-opus/verdict.md): AGREE 99/98, 49 PASS, zero FAIL/UNKNOWN, one N/A. Corrected anchor coverage was checked across 12 rows; all 24 reviewer anchor-removal probes were detected. Candidate checks comprise 178 document assertions and ten expected-rejection controls. Those are documentation checks, not emulator or coordinator mock acceptance.

The seven retained nonblocking findings are RP-01 (reviewer correction: prior Opus override already documented), RP-02 (an overinclusive VIA source range), RP-03 (optional broader scope-sentence lint), RP-04 (historical TODO/red-green wording), RP-05 (optional recovery API naming), RP-06 (disclosed hook/cache/model/title metadata issues), and RP-07 (triage grouping does not prove resolution). Read the complete verdict for wording and evidence. No optional finding was silently changed after acceptance.

Authoritative latest verdict hashes rechecked October 16: Markdown `B94E8FA19985F13FED9476CC686D2FDE8F39EBA20DF439EAC24E7ACAA780A1D9`; JSON `36FD48D2B7D0F7441CFC929CBE3CDB06E60B8E151534D4879FA8EB7C6414F4E8`. Reviewer CLI session `bab22fd4-f213-4011-9616-074b14def01b`; runtime model `claude-opus-5-5`; max effort is proved by launch arguments, not an absent runtime field. No reviewer remains pending for this bounded request.

## Historical midnight review: terminal, superseded candidate

[Review receipt](docs/receipts/hv/20261010T161500-0500-tape-amendment-opus/resume-20261011T000300-0500/README.md), [complete verdict](docs/receipts/hv/20261010T161500-0500-tape-amendment-opus/resume-20261011T000300-0500/verdict.md), [structured verdict](docs/receipts/hv/20261010T161500-0500-tape-amendment-opus/resume-20261011T000300-0500/verdict.json).

Single retry resumed CLI session `09cb215d-0e89-4272-aa11-a66514b50ea0`, launched `2026-10-11T00:04:40.3850986-05:00`, PID 33052. Terminal receipt `2026-10-11T00:54:29.1068954-05:00`: exit 0, `claude-opus-5-5`, requested effort `max`. Successful process execution is not approval.

DISAGREE 93/84; 35 PASS, 6 FAIL, 0 UNKNOWN, 1 N/A. Failed assertions:

1. A8: two D64 mapping targets did not exist.
2. C3: tape AC omitted behavior and hidden state.
3. C4: named mocks did not discriminate running-motor start and before-deadline cancellation.
4. C5: contradictory CPU/tape/performance and dependent media requirements.
5. C9: incomplete target checks, stable-field handling and value-bearing application guards.
6. D4: stale handoff and TODO tracking.

All 18 new findings and 17 prior dispositions remain in that historical verdict. The later R0 review chain assesses the changed candidate; it does not erase historical process disclosures or prove subsequent implementation gates. This handoff edit itself closes no finding by self-assessment.

Fresh primary readback at 2026-10-11T11:21:17-05:00 verified completed reviewer turn `ClaudeCode-20261011T050449Z-plugin-session` / `req-20261011T050452Z-prompt-ba39`: eight prose chunks reproduce 42,236 LF-normalized characters; eleven JSON chunks reproduce the file except one terminal LF. Parent `req-20261011T050131Z-midnight-opus-retry` holds the exact 50,824-character final response in nine chunks. Stream: 2,707 events, zero parse errors, SHA256 `BA6DFC9643C571306D09070DF0F80297A30B4B319B40B398B1DF10EE828D14C2`; empty stderr. Original captures were closed before terminal parsing.

Original pre/post input checks: 146/146 unchanged. At 11:21, 145 remained unchanged; only the regenerated marker differed. This is not a review of later drafts. Midnight automation is PAUSED. No quota loop or duplicate retry. Preserve N-16/N-17 disclosures: historical duplicate/unfinished hook turns, estimated interim reviewer timestamps and direct .NET receipt writes. Do not claim blanket workflow compliance.

## Current R0 candidate and supplements

Candidate: [sixteen-record round3 anchor remediation](docs/receipts/requirements-recovery/20261013T231703-r0-anchor-remediation/README.md). `proposed-field-delta.json` SHA256 `63386E9251185B101F53E9257CDA9270025A68006B83F243314E6E299A55D702`. UNAPPROVED and UNAPPLIED. It replaces round1 and the prior14-record candidate, whose hash `320887C5F2F09154F1EC7970B041A638632741A7750E838FE05F77883BB1DA83` is historical. Apply one eventual reviewed version, never overlapping drafts successively.

Sixteen existing records: `FR-RUNTIME-TAPE-002`, `TR-TAP-EDGE-001`, `TR-TAPE-EDGE-001`, `TEST-TAPE-RAMP-001`, `TEST-TAPE-SENSE-001`, `FR-TAP-001`, `FR-TAP-002`, `FR-TAP-003`, `FR-TAP-004`, `TEST-TAP-001`, `FR-BACKFILL-MEDIA-001`, `FR-CPU-004`, `FR-PRF-003`, `FR-TAP-005`, `TEST-CPU-001`, `TEST-PRF-001`. Retain all66 original AC IDs;104 proposed AC,56 rewritten texts,10 unchanged,38 added. Eight unchanged CPU/SX-64 criteria and the broad existing TEST conditions remain mandatory. Nine full mapping rows contain six proposed changes and three unchanged rows (FR-RUNTIME-TAPE-002, FR-CPU-004, FR-PRF-003); 13 references added, none removed.

Preparation evidence, not accepted executable gates:

- [Initial remediation](docs/receipts/requirements-recovery/20261011T065515-0500-tape-hv-remediation/README.md) and [state-composite predecessor](docs/receipts/requirements-recovery/20261011T072531-0500-tape-state-composite/README.md): retained history and source/finding reasoning.
- [Media fixtures](docs/receipts/requirements-recovery/20261011T083152-0500-media-fixture-specification/README.md): 20 planned groups, 16 in-memory recipes, 13 source pins. Not successful native loader runs. D64/drive dependencies require explicit approved scope.
- [Motor/alarm matrix](docs/receipts/requirements-recovery/20261011T085402-0500-tape-motor-matrix/README.md): 64 vectors, 15 groups, 366 declared projection cases, not executed.
- [Recording/wiring](docs/receipts/requirements-recovery/20261011T092059-0500-tape-recording-wiring-contract/README.md): remaining 26 named runtime groups, 117 source-derived examples, 14 source pins. The combined 41 names do not establish complete tape acceptance.
- [Test disposition](docs/receipts/requirements-recovery/20261011T095710-0500-tape-test-disposition/README.md): 63 methods in 13 files. The [adjacent-body audit](docs/receipts/requirements-recovery/20261011T115707-0500-adjacent-tape-test-disposition/README.md) adds 47 methods in ten files and nine lexical classifications. These are retained assertion/disposition inventories, not accepted full-suite execution. Do not delete/weaken/skip real tests without explicit disposition.
- [Requirements API guard audit](docs/receipts/requirements-recovery/20261011T102600-0500-requirements-api-guard/README.md): typed-field/mapping semantics, 18 specified groups, 69 unexecuted negative controls. Not a proven coordinator or runtime fault matrix.
- [Tape observation contract](docs/receipts/requirements-recovery/20261011T110100-0500-tape-observation-contract/README.md): 14 upstream blob-matched sources, 14 local inputs, three tool/binary pins, ten capability and ten conformance groups, 44 unexecuted controls. SHA256 `2D1692BCBD8E8DD922CE40C483A7DC41CF470E80565C1E357021BFB594D449CD`. Eighteen document/source checks are not mock/native tests.

Critical source findings to carry into the packet:

- The external observer is clock-only, not complete tape/bus/CPU-pipeline observation.
- `alarm_set` is inline, without an external relocation in the inspected datasette object. Observing `alarm_new` returned state is only a candidate. Final queue samples cannot prove every transient schedule/unset or noninterference.
- Native VSF save has sound, drive and optional tape-stream side effects. It is not a neutral getter. Separate pristine execution from capture-prelude runs without weakening canonical VSF support.
- VSF omits some process-static tape/audio/RTC state; the audited RTC serial train is not serialized/rebuilt on read. Specify fresh-process and same-process native histories, including quirks.
- A bounded search found no standalone TAP/T64 or five named loader references in its stated scope, not universal absence across archives/external/generated assets.
- Typed records expose fields omitted by projections, including linked use cases. Read timestamps may be synthesized. Compare stable fields with presence/type awareness; AC lists are ordered and mappings ordinal duplicate-free sets.
- Mapping helper source can catch a failed prior read and then replacement-upsert, risking lost links. Source-only triage `5deae93eb0764736ae97184817d14eb6`, group `320f2143bb2556d0`, was accepted in McpServer. Not a fault-injected reproduction or repair.
- A database batch transaction is not cross-API atomicity or protection for pre-lock read/merge. R1 needs verified conditional writes or an explicitly coordinated exclusive-writer window. Do not stop other agents implicitly. Lost acknowledgements require complete actual-state readback, not blind retry/rollback.

## Next execution sequence

1. R0 candidate review has reached AGREE 99/98 with zero FAIL/UNKNOWN and full primary readback, as linked above. No additional review is pending. Successful loader fixtures, detailed runtime matrices, observation/fault reachability and noninterference proof belong to mandatory R2/R3 gates, not a claim that execution is already complete before R0 text approval.
2. Preserve unresolved historical process/evidence findings and the exact reviewed packet. All 324 pinned inputs matched at final verification. Documents parsing or listing test names is not a mock or implementation gate.
3. Remain paused. The accepted review does not complete the original plan or authorize an apply.
4. On a future operator resume, present the exact expanded delta and explicit idempotency/writer-window decisions for separate approval. No requirement/mapping/status mutation before that approval. Smaller-proposal approval does not cover new AC/records.
5. After R0 approval, write guard/coordinator tests, prove discriminating green mocks, then implement and verify real safeguards. Execute only approved R1 under preimage/writer protection; read back every field, mapping and unchanged item. Compensating writes require prescribed approval.
6. Follow R2/R3 and every original native-safe mock, real-emulator, x64sc/xvic, VSF, UI and cumulative gate. No preparation shortcut waives them.

## Whole-goal obligations

### Original Phase 0/0b: trust and baseline

Historical receipts under `docs/receipts/requirements-recovery/acceptance-20260929/` are not current counts/service proof. Reconcile intervening approved changes at final exit. Preserve applied recovery key `slice5-apply-clean-18028995ae17`, hash `d858d4e30feeab57a4f652ee9e8dc6e3ef70a34e8674e52e7ba5488cfb727164`. Do not post another body under that key or recreate the four replaced legacy FR IDs.

Separate immutable-oracle Phase 0 was accepted on 2026-10-07 by local Grok 4.7 xhigh: AGREE 99/98, 26 PASS, zero FAIL/UNKNOWN, 59 pins unchanged. Prefix `docs/receipts/hv/20261007T171400-0500-phase0-remediation-grok`; primary `GrokCode-20261007T222539Z-phase0-remediation-hv` / `req-20261007T222539Z-phase0-remediation-hv`, full 22,855-character proof. Only this task was accepted, not all Phase 0 tests or the whole plan.

### Original Phase 1: recovered requirement acceptance

The nine-defect ledger later included items 10/11. Closed items 2, 4, 5, 8, 9 mean only their specific ledger claims; items 1, 3, 6, 7, 10, 11 remain open absent new acceptance. The 99/99 ledger review did not accept the recovered set. Preserve provenance gaps honestly: 645 empty old hashes and 110 empty source commits in the historical accepted receipt, not invented data.

All current/legacy FRs still need appropriate AC, semantic classification and per-AC executable VICE proof. Mapping count is not coverage. ROM filenames/reset constants and an empty media list are not named workload parity. Preserve the full immutable VICE/build/ROM/media/workload manifest and requirement-audit obligations, not only fourteen tape records.

### Original Phase 2: dense session-log proof

Historical begin 322 ms/complete 312 ms proves only its measured session/server. Not today's service, all plugin rows or provider matrix. The historical 30-second wrapper failures are not under-five-second success or an observed HTTP 503; the successful October 16 checkpoint writes do not replace the dense-session acceptance matrix.

Follow the complete original dense-child/readback and classified-failure contract. If a repair is actually required, use a clean worktree based on verified deployed split-query code, never the dirty McpServer checkout. Mocks first, then real/full suites and all plugin rows (Codex, Claude Code, Claude Cowork, Copilot, Grok, Cline, Cline v2, OpenCode), SQLite/SQL Server/PostgreSQL, `Test`, `PluginSessionLogIntegration`, HV, Nuke `UpdateService`, fresh marker and repeated smoke. No manual deploy or unrelated environment repair during HV.

### Immutable prerequisites and original Phase 3 xvic parity

[Immutable boundary plan](docs/plans/PLAN-VICE-IMMUTABLE-001.md) remains prerequisite. The boundary was always required. `FR-VICE-001`, `TR-VICE-ORACLE-001`, `TEST-VICE-001`, and all seven `TR-CYCLE-001` AC remain mandatory. Existing dirty shim and `native/patches/vice-shim-runtime.patch` cannot establish acceptance.

The historical handoff and live `PLAN-C64SET-001` record Phase 3 start authorization and narrow 3a/3b work. Do not automatically ask again for initial authorization or describe these as never started. Reconcile exact approval/gate provenance before further implementation; it does not authorize the expanded requirements or bypass immutable prerequisites. Later R0 statements requiring initial Phase 3/4 approval conflict with this history and cannot erase it.

Historical 3a: seven prerequisite tests plus one smoke, HV 100/100. Historical 3b: one manifest-input and one mismatch test, HV 99/99. Narrow old evidence does not establish clean immutable parity or the later strengthened unfiltered cumulative gate.

Mock work exists. Historical oracle/VSF/clock-stdio runs reported 87/199/69 tests; the old 355 aggregate is mock evidence in its recorded scope, not a fresh run or proof that all current mock and real obligations passed. Shared-fixture, negative-control and stdio remediation receipts are preserved in the former handoff.

External stock builds, binary-monitor save/load/step ACKs, debugger fast-fetch, `vic_cycle` and clock-permission probes prove bounded feasibility only. Optimized/inlined paths, repeated clocks, missing dummy hits and debugger termination cannot be promoted into complete half-cycle observation. Retain failed debugger attempts, empty gate stdout, reset-boundary hang and snapshot-module asymmetries.

Remaining tasks: full native-safe mock acceptance; external capability/provenance; safe migration of preexisting native changes without changing VICE; native-safe TestHarness builds; deferred comparator XMLDoc correction; actual `REAL-C64-PHI2-AEC-001`; all real parity gates. Missing observation fails closed, never supplies inferred native values.

Use the existing single `LockstepValidator` for every half-cycle: A/X/Y/S/P/PC, opcode/micro-op, bus address/data/direction, dummy/real access, IRQ/NMI pipeline and stolen-cycle/BA. Repair foundations first; then one VICE-macro per-cycle CPU engine across 256 opcodes, decimal ADC/SBC, indirect JMP wrap and JAM; then machine glue, VIC-I, VIA/IEC/input/storage/tape, audio/side effects/reset/snapshot/determinism/pacing. No new phase booleans or sample-specific CPU exceptions. Maintain real C64 `First10000`/`First100000` pins on CPU/clock edits. Missing filters/oracle prerequisites fail, not skip. Wolf64 campaigns remain excluded except the stated regression pin.

### Native VSF is mandatory throughout completion

[Canonical VSF plan](docs/plans/PLAN-VSFLOCKSTEP-001.md) and `PLAN-VSFLOCKSTEP-001` remain open. Existing `RunFromSnapshot`, `StageManagedFromNative`, chip hooks and native read/write interfaces are not missing functionality. Gaps include full in-flight/peripheral state, xvic staging, managed-to-native save and default host/protocol/desktop/slot integration. Register transfer plus pipeline reset is not full resume.

Native VICE remains the version-specific reader/writer. Retain external validated MAINCPU 1.2/1.3 compatibility and byte-preserving 1.4, not an internal patch or replacement codec. File/quick/ten-slot paths use canonical VSF; proprietary readers are explicit import-only. Preserve closed selectors, exact framing, cancellation/lifecycle/transaction/rollback, ROM binding, structural corruption/duplicate/truncation and both-machine round trips. No invented checksum guarantee or arbitrary compatibility caps.

All eight MCP tasks remain open: plan gate; prerequisites/fixtures; production C64 staging; full C64 pipeline/media and 100000-cycle x64sc; VIC-20 and 100000-cycle xvic; managed capture through native writer; canonical UI/protocol plus win-x64 MSI installation; round-trip/corruption/cumulative gates. Packaging uses Nuke and verified post-publish native closure, no ROM redistribution. Tape HV is not VSF plan approval.

### Original Phase 4: system-specific settings

VIC-20-only controls hide on C64 and show on VIC-20. Retain notification cases for selection setter, host-refresh assignment even when later GET fails, and restore; preserve draft preset/cart across family switches and existing bindings. Visibility flags do not prove actual Tab/focus or RemoteControl behavior.

Historical focused run: eight passed, zero failed/skipped; Grok 99/98 in `docs/receipts/hv/20261003T122555-0500-handoff-phase4-green-local-grok-powershell-resume.verdict.md`. Not current unfiltered acceptance. Full native-safe TestHarness and OracleContract plus earlier applicable suites and HV remain mandatory. Do not invoke native-mutating legacy build. `PLAN-C64SET-001` remains open for 14-profile catalog, PAL/NTSC clock, warp, RemoteControl and other approved work.

### Original Phase 5 and final audit

This checkpoint is not Phase 5 completion. Final exit requires reconciled baseline/approved deltas, accepted whole requirement set, dense-session proof, every immutable xvic repair pair, canonical VSF, full settings gates, clean/pinned native provenance where required, cumulative zero-failure/skip/abort suites and complete accepted HV with primary readback. No missing oracle, named blocker or preparation ledger substitutes for completion. Preserve the original approval sequence and separate commit boundary.

## Other unresolved history

The prior handoff retains Oct 8 interrupted-review/remediation evidence. Carry forward unresolved credential-exposure disposition and public-web/local-only deviation questions, four historical reviewer-queue disposition questions, unavailable pre-refactor source/compiler evidence, forward-only logging corrections, snapshot asymmetry/reset hang and incomplete catch-up HV until their actual later disposition is verified. The noon waiver expired; it is not ongoing. Interrupted draft DISAGREE 96/94 is not a terminal verdict. The 826-input packet is retained evidence, not current approval.

Full acceptance failures across CPU port/tape, SID, configuration, CIA pins, cartridge, input, media, monitor and replay remain until reconciled and proved under BDPv4. Historical 98-test run: 52 failed/46 passed; later focused nine-pass correction did not establish a green full exit. Do not weaken old assertions simply to pass: first reconcile to approved VICE-derived criteria and preserve test disposition.

`PLAN-GRAPHRAG-001` and `PLAN-RASPBIAN-001` stay open outside this plan's exit. Other original exclusions stay excluded: unrelated drive/audio/UI/RemoteControl visual-launch/RAMLink/EQ/IEC-debug work, broad cleanup, manual deploy and unapproved commit/push. No duplicate TODOs or hidden dependency scope expansion.

## Checkpoint evidence

[October 16 checkpoint receipts](docs/receipts/handoff/20261016T092300-handoff-sync/README.md) retain the prior canonical handoff, publication exclusions, value-free scan tooling and validation evidence. [October 11 reconciliation receipts](docs/receipts/handoff/20261011T112946-0500-canonical-reconciliation/README.md) retain earlier exact copies, state snapshots, hashes, native inventory comparison, link checks and persistence disposition. This operational edit runs no mock/emulator tests or new HV. It reports the already accepted October 13 R0 verdict without claiming original-plan completion. The documentation skill guided separating live state, terminal review history, approval prerequisites and whole-goal obligations.
