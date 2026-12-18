namespace ViceSharp.TestHarness.Diagnostics;

using System.Globalization;
using System.Text;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Architectures.C64;
using ViceSharp.Core.Capture;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;

/// <summary>
/// Diagnostic dump: autostart wolf64.d64, capture a ViceSharp frame for
/// comparison against x64sc. Not a pixel-equality gate.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-01. This source maintenance does not authorize acceptance.</para></remarks>
[Trait("Category", "Diagnostic")]
public sealed class Wolf64FrameDumpTests
{
    private static readonly string DiskPath =
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "D64", "wolf64.d64");

    /// <summary>Preserves the original DumpAutostartFrame_WritesBmpAndVicRegs test or fixture sequence.</summary>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-01. This source maintenance does not authorize acceptance.</para></remarks>
    [Fact]
    public async Task DumpAutostartFrame_WritesBmpAndVicRegs()
    {
        Assert.True(File.Exists(DiskPath), $"Missing test fixture: {DiskPath}");
        var outDir = Path.Combine(
            FindRepoRoot(),
            "TestResults",
            "wolf64-frame-dump",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outDir);
        var bmpPath = Path.Combine(outDir, "vicesharp-wolf64.bmp");
        var txtPath = Path.Combine(outDir, "vicesharp-wolf64-regs.txt");
        var ramPath = Path.Combine(outDir, "vicesharp-ram.bin");

        var profile = C64MachineProfiles.C64Pal;
        var builder = new ArchitectureBuilder(MachineTestFactory.CreateC64RomProvider());
        var factory = new DefaultEmulatorRuntimeFactory(builder, [new C64Descriptor(profile)], profile.Id);
        var registry = new EmulatorRuntimeRegistry();
        var media = new MediaServiceHost(registry);
        var session = factory.Create(new CreateEmulatorSessionRequest(profile.Id, TrueDrive: false));
        registry.Add(session);

        var attach = await media.AttachMediaAsync(
            new AttachMediaRequest(session.SessionId, MediaSlot.Drive8, DiskPath),
            TestContext.Current.CancellationToken);
        Assert.True(attach.Status.IsSuccess, attach.Status.Message);

        var automation = HostKeyboardAutomation.CreateC64Drive8Autostart();
        var keyboard = session.Machine.Devices.All.OfType<IMachineKeyboardInput>().FirstOrDefault();
        const int frames = 2800;
        for (var frame = 0; frame < frames; frame++)
        {
            session.Machine.RunFrame();
            automation.AdvanceFrame(session.Machine);
            if (frame is 900 or 1200 or 1500)
                keyboard?.SetKeyState("Return", true);
            if (frame is 920 or 1220 or 1520)
                keyboard?.SetKeyState("Return", false);
        }

        var video = session.Machine.Devices.GetByRole(DeviceRole.VideoChip) as IVideoChip;
        Assert.NotNull(video);
        await FrameCapture.CaptureAsync(video, bmpPath, "BMP", TestContext.Current.CancellationToken);

        var bus = session.Machine.Bus;
        var ram = new byte[0x10000];
        for (var a = 0; a < ram.Length; a++)
            ram[a] = bus.Peek((ushort)a);
        File.WriteAllBytes(ramPath, ram);
        WriteWolfFrameDiagnostics(bus, video, bmpPath, ramPath, txtPath);
        Assert.True(File.Exists(bmpPath));
        Assert.True(File.Exists(ramPath));
        Assert.Equal(0x10000, ram.Length);
    }

    /// <summary>Performs the unchanged contiguous WriteWolfFrameDiagnostics sequence for DumpAutostartFrame_WritesBmpAndVicRegs.</summary>
    /// <param name="bus">The original bus fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="video">The original video fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="bmpPath">The original bmpPath fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="ramPath">The original ramPath fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="txtPath">The original txtPath fixture or observation input, passed without conversion or mutation.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private void WriteWolfFrameDiagnostics(IBus bus, IVideoChip video, string bmpPath, string ramPath, string txtPath)
    {

        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"d011={bus.Peek(0xD011):X2}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"d016={bus.Peek(0xD016):X2}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"d018={bus.Peek(0xD018):X2}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"dd00={bus.Peek(0xDD00):X2}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"d015={bus.Peek(0xD015):X2}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"d021={bus.Peek(0xD021):X2}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"d025={bus.Peek(0xD025):X2}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"d026={bus.Peek(0xD026):X2}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"d027={bus.Peek(0xD027):X2}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"width={video.FrameWidth} height={video.FrameHeight}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"bmp={bmpPath}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"ram={ramPath}");
        File.WriteAllText(txtPath, sb.ToString());
    }

    private static void TryInjectPetscii(IMachine machine, byte petscii)
    {
        try
        {
            if (machine.Bus.Peek(0x00C6) != 0)
                return;
            machine.Bus.Write(0x0277, petscii);
            machine.Bus.Write(0x00C6, 1);
        }
        catch (NotSupportedException)
        {
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ViceSharp.slnx")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }
}
