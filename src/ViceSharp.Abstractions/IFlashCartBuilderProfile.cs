using System.ComponentModel;

namespace ViceSharp.Abstractions;

/// <summary>
/// Profile information displayed by the desktop builder.
/// 2026-11-23, TR-MVVM-001 and FR-FLASHCART-001, D6/R18.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IFlashCartImageBuilder.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface IFlashCartBuilderProfile
{
    /// <summary>Stable profile key.</summary>
    string Id { get; }

    /// <summary>Human-readable profile label.</summary>
    string DisplayName { get; }
}
