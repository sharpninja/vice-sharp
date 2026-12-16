using System.Globalization;
using System.Linq;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// Composition root for the in-process console/Xbox host. Wires the POCO service graph
/// with <c>new</c> - no DI container, no WebApplication, no Kestrel.
/// </summary>
/// <remarks>2026-12-12, FR-INPROC-001 ac-01. Mechanical analyzer repair preserves the existing declarations, operation order, defaults and public contracts; no acceptance claim.</remarks>
public static class ConsoleHostComposition
{
    /// <summary>
    /// Builds a <see cref="ConsoleHost"/> from an explicit set of architectures. Used by
    /// the head (and tests) to inject a specific descriptor set (e.g. the ROM-independent
    /// minimal machine).
    /// </summary>
    public static ConsoleHost Build(ConsoleHostDependencies dependencies)
    {
        ArgumentNullException.ThrowIfNull(dependencies);

        var architectureBuilder = dependencies.RomProvider is not null
            ? new ArchitectureBuilder(dependencies.RomProvider, dependencies.AudioBackend)
            : new ArchitectureBuilder(dependencies.AudioBackend);

        var factory = new DefaultEmulatorRuntimeFactory(
            architectureBuilder,
            dependencies.Descriptors,
            dependencies.DefaultArchitectureId);

        return new ConsoleHost(factory);
    }

    /// <summary>
    /// Builds a <see cref="ConsoleHost"/> over the default runtime factory, which
    /// auto-detects installed C64 ROMs and selects the C64 as the default architecture
    /// when present (falling back to the minimal machine otherwise). This is the path
    /// the real head uses.
    /// </summary>
    public static ConsoleHost BuildDefault() => new(new DefaultEmulatorRuntimeFactory());

    /// <summary>
    /// <see cref="BuildDefault()"/> with a live audio backend threaded into the default
    /// architecture builder (FIX-XNOAUDIO-001: the UWP head created its XAudio2 backend
    /// but had no composition path that carried it, so the SID never reached a device).
    /// A <c>null</c> backend composes the same silent host as <see cref="BuildDefault()"/>.
    /// </summary>
    /// <param name="audioBackend">The live audio backend, or <c>null</c> for silence.</param>
    public static ConsoleHost BuildDefault(IAudioBackend? audioBackend)
        => new(new DefaultEmulatorRuntimeFactory(audioBackend));
}
