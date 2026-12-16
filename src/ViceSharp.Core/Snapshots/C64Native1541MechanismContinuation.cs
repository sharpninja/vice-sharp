using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.IEC;
using ViceSharp.Peripherals.C64;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-mechanism-export.
/// The installed head, signals, media flags and saved rotation anchors read at the paused drive clock.
/// 2026-11-27, ac-c64-native-c1541-live-rotation-export. Keep the live rotation distinct from those anchors.
/// 2026-11-27, ac-c64-native-c1541-write-protect-export. Keep the saved read-only flag separate from the image pointer.
/// </summary>
internal sealed record C64Native1541MechanismContinuation(int HalfTrack, uint Side, bool LedOn,
    byte ByteReadyMask, bool ByteReadyLevel, bool ByteReadyEdge, uint HeadOffset, bool HasGcrImage,
    bool HasP64Image, bool ReadMode, byte GcrRead, ulong SavedRotationClock,
    ulong SavedRotationAccumulator, bool HasImage, uint TrackLength, C64Native1541RotationContinuation Rotation,
    ImmutableArray<ImmutableArray<byte>> GcrTracks = default, bool? ReadOnly = null)
{
    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-port-b. Native GCR buffer bounds in gcr.h.</summary>
    internal const int GcrSlotCount = 168;
    internal const int MaxTrackLength = 65536;

    /// <summary>2026-11-27, ac-c64-native-c1541-gcr-seek. Pinned single-sided mechanical limits.</summary>
    internal const int MinHalfTrack = 2;
    internal const int MaxHalfTrack = 84;
}
