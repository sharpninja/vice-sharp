using System.ComponentModel;

namespace ViceSharp.Abstractions;

/// <summary>
/// Bank information displayed by the desktop builder.
/// 2026-11-23, TR-MVVM-001 and FR-FLASHCART-001, D6/R18.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IFlashCartImageBuilder.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public interface IFlashCartBuilderBank
{
    /// <summary>Display label for the bank.</summary>
    string Label { get; }

    /// <summary>Display label for the bank's current contents.</summary>
    string ContentKind { get; }

    /// <summary>Display name of the source file.</summary>
    string SourceName { get; }
}
