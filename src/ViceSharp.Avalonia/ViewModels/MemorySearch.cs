using System.Collections.ObjectModel;
using System.Text;
using ViceSharp.Avalonia.Host;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.ViewModels;

/// <summary>
/// Parses a memory search query (hex bytes, decimal bytes, or a string in ASCII / PETSCII /
/// C64 screen codes) into a byte pattern and locates it in a memory image.
/// </summary>
/// <remarks>2026-12-12, FR-TICKHIST-001/ac-3: place the unchanged type in its matching file; retain visibility, namespace, members and defaults.</remarks>
public static class MemorySearch
{
    public static bool TryParsePattern(string query, string kind, out byte[] pattern)
    {
        pattern = [];
        var q = query?.Trim() ?? string.Empty;
        if (q.Length == 0)
            return false;

        switch (kind)
        {
            case "Hex": return TryParseHex(q, out pattern);
            case "Decimal": return TryParseDecimal(q, out pattern);
            case "ASCII": pattern = Encode(q, AsciiByte); return true;
            case "PETSCII": pattern = Encode(q, PetsciiByte); return true;
            case "Screen codes": pattern = Encode(q, ScreenCodeByte); return true;
            default: return false;
        }
    }

    public static int IndexOf(byte[] image, byte[] pattern)
    {
        if (image is null || pattern is null || pattern.Length == 0 || pattern.Length > image.Length)
            return -1;

        for (var i = 0; i <= image.Length - pattern.Length; i++)
        {
            var j = 0;
            while (j < pattern.Length && image[i + j] == pattern[j])
                j++;
            if (j == pattern.Length)
                return i;
        }

        return -1;
    }

    private static bool TryParseHex(string q, out byte[] pattern)
    {
        pattern = [];
        var hex = q.Replace(" ", string.Empty).Replace("$", string.Empty)
            .Replace("0x", string.Empty, StringComparison.OrdinalIgnoreCase);
        if (hex.Length == 0 || hex.Length % 2 != 0)
            return false;

        var bytes = new byte[hex.Length / 2];
        for (var i = 0; i < bytes.Length; i++)
        {
            if (!byte.TryParse(hex.AsSpan(i * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out bytes[i]))
                return false;
        }

        pattern = bytes;
        return true;
    }

    /// <summary>Make the original current-culture integer parsing explicit.</summary>
    /// <remarks>2026-12-12, FR-TICKHIST-001/ac-3: Make the original current-culture integer parsing explicit. Preserve original defaults, errors and notification order.</remarks>
    /// <param name="q">Trimmed decimal-byte query.</param>
    /// <param name="pattern">Parsed byte pattern, retaining the original empty output on invalid input.</param>
    /// <returns>True when the original decimal components all fit a byte; otherwise false.</returns>
    private static bool TryParseDecimal(string q, out byte[] pattern)
    {
        pattern = [];
        var parts = q.Split([' ', ',', '\t'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return false;

        var bytes = new byte[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], System.Globalization.CultureInfo.CurrentCulture, out var v) || v is < 0 or > 255)
                return false;
            bytes[i] = (byte)v;
        }

        pattern = bytes;
        return true;
    }

    private static byte[] Encode(string s, Func<char, byte> map)
    {
        var bytes = new byte[s.Length];
        for (var i = 0; i < s.Length; i++)
            bytes[i] = map(s[i]);
        return bytes;
    }

    private static byte AsciiByte(char c) => (byte)(c & 0xFF);

    // C64 default (uppercase) charset: A-Z and a-z both map to PETSCII $41-$5A.
    private static byte PetsciiByte(char c)
    {
        if (c is >= 'a' and <= 'z')
            return (byte)(c - 'a' + 0x41);
        if (c is >= 'A' and <= 'Z')
            return (byte)(c - 'A' + 0x41);
        return (byte)(c & 0xFF);
    }

    // Screen codes: @ = 0, A-Z = 1..26, space = $20, digits keep their ASCII codes.
    private static byte ScreenCodeByte(char c)
    {
        if (c is >= 'a' and <= 'z')
            return (byte)(c - 'a' + 1);
        if (c is >= 'A' and <= 'Z')
            return (byte)(c - 'A' + 1);
        if (c == '@')
            return 0;
        return (byte)(c & 0xFF);
    }
}
