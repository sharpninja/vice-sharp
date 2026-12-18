# FR-Storage-Tape: Tape / Datasette Functional Requirements

## Document Information

| Field          | Value                          |
|----------------|--------------------------------|
| Subsystem      | Storage / Datasette            |
| Version        | 0.1.0-draft                    |
| Last Updated   | 2026-05-13 |

---

## FR-TAP-001: Datasette Motor Control

**ID:** FR-TAP-001
**Title:** Datasette Motor Control
**Priority:** P1 -- Important
**Iteration:** 2

### Description

The Commodore Datasette tape drive motor is controlled by bit 3 of the 6510 I/O port ($0001). The motor is active-low (writing 0 turns the motor on). The motor has a spin-up delay before tape movement begins and a mechanical inertia effect.

### Acceptance Criteria

1. Bit 3 of $0001 controls the motor: 0 = motor on, 1 = motor off.
2. The motor spin-up delay (approximately 0.5 seconds on real hardware) is modeled.
3. The tape position advances only when the motor is running and spin-up is complete.
4. The PLAY button state (bit 4 of $0001, cassette sense) must be active (low) for the motor to engage.
5. Motor state changes are reflected in the `ITapeUnit.MotorState` property.
6. Audio output from the tape (when connected to SID EXT IN) is modeled.

### Source References

- `native/vice/vice/doc/vice.texi`: disk/tape image handling, tape settings, tape resources, and TAP file behavior.

### Traceability

- **Interfaces:** `ITapeUnit`
- **Test Suite:** `DatasetteMotorTests`, `MotorSpinUpTests`, `CassetteSenseTests`

---

## FR-TAP-002: TAP Format Support (v0, v1 and v2 native behavior)

**ID:** FR-TAP-002
**Title:** TAP File Format Support (v0, v1 and v2 native behavior)
**Priority:** P1 -- Important
**Iteration:** 2

### Description

Read and write TAP behavior matches the pinned VICE block decoder and live datasette. TAP v0 uses one byte per pulse. TAP v1 and v2 can encode a long pulse with a three-byte extension. The selected machine determines live halfwave behavior.

### Acceptance Criteria

1. `ac-01`. For nonzero TAP bytes, the block decoder returns pulse units. The live datasette uses the byte times eight before applying its timing resources.
2. `ac-02`. A v0 zero consumes one byte. The block decoder returns 256 pulse units. The live datasette uses `DatasetteZeroGapDelay` and its timing adjustments. Following bytes remain independent pulses.
3. `ac-03`. For a v1 or v2 zero, cover complete, truncated and all-zero three-byte little-endian extensions. The v2 block decoder combines two halfwaves. The live behavior follows the selected machine.
4. The TAP header (magic bytes, version, platform, video standard, data length) is validated on load.
5. Tape images can be mounted and unmounted at runtime via `ITapeUnit.Mount()`/`ITapeUnit.Eject()`.
6. Writing to TAP format captures the pulse timing from emulated writes.
7. The platform byte in the header distinguishes C64, VIC-20, and C16/Plus4 tapes.
8. `ac-v1-live-extension-cursor`. For regular C64 and VIC-20 playback of a TAP v1 pulse stream, a zero marker plus three little-endian bytes advances the position by four only after all three bytes are available. A nonzero decoded interval uses that exact value. An all-zero extension consumes the same four bytes and uses the saved DatasetteZeroGapDelay, including a configured zero interval that ends pulse scheduling. A missing extension byte produces no gap and leaves the position at the zero marker on repeated reads. The next complete pulse starts at the next byte after the extension. Source pin cc67418cba58e71d8e70fd353e9de47199ad2075 datasette/datasette.c:503-533,603-629,810-826.
9. `ac-v0-default-live-adjacent-bytes`. On the regular C64 live playback path at the default zero-gap setting, TAP v0 bytes `00 40 1F 00` produce four consecutive gaps of 2500, 512, 248 and 2500 cycles. The fifth read reaches end of tape. VICE reads each zero and each following byte independently in `datasette/datasette.c:503-533`.

### Source References

- `native/vice/vice/doc/vice.texi`: disk/tape image handling, tape settings, tape resources, and TAP file behavior.
- Pinned VICE `cc67418cba58e71d8e70fd353e9de47199ad2075` implements the block path in `tape/tap.c:389` and the live path in `datasette/datasette.c:503`.

### Traceability

- **Interfaces:** `ITapeUnit`, `ITapCodec`
- **Boundary:** FR-HOST-002 exposes TAP mount/eject/status through the host service.
- **Test Suite:** `TapV0ReadTests`, `TapV1ReadTests`, `TapWriteTests`, `TapHeaderValidationTests`
- `TapImageTests.Mock_live_v1_extension_and_cursor` and `Live_v1_extension_and_cursor` use the same assertions for timing, following-byte alignment, and repeated reads of a truncated pulse.
- `StorageRuntimeTests.Tap_V0_ZeroConsumesOneByteAndUsesDefaultGap` checks all four live v0 gaps and end of tape for `ac-v0-default-live-adjacent-bytes`.

---

## FR-TAP-003: Tape Read Timing

**ID:** FR-TAP-003
**Title:** Cycle-Accurate Tape Read Timing
**Priority:** P1 -- Important
**Iteration:** 2

### Description

Tape reading relies on the CIA1 Timer A or the FLAG pin to measure the time between pulses from the datasette. The Kernal tape routine uses Timer A in one-shot mode to measure pulse widths and classify them as short, medium, or long pulses for data decoding.

### Acceptance Criteria

1. Each pulse from the tape triggers the FLAG input on CIA1 (directly connected to the cassette read line).
2. The time between pulses is measured by CIA1 Timer A and/or by CIA1 FLAG interrupts.
3. Standard Commodore encoding uses three pulse widths: short (352 cycles TAP value $30), medium (512 cycles TAP value $42), and long (672 cycles TAP value $56).
4. The standard Commodore tape header (FOUND marker), data blocks, and checksums are readable.
5. Tape reading at normal speed produces identical results to real hardware.
6. The timing accuracy supports both PAL and NTSC system clock rates.

### Source References

- `native/vice/vice/doc/vice.texi`: disk/tape image handling, tape settings, tape resources, and TAP file behavior.

### Traceability

- **Interfaces:** `ITapeUnit`, `IClockedDevice`
- **Test Suite:** `TapeReadTimingTests`, `PulseWidthClassificationTests`, `TapeDataDecodingTests`

---

## FR-TAP-004: Tape Write Support

**ID:** FR-TAP-004
**Title:** Tape Write Support
**Priority:** P2 -- Enhancement
**Iteration:** 3

### Description

The emulator shall support writing data to tape images via the datasette write line. The write signal from the VIA/CIA generates pulses that are recorded to the TAP file with correct timing.

### Acceptance Criteria

1. The tape write line output generates pulses whose timing is captured.
2. Written pulses are stored in TAP format with correct timing values.
3. The standard Commodore SAVE routine produces valid tape data.
4. Writes can be appended to existing TAP files or written to new files.
5. The record interlock (RECORD + PLAY buttons) must be engaged for writes.

### Source References

- `native/vice/vice/doc/vice.texi`: disk/tape image handling, tape settings, tape resources, and TAP file behavior.

### Traceability

- **Interfaces:** `ITapeUnit`
- **Test Suite:** `TapeWriteTests`, `TapWriteFormatTests`

---

## FR-TAP-005: Turbo Loader Compatibility

**ID:** FR-TAP-005
**Title:** Turbo Tape Loader Compatibility
**Priority:** P2 -- Enhancement
**Iteration:** 3

### Description

Many commercial C64 programs used turbo tape loaders that employ faster pulse encoding than the standard Commodore format. The emulator shall support turbo loaders by providing accurate tape read timing down to individual clock cycles.

### Acceptance Criteria

1. Turbo loaders using shorter pulse widths than standard (down to approximately 160 cycles per pulse) function correctly.
2. Common turbo formats (Novaload, Biturbo, Turbotape, Cyberload, Pavloda) load successfully.
3. Custom pulse encoding schemes are supported through accurate pulse-level emulation.
4. The CIA FLAG input timing is accurate to 1 system clock cycle.
5. Half-wave and full-wave detection methods both work correctly.
6. Multi-speed loaders (that change pulse rates mid-load) are supported.

### Source References

- `native/vice/vice/doc/vice.texi`: disk/tape image handling, tape settings, tape resources, and TAP file behavior.

### Traceability

- **Interfaces:** `ITapeUnit`
- **Test Suite:** `TurboLoaderTests`, `ShortPulseTimingTests`, `MultiSpeedLoaderTests`
