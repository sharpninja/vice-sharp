using ViceSharp.Abstractions;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Poll only the native non-blocking
/// snapshot acquisition ABI, with independent C64 and VIC-20 ownership.
/// </summary>
public sealed class ViceNativeFactory : IViceNativeFactory
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(25);
    private static readonly TimeSpan MaximumTimeout = TimeSpan.FromSeconds(10);
    private readonly Func<ViceMachineKind, string, (int Status, IViceNative? Native)> _tryCreate;
    private readonly TimeProvider _clock;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Use the local native libraries and monotonic clock.</summary>
    public ViceNativeFactory()
        : this(TryCreate, TimeProvider.System, static (delay, token) => Task.Delay(delay, token))
    {
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Bind the non-blocking native call and its wait clock.</summary>
    internal ViceNativeFactory(Func<ViceMachineKind, string, (int Status, IViceNative? Native)> tryCreate,
        TimeProvider clock, Func<TimeSpan, CancellationToken, Task> delay)
    {
        _tryCreate = tryCreate;
        _clock = clock;
        _delay = delay;
    }

    /// <inheritdoc />
    public async ValueTask<IViceNativeLease> AcquireAsync(ViceMachineKind machine, ViceMachineModel model,
        TimeSpan timeout, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeout, TimeSpan.Zero);
        if (timeout > MaximumTimeout)
            timeout = MaximumTimeout;

        string selector = ModelSelector(machine, model);
        long started = _clock.GetTimestamp();
        while (_clock.GetElapsedTime(started) < timeout)
        {
            cancellationToken.ThrowIfCancellationRequested();
            (int status, var native) = _tryCreate(machine, selector);
            if (cancellationToken.IsCancellationRequested)
            {
                native?.Dispose();
                cancellationToken.ThrowIfCancellationRequested();
            }
            if (status == 0 && native is not null)
            {
                if (_clock.GetElapsedTime(started) < timeout)
                    return new Lease(native);
                native.Dispose();
                break;
            }
            if (status == 2)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.UnsupportedModel,
                    $"Native VICE refused model '{selector}'.");
            if (status != 1)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeRuntimeUnavailable,
                    $"Native VICE could not initialize '{selector}' (try-create result {status}).");

            var remaining = timeout - _clock.GetElapsedTime(started);
            if (remaining <= TimeSpan.Zero)
                break;
            await _delay(remaining < PollInterval ? remaining : PollInterval, cancellationToken).ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
        throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeBusy,
            $"Native VICE '{selector}' remained busy for {timeout.TotalSeconds:G} seconds.");
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Select the native library and require its non-blocking snapshot ABI.</summary>
    private static (int, IViceNative?) TryCreate(ViceMachineKind machine, string selector)
    {
        try
        {
            return machine == ViceMachineKind.C64Sc
                ? ViceNative.TryCreateSnapshotInstance(selector)
                : ViceNativeXvic.TryCreateSnapshotInstance(selector);
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeRuntimeUnavailable,
                $"The non-blocking native VICE snapshot runtime for '{selector}' is unavailable.");
        }
    }

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Resolve only the model selectors published by the snapshot contract.</summary>
    private static string ModelSelector(ViceMachineKind machine, ViceMachineModel model) => (machine, model) switch
    {
        (ViceMachineKind.C64Sc, ViceMachineModel.C64Pal) => "c64",
        (ViceMachineKind.C64Sc, ViceMachineModel.C64CPal) => "c64c",
        (ViceMachineKind.C64Sc, ViceMachineModel.C64OldPal) => "c64old",
        (ViceMachineKind.C64Sc, ViceMachineModel.C64Ntsc) => "c64ntsc",
        (ViceMachineKind.C64Sc, ViceMachineModel.C64CNtsc) => "c64cntsc",
        (ViceMachineKind.C64Sc, ViceMachineModel.C64OldNtsc) => "c64oldntsc",
        (ViceMachineKind.C64Sc, ViceMachineModel.C64PalN) => "paln",
        (ViceMachineKind.C64Sc, ViceMachineModel.Sx64Pal) => "sx64pal",
        (ViceMachineKind.C64Sc, ViceMachineModel.Sx64Ntsc) => "sx64ntsc",
        (ViceMachineKind.C64Sc, ViceMachineModel.Pet64Pal) => "pet64pal",
        (ViceMachineKind.C64Sc, ViceMachineModel.Pet64Ntsc) => "pet64ntsc",
        (ViceMachineKind.C64Sc, ViceMachineModel.Ultimax) => "ultimax",
        (ViceMachineKind.C64Sc, ViceMachineModel.C64Gs) => "c64gs",
        (ViceMachineKind.C64Sc, ViceMachineModel.C64Jap) => "c64jap",
        (ViceMachineKind.Vic20, ViceMachineModel.Vic20Pal) => "vic20",
        (ViceMachineKind.Vic20, ViceMachineModel.Vic20Ntsc) => "vic20ntsc",
        (ViceMachineKind.Vic20, ViceMachineModel.Vic21) => "vic21",
        (ViceMachineKind.Vic20, ViceMachineModel.Vic1001) => "vic1001",
        _ => throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.UnsupportedModel,
            $"Model {model} does not belong to native VICE machine {machine}.")
    };

    /// <summary>2026-11-26, TR-LOCKSTEP-VSF-001 ac-03. Release a successfully acquired native instance once.</summary>
    private sealed class Lease(IViceNative native) : IViceNativeLease
    {
        private IViceNative? _native = native;

        public IViceNative Native => _native ?? throw new ObjectDisposedException(nameof(Lease));

        public ValueTask DisposeAsync()
        {
            Interlocked.Exchange(ref _native, null)?.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
