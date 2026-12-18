using System.Collections.ObjectModel;
using System.Text;
using ViceSharp.Avalonia.Host;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.ViewModels;

/// <summary>One row in the tick-history list (a captured CPU instruction + its registers).</summary>
/// <remarks>2026-12-12, FR-TICKHIST-001/ac-2: place the unchanged type in its matching file; retain visibility, namespace, members and defaults.</remarks>
/// <param name="Index">Preserved Index value in the original constructor order.</param>
/// <param name="InstructionAddress">Preserved InstructionAddress value in the original constructor order.</param>
/// <param name="Opcode">Preserved Opcode value in the original constructor order.</param>
/// <param name="A">Preserved A value in the original constructor order.</param>
/// <param name="X">Preserved X value in the original constructor order.</param>
/// <param name="Y">Preserved Y value in the original constructor order.</param>
/// <param name="S">Preserved S value in the original constructor order.</param>
/// <param name="P">Preserved P value in the original constructor order.</param>
/// <param name="Pc">Preserved Pc value in the original constructor order.</param>
/// <param name="WriteCount">Preserved WriteCount value in the original constructor order.</param>
public sealed record TickRowViewModel(
    int Index,
    int InstructionAddress,
    int Opcode,
    int A,
    int X,
    int Y,
    int S,
    int P,
    int Pc,
    int WriteCount)
{
    public static TickRowViewModel From(TickHistoryEntryDto dto)
        => new(dto.Index, dto.InstructionAddress, dto.Opcode, dto.A, dto.X, dto.Y, dto.S, dto.P, dto.Pc, dto.WriteCount);

    /// <summary>Compact one-line summary shown in the list.</summary>
    public string Display
        => $"${InstructionAddress:X4}  op ${Opcode:X2}   A:{A:X2} X:{X:X2} Y:{Y:X2} SP:{S:X2} P:{P:X2}   {(WriteCount > 0 ? $"{WriteCount}w" : string.Empty)}";

    /// <summary>Multi-line register view shown in the debug screen.</summary>
    public string RegistersText
        => $"PC ${Pc:X4}    A ${A:X2}    X ${X:X2}    Y ${Y:X2}    SP ${S:X2}    P ${P:X2}  [{Flags}]\n"
         + $"Instruction ${InstructionAddress:X4}: opcode ${Opcode:X2}    memory writes this tick: {WriteCount}";

    private string Flags
        => $"{Flag(0x80, 'N')}{Flag(0x40, 'V')}-{Flag(0x10, 'B')}{Flag(0x08, 'D')}{Flag(0x04, 'I')}{Flag(0x02, 'Z')}{Flag(0x01, 'C')}";

    private char Flag(int mask, char on) => (P & mask) != 0 ? on : '.';
}
