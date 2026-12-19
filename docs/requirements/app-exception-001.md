# APP-EXCEPTION-001 requirements

QBrain is authoritative. This local projection contains the nine current records read from QBrain on 2026-11-26 and supports the repository’s Markdown ID audit. Acceptance state remains in QBrain. The [mock qualification](../receipts/app-exception/Mock-Gate.md) records criterion mappings. The [runtime receipt](../receipts/app-exception/Runtime-Validation.md) records execution evidence.

## Handle exceptions at application exit boundaries

**ID:** FR-APP-EXCEPTION-001

Cover managed unhandled-exception boundaries of supported ViceSharp application entry points and owned execution paths.

- `boundary-coverage` Every inventoried supported entry point and managed startup, UI, owned worker or asynchronous callback, and shutdown boundary either routes to an owner that handles the fault or an installed terminal observer, according to the platform contract.
- `terminal-disposition` A terminating runtime notification or a fault with no safe recovery goes through the applicable failure or shutdown path without resuming the affected operation.
- `normal-lifecycle` Successful execution and expected cancellation retain their existing behavior and do not report an unhandled failure.
- `desktop-state-config` When `VICESHARP_DESKTOP_STATE_DIR` is relative, the desktop entry point reports that the variable requires an absolute directory path and returns exit code 2 before initializing the desktop, without an unhandled runtime exception.

## Recover ViceSharp from locally contained failures

**ID:** FR-APP-EXCEPTION-002

Attempt application recovery when a supported boundary can restore a known usable state without using faulted state.

- `recover-safe` For an eligible failure, the boundary owner attempts its supported recovery and the application continues only after that path returns a usable state.
- `contain-damaged-state` Prevent further use of the faulted operation or session state. Preserve unrelated healthy state where the owner can isolate the failure.
- `recover-failure` When recovery is unavailable or fails, leave the affected operation, session, or application stopped at the scope of the failure.

## Log unhandled exceptions through ILogger

**ID:** FR-APP-EXCEPTION-003

Report the exception and its disposition using the application logging abstraction on recoverable and fatal paths.

- `record-exception-and-context` Pass the original Exception object to ILogger together with an identifiable boundary and disposition so the failure, stack, and recovery or termination outcome are diagnosable.
- `log-before-exit` Make a best-effort fatal log attempt before application-owned exit whenever managed execution and a logger remain available.
- `logging-failure-safe` Logging failure does not replace the original exception, trigger recursive reporting, or block the required recovery or exit path.

## Exception boundary inventory, registration, and disposition tests

**ID:** TEST-APP-EXCEPTION-001

Verify supported app coverage, owner wiring, notification semantics, and normal-path preservation.

- `inventory-and-limitations` Audit supported entry points and boundary inventory against source. A removed binding or unclassified boundary fails the check; document runtime-only limitations Covers FR-APP-EXCEPTION-001/boundary-coverage, TR-APP-EXCEPTION-001/inventory, TR-APP-EXCEPTION-001/coverage-limit.
- `registration-and-task-owner` Inject startup and owned asynchronous work failures. Verify once-only observer registration and timely observation. Reject missing or duplicate registration and a dropped task failure Covers TR-APP-EXCEPTION-001/registration-lifecycle, TR-APP-EXCEPTION-001/observe-on-owner.
- `terminal-and-unobserved` Simulate dispatcher, unobserved-task, and CLR terminating notifications. Reject attempted continuation of terminal state or an unconditional framework handled flag. Use a child process for real terminating probes Covers FR-APP-EXCEPTION-001/terminal-disposition, TR-APP-EXCEPTION-001/notification-semantics.
- `success-and-cancel` Exercise successful paths and expected cancellation. Reject an injected unhandled-fault record or a changed normal result Covers FR-APP-EXCEPTION-001/normal-lifecycle.
- `desktop-state-config` Qualify the wrong exit, missing diagnostic and unhandled-exception controls, then launch ViceSharp.Avalonia with a relative `VICESHARP_DESKTOP_STATE_DIR` and verify exit code 2, the actionable diagnostic and no unhandled runtime exception. Covers FR-APP-EXCEPTION-001/desktop-state-config.

## Exception recovery and containment tests

**ID:** TEST-APP-EXCEPTION-002

Prove one bounded recovery attempt, state isolation, and failure disposition.

- `recover-eligible` Inject an eligible fault with one successful owner recovery. Reject zero or repeated attempts and resumption before recovery completes Covers FR-APP-EXCEPTION-002/recover-safe, TR-APP-EXCEPTION-002/bounded-owner-recovery.
- `fault-isolation` Inject a faulted and a healthy independent session where supported. Reject reuse of the faulted state and changes to the unrelated healthy state Covers FR-APP-EXCEPTION-002/contain-damaged-state, TR-APP-EXCEPTION-002/isolate-before-resume.
- `unsafe-and-recovery-failed` Inject an unsafe fault and a recoverable fault whose recovery fails. Reject continuation and verify the boundary-appropriate stop or fail result with the original cause Covers FR-APP-EXCEPTION-002/recover-failure, TR-APP-EXCEPTION-002/terminal-on-unknown-or-failure.
- `secondary-failure` Inject a cleanup or recovery exception after the primary fault. Reject loss or replacement of the primary exception and verify both are distinguishable Covers TR-APP-EXCEPTION-002/secondary-faults.

## ILogger exception reporting and fault isolation tests

**ID:** TEST-APP-EXCEPTION-003

Verify original exception objects, severity, context, reporting order and safe behavior under provider failure.

- `record-content-and-context` Capture ILogger calls from recoverable and fatal paths. Reject absent or substituted exception objects, incorrect severity or missing context, and inclusion of a planted secret or payload in the added structured context Covers FR-APP-EXCEPTION-003/record-exception-and-context, TR-APP-EXCEPTION-003/log-contract, TR-APP-EXCEPTION-003/safe-context.
- `duplicate-incident` Deliver one incident through local and global notification paths. Reject multiple primary records and verify distinct incidents or secondary failures are retained Covers TR-APP-EXCEPTION-003/primary-fault-ownership.
- `log-before-disposal` Inject startup and terminal failures with an available logger. Reject disposal or exit before the primary log attempt and an unbounded finalization wait Covers FR-APP-EXCEPTION-003/log-before-exit, TR-APP-EXCEPTION-003/early-and-terminal.
- `provider-failure` Use a throwing logging provider. Reject recursive reporting, masking of the original fault, and failure to reach the appropriate disposition Covers FR-APP-EXCEPTION-003/logging-failure-safe, TR-APP-EXCEPTION-003/provider-fault.

## Register and inventory managed exception boundaries

**ID:** TR-APP-EXCEPTION-001

Define runtime-owned and application-owned exception boundaries for supported heads. Document source, ownership, registration timing, and permitted disposition for each.

- `inventory` Record every supported app entry point and each applicable startup, lifetime, UI dispatcher, managed worker, owned async task or callback, and shutdown exit boundary. Name its local owner or runtime observer and platform exclusions.
- `registration-lifecycle` Initialize a usable ILogger before application-owned fallible startup where feasible. Register global observers once per lifetime or process as required, with cleanup or process-lifetime ownership documented.
- `notification-semantics` AppDomain terminating notifications are log-only. An unobserved task notification is not evidence of process termination or permission to resume a faulted task. Framework handled flags follow the owning boundary's confirmed disposition.
- `observe-on-owner` Observe or await owned background work at its boundary so failure is reported when it occurs.
- `coverage-limit` Record failures that bypass managed notification or logger availability as runtime limitations, including process kill and native fail-fast.

## Bound recovery to the owner of the fault

**ID:** TR-APP-EXCEPTION-002

Use the existing lifecycle and state transitions to attempt recovery for explicitly identified, recoverable failure cases.

- `bounded-owner-recovery` Only an owner with an explicit supported recovery path may attempt it. Attempt recovery at most once per handled fault, with no retry loop or wait on a faulted worker or task.
- `isolate-before-resume` Stop or detach faulted work before reusing the owner. Resume only after recovery returns verified usable state. Preserve healthy independent sessions where isolation is supported.
- `terminal-on-unknown-or-failure` An unknown, terminal, or failed recovery follows the appropriate existing failed-operation, stopped-session, or orderly-shutdown path. Preserve the original failure and the existing exit semantics.
- `secondary-faults` Capture recovery or cleanup failures separately without replacing the initiating exception.

## Report structured faults through the ILogger pipeline

**ID:** TR-APP-EXCEPTION-003

Provide a consistent ILogger record across exception sources and retain useful details during startup and orderly exit.

- `log-contract` Use the original exception object, stable event or category, app host or boundary, and recovery or termination disposition. Recoverable faults use Error and fatal faults use Critical.
- `primary-fault-ownership` The owning report path emits one primary record when the same incident reaches both local and global paths. Separate independent or secondary failures remain visible.
- `safe-context` Use approved structured context. Exclude added credentials and sensitive payloads.
- `early-and-terminal` Use the available ILogger pipeline during startup and shutdown. On application-owned terminal paths, attempt the log before disposing owned logging resources. Bound any best-effort finalization.
- `provider-fault` Guard the reporting path against sink or provider failure so no recursive logging or blocked exit occurs.

