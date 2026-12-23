# FR-VIC20: Commodore VIC-20 Functional Requirements

## Document Information

| Field          | Value                          |
|----------------|--------------------------------|
| Subsystem      | VIC-20 architecture            |
| Version        | 0.2.0                          |
| Last Updated   | 2026-08-17                     |
| Iteration      | 2                              |

---

## FR-VIC20-001: VIC-I 6560/6561 display

**ID:** FR-VIC20-001
**Title:** VIC-I (MOS 6560 NTSC / 6561 PAL) video
**Priority:** P0 -- Critical
**Iteration:** 2

### Description

The VIC-20 display is driven by the MOS 6560 (NTSC) or MOS 6561 (PAL) VIC-I chip, not the C64 VIC-II. Slice A may ship a black-frame stub that implements `IVideoChip` so host frame pull does not crash; full raster and character rendering land in later slices.

### Acceptance Criteria

1. A VIC-20 machine exposes a device with role `VideoChip` implementing `IVideoChip`.
2. PAL profile uses 6561 timing: 1_108_405 Hz, 71 cycles/line, 312 lines (VICE `vic20.h`).
3. NTSC profile uses 6560 timing: 1_022_727 Hz, 65 cycles/line, 261 lines (VICE `vic20.h`).
4. Framebuffer contract matches existing host path (BGRA, FrameCompleted).
5. Full character/bitmap/color rendering and on-chip audio are delivered after the stub gate.
6. `ac-vici-light-pen-latches`. On both pinned VIC-20 models, reading $9006 and $9007 returns the independent light-pen X and Y latches. Before a trigger the stock initialized values read $57 and $EA. Guest writes to $9006 and $9007 update the backing register slots while subsequent reads continue to return the latches. An imported VIC-I 0.4 snapshot restores its saved X and Y independently of the backing slots, and rollback restores the preceding latch values. Pinned VICE `cc67418cba58e71d8e70fd353e9de47199ad2075`, `vic20/vic.c:226-232`, `vic20/vic-mem.c:51-76,315-345`, and `vic20/vic-snapshot.c:152-157`.
7. `ac-vici-via1-pa5-pen-schedule`. On the standard VIC-20 joystick or an empty control port, VIA1 effective PA5 drives the VIC-I light pen because the device's unshifted digital bit 5 reads high. Joystick Fire grounds the mapped VIA input when PA5 is an input but does not itself schedule the pen. A write driving PA5 low through VIA1 PRA, PRA without handshake, or DDRA schedules the VIC-I pen at current CPU clock plus one. A release changes the held level without canceling that scheduled pulse. Keep VICE's once-per-frame latch and late-last-line X extra rule. Native undump restores the pen independently and must not synthesize a new pulse. Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 vic20/vic20via1.c:119-145,224-251, joyport/joystick.c:704-707, core/viacore.c:676-695, vic20/vic.c:358-407.

8. `ac-vici-native-raster-register-counter`. On VIC-20 native restore and continued clocks, reads and peeks of $9003/$9004 expose the pinned VIC-I CPU raster number, with its low bit in $9003 bit 7 and remaining bits in $9004. PAL uses the unshifted board clock. NTSC uses CPU source clock plus 37, including the noninterlaced line-261 half-line, top-field wrap at adjusted line 263, and bottom-field line 262 for the first 33 adjusted cycles followed by line zero. Rollback restores the preceding readout and its field origin. Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 vic20/vic-mem.c:225-289,335-338,348-351, vic20/victypes.h:67-83, vic20/vic20.h:34-66 and vic20/vic-cycle.c:168-185.
9. `ac-vici-native-unpainted-raster-span`. On VIC-I native resume, an unblanked visible line with zero fetched columns retains its prior draw-bank bytes between the display boundaries and paints the closed borders. A blank line paints its full physical width. The pinned NTSC draw-buffer witness with bytes 3, 5, 6, 4 before raster row 76 retains 3 and changes the adjacent three bytes to 7. Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075 raster/raster-line.c:203-212,400-415,653-679 and vic20/vic-draw.c:194-201. Covered by `Public_restore_preserves_both_vic_i_draw_banks_and_their_write_pointer` and its mock gate.

### Traceability

- **Interfaces:** `IVideoChip`, `IMachineProfile`
- **Test Suite:** `Vic20SkeletonTests`, later `VicChipTests`. `Vic20VideoTests.Light_pen_reads_use_latches_separate_from_register_writes` and the PAL/NTSC `Vic20NativeSnapshotStagingTests` cases cover criterion 6.

- Criterion 8 maps to `Vic20NativeSnapshotStagingTests.Restored_raster_registers_match_pinned_xvic_counter`, `Native_raster_register_observations_reject_wrong_counter_and_row_bits`, and the rollback probe in `Restored_interlace_fields_continue_at_the_pinned_xvic_raster`.

---

## FR-VIC20-002: VIC-20 memory map and expansions

**ID:** FR-VIC20-002
**Title:** VIC-20 base memory map and RAM expansions
**Priority:** P0 -- Critical
**Iteration:** 2

### Description

Unexpanded VIC-20 has 5KB base RAM (1KB system at $0000-$03FF, 4KB user at $1000-$1FFF), character ROM at $8000, I/O at $9000, color RAM at $9400, BASIC at $C000, KERNAL at $E000. Expansions (3K/8K/16K/24K/32K) map into BLK regions.

### Acceptance Criteria

1. After reset with official ROMs, BASIC is readable at $C000 and KERNAL at $E000.
2. Character ROM is readable at $8000.
3. Base RAM regions accept read/write at $0000-$03FF and $1000-$1FFF.
4. Expansion configurations are selectable via profile/resources (later slice).
5. Open-bus and I/O window rules match VICE for validated address ranges.
6. `ac-vici-fetch-physical-open-bus`. For VIC-I matrix and glyph fetches with VFLI disabled, the bus reads the byte from character ROM at $8000-$8FFF or physical base RAM at $0000-$03FF and $1000-$1FFF. At $9400-$97FF the byte equals the physical color-RAM cell at that address. In every other region, including BLK0 when installed for the CPU, the byte is the old video data latch AND ($F0 OR the old video color latch). Each fetch reads the color cell at $9400 plus the low ten bits of the actual fetch address, then replaces both video latches and leaves the CPU data latch unchanged. Pinned VICE `cc67418cba58e71d8e70fd353e9de47199ad2075`, `vic20/vic-cycle.c:224-255,293-311`.
7. `ac-blk0-open-video-bus`. On PAL and NTSC with BLK0 uninstalled and no cartridge mapping, CPU reads at $0400-$0FFF return the current VIC-I video data latch, copy it to the CPU latch, and refresh the video high latch from physical color RAM indexed by the low ten address bits. Peeks return video data without changing either latch. CPU writes drive both data latches without changing the video high latch or backing RAM. Enabled BLK0 RAM and the other unmapped expansion blocks retain their distinct mappings. Pinned VICE `cc67418cba58e71d8e70fd353e9de47199ad2075`, `vic20/vic20mem.c:224-254,351-363`, `vic20/vic20mem.h:79-90`.
8. `ac-cpu-video-latch-refresh`. PAL and NTSC CPU reads of base or expanded video-bus RAM and character ROM drive both byte latches with the read byte and refresh the video high latch from physical color RAM indexed by the low ten address bits. An unclaimed I/O0, I/O2, or I/O3 read returns the CPU data latch, copies it to the video data latch, and samples the same color cell. CPU writes to these video-bus ranges drive both data latches while retaining the video high latch. Peeks at RAM, character ROM, and unclaimed I/O leave all latches unchanged. Pinned VICE `cc67418cba58e71d8e70fd353e9de47199ad2075`, `vic20/vic20mem.c:115-153,210-220`, `vic20/vic20io.c:323-330,355-395`, `vic20/vic20mem.h:79-90`.

### Traceability

- **Interfaces:** `IBus`, `IArchitectureDescriptor`
- **Test Suite:** `Vic20SkeletonTests`, later `Vic20MemoryExpansionTests`. `Vic20VideoTests.Video_fetch_uses_physical_regions_and_its_own_open_bus` maps criterion 6 to both video standards. `Vic20OpenBlockZeroTests` covers criterion 7. `Vic20CpuVideoBusTests` covers criterion 8.

---

## FR-VIC20-003: VIA1/VIA2 integration

**ID:** FR-VIC20-003
**Title:** VIC-20 dual VIA 6522 wiring
**Priority:** P0 -- Critical
**Iteration:** 2

### Description

The VIC-20 uses two shared `Via6522` instances (one chip implementation, board wiring only in Architectures): VIA1 at $9110 (typically NMI path) and VIA2 at $9120 (typically IRQ path). No C1541-specific assumptions may live in the shared VIA chip.

### Acceptance Criteria

1. Machine builds with two `Via6522` devices registered on the bus at $9110 and $9120 (16-byte windows).
2. VIA1 and VIA2 are clocked and reset with the machine.
3. Shared `Via6522` source contains no VIC-20 or 1541 board glue (ARCH-CHIPGLUE-001).
4. Keyboard, joystick, and RESTORE wiring land in later slices without forking the chip.

5. `ac-vic20-live-via-timer1-interrupt`. On PAL and NTSC VIC-20, deliver the VIA1 Timer 1 interrupt to NMI and the VIA2 Timer 1 interrupt to IRQ with the source timestamp used by xvic. A Timer 1 high-byte store at source clock C loads the latch L and schedules the zero alarm at C+1+L. Deliver the enabled Timer 1 source with timestamp C+2+L, preserving the edge for CPU admission. The paired six-count one-shot observations latch either source at clock 55. Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, core/viacore.c:748-760,1306-1341; vic20/vic20via1.c:89-92; vic20/vic20via2.c:70-76.

### Traceability

- **Interfaces:** `Via6522`, FR-VIA-001..005
- **Test Suite:** `Vic20SkeletonTests`, later VIA keyboard tests

---

## FR-VIC20-004: VIC-20 keyboard matrix

**ID:** FR-VIC20-004
**Title:** VIC-20 keyboard matrix via VIA ports
**Priority:** P1 -- Important
**Iteration:** 2

### Description

Keyboard scanning uses VIA port lines (not CIA). Host key events map through a VIC-20 matrix type.

### Acceptance Criteria

1. Key press/release is visible to software scanning the matrix through VIA ports.
2. Matrix layout matches VICE VIC-20 VKM / hardware mapping for the default layout.
3. Disabled until wiring slice; skeleton builds without requiring host keyboard.
4. `ac-via2-joy-right-selects-column-seven`. On the VIC-20, with VIA2 Port A configured as inputs, joystick Right clears bit 7 in the effective VIA2 Port B column select before scanning the reverse keyboard matrix. With no keys pressed, Right alone leaves VIA2 Port A inputs at FF and reads PB7 low. A pressed row-2 column-7 key with unselected Port B reads Port A FB only while Right selects that column. Releasing Right or disconnecting the joystick restores the ordinary column scan. The stock VIA2 Port B read still pulls bit 7 low directly for Right and respects the VIA direction/output merge. Pinned VICE `cc67418cba58e71d8e70fd353e9de47199ad2075`, `vic20/vic20via2.c:173-218`.

### Traceability

- **Test Suite:** `Vic20KeyboardTests`. `Joystick_right_selects_keyboard_column_seven` covers criterion 4, including release, disconnect and checkpoint restoration.

---

## FR-VIC20-005: VIC-20 expansion cartridges and persistence

**ID:** FR-VIC20-005
**Title:** VIC-20 FE3, Ultimem, and Mega-Cart runtime behavior
**Priority:** P1 -- Important
**Iteration:** 2

### Description

The supported VIC-20 expansion set attaches through the architecture cartridge path. FE3 MODE_FLASH follows the AM29F040B TYPE_B command and erase timing model. Writable cartridge state survives detach through host-managed atomic write-back.

### Acceptance Criteria

1. FE3, Ultimem, Mega-Cart, and standard BLK images mount into their documented address regions.
2. FE3 byte programming uses AND semantics; sector/chip erases complete only after the 50 / 1,000,000 / 8,000,000 VICE cycle budgets, including busy status and sector suspend/resume behavior.
3. Dirty FE3 and Ultimem flash images are returned for write-back, and dirty Mega-Cart NVRAM is returned separately.
4. Detach persists dirty state with a same-directory temporary file and atomic replacement without modifying clean images.
5. The machine builds and boots without a cartridge attached.

### Traceability

- **TR:** TR-VIC20-FLASH-001
- **Test Suite:** `Flash040EraseLatencyTests`, `Vic20ExpansionCartTests`, `UltimemParityTests`, `MegaCartParityTests`, `MediaServiceHostVic20ExpansionTests`

---

## FR-VIC20-006: Default drive 8 is Commodore 1540

**ID:** FR-VIC20-006
**Title:** VIC-20 default unit 8 drive model is 1540
**Priority:** P0 -- Critical
**Iteration:** 2

### Description

Historical VIC-20 kits shipped with the 1540. ViceSharp VIC-20 sessions default drive unit 8 to `DriveModel.C1540` and DOS ROM `dos1540-325302+3-01.bin`. C64 sessions keep default 1541. Users may still select 1541/1541-II later.

### Acceptance Criteria

1. `Vic20MachineProfile.DefaultDriveModel` is `DriveModel.C1540` for all standard VIC-20 profiles.
2. Topology / host attach for drive 8 uses 1540 DOS ROM name when following profile defaults.
3. C64 profiles are unchanged (default 1541).
4. Tests pin the Vic20 default to 1540.

### Traceability

- **Interfaces:** `DriveModel`, `C1541ViceRomNames.Dos1540`
- **Test Suite:** `Vic20SkeletonTests`

---

## FR-VIC20-SOUND-001: VIC-I sound generation

**ID:** FR-VIC20-SOUND-001
**Title:** Deterministic VIC-I sound and live PCM delivery
**Priority:** P1 -- Important
**Iteration:** 2

### Description

Writes to VIC-I sound registers update the managed sound engine. Machine execution advances the engine with the emulation clock and delivers fixed-size PCM16 mono batches without allocating on the silent register-write hot path.

### Acceptance Criteria

1. VIC-I sound register writes update the corresponding managed oscillator state.
2. Equal initial state and writes produce byte-identical PCM batches across managed runs.
3. Focused silence and tone batches are byte-identical to native xvic.
4. Live hosts receive 256-sample batches through the configured audio backend.
5. Silent `Mos6561.Store` calls allocate no managed memory after warmup.

### Traceability

- **TR:** TR-VIC20-SOUND-001
- **Test Suite:** `Vic20SoundLockstep`, `Vic20AudioWiringTests`

---

## FR-PRF-005 cross-reference

Profile selection for VIC-20 is also specified under `FR-Machine-Profiles.md` (`FR-PRF-005`). Iteration 2 owns delivery of that profile.
