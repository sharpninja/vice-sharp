using System.Runtime.InteropServices;
using ViceSharp.Abstractions;
using ViceSharp.Chips.IEC;

namespace ViceSharp.Core;

/// <summary>2026-11-27, ac-native-userport-selection. The independent USERPORT 1.0 fields.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct UserPortSelection(byte Active, byte Device);
