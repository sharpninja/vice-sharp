using System.Globalization;

namespace ViceSharp.Tests.Shared;

/// <summary>
/// 2026-11-24, Phase E Step 1, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
/// Fields parsed directly from one immutable VICE observation record.
/// Only the C64 comparison projection accepts absent idle PHI2 data.
/// </summary>
internal sealed record ObservationWireRecord(long HalfCycle, string Phase, bool Aec, bool Ba, string Access,
    ushort Address, byte? Data, byte InterruptMask, bool StolenCycle, ulong Clock);

/// <summary>
/// 2026-11-24, TR-VICE-ORACLE-001 ac-03 and TEST-VICE-001 ac-04.
/// The shared VICE_OBS v1 decoder for the native probe and C64 comparison.
/// </summary>
internal static class ObservationLineCodec
{
    /// <summary>
    /// 2026-11-24, TEST-VICE-001 ac-04. Report the first framing or field
    /// fault. With the explicit C64 projection, preserve an empty idle
    /// PHI2 byte while continuing to validate all later fields.
    /// </summary>
    internal static (ObservationWireRecord? Record, string? Error) Decode(string line, bool allowMissingIdlePhi2Data = false)
    {
        if (line.Length == 0 || line[^1] != '\n' || line.IndexOf('\n') != line.Length - 1 || line.Contains('\r'))
            return (null, "Framing:Terminator");
        var columns = line[..^1].Split(',');
        if (columns[0] != "VICE_OBS") return (null, "Framing:Prefix");
        if (columns.Length < 2 || columns[1] != "1") return (null, "Framing:Version");
        if (columns.Length != 12) return (null, "Framing:ColumnCount");

        string? error = null;
        var halfCycle = ParseUnsigned(columns[2], "HalfCycle", (ulong)long.MaxValue, ref error);
        var phase = ParseToken(columns[3], "Phase", ["PHI1", "PHI2"], ref error);
        var aec = ParseUnsigned(columns[4], "Aec", 1, ref error);
        var ba = ParseUnsigned(columns[5], "Ba", 1, ref error);
        var access = ParseToken(columns[6], "Access", ["read", "write", "idle", "dummy"], ref error);
        var address = ParseUnsigned(columns[7], "Address", 0xFFFF, ref error);
        var absentIdleData = allowMissingIdlePhi2Data && phase == "PHI2" && access == "idle" &&
            address == 0 && columns[8].Length == 0;
        byte? data = absentIdleData ? null : (byte)ParseUnsigned(columns[8], "Data", 0xFF, ref error);
        var mask = ParseUnsigned(columns[9], "InterruptMask", 0x7F, ref error);
        var stolen = ParseUnsigned(columns[10], "StolenCycle", 1, ref error);
        var clock = ParseUnsigned(columns[11], "Clock", ulong.MaxValue, ref error);
        if (error is not null) return (null, error);
        return (new((long)halfCycle, phase!, aec == 1, ba == 1, access!, (ushort)address, data, (byte)mask, stolen == 1, clock), null);
    }

    private static ulong ParseUnsigned(string text, string field, ulong max, ref string? error)
    {
        if (error is not null) return 0;
        if (text.Length == 0) { error = "Missing:" + field; return 0; }
        if (!text.All(char.IsAsciiDigit) || !ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value > max)
        {
            error = "Malformed:" + field;
            return 0;
        }
        return value;
    }

    private static string? ParseToken(string text, string field, string[] allowed, ref string? error)
    {
        if (error is not null) return null;
        if (text.Length == 0) { error = "Missing:" + field; return null; }
        if (!allowed.Contains(text, StringComparer.Ordinal)) { error = "Malformed:" + field; return null; }
        return text;
    }
}
