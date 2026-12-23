using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Core.Vic20;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02. Detach VIC-I register and fetch buffers from its native lease.
/// </summary>
internal sealed record Vic20NativeVideoContinuation(ushort RasterLine, byte RasterCycle, byte Area, byte FetchState,
    byte TextCols, byte TextLines, byte YCounter, byte RowCounter, byte BlankThisLine, byte LineWasBlank,
    byte CharHeight, ushort Memptr, ushort MemptrInc, ImmutableArray<byte> Registers,
    ImmutableArray<byte> ColorBuffer, ImmutableArray<byte> GraphicsBuffer, Vic20NativeVideoAux Aux,
    ViceSharp.Chips.Vic.Mos6561.NativeDrawBanks? DrawBanks = null)
{
    /// <summary>Own the selected native arrays before releasing the xvic lease.</summary>
    internal static Vic20NativeVideoContinuation Detach(Vic20VideoLockstepState state, Vic20NativeVideoAux aux)
    {
        if (state.Regs is not { Length: 16 } registers || state.Cbuf is not { Length: 32 } color ||
            state.Gbuf is not { Length: 32 } graphics)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.StateExportFailed,
                "The pinned xvic runtime did not export the complete VIC-I register and fetch buffers.");
        return new(state.RasterLine, state.RasterCycle, state.Area, state.FetchState, state.TextCols, state.TextLines,
            state.YCounter, state.RowCounter, state.BlankThisLine, state.LineWasBlank, state.CharHeight,
            state.Memptr, state.MemptrInc, ImmutableArray.CreateRange(registers),
            ImmutableArray.CreateRange(color), ImmutableArray.CreateRange(graphics), aux);
    }
}
