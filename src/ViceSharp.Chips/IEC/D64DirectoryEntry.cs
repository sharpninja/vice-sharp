namespace ViceSharp.Chips.IEC;

/// <remarks>2026-12-12: separate the existing directory-slot value type without changing its fields or public contract.</remarks>
/// <summary>One live 1541 directory slot.</summary>
public readonly record struct D64DirectoryEntry(
    byte[] NamePetscii,
    byte FileType,
    int StartTrack,
    int StartSector,
    int Blocks);
