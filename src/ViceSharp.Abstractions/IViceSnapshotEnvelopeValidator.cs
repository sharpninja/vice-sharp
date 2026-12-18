namespace ViceSharp.Abstractions;

/// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-01 and ac-03. Validate snapshot framing before native or managed mutation.</summary>
/// <remarks>2026-11-28, TR-LOCKSTEP-VSF-001 ac-01/ac-03. Give the validator contract its own source file.</remarks>
public interface IViceSnapshotEnvelopeValidator
{
    /// <summary>Reads only the native container and module headers and returns their validated ranges.</summary>
    /// <param name="payload">The complete VSF byte stream.</param>
    /// <param name="expectedMachine">Native machine associated with the target session.</param>
    /// <param name="manifest">Pinned physical module rules for the target machine.</param>
    /// <returns>The layout of the original bytes without a copy, rewrite, or payload interpretation.</returns>
    /// <exception cref="ViceSnapshotCompatibilityException">The input fails container, framing, or module validation.</exception>
    ViceSnapshotEnvelope Validate(ReadOnlySpan<byte> payload, ViceMachineKind expectedMachine, ViceSnapshotManifest manifest);
}
