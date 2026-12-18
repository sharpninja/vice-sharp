namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01/ac-03. Failures found while validating and staging a VSF.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-01/ac-03. Give the error register its own source file and preserve every ordinal.</remarks>
public enum ViceSnapshotErrorCode
{
    WrongMachine,
    UnsupportedContainerVersion,
    UnsupportedModuleVersion,
    MissingMandatoryModule,
    DuplicateMandatoryModule,
    InvalidLength,
    TrailingData,
    StateExportFailed,
    ManagedValidationFailed,
    NativeRuntimeUnavailable,
    NativeBusy,
    UnsupportedModel,
    NativeReadFailed,
    SessionChanged,
    ManagedApplyFailed,
    RollbackFailed
}
