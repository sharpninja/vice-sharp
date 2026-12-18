namespace ViceSharp.TestHarness.Iec;

using ViceSharp.Core.Iec;
using Xunit;

/// <summary>
/// uIEC/fsdevice-style host directory attach + sequential LOAD/SAVE.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the host-filesystem peripheral adapter: attach a directory, list/load/save exact bytes and reject out-of-range IEC unit numbers. Current effective canonical context: FR-CFG-006/ac-01, FR-CFG-006/ac-02, TEST-CFG-001/ac-1. Scope: Component support for host-backed peripheral configuration. This is not the D64 virtual-DOS/KERNAL trap route in FR-IECVDRIVE-001 and does not prove full IEC wire timing. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public sealed class FileSystemIecDeviceTests
{
    /// <summary>Preserves the original AttachDirectory_ListAndLoadFile_ReturnsPayload test or fixture sequence.</summary>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the host-filesystem peripheral adapter: attach a directory, list/load/save exact bytes and reject out-of-range IEC unit numbers. Current effective canonical context: FR-CFG-006/ac-01, FR-CFG-006/ac-02, TEST-CFG-001/ac-1. Scope: Component support for host-backed peripheral configuration. This is not the D64 virtual-DOS/KERNAL trap route in FR-IECVDRIVE-001 and does not prove full IEC wire timing. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void AttachDirectory_ListAndLoadFile_ReturnsPayload()
    {
        var root = Path.Combine(Path.GetTempPath(), "vicesharp-fsiec-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var payload = new byte[] { 0x01, 0x08, 0x0B, 0x08, 0x0A, 0x00, 0x99, 0x22, 0x48, 0x49, 0x22, 0x00, 0x00, 0x00 };
            var path = Path.Combine(root, "HELLO.PRG");
            File.WriteAllBytes(path, payload);

            var dev = new FileSystemIecDevice(unitNumber: 9);
            dev.AttachDirectory(root);
            Assert.True(dev.IsAttached);
            Assert.Contains("HELLO.PRG", dev.ListFiles(), global::System.StringComparer.Ordinal);

            var loaded = dev.LoadFile("HELLO.PRG");
            Assert.Equal(payload, loaded);

            // name without extension
            var loaded2 = dev.LoadFile("HELLO");
            Assert.Equal(payload, loaded2);

            var listing = dev.FormatDirectoryListing();
            Assert.Contains("HELLO.PRG", listing);
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { /* best effort */ }
        }
    }

    /// <summary>Exercise the host-filesystem peripheral adapter: attach a directory, list/load/save exact bytes and reject out-of-range IEC unit numbers.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the host-filesystem peripheral adapter: attach a directory, list/load/save exact bytes and reject out-of-range IEC unit numbers. Current effective canonical context: FR-CFG-006/ac-01, FR-CFG-006/ac-02, TEST-CFG-001/ac-1. Scope: Component support for host-backed peripheral configuration. This is not the D64 virtual-DOS/KERNAL trap route in FR-IECVDRIVE-001 and does not prove full IEC wire timing. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void SaveFile_WritesHostPath()
    {
        var root = Path.Combine(Path.GetTempPath(), "vicesharp-fsiec-save-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var dev = new FileSystemIecDevice(8);
            dev.AttachDirectory(root);
            var data = new byte[] { 0x00, 0x10, 0xA9, 0x01 };
            dev.SaveFile("TEST.PRG", data);
            Assert.Equal(data, File.ReadAllBytes(Path.Combine(root, "TEST.PRG")));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch { /* best effort */ }
        }
    }

    /// <summary>Exercise the host-filesystem peripheral adapter: attach a directory, list/load/save exact bytes and reject out-of-range IEC unit numbers.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Exercise the host-filesystem peripheral adapter: attach a directory, list/load/save exact bytes and reject out-of-range IEC unit numbers. Current effective canonical context: FR-CFG-006/ac-01, FR-CFG-006/ac-02, TEST-CFG-001/ac-1. Scope: Component support for host-backed peripheral configuration. This is not the D64 virtual-DOS/KERNAL trap route in FR-IECVDRIVE-001 and does not prove full IEC wire timing. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void UnitPolicy_RejectsInvalidUnit()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FileSystemIecDevice(7));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FileSystemIecDevice(12));
    }
}
