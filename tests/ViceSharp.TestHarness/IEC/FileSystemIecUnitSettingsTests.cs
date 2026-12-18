namespace ViceSharp.TestHarness.Iec;

using ViceSharp.Architectures.Vic20;
using ViceSharp.Core.Iec;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;

/// <summary>
/// Prove FileSystemIec unit rebinding via settings and true-drive collision policy.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check live filesystem-IEC unit rebinding, true-drive collision rejection and host-service application of VIC-20 unit/root settings. Current effective canonical context: FR-CFG-006/ac-01, FR-CFG-006/ac-02, TEST-CFG-001/ac-1. Scope: These service/device component cases check configured resources; they do not replace the required live uIEC I/O matrix or full transactional Settings validation. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
public sealed class FileSystemIecUnitSettingsTests
{
    /// <summary>Check live filesystem-IEC unit rebinding, true-drive collision rejection and host-service application of VIC-20 unit/root settings.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check live filesystem-IEC unit rebinding, true-drive collision rejection and host-service application of VIC-20 unit/root settings. Current effective canonical context: FR-CFG-006/ac-01, FR-CFG-006/ac-02, TEST-CFG-001/ac-1. Scope: These service/device component cases check configured resources; they do not replace the required live uIEC I/O matrix or full transactional Settings validation. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void SetUnitNumber_RebindsLiveDevice()
    {
        var fs = new FileSystemIecDevice(9);
        Assert.Equal(9, fs.UnitNumber);
        fs.SetUnitNumber(10);
        Assert.Equal(10, fs.UnitNumber);
    }

    /// <summary>Check live filesystem-IEC unit rebinding, true-drive collision rejection and host-service application of VIC-20 unit/root settings.</summary>
    /// <remarks><para>2026-12-12 traceability follow-up: Check live filesystem-IEC unit rebinding, true-drive collision rejection and host-service application of VIC-20 unit/root settings. Current effective canonical context: FR-CFG-006/ac-01, FR-CFG-006/ac-02, TEST-CFG-001/ac-1. Scope: These service/device component cases check configured resources; they do not replace the required live uIEC I/O matrix or full transactional Settings validation. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public void SetUnitNumber_RejectsTrueDriveCollision()
    {
        var fs = new FileSystemIecDevice(9);
        var ex = Assert.Throws<InvalidOperationException>(() => fs.SetUnitNumber(8, reservedTrueDriveUnit: 8));
        Assert.Contains("collides", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(9, fs.UnitNumber); // unchanged on failure
    }

    /// <summary>Preserves the original SettingsServiceHost_FileSystemIecUnit_RebindsDeviceOnVic20Session test or fixture sequence.</summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check live filesystem-IEC unit rebinding, true-drive collision rejection and host-service application of VIC-20 unit/root settings. Current effective canonical context: FR-CFG-006/ac-01, FR-CFG-006/ac-02, TEST-CFG-001/ac-1. Scope: These service/device component cases check configured resources; they do not replace the required live uIEC I/O matrix or full transactional Settings validation. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task SettingsServiceHost_FileSystemIecUnit_RebindsDeviceOnVic20Session()
    {
        var machine = MachineTestFactory.CreateVic20Machine(new Vic20Descriptor("vic20"));
        var session = new EmulatorRuntimeSession("vic20-fsiec", machine.Architecture, machine)
        {
            FileSystemIecUnit = 9,
        };
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var settings = new SettingsServiceHost(registry);

        var response = await settings.UpdateSettingsAsync(
            new UpdateSettingsRequest(session.SessionId, FileSystemIecUnit: 10),
            TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, response.Status.Code);
        Assert.Equal(10, session.FileSystemIecUnit);
        var fs = session.Machine.Devices.GetAll<FileSystemIecDevice>().Single();
        Assert.Equal(10, fs.UnitNumber);
        Assert.Contains(response.Diagnostics, d => string.Equals(d.Setting, "iec.filesystem", global::System.StringComparison.Ordinal) && d.AppliedLive);
    }

    /// <summary>Preserves the original SettingsServiceHost_FileSystemIecRoot_AttachesDirectory test or fixture sequence.</summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Check live filesystem-IEC unit rebinding, true-drive collision rejection and host-service application of VIC-20 unit/root settings. Current effective canonical context: FR-CFG-006/ac-01, FR-CFG-006/ac-02, TEST-CFG-001/ac-1. Scope: These service/device component cases check configured resources; they do not replace the required live uIEC I/O matrix or full transactional Settings validation. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    [Fact]
    public async Task SettingsServiceHost_FileSystemIecRoot_AttachesDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "vicesharp-settings-fsiec-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            File.WriteAllBytes(Path.Combine(root, "A.PRG"), new byte[] { 0x01, 0x08, 0x00 });

            var machine = MachineTestFactory.CreateVic20Machine(new Vic20Descriptor("vic20"));
            var session = new EmulatorRuntimeSession("vic20-fsiec-root", machine.Architecture, machine);
            var registry = new EmulatorRuntimeRegistry();
            registry.Add(session);
            var settings = new SettingsServiceHost(registry);

            var response = await settings.UpdateSettingsAsync(
                new UpdateSettingsRequest(session.SessionId, FileSystemIecRootPath: root, FileSystemIecUnit: 9),
                TestContext.Current.CancellationToken);

            Assert.Equal(RpcStatusCode.Ok, response.Status.Code);
            var fs = session.Machine.Devices.GetAll<FileSystemIecDevice>().Single();
            Assert.True(fs.IsAttached);
            Assert.Equal(root, fs.RootPath);
            Assert.Contains("A.PRG", fs.ListFiles(), global::System.StringComparer.Ordinal);
            Assert.Equal(new byte[] { 0x01, 0x08, 0x00 }, fs.LoadFile("A.PRG"));
        }
        finally
        {
            try { Directory.Delete(root, true); } catch { /* best effort */ }
        }
    }
}
