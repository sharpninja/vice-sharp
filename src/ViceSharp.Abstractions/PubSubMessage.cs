using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>
/// Discriminated pub/sub message with a fixed 64-byte inline payload.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IPubSub.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly record struct PubSubMessage(Topic Topic, MessageKind Kind, PubSubPayload Payload);
