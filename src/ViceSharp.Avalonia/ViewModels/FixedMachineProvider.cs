using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using RomM.Client;
using RomM.Client.Auth;
using ViceSharp.Library.ViewModels;
using ViceSharp.Protocol;
using ViceSharp.RomM;

namespace ViceSharp.Avalonia.ViewModels;

/// <summary>Fixed machine provider for the desktop library (C64).</summary>
/// <remarks>2026-12-12, FR-ROMM-BROWSE-001/ac-02: place the unchanged type in its matching file; retain visibility, namespace, members and defaults.</remarks>
internal sealed class FixedMachineProvider : ICurrentMachineProvider
{
    private readonly LibraryMachine _machine;

    public FixedMachineProvider(LibraryMachine machine) => _machine = machine;

    public string GetActivePlatformSlug() => MachinePlatformSlug.ToSlug(_machine);

    public event EventHandler? PlatformChanged
    {
        add { }
        remove { }
    }
}
