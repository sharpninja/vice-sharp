/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01/ac-02/ac-03 and
 * ac-native-snapshot-redirected-stdout. Load both pinned runtime libraries in
 * a process whose parent can redirect stdout. Keep both leases open together
 * while probing same-library BUSY and reading their independently pinned VSFs. */
#include <dlfcn.h>
#include <inttypes.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include "vice-snapshot-runtime.h"

struct runtime {
    const char *machine;
    const char *selector;
    const char *library;
    const char *snapshot;
    const char *output;
    const char *ready_device_output;
    int vicii_model;
    unsigned int drive_none;
    void *object;
    void *handle;
    int (*create)(const char *, void **);
    void (*destroy)(void *);
    int (*prepare)(void *, int, unsigned int);
    int (*read_snapshot)(void *, const char *);
    int (*write_snapshot)(void *, const char *);
    int (*read_error)(void);
    uint64_t (*clock)(void *);
    uint16_t (*pc)(void *);
    uint8_t (*a)(void *);
    uint8_t (*x)(void *);
    uint8_t (*y)(void *);
    uint8_t (*sp)(void *);
    uint8_t (*p)(void *);
    uint8_t (*read_bus)(void *, uint16_t);
    int (*ready_devices)(void *, struct vice_snapshot_c64_devices *);
};

/* This test host is Linux-only. POSIX dlsym supports function pointers. */
static int acquire(struct runtime *runtime)
{
    runtime->object = dlopen(runtime->library, RTLD_NOW | RTLD_LOCAL);
    if (runtime->object == NULL) {
        fprintf(stderr, "%s\n", dlerror());
        return -1;
    }
#define BIND(member, symbol) do { \
        runtime->member = (__typeof__(runtime->member))dlsym(runtime->object, symbol); \
        if (runtime->member == NULL) { fprintf(stderr, "%s\n", dlerror()); return -1; } \
    } while (0)
    BIND(create, "vice_machine_try_create_model");
    BIND(destroy, "vice_machine_destroy");
    BIND(prepare, "vice_machine_prepare_snapshot");
    BIND(read_snapshot, "vice_machine_read_snapshot");
    BIND(write_snapshot, "vice_machine_write_snapshot");
    BIND(read_error, "vice_snapshot_last_error");
    BIND(clock, "vice_snapshot_get_clock");
    BIND(pc, "vice_cpu_get_pc");
    BIND(a, "vice_cpu_get_a");
    BIND(x, "vice_cpu_get_x");
    BIND(y, "vice_cpu_get_y");
    BIND(sp, "vice_cpu_get_sp");
    BIND(p, "vice_cpu_get_p");
    if (runtime->ready_device_output != NULL) {
        BIND(read_bus, "vice_machine_read");
        BIND(ready_devices, "vice_snapshot_get_c64_devices");
    }
#undef BIND
    int result = runtime->create(runtime->selector, &runtime->handle);
    printf("VSF_RUNTIME,acquire,%s,%d\n", runtime->machine, result);
    return result == 0 && runtime->handle != NULL ? 0 : -1;
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
 * Keep numeric values and the native physical ranges in the test receipt. */
static int record_ready_devices(struct runtime *runtime)
{
    struct vice_snapshot_c64_devices state;
    if (runtime->ready_devices(runtime->handle, &state) != 0
        || state.cia_timer_clocks[0] != state.cia_timer_clocks[1]
        || state.cia_timer_clocks[0] != state.cia_timer_clocks[2]
        || state.cia_timer_clocks[0] != state.cia_timer_clocks[3]) {
        return -1;
    }
    printf("VSF_READY,VIC,%d,%d,%d,%d,%d,%d,%d,%d,%d,%d,%d,%d,%d,%d,%d,%d\n",
        state.raster_line, state.raster_cycle, state.allow_bad_lines, state.bad_line, state.idle,
        state.prefetch_cycles, state.matrix_index, state.sprite_dma, state.last_phi1, state.last_phi2,
        state.video_counter, state.video_counter_base, state.row_counter, state.refresh_counter,
        state.reg11_delay, state.sprite_display);
    printf("VSF_READY,CIA,%" PRIu64 ",%d,%d,%d,%d\n", state.cia_timer_clocks[0],
        state.cia_timer_pipelines[0], state.cia_timer_pipelines[1],
        state.cia_timer_pipelines[2], state.cia_timer_pipelines[3]);
    uint8_t live_latch = runtime->read_bus(runtime->handle, 0xd402);
    printf("VSF_READY,SID,%d,%" PRIu32 ",%d\n", state.sid_bus_value, state.sid_bus_ttl, live_latch);

    FILE *output = fopen(runtime->ready_device_output, "wb");
    if (output == NULL) {
        return -1;
    }
    int written = fwrite(state.color_ram, sizeof state.color_ram, 1, output) == 1
        && fwrite(state.video_buffer, sizeof state.video_buffer, 1, output) == 1
        && fwrite(state.color_buffer, sizeof state.color_buffer, 1, output) == 1;
    int closed = fclose(output);
    return written && closed == 0 ? 0 : -1;
}

static int run(struct runtime *runtime)
{
    void *busy_handle = runtime->handle;
    int busy = runtime->create(runtime->selector, &busy_handle);
    printf("VSF_RUNTIME,busy,%s,%d\n", runtime->machine, busy);
    if (busy != 1 || busy_handle != NULL
        || runtime->prepare(runtime->handle, runtime->vicii_model, runtime->drive_none) != 0) {
        return -1;
    }

    struct vice_snapshot_c64_devices unloaded;
    if (runtime->ready_devices != NULL && runtime->ready_devices(runtime->handle, &unloaded) != -1) {
        return -1;
    }
    int result = runtime->read_snapshot(runtime->handle, runtime->snapshot);
    int error = runtime->read_error();
    printf("VSF_RUNTIME,read,%s,%d,%d\n", runtime->machine, result, error);
    if (result != 0 || error != 0) {
        return -1;
    }
    printf("VSF_RUNTIME,cpu,%s,%" PRIu64 ",%u,%u,%u,%u,%u,%u\n", runtime->machine,
        runtime->clock(runtime->handle), (unsigned)runtime->pc(runtime->handle),
        (unsigned)runtime->a(runtime->handle), (unsigned)runtime->x(runtime->handle),
        (unsigned)runtime->y(runtime->handle), (unsigned)runtime->sp(runtime->handle),
        (unsigned)runtime->p(runtime->handle));
    if (runtime->ready_devices != NULL && record_ready_devices(runtime) != 0) {
        return -1;
    }
    result = runtime->write_snapshot(runtime->handle, runtime->output);
    printf("VSF_RUNTIME,write,%s,%d\n", runtime->machine, result);
    if (result != 0) {
        return -1;
    }

    runtime->destroy(runtime->handle);
    result = runtime->create(runtime->selector, &runtime->handle);
    printf("VSF_RUNTIME,reacquire,%s,%d\n", runtime->machine, result);
    if (result != 0 || runtime->handle == NULL) {
        return -1;
    }
    runtime->destroy(runtime->handle);
    return 0;
}

int main(int argc, char **argv)
{
    if (argc != 8) {
        return 2;
    }
    struct runtime c64 = {
        .machine = "C64SC", .selector = "c64c", .library = argv[1],
        .snapshot = argv[3], .output = argv[5], .ready_device_output = argv[7],
        .vicii_model = 1, .drive_none = 1
    };
    struct runtime vic20 = {
        .machine = "VIC20", .selector = "vic20", .library = argv[2],
        .snapshot = argv[4], .output = argv[6], .vicii_model = -1
    };
    if (acquire(&c64) != 0 || acquire(&vic20) != 0) {
        return 3;
    }
    return run(&c64) == 0 && run(&vic20) == 0 ? 0 : 4;
}
