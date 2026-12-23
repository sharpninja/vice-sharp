using System.Collections.Immutable;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-board-rom. Detached system ROMs in stock reader order.
/// 2026-11-28, ac-c64-native-board-rom. Reuse the same image layout for the C64 and VIC-20.
/// 2026-12-22, ac-vic20-native-kernal-fetch-rom. VIC-20 additionally carries its independent translated KERNAL view.</summary>
internal sealed record NativeBoardRomImages(ImmutableArray<byte> Kernal, ImmutableArray<byte> Basic,
    ImmutableArray<byte> Character, ImmutableArray<byte> KernalFetch = default)
{
    internal const int BasicAndKernalSize = 0x2000;
    internal const int CharacterSize = 0x1000;
    internal const int ImageSize = 2 * BasicAndKernalSize + CharacterSize;

    /// <summary>2026-11-28, ac-c64-native-board-rom. Detach each stock image from its native export buffer.</summary>
    internal static NativeBoardRomImages Detach(ReadOnlySpan<byte> images)
    {
        const int size = BasicAndKernalSize;
        return new(ImmutableArray.Create(images[..size]), ImmutableArray.Create(images.Slice(size, size)),
            ImmutableArray.Create(images[(2 * size)..]));
    }
}
