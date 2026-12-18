namespace ViceSharp.Avalonia.Persistence;

/// <summary>
/// Snapshot of UI state persisted between runs in <c>vice-sharp.ini</c>. The two
/// "on exit" toggles gate BOTH saving and restoring: <see cref="Settings"/> is
/// non-null only when <see cref="SaveSettingsOnExit"/> was enabled at the last
/// save, and <see cref="Transient"/> only when <see cref="SaveTransientValuesOnExit"/>
/// was. That way disabling a toggle takes effect immediately on the next launch
/// even if stale keys remain in the file.
/// </summary>
/// <remarks>2026-12-12, FR-CFG-001 ac-01. Mechanical analyzer repair retains declarations, defaults, existing await context and operation order; no acceptance claim.</remarks>
public sealed record PersistedState(
    bool SaveSettingsOnExit,
    bool SaveTransientValuesOnExit,
    PersistedSettings? Settings,
    PersistedTransient? Transient);
