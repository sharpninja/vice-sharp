using System.Collections.ObjectModel;
using System.Text;
using ViceSharp.Avalonia.Host;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.ViewModels;

/// <summary>One chip's decoded state for the debug screen (a header + a flow of fields).</summary>
/// <remarks>2026-12-12, TR-TICKHIST-UI-001/ac-1: place the unchanged type in its matching file; retain visibility, namespace, members and defaults.</remarks>
/// <param name="ChipName">Preserved ChipName value in the original constructor order.</param>
/// <param name="FieldsText">Preserved FieldsText value in the original constructor order.</param>
public sealed record ChipStateGroupViewModel(string ChipName, string FieldsText)
{
    public static ChipStateGroupViewModel From(ChipStateDto dto)
    {
        var sb = new StringBuilder();
        foreach (var field in dto.Fields)
        {
            var hex = field.Width >= 2 ? field.Value.ToString("X4") : field.Value.ToString("X2");
            sb.Append(field.Name).Append(" $").Append(hex).Append("    ");
        }

        return new ChipStateGroupViewModel(dto.ChipName, sb.ToString().TrimEnd());
    }
}
