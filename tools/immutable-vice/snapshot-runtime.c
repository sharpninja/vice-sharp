/* External VICE snapshot ABI. Link to the PIC stock object set for one
 * machine and hide VICE globals from other linked machines.
 * 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01/ac-02/ac-03 and
 * ac-native-snapshot-redirected-stdout. Use stock startup and snapshot
 * calls (main.c, init.c, machine.h) before starting any CPU worker.
 * 2026-11-26, TR-VSFLOCKSTEP-RESUME-001 ac-01. Apply the saved model and
 * drive preconditions before the pinned reader runs. */
#include "vice.h"
#include "alarm.h"
#include "archdep.h"
#include "archdep_set_openmp_wait_policy.h"
#include "archdep_tick.h"
#include "attach.h"
#include "cartridge.h"
#include "drive/drive.h"
#include "drive/drivetypes.h"
#include "gfxoutput.h"
#include "gcr.h"
#include "init.h"
#include "interrupt.h"
#include "joyport/joyport.h"
#include "lib.h"
#include "log.h"
#include "machine.h"
#include "main.h"
#include "maincpu.h"
#include "mem.h"
#include "resources.h"
#include "screenshot.h"
#include "snapshot.h"
#include "sysfile.h"
#include "tapeport.h"
#include "video.h"
#include "via.h"

#ifdef VICE_SHARP_SNAPSHOT_XVIC
#include "drive/driveimage.h"
#include "vic20/vic20.h"
#include "vic20/vic20memrom.h"
#include "vic20/vic20model.h"
#include "vic20/victypes.h"
#include "videoarch.h"
#include "viewport.h"
uint8_t vice_vic20_snapshot_host_iec_pulls(void);
#else
#include "c64/c64.h"
#include "c64/c64-memory-hacks.h"
#include "c64/c64mem.h"
#include "c64/c64memrom.h"
#include "c64/c64model.h"
#include "c64/c64pla.h"
#include "cia.h"
#include "core/ciatimer.h"
#include "joyport/joystick.h"
#include "keyboard.h"
#include "mainc64cpu.h"
#include "sid/sid.h"
#include "sid/sid-snapshot.h"
#include "viciisc/vicii-mem.h"
#include "viciisc/viciitypes.h"
#endif

#include "../../native/vice-snapshot-runtime.h"

#ifndef VICE_SHARP_SNAPSHOT_XVIC
/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary. Read the REC without IO2 access. */
int vice_reu_copy_snapshot_state(struct vice_snapshot_c64_reu *state, uint8_t *ram, uint32_t capacity);
const uint8_t *vice_snapshot_copy_c64_256k(struct vice_snapshot_c64_memory_expansion *state);
const uint8_t *vice_snapshot_copy_plus60k(struct vice_snapshot_c64_memory_expansion *state);
const uint8_t *vice_snapshot_copy_plus256k(struct vice_snapshot_c64_memory_expansion *state);
#endif
/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Read the loaded datasette. */
/* 2026-11-27, ac-02. The xvic reader restores the same first-port Datasette. */
int vice_datasette_copy_snapshot_state(struct vice_snapshot_c64_tape *state, uint8_t *image, uint32_t capacity);
void vice_datasette_copy_empty_transport(int *motor, int *mode);

#include <stdatomic.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static atomic_flag create_gate = ATOMIC_FLAG_INIT;
static _Atomic(void *) active;
static int init_state;

/* 2026-11-28, TR-LOCKSTEP-VSF-001/ac-native-snapshot-log-channel.
 * The linked runtime shares its host's output streams. Route the stock log
 * text to stderr even during startup, before VICE resource configuration. */
int __wrap_archdep_default_logger(const char *level, const char *text)
{
    return fprintf(stderr, "%s%s\n", level, text) < 0 || fflush(stderr) == EOF ? -1 : 0;
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-board-rom.
 * 2026-11-28, ac-c64-native-board-rom. The stock readers overwrite process
 * globals. Restore the model's ROMs before the next singleton lease. */
static bool rom_baseline_saved;
static uint8_t rom_baseline[0x5000];
static uint8_t trap_rom_baseline[0x2000];
#ifdef VICE_SHARP_SNAPSHOT_XVIC
#define SNAPSHOT_KERNAL_ROM vic20memrom_kernal_rom
#define SNAPSHOT_BASIC_ROM vic20memrom_basic_rom
#define SNAPSHOT_CHARACTER_ROM vic20memrom_chargen_rom
#define SNAPSHOT_TRAP_ROM vic20memrom_kernal_trap_rom
#else
#define SNAPSHOT_KERNAL_ROM c64memrom_kernal64_rom
#define SNAPSHOT_BASIC_ROM c64memrom_basic64_rom
#define SNAPSHOT_CHARACTER_ROM mem_chargen_rom
#define SNAPSHOT_TRAP_ROM c64memrom_kernal64_trap_rom
#endif

static void copy_board_roms(uint8_t *rom)
{
    memcpy(rom, SNAPSHOT_KERNAL_ROM, 0x2000);
    memcpy(rom + 0x2000, SNAPSHOT_BASIC_ROM, 0x2000);
    memcpy(rom + 0x4000, SNAPSHOT_CHARACTER_ROM, 0x1000);
}

static void prepare_model_roms(int model)
{
    if (rom_baseline_saved) {
        memcpy(SNAPSHOT_KERNAL_ROM, rom_baseline, 0x2000);
        memcpy(SNAPSHOT_BASIC_ROM, rom_baseline + 0x2000, 0x2000);
        memcpy(SNAPSHOT_CHARACTER_ROM, rom_baseline + 0x4000, 0x1000);
        memcpy(SNAPSHOT_TRAP_ROM, trap_rom_baseline, 0x2000);
    }
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    vic20model_set(model);
#else
    c64model_set(model);
#endif
    copy_board_roms(rom_baseline);
    memcpy(trap_rom_baseline, SNAPSHOT_TRAP_ROM, 0x2000);
    rom_baseline_saved = true;
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02/ac-03. Device readout requires
 * a successful load on the current lease. A failed read discards that boundary. */
struct snapshot_lease {
    bool loaded;
#ifndef VICE_SHARP_SNAPSHOT_XVIC
    bool sid_loaded;
    sid_snapshot_state_t sid;
#endif
};

#ifndef VICE_SHARP_SNAPSHOT_XVIC
static _Thread_local struct snapshot_lease *loading_snapshot;

void __real_sid_state_write(unsigned int channel, sid_snapshot_state_t *state);

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-sid-export-preserves-restored-latch.
 * Observe the state passed from the stock reader to the stock SID writer.
 * reSID's read_state() performs live POT/OSC/ENV reads and overwrites the
 * original bus value and lifetime (resid/sid.cc:380-389).
 * 2026-11-27, ac-c64-native-resid-voice-state. Retain the complete primary
 * write input for later read-only export while the loaded lease is paused. */
void __wrap_sid_state_write(unsigned int channel, sid_snapshot_state_t *state)
{
    __real_sid_state_write(channel, state);
    if (loading_snapshot != NULL && channel == 0) {
        loading_snapshot->sid_loaded = true;
        loading_snapshot->sid = *state;
    }
}
#endif

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-native-snapshot-redirected-stdout.
 * With redirected stdout, log.c:745-768 requires the non-color buffer.
 * Set the same resource as the stock command-line +logcolorize option. */
static int initialize_runtime(void)
{
    static char program[] = "vice-sharp-snapshot";
    int argc = 1;
    char *argv[] = { program, NULL };
    const char *data = getenv("VICESHARP_ROM_PATH");
    if (data == NULL || data[0] == '\0') {
        data = getenv("VICE_DATA_PATH");
    }
    if (data == NULL || data[0] == '\0') {
        return 0;
    }

    console_mode = true;
    default_settings_requested = true;
    help_requested = false;
    video_disabled_mode = false;
    archdep_set_openmp_wait_policy();
    lib_init();
    log_set_limit_early(LOG_LIMIT_STANDARD);
    if (archdep_init(&argc, argv) != 0) {
        return 0;
    }
    tick_init();
    maincpu_early_init();
    machine_setup_context();
    drive_setup_context();
    machine_early_init();
    sysfile_init(machine_name);
    return init_resources() >= 0 && init_cmdline_options() >= 0
        && gfxoutput_early_init((int)help_requested) >= 0
        && gfxoutput_resources_init() >= 0 && gfxoutput_cmdline_options_init() >= 0
        && screenshot_cmdline_options_init() >= 0 && resources_set_defaults() >= 0
        && resources_set_string("Directory", data) >= 0
        && resources_set_string("SoundDeviceName", "dummy") >= 0
        && resources_set_int("LogColorize", 0) >= 0
        && log_init() >= 0 && video_init() >= 0 && init_main() >= 0;
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Resolve only the managed
 * factory's closed model selectors against the pinned machine constants. */
static int find_model(const char *selector)
{
    static const struct { const char *name; int model; } models[] = {
#ifdef VICE_SHARP_SNAPSHOT_XVIC
        { "vic20", VIC20MODEL_VIC20_PAL }, { "vic20ntsc", VIC20MODEL_VIC20_NTSC },
        { "vic21", VIC20MODEL_VIC21 }, { "vic1001", VIC20MODEL_VIC1001 }
#else
        { "c64", C64MODEL_C64_PAL }, { "c64c", C64MODEL_C64C_PAL },
        { "c64old", C64MODEL_C64_OLD_PAL }, { "c64ntsc", C64MODEL_C64_NTSC },
        { "c64cntsc", C64MODEL_C64C_NTSC }, { "c64oldntsc", C64MODEL_C64_OLD_NTSC },
        { "paln", C64MODEL_C64_PAL_N }, { "sx64pal", C64MODEL_C64SX_PAL },
        { "sx64ntsc", C64MODEL_C64SX_NTSC }, { "pet64pal", C64MODEL_PET64_PAL },
        { "pet64ntsc", C64MODEL_PET64_NTSC }, { "ultimax", C64MODEL_ULTIMAX },
        { "c64gs", C64MODEL_C64_GS }, { "c64jap", C64MODEL_C64_JAP }
#endif
    };
    if (selector == NULL) {
        return -1;
    }
    for (size_t i = 0; i < sizeof models / sizeof models[0]; ++i) {
        if (strcmp(selector, models[i].name) == 0) {
            return models[i].model;
        }
    }
    return -1;
}

#ifdef VICE_SHARP_SNAPSHOT_XVIC
/* 2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-gcr-lease-isolation.
 * The stock GCR snapshot reader installs tracks without a disk_image_t.
 * The filesystem detach has nothing to detach in that case. Invoke the
 * stock true-drive detach while acquiring the next private lease. */
static void detach_previous_raw_gcr(void)
{
    for (unsigned int unit = 0; unit < NUM_DISK_UNITS; ++unit) {
        for (unsigned int drive = 0; drive < NUM_DRIVES; ++drive) {
            drive_t *mechanism = diskunit_context[unit]->drives[drive];
            if (mechanism->image == NULL && mechanism->GCR_image_loaded && !mechanism->P64_image_loaded) {
                drive_image_detach(NULL, unit + 8, drive);
            }
        }
    }
}
#endif

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Report BUSY immediately if
 * any caller holds the singleton or is already initializing this library. */
VICE_SHIM_API int vice_machine_try_create_model(const char *selector, void **machine)
{
    if (machine == NULL) {
        return VICE_CREATE_INIT_FAILED;
    }
    *machine = NULL;
    int model = find_model(selector);
    if (model < 0) {
        return VICE_CREATE_INVALID_MODEL;
    }
    if (atomic_flag_test_and_set_explicit(&create_gate, memory_order_acquire)) {
        return VICE_CREATE_BUSY;
    }

    int result = VICE_CREATE_BUSY;
    if (atomic_load(&active) == NULL) {
        if (init_state == 0) {
            init_state = initialize_runtime() ? 1 : -1;
        }
        if (init_state < 0) {
            result = VICE_CREATE_INIT_FAILED;
        } else {
            struct snapshot_lease *handle = calloc(1, sizeof *handle);
            result = VICE_CREATE_OUT_OF_MEMORY;
            if (handle != NULL) {
                file_system_detach_disk_all();
#ifdef VICE_SHARP_SNAPSHOT_XVIC
                detach_previous_raw_gcr();
#endif
                cartridge_detach_image(-1);
                prepare_model_roms(model);
                atomic_store(&active, handle);
                *machine = handle;
                result = VICE_CREATE_OK;
            }
        }
    }
    atomic_flag_clear_explicit(&create_gate, memory_order_release);
    return result;
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Release exactly the owned lease. */
VICE_SHIM_API void vice_machine_destroy(void *machine)
{
    if (machine != NULL && atomic_compare_exchange_strong(&active, &machine, NULL)) {
        free(machine);
    }
}

static int owns_machine(void *machine)
{
    return machine != NULL && atomic_load(&active) == machine;
}

/* 2026-11-26, TR-VSFLOCKSTEP-RESUME-001 ac-01. The input adapter
 * determines the machine-specific restore prerequisites from the envelope. */
VICE_SHIM_API int vice_machine_prepare_snapshot(void *machine, int vicii_model, unsigned int drive_none_mask)
{
    if (!owns_machine(machine) || (drive_none_mask & ~15u) != 0) {
        return -1;
    }
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    if (vicii_model != -1) {
        return -1;
    }
#else
    if (vicii_model != -1 && resources_set_int("VICIIModel", vicii_model) < 0) {
        return -1;
    }
#endif
    for (unsigned int unit = 0; unit < 4; ++unit) {
        if ((drive_none_mask & (1u << unit))
            && resources_set_int_sprintf("Drive%uType", DRIVE_TYPE_NONE, 8 + unit) < 0) {
            return -1;
        }
    }
    return 0;
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. Preserve VICE's return code;
 * an optional module lookup cannot report an error on a successful restore. */
VICE_SHIM_API int vice_machine_read_snapshot(void *machine, const char *path)
{
    if (!owns_machine(machine)) {
        return -1;
    }
    struct snapshot_lease *lease = machine;
    lease->loaded = false;
    if (path == NULL) {
        return -1;
    }
#ifndef VICE_SHARP_SNAPSHOT_XVIC
    lease->sid_loaded = false;
    loading_snapshot = lease;
#endif
    int result = machine_read_snapshot(path, 0);
#ifndef VICE_SHARP_SNAPSHOT_XVIC
    loading_snapshot = NULL;
#endif
    if (result == 0) {
        snapshot_set_error(SNAPSHOT_NO_ERROR);
        lease->loaded = true;
    }
    return result;
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. Invoke the stock snapshot writer. */
VICE_SHIM_API int vice_machine_write_snapshot(void *machine, const char *path)
{
    return owns_machine(machine) && path != NULL ? machine_write_snapshot(path, 0, 0, 0) : -1;
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-tracks.
 * Use the existing shim attachment contract with the stock paused runtime. */
VICE_SHIM_API int vice_machine_attach_disk(void *machine, unsigned int unit, unsigned int drive, const char *path)
{
    if (!owns_machine(machine) || !((struct snapshot_lease *)machine)->loaded || path == NULL
        || unit < 8 || unit >= 8 + NUM_DISK_UNITS || drive > 1) {
        return -1;
    }
    return file_system_attach_disk(unit, drive, path);
}

VICE_SHIM_API int vice_snapshot_last_error(void) { return snapshot_get_error(); }
VICE_SHIM_API uint64_t vice_snapshot_get_clock(void *machine) { return owns_machine(machine) ? maincpu_clk : 0; }

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary. Expose only a successful paused load. */
VICE_SHIM_API int vice_snapshot_get_c64_reu(void *machine, struct vice_snapshot_c64_reu *state,
                                         uint8_t *ram, uint32_t capacity)
{
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    (void)machine;
    (void)state;
    (void)ram;
    (void)capacity;
    return -1;
#else
    if (!owns_machine(machine) || state == NULL || !((struct snapshot_lease *)machine)->loaded) {
        return -1;
    }
    return vice_reu_copy_snapshot_state(state, ram, capacity);
#endif
}

#ifndef VICE_SHARP_SNAPSHOT_XVIC
/* 2026-11-27, ac-c64-native-memhacks-readout. Include the effective VIC-II
 * RAM pointer: the logical +256K video selector alone cannot restore it. */
static int32_t memory_expansion_video_base(const uint8_t *bank, const uint8_t *ram, uint32_t length)
{
    if (bank == mem_ram) {
        return -1;
    }
    uintptr_t offset = (uintptr_t)bank - (uintptr_t)ram;
    return offset < length ? (int32_t)offset : -2;
}

VICE_SHIM_API int vice_snapshot_get_c64_memory_expansion(void *machine,
    struct vice_snapshot_c64_memory_expansion *state, uint8_t *ram, uint32_t capacity)
{
    const struct snapshot_lease *lease = machine;
    int kind;
    if (state == NULL || !owns_machine(machine) || !lease->loaded ||
        resources_get_int("MemoryHack", &kind) < 0) {
        return -1;
    }
    memset(state, 0, sizeof *state);
    state->video_phi1_base = state->video_phi2_base = -1;
    const uint8_t *source;
    switch (kind) {
        case MEMORY_HACK_NONE:
            return 0;
        case MEMORY_HACK_C64_256K:
            source = vice_snapshot_copy_c64_256k(state);
            break;
        case MEMORY_HACK_PLUS60K:
            source = vice_snapshot_copy_plus60k(state);
            break;
        case MEMORY_HACK_PLUS256K:
            source = vice_snapshot_copy_plus256k(state);
            break;
        default:
            return -1;
    }
    if (source == NULL || (ram == NULL ? capacity != 0 : capacity != state->length)) {
        return -1;
    }
    state->kind = (uint8_t)kind;
    state->video_phi1_base = memory_expansion_video_base(vicii.ram_base_phi1, source, state->length);
    state->video_phi2_base = memory_expansion_video_base(vicii.ram_base_phi2, source, state->length);
    if (state->video_phi1_base == -2 || state->video_phi2_base == -2) {
        return -1;
    }
    if (ram != NULL) {
        memcpy(ram, source, capacity);
    }
    return 1;
}
#endif

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary. Restrict export to a paused successful load.
 * 2026-11-27, ac-02. Both builds use the same first-port transport layout. Retain the established ABI name. */
VICE_SHIM_API int vice_snapshot_get_c64_tape(void *machine, struct vice_snapshot_c64_tape *state,
                                           uint8_t *image, uint32_t capacity)
{
    if (!owns_machine(machine) || state == NULL || !((struct snapshot_lease *)machine)->loaded) {
        return -1;
    }
    return vice_datasette_copy_snapshot_state(state, image, capacity);
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-port-selection.
 * Read the selector that the stock TAPEPORT reader installed.
 * 2026-11-27, ac-02. Read the first-port selector on xvic as well as x64sc. */
VICE_SHIM_API int vice_snapshot_get_c64_tape_port(void *machine, int *active, int *device, int *motor, int *empty_mode)
{
    if (!owns_machine(machine) || active == NULL || device == NULL || motor == NULL || empty_mode == NULL
        || !((struct snapshot_lease *)machine)->loaded || resources_get_int("TapePort1Device", device) < 0) {
        return -1;
    }
    *active = tapeport_get_active_state() != 0;
    *motor = 0;
    *empty_mode = 0;
    if (*device == TAPEPORT_DEVICE_DATASETTE) {
        vice_datasette_copy_empty_transport(motor, empty_mode);
    }
    return 0;
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-collision-latches.
 * The snapshot reader loads these apart from regs[0x1e] and regs[0x1f].
 * Observing the three fields cannot arm a new clear or consume an existing one. */
VICE_SHIM_API int vice_snapshot_get_c64_vic_collision(void *machine, uint8_t *sprite, uint8_t *background,
                                                       uint8_t *pending_clear)
{
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    (void)machine;
    (void)sprite;
    (void)background;
    (void)pending_clear;
    return -1;
#else
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded || sprite == NULL || background == NULL || pending_clear == NULL) {
        return -1;
    }

    *sprite = vicii.sprite_sprite_collisions;
    *background = vicii.sprite_background_collisions;
    *pending_clear = vicii.clear_collisions;
    return 0;
#endif
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-light-pen.
 * Observe the paused reader's light-pen fields without issuing a pin change. */
VICE_SHIM_API int vice_snapshot_get_c64_vic_light_pen(void *machine, struct vice_snapshot_c64_light_pen *state)
{
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    (void)machine;
    (void)state;
    return -1;
#else
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded || state == NULL) {
        return -1;
    }

    memset(state, 0, sizeof *state);
    state->trigger_clock = vicii.light_pen.trigger_cycle;
    state->x = (uint8_t)vicii.light_pen.x;
    state->y = (uint8_t)vicii.light_pen.y;
    state->extra = (uint8_t)vicii.light_pen.x_extra_bits;
    state->low = vicii.light_pen.state != 0;
    state->triggered = vicii.light_pen.triggered != 0;
    return 0;
#endif
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-portb-output.
 * The stock reader restores tat/tbt and the timer pipelines separately.
 * Do not use ciacore_read: it would update output timing and pulse PC. */
VICE_SHIM_API int vice_snapshot_get_c64_cia_portb(void *machine, int index, uint8_t *toggles,
                                                  uint8_t *pulses, uint8_t *published)
{
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    (void)machine;
    (void)index;
    (void)toggles;
    (void)pulses;
    (void)published;
    return -1;
#else
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded || index < 0 || index > 1
        || toggles == NULL || pulses == NULL || published == NULL) {
        return -1;
    }
    const cia_context_t *cia = index == 0 ? machine_context.cia1 : machine_context.cia2;
    *toggles = (uint8_t)((cia->tat ? 0x40 : 0) | (cia->tbt ? 0x80 : 0));
    *pulses = (uint8_t)((ciat_is_underflow_clk(cia->ta, maincpu_clk) ? 0x40 : 0)
        | (ciat_is_underflow_clk(cia->tb, maincpu_clk) ? 0x80 : 0));
    *published = cia->old_pb;
    return 0;
#endif
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial. Copy ciacore's loaded pipeline without acknowledging ICR. */
VICE_SHIM_API int vice_snapshot_get_c64_cia_serial(void *machine, int index,
                                                  struct vice_snapshot_c64_cia_serial *state)
{
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    (void)machine;
    (void)index;
    (void)state;
    return -1;
#else
    if (!owns_machine(machine) || index < 0 || index > 1 || state == NULL
        || !((struct snapshot_lease *)machine)->loaded) {
        return -1;
    }
    const cia_context_t *cia = index == 0 ? machine_context.cia1 : machine_context.cia2;
    const alarm_t *alarm = cia->sdr_alarm;
    memset(state, 0, sizeof *state);
    state->alarm_clock = alarm->pending_idx < 0 ? UINT64_MAX : alarm->context->pending_alarms[alarm->pending_idx].clk;
    state->delay = cia->sdr_delay;
    state->half_edges = cia->sr_bits;
    state->shifter = cia->shifter;
    state->sdr = cia->c_cia[0x0c];
    state->buffered = cia->sdr_valid;
    state->cnt_output = cia->cnt_out_state;
    state->force_finish = cia->sdr_force_finish;
    state->sp_input = cia->sp_in_state;
    state->cnt_input = cia->cnt_in_state;
    return 0;
#endif
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline.
 * Read the IRQ and delay fields as restored by ciacore_snapshot_read_module.
 * The native reader owns the interpretation of the 2.5 ACK and NEW fields. */
VICE_SHIM_API int vice_snapshot_get_c64_cia_interrupt(void *machine, int index,
                                                     struct vice_snapshot_c64_cia_interrupt *state)
{
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    (void)machine;
    (void)index;
    (void)state;
    return -1;
#else
    if (!owns_machine(machine) || index < 0 || index > 1 || state == NULL
        || !((struct snapshot_lease *)machine)->loaded) {
        return -1;
    }
    const cia_context_t *cia = index == 0 ? machine_context.cia1 : machine_context.cia2;
    const alarm_t *alarm = cia->idle_alarm;
    memset(state, 0, sizeof *state);
    state->next_clock = cia->ifr_clock;
    state->last_read = cia->rdi;
    state->idle_alarm = alarm->pending_idx < 0 ? UINT64_MAX : alarm->context->pending_alarms[alarm->pending_idx].clk;
    state->delay = cia->ifr_delay;
    state->ack_flags = (uint8_t)cia->ack_irqflags;
    state->new_flags = (uint8_t)cia->new_irqflags;
    state->line_asserted = cia->irq_enabled;
    return 0;
#endif
}

#ifndef VICE_SHARP_SNAPSHOT_XVIC
/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod.
 * Only the isolated link copy exposes lib.c's shared PCG state to this file. */
extern uint64_t rand_state;

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod. Copy the VICE byte order. */
static uint32_t pack_tod(const uint8_t *fields)
{
    return (uint32_t)fields[0] | ((uint32_t)fields[1] << 8)
        | ((uint32_t)fields[2] << 16) | ((uint32_t)fields[3] << 24);
}
#endif

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod.
 * Observe the loaded registers and the power source that will continue them. */
VICE_SHIM_API int vice_snapshot_get_c64_cia_tod(void *machine, int index,
                                               struct vice_snapshot_c64_cia_tod *state)
{
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    (void)machine;
    (void)index;
    (void)state;
    return -1;
#else
    if (!owns_machine(machine) || index < 0 || index > 1 || state == NULL
        || !((struct snapshot_lease *)machine)->loaded) {
        return -1;
    }
    const cia_context_t *cia = index == 0 ? machine_context.cia1 : machine_context.cia2;
    memset(state, 0, sizeof *state);
    state->alarm_clock = cia->todclk;
    state->rng_state = rand_state;
    state->power_ticks = cia->power_ticks;
    state->period = cia->todticks;
    state->live = pack_tod(cia->c_cia + CIA_TOD_TEN);
    state->alarm = pack_tod(cia->todalarm);
    state->latch = pack_tod(cia->todlatch);
    state->clock_hz = cia->ticks_per_sec;
    state->power_hz = cia->power_freq;
    state->power_pulse = cia->power_tickcounter;
    state->divider = cia->todtickcounter;
    state->latched = cia->todlatched != 0;
    state->stopped = cia->todstopped != 0;
    return 0;
#endif
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Read native architectural
 * CPU state as installed by MAINCPU, with VICE's status flag composition. */
VICE_SHIM_API uint8_t vice_cpu_get_a(void *machine) { return owns_machine(machine) ? maincpu_regs.a : 0; }
VICE_SHIM_API uint8_t vice_cpu_get_x(void *machine) { return owns_machine(machine) ? maincpu_regs.x : 0; }
VICE_SHIM_API uint8_t vice_cpu_get_y(void *machine) { return owns_machine(machine) ? maincpu_regs.y : 0; }
VICE_SHIM_API uint8_t vice_cpu_get_sp(void *machine) { return owns_machine(machine) ? maincpu_regs.sp : 0; }
VICE_SHIM_API uint8_t vice_cpu_get_p(void *machine) { return owns_machine(machine) ? MOS6510_REGS_GET_STATUS(&maincpu_regs) : 0; }
VICE_SHIM_API uint16_t vice_cpu_get_pc(void *machine) { return owns_machine(machine) ? (uint16_t)maincpu_regs.pc : 0; }
VICE_SHIM_API uint8_t vice_machine_peek_ram(void *machine, uint16_t address) { return owns_machine(machine) ? mem_ram[address] : 0; }

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-sid-export-preserves-restored-latch.
 * Use the stock mapped read for a live observation of the restored bus. */
VICE_SHIM_API uint8_t vice_machine_read(void *machine, uint16_t address)
{
    return owns_machine(machine) ? mem_read(address) : 0;
}

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02. Export the existing ABI records
 * directly from the pinned native state; never advance the clock. */
VICE_SHIM_API void vice_vic_get_state(void *machine, struct vice_vic_state *state)
{
    if (state == NULL) {
        return;
    }
    memset(state, 0, sizeof *state);
    if (!owns_machine(machine)) {
        return;
    }
    state->cycle = (uint32_t)maincpu_clk;
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    state->raster_line = (uint16_t)vic.raster_line;
    state->raster_cycle = (uint8_t)vic.raster_cycle;
    state->display_state = (uint8_t)vic.area;
    state->idle_state = (uint8_t)vic.fetch_state;
    memcpy(state->registers, vic.regs, sizeof vic.regs);
    memcpy(state->registers_peek, vic.regs, sizeof vic.regs);
#else
    state->raster_line = (uint16_t)vicii.raster_line;
    state->raster_cycle = (uint8_t)vicii.raster_cycle;
    state->bad_line = (uint8_t)vicii.bad_line;
    state->display_state = (uint8_t)!vicii.idle_state;
    state->sprite_dma = (uint8_t)vicii.sprite_dma;
    memcpy(state->registers, vicii.regs, sizeof state->registers);
    state->allow_bad_lines = (uint8_t)vicii.allow_bad_lines;
    state->idle_state = (uint8_t)vicii.idle_state;
    for (uint16_t address = 0; address < sizeof state->registers_peek; ++address) {
        state->registers_peek[address] = vicii_peek(address);
    }
#endif
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-board-rom.
 * 2026-11-28, ac-c64-native-board-rom. Copy the three images installed
 * by the selected stock reader. No bus reads. */
VICE_SHIM_API int vice_snapshot_get_board_rom(void *machine, uint8_t *rom, uint32_t capacity)
{
    const struct snapshot_lease *lease = machine;
    if (rom == NULL || capacity != 0x5000 || !owns_machine(machine) || !lease->loaded) {
        return -1;
    }
    copy_board_roms(rom);
    return 1;
}

/* 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Export VIC-I after the
 * stock reader installs the paused raster, registers and fetch state. */
#ifdef VICE_SHARP_SNAPSHOT_XVIC
/* 2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-kernal-fetch-rom.
 * The stock VIC20ROM reader leaves a separate translated KERNAL image.
 * Keep the original three-ROM capacity for callers that only need mapped data. */
VICE_SHIM_API int vice_snapshot_get_vic20_rom(void *machine, uint8_t *rom, uint32_t capacity)
{
    if (capacity == 0x5000) {
        return vice_snapshot_get_board_rom(machine, rom, capacity);
    }

    if (capacity != 0x7000 || vice_snapshot_get_board_rom(machine, rom, 0x5000) != 1) {
        return -1;
    }
    memcpy(rom + 0x5000, SNAPSHOT_TRAP_ROM, 0x2000);
    return 1;
}

/* 2026-11-27, ac-vic20-native-public-ready-restore. Read the live host pulls
 * without deriving CLK or DATA from a PCR whose stock undump is a no-op. */
VICE_SHIM_API int vice_snapshot_get_vic20_iec(void *machine, uint8_t *pins)
{
    const struct snapshot_lease *lease = machine;
    if (pins == NULL || !owns_machine(machine) || !lease->loaded) {
        return -1;
    }
    *pins = vice_vic20_snapshot_host_iec_pulls();
    return 1;
}

VICE_SHIM_API void vice_vic20_get_video_state(void *machine, struct vice_vic20_video_state *state)
{
    if (state == NULL) {
        return;
    }
    memset(state, 0, sizeof *state);
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded) {
        return;
    }
    state->cycle = (uint32_t)maincpu_clk;
    state->raster_line = (uint16_t)vic.raster_line;
    state->raster_cycle = (uint8_t)vic.raster_cycle;
    state->area = (uint8_t)vic.area;
    state->fetch_state = (uint8_t)vic.fetch_state;
    state->text_cols = (uint8_t)vic.text_cols;
    state->text_lines = (uint8_t)vic.text_lines;
    state->ycounter = (uint8_t)vic.raster.ycounter;
    state->row_counter = (uint8_t)vic.row_counter;
    state->blank_this_line = vic.raster.blank_this_line != 0;
    state->line_was_blank = vic.line_was_blank != 0;
    state->char_height = (uint8_t)vic.char_height;
    state->memptr = (uint16_t)vic.memptr;
    state->memptr_inc = (uint16_t)vic.memptr_inc;
    memcpy(state->regs, vic.regs, sizeof state->regs);
    memcpy(state->cbuf, vic.cbuf, sizeof state->cbuf);
    memcpy(state->gbuf, vic.gbuf, sizeof state->gbuf);
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02 and FR-VIC20-001 ac-vici-light-pen-latches.
 * Export the live continuation after VIC-I 0.4's stock register undump.
 * Fields absent from the file itself come from the actual loaded raster. */
VICE_SHIM_API int vice_snapshot_get_vic20_video_aux(void *machine, struct vice_snapshot_vic20_video_aux *state)
{
    const struct snapshot_lease *lease = machine;
    if (state == NULL || !owns_machine(machine) || !lease->loaded ||
        vic.raster.geometry == NULL || vic.raster.canvas == NULL ||
        vic.raster.canvas->draw_buffer == NULL || vic.raster.canvas->videoconfig == NULL) {
        return -1;
    }
    const geometry_t *geometry = vic.raster.geometry;
    const draw_buffer_t *draw = vic.raster.canvas->draw_buffer;
    memset(state, 0, sizeof *state);
    state->frame_start = vic.framestart_cycle;
    state->light_pen_clock = vic.light_pen.trigger_cycle;
    state->pending_text_cols = vic.pending_text_cols;
    state->buffer_offset = vic.buf_offset;
    state->row_increase_line = vic.row_increase_line;
    state->raster_draw_line = vic.raster.current_line;
    state->display_xstart = vic.raster.display_xstart;
    state->display_xstop = vic.raster.display_xstop;
    state->gfx_x = geometry->gfx_position.x;
    state->gfx_width = geometry->gfx_size.width;
    state->screen_width = geometry->screen_size.width;
    state->screen_height = geometry->screen_size.height;
    state->offscreen_left = geometry->extra_offscreen_border_left;
    state->first_line = vic.first_displayed_line;
    state->last_line = vic.last_displayed_line;
    state->canvas_width = vic.display_width * VIC_PIXEL_WIDTH;
    state->draw_width = draw->draw_buffer_width;
    state->draw_height = draw->draw_buffer_height;
    state->draw_pitch = draw->draw_buffer_pitch;
    state->interlace_enabled = vic.interlace_enabled;
    state->interlace_field = vic.interlace_field;
    state->draw_field = vic.raster.canvas->videoconfig->interlace_field & 1;
    state->screen_latch = vic.vbuf;
    state->light_pen_low = vic.light_pen.state != 0;
    state->light_pen_triggered = vic.light_pen.triggered != 0;
    state->light_pen_x = (uint8_t)vic.light_pen.x;
    state->light_pen_y = (uint8_t)vic.light_pen.y;
    state->light_pen_x_extra = (uint8_t)vic.light_pen.x_extra_bits;
    return 1;
}
#endif

#ifndef VICE_SHARP_SNAPSHOT_XVIC
/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
 * Copy the stock VIC-II and CIA pipeline state, physical color RAM, and the
 * reSID latch at the boundary installed by the native snapshot reader. */
VICE_SHIM_API int vice_snapshot_get_c64_devices(void *machine, struct vice_snapshot_c64_devices *state)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || state == NULL || !lease->loaded || !lease->sid_loaded) {
        return -1;
    }

    memset(state, 0, sizeof *state);
    state->raster_line = (uint16_t)vicii.raster_line;
    state->raster_cycle = (uint8_t)vicii.raster_cycle;
    state->allow_bad_lines = (uint8_t)vicii.allow_bad_lines;
    state->bad_line = (uint8_t)vicii.bad_line;
    state->idle = (uint8_t)vicii.idle_state;
    state->prefetch_cycles = (uint8_t)vicii.prefetch_cycles;
    state->matrix_index = (uint8_t)vicii.vmli;
    state->sprite_dma = vicii.sprite_dma;
    state->last_phi1 = vicii.last_read_phi1;
    state->last_phi2 = vicii.last_bus_phi2;
    state->video_counter = (uint16_t)vicii.vc;
    state->video_counter_base = (uint16_t)vicii.vcbase;
    state->row_counter = (uint8_t)vicii.rc;
    state->refresh_counter = vicii.refresh_counter;
    state->reg11_delay = vicii.reg11_delay;
    state->sprite_display = (uint8_t)vicii.sprite_display_bits;
    mem_color_ram_to_snapshot(state->color_ram);
    memcpy(state->video_buffer, vicii.vbuf, sizeof state->video_buffer);
    memcpy(state->color_buffer, vicii.cbuf, sizeof state->color_buffer);

    const ciat_t *timers[] = {
        machine_context.cia1->ta, machine_context.cia1->tb,
        machine_context.cia2->ta, machine_context.cia2->tb
    };
    for (size_t i = 0; i < sizeof timers / sizeof timers[0]; ++i) {
        state->cia_timer_clocks[i] = timers[i]->clk;
        state->cia_timer_pipelines[i] = timers[i]->state;
    }

    state->sid_bus_value = lease->sid.bus_value;
    state->sid_bus_ttl = lease->sid.bus_value_ttl;
    return 0;
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-raster-irq.
 * Copy the separate VIC-II comparison latch, inhibit flag and raw IRQ bits
 * from the snapshot reader's paused state without issuing guest reads. */
VICE_SHIM_API int vice_snapshot_get_c64_raster_irq(void *machine, struct vice_snapshot_c64_raster_irq *state)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || state == NULL || !lease->loaded) {
        return -1;
    }

    memset(state, 0, sizeof *state);
    state->compare_line = vicii.raster_irq_line;
    state->status = (uint8_t)vicii.irq_status;
    state->triggered = (uint8_t)vicii.raster_irq_triggered;
    return 0;
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia1-input-restore.
 * The C64 CIA reads both directions of the 8x8 matrix. Verify that the
 * paused stock state can be represented by the managed single matrix.
 * Use the same effective joystick bits as the stock digital reader. */
VICE_SHIM_API int vice_snapshot_get_c64_cia1_input(void *machine, struct vice_snapshot_c64_cia1_input *state)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || state == NULL || !lease->loaded) {
        return -1;
    }

    for (size_t row = 0; row < sizeof state->rows; ++row) {
        state->rows[row] = (uint8_t)keyarr[row];
    }
    for (size_t column = 0; column < sizeof state->rows; ++column) {
        uint8_t reversed = 0;
        for (size_t row = 0; row < sizeof state->rows; ++row) {
            reversed |= ((state->rows[row] >> column) & 1u) << row;
        }
        if (reversed != (uint8_t)rev_keyarr[column]) {
            return -1;
        }
    }

    static const char *const port_resources[] = { "JoyPort1Device", "JoyPort2Device" };
    for (int port = JOYPORT_1; port <= JOYPORT_2; ++port) {
        int device;
        if (resources_get_int(port_resources[port], &device) < 0 ||
            (device != JOYPORT_ID_NONE && device != JOYPORT_ID_JOYSTICK)) {
            return -1;
        }
        state->buttons[port] = device == JOYPORT_ID_JOYSTICK ? get_joystick_value(port) & 0x1f : 0;
    }
    return 0;
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state.
 * Return the saved writable registers and voice execution fields without
 * invoking the reSID reader or touching the machine's SID latch. */
VICE_SHIM_API int vice_snapshot_get_c64_sid(void *machine, struct vice_snapshot_c64_sid *state)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || state == NULL || !lease->loaded || !lease->sid_loaded) {
        return -1;
    }

    const sid_snapshot_state_t *sid = &lease->sid;
    memset(state, 0, sizeof *state);
    memcpy(state->registers, sid->sid_register, sizeof state->registers);
    state->write_pipeline = sid->write_pipeline;
    state->write_address = sid->write_address;
    state->voice_mask = sid->voice_mask;
    for (size_t i = 0; i < 3; ++i) {
        state->voice[i] = (struct vice_snapshot_c64_sid_voice) {
            .accumulator = sid->accumulator[i],
            .noise = sid->shift_register[i],
            .noise_reset = sid->shift_register_reset[i],
            .floating_ttl = sid->floating_output_ttl[i],
            .rate = sid->rate_counter[i],
            .exponential = sid->exponential_counter[i],
            .rate_period = sid->rate_counter_period[i],
            .exponential_period = sid->exponential_counter_period[i],
            .pulse_output = sid->pulse_output[i],
            .envelope = sid->envelope_counter[i],
            .phase = sid->envelope_state[i],
            .hold_zero = sid->hold_zero[i],
            .envelope_pipeline = sid->envelope_pipeline[i],
            .noise_pipeline = sid->shift_pipeline[i]
        };
    }
    return 0;
}

/* 2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-model-boundary.
 * The simple SID snapshot reader can replace the resource values independently of the board model. */
VICE_SHIM_API int vice_snapshot_get_c64_sid_configuration(void *machine, int *model, int *extra_chips)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded || model == NULL || extra_chips == NULL) {
        return -1;
    }
    return resources_get_int("SidModel", model) == 0 && resources_get_int("SidStereo", extra_chips) == 0 ? 0 : -1;
}

#endif

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-1540-export.
 * Both boards use the same NMOS drive CPU, VIA and mechanism readout.
 * The snapshot lane determines which DOS model it admits. */
static bool snapshot_drive_supported(const diskunit_context_t *drive)
{
#ifdef VICE_SHARP_SNAPSHOT_XVIC
    const unsigned int expected_type = DRIVE_TYPE_1540;
#else
    const unsigned int expected_type = DRIVE_TYPE_1541;
#endif
    return drive != NULL && drive->enable && drive->type == expected_type;
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-export.
 * Read the live post-load CPU and 2 KiB of physical RAM. A mapped bus
 * read or drive catch-up here would change the checkpoint being exported. */
VICE_SHIM_API int vice_snapshot_get_c64_1541_cpu(void *machine, int unit, struct vice_snapshot_c64_1541_cpu *state)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded || state == NULL || unit < 0 || unit >= NUM_DISK_UNITS) {
        return -1;
    }
    const diskunit_context_t *drive = diskunit_context[unit];
    if (!snapshot_drive_supported(drive)) {
        return 0;
    }

    const drivecpu_context_t *cpu = drive->cpu;
    const mos6510_regs_t *registers = &cpu->cpu_regs;
    memset(state, 0, sizeof *state);
    state->clock = *drive->clk_ptr;
    state->last_host = cpu->last_clk;
    state->stop_clock = cpu->stop_clk;
    state->fraction = cpu->cycle_accum;
    state->excess = cpu->last_exc_cycles;
    state->irq_clock = cpu->int_status->irq_clk;
    state->nmi_clock = cpu->int_status->nmi_clk;
    state->last_opcode = cpu->last_opcode_info;
    state->sync_factor = (uint32_t)drive->cpud->sync_factor;
    state->pending_interrupts = cpu->int_status->global_pending_int;
    state->pc = MOS6510_REGS_GET_PC(registers);
    state->a = MOS6510_REGS_GET_A(registers);
    state->x = MOS6510_REGS_GET_X(registers);
    state->y = MOS6510_REGS_GET_Y(registers);
    state->s = MOS6510_REGS_GET_SP(registers);
    state->p = MOS6510_REGS_GET_STATUS(registers);
    state->last_data = cpu->cpu_last_data;
    memcpy(state->ram, drive->drive_ram, sizeof state->ram);
    return 1;
}

/* Read a pending clock directly from the alarm queue without dispatching it. */
static uint64_t snapshot_alarm_clock(const alarm_t *alarm)
{
    return alarm == NULL || alarm->pending_idx < 0
        ? UINT64_MAX : alarm->context->pending_alarms[alarm->pending_idx].clk;
}

/* 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-native-c1541-via-export.
 * VIA state has the same layout for the drive and the VIC-20 board contexts. */
static void snapshot_copy_via(const via_context_t *via, struct vice_snapshot_c64_1541_via *state)
{
    memset(state, 0, sizeof *state);
    state->clock = *via->clk_ptr;
    state->t1_alarm = snapshot_alarm_clock(via->t1_zero_alarm);
    state->t1_reload = via->t1reload;
    state->t2_zero = via->t2zero;
    state->t2_low_alarm = snapshot_alarm_clock(via->t2_zero_alarm);
    state->t2_underflow_alarm = snapshot_alarm_clock(via->t2_underflow_alarm);
    state->t2_shift_alarm = snapshot_alarm_clock(via->t2_shift_alarm);
    state->phi2_shift_alarm = snapshot_alarm_clock(via->phi2_sr_alarm);
    state->t1_latch = (uint16_t)via->tal;
    state->port_a = via->via[VIA_PRA];
    state->port_b = via->via[VIA_PRB];
    state->ddra = via->via[VIA_DDRA];
    state->ddrb = via->via[VIA_DDRB];
    state->shift_register = via->via[VIA_SR];
    state->acr = via->via[VIA_ACR];
    state->pcr = via->via[VIA_PCR];
    state->ifr = (uint8_t)via->ifr;
    state->ier = (uint8_t)via->ier;
    state->t2_latch_low = via->via[VIA_T2LL];
    state->t2_latch_high = via->via[VIA_T2LH];
    state->t2_low = via->t2cl;
    state->t2_high = via->t2ch;
    state->t2_low_active = via->t2xx00;
    state->t2_irq_allowed = via->t2_irq_allowed;
    state->old_pa = via->oldpa;
    state->old_pb = via->oldpb;
    state->input_latch_a = via->ila;
    state->input_latch_b = via->ilb;
    state->shift_state = via->shift_state;
    state->t1_pb7 = via->t1_pb7;
    state->pins = (uint8_t)(via->ca2_out_state | (via->cb1_in_state << 1) | (via->cb1_out_state << 2)
        | (via->cb2_in_state << 3) | (via->cb2_out_state << 4));
}

#ifdef VICE_SHARP_SNAPSHOT_XVIC
/* 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. VIC-20 VIA1/VIA2 use the CPU clock. */
VICE_SHIM_API int vice_snapshot_get_vic20_via(void *machine, int chip, struct vice_snapshot_c64_1541_via *state)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded || state == NULL || chip < 0 || chip > 1) {
        return -1;
    }
    const via_context_t *via = chip == 0 ? machine_context.via1 : machine_context.via2;
    if (via == NULL || *via->clk_ptr != maincpu_clk) {
        return -1;
    }
    snapshot_copy_via(via, state);
    return 1;
}

/* 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Observe the physical control
 * device and the stock digital readback after the JOYSTICK loader. */
VICE_SHIM_API int vice_snapshot_get_vic20_joyport(void *machine, int *device, uint8_t *buttons)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded || device == NULL || buttons == NULL
        || resources_get_int("JoyPort1Device", device) < 0) {
        return -1;
    }
    *buttons = *device == JOYPORT_ID_JOYSTICK ? (uint8_t)(~read_joyport_dig(JOYPORT_1) & 0x1f) : 0;
    return 1;
}
#endif
/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-export.
 * Copy the member contexts installed by the stock VIA loader without a mapped read. */
VICE_SHIM_API int vice_snapshot_get_c64_1541_via(void *machine, int unit, int chip, struct vice_snapshot_c64_1541_via *state)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded || state == NULL || unit < 0 || unit >= NUM_DISK_UNITS
        || chip < 0 || chip > 1) {
        return -1;
    }
    const diskunit_context_t *drive = diskunit_context[unit];
    if (!snapshot_drive_supported(drive)) {
        return 0;
    }
    const via_context_t *via = chip == 0 ? drive->via1d1541 : drive->via2;
    if (via == NULL) {
        return -1;
    }
    snapshot_copy_via(via, state);
    return 1;
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export.
 * Copy fields installed by the drive and VIA2 undump. Do not invoke a mapped read,
 * run rotation, acknowledge byte ready, or touch the attached medium.
 * 2026-11-27, ac-c64-native-c1541-write-protect-export.
 * Copy the read_only bit stored in DRIVE, even when GCRIMAGE clears the file pointer. */
VICE_SHIM_API int vice_snapshot_get_c64_1541_mechanism(void *machine, int unit,
    struct vice_snapshot_c64_1541_mechanism *state)
{
    const struct snapshot_lease *lease = machine;
    if (!owns_machine(machine) || !lease->loaded || state == NULL || unit < 0 || unit >= NUM_DISK_UNITS) {
        return -1;
    }
    const diskunit_context_t *drive = diskunit_context[unit];
    if (!snapshot_drive_supported(drive)) {
        return 0;
    }
    const drive_t *mechanism = drive->drives[0];
    if (mechanism == NULL) {
        return -1;
    }

    memset(state, 0, sizeof *state);
    state->clock = *drive->clk_ptr;
    state->saved_rotation_clock = mechanism->snap_rotation_last_clk;
    state->saved_rotation_accumulator = mechanism->snap_accum;
    state->half_track = mechanism->current_half_track;
    state->side = mechanism->side;
    state->head_offset = mechanism->GCR_head_offset;
    state->track_length = mechanism->GCR_current_track_size;
    state->led_on = mechanism->led_status != 0;
    state->byte_ready_mask = (uint8_t)mechanism->byte_ready_active;
    state->byte_ready_level = mechanism->byte_ready_level != 0;
    state->byte_ready_edge = mechanism->byte_ready_edge != 0;
    state->has_gcr_image = mechanism->GCR_image_loaded != 0;
    state->has_p64_image = mechanism->P64_image_loaded != 0;
    state->read_mode = mechanism->read_write_mode != 0;
    state->gcr_read = mechanism->GCR_read;
    state->has_image = mechanism->image != NULL;
    state->write_protect_mode = mechanism->read_only ? 2 : 1;
    return 1;
}

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-tracks.
 * Copy the same raw slots as drive_snapshot_write_gcrimage_module.
 * Never invoke rotation, mapped I/O or image conversion here. */
VICE_SHIM_API int vice_snapshot_get_c64_1541_gcr_track(void *machine, int unit,
    unsigned int half_track, uint8_t *data, uint32_t capacity, uint32_t *length)
{
    struct vice_snapshot_c64_1541_mechanism state;
    if (half_track >= MAX_GCR_TRACKS || length == NULL || (data == NULL && capacity != 0)
        || vice_snapshot_get_c64_1541_mechanism(machine, unit, &state) != 1) {
        return -1;
    }

    *length = 0;
    if (!state.has_gcr_image) {
        return 0;
    }
    const gcr_t *image = diskunit_context[unit]->drives[0]->gcr;
    if (image == NULL) {
        return -1;
    }
    const disk_track_t *track = &image->tracks[half_track];
    if (track->data == NULL || track->size == 0) {
        return 0;
    }
    if (track->size < 0 || track->size > NUM_MAX_MEM_BYTES_TRACK
        || (data != NULL && capacity < (uint32_t)track->size)) {
        return -1;
    }
    *length = (uint32_t)track->size;
    if (data != NULL) {
        memcpy(data, track->data, *length);
    }
    return 1;
}

/* 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Export common MAINCPU state for
 * x64sc and xvic. Only x64sc installs the 6510 port and VIC-II BA flags. */
VICE_SHIM_API void vice_cpu_get_pipeline_state(void *machine, struct vice_cpu_pipeline_state *state)
{
    if (state == NULL) {
        return;
    }
    memset(state, 0, sizeof *state);
    if (!owns_machine(machine)) {
        return;
    }
    state->clk = maincpu_clk;
    state->last_opcode_info = last_opcode_info;
#ifndef VICE_SHARP_SNAPSHOT_XVIC
    state->ba_low_flags = maincpu_ba_low_flags;
    state->pport_data = pport.data;
    state->pport_dir = pport.dir;
    state->pport_data_read = pport.data_read;
    state->pport_dir_read = pport.dir_read;
#endif
    if (maincpu_int_status != NULL) {
        state->global_pending_int = maincpu_int_status->global_pending_int;
        state->irq_clk = maincpu_int_status->irq_clk;
        state->nmi_clk = maincpu_int_status->nmi_clk;
        state->irq_delay_cycles = maincpu_int_status->irq_delay_cycles;
        state->nmi_delay_cycles = maincpu_int_status->nmi_delay_cycles;
    }
}

#ifndef VICE_SHARP_SNAPSHOT_XVIC
/* 2026-11-28, ac-c64-native-port-charge. Read the loaded clock values and pin latches without reading $0001. */
VICE_SHIM_API int vice_snapshot_get_c64_processor_port(void *machine, struct vice_snapshot_c64_processor_port *state)
{
    const struct snapshot_lease *lease = machine;
    if (state == NULL || !owns_machine(machine) || !lease->loaded) {
        return -1;
    }

    memset(state, 0, sizeof *state);
    state->deadline6 = pport.data_set_clk_bit6;
    state->deadline7 = pport.data_set_clk_bit7;
    state->data_out = pport.data_out;
    state->bit6 = pport.data_set_bit6;
    state->bit7 = pport.data_set_bit7;
    state->falloff6 = pport.data_falloff_bit6;
    state->falloff7 = pport.data_falloff_bit7;
    return 0;
}

VICE_SHIM_API void vice_cia_get_state(void *machine, int index, struct vice_cia_state *state)
{
    if (state == NULL) {
        return;
    }
    memset(state, 0, sizeof *state);
    if (!owns_machine(machine) || index < 0 || index > 1) {
        return;
    }
    const cia_context_t *cia = index == 0 ? machine_context.cia1 : machine_context.cia2;
    state->port_a = cia->c_cia[0];
    state->port_b = cia->c_cia[1];
    state->ddr_a = cia->c_cia[2];
    state->ddr_b = cia->c_cia[3];
    state->timer_a = cia->ta->cnt;
    state->timer_b = cia->tb->cnt;
    state->timer_a_latch = cia->ta->latch;
    state->timer_b_latch = cia->tb->latch;
    state->cra = (uint8_t)((cia->c_cia[14] & ~1u) | (cia->ta->state & 1u));
    state->crb = (uint8_t)((cia->c_cia[15] & ~1u) | (cia->tb->state & 1u));
    state->icr = cia->c_cia[13];
    state->interrupt_flag = (uint8_t)cia->irqflags;
    state->irq_line_active = (uint8_t)cia->irq_enabled;
}
#endif
