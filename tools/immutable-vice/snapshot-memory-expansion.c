/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-memhacks-readout.
 * Compile each pinned expansion in its own translation unit. Inspect the
 * live selector and registration data instead of replaying guest I/O. */
#include <string.h>
#include "../../native/vice-snapshot-runtime.h"

#if defined(VICE_SHARP_MEMEXP_PIA)
#include <c64/c64_256k.c>

const uint8_t *vice_snapshot_copy_c64_256k(struct vice_snapshot_c64_memory_expansion *state)
{
    if (!c64_256k_enabled || c64_256k_ram == NULL) {
        return NULL;
    }
    const uint8_t registers[] = { c64_256k_DDA, c64_256k_PRA, c64_256k_CRA,
        c64_256k_DDB, c64_256k_PRB, c64_256k_CRB };
    const uint8_t segments[] = { (uint8_t)c64_256k_segment0, (uint8_t)c64_256k_segment1,
        (uint8_t)c64_256k_segment2, (uint8_t)c64_256k_segment3 };
    memcpy(state->pia_registers, registers, sizeof registers);
    memcpy(state->cpu_segments, segments, sizeof segments);
    state->length = 0x40000;
    state->cia_bank = (uint8_t)cia_vbank;
    state->io_base = c64_256k_device.start_address;
    return c64_256k_ram;
}
#elif defined(VICE_SHARP_MEMEXP_PLUS60)
#include <c64/plus60k.c>

const uint8_t *vice_snapshot_copy_plus60k(struct vice_snapshot_c64_memory_expansion *state)
{
    if (!plus60k_enabled || plus60k_ram == NULL) {
        return NULL;
    }
    state->length = 0xf000;
    state->io_base = vicii_d040_list_item != NULL ? 0xd040 : 0xd100;
    state->reg = plus60k_reg;
    return plus60k_ram;
}
#elif defined(VICE_SHARP_MEMEXP_PLUS256)
#include <c64/plus256k.c>

const uint8_t *vice_snapshot_copy_plus256k(struct vice_snapshot_c64_memory_expansion *state)
{
    if (!plus256k_enabled || plus256k_ram == NULL) {
        return NULL;
    }
    state->length = 0x40000;
    state->io_base = vicii_d100_device.start_address;
    state->reg = plus256k_reg;
    state->video_bank = (uint8_t)plus256k_video_bank;
    state->low_bank = (uint8_t)plus256k_low_bank;
    state->high_bank = (uint8_t)plus256k_high_bank;
    state->write_protected = plus256k_protected != 0;
    return plus256k_ram;
}
#endif
