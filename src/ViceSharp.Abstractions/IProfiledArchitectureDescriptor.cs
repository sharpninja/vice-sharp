namespace ViceSharp.Abstractions;

/// <summary>
/// Architecture descriptor with a concrete model profile.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IMachineProfile.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface IProfiledArchitectureDescriptor : IArchitectureDescriptor
{
    /// <summary>Concrete machine profile for this descriptor.</summary>
    IMachineProfile MachineProfile { get; }
}
