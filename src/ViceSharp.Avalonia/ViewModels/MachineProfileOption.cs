using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Threading;
using ViceSharp.Avalonia.Host;
using ViceSharp.Avalonia.Persistence;
using ViceSharp.Abstractions;
using ViceSharp.Protocol;

namespace ViceSharp.Avalonia.ViewModels;

/// <summary>Preserved MachineProfileOption declaration used by the existing desktop ViewModel.</summary>
/// <remarks>2026-12-12, FR-CFG-001/ac-04: place the unchanged type in its matching file; retain visibility, namespace, members and defaults.</remarks>
/// <param name="Id">Preserved Id value in the original constructor order.</param>
/// <param name="DisplayName">Preserved DisplayName value in the original constructor order.</param>
/// <param name="StatusText">Preserved StatusText value in the original constructor order.</param>
/// <param name="IsPlaceholder">Preserved IsPlaceholder value in the original constructor order.</param>
public sealed record MachineProfileOption(string Id, string DisplayName, string StatusText, bool IsPlaceholder);
