using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>
/// Opaque handle for removing a pub/sub subscription.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IPubSub.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly struct SubscriptionHandle : IEquatable<SubscriptionHandle>
{
    /// <summary>
    /// Invalid subscription handle.
    /// </summary>
    public static readonly SubscriptionHandle Invalid = default;

    /// <summary>
    /// Subscription slot index.
    /// </summary>
    public int SlotIndex { get; }

    /// <summary>
    /// Slot generation used to reject stale handles after slot reuse.
    /// </summary>
    public int Generation { get; }

    /// <summary>
    /// Topic associated with the subscription.
    /// </summary>
    public Topic Topic { get; }

    /// <summary>
    /// Whether the handle identifies a subscription slot.
    /// </summary>
    public bool IsValid => SlotIndex >= 0 && Generation > 0;

    /// <summary>
    /// Creates a subscription handle.
    /// </summary>
    public SubscriptionHandle(int slotIndex, int generation, Topic topic)
    {
        SlotIndex = slotIndex;
        Generation = generation;
        Topic = topic;
    }

    /// <inheritdoc />
    public bool Equals(SubscriptionHandle other) =>
        SlotIndex == other.SlotIndex && Generation == other.Generation && Topic == other.Topic;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is SubscriptionHandle other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(SlotIndex, Generation, Topic);

    /// <inheritdoc />
    public override string ToString() =>
        IsValid ? $"{Topic}/sub#{SlotIndex}:{Generation}" : "InvalidSubscription";

    /// <summary>
    /// Returns whether two handles identify the same subscription generation.
    /// </summary>
    public static bool operator ==(SubscriptionHandle left, SubscriptionHandle right) => left.Equals(right);

    /// <summary>
    /// Returns whether two handles identify different subscription generations.
    /// </summary>
    public static bool operator !=(SubscriptionHandle left, SubscriptionHandle right) => !left.Equals(right);
}
