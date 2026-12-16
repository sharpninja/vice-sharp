using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>
/// Compatibility numeric topic identifier used by the early Iteration 0 surface.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IPubSub.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly struct TopicId : IEquatable<TopicId>
{
    /// <summary>
    /// Numeric topic value used on the hot path.
    /// </summary>
    public uint Value { get; }

    /// <summary>
    /// Creates a topic id from a numeric value.
    /// </summary>
    public TopicId(uint value)
    {
        Value = value;
    }

    /// <inheritdoc />
    public bool Equals(TopicId other) => Value == other.Value;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is TopicId other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => Value.GetHashCode();

    /// <inheritdoc />
    public override string ToString() => $"Topic#{Value}";

    /// <summary>
    /// Converts a <see cref="Topic"/> to a compatibility <see cref="TopicId"/>.
    /// </summary>
    public static implicit operator TopicId(Topic topic) => new(topic.Value);

    /// <summary>
    /// Converts a compatibility <see cref="TopicId"/> to a <see cref="Topic"/>.
    /// </summary>
    public static implicit operator Topic(TopicId topic) => new(topic.Value);

    /// <summary>
    /// Returns whether two topic ids identify the same route.
    /// </summary>
    public static bool operator ==(TopicId left, TopicId right) => left.Equals(right);

    /// <summary>
    /// Returns whether two topic ids identify different routes.
    /// </summary>
    public static bool operator !=(TopicId left, TopicId right) => !left.Equals(right);
}
