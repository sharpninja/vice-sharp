# C64 Commodore 1764 REU

Payton directed implementation of the 1764 during Phase E. The reference is the x64sc C64-family build of VICE at `cc67418cba58e71d8e70fd353e9de47199ad2075`, with the size set to 256 KiB. The peripheral is opt-in. C64 and C128 discovery share the catalog entry. C128 runtime integration, other REU capacities, and desktop UI are outside this slice.

## Requirements and verification order

- `FR-PERIPHERAL-CART-REU-001/ac-profile-1/ac-profile-2` requires the entry for C64/C64C/SX-64 and C128. Assert the display label `RAM Expansion Module`, the internal selector `-105` (`CARTRIDGE_REU`), its RAM expansion group `0x0002`, and the resolved selector. Sources are `c64/cart/c64cart.c:342`, `c128/cart/c128cart.c:190` and `cartridge.h:154,371,665`.
- `FR-PERIPHERAL-EXP-REU-ENABLE-001/ac-enable-1` requires the C64-family enable dispatcher. Assert that the selector invokes the REU enable handler, then calls the existing slot conflict policy, and reports success only when the selected device is enabled. Native conflict handling tests membership in the existing slot lists. That call does not imply the REU must eject a regular main-slot cartridge. Sources are `c64/cart/c64carthooks.c:1459–1552` and `c64/cart/reu.c:323–346`.
- The 42 MOS 6510 RMW `ac-reu-write-effect` clauses already specify the CPU and mapped write behavior. Their `ac-reu-bus` TEST links identify the real-device binding as pending. Exercise each affected opcode with real IO2 command setup and the real 1764. Record the dummy write, the elapsed but suppressed result write, the first eligible DMA bus use, data transferred, and the following ordinary store. Retain disabled, unarmed, and armed normal-store cases. The shared bus selects the `$FF00` write modifier from machine metadata.

Payton directed deriving the remaining criteria directly from pinned VICE. The canonical QBrain device records are mirrored in [FR-C64-REU1764](../requirements/functional/FR-C64-REU1764.md). Use the same cases, observations, and assertions with independent correct and intentionally wrong mocks, then the real device and the production machine. Run focused Nuke tests on Linux and retain TRX evidence for both providers. No native lockstep or boot-prefix evaluation starts before the full opcode requirement and TDD gate.

## Device verification sequence

- **IO2 and reset.** Register IO2 at `$DF00–$DFFF` with a `$1F` offset mask. Confirm the enables and disable, I/O banking, offset aliases, inactive fallback, unused offsets, read-only status, read versus peek side effects, forced-one bits, and paired-register writes from their shadow bytes. Reset registers to the native 1764 values without refilling RAM. Cold power-up initializes RAM with the pinned deterministic pattern. Sources are `c64/cart/reu.c:269–291,323–346,602–675,868–1078`.
- **Addresses and transfer state.** Test 256 KiB physical backing separately from the REC's 512 KiB address counter. Banks 4–7 have no backed DRAM. Writes are discarded there and reads use the floating latch. Check host wrap at `$FFFF`, REC wrap at `$7FFFF`, independent fixed-address bits, a zero length of 65,536, the residual count, and autoload of shadow state. Test C64 DMA RAM at `$0000` and `$0001` separately from the CPU port and exercise mapped reads and writes above zero page. Sources are `c64/cart/reu.c:389–435,1079–1223,1524–1560` and `c64/c64memsc.c:542–564`.
- **Four operations and IRQ.** Test host-to-REU, REU-to-host, swap, and verify with distinct byte sequences. Verify distinguishes equal buffers, a mismatch on the last byte, a mismatch on the penultimate byte with both possible final comparisons, and an earlier mismatch. Assert exact address/count/status changes, the extra verify clock, REU-to-host prefetch, status accumulation, end-of-block and verify IRQ masks, immediate IRQ on qualifying mask writes, and status-read acknowledgment of only the REU's IRQ source. Sources are `c64/cart/reu.c:980–1078,1174–1469`.
- **Request and arbitration.** Test immediate versus deferred commands, a delayed request consumed by `$FF00`, a repeated trigger, and no request when disabled. Watch CPU writes finish before the first CPU read yields. Test priority when VIC-II already holds the bus, its different arbitration during REU read and write phases, swap's read and write clocks, and the late sprite-0 request. Assert the actual bus transfer order and clock positions. Sources are `mainc64cpu.c:112–128,367–387`, `c64/cart/reu.c:816–850,1492–1560`, and `viciisc/vicii-cycle.c:618–638`.
- **State continuity.** Reconcile any image and snapshot requirements with the same 1764 configuration before selecting support. Keep the CPU checkpoint gate tied to what its saved image actually contains. The retained Phase E READY checkpoint predates enabling the production REU. Relevant native boundaries are `c64/cart/reu.c:667–817,1563 onward`.

## Implementation boundaries

Keep the REC registers, IRQ, expansion RAM, transfer cursor and lifecycle in `ViceSharp.Peripherals.C64`. Attach it at C64 composition and route it through the existing clock, IRQ line and map. The board supplies IO2 routing, the `$FF00` modifier and the DMA access functions. A DMA store bypasses the CPU write modifier, and an access by active DMA cannot re-enter its own IO2 registers. Device claims distinguish pending requests from ownership on the granted PHI2 cycle. Preserve the dormant machine path with the peripheral disabled. Catalog discovery and the device share the immutable `IPeripheral.Metadata` record.

Bind catalog and enable cases first and verify both the public request path and internal dispatch. Bind register and transfer cases next, then the 42 opcode cases at the full machine boundary. Keep the opcode counts and requirement statuses tied to verified evidence and the Phase E exit review.

## Linux evidence, 2026-11-26

Run root `TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013` in the primary checkout. Every focused run below used Nuke `NativeRestoreRegressionTest` with configuration Release. Each wrote `ViceSharp.TestHarness.trx` and an empty `native-load.log`.

- `attachment-mock` selected `C64Reu1764AttachmentTests`. Five mock cases passed.
- `register-mock` selected `C64Reu1764RegisterTests`. Four mock cases passed before the register file was implemented.
- `register-bound` selected both attachment and register classes. Ten tests passed, including the binding to the real register file and the retained nine mock cases. The binding exercises decoded REC offsets. Actual board IO2 claims and peeks versus live status reads still require device-level tests.
- `transfer-mock` selected `C64Reu1764TransferTests`. Eight mock cases passed before DMA engine implementation.
- `transfer-bound` selected the transfer class again. Sixteen tests passed. The eight production-bound cases used controlled host memory and granted clocks to check stash, fetch, swap and the five verify outcomes.

- `controller-and-address` passed 18 cases covering command grants, source IRQ and acknowledgment, SHA-256 of all 256 KiB, warm reset retention, both counters, fix bits and zero length.
- `map-and-shadows-bound` passed 12 cases covering the physical CPU port bytes, mapped BASIC reads, store-through RAM, address shadows and autoload. Both VIC-II models passed the C64 DMA view cases.
- `arbitration-bound` passed eight mock and real arbiter cases. They include VIC-II priority, the distinct REU BA sample and the last write's extra clock.
- `peripheral-metadata-bound` passed 64 focused cases. The catalog and device share the same discovery metadata, including C128 compatibility.
- `c64-composed-1764` passed 738 cases. Two model-specific factory tests select the device through `ExpansionCartridgeSelector`, program the real IO2 registers and verify a stash/fetch round trip. The same run binds the 42 `$FF00` opcode criteria to the real controller on MOS 6569 and MOS 8565.

All listed runs had zero failures or skips. The code is wired into the C64 factory as an optional family peripheral. Phase E acceptance still requires the original full gates and independent review.

Local Nuke `PackNuget` verified that the core bundle includes `ViceSharp.Peripherals.C64.dll`. The validation package version is `0.0.0-phase-e-1764-validation`. The packaging receipt is `pack-local.log` under the same test run root.
