namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Acquire the independent native singleton for a snapshot operation.</summary>
public interface IViceNativeFactory
{
    /// <summary>Wait asynchronously for the requested native VICE model.</summary>
    /// <param name="machine">Native library that owns the target model.</param>
    /// <param name="model">Exact emulated model.</param>
    /// <param name="timeout">Maximum wait for the singleton, limited to ten seconds.</param>
    /// <param name="cancellationToken">Cancellation of the acquisition.</param>
    /// <returns>An owned native instance that the caller releases asynchronously.</returns>
    /// <exception cref="ViceSnapshotCompatibilityException">The model, library, or singleton is unavailable.</exception>
    /// <exception cref="OperationCanceledException">Acquisition was canceled.</exception>
    ValueTask<IViceNativeLease> AcquireAsync(ViceMachineKind machine, ViceMachineModel model,
        TimeSpan timeout, CancellationToken cancellationToken);
}

