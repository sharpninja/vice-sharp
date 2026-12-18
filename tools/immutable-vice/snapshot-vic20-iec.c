/* 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-public-ready-restore.
 * Use the pinned VIA callbacks and expose their live output latches.
 * VIC20 VIA2 undump leaves these latches as they were before snapshot load. */
#include <vic20iec.c>

uint8_t vice_vic20_snapshot_host_iec_pulls(void)
{
    return (uint8_t)(cpu_clock | (cpu_data << 1) | (cpu_atn << 7));
}
