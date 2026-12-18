namespace ViceSharp.Heads.Tests.Contracts;

/// <summary>Contains the original layout assertion operands without UI ownership.</summary>
/// <param name="Controls">Observed control names.</param>
/// <param name="Actions">Observed button labels.</param>
/// <remarks>2026-12-13: FR-ROMM-AVUI-001, existing control/action presence context.</remarks>
internal sealed record HeadsLayoutObservation(string[] Controls, string[] Actions);
