using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;

namespace ViceSharp.Abstractions;

/// <summary>
/// Reports failures owned by an application boundary and observes CLR notifications.
/// 2026-11-26: APP-EXCEPTION-001, FR-APP-EXCEPTION-001 through -003, TR-APP-EXCEPTION-001
/// registration-lifecycle and notification-semantics, TR-APP-EXCEPTION-002 bounded-owner-recovery,
/// and TR-APP-EXCEPTION-003 log-contract and provider-fault.
/// </summary>
public sealed class AppExceptionBoundary(ILogger logger)
{
    private static readonly Action<ILogger, string, string, Exception?> WriteError =
        LoggerMessage.Define<string, string>(LogLevel.Error, new EventId(101, "ApplicationFault"),
            "Application fault at {Boundary}. Disposition: {Disposition}");
    private static readonly Action<ILogger, string, string, Exception?> WriteCritical =
        LoggerMessage.Define<string, string>(LogLevel.Critical, new EventId(101, "ApplicationFault"),
            "Application fault at {Boundary}. Disposition: {Disposition}");
    private static readonly Action<ILogger, string, string, Exception?> WriteSecondary =
        LoggerMessage.Define<string, string>(LogLevel.Error, new EventId(102, "ApplicationSecondaryFault"),
            "Secondary application fault at {Boundary}. Disposition: {Disposition}");
    private static readonly Lock FallbackFileLock = new();
    private static readonly AsyncLocal<bool> InsideProvider = new();
    private static readonly TimeSpan ReportWait = TimeSpan.FromMilliseconds(250);
    private const int MaxActiveReports = 4;

    private readonly ConditionalWeakTable<Exception, object> _terminalReports = new();
    private readonly AsyncLocal<TerminalOwner?> _terminalOwner = new();
    private readonly Lock _registrationLock = new();
    private int _activeReports;
    private bool _registered;

    /// <summary>Process-lifetime reporter available before startup and after application-owned disposal.</summary>
    public static AppExceptionBoundary Process { get; } = new(CreateBootstrapLogger(GetPerUserLogDirectory));

    /// <summary>2026-11-26: provides TR-APP-EXCEPTION-001 registration-lifecycle and
    /// TR-APP-EXCEPTION-003 early-and-terminal when a GUI process has no stderr stream.</summary>
    internal static ILogger CreateBootstrapLogger(Func<string> logDirectory) =>
        CreateBootstrapLogger(GetStandardError, message => AppendFallbackLog(logDirectory(), message));

    /// <summary>Binds a bootstrap logger to its primary writer and fallback destination.</summary>
    internal static ILogger CreateBootstrapLogger(Func<TextWriter?> standardError, Action<string> fallback) =>
        new BootstrapLogger(standardError, fallback);

    /// <summary>Serializes fallback records for this process and appends them to its log file.</summary>
    private static void AppendFallbackLog(string directory, string message)
    {
        lock (FallbackFileLock)
        {
            Directory.CreateDirectory(directory);
            File.AppendAllText(Path.Combine(directory, $"application-faults-{Environment.ProcessId}.log"),
                message + Environment.NewLine);
        }
    }

    /// <summary>Returns the current error writer only when the underlying standard stream is available.</summary>
    private static TextWriter? GetStandardError()
    {
        using var stream = Console.OpenStandardError();
        return ReferenceEquals(stream, Stream.Null) ? null : Console.Error;
    }

    /// <summary>Resolves the product's per-user data directory at the time of the first fallback report.</summary>
    private static string GetPerUserLogDirectory()
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localData))
            throw new IOException("The per-user application log directory is unavailable.");

        return Path.Combine(localData, "ViceSharp", "logs");
    }

    /// <summary>Installs the two process-lifetime observers once. These observers never resume work.</summary>
    public void InstallProcessObservers()
    {
        lock (_registrationLock)
        {
            if (_registered)
                return;

            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                if (args.ExceptionObject is Exception fault)
                {
                    if (args.IsTerminating)
                        ReportTerminal("clr-terminal", fault);
                    else
                        Write(WriteError, "clr-unhandled", "report-only", fault);
                }
            };
            TaskScheduler.UnobservedTaskException += (_, args) =>
                Write(WriteError, "task-unobserved", "report-only", args.Exception);
            _registered = true;
        }
    }

    /// <summary>
    /// Runs an app-owned entry point and preserves the original result or escaping exception.
    /// 2026-11-28: TR-APP-EXCEPTION-003/primary-fault-ownership starts a distinct
    /// invocation even when the operation subsequently throws a cached exception.
    /// </summary>
    public T Run<T>(string boundary, Func<T> operation)
    {
        var previousOwner = BeginTerminalOwner();
        try
        {
            return operation();
        }
        catch (Exception fault)
        {
            ReportTerminal(boundary, fault);
            throw;
        }
        finally
        {
            _terminalOwner.Value = previousOwner;
        }
    }

    /// <summary>Runs a void application or worker entry point with the same terminal disposition.</summary>
    public void Run(string boundary, Action operation) => Run(boundary, () =>
    {
        operation();
        return 0;
    });

    /// <summary>
    /// Awaits an app-owned operation and reports an escaping fault before it propagates.
    /// 2026-11-28: TR-APP-EXCEPTION-003/primary-fault-ownership scopes deduplication
    /// across awaits to this invocation and its enclosing owners.
    /// </summary>
    public async Task ObserveAsync(string boundary, Func<Task> operation, CancellationToken expectedCancellation = default)
    {
        var previousOwner = BeginTerminalOwner();
        try
        {
            await operation().ConfigureAwait(false);
        }
        catch (OperationCanceledException fault) when (expectedCancellation.IsCancellationRequested
            && fault.CancellationToken == expectedCancellation)
        {
            throw;
        }
        catch (Exception fault)
        {
            ReportTerminal(boundary, fault);
            throw;
        }
        finally
        {
            _terminalOwner.Value = previousOwner;
        }
    }

    /// <summary>
    /// 2026-11-26: FR-APP-EXCEPTION-001/normal-lifecycle and
    /// TR-APP-EXCEPTION-001/observe-on-owner. Finish a UI callback quietly when
    /// its owner has cancelled, while letting other faults reach the UI lifetime.
    /// </summary>
    public async Task ObserveCallbackAsync(string boundary, Func<CancellationToken, Task> operation,
        CancellationToken ownerCancellation)
    {
        if (ownerCancellation.IsCancellationRequested)
            return;

        try
        {
            await ObserveAsync(boundary, () => operation(ownerCancellation), ownerCancellation).ConfigureAwait(false);
        }
        catch (OperationCanceledException fault) when (ownerCancellation.IsCancellationRequested &&
            fault.CancellationToken == ownerCancellation)
        {
            // The UI entry point has no awaited caller to receive a canceled task.
        }
    }

    /// <summary>Reports a fault whose owner already stopped the affected operation.</summary>
    public void ReportStopped(string boundary, Exception fault) => Write(WriteError, boundary, "operation-stopped", fault);

    /// <summary>
    /// 2026-11-29: TR-APP-EXCEPTION-002/secondary-faults reports the original
    /// operation fault when its owner cannot confirm that resource release completed.
    /// </summary>
    public void ReportStopUnconfirmed(string boundary, Exception fault) =>
        Write(WriteError, boundary, "stop-unconfirmed", fault);

    /// <summary>
    /// 2026-11-27: TR-APP-EXCEPTION-001/observe-on-owner and
    /// FR-APP-EXCEPTION-002/recover-safe. Observe a task whose failure stops only
    /// that operation. Leave matched owner cancellation quiet.
    /// 2026-11-28: TR-APP-EXCEPTION-002/secondary-faults keeps a failed
    /// notification with the original operation owner.
    /// </summary>
    public async Task ObserveStoppedAsync(string boundary, Func<Task> operation, Action<Exception> showFailure,
        CancellationToken ownerCancellation = default)
    {
        if (ownerCancellation.IsCancellationRequested)
            return;

        try
        {
            await operation().ConfigureAwait(true);
        }
        catch (OperationCanceledException fault) when (ownerCancellation.IsCancellationRequested &&
            fault.CancellationToken == ownerCancellation)
        {
            // The current owner has already superseded or canceled the operation.
        }
        catch (Exception fault)
        {
            ReportStopped(boundary, fault);
            try
            {
                showFailure(fault);
            }
            catch (Exception notificationFault)
            {
                ReportSecondary(boundary, "status-notification-failed", notificationFault);
            }
        }
    }

    /// <summary>2026-11-26: records a secondary failure under TR-APP-EXCEPTION-002 secondary-faults.</summary>
    public void ReportSecondary(string boundary, string disposition, Exception fault) =>
        Write(WriteSecondary, boundary, disposition, fault);

    /// <summary>
    /// Records one primary report while a fatal exception percolates through local and global observers.
    /// 2026-11-28: TR-APP-EXCEPTION-003/early-and-terminal can use the reserved terminal slot.
    /// 2026-11-28: TR-APP-EXCEPTION-003/primary-fault-ownership counts distinct
    /// owned invocations separately, while an unscoped observer joins an existing report.
    /// </summary>
    public void ReportTerminal(string boundary, Exception fault)
    {
        if (InsideProvider.Value)
            return;

        lock (_terminalReports)
        {
            var owner = _terminalOwner.Value;
            var wasReported = _terminalReports.TryGetValue(fault, out var receipt);
            var duplicate = owner is null ? wasReported : owner.Reports?.TryGetValue(fault, out _) == true;
            if (duplicate || !TryReserveReport(MaxActiveReports + 1))
                return;

            if (!wasReported)
            {
                receipt = new object();
                _terminalReports.Add(fault, receipt);
            }

            for (var ancestor = owner; ancestor is not null; ancestor = ancestor.Parent)
            {
                ancestor.Reports ??= new ConditionalWeakTable<Exception, object>();
                if (!ancestor.Reports.TryGetValue(fault, out _))
                    ancestor.Reports.Add(fault, receipt!);
            }
        }

        StartReservedReport(WriteCritical, boundary, "terminate", fault);
    }

    /// <summary>
    /// Attempts the owner's explicit fallback once and preserves the initiating fault if it fails.
    /// The owner must isolate the failed operation before invoking this method and define its usable state.
    /// </summary>
    public T Recover<T>(string boundary, Exception fault, Func<T> fallback, Func<T, bool> isUsable)
    {
        T result;
        try
        {
            result = fallback();
            if (!isUsable(result))
                throw new InvalidOperationException("The application owner did not establish a usable fallback.");
        }
        catch (Exception secondary)
        {
            ReportTerminal(boundary, fault);
            ReportSecondary(boundary, "fallback-failed", secondary);
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(fault);
            throw;
        }

        Write(WriteError, boundary, "recovered", fault);
        return result;
    }

    /// <summary>
    /// 2026-11-26: FR-APP-EXCEPTION-003/logging-failure-safe and
    /// TR-APP-EXCEPTION-003/provider-fault. Give the provider a bounded chance to
    /// report before returning control. Keep blocked work off the owner thread.
    /// 2026-11-28: TR-APP-EXCEPTION-003/early-and-terminal reserves one bounded
    /// slot for a fatal attempt when the ordinary reporting slots are occupied.
    /// </summary>
    private void Write(Action<ILogger, string, string, Exception?> write, string boundary, string disposition, Exception fault)
    {
        if (InsideProvider.Value || !TryReserveReport(MaxActiveReports))
            return;

        StartReservedReport(write, boundary, disposition, fault);
    }

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-003/provider-fault runs a reserved attempt
    /// outside the admission lock and retains the existing bounded wait.
    /// </summary>
    private void StartReservedReport(Action<ILogger, string, string, Exception?> write, string boundary,
        string disposition, Exception fault)
    {

        Task attempt;
        try
        {
            attempt = Task.Factory.StartNew(() => RunReport(write, boundary, disposition, fault),
                CancellationToken.None, TaskCreationOptions.LongRunning | TaskCreationOptions.DenyChildAttach,
                TaskScheduler.Default);
        }
        catch (Exception)
        {
            Interlocked.Decrement(ref _activeReports);
            return;
        }

        _ = attempt.Wait(ReportWait);
    }

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-003/primary-fault-ownership links a new invocation
    /// to any enclosing owner so rethrows can share the first report.
    /// </summary>
    private TerminalOwner? BeginTerminalOwner()
    {
        var previous = _terminalOwner.Value;
        _terminalOwner.Value = new TerminalOwner(previous);
        return previous;
    }

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-003/primary-fault-ownership holds weak
    /// references to faults already observed in this invocation or its descendants.
    /// </summary>
    private sealed class TerminalOwner(TerminalOwner? parent)
    {
        public TerminalOwner? Parent { get; } = parent;
        public ConditionalWeakTable<Exception, object>? Reports { get; set; }
    }

    /// <summary>
    /// 2026-11-28: TR-APP-EXCEPTION-003/early-and-terminal makes the reservation
    /// atomic so a rejected ordinary report never occupies the terminal slot.
    /// </summary>
    private bool TryReserveReport(int capacity)
    {
        var active = Volatile.Read(ref _activeReports);
        while (active < capacity)
        {
            var observed = Interlocked.CompareExchange(ref _activeReports, active + 1, active);
            if (observed == active)
                return true;

            active = observed;
        }

        return false;
    }

    /// <summary>Records one attempt and releases its slot only when the provider actually returns.</summary>
    private void RunReport(Action<ILogger, string, string, Exception?> write, string boundary, string disposition, Exception fault)
    {
        InsideProvider.Value = true;
        try
        {
            write(logger, boundary, disposition, fault);
        }
        catch (Exception)
        {
            // A report attempt has no ownership of recovery or process exit.
        }
        finally
        {
            InsideProvider.Value = false;
            Interlocked.Decrement(ref _activeReports);
        }
    }

    /// <summary>Bootstrap provider with a per-process file fallback when stderr is unavailable.</summary>
    private sealed class BootstrapLogger(Func<TextWriter?> standardError, Action<string> fallback) : ILogger
    {
        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => logLevel is LogLevel.Error or LogLevel.Critical;

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            var message = $"[{logLevel} {eventId.Id}] {formatter(state, exception)}{Environment.NewLine}{exception}";
            if (standardError() is { } output)
            {
                output.WriteLine(message);
                return;
            }

            fallback(message);
        }
    }
}
