using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.Heads.Tests;

/// <summary>TEST-APP-EXCEPTION-002 fault-isolation controls for input and video overlapping a session fault.</summary>
public sealed class AppExceptionRetirementTests
{
    [Theory]
    [InlineData("expected")]
    [InlineData("healthy-worker-stalled")]
    [InlineData("lookup-still-live")]
    [InlineData("input-returned-success")]
    [InlineData("input-mutated-device")]
    [InlineData("input-mutated-key-state")]
    [InlineData("video-returned-success")]
    [InlineData("video-returned-stale-frame")]
    public void Retirement_assertions_reject_stale_state(string scenario)
    {
        var observation = new RetirementObservation(
            HealthyAdvancedBeforeRelease: scenario is not "healthy-worker-stalled",
            VisibleAfterFault: scenario is "lookup-still-live",
            InputStatus: scenario is "input-returned-success" ? RpcStatusCode.Ok : RpcStatusCode.NotFound,
            DeviceMutations: scenario is "input-mutated-device" ? 1 : 0,
            KeyStateCount: scenario is "input-mutated-key-state" ? 1 : 0,
            VideoStatus: scenario is "video-returned-success" ? RpcStatusCode.Ok : RpcStatusCode.NotFound,
            ReturnedFrame: scenario is "video-returned-stale-frame");

        void Verify() => AssertRetirement(observation);
        if (scenario is "expected")
            Verify();
        else
            Assert.ThrowsAny<XunitException>(Verify);
    }

    [Theory]
    [InlineData("semaphore")]
    [InlineData("vice")]
    public Task Bound_session_rejects_input_admitted_before_fault(string strategy)
        => VerifyOperationOverlappingFault(strategy, exerciseInput: true);

    [Theory]
    [InlineData("semaphore")]
    [InlineData("vice")]
    public Task Bound_c64_keyboard_commit_rejects_retired_session(string strategy)
        => VerifyOperationOverlappingFault(strategy, exerciseInput: true, useC64Keyboard: true);

    [Theory]
    [InlineData("semaphore")]
    [InlineData("vice")]
    public Task Bound_session_rejects_committed_video_read_overlapping_fault(string strategy)
        => VerifyOperationOverlappingFault(strategy, exerciseInput: false);

    private static async Task VerifyOperationOverlappingFault(string strategy, bool exerciseInput, bool useC64Keyboard = false)
    {
        var timeout = TimeSpan.FromSeconds(5);
        var cancellation = TestContext.Current.CancellationToken;
        var architecture = MinimalHostArchitectureDescriptor.Instance;
        var builder = new ArchitectureBuilder();
        var machine = builder.Build(architecture);
        using var release = new ManualResetEventSlim();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void PauseOperation() => PauseUntilReleased(entered, release, timeout, cancellation);

        var keyEvents = 0;
        var keyboard = useC64Keyboard ? AttachPausedKeyboard(machine, PauseOperation, () => keyEvents++) : null;
        var device = useC64Keyboard ? null : new PausedDevice(PauseOperation);
        if (device is not null)
            Assert.IsType<DeviceRegistry>(machine.Devices).Add(device, DeviceRole.VideoChip);

        var broken = CreateRunningSession("damaged", machine);
        var sibling = CreateRunningSession("healthy", builder.Build(architecture));
        if (!exerciseInput && device is not null)
            CommitTestFrame(broken, device);

        var registry = new EmulatorRuntimeRegistry();
        registry.Add(broken);
        registry.Add(sibling);
        using var gate = EmulationGateStrategies.CreateGate(strategy);
        var siblingStart = sibling.Machine.Clock.TotalCycles;
        if (!exerciseInput)
            await AssertCommittedFrame(registry, broken, cancellation).ConfigureAwait(true);

        var request = Task.Run(() => RequestInputOrVideo(registry, broken, exerciseInput, PauseOperation, cancellation),
            cancellation);

        bool siblingAdvanced;
        bool visibleAfterFault;
        try
        {
            await entered.Task.WaitAsync(timeout, cancellation).ConfigureAwait(true);
            await Task.Run(() => TickWithSessionFault(gate, registry, broken, keyboard), cancellation)
                .WaitAsync(timeout, cancellation).ConfigureAwait(true);
            siblingAdvanced = sibling.Machine.Clock.TotalCycles > siblingStart;
            visibleAfterFault = registry.TryGet(broken.SessionId, out _);
        }
        finally
        {
            release.Set();
        }

        var result = await request.WaitAsync(timeout, cancellation).ConfigureAwait(true);
        var mutations = device?.KeyMutations ?? (keyboard?.IsStopPressed == true ? 1 : 0);
        AssertRetirement(new RetirementObservation(siblingAdvanced, visibleAfterFault, result.Input,
            mutations, broken.KeyStates.Count, result.Video, result.HasFrame));
        Assert.Equal(0, keyEvents);

        if (!exerciseInput)
            AssertNoRetainedFrame(broken);
    }

    private static void PauseUntilReleased(
        TaskCompletionSource entered, ManualResetEventSlim release, TimeSpan timeout, CancellationToken cancellation)
    {
        entered.TrySetResult();
        if (!release.Wait(timeout, cancellation))
            throw new TimeoutException("The device operation was never released.");
    }

    private static C64MemoryMap AttachPausedKeyboard(IMachine machine, Action pause, Action recordKey)
    {
        var bus = machine.Bus;
        var irq = new InterruptLine(InterruptType.Irq);
        var keyboard = new C64MemoryMap(new Mos6569(bus, irq), new Sid6581(bus), new Mos6526(bus, irq),
            cia2: null, new Mos906114(bus), keyboardMap: new PausedKeyboardMap(pause),
            cia2Connected: false);
        Assert.IsType<DeviceRegistry>(machine.Devices).Add(keyboard);
        keyboard.AttachKeyRecorder((_, _) => recordKey());
        Assert.False(keyboard.IsStopPressed);
        return keyboard;
    }

    private static EmulatorRuntimeSession CreateRunningSession(string id, IMachine machine)
        => new(id, MinimalHostArchitectureDescriptor.Instance, machine)
        {
            RunState = EmulatorRunState.Running,
            LimiterEnabled = false,
        };

    private static void CommitTestFrame(EmulatorRuntimeSession session, PausedDevice device)
    {
        session.CommitFrame(device, cycle: 13);
        device.BlockLiveVideoAccess = true;
    }

    private static async Task AssertCommittedFrame(
        EmulatorRuntimeRegistry registry, EmulatorRuntimeSession session, CancellationToken cancellation)
    {
        var committed = await new LocalVideoFrameSource(registry).GetFrameAsync(session.SessionId, cancellation)
            .ConfigureAwait(true);
        Assert.Equal(RpcStatusCode.Ok, committed.Status.Code);
        Assert.Equal(13, committed.Frame?.Cycle);
    }

    private static async Task<(RpcStatusCode Input, RpcStatusCode Video, bool HasFrame)> RequestInputOrVideo(
        EmulatorRuntimeRegistry registry, EmulatorRuntimeSession session, bool exerciseInput, Action pause,
        CancellationToken cancellation)
    {
        if (exerciseInput)
        {
            var input = await new InputServiceHost(registry)
                .SetKeyStateAsync(new SetKeyStateRequest(session.SessionId, "A", true), cancellation).ConfigureAwait(true);
            return (input.Status.Code, RpcStatusCode.NotFound, false);
        }

        var pausedSource = new LocalVideoFrameSource(registry, length =>
        {
            pause();
            return new byte[length];
        });
        var video = await pausedSource.GetFrameAsync(session.SessionId, cancellation).ConfigureAwait(true);
        return (RpcStatusCode.NotFound, video.Status.Code, video.Frame is not null);
    }

    private static bool TickWithSessionFault(
        IEmulationGate gate, EmulatorRuntimeRegistry registry, EmulatorRuntimeSession broken, C64MemoryMap? keyboard)
        => gate.Tick(registry, (session, cycles) =>
        {
            if (ReferenceEquals(session, broken))
            {
                // The worker can still read the actual matrix while the host
                // keyboard resolver is paused inside the device call.
                keyboard?.CaptureKeyboardRows(out _);
                throw new InvalidOperationException("controlled session fault");
            }

            session.Machine.Clock.Step(cycles);
            return cycles;
        });

    private static void AssertNoRetainedFrame(EmulatorRuntimeSession session)
    {
        Assert.False(session.TryCopyLatestFrameInto(new byte[4], out var width, out var height, out var cycle));
        Assert.Equal((0, 0, 0L), (width, height, cycle));
    }

    private static void AssertRetirement(RetirementObservation observation)
    {
        Assert.True(observation.HealthyAdvancedBeforeRelease);
        Assert.False(observation.VisibleAfterFault);
        Assert.Equal(RpcStatusCode.NotFound, observation.InputStatus);
        Assert.Equal(0, observation.DeviceMutations);
        Assert.Equal(0, observation.KeyStateCount);
        Assert.Equal(RpcStatusCode.NotFound, observation.VideoStatus);
        Assert.False(observation.ReturnedFrame);
    }

    private sealed record RetirementObservation(bool HealthyAdvancedBeforeRelease, bool VisibleAfterFault,
        RpcStatusCode InputStatus, int DeviceMutations, int KeyStateCount, RpcStatusCode VideoStatus, bool ReturnedFrame);

    private sealed class PausedKeyboardMap(Action pause) : IKeyboardInputMap
    {
        public string Name => "Retirement barrier map";

        public bool TryResolve(string key, out IReadOnlyList<byte> keyCodes)
        {
            pause();
            keyCodes = [0x3F];
            return true;
        }
    }

    private sealed class PausedDevice(Action pause) : IMachineKeyboardInput, IVideoChip
    {
        private readonly byte[] _frame = [1, 2, 3, 4];

        public int KeyMutations { get; private set; }
        public bool BlockLiveVideoAccess { get; set; }
        public DeviceId Id => new(0xF002);
        public string Name => "Retirement barrier";
        public uint ClockDivisor => 1;
        public ClockPhase Phase => ClockPhase.Phi2;
        public ushort CurrentRasterLine => 0;
        public int CyclesPerLine => 1;
        public int VisibleLines => 1;
        public int TotalLines => 1;
        public bool IsVBlank => false;
        public int FrameWidth => 1;
        public int FrameHeight => 1;
        public byte[] FrameBuffer => BlockLiveVideoAccess
            ? throw new InvalidOperationException("A committed-frame read accessed the live video device.")
            : _frame;

        public event EventHandler? FrameCompleted { add { } remove { } }

        public void Tick() { }
        public void Reset() { }

        public bool SetKeyState(string key, bool pressed)
        {
            pause();
            return ApplyKey();
        }

        public bool SetKeyState(string key, bool pressed, CommitMachineInput commit)
        {
            pause();
            return commit(ApplyKey);
        }

        private bool ApplyKey()
        {
            KeyMutations++;
            return true;
        }

        public bool SetRestoreState(bool pressed) => throw new NotSupportedException();
    }
}
