using System.Diagnostics;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
static class StreamCopy
{
    public static async Task<byte[]> CopyToMemoryAsync(this Stream s)
    {
        using var m = new MemoryStream();
        await (s.CopyToAsync(m)).ConfigureAwait(true);
        return m.ToArray();
    }
}
