namespace ViceSharp.TestHarness;

using System.Threading;
using NSubstitute;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.ViewModels;
using ViceSharp.Protocol;
using Xunit;

/// <summary>
/// FR-UIMENUBAR-001 / TEST-UIMENUBAR-001: verifies the shell menu/transport
/// command surface (<see cref="ShellViewModel"/>) routes to the host protocol
/// client and the panel view-model. Uses a mock <see cref="IHostProtocolClient"/>
/// so the menu wiring is provable without constructing the Avalonia window.
/// </summary>
public sealed class ShellViewModelTests
{
    private static IHostProtocolClient CreateHost()
    {
        var host = Substitute.For<IHostProtocolClient>();
        host.PauseAsync(Arg.Any<CancellationToken>()).Returns(Command());
        host.ResumeAsync(Arg.Any<CancellationToken>()).Returns(Command());
        host.StepCycleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Command());
        host.StepFrameAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Command());
        host.RewindCycleAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Command());
        host.RewindFrameAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(Command());
        host.ColdResetAsync(Arg.Any<CancellationToken>()).Returns(Command());
        host.WarmResetAsync(Arg.Any<CancellationToken>()).Returns(Command());
        host.ResetAndAutostartDrive8Async(Arg.Any<CancellationToken>()).Returns(Command());
        host.SetLimiterRateAsync(Arg.Any<double>(), Arg.Any<CancellationToken>()).Returns(Command());
        host.LoadProgramAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<LoadProgramResponse>(
                new LoadProgramResponse(RpcStatus.Ok(), 0, 0, false, null)));
        host.UpdateSettingsAsync(Arg.Any<UpdateSettingsRequest>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<UpdateSettingsResponse>(
                new UpdateSettingsResponse(RpcStatus.Ok(), null, System.Array.Empty<SettingApplyDiagnosticDto>())));
        host.DetachMediaAsync(Arg.Any<MediaSlot>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<DetachMediaResponse>(new DetachMediaResponse(RpcStatus.Ok(), null)));
        host.AttachMediaAsync(Arg.Any<MediaSlot>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<AttachMediaResponse>(new AttachMediaResponse(RpcStatus.Ok(), null)));
        return host;
    }

    private static ValueTask<EmulatorCommandResponse> Command()
        => new(new EmulatorCommandResponse(RpcStatus.Ok(), null));

    private static (ShellViewModel Shell, IHostProtocolClient Host, AttachPanelViewModel Panel) CreateShell()
    {
        var host = CreateHost();
        var panel = new AttachPanelViewModel(host);
        return (new ShellViewModel(host, panel), host, panel);
    }

    private static MediaAttachmentDto Attachment(MediaSlot slot, string path)
        => new(slot, path, Path.GetFileName(path), IsAttached: true, IsReadOnly: false, AppliedToRuntime: true);

    // Picker/drop inputs are local paths, so fixtures must use the current platform's separators.
    private static string MediaPath(string fileName)
        => Path.Combine(Path.GetTempPath(), "vicesharp-shell-tests", fileName);

    /// <summary>
    /// FR: FR-MED-001, TR: TR-MEDIA-001, TEST-MED-001 (x64sc screenshot parity).
    /// Use case: the Snapshot -&gt; Save screenshot menu action must drive the host capture
    ///   RPC with the chosen file path and image format.
    /// Acceptance: ShellViewModel.CaptureScreenshotAsync forwards the path and format exactly
    ///   once to IHostProtocolClient.CaptureFrameAsync and returns its response.
    /// </summary>
    [Fact]
    public async Task CaptureScreenshotAsync_ForwardsPathAndFormat_ToHost()
    {
        var (shell, host, _) = CreateShell();
        host.CaptureFrameAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<CaptureFrameResponse>(
                new CaptureFrameResponse(RpcStatus.Ok(), new CaptureArtifactDto("shot.png", "png", 0))));

        var response = await shell.CaptureScreenshotAsync("shot.png", "png", TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, response.Status.Code);
        await host.Received(1).CaptureFrameAsync("shot.png", "png", Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// FR: FR-UIMENUBAR-001, TR: TR-MVVM-001, TEST-UIMENUBAR-001.
    /// Use case: The Debug/transport menu items and the status-bar transport
    /// buttons must invoke the corresponding host protocol commands.
    /// Acceptance: Each transport method on the shell forwards exactly once to
    /// the matching IHostProtocolClient call.
    /// </summary>
    [Fact]
    public async Task TransportCommands_RouteToHost()
    {
        var (shell, host, _) = CreateShell();
        var ct = TestContext.Current.CancellationToken;

        await shell.PauseAsync(ct);
        await shell.ResumeAsync(ct);
        await shell.StepCycleAsync(1, ct);
        await shell.StepFrameAsync(1, ct);
        await shell.RewindCycleAsync(1, ct);
        await shell.RewindFrameAsync(1, ct);
        await shell.ColdResetAsync(ct);
        await shell.WarmResetAsync(ct);
        await shell.AutostartDrive8Async(ct);

        await host.Received(1).PauseAsync(Arg.Any<CancellationToken>());
        await host.Received(1).ResumeAsync(Arg.Any<CancellationToken>());
        await host.Received(1).StepCycleAsync(1, Arg.Any<CancellationToken>());
        await host.Received(1).StepFrameAsync(1, Arg.Any<CancellationToken>());
        await host.Received(1).RewindCycleAsync(1, Arg.Any<CancellationToken>());
        await host.Received(1).RewindFrameAsync(1, Arg.Any<CancellationToken>());
        await host.Received(1).ColdResetAsync(Arg.Any<CancellationToken>());
        await host.Received(1).WarmResetAsync(Arg.Any<CancellationToken>());
        await host.Received(1).ResetAndAutostartDrive8Async(Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// FR: FR-UIMENUBAR-001, TR: TR-MVVM-001, TEST-UIMENUBAR-001.
    /// Use case: The Settings menu's Warp and Swap-joysticks items must toggle
    /// the corresponding view-model state and push the change through the host
    /// settings pipeline.
    /// Acceptance: ToggleWarpAsync flips IsWarpMode and SwapJoysticksAsync flips
    /// SwapJoystickPorts, and each results in an UpdateSettings host call with
    /// the limiter held at zero while warp is enabled.
    /// </summary>
    [Fact]
    public async Task WarpAndSwapJoysticks_ToggleVmStateAndApply()
    {
        var (shell, host, panel) = CreateShell();
        var ct = TestContext.Current.CancellationToken;

        Assert.False(panel.IsWarpMode);
        await shell.ToggleWarpAsync(ct);
        Assert.True(panel.IsWarpMode);
        await host.Received(1).UpdateSettingsAsync(
            Arg.Is<UpdateSettingsRequest>(request => request.Limiter != null && !request.Limiter.IsEnabled),
            Arg.Any<CancellationToken>());
        await host.Received(1).SetLimiterRateAsync(0, Arg.Any<CancellationToken>());

        Assert.False(panel.SwapJoystickPorts);
        await shell.SwapJoysticksAsync(ct);
        Assert.True(panel.SwapJoystickPorts);

        await host.Received(2).UpdateSettingsAsync(Arg.Any<UpdateSettingsRequest>(), Arg.Any<CancellationToken>());
        await host.Received(1).UpdateSettingsAsync(
            Arg.Is<UpdateSettingsRequest>(request => request.Input != null && request.Input.SwapJoystickPorts),
            Arg.Any<CancellationToken>());
        await host.Received(2).SetLimiterRateAsync(0, Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// FR: FR-UIMENUBAR-001, FR: FR-DRVTRUE-001, TR: TR-MVVM-001, TEST-UIMENUBAR-001.
    /// Use case: The Settings menu's per-drive True Drive items must toggle that
    /// drive's True Drive selection, and must do nothing for non-drive slots.
    /// Acceptance: ToggleTrueDrive on Drive 8 flips its TrueDrive; on Tape it is
    /// a no-op (Tape has no True Drive support).
    /// </summary>
    [Fact]
    public void ToggleTrueDrive_FlipsDrivesOnly()
    {
        var (shell, _, panel) = CreateShell();
        var drive8 = panel.Slots.Single(slot => slot.Slot == MediaSlot.Drive8);
        var tape = panel.Slots.Single(slot => slot.Slot == MediaSlot.Tape);

        Assert.True(drive8.TrueDrive);
        shell.ToggleTrueDrive(MediaSlot.Drive8);
        Assert.False(drive8.TrueDrive);

        shell.ToggleTrueDrive(MediaSlot.Tape);
        Assert.False(tape.TrueDrive);
    }

    /// <summary>
    /// FR: FR-UIMENUBAR-001, FR: FR-UIFLYOUT-001, TR: TR-MVVM-001, TEST-UIMENUBAR-001.
    /// Use case: Menu navigation items open the sidebar flyout and select the
    /// matching tab so the requested panel is visible.
    /// Acceptance: ShowSettings/ShowMonitor/ShowPeripherals each open the pane
    /// and set ActiveTab; ToggleSidebar and ToggleDockSide change the flyout.
    /// </summary>
    [Fact]
    public void Navigation_OpensPaneAndSelectsTab()
    {
        var (shell, _, panel) = CreateShell();

        shell.ShowSettings();
        Assert.True(panel.IsPaneOpen);
        Assert.Equal(SidebarTab.Settings, panel.ActiveTab);

        shell.ShowMonitor();
        Assert.Equal(SidebarTab.Monitor, panel.ActiveTab);

        shell.ShowPeripherals();
        Assert.Equal(SidebarTab.Peripherals, panel.ActiveTab);

        shell.ToggleSidebar();
        Assert.False(panel.IsPaneOpen);

        Assert.Equal(AttachDockSide.Left, panel.DockSide);
        shell.ToggleDockSide();
        Assert.Equal(AttachDockSide.Right, panel.DockSide);
    }

    /// <summary>
    /// FR: FR-UIMENUBAR-001, TR: TR-MVVM-001, TEST-UIMENUBAR-001.
    /// Use case: The File menu's Detach item must route to the host detach call
    /// for the chosen drive.
    /// Acceptance: DetachAsync(Drive8) invokes IHostProtocolClient.DetachMediaAsync
    /// for Drive 8.
    /// </summary>
    [Fact]
    public async Task DetachCommand_RoutesToHost()
    {
        var (shell, host, _) = CreateShell();

        await shell.DetachAsync(MediaSlot.Drive8, TestContext.Current.CancellationToken);

        await host.Received(1).DetachMediaAsync(MediaSlot.Drive8, Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// FR: FR-UIMENUBAR-001, TR: TR-MVVM-001, TEST-UIMENUBAR-001.
    /// Use case: The File menu's Attach item picks a file then routes to the
    /// host attach call for the chosen drive.
    /// Acceptance: With a file picker supplying a path, AttachAsync(Drive8)
    /// invokes IHostProtocolClient.AttachMediaAsync for Drive 8.
    /// </summary>
    [Fact]
    public async Task AttachCommand_PicksThenRoutesToHost()
    {
        var (shell, host, panel) = CreateShell();
        panel.FilePicker = _ => Task.FromResult<string?>(MediaPath("demo.d64"));

        await shell.AttachAsync(MediaSlot.Drive8, TestContext.Current.CancellationToken);

        await host.Received(1).AttachMediaAsync(
            MediaSlot.Drive8, Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// FR: FR-UIDROP-002, TR: TR-MVVM-001, TEST-UIDROP-002.
    /// Use case: Dropping a disk image on the emulator display should attach it
    /// to drive 8 and immediately reset/autostart it.
    /// Acceptance: DropAndStartFileAsync(.d64) attaches Drive8 and invokes the
    /// host ResetAndAutostartDrive8 command.
    /// </summary>
    [Fact]
    public async Task DropAndStartFile_D64_AttachesDrive8AndAutostarts()
    {
        var (shell, host, panel) = CreateShell();
        var path = MediaPath("demo.d64");
        host.AttachMediaAsync(MediaSlot.Drive8, path, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<AttachMediaResponse>(
                new AttachMediaResponse(RpcStatus.Ok(), Attachment(MediaSlot.Drive8, path))));

        var focusCount = 0;
        shell.FocusEmulator = () => focusCount++;

        var status = await shell.DropAndStartFileAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, status.Code);
        await host.Received(1).AttachMediaAsync(MediaSlot.Drive8, path, Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await host.Received(1).ResetAndAutostartDrive8Async(Arg.Any<CancellationToken>());
        await host.DidNotReceive().ColdResetAsync(Arg.Any<CancellationToken>());
        Assert.Equal("Started demo.d64", panel.StatusText);
        Assert.Equal(1, focusCount);
    }

    /// <summary>
    /// FR: FR-UIDROP-002, TR: TR-MVVM-001, TEST-UIDROP-002.
    /// Use case: Dropping a cartridge should attach the cartridge slot and reset
    /// so the cartridge starts from reset state.
    /// Acceptance: DropAndStartFileAsync(.crt) attaches Cartridge and invokes a
    /// cold reset instead of Drive 8 autostart.
    /// </summary>
    [Fact]
    public async Task DropAndStartFile_Crt_AttachesCartridgeAndColdResets()
    {
        var (shell, host, panel) = CreateShell();
        var path = MediaPath("fastload.CRT");
        host.AttachMediaAsync(MediaSlot.Cartridge, path, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<AttachMediaResponse>(
                new AttachMediaResponse(RpcStatus.Ok(), Attachment(MediaSlot.Cartridge, path))));

        var focusCount = 0;
        shell.FocusEmulator = () => focusCount++;

        var status = await shell.DropAndStartFileAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, status.Code);
        await host.Received(1).AttachMediaAsync(MediaSlot.Cartridge, path, Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await host.Received(1).ColdResetAsync(Arg.Any<CancellationToken>());
        await host.DidNotReceive().ResetAndAutostartDrive8Async(Arg.Any<CancellationToken>());
        Assert.Equal("Started fastload.CRT", panel.StatusText);
        Assert.Equal(1, focusCount);
    }

    /// <summary>
    /// FR: FR-CFG-005, TR: TR-MVVM-001, TEST: TEST-UI-001.
    /// Use case: Autoplay (Run 8) returns input focus to the emulated machine.
    /// Acceptance: a successful Drive 8 autostart invokes the emulator focus callback once.
    /// </summary>
    [Fact]
    public async Task AutostartDrive8_RequestsFocusEmulator()
    {
        var (shell, host, _) = CreateShell();
        var focusCount = 0;
        shell.FocusEmulator = () => focusCount++;

        await shell.AutostartDrive8Async(TestContext.Current.CancellationToken);

        await host.Received(1).ResetAndAutostartDrive8Async(Arg.Any<CancellationToken>());
        Assert.Equal(1, focusCount);
    }

    /// <summary>
    /// FR: FR-UIDROP-002, TR: TR-MVVM-001, TEST: TEST-UIDROP-002.
    /// Use case: Unsupported dropped files must not mutate emulator media state.
    /// Acceptance: DropAndStartFileAsync(.txt) returns InvalidArgument and does
    /// not call attach or reset host methods.
    /// </summary>
    [Fact]
    public async Task DropAndStartFile_UnsupportedFile_ReturnsInvalidArgument()
    {
        var (shell, host, panel) = CreateShell();

        var focusCount = 0;
        shell.FocusEmulator = () => focusCount++;

        var status = await shell.DropAndStartFileAsync(MediaPath("readme.txt"), TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.InvalidArgument, status.Code);
        Assert.Equal("Unsupported media file: readme.txt", panel.StatusText);
        await host.DidNotReceive().AttachMediaAsync(
            Arg.Any<MediaSlot>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await host.DidNotReceive().ColdResetAsync(Arg.Any<CancellationToken>());
        await host.DidNotReceive().ResetAndAutostartDrive8Async(Arg.Any<CancellationToken>());
        Assert.Equal(0, focusCount);
    }

    /// <summary>
    /// FR: FR-UIDROP-002, TR: TR-HOST-PRG-001, TEST-UIDROP-002.
    /// Use case: dropping a PRG on the emulator display must be treated as a
    /// supported drop, unlike unknown extensions.
    /// Acceptance: IsDropStartSupported is true for .prg, .d64, and .crt, and
    /// false for .txt and empty paths.
    /// </summary>
    [Fact]
    public void IsDropStartSupported_AcceptsPrgAndExistingMedia()
    {
        var (shell, _, _) = CreateShell();

        Assert.True(shell.IsDropStartSupported(MediaPath("hello.prg")));
        Assert.True(shell.IsDropStartSupported(MediaPath("demo.D64")));
        Assert.True(shell.IsDropStartSupported(MediaPath("fastload.crt")));
        Assert.False(shell.IsDropStartSupported(MediaPath("readme.txt")));
        Assert.False(shell.IsDropStartSupported(null));
        Assert.False(shell.IsDropStartSupported(""));
    }

    /// <summary>
    /// FR: FR-UIDROP-002, TR: TR-HOST-PRG-001, TEST-UIDROP-002.
    /// Use case: dropping a BASIC or ML PRG loads it into the current session
    /// instead of attaching a media slot.
    /// Acceptance: DropAndStartFileAsync(.prg) calls LoadProgramAsync once, does
    /// not attach or reset, reports Loaded/Started from Ran, and focuses the
    /// emulator.
    /// </summary>
    [Fact]
    public async Task DropAndStartFile_Prg_LoadsIntoCurrentSessionWithoutAttach()
    {
        var (shell, host, panel) = CreateShell();
        var path = MediaPath("hello.prg");
        host.LoadProgramAsync(path, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<LoadProgramResponse>(
                new LoadProgramResponse(RpcStatus.Ok(), 0x0801, 12, true, null)));

        var focusCount = 0;
        shell.FocusEmulator = () => focusCount++;

        var status = await shell.DropAndStartFileAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, status.Code);
        await host.Received(1).LoadProgramAsync(path, Arg.Any<CancellationToken>());
        await host.DidNotReceive().AttachMediaAsync(
            Arg.Any<MediaSlot>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await host.DidNotReceive().ColdResetAsync(Arg.Any<CancellationToken>());
        await host.DidNotReceive().ResetAndAutostartDrive8Async(Arg.Any<CancellationToken>());
        Assert.Equal("Started hello.prg", panel.StatusText);
        Assert.Equal(1, focusCount);
    }

    /// <summary>
    /// FR: FR-UIDROP-002, TR: TR-HOST-PRG-001, TEST-UIDROP-002.
    /// Use case: a non-BASIC PRG is loaded without RUN.
    /// Acceptance: status is Loaded filename when Ran is false.
    /// </summary>
    [Fact]
    public async Task DropAndStartFile_Prg_ReportsLoadedWhenHostDoesNotRun()
    {
        var (shell, host, panel) = CreateShell();
        var path = MediaPath("ml.PRG");
        host.LoadProgramAsync(path, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<LoadProgramResponse>(
                new LoadProgramResponse(RpcStatus.Ok(), 0xC000, 3, false, null)));

        var status = await shell.DropAndStartFileAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, status.Code);
        Assert.Equal("Loaded ml.PRG", panel.StatusText);
        await host.Received(1).LoadProgramAsync(path, Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// FR: FR-MED-004, FR: FR-UIMENUBAR-001, TR: TR-MVVM-001, TEST-UIMENUBAR-001.
    /// Use case: the Stop-recording button (visible while a video recording runs)
    /// must end the active recording. This pins the lifecycle the button's
    /// visibility and click handler depend on.
    /// Acceptance: StartVideoRecordingAsync flips IsRecordingVideo true and remembers
    /// the capture id; StopVideoRecordingAsync routes that exact id to the host's
    /// StopCaptureAsync and flips IsRecordingVideo back to false.
    /// </summary>
    [Fact]
    public async Task VideoRecording_StartThenStop_TogglesStateAndRoutesStopToHost()
    {
        var (shell, host, _) = CreateShell();
        var ct = TestContext.Current.CancellationToken;

        host.StartCaptureAsync(CaptureKind.Video, Arg.Any<string>(), Arg.Any<string>(),
                Arg.Any<IReadOnlyDictionary<string, string>?>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<StartCaptureResponse>(new StartCaptureResponse(
                RpcStatus.Ok(), new CaptureSessionDto("vid-1", CaptureKind.Video, "out.mp4", IsActive: true))));
        host.StopCaptureAsync("vid-1", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<StopCaptureResponse>(new StopCaptureResponse(RpcStatus.Ok(), null)));

        Assert.False(shell.IsRecordingVideo);

        await shell.StartVideoRecordingAsync("out.mp4", "mp4", null, ct);
        Assert.True(shell.IsRecordingVideo);

        await shell.StopVideoRecordingAsync(ct);
        Assert.False(shell.IsRecordingVideo);
        await host.Received(1).StopCaptureAsync("vid-1", Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// FR-MED-004 / FR-UIMENUBAR-001.
    /// Use case: the narration menu starts the same muxed video capture but asks the
    /// host control surface to include the microphone.
    /// Acceptance: StartVideoRecordingAsync forwards captureMicrophone = true.
    /// </summary>
    [Fact]
    public async Task VideoRecording_WithMicrophone_ForwardsNarrationFlag()
    {
        var (shell, host, _) = CreateShell();
        var ct = TestContext.Current.CancellationToken;

        host.StartCaptureAsync(
                CaptureKind.Video,
                "out.mp4",
                "mp4",
                Arg.Any<IReadOnlyDictionary<string, string>?>(),
                Arg.Any<CancellationToken>(),
                captureMicrophone: true,
                microphoneDevice: "",
                microphoneInputFormat: "")
            .Returns(new ValueTask<StartCaptureResponse>(new StartCaptureResponse(
                RpcStatus.Ok(), new CaptureSessionDto("vid-mic", CaptureKind.Video, "out.mp4", IsActive: true))));

        var status = await shell.StartVideoRecordingAsync(
            "out.mp4", "mp4", captureMicrophone: true, ct: ct);

        Assert.True(status.IsSuccess);
        Assert.True(shell.IsRecordingVideo);
        await host.Received(1).StartCaptureAsync(
            CaptureKind.Video,
            "out.mp4",
            "mp4",
            Arg.Any<IReadOnlyDictionary<string, string>?>(),
            Arg.Any<CancellationToken>(),
            captureMicrophone: true,
            microphoneDevice: "",
            microphoneInputFormat: "");
    }

    /// <summary>
    /// FR: FR-MED-004, FR: FR-UIMENUBAR-001, TR: TR-MVVM-001, TEST-UIMENUBAR-001.
    /// Use case: clicking the toolbar Stop button when no recording is active (for
    /// instance if its visibility briefly lags the shell state) must be harmless.
    /// Acceptance: StopVideoRecordingAsync returns Ok and does not call the host's
    /// StopCaptureAsync when nothing is recording.
    /// </summary>
    [Fact]
    public async Task StopVideoRecording_WhenNotRecording_IsNoOp()
    {
        var (shell, host, _) = CreateShell();

        var status = await shell.StopVideoRecordingAsync(TestContext.Current.CancellationToken);

        Assert.Equal(RpcStatusCode.Ok, status.Code);
        await host.DidNotReceive().StopCaptureAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
