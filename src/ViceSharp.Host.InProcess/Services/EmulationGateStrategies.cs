namespace ViceSharp.Host.Services;

/// <summary>
/// Canonical names for the selectable emulation pacing strategies and the factory that
/// builds the matching <see cref="IEmulationGate"/>. Stored ids are lowercase ("semaphore",
/// "vice"); the gates' <see cref="IEmulationGate.Name"/> is the display form
/// ("Semaphore", "VICE"). Used by <see cref="EmulationPumpService"/> (selection + live
/// switch), the settings host (persistence + apply), and the UI dropdown.
/// </summary>
public static class EmulationGateStrategies
{
    /// <summary>Fallback strategy: high-res timer releases a semaphore the worker blocks on.</summary>
    public const string Semaphore = "semaphore";

    /// <summary>Default strategy: faithful VICE Layer-3 throttle (sound back-pressure + vsync).</summary>
    public const string Vice = "vice";

    /// <summary>Canonicalize any input (display name, id, null, unknown) to a stored id,
    /// defaulting to <see cref="Vice"/>.</summary>
    public static string Normalize(string? strategy)
    {
        var trimmed = strategy?.Trim();
        return string.Equals(trimmed, Semaphore, StringComparison.OrdinalIgnoreCase)
            ? Semaphore
            : Vice;
    }

    /// <summary>The gate display name for a stored id ("semaphore" -> "Semaphore", else "VICE").</summary>
        /// <param name="strategy">The stored or display strategy name.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: TR-PACESEL-STRAT-001/ac-1. Make the existing ordinal comparison explicit and preserve the current VICE default.</remarks>
    public static string DisplayName(string? strategy)
        => string.Equals(Normalize(strategy), Vice, StringComparison.Ordinal) ? "VICE" : "Semaphore";

    /// <summary>Build the gate for a strategy id (unknown/null -> VICE).</summary>
        /// <param name="strategy">The stored or display strategy name.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: TR-PACESEL-STRAT-001/ac-1. Make the existing ordinal comparison explicit and preserve gate selection and current default.</remarks>
    public static IEmulationGate CreateGate(string? strategy)
        => string.Equals(Normalize(strategy), Vice, StringComparison.Ordinal)
            ? new ViceEmulationGate()
            : new SemaphoreEmulationGate();
}
