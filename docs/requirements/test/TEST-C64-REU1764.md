# C64 1764 verification

## Catalog and attachment

**ID:** TEST-REU1764-ATTACHMENT-001

- `ac-catalog` For C64, C64C and SX-64 verify label, type, group and resolved selection. Negative controls reject wrong values.
- `ac-dispatch` Verify selected handler, conflict resolution and checked outcome in order, with enabled and failed outcomes. Negative controls reject swapped order, wrong type and skipped checks.
- `ac-metadata` With independent correct and intentionally wrong mock metadata, verify the ID, name, description, systems and features. Bind the same assertions to the real catalog and device. C64 and C128 resolve one 1764 entry before attachment, with no runtime startup to discover metadata.

## Test Memory-mapped REC registers and reset

**ID:** TEST-REU1764-REGISTERS-001

Bind the criteria in `FR-REU1764-REGISTERS-001` using passing correct and discriminating incorrect mocks, then the same cases against the production device.

## Test REC and C64 DMA addressing

**ID:** TEST-REU1764-ADDRESS-001

Bind the criteria in `FR-REU1764-ADDRESS-001` using passing correct and discriminating incorrect mocks, then the same cases against the production device.

## Test Host to REU DMA

**ID:** TEST-REU1764-STASH-001

Bind the criteria in `FR-REU1764-STASH-001` using passing correct and discriminating incorrect mocks, then the same cases against the production device.

## Test REU to host DMA

**ID:** TEST-REU1764-FETCH-001

Bind the criteria in `FR-REU1764-FETCH-001` using passing correct and discriminating incorrect mocks, then the same cases against the production device.

## Test Bidirectional swap DMA

**ID:** TEST-REU1764-SWAP-001

Bind the criteria in `FR-REU1764-SWAP-001` using passing correct and discriminating incorrect mocks, then the same cases against the production device.

## Test Compare host and REU DMA

**ID:** TEST-REU1764-VERIFY-001

Bind the criteria in `FR-REU1764-VERIFY-001` using passing correct and discriminating incorrect mocks, then the same cases against the production device.

## Test End-of-block and verify interrupts

**ID:** TEST-REU1764-IRQ-001

Bind the criteria in `FR-REU1764-IRQ-001` using passing correct and discriminating incorrect mocks, then the same cases against the production device.

## Test DMA request, FF00 and x64sc bus grants

**ID:** TEST-REU1764-BUS-001

Bind the criteria in `FR-REU1764-BUS-001` using passing correct and discriminating incorrect mocks, then the same cases against the production device.
