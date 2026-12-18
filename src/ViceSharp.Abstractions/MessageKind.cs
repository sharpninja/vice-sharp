using System.Runtime.InteropServices;

namespace ViceSharp.Abstractions;

/// <summary>
/// Discriminator for fixed-size pub/sub payload slots.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IPubSub.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public enum MessageKind : byte
{
    /// <summary>
    /// Unspecified message kind.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Raw byte payload published through the compatibility span API.
    /// </summary>
    Raw = 1,

    /// <summary>
    /// Unmanaged payload published through the generic typed API.
    /// </summary>
    Typed = 2,

    /// <summary>
    /// IRQ line state message.
    /// </summary>
    Irq = 3,

    /// <summary>
    /// NMI line state message.
    /// </summary>
    Nmi = 4,

    /// <summary>
    /// VIC-II BA line message.
    /// </summary>
    BusAvailable = 5,

    /// <summary>
    /// Address-enable control line message.
    /// </summary>
    AddressEnableControl = 6,

    /// <summary>
    /// DMA event message.
    /// </summary>
    Dma = 7,

    /// <summary>
    /// Clock phase or cycle message.
    /// </summary>
    Clock = 8,

    /// <summary>
    /// State mutation notification.
    /// </summary>
    State = 9,
}
