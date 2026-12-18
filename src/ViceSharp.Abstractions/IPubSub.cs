using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>
/// Lock-free topic-based publish/subscribe for high-frequency device communication.
/// </summary>
public interface IPubSub
{
    /// <summary>
    /// Publishes an unmanaged payload to all subscribers of the given topic.
    /// </summary>
    void Publish<T>(Topic topic, T payload)
        where T : unmanaged;

    /// <summary>
    /// Publishes an already-packed 64-byte message payload to all subscribers of the topic.
    /// </summary>
    void Publish(Topic topic, MessageKind kind, PubSubPayload payload);

    /// <summary>
    /// Subscribes a strongly typed handler to the given topic.
    /// </summary>
    SubscriptionHandle Subscribe<T>(Topic topic, Action<T> handler)
        where T : unmanaged;

    /// <summary>
    /// Subscribes a handler that receives the message kind and packed payload.
    /// </summary>
    SubscriptionHandle Subscribe(Topic topic, Action<PubSubMessage> handler);

    /// <summary>
    /// Publishes raw bytes to all span subscribers of the given topic.
    /// </summary>
    void Publish(TopicId topic, ReadOnlySpan<byte> payload);

    /// <summary>
    /// Subscribes a raw byte handler to the given topic.
    /// </summary>
    SubscriptionHandle Subscribe(TopicId topic, Action<ReadOnlySpan<byte>> handler);

    /// <summary>
    /// Removes a subscription by its opaque handle.
    /// </summary>
    void Unsubscribe(SubscriptionHandle handle);

    /// <summary>
    /// Removes the first matching raw byte subscription for compatibility with the early API.
    /// </summary>
    void Unsubscribe(TopicId topic, Action<ReadOnlySpan<byte>> handler);

    /// <summary>
    /// Delivers pending messages. Synchronous implementations may complete this as a no-op.
    /// </summary>
    void Flush();

    /// <summary>
    /// Resets frame-scoped message state.
    /// </summary>
    void FrameReset();

    /// <summary>
    /// Number of active subscriptions.
    /// </summary>
    int SubscriptionCount { get; }
}
