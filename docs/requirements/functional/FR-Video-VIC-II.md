# FR-Video-VIC-II: VIC-II Video Chip Functional Requirements

## Document Information

| Field          | Value                          |
|----------------|--------------------------------|
| Subsystem      | Video (MOS 6569 VIC-II)        |
| Version        | 0.1.0-draft                    |
| Last Updated   | 2026-05-21 |

---

## FR-VIC-001: Raster Engine and Timing

**ID:** FR-VIC-001
**Title:** Raster Engine with PAL/NTSC Timing
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

The VIC-II raster engine shall generate video output with cycle-accurate timing for both PAL (6569, 312 lines, 63 cycles/line) and NTSC (6567, 263 lines, 65 cycles/line) variants. The raster counter, raster interrupt, and display/idle state transitions shall match real hardware timing.

### Acceptance Criteria

1. PAL variant generates 312 raster lines with 63 CPU cycles per line (504 pixels per line).
2. NTSC variant generates 263 raster lines with 65 CPU cycles per line (520 pixels per line).
3. The raster counter ($D011 bit 7 + $D012) increments once per raster line.
4. A raster interrupt fires when the raster counter matches the value set in $D011/$D012.
5. The raster interrupt triggers at cycle 0 of the matching line (PAL) with a 1-cycle acknowledge latency.
6. The display window begins at line 51 (PAL) and ends at line 250.
7. Display/idle state transitions occur at the correct cycles within each line.
8. A light-pen high-to-low transition latches the current raster X position and
   low raster line into `$D013`/`$D014`, sets the light-pen interrupt latch,
   and re-arms only at the frame boundary.
9. `ac-pal-raster-irq-source-gate`. For an enabled PAL raster compare with other interrupt sources inactive, the VIC-II sets the raster and master IRQ bits in $D019 and asserts the physical IRQ on cycle 0 of the matching raster line. The IRQ source stamp is the board clock of that same closing gate. The preceding gate is inactive and the following gate retains that stamp while the IRQ remains asserted. Verify on the MOS6569 and MOS8565 against pinned VICE.
10. `ac-pal-raster-register-source-slot`. On the source-ordered C64 PAL board, a CPU read of $D012 returns the low byte of the VIC-II raster counter at the CPU source clock. $D011 bit 7 returns the high raster bit at that same clock, with bits 6-0 unchanged. A read in the source slot before cycle 0 closes sees the preceding raster line. A read in the next slot sees the new line. Verify the ordinary line boundary and the $FF-to-$100 transition on MOS6569 and MOS8565 against pinned VICE.

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.
- VICE `cc67418cba58e71d8e70fd353e9de47199ad2075`, `src/viciisc/vicii-cycle.c:467–473` and `src/viciisc/vicii-irq.c:46–62,116–121`. Raster compare triggers the IRQ in the current VIC tick and forwards that clock to the CPU interrupt controller.
- `src/viciisc/vicii-mem.c:491-511` returns the current raster counter. `src/viciisc/vicii-cycle.c:447-461` advances the line inside the closing VIC tick.

### Traceability

- **Interfaces:** `IVideoChip`, `IClockedDevice`
- **Test Suite:** `RasterTimingTests`, `PalNtscVariantTests`, `RasterInterruptTests`, `VicIILightPenTests`
- **Raster IRQ regression:** `TR-CYCLE-001`, `TEST-VIC-001`, and `C64VicPhaseOrderTests.Staged_vic_asserts_the_irq_when_the_matching_raster_gate_closes`. The test checks the preceding, matching, and following gates on both PAL variants. Its mock companion rejects a deferred line, an early source stamp, and a missing master IRQ bit.
- **Raster read regression:** `TEST-VIC-001` and `C64VicPhaseOrderTests.Staged_cpu_reads_the_live_raster_registers_on_both_sides_of_the_line_boundary` cover the actual CPU transfers around both line transitions.

---

## FR-VIC-002: Character Display Modes

**ID:** FR-VIC-002
**Title:** Character Display Modes (Standard, Multicolor, ECM)
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

The VIC-II shall support all three character display modes: Standard Character Mode, Multicolor Character Mode, and Extended Color Mode (ECM). Character data is fetched from the screen matrix and character generator according to the configured VIC bank and pointers.

### Acceptance Criteria

1. Standard mode displays 40x25 characters using 8x8 pixel character cells with 2 colors (background + foreground from Color RAM).
2. Multicolor character mode (MCM bit set) displays 4x8 double-wide pixel characters with up to 4 colors per cell when color nybble bit 3 is set.
3. Extended Color Mode (ECM bit set) allows 4 background colors selected by the upper 2 bits of the screen code, limiting the character set to 64 characters.
4. ECM + MCM combination is invalid for visible graphics output and renders as color 0, but x64sc still derives the hidden foreground/priority bit from the underlying character pixel: hires character one-bits when Color RAM bit 3 is clear, and multicolor character pairs %10/%11 when Color RAM bit 3 is set.
5. Screen matrix base and character generator base are controlled by $D018.
6. Character data fetch timing (c-access and g-access) occurs at the correct cycles per line.
7. `ac-pal-matrix-cursor-retains-exhausted-column`. On MOS6569 and MOS8565 in PAL text mode, the 40th active graphics fetch advances the video-matrix cursor from 39 to 40 on raster cycle 54. Hold 40 through the end of that raster line and the first 13 clocks of the next line. Reset the cursor to zero on the next VC update at zero-based raster cycle 13, in the same clock that reloads VC from VCBASE.
8. `ac-ecm-background-color-lookup`. For ordinary Extended Color Mode (ECM set, BMM and MCM clear) on the MOS6569 and MOS8565, each background pixel carries the symbolic color register `$D021` through `$D024` selected by screen-code bits 7-6. Resolve through the color lookup pipeline. A guest write to that register is staged on the next draw and applied by the following draw. For eight consecutive background pixels in that affected draw, the MOS6569 emits the prior lookup color at pixel 0, the MOS8565 emits the grey-dot value `$0F` at pixel 0, and both emit the new lookup color at pixels 1-7. `TEST-VIC-001` binds these observations in `VicExtendedColorPipelineTests`. Pinned VICE `viciisc/vicii-draw-cycle.c:131-222` and `:585-663` defines the selector and model timing.

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.
- `native/vice/vice/src/viciisc/vicii-draw-cycle.c`: invalid ECM character-mode `colors[]` entries map visible output to `COL_NONE`, while `draw_graphics()` keeps `pixel_pri = px & 0x2` for sprite priority and collision handling.
- Pinned VICE `viciisc/vicii-fetch.c:264-270` increments VMLI without masking. `viciisc/vicii-cycle.c:541-548` clears VMLI on the PAL VC update. `viciisc/vicii-chip-model.c` specifies the closing raster slots on the PAL variants.

### Traceability

- **Interfaces:** `IVideoChip`
- **Test Suite:** `StandardCharModeTests`, `MulticolorCharModeTests`, `EcmModeTests`, `InvalidModeTests`

---

## FR-VIC-003: Bitmap Display Modes

**ID:** FR-VIC-003
**Title:** Bitmap Display Modes (Standard, Multicolor)
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

The VIC-II shall support Standard Bitmap Mode and Multicolor Bitmap Mode. In bitmap modes, the display is a 320x200 (standard) or 160x200 (multicolor, double-wide pixels) bitmap with color data from the screen matrix and Color RAM.

### Acceptance Criteria

1. Standard bitmap mode (BMM=1, MCM=0) displays 320x200 pixels; each 8x8 cell has a foreground/background pair from the screen matrix byte.
2. Multicolor bitmap mode (BMM=1, MCM=1) displays 160x200 double-wide pixels; each 4x8 cell uses up to 4 colors from screen matrix, Color RAM, and background register.
3. The bitmap base address is selected by bit 3 of $D018 (either $0000 or $2000 relative to VIC bank).
4. BMM + ECM combination is invalid for visible graphics output and renders as color 0, but x64sc still derives the hidden foreground/priority bit from the underlying standard-bitmap one-bits.
5. BMM + MCM + ECM combination is invalid for visible graphics output and renders as color 0, but x64sc still derives the hidden foreground/priority bit from multicolor bitmap pairs %10/%11.
6. Bitmap data fetch timing matches hardware (g-access reads bitmap data instead of character generator).

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.
- `native/vice/vice/src/viciisc/vicii-draw-cycle.c`: invalid ECM bitmap-mode `colors[]` entries map visible output to `COL_NONE`, while `draw_graphics()` keeps `pixel_pri = px & 0x2` for sprite priority and collision handling.

### Traceability

- **Interfaces:** `IVideoChip`
- **Test Suite:** `StandardBitmapModeTests`, `MulticolorBitmapModeTests`, `InvalidModeCombinationTests`

---

## FR-VIC-004: Sprite Engine

**ID:** FR-VIC-004
**Title:** Sprite Engine (8 Hardware Sprites)
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

The VIC-II shall emulate all 8 hardware sprites with correct positioning, priority, expansion, and multicolor capabilities. Each sprite is 24x21 pixels (standard) or 12x21 double-wide pixels (multicolor) and can be independently expanded 2x horizontally and/or vertically.

### Acceptance Criteria

1. Eight sprites (0-7) are independently positionable via $D000-$D010.
2. Sprite enable register ($D015) controls which sprites are displayed.
3. Sprite X-expansion ($D01D) doubles horizontal size; Y-expansion ($D017) doubles vertical size.
4. Multicolor mode ($D01C) per sprite uses 3 shared colors + 1 individual color.
5. Sprite data pointers are read from screen matrix + $03F8-$03FF (relative to VIC bank).
6. Sprite-to-background priority is controlled by $D01B per sprite.
7. Sprite display priority follows the rule: lower-numbered sprites appear in front of higher-numbered sprites.

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.

### Traceability

- **Interfaces:** `IVideoChip`, `ISpriteUnit`
- **Test Suite:** `SpriteDisplayTests`, `SpriteExpansionTests`, `SpriteMulticolorTests`, `SpritePriorityTests`

---

## FR-VIC-005: Sprite Collision Detection

**ID:** FR-VIC-005
**Title:** Sprite Collision Detection
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

The VIC-II shall detect sprite-to-sprite and sprite-to-background collisions and report them through the collision registers and optional interrupt generation.

### Acceptance Criteria

1. Sprite-sprite collision register ($D01E) sets a bit for each sprite involved in a collision with another sprite.
2. Sprite-background collision register ($D01F) sets a bit for each sprite that overlaps non-background pixels.
3. Collision registers are latched -- they retain set bits until read, at which point they are cleared.
4. Reading the collision register clears it atomically.
5. Collision interrupt (if enabled in $D01A) fires when a new collision is detected.
6. In multicolor mode, the "transparent" color (bit pattern %00) does not trigger collisions.
7. Expanded sprites use the expanded pixel area for collision detection.
8. Invalid ECM display-mode pixels that render as color 0 still participate in sprite priority and sprite-background collision when the x64sc hidden foreground/priority bit is set.

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.
- `native/vice/vice/src/viciisc/vicii-draw-cycle.c`: `draw_graphics()` writes the per-pixel priority buffer from `px & 0x2`; sprite/background priority and collision code consume that buffer even when the selected color entry is `COL_NONE`.

### Traceability

- **Interfaces:** `IVideoChip`, `ISpriteUnit`
- **Test Suite:** `SpriteCollisionTests`, `CollisionRegisterLatchTests`, `CollisionInterruptTests`

---

## FR-VIC-006: Badline Handling and DMA Stealing

**ID:** FR-VIC-006
**Title:** Badline Handling and CPU DMA Cycle Stealing
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

A "badline" occurs when the lower 3 bits of the raster counter match the Y-scroll value ($D011 bits 0-2) and the display is enabled. During a badline, the VIC-II steals 40 CPU cycles (plus 3 setup cycles) to fetch character pointers from the screen matrix (c-access). The CPU is halted during these stolen cycles.

### Acceptance Criteria

1. Badline condition triggers when (raster_line & 7) == (d011 & 7) and display is enabled, within the display window (lines 48-247).
2. During a badline, the VIC-II performs 40 c-accesses to read the screen matrix.
3. The CPU is halted for 40-43 cycles during a badline (3 setup cycles + 40 character fetch cycles).
4. Sprite DMA stealing occurs independently: each enabled sprite steals 2 cycles per line (p-access + s-access pattern).
5. Sprite and badline DMA can overlap, with sprite DMA taking priority.
6. The cycle at which the CPU is first halted for a badline is deterministic and occurs at cycle 15 of the raster line.

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.

### Traceability

- **Interfaces:** `IVideoChip`, `IClockedDevice`
- **Test Suite:** `BadlineDetectionTests`, `DmaStealingTimingTests`, `CpuHaltTests`

---

## FR-VIC-007: Border Behavior and Open Borders

**ID:** FR-VIC-007
**Title:** Border Behavior Including Open Border Tricks
**Priority:** P1 -- Important
**Iteration:** 2

### Description

The VIC-II border unit shall accurately emulate both the main border (top/bottom) and side borders (left/right), including the ability to "open" borders using well-known VIC tricks (toggling the RSEL/CSEL bits at specific raster positions).

### Acceptance Criteria

1. With RSEL=1 (25 rows), the upper border ends at line 51 and lower border begins at line 251.
2. With RSEL=0 (24 rows), the upper border ends at line 55 and lower border begins at line 247.
3. With CSEL=1 (40 columns), side borders are at pixels 24-343.
4. With CSEL=0 (38 columns), side borders are at pixels 31-334.
5. Opening the top/bottom border: if RSEL is cleared before the border comparison line and set after, the vertical border flip-flop is not set, allowing sprites to display in the border area.
6. Opening the side borders: toggling CSEL at the correct cycle prevents the horizontal border flip-flop from being set.
7. On PAL x64sc timing, the horizontal border clear check occurs at cycle 17 when CSEL=1 and cycle 18 when CSEL=0; the horizontal border set check occurs at cycle 57 when CSEL=1 and cycle 56 when CSEL=0.
8. Changing CSEL from 1 to 0 at cycle 56 skips the right-border set check for that line, leaving the side border open until the next line's border checks.
9. Border color is set by $D020; background color by $D021.
10. Closed vertical or side borders mask sprite output in the border area; sprites are visible in border pixels only when the corresponding border flip-flop is open.
11. Sprite-background visibility and collision checks treat closed border pixels as border pixels, not as foreground character or bitmap pixels.
12. `ac-live-frame-preserves-border-pixels`. For each completed PAL raster line, the visible frame presents all 384 pixels from the sequencer after graphics, sprite, border and palette composition. Display mode and enabled sprites do not change the selected draw-buffer window. A sequenced open-border pixel retains its resolved color, and a sequenced closed-border pixel retains the border color at that pixel, including when $D020 changes later in the line. Verify on MOS6569 and MOS8565.
13. `ac-pal-guest-color-store-draw-stage`. On the PAL MOS6569 and MOS8565, a guest store to D020-D02E updates the readable color register and queues a color value. The next draw uses the previous lookup, then transfers the queued value to the draw stage. The following draw applies that value before resolving pixels. In the stock palette window at MAINCPU 3310 and PC $810E, a D021 store of $02 is in the draw stage, the D021 lookup remains $03, and the last eight resolved pixels are $07 $03 $07 $03 $03 $07 $03 $07. At 3312 the lookup is $02.
14. `ac-pal-draw-buffer-line-wrap`. On both PAL models the 520-byte VIC-II draw buffer persists at raster rollover. The next line resets the cursor on cycle 1 and overwrites only the eight pixels drawn at that cycle. At MAINCPU 3340 on line 53 cycle 1, the cursor is 8 and the tail beyond that cursor retains the raw stock bytes from the preceding line.
15. `ac-pal-vertical-border-latches-at-wrap`. On both PAL models with RSEL set, the live and next vertical border latches are both clear on line 250 before the lower-border transition. At MAINCPU 15813 on line 251 cycle 0, the live and next latches are both set. The same timed transition is observable on the first line after native restore.
16. `ac-pieces-of-light-border-write-schedule`. Load the committed Pieces of Light MOS8565 snapshot at MAINCPU clock 2216541978 through the public snapshot service. In the following 58,968 clocks, match all 93 physical $D020 writes in order against pinned x64sc, including each source clock and written byte. An omitted, extra, shifted, or changed write fails.

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.
- `native/vice/vice/src/viciisc/vicii-draw-cycle.c`: `colors[]` and `draw_graphics()` define the VICE x64sc display-mode color routing for standard text, multicolor text, extended color, invalid modes, and foreground priority.
- `native/vice/vice/src/viciisc/vicii-cycle.c`: vertical and horizontal border flip-flop checks.
- `native/vice/vice/src/viciisc/vicii-chip-model.c`: PAL x64sc `ChkBrdL1`, `ChkBrdL0`, `ChkBrdR0`, and `ChkBrdR1` cycle-table entries.
- `native/vice/vice/src/vicii/vicii-mem.c`: RSEL/CSEL edge timing behavior around border comparisons.
- Pinned x64sc `viciisc/vicii-draw-cycle.c:541-575,671-687` composites border pixels after sprites and before color resolution. `viciisc/vicii-draw.c:71,91` selects the normal PAL visible window from the completed buffer.

### Traceability

- **Interfaces:** `IVideoChip`
- **Related FRs:** `FR-VIC-004`, `FR-VIC-005`, `FR-VIC-010`
- **Test Requirements:** `TEST-VIC-001`, `TEST-VICE-001/ac-pieces-of-light-border-write-schedule`
- **Test Suite:** `VicIIBorderFlipFlopTests`, `VideoRendererTests`, `VideoSurfaceIntegrationTests`, `OpenBorderTrickTests`, `RselCselTimingTests`, `C64NativeRasterScheduleTests`
- **Live frame regression:** `VicLiveFrameCompositionTests.Live_frame_keeps_the_composited_border_and_sprite_pixels` exercises the full resolved raster line on both PAL variants and retains its per-pixel border colors.

---

## FR-VIC-008: FLI / AFLI Support

**ID:** FR-VIC-008
**Title:** Flexible Line Interpretation (FLI) Support
**Priority:** P1 -- Important
**Iteration:** 2

### Description

The emulator shall support Flexible Line Interpretation (FLI) and Advanced FLI (AFLI) techniques, which exploit badline forcing to change the character pointer base every raster line, enabling more than the normal 8 unique character colors per 8-pixel-tall cell.

### Acceptance Criteria

1. Forcing a badline every line (by changing Y-scroll each line) triggers a new c-access fetch each raster line.
2. The 3-cycle "FLI bug" (gray pixels at the left of each line due to the VIC-II not having fetched character data yet) is accurately reproduced.
3. Changing $D018 (VIC memory pointers) during specific cycles of a raster line takes effect for subsequent fetches on that line.
4. AFLI mode (combining FLI with bitmap mode) is supported.
5. The CPU cycle-accurate timing of the bank switch and pointer changes matches VICE x64sc behavior.

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.
- `native/vice/vice/src/viciisc/vicii-draw-cycle.c`: `colors[]` and `draw_graphics()` define standard and multicolor bitmap color routing from bitmap data, screen matrix nibbles, Color RAM, and `$D021`.

### Traceability

- **Interfaces:** `IVideoChip`
- **Test Suite:** `FliTests`, `FliBugTests`, `AfliTests`

---

## FR-VIC-009: VIC-II Bank Switching

**ID:** FR-VIC-009
**Title:** VIC-II Bank Switching (See also FR-MEM-004)
**Priority:** P0 -- Critical
**Iteration:** 1

### Description

The VIC-II address generation shall correctly translate 14-bit VIC addresses (0-$3FFF) into the 16-bit system address space by prepending the bank selection bits from CIA2 Port A. Character ROM overlay detection shall occur within the VIC address translation.

### Acceptance Criteria

1. The VIC-II generates 14-bit addresses ($0000-$3FFF) that are offset by the bank base.
2. Character ROM overlay at VIC addresses $1000-$1FFF is active only in banks 0 and 2.
3. When the bank changes mid-frame, subsequent VIC-II fetches use the new bank immediately.
4. Sprite data fetches respect the active bank.
5. Bitmap data fetches respect the active bank.

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.
- `native/vice/vice/src/viciisc/vicii-draw-cycle.c`: `draw_graphics()` and the mode pipeline define the per-pixel display-mode timing and color-routing behavior that FLI/AFLI slices must preserve while forcing badlines and pointer changes.

### Traceability

- **Interfaces:** `IVideoChip`, `IVicBankSelector`
- **Test Suite:** `VicAddressTranslationTests`, `MidFrameBankSwitchTests`

---

## FR-VIC-010: Sprite Multiplexing DMA Timing

**ID:** FR-VIC-010
**Title:** Sprite Multiplexing DMA Timing
**Priority:** P1 -- Important
**Iteration:** 2

### Description

The VIC-II sprite DMA shall be emulated with sub-cycle accuracy to support sprite multiplexing techniques. Each sprite's DMA pattern (p-access for pointer, s-access for data) occurs at specific cycles on each raster line. Software sprite multiplexers rely on exact knowledge of when these cycles occur.

### Acceptance Criteria

1. Each sprite's p-access and s-access cycles are table-driven by the active VIC-II model and must not be inferred from sprite number alone.
2. For PAL x64sc timing, VICE table cycles are sprites 3-7 at 1/2, 3/4, 5/6, 7/8, and 9/10; sprites 0-2 at 58/59, 60/61, and 62/63. In vice-sharp `CurrentCycle` / `RasterX` terms these normalize to sprites 3-7 at 0/1, 2/3, 4/5, 6/7, and 8/9; sprites 0-2 at 57/58, 59/60, and 61/62.
3. The CPU is halted according to the VICE BA/DMA mask for the matching sprite access slots. For PAL x64sc, sprites 3-7 consume their early-line p-/s-access slots after `sprite_dma` is latched on the prior late-line checks, so their BA lead covers the previous line's final cycles and the following line's first cycles.
4. `$D015` enable bits and sprite Y registers are sampled by VICE `check_sprite_dma` at PAL public cycles 55 and 56, which normalize to vice-sharp cycles 54 and 55. Once `sprite_dma` is latched, later `$D015` clears do not cancel the already-active DMA/BA window.
5. Disabling a sprite (clearing its bit in $D015) before both sprite-DMA check cycles prevents its DMA from occurring.
6. Re-enabling a sprite and setting its Y-position before a matching line's sprite-DMA checks triggers the applicable BA/data slots; missing those checks waits until a later line whose low raster byte matches the sprite Y value.
7. The exact cycle positions for each sprite's DMA match the VICE x64sc reference.
8. `ac-reset-phi1-seeded-ram` For the pinned VICE seed-1 reset fixture on PAL MOS6569R3 and MOS8565, the PHI1 latch at closing raster coordinate 0:10 reflects the bank-resolved RAM byte at `$3FFF`. That byte is `$00` in the retained native cold, warm, and power-cycle captures. Resuming each reset state from a ViceSharp snapshot preserves that exact PHI1 result.
9. `ac-reset-phi2-bus-latch` On MOS6569R3 and MOS8565, the PHI2 bus latch starts at $00 on a newly initialized VIC-II. The VIC-II reset routine retains the current latch value, and the end of a VIC-II cycle sets it to $FF. At the captured board reset boundary 0:6, cold start reads $00 and warm reset and power cycle read $FF after the departing cycle closes. The same values survive restoring the corresponding ViceSharp snapshots.

### Source References

- `native/vice/vice/doc/vice.texi`: video settings, C64/C128 VIC-II features, display mode, border, raster, and palette behavior.
- `native/vice/vice/src/viciisc/viciitypes.h`: `VICII_PAL_CYCLE(c)` maps public PAL cycle numbers to zero-based internal cycles.
- `native/vice/vice/src/viciisc/vicii-cycle.c`: `check_sprite_dma` samples `$D015` and sprite Y at PAL public cycles 55/56, latches `sprite_dma`, and uses that latch for later BA/data DMA until sprite MC base completion clears it.
- `native/vice/vice/src/viciisc/vicii-chip-model.c`: per-model sprite DMA fetch tables.
- `native/vice/vice/src/viciisc/vicii-fetch.c`: sprite pointer/data fetch operations.
- The seed-1 reset capture reports `PHI1_REFRESH` at 0:10. The refresh counter starts at `$FF`, and `vicii_fetch_refresh` reads `$3F00 + refresh_counter` through the normal PHI1 bank mapping. See `viciisc/vicii-chip-model.h`, `viciisc/vicii-cycle.c`, and `viciisc/vicii-fetch.c` in the pinned source.
- The PHI2 latch comes from the zero-initialized VIC-II state in `viciisc/vicii.c`. That file's reset routine retains the latch. Register stores write it in `viciisc/vicii-mem.c` and the closing cycle supplies `$FF` in `viciisc/vicii-cycle.c`.

### Traceability

- **Interfaces:** `IVideoChip`, `ISpriteUnit`
- **Related FRs:** `FR-VIC-004`, `FR-VIC-006`, `FR-VIC-007`
- **Technical Requirement:** `TR-CYCLE-001`
- **Test Requirement:** `TEST-VIC-001`, `TEST-X64SC-LOCKSTEP-001`
- **Test Suite:** `VicIISpriteDmaTests`, `VicIISpriteDmaStallTests`, `X64ScVariantLockstepTests`, `SpriteDmaTimingTests`, `SpriteMultiplexTests`, `SpriteDmaCycleTests`, `C64VicIiFirstGateTests`
