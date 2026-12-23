# PLAN-VSFLOCKSTEP-001: Complete and productionize native VICE snapshot support

Review-timing clarification, 2026-10-08T08:19:01-05:00: the operator authorized already-approved work to continue without HV until local noon today, followed by local Claude Opus 5.5 max review of everything missed. See the active section in `HANDOFF.md` and heartbeat `catch-up-vicesharp-hv-at-noon`. This does not approve this draft's otherwise unapproved product work, waive real VSF gates, or count mock tests as native snapshot interoperability. All affected work must be included in the noon catch-up scope.

Temporary reviewer override, operator directive 2026-10-08: Grok is unavailable. Use local Claude Code `claude-opus-5-5` at `max` for upcoming HV, including remediation reviews, until the operator changes this instruction. This supersedes the alternating/Grok reviewer wording below. See `HANDOFF.md` for the full override; all existing gates, thresholds, receipts, isolation, and no-limit rules remain unchanged.

Status: On 2026-11-26 Payton approved D5 for Gate 0 and Slices 1 to 5 on the lockstep path. Phase D supplied Slice 1. Slices 6 and 7 belong to product completion. The existing Gate 0 evidence and review requirements still apply.

Gate 0 runtime boundary, 2026-11-28. Phase D D1 retired the patched hosted shim builders. The x64sc and xvic observer executables supply independent fixture and cycle evidence. The production snapshot bridge leases a separate matching in-process VICE runtime relinked from the same pinned stock object set. [Native runtime contract](#preserve-vice-as-the-file-format-implementation) [Phase D D1 amendment](PLAN-NATIVERESTORE-001.md)

## Goal

Complete the existing managed VSF support and restore native VICE `.vsf` as the canonical ViceSharp snapshot format for x64sc C64 and xvic VIC-20. Every normal public and desktop snapshot path must load and save `.vsf` through the production bridge, and the managed emulator must resume deterministically against the matching VICE engine for at least 100,000 cycles.

The operator correction is binding: native VICE snapshot capability is a must and is non-negotiable. Proprietary ViceSharp snapshot and replay formats do not satisfy this goal.

## Requirements and traceability

The 2026-12-15 QBrain Layer 1 readback records 148 criteria across the six
requirements below, including five satisfied criteria. The exact record and
mapping readback is retained in
`docs/receipts/phase-e-resume/20261212T174819/vsf-gate-zero-20261215T172933/canonical-definition-readback.json`
in the root workspace. Phase E acceptance remains open.

- `FR-SNP-005` is in progress with nine criteria for canonical native VICE
  snapshot interoperability.
- `FR-VSFLOCKSTEP-001` is in progress with three criteria for external x64sc
  VSF resume in the native oracle.
- `TR-LOCKSTEP-VSF-001` is in progress with 119 criteria covering the
  production bridge, default routing, state transfer, rollback, lockstep and
  installed packaging. The READY SID regression is
  `ac-c64c-ready-sid-bus-restore`.
- `TR-VSFLOCKSTEP-RESUME-001` is completed with two satisfied criteria for
  backward-compatible native module resume and VIC-II model alignment.
- `TEST-SNP-002` is in progress with 14 unsatisfied criteria covering
  routing, bidirectional x64sc/xvic compatibility, corruption, desktop
  packaging and Phase E continuation.
- `TEST-VSFLOCKSTEP-001` is completed with one satisfied criterion for
  external x64sc full resume.

Related requirements: `FR-SNP-001`, `FR-SNP-002`, `FR-SNP-003`, and `TR-DET-001`.

`PLAN-VSFLOCKSTEP-001` remains open until every gate has executable proof and hostile AGREE with accuracy and completeness each at least 98.

## Scope

In scope:

- Existing native VICE snapshot bridge and managed state-injection path.
- Native `.vsf` load and save for x64sc C64 and xvic VIC-20.
- Complete state transfer required for deterministic continuation: CPU, memory, video, CIA/VIA, SID/VIC audio, timing, interrupts, banking, cartridges, tape, and drives represented by the supported snapshot.
- Production `SnapshotServiceHost`, desktop file command, quick-slot, and named-slot integration with `vice.native.vsf` as the canonical default.
- Bidirectional VICE compatibility and at least 100,000 post-restore lockstep cycles.
- Mandatory native libraries and fixtures with zero skipped acceptance tests.

Out of scope:

- UWP and Xbox implementation. Their historical requirements are not deleted or retired, but they are outside this effort.
- VICE machines other than x64sc C64 and xvic VIC-20.
- A replacement managed parser for VICE's version-specific snapshot modules.
- Starting Phase 3 or Phase 4 from the current parity plan without the separately required operator direction.

## Corrected existing baseline

Managed VSF support has existed for months. The evidence is in the current tree:

- `SnapshotResumeSpikeTests.ParseVsf` is a managed container walker for the `MAINCPU` and `C64MEM` modules used by the original feasibility spike.
- `LockstepValidator.RunFromSnapshot` loads a `.vsf` into a native VICE instance, resets the managed machine, calls `StageManagedFromNative`, and immediately compares managed and native execution.
- `LockstepValidator.StageManagedFromNative` transfers all 64 KB RAM, the written 6510 processor-port direction/data values, CPU architectural registers, VIC-II registers/raster/badline/display state, and CIA1/CIA2 ports, timers, control, flags, and masks into the managed machine. It calls `GetCpuPipelineState`, but consumes only `PportDir` and `PportData`; `InjectSnapshotResumeState` writes A/X/Y/S/P/PC and then calls `ResetInFlightState`. The current bridge therefore reconstructs a first-cycle restart with a measured stagger; it does not import the native instruction pipeline, BA-low flags, pending-interrupt clocks, or delay counters.
- `Mos6502.InjectSnapshotResumeState`, `Mos6569.InjectSnapshotState`, and `Mos6526.InjectSnapshotState` are production chip hooks created for this resume path.
- `SaveManagedRunLog` deliberately uses a short-lived native instance to decode version-specific VSF module blobs before staging the managed machine.
- `IViceNative`, `ViceNative`, and `ViceNative.Xvic` already expose native `ReadSnapshot` and `WriteSnapshot` operations.
- The dirty worktree also contains internal C64 execution-image support used by FR-SNP-003 replay/rollback work. That internal image is useful managed-state infrastructure, but it is neither the native VSF format nor proof that VICE pipeline fields can be imported.

The earlier draft incorrectly described this as absent and proposed a new managed container codec. That approach is withdrawn.

## Original feasibility baseline and divergence

The following observations describe the original harness-bound implementation. The current C64 public restore route dispatches VSF payloads through [SnapshotServiceHost](../../src/ViceSharp.Host.InProcess/Services/SnapshotServiceHost.cs) to the native staging and managed transaction described in the locked architecture below. The runtime leases are separate from the observer executables. Phase E evidence covers the supported C64 restore checkpoints and their tested state; managed reverse transfer and default capture remain later plan work.

Observation:

- The working managed resume bridge is located in `tests/ViceSharp.TestHarness/LockstepValidator.cs`, not in a production service.
- The C64 bridge transfers RAM, processor port, CPU, VIC-II, and CIA state. It does not yet prove complete SID, cartridge, tape, drive, and every cycle-visible peripheral state required by FR-SNP-005.
- `StageManagedFromNative` is C64-specific. It expects `Mos6569` and two `Mos6526` devices and does not stage an xvic VIC-20 machine with VIC-I and dual VIA.
- Native write exists, but there is no proven production transfer of complete managed state into a native VICE instance before `WriteSnapshot`.
- `SnapshotServiceHost` exposes only `vice-sharp.machine-snapshot.v2` and `vice-sharp.runtime-snapshot.v1`; normal capture and restore paths do not route through the existing native VSF bridge.
- Several VSF tests skip when the native library or fixture is absent. A skip cannot prove the non-negotiable capability.

How ViceSharp diverged from VICE:

- The VSF bridge became a test-harness staging mechanism instead of the production snapshot boundary.
- Later proprietary snapshot formats displaced the required VICE-native snapshot path, became the normal product formats, and captured less state than VICE.
- xvic support and reverse managed-to-native state transfer were not completed under the same acceptance gate.

How ViceSharp gets back to VICE:

- Move the already proven state-transfer mechanism into production without changing its behavioral oracle.
- Let native VICE continue to read and write its version-specific file format.
- Complete state export and import for C64 and VIC-20, then prove field equality and long-run lockstep in both directions.
- Make that native VSF bridge the default for every normal snapshot API, desktop file command, quick slot, and named slot, and make missing prerequisites fail.
- Isolate any retained proprietary reader behind an explicit import-only migration boundary rather than exposing it as a peer snapshot format.

The narrow FR-SNP-003 cartridge replay remediation received hostile AGREE at 99 accuracy and 99 completeness. That verdict proves only cartridge replay value preservation. It does not prove native VICE snapshot compatibility and cannot close Phase 2 after `FR-SNP-005` was added.

## Locked architecture

### Preserve VICE as the file-format implementation

- Native VICE remains the VSF reader and writer. ViceSharp will not duplicate VICE's version-specific module parsers in a new managed codec.
- The observer executables generate fixtures and supply the independent comparison records. The snapshot runtime is an in-process library with external ABI and state accessors. On Linux, `Link-PinnedSnapshotRuntime.ps1` links `libvice_x64.so` and `libvice_xvic.so` from each machine's position-independent stock objects. The exported calls reach the pinned VICE `machine_read_snapshot` and `machine_write_snapshot` functions. [Runtime link](../../native/Link-PinnedSnapshotRuntime.ps1) [Native ABI](../../tools/immutable-vice/snapshot-runtime.c)
- Load path: `NativeSnapshotStager` owns the lease and a separate copy of the input. The C64 and VIC-20 adapters detach the restored state before the lease is released. They also project specific validated input fields needed for launch or omitted by the stock export seam. Stock VICE performs the snapshot deserialization. `NativeSnapshotRestoreTransaction` owns session identity, generation revalidation, live apply and rollback. [Stager](../../src/ViceSharp.Host.InProcess/Runtime/NativeSnapshotStager.cs) [Transaction](../../src/ViceSharp.Host.InProcess/Runtime/NativeSnapshotRestoreTransaction.cs)
- Save path for Slice 5: the matching adapter captures an immutable checkpoint, imports it into a leased instance, and uses the same native ABI to invoke `WriteSnapshot`. The native writer entry point exists. Reverse transfer and public capture require the qualifying Slice 5 and Slice 6 evidence, respectively.
- Slice 6 owns desktop packaging and its capability checks. Its Windows runtime proof is a separate deliverable from the Linux link.
- The native instance is a format bridge and oracle. Emulation continues in the managed machine after load.

### Production seams

- `ViceSharp.Abstractions` defines the serialization-free contracts. `ViceSharp.Core` owns the native factory, interop and machine state bridges. `ViceSharp.ViceCompatibility` owns VSF framing and the pinned launch rules. `ViceSharp.Host.InProcess` owns the snapshot readers, staging and live session transaction. Slice 6 owns canonical protocol routing and explicit legacy import.
- Keep reusable CPU, VIC-II/VIC-I, CIA/VIA, SID/audio, memory, cartridge, tape, and drive contracts machine-agnostic. C64/x64sc and VIC-20/xvic wiring, module selection, and restore order stay in their owning adapters.
- Keep `LockstepValidator.StageManagedFromNative` as a thin call into the production bridge until all callers migrate, then remove the duplicated staging code.

The contracts are locked before Slice 1:

```csharp
public enum ViceMachineKind { C64Sc, Vic20 }

public enum ViceMachineModel
{
    C64Pal, C64CPal, C64OldPal, C64Ntsc, C64CNtsc, C64OldNtsc, C64PalN,
    Sx64Pal, Sx64Ntsc, Pet64Pal, Pet64Ntsc, Ultimax, C64Gs, C64Jap,
    Vic20Pal, Vic20Ntsc, Vic21, Vic1001
}

public interface IViceNativeFactory
{
    ValueTask<IViceNativeLease> AcquireAsync(
        ViceMachineKind machine,
        ViceMachineModel model,
        TimeSpan timeout,
        CancellationToken cancellationToken);
}

public interface IViceNativeLease : IAsyncDisposable
{
    IViceNative Native { get; }
}

public interface IViceSnapshotEnvelopeValidator
{
    ViceSnapshotEnvelope Validate(
        ReadOnlySpan<byte> payload,
        ViceMachineKind expectedMachine,
        ViceSnapshotManifest manifest);
}

public interface IViceSnapshotMachineAdapter
{
    ViceMachineKind Machine { get; }
    ViceSnapshotStateBundle CaptureManaged(IMachine machine, ViceSnapshotSessionContext context);
    ViceSnapshotStateBundle ExportNative(IViceNative native, ViceSnapshotEnvelope envelope);
    void ValidateForManaged(ViceSnapshotStateBundle state, IMachine machine, ViceSnapshotSessionContext context);
    void ApplyManaged(ViceSnapshotStateBundle state, IMachine machine);
    void ImportNative(ViceSnapshotStateBundle state, IViceNative native);
}
```

Production code accepts only the closed `ViceMachineModel` enum. `ViceNativeFactory` maps it to these canonical snapshot runtime selectors: `C64Pal -> c64`, `C64CPal -> c64c`, `C64OldPal -> c64old`, `C64Ntsc -> c64ntsc`, `C64CNtsc -> c64cntsc`, `C64OldNtsc -> c64oldntsc`, `C64PalN -> paln`, `Sx64Pal -> sx64pal`, `Sx64Ntsc -> sx64ntsc`, `Pet64Pal -> pet64pal`, `Pet64Ntsc -> pet64ntsc`, `Ultimax -> ultimax`, `C64Gs -> c64gs`, `C64Jap -> c64jap`, `Vic20Pal -> vic20`, `Vic20Ntsc -> vic20ntsc`, `Vic21 -> vic21`, and `Vic1001 -> vic1001`. The aliases accepted by the native runtime bindings are compatibility inputs only; production adapters emit only these canonical selectors. A model not in this enum fails before native acquisition.

The top-level immutable state contract is locked as:

```csharp
public sealed record ViceSnapshotStateBundle(
    ViceMachineKind Machine,
    ViceMachineModel Model,
    string ViceCommit,
    ViceSnapshotContainerDescriptor Container,
    ImmutableArray<ViceSnapshotModuleDescriptor> Modules,
    ulong MasterClock,
    CpuSnapshotState Cpu,
    ImmutableArray<byte> Ram,
    ImmutableArray<byte> ColorRam,
    MemoryBankingSnapshotState Memory,
    VideoSnapshotState Video,
    ImmutableArray<CiaSnapshotState> Cias,
    ImmutableArray<ViaSnapshotState> Vias,
    AudioSnapshotState Audio,
    CartridgeSnapshotState? Cartridge,
    TapeSnapshotState? Tape,
    ImmutableArray<DriveSnapshotState> Drives,
    InterruptSnapshotState Interrupts,
    ImmutableArray<MediaAttachmentFingerprint> Attachments);
```

The named subrecords are serialization-free `ViceSharp.Abstractions` records. `CpuSnapshotState` contains the architectural registers plus opcode, micro-cycle, BA-low flags, IRQ/NMI pending clocks, and delay fields; `MemoryBankingSnapshotState` contains the processor port, written direction/data, decoded banks, and RAM-under-ROM state; `VideoSnapshotState` contains the complete VIC-II or VIC-I registers and raster/fetch/display/sprite pipeline; the ordered CIA/VIA records contain ports, DDRs, counters, latches, control, TOD/serial, IRQ flags, and pipeline state; `AudioSnapshotState` contains SID or VIC oscillator/envelope/filter state; the cartridge, tape, and drive records contain their type/banks/dirty state, motor/position/sense state, and drive CPU/RAM/VIA/image/head/track/bit/write state respectively. Arrays are defensively copied into `ImmutableArray<T>`. Slice 1 freezes every leaf property name and type in the state-transfer manifest before any bridge implementation; a blank, duplicated, or unmapped leaf fails the manifest test.

`ViceSnapshotSessionContext` contains the session id, machine kind, exact profile/model selector, video standard, `SnapshotMutationGeneration`, and immutable media attachment fingerprints. `EmulatorRuntimeSession.SnapshotMutationGeneration` increments under `SyncRoot` on reset, profile/model change, media attach/detach, machine replacement, cartridge persistence mutation, and successful restore. Load captures a context before native staging and must match it again after acquiring `SyncRoot`; mismatch returns `SessionChanged` without mutation. Save captures the bundle and context atomically under `SyncRoot`; later live-machine progress does not invalidate that already captured checkpoint.

The current `NativeCpuPipelineState` fields are not treated as imported merely because they are exported. Slice 2 first preserves the current first-cycle restart behavior exactly. Slice 3 adds explicit managed execution-state fields and import hooks for every manifest-mapped native pipeline value, or records a VICE-source-backed equivalence proof for a value that cannot affect continuation. `ResetInFlightState` is not accepted as full pipeline restore.

### Error contract

All bridge failures use `ViceSnapshotCompatibilityException` with a `ViceSnapshotErrorCode`: `NativeRuntimeUnavailable`, `NativeBusy`, `UnsupportedModel`, `WrongMachine`, `UnsupportedContainerVersion`, `UnsupportedModuleVersion`, `MissingMandatoryModule`, `DuplicateMandatoryModule`, `InvalidLength`, `OversizedPayload`, `TrailingData`, `NativeReadFailed`, `StateExportFailed`, `SessionChanged`, `ManagedValidationFailed`, `ManagedApplyFailed`, `RollbackFailed`, `NativeImportFailed`, or `NativeWriteFailed`. Cancellation remains `OperationCanceledException`.

- Invalid snapshot input maps to `RpcStatus.InvalidArgument`.
- Missing native binaries or ROM prerequisites and a busy native singleton map to `RpcStatus.Unavailable`.
- A changed session/profile/attachment token maps to `RpcStatus.FailedPrecondition`.
- Apply, rollback, import, or write failures map to `RpcStatusCode.Internal` with the stable error code and safe diagnostic text. Add `RpcStatus.Internal(string)` rather than constructing ad hoc statuses.
- Save failure returns no `SnapshotDto`; restore failure returns no resumed status. No failure falls back to a proprietary format.
- If rollback fails, set the session to `Stopped`, record a `SnapshotFault` containing both the apply and rollback error codes, and prevent resume/mutation operations with `FailedPrecondition` until the session is destroyed and recreated. The emulation pump already ignores stopped sessions.

### Native ownership, timeout, and cancellation

- Both matching runtime libraries export `int vice_machine_try_create_model(const char *model_selector, void **machine)`. The return enum is `VICE_CREATE_OK = 0`, `VICE_CREATE_BUSY = 1`, `VICE_CREATE_INVALID_MODEL = 2`, `VICE_CREATE_INIT_FAILED = 3`, and `VICE_CREATE_OUT_OF_MEMORY = 4`. Only `OK` returns an owned handle. The external ABI uses an atomic create gate and returns `BUSY` if creation or a lease is already active.
- The x64sc and xvic runtime libraries have independent process-local ownership. One C64 lease and one VIC-20 lease may coexist. `ViceNativeFactory` selects the runtime by `ViceMachineKind`, polls the non-blocking export at intervals up to 25 ms, honors cancellation, and fails with `NativeBusy` after at most ten seconds of acquisition. A success returned after cancellation or the deadline is disposed before returning to the caller. [Factory](../../src/ViceSharp.Core/Snapshots/ViceNativeFactory.cs)
- `NativeSnapshotStager` owns its lease with `await using` and its unique temporary directory. It deletes the directory in `finally` on success, failure, or cancellation.
- Native `ReadSnapshot` and `WriteSnapshot` are non-interruptible once entered. Cancellation is checked before acquisition, before each native call, and before live mutation. If cancellation arrives during a native call, the call is allowed to finish, its staged state/output is discarded, the temporary directory is removed, and `OperationCanceledException` is returned without live mutation. Once transactional managed apply begins under `SyncRoot`, cancellation is deferred until apply or rollback completes; the operation reports the actual committed result rather than claiming cancellation after state changed.

### VSF envelope validation

`ViceVsfEnvelopeValidator` performs read-only, machine-agnostic framing validation before native VICE reads the payload. It validates the 19-byte `VICE Snapshot File\x1a` magic, the two one-byte container-version fields, and the 16-byte NUL-padded machine name. If the 13-byte `VICE Version\x1a` marker is present at offset 37, it consumes the current 21-byte VICE-version block and modules begin at byte 58; if that marker is absent, it follows pinned `snapshot_open` behavior for pre-2.4.30 files and modules begin at byte 37. Each module header is exactly 22 bytes: 16-byte NUL-padded name, one-byte major, one-byte minor, and a four-byte little-endian total module size that includes the 22-byte header. Every total size must be at least 22, checked addition must remain within `payload.Length`, and the final module must end exactly at EOF.

There is no arbitrary 64 MiB or 512-module compatibility cap. The validator operates on the already accepted `ReadOnlySpan<byte>` and bounds iteration by `payload.Length / 22`; the protocol/host's ordinary message and allocation limits apply before this method and map to `OversizedPayload`. Mandatory names and supported version ranges come only from the pinned manifest. Missing or duplicate mandatory names fail. Unknown optional modules are allowed and remain native VICE's responsibility. The validator never parses or rewrites version-specific module payloads. A separate, narrowly scoped legacy `MAINCPU` compatibility adapter handles only validated v1.2 and v1.3 input in a unique temporary copy before immutable VICE reads it: v1.2 gains the absent v1.3 and v1.4 fields, v1.3 gains only the absent v1.4 field, inclusive length is updated, and v1.4 passes through byte-for-byte. Normal current-version capture and restore remain the exact byte stream produced and consumed by native VICE.

VSF has no general checksum. Corruption coverage therefore means malformed envelope/framing/length/module-set data or payload damage that native VICE rejects. The plan does not promise detection of arbitrary payload bit flips that satisfy both structural validation and native VICE.

### Public protocol

- Add `SnapshotFormats.NativeViceVsf = "vice.native.vsf"`.
- Change `CaptureSnapshot(SessionRequest)` and its asynchronous transport to return `SnapshotDto.Format == "vice.native.vsf"` and the exact byte stream written by native VICE for supported C64 and VIC-20 sessions.
- `RestoreSnapshot` dispatches `vice.native.vsf` to the production bridge and never falls back to a proprietary payload when native restore fails.
- Add `rpc ImportLegacySnapshot(RestoreSnapshotRequest) returns (RestoreSnapshotResponse);` to `vice_sharp.v1.SnapshotService` in `emulator_host.proto`, regenerate the gRPC server/client through the existing `Grpc.Tools` build, add `SnapshotService.ImportLegacySnapshot`, and add the matching `ISnapshotService.ImportLegacySnapshotAsync` method. Reuse the existing request/response messages; no second transport DTO is introduced. Add `RpcStatus.Internal(string message) => new(RpcStatusCode.Internal, message)` to the existing status factories and use it for the locked internal-error mappings.
- Add an **Emulator Snapshot** group to the existing Avalonia Snapshot menu with `Save Snapshot...`, `Load Snapshot...`, `Quick Save`, `Quick Load`, and a `Named Slots` submenu containing slots 1 through 10, each with Save and Load. Save and Load use `.vsf` as the only default extension and filter, and both call the same snapshot service used by protocol capture/restore. Quick and named slots persist native bytes under `Environment.SpecialFolder.LocalApplicationData/ViceSharp/Snapshots/<machine-kind>/<profile-id>/quick.vsf` and `slot-01.vsf` through `slot-10.vsf`; profile ids are normalized with the existing path-safety convention. Slot saves use write-to-unique-temp plus atomic replace; missing slot loads return `NotFound`; no slot embeds a proprietary envelope or format selector.
- Do not add `CaptureSnapshotAs` as a means of making VSF secondary. An explicit format API is permitted only for diagnostics or legacy import and may not alter the canonical save result.
- Add `SnapshotService.ImportLegacySnapshot` and `ISnapshotService.ImportLegacySnapshotAsync(RestoreSnapshotRequest, CancellationToken)`, returning the existing `RestoreSnapshotResponse`. It alone accepts `vice-sharp.machine-snapshot.v2` and `vice-sharp.runtime-snapshot.v1`, restores that legacy state into the current session once, and leaves every subsequent normal save on native `.vsf`.
- Normal `RestoreSnapshotAsync` rejects either proprietary format with a descriptive migration error directing the caller to `ImportLegacySnapshotAsync`. Replay payloads remain owned by the replay service and are never accepted by either snapshot restore method.
- Internal immutable state bundles used for validation and rollback are implementation details, not a second serialized snapshot format.

This corrects a breaking divergence in the current implementation. Callers that assumed `CaptureSnapshot` returned a proprietary format must migrate to the day-one native VSF contract; they do not retain a competing default.

This plan's product and packaging scope is Avalonia desktop `win-x64`. The shared host resolves an injected `INativeSnapshotRuntimeCapability`; on a host/RID without the packaged native runtime, normal snapshot calls return `RpcStatus.Unavailable` with `NativeRuntimeUnavailable` and never fall back to a proprietary capture. No UWP or Xbox source, command, package, deployment target, or test is modified by this plan. Their historical requirements remain active and are not retired; a future explicitly scoped plan must supply a supported native runtime before those heads can offer snapshot operations. Compile coverage may prove shared interfaces still build, but UWP/Xbox behavior is not a completion claim for this plan.

### State coverage manifest

- Create `docs/requirements/oracles/vice-vsf-state-transfer-manifest.json` from pinned VICE commit `cc67418cba58e71d8e70fd353e9de47199ad2075`.
- Schema version 1 contains `viceCommit`, `fixtureGeneratorVersion`, `containerFraming`, `romAllowlist`, `fixtures`, and `machines`. `containerFraming` records the 19-byte magic, two one-byte container-version fields, 16-byte machine field, current 58-byte and legacy 37-byte header variants, the optional VICE-version marker/block, the 22-byte module header, little-endian integer encoding, and the inclusive module-length rule. Each fixture records relative path, machine/model/video standard, ROM-set hashes, media profile, generation command, cycle checkpoint, file SHA-256, byte length, header variant, and ordered module name/version/inclusive-length entries. Each machine module records name, supported version range, mandatory/optional classification, VICE read/write source anchors, restore order, represented state categories, exact native export/import functions, exact managed record fields, adapter, and test ids.
- For each x64sc and xvic snapshot module, record machine, module name and version, represented state categories, native export/import functions, managed state record, managed adapter, mandatory or optional classification, and source anchors. The manifest test fails if a state field, mandatory module, native function, adapter field, or required test id is blank or duplicated.
- The manifest drives state-transfer coverage. It does not recreate the VSF parser.
- Any module or field that affects deterministic continuation remains mandatory until proven otherwise by the pinned VICE source and local Grok hostile review.

### Fixture and toolchain contract

- Build the pinned VICE observers through `native/build-vice-observer.ps1`. Materialize commit `cc67418cba58e71d8e70fd353e9de47199ad2075` in a clean source root and keep generated output outside both source trees. For the Linux in-process snapshot runtime, feed the captured stock position-independent object sets to `native/Link-PinnedSnapshotRuntime.ps1`. Keep the external ABI and state accessors outside the submodule.
- The fixture prerequisite suite verifies the x64sc and xvic observer receipts, pinned stock VICE source, clean materialization, exact ROM-hash allowlist, fixture hashes, and state-transfer manifest. The production restore tests independently exercise the linked snapshot runtimes and require current runtime identity evidence. Missing or stale required inputs fail the applicable gate. Exact MSYS2 command paths belong to the Windows build preflight.
- Keep the supplied x64sc PAL/C64C true-drive fixture at `tests/ViceSharp.TestHarness/Fixtures/Vsf/ready-c64sc-truedrive.vsf`; its locked SHA-256 is `5C284F5CF0A1BC7E01A2E4117A74158B7A9D60485F5626448F4B7655C0E23C19`, it is 190,854 bytes, it has the current 58-byte VICE 2.0/C64SC header, and its exact 24-module sequence is the one in `FR-VSFLOCKSTEP-001`. Gate 0 read-only proof is retained in `docs/receipts/hv/20261003T100623-0500-vsf-gate0-local-evidence.md`.
- Generate `ready-xvic-pal-unexpanded.vsf` (`vic20`) and `ready-xvic-ntsc-unexpanded.vsf` (`vic20ntsc`) with `GenerateNativeSnapshotFixtures`, the pinned ROM set, and `xvic-observer`. [R17 and the 2026-11-23 amendment](PLAN-NATIVERESTORE-001.md) record the accepted trigger, write, and `MAINCPU` clocks of 100,002. Each model needs two fresh runs per host, valid original hashes and successful writes. Compare all bytes except VIA1 v2.2 payload offsets 23 and 24 while both input latches are disabled. Retain all original files and SHA-256 values. The manifest pins one unchanged candidate per model.
- The base fixture gate is the supplied x64sc file plus both generated xvic files. Media-state fixtures are generated on demand after reverse import exists: C64 PAL with drive/tape/cartridge state in Slice 3/5 and VIC-20 PAL with RAM expansion, standard cartridge, tape, and drive state in Slice 4/5. Their generator arguments, input media hashes, checkpoint cycles, output hashes, and module lists are appended to the same manifest before their slice can pass.
- ROMs and media inputs are never committed or packaged. The generator resolves them through the existing ViceSharp ROM acquisition/configuration path and rejects any base-fixture ROM not in this exact subset of the committed `EnsureCiRomRoot` allowlist: `C64/basic-901226-01.bin` = `89878CEA0A268734696DE11C4BAE593EAAA506465D2029D619C0E0CBCCDFA62D`; `C64/kernal-901227-03.bin` = `83C60D47047D7BEAB8E5B7BF6F67F80DAA088B7A6A27DE0D7E016F6484042721`; `C64/chargen-901225-01.bin` = `FD0D53B8480E86163AC98998976C72CC58D5DD8EB824ED7B829774E74213B420`; `DRIVES/dos1541-325302-01+901229-05.bin` = `D1D45AFB46FD4E2B48D93CA367B889D75654A3B7ACF73044E51F6D880C09369E`; `VIC20/basic-901486-01.bin` = `8BE2D882E0EEB1C6923A43660236EA69D43CA8A3BD0613B1B6C910601584FBED`; `VIC20/kernal.901486-07.bin` = `FF6D1416B91A71F5240A5BB8ADC9FDC1B955374C48322CA47B3E436334F168FB`; `VIC20/kernal.901486-06.bin` = `8FC94BD895F488AC0AE1A52ABDC32988CD63C777770B89A9D415513098535CC2`; `VIC20/chargen-901460-03.bin` = `BDA280726CFE069CA70EF5E2F2D95A29F69D3950C859A12E6979464963FCF502`; and `DRIVES/dos1540-325302+3-01.bin` = `A966E3FF6FD2DB7B8F6D57E4D105C589A92E88A6705201215604AC864CC3C27F`. Media fixture generation may not begin until every input medium has an exact SHA-256 entry committed to the manifest; discovering a hash during the passing generation run is not sufficient.

### Transactional load

1. Reject any non-`vice.native.vsf` format at the normal restore boundary; proprietary formats are directed to explicit legacy import.
2. Capture the live session context and validate the original envelope and manifest against the expected machine. Stage a private input copy using the recorded compatibility rules.
3. Acquire the matching native lease within ten seconds. Write the private input to a unique temporary file and call native `ReadSnapshot`. Native failure occurs before managed mutation.
4. Export the complete native state into an immutable bundle, validate manifest coverage, and release the native lease.
5. Check cancellation, acquire `EmulatorRuntimeSession.SyncRoot`, and recapture the session context. If the generation/profile/model/video/media token changed, return `SessionChanged` without mutation.
6. Capture a complete managed rollback bundle through the same adapter while still under the lock.
7. Apply the represented stages in the manifest's pinned VICE reader order for the selected machine. On C64 the order is recorded in `TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order`. Finish reconstructing the combined interrupt lines and publish session attachment and status within the same transaction.
8. If apply fails, restore the rollback bundle before releasing the lock. If rollback fails, stop and fault the session as defined by the error contract.
9. Increment `SnapshotMutationGeneration` and publish resumed status only after the complete apply succeeds.

### Transactional save

1. Resolve the supported C64/x64sc or VIC-20/xvic adapter and verify native runtime and ROM capability.
2. Acquire `EmulatorRuntimeSession.SyncRoot`, capture the immutable complete managed bundle and session context at one cycle, then release the lock. Do no native work while holding the session lock.
3. Check cancellation, acquire the matching native lease within 10 seconds, reset it to the exact model, and import every mandatory manifest field in the manifest's restore order.
4. Reject incomplete import before `WriteSnapshot`; then call native `WriteSnapshot` to a unique temporary path.
5. Read the exact native-produced bytes, validate their envelope and machine identity without rewriting them, and return `SnapshotDto("vice.native.vsf", capturedClock, payload)` only after complete success.
6. On import, write, validation, or cancellation failure, return no payload and remove the temporary artifact. No path emits a proprietary substitute.

### Deterministic continuation

- Compare CPU and master-clock phase, bus-visible memory, banking, raster and video pipeline, IRQ/NMI state, timers and serial state, audio oscillator, envelope and filter state, media position, cartridge state, and drive state at the restore point and throughout the lockstep window.
- Fail on the first divergence with cycle, subsystem, field, managed value, native value, snapshot hash, and state-transfer manifest revision.

## Current hostile-review state

The fresh local Grok review in `docs/receipts/hv/20261003T144113Z-vsf-canonical-plan-local-grok.verdict.md` returned DISAGREE, accuracy 89, completeness 84, pass 4, fail 8, unknown 7. It did not authorize implementation. This revision responds to every numbered finding:

- F01 remained PASS: the baseline accurately distinguishes architectural-register restart from real native pipeline import.
- F02 now closes the model vocabulary and immutable record types, defines the protobuf RPC and generated transport, locks the status factory, specifies the exact Avalonia file/quick/named-slot surface and persistence, and defines the unsupported-host boundary without adding UWP/Xbox work.
- F03 now binds generator inputs to exact committed ROM hashes and retains local evidence for the supplied fixture, pinned VICE commit, MSYS2 paths, and both shim selector vocabularies.
- F04 now gives the Nuke compatibility target only to Slice 1 and removes the unrelated quarantined `ParityTest` suite from the VSF exit.
- F05 now defines an exact non-blocking ABI in both DLLs and independent C64/xvic singleton/lease behavior.
- F06 now covers current and pre-2.4.30 headers, little-endian inclusive module lengths, exact EOF, and removes invented 64 MiB/512-module compatibility limits.
- F07 now stages loose native files after `DotNetPublish` and before WiX, uses the verified recursive PE import closure, and retains its local import evidence.
- Generated MCP wiki mappings are regenerated through `workflow.requirements.generateDocument`; local traceability and live MCP readback must be retained with the next review.

These are remediation claims about the plan and evidence only. Gate 0 remains open until the corrected contract and evidence clear the independent review at 98/98 or higher. Payton approved the D5 scope on 2026-11-26.

## BDPv4 execution plan

Every slice has four hard stops. Work and review remain local. Operator directive, 2026-10-07: alternate local Grok `grok-4.7` at `xhigh` and local Claude Code `claude-opus-5-5` at `max` for successive reviews, including remediation re-reviews. The current Grok mock-green correction review finishes first; Opus is next. Use the current handoff and whole-goal plan for rotation and local launch receipts. Future "local Grok" gate references below mean the next designated reviewer, not a Grok-only restriction; historical receipts retain their real identity. Do not use fallback models, cloud execution, reviewer subagents, or artificial turn/time limits. Both reviewers retain the same A/B/C/D scope, 98/98 threshold, JSONL receipts, and complete primary MCP verdict readback.

Operator correction, 2026-10-07: "RED tests are not acceptable. BDPv4 requires mocking data to prove tests work to green before starting code." The sequence below corrects the existing process, not the product requirements. No expected-red production run is an acceptable prerequisite or phase exit. Mock data validates test contracts only and never counts as native VICE compatibility or parity evidence.

1. **A - requirement checkpoint:** map every named test to current FR/TR/TEST criteria, update MCP and canonical docs, retain readback, and obtain local Grok AGREE at 98/98 or higher before writing tests.
2. **B - valid-mock green:** write the AC-covering unit tests, prove them green against valid mocked data, retain exact commands and passing results, and obtain local Grok AGREE at 98/98 or higher. Do not start product implementation.
3. **C - discriminating-mock green:** cover failure, cancellation, ordering, and rollback with fakes/test doubles. Deliberately incorrect mock data must be caught by the assertions; negative tests assert the expected rejection so the entire mock-validation suite remains green with zero failed and zero skipped tests. Retain the cases and results and obtain local Grok AGREE at 98/98 or higher before product implementation. Do not require any real product assertion to remain red.
4. **D - product green:** only after B and C pass, implement the smallest product change. Run the full applicable suite for the current increment and all prior work, including the entire cumulative `Category=NativeViceSnapshot` suite through the current slice, with zero failed and zero skipped tests. Update MCP, TODO checkpoints, receipts, source anchors, and hashes, then obtain local Grok AGREE at 98/98 or higher before starting the next slice.

Slice 1 adds Nuke target `NativeSnapshotCompatibilityTest` with parameter `--native-snapshot-through-slice N`. Every later slice runs that target, which always includes all tests from Slice 1 through `N`; focused filters are diagnostic only and never replace the cumulative gate. No slice may omit earlier tests from its exit evidence.

### Gate 0: Corrected baseline, requirements, and plan review

- Add no product code.
- Prove the current managed VSF path, its exact transferred fields, its missing fields, and its production wiring gap with source anchors.
- Reconcile the three full-capability records with the recovered FR-VSFLOCKSTEP-001, TR-VSFLOCKSTEP-RESUME-001, and TEST-VSFLOCKSTEP-001 records. No legacy record is retired.

Historical reconciliation, 2026-11-28. The live readback on that date showed `FR-VSFLOCKSTEP-001` and `TEST-VSFLOCKSTEP-001` as pending and named the active fixture, observer resume, compatibility-runtime status, and pinned writer round-trip tests. The criteria retain the 24-module framing and EOF check, successful return and zero normalized last error, saved CPU registers, and the reSID, SID parity, round-trip and lockstep gates. The observer records the restored CPU clock, registers, load result, and effective drive metadata. The runtime independently checks the normalized last error on the same fixture. [Recovered FR](../requirements/functional/FR-Snapshot.md#fr-vsflockstep-001-resume-externally-staged-vice-snapshots-in-the-native-oracle) [Active TEST](../requirements/test/TEST-Requirements.md#test-vsflockstep-001-external-x64sc-vsf-full-resume-acceptance) [Current TR](../requirements/technical/TR-Native-Vice-Snapshot.md#tr-vsflockstep-resume-001-backward-compatible-snapshot-resume) [Observer records](../../tools/immutable-vice/snapshot-observer.c) [Runtime status](../../tools/immutable-vice/snapshot-runtime.c)

The public READY restore comparison passed 100,000 consecutive closing clocks and 200,000 ordered half-cycle bus records per PAL variant. The receiving CPU has a real pending `INC` dummy write before each load. After the load its first fetch comes from the saved MAINCPU PC. Pinned VICE serializes the instruction-boundary registers and last opcode in `mainc64cpu.c:887–931`, imports them in the snapshot trap, and starts a fresh `FETCH_OPCODE` in `6510dtvcore.c:1804`. Four failure-injection cases on both PAL variants proved that a failed transaction retains the original CPU phase, RAM, clocks, generation and remaining physical writes on either side of the dummy write. The per-clock assertion compares CPU registers, last opcode and pending interrupt bits, VIC-II raster, counters and sampled fetch state, both CIA interrupt and serial pipelines, all four CIA timer deadlines, processor-port readback, effective banking, and physical RAM beneath the port. Each run uses the same receiving power context as VICE because the file preserves that destination state. The MOS8565 gates are 109,163,947 through 109,263,946. The MOS6569 gates are 2,142,507 through 2,242,506. Separate cumulative cases exercise native SID and media continuation. [Source-bound assertion](../../tests/ViceSharp.TestHarness/C64NativeReadyStateGateTests.cs) [Native capture index](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-state-100k-r2/ready-state-gates.json) [CPU boundary and rollback TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-review-r1-ready-fields-deadlines-native-attempt-2/ViceSharp.TestHarness.native-batch.trx)

The expanded READY diagnostic compared 148 additional VIC-II fields on every one of the 100,000 closing clocks per PAL model and found zero differences. The fields cover the 80 video/color matrix entries, 48 sprite latches, and the frame, raster IRQ, $D011 delay, pending color, border, collision and light-pen state. The MOS8565 evidence joins four independent runs from the same pinned input and seed. All 48 overlapping rows agree across every column. [MOS6569 native capture](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-vic-latches-r1-c64/c64/result.json) [MOS6569 managed comparison](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-vic-latches-managed-r1-c64.json) [MOS8565 native join](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-vic-latches-r2-c64c-joined/result.json) [MOS8565 managed comparison](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-vic-latches-managed-r2-c64c.json)

The additional native `gbuf` column has a separate equivalence proof. Both PAL models use the same table in pinned `viciisc/vicii-chip-model.c:251–269`. On zero-based slots 15–54, VICE updates `gbuf` and `last_read_phi1` from the same graphics fetch. The previous slot's FetchC supplies the visibility flag. The native draw pipeline consumes the current byte only with delayed visibility and an open vertical border. ViceSharp uses the same fetched PHI1 byte under those conditions. The native captures measured 63,487 and 63,488 graphics fetches on MOS6569 and MOS8565, respectively. The held `gbuf` differed from the live PHI1 byte outside the graphics-fetch slots on 10,319 and 15,578 clocks. The separate source-bound draw lane exercises the actual saved graphics pipe stages at five non-default checkpoints per model. [Managed draw seam](../../src/ViceSharp.Chips/VicIi/Mos6569.cs) [MOS6569 latch receipt](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-vic-latches-gbuf-r1-c64.json) [MOS8565 latch receipt](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-vic-latches-gbuf-r2-c64c.json) [Draw pipeline TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/c64-vsf-through-slice3-current-r7/native-snapshot/slice3-c64-continuation/ViceSharp.TestHarness.native-snapshot-vic-draw.trx)

The 2026-11-28 LAB-OMARCHY readback retains the criterion texts, statuses and mapping rows observed on that date. All six records were pending with zero satisfied criteria. Both functional requirements linked to the two VSF technical requirements and the two snapshot test requirements. `FR-SNP-005` also linked to `TR-VIC-SNAPRESUME-001`. [November 28 six-record readback](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-vsf-gate-zero-requirements-r5.json) [November 28 runtime clause readback](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-snapshot-runtime-contract-r1.json)

Validation:

```pwsh
.\tools\check_requirement_traceability.ps1
git diff --check
```

Exit:

- Current authoritative MCP readback resolves the six requirements, their exact criterion texts and both FR mapping sets.
- Retain a current GitHub wiki generation receipt from `workflow.requirements.generateDocument` with `format: wiki` and `docType: all`. Compare the generated entries against the authoritative readback.
- The [October 3 recovery receipt](../receipts/requirements-recovery/20261003T101735-0500-vsf-mcp-readback.json) records the earlier six records, four-link FR mappings and original generation timestamp.
- The October 3 local evidence pins the supplied fixture and records the then-current Windows selector, toolchain, and PE closure. Current independent review uses the pinned observer and linked-runtime evidence from the host under review. The current Windows publish and installed capability remain packaging work.
- The designated independent hostile plan review returns AGREE at 98/98 or higher.
- The operator explicitly approves the lockstep scope. Recorded on 2026-11-26 as D5 approval for Gate 0 and Slices 1 to 5.

### Slice 1: Make VSF prerequisites, immutable builds, and legacy resume non-skippable

Amendments under [PLAN-NATIVERESTORE-001 step D1](PLAN-NATIVERESTORE-001.md):

- R2 A and R8 use the pinned x64sc and xvic observer binaries from `native/build-vice-observer.ps1`. Native resume uses `x64sc-observer -autostart <fixture>.vsf` with the R10 launch precondition. Native snapshot writing uses the repository's `tools/immutable-vice/snapshot-checkpoint.c` and `VICESHARP_SNAPSHOT_AT=<trigger>:<path>` with one trap through the pinned public API.
- R12 records the original 100,000-cycle trigger and `BLOCKER-R12-XVIC-CHECKPOINT`. R17 moves both xvic fixture triggers to 100,002. The 2026-11-23 amendment supplies the VIA1 comparison rule in the fixture generation section above.
- R15 sets the `TR-VSFLOCKSTEP-RESUME-001` AC1 real-resume inputs to external v1.2 and v1.4. The synthetic compatibility cases cover v1.2, v1.3, and v1.4. The test categories remain `VsfSlice1Contract` and `VsfSlice1Real`.

Tests first:

- `NativeViceSnapshotPrerequisiteTests.C64AndVic20Libraries_AreBuiltFromPinnedViceCommit`
- `NativeViceSnapshotPrerequisiteTests.RequiredFixtures_ArePresentAndHashPinned`
- `ViceSnapshotStateTransferManifestTests.Manifest_CoversEveryDeterministicModule`
- `NativeViceSnapshotPrerequisiteTests.Msys2Toolchain_HasEveryRequiredCommand`
- `NativeViceSnapshotFixtureGeneratorTests.Regeneration_IsByteDeterministic`
- `NativeViceSnapshotLegacyMainCpuCompatibilityTests.V12_InsertsV13AndV14FieldsBeforeBaLowFlags`
- `NativeViceSnapshotLegacyMainCpuCompatibilityTests.V13_InsertsOnlyV14JammedBeforeBaLowFlags`
- `NativeViceSnapshotLegacyMainCpuCompatibilityTests.V14_PassesThroughByteForByte`
- `NativeViceSnapshotLegacyMainCpuCompatibilityTests.MalformedOrUnsupportedLayout_FailsClosed`
- `ImmutableViceBuildTests.BuildInputsOutputsAndGeneratedFiles_StayOutsideNativeVice`
- `ImmutableViceBuildTests.PinnedSourceTree_IsIdenticalBeforeAndAfterBuild`
- Update existing VSF acceptance tests so missing native libraries or fixtures fail instead of skip.

Planning gap to verify: xvic fixture coverage and the state-transfer manifest are absent, existing tests can skip, the build scripts still patch or generate into `native/vice`, and no external adapter preserves v1.2/v1.3 `MAINCPU` resume against the unmodified v1.4 reader. This is not a requirement to run or retain failing tests.

Mock gate: a fake prerequisite provider supplies a valid baseline, then independently omits or corrupts the library, MSYS2 tool, fixture, commit, ROM hash, media hash, manifest field, output hash, clean source materialization, or legacy normalization capability. Tests assert acceptance of valid data and rejection of each defect. Synthetic v1.2, v1.3, v1.4, malformed, duplicate-module, and overflow cases pin the adapter contract. All mock tests pass before implementation; real xvic fixture and immutable-build evidence is required at the implementation exit, not fabricated by these mocks.

Smallest change: add mandatory fixture provisioning, hashes, the state-transfer manifest, clean out-of-tree native materialization/build, and the external legacy `MAINCPU` compatibility adapter. Do not change code under `native/vice`; do not apply `native/patches/vice-shim-runtime.patch`; do not broaden the adapter beyond the versioned fields required by `TR-VSFLOCKSTEP-RESUME-001`.

Validation:

```pwsh
pwsh -NoProfile -NonInteractive -File .\native\build-vice-observer.ps1 -Machine both
.\build.ps1 GenerateNativeSnapshotFixtures --configuration Release
.\build.ps1 NativeSnapshotCompatibilityTest --configuration Release --native-snapshot-through-slice 1
```

The patched shim builders were retired under PLAN-NATIVERESTORE-001 R2 A and R3 A. Use the observer builder for fixture and oracle evidence, then the pinned snapshot runtime link when the product bridge requires in-process state transfer.

### Slice 2: Move existing C64 VSF staging into production

The envelope preflight now validates the pinned C64SC and VIC20 headers
and inclusive module bounds before a native call. The focused r2
receipt passed eight tests, including unchanged fixture SHA-256 hashes
for the original C64 READY snapshot and both VIC-20 snapshots. This
receipt uses a limited rule set for the fixture checks and does not yet
exercise the production session restore. See
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/vsf-envelope-preflight-bound-r2/ViceSharp.TestHarness.trx`.

The existing C64 staging helper copied physical RAM before writing the
6510 port registers. On the C64 those writes can also store the VIC-II
PHI1 value in the physical bytes under the registers. Pinned
`c64memsnapshot.c:216-224` records the written latches and raw RAM
separately. `TR-LOCKSTEP-VSF-001` now pins that boundary at the READY
checkpoint. The production Core staging step reads the native fields
before resetting the managed board, applies the saved port latches,
and preserves the underlying bytes. The test-harness helper delegates
to this step. The bound r2 run passed 19 focused tests, including
the shared staging implementation against a scripted native instance
and a rejected incomplete VIC-II export that preserved the live
managed board. See
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/c64-vsf-existing-stage-bound-r2/ViceSharp.TestHarness.trx`.

The managed native factory now calls the locked try-create entry point
for the selected machine. Its virtual-clock tests prove 25 ms retries
through the ten-second deadline, cancellation before the next native
attempt, release of an instance returned concurrently with cancellation,
and simultaneous independent C64 and VIC-20 leases. The focused
`vsf-native-lease-bound-r1` receipt passed 16 tests. Both managed imports
expect `vice_machine_try_create_model`. Both pinned Linux libraries
provide that export. The native runtime integration receipt
`native-snapshot-runtime-real-r3/ViceSharp.NativeClockProbe.Tests.trx`
records one passing test with redirected stdout, simultaneous C64SC
and VIC-20 leases, rejection of a duplicate lease for each model,
and real VICE snapshot reads and writes. The C64SC readout matches the
independent READY receipt for VIC-II fetch state and display buffers,
CIA timer pipelines, and physical color RAM. It exports the saved SID
bus byte `$99` and 663,552-cycle lifetime, then confirms the live
write-only read of `$D402` still returns `$99`. The preceding
`native-snapshot-devices-mock-r4/ViceSharp.NativeClockProbe.Tests.trx`
records three passing mock cases with no failures or skips. The
production snapshot service still needs the complete state-transfer
transaction.

The managed READY test starts from the supplied v1.2 fixture. The host
reader checks its envelope, normalizes a private copy, sets the saved
VIC-II model and drive prerequisites, and loads it with the pinned
library through `ViceNativeFactory`. It releases the native lease before
applying the immutable state to a clocked C64C. The test matches both
file hashes, captures the saved matrix cursor 40 before stepping, and
compares 200,000 half-cycle records from the first resumed gate,
109,163,947. The registered-session test captures its context before
the native read and commits generation 1 before comparing the trace.
See `native-snapshot-runtime-managed-transaction-r1/ViceSharp.TestHarness.native-snapshot.trx`.
This first receipt exercises the host reader and registered-session
apply on the READY fixture. Public dispatch follows below. Full manifest
coverage and complete media and audio state transfer remain open.

The normal `ISnapshotService.RestoreSnapshotAsync` path on the registered
source-clock C64C board now accepts `vice.native.vsf` through that reader
and transaction. The public response reports the saved clock
109,163,946 and the test compares all 200,000 subsequent half-cycle
records. A truncated request and an unavailable native runtime both
preserve the live board and generation. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-public-ready-restore` and
`c64-public-ready-bound-r1/ViceSharp.TestHarness.native-snapshot-public-ready.trx`.
The same service and comparator matched the MOS6569 PAL C64 for 100,000
clocks from its independent no-media READY fixture at MAINCPU clock
2,142,506. The pinned trace begins with the opcode fetch at `$E5CF` and
compares 200,000 typed half-cycle records. The native fixture and raw
trace hashes are in `native-c64-mos6569-ready-r1/receipt.json` and
`native-c64-mos6569-ready-trace-r9/receipt.json`. The two real results
are under `c64-both-pal-public-ready-r1/`. Supply
`VICESHARP_C64_MOS6569_READY_VSF` and `VICESHARP_C64_MOS6569_READY_TRACE`
to include the additional fixture in the cumulative Slice 2 command.
The Linux cumulative run reported 72 passed, zero failed and zero
skipped. See `c64-vsf-through-slice2-r4.log`.
The Phase E default engine cutover and complete mounted-media transfer
are still required.

The registered-session transaction checks the original generation,
profile, video standard, media projection, and registry entry before
managed apply. The focused fixture tests capture rollback under the
session and input locks, exercise cancellation on either side of the
apply boundary, and verify that a failed rollback stops the session and
refuses resume. Closing now unregisters the old session before finalizing
recordings. The close regression verifies that a pending restore cannot
touch the old board and that a replacement with the same ID survives.
See `native-snapshot-transaction-bound-r3/ViceSharp.TestHarness.trx`
and `TR-LOCKSTEP-VSF-001/ac-native-restore-after-session-close`.

The existing replay image covers C64 chip execution state. An ordinary
C64 reset clears virtual drive motor timing and powers up the attached
REU. The JAM reset callback also clears the virtual IEC trap channels.
The registered restore rollback now preserves both virtual drives,
including their original mounted image bytes and bus pulls, and resumes
open trap streams at their saved positions. See
`native-snapshot-iec-rollback-mock-r1/ViceSharp.TestHarness.trx`,
`native-snapshot-iec-rollback-bound-r1/ViceSharp.TestHarness.trx`, and
`TR-LOCKSTEP-VSF-001/ac-c64-virtual-drive-rollback` and
`TR-LOCKSTEP-VSF-001/ac-c64-iec-channel-rollback`.
The native and managed READY runtime cases passed again after this
change. The managed run matched all 200,000 half-cycle records from
clock 109,163,947 after registering the restore at generation 1. See
`native-snapshot-runtime-managed-iec-r1/ViceSharp.TestHarness.native-snapshot.trx`.
The registered C64 rollback also preserves the configured 1764's DRAM,
registers and reload latches, DMA phase and data, and the board's pending
VIC-II post-phase check. The runtime snapshot already restores the
staged IRQ sources and edge timestamps. A failed apply after reset and
detachment resumes a two-byte SWAP with exactly one DMA store per host
address. The terminal-write test preserves the blocked-write count,
VIC wait and extra terminal grant. See `TR-LOCKSTEP-VSF-001/ac-c64-reu-rollback`,
`TR-LOCKSTEP-VSF-001/ac-c64-reu-grant-rollback`,
`native-snapshot-reu-rollback-mock-r1/ViceSharp.TestHarness.trx` and
`native-snapshot-reu-rollback-bound-r1/ViceSharp.TestHarness.trx`.
Pinned `reu.c` writes the saved VICE REU1764 module from the RAM size,
16-byte register block and DRAM. The Linux native runtime now exports the
live 1764 registers, 256 KiB DRAM, floating-bus latch and REC IRQ into an
immutable managed continuation after stock VICE decodes the module.
The active IRQ fixture stores status `$D0`. The pinned loader restores
the IRQ source and leaves readable status at `$10`. Both active fixtures
preserve every DRAM byte and return equal exports without advancing VICE.
Loading READY after either lease returns no REU state. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-reu-boundary`,
`native-reu-stock-r1/receipt.json`,
`native-reu-stock-irq-r1/receipt.json`, and
`native-snapshot-runtime-managed-native-reu-r3/ViceSharp.TestHarness.native-snapshot.trx`.
The registered C64 restore now installs that expansion state on a board
with 1764 wiring. Both fixtures run a two-byte FETCH through the ordinary
C64 clock and preserve the REC status, IRQ source and timing independently.
Restoring READY on the same board detaches the REC and clears its pending
DMA and IRQ. Tests reject incomplete REU state and missing target wiring
before board mutation. See `TR-LOCKSTEP-VSF-001/ac-c64-native-reu-apply`,
`TR-LOCKSTEP-VSF-001/ac-c64-native-reu-preflight`, and
`native-snapshot-runtime-managed-native-reu-apply-r2/ViceSharp.TestHarness.native-snapshot.trx`.
The normal registered snapshot service now accepts the sole 256 KiB
1764 on a C64 with matching wiring. Pinned `c64/cart/c64carthooks.c`
at lines 3289-3365, 3917-3999 and 4494-4497 supplies the cartridge count,
selector and restore dispatch. Pinned `c64/cart/reu.c:1563-1574,1624-1671`
supplies the capacity and REC restore. Both retained REU fixtures use
the public route to verify the saved CPU clock, subsequent DMA and
physical REC IRQ. Unconfigured boards, other cartridge IDs, a missing
REC module and an invalid capacity word preserve the live session. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-public-reu-restore` and
`c64-public-reu-bound-r3/ViceSharp.TestHarness.native-snapshot-reu.trx`.
Automatic 1764 composition for a snapshot loaded on a board without that
wiring remains open.

For an active embedded C64 TAP, pinned VICE reattaches the bytes and retains
PLAY, the motor, the TAP cursor and the pending alarm at the original CPU
clock. Image attachment clears the saved write clock and gap bookkeeping.
The native C64 reader exports those live values and all TAP bytes without
moving the cursor or advancing CPU time. Export after a fresh READY load
contains no tape state. See `TR-LOCKSTEP-VSF-001/ac-c64-native-tape-boundary`,
`native-cassette-stock-r2/{receipt.json,reloaded-tape.vsf}`, and
`native-snapshot-runtime-managed-native-tape-r2/ViceSharp.TestHarness.native-snapshot.trx`.
The registered C64 restores the embedded TAP in PLAY. A CPU read of
`$DC0D` acknowledges the previously saved FLAG. Mapped ICR reads return
`$00` at clock 32,401 and `$10` at 32,404, matching the pinned monitor
with side effects enabled. The TAP cursor advances from 1 to 2 at the
alarm and schedules the next deadline at 32,660. A subsequent READY
restore removes the mounted tape and its pending pulse. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-tape-play-apply`,
`native-cassette-stock-r2/cia1-icr-read.log`, and
`native-snapshot-runtime-managed-native-tape-play-isolated-r4/ViceSharp.TestHarness.native-snapshot-tape-play.trx`.

The normal snapshot and media services now report the restored TAP under
the session's Tape slot and eject it through the normal detach call.
Pinned VICE `tape/tape-snapshot.c:155-183,272-288` attaches the embedded
bytes, clears the old tape when the TAPE module is absent, and loads the
saved read-only byte. The host projection uses those same bytes and
changes only on successful apply. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-tape-session-projection` and
`c64-public-tape-projection-bound-r2/ViceSharp.TestHarness.native-snapshot-tape-projection.trx`.
The real test uses the untouched VICE file and an in-memory copy with
only the saved read-only byte changed. The 45 focused media, snapshot,
and transaction cases also passed. See
`c64-public-tape-projection-regressions-r1/ViceSharp.TestHarness.trx`.

At the VICE load boundary the `$0001` cassette SENSE input is high
even when the saved mode is PLAY. Explicit STOP then PLAY drives it low
again, and configuring bit 4 as output makes it follow the guest latch.
The live C64 and its rollback retain the native level. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-tape-sense`,
`native-cassette-stock-r2/stock-after-play-sense.vsf`, and
`native-snapshot-runtime-managed-native-tape-play-isolated-r4/ViceSharp.TestHarness.native-snapshot-tape-sense.trx`.

An embedded TAP v0 file with `DatasetteZeroGapDelay=2700` resumes at
32,211. Its restored alarm at 32,404 consumes the single zero byte,
then 35,104 consumes the next independent byte and schedules 35,360.
The registered C64 matches VICE at both alarms. The same run preserves
tape replay after a replacement, rewind, seek, or disconnect. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-tape-zero-gap`,
`FR-SNP-003/ac-replay-tape-replacement-gap`,
`FR-SNP-003/ac-replay-tape-transport-gap`, and
`native-tape-bound-regressions-r5/{ViceSharp.TestHarness.trx,ViceSharp.TestHarness.native-snapshot-tape-v0.trx}`.

A stock TAP v1 checkpoint with a 120,000-cycle interval verifies the
managed long-gap scheduler. Its first alarm sets FLAG and schedules the
intermediate deadline at 132,404. The intermediate wake-up keeps the
cursor at 5 and leaves FLAG clear. The end at 152,404 sets FLAG, advances
to cursor 6 and schedules 152,660. The same bound test injects a failed
apply on the standalone C64 and observes the original host clock,
scheduler and alarm being restored. The second run matches the first.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-tape-long-gap`,
`TR-LOCKSTEP-VSF-001/ac-c64-standalone-clock-rollback`,
`native-cassette-v1-long-gap/{receipt.json,long-gap.log,stock-long-gap-intermediate.vsf,stock-after-long-gap.vsf}`
and `native-tape-bound-regressions-r7/ViceSharp.TestHarness.native-snapshot-tape-long-gap.trx`.

The native C64 restore preserves the CIA serial-output shift and timing
state on the MOS6569 and MOS8565 PAL profiles. Pinned VICE serializes the
shifter, remaining half-edges, CNT output level, delayed transitions,
pending SDR callback, and validity of the queued SDR byte in
`vice/src/core/ciacore.c`, lines 2279, 2330–2346 and 2514–2549.
The cases restore at clocks 203, 455 and 215, respectively. They compare
the active byte, the callback due at 456, and a second byte queued behind
the first. The queued-byte case observes its second transfer at 515 and
completion at 905. CIA2 is checked independently for unchanged serial
state. See `TR-LOCKSTEP-VSF-001/ac-c64-native-cia-serial`, the stock
`native-cia-serial-edge-r2` and `native-cia-serial-mos6569-buffered-r2`
fixtures, and the six bound cases in
`native-cia-serial-and-tape-bound-r2/ViceSharp.TestHarness.native-snapshot-cia-serial.trx`.

The CIA interrupt checkpoint at MAINCPU 209 preserves CIA1 IRQ assertion
and latch `$81`. At 213, the native reader restores the acknowledgement
pipeline while the physical IRQ is released on both PAL models.
In pinned VICE, `ciacore.c:2344–2346` writes ACK and NEW through the
double writer defined in `snapshot.h:106`. The reader at
`ciacore.c:2542–2551` consumes bytes, so the C64C's saved ACK value 129.0
loads as zero. The guest read at 216 therefore returns `$00` on the
MOS6569 C64 and `$81` on the MOS8565 C64C. The managed restore consumes
the loaded VICE state. See `TR-LOCKSTEP-VSF-001/ac-c64-native-cia-interrupt-pipeline`,
`native-cia-ack-{6569,8565}-r1/receipt.json`, and
`native-cia-irq-and-device-bound-r1/ViceSharp.TestHarness.native-snapshot-cia-irq.trx`.

At MAINCPU 295, both PAL models retain an asserted CIA2 source and a
pending CPU NMI. The MOS8565 edge is stamped 295 and the MOS6569 edge
is stamped 296. On both models the managed CPU reads the high vector byte
from `$FFFB` by 305, reaches `$0900` at the monitor boundary, and
increments `$C000` once before returning to `$0828`. A save at 404
retains the asserted CIA2 but its NMI is already serviced. The restored CPU
does not create a new edge and `$C000` stays at `$01` through 464.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-cia2-nmi-ownership`,
`native-cia2-{pending-nmi-resume,mos6569-nmi-resume}-r1/receipt.json`,
and `native-cia2-nmi-bound-r3/ViceSharp.TestHarness.native-snapshot-cia2-nmi.trx`.

The CIA time-of-day transfer preserves the live time, alarm, read latch,
stop flag, divider, and pending power alarm for each CIA. In the PAL
fixtures, the next three guest reads return `$34`, `$05`, and `$39`.
The first power callback is due at 19,710. The fifth or sixth callback
advances the tenths from `$05` to `$06`, according to CRA bit 7.
CIA2 remains stopped while its power source continues. The stock CIA 2.5
writer preserves the TOD deadline and divider. The loaded host supplies
the power phase and shared PCG state. See `ciacore.c:1852–2002,2259–2315,2401–2464`,
`FR-CIA-002`, `TEST-CIA-001/ac-tod-pinned-register-and-power-contract`,
`TR-LOCKSTEP-VSF-001/ac-c64-native-cia-tod`, and
`native-cia-tod-bound-r2/ViceSharp.TestHarness.native-snapshot-cia-tod.trx`.
The seeded C64C case uses the PCG state observed from stock VICE and
matches nine clocked observations through 137,939, including the
separate CIA deadlines at 78,822 and 78,823 and the shared deadline at
98,527. See `native-cia-tod-callback-order-r3/receipt.json`.

The registered C64 rollback captures the coordinated 1541's mounted disk,
head position, cached GCR track, byte-ready phase, both VIA register and
timer files, and shared drive IRQ ownership. The rollback keeps the
cached GCR bytes when the backing sector changed since encoding. The
drive resumes the original byte-ready and VIA2 Timer 1 deadlines without
replaying VIA writes. See `TR-LOCKSTEP-VSF-001/ac-c1541-media-rotation-rollback`
and `TR-LOCKSTEP-VSF-001/ac-c1541-via-timer-rollback`.
The mock and bound receipts are
`native-snapshot-c1541-rollback-mock-r1/ViceSharp.TestHarness.trx`
and `native-snapshot-c1541-rollback-bound-r2/ViceSharp.TestHarness.trx`.
The bound run uses the pinned ROM data root for the existing auto-bind cases.
The coordinated rollback also restores all 2 KiB of drive RAM, the
independent host and drive clock positions, the coordinator counter, and
the saved IRQ state. CIA2 reads during capture no longer catch up a drive
that is behind the host. Restoring per-endpoint IEC pulls and the drive's
ATNA latch emits no serial edges. The next real ATN transition leaves
DATA owned by the remaining puller. See
`TR-LOCKSTEP-VSF-001/ac-c1541-ram-coordinator-rollback`,
`TR-LOCKSTEP-VSF-001/ac-c1541-iec-ownership-rollback`,
`native-snapshot-c1541-coordinator-rollback-mock-r1/ViceSharp.TestHarness.trx`
and `native-snapshot-c1541-coordinator-rollback-bound-r1/ViceSharp.TestHarness.trx`.
The drive rollback reuses the 6502 execution image and preserves the drive
bus data without invoking a setter that restarts the instruction. On a
1541 running absolute INC, the registered failure test resumes the two
remaining writes after the operand read and only the final write after
the dummy write. Pinned `drivecpu.c:142,440`, `drivemem.c:144,242` and
`6510core.c:721,1175,3408` supply the RMW contract. See
`TR-LOCKSTEP-VSF-001/ac-c1541-processor-bus-rollback`,
`native-snapshot-c1541-processor-rollback-mock-r1/ViceSharp.TestHarness.trx`
and `native-snapshot-c1541-processor-rollback-bound-r3/ViceSharp.TestHarness.trx`.
Native cartridge and true-drive state transfer and the public restore
dispatch still need implementation and validation.

Registered C64 restore now transfers the primary reSID writable registers
and saved digital state for all three voices. The two stock fixtures run
with VICE's WAV device and default reSID resampling. The dummy device
leaves the mixer at zero output channels in this pinned build, so it
cannot produce active voice evidence. From clock 1003 to 1019, the
restored voice 3 accumulator and noise register advance to `$3F577B`
and `$003E00`. The guest reads `$71/$00` on MOS6581 and `$70/$00` on
MOS8580. See `TR-LOCKSTEP-VSF-001/ac-c64-native-resid-voice-state`,
`sid-voice-snapshot-mock-r1/ViceSharp.TestHarness.trx` and
`native-sid-voice-bound-r2/ViceSharp.TestHarness.native-snapshot-sid.trx`.

The native lease now exports an active 1541's CPU, physical RAM and
independent clock state. Pinned `drive_enable()` reanchors a saved
stop clock of 3211 to the restored drive clock of 3212. The host clock
stays at 3170 with a 16.16 remainder of 23692. The Linux integration
test observes the active unit twice, verifies an empty result on a
disabled-drive snapshot, and restores the active fixture through a
fresh lease in the same process. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-cpu-export` and
`native-device-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-cpu.trx`.
The coordinated board still needs to apply the drive clock and device state.

The active VIA2 reference loads at host clock 3360 and drive clock 3407.
Pinned VICE restores the Timer 1 latch to 576, schedules zero at 3806,
and reloads at 3808. The observed callback runs at drive clock 3806.
VICE continues exposing the counter cycle after the one-shot alarm.
The shared VIA now preserves this behavior under
`FR-VIA-001/ac-t1-one-shot-keeps-counting`. The rollover and replay
cases cover latches 0, 3 and 65535. See
`native-1541-via2-deadline-debug-r1/receipt.json` and
`via-one-shot-rollover-bound-r1/ViceSharp.TestHarness.trx`.

The paused export now carries both VIA contexts with the active 1541.
The armed fixture and a disabled-drive control passed repeated reads in
one process. A separate stock probe shows the next catch-up at host 5391
advances the drive from 3407 to 5468. It changes the 16.16 remainder from
13474 to 39805 with scale 66517. The ordinary absolute-rate calculation
would project the same host clock to 5471. The shared coordinator now
has a restored schedule that runs whole drive instructions at explicit
synchronization points, retains the stop and remainder independently
from instruction overshoot, and survives clock-only save and rollback.
A native-bound Linux test matched 5468 and 39805 using the paused drive
CPU and RAM, including an instruction that ends beyond an earlier stop.
The registered snapshot path still needs to apply the active drive's
full state and wire the native board synchronization points. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-clock-schedule`,
`native-1541-clock-schedule-debug-r3/receipt.json` and
`native-device-bound-r3/ViceSharp.TestHarness.native-snapshot-1541-clock.trx`.

The C64 true-drive rig routes normal-border VIC-II VSYNC to installed
restored schedules. Pinned x64sc refreshes the drive on display line 0
for PAL and PAL-N, line 12 for current NTSC and line 13 for old NTSC.
The Linux binding observed the first two exact host clocks on all four
families using the real VIC-II and 1541 with an idle host fixture.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-vsync`,
`native-1541-board-events-r1/receipt.json` and
`drive-vsync-bound-r2/ViceSharp.TestHarness.trx`.
The staged MOS6510 and CIA2 binding matched the pinned IEC callback
clocks for both guest programs. Reads synchronize at the current clock
before sampling the bus. A changed effective port synchronizes at the
next clock before changing the wires. DEC preserves its effective pins
and adds no write callback. ASL changes its effective pins at clock
3397, requests drive catch-up at 3398 and pulls CLK low. The final DDRA
write requests catch-up because a non-IEC effective pin changes.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-cia2-iec`,
`native-1541-iec-port-r1/receipt.json`,
`native-1541-iec-port-r2/receipt.json` and
`drive-iec-bound-r2/ViceSharp.TestHarness.trx`.
Applying the full active drive and its media in the registered snapshot
transaction remains open.
An unmasked, no-media stock fixture now supplies the interrupt endpoint
for that work. It loads with host and drive clocks 3360 and 3407,
drive PC `$030F`, SP `$00` and status `$20`. The first restored VIA2 Timer 1
alarm fires at drive clock 3806 during the catch-up to host clock 5391.
By drive clock 5468 the stock drive is at PC `$FE81`, SP `$FB`, and
the original IRQ frame bytes are `$03 $0F $20`. See
`native-1541-armed-unmasked-r1/receipt.json` and
`native-1541-armed-unmasked-debug-r2/receipt.json`.

The registered C64C transaction binding can now install the 1541 CPU
portion of that fixture. It preserves the full 2 KiB RAM and last bus
byte `$03`. The first catch-up to host clock 3363 reaches drive clock
3410. At host 3367 two complete JMP instructions carry the drive to 3416,
two cycles past the stop at 3414. The binding rejected a missing or
mismatched unit, an invalid clock and truncated RAM before mutation.
Applying the two VIA contexts, CPU interrupt admission, IEC ownership
and mounted media as one registered update is still pending. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-cpu-install`,
`native-1541-first-resume-r1/receipt.json` and
`native-device-bound-r5/ViceSharp.TestHarness.native-snapshot-1541-cpu-install.trx`.

The registered C64C binding also installs the saved VIA pair for the
timer-and-port checkpoint with inactive shift and Timer 2 alarm stages.
At clock 3407, VIA1 and VIA2 Timer 1 read 62134 and 399 respectively, and
both Timer 2 counters read 62135 and keep counting. VIA2 reaches zero at
source clock 3806, asserts IRQ at closing clock 3807, and reads `$FFFF`
before reloading to 576 at 3808. A later Timer 1 high write establishes
another deadline. The same test restores both old chip checkpoints
without replaying port callbacks or creating an IRQ edge. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-via-install` and
`native-device-bound-r6/ViceSharp.TestHarness.native-snapshot-1541-via-install.trx`.
The independent stock IRQ watch records writes `$0100=$03` and `$01FF=$0F`
at drive clock 3811 and `$01FE=$20` at 3813.
The partial registered restore matches those writes and the status byte
driven on the bus after 3813. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-entry`, TEST-SNP-002,
`native-1541-unmasked-irq-push-r1/receipt.json` and
`drive-irq-entry-bound-r2/ViceSharp.TestHarness.native-snapshot-1541-irq-entry.trx`.
Stock reads both vector bytes at drive clock 3814 and fetches the first
handler opcode at `$FE67` at 3816. The registered test matches these
mapped ROM reads and the unmodified ROM device's data latch. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-irq-vector`,
`native-1541-unmasked-irq-mapped-handler-r1/receipt.json` and
`drive-irq-vector-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-irq-vector.trx`.
The separate pending-IRQ fixture saves host clock 5391, drive clock
5468 and VIA2's original IRQ assertion clock 3807. Stock reload keeps
that stamp and starts IRQ entry immediately, with both return-address
pushes at drive clock 5470. The partial registered restore matches the
saved source and admission before the first instruction fetch. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-pending-irq`,
`native-1541-pending-irq-resume-r1/receipt.json` and
`drive-saved-irq-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-pending-irq.trx`.
The same stock fixture restores CIA2 owning CLK and unit 8 owning DATA,
with ATN high and VIA1 output `$E7`. The registered bridge matches the
saved clock, VIA and IEC state without running either CPU or emitting
line-change events. The drive mechanism and media remain open.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-iec-restore`,
`native-pending-1541-iec-undump-r2/receipt.json` and
`drive-iec-restore-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-iec-restore.trx`.

The pinned no-media fixture also exposes the installed head, motor, LED,
byte-ready level and edge, GCR latch, saved rotation anchors and media
flags before either clock advances. The new export matches six observations
across active, disabled and active leases. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-mechanism-export`,
`native-pending-1541-mechanism-undump-r1/receipt.json` and
`drive-mechanism-export-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-mechanism.trx`.

The registered bridge now reinstates the no-media head position, motor,
LED and byte-ready state. The first mapped VIA2 reads from separate
restores return `$11` at `$1C01` and `$FF` at `$1C00`. Both match
VICE's byte-ready acknowledgement at unchanged host and drive clocks.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-mechanism-install`,
`native-1541-mechanism-port-reads-r1/receipt.json` and
`drive-mechanism-install-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-mechanism-install.trx`.
Loaded media and rotational continuation remain open.

The native export now distinguishes the saved rotation anchors from the
installed live state. A fresh pending-IRQ load uses simple rotation.
After the early, disabled and pending loads in one native process, VICE
keeps complex rotation and the `$222`/`$55` shifters at the same live
clock and accumulator. Both history branches match the stock receipts.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-live-rotation-export`
and `drive-live-rotation-bound-r2`.

The restored mechanism also reproduces the stock VIA2 control write at
drive source clock 5530. The test supplies the observed mapped write.
It checks the 62 elapsed clocks in the old write mode, the GCR shifters,
and the later change to byte-ready and read mode. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-first-pcr-rotation` and
`drive-first-pcr-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-first-pcr.trx`.
The next complex read boundary is captured in
`native-1541-first-mechanism-flux-r1/receipt.json`.

The mapped Port B read at drive clock 5617 now reproduces the complex
reference phase and returns `$FF`. It clears byte-ready level and keeps
the edge. The comparison includes the 14-reference-cycle I/O lead and
the wrapped no-flux counter. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-first-port-b-rotation` and
`drive-first-port-b-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-first-port-b.trx`.
The two tests supply the stock bus accesses to the restored mechanism.
The firmware integration below also exercises these accesses through the
registered drive CPU and scheduler.
Pinned VICE executes the taken `BEQ` at drive clock 5494, reads the mapped
fall-through `$FE73` at 5496 and starts its target at 5497. The independent
`native-1541-first-taken-branch-r2/receipt.json` shows the latch changing from
`$03` to `$20`. The managed observation in `drive-guest-via2-observe-r2`
omits the dummy read and starts the target one clock early.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-taken-branch-resume`.
The corrected 1541 branch matches this observation. See
`drive-taken-branch-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-taken-branch.trx`.
The firmware still writes PCR at 5528 instead of 5530 and reads Port B at
5616 instead of 5617. It groups both ROM operand reads on one clock for
each instruction. Pinned VICE's mapped sequence and loaded flags are in
`native-1541-absolute-via2-r3/receipt.json`. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-absolute-pcr-store` and
`ac-c64-native-c1541-absolute-port-b-read`.
The corrected firmware run now reproduces the mapped write at 5530 and
read at 5617 with the already pinned rotation and byte-ready state.
A bounded run stops at clock 5530 with the store complete and the
successor still unfetched. The continuous run reaches the Port B
successor at 5618 with A=`$FF`, N set and Z clear. Retained results
are `drive-absolute-via2-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-absolute-via2.trx`
and `drive-absolute-via2-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-guest-via2.trx`.
Later drive execution and attached media still need their own evidence.
Pinned VICE next consumes the pending byte-ready edge on the firmware's
second PCR write at drive clock 5667. It rotates through the old ready
gate, lowers CA2 and sets the CPU overflow flag. The source and full
phase values are retained in `native-1541-second-pcr-r1/receipt.json`.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-ca2-consumes-byte-ready-edge`.
The bound case matches all captured fields through that write. The scoped
native run passed 21 tests with no failures or skips. See
`drive-second-pcr-observe-r1/ViceSharp.TestHarness.native-snapshot-1541-second-pcr.trx`.
The public restore now checks the saved drive topology before opening
the native runtime. Pinned `drive/drivecpu.c:94` and
`drive/drivecpu65c02.c:83` name the saved unit CPU modules
`DRIVECPU0` through `DRIVECPU3`. The initial public test rejected the
standalone session after native staging, which left the next load on
VICE's sequential rotation path. On the corrected run the standalone
request opened zero leases and preserved RAM, clock and generation.
The matching source-clock C64C restored host 5,391 and drive 5,468 and
matched the pinned branch, PCR write and Port B read. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-topology` and
`c64-public-1541-bound-r2/ViceSharp.TestHarness.native-snapshot-1541-public.trx`.
For the planned 1541 D64 restore, pinned `drive/driveimage.c:193-223`
loads the sector image as GCR. The save branch in
`drive/drive-snapshot.c:264-279` writes `GCRIMAGE0`. Its reader at
`858-938` restores the raw half-tracks, sets complex GCR mode and leaves
the file-backed image pointer null. The media fixture must prove those
native-loaded tracks and the restored head position directly.
The read-only direct mount of the existing `frostpoint.d64` retained the
input SHA-256 and exposed 84 populated half-track buffers, including
zero-filled interstitial tracks. Head half-track 36 used 7,142 bytes
and direct attachment used simple GCR mode. See
`native-1541-d64-direct-attach-r2/receipt.json`. The VSF load path is
expected to set complex mode as shown in the pinned reader.
The paused native export now copies all 168 slots in the order used by
the pinned `GCRIMAGE` writer. The independent stock debugger receipt
hashes every half-track's index, length and bytes on the read-only
direct D64 attachment. Both reads through the linked native and managed
export matched all 84 populated slots and 591,508 bytes, including
their full fingerprint. The host and drive clocks, head, rotation and
source image remained intact. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-tracks`,
`native-1541-gcr-track-hashes-r1/receipt.json` and
`c64-native-gcr-bound-r1/ViceSharp.TestHarness.native-snapshot-1541-gcr.trx`.
The stock read-only direct-attach probe also seeded a controlled complex
GCR state on half-track 36. At the last bit, the first reference cycle
wrapped the head from 57,135 to zero. At the first set bit, the stock
circuit set the filter counter to 39 before the following reference cycle
sampled the new filter state at 40. Seeking from half-track 36 to 50
rescaled offset 35,001 to 32,668 as the track length changed from 7,142
to 6,666 bytes. Out-of-range requests clamped to half-tracks 2 and 84.
See pinned `drive/rotation.c:256-277,381-492`, `drive/drive.c:690-733`
and `native-1541-gcr-mounted-read-r2/receipt.json`.
The shared drive read circuit now consumes raw GCR bits with that
cadence and filter order. The mock verified four cases and rejected 14
altered observations before the production edit. The production test
reused those cases for mounted and empty tracks. The direct-attach
integration also ran both mounted cases with the actual stock track
bytes. See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-read-circuit`,
`c64-native-gcr-read-circuit-mock-r2/ViceSharp.TestHarness.trx` and
`c64-native-gcr-read-circuit-bound-r1.log`.
The paused bridge also exports the read-only bit that pinned
`drive/drive-snapshot.c:189,393` writes and reads. That bit remains
separate from the image pointer that `GCRIMAGE` clears. Pinned
`drive/drive-writeprotect.c:34-73` returned stable sensor values
`$00` and `$10` for the read-only and writable copies, respectively.
The rebuilt bridge exported both flags without clocking the drive,
and the held older library reported both values as unavailable.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-write-protect-export`,
`native-1541-write-protect-stock-r1/receipt.json`,
`c64-native-1541-write-protect-bound-r1.log` and
`c64-native-1541-write-protect-legacy-r1.log`.
The staged C64 bridge now validates and installs the raw single-sided
GCR surface, active half-track, bit position and protection flag in
the coordinated 1541. The mounted VIA2 Port B read uses the restored
reference clock lead and raw track before sampling SYNC and write
protection. Pinned `drive/iecieee/via2d.c:486-511` produced
`$EF`, `$FF` and `$4F` in three controlled cases. The managed
transaction reproduced the values, bus latch, head, filter and
byte-ready effects using the exact track bytes from a paused stock
attachment. Malformed state was rejected before either board ran or
reset. See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-port-b`,
`native-1541-mounted-prb-stock-r1/receipt.json` and
`c64-native-1541-mounted-prb-bound-r2.log`.
VIA2 Port A now reads the installed native data latch through the same
reference clock lead. Pinned `drive/iecieee/via2d.c:463-483` and
`drive/rotation.c:1145-1166` produced seven mapped observations. Both
addresses shifted the same new `$4B` latch through the VIA direction
mask for `$BB`. Pending media transitions returned zero on the input
lines. Exact expiry cleared only the selected clock and returned the
saved latch while leaving rotation unchanged for that access. The
shared Linux binding reproduced the seven cases with the verified stock
track bytes. See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-port-a`,
`native-1541-mounted-pra-stock-r1/receipt.json` and
`c64-native-1541-mounted-pra-bound-r1.log`.
The staged complex GCR writer now follows pinned
`drive/rotation.c:227-254,495-569` and
`drive/iecieee/via2d.c:181-192`. A mapped VIA store first emits any
due bit and reloads from the old latch, then stores the effective
pulled-up pins. The six stock cases cover set and clear, wrap,
the no-handshake alias, DDRA, a due SO edge, read-mode advancement,
motor-off and an empty active slot. The Linux binding reproduced
the same raw byte and circuit state. Rollback restored the pre-write
surface and stock media hashes were preserved. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-write`,
`native-1541-mounted-write-stock-r1/receipt.json` and
`c64-native-1541-mounted-write-bound-r1.log`.
The staged drive now follows the raw mounted seek sequence from
pinned `drive/iecieee/via2d.c:199-354` and
`drive/drive.c:690-742`. A Port B store first rotates the old
surface and then rescales the bit offset using the new half-track
length. The cross-zone case moved from half-track 49 to 50 and
landed at bit 32,669. The same binding matched motor start's extra
move, opposite coils, both mechanical limits, an empty previous
track, speed-zone and LED changes, and motor-off delivery of a
pending SO edge. The installed raw tracks remained intact. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-gcr-seek`,
`native-1541-mounted-seek-stock-r1/receipt.json` and
`c64-native-1541-mounted-seek-bound-r1.log`.
The restored drive CPU now samples the mounted mechanism's SO edge
after the BVC or BVS displacement read. Pinned `6510core.c:2811-2823,
2930-2942` selects that drive source clock. The seven stock cases
matched the managed PC, duration, V flag, byte-ready level, pending
edge and raw rotation. A due edge affected both branch outcomes,
a later edge remained pending in the rotation delay, and the BNE
control kept the stored edge even with the motor off. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-branch-so`,
`native-1541-branch-so-stock-r2/receipt.json` and
`c64-native-1541-branch-so-bound-r1.log`.
The restored 1541 CPU samples SO before stacking status for PHP, discards
the pending edge at CLV fetch completion, and keeps it pending while PLP
commits the pulled status and PC on clock four. Pinned `6510core.c:153-162`,
`1061-1065`, `1474-1507` and `2525-2534` distinguish the three phases.
All eight cases matched the drive clock, PC, stack byte, V, byte-ready
level, pending edge, and raw rotation. The first binding exposed the
host-style PLP deferral at clock four, retained in
`c64-native-1541-status-so-bound-r1.log`. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-status-so`,
`native-1541-status-so-stock-r1/receipt.json` and
`c64-native-1541-status-so-bound-r2.log`.
Drive BIT reads its zero-page operand on clock three and its absolute
operand on clock four. Pinned `6510core.c:966-975`, `2658-2660` and
`2686-2688` place the drive SO decision after the mapped data read.
When bit six is clear, the read advances the mechanism and drops the
pending edge. When bit six is set, BIT sets V and leaves the edge and
rotation in place. All eight stock and managed cases matched including
N, V, Z, the separate ready level and rotation. The managed binding
changed the operand just before the last clock to catch an early read.
See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-bit-so`,
`native-1541-bit-so-stock-r1/receipt.json` and
`c64-native-1541-bit-so-bound-r1.log`.
Immediate ADC, SBC (including `$EB`), and ARR apply the same drive SO
rule after the second-clock operand read. The pinned macros
`6510core.c:764-795`, `897-927`, and `1704-1735` provide the binary and
decimal flag sources. All fifteen cases matched A, N/V/Z/C, the drive
clock, and raw rotation. The arithmetic shares the existing CPU
implementation. Only the drive path rotates and discards SO when V is
clear. See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-immediate-so`,
`native-1541-immediate-so-stock-r2/receipt.json` and
`c64-native-1541-immediate-so-bound-r1.log`.
The 14 memory ADC and SBC opcodes now match 60 pinned 1541 outcomes.
The production RAM trace follows the read order in pinned
`6510core.c:544-632` and the mapped cases at `2877-2982` and
`3358-3458`. Zero-page indexed and indirect modes group some reads on
one drive clock. Absolute indexed paths read the old page before the
final clock only on a crossing. The indirect-Y crossing groups the old
page and final reads after its clock increment. The selected stock probe
records A, N/V/Z/C, PC, duration and SO circuit state. The earlier
debugger read-breakpoint probes could not retain a single-instruction
capture. See `TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-mapped-alu-so`,
`native-1541-mapped-alu-state-stock-r1/receipt.json`, and
`c64-native-1541-mapped-alu-bound-r1.log`.
The fourteen RRA and ISC opcodes match sixty pinned 1541 cases for
CPU state, final memory byte, duration, and SO. Their source-defined
bus sequence writes the original byte when the penultimate drive clock
has elapsed, applies arithmetic and SO, then writes the result after the
last clock. The managed RAM observer confirms both writes and records
the CPU and rotation state at each one. The indexed modes retain the
old-page read even without a crossing. See the pinned
`6510core.c:1204-1237`, `1606-1650`, and `651-698` for the compound,
write and clock order. Results are under
`TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-rmw-alu-so`,
`native-1541-rmw-alu-stock-r1/receipt.json`, and
`c64-native-1541-rmw-alu-bound-r1.log`.
The restored 1541 completed fourteen stack cases covering PHA, PHP, PLA,
PLP, JSR, RTS and RTI. Pinned `6510core.c:1284-1302`, `1467-1507`
and `1657-1683` define the drive-side grouping of stack transfers.
The raw stock states and the managed bus binding are recorded in
`native-1541-stack-ops-stock-r3/receipt.json` and
`c64-native-1541-stack-bound-r1.log`.
The VIC-20 uses the same MOS6502 JSR operand rule. The fetch macro in
pinned `vic20/vic20cpu.c:115-162` saves the low operand in the opcode
fetch. `6510dtvcore.c:1201-1220` uses that saved operand and fetches the
high operand after both stack writes, matching the drive JSR ordering.
At $01FD with S=$FF, the stack overwrites both operand addresses and the
latched low byte and newly written high byte form $0134. See
`TR-LOCKSTEP-VSF-001/ac-mos6502-shared-jsr-operands`.
The PAL and NTSC machine bindings passed both the ordinary and
overlapping cases in `c64-native-1541-shared-jsr-bound-r2`. The restored
1541 stack binding passed in `c64-native-1541-shared-jsr-native-r2`.
The wider managed filter passed 56 cases and reproduced two legacy JSR
timing failures. `c64-native-1541-shared-jsr-legacy-baseline-r1` records
the same two failing assertions on the pre-change binary.
Mounted VSF restoration and its first guest-visible transfers still
require the saved-media fixture.
The public restore formerly rejected every raw disk module before the
native reader. It now routes one `GCRIMAGE0` 3.1 with an active
`DRIVE8` and a single `DRIVECPU0` to the reader. The native reader
must export the drive-8 raw surface before the existing paused
mechanism apply can run. Unsupported module layouts still reject
before native acquisition. See
`TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-gcr` and
`C64Public1541GcrRestoreTests`.
The scripted native acquisition witnesses covered eleven layouts.
The subsequent `c64-public-1541-gcr-bound-r2` run passed fourteen
focused tests and the existing active-drive snapshot without media.
Both PAL READY restores still matched 100,000 clocks in
`c64-both-pal-ready-after-public-gcr-r1`.
The public service installed all 168 raw slots from a scripted native
export at host clock 5,391 and drive clock 5,468, with a single mutation
generation increment. A second scripted decode that returned no raw
surface failed before managed apply and preserved the installed disk,
both clocks, RAM and generation. The four checks passed in
`c64-public-1541-export-current-r2`. A stock disk-bearing VSF is still
required to prove actual native decoding and resumed guest transfers.
The stock VIA2 witness records the first twelve firmware accesses,
including returned bytes and the post-access head, data latch and
byte-ready signals. Its unmounted control starts with a read of
`$1C0D=$C0` at drive clock 5,500. The write of `$0E` to `$1C0C`
at 5,530 and the read of `$FF` from `$1C00` at 5,617 match the
earlier pinned control. See `native-1541-guest-via2-unmounted-control-r3`.
All twelve accesses and the paused state matched the public restore in
`c64-native-1541-guest-via2-stock-control-r2`. Its companion test rejects
wrong clocks, data, order, mechanism state and track digests.
The retained `Trace-Stock1541GuestVia2.ps1` takes the exact VSF SHA-256
and an unused display number. Use its receipt in
`VICESHARP_1541_GUEST_VIA2_RECEIPT` with Nuke
`NativeSnapshotRuntimeTest --native-snapshot-drive-guest-via2-only`.
For a disk-bearing restore, also supply the stock save receipt through
`VICESHARP_1541_MOUNTED_CAPTURE_RECEIPT`. The comparison binds the save
and replay by VSF hash and checks every raw slot by index, length, and
SHA-256 before stepping the guest.
The stock text monitor's `dump` hardcodes `save_disks=0`
(`monitor/mon_parse.y:264-265`). Use the stock binary monitor's disk-save
flag for this fixture (`monitor/monitor_binary.c:863-884`). The loopback
probe verified the stopped event, ping, and orderly quit in
`native-1541-binary-monitor-probe-r1/receipt.json`. The media save script
passed parser, analyzer and dry-run checks. Its capture requires the
exact media path and SHA-256 in the committed manifest.
The retained-file inventory inspected 568 C64SC snapshot module
directories across five evidence roots. None contains mounted disk
data. See `mounted-snapshot-inventory-r1.jsonl`.

The three exact media hashes were pinned before generating the new
fixtures in local commit `34a630e1`. Pinned x64sc then saved Frostpoint
read-only at host clock 2142506 and drive clock 2174573 with
`GCRIMAGE0` 3.1. The D64 hash was identical before and after capture.
The native writer serialized 140 slots, 84 populated. It clears the
remaining 28 runtime slots on read. The mounted witness compares all
slots and the first twelve VIA2 transfers. See
`native-1541-mounted-stock-r2/receipt.json` and
`native-1541-mounted-via2-r4/receipt.json` in the Phase E evidence.
The REU and TAP fixtures regenerated with their exact earlier hashes.
The manifest records the three generated fixtures and the supported
reader mappings for both boards.

Tests first:

- `C64ViceSnapshotStateBridgeTests.ExportsTheExistingStageManagedFromNativeFieldSet`
- `C64ViceSnapshotStateBridgeTests.ValidatesBeforeManagedMutation`
- `C64ViceSnapshotStateBridgeTests.ApplyFailure_RestoresOriginalManagedState`
- `C64ViceSnapshotStateBridgeTests.RollbackFailure_StopsAndFaultsSession`
- `C64ViceSnapshotStateBridgeTests.LockstepValidator_UsesProductionBridge`
- `ViceNativeFactoryTests.BusySingleton_TimesOutInTenSecondsWithoutIndefiniteNativeWait`
- `ViceNativeFactoryTests.CancellationDuringAcquisition_ReleasesAllResources`
- `C64NativeSnapshotRuntimeBindingTests.Native_public_restore_resumes_the_pinned_ready_fixture`

Planning gap to verify: state transfer exists only as static test-harness code.

Mock gate: fake native factory, lease, clock, native instance, and managed target reproduce the current RAM, written processor-port values, CPU architectural-register restart, VIC-II, and CIA transfer. Negative tests assert detection of missing or incorrect transfer data. Failure injection proves normal rollback, rollback-failure faulting, 10-second timeout, and acquisition cancellation. All these tests pass before implementing the real production bridge.

Smallest change: extract current behavior without semantic change into production seams, then delegate the old test helper to the production bridge.

Validation:

```pwsh
.\build.ps1 NativeSnapshotCompatibilityTest --configuration Release --native-snapshot-through-slice 2
```

### Slice 3: Complete C64 state transfer and 100,000-cycle x64sc parity

Tests first:

- `C64ViceSnapshotStateBridgeTests.TransfersEveryMandatoryManifestField`
- `C64ViceSnapshotCompatibilityTests.RestoredState_MatchesNativeFieldForField`
- `C64ViceSnapshotLockstepTests.RestoredCheckpoint_MatchesX64ScFor100000Cycles`
- `C64ViceSnapshotPipelineTests.NativePipelineFields_AreImportedOrHavePinnedViceEquivalenceProof`
- `C64ViceSnapshotMediaTests.CartridgeTapeAndDriveState_MatchManifest`

The five planned outcomes use the following production assertions. The exact
methods for each mandatory reader unit are recorded in the state-transfer
manifest. The task still requires independent review of each transferred or
source-proven field.

- Mandatory fields and field-for-field comparison use the manifest's reader
  classification checks and the production stage, device and transaction
  assertions. `C64NativeCiaMandatoryStateTests` checks both register banks
  and live timer stages. `C64NativeVicMandatoryBoundaryTests` compares each
  stock raw register bank, both matrix buffers, and color RAM with the paused
  native export and the live VIC-II stage before a guest clock advances.
- The 100,000-cycle outcome uses both `C64NativeSnapshotRuntimeBindingTests`
  public READY replay methods, which compare all 200,000 typed half-cycle
  records for each model. `C64NativeReadyStateGateTests` supplies additional
  closing-state and scheduled-callback comparisons.
- Pipeline fields use the dedicated CIA2 TOD and IFR, CIA serial deadline,
  VIC-II draw, sprite, and raster-canvas assertions in the manifest. The
  normal-border PAL canvas retains the independent presentation cursor in
  addition to the chip's scanline and raster registers. The compatible-minor
  tests load a complete payload under each admitted version.
- The named media cases use `C64NativeReuSnapshotTests`,
  `C64NativeTapeProjectionTests`, and the stock mounted-unit-8 VIA2 continuation
  in `C64NativeDriveRotationResumeTests`. The READY fixtures also track the
  inactive drive slots. Per-device media, transport, and drive pipeline
  assertions remain linked to the same manifest units.

Planning gap to verify: native opcode/micro-cycle and interrupt pipeline state, SID internals, cartridge, tape, drive, or another mandatory manifest field lacks real managed import; resetting in-flight state does not meet the pipeline contract.

READY fixture review evidence, 2026-11-25. Its 24 modules have unique manifest owners across 18 native reader units. The VICE source calls a single drive reader for four units, and the manifest preserves the reader order independently of file order. The Phase D adapter converts `MAINCPU` v1.2 to v1.4 with 12 zero bytes and the version and length updates. The other 23 modules retain their original bytes. The legacy staging helper imports portions of `MAINCPU`, `C64MEM`, `CIA1`, `CIA2`, and `VIC-II`. Use the per-module receipt to distinguish legacy fields from the remaining transfer.

Both pinned READY replays observe drive model `NONE` and no attached image on all four units. The snapshot carries four `DRIVE` modules and an empty `VDRIVEIMAGE8`, with no drive CPU or drive VIA modules. The named READY gate proves that topology. The existing Slice 3 media-state tests cover active saved drive state separately. See `TestResults/phase-e-entry-20261124T141258/ready-reader-units.json`.

The Linux native READY readout at clock 109,163,946 verified the physical
RAM against the preceding CPU-boundary capture. It also captured separate
color RAM, both CIA register banks and timer counter/latch/control state,
and VIC-II register and fetch state. Native CIA1 Timer A restores counter
13,055 and latch 16,421. VIC-II restores raster 225, cycle 3 and
prefetch count 4. These are native inputs for bridge tests. The managed
checkpoint continuation remains pending. See
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/native-ready-state-r2/capture.json`.

The follow-up native readout also records VIC-II display matrix and
color buffer bytes, VC 880, VCBASE 840, RC 6 and refresh counter 154.
Staging the recorded device values on the managed C64C matched all 2,048
typed half-cycle records across the first 1,024 cycles. The comparison
retains the original CPU clock slot and the exact native resume anchor.
The production VSF reader and transactional application remain unverified.
See `native-ready-state-r4/capture.json` and
`ready-staged-device-r2.json` in the same evidence directory.

The 100,000-cycle diagnostic first exposed a delayed raster IRQ. Pinned
VICE asserts the line on raster 251, cycle 0, and stamps clock 109,165,581.
The staged board now matches that IRQ window on MOS6569 and MOS8565 under
`FR-VIC-001` criterion `ac-pal-raster-irq-source-gate`. See
`native-ready-raster-irq-r1/capture.json` and the focused test receipts
`vice-c64-ready-vic-irq-mock-r2` and `vice-c64-ready-vic-irq-bound`.

The next diagnostic matched 2,232 full cycles. Its first mismatch is the
dummy read of `$D402` at CPU source clock 109,166,178. VICE returned
`$99` from the restored SID data-bus latch. The diagnostic staged board
returned `$00`. See `ready-staged-device-100k-r2.json` and
`native-ready-sid-r1/capture.json`. Production snapshot state transfer
remains tracked by `TR-LOCKSTEP-VSF-001`.

Adding just the captured SID latch and remaining decay count to the
diagnostic state extended the exact match to 8,754 full cycles. The next
mismatch is a `$D012` read at CPU source clock 109,172,700 (closing clock
109,172,701), where VICE returned `$34` and ViceSharp returned `$33`.
See `ready-staged-device-100k-r3.json`. The SID result isolates the saved
latch and decay as the inputs needed at the earlier read. Production
snapshot restore still has to load those inputs through the native bridge.

At the later raster read, both VIC-II instances had already advanced
from line 51, cycle 62, to line 52, cycle 0, before the CPU access.
Pinned VICE reads the current counter in `viciisc/vicii-mem.c:491-511`.
The staged ViceSharp read applied the previous-line adjustment from its
legacy scheduler after the line had already advanced. The owner is
`FR-VIC-001` criterion `ac-pal-raster-register-source-slot`. See
`native-ready-raster-read-r1/capture.json` and
`ready-staged-raster-read-r1.json`.

After fixing the staged register read, `ready-staged-device-100k-r4.json`
matches all 200,000 typed half-cycle records from native closing clock
109,163,947. The test harness still stages RAM and device state from the
native readout. The product restore gate must repeat the comparison
after applying the state through the normal VSF entry point.

The 2026-11-27 MAINCPU check confirmed that the paused export carried
`last_opcode_info` while the C64 bridge cleared it during the register
restart. Pinned `mainc64cpu.c:887-980` serializes and reloads the word.
`6510core.h:32-34`, `mainc64cpu.c:663-713` and
`6510dtvcore.c:358-403` use the number and three marker bits when
sampling an interrupt. Stock VICE saved the projected marker values
at six CLI, NOP, SEI, branch and PLP boundaries. A separate C64C
capture and reload with CIA1 asserted restored clock 269, PC `$8032`
and marker `$0458`. It executed `INC $C000` before pushing IRQ return
address `$8035`. At clock 290 the handler reached `$9006` with both
`$C000` and `$C001` equal to `$01`. The raw files and hashes are in
`native-c64-opcode-boundary-r1/receipt.json` and
`native-c64-cli-irq-resume-r2/receipt.json` under the Phase E native
evidence directory.

Under `TR-LOCKSTEP-VSF-001/ac-c64-native-saved-opcode-irq`, the staged
CPU now reinstates the saved markers after the register restart.
`C64NativeSavedOpcodeTests` passed 14 mock cases and 58 expected
rejections before the edit. Seven of 14 cases failed against the
previous bridge, including a dummy access in place of the CLI
successor fetch. The fixed bridge passed all 14 bound cases and the
48-test focused run on Linux with zero failures or skips. The bound
tests supply a scripted native export to the production apply path.
TRX files are in `c64-saved-opcode-boundary-mock-r1`,
`c64-saved-opcode-existing-r1` and `c64-saved-opcode-bound-r1`.

Both stock armed-CLI inputs later passed public VSF restore through
`SnapshotServiceHost` on Linux. At clock 269 the MOS6569 case retained
IRQ clock 266 and delay three, while the MOS8565 case retained clock
265 and delay four. Each branch verified one committed session
generation, an ordinary `$8032=$EE` fetch at closing clock 270, the
IRQ return address `$8035`, the handler's write of `$01` to `$C001`,
and `PC=$9006` at clock 290. The two files retain their original
SHA-256 hashes. See `native-c64-mos6569-cli-irq-resume-r1/receipt.json`
for the added stock reference and
`c64-public-armed-cli-r1/ViceSharp.TestHarness.native-snapshot-public-cli.trx`
for the focused native binding. The 28 managed tests also passed
after the same assertions were shared with the public cases.

The next stock control masks both CIAs and raises raster IRQ on line
five. Both PAL variants save at clock 393, PC `$8071`, live raster
six and programmed compare five, with VIC IRQ status `$81`, mask
`$01`, IRQ clock 315 and delay 78. After reloading, both push
return address `$8074` and write `$01` at `$C001` by clock 414.
Pinned `viciisc/vicii-snapshot.c:282-284` restores the saved VIC
source before CPU continuation. Both previous public restore cases
returned `$70` from `$D019` where native returned `$F1`. The
register bank copy omitted the separately stored `irq_status`.

For `TR-LOCKSTEP-VSF-001/ac-c64-native-vic-raster-irq` the native
runtime now exports the programmed compare, trigger guard and raw
IRQ status byte through a separate read-only function. The C64
bridge installs the raw values and restores the individual VIC-II
source without a fresh edge. It then adopts the saved host IRQ
stamp from the assembled physical line after all sources have been
installed. The real binding uses the original stock bytes. Both
models preserve IRQ source clock 315 and delay 78, the normal
`INC $C000` fetch, stacked return `$8074`, and the handler write
at clock 414. The guest write to `$D019` releases that source by
420 and leaves the mask and compare intact. The acknowledged stock
checkpoint also loads over an asserted state without retaining
the old source.

The stock inputs, reloads and guest acknowledgment files and hashes
are in `native-c64-mos6569-raster-cli-r2/receipt.json` and
`native-c64-mos8565-raster-cli-r2/receipt.json`. The mock rejected
21 wrong observations before the edits. Both real bindings passed
using `c64-public-raster-irq-bound-r1/ViceSharp.TestHarness.native-snapshot-raster-irq.trx`
with the external runtime linked in `native-snapshot-runtime-link-r19`.
The existing device ABI keeps its layout. The public C64 path
reports an older runtime that lacks the raster IRQ export as
unavailable.
On the same candidate, 63 focused managed cases and both CIA1
armed-CLI public cases passed with no failures or skips. Both public
PAL READY snapshots matched 100,000 full clocks. The rerun receipts
are in `c64-raster-irq-focused-regressions-r1`,
`c64-public-armed-cli-after-raster-r1` and
`c64-both-pal-ready-after-raster-irq-r1`.

Mock gate: fake native and managed adapters cover every C64 manifest field and enforce manifest restore order. Negative tests assert rejection of deliberately omitted pipeline/media fields and incorrect restore order. All mock tests pass before implementation. The real 100,000-cycle gate remains required for the implementation exit and cannot be satisfied by mock results.

Recovered evidence for the manifest and transaction cases, 2026-11-28:

- The October 20 Phase D2 mock case `Manifest_CoversEveryDeterministicModule_and_every_schema_field_is_checked` passed. Its negative controls remove `MAINCPU`, blank the SID import edge, and move the SID restore ordinal. The same `AssertManifest` accepts the real pinned fixture manifest in the October 21 result and the current cumulative result. The later Slice 3 class independently checks all mandatory C64 reader-unit mappings and the three media fixture records. These checks attest the serialized reader order and the manifest. The managed application order still needs its own crosswalk. [Mock source](../../tests/ViceSharp.VsfCompatibility.Tests/VsfSlice1ManifestAndResumeContractTests.cs) [October 20 mock TRX](../receipts/native-vice/20261020T220000-phase-d-d2-linux/gate/test-results/_LAB-OMARCHY_2026-10-20_22_39_21_net10.0%5B3%5D.trx) [Current real manifest TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/c64-vsf-through-slice3-current-r7/native-snapshot/ViceSharp.VsfCompatibility.Tests.trx) [Current C64 mapping TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/c64-vsf-through-slice3-current-r7/native-snapshot/ViceSharp.VsfCompatibility.Tests.slice3-manifest.trx)

The pinned C64 reader calls MAINCPU, C64 memory and cartridge, CIA1, CIA2, SID, drives, FSDRIVE, VIC-II, GLUE, memory expansions, tape, keyboard, joysticks and user port in order. Its EVENT call returns before reading a module in runtime event mode zero. The former managed bridge applied FSDRIVE before RAM and CPU registers, VIC-II before CIA1 and CIA2, and SID after drive state. The managed apply now follows the pinned sequence under `TR-LOCKSTEP-VSF-001/ac-native-c64-managed-restore-order`. The mock rejects an omission or duplicate of every stage, every adjacent inversion and changed device values. Both bound PAL cases use non-empty FSDRIVE snapshots and verify all 15 stages plus live MAINCPU, CIA1, CIA2, SID, FSDRIVE and VIC-II readouts at their completed stages. The public GLUE tests separately exercise the CIA2-to-GLUE bank and alarm dependency on both PAL models. [Pinned reader](/home/sharpninja/github/vice-sharp/artifacts/immutable-vice/cc67418cba58e71d8e70fd353e9de47199ad2075/source/vice/src/c64/c64-snapshot.c:121) [Mock gate with pre-edit bridge hash](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-c64-apply-order-mock-r2/verified.json) [Bound gate](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-c64-apply-order-bound-r2/verified.json)
- On November 26 the envelope negative-control case passed at 18:27:58 and the real binding ran at 18:34:35. The nine transaction and session-close mocks passed at 20:08:38. The matching nine host bindings passed in the 20:11:07 run. These timestamps prove the order of the retained test executions. The full pre-edit source inventory and application order remain open. [Envelope mock](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/vsf-envelope-preflight-mock-r1/ViceSharp.TestHarness.trx) [Envelope bound](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/vsf-envelope-preflight-bound-r2/ViceSharp.TestHarness.trx) [Transaction mocks](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/native-snapshot-transaction-mock-r2/ViceSharp.TestHarness.trx) [Transaction bindings](/home/sharpninja/github/vice-sharp/TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/native-snapshot-transaction-bound-r3/ViceSharp.TestHarness.trx)

The earlier managed implementation installed the FSDRIVE cursor before CPU register injection and VIC-II before both CIA banks. On the current continuation path, `InitializeBoard` restores MAINCPU, `ApplyCiaSidAndDrives` restores the C64 board state, CIA1, CIA2, SID, represented drives and FSDRIVE, and `ApplyVideoContinuation` restores VIC-II before `ApplyGlueAndInputs`. CIA2 publishes the saved bank selection before GLUE restores its alarm. The transaction holds the session and input locks while the bridge pauses IEC notifications and peripheral catch-up. The retained tests check the 15 completion notifications and the sampled stage readouts named above. The remaining per-field and stage-time evidence belongs to the open exit review. The public native reader passes event mode 0, so `event.c:1028–1037` returns before reading the optional recording module. [Managed apply](../../src/ViceSharp.Core/Snapshots/C64ViceSnapshotStateBridge.cs) [Transaction](../../src/ViceSharp.Host.InProcess/Runtime/NativeSnapshotRestoreTransaction.cs) [State-transfer ledger](../requirements/oracles/vice-vsf-state-transfer-manifest.json)

The derived saved-JAM witnesses change a single MAINCPU 1.4 byte at offset 107 relative to their normalized controls. Both public managed controls matched all 16 measured gates. With saved JAM, VICE retained the latch across all 16 gates. ViceSharp cleared it at the first gate on both models. In pinned VICE, the ordinary fetch uses the original operand bytes on the bus, then `SET_OPCODE(lastop)` replaces the entire fetched word. The third closing gate wrote `$0000=$00` on MOS6569 and `$0000=$C2` on MOS8565. The corresponding controls wrote `$00CC=$00` and performed a dummy read at `$576B`. The receiving opcode context, interrupt guard and reset behavior belong to the pending `TR-LOCKSTEP-VSF-001/ac-c64-native-saved-jam` regression. [MOS6569 comparison](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-jam-managed-r1-c64-savedjam.json) [MOS8565 comparison](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-jam-managed-r1-c64c-savedjam.json)

The diagnostic breakpoint at pinned `6510dtvcore.c:1810` observed five dispatches per model. The retained receiving opcode was `$85` in every dispatch. The first fetched opcode was `$85` on MOS6569 and `$D0` on MOS8565. Later fetched bytes differ again while the retained byte stays `$85`. Each dispatch capture reproduced the original 16-row state CSV and prepared fixture hash exactly. [MOS6569 dispatch](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-jam-dispatch-r2-c64/c64/result.json) [MOS8565 dispatch](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-jam-dispatch-r2-c64c/c64c/result.json) [Live regression criteria](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-criteria-r1.json)

The saved latch now reaches the staged CPU separately from `last_opcode_info`. The CPU retains the receiving opcode from the last complete unjammed fetch and includes it in rollback state. The bound test executes STA on the receiving core, loads the hash-verified VSF through the public service, and compares all 16 closing gates for each control and saved-JAM input. Four scripted controls passed before the product edit. The subsequent native batch passed those four cases and all four public restore cases. [Mock TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-mock-r2/ViceSharp.TestHarness.trx) [Bound TRX](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-bound-r1/ViceSharp.TestHarness.native-batch.trx)

On both PAL boards, the saved IRQ/NMI bits remained `$03` during the first resumed STA and read as zero at the next fetch. VICE's `6510dtvcore.c:1737–1770` runs the jam guard before the autostart trap installs the saved pending bits, so the next instruction boundary is the first to clear them. Saved RESET takes effect within the trap, clears JAM, and reads `$FFFC=$E2`, `$FFFD=$FC`, and `$FCE2=$A2` before clock 7 closes. Four discriminating mocks passed before the staged clock change. The bound batch passed four public cases and four mocks. MOS8565 RESET stopped at input EOF with observer exit 66 after clock 3,375,418. The guard test asserts the first four closing gates. [MOS6569 raw receipt](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-jam-guard-r1-c64/pending-host-interrupts.json) [MOS8565 raw receipt](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-ready-jam-guard-r1-c64c/pending-host-interrupts.json) [Mock gate](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-guard-mock-r1/verified.json) [Bound gate](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-guard-bound-r1/verified.json)

Two mixed Nuke runs each returned 31 passing results and omitted the MOS8565 unjammed READY control. Nuke rejected both runs against the declared 32-case count. The standalone eight-case continuation group included the missing control, and its TRX joined to the mixed result contains 32 distinct passing names. TestHarness, Core, Chips, Host.InProcess and the pinned native runtime were byte-identical across all three runs. [Mixed run 1](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-related-r1/console.log) [Mixed run 2](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-related-r2/console.log) [Standalone continuation group](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-bound-r2/verified.json)

The xUnit diagnostic rerun showed the native T64 log prefix immediately before a `test-passed` JSON object on the same line. The adapter rejected the line, losing a passing result. `TR-LOCKSTEP-VSF-001` and `TEST-SNP-002/ac-native-snapshot-log-channel` capture the regression. The mock passed before the linked runtime routed VICE's default logger to stderr. The bound native contract read and wrote both machines with 15 intact protocol lines on stdout and 30 diagnostic lines on stderr, including two T64 messages. The original six-method Nuke selection then passed all 32 cases in a single run. [Adapter diagnosis](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-related-late-enumeration-r1/vstest-diag.host.26-11-28_17-54-04_56763_5.log:11612) [Log-channel mock](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-native-log-channel-mock-r1/verified.json) [Bound native contract](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-native-log-channel-bound-r1/verified.json) [Combined batch](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/phase-e-saved-jam-related-r15/verified.json)

The cumulative Linux Slice 3 gate with both relinked libraries passed 295 cases across 70 TRX files. All 295 case identities match the retained r7 inventory. This receipt predates the managed module-order change. [Cumulative run](/mnt/dev/local/state/vice-sharp/phase-e-batch-compile-20261127T2218/c64-vsf-through-slice3-current-r8.log)

Smallest change: add only missing native export/import functions and managed capture/injection hooks exposed by the manifest. Keep wiring in the C64 adapter.

Validation:

```pwsh
.\build.ps1 NativeSnapshotCompatibilityTest --configuration Release --native-snapshot-through-slice 3
```

The cumulative run includes the Slice 1 prerequisites and fixtures,
Slice 2 bridge, rollback and both public PAL READY replays, and the
Slice 3 C64 continuation cases. The Slice 3 manifest checks identify
pending mandatory transfer mappings and missing REU, TAP and mounted
GCR fixture records. Native binding failures and missing test reports
remain visible in the cumulative summary. The standalone diagnostic
commands retain their narrower selections.

The mounted 1541 case requires a stock disk-bearing guest VIA2 trace
and capture receipt. It verifies their matching raw VSF hash, paused
host and drive clocks, retained media hash, manifest entry and all
installed GCR track digests before comparing guest firmware accesses.
The unmounted stock trace remains a separate control. The mounted
case reports it as blocked if supplied in place of the mounted trace.

The first Linux cumulative run, `c64-vsf-through-slice3-r1.log`, ran
195 cases. It recorded 190 passes, zero skips and five unsuccessful
cases. The four manifest blockers were the missing `REU1764`,
`TAPE` and `GCRIMAGE0` fixture rows and the outstanding mappings
for `C64`, `CIA1`, `CIA2`, `SID`, `FSDRIVE`, `VIC-II`, `C64GLUE`,
`MEMHACKS`, `TAPEPORT`, `KEYBOARD`, `JOYPORT1`, `JOYPORT2` and
`USERPORT`. The mounted continuation requires its stock guest VIA2
receipt. The runner classified that case as a failure because xUnit
prefixed the blocker message with the exception type. The focused
`slice3-mounted-report-missing-r4` and
`slice3-mounted-report-unmounted-r4` TRX files confirm that both
cases now emit the exact `BLOCKED:` message. The stock
unmounted trace passed its own production-bound control and the
mounted test rejected the same trace. The stock REU and TAP probes
passed with their retained behavioral fixtures. Publishing media fixture
rows still requires the input hashes to be committed before capture.

The worktree manifest now records SHA-256 for the synthetic REU seed,
the synthetic TAP, and the Frostpoint D64. The two synthetic inputs
are byte-verified copies under
`artifacts/native-snapshot-fixtures/phase-e-media-inputs/`. The
working files match all three pins. The current commit has no media
input pins. The REU and TAP snapshots retained above remain behavior
probes. Fresh ledger captures require the input pins to be committed
first.

The retained pinned C64 and C64C input receipts,
`native-c64-input-snapshot-stock-c64-r1/receipt.json` and
`native-c64-input-snapshot-stock-c64c-r1/receipt.json`, each record
snapshot clock 203 and resumed clock 287. The four bytes the guest read
through CIA1 were `FF FF FF FF` with all input released, `FF FF FB FE`
with a key held, `FE FF FF FE` with joystick input, and `FE FB FB FE`
with both. Pinned `keyboard.c:1262-1310` stores both matrix directions.
Pinned `joyport/joystick.c:2748,2775` saves `joystick_value[port]`
and restores `joystick_value[port + 1]`. Both stock runs saved the
first two joystick words as `1,8` and exposed `0,1` after reload.
Both previous public restore cases lost the held key in
`c64-cia1-input-baseline-r2`. The paused native export now supplies
the validated physical matrix and effective standard joystick bits.
The first bound run, `c64-cia1-input-bound-r1`, then exposed the held
key and joystick interaction. Pinned `c64/c64cia1.c` combines
`old_pa` with joystick 2 and `old_pb` with joystick 1 before scanning.
The C64 board now applies those pins to the opposite matrix input as
well as the local CIA read. The criterion is
`FR-CIA-004/ac-cia1-joystick-grounds-opposite-matrix-port`.
The mock gates passed four restore cases and five board wiring cases
before their respective changes. `c64-cia1-input-bound-r2` passed
all four stock snapshot sequences on each PAL profile, checking the
raw snapshot hash, saved and resumed clocks, loaded input and guest
CIA1 reads. The cumulative gate now selects these input cases. The
manifest maps the restored physical keyboard matrix. The remaining
joyport device mappings include control-port types beyond the
standard digital joystick.

The adjacent run in `c64-cia1-input-adjacent-r1` passed both
100,000-clock PAL READY continuations and all 57 selected managed
tests, including the five production CIA1 wiring cases. All three
TRX reports show zero failures and zero skips.

The stock GLUE fixtures and debugger observations are in
`native-c64-glue-stock-c64-r4/receipt.json` and
`native-c64-glue-stock-c64c-r4/receipt.json`. Two custom-logic sequences
and the discrete control start at clock 203. For a PRA crossing from
bank 1 to 2, pinned `c64/c64gluelogic.c:83-107` selects bank 3 at
clock 234 and applies bank 2 at 235. The custom DDRA decrease holds
bank 3 at 234 and applies bank 2 at 235. The discrete PRA crossing
applies bank 2 at 234. Pinned `viciisc/vicii.c:372-377` sets both
VIC-II phase banks together.

The ordinary stock monitor stops after alarm dispatch. To capture the
armed flag, the debugger invokes the stock writer at entry to the
alarm handler before the switch. Those files save clock 235, PC
`$8016` and GLUE bytes `01 02 01`. Pinned
`c64/c64cia2.c:167-176` installs bank 2 on both phases at load.
Pinned `c64/c64gluelogic.c:206-246` separately re-arms the
saved alarm for clock 236. The stock replays clear it at 236 and
reach `$8019` at 239. The requirement records the distinction
between the currently selected bank and the pending alarm.

`c64-glue-mock-r1` passed all four assertion contracts, including
29 deliberate wrong observations. `c64-glue-baseline-r1` reproduced
the production discrepancy on both PAL profiles. The discrete
control selected bank 2 at the correct write clock. The two custom
cases selected bank 2 early, where VICE selected or held bank 3.
The two managed profile tests failed on these four observations.
The extended `c64-glue-mock-r2` run passed four tests with 30
deliberately incorrect observations rejected before implementation.
The board now preserves the requested bank, the effective phase
banks and the pending alarm separately. Public restore applies the
original GLUE payload after CIA2 undump and rollback restores the
same deadline. This implements
`TR-LOCKSTEP-VSF-001/ac-c64-native-glue-bank-alarm`.

`c64-glue-bound-r7` records one test each for MOS6569 and MOS8565,
with zero failures and zero skips. Each test checks three stock
write scenarios, both saved alarm cases, rollback and replacement
of a pending alarm. `c64-glue-diag-r1` logged a VSTest test start
and end without a result. The normal Linux target now line-buffers
native stdout for these two subprocesses. The adjacent
`c64-glue-adjacent-r1` run recorded two PAL READY continuations,
one 1541 topology case and 52 selected managed tests, all with zero
failures and zero skips. The cumulative Slice 3 gate selects both
PAL GLUE bindings and the four mocks. Slice 3 acceptance remains open.

The stock cassette selector regression is
`TR-LOCKSTEP-VSF-001/ac-c64-native-tape-port-selection`.
`native-c64-tape-port-stock-r1/receipt.json` hashes eight stock files.
The writer saved both PAL variants with device None or an empty
Datasette at clock 6. A fresh VICE process started with the opposite
selector and reloaded each file. Both selectors wrote `$17` at
`$C000` by clock 28. The empty Datasette's motor turned on, while the
None snapshot still had no DATASETTE module. Pinned
`tapeport/tapeport.c:138-171,244-254,599-702` separates the selected
device from its media, and the stock empty motor is saved at
`datasette/datasette.c:1371-1402`.

`c64-tape-port-mock-r2` passed two source-derived selection tests and
rejected 20 deliberately wrong observations before implementation.
`c64-tape-port-baseline-r1` reported four failures. Restore kept the
prior selector and motor at clock 6 in every case. The pinned wrapper
now exports the loaded selector independently of the TAP image. The
board sends SENSE and motor signals through the selected cassette.
The in-process rollback stores the motor independently of the CPU
port latch. With the relinked native runtime
`native-snapshot-runtime-link-r21`, `c64-tape-port-bound-r1` passed
all four PAL cases with zero failures or skips, including rollback and
replay. The cumulative Slice 3 selector runs these cases with
`VICESHARP_C64_TAPE_PORT_VSF_DIR` set to the retained stock directory.
TAPEPORT remains pending in the full transfer inventory while
other stock selectors and transport states still need coverage.

The empty Datasette continuation is covered by
`TR-LOCKSTEP-VSF-001/ac-c64-native-empty-datasette-motor-stop`.
Both PAL captures retain a startup alarm at clock 32018 while the
separate stop deadline is 32023. The first callback rearms for 32023
without stopping the motor or asserting FLAG. The next callback
clears the motor and stop clock. `native-c64-motor-stop-boundaries-r3/receipt.json`
contains the 14 raw VSF hashes and the stock checkpoints around each callback.
The observer exports both clocks through the existing DATASETTE ABI with
no image attached. The managed tape restores both clocks and uses the C64
source-clock scheduler. `datasette-motor-stop-mock-r1` rejected 17 incorrect
observations before implementation. `datasette-motor-stop-bound-r1` sampled
PC after the taken branch's final bus cycle and before its register commit.
The comparison now samples the same instruction boundary as the pinned
monitor, with no clock advance. `datasette-motor-stop-bound-r2` passed all
four public restore and rollback cases with no failures or skips. The
cumulative selector uses `VICESHARP_C64_DATASETTE_STOP_VSF_DIR`.
`datasette-motor-stop-adjacent-r1` passed four cassette selector cases,
one embedded TAP projection, both PAL READY continuations, and 39
managed tests with no failures or skips.

`c64-tape-port-adjacent-r1` passed embedded TAP projection, both
100,000-clock PAL READY replays, and 45 of 46 managed cases with no
skips. `FrCpu004AcceptanceTests.OutputToInput_Bits6And7HoldThenDischarge`
expected bit 6 to drop at clock 350,000. It reproduced unchanged on
the pre-cassette binary in `c64-tape-port-adjacent-legacy-baseline-r1`.
Pinned `c64/c64mem.c:296-304,366,423,432` adds seeded jitter and
keeps the bit through the deadline. The
`FR-MOS6510-PORT-001/ac-floating-input-sequential-discharge` criterion
reuses the pinned seed-1 write and read observations from
`port-charge-pinned.json`. The corrected test checks both pins through
their respective deadlines and verifies that DDR reads and data peeks
leave the charge intact. `c64-port-sequential-discharge-r1` recorded
67 passing cases with zero failures or skips, including the original
managed cassette cohort. The remedy updates the test and requirements.

Both CIA timer-driven Port B outputs have focused restore evidence under
`TR-LOCKSTEP-VSF-001/ac-c64-native-cia-portb-output` and `TEST-SNP-002`.
Pinned `core/ciacore.c:745-782,1187-1210,2273-2278,2429-2431` distinguishes
the saved toggle state, the current underflow pulse and the published pins.
`native-c64-cia-portb-stock-r2/receipt.json` records six original stock
checkpoint pairs and their hashes. It includes a save at clock 120 with
CIA1 driving both pulse outputs and CIA2 driving neither.
`c64-cia-portb-mock-r1` passed three independent modes and rejected 36
deliberately wrong observations before product edits.
`c64-cia-portb-baseline-r1` failed all six bound cases on the missing
restored output state. With `native-snapshot-runtime-link-r22`,
`c64-cia-portb-bound-r1` passed all six cases with zero failures or skips.
Each case repeats 24 mapped reads and checks all 24 guest RAM bytes after
rollback. `c64-cia-portb-adjacent-r1` passed 49 managed cases, two CIA1
input cases and both 100,000-clock PAL READY replays with zero failures
or skips. The cumulative Slice 3 selector takes the stock directory via
`VICESHARP_C64_CIA_PORTB_VSF_DIR`. That run covered the represented Port B
windows. The manifest also links the later CIA mandatory register, timer,
TOD, interrupt, and physical serial-closing assertions.

The VIC-II collision continuation is covered by
`TR-LOCKSTEP-VSF-001/ac-c64-native-vic-collision-latches` and `TEST-SNP-002`.
Pinned `viciisc/vicii-snapshot.c:101-103,220-222` serializes the two live
collision masks and pending clear separately from the register file.
`viciisc/vicii-mem.c:520-550` updates the readback and arms the clear.
`viciisc/vicii-cycle.c:407-425` applies it after drawing on the next
cycle. The stock witness exercises unread, read, and monitor-armed
states on both PAL models. The untouched twenty VSF files and their
SHA-256 hashes are recorded in `native-c64-vic-collision-stock-r2/receipt.json`.

`c64-vic-collision-mock-r1` passed five independent cases and rejected
100 incorrect observations before implementation. The untouched baseline
passed the two already-cleared controls and failed the other eight cases
on missing live state. The native bridge now transfers the masks and
clear selector without reading a VIC-II register. The existing VIC-II
cycle applies the clear and the existing rollback restores it.
`c64-vic-collision-bound-r1` passed all ten public restore cases with
no failures or skips using `native-snapshot-runtime-link-r23`.
`c64-vic-collision-adjacent-r1` passed 34 managed cases, both raster IRQ
restores, and both 100,000-clock PAL READY replays with no failures or skips.
The cumulative gate takes the stock directory in
`VICESHARP_C64_VIC_COLLISION_VSF_DIR`. That run covered the collision
continuation. The manifest also links the later pre-clock mandatory field,
normal-border PAL canvas, and compatible-minor comparisons.

Active VIC-II sprite restore is covered by
`TR-LOCKSTEP-VSF-001/ac-c64-native-vic-sprite-continuation`.
Pinned `viciisc/vicii-snapshot.c:142-154,256-269` and
`viciisc/vicii-draw-cycle.c:747-771,811-835` save separate fetch and draw
records. The public restore projects the original validated VIC-II 1.3
bytes after native load succeeds. It installs all eight DMA slots and
the sprite draw pipeline before the next clock. A wired C64 copies the
hardware data latch into the draw shifter at the scheduled slot,
also for inactive sprites, as `vicii-draw-cycle.c:451-457` specifies.

`native-c64-vic-sprite-dma-stock-r2/receipt.json` verifies that eight
fresh stock reloads across both PAL models match the uninterrupted
stock captures at 56 boundaries. The scripted mask, counter and
shifter assertions passed before product edits. All eight
`c64-vic-sprite-baseline-r1` cases initially failed on missing
draw state. `c64-vic-sprite-bound-r1` exposed a sampling error:
the VICE monitor captures after the instruction commits, while
the test used raw clock-close PC. Using the public instruction step
kept the clock and PC assertions and passed six of eight windows.
The two DMA-wrap cases exposed a library step returning at 6166
without executing the instruction. Pinned VICE waits for the opcode
grant and commits $8113 at 6177. The regression criterion is
`TR-LIB-001/ac-step-after-vic-dma-hold`. The new held-step mock passed,
and its untouched production binding failed before the shared step
routine was corrected.
The first managed binding run was interrupted because its test
fixture asserted a permanent mandatory hold. The corrected fixture
released after the two scripted clocks. Its five mock cases and
ten-case mock-and-production run passed, including the standalone,
coordinated, and JAM paths.

`c64-vic-sprite-bound-r3` passed all eight windows with zero
failures or skips. Each window compares the clock, PC and all sprite
fields at the same committed boundaries and repeats the comparison
after perturbing $D017 and rolling back. The cumulative selector
requires `VICESHARP_C64_VIC_SPRITE_VSF_DIR` set to the retained stock
reload receipt directory. The adjacent run passed 61 managed cases,
ten collision restores and both 100,000-clock PAL READY replays
with zero failures or skips.

`TR-LOCKSTEP-VSF-001/ac-c64-native-vic-light-pen` covers the saved
light-pen level, first-trigger guard, coordinates, extra X bits, and
pending beam clock. Pinned `viciisc/vicii-snapshot.c:110-115,229-234`
loads these independently, and `viciisc/vicii-lightpen.c:37-45,58-78`
keeps an already scheduled trigger when CIA1 releases the pin. Stock
`native-c64-lightpen-stock-r1/receipt.json` records eight before/after
pairs and their unchanged hashes. Both PAL models save the pending
trigger at MAINCPU 43 and fire at 44, including the released-input
case. The latched controls save at 45. The guest acknowledges the
IRQ and pulses PB4 again before the frame ends.

`c64-vic-light-pen-mock-r1` passed eight independently scripted cases
and rejected 128 deliberate errors before implementation. The untouched
baseline passed the two idle cases and failed the other six on the
missing saved pen state. The native reader now exports the paused
fields without a CIA port write. Managed restore rebases the deadline
and retains the existing IRQ ownership. With
`native-snapshot-runtime-link-r24`, `c64-vic-light-pen-bound-r1` passed
all eight cases with no failures or skips, including rollback and
replay. `c64-vic-light-pen-adjacent-r1` passed 57 managed cases, all
eight sprite continuations, and both 100,000-clock PAL READY replays
with no failures or skips. The cumulative selector takes the stock directory in
`VICESHARP_C64_LIGHT_PEN_VSF_DIR`.

`TR-LOCKSTEP-VSF-001/ac-c64-native-vic-draw-continuation` covers the saved
graphics and border pipeline on both PAL models. See pinned
`viciisc/vicii-snapshot.c:89-103,128-130,208-225,247-249` for the frame-start,
draw-buffer, and border fields and `viciisc/vicii-draw-cycle.c:724-843` for
the graphics stages, symbolic and delayed pixels, and color lookup.
`native-c64-vic-draw-stock-r4/receipt.json` lists the ten original windows,
all resumed samples, and their unchanged SHA-256 hashes. Stock fresh reloads
matched uninterrupted x64sc at 64 instruction boundaries. The cumulative
selector takes that directory through `VICESHARP_C64_VIC_DRAW_VSF_DIR`.

`vic-draw-mock-r1` passed the ten independent raw-stock cases and rejected
210 wrong-field or missing-boundary controls before implementation.
`vic-draw-baseline-r1` failed all ten cases at the first sample. Preserving
the original draw state brought all ten starting samples into agreement.
In `vic-draw-bound-r1`, six continued cases exposed early guest palette
application at clock 3310, buffer clearing at the line wrap by 3340, and a
late vertical border latch at 15813. The three `FR-VIC-007` regressions
cover those first differences directly. `vic-draw-bound-r2` passed all
ten cases with zero failures or skips. Each sampled field matches at all
64 stock boundaries, and in-process rollback reproduces the same 64.
`vic-draw-adjacent-r1` passed 201 managed tests, eight stock sprite
continuations, eight stock light-pen continuations, and both 100,000-clock
PAL READY replays, all with zero failures or skips. The VIC-II inventory
row remains pending for the cumulative gate and independent review.

The C64 `FSDRIVE:0.0` filename workspace is a separate 256-byte buffer
and 16-bit cursor. The shipped pinned source is `serial/fsdrive.c:389-446`
(`serial/Makefile.am:25`). In `native-c64-fsdrive-stock-r3/receipt.json`,
all eight fresh stock reloads retained the original buffer and cursor.
The next KERNAL LISTEN, SECOND and two CIOUT calls advanced the idle,
partial, full, and spent cursors from 0, 4, 255, 0 to 1, 5, 255, 1.
The stock spent case overwrites only byte zero and retains the bytes
after it. The originals, fresh reloads and post-transfer snapshots
are all hashed in the receipt.

`fsdrive-mock-r1` passed all eight scripted cases with 40 rejected
negative controls. `fsdrive-baseline-r1` failed all eight original
bindings against the 17-byte managed buffer and zero cursor.
The bridge now populates the same 256-byte workspace used by the
managed KERNAL serial handler and rollback. All eight initial states
match. A separate registration bug kept the staged engine's serial
callback null after the board patched the KERNAL fetch view.
`FR-MOS6510-OP-JAM-IMP02-001/ac-live-board-rom-trap-binding` covers
that production construction order. `fsdrive-trap-gate-r1` recorded
the mock proof and the exact old JAM at $ED24. The callback fix passes
the focused unit binding, 129 other managed cases and both PAL READY
continuations in `fsdrive-adjacent-r1`.

`fsdrive-bound-r3` passes the spent cases on both PAL models. Six
cases still wait at KERNAL $EEA9 with no serial trap active, including
with a present virtual disk. The stock partial case enters $EEA9 at
clock 699, reads the two high serial bits as $C0 and reaches LISTEN
unit 8 at 888. See `native-c64-fsdrive-trace-r2/trace.stdout`. The current
fixed PA input mask holds DATA low. The pinned `iecbus/iecbus.c:212-224`
no-active-device callbacks reflect the two bits of the last fast IEC
host output. `c64/c64cia2.c:136-176,200-215` supplies inverted effective
PA output, compares effective pins before publication, and distinguishes
live stores from CIA undump. The two `native-c64-fsdrive-cia2-pins-r1-*`
stock captures each returned IEC bits $C0, $80, $40, $00, $00 at main
clocks 622, 636, 650, 664 and 678. The guest saved complete $DD00 reads
$C7, $97, $67, $37, $3F at $C000-$C004.

`TR-LOCKSTEP-VSF-001/ac-c64-native-cia2-fast-iec-loopback` covers those
readbacks and the latch across undump and rollback. The second stock
load in each `native-c64-fsdrive-cia2-pins-r2-*` process preserved the
prior IEC bits $00 at clock 610. `fast-iec-mock-r1` passed and rejected
six deliberate errors before implementation. The old fixed mask failed
both PAL cases in `fast-iec-baseline-r1`. The C64 board interface now
feeds the last fast output back to CIA2 in the virtual serial trap
profile and restores it independently on rollback. `fast-iec-bound-r1`
passed both stock pin cases and `fsdrive-bound-fast-iec-r1` passed all
eight original guest continuations and rollback, all with zero failures
or skips. `fast-iec-adjacent-r1` passed 145 managed tests, including the
coordinated CIA2 pin ordering, and both stock PAL READY runs, with zero
failures or skips. The cumulative C64 gate takes the stock filename windows from
`VICESHARP_C64_FSDRIVE_VSF_DIR` and the sibling pin capture directories
from `VICESHARP_C64_FAST_IEC_VSF_DIR`. The x64sc FSDRIVE row now records
its managed import. Cumulative acceptance remains open.

### Slice 4: Complete VIC-20 state transfer and 100,000-cycle xvic parity

The pinned xvic observer supplies 100,100 contiguous native gates from
100003 through 200102 after loading each published READY fixture. Both
open with the BEQ opcode at `$FDBA`, its operand at `$FDBB` and the
taken-branch dummy read at `$FDBC`. Raw traces and their hashes are
recorded in `xvic-ready-pal-observer-r1.receipt.json` and
`xvic-ready-ntsc-observer-r1.receipt.json` in the Phase E evidence.
The Linux native gate compares 100,000 restored cycles per model for
both the published READY snapshots and the combined cartridge, tape,
and disk checkpoints. The grouped VIC-20 run includes all four windows.

Tests first:

- `Vic20ViceSnapshotStateBridgeTests.TransfersEveryMandatoryManifestField`
- `Vic20ViceSnapshotCompatibilityTests.RestoredState_MatchesNativeFieldForField`
- `Vic20ViceSnapshotLockstepTests.RestoredCheckpoint_MatchesXvicFor100000Cycles`
- `Vic20ViceSnapshotTransactionTests.ApplyFailure_RestoresOriginalManagedState`
- `Vic20ViceSnapshotMediaTests.ExpansionCartridgeTapeAndDriveState_MatchManifest`

Planning gap to verify: no production VIC-20 bridge stages VIC-I, dual VIA, VIC audio, VIC-20 banking, cartridge, tape, and drive state.

Mock gate: fake xvic and VIC-20 adapters prove full field transfer, validation, VICE restore order, context-token revalidation, normal rollback, and rollback-failure faulting. Negative cases assert rejection of incomplete state, incorrect order, and stale context tokens. All mock tests pass before implementation; real xvic compatibility is required afterward.

Smallest change: add the VIC-20 adapter using shared state records and existing `ViceNative.Xvic` snapshot operations. Keep VIA shared and board wiring in the VIC-20 layer.

Validation:

```pwsh
.\build.ps1 NativeSnapshotCompatibilityTest --configuration Release --native-snapshot-through-slice 4
```

#### Remaining mandatory transfer batch

Payton directed the Phase E implementation pass to work through the full
set of 20 pending mappings before starting another test run. The module
rows are the inventory. The existing field evidence below is retained
while the common transfer and device gaps are addressed across the batch.

C64 stock reader order is pinned in `c64/c64-snapshot.c:121-136`.

- **C64**. The bridge copies physical RAM and restores the 6510 port. The
  public transaction handles the 1764 REC and selected drive cases. Optional
  C64ROM 0.0 now installs the live KERNAL, BASIC and character arrays exported
  after the stock load. A KERNAL restore rebuilds the board's separate trap
  view. Omission preserves the installed ROMs and rollback restores all three.
  `ac-c64-native-board-rom` covers both PAL variants. The
  `ac-c64-native-port-charge` cases check separate bit 6 and bit 7 charge
  flags and deadlines, saved output history, physical RAM and rollback.
  Other cartridge devices still need evidence.
- **CIA1**. Existing typed projections cover timers, interrupt pipeline,
  TOD, serial, Port B and input. Reconcile every remaining saved field with
  `core/ciacore.c` and preserve CIA1 FLAG interactions with TAPEPORT.
  `ac-c64-native-cia-cnt-input` adds the saved CNT input level and an
  in-process rollback assertion independently of the held SP and CNT output.
- **CIA2**. Existing typed projections cover timers, interrupt pipeline,
  TOD, serial, Port B and NMI ownership. Keep the independent virtual IEC
  latch and true-drive outputs through native apply and rollback.
  CIA2 shares the new CNT transfer. Pinned `iecbus_cpu_undump` does not
  assign the no-drive fast latch. Keep `ac-c64-native-cia2-fast-iec-loopback`
  on that latch and apply the separate true-drive outputs through the IEC rig.
- **SID**. The paused reSID export and live latch/voice restore exist.
  The runtime now reads the effective SID model after the stock snapshot
  load and checks it against the live single chip before board mutation.
  `ac-c64-native-resid-model-boundary` covers mismatched configurations.
  Pinned `resid/sid.cc:419-458` restores the filter register and mask
  inputs. Analog filter integrators and the host sample history are outside
  those persisted fields. Remaining audio continuation evidence is open.
- **VIC-II**. Existing focused evidence covers raster IRQ, collisions,
  sprite, light pen and the draw pipeline. The actual bad-line Y comparator
  now comes from saved `ysmooth` independently of the control and delayed
  control bytes. `ac-c64-native-vic-vertical-scroll` covers both PAL variants
  and rollback. Compare the remaining imported banks and cycle-visible fields.
- **MEMHACKS**. The native reader selects None, C64 256K, Plus60K, or
  Plus256K in `c64/c64-memory-hacks.c:211-269`. The pinned runtime now
  exports each active device's complete RAM and live register decoder.
  It keeps the logical video selector separate from the actual PHI1 and
  PHI2 RAM pointers. Plus256K undump can leave the pointers on base C64
  RAM even with a nonzero saved selector. `ac-c64-native-memhacks-readout`
  covers all three device types. The C64 native transaction now installs
  the selected CPU backing, I/O decoder and actual VIC-II pointers, and
  retains the prior expansion for rollback. The board uses the banked
  backings below the PLA and leaves compatible ROM and I/O paths in place.
  `ac-c64-native-memhacks-board-map` covers the live effects. Both
  regressions ran in the grouped Linux selection below.
- **TAPEPORT**. Empty delayed stop has production evidence. The mounted
  PLAY implementation is staged for the batch. Stock keeps the cutoff
  pending until the read callback, whereas native TAP reattachment clears
  that deadline. Preserve both outcomes and finish the remaining selectors
  and transport modes against the pinned reader. The selected C2N now
  retains the independent active flag and the saved WRITE clock and edge.
  Its board pin writes the VICE RECORD interval to the mounted TAP while
  keeping header fields intact. `ac-native-tape-record-write-pin` covers the
  exact short and overflow encodings on both machine families.
  The grouped replay retains the earlier empty motor alarm, rewinds the
  original mounted TAP cursor on rollback, and samples CIA1 FLAG at the
  stock snapshot boundary. Live v1 decoding uses the saved zero-gap
  delay and leaves a truncated extension unconsumed.
- **JOYPORT1**. The native export already supplies effective digital input.
  Preserve whether `JOYPORT0` selected None or a joystick and reconcile
  the registered device selectors with the owning payloads.
- **JOYPORT2**. Use the same transfer for `JOYPORT1`. Independently
  restore each port and keep the stock digital-state reader behavior.
- **USERPORT**. The native reader restores both the active flag and
  device ID before invoking the device callback
  (`userport/userport.c:1126-1168`). Map those fields and the supported
  device payloads to the registered machine. The C64 and VIC-20 now use
  a shared port binding for active and inactive None. It gates physical
  reads and writes and retains the prior selection for rollback.
  `ac-native-userport-selection` maps that case to both board bindings.
  Other native device payloads remain open.

VIC-20 uses the order in `vic20/vic20-snapshot.c:129-140`. Its ten rows
share a public apply and rollback route. The VIC-20 reader stages a private xvic lease with
the same staging code used for C64. It exports MAINCPU, physical RAM,
the VIC-I core pipeline and both VIA contexts. It also carries the
VIC20MEM banking and bus latches, the shared FSDRIVE filename workspace,
keyboard row and reverse-column words, and the TAPEPORT, JOYPORT and
USERPORT selectors. Native linking verified all three new xvic export
symbols. The linked-library receipt is
`native-snapshot-xvic-batch-r1.runtimes.json`. The r2 relink adds the
loaded controller selector and its effective digital input, with receipt
`native-snapshot-xvic-batch-r2.runtimes.json`. The r3 relink adds the
shared Datasette transport and selector export to xvic, with receipt
`native-snapshot-xvic-batch-r3.runtimes.json`. The managed
board transfer applies the CPU boundary, installed RAM, color RAM, bus
latches, both VIA timer and port checkpoints, keyboard and joystick inputs,
supported Datasette state, and the noninterlaced VIC-I raster and audio
restart. It captures those same live fields for rollback. Interlacing,
the broader VIA modes and interrupt states, remaining device payloads
and batch test execution remain pending.
Both retained READY VSFs contain `DRIVE8` with `has_tde=1`,
`has_drives=1` and type 1540, plus `DRIVECPU0` 1.3. The public
READY path therefore needs the shared drive's CPU, VIAs and mechanism
in an IEC coordinator with VIC-20 host wiring and the 1540 DOS ROM.
The paused xvic export reuses the drive CPU, VIA and rotation reader
with the same ABI as x64sc. `TR-LOCKSTEP-VSF-001/ac-vic20-native-1540-export`
records both stock drive clocks and the shared drive checkpoint fields.
Relink r6 provides all five shared native drive symbols. The true-drive
session option now uses the VIC-20 profile's DOS ROM and the shared
coordinator. In the VIC-20 board path, VIA1 ORA reads, effective PA7
writes and changed VIA2 PCR writes synchronize at the source clock.
`ac-vic20-true-drive-iec` records pin mapping, ordering and the side-effect-free
peek. The public path now stages the matching xvic model and its exact
IEC pulls from relink r7. It applies supported READY state through the
existing snapshot transaction, with rollback for the host, drive, clock
schedule and IEC endpoint ownership. `ac-vic20-native-public-ready-restore`
records that boundary for PAL and NTSC. Public cases await the batch run.

- **MAINCPU**. Reuse shared MOS6502 architectural, opcode-boundary,
  interrupt and clock state with VIC-20-specific wiring.
  Active VIA2 IRQ now admits the stock IK_IRQPEND bit alongside IK_IRQ.
  The saved released IRQ keeps the original exclusive fetch deadline.
  The saved VIA1 NMI edge survives release of the physical pin and respects
  the extra branch delay and BRK guard before the shared seven-clock entry.
  `ac-vic20-native-maincpu-released-irq` and
  `ac-vic20-native-maincpu-pending-nmi` cover pending state and rollback.
  The original PAL and NTSC fixtures both have IK_TRAP with no callback
  in the VSF. `ac-vic20-native-maincpu-empty-trap` covers resuming those
  files after the stock empty host-trap dispatch.
  IRQ-to-NMI redirection during stack entry now shares the BRK vector
  arbitration. A pinned PAL and NTSC paired-timer capture confirms the
  first vector read selects NMI with two elapsed clocks and IRQ with one.
  The ordered IRQ stack writes are unchanged. The managed board checks
  also verify I at vector low and whether the pending edge was consumed.
  See TR-SYSTEM-CORE-001/ac-vic20-irq-nmi-vector-redirection.
- **VIC20**. Map physical RAM blocks, banking, optional ROM and cartridge
  state from `vic20/vic20memsnapshot.c` to the existing memory and expansion
  port implementation. The paused xvic export carries the loaded KERNAL,
  BASIC and character ROMs when VIC20ROM is present. The transaction
  installs those images in the live CPU and VIC-I overlays and restores
  the original images on rollback. `TR-LOCKSTEP-VSF-001/ac-vic20-native-board-rom`
  records the source-derived behavior. The paused export also retains the
  translated KERNAL image separately from the saved data ROM. Both packed
  and scalar fetch use that image, and rollback restores the prior view.
  The pinned differentiated PAL and NTSC fixture reads $08 and fetches $F7
  at $FFE0. See TR-LOCKSTEP-VSF-001/ac-vic20-native-kernal-fetch-rom.
  The public path installs the raw generic ROM
  layouts BLK5, BLK1+BLK2 and BLK1+BLK2+BLK3 through the existing block port,
  with read-only media publication and rollback.
  `ac-vic20-native-standard-cart` covers those layouts. Generic RAM,
  other ROM combinations and active cartridge devices remain open.
- **VIC-I**. Export and apply the saved raster, fetch and video pipeline
  together with VIC audio at the same clock. The VIC-I now reads the
  board's physical video map and retains its independent open-bus latches.
  `FR-VIC20-002/ac-vici-fetch-physical-open-bus` covers matrix and glyph
  fetches on both standards, including installed CPU RAM invisible to VIC-I.
  Relink r4 adds the live fetch cursor, screen byte, horizontal flip-flop
  bounds, frame origin, light-pen latches and loaded geometry. The managed
  transfer installs the supported noninterlaced checkpoint, crops the active
  saved draw field and restarts sound from the undumped registers. The
  preflight checks both draw-field lengths before calling stock xvic.
  `FR-VIC20-001/ac-vici-light-pen-latches` covers independent coordinate
  reads, snapshot application and rollback. VIA1 now drives the pen from
  effective PA5 on both PRA addresses and DDRA. The stock joystick's
  unshifted bit 5 stays high even when its mapped Fire input is active.
  `FR-VIC20-001/ac-vici-via1-pa5-pen-schedule` covers both standards.
  The restored VIC-I uses the stock NTSC effective field height, including
  the first rollover after a fresh load, and PAL stays noninterlaced.
  The public restore retains both padded interlaced banks and the independent
  raster cursor, serialized selector, and actual write bank. Pinned NTSC
  writes bank one after serializing selector zero, then switches the write
  pointer at a later canvas refresh. At the first resumed unblanked line, the
  unpainted span retains its prior pixels. The native case compares complete
  bank hashes at clocks 39,000, 56,001 and 70,101 and verifies rollback.
  See TR-LOCKSTEP-VSF-001/ac-vic20-native-draw-banks and
  FR-VIC20-001/ac-vici-native-unpainted-raster-span.
- **VIA1**. Reuse the MOS6522 representation and restore VIA1 timers,
  latches, shift state and IRQ delivery over the VIC-20 board wiring.
  The shared projection now carries active 16-bit Timer 2 through both
  low-byte alarm stages. The board clock dispatches those alarms after
  the CPU bus transfer. `FR-VIA-001/ac-t2-native-cascaded-underflow`
  records the stock reader's separate reschedule from the saved $00FF
  position. The same projection serves the 1541.
- **VIA2**. Apply the same MOS6522 transfer to the second chip with its
  distinct keyboard, tape and interrupt connections. The import carries
  both raw input latch bytes. The pinned build has input latching
  disabled, so port accesses use the current pins and acknowledge the
  associated interrupt flags per `FR-VIA-003/ac-native-port-flag-acknowledge`.
  The native projection also carries active shift half-phases, CB pin
  levels and both shift alarm clocks. `FR-VIA-002/ac-native-shift-half-phase`
  covers the PHI2 and Timer 2 paths, including the free-running mode's
  wrap with no shift IRQ. The grouped run covers these states on the
  shared chip and exercises the separate board wiring.
- **FSDRIVE**. The stopped VIC-20 apply now imports the shared filename
  workspace between VIA2 and TAPEPORT and retains the serial checkpoint for
  rollback. The board supplies the pinned VIC-20 KERNAL signatures and
  resume address to the shared serial server. Mounted virtual media uses
  that same server. `TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename`
  records the short and saturated cursors, retained bytes beyond the cursor
  and unchanged channel state. The PAL and NTSC cases await the batch run.
- **TAPEPORT**. Apply the shared transport state and route the relevant
  sense, motor and flux changes through the proper VIC-20 VIA lines. The
  VIC-20 board now supplies VIA1 PA6 sense and the changed-PCR motor
  callback, and it routes the shared READ alarm to VIA2 falling CA1.
  `FR-RUNTIME-TAPE-002/ac-vic20-pcr-motor-and-ca1` follows
  `vic20/vic20via1.c:187-203,223-250` and
  `vic20/vic20datasette.c:37-57`. It exercises the $08/$0A PCR changes,
  the delayed stop and cancellation, DDR masking, and the separate falling
  pulse. The staged xvic read carries the loaded TAP or empty transport,
  selector and motor alarm through the same ABI as x64sc. Both machines
  use the same preflight and transport apply. The internal VIC-20 apply
  retains the prior tape stream and scheduler for rollback. Public
  session publication is wired for supported transport. VIA2 PB3 now
  reaches the shared RECORD path and retains active and inactive C2N
  selections. Other device selectors and transport modes remain pending.
- **KEYBOARD**. Transfer the native matrix through the registered input
  device and verify its effective VIA readback after apply. The managed
  transfer checks the stock row and column representations agree.
  `FR-VIC20-004` criterion `ac-via2-joy-right-selects-column-seven`
  records the source-derived behavior when Right selects column 7. The
  staged PAL and NTSC cases also compare the saved input matrix and VIA
  readback and verify the previous keyboard state returns on rollback.
- **JOYPORT1**. Map the native device selector and digital input to the
  VIC-20 control port without duplicating C64 board wiring. The detached
  state keeps None or the standard joystick independently from the
  loaded digital bits and applies them together to VIA1 and VIA2. Other
  registered devices and analog pot continuation remain open.
- **USERPORT**. Reuse the selector payload interpretation and bind the
  selected device to VIC-20-specific lines. The shared port binding
  holds active/inactive None for VIA1 and rolls back the previous
  selection. Other device payloads remain open.

The first implementation pass covered all 20 rows before test execution.
The Linux source-derived regression selection ran 17 methods across the
two PAL C64 variants and VIC-20 PAL and NTSC. Its third run recorded 43
passed, zero failed and zero skipped. The TRX is
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/native-source-batch-r3-ViceSharp.TestHarness.native-batch.trx`.
Earlier runs exposed the xvic empty host trap, a C64 test bank that hid
the character ROM, missing TRX entries with buffered native output, and
a test fixture that counted backward through unused CIA trailing bytes.
The grouped rerun used the stock CIA field offsets, line-buffered
output and an exact count of 43. A fourth run repeated those cases and
added two C64 processor-port and seven shared VIA cases. It executed and
passed all 52 cases with zero failures, skips or aborts. Its TRX is
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/native-source-batch-r4-ViceSharp.TestHarness.native-batch.trx`,
SHA-256 `68525AE655D15901BE17EF9A2721D3E7079D730CF44ED99F95B3D2EA1F77E449`.
The next run expanded the same group to 69 cases and identified seven
failures in tape continuation. The empty pulse path replaced the startup
alarm early, rollback retained the advanced reader cursor, and the FLAG
probe sampled before the MOS6526A snapshot-time acknowledgement. After
the three corrections, the entire group ran again with 69 passed, zero
failed, zero skipped and zero aborted. Its TRX is
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/native-source-batch-r6-ViceSharp.TestHarness.native-batch.trx`,
SHA-256 `8CA960FE450F9C99CF32CCFD552F01721B9EE2900C277EDBA25C84E98DA9C0C8`.
After the source-derived opcode suite passed, the seventh run repeated
all 69 cases and added the two public C64 READY comparisons. It passed
all 71 cases with zero failed, skipped or aborted. Each PAL C64 variant
matched 200,000 half-cycle records over 100,000 resumed clocks.
`TestResults/phase-e-entry-20261124T141258/reu1764-20261126T135013/native-source-batch-r7-ViceSharp.TestHarness.native-batch.trx`
has SHA-256 `7AD82CA246A1AF35CFE9661B382E5AD63A761AAC36052073CACBA3E4BE704903`.
The eighth run repeated those 71 cases and added the mounted 1541
public restore and its negative control. All 73 ran and passed. The
mounted run compared the saved clocks, every archived track, the empty
runtime suffix and all twelve stock VIA2 accesses. The retained
`native-source-batch-r8-ViceSharp.TestHarness.native-batch.trx` in the
same evidence directory has SHA-256
`E92A6F7CB1C44491C76460C46B296EB98FB6198845448CC0F1739D802B0CF27A`.
The next full affected selection ran all 87 cases. Four cases compared
the fresh-drive rotation expectations with a VICE process that had
already loaded other drive fixtures. Pinned VICE retains rotation state
between loads. Both VIC-20 standards omitted the first taken-branch
dummy read at 100,005. The R9 TRX hash is
`005B419914572BA0FAAE020B9CC6E32E42FA6CF0550449A8AB211006460C0952`.
The VIC-20 builder now uses the existing source-clocked MOS6502 branch
sequence shared with the drive. The subsequent 83-case grouped run
passed with zero failures, skips and aborts. Both restored VIC-20 boards
made the exact seven observed KERNAL reads. The retained
`native-source-batch-r10-ViceSharp.TestHarness.native-batch.trx` hash is
`CB688D538C7603EC18EBAC20F2B8D34B7DAAA47F20A1F87A56842E4372D50084`.
The next cumulative C64 run exercised all four history-sensitive
rotation cases in separate processes and each passed. The unchanged
expectations include clock, latch, accumulator and circuit state.
Outstanding transfer cases, the cumulative Slice 3/4 gates, Slice 5
native writing and independent review remain open.

### Slice 5: Write native VSF from managed C64 and VIC-20 state

Tests first:

- `C64NativeViceSnapshotWriteTests.ManagedState_WritesVsfAcceptedByX64Sc`
- `Vic20NativeViceSnapshotWriteTests.ManagedState_WritesVsfAcceptedByXvic`
- `NativeViceSnapshotWriteTests.ImportFailure_DoesNotEmitArtifact`
- `NativeViceSnapshotWriteTests.CancellationDuringNativeWrite_DiscardsTemporaryArtifact`
- `NativeViceSnapshotWriteTests.CaptureLock_IsReleasedBeforeNativeAcquisition`

Planning gap to verify: native `WriteSnapshot` exists, but complete managed-to-native import does not.

Mock gate: fake native instances record every imported manifest field and prove `WriteSnapshot` is called only after complete import, that the session lock is released before native acquisition, and that cancellation/failure removes temporary artifacts and emits no payload. Negative tests assert detection of omitted fields, early writes, held locks, and leaked artifacts. All mock tests pass before implementation; both real native-load assertions must pass at the implementation exit.

Smallest change: add reverse state transfer through the same adapters and let native VICE serialize `.vsf`. Do not add a second container writer.

Validation:

```pwsh
.\build.ps1 NativeSnapshotCompatibilityTest --configuration Release --native-snapshot-through-slice 5
```

### Slice 6: Make native VSF the canonical product snapshot format

Tests first:

- `SnapshotServiceNativeViceTests.DefaultCapture_ReturnsViceWrittenVsf`
- `SnapshotServiceNativeViceTests.RestoreNative_UsesProductionBridge`
- `SnapshotServiceNativeViceTests.NativeFailure_NeverFallsBackToLegacyFormat`
- `SnapshotServiceNativeViceTests.LegacyImport_IsExplicitAndCannotBecomeSaveDefault`
- `GrpcSnapshotNativeViceTests.ImportLegacySnapshot_RpcUsesExistingRestoreMessages`
- `DesktopSnapshotNativeViceTests.FileQuickAndNamedSlots_UseNativeVsf`
- `DesktopSnapshotNativeViceTests.QuickAndTenNamedSlots_UseAtomicLocalVsfFiles`
- `SnapshotServiceNativeViceTests.UnsupportedHost_ReturnsUnavailableWithoutLegacyFallback`
- `GrpcSnapshotNativeViceTests.DefaultCapture_PreservesNativeFormatCycleAndPayload`
- `NativeViceSnapshotPackagingTests.WinX64Publish_ContainsNativeRuntimeAndViceLicense`
- `NativeViceSnapshotPackagingTests.WinX64Publish_ContainsNoRomImages`
- `NativeViceSnapshotInstalledSmokeTests.DefaultC64AndVic20CaptureRestore_UsesVsf`

Planning gap to verify: the host, desktop commands, and slots expose or default to proprietary formats.

Mock gate: fake bridge tests canonical default dispatch, file and slot routing, explicit legacy import isolation, cancellation, missing runtime components, wrong machine, unsupported RID, and no fallback. Valid mock data is accepted and deliberately incorrect dispatch or fallback data is rejected. A synthetic publish directory proves the package-content validator accepts the valid package and rejects each missing DLL/license and any bundled ROM. All mock tests pass before implementation; real publish and installed-app evidence is required afterward.

Smallest change: replace proprietary default capture and restore routing with canonical `vice.native.vsf`, add the locked protocol RPC, route the specified Avalonia file and slot commands through the same service, isolate any retained legacy reader behind explicit import, and package native x64sc/xvic runtime components for the supported desktop target. Do not modify UWP or Xbox source, commands, packages, deployment targets, or tests; unsupported hosts receive the locked unavailable result from the shared service.

Packaging is locked to the repository's current MSI RID, `win-x64`, for this plan. New local Nuke target `BuildNativeSnapshotRuntime` builds both pinned snapshot runtime libraries and verifies their recursive PE import closure but does not write into the publish directory. Inside `PublishMsi`, immediately after its existing `DotNetPublish` call and before pruning or WiX harvest, `StageNativeSnapshotRuntime(AvaloniaPublishDir)` copies the verified loose files beside `ViceSharp.Avalonia.exe`: `vice_x64.dll`, `vice_xvic.dll`, `libstdc++-6.dll`, `libgcc_s_seh-1.dll`, `libwinpthread-1.dll`, and `zlib1.dll`. Because staging occurs after single-file publish, these six files remain external and cannot be overwritten or absorbed by `IncludeNativeLibrariesForSelfExtract`. `libiconv-2.dll` is not staged unless a future rebuilt PE import closure proves it is required. The validator recursively walks imports, permits only the documented Windows system DLL allowlist outside the staged set, and fails on every missing, extra, or unresolved non-system import. The same post-publish step stages VICE GPL/copyright/source-offer material under `licenses/VICE/` with the pinned commit and upstream source URL.

No copyrighted ROM is bundled. Runtime capability uses the existing ViceSharp ROM acquisition/configuration path; absent or hash-mismatched C64/VIC-20 ROMs return `NativeRuntimeUnavailable` with a direct local remediation message. Any RID other than `win-x64` fails the native-snapshot packaging target with an explicit unsupported-target diagnostic; it is never silently presented as native-VSF capable. The separate open `PLAN-RASPBIAN-001` owns future ARM Linux/Raspbian packaging.

Package proof has two levels: inspect the publish directory and harvested MSI content for the exact runtime/license set and ROM exclusion; then run `PublishMsi`, `InstallMsi`, and a local installed-app smoke that exercises default capture and restore for one C64 and one VIC-20 session, verifies `SnapshotDto.Format == "vice.native.vsf"`, VSF magic/machine identity, and successful restore. Installation is a local gate and may require the normal UAC elevation already implemented by `InstallMsi`.

Validation:

```pwsh
.\build.ps1 NativeSnapshotCompatibilityTest --configuration Release --native-snapshot-through-slice 6
.\build.ps1 PublishMsi --configuration Release --msi-runtime-identifier win-x64
.\build.ps1 InstallMsi --configuration Release --msi-runtime-identifier win-x64
.\build.ps1 NativeSnapshotInstalledSmoke --configuration Release
```

### Slice 7: Bidirectional round trip, corruption matrix, and final gates

Tests first:

- `NativeViceSnapshotRoundTripTests.X64ScToManagedToX64Sc_PreservesStateAndContinuation`
- `NativeViceSnapshotRoundTripTests.XvicToManagedToXvic_PreservesStateAndContinuation`
- `NativeViceSnapshotRoundTripTests.ManagedC64ToX64ScToManaged_PreservesStateAndContinuation`
- `NativeViceSnapshotRoundTripTests.ManagedVic20ToXvicToManaged_PreservesStateAndContinuation`
- `NativeViceSnapshotNegativeTests.InvalidVsf_NeverMutatesManagedMachine`
- `NativeViceSnapshotNegativeTests.DuplicateMandatoryModule_IsRejectedBeforeNativeRead`
- `NativeViceSnapshotNegativeTests.StructurallyValidPayloadCorruption_IsDelegatedToNativeVice`
- `NativeViceSnapshotTransactionTests.SessionChangedBeforeApply_IsRejectedWithoutMutation`

Required coverage: all four round trips, the envelope-validation matrix, session-generation revalidation, and rollback/native-import failure behavior. Validate the unit-test contracts against mocks before final implementation; do not require failing integration tests as a gate.

Mock gate: a fake envelope validator/native factory/lease/adapter runs valid round-trip data and the complete failure matrix. Tests prove exact error-code mapping, zero mutation before apply, rollback behavior after apply starts, faulted-session behavior after rollback failure, no legacy fallback, no artifact on save failure, and optional-unknown-module pass-through. Negative tests assert detection of deliberately incorrect results or side effects. All mock tests pass before implementation; all four real round trips remain mandatory afterward.

Negative matrix: wrong machine; unsupported container or mandatory module version; manifest-invalid, missing, or duplicate mandatory module; truncated header or module; invalid or oversized length; trailing data; native read failure; state export, context revalidation, managed validation, apply, rollback, managed-to-native import, or native write failure. Arbitrary payload corruption is required to fail only when the envelope validator or native VICE detects it.

Smallest change: close only exposed gaps and add no second owner or duplicate definition for the Slice 1 `NativeSnapshotCompatibilityTest` target.

Validation:

```pwsh
.\build.ps1 Compile
.\build.ps1 Test
.\build.ps1 NativeSnapshotCompatibilityTest --configuration Release --native-snapshot-through-slice 7
.\tools\check_requirement_traceability.ps1
git diff --check
```

Every command must exit 0. Every executed test command in this gate, including the broad repository `Test` regression and the acceptance-bearing `Category=NativeViceSnapshot` compatibility target, must report zero failed, zero skipped, and zero aborted tests. Focused deterministic/lockstep cases are part of the compatibility target, not a substitute for the full regression command. Pre-existing failures or skips remain blockers; reporting them does not waive them or make this gate pass. Retain TRX, diagnostic logs, snapshot hashes, first-divergence reports, native output, and binary hashes.

## Final hostile validation

The next designated local reviewer attacks every AC in the six current and recovered VSF requirements, preservation of existing managed support, native VSF as the canonical default across public and desktop paths, explicit isolation of any legacy importer, complete C64 and VIC-20 transfer, native load and save, 100,000-cycle x64sc/xvic lockstep, transactionality, bounded native acquisition, cancellation, corruption limits, fixture provenance, installed packaging, workspace rules, BDPv4 phase order, and every claimed done state. No cloud runner, hosted agent, web reviewer, or remote CI is used. The launch has no turn cap or artificial time limit.

## Approval boundary

This plan restores the day-one native VSF snapshot contract while preserving recovered legacy requirements. The change is intentionally breaking relative to the current divergent proprietary default. D5 authorizes Gate 0 and Slices 1 to 5 on the lockstep path. Each later slice requires the preceding gates and retained evidence. Slices 6 and 7 belong to product completion.
