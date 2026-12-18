using System.ComponentModel;
using ViceSharp.Heads.Tests.Contracts;
using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;

namespace ViceSharp.Heads.Tests.Models;

/// <summary>Supplies independent, in-memory observations for the original Heads assertions.</summary>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001, FR-ROMM-COVER-001, FR-ROMM-LAUNCH-001 AC-LAUNCH-05/06 and FR-ROMM-RECENTS-001. Permanent unit provider, without filesystem, UI composition or environment selection. Faults deliberately violate one existing assertion each.</remarks>
internal sealed class ScriptedHeadsContractProvider(ScriptedHeadsContractProvider.Fault fault = ScriptedHeadsContractProvider.Fault.None) : IHeadsContractProvider
{
    internal enum Fault
    {
        None, FailureSuccess, FailureFileName, FailureError, FailureNotification, PrematureRecents,
        RetryFailure, RetryPath, RetryStatus, RetryRecents, RecentsLaunchFailure, RecentsMessage,
        RecentsWarning, RecentsError, RecentsRetryFailure, RecentsRetryPath, RecentsRetryStatus,
        DiskFailure, MissingAttachment, WrongSlot, WrongName, WrongPayload, MissingDiskBoot,
        UnexpectedDiskReset, MissingCartridgeReset, UnexpectedCartridgeBoot, AttachFailureSuccess, AttachFailureBoot,
    }

    public string Name => "scripted";
    public ILayoutFixture CreateLayoutFixture() => new LayoutFixture();
    public ICoverFixture CreateCoverFixture() => new CoverFixture();
    public IDetailFixture CreateDetailFixture(Task<RomDetail> first, Task<RomDetail> second) => new DetailFixture(first, second);
    public Task<Dictionary<string, string>> ObserveDesktopAsync(string scenario) => Task.FromResult(HeadsContractData.ScriptedObservation(scenario));
    public ILaunchBoundaryFixture CreateLaunchBoundaryFixture() => new BoundaryFixture(fault);
    public IXboxPayloadFixture CreateXboxPayloadFixture() => new PayloadFixture(fault);

    private sealed class LayoutFixture : ILayoutFixture
    {
        public HeadsLayoutObservation Observe() => new([.. HeadsContractData.RequiredControls], [.. HeadsContractData.RequiredActions]);
        public void Dispose() { }
    }

    private sealed class ImageIdentity(int size) : IDisposable
    {
        public int Size { get; } = size;
        public void Dispose() { }
    }

    private sealed class CoverFixture : ICoverFixture
    {
        private CancellationTokenSource? _current;
        public object? CurrentImage { get; private set; }
        public void InitializeSlot() { }
        public IDisposable CreateImage(int size) => new ImageIdentity(size);
        public async Task SetAsync(Func<CancellationToken, Task<object?>> loader)
        {
            Clear();
            var request = _current = new CancellationTokenSource();
            object? result;
            try { result = await loader(request.Token).ConfigureAwait(true); }
            catch (IOException) { return; }
            if (request != _current) { (result as IDisposable)?.Dispose(); return; }
            CurrentImage = result;
        }
        public void Clear()
        {
            _current?.Cancel();
            _current = null;
            (CurrentImage as IDisposable)?.Dispose();
            CurrentImage = null;
        }
        public void AttachVisual() { }
        public void DetachVisual() => Clear();
        public void CloseVisual() { }
        public void Dispose() => Clear();
    }

    private sealed class DetailFixture(Task<RomDetail> first, Task<RomDetail> second) : IDetailFixture
    {
        private int _generation;
        public int? SelectedId { get; private set; }
        public async Task ShowAsync(int romId)
        {
            int request = ++_generation;
            RomDetail detail = await (romId == 1 ? first : second).ConfigureAwait(true);
            if (_generation == request) SelectedId = detail.Id;
        }
        public void Dispose() { }
    }

    private sealed class BoundaryFixture : ILaunchBoundaryFixture
    {
        private readonly BoundarySubject _subject;
        public BoundaryFixture(Fault fault) => _subject = new BoundarySubject(this, fault);
        public ILaunchBoundarySubject Subject => _subject;
        public Exception? TargetFailure { get; set; }
        public Exception? RecentsFailure { get; set; }
        public int RecentsLoadCalls { get; set; }
        public string? LastPath { get; set; }
        public RomTile? SelectedTile { get; set; } = new(1, "First", "first.t64", "c64", 64, null, true);
        public RomTile Second { get; } = new(2, "Second", "second.t64", "c64", 64, null, true);
        public void Dispose() { }
    }

    private sealed class BoundarySubject(BoundaryFixture fixture, Fault fault) : ILaunchBoundarySubject
    {
        private bool _hadRecentsFailure;
        public string Status { get; private set; } = string.Empty;
        public event PropertyChangedEventHandler? PropertyChanged;
        public Task<LaunchOutcome> AttachAsync(bool autostart, CancellationToken cancellationToken)
        {
            _ = autostart;
            _ = cancellationToken;
            fixture.LastPath = "cache/" + fixture.SelectedTile!.FileName;
            if (fixture.TargetFailure is { } error) return Task.FromResult(Failed(error));
            return Task.FromResult(Succeeded());
        }
        private LaunchOutcome Failed(Exception error)
        {
            Status = (fault == Fault.FailureFileName ? "unknown" : fixture.SelectedTile!.FileName)
                + ": " + (fault == Fault.FailureError ? "unknown failure" : error.Message);
            if (fault != Fault.FailureNotification) NotifyStatus();
            if (fault == Fault.PrematureRecents) fixture.RecentsLoadCalls++;
            return new LaunchOutcome(fault == Fault.FailureSuccess, Status);
        }
        private LaunchOutcome Succeeded()
        {
            fixture.RecentsLoadCalls++;
            if (fixture.RecentsFailure is { } error) return RecentsFailed(error);
            Status = "Synthetic launch complete.";
            bool success = true;
            if (_hadRecentsFailure)
            {
                success = fault != Fault.RecentsRetryFailure;
                if (fault == Fault.RecentsRetryPath) fixture.LastPath = "cache/first.t64";
                if (fault == Fault.RecentsRetryStatus) Status = "stale status";
            }
            else
            {
                success = fault != Fault.RetryFailure;
                if (fault == Fault.RetryPath) fixture.LastPath = "cache/first.t64";
                if (fault == Fault.RetryStatus) Status = "stale status";
                if (fault == Fault.RetryRecents) fixture.RecentsLoadCalls++;
            }
            NotifyStatus();
            return new LaunchOutcome(success, "Synthetic launch complete.");
        }
        private LaunchOutcome RecentsFailed(Exception error)
        {
            _hadRecentsFailure = true;
            Status = (fault == Fault.RecentsWarning ? "unknown warning" : "Recent games could not be refreshed")
                + ": " + (fault == Fault.RecentsError ? "unknown failure" : error.Message);
            NotifyStatus();
            return new LaunchOutcome(fault != Fault.RecentsLaunchFailure,
                fault == Fault.RecentsMessage ? "wrong launch message" : "Synthetic launch complete.");
        }
        private void NotifyStatus() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Status)));
    }

    private sealed class PayloadFixture(Fault fault) : IXboxPayloadFixture
    {
        private readonly Dictionary<string, byte[]> _payloads = new(StringComparer.Ordinal);
        public Task<AcquiredGame> CreateMediaAsync(string fileName, byte[] payload, MediaKind kind, CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            string relative = "media/" + fileName;
            _payloads.Add(relative, [.. payload]);
            return Task.FromResult(new AcquiredGame(relative, fileName, kind));
        }
        public IXboxLaunchProbe CreateLauncher(bool attachResult = true) => new PayloadProbe(_payloads, fault, attachResult);
        public void Dispose() { }
    }

    private sealed class PayloadProbe(Dictionary<string, byte[]> payloads, Fault fault, bool attachResult) : IXboxLaunchProbe, IGameLauncher
    {
        public IGameLauncher Launcher => this;
        public (MediaSlot Slot, string Name, byte[] Payload)? Attached { get; private set; }
        public int AutostartCalls { get; private set; }
        public int ColdResetCalls { get; private set; }
        /// <remarks>2026-12-13: FR-ROMM-LAUNCH-001 AC-LAUNCH-05. Match the required interface autostart argument; all shared callers already supply it explicitly. No caller or public interface changes.</remarks>
        public Task<LaunchOutcome> LaunchAsync(AcquiredGame game, MediaSlot slot, bool autostart, CancellationToken cancellationToken = default)
        {
            _ = cancellationToken;
            if (fault != Fault.MissingAttachment)
                Attached = (fault == Fault.WrongSlot ? MediaSlot.Cartridge : slot,
                    fault == Fault.WrongName ? "wrong.d64" : game.FileName,
                    fault == Fault.WrongPayload ? [9] : [.. payloads[game.LocalPath]]);
            if (!attachResult)
            {
                if (fault == Fault.AttachFailureBoot) AutostartCalls++;
                return Task.FromResult(new LaunchOutcome(fault == Fault.AttachFailureSuccess, "Synthetic attachment failed."));
            }
            if (autostart) Boot(slot);
            return Task.FromResult(new LaunchOutcome(fault != Fault.DiskFailure, "Synthetic launch complete."));
        }
        private void Boot(MediaSlot slot)
        {
            if (slot == MediaSlot.Drive8)
            {
                if (fault != Fault.MissingDiskBoot) AutostartCalls++;
                if (fault == Fault.UnexpectedDiskReset) ColdResetCalls++;
            }
            else if (slot == MediaSlot.Cartridge)
            {
                if (fault != Fault.MissingCartridgeReset) ColdResetCalls++;
                if (fault == Fault.UnexpectedCartridgeBoot) AutostartCalls++;
            }
        }
    }
}
