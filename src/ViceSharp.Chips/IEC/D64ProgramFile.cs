namespace ViceSharp.Chips.IEC;

/// <remarks>2026-12-12: separate the existing program-file record without changing its payload or address calculation.</remarks>
public sealed record D64ProgramFile(string FileName, ushort LoadAddress, byte[] Payload)
{
    public ushort EndAddress => (ushort)(LoadAddress + Payload.Length);
}
