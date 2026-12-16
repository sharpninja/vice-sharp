namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Retains a layout lifetime while exposing only assertion inputs.</summary>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001, existing control/action presence context; unit contracts contain no UI types.</remarks>
internal interface ILayoutFixture : IDisposable
{
    /// <summary>Observes control names and action labels in their original order.</summary>
    /// <returns>The original layout assertion operands.</returns>
    HeadsLayoutObservation Observe();
}
