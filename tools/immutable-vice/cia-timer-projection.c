/* 2026-11-28, FR-SNP-005 ac-03. Advance a private copy of a captured
 * timer with pinned VICE's own lazy update. No guest register reads,
 * alarm callbacks or writes to the captured machine are performed. */
#include <stdint.h>

#include "vice.h"
#include "ciatimer.h"

__attribute__((visibility("default")))
uint32_t phase_e_project_cia_timer(uint64_t stored_clock, uint16_t count,
    uint16_t latch, uint16_t pipeline, uint64_t alarm_clock, uint64_t target)
{
    if (pipeline >= CIAT_TABLEN || target < stored_clock) {
        return UINT32_MAX;
    }

    ciat_init_table();
    ciat_t copy = {
        .state = pipeline,
        .latch = latch,
        .cnt = count,
        .alarmclk = alarm_clock,
        .clk = stored_clock
    };
    ciat_update(&copy, target);
    return ((uint32_t)copy.state << 16) | copy.cnt;
}
