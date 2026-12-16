# Phase E per-cycle 6510 engine

Slice plan for [Phase E step 4](../receipts/handoff/HANDOFF.lockstep-plan.md#phase-e-c64-half-cycle-lockstep-against-the-immutable-oracle) and [goal decision 7](../receipts/handoff/20261011T112946-0500-canonical-reconciliation/goal-plan.reference.md#locked-decisions). The reference is x64sc at `cc67418cba58e71d8e70fd353e9de47199ad2075`. Payton reaffirmed on 2026-11-26 that VICE parity is the requirement and that testing should continue under the existing lab rules.

**Prerequisite for lockstep, directed by Payton on 2026-11-26.** Complete
the functional requirement and all source-derived acceptance criteria for
each of the 256 MOS 6510 opcode bytes. Every criterion must have a TDD case.
The complete opcode TDD suite must pass 100% before any lockstep evaluation
resumes, including interim boot-prefix comparisons. While this prerequisite
is open, use the pinned source and mock-first unit tests to drive the work.
The existing lockstep receipts record earlier observations.

## Evidence for the change

- The reset source at `6510dtvcore.c:417-427` performs machine initialization and then one vector pair. The first managed C64 probe found two vector pairs because the machine and clock both reset the registered CPU. Candidate `c5c13cd8` has one pair on both hosts. The fetch divergence below remains after that lifecycle fix.
- After the reset vector, the real managed CPU reads `FCE2=A2` on its first tick, reads nothing on tick 2, then reads both `FCE3=FF` and `FCE4=78` on tick 3. All four captured PAL and NTSC profiles show this shape. Native raw access records put the `FCE2` fetch at CPU clock 6 and the following reads at CPU clocks 7 and 8. The gate closes at clocks 7, 8 and 9 respectively. Neither an index offset nor a register snapshot can make two completed bus operations on one managed tick become operations on separate clocks.
- A current-source cold boot capture covers all 14 selectors on both hosts. The native debugger's first 12 gate rows per model retain 896 raw and normalized lines identical to the corresponding prefixes of the 100,000-cycle references. The debugger also yields 168 native gate register samples. A is unavailable at all 168 gates, X and Y at 28 each, and S at 15. The native first closing gate at 7 projects the `$FFFC` read and retains `$FFFD` and the first opcode as ordered raw extras. The managed capture reads the vector synchronously during reset and produces the first opcode on tick 1. Its tick 2 has no transfer in all 14 cases, even when compared from the actual first-opcode anchor. With the KERNAL sequence on 13 profiles, VICE reads `$FCE3=$FF` at gate 8 with `X=$00`. At gate 9 it fetches `$FCE4=$78` with `X=$FF, P=$A4`. The managed tick 3 has the same X and P and issues both reads together. Ultimax begins with `SEI` at `$E000`, reads `$E001=$A9` at gates 8 and 9, and holds `PC=$E000` at gate 8. ViceSharp advances the PC by tick 2 and reads `$E001` once. On that cartridge, VICE reads the `STA` operand at gate 12 and writes `$0000=$2F` at gate 13. ViceSharp combines the read and write on tick 6. See `TestResults/phase-e-entry-20261124T141258/cold-boot-gates-two-hosts.json`.
- In the controlled `TEST-CPU-001/ac-12` IRQ workload, the managed state checkpoints and the stack bytes agree with the native early and late cases. The actual bus still differs. The early native case reads `803D` twice at the interrupt acknowledge boundary before the first push. The managed capture records one read of `803D` between the operand and first push. In the late case, native reads `803E` three times after the NOP opcode, including two dummy reads, while managed records one. A plain managed `IBus.Read` supplies direction, address and byte. The engine must classify its actual dummy cycles when it issues them.
- The transition source is `c64/c64cpusc.c` `FETCH_OPCODE` and `CLK_INC`, `6510dtvcore.c` opcode and IRQ macros, `mainc64cpu.c` BA checks and interrupt delay, and `viciisc/vicii-cycle.c` and `vicii-fetch.c` for VIC arbitration. `GET_IMM` reads the latched second fetch byte. The deferred managed operand read comes from `CompleteDeferredImmediateLoad` during the next fetch path.
- At local candidate `c5c13cd8`, Linux and LEGION2 produce one vector pair and identical managed transfer groups on all six measured inputs. The first CPU transfer after the matched boot-opcode anchor still differs at native half-cycle 3 and managed tick 2.
- The pinned x64sc non-DTV switch maps all 256 byte values to 222 dispatch bodies. Its fetch table selects two fetch clocks for 176 opcodes and three for 80. The 12 RAM JAM cases are `02, 12, 22, 32, 42, 52, 62, 72, 92, B2, D2, F2`. The source map includes each opcode's case line, shared dispatch aliases, expressions and macro-definition lines. Each source file is checked against its pinned Git blob. See `TestResults/phase-e-entry-20261124T141258/x64sc-opcode-dispatch-20261124T192604.json`.
- The native single-instruction fixtures cover those 256 opcodes and 45 boundary cases on both PAL VIC-II variants, MOS6569R3 and MOS8565. Stock and observer agree on the successor PC, CPU registers, clock and JAM result for each case. The two model traces agree on all 1,071 base-case and 150 boundary-case raw transfers, including address, byte, access kind and clock. Thirty-two branch paths and six addressing paths also agree with source-derived transfer sequences. The comparison accepts one matching mock and rejects nine negative controls. See `TestResults/phase-e-entry-20261124T141258/phase-e-opcode-cross-vic-20261124T193413.json`.
- The current managed C64 engine executes the same 301 fixtures on both PAL variants, with the same 64 KiB seed-1 VICE RAM image, monitor writes and registers. Both managed models give identical results. [The parity checker](../../tools/immutable-vice/Test-C64OpcodeParity.ps1) compares every recorded access and the terminal state. For each model, 243 of 256 base cases and 31 of 45 boundary cases have a measured bus difference. Equal terminal CPU registers conceal 154 of those base-case differences and 29 boundary differences. The current managed tap does not report access kind for any case, so the checker cannot establish exact parity on any of the 301 cases per model. See `TestResults/phase-e-entry-20261124T141258/phase-e-exact-opcode-*.json` for the first observed difference in each case and the hashes of the input receipts.
- LEGION2 compiled revision `aedc62ee0189652421f5b3386f4b2f4efc9c5e54` in an isolated worktree and ran the exact same hashed archive. The Windows focused Nuke TRX has four passed, zero failed and zero skipped. All 602 managed cases on both PAL VIC-II variants agree with Linux on every captured case field, including raw bus direction, byte, clock and terminal registers. Each host reports 243 base and 31 boundary differences from VICE per model, with dummy access classification absent from all managed cases. See `TestResults/phase-e-entry-20261124T141258/legion2-opcode-replay-completed/cross-host-opcodes.json`.
- The native bus adapter emits both dummy directions as `dummy` in `VICE_OBS` v1. With `VICESHARP_BUS_RAW=1`, the matching raw `VICE_BUS,access` record distinguishes them. Its source clock is one less than the closing gate clock. Pair by emission order and verify clock, address, and byte. Keep the reported reset extras and snapshot preload records at their original boundaries. Linux and LEGION2 have the same ordered raw bus digest for all 14 reset profiles over 100,000 gates each, including 103,206 dummy reads and 96 dummy writes per host. The Linux and LEGION2 restored checkpoint captures match all 200,000 typed observations and their ordered bus digest. Each contains 13,164 dummy reads and 54 dummy writes over 100,000 gates. The normalized half-cycle window hash agrees with the earlier captures. Running the raw check against a normalized-only capture fails at the first restored gate because the access direction was not recorded. See `TestResults/phase-e-entry-20261124T141258/native-exact-direction-reset-cross-host.json` and `legion2-raw-checkpoint-completed/checkpoint-cross-host-exact.json` in the same evidence directory.
- The managed baseline identifies different causes for the failures. Absolute LDA reads the two address bytes and target byte on one managed tick. Taken BNE omits the fall-through read. Indexed INC omits the old-value dummy write. The 12 RAM JAM cases publish ordinary completion and advance to `$8001` where VICE holds `$8000`. `Indirect()` reads the pointer high byte from `$9100` where pinned `JMP_IND` wraps to `$9000`, yielding `$7E12` versus `$9112`. The current ADC and SBC helpers use binary arithmetic with either D flag value. Decimal witnesses show `$49+$51` yielding managed `$9A` versus VICE `$00` and `$00-$01` yielding managed `$FF` versus VICE `$99` at the same bus clocks.
- `FR-MOS6510-ISA-001/ac-03` has an exhaustive arithmetic witness for the Phase E NMOS target. Pinned stock x64sc executes `ADC` and `SBC` absolute,Y for every accumulator, operand, carry and decimal input on both PAL VIC-II variants. Both produce the same 524,288 accumulator and PHP status pairs and match a separate source projection. The current managed opcode entry produces identical matrices on Linux and LEGION2. Both match all 262,144 binary inputs. Decimal ADC differs for 125,572 of 131,072 tuples, including 43,992 status differences. Decimal SBC differs for 96,256 of 131,072 tuples, with equal status bytes. Six clocked immediate cases on each PAL board also reproduce all four decimal failures and both binary controls. The source distinguishes ADC's binary zero test, the intermediate sign and overflow after low-digit adjustment, and the final decimal carry. SBC uses the binary flags and applies decimal correction to A. See `TestResults/phase-e-entry-20261124T141258/decimal-two-hosts.json`.
- For the original R9 RTS and late IRQ tests, both pinned PAL VIC-II variants read `$8001=$EA` one clock after the RTS opcode and perform the stack dummy read on the following clock. Both managed variants omit the `$8001` fetch in all eight measured trials. With Timer A latch 17, pinned VICE shows IRQ pending on the last RTS gate, completes `LDA #$20`, then dummy-reads `$8005` twice before pushing. With latch 19, IRQ is pending on the LDA operand gate and `$8005` is an ordinary NOP fetch. Latch 16 has an earlier boundary: explicit `CIA1Model=0` completes LDA and the handler sees `$20`; `CIA1Model=1` takes IRQ before LDA and the handler sees `$00`. Holding CIA1 constant produces the same CPU transfer sequence on both VIC-II variants in ten paired cases. The current managed handler sees `$00` on both default profiles for latch 16. See `TestResults/phase-e-entry-20261124T141258/r9-rts-native-managed-comparison.json`.
- Eleven original R9 tests supply chained instruction programs with twelve measured successor boundaries per PAL variant. The pinned observer's 64 KiB RAM images match the original zero-filled test images with their specified memory assignments. Stock and observer agree on all successor registers and clocks. The two PAL variants agree on all 191 pinned transfers. The managed successor registers agree for all 24 runs, and the second transfer differs at every boundary: VICE reads the operand one clock after the first opcode and ViceSharp reads it two clocks after. The exact comparison accepted 24 correct mocks and rejected 192 altered mocks before the final real binding. See `TestResults/phase-e-entry-20261124T141258/r9-chains-cross-models.json`.
- In the R9 IRQ wait loop, pinned VICE performs 13 transfers per iteration, including the taken BEQ dummy read at `$8009=$00`. Both PAL VIC-II variants advance the debugger's IRQ delay by 13 between closing gates 86, 99 and 112. With Timer A disabled the delay also advances by 13 while the IRQ mask and source count remain zero. The original managed harness sees a 12-count increase with IRQ asserted, no increase with IRQ deasserted, and omits the `$8009` read. Its existing assertion expects 11 at a legacy debug boundary. See `TestResults/phase-e-entry-20261124T141258/r9-wait-managed.json`.
- In the R9 taken BNE program on both PAL VIC-II variants, VICE fetches `$8119=$D0` at closing gate 3224 and records 43 stolen gates before the `$811A=$05` operand read at 3268. The live PC remains `$8119` through the operand gate. At 3269 VICE dummy-reads `$811B=$00` and the live PC is `$811B`. At 3270 it reads `$8120=$EA` and the live PC is `$8120`. With DMA disabled, those four transfers occupy consecutive gates. The same managed programs omit the `$811B` read on both models with and without DMA. The 43 gates here come from real VIC-II arbitration. The legacy unit test injects 14 host ticks. The diagnostic bound the same assertions to eight native windows after eight correct mocks and 94 rejected negative controls. See `TestResults/phase-e-entry-20261124T141258/r9-wait-held-native-assertions.json` and `r9-held-bne-managed-{c64,c64c}.json` in the same evidence directory.
- The original R9 RTS stack-pull test starts at `$8000` with `SP=$F7`, `$01F8=$34`, and `$01F9=$12`. Both PAL VIC-II variants read `$8001=$00` on the clock after the opcode, dummy-read `$01F7=$00`, then pull the low and high bytes. The live PC stays `$8000` on both pull gates. The live SP is `$F8` at gate 10 and `$F9` at gate 11. GDB leaves the SP sample at the preceding peek gate unknown. The real managed run omits the second fetch at the same opcode-relative offset and performs the same stack-address reads at the same offsets as VICE. Managed ticks 4 and 5 show legacy states 2 and 1, while the original assertion expects those at ticks 5 and 6. Bind the assertions to the actual low-byte and high-byte reads and their closing registers. See `TestResults/phase-e-entry-20261124T141258/r9-rts-stack-comparison.json`.
- The live `FR-CIA-005` criteria already specify two Timer A underflows per output bit and rising external CNT for input. With identical CIA1 bus writes and Timer A latch 5, pinned MOS6569R3/CIA1 model 0 and MOS8565/CIA1 model 1 both start at the CRA write closing gate 82. Their CNT transitions run from 91 to 181, six clocks apart, and the eight falling edges carry `$A5`. Both latch the SDR flag and assert the IRQ at gate 177, two clocks after the last falling edge. With input selected and no external edges, neither transmits nor sets SDR IRQ. The real managed CIA1 replays the same writes at their native source clocks. It emits the correct bits with CNT edges two clocks early, latches SDR on its last falling edge at 173, and asserts IRQ at 174. `ciacore_intta` schedules the CNT event, and `ciacore_intsdr` schedules the completion flag. Follow both VICE stages when changing the managed device. The six mock cases and seven negative controls precede the binding to four native windows. See `TestResults/phase-e-entry-20261124T141258/cia-serial-timing-bound.json`.
- The extended CIA1 probes cover buffered `$5A` after `$A5`, SDR written after starting Timer A, Timer A latch zero, and CRA direction changes during a byte. The Timer A callback runs at clock 89 after that clock's observer sample and the first falling CNT is visible at gate 91. With latch zero, the two pinned CIA revisions show one falling edge at gate 85 and no further transitions or serial IRQ through gate 310. Both assert SDR/IRQ at gate 112 after the tested output-to-input change. In the buffered case, the ICR read at clock 187 returns `$89` and releases IRQ at gate 188 on both revisions. CIA1 model 0 clears the SDR bit at gate 188, and model 1 clears it at 190. They transmit the same two bytes. The baseline diverged from all eight native cases. See `TestResults/phase-e-entry-20261124T141258/cia-serial-pipeline-bound.json`.
- With Timer A latch 2, both pinned CIA revisions first drive CNT low at gate 88 after the Timer A callback at source clock 86. The last falling edge is at 130. The Timer A callback at source 131 shares the SDR completion clock, so both revisions expose the SDR flag at gate 132 and assert IRQ at gate 133. The first managed candidate asserted IRQ at 132 on both variants. The focused mock gate rejected that one-clock error before the collision fix. See `TestResults/phase-e-entry-20261124T141258/cia-serial-pipeline-short-mock/ViceSharp.TestHarness.trx` and `cia-serial-pipeline-collision-stages.json` in the same evidence directory.
- The initial serial candidate follows the serial event stages and model-specific ICR clear timing. It preserves pending events during in-memory snapshot replay. The real CIA1 devices built for C64 and C64C match all 10 extended probes and all four basic output/no-external-edge input probes. The focused Linux Nuke run with pinned ROMs passed 205 cases, with zero failures and skips, including 10 permanent raw CIA1 transfer replay cases. See `TestResults/phase-e-entry-20261124T141258/cia-serial-pipeline-verified.json`, `cia-serial-timing-verified.json`, and `cia-serial-pipeline-build-05/ViceSharp.TestHarness.trx`.
- LEGION2 then passed the same 205 named tests with no failures or skips. The detached worktree used base `aedc62ee0189652421f5b3386f4b2f4efc9c5e54` and the five hash-matched CIA source and test files from Linux. See `TestResults/phase-e-entry-20261124T141258/legion2-cia-serial-run-r2/host.json` and `ViceSharp.TestHarness.trx`.
- The external input probe drives pinned VICE's CIA1 SP and CNT pins directly on both variants. Eight rising CNT edges carry `$A5`. After seven rising edges, SDR still holds its seeded `$7E` and no serial flag or IRQ is set. On the eighth rising edge at gate 175, SDR becomes `$A5` and the serial flag sets. Both variants first report IRQ at gate 177. ViceSharp asserted IRQ one gate earlier. The mock gate rejected the early IRQ before the production edit. Both fixed models match all 458 sampled SDR, serial flag and IRQ observations. See `TestResults/phase-e-entry-20261124T141258/cia-serial-input-timing-before.json`, `cia-serial-external-input-mock/ViceSharp.TestHarness.trx`, and `cia-serial-input-timing-after.json`.
- The updated candidate matches the 10 extended and four basic CIA1 windows again, and both hosts ran the same 208 named tests with zero failures or skips. The Windows worktree continued to use the same five source hashes as Linux and the same base. See `TestResults/phase-e-entry-20261124T141258/cia-serial-pipeline-verified-06.json`, `cia-serial-timing-verified-06.json`, `cia-serial-pipeline-build-06/ViceSharp.TestHarness.trx` and `legion2-cia-serial-run-e6/host.json`.
- In the pinned Timer A probe, both variants set the source flag and show IRQ pending by observed gate 90. Their internal ICR bytes are `$01` on model 0 and `$81` on model 1. Both return `$81` to the CPU at source clock 101 and release IRQ by gate 102. The gate-102 non-destructive ICR values are `$80` and `$81`, respectively. Across 14 raw-transfer replays, the managed baseline differs on 131 non-destructive ICR samples, four IRQ-pending samples and two actual CPU reads. On model 0 at source clocks 89 and 95 the expected read is `$01`; the managed result is `$81`. See `TestResults/phase-e-entry-20261124T141258/cia-timer-irq-ladder-bound.json`. The same compiled assertions passed the independent mocks and bound all 14 native windows.
- The native CPU's IRQ stamp can precede the first observer gate that reports IRQ pending. Without an early ICR read, both variants first report pending at gate 90. The older CIA stamps IRQ clock 90, and the newer CIA stamps clock 89. A read at source clock 88 makes the newer CIA also stamp 90. On newer CIA a read at source clock 89 can assert and acknowledge within one source clock, leaving the stamp 89 and pending clear at gate 90. `SystemClock.UpdateIrqAssertClock` currently derives the stamp from the cycle that observes the combined line edge. Retain the source stamp in this boundary's CPU interrupt state. See `TestResults/phase-e-entry-20261124T141258/cia-icr-irq-clock-c64c-3`, `cia-icr-irq-clock-c64c-4` and both `*-16` captures.
- A PowerShell diagnostic transcribes the pinned IFR transition order and reproduces all 22 captured Timer A cases, covering 5,566 sample gates, 42 raw reads and 2,024 IRQ stamps. The 14 ICR fixture mocks, eight IRQ stamp mocks and XML documentation check passed together. A second diagnostic run derives all 14 corresponding alarm schedules from the actual managed timer countdown edges using the VICE alarm rules. It matches the native sampled ICR, pending IRQ and read bytes in those windows. See `TestResults/phase-e-entry-20261124T141258/cia-ifr-source-model-clock-bound.json`, `cia-ifr-reconstructed-alarm-model.json`, and `cia-timer-irq-clock-mock/ViceSharp.TestHarness.trx`.
- The production CIA now advances acknowledgement, the raw ICR master bit and IRQ scheduling through the observed alarm and CPU register events. Both real CIA1 boards match all 14 Timer A peek/IRQ/read windows and the chip matches all eight independently captured IRQ stamp sequences. It also matches the 16 serial windows. The 269-test focused set includes timer, FLAG, TOD and replay regressions and passed with zero failed or skipped cases on both hosts. LEGION2 used SSH and the same ten source file hashes. The CIA source stamp is retained in the in-process replay image. The CPU scheduler still needs to consume it on the exact 6510 interrupt boundary. See `TestResults/phase-e-entry-20261124T141258/cia-timer-irq-production-verified.json`, `cia-ifr-candidate-build-02/ViceSharp.TestHarness.trx` and `legion2-cia-serial-run-e7/host.json`.
- The pinned Timer B ladder shows the older CIA retaining IRQ pending after an ICR read at source 88 and a Timer B underflow at 89. At source 92 its read returns `$80`, while the newer CIA returns `$82`. The previous managed candidate returned `$82` on both. The current candidate retains VICE's Timer B read suppression on the older CIA. Both boards match all six Timer B windows and the earlier 14 Timer A windows, covering 5,060 non-destructive samples and 38 CPU ICR reads. See `TestResults/phase-e-entry-20261124T141258/cia-timer-b-irq-baseline.json`, `cia-timer-b-irq-mock/ViceSharp.TestHarness.trx` and `cia-timer-ab-irq-production-verified.json`.
- The expanded CIA run includes Datasette FLAG and CIA2 wiring. LAB-OMARCHY and LEGION2 ran the same 295 named tests with zero failed or skipped cases. The two candidates share base `aedc62ee0189652421f5b3386f4b2f4efc9c5e54` and all 11 changed source and test hashes. The Windows retry wrote generated files to C: when F: ran out of space while keeping the source checkout on F:. See `TestResults/phase-e-entry-20261124T141258/cia-ifr-candidate-build-04/ViceSharp.TestHarness.trx` and `legion2-cia-serial-run-e8-c-output/host.json`.
- For `FR-MOS6510-PORT-001/ac-06`, six pinned x64sc programs cover both data levels on C64, C64C and PAL SX-64. The 504 closing gates include 42 guest writes and 18 guest reads. The native debugger also verified 108 boundary cases and 68 random draws. The `$0000` read retains charge even after the deadline, while `$0001` clears it at the first read strictly after that deadline. C64 and C64C use pins 6 and 7. SX-64 also uses pins 3 through 5. DDR output-to-input transitions consume random values in ascending pin order, and data writes consume them in descending order. See `TestResults/phase-e-entry-20261124T141258/pport-decay-all-levels-verified.json`.
- The managed memory-map replay has 48 wrong deadlines, 20 missing SX-64 pin deadline observations and eight wrong reads out of 18. The same compiled assertions accepted the six native cases after the Linux mock run recorded seven passes, zero failures and zero skips, including the XML documentation check. Controls reject missing draws, wrong pin order, wrong read values and early expiry. See `TestResults/phase-e-entry-20261124T141258/pport-decay-managed-all-levels.json`, `pport-decay-contract-bound.json` and `pport-decay-mock/ViceSharp.TestHarness.trx`. Production port parity remains open.
- The ordered seed-1 watch shows a seed warmup, two VIC-II VSP mask draws, then 501 RAM draws. The source projection reproduces both 65,536-byte C64/C64C dumps and all 504 watched states. Putting RAM first changes 989 bytes on each model. Omitting the random bit flips changes 498 bytes. The existing managed memory map fills the fixed base pattern. The captured PRNG input can drive port component tests. From-reset parity requires each native consumer to draw in the observed order. See `TestResults/phase-e-entry-20261124T141258/startup-ram-random-continuity.json`.
- Pinned stock x64sc on LAB-OMARCHY supplied a raw 65,536-byte reset image at clock 6 for each of the 14 Phase E profiles with each of seeds 1 and 2. All 28 images match the source projection byte for byte. Seed 2 uses 543 RAM draws. Its C64C and SX-64 debugger captures confirm all 546 ordered states per board, including the first closing gate. With the seed-1 watch, the trace contains 1,596 independently checked state transitions. See `TestResults/phase-e-entry-20261124T141258/startup-ram-all-profiles-verified-03.json`.
- `FR-MOS6510-PORT-001/ac-06` requires retaining native random-state consumption order. On 2026-11-26 Payton approved amending `TR-DET-001` to allow the pinned x64sc PCG stream and the matching RAM-fill arithmetic. `TR-DET-001/ac-vice-random-stream` requires preserving the seed and draw order at startup and the continuation state in snapshots and replay. Managed startup and replay require their own production validation.
- Pinned C64, C64C and SX-64 preserve RAM and the random stream on a warm reset. A power-cycle request changes RAM at clock 85, before CPU reset at clock 6, and continues the existing stream. The source projection matches all six post-power-cycle images, covering the request and CPU reset boundaries on the three boards. There are 526 draws on C64/C64C and 524 on SX-64 in this fixture. Both modes clear DDR, data, output shadow and active charge at the CPU reset. Numeric deadlines remain dormant. The first data-port read is `$17` on C64/C64C and `$07` on SX-64. An SX-64 raw read latch of `$C7` becomes `$FF` when the charged pins are substituted before reset. See `TestResults/phase-e-entry-20261124T141258/processor-port-reset-lifecycle-verified.json`.
- The managed host baseline uses the same power-on reset for warm and cold commands. All three warm commands lose the guest sentinel. Both commands read DDR `$2F` and port `$37` on the three boards. See `TestResults/phase-e-entry-20261124T141258/processor-port-reset-managed-baseline.json`.
- The reset mock gate ran six mode-and-board cases and the XML documentation check, with seven passes and zero failures or skips. The same compiled assertions accepted all 18 native port rows, 90 pin rows and 18 complete RAM hashes. The negative controls reject the other reset mode, a missing completion, the legacy managed reset values and surviving pin charge. See `TestResults/phase-e-entry-20261124T141258/pport-reset-mock-02/ViceSharp.TestHarness.trx` and `processor-port-reset-contract-bound.json`.
- The host now dispatches its warm command through the machine and true-drive coordinator to the C64 memory map, which preserves main and color RAM. Before the fix, the same whole-memory assertion accepted all three native cases and rejected ten real managed warm commands, including default `ResetAsync`. The focused Nuke mock run recorded eight passes and zero failures or skips before the edit. After the edit on LAB-OMARCHY, all ten warm commands retain all 65,536 main and 1,024 color bytes, and all five cold regression controls still restore the current power-on image. The production Nuke run recorded 89 passes and zero failures or skips. See `TestResults/phase-e-entry-20261124T141258/processor-port-warm-memory-baseline.json` and `processor-port-warm-memory-linux-verified.json`.
- LEGION2 ran the same 89 named tests with zero failures or skips and matched all 15 host-command observations. Both runs use base `aedc62ee0189652421f5b3386f4b2f4efc9c5e54` with 17 matching changed source hashes in the focused Windows build. F: refused Nuke's temp-log write, so the runner materialized the base's Git archive on C: and copied in the verified files. See `TestResults/phase-e-entry-20261124T141258/processor-port-warm-memory-two-hosts.json`.
- At the first native closing gate, both reset latches are zero and LORAM, HIRAM and CHAREN are all high. The C64 and C64C data read is `$17`, the SX-64 read is `$07`, and the tape motor is off. A pinned probe then compares all 64 combinations of lower DDR and data bits for each board. The old managed map diverges on 37 of 64 rows on each C64 model and 64 of 64 on SX-64. The compiled mock gate passed four tests with zero failures or skips before the decoder edit. The production decoder uses input pull-ups or the driven output per pin and uses the SX-64 board bias. It matches all 192 native rows through both `Bus.Read` and `Bus.Peek`. The focused Linux Nuke run passed 287 tests with zero failures or skips. See `TestResults/phase-e-entry-20261124T141258/processor-port-banking-managed-baseline.json` and `processor-port-banking-linux-verified.json`. This validates the banking rule. Reset-latch parity still depends on preserving the native tape-output transition.
- LEGION2 validated the same 192 native rows and the same 287 named focused tests, with zero failures or skips. The C: source copy uses the shared base and all 20 matching changed input hashes. In 18 native warm and power-cycle captures, the C64 and C64C motor stays off with an idle input and stays on after a prior release. It turns on at CPU reset if bit 5 was driven high before reset. SX-64 suppresses the physical output in every case. The motor transition follows the changed effective bit and cannot be set from the post-reset DDR and data alone. See `TestResults/phase-e-entry-20261124T141258/processor-port-banking-two-hosts.json`.
- The 6510 reset now clears both latches and leaves KERNAL visible through the input pull-ups. Guest writes notify the C64 tape motor only on a change in the DDR-masked bit 5. Reset uses the motor and pin state from before the device reset. The native fixture asserts `$0000=$00`, data latch `$00`, `$0001=$17` on C64/C64C or `$07` on SX-64, the KERNAL byte and the motor. Ten focused mock tests passed before editing. The actual host verified all 30 commands against 18 native cases across the three boards and the two coordinated true-drive rigs. Warm-reset RAM validation still matches all 15 previous command checks. See `TestResults/phase-e-entry-20261124T141258/processor-port-neutral-reset-linux-final.json` and `processor-port-warm-memory-after-neutral-reset.json`. The motor stop alarm, native RAM refill, and random charge deadlines remain open.
- The first focused run after clearing the latches found 33 fixtures that depended on the old injected reset values. Model and page-dispatch tests now set DDR explicitly. Replay tests establish their original driven-port state before recording, including a falling motor edge in the tape pulse fixtures. Their memory, stack and event assertions are retained. The corrected Linux run recorded all 342 passing with zero failed or skipped. See `TestResults/phase-e-entry-20261124T141258/pport-neutral-reset-production-02/ViceSharp.TestHarness.trx`.
- LEGION2 matched the same 342 named focused tests and all 30 actual reset commands with zero failures or skips. The C: source copy matches the shared base and 24 changed file hashes. The native binding uses the same 18 pinned reset cases on both hosts. See `TestResults/phase-e-entry-20261124T141258/processor-port-neutral-reset-two-hosts.json`.
- Pinned C64 and C64C retain the prior high output on input bit 3, so two states with DDR and data both zero read `$1F` or `$17` depending on the preceding driven level. Input writes leave the output shadow intact. The 27 raw native rows distinguish that shadow from SX-64's charged input read. After five focused mock passes, the managed chip retains the shadow and the board applies the native input mask. All 27 shadows and 25 bound guest readbacks match. Both C64 and C64C restore `$1F` in-process and `$17` when the reported output history is low. The old serialized format has only the written latches. It restores `$17` on fresh and previously charged destination boards, and the 65,552-byte fixtures keep their original hashes. Both measured SX-64 guest errors occur while undriven pins 3–5 retain charge. See `TestResults/phase-e-entry-20261124T141258/processor-port-output-history-baseline-02.json` and `processor-port-output-history-linux.json`.
- The same code replays 16 of the original 18 processor-port reads byte for byte. All four C64 and C64C high/low programs agree. Only the two high-level SX-64 reads diverge. This is separate from the existing per-pin deadline mismatches. See `TestResults/phase-e-entry-20261124T141258/pport-decay-managed-after-output-history.json`.
- LAB-OMARCHY and LEGION2 ran the same 150 focused tests with zero failures or skips, matching the same three port histories, snapshot restore values and both legacy byte hashes. The Windows archive build uses the shared base and 27 matching changed source hashes. See `TestResults/phase-e-entry-20261124T141258/processor-port-output-history-two-hosts.json`.
- Pinned x64sc puts the preceding VIC-II PHI1 byte into physical RAM at `$0000` and `$0001` while applying the CPU byte to the selected port latch. Six native traces on C64, C64C and PAL SX-64 verify 48 writes with preceding PHI1 values `$00` and `$FF`. The ordinary zero-page control at `$0002` stores CPU data `$5A`. The managed baseline first stored CPU data in the physical RAM at every port scenario's first write. Its v2 in-app restore also replaced the captured `$A6/$C3` RAM with port values `$2F/$37`. The candidate matches all six cases through the live memory map and again after typed restore onto a destination holding the opposite PHI1 value. Both older snapshot layouts preserve the supplied physical bytes. Four mock cases rejected 20 negative controls before production edits. LAB-OMARCHY and LEGION2 ran the same 176 named tests with zero failures or skips and 30 matching changed source hashes. These observations isolate the store data path from CPU scheduling. See `TestResults/phase-e-entry-20261124T141258/processor-port-ram-native.json` and `processor-port-ram-two-hosts.json`.
- The pinned C64 and C64C guest writes drive the datasette motor at source clock 26, request off at 31, and repeat the same off store at 34. The stop deadline is 32,031 and the pending startup callback remains at 32,026. With no tape, the callback at 32,031 stops the motor unless the guest re-enables it first. Re-enable one clock before or at the same clock before the callback preserves the running flag and original write-clock seed. With the same three-pulse TAP attached, the early callback emits the first flux at 32,026 and schedules the next callback at 72,026. The native running flag stays set through the nominal deadline and clears at the later callback. A guest re-enable at 32,032 cancels the stop and keeps the later callback, which emits the next flux. The native bit-3 dispatch sequence is also recorded and SX-64 has neither physical output. Both managed hosts replayed identical stores into the existing memory map and clock with CPU execution isolated. They differ from VICE at 68 of 193 running-state samples, starting at closing clock 32 in all ten connected cases. In all four attached-tape cases, the first managed CIA1 FLAG occurs at 40,026. The registered C64 FLAG binding pulls the pulse gap immediately, and no registered device ticks the datasette's ramp. This diagnostic leaves the pending full tape plan and acceptance state open. See `TestResults/phase-e-entry-20261124T141258/tape-motor-native-verified.json` and `tape-motor-two-hosts-02.json`.
- The all-sprite C64/C64C fixtures cover eight guest cases with enable set, cleared before or after the checks, and set after the matching line. On the former managed boards, 114 active pointer samples and 114 middle-lane samples advance the memory counter one data byte ahead of VICE, even though all 108 complete data samples agree. The board now completes the departing PHI2 S0/S2 before advancing VIC-II to the next PHI1. It uses the same fetch-slot table for both phases and carries the PHI2 bus byte in typed replay. Four additional native cases pin a CPU byte on the idle pointer slot and a sprite enable between the DMA checks. The two previously early regression assertions now check those native stages explicitly. Both hosts match 2,520 enable/DMA samples, 310 pointer fetches and all 336 active data-stage observations after replaying the same stores and 450 CPU raster reads. Both ran the same 180 focused tests with zero failures or skips, with 33 changed source hashes matching. That candidate retained 196 differences in the inactive expansion flip-flop. See `TestResults/phase-e-entry-20261124T141258/sprite-slots-native-with-reads.json` and `sprite-phi2-two-hosts.json`.
- Eight monitor reset captures on C64 and C64C verify initialization, the guest stimulus, the reset request and KERNAL entry. Fresh VICE starts all eight expansion flags high. Warm reset retains the 33 observed sprite controls, both active masks, the pointer, counters, data, and expansion state. Power cycle applies zero-valued register stores, so visible controls and cached X clear, and $D017 can set the expansion flag high while sprite DMA, display, pointer, MC/MCBASE and fetched data survive. The managed change uses those same store effects in the existing C64 power-cycle path. The four independent mock cases reject 24 incorrect outcomes. The native-bound baseline failed all eight real cases. Both hosts now reproduce all eight reset paths and all 532 sprite fetch observations, including the 196 previously wrong expansion flags. They ran the same 373 focused tests with zero failures or skips and 34 matching changed source hashes. See `TestResults/phase-e-entry-20261124T141258/vic-sprite-reset-native.json` and `vic-sprite-reset-baseline/ViceSharp.TestHarness.trx` and `vic-sprite-reset-two-hosts.json`.
- Six pinned C64/C64C reset cases capture 42 raw rows, including 30 observations from raster cycle 6 through 10. At reset VICE has no completed PHI2 fetch. Warm reset and power cycle retain prefetch count 4 and the previous PHI1 byte `$FF`. The first S1 advances active sprite 6 from MC 3 to 4. The previous managed implementation completed an extra S0 and advanced to MC 5 at that gate. The candidate uses the existing raster pipeline sentinel and retains the two values. Three mock cases reject 18 deliberately wrong traces. All 12 direct and typed-restore cases fail on the baseline and match the measured fields on the candidate. Both hosts match all 532 retained sprite fetch states and run the same 388 focused tests with zero failures or skips and 35 matching source hashes. Native cold reset also exposes a raw last PHI2 latch of `$00`; the managed reset initializer remains `$FF`. That field is outside this comparison and needs its own evidence at the first actual PHI2 departure. See `TestResults/phase-e-entry-20261124T141258/vic-first-gate-native.json`, `vic-first-gate-baseline/ViceSharp.TestHarness.trx` and `vic-first-gate-two-hosts.json`.
- A follow-up PHI2 probe on both PAL models verifies 72 ordered observations in six native cases. A fresh VICE process has PHI2 `$00` through the reset hook at clock 6 and `$FF` after its first VIC-II cycle. A running power-cycle request puts `$00` on the PHI2 latch with the register stores at clock 1,081. The VIC-II cycle at clock 1,082 starts with `$00` and leaves `$FF` before the reset handler. Warm reset takes that same intervening clock with `$FF` already on the bus. `vicii_reset` itself leaves the latch alone. Preserve this distinction between power-up stores, the last native scheduler cycle and the reset handler when binding a managed test. The managed reset API is synchronous, and its pre-reset clock order still needs an exact binding. See `TestResults/phase-e-entry-20261124T141258/vic-phi2-reset-native.json`.
- The retained R9 baseline contains 145 passed and 19 failed tests. Each failed test has a native witness, including controlled reproductions for the legacy external bus hold and IRQ inputs. The index pairs the exact failed test name and message with the relevant hashed evidence. These are baseline failures pending real binding to the reviewed engine changes. See `TestResults/phase-e-entry-20261124T141258/r9-failure-witness-index.json`.
- The pinned x64sc debugger reads the live PC and the locals that supply the native status at all 382 observed gates. The debugger captures reproduce the original bus transfers and the successor registers on both PAL variants. In the CMP chain, the gate at clock 22 reports `PC=$8009` and `P=$A4`. The native instruction completion at clock 22 reports `PC=$800C` and `P=$27`. In the STA chain, VICE has `PC=$800B` at the write to `$0400`; ViceSharp still has `PC=$8008` at the end of its corresponding tick. VICE reports `A=$4C` at the LDA indirect-Y data read; ViceSharp ends its corresponding tick with `A=$1F`. The debugger exposes A at 10 of the 382 gates. Keep the remaining A values unavailable. See `TestResults/phase-e-entry-20261124T141258/r9-midcycle-native-managed-comparison.json`.
- Lorenz `start.prg` on true drive 8 gives a side-effecting read counterexample for `TEST-VICE-001/ac-04` and `TR-CYCLE-001/ac-04`. Both managed hosts stall in the KERNAL load. The Linux CIA trace shows Timer B underflow at cycle 13,469,892 and ICR changing from `$02` to `$00` during the taken-branch target `LDA $DC0D` at `$EE30`. The instruction commits `A=$00`, and KERNAL status stays `$00`. Of 3,901 PRG payload bytes, only the final byte differs (`$173D` contains `$FF`, expected `$FD`). Pinned x64sc executes the timeout branch at `$EE3E` with `A=$02` and writes end-of-input status `$40` on the same D64. The native and managed startup sequences differ, so use the branch and data-read boundary for this case.
- The isolated managed CPU bus capture reproduces the mechanism. Following a short taken branch, the operand fetch phase reads `$DC0D=$02` and clears the mocked ICR. The apply phase reads `$DC0D=$00` again and commits that byte to A. The x64sc non-DTV `$AD` case calls `GET_ABS`, whose single `LOAD(p2)` precedes `CLK_INC`. The other cycle is an instruction operand fetch. The diagnostic with one correct mock and six rejected controls is retained with the drive traces under `TestResults/phase-e-entry-20261124T141258/` as `Observe-PhaseELdaAbsoluteRead.ps1`, `lda-absolute-read-*.log` and `managed-iec-20261124T183231-timer/kernal-window.json`.
- The isolated native C64C monitor runs a hardware CIA1 Timer B one-shot and the same taken-branch instruction shape. It records the `$804C` opcode with `A=$B0` at monitor clock 58, one `$DC0D` watchpoint for that instruction at clock 62, and `A=$02` at its successor `$804F`. The other ICR read at clock 24 is setup code at `$800B`. Native debug-cart exit is 0 at clock 71. See `TestResults/phase-e-entry-20261124T141258/lda-cia-icr-native-20261124T184842-pc-verified/x64sc.stdout` and its monitor commands in `lda-cia-icr-native.mon`.
- The real C64C same-process replay captures the current CPU after its premature read at tick 54. `RuntimeSnapshotStore` restores the pending instruction and the cleared ICR. Its next CPU tick repeats the read and commits `A=$00`, as uninterrupted execution does. A fresh target uses its own clock origin. Public host v2 and v3 save/restore at the same tick restore `PC=$804C`, `A=$B0`, cleared ICR and clock 54 with the opcode pipeline reset. Their first resumed tick reaches clock 55 without an ICR access. All measured fields agree on Linux and LEGION2. See `TestResults/phase-e-entry-20261124T141258/cpu-snapshot-icr-20261124T185208/snapshot-boundaries.json` and `cpu-snapshot-icr-legion2-20261124T190052.json` in the same evidence directory.
- The pinned VICE monitor captures native VSFs immediately before and after the `$804C` instruction and restores each in a fresh C64C. The clock-58 image at `$804C` resumes with one `$DC0D` read at clock 62, then reaches `$804F` with `A=$02`. The clock-62 image at `$804F` resumes with `A=$02` and zero ICR reads. Both reach the success branch at `$8053` with `A=$02` at clock 66. Restore validation uses that branch after the pilot restore continued past the debug-cartridge write. Both restore logs carry VICE's T64 message, and this diagnostic covers the CPU and CIA boundary. See `TestResults/phase-e-entry-20261124T141258/cpu-native-snapshot-icr-20261124T185653-monitor-clock/native-snapshot-boundaries.json`.
- The supplied C64 checkpoint restores at clock 109163946 with `PC=$5769`, `SP=$FA`, and `last_opcode_info=$CD`. In the approved autostart route, the first native gate closes at 109163947 after an ordinary opcode read of `$5769=$D0`. The following gates read `$576A=$FB`, dummy-read `$576B=$60`, and fetch the target at `$5766`. The debugger run matches all 12 raw transfers and 24 half-cycle records from the first 12 gates of the retained 100,000-gate trace. The archived sequence starts at 0 and the original starts at 6057882. The check verifies the sequence offset and compares the remaining fields exactly. It accepted one exact mock and rejected 289 altered or missing rows. Direct monitor restore reports the first access kind unavailable and retains a native trap through the first three gates. Use the autostart observations for this contract. See `TestResults/phase-e-entry-20261124T141258/checkpoint-boundary-prefix-verified.json`.
- On the same 64 KiB native RAM and written 6510 port values, the existing managed register-import method creates one idle CPU tick and first reads `$5769=$D0` on tick 2. The taken branch then reads the offset and target without reading `$576B`. The register values agree at import. This is a real CPU and bus probe with the C64C memory map and no staged device pipeline. Bind the corrected native checkpoint provider to the first post-restore read and the fall-through dummy read independently of the existing managed v2/v3 restart semantics. See `TestResults/phase-e-entry-20261124T141258/checkpoint-boundary-managed-cpu.json`.
- `C64CheckpointWindowContractTests` checks all 200,000 observations in a 100,000-cycle checkpoint window. It requires the matching resume clock and rejects early exhaustion, extra candidate observations, a missing final native gate, and data or dummy-direction changes at the end. The seven independent mock checks passed before binding. The focused follow-up TRX reports 15 passed, including both contract methods and the XML documentation convention. The compiled comparison accepted the entire native reference replay and rejected a changed terminal byte at half-cycle 199999, a changed dummy direction at 199987, and a missing closing gate at clock 109263946. The reference replay is the comparator's test double. See `TestResults/phase-e-entry-20261124T141258/exact-checkpoint-window-compiled.json`.
- The compiled in-process `SnapshotServiceHost` reports `InvalidArgument` for `vice.native.vsf` with both the original READY VSF and the Phase D normalized bytes. All eight attempts across the two hosts and the two C64C topologies, with and without a configured 1541, leave the captured state byte-identical. In four managed v3 controls the same service restores clock 37 and `$4000=$99` after the probe advances the machine another 29 cycles and writes `$5A`. Both pinned native runs agree on 200,000 half-cycle observations from the normalized bytes beginning at clock 109,163,947. The native reference starts with a `$5769=$D0` CPU read. Native-format host routing belongs to VSF Slice 6. Phase E's restored-checkpoint prerequisite remains the production bridge and full transfer in Slices 2 and 3, which both remain open in `PLAN-VSFLOCKSTEP-001`. See `TestResults/phase-e-entry-20261124T141258/ready-production-two-hosts.json`.

## Contract

1. One shared micro-operation engine has an explicit current opcode, micro-operation position, latched operand and address bytes, pending interrupt metadata, and any state required to resume the next operation. Continue using the existing architectural registers, interrupt sources, and `IBus`. Keep C64 device and port wiring in the existing architecture adapter. Use the 6510 x64sc macro path to derive temporal behavior. Check VIC-20 and drive callers of the shared CPU before adoption.
2. A clocked CPU micro-operation consumes one emulated cycle. Keep pure PC or register updates in their pinned order between those cycles. Issue each read or write at the engine site where the VICE macro performs it. Both dummy reads and dummy writes use the actual bus and can have device side effects. Classify the RMW old-value write as `dummy-write` and the new-value write as `write`, each on its own clock. An idle clock produces no CPU bus transfer. HALT or JAM behavior follows the pinned loop and reset rules.
3. Model source time and record time separately. `CLK_INC` updates interrupt delay, increments the native clock and advances VIC-II. The native observer pairs the bus transfer from before that increment with the resulting gate timestamp. Bind the half-cycle gate through `LockstepValidator.CompareC64ExactObserverTrace` so dummy reads and writes retain their observed direction. Record actual managed activity at the corresponding boundary. Align default reset using the captured vector and first fetch, and retain the reset extras in their observed order. Do not apply that default alignment to monitor-injected and checkpoint starts.
4. Respect model-aware VIC-II BA and the real prefetch countdown. Keep read holds distinct from writes that can complete during the countdown. Advance the VIC-II and the relevant device clocks on stolen cycles while the stalled CPU micro-operation stays pending. The managed tap may report PHI2 data absent only for the same no-access case supported by the native record. Produce PHI1 data and the seven pending bits from the corresponding device and interrupt state. An unsupported native mask bit or missing field reports the first unavailable observation.
5. Interrupt sequence state covers edge latching, source IRQ clock, eligibility, IRQ-pending retention, IRQ/NMI/BRK priority, status stack bytes, vector hijack and the first resumed fetch. Carry the native-equivalent source stamp through the scheduler and in-process replay, including a source that asserts and acknowledges before the observer samples the combined line. Pin ordinary, CLI/SEI, branch, RTS and RTI boundaries against real source phases. Preserve both CIA IRQ test outcomes in `TEST-CPU-001/ac-12` and the NMI resume checkpoint in `ac-11`.
6. The stable result has one engine for the shared CPU. Use the isolated candidate and mock/real providers to stage migration. Keep the current production entry points until the coverage and model fences allow cutover. Move call sites to the new engine as one reviewed change and remove replaced phase flags and predecessor exceptions from that path. Temporary diagnostic code has no public selection switch or product fallback.
7. The engine changes CPU internals across the C64, VIC-20, 1541 and minimal-system callers. Preserve their normal CPU and machine interfaces, register semantics, interrupt lines and clocks. The migration preserves the existing saved snapshot formats as described below.

The construction audit includes the four `ArchitectureBuilder` paths, standalone `Commodore64`, and the CPU registered by `AdhocMachineBlueprint` on its supplied builder's clock. The CPU must still run as an `IClockedDevice` when a caller supplies the clock. Keep `ICpu.ExecuteInstruction` available and use the same opcode semantics for direct and clocked execution. Preserve the existing instruction-completion notification, the C64 KERNAL trap, and coordinator-driven host and 1541 stepping. The cutover coverage includes `CpuInstructionCompletedEventTests`, `CpuReadModifyWriteRegressionTests`, `BenchmarksSmokeTests`, `AdhocMachineYamlLoaderTests`, `C1541MachineBuildTests`, `TrueDriveLoadTests`, and the existing VIC-20 CPU and clock assertions. [Factory paths](../../src/ViceSharp.Core/ArchitectureBuilder.cs) [Standalone C64](../../src/ViceSharp.Architectures/C64/Commodore64.cs) [Ad hoc construction](../../src/ViceSharp.Architectures/Adhoc/AdhocMachineBlueprint.cs) [Coordinator stepping](../../src/ViceSharp.Core/CoordinatorMachine.cs)

### Instruction and clock execution

- Use one opcode table for the 256-byte dispatch. Each entry chooses the operation, addressing sequence and VICE fetch width. The fetched high byte belongs to the fetch stage only where the pinned table selects it. JSR fetches its high byte in its own execution sequence after the required stack operations. Immediate arithmetic consumes the latched operand from the second fetch.
- A CPU phase identifies the next transfer and the latches needed to perform it. Keep the opcode address, operand bytes, effective address, old and new RMW values, and pending interrupt state on the CPU. Compute branch targets and indexed high-byte correction from those latches. Apply register, flag and PC changes around their clocked operation in the order of `6510dtvcore.c`. The CPU can advance through register-only changes at a single clock boundary.
- Keep bus selection and clock dispatch in `SystemClock`. At PHI2 the scheduler can see whether the pending CPU operation reads, writes or has no transfer, and apply the model-specific VIC-II decision. A held read keeps its operation and latches pending while the video and device clocks advance. A permitted write commits once at its scheduled address. Keep the `ICpuCycleStealTarget` and ordinary machine interfaces at their current entry points while replacing their phase decisions with the new operation state.
- Perform the physical read or write using `IBus` and record its observed kind, address and byte at that site. The addressing sequence supplies the dummy classification. The observer receives the completed transfer without reading memory again. For the R9 register assertions, sample the CPU at the closing bus gate and again at instruction completion. Both observations can share a native clock. Publish one completion notification after the final register and PC changes, before a successor fetch. A RAM JAM remains in its VICE jam state until reset or the configured native-equivalent resume path. Preserve the established optional KERNAL trap entry point.
- Validate a named group against an independent native fixture before moving to the next group. Match the normal clocked sequence for the shared C64, VIC-20 and 1541 entry points. Product adoption uses the same engine and operation state that passed the mock and bound tests.

### Proposed 6510 specialization

Payton suggested keeping the operand code in `Mos6502` and deriving
`Mos6510` from it. The C64, 1541 and VIC-20 currently instantiate
`Mos6502`. The staged operand and opcode logic already lives on that
class.

- Use `Mos6510 : Mos6502` for the C64. Keep addressing modes, opcode
  sequencing, and the operand latches in the base CPU. Keep the
  VIC-20 and 1541 on the same base implementation. Pinned xvic
  advances VIC-I in its cycle hook and includes `6510dtvcore.c` through
  `mainviccpu.c`. Pinned `drive/drivecpu.c` supplies drive memory
  callbacks, clock and byte-ready hooks to `6510core.c`. Reuse the
  instruction work while preserving the observations at each machine
  boundary.
- Give the 6510 one owner for its `$0000` DDR and `$0001` data latch
  and retained driven levels. Feed the port's pins to the PLA. The C64
  memory map continues to route the bus accesses and apply the board
  behavior for RAM write-through, banking, datasette wiring and pin
  discharge. Pinned `c64/c64mem.c` and `c64/c64pla.c` define those effects.
- Update `ArchitectureBuilder.BuildC64Machine` and the benchmark
  constructor in `Commodore64`, preserving their existing bus and
  device topology. Update the snapshot consumers that currently
  obtain the port latches through `DeviceRole.Pla`.
  Preserve the public `ICpu` contract, device identities, and the
  existing managed and native snapshot formats. The restore order
  must retain both raw latches and the previous driven outputs before
  the next CPU transfer. Update exact-type assertions at the C64
  factory bindings to verify the 6510 specialization. Verify that
  existing consumers can still resolve it through the base CPU and
  that the VIC-20 and 1541 factories still construct the base CPU.
- Bind the existing shared opcode cases and the processor-port,
  reset, tape and snapshot assertions through the C64 factory that
  constructs the subclass. The same shared operand checks continue
  through the VIC-20 and 1541 entry points. Acceptance remains under
  the existing MOS6510 opcode FRs, `FR-MOS6510-PORT-001`, and
  `TR-LOCKSTEP-VSF-001`. This proposal changes ownership of existing
  state and behavior and awaits approval before implementation.

### Snapshot state and compatibility

- **In-process replay and rollback.** The reflection-ordered `Mos6502.ExecutionImage` blob belongs to `C64ChipExecutionImage` and `RuntimeSnapshotStore` inside one running build. Replace it with explicit typed micro-operation state at that boundary. Capture the operation position and the latched opcode, operand, address, data and pending interrupt state before the next transfer. Restore the CIA flags and CPU state together. Compare the next CPU transfers in order against uninterrupted execution from the same capture. Retain the clock and interrupt responsibilities of the owning replay or rollback caller.
- **Existing managed files.** `RuntimeSnapshot.Serialize` writes the 16-byte header and 64 KiB of memory. `MachineSnapshotStager` v2 stores the seven CPU register bytes beside the chip payload. V3 wraps that v2 payload with clock scheduling. `SnapshotServiceHost` already rejects v1 for C64 and continues to accept it for supporting non-C64 sessions. Preserve v2 legacy clock rebasing and its status message, v3 topology and saved clock validation, and both formats' register-only CPU restart at the saved PC. Keep that startup boundary distinct from exact replay of a pending CPU operation.
- **Native VSF.** Keep decoding in the pinned VICE bridge. `mainc64cpu.c` saves `MAINCPU` clock and registers, `last_opcode_info`, JAM and BA state, and the interrupt payload. Use the decoded native state and the proven next operation at the actual capture boundary. Keep VSF Slices 2 and 3 responsible for pipeline, device and media transfer and transactional application. A read with a device side effect belongs to exactly one side of the checkpoint.

## Implementation and evidence order

The first clocked fetch increment is in `Mos6502.InstructionFetch`.
The x64sc `FETCH_OPCODE` macro in `c64/c64cpusc.c:124-179` clocks the first
two reads for every opcode and selects the third using `6510dtvcore.c:1689-1707`.
The new state advances one read at a time and keeps the instruction address
fixed until dispatch. The independent mock gate covers all 256 opcodes and
rejects missing or grouped reads, early dispatch, incorrect data and incorrect
address wrap. The same assertions run against mapped RAM and the first KERNAL
instruction on both PAL boards. The chronological receipts are in
`TestResults/phase-e-entry-20261124T141258/cpu-fetch-20261126/`.

The cold reset boundary comes from `mainc64cpu.c:643` and
`6510dtvcore.c:417-427`. VICE sets the clock to 6, loads the two vector
bytes at that clock, invalidates the direct fetch range, and jumps to the
vector before the normal opcode fetch. The observer's first closing gate
pairs those clock-6 transfers with gate 7. At gate 8 the operand fetch
closes with the previous register values. The LDX register write and PC
advance then precede the separate successor fetch closed by gate 9.

The staged `Mos6502.CycleExecution` now runs gates 7 through 13 on c64,
c64c and Ultimax with the real C64 clock, mapped ROM and cartridge port.
The reset tests select the staged device explicitly. They bind the same
mock-validated assertions to 27 ordered transfers and the available
closing registers, with the Ultimax image verified against the pinned
capture's SHA-256. The two hosts ran the same 546 focused cases. A separate
Linux capture clocked all 14 C64 profiles through the same window and
matched 98 gates, 126 transfers and 487 available register values to
the pinned native captures. The receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-cold-dispatch-20261126/`.
The staged CPU also matches closing clocks 7 through 18 on all 14 C64
profiles on Linux. That comparison covers 168 gates, 196 ordered
transfers and 769 native register values. On the KERNAL path, the CLD
second read closes at gate 14, the JSR opcode at 15, its low operand at
16, the dummy stack read at 17, and the high return-byte push at 18.
The Ultimax path reaches the CPU port data write at gate 18.

The timed JSR cases use the real bus and system clock with the pinned
uncontended and badline hold inputs. Both stack pushes occur before the
high operand read. The conditional hold permits the low push when BA
is low. The following 43 held clocks issue no CPU access, and the read
resumes at the high operand address. The CPU emits the dummy access
kind at the actual stack read. A separate bus tap confirms the address,
direction and data. Linux and LEGION2 ran the same 532 focused cases
with zero failures, skips or aborts. The typed capture, mock and bound
Nuke results are under
`TestResults/phase-e-entry-20261124T141258/cpu-jsr-cycle-20261126/`.
The product still uses the existing executor during the staged migration.

The 2026-11-27 current staged JSR, runtime-entry and shared VIC-20 run
passed all 527 cases with no failures or skips. The same revision still
reproduced two older bare-core C64 timing assertions. The legacy
`Reset()` clears the snapshot bootstrap delay and the sixth ordinary
tick has already completed JSR, so the test's expected remaining
cycle of one has no source-clock correspondence. The legacy
`IsNonOverlappedJsr` predicate also depends on predecessor state and
omits the stack dummy access in this reset-to-JSR fixture. Its two
writes have already decremented S to $F7 at the fourth tick. The
pinned mapped sequence instead dummy-reads the stack on the third
granted cycle, writes the return high and low bytes on the fourth
and fifth, and grants or stalls the high operand read at the sixth.
The staged contract verifies those physical transfers and the delayed
read under BA. The default-entry cutover must demonstrate those
observations through the normal C64 factory. See
`c64-staged-jsr-current-r1/ViceSharp.TestHarness.trx`,
`c64-native-1541-shared-jsr-bound-r2/ViceSharp.TestHarness.trx` and
`c64-native-1541-shared-jsr-legacy-baseline-r1/ViceSharp.TestHarness.trx`
under `TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/`.

The instruction-at-a-time `ICpu.ExecuteInstruction` path also fetched
JSR's high operand before the stack writes. Pinned `6510dtvcore.c:1201-1221`
and `6510core.c:1284-1302` save the low operand, read the stack dummy,
push both return bytes, then fetch the high operand through mapped
memory. The shared direct CPU path now follows that ordering and uses
the same target-read helper as the 1541 and VIC-20. The overlap at
`$01FD` reaches `$0134`. The direct cases also cover PC and SP wrap
and the return-address notification. See
`FR-MOS6510-OP-JSR-ABS-001/ac-execute-instruction-late-high`.
The mock gate rejected 32 wrong observations across four cases in
`c64-direct-jsr-mock-r2`. The production run in
`c64-direct-jsr-bound-r1` passed all 564 focused tests, including the
mapped JSR bindings and the v2/v3 managed snapshot restart cases.

The clocked relative branch cases match the 32 native untaken,
same-page, forward-page and backward-page traces across the eight
branch conditions on MOS6569R3 and MOS8565. The staged CPU issues
the fallthrough and old-page dummy reads at their own clocks before
fetching the successor. Both hosts ran the same 596 focused cases,
including 32 branch mocks and 32 clocked branch cases, with zero
failures, skips or aborts. The controlled branch cases cover
uncontended timing. The R9 contention and interrupt cases remain
part of the arbitration gate.

The staged CPU now clocks the absolute and indexed load, compare,
and store cases and the RTS stack sequence. The Linux mapped bus
matched 59 closing gates on each PAL board and 29 on Ultimax.
Together the captures matched 153 typed transfers and 618 available
register values. Linux and LEGION2 passed the same 636 focused cases,
including 20 mock cases and 20 clocked addressing and return cases.
The native boot and test receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-indexed-stack-20261126/`.

The source-derived unit cases now cover all 28 NOOP bytes, including
zero-page wrap, absolute indexed page crossing and address-space wrap.
They also cover DEX, DEY, INX, INY, JMP absolute, and JMP indirect
with its same-page high-byte read. The staged engine recognizes 67
of the 256 opcode bytes. The 66 new independent mock cases passed
before the staged changes. Both hosts then ran the same 768 focused
cases with zero failures, skips or aborts.

The mapped Linux CPU bus and closing registers match pinned VICE
from clock 7 through 129 on c64, c64c and Ultimax. That comparison
covers 369 closing clocks, 375 ordered typed transfers, and 1,644
available register values. The receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-source-opcodes-20261126/`.

The staged engine now recognizes 91 of 256 bytes. The latest increment
binds all 24 ORA, AND and EOR bytes to the native source paths. The 60
independent mock cases ran before changing the clocked engine. On Linux,
888 focused cases then passed, including the same 60 cases bound to the
CPU. The broader timing run reported 16 failures, all in
`CpuVisiblePcTimingTests`. The retained previous build reproduced exactly
the same 16 failing cases.

On c64 and c64c the mapped Linux CPU matches the pinned boot trace through
clock 194, up from 160. Each comparison covers 188 closing gates, 190
ordered bus transfers and 806 available register values. Both reach
`TAY` (`$A8`) at `$FD52` after `LDA #$00`. The next increment
bound all six implied transfers after 18 independent mock cases passed.
The Linux focused suite then ran 924 cases with zero failures and skips.
The staged engine now recognizes 96 of 256 opcode bytes. Evidence for
these increments is under
`TestResults/phase-e-entry-20261124T141258/cpu-logic-20261126/`.

Source-derived unit tests cover 18 additional load and compare opcodes,
including the zero-page pointer and effective-address wraps. The 111
independent mock cases passed before binding all 111 to the clocked
CPU. The staged dispatch now recognizes 114 of 256 bytes. Linux
opcode unit evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-load-compare-20261126/`.

All 13 documented STA, STX and STY paths have source-derived unit tests.
The additional seven store dispatches bring staged support to 121 bytes.
The 28 mock cases passed with controls for a wrong write, dummy read,
PC update and bus-hold eligibility. The Linux unit run passed all 606
selected cases, including the 28 real-bound store cases. The tests
cover CPU addressing and hold eligibility on a unit bus. Their evidence
is under `TestResults/phase-e-entry-20261124T141258/cpu-store-20261126/`.

The shared MOS 6502 ADC and SBC helpers previously computed binary
results in both modes. Their decimal paths now follow pinned NMOS
VICE, including invalid BCD digits and the distinct ADC flag sources.
The staged engine binds all 17 ADC/SBC bytes, including the immediate
`$EB` alias, bringing dispatch to 138 bytes. The 148 address and
completion mock cases ran before binding. The compiled mock and
clocked CPU each match all 524,288 accumulator and status tuples in
the retained 32 shards from both PAL VIC-II variants. The Linux unit
run passed all 938 selected cases. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-arithmetic-20261126/`.

Staged dispatch now recognizes 166 bytes, including all 28 documented
ASL, LSR, ROL, ROR, INC and DEC forms. Indexed memory variants always
consume the provisional dummy read. PC and flags change after the old
read closes, before the dummy write of the old byte and the ordinary
write of the modified byte. All 208 mock cases passed before binding.
The final Linux unit run passed 1,354 cases, including 208 bound cases
that check the typed and physical RAM accesses and hold eligibility.
Normal RAM evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-rmw-20261126/`.

The same clocked write phases now cover all 42 undocumented SLO, RLA,
SRE, RRA, DCP and ISB bytes, bringing staged dispatch to 208 bytes.
The ALU commits before the old-byte dummy write. RRA feeds the rotate
carry into the proven ADC path and ISB keeps the incoming carry for
SBC. Absolute X/Y and indirect Y always perform the provisional read.
The 480 independent mock cases passed before binding. The final Linux
unit run passed 2,314 cases, including all 480 CPU-bound combined cases.
These tests cover the CPU and normal RAM paths. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-combined-rmw-20261126/`.

The twelve documented and thirty combined RMW bytes that can address
`$FF00` have unit bindings for `ac-reu-write-effect` and `ac-reu-bus`.
The C64 system-core metadata supplies the trigger address to the shared
bus. The modifier runs after the mapped physical write. The staged CPU
uses its result only on the dummy write, retaining the next CPU clock
with no physical result transfer when DMA starts. The binding uses an
independent REU trigger double for three outcomes per opcode. A real REU
device and its transfer behavior are outside this evidence.
All 126 mock cases passed before the production change. The final Linux
run passed 3,613 cases, including 126 bound with the C64 address map and
the strict documentation check. The first combined run found an XMLDocs
omission in the new test and resolved host ROM data that lacked some C64
model variants. The rerun corrected the tag and selected the pinned
VICE data root. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-mapped-rmw-20261126/`.

The 22 mock cases for BIT, CLC, SEC, CLV, CLD and SED passed before
binding the same 22 cases to the clocked CPU. Six additional bytes
bring staged dispatch to 214. BIT takes N and V from the read byte
and Z from the masked accumulator after the operand gate. The
Linux unit run passed 2,429 cases, including the strict XML documentation
check after correcting 29 test methods. CLI and SEI interrupt-boundary
behavior remains part of the interrupt slice. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-status-20261126/`.

PHP, PHA, PLP, PLA and RTI now have staged stack paths, bringing
dispatch to 219 bytes. The same source-derived stack cases cover JSR
and RTS, including SP wrap within page one, JSR's delayed high fetch,
RTS target wrap and RTI status before the two address pulls. All 19
mock cases ran before binding, and the Linux unit run passed 2,467
cases including the strict documentation check. PLP's IRQ transition
marker and BRK vector arbitration remain in the interrupt work.
Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-stack-20261126/`.

The 16 ANC, ASR, ARR, SBX, LAX, LAS and SAX bytes bring staged
dispatch to 235. The Linux run passed 2,629 cases with strict
documentation enforcement. It includes 81 new source-derived mock
cases and the same 81 bound cases, covering LAX's early X update,
LAS's three delayed register updates, the distinct binary and decimal
ARR flags, and SAX's masked write. Remaining dispatch entries are
the twelve JAM bytes, BRK, CLI, ANE, LXA and five unstable indexed
stores. Criteria involving the machine bus or interrupt boundary,
recorded above, remain open. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-other-undoc-20261126/`.

The twelve JAM bytes bring staged dispatch to 247. The CPU keeps
the saved JAM operation through live refetches, consumes the idle
clock and clears the latch on reset. The staged `$02` hook covers
denied and missing traps, handler-led resume and packed replacement
dispatch in the unit fixtures. The 41 mocks passed before binding
and the Linux unit run passed 2,711 cases, including all 41 bound
JAM and trap cases. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-jam-20261126/`.

ROM-trap admission now queries the live C64 memory map. The staged
CPU checks the effective HIRAM input, the current cartridge pins or
passive cartridge mode, and the address before invoking its handler.
The 64 initial mock cases and the 64 Linux bindings cover all 32
VICE configurations on each cartridge path. The binding executes
`$02` through the triggered resume path or ordinary JAM as appropriate.
The focused run passed 3,684 tests. The handler in the unit fixture
is scripted. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-rom-trap-admission-20261126/`.

The JAM host-action mock gate passed 48 cases across the twelve
JAM bytes and four actions. Continue consumes one idle clock. The
monitor imports its edited registers before the next fetch and
keeps the saved JAM operation. Reset reads the low and high vector
bytes at native clock six, sets I, and resumes fetch with the other
registers retained. Power cycle adds board power-up before reset.
The first JAM invokes the host action and later repeats use the
idle path until reset. All 48 cases also passed through the staged CPU,
system clock and C64 board reset. The clock handles the host action
before the next device tick. The physical bus recorded the two ordered
vector reads at clock six, with the first fetch at clock seven.
The initial binding had the fixture's C64 processor-port pull-ups
unset. The corrected run also exercised ROM admission and fallback with
the JAM selector enabled. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-jam-actions-20261126/`.

The QBrain JAM criteria now follow `machine_jam` for repeat actions
and `JSR` in `6510dtvcore.c` for a declined ROM trap. The decoded
opcode uses the packed fallback without repeating the initial fetch.
Its instruction body still performs its own reads. In the JSR witness
the high byte read after both stack writes is `$85` from the bus,
while the handler supplied `$43` as the packed high byte. The next
target is `$8520`. All six trap mocks passed before the Linux
binding run, which passed 3,931 selected tests.

The C64 builder now supplies the existing five serial registrations
to the staged CPU. Explicit device flags select a separate patched
KERNAL fetch copy after all three signature bytes match. Ordinary
reads retain the original KERNAL and the CPU never patches a banked
RAM or Ultimax fetch. Reloading KERNAL rebuilds the fetch copy, and
the shared bus still honours the winning address space. All 37
installation mocks and their production bindings passed. The staged
clock resolves the handler or fallback before deciding the next bus
grant. Six additional mock and bound cases cover a held resume fetch,
a held substituted absolute read, and a delayed JSR high-operand read
with nonstealable stack writes, under conditional and mandatory holds.
The first clocked run exposed four premature reads under the default
host policy. The final focused Linux run passed 4,024 tests. Evidence
is under
`TestResults/phase-e-entry-20261124T141258/cpu-installed-rom-traps-20261126/`.
The staged CPU remains separate from the default host runtime path.

In-process snapshots now use a typed staged CPU image when the clock
has registered that engine. The image keeps the pending fetch or body
phase, data and address latches, JAM and trap state, and interrupt
boundary flags. Clock replay retains source stamps, raw IRQ/NMI edges,
and the device divisor counters. It validates the target schedule before
writing RAM. The calling replay operation still places the elapsed
master cycle. Four source cut points match uninterrupted execution on
fresh and rewound C64 machines, including both sides of CIA ICR, a
suppressed RMW result, and a held JSR high byte. Managed v2 and v3
imports restart fetching at their saved PC. The final focused Linux
run passed 3,875 tests, with evidence under
`TestResults/phase-e-entry-20261124T141258/cpu-staged-replay-20261126/`.
Whole-machine replay still needs the remaining device and native
checkpoint bindings identified in the CPU state restore contract.

An explicit C64 system definition can select the staged CPU during
machine construction. It uses the shared bus with the existing machine
parameters and modifiers. In direct and coordinated hosts, reset reads
both vector bytes at clock six and warm reset preserves registers and RAM
apart from the reset-defined PC and interrupt flag. Single-step publishes
the committed instruction before reading its successor. Four mock cases
passed before production edits. The same four cases passed on both
PAL VIC-II revisions, MOS 6569 and MOS 8565, with and without the
coordinator. The focused Linux run passed 3,761 tests with zero failed
or skipped. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-runtime-entry-20261126/`.
Default C64 profiles still select the legacy engine. The 256-opcode
acceptance audit precedes any new lockstep evaluation.

`CpuVisiblePcTimingTests.StagedLda.cs` now verifies the taken BNE into
LDA of CIA1 ICR with real C64 address decoding. ICR retains its
pending flag after the high address byte and during a held operand
clock. The sole physical read of `$DC0D` returns `$02` and clears
the flag. The closing gate shows `A=$02` with the old status and PC.
The successor fetch shows the updated status and PC. Both PAL
VIC-II revisions match both source-derived cases. The two mock
cases ran before binding. The final focused run passed 27 tests
with zero failures or skips. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-runtime-entry-20261126/`.

The seven RDY-sensitive bytes bring staged dispatch to 254. ANE and LXA
observe the hold between opcode and operand. The five masked stores
observe the hold on their provisional read. The write byte may be raw
while the crossed address still uses the mask. The 154 independent
mock cases passed before binding. The subsequent Linux run passed
3,019 cases, including all 154 physical-bus bindings. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-held-opcodes-20261126/`.
At this point, BRK and CLI still lacked staged dispatch.

The remaining fourteen immediate and absolute load and compare bytes
now have source-derived requirements and unit evidence. All 131 new
mock cases and their 131 clocked bindings passed. They include
instruction-address wrap, indexed page crossings, zero index, and
flag boundaries. The existing staged dispatch needed no changes for
these bytes. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-absolute-load-compare-20261126/`.

The eight conditional branches now have source-derived requirements.
The independent mocks and the clocked bindings each passed 496 cases.
PC advances before a held branch dummy read and commits to
the successor before its read is held. The taken same-page interrupt
delay marker stays set through that hold. IRQ and NMI admission through
the machine clock is still part of the interrupt slice. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-branch-source-20261126/`.

Staged dispatch now covers all 256 bytes. BRK, CLI and SEI have 54
passing independent mock cases and 54 corresponding clocked bindings.
These cover BRK frames, NMI vector selection from a supplied source
stamp, held reads, and the CLI and SEI interrupt markers. The full
IRQ and NMI admission path, the PLP transition, and interrupt
suppression in JAM still need the machine-clock binding. Mapped RMW
writes also remain open. Keep
lockstep paused while these source cases await verification. Evidence is
under `TestResults/phase-e-entry-20261124T141258/cpu-interrupt-opcodes-20261126/`.

The staged clock now preserves the combined IRQ assertion and release
source clocks and the pending NMI edge. Both CIA revisions supply their
stamp directly, including a transient assertion released before the
clock observes the line. All 22 BRK bindings use the real NMI line.
The focused line, CIA, BRK, NMI and replay run passed 220 cases. A
broader run reproduced the same three legacy RTS and immediate-LDA
IRQ failures from the retained R9 result. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-interrupt-stamps-20261126/`.

The staged CPU now admits hardware IRQ or NMI at the opcode boundary
and executes the seven entry accesses through the physical bus.
Admission is sampled once before a held read. Fixed source-clock
fixtures cover early and late IRQ, retained IRQ expiry, NMI priority
and hijack, CLI and SEI transitions, and holds on both sides of the
frame. All 24 mock cases and their 24 clocked bindings passed. The
focused Linux run passed 4,493 cases. Keep lockstep paused.
Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-hardware-interrupt-entry-20261126/`.

The interrupt interaction tests now cover both PLP I transitions and
both unchanged states, RTI with held pulls, held RTS stack reads, SEI's
different IRQ and NMI hold correction, the taken same-page delay, the
crossing and untaken branch paths, and pending IRQ/NMI during JAM.
The stack index advances once before a pull can be held, and RTI
restores P before its low address pull. The expanded mock gate ran
before these changes. All 46 mock cases and the 46 clocked bindings
passed in the 4,463-case Linux focused run. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-interrupt-opcode-leaves-20261126/`.

The retained R9 RTS and IRQ windows now bind to the staged CPU and
real CIA1 on the same clock. Ten fixtures cover both CIA revisions
with Timer A off and with latches 16, 17, 18 and 19. Latch 16 shows IRQ
on the same observed gate on both CIA revisions. The faster source
stamp interrupts before LDA and the handler writes `$00`. The slower
stamp lets LDA complete and the handler writes `$20`. The tested
windows match the native physical transfer order through that handler
write. The combined Linux run passed 4,536 tests, including all ten
CIA bindings. The three legacy executor failures remain in the baseline
until cutover. This focused unit run launched no x64sc process.

The 2026-11-27 recheck passed all seven `Mos6510NmiTests` cases,
including NMI-to-RTI resumption. Three `CpuInterruptTests` cases
still failed on the legacy engine: `Rts_DelayNextFetchTick_DoesNotTakeIrqBeforeReturnFetch`,
`RtsThenLdaImm_NextTick_FetchesFollowingOpcode` and
`LdaImm_IrqOnLastClk_DoesNotDispatchBeforeNextFetch`. All three
reported debug opcode `$00` while waiting for the `$A9` checkpoint.
The retained `r9-rts-stack-comparison.json` independently records the
missing second RTS fetch at `$8001` in the legacy engine. Both pinned
PAL VICE models performed that read one clock after the opcode fetch.

The R9 cases also run through the production C64 board builder with
the staged engine selected, five each on MOS6569/CIA 6526 and
MOS8565/CIA 6526A. They reuse the same recorded setup and assertions
for clock, bus access kind, address, data, first IRQ gate and handler
write. The factory checks the selected VIC-II type and compares each
reported transfer with the mapped bus. Retain the separate baseline,
mock and board-binding TRX files under
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/`,
in `c64-nmi-return-current-r1`, `c64-board-rts-irq-mock-r2`, and
`c64-board-rts-irq-bound-r3`. This covers the recorded R9 windows
through the staged board. Default-engine adoption remains step 5.

For the eleven R9 chain tests, the two pinned PAL receipts contain the
same twelve program states, 191 bus transfers and twelve successor
register sets. The test fixture reconstructs each original full RAM
image and checks its SHA-256 before running the staged production board.
`C64R9ChainTimingTests` compares the physical accesses, the native gate
registers and instruction completion independently, with mock controls.
See `tests/ViceSharp.TestHarness/Fixtures/C64/r9-chains-pinned.json`.

The wait-loop and held-BNE bindings also use both PAL boards. The
wait fixture retains the lead-in dummy read at closing gate 86 and
two complete 13-clock iterations through gate 112. The pinned VICE
IRQ clock starts at zero, so the CPU's delay counter advances
before the first IRQ assertion while the IRQ and pending flags
remain clear. The held branch fixture checks the operand, dummy
and target reads after release, with 43 held gates under the
VIC-II bad line and no hold with the screen disabled.
`FR-MOS6510-INTERRUPT-001/ac-r9-masked-wait-clock`,
`FR-MOS6510-OP-BNE-REL-001/ac-r9-badline-resumed-fetch` and
`TEST-CPU-001/ac-r9-wait-and-hold-reference` trace these checks.
See `tests/ViceSharp.TestHarness/Fixtures/C64/r9-wait-and-branch-pinned.json`.

The 20 original test identities are retained for ordinary discovery.
The 11 chain identities use the exact captured program and gate
arrays. The JSR pair, RTS stack test and three RTS/IRQ tests use the
corresponding source-tested gate assertions. The wait and held-BNE
tests use the equivalent captured PAL windows. The NMI/RTI test
keeps its existing real binding. The 118-case Linux Nuke run
exercises the complete two-model chain and contention cohorts,
the JSR, RTS and IRQ bindings, and NMI/RTI and CIA reset checks.
Its retained TRX is
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/r9-chain-contention-r17-ViceSharp.TestHarness.native-batch.trx`
(118 passed, zero failures or skips).
The follow-up included all 20 exact historical identities in the
same 137-case run, with zero failures or skips. See
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/r9-historical-identities-r18.json`.

1. **Reset and timed fetch.** Bind tests to the actual bus through the Step 1 C64 capture seam. Preserve the native projection of the vector-low transfer at gate 7 and the two original same-clock extras. Prove contiguous clocks 7 through 11 for the KERNAL `LDX` path, with the second fetch and register commit before the separate `SEI` opcode fetch. Include the Ultimax `SEI` reset entry, both consecutive `$E001` reads, and its separated `STA` operand and port-write gates. Compare available live registers at the measured phases. Negative controls include an omitted byte, shifted edge, extra vector pair, fabricated idle data and a split performed only in the observer. Add the corresponding cases to `CpuVisiblePcTimingTests`.
2. **Addressing and execution.** Resolve each of the 256 opcode IDs and macro anchors from the pinned source map. Use the source-derived per-opcode criteria and unit tests below to prove the transfer order and successor registers from the first opcode read through completion. Check missing and duplicate opcode IDs when assembling the cohort. Retain the existing native opcode captures as historical evidence. The ordinary boot and restored-checkpoint gates use the full half-cycle comparator after the opcode TDD prerequisite.
   - Bind the 32 branch cases to `BRANCH`. A not-taken case has the two fetches. A taken same-page case adds the fall-through dummy read. Each page-cross case also reads the old page with the target low byte before jumping. Use both forward and backward cases for every branch condition.
   - Bind the named indexed load, indexed store, indexed RMW, indirect-Y, zero-page-X and indirect JMP cases. Their ordered bus rows prove the corrective address, mandatory dummy access or wrap. Extend those cases across both indexed register families, zero-page pointer high-byte wrap, stack wrap, applicable undocumented stores and RMW opcodes.
   - Reuse ALU helpers where the reference proves their output. Start with the seven binary and decimal arithmetic boundary fixtures. Check A and the exact C/N/V/Z bits for ADC and SBC, including invalid BCD input. Bind the exhaustive observed absolute,Y arithmetic matrix and keep the clocked immediate bus and completion assertions. Pin the decimal ARR behavior separately. Use native fixtures for ordinary JAM, reset out of JAM and the separately configured `$02` ROM-trap path.
   - Bind a taken-branch absolute LDA case in `CpuVisiblePcTimingTests` to a read-to-clear operand. Assert that the third instruction fetch leaves that operand untouched, `GET_ABS` reads it once, and A and N/Z reflect the observed byte at the pinned boundary. Check a pre-read, a repeated read, no read, and wrong A, flags or PC. At exit, use the true-drive Lorenz case to verify that BASIC returns from LOAD and reaches `$080E` through the normal KERNAL path.
3. **Arbitration and interrupts.** Apply the model-specific VIC-II prefetch contract from Phase E step 3 through the CPU-cycle seam. Prove the different response to pending reads and writes, continue-device clocks, and correct phase/data after release. Bind the known R9 IRQ and NMI traces. Use `C64RtsIrqContractTests` for the RTS return, final-cycle LDA, and CIA1 IRQ timing assertions. Follow the CIA1 selection and ICR delay in pinned `c64scmodel.c` and `ciacore.c` for the earlier edge. Reconcile each remaining R9 test to its exact native acceptance criterion and validate the assertions with controls. Re-run C64 port, CIA and VIC-II acceptance cases already required by Phase E.
4. **Clock and snapshot state.** Exercise the snapshot boundaries above before cutover. For the new in-process replay, test the tick before the ICR data read and the tick after it. The resumed stream contains one read at the former boundary and zero at the latter, with `A=$02` at the successor in both. Validate the result against deliberate early, missing and repeated reads, dropped latch, re-executed opcode and malformed phase state. In `SnapshotClockRestoreTests`, pin existing v2 and v3 restart behavior with captured payloads, preserve topology and clock checks, and exercise malformed payload rejection before mutation. Use the separate native state fixtures for [VSF Slices 2 and 3](PLAN-VSFLOCKSTEP-001.md#slice-2-move-existing-c64-vsf-staging-into-production) and confirm the exact next operation on the supplied Phase E checkpoint.
5. **Adopt and validate.** Check default and warm reset, all `X64ScVariantLockstepTests` profiles, the C64 raster and true-drive fences, and the existing VIC-20 and 1541 regression tests that call this engine. Verify save/load compatibility and machine rollback after a corrupt transfer. On Linux, run from-reset and restored-checkpoint 100,000-cycle full-field comparisons, the current C64 oracle manifest workloads, Lorenz and the VICE cycle-exact programs specified by Phase E, and full applicable suites with zero failed, skipped or aborted tests. Run validation on both Linux and Windows only for desktop app changes, per Payton's 2026-11-26 direction. Follow the current plan's independent review gate and retain exact source and test receipts.

## Per-opcode verification

2026-11-26. Give each of the 256 opcode bytes a functional requirement
with acceptance criteria derived from every reachable, behaviorally
distinct leaf of pinned x64sc. Keep the current CPU and clock
requirements as the shared contracts. Use the existing 256-entry
dispatch inventory to anchor the opcode requirements. It identifies
222 distinct dispatch bodies, so aliases can share a unit-test provider
while each byte gets its own requirement and decode evidence.
The verified `opcode-ids.json` receipt checks the pinned source hashes
and case lines and maps the 256 bytes to 256 unique IDs.
The initial six QBrain FR and unit-test pairs cover DEX, DEY, INX,
INY, and both JMP variants. Another 24 registered and verified pairs
cover ORA, AND and EOR, with 117 source-derived FR criteria. These
are joined by 34 NOP and transfer pairs with 142 FR criteria, 18
load and compare pairs with 89 FR criteria, 13 store pairs with 71
FR criteria, 17 arithmetic pairs with 127 FR criteria, and 28
documented read-modify-write pairs with 172 FR criteria. The 42
combined RMW pairs add 240 FR criteria. Seven BIT and status pairs
add 23 FR criteria, seven stack pairs add 37 FR criteria, 16 stable
undocumented pairs add 66 FR criteria, and twelve JAM pairs add
63 FR criteria. Seven RDY-sensitive pairs add 34 FR criteria. The fourteen
remaining load and compare pairs add 71 FR criteria. The eight branches
add 56 FR criteria. BRK, CLI and SEI add 16 FR criteria. All 256 opcode
pairs are registered and pending. The criteria and traceability
links are mirrored in
[the opcode FRs](../requirements/functional/FR-MOS6510-Opcodes.md) and
[the opcode TEST requirements](../requirements/test/TEST-MOS6510-Opcodes.md).

The 4,920-case focused Linux TRX contains passing mock and clocked rows
for every byte in the pinned dispatch inventory. The binding audit
matched all 256 FR and TEST pairs, with 1,349 FR criteria and 589 TEST
criteria. It matches each byte and declared test method to the TRX.
The per-criterion audit still requires checking which assertions
exercise each reachable source leaf. The TRX and audit JSON are under
`TestResults/phase-e-entry-20261124T141258/cpu-runtime-entry-20261126/opcode-cohort-linux/`.

Include the fetch path in that review. The default observer sets
`bank_limit` to zero in `tools/immutable-vice/bus-observer.c` lines
304 to 317, selecting the mapped `LOAD` branch in pinned
`c64/c64cpusc.c` lines 124 to 151. Stock VICE on x86-64 can latch a
packed opcode and operands before the intervening BA checks. The
observer's `VICESHARP_FAST_PATH=keep` control forwards the stock
translation. The existing Linux equivalence receipt covers a
ROM-only reset workload. During a stock fetch from Super Snapshot V5
ROML below `$9FFD`, a freeze alarm can switch the mapping to export
RAM between operand clocks. Under that condition the packed fetch
keeps the original ROM bytes, and the mapped path reads the new bank
for the remaining slot. The source chain is `mainc64cpu.c`
`interrupt_delay`, `c64cpusc.c` `CLK_INC` and `FETCH_OPCODE`, then
`c64cart.c` `cart_nmi_alarm_triggered`, `c64carthooks.c`
`cart_nmi_alarm`, and `supersnapshot.c`
`supersnapshot_v5_mmu_translate` and `supersnapshot_v5_freeze`.
A taken same-page branch can delay NMI admission at the following
opcode boundary while the freeze alarm still fires during that
instruction's fetch. A source case starts `LDA` at `$8800`
after a same-page taken branch, with the NMI asserted two clocks
before the opcode and the freeze alarm due on the low-operand
clock. If ROML contains `AD 34 00` and export RAM has `08` at
`$8802`, stock uses `$0034` and mapped fetch uses `$0834`.
ViceSharp's Super Snapshot freeze button remains deferred.

The shared bus can now supply a packed instruction view. The
CPU chooses that view at the attempted opcode boundary, captures
the current bank when granted, and retains the bytes across held
operand clocks. Five source-derived mock cases passed before
binding. The same five cases passed through the shared bus,
including after restoring their fetch state into a fresh CPU at
clock seven. The initial focused Linux run passed 7,152 tests.
The replay follow-up passed 46 tests. Both runs report zero
failures or skips. The QBrain timing criterion and the absolute
LDA fetch criterion now state both source paths and remain pending.
Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-packed-fetch-20261126/`.

The unexpanded C64 board now binds that callback when its system
definition selects both staged execution and the packed instruction
view. Straight-line PC increments keep the cached limits. Native
`JUMP` paths, interrupt entry, reset and register import manage the
window as appropriate, and an actual port-latch change refreshes it.
The in-process snapshot saves the bank identity and limits, including
when PC has advanced outside the cached range. A rebased four-byte
direct window matches the pinned `c64memlimit.c` table in all
524,288 unexpanded address and PLA combinations.

Seven lifecycle mocks passed before implementation, and seven clocked
bindings passed in a 7,166-case focused Linux run. Four additional
board mocks passed before binding the real map. The final board run
passed 83 tests, including the new source fixtures on both PAL VIC-II
revisions. The initial board run exposed an uninitialized high RAM
fixture byte at the last safe packed address. The final fixture sets
the first three bytes and a different fourth byte. Both final runs
have zero failures and skips. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-bank-lifecycle-20261126/`.

Super Snapshot V5 ROML now supplies its native ROM or default export
RAM view through the shared bus. The four-bank IO1 register uses bits
2 and 4 for the bank, bit 3 for register disable, and a clear bit 1
for export RAM. The physical mapped read returns zero for disabled
ROML when export is off. Pinned VICE's direct ROML translation
continues to read the original bank in that case.

The clocked board test uses an IO1 write to switch the live map between
operand clocks and exercises both PAL VIC-II revisions. The packed LDA
uses `$0034`, and the mapped LDA uses `$0834`. In-process replay
preserves both the export bytes and the cached window. Four independent
mocks passed before implementation. The focused Linux run passed 163
tests with zero failures or skips. Evidence is under
`TestResults/phase-e-entry-20261124T141258/cpu-super-snapshot-fetch-20261126/`.
The actual freeze-button alarm and the remaining cartridge translation
windows are still open.

For the mapped path, all 256 source fetch widths were verified
against the pinned `fetch_tab` (176 two-clock, 80 three-clock).
The 1,104 mock cases and 1,104 clocked bindings cover page and
address-space wrap, every independently held fetch slot, physical
transfer order, and the readiness and registers at each closing
gate. A changed operand during a controlled hold verifies that
the mapped read samples the granted clock. The shared-bus fixture
controls the bytes on both sides of the wrap. The focused Nuke run
reports 2,217 passed with zero failures or skips. The source
hash check and both TRX files are under
`TestResults/phase-e-entry-20261124T141258/cpu-stock-fetch-source-20261126/`.

The 256 primary `ac-fetch` criteria now distinguish the mapped
`LOAD` path from the stock x86-64 packed capture. QBrain updated
255 FRs and retained the already aligned absolute LDA criterion.
Readback verified all 256 FRs and synchronized the 256 linked TEST
records with the matching mock and clocked test methods. All
records remain pending.

The independent packed-fetch run passed 1,104 mock cases. The
combined run passed 4,417 tests with zero failures or skips. It
includes 1,104 cases each for packed mock, packed clocked, mapped
mock, and mapped clocked execution, plus one documentation check.
The packed cases verify that the first granted clock captures the
current bytes, later holds preserve them, and the capture produces
no mapped reads. They also verify the variable width, closing
gate state, and last safe four-byte window.

JSR uses the packed capture for its opcode and low operand, then
reads the live high operand after the two stack writes. Two
independent mock cases passed. A 13-test focused run exercised
the same assertions on both PAL variants with zero failures or
skips. The board fixture switches the live map through IO1, then
checks the exact stack transfers, high operand, clock, and target.
It does not exercise the native freeze-button alarm.
Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-fetch-criteria-20261126/`.

The successor-fetch review inspected 225 candidate clauses across
38 wording forms. QBrain and the local mirror now distinguish
mapped reads from packed capture in 211 clauses across 192 FRs.
The 14 retained clauses describe mode-independent boundaries or
the next zero-page pointer byte.
All 256 opcode FRs are still pending.

The next eligible instruction starts at the committed PC after the
pinned interrupt scan. A held successor fetch keeps the selected
PC and previous branch-delay marker. On grant, VICE reads the
mapped opcode or captures the direct packet. An implied instruction
can also address the next opcode in its second fetch slot. That
slot is part of the current instruction and occurs before its
completion. It is a mapped read or a clock that closes using the
already captured packet.

The source-derived mock run passed 87 successor cases. A final
Linux Release run passed 1,339 tests with zero failures or skips,
including all 87 mock and 87 clocked successor cases. These cases
use DEY, LDA immediate, STA absolute, indirect JMP, and BNE as
predecessors, with wrapped PC and three branch outcomes. With one
or two held clocks, they replace the live successor byte during
the hold and check the first granted read or capture. The fixture
controls fetch mode through the shared bus callback. QBrain readback
verified the five opcode TEST records link their exact cases to both
test methods.
Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-successor-20261126/`.

The criterion inventory pairs all 1,349 live FR clauses with
their pinned dispatch lines, linked TEST records, candidate
methods, and verified test rows where available. It caught nine
additional mapped-only clauses for JMP absolute and the eight
conditional branches. Those clauses now allow the target opcode
fetch path selected by pinned VICE. Their full assertion audit
remains open.

All twelve packed JAM opcodes now have source mocks and clocked
assertions for an unchanged instruction or a live replacement
with two or three fetch clocks. The tests vary BA on the first
or last refetch slot and check retention of the original JAM
opcode, PC, registers, and idle clock. The independent Linux
run passed 108 mock cases. The focused Release run passed 397
tests with zero failures or skips, including 108 packed mocks
and 108 packed clocked cases. The mock and real assertions are
linked to the twelve pending JAM TEST requirements.

The updated inventory verifies the common fetch criterion for
each of the 256 opcodes. It records partial evidence for 12 JAM
repeat criteria and leaves 1,081 criteria for assertion review.
In particular, the packed refetch cases exercise a fixed PC and
the continue action. The relocated PC, other host actions, and
trap predicates each need their own evidence links. The receipt
and raw TRX files are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-criterion-audit-20261126/`.

The ADC and SBC audit links each of the 17 opcode bytes,
including the immediate `$EB` alias, to exact source mock
and clocked rows. It verifies 68 arithmetic and flag clauses,
25 operand clauses, and 17 completion clauses in addition to
the previously verified fetches. The rows hold each applicable
body or successor read independently, cross page and address
boundaries, and check the complete register state in mapped,
packed, and wrapped execution. The wrap cases begin at the end
of the address space so the next opcode is at `$0000`.

The independent Linux Release run passed 1,504 expanded mock
cases. The final focused run passed 3,337 tests with zero
failures or skips, including the 1,504 corresponding clocked
cases. The compiled mock and staged ALU again matched all
524,288 accumulator and status tuples in the retained matrices
from both PAL VIC-II variants. That comparison reads the
existing native data. The 17 pending TEST records link their
exact cases. The evidence ledger now verifies 366 of the
1,349 clauses. It retains 12 partially verified JAM repeat
clauses and flags 971 more for assertion review.
Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-arithmetic-audit-20261126/`.

The read-family audit adds 227 verified criteria across the 58
ORA, AND, EOR, load, compare, and BIT opcodes. The source cases
exercise zero-page pointer wrap, index zero, same-page reads,
page-crossing dummy reads, address-space wrap, and instruction-PC
wrap. The memory load destination becomes visible at the closing
data gate. Its N and Z flags and the PC advance after that gate.
The other operations keep their original visible state at the
operand gate and publish their result or flags at completion.

The independent Linux Release run passed all 4,120 mock cases.
The focused run passed 11,877 tests with zero failures or skips,
including the matching 4,120 clocked cases and the arithmetic
regressions for the shared test harness. The cases check mapped
reads and packed captures, hold each applicable body and
successor read, and vary the unaffected flags. QBrain readback
verified the links on all 58 pending TEST records. The evidence
ledger now verifies 593 of 1,349 criteria. It records 12 partial
JAM repeat clauses and 744 clauses awaiting assertion review.
Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-read-audit-20261126/`.

The RMW audit adds evidence for 300 clauses across all 70
accumulator, documented memory, and combined memory opcodes.
The cases check unconditional indexed dummy reads, zero-page
pointer wrap, both fetch paths, and PC wrap. They verify the
old byte on the dummy-write clock and the transformed byte on
the next write clock. Each memory write is checked at the CPU,
the shared bus, and RAM. A BA request can defer a read while
both pending write clocks remain in their original positions.

The independent Linux Release run passed all 10,320 RMW mocks.
The focused run passed 33,517 tests with zero failures or skips,
including the matching 10,320 clocked RMW cases and 252 mapped
`$FF00` cases. QBrain and the local mirror now state the
result-write rule on all 66 memory RMW FRs. The 42 reachable
mapped effects can suppress the physical result without
removing its clock. The 42 combined opcodes also specify the
mapped or packed successor path. QBrain readback verified the
new mock and clocked test links on all 70 pending TEST records.

The ledger verifies 893 of 1,349 clauses. It records partial
evidence for 42 REU effects and 12 JAM repeat clauses, with
402 more awaiting assertion review. The `$FF00` fixture drives
the actual C64 map with an injected DMA result. Later latch
state and the expansion transfer require separate evidence.
Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-rmw-audit-20261126/`.

The NOP and ordinary store audit adds 160 verified clauses
across 45 opcodes. It covers the required dummy reads, all
preserved registers and flags, both fetch paths, and PC wrap.
The store cases also check the physical write and RAM byte.

The first clocked run found 63 failures, all at the first
denied store addressing read. In the pinned `ST` macro at
`6510dtvcore.c:1639`, `INC_PC` executes before the address
routine reaches its BA check. ViceSharp used to advance PC
when the read was granted. It now commits PC on the first
denied store address clock and resumes the pending read on
grant. The clock retains the original decoded instruction
until the body closes.

All 752 source mocks passed before the fix. The focused
post-fix Linux Release run passed 1,693 tests with zero
failures or skips, including the matching 752 clocked cases.
Four focused replay cases retained the advanced PC through
a second hold and then issued each address read and the
final write once. QBrain readback verified the test links
on all 45 pending TEST records.
The ledger verifies 1,053 of 1,349 clauses, with 54 partial
and 242 awaiting direct assertion review.
Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-store-nop-audit-20261126/`.

The branch and JMP audit adds 55 verified clauses across ten
opcodes. For each branch, the cases cover the condition,
signed displacement endpoints, same-page and crossing paths,
and 16-bit wrap. They check the physical dummy addresses and
CPU state through each held clock. A taken same-page branch
keeps its interrupt-delay marker until the granted successor
opcode read or direct capture.

The independent Linux Release run passed 1,238 cases, including
1,200 with packed branch boundaries and 38 direct and indirect
JMP cases. The focused clocked run passed 3,541 tests with zero
failures or skips, including the matching cases and 496 mapped
branch cases per provider. The JMP cases check the little-endian
target, same-page pointer high read, and the page-wrap quirk at
`$FFFF`, followed by the granted target fetch. Packed captures
use addresses where VICE's full direct read fits. QBrain readback
verified the links on all ten pending TEST records.

The ledger verifies 1,108 of 1,349 clauses. It retains 54
partial clauses and 187 awaiting direct assertion review.
Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-branch-jump-audit-20261126/`.

The register and single-flag audit adds 40 verified clauses for
six transfers, four index updates, and five C/D/V controls.
The pinned `src/6510dtvcore.c` macros preserve the pre-operation
state through both closing fetch gates. The first successor
grant observes the committed state and PC, including wrap from
`$FFFF` to `$0000`. A withheld grant has no physical read or
direct capture. TXS preserves all flags, the other transfers and
index updates derive N/Z from the result, and each C/D/V
control changes its selected flag only.

The independent Linux Release run passed 528 cases with
per-register and per-flag negative controls. The focused
clocked run passed 1,144 tests with zero failures or skips,
including all 528 corresponding real CPU cases. QBrain readback
verified all 15 pending TEST links. The cumulative ledger has
evidence for 1,148 of 1,349 clauses, with 54 partial and 147
awaiting direct assertion review. Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-register-audit-20261126/`.

The undocumented memory-load audit adds 21 verified clauses for
the six LAX bytes and LAS. In pinned `src/6510dtvcore.c:1222`
and `:1231`, LAS reads memory before updating A/X/S together.
LAX passes X as the read destination, then commits A and N/Z.
The cases also check zero-page pointer and effective-address
wrap, provisional dummy reads, the held data and successor
gates, and mapped or packed successor fetches.

Linux Release passed 573 independent mocks and 1,248 focused
tests with zero failures or skips, including all 573 bound
CPU cases. QBrain readback verified all seven pending TEST
links. The cumulative ledger has evidence for 1,169 of
1,349 clauses, with 54 partial and 126 awaiting direct
assertion review. Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-undocumented-load-audit-20261126/`.

The undocumented immediate audit adds 23 verified clauses for
ANC ($0B/$2B), ASR, ARR, ANE, LXA, and SBX. ARR's binary and
decimal cases include the first low- and high-nibble correction
inputs, all four correction combinations, both input carries,
and status derived before decimal correction. SBX tests
carry and decimal inputs independently.

The pinned `src/mainc64cpu.c:160` steal handling and
`src/6510dtvcore.c:864` (ANE) and `:1319` (LXA) distinguish a
hold of the operand lane from holds before the opcode or at
the successor. A held operand selects ANE's $EE mask instead
of $EF. LXA uses $EE on both paths. Both opcodes consume the
temporary latch and expose the $80 marker before a held
successor. The cases observe it directly on the staged CPU.

The independent Linux Release pass covered 756 cases. The
focused CPU and test-helper regression gate passed 19,393 tests
with zero failures or skips, including the 756 bound cases.
QBrain readback verified the seven pending TEST links. The
ledger has evidence for 1,192 of 1,349 clauses, with 54
partial and 103 awaiting direct assertion review. Receipts are
under `TestResults/phase-e-entry-20261124T141258/cpu-opcode-undocumented-immediate-audit-20261126/`.

The masked-store audit adds 21 verified clauses across the five
SHA, SHS, SHX and SHY bytes. Pinned `src/6510dtvcore.c:700`
uses the masked value for the write address high byte when the
index crosses a page. A hold of the provisional read selects
the raw data byte for the write and preserves that address
rule. The indirect SHA uses an ordinary provisional read.
The absolute variants use a dummy read. The write completes
under either type of hold, and SHS updates SP after the write
gate.

Linux Release passed 1,035 independent mocks and 2,378 focused
tests with zero failures or skips, including the matching
1,035 clocked CPU cases. QBrain readback verified all five
pending TEST links. The ledger has evidence for 1,213
of 1,349 clauses, with 54 partial and 82 awaiting direct
assertion review. Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-masked-store-audit-20261126/`.

The stack audit adds 25 verified clauses for PHP, PHA, PLP,
PLA, RTI and RTS. The tests distinguish a peek at the old
stack address from a pull at the preincremented address,
including page-one wrap. Under BA, the preincremented SP is
visible while the read is held. Before a held address-low pull,
RTI has already restored P and leaves both IRQ transition
markers clear. PLP publishes the IRQ transition after its
status pull. All four I-bit pairs and the pending IRQ scan
are also covered by the system-clock interrupt-line cases.
RTS reads the pulled address before incrementing PC. A
pending push keeps the write clock and decrements SP.

Linux Release passed 391 independent mocks and 912 focused
tests with zero failures or skips, including all 391 bound CPU
cases and the interrupt admission regressions. QBrain readback
verified all six pending TEST links. The ledger
has evidence for 1,238 of 1,349 clauses, with 54 partial
and 57 awaiting direct assertion review. Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-stack-audit-20261126/`.

The JSR audit adds five verified clauses. Pinned
`src/6510dtvcore.c:1201` peeks at the old stack address,
advances PC by two, and pushes its high and low bytes in
that order. The high target operand comes from a live read
after both writes, even when the initial direct packet
captured a different byte. The test changes the byte after
the pushes or during a hold of the late read. The page-one
alias case has JSR's own pushes overwrite both operand
bytes. The low operand remains latched and the high operand
comes from the newly written stack byte.

Linux Release passed 255 independent mocks and 520 focused
tests with zero failures or skips. The latter includes the
255 matching clocked cases, the retained long BA sequence,
and mapped and direct Super Snapshot ROML replacement on
both PAL revisions. QBrain readback verified the pending JSR
TEST link. The ledger has evidence for 1,243 of 1,349
clauses, with 54 partial and 52 awaiting direct assertion
review. Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-jsr-audit-20261126/`.

The interrupt-opcode audit adds 13 verified clauses for BRK,
CLI and SEI. BRK keeps the three stack write slots and pushes
the old I state. It selects the vector once after the frame,
including when BA holds the first vector read. An NMI at or
before the pinned two-clock cutoff selects the NMI vector
and is acknowledged once. A later edge stays pending through
the first handler fetch. Separate mapped and packed opcode
and handler fixtures verify the same frame and vector reads.

CLI and SEI retain both ordinary instruction clocks with a
packed fetch. Their tests capture the IRQ marker before
and after the next granted opcode and verify real IRQ and
NMI line decisions. A CLI successor hold retains the already
sampled decision. SEI's held read suppresses the IRQ clock
credit while retaining the NMI credit. An eligible NMI wins
at either instruction boundary.

Linux Release passed 162 independent mocks and 342 focused
tests with zero failures or skips. QBrain readback verified
all three pending TEST links. The ledger has evidence
for 1,256 of 1,349 clauses, with 54 partial and 39 awaiting
direct assertion review. Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-interrupt-opcode-audit-20261126/`.

The JAM audit adds 51 verified clauses across all 12 bytes.
The host cases exercise continue, monitor import, reset and
power-up before reset. The relocated cases refetch at the
monitor PC and use the live byte to choose the two- or
three-clock width before dispatching the saved JAM. Both
fetch paths retain it across a withheld read. All 12 bytes
keep asserted IRQ and NMI lines from dispatching while
jammed. Reset reads the vector low then high and resumes at
the vector target.

For saved $02, the relocated cases require a fresh trap
admission check. Unmatched results continue JAM, zero
results fetch at the imported PC without an idle clock, and
substituted JSR uses the imported PC for the return address
and late high-byte read. The 32 VICE configurations are
exercised through both C64 mapping routes.

Linux Release passed 527 independent mocks and 1,054 focused
tests with zero failures or skips. QBrain readback verified
all twelve pending TEST links. The ledger has evidence
for 1,307 of 1,349 clauses. All 42 remaining partial clauses
concern the $FF00 REU-triggered write path. Receipts are under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-jam-audit-20261126/`.

The $FF00 lifecycle cases extend evidence for the 42
remaining partial clauses. Pinned `src/mainc64cpu.c:374`
delivers the physical store before calling the REU, records
the old-write result and clears the suppression latch on
the final write clock. Pinned `src/c64/cart/reu.c:1492`
returns zero when disabled or unarmed. A successful trigger
consumes the arm and raises REU BA. The CPU enters the
transfer from the next eligible `check_ba` path.

All 168 independent mocks and 588 focused Linux tests passed
with zero failures or skips. The clocked CPU and C64 map
consume both RMW write clocks, let an attached DMA fixture
own the next eligible read after either triggering write,
and still deliver the following STA to $FF00. The fixture
can arm between the two writes and samples the actual host
byte. The tests cover disabled and unarmed cases separately.
QBrain readback verified the supplemental evidence links
on all 42 pending TEST records.

The fixture-only run verified 1,307 of 1,349 criteria and left
42 partial. Its receipts remain under
`TestResults/phase-e-entry-20261124T141258/cpu-opcode-reu-audit-20261126/`.

Payton directed implementing the Commodore 1764 from pinned VICE.
The [1764 plan](PLAN-C64-REU-1764.md) records its catalog, REC registers,
transfers, IRQ and selected C64 composition. The real 1764 now receives
the mapped IO2 command. It starts on the first eligible read after the
trigger, and the tests observe the DMA byte through the board's DMA memory
view. The same independent assertions cover disabled, unarmed, old-byte
triggered and result-byte triggered cases on MOS 6569 and MOS 8565.

The Linux Release run `c64-composed-1764` passed 738 cases with zero
failures or skips, including 168 independent mocks and 168 production
cases per VIC-II version. The evidence ledger
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/opcode-criterion-evidence-real-1764.json`
re-reads the 256 live FRs, checks all 1,349 criterion texts, and matches
the exact case arguments across the three providers for the 42 criteria.
The opcode FRs and TESTs retain their pending acceptance status.

The cumulative Linux opcode cohort ran 54,104 tests with zero failures
or skips. Its TRX contains all 50,552 exact test case names cited by the
criterion ledger. QBrain readback confirmed 42 pending TEST links to the
two hardware model bindings. The TRX and verification script are under
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/`.

The 2026-11-28 Linux rerun passed 54,142 cases with no failures, skips
or aborts. It retained all 54,104 prior cases and all 50,552 names tied
to the 1,349 criteria. The 38 additions cover drive branches, serial
trap registration and real 1764 rollback. The exact case-name check
and current TRX SHA-256 are in `opcode-cohort-current-r1-proof.json`
in that evidence directory.

With the opcode TDD evidence in place, Linux resumed comparison using
retained x64sc mapped-fetch traces. On both PAL models, the first 237
closing gates and ordered transfers agree. The first divergence is the
`STA $0200,Y` dummy read at closing clock 244, PHI2 half-cycle 475.
Both use address `$0202`. The verified seed-1 native startup RAM
contains `$FD` there, while managed startup uses the base pattern and
returns `$FF`. See `pal-reset-mapped-first-bus-difference.json` in the
same run directory. The approved [determinism amendment](../requirements/technical/TR-Determinism.md#tr-det-001-bit-exact-reproducibility)
covers exact native RAM generation and state continuation.

1. Use `FR-MOS6510-OP-<mnemonic>-<variant>-001` for each opcode,
   for example `FR-MOS6510-OP-LDA-ABSX-001` for $BD. Use the
   addressing variant in the ID. If multiple bytes share the
   mnemonic and addressing variant, append the two-digit opcode
   to that variant, as in `FR-MOS6510-OP-NOP-ABSX1C-001`. Put the
   hex byte, mnemonic, and addressing mode in each title. Link each
   FR to its shared TRs and unit-test requirement. The opcode
   number and criterion ID appear in the test case. Keep all new
   criteria pending until their evidence is verified.
2. Resolve the pinned x64sc build defines, follow the dispatch
   case through each macro and helper, and list the predicates
   that reach each leaf. Keep source anchors and the native pin
   with the criteria. State the ordered PHI2 reads and writes,
   including dummy access types, values, and register updates at
   clock close or instruction completion. Include defined wrap,
   branch, interrupt, trap, and JAM outcomes where reachable.
   Include an explicit source reason for an excluded branch.
3. Prove the predicates cover the reachable cases for each opcode.
   Use equivalence classes when the source follows the same leaf.
   Include their boundary inputs and use exhaustive inputs where
   needed to establish arithmetic results. First run the unit test
   against independent mocked inputs and expected negative controls.
   Then bind the same case and assertions to the shared clocked CPU.
   Retain native per-opcode traces already captured as independent
   evidence.
4. Before running any lockstep comparison, verify the complete FR and
   acceptance-criterion inventory for all 256 bytes and 100% passing
   opcode TDD coverage. Then use x64sc for the existing full-machine
   reset, restoration, contention and named-workload gates. The
   Phase E exit and review criteria remain in force.

### FR-MOS6510-OP-LDA-ABSX-001 for $BD

The pinned source dispatches $BD to `LD(reg_a_write, GET_ABS_X, 3)`
at `6510dtvcore.c:2570`. `INT_ABS_I_R` and `GET_ABS_X`
at lines 491 and 503 define the two address paths. `LD` at
line 1239 defines the two points at which the register changes become
visible.

- If the base low byte plus X is at most $FF, issue a single data
  read at the effective address after the two address bytes have
  been fetched.
- If the sum exceeds $FF, first issue a dummy read using the base
  high byte and the low eight bits of the sum. On the next eligible
  CPU clock, read the effective address with the corrected high
  byte. The effective address wraps at $FFFF.
- At the closing data-read clock, A holds the returned byte.
  Before the successor fetch, advance PC by three and set N and Z
  for the zero, positive, and negative data classes. Preserve X,
  Y, S, and the other status bits through that boundary.

### Seeded C64 startup and replay

This slice exercises `TR-DET-001/ac-vice-random-stream` and the shared-stream
branch of `FR-MOS6510-PORT-001/ac-06`. Use the existing
`TEST-X64SC-LOCKSTEP-001`, `TEST-CPU-001`, and `TEST-SNP-001` coverage.
The input specification is pinned x64sc `cc67418cba58e71d8e70fd353e9de47199ad2075`.

1. Configure the seed at C64 machine creation and retain it with the RAM-fill
   parameters in from-reset run metadata. Keep a single stream per machine so
   execution order, reset, and restore cannot consume another machine's draws.
   Use native unsigned wraparound and the source's inclusive range projection.
   Keep host seed selection outside the emulation core. Replay from reset
   supplies the recorded seed explicitly.
2. Seed once, then apply the two ordered VIC-II VSP initialization draws
   before the first physical main-RAM fill. Keep the VICE native default with
   VSP corruption disabled. Separate object construction from power-up where
   needed to avoid a second fill before the first reset vector. Subsequent
   power cycles refresh both VSP masks from the current stream before RAM.
   A power request at the same source clock refreshes the masks and retains
   RAM, per `machine.c:175–191`. Both paths retain the original seed.
   Warm reset retains RAM and consumes no startup draws. Use
   `lib.c:944–1045`, `viciisc/vicii-cycle.c:267–308`, `c64/c64mem.c:989–993`,
   `viciisc/vicii.c:312–325`, and `ram.c:244–342`. Keep the C64 configuration and device wiring in board
   composition and retain the existing non-C64 construction paths.
3. Route the clocked processor-port discharge through the same stream.
   Bind native tests for the C64 and SX-64 masks, simultaneous pin ordering,
   deadline boundaries, writes to DDR and data, and reads that do or do not
   consume a sample. Use the physical RAM and device state already owned by
   the C64 board. Keep the shared CPU independent of C64 pin timing.
4. Capture the continuation state and port rundown state together with the
   existing managed C64 snapshot state. Restore and validate them before the
   next read, write, or reset can consume a sample. Use an explicitly versioned
   payload for new file snapshots and keep the existing v2/v3 readers and
   restart semantics. Exact random continuation requires the saved stream
   state in the new payload.
   Keep native VSF byte layout and Slice 2/3 import capabilities separate.
   Use verified native state evidence for any checkpoint that claims exact
   continuation.
5. Before product changes, exercise the assertions against independent
   source-derived mocks. Reject omitted or reordered VSP draws, single-byte
   RAM corruption, additional draws, off-by-one pin deadlines, reset reseeding,
   cross-machine stream sharing, and incorrect or missing saved state.
   Bind the same assertions to the real C64 machine with seeds 1 and 2, all
   14 Phase E configurations, the existing reset and processor-port cases,
   and fresh-machine and same-machine replay. Preserve exact seed, full
   physical RAM SHA-256, PRNG state and clock receipts.
6. Rerun the untouched two PAL reset inputs on Linux without RAM substitution.
   Then use the original Phase E from-reset, checkpoint and workload gates.
   Record the first difference by source clock and typed transfer and retain
   the raw records on each side.

The native RAM diagnostic keeps the requirement separate from the symptom.
Replacing only physical RAM with the hash-verified seed-1 native image before
the first observed gate makes the ordered CPU bus transfers match all 100,000
clocks on each of C64 and C64C. The comparison covers CPU transfer kind,
address, byte, and order. Native RAM generation, replay continuation, the
full half-cycle observer, and the other 12 profiles require separate evidence.
See `pal-reset-diagnostic-seeded-next.json` in the 1764 evidence directory above.

#### Seeded startup evidence

Payton approved this slice on 2026-11-26. QBrain readback preserves the six
older criteria and records `TR-DET-001/ac-vice-random-stream` as pending.
The Linux Release receipts are in
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/`.

- The 34-case power-cycle mock gate and the separate guest-source-clock
  mock gate passed before the corresponding production edits. The Linux
  focused run `vice-random-snapshot-real-r5/ViceSharp.TestHarness.trx`
  passed all 168 cases with zero failures or skips. It includes both
  native VIC-II PAL revisions, SX-64 charge, fresh and same-machine
  checkpoint continuation, malformed v4 and topology rejection, and
  compatibility with v2/v3 file restores.
- Both PAL startup traces match all 100,000 typed CPU clocks using
  ViceSharp-generated seed-1 RAM. Across all 14 profiles, the same
  bounded CPU comparison matches 1,400,000 clocks. The comparison
  verifies and attaches the two pinned cartridge inputs on C64GS and
  Ultimax. The warm re-observation of the vector preserves the builder's
  generated RAM and stream. See `all-profile-reset-generated-phi1.json`.
- The same all-profile run verifies 1,400,000 PHI1 data samples and
  reports differences on 13 of 14 profiles. Both PAL boards first
  differ at closing clock 220, half-cycle 426. Native VICE commits
  `STA $0002,Y` (opcode `$99`, effective address `$0003`) at source
  clock 219 and the next graphics access reads
  the new `$00`. Managed VIC-II reads `$FF` from the same physical
  address before its CPU store then observes `$00` at clock 221.
  Old NTSC has the same first divergence at clock 210. Ultimax first
  differs at clock 15, when both sides compute graphics address `$0000`.
  See `all-profile-reset-phi1-witness.json` and `phi1-native-*/capture.json`.

- In pinned VICE `cc67418cba58e71d8e70fd353e9de47199ad2075`,
  `6510dtvcore.c:2426–2428` selects `SET_ABS_Y`, which calls
  `STORE(p2 + reg_y, value)` before `CLK_INC()` at lines 533–536.
  `mainc64cpu.c:372–379` calls the active write handler synchronously.
  The page-zero handler maps `$0003` to the RAM store
  (`c64/c64mem.c:345–363,496–498,851`). For the standard mapping, the
  VIC-II PHI1 and PHI2 RAM bases both point to `mem_ram`
  (`viciisc/vicii.c:336–337`). The clock increment at
  `c64/c64cpusc.c:47–51` calls `vicii_cycle()`. That function advances
  the cycle and performs the ensuing PHI1 fetch
  (`viciisc/vicii-cycle.c:391–402`). The graphics path reads the mapped
  RAM at `viciisc/vicii-fetch.c:68–73,264–265`.
  `mainc64cpu.c` checks the preceding VIC-II BA before admitting the
  next CPU read. That check grants VIC-II its existing hold before
  starting pending 1764 DMA. The staged C64 builder supplies those
  bindings to the shared clock. The REU adapter checks the preceding
  VIC-II result and its own late sprite-0 case before taking a source
  clock. The following VIC-II fetch closes the clock.
- `vice-c64-phase-and-ba-mock/ViceSharp.TestHarness.trx` records
  the three source-derived scheduler mocks and nine rejected negative
  controls before binding. The corrected Linux binding in
  `vice-c64-phase-and-ba-real-r4/ViceSharp.TestHarness.trx` passed
  746 tests with zero failures or skips. It covers the PAL and C64C
  store, port underlay, C64GS BA interval and resumed read, the REU
  controller, and 672 read-modify-write DMA cases across both VIC-II
  variants and the controlled DMA fixture.
- `all-profile-source-ordered-full-fields-r3.json` matches all
  200,000 typed half-cycle records on each of 14 selectors on Linux.
  It uses the staged board with generated seed-1 RAM, pinned ROMs,
  verified cartridge inputs, and an observer attached in the original
  CPU slot. The earlier `full-fields-r2` harness re-registered the CPU
  after the CIA, creating a one-gate IRQ mismatch. The `r3` comparison
  uses the retained mapped-fetch native captures and preserves raw
  dummy directions and reset extras. This covers reset only.
- The GDB witnesses `native-cia-irq-witness-r4/capture.json` and
  `native-cia-irq-witness-c64c-r1/capture.json` distinguish IRQ
  notification at gate 17214 from the source stamps 17214 on C64 and
  17213 on C64C. The board previously notified on the correct gate
  and stamped both IRQs six clocks early. The board now translates
  CIA-local stamps to source time when publishing across the shared
  interrupt line. The raw CIA state retains its local time base.
  `vice-c64-cia-cold-irq-mock/ViceSharp.TestHarness.trx` proves both
  source-derived cases and rejects eight altered observations.
  `vice-c64-cia-cold-irq-bound/ViceSharp.TestHarness.trx` passed 270
  focused cases with zero failed or skipped, including both exact
  stamps and staged snapshots. After that build, all 14 full-field
  reset windows match again in `all-profile-source-ordered-full-fields-r4.json`.
- The staged C64C host loaded the pinned Lorenz `start.prg` from
  drive 8 on the cycle-accurate 1541. The normal KERNAL path reached
  `$080E` at clock 13,513,060, and the program signalled debug-cartridge
  exit 0 at clock 13,674,620. The result retains program, disk and
  assembly hashes in
  `TestResults/phase-e-entry-20261124T141258/lorenz-staged-source-clock-linux/results.json`.
- The six named cycle-exact workloads report the native debug-cartridge
  exit code. The Linux staged host used BASIC LOAD from READY and kept
  the native CIA and VIC-II selections for comparison. Both sprite
  reference images still differ by 3,276 of 104,448 RGB pixels. The
  first difference is at (344, 35), VICE `#444444` and ViceSharp
  `#9AD284`. The staged BASIC and true-drive 8 routes yield the
  same screenshot bytes for both VIC-II models. The
  image comparison and the full 314-row Lorenz suite remain open.
  See `staged-cycle-workloads-linux-r3/summary.json`.
- The frozen staged C64C true-drive candidate
  `96F5D4F338D7F28557C556D0E1B2241A2768A0CC0EA1CA8D2353E8FB2716D0D9`
  ran all 314 pinned Lorenz rows. The managed debug exit matched VICE in
  286 cases. The 28 differences all use explicit CIA model selection:
  14 per model, each returning 255 where VICE returned 0. The result
  ledgers are in the `lorenz-true-drive-*` directories. All cases used
  the original per-row cycle budgets, disk images and options. Case
  comparison here is by debug exit and budget.
- `FR-CIA-001` now specifies the two-clock force-load pipeline. Its
  stopped Timer B regression checks both CIA slots and both CIA revisions
  under `ac-stopped-timer-b-force-load`. The current candidate passes 44
  focused tests in `cia-stopped-load-bound/ViceSharp.TestHarness.trx`.
  The original Lorenz `loadth` rows 284 and 304 now pass the program's
  force-load and stopped-latch checks before reporting
  `WRITING TH WHILE STARTED MAY NOT LOAD`. Pinned `ciatimer.c:132-150`
  only primes PHI2 countdown from START and PHI2IN; the managed Timer A
  still counts PHI2 with CRA selecting CNT. The two rows still exit 255.
  See `cia-stopped-load-lorenz-284` and `cia-stopped-load-lorenz-304`.
- The following Timer A candidate preserves VICE's COUNT2 and COUNT3
  stages across CRA writes and managed execution-image replay. Under
  `FR-CIA-001` criterion `ac-timer-a-count-source-pipeline`, stable CNT
  holds the counter, CNT to PHI2 waits two gates, and PHI2 to CNT drains
  its two pending gates. The Linux Release gate passed 78 tests with
  zero failed or skipped. Both `loadth` and `cnto2` now match VICE on
  the old and new CIA settings (rows 284, 285, 304, 305). See
  `cia-count-source-bound-r3/ViceSharp.TestHarness.trx` and
  `cia-count-source-lorenz-284` / `cia-count-source-lorenz-304`.
- The rebuilt chip assembly `51D3983C58A68C5D3AAF70CDE09CCD128AC6C31B4DFCA660F185CE355FE418BE`
  reran all 38 rows in the explicit CIA-model cohort. Fourteen matched
  and 24 returned 255 where VICE returned 0. The remaining cases cover
  Timer B cascades, timer output on PB6/PB7, near-underflow one-shot
  changes, and extended timer sequences. The eight PB6/PB7 rows all
  first report starting control `$00` and writing `$02`. Pinned VICE
  `ciacore.c:745-779,1187-1210` overrides the mapped port bit with
  the timer output even with DDRB clear. The current managed read uses
  only the ordinary port pins. See
  `cia-count-source-cohort-277-296` and `cia-count-source-cohort-297-314`.
- The following PB6/PB7 candidate implements
  `FR-CIA-001` criterion `ac-timer-output-pb6-pb7`. PRB and driven port
  updates now use the timer output relative to the exact underflow
  clock. The execution image retains the pulse, toggle, written START,
  and last driven pins. The mock rejected five bad outcomes before
  implementation. All 94 focused tests passed with zero failures or
  skips in `cia-port-b-bound/ViceSharp.TestHarness.trx`.
  All eight original PB6/PB7 rows now match, including both CIA slots
  under both CIA settings. Receipts `cia-port-b-lorenz-279-282` and
  `cia-port-b-lorenz-299-302` record exit 0 and the same chip assembly
  hash for every row. Sixteen other failures from the previous
  CIA-model cohort still require passing evidence. Pinned
  `ciatimer.h:382-389` queues the Timer A underflow as a STEP input for
  Timer B's continuing clock pipeline. Managed cascade currently
  advances Timer B only at each Timer A underflow. The Timer B
  source-transition and cascade cases still need this ordering check.
- The shared Timer A and B clock transition now uses the pinned VICE
  STEP, COUNT2, COUNT3, LOAD and one-shot windows. The native timer
  transition runs at every CIA gate and the execution image retains
  both timers' stages. `FR-CIA-001` records three regression criteria
  for cascade timing, one-shot writes at the underflow boundary,
  and writes during LOAD. `cia-timer-pipeline-mock-r1` proved all
  eight assertion windows and 16 negative controls. The production
  focused run passed 173 tests with zero failed or skipped.
  The two `lorenz-*-cia-pipeline-r1` receipts show 37 of 38 native
  exits matched. The only difference, row 283, matched every timer
  and Port B byte. At two adjacent read clocks the old CIA returned
  ICR `$03` where VICE returned `$83`. Pinned `ciat_set_alarm`
  schedules Timer B's own callback on the zero-counter STEP so ICR
  can publish the master bit without another Timer A underflow.
  `FR-CIA-007` criterion `ac-timer-b-cascade-irq-clock` records the
  old and new CIA behavior. The two tests in
  `cia-cascade-irq-mock-r1/ViceSharp.TestHarness.trx` reject an
  omitted read, a delayed master bit, and an incorrect underflow byte.
- With the Timer B alarm scheduled independently, all 177 focused
  CIA tests passed with zero failed or skipped in
  `cia-cascade-irq-focused-r1/ViceSharp.TestHarness.trx`.
  The original failing Lorenz row 283 now exits 0, as pinned VICE
  does, in `lorenz-283-283-cia-cascade-irq-r1/summary.json`.
  The four-case pilot under `lorenz-283-286-cia-cascade-irq-pilot`
  also matches. The complete rerun matched all 314 pinned native
  exits and observed the original cycle budgets without missing rows
  or worker failures. `lorenz-final-cia-r2/summary.json` verifies
  the single frozen assembly set from `lorenz-cia-final-build-r1`.
  Its chip assembly SHA-256 is
  `7B5B55B589390543818146E819B186A63DA367E2533E1474D93DDB97D36E97DC`.
- The subsequent C64 staging and native lease build reproduced all
  14 full-field reset windows of 100,000 cycles in
  `all-profile-source-ordered-full-fields-r6.json`. Each profile
  had zero bus, PHI1, or other observed field differences.
- The current six-workload rerun in `staged-cycle-workloads-linux-r4`
  matches all six exit codes. Both PAL screenshot variants still have
  3,276 differing pixels, including an eight-pixel strip at x 344-351
  in 157 rows where that strip is the only difference. Pinned VICE copies
  completed draw-buffer pixels after border composition
  (`viciisc/vicii-draw-cycle.c:541-575,671-687`,
  `viciisc/vicii-draw.c:71,91`). The current live sprite-enabled
  `VideoRenderer.RenderBackgroundPixel` path applies static border
  geometry before it reads the output of the per-cycle sequencer.
  The following change uses the completed sequencer window directly for
  live frames under `FR-VIC-007` criterion
  `ac-live-frame-preserves-border-pixels`. The independent mock rejected
  clipped, shifted, recolored and sprite-erased lines. All 76 focused
  tests pass with zero failed or skipped. The full
  `staged-cycle-workloads-linux-r5/summary.json` rerun matches all six
  exit codes and every one of the 104,448 screenshot pixels per PAL
  variant. This closes the measured image differences on this candidate.
  The subsequent CIA and snapshot staging build reproduced all six
  exit codes and both exact images in
  `staged-cycle-workloads-linux-r6/summary.json`.
- After fixing the stopped Timer B reload, the Linux READY diagnostic
  again matches all 200,000 typed half-cycle records with the captured
  SID latch and decay staged. This evidence is
  `ready-staged-device-100k-r5.json`. The production VSF restore gate
  remains open.
- The Timer A candidate also preserves the 200,000 matching typed
  half-cycle records in the READY diagnostic
  `ready-staged-device-100k-r6.json`. The completed-line renderer
  candidate preserves the same comparison in
  `ready-staged-device-100k-r7.json`, as does the CIA Port B candidate
  in `ready-staged-device-100k-r8.json`.
- The shared CIA timer candidate matches all 200,000 READY diagnostic
  half-cycle records in `ready-staged-device-100k-r9.json`. The
  independent cascade alarm retains that match in
  `ready-staged-device-100k-r10.json`. The replay
  starts from manually staged state, so the production native VSF
  entry point still needs its own continuation evidence.
- The CPU-prefix diagnostic manually staged the verified READY physical
  RAM, port latches and CPU registers. The staged board produced the
  same read direction, addresses and data as native for clocks
  109,163,947 through 109,163,950. This covered the first opcode, its
  operand, the fall-through dummy read's address and byte, and the
  target opcode. See `ready-staged-cpu-prefix-r1.json`. The production
  VSF state transfer and full restored-window comparison remain open.

## Review and release boundary

Use mock fixtures and deliberate wrong outcomes before introducing each implementation group. Reuse the same assertions with the actual managed and native providers. For each run retain the executable, native pin, ROM hashes, model, seed, input and start-boundary metadata, raw trace hashes, test commands and TRX. Keep current accepted behavior available during candidate work. Phase E acceptance requires the original full gates and independent verdict. Baseline and mock-first testing proceed in the existing Phase E sequence.

Recovered chronological evidence, 2026-11-28:

- `TEST-CPU-001/ac-r9-wait-and-hold-reference`. At 05:31:01 on November 28, the retained run passed all 24 chain mocks and eight contention mocks. Four bound contention cases failed in the same run. The 05:34:54 production binding passed all 118 selected cases, including the same eight contention mocks and eight real bindings. This establishes the observed regression and repair sequence. The first result is mixed evidence, and a standalone pre-edit mock gate and its source fingerprint remain unverified. [Mixed R9 TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/r9-chain-contention-r16/ViceSharp.TestHarness.native-batch.trx) [R9 binding TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/r9-chain-contention-r17/ViceSharp.TestHarness.native-batch.trx)
- `FR-MOS6510-PORT-001/ac-06`. On November 26, all six mock charge/discharge cases appear as passed at 15:13:13. The 15:15:47 run passed the same six mocks and six board bindings for the two PAL models and SX-64. The separate source-clock negative control ran at 15:31:36. `FR-CIA-007/ac-01` and `ac-02` have two standalone first-IRQ mocks at 16:06:52, followed by the 270-case binding at 16:10:24. The basic native CIA serial cohort has two standalone mocks at 22:56:15 and six real bindings at 23:07:31. These are case and timing receipts. They leave the complete pre-edit source inventory open. [Port mock](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/vice-startup-and-port-mock/ViceSharp.TestHarness.trx) [Port binding](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/vice-startup-and-port-real/ViceSharp.TestHarness.trx) [CIA IRQ mock](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/vice-c64-cia-cold-irq-mock/ViceSharp.TestHarness.trx) [CIA IRQ binding](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/vice-c64-cia-cold-irq-bound/ViceSharp.TestHarness.trx) [Serial mock](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/native-cia-serial-mocks-r1/ViceSharp.TestHarness.trx) [Serial binding](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/native-cia-serial-and-tape-bound-r2/ViceSharp.TestHarness.native-snapshot-cia-serial.trx)
- The shared direct MOS6502 JSR mock rejected the wrong high operand, stack write order and wrap on November 27 at 15:25:43. The same mock and the real operand/stack bus-order case both passed in the 15:27:31 grouped run. Those runs recover the direct-JSR case. They do not establish the pre-edit source inventory for the complete MOS6510 JSR, JAM and BNE cohort. [Direct JSR mock TRX](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/c64-direct-jsr-mock-r2/ViceSharp.TestHarness.trx) [Direct JSR grouped TRX](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/c64-direct-jsr-bound-r1/ViceSharp.TestHarness.trx)
- For `FR-VIC-010/ac-reset-phi2-bus-latch`, three PHI2 reset mock outcomes passed in the November 28 11:28:56 run. Six real cases in that run failed. The 11:30:43 run passed all 28 cases, and the later native binding covered 16 reset and READY cases. The first run is a retained mixed diagnostic. A separate green pre-edit mock gate with an authenticated source identity remains unproven. [Original mixed TRX](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/phase-e-review-r1-vic-phi2-red/ViceSharp.TestHarness.trx) [Rebound TRX](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/phase-e-review-r1-vic-phi2-bound/ViceSharp.TestHarness.trx) [Pinned native binding](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-review-r1-vic-phi2-native-attempt-3/ViceSharp.TestHarness.native-batch.trx)

The effective Meziantou probe initially reached seven projects and found 332 distinct errors. Twelve were on newly authored snapshot contract types. Giving each affected type its own source file and explicitly declaring the existing three-byte sequential record layout removed those twelve diagnostics. The same probe then reported 320 errors outside the changed lines and stopped before compiling dependent projects. The grouped envelope, native factory and restore transaction tests passed 28/28. [Analyzer rerun](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-meziantou-nuke-diagnostic-r3/measured.json) [Diagnostic line attribution](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-meziantou-nuke-diagnostic-r3/attribution.json) [Grouped contract test receipt](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-snapshot-contract-group-r2/verified.json)

The exact Git base `34a630e1693b5fe3b3c79b689098d4bf77c9fa92` allows a stronger comparison than diff-line attribution. With the same Nuke and analyzer binaries it reported 319 distinct errors in the same seven projects. The candidate emitted an extra filename error for `CpuWriteEffect` and lengthened the existing fixture generation method diagnostic. Separating the bus result type and factoring the fixture run and classification brought the candidate to 318 errors, all matched to the base by relative project, source file, rule, message and source text. The analyzer gate remains red and dependent projects were not reached. The affected REU lifecycle group passed 672/672 and the final fixture group passed 21/21, with zero failed or skipped. [Base measurement](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-meziantou-base-r2/base.json) [Exact final comparison](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-meziantou-candidate-versus-base-r3.json) [REU TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-analyzer-repair-regressions-r1/ViceSharp.TestHarness.trx) [Final fixture TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-analyzer-repair-regressions-r2/native-snapshot-contract/ViceSharp.VsfCompatibility.Tests.trx)

## After Phase E acceptance

Payton directed a DRY audit and remediation after Phase E is complete and accepted. Perform that audit and address the verified duplication before starting the next phase.
