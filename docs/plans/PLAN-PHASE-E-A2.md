# Phase E: x64sc PHI2 AEC observation

## Scope

Payton approved amending A2 on 2026-11-24. Correct the external x64sc observer so the AEC column reflects the pinned VICE VIC-II prefetch countdown. The raw BA and stolen-cycle observations still have their own columns. This slice changes observer evidence used by Phase E, including the tests that qualify that evidence.

The pinned VICE gitlink is `cc67418cba58e71d8e70fd353e9de47199ad2075`. The Phase E entry scan found eight real PHI2 stack writes on the third BA-low clock, with the stolen flag clear. The first is at half-cycle 4,063,639, VICE clock 2,031,826, address `$01F8`, value `$09`. On the next clock the trace records a stolen PHI2 and no CPU access. The retained trace SHA-256 is `2CB6966778E966DAD94E899F738FB57FED0E1C347B2E98D9C85EFAAA82BA694B`. The eight rows and exact trace path are in the Phase E entry receipt.

## A2 contract

In x64sc, PHI1 AEC is low. PHI2 AEC is high when BA is high or pinned VICE's current `vicii.prefetch_cycles` is positive. It goes low when BA is low and that counter reaches zero. [Pinned VIC-II countdown](../../native/vice/vice/src/viciisc/vicii-cycle.c#L580), [pinned PHI2 fetch gates](../../native/vice/vice/src/viciisc/vicii-fetch.c#L115).

VICE loads 4 while BA is high. With BA continuously low, the first three clocks leave the counter at 3, 2, and 1. The fourth reaches zero. Enable this projection using the existing `vicii` global through the original x64sc header, sampled after `vicii_cycle()`. A resumed snapshot can start mid-countdown, so the emitter consumes the value VICE restores. [Pinned snapshot reader](../../native/vice/vice/src/viciisc/vicii-snapshot.c#L238), [clock hook](../../tools/immutable-vice/clock-observer-x64sc.c#L21).

The VIC-20 retains D15 constants. A1's empty PHI2 data when the CPU had no observed access stays an empty column. The clock, PHI1 bus value, event fields, interrupt mask, and machine flags keep their existing wire definitions. The CSV shape and version remain the same. Prior trace files retain their original bytes and are identified in their receipts by the emitter revision and wrapper hashes. The Phase E gate uses freshly rebuilt observers.

Applicable criteria: `FR-VICE-001` ac-04, `TR-VICE-ORACLE-001` ac-03 and ac-05, `TEST-VICE-001` ac-04 and `TR-CYCLE-001` ac-04. This slice verifies the native side of `TR-CYCLE-001` ac-04. The managed PHI2/AEC proof is part of Phase E lockstep.

## Mock gate and real binding

Use the existing managed emitter contract catalog. Include the pinned countdown transitions 3, 2, 1, and 0, a stack write at 1, an empty data column at 0 when stolen, BA release, a capture starting at 1, and the unchanged VIC-20 constants. Negative controls must reject premature AEC low, late AEC low, a fabricated byte, losing a read, and a wrong half-cycle. Run these fixtures with independently supplied mock results before editing the external emitter. Bind the same cases to the compiled C unit and verify the C glue builds against the actual pinned VICE headers. Do not substitute another countdown for the one VICE restores.

Build both observers against the hash-checked native source on LAB-OMARCHY and LEGION2. Use SSH for LEGION2. Prove stock/observer equivalence with the display-on x64sc workload and the xvic smoke cell. The new x64sc trace must retain all eight original writes with the same clock, address, data, BA, and stolen fields, while assigning AEC high. Verify every CPU access lands on PHI2 with AEC high. Count missing idle data separately and fail for a required CPU access missing from the trace.

Retain the mock and bound TRX, exact command, VICE pin, wrapper digest, source inventory before and after, and compared trace digests per host. No criterion or phase is accepted by this slice alone.
