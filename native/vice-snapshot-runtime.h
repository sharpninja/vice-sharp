#ifndef VICE_SNAPSHOT_RUNTIME_H
#define VICE_SNAPSHOT_RUNTIME_H

#include "vice-shim.h"

#ifdef __cplusplus
extern "C" {
#endif

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. The snapshot lease never waits for a busy instance. */
enum vice_create_result {
    VICE_CREATE_OK = 0,
    VICE_CREATE_BUSY = 1,
    VICE_CREATE_INVALID_MODEL = 2,
    VICE_CREATE_INIT_FAILED = 3,
    VICE_CREATE_OUT_OF_MEMORY = 4
};
VICE_SHIM_API int vice_machine_try_create_model(const char* model, void** machine);
/* TR-VSFLOCKSTEP-RESUME-001 ac-01. The managed launch preflight selects
 * the saved VIC-II model and identifies units needing DRIVE_TYPE_NONE.
 * Pass -1 when the snapshot needs no explicit VIC-II selection. */
VICE_SHIM_API int vice_machine_prepare_snapshot(void* machine, int vicii_model, unsigned int drive_none_mask);
VICE_SHIM_API uint64_t vice_snapshot_get_clock(void* machine);
/* 2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-board-rom and ac-vic20-native-board-rom.
 * Copy the paused KERNAL, BASIC and character ROM arrays in stock reader order. */
VICE_SHIM_API int vice_snapshot_get_board_rom(void* machine, uint8_t* rom, uint32_t capacity);

/* 2026-11-28, TR-LOCKSTEP-VSF-001 ac-c64-native-port-charge. Paused pport state after C64MEM and PLA undump. */
struct vice_snapshot_c64_processor_port {
    uint64_t deadline6;
    uint64_t deadline7;
    uint8_t data_out;
    uint8_t bit6;
    uint8_t bit7;
    uint8_t falloff6;
    uint8_t falloff7;
};
VICE_SHIM_API int vice_snapshot_get_c64_processor_port(void* machine, struct vice_snapshot_c64_processor_port* state);

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02 and ac-c64-sid-export-preserves-restored-latch.
 * C64SC device state at the successful read boundary, without ticking VICE.
 * The CIA timer slots are CIA1 A/B followed by CIA2 A/B. */
struct vice_snapshot_c64_devices {
    uint64_t cia_timer_clocks[4];
    uint32_t sid_bus_ttl;
    uint16_t cia_timer_pipelines[4];
    uint16_t raster_line;
    uint16_t video_counter;
    uint16_t video_counter_base;
    uint8_t raster_cycle;
    uint8_t allow_bad_lines;
    uint8_t bad_line;
    uint8_t idle;
    uint8_t prefetch_cycles;
    uint8_t matrix_index;
    uint8_t sprite_dma;
    uint8_t last_phi1;
    uint8_t last_phi2;
    uint8_t row_counter;
    uint8_t refresh_counter;
    uint8_t reg11_delay;
    uint8_t sprite_display;
    uint8_t sid_bus_value;
    uint8_t color_ram[1024];
    uint8_t video_buffer[40];
    uint8_t color_buffer[40];
};
/* Return -1 when no successful load is available or the caller has no lease. */
VICE_SHIM_API int vice_snapshot_get_c64_devices(void* machine, struct vice_snapshot_c64_devices* state);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-raster-irq.
 * Separate ABI so existing device-state buffers keep their original size. */
struct vice_snapshot_c64_raster_irq {
    uint32_t compare_line;
    uint8_t status;
    uint8_t triggered;
};

VICE_SHIM_API int vice_snapshot_get_c64_raster_irq(void* machine, struct vice_snapshot_c64_raster_irq* state);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-collision-latches.
 * Read paused live collision masks and the clear selector without a VIC-II register access. */
VICE_SHIM_API int vice_snapshot_get_c64_vic_collision(void* machine, uint8_t* sprite, uint8_t* background,
                                                       uint8_t* pending_clear);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-vic-light-pen.
 * Preserve the input level and absolute beam deadline independently. */
struct vice_snapshot_c64_light_pen {
    uint64_t trigger_clock;
    uint8_t x;
    uint8_t y;
    uint8_t extra;
    uint8_t low;
    uint8_t triggered;
};

VICE_SHIM_API int vice_snapshot_get_c64_vic_light_pen(void* machine, struct vice_snapshot_c64_light_pen* state);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia1-input-restore.
 * The physical 8x8 matrix and active-high button masks after the stock load. */
struct vice_snapshot_c64_cia1_input {
    uint8_t rows[8];
    uint8_t buttons[2];
};

VICE_SHIM_API int vice_snapshot_get_c64_cia1_input(void* machine, struct vice_snapshot_c64_cia1_input* state);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-resid-voice-state.
 * Fixed-width projection of the primary SID state accepted by pinned reSID. */
struct vice_snapshot_c64_sid_voice {
    uint32_t accumulator;
    uint32_t noise;
    uint32_t noise_reset;
    uint32_t floating_ttl;
    uint16_t rate;
    uint16_t exponential;
    uint16_t rate_period;
    uint16_t exponential_period;
    uint16_t pulse_output;
    uint8_t envelope;
    uint8_t phase;
    uint8_t hold_zero;
    uint8_t envelope_pipeline;
    uint8_t noise_pipeline;
};

struct vice_snapshot_c64_sid {
    struct vice_snapshot_c64_sid_voice voice[3];
    uint8_t registers[25];
    uint8_t write_pipeline;
    uint8_t write_address;
    uint8_t voice_mask;
};

VICE_SHIM_API int vice_snapshot_get_c64_sid(void* machine, struct vice_snapshot_c64_sid* state);
/* 2026-11-28, ac-c64-native-resid-model-boundary. Report the SID resources after the stock load. */
VICE_SHIM_API int vice_snapshot_get_c64_sid_configuration(void* machine, int* model, int* extra_chips);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cpu-export.
 * Paused 1541 CPU, scheduler and physical on-board RAM. */
struct vice_snapshot_c64_1541_cpu {
    uint64_t clock;
    uint64_t last_host;
    uint64_t stop_clock;
    uint64_t fraction;
    uint64_t excess;
    uint64_t irq_clock;
    uint64_t nmi_clock;
    uint32_t last_opcode;
    uint32_t sync_factor;
    uint32_t pending_interrupts;
    uint16_t pc;
    uint8_t a;
    uint8_t x;
    uint8_t y;
    uint8_t s;
    uint8_t p;
    uint8_t last_data;
    uint8_t ram[2048];
};

/* Returns one for a loaded 1541, zero for other topologies, or a negative error. */
VICE_SHIM_API int vice_snapshot_get_c64_1541_cpu(void* machine, int unit, struct vice_snapshot_c64_1541_cpu* state);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-via-export.
 * Raw VIA latches and drive-clock anchors. UINT64_MAX means an unarmed alarm.
 * Pins use bits 0-4 for CA2 output, CB1 input/output, and CB2 input/output. */
struct vice_snapshot_c64_1541_via {
    uint64_t clock;
    uint64_t t1_alarm;
    uint64_t t1_reload;
    uint64_t t2_zero;
    uint64_t t2_low_alarm;
    uint64_t t2_underflow_alarm;
    uint64_t t2_shift_alarm;
    uint64_t phi2_shift_alarm;
    uint16_t t1_latch;
    uint8_t port_a;
    uint8_t port_b;
    uint8_t ddra;
    uint8_t ddrb;
    uint8_t shift_register;
    uint8_t acr;
    uint8_t pcr;
    uint8_t ifr;
    uint8_t ier;
    uint8_t t2_latch_low;
    uint8_t t2_latch_high;
    uint8_t t2_low;
    uint8_t t2_high;
    uint8_t t2_low_active;
    uint8_t t2_irq_allowed;
    uint8_t old_pa;
    uint8_t old_pb;
    uint8_t input_latch_a;
    uint8_t input_latch_b;
    uint8_t shift_state;
    uint8_t t1_pb7;
    uint8_t pins;
};

VICE_SHIM_API int vice_snapshot_get_c64_1541_via(void* machine, int unit, int chip, struct vice_snapshot_c64_1541_via* state);

/* 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Copy the paused xvic board VIA1 or VIA2. */
VICE_SHIM_API int vice_snapshot_get_vic20_via(void* machine, int chip, struct vice_snapshot_c64_1541_via* state);
VICE_SHIM_API int vice_snapshot_get_vic20_joyport(void* machine, int* device, uint8_t* buttons);
/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-board-rom. Paused KERNAL, BASIC and character ROMs in reader order.
 * 2026-12-22, ac-vic20-native-kernal-fetch-rom. With capacity 0x7000, append the live translated KERNAL image after the original 0x5000 bytes. */
VICE_SHIM_API int vice_snapshot_get_vic20_rom(void* machine, uint8_t* rom, uint32_t capacity);
/* 2026-11-27, ac-vic20-native-public-ready-restore. Read the VIC-20 host CLK, DATA and ATN pulls. */
VICE_SHIM_API int vice_snapshot_get_vic20_iec(void* machine, uint8_t* pins);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02 and FR-VIC20-001 ac-vici-light-pen-latches.
 * Read the rest of the loaded VIC-I pipeline and the geometry of the saved raster. */
struct vice_snapshot_vic20_video_aux {
    uint64_t frame_start;
    uint64_t light_pen_clock;
    uint32_t pending_text_cols;
    uint32_t buffer_offset;
    uint32_t row_increase_line;
    uint32_t raster_draw_line;
    int32_t display_xstart;
    int32_t display_xstop;
    int32_t gfx_x;
    int32_t gfx_width;
    int32_t screen_width;
    int32_t screen_height;
    int32_t offscreen_left;
    int32_t first_line;
    int32_t last_line;
    int32_t canvas_width;
    int32_t draw_width;
    int32_t draw_height;
    int32_t draw_pitch;
    int32_t interlace_enabled;
    int32_t interlace_field;
    int32_t draw_field;
    uint8_t screen_latch;
    uint8_t light_pen_low;
    uint8_t light_pen_triggered;
    uint8_t light_pen_x;
    uint8_t light_pen_y;
    uint8_t light_pen_x_extra;
};

VICE_SHIM_API int vice_snapshot_get_vic20_video_aux(void* machine, struct vice_snapshot_vic20_video_aux* state);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export.
 * Raw post-load 1541 mechanism state. The rotation values are the saved anchors.
 * 2026-11-27, ac-c64-native-c1541-write-protect-export.
 * Use a trailing padding byte for the saved write protection. Zero is unavailable
 * from an older bridge, one is writable and two is read-only. */
struct vice_snapshot_c64_1541_mechanism {
    uint64_t clock;
    uint64_t saved_rotation_clock;
    uint64_t saved_rotation_accumulator;
    int32_t half_track;
    uint32_t side;
    uint32_t head_offset;
    uint32_t track_length;
    uint8_t led_on;
    uint8_t byte_ready_mask;
    uint8_t byte_ready_level;
    uint8_t byte_ready_edge;
    uint8_t has_gcr_image;
    uint8_t has_p64_image;
    uint8_t read_mode;
    uint8_t gcr_read;
    uint8_t has_image;
    uint8_t write_protect_mode;
};

/* Returns one for a loaded 1541, zero for other topologies, or a negative error. */
VICE_SHIM_API int vice_snapshot_get_c64_1541_mechanism(void* machine, int unit,
    struct vice_snapshot_c64_1541_mechanism* state);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-gcr-tracks.
 * Query a paused slot with null data and zero capacity, or copy all bytes
 * into the supplied buffer. Return one for a populated slot, zero when
 * empty and a negative result for invalid input or insufficient capacity. */
VICE_SHIM_API int vice_snapshot_get_c64_1541_gcr_track(void* machine, int unit,
    unsigned int half_track, uint8_t* data, uint32_t capacity, uint32_t* length);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-live-rotation-export.
 * Installed rotation state. The clock and accumulator here are live, not serialized anchors.
 * 2026-11-27, ac-c64-native-c1541-first-pcr-rotation. Include the write latch and motor inputs.
 * 2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Include the live reference circuit. */
struct vice_snapshot_c64_1541_rotation {
    uint64_t drive_clock;
    uint64_t rotation_clock;
    uint64_t attach_clock;
    uint64_t detach_clock;
    uint64_t attach_detach_clock;
    uint32_t accumulator;
    uint32_t read_shift;
    int32_t frequency;
    int32_t speed_zone;
    int32_t bit_count;
    int32_t rpm;
    int32_t wobble_factor;
    uint8_t write_shift;
    uint8_t complex_mode;
    uint8_t write_latch;
    uint64_t reference_lead;
    uint32_t reference_index;
    uint32_t no_flux_counter;
    uint32_t noise_state;
    int32_t ue7_reload;
    int32_t ue7;
    int32_t uf4;
    int32_t so_delay;
    int32_t filter_counter;
    int32_t filter_state;
    int32_t previous_filter_state;
    int32_t write_flux;
};

/* Returns one for a loaded 1541, zero for other topologies, or a negative error. */
VICE_SHIM_API int vice_snapshot_get_c64_1541_rotation(void* machine, int unit,
    struct vice_snapshot_c64_1541_rotation* state);

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-serial.
 * Serial pipeline of one restored CIA. UINT64_MAX means no SDR alarm. */
struct vice_snapshot_c64_cia_serial {
    uint64_t alarm_clock;
    uint32_t delay;
    uint32_t half_edges;
    uint16_t shifter;
    uint8_t sdr;
    uint8_t buffered;
    uint8_t cnt_output;
    uint8_t force_finish;
    uint8_t sp_input;
    /* 2026-11-28, ac-c64-native-cia-cnt-input. Use the trailing ABI byte for the separate CNT input pin. */
    uint8_t cnt_input;
};

/* CIA index 0 is CIA1, index 1 is CIA2. Return -1 outside a successful C64 load. */
VICE_SHIM_API int vice_snapshot_get_c64_cia_serial(void* machine, int index,
                                                  struct vice_snapshot_c64_cia_serial* state);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-portb-output.
 * CIA1 is index zero, CIA2 is index one. Observe loaded pin state without an I/O read. */
VICE_SHIM_API int vice_snapshot_get_c64_cia_portb(void* machine, int index, uint8_t* toggles,
                                                uint8_t* pulses, uint8_t* published);

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-interrupt-pipeline.
 * Loaded IFR stage timestamps and source state. A zero last_read denotes no
 * recent ICR read. UINT64_MAX denotes an inactive idle alarm. */
struct vice_snapshot_c64_cia_interrupt {
    uint64_t next_clock;
    uint64_t last_read;
    uint64_t idle_alarm;
    uint32_t delay;
    uint8_t ack_flags;
    uint8_t new_flags;
    uint8_t line_asserted;
};

/* Read one CIA's interrupt continuation without synchronizing or acknowledging it. */
VICE_SHIM_API int vice_snapshot_get_c64_cia_interrupt(void* machine, int index,
                                                     struct vice_snapshot_c64_cia_interrupt* state);

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod.
 * The four TOD bytes are packed from tenths to hours, low byte first. */
struct vice_snapshot_c64_cia_tod {
    uint64_t alarm_clock;
    uint64_t rng_state;
    uint64_t power_ticks;
    uint64_t period;
    uint32_t live;
    uint32_t alarm;
    uint32_t latch;
    int32_t clock_hz;
    int32_t power_hz;
    int32_t power_pulse;
    uint8_t divider;
    uint8_t latched;
    uint8_t stopped;
};

/* Copy both saved and host-initialized power state without consuming a pulse or a random draw. */
VICE_SHIM_API int vice_snapshot_get_c64_cia_tod(void* machine, int index,
                                               struct vice_snapshot_c64_cia_tod* state);

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-reu-boundary.
 * REU state as left by the VICE reader. Zero ram_size indicates no REU. */
struct vice_snapshot_c64_reu {
    uint32_t ram_size;
    uint8_t registers[11];
    uint8_t floating_bus;
    uint8_t irq_asserted;
};

/* A NULL ram buffer requests the header only. A supplied buffer must have
 * room for the full image. Return -1 for an unsupported load boundary. */
VICE_SHIM_API int vice_snapshot_get_c64_reu(void* machine, struct vice_snapshot_c64_reu* state,
                                         uint8_t* ram, uint32_t capacity);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-memhacks-readout.
 * A physical video offset of -1 selects the main C64 RAM. */
struct vice_snapshot_c64_memory_expansion {
    uint32_t length;
    int32_t video_phi1_base;
    int32_t video_phi2_base;
    uint16_t io_base;
    uint8_t kind, reg, cia_bank, video_bank, low_bank, high_bank, write_protected;
    uint8_t pia_registers[6];
    uint8_t cpu_segments[4];
};

VICE_SHIM_API int vice_snapshot_get_c64_memory_expansion(void *machine,
    struct vice_snapshot_c64_memory_expansion *state, uint8_t *ram, uint32_t capacity);

/* 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-boundary and ac-c64-native-tape-zero-gap.
 * Live C64 datasette state after VICE attaches an embedded TAP. */
struct vice_snapshot_c64_tape {
    uint64_t alarm_clock;
    uint64_t motor_stop_clock;
    uint64_t last_write_clock;
    uint64_t pending_gap;
    uint64_t elapsed_gap;
    uint32_t image_size;
    int32_t position;
    int32_t mode;
    int32_t direction;
    int32_t zero_gap_delay;
    uint8_t motor;
    uint8_t alarm_pending;
    uint8_t last_write_high;
    uint8_t read_only;
};

/* Request metadata with a NULL image buffer. Zero image_size indicates no
 * loaded TAP. A supplied buffer must hold the entire TAP including its header. */
VICE_SHIM_API int vice_snapshot_get_c64_tape(void* machine, struct vice_snapshot_c64_tape* state,
                                           uint8_t* image, uint32_t capacity);

/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-port-selection.
 * Export the paused cassette selector and empty transport independently of TAP bytes. */
VICE_SHIM_API int vice_snapshot_get_c64_tape_port(void* machine, int* active, int* device, int* motor, int* empty_mode);

#ifdef __cplusplus
}
#endif

#endif
