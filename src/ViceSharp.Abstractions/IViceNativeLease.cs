namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Ownership of one native snapshot instance.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-03. Give the lease contract its own source file.</remarks>
public interface IViceNativeLease : IAsyncDisposable
{
    /// <summary>The owned VICE instance, available while the lease is open.</summary>
    IViceNative Native { get; }
}
