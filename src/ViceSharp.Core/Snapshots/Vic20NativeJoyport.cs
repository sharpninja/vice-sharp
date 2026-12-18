using System.Collections.Immutable;
using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Core.Vic20;

namespace ViceSharp.Core.Snapshots;

/// <summary>2026-11-28, ac-02. Paused device selector and active-high standard joystick bits.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct Vic20NativeJoyport(int Device, byte Buttons);
