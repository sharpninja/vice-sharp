namespace ViceSharp.Host.IntegrationTests;

/// <summary>Registers the retained native diagnostic collection in its owning integration assembly.</summary>
/// <remarks>2026-12-13, FR-NATIVERESIDUE-001/ac-01 and ac-02. Preserve same-process native ordering and the existing assembly-wide isolation without duplicating its assembly attribute.</remarks>
[global::Xunit.CollectionDefinition("NativeVice", DisableParallelization = true)]
public sealed class HostNativeViceCollection
{
}
