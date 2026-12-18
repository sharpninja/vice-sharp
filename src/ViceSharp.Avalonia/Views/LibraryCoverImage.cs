using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using ViceSharp.Abstractions;

namespace ViceSharp.Avalonia.Views;

/// <summary>
/// FR-ROMM-COVER-001 AC-COVER-03/04: an owned cover bitmap with latest-request-wins
/// publication. Detached/off-screen images cancel pending work and release their bitmap.
/// </summary>
/// <remarks>2026-12-12, FR-ROMM-COVER-001 ac-04. Mechanical analyzer repair retains declarations, defaults, existing await context and operation order; no acceptance claim.</remarks>
public sealed class LibraryCoverImage : Image
{
    private readonly AppExceptionBoundary _exceptionReporter;
    private CancellationTokenSource? _request;

    /// <summary>Creates the cover with the process exception reporter.</summary>
    public LibraryCoverImage() : this(AppExceptionBoundary.Process)
    {
    }

    /// <summary>2026-11-27: binds the cover lifecycle owner for TEST-APP-EXCEPTION-001/registration-and-task-owner.</summary>
    internal LibraryCoverImage(AppExceptionBoundary exceptionReporter) => _exceptionReporter = exceptionReporter;

    /// <summary>
    /// 2026-11-27: clear the previous image and publish only this request's
    /// result. Report unexpected failures without disturbing the text fallback.
    /// </summary>
    public async Task LoadAsync(Func<CancellationToken, Task<Bitmap?>> loader)
    {
        ArgumentNullException.ThrowIfNull(loader);
        Clear();
        using var request = new CancellationTokenSource();
        _request = request;
        Bitmap? bitmap = null;
        try
        {
            bitmap = await loader(request.Token).ConfigureAwait(true);
            if (ReferenceEquals(_request, request) && !request.IsCancellationRequested)
            {
                Source = bitmap;
                bitmap = null; // Ownership transfers to the displayed image.
            }
        }
        catch (OperationCanceledException fault) when (request.IsCancellationRequested &&
            fault.CancellationToken == request.Token)
        {
            // Replaced and detached requests leave the text fallback visible.
        }
        catch (Exception fault)
        {
            _exceptionReporter.ReportStopped("romm-cover-load", fault);
        }
        finally
        {
            ReleaseBitmap(bitmap);
            if (ReferenceEquals(_request, request)) _request = null;
        }
    }

    /// <summary>2026-11-27: invalidate any pending load and release the cover even if a cancellation callback fails.</summary>
    public void Clear()
    {
        var request = _request;
        _request = null;
        try
        {
            request?.Cancel();
        }
        catch (AggregateException faults)
        {
            foreach (var fault in faults.InnerExceptions)
                _exceptionReporter.ReportStopped("romm-cover-release", fault);
        }
        var bitmap = Source as IDisposable;
        Source = null;
        ReleaseBitmap(bitmap);
    }

    /// <summary>2026-11-27: keep bitmap disposal failure within the cover owner.</summary>
    private void ReleaseBitmap(IDisposable? bitmap)
    {
        try
        {
            bitmap?.Dispose();
        }
        catch (Exception fault)
        {
            _exceptionReporter.ReportStopped("romm-cover-release", fault);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Clear();
        base.OnDetachedFromVisualTree(e);
    }
}
