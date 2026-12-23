# TR-System-Core: Definable System Core Technical Requirement

## Document Information

| Field | Value |
|-------|-------|
| Quality Area | Architecture / Machine Definition |
| Version | 0.1.0-draft |
| Last Updated | 2026-06-12 |

---

## TR-SYSTEM-CORE-001: Definable System Core for Machine-Specific Bus Behavior

**ID:** TR-SYSTEM-CORE-001
**Title:** Definable System Core for Machine-Specific Bus Behavior
**Priority:** P0 -- Critical
**Category:** Architecture

### Description

ViceSharp machine variants shall express board-level behavior through a definable system core that defines chip interconnect rules, bus arbitration, address decoding, programmable logic behavior, interrupt routing, and model-specific peripheral wiring. Individual chips remain reusable components; machine profiles select a system core specification, and `ArchitectureBuilder` is the glue that instantiates the chips and connects them to the selected system core.

The x64sc C64-family variants are the first acceptance testbed for this requirement because they share a CPU/VIC-II/SID/CIA lineage while differing in PAL/NTSC/PAL-N timing, VIC-II revision, SID revision, CIA revision, PLA/board behavior, datasette/IEC/user-port availability, keyboard availability, ROM selection, C64GS behavior, PET64/SX-64 policy, Japanese resources, and MAX/Ultimax wiring.

### Technical Specification

1. A machine profile identifies both chip selections and a system-core specification.
2. `ArchitectureBuilder` selects the system core from the profile, instantiates chips, and wires chips, buses, clocks, interrupts, memory, ROM, and peripherals into the running machine.
3. The system core defines address decoding and bus routing policy, including PLA-like programmable logic and model-specific board logic.
4. The system core defines interrupt routing, including IRQ and edge-triggered NMI sources from CIA/VIC/RESTORE and other board lines.
5. The system core defines bus ownership and contention policy, including CPU/VIC phase ordering, BA/AEC behavior, DMA cycle stealing, and open-bus/floating-bus sources.
6. Chip implementations expose pins/registers/signals; they do not hard-code whole-machine policy that belongs to board wiring.
7. x64sc variants shall be represented by system-core definitions rather than scattered model-condition branches.
8. gRPC host/session APIs expose selected profile identity and observable behavior, but the emulator host owns the assembled machine.
9. Shared chip implementations model reusable silicon behavior only; machine, board, drive, and host-device glue belongs to Core machine/device definitions or host services.
10. Reusable chip variants may remain under `src/ViceSharp.Chips` when they represent real chip family differences, while file-format helpers may remain there only when they do not own machine wiring.
11. C1541/VIC-20/other VIA users share one generic VIA implementation; per-device IEC, motor, stepper, byte-ready, and address-window behavior is supplied by the owning device adapter.
12. Source-boundary tests guard the chip package against reintroducing machine-specific adapters, retired duplicate chip cores, or fake device stubs.

### Acceptance Criteria

1. The default C64 PAL profile is built by `ArchitectureBuilder` with a selected C64 system core and explicit CPU, VIC-II, SID, CIA1, CIA2, PLA/address decode, RAM, ROM, color RAM, keyboard, joystick, IEC, datasette, and cartridge connections.
2. x64sc variants can override timing, chip revision, ROM/resource identity, board availability flags, and bus/interconnect policy through profile/system-core data.
3. A test can prove that two variants with the same chips but different board policy produce different bus-visible behavior without changing chip code.
4. Core timing tests validate interrupt routing, raster/badline timing, VIC/CPU bus ordering, and selected memory windows through the system core.
5. Final lockstep validation can select every x64sc profile and compare CPU, memory windows, CIA/VIC/SID registers, IRQ/NMI, and raster checkpoints against native x64sc.
6. The `src/ViceSharp.Chips` source tree is inventoried and every remaining type is classified as reusable chip behavior, chip variant, media-format helper, moved device helper, or retired duplicate/stub.
7. Shared chip implementations contain no C64, C1541, or other machine-specific board glue; C64 CPU timing, processor-port reset policy, CIA/SID address windows, VIC-bank translation, and IEC/datasette/cartridge glue live outside shared chip cores.
8. VIA behavior is implemented once as a shared chip, and C1541 drive wiring is encapsulated in drive/device adapters rather than in the VIA implementation.
9. C64/device helpers that are not shared chips, including IEC drive runtime, standard cartridge mapping, datasette, C64 input/VKM, and media capture helpers, no longer live in `src/ViceSharp.Chips`.
10. `TEST-ARCH-CHIPGLUE-001` and the x64sc lockstep/checkpoint gate pass with 0 failed and 0 skipped tests for the chip-glue remediation scope.
11. `ac-c1541-mechanism-compiled-owner`. The public sealed C1541 drive mechanism adapter is compiled into ViceSharp.Core. ViceSharp.Chips does not define the adapter. The boundary test uses compiled type metadata so an equivalent partial type declaration preserves the same ownership contract.

12. `ac-vic20-startup-reset-order`. For stock unexpanded PAL and NTSC VIC-20 cold startup, board initialization services the first CPU reset and queues the border-mode power cycle from the reset-time VSYNC callback. It services the queued request at the next instruction boundary, after LDX #$FF, and rebases the board clock to six while retaining X=$FF. In the mapped KERNAL reference, retain closing clocks 7, 8, 7, 8, 9 in that order. Each gate seven closes the ordered reads $FFFC=$22, $FFFD=$FD, $FD22=$A2. Each gate eight closes $FD23=$FF. Gate nine closes $FD24=$78. The first and second opcode fetches see X=$00 and X=$FF respectively. Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075: mainviccpu.c:461-477,563-582; machine.c:195-214,250-282; vsync.c:370; vic20/vic-resources.c:53; vic20/vic20.c:1202; 6510dtvcore.c:417-428,1744-1764. Verification: TEST-VICE-001/ac-vic20-startup-reset-order.

13. `ac-vic20-live-via-timer1-interrupt`. For an eligible live VIC-20 VIA interrupt, admit at the source fetch boundary using xvic request age and prior opcode rules. Keep the ordinary opcode fetch when the request is too young. Each eligible IRQ and NMI entry closes two separate dummy reads, then three separate PCH/PCL/P stack writes with B clear, then low and high vector reads. IRQ sets I before the low FFFE vector read, and NMI sets I after the high FFFB vector read. Publish handler PC after vector high while preserving interrupted PC at both vector clocks. In the six-count one-shot fixture, request clock 55 leaves ordinary mapped reads of 0224/0225 at closing clocks 57/58, dummy reads of 0225 at 59/60, stack writes at 61/62/63, vector reads at 64/65, and handler fetch at 66 on both standards. Apply the same IRQ entry timing to an active IRQ after native restore. Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, mainviccpu.c:488-538; 6510dtvcore.c:314-408,1744-1770. Verification: TEST-VICE-001/ac-vic20-live-via-timer1-interrupt.

14. `ac-vic20-irq-nmi-vector-redirection`. For PAL and NTSC VIC-20, an NMI arriving after IRQ admission redirects the IRQ vector to FFFA/FFFB if its source timestamp is at least two clocks old at the low-vector access. Keep both dummy reads and all three IRQ stack writes with B clear. Set I before the redirected low-vector access, consume the admitted edge, and publish the redirected handler after vector high. A younger edge retains the IRQ vector and stays pending. Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c:314-349,389-405. Verified by `Vic20LiveViaInterruptTests.Board_redirects_admitted_irq_only_for_mature_nmi` and its mock controls.

### Verification Method

- Unit tests for system-core address decoding and signal routing.
- Integration tests that instantiate each x64sc profile and assert selected system-core policy.
- Native x64sc lockstep tests that compare bus-visible behavior across all required variants.
- Boundary tests that keep UI/client code outside system-core internals.
- `ChipGlueBoundaryTests` plus focused CIA/VIA/SID/VIC/IEC/drive/cartridge/input/tape/media tests that keep machine/device glue outside reusable chip implementations.
- `docs/requirements/traceability/ARCH-CHIPGLUE-001-Chip-Audit-2026-06-12.md` records the source inventory, VICE separation reference, moved/retired items, and validation evidence.

### Related TRs

- TR-CYCLE-001 (Sub-cycle and bus-phase accuracy)
- TR-DET-001 (Deterministic replay)
- TR-LIB-001 (Library-first reusable core)
- TR-GRPC-BOUNDARY-001 (Host-owned emulator/session boundary)

### Design Decisions

- The system core is not a UI or host concern; it is part of the emulator runtime model.
- `ArchitectureBuilder` remains the machine assembly boundary between system-core policy and concrete chip instances.
- The system core is the right home for PLA/address-decoder logic, machine-specific bus policy, and chip interconnects.
- x64sc model diversity is the first proving ground for the definable computer architecture.
- Shared chips remain reusable silicon models; board and device adapters own the glue logic that binds those chips into a specific machine.
