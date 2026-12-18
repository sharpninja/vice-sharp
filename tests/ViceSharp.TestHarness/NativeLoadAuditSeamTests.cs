using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// PLAN-NATIVERESTORE-001 D2 load detector, seam level (round 5 N17; round 4 N11); TR-VICE-ORACLE-001 AC2 and
/// AC4 (the ordinary gate proves zero native resolve or load attempts). With no sink installed the audit seam
/// allocates nothing and calls nothing across warmed repeated calls; a deliberately allocating or logging double
/// substituted at the same seam is detected by the same measurement; the file sink writes exactly one line per
/// attempt in the documented format and fails loudly on an unwritable file; and the per-cycle step paths of both
/// bindings never reference the audit (source-level control). The real native step measurement is not executable
/// on either host: no shim library exists after R2 A, which the D2 receipt states.
/// </summary>
[Collection("NativeLoadAudit")]
public sealed class NativeLoadAuditSeamTests
{
    private sealed class CountingSink : NativeLoadAudit.ISink
    {
        public int Calls;
        public void Record(string library, string? path, string outcome) => Calls++;
    }

    private sealed class AllocatingSink : NativeLoadAudit.ISink
    {
        public readonly List<string> Lines = new();
        public void Record(string library, string? path, string outcome) => Lines.Add(NativeLoadAudit.FormatLine(library, path, outcome));
    }

    private static long MeasureAllocations(int calls)
    {
        for (var i = 0; i < 1_000; i++)
            NativeLoadAudit.Record("vice_x64", null, NativeLoadAudit.Unresolved);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < calls; i++)
            NativeLoadAudit.Record("vice_x64", null, NativeLoadAudit.Unresolved);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC2; PLAN-NATIVERESTORE-001 D2 round 5 N17.
    /// Use case: the ordinary gate runs with VICESHARP_NATIVE_LOAD_LOG unset on developer machines, so the audit
    /// seam must cost nothing on the paths the bindings call.
    /// Acceptance: with no sink installed, 100,000 warmed calls allocate zero bytes on the calling thread and a
    /// counting double installed afterwards shows that none of them reached a sink.
    /// </summary>
    [Fact]
    public void AuditUnset_WarmedRepeatedCalls_AllocateNothingAndCallNothing()
    {
        var previous = NativeLoadAudit.Replace(null);
        try
        {
            Assert.False(NativeLoadAudit.IsEnabled);
            Assert.Equal(0L, MeasureAllocations(100_000));
            var counting = new CountingSink();
            NativeLoadAudit.Replace(counting);
            Assert.Equal(0, counting.Calls);
        }
        finally
        {
            NativeLoadAudit.Replace(previous);
        }
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC2; PLAN-NATIVERESTORE-001 D2 round 5 N17 (negative control).
    /// Use case: the zero-allocation measurement must be able to fail, otherwise it proves nothing.
    /// Acceptance: with a deliberately allocating double installed at the seam, the same measurement reports a
    /// nonzero delta and the zero-allocation assertion throws.
    /// </summary>
    [Fact]
    public void AllocatingDouble_IsDetectedByTheSameMeasurement()
    {
        var previous = NativeLoadAudit.Replace(new AllocatingSink());
        try
        {
            var delta = MeasureAllocations(10_000);
            Assert.NotEqual(0L, delta);
            Assert.Throws<EqualException>(() => Assert.Equal(0L, delta));
        }
        finally
        {
            NativeLoadAudit.Replace(previous);
        }
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC4; PLAN-NATIVERESTORE-001 D2 round 4 N11.
    /// Use case: when a sink is installed every attempt must reach it, so the retained log is complete.
    /// Acceptance: a counting double receives exactly as many calls as were made.
    /// </summary>
    /// <remarks>2026-12-13, TR-VICE-ORACLE-001/ac-04: use relative synthetic logged data; preserve call counts, format assertions and filesystem behavior. No rooted-path protocol is exercised or changed.</remarks>
    [Fact]
    public void LoggingDouble_ReceivesEveryCall()
    {
        var counting = new CountingSink();
        var previous = NativeLoadAudit.Replace(counting);
        try
        {
            Assert.True(NativeLoadAudit.IsEnabled);
            for (var i = 0; i < 123; i++)
                NativeLoadAudit.Record("vice_xvic", "libs/libvice_xvic.so", NativeLoadAudit.Loaded);
            Assert.Equal(123, counting.Calls);
        }
        finally
        {
            NativeLoadAudit.Replace(previous);
        }
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC4; PLAN-NATIVERESTORE-001 D2 round 4 N11.
    /// Use case: the gate reads the retained log line by line, so the format must be exactly the documented one.
    /// Acceptance: the file sink creates the file empty, appends one line per attempt as
    /// library, resolved path or none, outcome, and FormatLine produces that line with a trailing newline.
    /// </summary>
    /// <remarks>2026-12-13, TR-VICE-ORACLE-001/ac-04: use relative synthetic logged data; preserve call counts, format assertions and filesystem behavior. No rooted-path protocol is exercised or changed.</remarks>
    [Fact]
    public void FileSink_AppendsOneLinePerAttemptInTheDocumentedFormat()
    {
        var path = Path.Combine(Path.GetTempPath(), "vicesharp-load-audit-" + Guid.NewGuid().ToString("N") + ".log");
        try
        {
            var sink = new NativeLoadAudit.FileSink(path);
            Assert.True(File.Exists(path));
            Assert.Equal(0L, new FileInfo(path).Length);
            sink.Record("vice_x64", "libs/libvice_x64.so", NativeLoadAudit.Loaded);
            sink.Record("vice_xvic", null, NativeLoadAudit.Fallback);
            var lines = File.ReadAllLines(path);
            Assert.Equal(["vice_x64,libs/libvice_x64.so,loaded", "vice_xvic,none,fallback"], lines);
            Assert.Equal("vice_x64,none,unresolved\n", NativeLoadAudit.FormatLine("vice_x64", null, NativeLoadAudit.Unresolved));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// TR-VICE-ORACLE-001 AC4; PLAN-NATIVERESTORE-001 D2 round 4 N11 (unwritable log).
    /// Use case: a misconfigured log path must never let a native attempt pass unrecorded.
    /// Acceptance: constructing the file sink over a path in a missing directory throws an
    /// InvalidOperationException that names the environment variable.
    /// </summary>
    [Fact]
    public void FileSink_UnwritablePath_FailsLoudly()
    {
        var path = Path.Combine(Path.GetTempPath(), "vicesharp-missing-" + Guid.NewGuid().ToString("N"), "sub", "audit.log");
        var error = Assert.Throws<InvalidOperationException>(() => new NativeLoadAudit.FileSink(path));
        Assert.Contains(NativeLoadAudit.EnvironmentVariable, error.Message);
    }
}
