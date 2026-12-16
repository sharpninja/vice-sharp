using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Core.Vic20;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02 and FR-VIC20-001 ac-vici-light-pen-latches.
/// Exact value-type layout of the remaining pinned xvic snapshot video ABI.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct Vic20NativeVideoAux
{
    public ulong FrameStart;
    public ulong LightPenClock;
    public uint PendingTextCols;
    public uint BufferOffset;
    public uint RowIncreaseLine;
    public uint RasterDrawLine;
    public int DisplayXStart;
    public int DisplayXStop;
    public int GraphicsX;
    public int GraphicsWidth;
    public int ScreenWidth;
    public int ScreenHeight;
    public int OffscreenLeft;
    public int FirstLine;
    public int LastLine;
    public int CanvasWidth;
    public int DrawWidth;
    public int DrawHeight;
    public int DrawPitch;
    public int InterlaceEnabled;
    public int InterlaceField;
    public int DrawField;
    public byte ScreenLatch;
    public byte LightPenLow;
    public byte LightPenTriggered;
    public byte LightPenX;
    public byte LightPenY;
    public byte LightPenXExtra;
}
