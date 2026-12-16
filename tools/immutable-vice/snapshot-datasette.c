/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary and ac-c64-native-tape-zero-gap.
 * Add a read-only accessor in the stock datasette translation unit. The stock
 * reader remains responsible for attaching the TAP and restoring its state.
 * cc67418cba58e71d8e70fd353e9de47199ad2075 datasette/datasette.c:879-980,1367-1461. */
#include "datasette/datasette.c"
#include "../../native/vice-snapshot-runtime.h"

#include <errno.h>
#include <string.h>
#include <sys/stat.h>
#include <unistd.h>

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-port-selection.
 * An empty datasette has transport state even when there is no TAP file. */
void vice_datasette_copy_empty_transport(int *motor, int *mode)
{
    *motor = datasette_motor[TAPEPORT_PORT_1] != 0;
    *mode = notape_mode[TAPEPORT_PORT_1];
}

int vice_datasette_copy_snapshot_state(struct vice_snapshot_c64_tape *state, uint8_t *image, uint32_t capacity)
{
    const int port = TAPEPORT_PORT_1;
    const tap_t *tap = current_image[port];
    memset(state, 0, sizeof *state);
    if (!datasette_enabled[port]) {
        return 0;
    }
    /* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-empty-datasette-motor-stop.
     * DATASETTE 1.5 retains these clocks even without a TAP image. */
    alarm_t *alarm = datasette_alarm[port];
    state->alarm_pending = datasette_alarm_pending[port] != 0;
    state->alarm_clock = CLOCK_MAX;
    if (state->alarm_pending) {
        if (alarm == NULL || alarm->pending_idx < 0) {
            return -1;
        }
        state->alarm_clock = alarm->context->pending_alarms[alarm->pending_idx].clk;
    }
    state->motor_stop_clock = motor_stop_clk[port];
    /* 2026-11-28, ac-native-tape-record-write-pin. Keep the loaded write
     * anchor and actual callback latch even when the transport is empty. */
    state->last_write_clock = last_write_clk[port];
    state->last_write_high = last_write_bit[port] != 0;
    if (tap == NULL) {
        return 0;
    }
    if (tap->fd == NULL) {
        return -1;
    }

    int fd = fileno(tap->fd);
    struct stat info;
    if (fstat(fd, &info) != 0 || info.st_size < TAP_HDR_SIZE || info.st_size > UINT32_MAX) {
        return -1;
    }
    state->image_size = (uint32_t)info.st_size;
    if (image != NULL) {
        if (capacity < state->image_size) {
            return -1;
        }
        /* Positional reads preserve the open VICE stream and its read buffer. */
        uint32_t copied = 0;
        while (copied < state->image_size) {
            ssize_t count = pread(fd, image + copied, state->image_size - copied, (off_t)copied);
            if (count < 0 && errno == EINTR) {
                continue;
            }
            if (count <= 0) {
                return -1;
            }
            copied += (uint32_t)count;
        }
    }

    state->pending_gap = datasette_long_gap_pending[port];
    state->elapsed_gap = datasette_long_gap_elapsed[port];
    state->position = tap->current_file_seek_position;
    state->mode = tap->mode;
    state->direction = datasette_last_direction[port];
    state->zero_gap_delay = datasette_zero_gap_delay;
    state->motor = datasette_motor[port] != 0;
    state->read_only = tap->read_only != 0;
    return 0;
}
