namespace ViceSharp.Abstractions;

/// <summary>
/// Describes a device required by an architecture.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IArchitectureDescriptor.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly record struct DeviceDescriptor(
    string Name,
    DeviceId Id,
    DeviceRole Role,
    ushort BaseAddress,
    int Size);
