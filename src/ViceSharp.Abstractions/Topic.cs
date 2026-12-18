using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>
/// Strongly typed topic identifier.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IPubSub.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly struct Topic : IEquatable<Topic>
{
    /// <summary>
    /// Numeric topic value used on the hot path.
    /// </summary>
    public uint Value { get; }

    /// <summary>
    /// Optional human-readable topic name.
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// Creates a topic from a precomputed numeric value.
    /// </summary>
    public Topic(uint value)
    {
        Value = value;
        Name = null;
    }

    /// <summary>
    /// Creates a topic from a name using a deterministic FNV-1a hash.
    /// </summary>
    public Topic(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = string.Intern(name);
        Value = ComputeStableHash(Name);
    }

    /// <summary>
    /// Creates a topic from a name using a deterministic FNV-1a hash.
    /// </summary>
    public static Topic FromName(string name) => new(name);

    /// <inheritdoc />
    public bool Equals(Topic other)
    {
        if (Value != other.Value)
        {
            return false;
        }

        return Name is null || other.Name is null || ReferenceEquals(Name, other.Name) || string.Equals(Name, other.Name, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Topic other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => Value.GetHashCode();

    /// <inheritdoc />
    public override string ToString() => Name is null ? $"Topic#{Value}" : $"{Name}({Value})";

    /// <summary>
    /// Returns whether two topics identify the same route.
    /// </summary>
    public static bool operator ==(Topic left, Topic right) => left.Equals(right);

    /// <summary>
    /// Returns whether two topics identify different routes.
    /// </summary>
    public static bool operator !=(Topic left, Topic right) => !left.Equals(right);

    private static uint ComputeStableHash(string value)
    {
        const uint offset = 2166136261;
        const uint prime = 16777619;

        var hash = offset;
        foreach (var ch in value)
        {
            hash ^= ch;
            hash *= prime;
        }

        return hash;
    }
}
