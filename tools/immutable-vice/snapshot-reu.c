/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary.
 * Compile the pinned REU implementation and attach a read-only accessor
 * in the same translation unit so the stock reader remains the decoder.
 * cc67418cba58e71d8e70fd353e9de47199ad2075 c64/cart/reu.c:868,1628-1684. */
#include "c64/cart/reu.c"
#include "../../native/vice-snapshot-runtime.h"

int vice_reu_copy_snapshot_state(struct vice_snapshot_c64_reu *state, uint8_t *ram, uint32_t capacity)
{
    memset(state, 0, sizeof *state);
    if (!reu_enabled) {
        return 0;
    }
    if (reu_size != 256u * 1024u || reu_ram == NULL || reu_dma_active
        || (reu_ba.enabled && (*reu_ba.cpu_ba & reu_ba.cpu_ba_mask))) {
        return -1;
    }
    if (ram != NULL && capacity < reu_size) {
        return -1;
    }
    state->ram_size = reu_size;
    for (uint16_t index = 0; index < sizeof state->registers; ++index) {
        state->registers[index] = reu_read_without_sideeffects(index);
    }
    state->floating_bus = (uint8_t)floating_bus_value;
    state->irq_asserted = interrupt_get_irq(maincpu_int_status, reu_int_num) != 0;
    if (ram != NULL) {
        memcpy(ram, reu_ram, reu_size);
    }
    return 0;
}
