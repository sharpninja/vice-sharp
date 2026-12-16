namespace ViceSharp.Abstractions;

/// <summary>
/// Runtime system core selected by the profile and assembled with chips by the architecture builder.
/// </summary>
public interface ISystemCore : IDevice
{
    /// <summary>Definition that selected this runtime system core.</summary>
    ISystemCoreDefinition Definition { get; }
}
