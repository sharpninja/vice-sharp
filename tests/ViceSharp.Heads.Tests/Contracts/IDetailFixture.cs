namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Exposes only the detail race's original request and selected-ID observations.</summary>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001 existing detail selection context; actual VM/store setup belongs only to integration.</remarks>
internal interface IDetailFixture : IDisposable
{
    /// <summary>Starts the specified original detail request.</summary>
    /// <param name="romId">The original request identity, one or two.</param>
    /// <returns>The selected provider's asynchronous request.</returns>
    Task ShowAsync(int romId);
    /// <summary>Gets the selected detail identity after the original completion order.</summary>
    int? SelectedId { get; }
}
