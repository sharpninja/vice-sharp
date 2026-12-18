namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record MachineStateDto(byte A, byte X, byte Y, byte S, byte P, ushort Pc, long Cycle);
