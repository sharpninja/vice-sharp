namespace ViceSharp.Abstractions;

/// <summary>
/// One decoded instruction in monitor disassembly output.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IMonitor.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record DisassemblyEntry(
    ushort Address,
    byte[] Bytes,
    string Text,
    byte Length,
    ushort NextAddress);
