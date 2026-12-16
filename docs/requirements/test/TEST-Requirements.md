# TEST-Requirements: ViceSharp Test Requirements

## Document Information

| Field | Value |
|-------|-------|
| Project | ViceSharp |
| Version | 0.1.0-draft |
| Last Updated | 2026-06-12 |
| Status | Draft |

## Purpose

These test requirements define the verification conditions used to validate Functional Requirements ported from classic VICE documentation and Technical Requirements derived from the Vice-Sharp architecture.

See [MOS 6510 opcode unit-test requirements](TEST-MOS6510-Opcodes.md)
for the source-derived opcode cases.

---

## TEST-CPU-001: CPU Execution Reference Tests

**ID:** TEST-CPU-001

For `TR-LIB-001/ac-step-after-vic-dma-hold`, `C64StagedRuntimeEntryTests` checks that a standalone or coordinated C64 with a held opcode fetch completes exactly one granted instruction without fetching its successor.
**Title:** CPU Execution Reference Tests
**Priority:** P1 -- Important

### Condition

CPU instruction, timing, interrupt, and port behavior is verified with unit tests and VICE/Lorenz-style reference comparisons.

### Acceptance Criteria

- **ac-11 (C64 NMI/RTI round trip; FR-MOS6510-INTERRUPT-001):** At VICE cc67418cba58e71d8e70fd353e9de47199ad2075, x64sc uses mainc64cpu.c with 6510dtvcore.c DO_INTERRUPT and RTI. With an uncontended NMI serviced at PC $0400 and S $FF, RAM visible at the vectors (HIRAM low), vector bytes at $FFFA/$FFFB equal to $00/$08, and only RTI ($40) at $0800, the instruction boundary at the NMI handler has PC $0800 and S $FC. At the next instruction boundary after that RTI, PC is $0400 and S is $FF. Exercise the same assertion against independent expected checkpoints and reject correct-PC/wrong-stack and correct-stack/wrong-PC checkpoints at both boundaries.
- **ac-12 (C64 IRQ timing after immediate LDA, FR-MOS6510-INTERRUPT-001):** At pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, C64 PAL with seed 1, I clear after CLI, S=$FF, no VIC-II or CIA2 interrupt, and RAM vectors pointing to $9000, execute LDA #$20 at $803B followed by NOP at $803D. Use the identical program and differentiate the CIA1 Timer A one-shot latches 3 and 1. With latch 3, observe the first IRQ bit on the operand read $803C=$20 at clock 82 (half-cycle 151). Clock 83 reads the NOP opcode $803D=$EA as a real fetch, clock 84 reads $803E, and clocks 85 and 86 perform IRQ dummy reads at $803E. The first stack write is $01FF=$80 at clock 87, followed by $01FE=$3E and $01FD=$20 at clocks 88 and 89. The handler writes $20 to $C000 at clock 95, proving the interrupted accumulator value. With latch 1, observe the first IRQ bit at clock 80, dummy reads at $803D on clocks 83 and 84, stack writes $01FF=$80, $01FE=$3D, and $01FD=$20 on clocks 85 through 87, and the $C000=$20 witness at clock 93. Verify access kind, address, data and clock. Prove the same assertions against independent correct fixtures and reject swapped timing, a premature stack write, a wrong fetch kind and a wrong accumulator witness. Retain the native and managed execution evidence under FR-MOS6510-INTERRUPT-001, TR-CYCLE-001 and this criterion.

- **`ac-r9-wait-and-hold-reference`**. `C64R9ChainTimingTests` binds the four IRQ wait-loop and four taken BNE windows to the two PAL C64 profiles through their shared clock, actual VIC-II, CIA and physical CPU bus. Retain the original monitor writes and archive hashes. Compare each CPU access kind, address, byte and closing gate, independently compare PC, and compare the IRQ counts and pending flags or the captured BA, AEC and stolen flags at their measured gates. First accept the independent positive fixtures and reject wrong timing, data, missing or extra accesses, wrong PC and swapped or changed interrupt or bus ownership state. Bind the same assertions to the real boards.

### Traceability

- **Related FR Area(s):** FR-CPU
- **Floating CPU port pins:** `FrCpu004AcceptanceTests.OutputToInput_Bits6And7HoldThenDischarge` replays the seed-1 input deadlines in clock order on both PAL C64s for `FR-MOS6510-PORT-001/ac-floating-input-sequential-discharge`. `C64VicePortChargeTests` applies the same stock read assertions to the mock controls and mapped boards.

---

## TEST-MEM-001: Memory and Banking Tests

**ID:** TEST-MEM-001
**Title:** Memory and Banking Tests
**Priority:** P1 -- Important

### Condition

Address decoding, RAM-under-ROM, Ultimax, VIC bank selection, color RAM, and stack/zero-page behavior are verified with unit and integration tests.

### Traceability

- **Related FR Area(s):** FR-MEM

---

## TEST-VIC-001: VIC-II Video Reference Tests

**ID:** TEST-VIC-001
**Title:** VIC-II Video Reference Tests
**Priority:** P1 -- Important

### Condition

Raster timing, display modes, sprites, collisions, badlines, borders, FLI/AFLI, banking, and DMA timing are verified with deterministic frame or trace comparisons. The gate includes closed-border sprite masking, open-border sprite visibility, sprite priority over background/foreground pixels, per-model sprite DMA access timing, and VIC-II matrix/idle fetch behavior including prefetch `$ff` fill and ECM idle graphics addresses.

- **`ac-reset-phi1-seeded-ram`**. Under FR-VIC-010/ac-reset-phi1-seeded-ram, check the seed-1 closing PHI1 value at raster 0:10 on both PAL VIC-II variants for cold, warm, and power-cycle states, directly and after snapshot restore. An otherwise matching mock that changes the byte from $00 to $02 must fail.
- **`ac-reset-phi2-bus-latch`**. Compare `LastBusPhi2` at raster 0:6 through 0:10 for the retained MOS6569R3 and MOS8565 cold, warm, and power-cycle captures, directly and after snapshot restore. Reject a wrong reset or first-closing-cycle value in a mock. Check that the chip's reset preserves a register-written latch value until the next PHI2 closes.
- **`ac-pal-matrix-cursor-retains-exhausted-column`**. Under FR-VIC-002/ac-pal-matrix-cursor-retains-exhausted-column, observe VMLI and VC from the last active text fetch through the next VC update on MOS6569 and MOS8565. Reject a mock that wraps VMLI on the fetch or at the line boundary, leaves VMLI at 40 after the VC update, or reloads VC on the wrong clock.
- **`ac-ecm-background-color-lookup`**. Under FR-VIC-002/ac-ecm-background-color-lookup, bind the same source-derived register codes, palette stages and eight output pixels to the independent mock and the real MOS6569 and MOS8565 pipelines. Exercise all four background selectors. The mock rejects direct live palette lookup, a wrong register, a premature or missed lookup update and an incorrect PAL first pixel.

### Traceability

- **Related FR Area(s):** FR-VIC
- **Canonical FR IDs:** FR-VIC-001, FR-VIC-002, FR-VIC-003, FR-VIC-004, FR-VIC-005, FR-VIC-006, FR-VIC-007, FR-VIC-008, FR-VIC-009, FR-VIC-010
- **Reset PHI1 binding:** `C64VicIiFirstGateTests.Mocks_reject_a_departing_fetch_on_reset` and `C64VicIiFirstGateTests.Board_executes_the_native_first_fetch_after_reset`.
- **Reset PHI2 binding:** `C64VicIiFirstGateTests` covers the same reset and restore cases plus the chip-level latch retention check.
- **Exhausted matrix cursor binding:** `VicIIMatrixIdleFetchTests` checks the full transition window through source-derived mocks and both PAL chip models.

---

## TEST-SID-001: SID Audio Behavior Tests

**ID:** TEST-SID-001
**Title:** SID Audio Behavior Tests
**Priority:** P1 -- Important

### Condition

Oscillator, waveform, filter, ADSR, modulation, sync, noise, digi, external input, and multi-SID behavior are verified with deterministic audio/register tests.

- **`ac-combined-saw-pulse-writeback`**. Use the same committed-phase and next-pulse assertions for scripted reSID controls and the clocked chip. Reject a stale `$FFF` latch after a MOS6581 combined waveform clears bit 23, failure to clear MOS6581 bit 23, and clearing MOS8580 bit 23. Bind both MOS6581 combinations and the MOS8580 combined and MOS6581 pure saw controls. Covers `FR-SID-003/ac-combined-saw-pulse-writeback` and `FR-SID-002/ac-03` through `SidCombinedPulseWritebackTests`.

For Linux host output, fake-device regressions verify platform selection, opt-out/headless silence, ordered PCM conversion, master volume/mute, bounded queues, pause/resume/stop/disposal, and missing or failed devices. Device loss must stop audio-driven pacing without changing SID synthesis. Unit tests do not open a real Linux audio device; installed-device smoke evidence is retained separately.

- **`ac-linux-dummy-pacing`**. Pinned VICE's dummy driver is available, discards live writes, and supplies no playback timing. With the Linux test sink active, pacing at 50% and 150% uses the host clock. A timing-capable sink retains playback back-pressure and receives the corresponding 44.1 kHz cadence. Pace measurements pair wall timestamps and emulated cycle counts at both boundaries.

### Traceability

- **Related FR Area(s):** FR-SID
- **Linux output mappings:** FR-SID-013, TR-PLAT-001; `LinuxSdlAudioBackendTests` and `ViceGateSoundRegulatorTests`.
- **Pacing evidence:** `LinuxSdlAudioBackendTests.QueueDepthAndCapacity_FollowTheDeviceDrain`, `ViceGateSoundRegulatorTests`, `SidLiveSamplingTests.Warp_ChangesCadenceNotSynthesis`, and `WarpAudioDiscardTests.AppPipeline_LiveAudio_Paces_To_Limiter_Rate`. [Phase D exit receipt](../../receipts/native-vice/20261021T075500-phase-d-exit-linux/README.md#2026-11-23-exit-rerun-after-sdl-dummy-timing-fix)

---

## TEST-SID-002: VICE-Compatible SID Pacing Runtime Validation

**ID:** TEST-SID-002
**Title:** VICE-Compatible SID Pacing Runtime Validation
**Priority:** P0 -- Critical

### Condition

SID waveform centering, PCM equivalency, and Pieces of Light runtime capture validation prove that live audio back-pressure paces the emulator like VICE before and after runtime segment transitions.

### Traceability

- **Related FR Area(s):** FR-SID
- **Canonical FR IDs:** FR-SID-014
- **Canonical TR IDs:** TR-SID-EDGE-004
- **Evidence:** `SidPcmEquivalencyTests`, `SidDeterminismTests`, `SidFilter6581DivergentParityTests`, `SidFilter8580DivergentParityTests`, `validation-output/runtime/sid-goal-20260626-2351/vicesharp-pieces-release-space-final.mp4` (the legacy Chamberlin-SVF suites `SidFilter6581Tests`/`Sid6581NonLinearCutoffTests`/`Sid8580FilterTests` were retired with the Chamberlin stack, PLAN-SIDCHAMBERLIN-001; `SidCombinedWaveformTests` retired in commit 3cfcdf7)

---

## TEST-CIA-001: CIA and Keyboard Matrix Tests

**ID:** TEST-CIA-001
**Title:** CIA and Keyboard Matrix Tests
**Priority:** P1 -- Important

### Condition

CIA timers, TOD, keyboard matrix, joystick interaction, serial shift register, IRQ, and NMI behavior are verified with unit and integration tests.

`Cia1JoystickScanTests` verifies the shared keyboard and joystick lines under `FR-CIA-004/ac-cia1-joystick-grounds-opposite-matrix-port`. It checks propagation in both directions and the released-input controls.

- **`ac-c64-cia-idle-ack-after-vicii-steal`**. Under FR-CIA-007/ac-c64-cia-idle-ack-after-vicii-steal, the MOS6569 READY trace at clocks 2,177,506 through 2,177,524 retains CIA1 ICR $80 during the held read. The first resumed clock sees ICR $00 with the IRQ line released and the next idle deadline at 2,182,506. Compare the native pipeline timestamp and next idle deadline. Reject early clear, missed clear, wrong scheduling base and false IRQ in the same comparator.
- **`ac-c64-tod-alarm-source-slot`**. Under FR-CIA-002/ac-c64-tod-alarm-source-slot, the pinned MOS6569 READY capture retains CIA1 ICR $80 and TOD deadline 2,226,664 at closing gate 2,226,664. Closing gate 2,226,665 observes ICR $00, the next deadline 2,246,368, and the corresponding mains phase and PCG state. The IRQ line stays released. Reject an earlier callback, a missed callback, a misbased next deadline and an extra random draw.

### Traceability

- **Related FR Area(s):** FR-CIA
- **Idle acknowledgement binding:** `C64NativeReadyStateGateTests` verifies the pinned held-read window.

---

## TEST-VIA-001: VIA Integration Tests

**ID:** TEST-VIA-001
**Title:** VIA Integration Tests
**Priority:** P1 -- Important

### Condition

VIA timer, shift register, port handshake, VIC-20, and drive integration behavior are verified with unit and machine integration tests.

### Traceability

- **Related FR Area(s):** FR-VIA

---

## TEST-DRV-001: Drive and IEC Tests

**ID:** TEST-DRV-001
**Title:** Drive and IEC Tests
**Priority:** P1 -- Important

### Condition

Drive CPU/timing, image formats, GCR, IEC bus protocol, fast loader, and host media attachment behavior are verified with smoke, protocol, and reference tests.

### Traceability

- **Related FR Area(s):** FR-DRV

---

## TEST-TAP-001: Tape and Datasette Tests

**ID:** TEST-TAP-001
**Title:** Tape and Datasette Tests
**Priority:** P1 -- Important

### Condition

Datasette motor, TAP parsing, pulse timing, write behavior, and turbo loader compatibility are verified with unit and timing tests.

### Traceability

- **Related FR Area(s):** FR-TAP
- **TAP v1 live pulse cursor.** `TapImageTests.Mock_live_v1_extension_and_cursor` and `Live_v1_extension_and_cursor` check `FR-TAP-002/ac-v1-live-extension-cursor` with complete, all-zero and truncated extensions.

---

## TEST-CRT-001: Cartridge Mapping Tests

**ID:** TEST-CRT-001
**Title:** Cartridge Mapping Tests
**Priority:** P1 -- Important

### Condition

Standard, Ocean, EasyFlash, Action Replay, Retro Replay, and Final Cartridge mapping behavior is verified with cartridge image and banking tests.

### Traceability

- **Related FR Area(s):** FR-CRT

---

## TEST-INPUT-001: Input and VKM Tests

**ID:** TEST-INPUT-001
**Title:** Input and VKM Tests
**Priority:** P1 -- Important

### Condition

Keyboard, joystick, mouse, lightpen, paddle, and VICE VKM behavior is verified with parser, matrix, protocol, and machine integration tests.

Desktop packaging verification checks every vendored C64 `.vkm` file in the installable archive against its source content. `BundledKeyboardMapTests` verifies host discovery of the packaged alternate layouts without an external VICE installation and preserves configured data-root priority (FR-INP-006, TR-INPUT-VKM-001).

### Traceability

- **Related FR Area(s):** FR-INP

---

## TEST-MED-001: Media Capture Tests

**ID:** TEST-MED-001
**Title:** Media Capture Tests
**Priority:** P1 -- Important

### Condition

Screenshot, video, audio, synchronized capture, and format selection behavior are verified through capture metadata and round-trip output tests.

- **`ac-wav-finalization-byte-count`**. Stopping a WAV capture after a settings restart drains queued PCM and returns the final byte count recorded in the RIFF data chunk. Exercise a blocked PCM writer so an early count of zero is rejected even when the final header contains the full sample count. Reject a stale header independently of the returned count.

### Traceability

- **Related FR Area(s):** FR-MED
- **WAV finalization:** `FR-MED-003` ac-1 and ac-6, `TR-SETTINGS-TXN-001` ac-02, `SettingsRestartLifecycleTests.Restart_PreservesFactoryAudioTapAndWarpPolicy`.

---

## TEST-MON-001: Monitor Tests

**ID:** TEST-MON-001
**Title:** Monitor Tests
**Priority:** P1 -- Important

### Condition

Disassembly, memory display, breakpoints, register operations, bank selection, watch expressions, and monitor RPC behavior are verified through monitor engine tests.

### Traceability

- **Related FR Area(s):** FR-MON

---

## TEST-SNP-001: Snapshot and Replay Tests

**ID:** TEST-SNP-001
**Title:** Snapshot and Replay Tests
**Priority:** P1 -- Important

### Condition

Save/load, deterministic replay, and state diff behavior are verified through round-trip and byte/trace comparison tests.

### Traceability

- **Related FR Area(s):** FR-SNP

---

## TEST-SNP-002: Native VICE Snapshot Compatibility Gates

**ID:** TEST-SNP-002
**Title:** Native VICE Snapshot Compatibility Gates
**Priority:** P0 -- Critical
**Status:** In progress

### Condition

Native VICE `.vsf` is proven as the canonical ViceSharp snapshot format against the pinned x64sc and xvic implementations. The gate exercises every default public and desktop snapshot entry point plus the production managed-state bridge and host path, while the native shim invokes the pinned VICE implementation to read and write version-specific VSF modules and serves as the independent behavioral oracle.

### Acceptance Criteria

- **`ac-stock-c64-vsf-retains-destination-power-context`**. Under TR-DET-001/ac-stock-c64-vsf-retains-destination-power-context, load the same pinned native fixture into a seeded PAL destination. The public load retains its PCG state and both mains-phase accumulators and restores the native absolute TOD deadlines. Reject a mock that imports any transient loader PCG or mains phase, preserves a destination deadline, or rebases a loaded deadline against the wrong clock.

1. Load mandatory x64sc and xvic `.vsf` fixtures through the managed production path and compare every supported module field with the native VICE oracle.
2. Save C64 and VIC-20 state from ViceSharp as `.vsf`, load the files in x64sc and xvic, and prove matching represented state.
3. Run both VICE-to-ViceSharp-to-VICE and ViceSharp-to-VICE-to-ViceSharp round trips and prove all supported module fields survive.
4. From each restored C64 and VIC-20 checkpoint, run at least 100,000 cycles in lockstep and fail at the first CPU, bus, video, timer, interrupt, or mapped-memory divergence.
5. Accept both pinned-reader-compatible 58-byte current and 37-byte legacy VICE headers; walk 22-byte module headers with little-endian inclusive total lengths to exact EOF; and reject wrong-machine identity, unsupported container or mandatory-module version, manifest-invalid, missing, or duplicate mandatory modules, truncated framing, invalid/overflowing lengths, trailing bytes, and byte corruption that violates structural invariants or makes native VICE read fail, without partial visible mutation. Do not claim arbitrary payload bit-flip detection because VSF has no general payload checksum.
6. Verify the required observer executables built from the pinned stock VICE revision and, for tests of the production snapshot bridge, the matching in-process snapshot runtime libraries linked from that revision. Verify the unchanged pinned source materialization, the exact fixture ROM-hash allowlist, and the fixture and state-transfer manifests. Missing, mismatched, or stale required inputs fail the cumulative native snapshot gate, with zero skipped applicable tests.
7. Verify `CaptureSnapshot`, Avalonia `.vsf` file save/load, quick save/load, and ten named slots emit and consume native VICE `.vsf` by default; an unsupported host returns unavailable without fallback. The generated protobuf `ImportLegacySnapshot` operation alone accepts the two existing proprietary snapshot formats, normal `RestoreSnapshotAsync` rejects them with a migration error, and no capture path emits them. UWP/Xbox implementation is not changed or claimed complete.
8. Inspect the local win-x64 publish output and MSI for both pinned VICE snapshot runtime libraries, the recursively verified loose PE dependency closure staged after publish and before WiX, VICE license and source-offer files, and no bundled ROMs. Install that MSI and pass the default C64 and VIC-20 native-VSF capture and restore smoke tests in the installed app.
9. `ac-native-c64-host-interrupt-resume`. Exercise the RESET, TRAP, MONITOR and DMA READY variants for the MOS6569 and MOS8565 PAL C64 through the public snapshot service. At each of the first four closing clocks, compare all physical CPU accesses to pinned x64sc in order, including direction, dummy status, address and byte, and compare the live pending mask. Check all three reset reads at gate 7 and exactly one transfer at every other gate in these windows. The same assertion rejects a wrong clock, each individual pending-mask bit error, a wrong direction, address or byte, a missing gate, and missing, extra or reordered transfers.
10. `ac-c64-ready-raw-continuation`. On each PAL C64, load the stock READY file through the public snapshot service while the receiving CPU has a pending read-modify-write. Require a clean opcode fetch at the saved MAINCPU PC before the first resumed gate. In the failed-apply controls, roll back CPU, RAM and clocks on both sides of the original dummy write. Check the restored CPU execution phase, unchanged session generation and exact remaining physical writes. At every closing READY gate, compare the processor-port readback and both CIAs' IFR delay, remaining serial half-edges, full shifter and SDR delay with pinned x64sc. Derive each Timer A and Timer B alarm from the managed arming flag, pipeline stage and counter and compare it to the native alarm, including scheduled, disarmed and closing-underflow states. Sample without a guest read or clock advance. The mocks reject stale opcode, interrupt and stack state, incorrect rollback writes, independent changes to all nine raw fields, and wrong timer arming, countdown or reload state. Bind non-default serial, acknowledged IRQ and charged processor-port checkpoints separately. Exercises TR-LOCKSTEP-VSF-001/ac-03, ac-c64-native-public-ready-restore, ac-c64-native-cia-serial, ac-c64-native-cia-interrupt-pipeline and ac-c64-native-port-charge.

11. `ac-c64-native-saved-jam`. For each PAL VIC-II model, compare the normal READY input and its derived MAINCPU 1.4 saved-jam witness through the public restore path. Verify the input hashes, the latch immediately after load, and the first 16 closing gates against pinned x64sc, including the exact bus transfer list, processor port, RAM under the port, and registers. The third closing gate writes `$0000=$00` on MOS6569 and `$0000=$C2` on MOS8565 in the validated saved-jam witnesses. Check four additional closing gates for each saved-JAM plus RESET or IRQ/NMI input. RESET reads `$FFFC`, `$FFFD`, `$FCE2` in order before clock 7 closes and clears the latch. IRQ/NMI remains `$03` for three clocks through the first resumed STA and clears before the next opcode fetch, with JAM still set and no interrupt service. Mock controls reject latch, operand, clock, mask and transfer errors. Match the receiving opcode context in the native and managed bindings.
12. `ac-native-snapshot-log-channel`. Run the pinned Linux x64sc and xvic native acquire, read, write and reacquire cases with separate standard output and error pipes. The complete host records stay on standard output and the VICE T64 message stays on standard error. Mock controls reject a stray native line, native text joined to a host record, a partial closing record, and loss of the diagnostic. Exercises TR-LOCKSTEP-VSF-001/ac-native-snapshot-log-channel.
13. `ac-native-c64-managed-restore-order`. Bind the managed C64 snapshot apply to the independently enumerated reader sequence in pinned c64/c64-snapshot.c. Require every stage in order for both PAL VIC-II models, including CIA2 before drive state, VIC-II and GLUE. Verify the CPU clock and registers at MAINCPU, the restored CIA, SID, file-drive and VIC-II values at their stage boundaries, and the final restored state. The scripted observation rejects omissions, duplicates and swaps. Exercises TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order.

### Traceability

- **Related Functional Requirement:** FR-SNP-005
- **Related Technical Requirement:** TR-LOCKSTEP-VSF-001
- **Native diagnostic channel:** `NativeSnapshotRuntimeContractTests` verifies the two native libraries' acquire, read, write and reacquire sequence and separate host and diagnostic streams under `ac-native-snapshot-log-channel`.
- **C64 apply order:** `C64NativeSnapshotApplicationOrderTests` compares the mock and real apply order and the state at six stage boundaries, using both PAL boards under `ac-native-c64-managed-restore-order`.
- **Host interrupt resume:** `C64NativeHostInterruptResumeTests` exercises `TR-LOCKSTEP-VSF-001/ac-native-c64-host-interrupt-resume`.
- **Saved JAM resume:** `C64NativeReadyStateGateTests.PalPublicReadyRestoreMatchesSavedJamContinuation` binds the four pinned 16-gate PAL inputs under `TR-LOCKSTEP-VSF-001/ac-c64-native-saved-jam`. `Mock_saved_jam_rejects_changed_closing_gate` verifies the same state and transfer assertions against scripted observations. `PalPublicReadyRestoreMatchesSavedJamInterruptGuard` and `Mock_saved_jam_guard_rejects_wrong_reset_and_interrupt_gates` cover the RESET and IRQ/NMI inputs with JAM set on both PAL models.
- **READY raw continuation.** `C64NativeReadyStateGateTests` binds the per-clock fields. `C64NativeCiaSerialSnapshotTests`, `C64NativeCiaInterruptSnapshotTests`, and `C64ViceSnapshotStateBridgeTests` exercise the non-default checkpoints.
- **READY SID coverage:** AC 1 verifies the restored SID latch and remaining decay count. AC 4 verifies the first `$D402` dummy read returns `$99` at CPU source clock 109,166,178. The managed chip-state assertions in `C64ReadySidBusStateTests` exercise the saved count, expiry, and read side effects separately.
- **C64 saved opcode admission:** `C64NativeSavedOpcodeTests` binds the paused MAINCPU and CIA exports to both PAL staged boards under `TR-LOCKSTEP-VSF-001/ac-c64-native-saved-opcode-irq`. It verifies the first bus access for same-page branch timing, CLI, PLP, SEI and BRK. `Native_public_restore_resumes_the_stock_armed_CLI` reuses the same resume assertions with the two hash-pinned stock CLI snapshots. It verifies the original IRQ stamp and delay, the CPU stack frame, and the handler's memory effects after public restore.
- **C64 VIC-II raster IRQ restore:** `C64NativeVicRasterIrqTests` applies the armed and acknowledged stock files through the public service for both PAL VIC-II variants under `TR-LOCKSTEP-VSF-001/ac-c64-native-vic-raster-irq`. It checks the VIC compare and IRQ line, the preserved CPU IRQ stamp, the first bus read, the frame and the guest acknowledgment.
- **C64 CIA1 input restore** verifies the stock keyboard matrix and joystick state through the public restore service on both PAL profiles. `C64NativeInputSnapshotTests` checks four held and released input combinations under `TR-LOCKSTEP-VSF-001/ac-c64-native-cia1-input-restore`, including the guest's CIA1 reads and replacement of prior managed inputs.
- **C64 GLUE and VIC bank restore** uses `C64NativeGlueSnapshotTests` under `TR-LOCKSTEP-VSF-001/ac-c64-native-glue-bank-alarm`. The controlled cases distinguish the effective bank, original deadline and bank selected by a PRA or DDRA write.
- **True 1541 IRQ coverage:** `C64NativeDriveViaInstallTests.Native_drive_pushes_the_irq_frame_at_the_stock_source_clocks` verifies the paused VIA2 fixture's stack write clocks and mapped status-push latch under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-entry`.
- **True 1541 vector coverage:** `C64NativeDriveViaInstallTests.Native_drive_reads_the_irq_vector_and_first_handler_at_the_stock_source_clocks` verifies the two adjacent mapped vector reads and first handler fetch under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-vector`.
- **True 1541 saved IRQ coverage:** `C64NativeDriveViaInstallTests.Native_drive_admits_the_already_pending_irq_at_the_restored_boundary` verifies that the saved physical VIA2 interrupt retains its assertion stamp and the first eligible CPU boundary under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-pending-irq`.
- **Coordinated 1541 IEC coverage:** `C64NativeDriveViaInstallTests.Native_coordinated_apply_restores_saved_drive_iec_pulls_without_edges` exercises host and unit-8 clock and IEC state through the registered bridge under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-iec-restore`.
- **Paused 1541 mechanism export:** `C64NativeDriveMechanismSnapshotTests.Native_lease_exports_the_paused_drive_mechanism_without_advancing` compares the installed unit-8 mechanism and both clocks to the pinned no-media fixture, including disabled-unit isolation, under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-mechanism-export`.
- **Paused 1541 mechanism install:** `C64NativeDriveMechanismInstallTests.Native_install_preserves_empty_mechanism_and_first_port_reads` exercises the registered restore and the first mapped VIA2 Port A and Port B reads under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-mechanism-install`.
- **Paused 1541 live rotation export:** `C64NativeDriveRotationSnapshotTests.Native_lease_exports_live_rotation_separately_from_saved_anchors` distinguishes live state after native load from the original snapshot anchors under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-live-rotation-export`.
- **Restored 1541 rotation before a VIA2 PCR write:** `C64NativeDriveRotationResumeTests.Native_install_resumes_rotation_before_the_first_pcr_write` applies the first stock control write at its mapped source clock under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-first-pcr-rotation`.
- **Restored 1541 rotation through the first VIA2 Port B read:** `C64NativeDriveRotationResumeTests.Native_install_continues_rotation_through_first_port_b_read` verifies complex read-mode phase and the independent byte-ready level and edge under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-first-port-b-rotation`.
- **First firmware-generated 1541 mechanism accesses:** `C64NativeDriveRotationResumeTests.Native_restore_matches_first_firmware_generated_via2_accesses` verifies the resumed C64C and drive produce the stock sequence under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-guest-via2-resume`.
- **Public 1541 guest VIA2 sequence:** `C64NativeDriveRotationResumeTests.Native_public_restore_replays_the_stock_guest_via2_trace` compares clocks, bus bytes, head and byte-ready state in receipt order. For a mounted restore it also checks every track digest before running guest code under `TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-gcr`.
- **Restored 1541 taken branch:** `C64NativeDriveRotationResumeTests.Native_restore_clocks_the_taken_firmware_branch_dummy_read` checks the ordered mapped read, latch, and target fetch under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-taken-branch-resume`.
- **Restored 1541 absolute VIA2 accesses:** `C64NativeDriveRotationResumeTests.Native_restore_clocks_first_absolute_via2_accesses` checks both instructions' ordered fetch and bus clocks, the store at a paused boundary, and the loaded byte and flags under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-absolute-pcr-store` and `ac-c64-native-c1541-absolute-port-b-read`.
- **Restored 1541 byte-ready edge:** `C64NativeDriveRotationResumeTests.Native_restore_matches_CA2_consumption_of_the_pending_byte_ready_edge` checks the second mapped PCR write and overflow flag under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-ca2-consumes-byte-ready-edge`.
- **Public C64 READY restore:** `C64NativeSnapshotRuntimeBindingTests.Native_public_restore_resumes_the_pinned_ready_fixture` invokes the snapshot service and checks the saved clock, committed generation, and full pinned half-cycle trace under `TR-LOCKSTEP-VSF-001/ac-c64-native-public-ready-restore`.
- **Public C64 TAP projection:** `C64NativeTapeProjectionTests` uses the pinned TAP and READY files to check replacement, rejection, no-tape restore, and eject through the public services under `TR-LOCKSTEP-VSF-001/ac-c64-native-tape-session-projection`.
- **C64 cassette device selection:** `C64NativeTapePortTests` checks the None and empty Datasette selectors on both PAL boards, including the port read, motor transition and rollback specified by `TR-LOCKSTEP-VSF-001/ac-c64-native-tape-port-selection`.
- **C64 CIA timer outputs:** `C64NativeCiaPortBSnapshotTests` compares both CIA output modes, an active saved pulse, all mapped reads, and rollback on both PAL boards under `TR-LOCKSTEP-VSF-001/ac-c64-native-cia-portb-output`.
- **C64 VIC-II collisions.** `C64NativeVicCollisionSnapshotTests` checks both live collision masks, the separate register readbacks, armed clears, and the timed guest reads before and after rollback on both PAL boards under `TR-LOCKSTEP-VSF-001/ac-c64-native-vic-collision-latches`.
- **C64 VIC-II sprite continuations.** `C64NativeVicSpriteSnapshotTests` checks all eight sprite DMA and draw records at 56 stock boundaries, including active shifts and a raster wrap on both PAL boards under `TR-LOCKSTEP-VSF-001/ac-c64-native-vic-sprite-continuation`.
- **C64 VIC-II light pen.** `C64NativeVicLightPenSnapshotTests` checks the saved input level, coordinates, pending beam clock, IRQ acknowledgment and rollback on both PAL boards under `TR-LOCKSTEP-VSF-001/ac-c64-native-vic-light-pen`.
- **C64 VIC-II draw continuation.** `C64NativeVicDrawSnapshotTests` compares the border latches, graphics pipeline, raw draw buffer, queued palette writes, and frame-start light pen at 64 stock boundaries on both PAL boards under `TR-LOCKSTEP-VSF-001/ac-c64-native-vic-draw-continuation`.
  The palette, right-border and bottom-border windows also cover `FR-VIC-007/ac-pal-guest-color-store-draw-stage`, `FR-VIC-007/ac-pal-draw-buffer-line-wrap`, and `FR-VIC-007/ac-pal-vertical-border-latches-at-wrap`, respectively.
- **C64 KERNAL serial filename workspace.** `C64NativeFsDriveSnapshotTests` checks the complete `FSDRIVE` buffer and cursor at stock save and guest continuation boundaries and on rollback under `TR-LOCKSTEP-VSF-001/ac-c64-native-fsdrive-filename`.
- **VIC-20 KERNAL serial filename workspace.** `Vic20NativeSnapshotStagingTests.Stages_the_pinned_xvic_board_and_launch_fields` checks the raw stock buffer, source-derived append and saturation cases through the installed VIC-20 ROM sites, invalid cursor rejection and rollback under `TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename`.
- **VIC-20 optional ROM images.** `Vic20NativeSnapshotStagingTests.Restores_optional_stock_board_roms` checks live native undump, all three managed overlays, VIC-I fetches, malformed input and rollback under `TR-LOCKSTEP-VSF-001/ac-vic20-native-board-rom`.
- **VIC-20 READY drive state.** `Vic20NativeSnapshotStagingTests.Stages_the_pinned_xvic_board_and_launch_fields` checks unit 8 clock, PC, physical RAM and bus latch from the retained files and checks the detached VIA and mechanism anchors under `TR-LOCKSTEP-VSF-001/ac-vic20-native-1540-export`.
- **VIC-20 true-drive IEC pins.** `Vic20BoardWiringTests.True_drive_iec_synchronizes_guest_access_and_preserves_diagnostic_peek` checks source-clock callback ordering, effective VIA output, drive-side inversion and read-only peeks under `TR-LOCKSTEP-VSF-001/ac-vic20-true-drive-iec`.
- **Public VIC-20 READY restore.** `Vic20NativeSnapshotStagingTests.Public_ready_restore_installs_the_1540_checkpoint` checks both modeled session profiles, the stopped unit 8 state, exact IEC ownership, topology rejection and rollback of both systems under `TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore`.
- **C64 memory expansion readout.** `C64NativeMemoryExpansionTests.Reads_three_distinct_stock_memory_expansions` checks live stock load, PIA state, all bank data and independent CPU and VIC-II bank selection under `TR-LOCKSTEP-VSF-001/ac-c64-native-memhacks-readout`.
- **C64 memory expansion mapping.** `C64NativeMemoryExpansionTests.Installs_each_live_board_mapping_and_rolls_back` checks the mapped CPU RAM, live PIA and VIC-II behavior, protection and rollback under `TR-LOCKSTEP-VSF-001/ac-c64-native-memhacks-board-map`.
- **Shared USERPORT selection.** `NativeUserPortSelectionTests.Both_boards_preserve_independent_user_port_fields` checks the VIC-20 VIA1 and C64 CIA2 port gates, reset, unknown device rejection and rollback under `TR-LOCKSTEP-VSF-001/ac-native-userport-selection`.
- **Native tape RECORD pin.** `NativeDatasetteWriteTests.Record_pin_continues_with_stock_gap_encoding` checks effective board output, short and overflow encoding, exact image bytes and transport rollback with an inactive selected C2N under `TR-LOCKSTEP-VSF-001/ac-native-tape-record-write-pin`.
- **Native tape continuation.** `C64NativeDatasetteMotorStopTests`, `C64NativeMountedDatasetteStopTests` and `C64NativeTapeSnapshotTests` check the independent empty motor alarm, mounted rollback cursor and snapshot-time FLAG acknowledgement under `TR-LOCKSTEP-VSF-001/ac-native-empty-c2n-keeps-start-alarm`, `ac-native-c2n-rollback-rewinds-read-cursor` and `ac-native-cia-snapshot-flag-ack`.
- **Native C64 ROM overlays.** `C64NativeBoardRomTests.Optional_stock_roms_replace_visible_overlays_and_roll_back` checks `TR-LOCKSTEP-VSF-001/ac-c64-native-board-rom` on both PAL models.
- **Native C64 processor-port charge.** `C64ViceSnapshotStateBridgeTests.Native_board_restores_independent_processor_port_charge` checks `TR-LOCKSTEP-VSF-001/ac-c64-native-port-charge` on both PAL models.
- **Native CIA receive pin.** `C64NativeCiaSerialSnapshotTests.Restored_cnt_only_shifts_on_a_new_rising_edge` checks `TR-LOCKSTEP-VSF-001/ac-c64-native-cia-cnt-input` on CIA1 and CIA2 independently.
- **Native SID model.** `C64NativeSidVoiceSnapshotTests.A_different_resid_model_is_rejected_before_board_mutation` checks the mismatched model case of `TR-LOCKSTEP-VSF-001/ac-c64-native-resid-model-boundary`.
- **VIC-I light-pen output path.** `Vic20BoardWiringTests.Via1_pa5_schedules_light_pen_and_fire_only_changes_input` checks `FR-VIC20-001/ac-vici-via1-pa5-pen-schedule` on PAL and NTSC.
- **Native VIC-II vertical-scroll latch.** `C64NativeVicDrawSnapshotTests.Native_vertical_scroll_is_independent_of_control_register` checks `TR-LOCKSTEP-VSF-001/ac-c64-native-vic-vertical-scroll` on both PAL VIC-II variants.
- **Native VIC-20 standard cartridge.** `Vic20NativeSnapshotStagingTests.Stock_generic_block_rom_restores_through_the_public_service` checks `TR-LOCKSTEP-VSF-001/ac-vic20-native-standard-cart` for public application, mapping, invalid input and rollback.
- **Native VIC-20 interrupt boundary.** `Vic20NativeSnapshotStagingTests.Saved_released_irq_obeys_first_fetch_boundary` and `Saved_nmi_is_latched_independently_of_its_via_pin` check `TR-LOCKSTEP-VSF-001/ac-vic20-native-maincpu-released-irq` and `ac-vic20-native-maincpu-pending-nmi`.
- **C64 CIA2 fast IEC pins.** `C64NativeFsDriveSnapshotTests` checks the stock no-drive CLOCK and DATA readbacks, reset boundary, unchanged write, undump and rollback under `TR-LOCKSTEP-VSF-001/ac-c64-native-cia2-fast-iec-loopback`.
- **Public C64 1764 restore:** `C64NativeReuSnapshotTests.Native_resume_exports_the_saved_1764` routes both pinned REC fixtures through the registered snapshot service under `TR-LOCKSTEP-VSF-001/ac-c64-native-public-reu-restore`.
- **Public C64 1541 topology:** `C64NativeDriveRotationResumeTests.Native_public_restore_requires_matching_1541` verifies the same pinned drive image on a matching rig and a standalone C64 under `TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-topology`.
- **Public C64 1541 raw GCR restore:** `C64Public1541GcrRestoreTests` exercises media admission and applies a scripted native export through the public service under `TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-gcr`. It verifies the installed tracks, clocks and single generation increment, and checks that a missing native export preserves the previously installed disk, clocks, RAM and generation. A pinned stock disk-bearing snapshot supplies the real decode and continuation evidence.
- **C64 1541 raw GCR export:** `C64Native1541GcrTrackTests` verifies the full indexed track bytes and side-effect-free export under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-tracks`.
- **C64 1541 complex GCR read:** `C64Native1541GcrReadCircuitTests` verifies bit order, cursor wrap, flux filtering, and reference divider timing under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-read-circuit`.
- **C64 1541 write-protect export:** `C64Native1541GcrTrackTests` verifies the paused read-only bit for both disk modes and the unavailable value with an older native runtime under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-write-protect-export`.
- **C64 1541 mounted Port B:** `C64Native1541MountedPortBTests` verifies paused raw track installation, preflight failure without mutation, and the first stable mapped read under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-port-b`.
- **C64 1541 mounted Port A:** `C64Native1541MountedPortATests` verifies the data latch at both mapped addresses, exact insertion and replacement expiration, and byte-ready level versus pending edge under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-port-a`.
- **C64 1541 mounted GCR writes:** `C64Native1541MountedWriteTests` verifies the VIA write latch ordering, MSB output, wrap, timed reload and missing-track controls under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-write`.
- **C64 1541 mounted GCR seeks:** `C64Native1541MountedSeekTests` verifies old-track rotation, scaled head position and VIA2 motor, zone and ready effects under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-seek`.
- **C64 1541 branch SO:** `C64Native1541OverflowBranchTests` verifies exact BVC and BVS sampling, pending edge ownership, and BNE isolation under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-branch-so`.
- **C64 1541 status SO:** `C64Native1541OverflowStatusTests` verifies PHP and CLV timing, stacked V, and PLP edge preservation under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-status-so`.
- **C64 1541 BIT SO:** `C64Native1541BitOverflowTests` verifies the operand-clock and condition-dependent SO behavior of both BIT forms under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-bit-so`.
- **C64 1541 immediate arithmetic SO:** `C64Native1541ImmediateOverflowTests` verifies second-clock decimal and binary flags, accumulator and SO under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-immediate-so`.
- **C64 1541 mapped arithmetic SO:** `C64Native1541MappedArithmeticTests` verifies mapped ADC and SBC operand reads, VICE read grouping and SO under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-mapped-alu-so`.
- **C64 1541 compound arithmetic SO:** `C64Native1541MappedArithmeticTests` verifies the RRA and ISC mapped reads, dummy and result writes, and the SO action between them under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-rmw-alu-so`.
- **C64 1541 stack transfers:** `C64Native1541StackSequenceTests` verifies the grouped stack accesses, late JSR operand, wrapping, and SO under `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-stack-sequence`.
- **Shared MOS6502 JSR operands:** `Vic20SharedJsrTests` verifies the early low latch and late high read on both VIC-20 board profiles under `TR-LOCKSTEP-VSF-001/ac-mos6502-shared-jsr-operands`.
- **Recovered Legacy Coverage:** FR-VSFLOCKSTEP-001, TR-VSFLOCKSTEP-RESUME-001, TEST-VSFLOCKSTEP-001
- **Plan:** `docs/plans/PLAN-VSFLOCKSTEP-001.md`
- **Gate 0 local evidence:** `docs/receipts/hv/20261003T100623-0500-vsf-gate0-local-evidence.md`

---

## TEST-VSFLOCKSTEP-001: External x64sc VSF Full-Resume Acceptance

**ID:** TEST-VSFLOCKSTEP-001
**Title:** External x64sc `.vsf` full-resume acceptance
**Priority:** P1 -- High
**Status:** Completed
**Scope Layer:** `layer-1`

### Condition

The external x64sc VSF gate verifies the committed hash-pinned `ready-c64sc-truedrive.vsf` container and compares the resumed `MAINCPU` registers to the module values. The pinned x64sc observer checks the load return code. The pinned compatibility runtime independently checks both the return code and the normalized last error for the same fixture.

### Acceptance Criteria

1. `Preflight_preserves_the_verified_fixture_bytes` verifies the hash-pinned 24-module fixture frames exactly to EOF. `SnapshotResume_ObserverClockAndPcMatchVsfMainCpu` requires load `rc=0` and compares resumed A, X, Y, SP, and PC to the `MAINCPU` module values. `Runtime_preserves_the_pinned_snapshot_boundary_with_redirected_output` requires `rc=0` and `snapshot_last_error=0` when the pinned compatibility runtime loads that fixture's normalized form. All three tests require zero skipped prerequisites.

### Traceability

- **Functional Requirements:** FR-VSFLOCKSTEP-001, FR-SNP-005
- **Technical Requirements:** TR-VSFLOCKSTEP-RESUME-001, TR-LOCKSTEP-VSF-001
- **Test bindings:** [Fixture framing and hash](../../../tests/ViceSharp.TestHarness/ViceVsfEnvelopeValidatorTests.cs), [Pinned observer resume assertions](../../../tests/ViceSharp.VsfCompatibility.Tests/NativeViceSnapshotResumeTests.cs), [Pinned runtime status assertion](../../../tests/ViceSharp.NativeClockProbe.Tests/NativeSnapshotRuntimeContractTests.cs)

---

## TEST-PRF-001: Machine Profile Tests

**ID:** TEST-PRF-001
**Title:** Machine Profile Tests
**Priority:** P1 -- Important

### Condition

C64, C64C, SX-64, C128, VIC-20, PET, Plus/4, and C16 profiles are verified for required devices, ROMs, clocks, and address maps.

### Traceability

- **Related FR Area(s):** FR-PRF

---

## TEST-ARCH-CHIPGLUE-001: Shared Chip Glue Boundary Tests

**ID:** TEST-ARCH-CHIPGLUE-001
**Title:** Shared Chip Glue Boundary Tests
**Priority:** P0 -- Critical

### Condition

Source-boundary, focused integration, and lockstep/checkpoint tests verify that reusable chip implementations stay free of machine-specific board and device glue. Machine-specific wiring for C64, C1541, IEC, datasette, cartridge, input, and media helper behavior is owned by Core machine/device definitions or host services.

### Acceptance Criteria

1. `ChipGlueBoundaryTests` prove moved and retired helper locations: duplicate/fake chip stubs are absent from `src/ViceSharp.Chips`, Core-owned device adapters exist, and shared chip files do not contain guarded C64/C1541 board policy.
2. Focused tests cover the moved or guarded behavior for C64 memory map, processor port, CIA, VIA, SID, VIC-II/video, IEC/drive, standard cartridge mapping, C64 input/VKM, datasette/TAP, and media capture.
3. The `ARCH-CHIPGLUE-001` audit document inventories every remaining `src/ViceSharp.Chips` type and maps each acceptance criterion to direct evidence.
4. The x64sc lockstep/checkpoint gate passes after the remediation with `0` failed and `0` skipped tests.
5. `ChipGlueBoundaryTests.C64AndC1541GlueLivesInCoreDeviceAdapters` checks the compiled 1541 mechanism type under `TR-SYSTEM-CORE-001/ac-c1541-mechanism-compiled-owner`.

### Traceability

- **Related TR Area(s):** TR-SYSTEM-CORE-001
- **Related TEST Area(s):** TEST-X64SC-LOCKSTEP-001, TEST-CIA-001, TEST-VIA-001, TEST-DRV-001, TEST-TAP-001, TEST-CRT-001, TEST-INPUT-001, TEST-MED-001
- **Related TODO:** ARCH-CHIPGLUE-001

---

## TEST-PERF-RUNFRAME-001: C64 PAL RunFrame Performance Tests

**ID:** TEST-PERF-RUNFRAME-001
**Title:** C64 PAL RunFrame Performance Tests
**Priority:** P0 -- Critical

### Condition

The benchmark harness builds a real-ROM C64 PAL machine through `ArchitectureBuilder`, measures `IMachine.RunFrame()` after warmup over the required 600-frame window, reports median and p95 frame time, and proves the measured hot path allocates zero bytes on the current thread.

### Acceptance Criteria

1. `C64PalRunFrameBenchmark` builds Commodore 64 PAL through `ArchitectureBuilder` with the real ROM provider.
2. `RunFramePerfProbe` reports median `<= 18 ms`, p95 `<= 22 ms`, and `0` allocated bytes for the 60 warmup / 600 measured frame workflow.
3. Focused BasicBus/C64MemoryMap/VideoRenderer/VideoSurface/SID tests pass with `0` failed and `0` skipped.
4. Lockstep and checkpoint gates pass with `0` failed and `0` skipped.
5. BenchmarkDotNet completes `C64PalRunFrameBenchmark` and reports no managed allocation.

### Traceability

- **Related FR Area(s):** FR-PERF-RUNFRAME-001
- **Related TR Area(s):** TR-CORE-CYCLE-001, TR-CORE-DET-001, TR-PERF-ALLOC-001

---

## TEST-GRPC-001: gRPC Boundary Tests

**ID:** TEST-GRPC-001
**Title:** gRPC Boundary Tests
**Priority:** P1 -- Important

### Condition

Protocol, status, control, input, monitor, media, snapshot, capture, and boundary enforcement paths are verified through generated clients and host integration tests.

### Traceability

- **Related FR Area(s):** FR-HOST, FR-UI

---

## TEST-X64SC-LOCKSTEP-001: Native x64sc Variant Lockstep Tests

**ID:** TEST-X64SC-LOCKSTEP-001
**Title:** Native x64sc Variant Lockstep Tests
**Priority:** P0 -- Critical

### Condition

Every required x64sc model profile is validated against native x64sc for deterministic startup, BASIC prompt, keyboard input, disk attach/autostart, cartridge boot, and reset scenarios. Validation compares CPU registers, flags, cycle count, selected memory windows, CIA/VIC/SID observable register state, IRQ/NMI state, and frame/raster checkpoints. Missing ROMs, unavailable native x64sc binaries, unsupported variants, skipped variants, or stubbed checks fail the gate.

### Traceability

- **Related FR Area(s):** FR-CPU, FR-MEM, FR-VIC, FR-SID, FR-CIA, FR-DRV, FR-TAP, FR-CRT, FR-INP, FR-PRF, FR-CFG, FR-HOST

---

## TEST-HOST-001: Host Service Tests

**ID:** TEST-HOST-001
**Title:** Host Service Tests
**Priority:** P1 -- Important

### Condition

Host lifecycle, status, media, state, capture, diagnostics, and session ownership behavior are verified with in-process host service tests.

### Traceability

- **Related FR Area(s):** FR-HOST, FR-CFG

---

## TEST-HOST-DIAG-001: Diagnostics Host Attach Tests

**ID:** TEST-HOST-DIAG-001
**Title:** Diagnostics Host Attach Tests
**Priority:** P0 -- Critical

### Condition

Diagnostics protocol descriptors, session enumeration, host info, current UI session resolution, performance snapshots, streaming snapshots, attach file lifecycle, and development-scoped reflection are verified with red-first unit and in-process gRPC tests.

### Traceability

- **Related FR Area(s):** FR-HOST-DIAG-001
- **Related TR Area(s):** TR-HOST-DIAG-001, TR-HOST-DIAG-002, TR-HOST-DIAG-003, TR-HOST-DIAG-004

---

## TEST-UI-DIAG-001: UI Debug Attach Info Tests

**ID:** TEST-UI-DIAG-001
**Title:** UI Debug Attach Info Tests
**Priority:** P1 -- Important

### Condition

The Avalonia shell exposes a Copy Debug Attach Info command and formats endpoint, current session id, app version, attach JSON, and latest status for clipboard use.

### Traceability

- **Related FR Area(s):** FR-HOST-DIAG-001, FR-UI
- **Related TR Area(s):** TR-HOST-DIAG-002, TR-HOST-DIAG-003

---

## TEST-UI-001: Avalonia Shell ViewModel Tests

**ID:** TEST-UI-001
**Title:** Avalonia Shell ViewModel Tests
**Priority:** P1 -- Important

### Condition

Sidebar, status bar, attach panel, settings, keyboard map selection, monitor dock/pop-out, focus, and startup behavior are verified with fake host clients.

### Traceability

- **Related FR Area(s):** FR-UI

---

## TEST-CFG-001: Configuration and Resource Tests

**ID:** TEST-CFG-001
**Title:** Configuration and Resource Tests
**Priority:** P1 -- Important

### Condition

Resource files, ROM/romset selection, palettes, hotkeys, autostart, peripherals, RAM init, debug resources, and limiter settings are verified with configuration and host service tests.

Desktop C64 bootstrap coverage verifies complete local-set reuse, configured-root precedence over the per-user cache, acquisition of only missing default ROMs, canonical filenames, pinned-hash rejection, offline cache reuse, and actionable acquisition failure/cancellation. Startup coverage verifies a ROM-backed C64 with video after provisioning and no silent minimal-machine fallback. Generic/headless factories and remote-host connections must not trigger local downloads; UI/runtime boundary tests remain applicable.

### Traceability

- **Related FR Area(s):** FR-CFG
- **Related FR:** FR-CFG-002
- **Related TRs:** TR-LIB-001, TR-MVVM-001

---

## TEST-CLI-LAUNCHER-001: CLI Launcher and Testbench Smoke Tests

**ID:** TEST-CLI-LAUNCHER-001
**Title:** CLI Launcher and Testbench Smoke Tests
**Priority:** P1 -- Important

### Condition

VICE-style launcher parser, topology, debugcart polarity, bounded `-limitcycles`, PRG autostart dispatch, help text, and process smoke behavior are verified with parser, stub entrypoint, and real console process tests.

### Traceability

- **Related FR Area(s):** FR-CFG, FR-HOST

---

## TEST-UISET-001: VIC-20 RAM settings acceptance

**ID:** TEST-UISET-001
**Priority:** medium
**Status:** pending; no completion claim.

### Description

VIC-20 RAM settings acceptance verifies all selected BLK regions in fresh host/runtime state after Apply+Restart and exactly 28159 BASIC bytes free with the pinned ROM.

### Acceptance Criteria

- **ac-all-spec**: All+Apply+Restart keeps BLK checks and Vic20MemorySpec all.
- **ac-bytes-free**: After pinned-ROM VIC-20 All RAM plus Apply+Restart, the READY BASIC boot reports exactly 28159 BYTES FREE; verify actual runtime memory as well as checked BLK controls.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-UISET-002: VIC-20 Settings RemoteControl matrix

**ID:** TEST-UISET-002
**Priority:** medium
**Status:** pending; no completion claim.

### Description

Two fresh final-binary RemoteControl passes exercise every applicable VIC-20 Settings control. Verify effective visibility, Active/Accepted/Draft semantics, single-transaction Warp above150 percent, PAL/NTSC runtime geometry/clocks, Revert, cartridge persistence and actual uIEC I/O.

### Acceptance Criteria

- **ac-inventory**: In each of two fresh final-binary live passes, drive every applicable VIC-20 Settings control and verify effective visibility, fresh host Active/Accepted state and actual runtime effects, including image/bank/preset/writeback and uIEC I/O.
- **ac-warp**: Warp via the single Settings transaction sets LIMITER WARP, LimiterRatePercent 0 and measured EffectiveClockPercent greater than 150 in WarpModeTests and live RemoteControl receipts.
- **ac-palntsc**: PAL vs NTSC Apply+Restart yields CLOCK ~1.108 vs ~1.023 MHz and ContentHeight 284 vs 234 with READY.
- **ac-revert**: Revert is exercised while dirty and restores Accepted values without cancelling an earlier accepted pending restart; save-on-exit preferences remain independent.
- **ac-state-and-runtime**: Apply, Apply+Restart, validation failure, speed cycling, every RAM BLK, persistence preferences and builder open/close follow TEST-SETTINGS-TXN-001 and TEST-COMPLETION-001, with host/runtime oracles after refreshing owned-process debug attach and session IDs.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-VIC20-FLASH-001: VIC-20 flash timing and persistence tests

**ID:** TEST-VIC20-FLASH-001
**Title:** VIC-20 flash timing and expansion write-back regression suite
**Priority:** P1 -- Important

### Condition

`Flash040EraseLatencyTests` verifies the VICE TYPE_B sector timeout, sector/chip cycle budgets, busy status, cancel, suspend, and resume behavior. `Vic20ExpansionCartTests`, `UltimemParityTests`, `MegaCartParityTests`, and `MediaServiceHostVic20ExpansionTests` verify mapping, dirty-state separation, and atomic detach persistence.

### Traceability

- **Related FR:** FR-VIC20-005
- **Related TR:** TR-VIC20-FLASH-001

---

## TEST-VIC20-SOUND-001: VIC-I sound determinism and native comparison

**ID:** TEST-VIC20-SOUND-001
**Title:** Deterministic VIC-I PCM and live backend regression suite
**Priority:** P1 -- Important

### Condition

`Vic20SoundLockstep` verifies deterministic managed silence/tone/multi-register output, no silent register-store allocation after warmup, and focused byte-identical silence/tone batches against native xvic. `Vic20AudioWiringTests` verifies machine-clock advancement and 256-sample delivery to the configured audio backend.

### Traceability

- **Related FR:** FR-VIC20-SOUND-001
- **Related TR:** TR-VIC20-SOUND-001

---

## TEST-ROMM-SEC-001: RomM credential, origin, and download safety

**ID:** TEST-ROMM-SEC-001
**Title:** RomM trusted-boundary regression suite
**Priority:** P0 -- Critical

### Condition

`RomMCoverImageSourceTests` verifies anonymous public covers and rejection of absolute authenticated-path inputs. `RomMGatewayDownloadTests` verifies filename containment and that truncated content never publishes a partial cache entry. `FileRomMConnectionStoreTests` verifies current-user DPAPI round-trip and immediate migration of legacy plaintext tokens. `LinuxSecretServiceRomMConnectionStoreTests` uses an injected command runner to verify Linux keyring round-trip, secret-free metadata and arguments, unavailable/locked keyring failures, cancellation, legacy migration, atomic replacement rollback, and successful replacement despite old-item cleanup failure. Deployment validation additionally performs a real Secret Service round-trip without logging credential values.

### Traceability

- **Related FRs:** FR-ROMM-CONN-001, FR-ROMM-COVER-001, FR-ROMM-LAUNCH-001
- **Related TR:** TR-ROMM-SEC-001


## TEST-AIREVIEW-ROUTING-001: Auditable Astra xhigh AI review routing

**ID:** TEST-AIREVIEW-ROUTING-001
**Priority:** high
**Status:** pending; no completion claim.

### Description

Add aiUnit deterministic tests for strategy/default/inline/process precedence and exact Codex model/effort argument routing.
Verify both ViceSharp theory definitions select Astra/xhigh and no Grok override remains in their execution configuration or prompts.
Validate artifact schema, non-error completed status, requested and actual model/effort metadata and durable logs independently of xUnit status.
Run both paid theories with Astra/xhigh after publication/consumption verification; retain artifact paths and resolve all critical/high findings with rerun evidence.

### Acceptance Criteria

- **ac-01**: Add aiUnit deterministic tests for strategy/default/inline/process precedence and exact Codex model/effort argument routing.
- **ac-02**: Verify both ViceSharp theory definitions select Astra/xhigh and no Grok override remains in their execution configuration or prompts.
- **ac-03**: Validate artifact schema, non-error completed status, requested and actual model/effort metadata and durable logs independently of xUnit status.
- **ac-04**: Run both paid theories with Astra/xhigh after publication/consumption verification; retain artifact paths and resolve all critical/high findings with rerun evidence.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-BASELINE-CORRECTNESS-001: Approved baseline regression repairs

**ID:** TEST-BASELINE-CORRECTNESS-001
**Priority:** high
**Status:** pending; no completion claim.

### Description

Retain existing BasicBus tests with correct latched-bus expectations and a passing native-collection convention test.
Add minimal branch-sequence red regressions for both machine families and compare cycle/register/PC results to pinned VICE.
Run unchanged 5000-cycle snapshot fixture alone and after audio/dual-VIA/reset/snapshot/dispose; require passing historical performance and both investigated prefetch tests.
Retain traceability from every retired renderer/quarantine assertion to equivalent cycle-aware acceptance tests. Account for manual diagnostic relocation explicitly in the completion manifest.

### Acceptance Criteria

- **ac-01**: Retain existing BasicBus tests with correct latched-bus expectations and a passing native-collection convention test.
- **ac-02**: Add minimal branch-sequence red regressions for both machine families and compare cycle/register/PC results to pinned VICE.
- **ac-03**: Run unchanged 5000-cycle snapshot fixture alone and after audio/dual-VIA/reset/snapshot/dispose; require passing historical performance and both investigated prefetch tests.
- **ac-04**: Retain traceability from every retired renderer/quarantine assertion to equivalent cycle-aware acceptance tests. Account for manual diagnostic relocation explicitly in the completion manifest.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-COMPLETION-001: Exhaustive approved-work completion evidence

**ID:** TEST-COMPLETION-001
**Priority:** high
**Status:** pending; no completion claim.

### Description

The completion manifest and retained results account for every required project, category, workload and prerequisite.
Final Release build and every required manifest gate completes with zero failed/skipped/aborted tests and retained evidence.
Both fresh live passes cover Apply/Revert/Restart, validation, speed, individual RAM blocks, persistence preferences, builder open/close, effective visibility and independent host/runtime state.
Audit every changed AC against named implementation and executable evidence; the informational traceability script exit code alone cannot prove completion.
Require final Astra agreement over combined diff, requirement evidence, owned-file manifest and receipts before commit/push and local/origin SHA proof.

### Acceptance Criteria

- **ac-01**: The completion manifest and retained results account for every required project, category, workload and prerequisite.
- **ac-02**: Final Release build and every required manifest gate completes with zero failed/skipped/aborted tests and retained evidence.
- **ac-03**: Both fresh live passes cover Apply/Revert/Restart, validation, speed, individual RAM blocks, persistence preferences, builder open/close, effective visibility and independent host/runtime state.
- **ac-04**: Audit every changed AC against named implementation and executable evidence; the informational traceability script exit code alone cannot prove completion.
- **ac-05**: Require final Astra agreement over combined diff, requirement evidence, owned-file manifest and receipts before commit/push and local/origin SHA proof.
- **ac-06**: Both fresh live passes and WarpModeTests satisfy existing TR-WARP-STATUS-001: LimiterRatePercent 0 and EffectiveClockPercent greater than 150, with actual runtime pacing evidence.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-NATIVE-LIFECYCLE-001: Bounded and isolated native oracle lifecycle

**ID:** TEST-NATIVE-LIFECYCLE-001
**Priority:** high
**Status:** pending; no completion claim.

### Description

Add red regressions proving oracle reset does not zero live playback timing, then exact-length PCM equality for PAL and NTSC.
Run AudioThenDualViaResetSnapshotDispose repeatedly in one process for PAL and NTSC, including independent and post-sequence snapshot tests.
Run create/step timeout, stop timeout, poison-after-failure and repeat-dispose fault cases in owned child processes; assert bounded wall time and immediate later failure.
Require native prerequisites, selected workload flags and actual cycle budgets; missing DLLs/ROMs or disabled required workloads fail instead of returning early. Restore environment variables.
Build the supported patch from the pinned clean native source and verify the hash of the DLL loaded by the passing native tests.

### Acceptance Criteria

- **ac-01**: Add red regressions proving oracle reset does not zero live playback timing, then exact-length PCM equality for PAL and NTSC.
- **ac-02**: Run AudioThenDualViaResetSnapshotDispose repeatedly in one process for PAL and NTSC, including independent and post-sequence snapshot tests.
- **ac-03**: Run create/step timeout, stop timeout, poison-after-failure and repeat-dispose fault cases in owned child processes; assert bounded wall time and immediate later failure.
- **ac-04**: Require native prerequisites, selected workload flags and actual cycle budgets; missing DLLs/ROMs or disabled required workloads fail instead of returning early. Restore environment variables.
- **ac-05**: Build the supported patch from the pinned clean native source and verify the hash of the DLL loaded by the passing native tests.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-REMOTECTRL-001: RemoteControl server gating + root provider

**ID:** TEST-REMOTECTRL-001
**Priority:** medium
**Status:** pending; no completion claim.

### Description

Tests prove the RemoteControl integration is off by default (no host started when VICESHARP_REMOTECONTROL_ENABLE is unset) and fails closed when enabled without a token; and that, when enabled with a token, the configured IRemoteControlRootProvider returns the live MainWindow. App-launch gate: connect the RemoteControl client tool and confirm the visual tree is readable.

### Acceptance Criteria

- **ac-01**: Test unset enable switch and enabled-without-token startup; both expose no usable control host.
- **ac-02**: Launch the owned app with explicit valid enable/token settings; read capabilities and the live MainWindow tree over gRPC.
- **ac-03**: Verify missing/wrong bearer token rejection, loopback policy and separate denied/enabled action/frame permissions.
- **ac-04**: Retain the two fresh final-binary live passes and real gRPC CLI contract evidence required by TEST-REMOTECTRL-CLI-001 and TEST-COMPLETION-001.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-REMOTECTRL-CLI-001: Portable RemoteControl gRPC command line

**ID:** TEST-REMOTECTRL-CLI-001
**Priority:** high
**Status:** pending; no completion claim.

### Description

Restore/build/test an isolated checkout with no sibling paths and verify published package resolution.
Use a real in-process gRPC server to verify bearer authentication, default-disabled and action permissions.
Exercise exact-ID precedence, ambiguous matches, ancestor-hidden nodes and malformed trees.
Exercise failed mutations, cancellation/deadlines, unsupported transport, malformed frame/PNG handling and CLI exit codes.
Verify capability/tree JSON and successful enabled control actions against generated gRPC contracts.

### Acceptance Criteria

- **ac-01**: Restore/build/test an isolated checkout with no sibling paths and verify published package resolution.
- **ac-02**: Use a real in-process gRPC server to verify bearer authentication, default-disabled and action permissions.
- **ac-03**: Exercise exact-ID precedence, ambiguous matches, ancestor-hidden nodes and malformed trees.
- **ac-04**: Exercise failed mutations, cancellation/deadlines, unsupported transport, malformed frame/PNG handling and CLI exit codes.
- **ac-05**: Verify capability/tree JSON and successful enabled control actions against generated gRPC contracts.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-REMOTE-INTEGRATION-001: Existing RomM and CSDb integration gate

**ID:** TEST-REMOTE-INTEGRATION-001
**Priority:** high
**Status:** pending; no completion claim.

### Description

Run all seven integration tests with zero failures and zero skips, including server-side collection create and cleanup.
Verify optional bridge authentication is sent consistently by the caller-owned client for connection and search.
Verify authenticated discovery/download/launch of the required C64 seed against the existing remote endpoints. Missing access, disabled provisioning or absent seed blocks completion.

### Acceptance Criteria

- **ac-01**: Run all seven integration tests with zero failures and zero skips, including server-side collection create and cleanup.
- **ac-02**: Verify optional bridge authentication is sent consistently by the caller-owned client for connection and search.
- **ac-03**: Verify authenticated discovery/download/launch of the required C64 seed against the existing remote endpoints. Missing access, disabled provisioning or absent seed blocks completion.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-SETTINGS-TXN-001: Truthful transactional Settings state

**ID:** TEST-SETTINGS-TXN-001
**Priority:** high
**Status:** pending; no completion claim.

### Description

Add host regression cases for stage-restart Apply, retained restart after Revert, successful Apply+Restart and failed Apply/Restart with unchanged runtime/Accepted/Draft.
Inject invalid family/profile, RAM, pacing/resource, image/preset and IEC root/unit/conflict inputs; assert no partial mutation or transient success notification.
Inject replacement preparation and attachment failures; assert rollback and candidate cleanup without writeback.
Verify Warp changes in the single UpdateSettings call, status rate 0, runtime uncapped behavior and preserved standalone Warp RPC compatibility.
Race refresh against Apply, deliver out-of-order responses, edit one or multiple fields, and verify stale rejection and three-way field merge.
Round-trip every RAM/cart/uIEC snapshot and INI field, legacy defaults and independent save-on-exit preferences.
Test old responses with absent State: readable display, explicit upgrade message and disabled state-aware Apply/Restart.
Verify actual cartridge type, detach, image/bank/preset/writeback and uIEC behavior after relevant family and profile restart.

### Acceptance Criteria

- **ac-01**: Add host regression cases for stage-restart Apply, retained restart after Revert, successful Apply+Restart and failed Apply/Restart with unchanged runtime/Accepted/Draft.
- **ac-02**: Inject invalid family/profile, RAM, pacing/resource, image/preset and IEC root/unit/conflict inputs; assert no partial mutation or transient success notification.
- **ac-03**: Inject replacement preparation and attachment failures; assert rollback and candidate cleanup without writeback.
- **ac-04**: Verify Warp changes in the single UpdateSettings call, status rate 0, runtime uncapped behavior and preserved standalone Warp RPC compatibility.
- **ac-05**: Race refresh against Apply, deliver out-of-order responses, edit one or multiple fields, and verify stale rejection and three-way field merge.
- **ac-06**: Round-trip every RAM/cart/uIEC snapshot and INI field, legacy defaults and independent save-on-exit preferences.
- **ac-07**: Test old responses with absent State: readable display, explicit upgrade message and disabled state-aware Apply/Restart.
- **ac-08**: Verify actual cartridge type, detach, image/bank/preset/writeback and uIEC behavior after relevant family and profile restart.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-UI-COREBOUNDARY-001: Avalonia flash-cart builder abstraction boundary

**ID:** TEST-UI-COREBOUNDARY-001
**Priority:** high
**Status:** pending; no completion claim.

### Description

Extend boundary scanner coverage to relevant real C# and AXAML sources and demonstrate the existing direct dependency as a red case.
Exercise profile selection, bank updates, import, build, save and failure reporting through the abstraction with controlled file I/O and collection notifications.

### Acceptance Criteria

- **ac-01**: Extend boundary scanner coverage to relevant real C# and AXAML sources and demonstrate the existing direct dependency as a red case.
- **ac-02**: Exercise profile selection, bank updates, import, build, save and failure reporting through the abstraction with controlled file I/O and collection notifications.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-UISET-003: C64 Settings RC plus family visibility

**ID:** TEST-UISET-003
**Priority:** high
**Status:** pending; no completion claim.

### Description

Headless and live RemoteControl tests for C64 variants (at least c64, c64c, ntsc from host catalog) mutate shared Settings controls, Apply+Restart PAL vs NTSC CLOCK ~0.985 vs ~1.023 MHz with READY, Warp LIMITER WARP and CLOCK percent well above 100, and assert VIC-20-only AutomationIds are not effectively visible on C64 and are visible on VIC-20.

### Acceptance Criteria

- **ac-c64-inventory**: Shared Settings inventory mutates and sticks for C64 models c64, c64c, and ntsc.
- **ac-c64-palntsc-warp**: C64 PAL versus NTSC boots READY with clocks approximately 0.985 versus 1.023 MHz; Warp status and live runtime satisfy TR-WARP-STATUS-001, including EffectiveClockPercent greater than 150.
- **ac-visibility**: VIC-20-only AutomationIds are not effectively visible on C64 Computer and are visible on VIC-20 Computer.
- **ac-catalog-14**: Automatically cover all 14 available C64 host catalog profiles and live c64/c64c/ntsc representatives. Cover case-insensitive IDs, unavailable/out-of-family/null/reentry rejection, stable Models within family and disabled Apply with a visible explanation for unusable catalog.
- **ac-draft-preservation**: Exercise shared synchronization for initial load, refresh, Apply, Revert and persisted state, preserving VIC-20 draft RAM/cart fields across family switches without attaching VIC-20 hardware to a C64 runtime.

### Traceability

- Approved plan: [PLAN-GROK-COMPLETION-20260906](../../plans/PLAN-GROK-COMPLETION-20260906.md).
- Gate and test mapping: [Grok completion AC matrix](../traceability/Grok-Completion-AC-Matrix-2026-09-06.md).
- Criteria remain pending until executable evidence and independent Astra agreement are recorded.

---

## TEST-UIDROP-002: PRG drag-drop load and BASIC RUN tests

**ID:** TEST-UIDROP-002
**Title:** PRG drag-drop load and BASIC RUN tests
**Priority:** P1 -- Important

### Condition

Verify PRG drop acceptance and host RAM load: `ShellViewModel` routes `*.prg` to `LoadProgramAsync` without attach/reset; `IsDropStartSupported` is true for `.prg` and existing media and false for unsupported types; `PrgMemoryLoader` writes at the load address, updates BASIC pointers only when load equals TXTTAB, and reports ran; `EmulatorHostService.LoadProgramAsync` loads payload into the session, sets Ran, and starts BASIC RUN automation only for BASIC-start PRGs; invalid PRGs return InvalidArgument; `GrpcEmulatorHostService` maps LoadProgram request/response fields.

### Traceability

- **Related FR Area(s):** FR-UIDROP-002, FR-CFG-005
- **Canonical FR IDs:** FR-UIDROP-002
- **Technical Requirements:** TR-HOST-PRG-001
