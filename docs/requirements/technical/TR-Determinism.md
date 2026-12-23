# TR-Determinism: Determinism Technical Requirement

## Document Information

| Field          | Value                          |
|----------------|--------------------------------|
| Quality Area   | Correctness / Reproducibility  |
| Version        | 0.1.0-draft                    |
| Last Updated   | 2026-11-26                     |

---

## TR-DET-001: Bit-Exact Reproducibility

**ID:** TR-DET-001
**Title:** Bit-Exact Reproducibility Given Same Initial State and Inputs
**Priority:** P0 -- Critical
**Category:** Correctness

### Description

Given the same initial machine state (snapshot) and the same sequence of input events (keyboard, joystick, timing), the emulator shall produce bit-exact identical output (video frames, audio samples, final machine state) across all runs, all platforms, and supported compilation modes (Debug and Release).

### Rationale

Determinism is a foundational requirement for: (1) snapshot-based replay (FR-SNP-003), (2) automated testing against reference outputs, (3) TAS (tool-assisted speedrun) support, (4) networked multiplayer synchronization (future), and (5) bug reproduction.

### Technical Specification

1. **Arithmetic:** The emulation core uses integer arithmetic. Floating-point is permitted for post-SID audio resampling and the pinned VICE C64 and VIC-20 RAM initialization calculation for geometric bit spacing (`log1p`). The latter must produce the pinned integer bit positions for the same input samples and RAM-fill configuration.
2. **No Uninitialized State:** All state variables are explicitly initialized. C64 and VIC-20 RAM start from their pinned VICE base patterns and applies its configured seeded bit flips.
3. **Deterministic Hardware Randomness:** For C64 and VIC-20 behaviors that consume the pinned VICE random stream, use its explicitly seeded PCG algorithm and native draw order. Preserve the exact continuation state in snapshots and replay. Other hardware randomness follows its emulated state (for example, the SID noise LFSR). `System.Random` and unrelated PRNGs remain prohibited in the emulation core.
4. **Deterministic Tick Order:** Devices are ticked in a fixed, documented order within each clock phase. The order does not change based on runtime conditions.
5. **No Thread-Dependent State:** The emulation core runs on a single thread. There are no data races, lock-dependent ordering, or thread-pool scheduling dependencies.
6. **Platform-Independent Arithmetic:** All integer operations produce identical results on x86, x64, and ARM64. No reliance on platform-specific overflow behavior beyond what C# guarantees.

### Acceptance Criteria

1. A "replay determinism" test loads a snapshot, replays 10 million cycles of recorded input, and compares the final state hash: the hash must be identical across 100 consecutive runs.
2. The same test produces identical hashes on Windows x64, Linux x64, macOS ARM64, and Linux ARM64.
3. The same test produces identical hashes for Debug and Release builds.
4. Video frame checksums (CRC32 of raw pixel data) match for every frame between two runs of the same replay.
5. Audio sample checksums match for every audio buffer between two runs of the same replay.
6. Determinism is verified mechanically by the `Category=Determinism` bit-exact replay suites (run by the Nuke `DeterminismTest` target, e.g. `SidDeterminismTests`) plus the cycle-exact lockstep comparison gates against VICE `x64sc` and VSF baselines (Nuke `ParityTest` target).
7. **Pinned VICE random stream:** With identical seed and configuration, C64 startup reproduces pinned x64sc RAM bytes and the ordered hardware-random draws. Warm reset retains RAM and the stream without consuming startup draws. Power cycling applies the pinned RAM fill at the current stream position. Restoring a snapshot and replaying the same inputs reproduces the subsequent draws, reset RAM and observable machine state, including processor-port effects.
8. `ac-stock-c64-vsf-retains-destination-power-context`. On public restore of a stock C64 VSF, load the saved CIA TOD registers, divider and power-alarm deadlines. Standard VICE CIA modules do not contain the process-global PCG state or the mains-period accumulator and pulse index. Retain the destination emulator's existing PCG and both CIAs' mains phases across the load. Different provisional loader state or elapsed host time must yield identical continuation for the same file and destination context. Formats that carry their own PCG state restore it as recorded.

9. `ac-vic20-seeded-power-up-ram`. With the same seed, PAL and NTSC VIC-20 power-up uses the pinned xvic PCG draw order. After the seed warmup, apply the default 10-in-10000 geometric bit flips to the FF/00 alternating pattern in the lower 32768 bytes of physical RAM. Consume the following 16384-byte VFLI initialization draw sequence, even in the standard configuration with VFLI disabled, and clear the upper 32768 bytes. A same-clock power request does not refill RAM or consume those draws again. Retain the seed, stream continuation, and last power-up clock through managed snapshots and rollback; a stock VSF without them retains the destination context. With seed 1, the initial RAM byte at $0338 is $BF and the full physical RAM SHA-256 is 39138BC27B5A4707163AD83EA2D1B5E3643CC8CD22BB49A3C16434D0CEE9FA5B. The first guest read there closes at clock 1129 on both stock models. At the first opcode fetch the PCG continuation is 8307664444608815332. Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, lib.c:962-989,1029-1033; ram.c:179-188,257-342; machine.c:175-192; vic20/vic20mem.c:561-565.

### Verification Method

- `Category=Determinism` replay suites executed by the Nuke `DeterminismTest` target (bit-exact replay checks).
- Lockstep comparison gates against VICE `x64sc` and `.vsf` snapshot baselines (Nuke `ParityTest` target).
- Replay regression tests that compare frame/audio checksums against golden reference files.

### Related FRs

- FR-SNP-003 (Deterministic replay depends on this TR)
- FR-SNP-001 / FR-SNP-002 (Snapshot save/load must be complete for determinism)

### Related TRs

- TR-CYCLE-001 (Cycle accuracy ensures the tick order matches hardware)
- TR-SIMD-001 (SIMD and scalar paths must produce identical results)
- TR-STATE-001 (ACID state transactions ensure consistent snapshots)

### Design Decisions

- SID filter computation uses fixed-point arithmetic (Q16.16) in the emulation core; float conversion happens only at the audio output boundary.
- The frame buffer stores raw pixel indices (palette indices), not RGB values, until the output stage.
- The C64 cold-start reference uses the pinned VICE RAM pattern and seeded bit flips. Retain the initial seed and RAM-fill configuration for from-reset replay, and restore the saved stream state for snapshot replay.
