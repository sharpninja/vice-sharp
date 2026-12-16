namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Binds identical cover race/assertion inputs to opaque or actual image identities.</summary>
/// <remarks>2026-12-13: FR-ROMM-COVER-001 and FR-ROMM-AVUI-001. Preserve cancellation, completion, detach and disposal ordering.</remarks>
internal interface ICoverFixture : IDisposable
{
    /// <summary>Initializes the slot at the original scenario lifetime boundary.</summary>
    void InitializeSlot();
    /// <summary>Gets the current image reference used by the unchanged equality assertions.</summary>
    object? CurrentImage { get; }
    /// <summary>Creates an opaque disposable identity or the actual bitmap.</summary>
    /// <param name="size">The original bitmap-size fixture value.</param>
    /// <returns>A disposable object whose reference is the image identity.</returns>
    IDisposable CreateImage(int size);
    /// <summary>Starts the supplied deferred/cancelable image request.</summary>
    /// <param name="loader">The original controlled completion callback.</param>
    /// <returns>Completion of the same request, retaining captured context.</returns>
    Task SetAsync(Func<CancellationToken, Task<object?>> loader);
    /// <summary>Clears and cancels the slot at the original boundary.</summary>
    void Clear();
    /// <summary>Attaches the current slot to the original visual host or scripts that boundary.</summary>
    void AttachVisual();
    /// <summary>Detaches the visual, causing the real event or the independent scripted clear.</summary>
    void DetachVisual();
    /// <summary>Closes the visual host at the original explicit finally boundary.</summary>
    void CloseVisual();
}
