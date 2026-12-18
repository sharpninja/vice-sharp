using System.Collections.ObjectModel;
using System.Text;
using ViceSharp.Avalonia.Host;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.ViewModels;

/// <summary>Formats a byte buffer as classic "address  hex bytes  ascii" dump lines.</summary>
/// <remarks>2026-12-12, FR-TICKHIST-001/ac-3: place the unchanged type in its matching file; retain visibility, namespace, members and defaults.</remarks>
public static class HexDump
{
    public static IEnumerable<string> Format(byte[] data, int baseAddress, int bytesPerLine = 16)
    {
        ArgumentNullException.ThrowIfNull(data);
        var sb = new StringBuilder(80);
        for (var offset = 0; offset < data.Length; offset += bytesPerLine)
        {
            sb.Clear();
            sb.Append(((baseAddress + offset) & 0xFFFF).ToString("X4")).Append("  ");

            var count = Math.Min(bytesPerLine, data.Length - offset);
            for (var i = 0; i < bytesPerLine; i++)
            {
                if (i < count)
                    sb.Append(data[offset + i].ToString("X2")).Append(' ');
                else
                    sb.Append("   ");
            }

            sb.Append(' ');
            for (var i = 0; i < count; i++)
            {
                var b = data[offset + i];
                sb.Append(b is >= 0x20 and < 0x7F ? (char)b : '.');
            }

            yield return sb.ToString();
        }
    }
}
