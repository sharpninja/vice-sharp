# Phase F Linux gate regressions

The pinned VICE revision is `cc67418cba58e71d8e70fd353e9de47199ad2075`.

These pending QBrain criteria map the merged-revision regressions to the corresponding test cases.

## `FR-VIC-010/ac-sprite-idle-fetch-ram`

For MOS6569 and MOS8565, an inactive sprite uses the current bank RAM byte at $3FFF for its middle data lane without advancing the sprite memory counter, as defined by pinned viciisc/vicii-fetch.c vicii_fetch_idle and vicii_fetch_sprite_dma_1. Authenticate both $00 and $10 at the following pointer gate and through typed restore, and verify that active DMA then replaces the retained byte on its source clock.

Test coverage is in `C64VicIiSpriteFetchPhaseTests and C64VicIiSpriteResetTests.Real_board_retains_native_sprite_reset_state`.

## `TR-LOCKSTEP-VSF-001/ac-c1541-mapped-branch-closing-clock`

For all eight 1541 branch opcodes, use the mapped drive clock to check the not-taken, same-page and both crossing paths. Verify the ordered reads, successor PC and fetch clock, unchanged registers, and same-page-only interrupt delay from the pinned drivecpu.c inclusion of 6510core.c BRANCH.

Test coverage is in `C64BranchBusContractTests.Drive_branch_bus_matches_pinned_branch_macro`.

## `TR-LOCKSTEP-VSF-001/ac-c1541-inc-abs-rollback-closing-clock`

For INC absolute on the 1541, checkpoint after the fourth drive clock completes the data read and after the fifth completes the dummy write. A failed native apply restores the saved clock, CPU and bus state. Resume the original pending writes on the next drive clocks without replaying a completed store, matching pinned 6510core.c INC.

Test coverage is in `C1541CpuRollbackTests.Failed_restore_resumes_the_saved_rmw_phase`.

## `TR-LOCKSTEP-VSF-001/ac-vic20-ready-mapped-fetch-observer`

On stock PAL and NTSC VIC-20 READY restore, run the public restored session in the same mapped instruction-fetch mode as the physical xvic trace. Require all seven ordered mapped KERNAL reads at closing gates 100003 through 100009, no writes, and the original C-bus data latch. The translated fetch mode has a separate contract and does not emit those mapped operand reads.

Test coverage is in `Vic20NativeSnapshotStagingTests.Public_ready_restore_installs_the_1540_checkpoint and Mock_ready_host_fetches_reject_missing_and_grouped_reads`.

## `TR-LOCKSTEP-VSF-001/ac-vic20-fsdrive-two-clock-trap`

In restored VIC-20 FSDRIVE filename cases on PAL and NTSC, enter the LISTEN, OPEN and SEND KERNAL traps through a translated register import after startup. The first fetch clock retains the trap PC and completion of the second clock transfers to $EEB2, matching pinned vic20/vic20.c and 6510dtvcore.c JAM_02. Verify the original cursor, byte-update, saturation and rollback outcomes after executing these entry points.

Test coverage is in `Vic20NativeSnapshotStagingTests.Stages_the_pinned_xvic_board_and_launch_fields and Mos6502LdaSourceContractTests.Vic20_installed_serial_trap_uses_only_the_translated_Kernal_view`.

## `TR-SYS-SCHED-001/ac-standalone-peripheral-clock-lifecycle`

Attaching standalone machines with ordinary architecture descriptors preserves the exact 2:3 clock ratio and the one-cycle PAL C64/1541 drift bound. Reset clears the attached clocks. Detaching a machine stops only its clock advancement.

Test coverage is in `SystemCoordinatorTests.TwoMachines_AdvanceAtIndependentRates_CleanRatio, TwoMachines_PalC64Plus1541_DriftsByAtMostOneCycle, Reset_ZeroesHostCycles_AndResetsAllMachines, Detach_StopsAdvancing_DetachedMachineOnly`.

## `TR-SYSTEM-CORE-001/ac-vic20-startup-thousand-steps`

From stock VIC-20 initialization at clock six, the first three steps close at 7, 8 and 7 across the queued reset. One thousand total steps end at 1004, preserving the two reset epochs and their clock rebase.

Test coverage is in `Vic20SkeletonTests.Vic20Machine_FirstThousandCycles_DoNotThrow_AndAdvanceClock`.

## `TR-DET-001/ac-vic20-same-clock-reset-preserves-base-ram`

A VIC-20 power request at the same clock as its initial RAM fill preserves distinct guest writes at $1000 and $1001. Subsequent reads from the uninstalled 3K window retain the CPU data-latch behavior, and BASIC remains mapped. Pinned machine.c machine_powerup guards the fill with the saved clock.

Test coverage is in `Vic20MemoryMapTests.UnexpandedMachine_Reset_DoesNotApplyC64InitPattern`.

## `FR-RUNTIME-TAPE-002/ac-vic20-pcr-motor-alarm-board-clock`

After stock startup, PAL and NTSC VIA1 PCR motor transitions schedule their alarms 32000 cycles from the current board clock. A repeated off transition preserves the pending stop and an on transition cancels that stop without moving the initial alarm. The selected falling pulse asserts VIA2 CA1 alone. Pinned vic20via1.c store_pcr and datasette/datasette.c MOTOR_DELAY.

Test coverage is in `DatasetteBuilderIntegrationTests.Vic20_Datasette_Follows_Pcr_Sense_And_Falling_Ca1`.

## `FR-VIC20-SOUND-001/ac-vic20-post-startup-live-pcm`

After the VIC-20 startup resets, program volume and an enabled VIC-I tone over the mapped bus. During twenty PAL frames, the configured host backend receives the live 44.1 kHz stream with a varying waveform from that VIC-I device.

Test coverage is in `Vic20AudioWiringTests.ArchitectureBuilder_WithAudioBackend_StreamsVicISamples`.

## `FR-VIC20-005/ac-vic20-fe3-post-startup-sector-erase`

After the stock startup cartridge reset, issue the mapped FE3 sector erase unlock sequence. Advancing the owning VIC-20 clock through the timeout and sector erase budget returns the erased byte in the write-back image. Pinned vic20/cart/finalexpansion.c and core/flash040core.c.

Test coverage is in `Vic20ExpansionCartTests.ExpansionCartPort_Fe3EraseAdvancesWithMachineClock`.

## `TEST-ARCH-CHIPGLUE-001/ac-shared-via-board-clock-binding`

The common VIA accepts the Timer 1 source clock through a generic callback. Keep VIC-20 clock-binding and board provenance in its owning architecture adapter and preserve the shared-core machine-marker audit.

Test coverage is in `ChipGlueBoundaryTests.SharedVia6522Core_DoesNotContainDriveOrMachineGlue`.
