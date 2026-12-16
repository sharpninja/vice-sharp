using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>
/// Reference-counted handle into an <see cref="IMessagePool"/>.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IPubSub.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly struct MessageHandle : IEquatable<MessageHandle>, IDisposable
{
    /// <summary>
    /// Invalid message handle.
    /// </summary>
    public static readonly MessageHandle Invalid = default;

    /// <summary>
    /// Pool that owns the slot.
    /// </summary>
    public IMessagePool? Owner { get; }

    /// <summary>
    /// Message slot index.
    /// </summary>
    public int SlotIndex { get; }

    /// <summary>
    /// Slot generation used to reject stale handles after frame reset or slot reuse.
    /// </summary>
    public int Generation { get; }

    /// <summary>
    /// Topic carried by the message.
    /// </summary>
    public Topic Topic { get; }

    /// <summary>
    /// Discriminator for the payload stored in the slot.
    /// </summary>
    public MessageKind Kind { get; }

    /// <summary>
    /// Payload length in bytes.
    /// </summary>
    public int PayloadLength { get; }

    /// <summary>
    /// Monotonic sequence assigned by the owning pool.
    /// </summary>
    public long Sequence { get; }

    /// <summary>
    /// Whether the handle identifies a rented message slot.
    /// </summary>
    public bool IsValid => Owner is not null && SlotIndex >= 0 && Generation > 0;

    /// <summary>
    /// Creates a message handle.
    /// </summary>
    public MessageHandle(
        IMessagePool owner,
        int slotIndex,
        int generation,
        Topic topic,
        MessageKind kind,
        int payloadLength,
        long sequence)
    {
        Owner = owner;
        SlotIndex = slotIndex;
        Generation = generation;
        Topic = topic;
        Kind = kind;
        PayloadLength = payloadLength;
        Sequence = sequence;
    }

    /// <summary>
    /// Returns the message slot to the owning pool.
    /// </summary>
    public void Dispose() => Owner?.Return(this);

    /// <summary>
    /// Returns the message slot to the owning pool.
    /// </summary>
    public void Release() => Dispose();

    /// <inheritdoc />
    public bool Equals(MessageHandle other) =>
        ReferenceEquals(Owner, other.Owner)
        && SlotIndex == other.SlotIndex
        && Generation == other.Generation
        && Sequence == other.Sequence;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is MessageHandle other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Owner, SlotIndex, Generation, Sequence);

    /// <inheritdoc />
    public override string ToString() =>
        IsValid ? $"{Topic}/msg#{SlotIndex}:{Generation}@{Sequence}" : "InvalidMessage";

    /// <summary>
    /// Returns whether two handles identify the same message slot generation.
    /// </summary>
    public static bool operator ==(MessageHandle left, MessageHandle right) => left.Equals(right);

    /// <summary>
    /// Returns whether two handles identify different message slot generations.
    /// </summary>
    public static bool operator !=(MessageHandle left, MessageHandle right) => !left.Equals(right);
}
