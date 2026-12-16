/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export.
 * Compile the pinned rotation source in this translation unit so the accessor
 * uses the exact private VICE types and the same state as the drive.
 * Link this object in place of the stock archive's rotation.o. */
#include <rotation.c>
#include <string.h>
#include "../../native/vice-snapshot-runtime.h"

/* Read live rotation without calling rotation_table_get, which writes the
 * drive's saved snapshot fields, or calling any clocked rotation function.
 * 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-pcr-rotation.
 * Retain the drive inputs used by the next simple write rotation.
 * 2026-11-27, ac-c64-native-c1541-first-port-b-rotation.
 * Copy live complex read circuitry independently of any serialized anchor. */
VICE_SHIM_API int vice_snapshot_get_c64_1541_rotation(void *machine, int unit,
    struct vice_snapshot_c64_1541_rotation *state)
{
    if (state == NULL) {
        return -1;
    }
    struct vice_snapshot_c64_1541_mechanism mechanism;
    const int result = vice_snapshot_get_c64_1541_mechanism(machine, unit, &mechanism);
    if (result != 1) {
        return result;
    }

    const drive_t *drive = diskunit_context[unit]->drives[0];
    const rotation_t *live = &rotation[unit];
    memset(state, 0, sizeof *state);
    state->drive_clock = mechanism.clock;
    state->rotation_clock = live->rotation_last_clk;
    state->attach_clock = drive->attach_clk;
    state->detach_clock = drive->detach_clk;
    state->attach_detach_clock = drive->attach_detach_clk;
    state->accumulator = live->accum;
    state->read_shift = live->last_read_data;
    state->frequency = live->frequency;
    state->speed_zone = live->speed_zone;
    state->bit_count = live->bit_counter;
    state->rpm = drive->rpm;
    state->wobble_factor = drive->wobble_factor;
    state->write_shift = live->last_write_data;
    state->complex_mode = drive->complicated_image_loaded != 0;
    state->write_latch = drive->GCR_write_value;
    state->reference_lead = live->ref_advance;
    state->reference_index = live->cycle_index;
    state->no_flux_counter = live->fr_randcount;
    state->noise_state = live->xorShift32;
    state->ue7_reload = live->ue7_dcba;
    state->ue7 = live->ue7_counter;
    state->uf4 = live->uf4_counter;
    state->so_delay = live->so_delay;
    state->filter_counter = live->filter_counter;
    state->filter_state = live->filter_state;
    state->previous_filter_state = live->filter_last_state;
    state->write_flux = live->write_flux;
    return 1;
}
