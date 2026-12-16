namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record TickHistoryEntryDto(
    int Index,
    int InstructionAddress,
    int Opcode,
    int A,
    int X,
    int Y,
    int S,
    int P,
    int Pc,
    int WriteCount);
