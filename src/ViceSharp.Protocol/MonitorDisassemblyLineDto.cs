namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record MonitorDisassemblyLineDto(
    int Address,
    byte[] Bytes,
    string Text,
    int Length,
    int NextAddress);
