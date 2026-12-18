using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>
/// Fixed 64-byte pub/sub payload union.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IPubSub.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct PubSubPayload(
    ulong Word0,
    ulong Word1,
    ulong Word2,
    ulong Word3,
    ulong Word4,
    ulong Word5,
    ulong Word6,
    ulong Word7)
{
    /// <summary>
    /// Payload size in bytes.
    /// </summary>
    public const int Size = 64;

    /// <summary>
    /// Empty payload.
    /// </summary>
    public static readonly PubSubPayload Empty = default;
}
