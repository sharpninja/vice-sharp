using System.Buffers.Binary;
using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Serial;
using ViceSharp.Core;
using ViceSharp.Core.Input;
using ViceSharp.Core.Snapshots;
using ViceSharp.ViceCompatibility;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// 2026-11-26, TR-VSFLOCKSTEP-RESUME-001 ac-01 and TR-LOCKSTEP-VSF-001 ac-01/ac-03.
/// Validate the supplied C64SC bytes, load a private native copy, and release
/// the lease before the caller applies the staged state to the managed session.
/// </summary>
internal sealed class C64ViceSnapshotReader(IViceNativeFactory factory, IViceSnapshotEnvelopeValidator validator)
{
    private readonly NativeSnapshotStager _stager = new(factory);

    /// <summary>
    /// 2026-11-26, TR-VSFLOCKSTEP-RESUME-001 ac-01. Owned native input and its saved configuration.
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-ready-restore. Retain validated framing for capability checks.
    /// 2026-11-27, ac-c64-native-glue-bank-alarm. Retain GLUE from the original input.
    /// 2026-11-27, ac-c64-native-vic-sprite-continuation. Retain the original validated sprite records.
    /// 2026-11-27, ac-c64-native-fsdrive-filename. Detach the original serialized filename buffer.
    /// 2026-11-27, ac-c64-native-joyport-selectors. Detach the original two physical port selections.
    /// 2026-11-28, ac-c64-native-board-rom. Track whether the stock reader replaced the board ROMs.
    /// 2026-11-28, ac-c64-native-saved-jam. Carry the validated MAINCPU jam latch with the detached input.
    /// </summary>
    internal sealed record PreparedInput(ImmutableArray<byte> Bytes, byte ViciiModel, uint DriveNoneMask,
        ViceSnapshotEnvelope Envelope, C64ViceSnapshotStateBridge.GlueFields? Glue,
        C64NativeVicSpriteContinuation? Sprites, VirtualDriveServer.FilenameState? FsDrive,
        C64DigitalPortSelection? DigitalPorts, UserPortSelection? UserPort, bool IncludesRom = false,
        bool CpuJammed = false);

    /// <summary>2026-11-26, TR-VSFLOCKSTEP-RESUME-001 ac-01. Preflight and normalize a separately owned copy.</summary>
        /// <param name="original">The original validated snapshot bytes.</param>
    /// <param name="manifest">The expected native snapshot identity.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Make null-safe ordinal module-name equality explicit; preserve lookup, parsing and exception order.</remarks>
    internal PreparedInput Prepare(ReadOnlySpan<byte> original, ViceSnapshotManifest manifest)
    {
        var envelope = validator.Validate(original, ViceMachineKind.C64Sc, manifest);
        try
        {
            ValidateMemoryExpansion(original, envelope);
            var rom = envelope.Modules.FirstOrDefault(module => string.Equals(module.Name, "C64ROM", StringComparison.Ordinal));
            if (rom is not null && (rom.Major != 0 || rom.Minor != 0 ||
                rom.Length < ViceVsfEnvelopeValidator.ModuleHeaderLength + NativeBoardRomImages.ImageSize))
                throw new InvalidDataException("Unsupported C64ROM version or incomplete ROM images.");
            byte[] normalized = X64ScSnapshotCompatibility.Normalize(original);
            return new PreparedInput(ImmutableArray.Create(normalized),
                X64ScNativeLaunch.ReadViciiModel(normalized), X64ScNativeLaunch.ComputeDriveNoneMask(normalized), envelope,
                ReadGlue(original, envelope), ReadSprites(original, envelope), NativeSnapshotStager.ReadFsDrive(original, envelope),
                ReadDigitalPortSelection(original, envelope), NativeSnapshotStager.ReadUserPort(original, envelope),
                IncludesRom: rom is not null, CpuJammed: ReadCpuJammed(original, envelope));
        }
        catch (InvalidDataException error)
        {
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.InvalidLength, error.Message);
        }
    }

    /// <summary>
    /// 2026-11-28, TR-LOCKSTEP-VSF-001/ac-c64-native-saved-jam. Project the
    /// validated MAINCPU 1.4 latch. The pinned normalizer supplies zero for older versions.
    /// </summary>
        /// <param name="original">The original validated snapshot bytes.</param>
    /// <param name="envelope">The validated snapshot module directory.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Make null-safe ordinal module-name equality explicit; preserve lookup, parsing and exception order.</remarks>
    private static bool ReadCpuJammed(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope)
    {
        var mainCpu = envelope.Modules.Single(module => string.Equals(module.Name, "MAINCPU", StringComparison.Ordinal));
        const int jamInPayload = 15 + 3 * sizeof(uint); // mainc64cpu.c 898-909.
        return mainCpu.Minor == 4 && BinaryPrimitives.ReadUInt32LittleEndian(
            original.Slice(mainCpu.Offset + ViceVsfEnvelopeValidator.ModuleHeaderLength + jamInPayload, sizeof(uint))) != 0;
    }

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-joyport-selectors.
    /// Physical ports 1 and 2 are serialized as JOYPORT0 and JOYPORT1 in pinned joyport.c.
    /// </summary>
        /// <param name="original">The original validated snapshot bytes.</param>
    /// <param name="envelope">The validated snapshot module directory.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Make null-safe ordinal module-name equality explicit; preserve lookup, parsing and exception order.</remarks>
    private static C64DigitalPortSelection? ReadDigitalPortSelection(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope)
    {
        bool? port1 = ReadPort(original, envelope, "JOYPORT0");
        bool? port2 = ReadPort(original, envelope, "JOYPORT1");
        return port1.HasValue && port2.HasValue ? new(port1.Value, port2.Value) : null;

        static bool? ReadPort(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope, string name)
        {
            const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
            var module = envelope.Modules.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.Ordinal));
            if (module is null)
                return null;
            if (module is not { Major: 0, Minor: 0, Length: header + 1 })
                throw new InvalidDataException($"Unsupported {name} framing.");
            return original[module.Offset + header] switch
            {
                0 => false,
                1 => true,
                _ => throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                    $"The registered C64 cannot restore the selected device for {name}.")
            };
        }
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-memhacks-readout. Validate the selected
    /// stock expansion's backing size and bank indices before native read.
    /// </summary>
        /// <param name="original">The original validated snapshot bytes.</param>
    /// <param name="envelope">The validated snapshot module directory.</param>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Make null-safe ordinal module-name equality explicit; preserve lookup, parsing and exception order.</remarks>
    private static void ValidateMemoryExpansion(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope)
    {
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        var selector = envelope.Modules.FirstOrDefault(entry => string.Equals(entry.Name, "C64MEMHACKS", StringComparison.Ordinal));
        if (selector is null)
            return;
        if (selector is not { Major: 0, Minor: 0, Length: header + 1 })
            throw new InvalidDataException("Invalid C64MEMHACKS framing.");
        byte kind = original[selector.Offset + header];
        if (kind == 0)
            return;

        var (name, length, minor) = (C64MemoryExpansionKind)kind switch
        {
            C64MemoryExpansionKind.C64_256K => ("C64_256K", 13 + 0x40000, 0),
            C64MemoryExpansionKind.Plus60K => ("PLUS60K", 3 + 0xF000, 1),
            C64MemoryExpansionKind.Plus256K => ("PLUS256K", 5 + 0x40000, 1),
            _ => throw new InvalidDataException("Invalid native C64 memory expansion selector.")
        };
        var module = envelope.Modules.FirstOrDefault(entry => string.Equals(entry.Name, name, StringComparison.Ordinal));
        if (module is null || module.Major != 0 || module.Minor > minor || module.Length != header + length)
            throw new InvalidDataException($"Invalid {name} snapshot framing.");

        var payload = original.Slice(module.Offset + header, length);
        bool valid = (C64MemoryExpansionKind)kind switch
        {
            C64MemoryExpansionKind.C64_256K => payload[8] <= 3 &&
                payload[9] <= 15 && payload[10] <= 15 && payload[11] <= 15 && payload[12] <= 15,
            C64MemoryExpansionKind.Plus60K => payload[2] <= 1,
            C64MemoryExpansionKind.Plus256K => payload[1] <= 3 && payload[2] <= 3 && payload[3] <= 3,
            _ => false
        };
        if (!valid)
            throw new InvalidDataException($"Invalid {name} bank selection.");
    }

    /// <summary>2026-11-27, ac-c64-native-vic-sprite-continuation. Project the validated stock VIC-II 1.3 payload.</summary>
        /// <param name="original">The original validated snapshot bytes.</param>
    /// <param name="envelope">The validated snapshot module directory.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>
    /// 2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Make null-safe ordinal module-name equality explicit; preserve lookup, parsing and exception order.
    /// 2026-12-16: TR-LOCKSTEP-VSF-001/ac-c64-native-vic-compatible-minor-fields; TEST-SNP-002/ac-01.
    /// The pinned reader uses the same payload layout for all admitted VIC-II 1.x minor versions.
    /// </remarks>
    private static C64NativeVicSpriteContinuation? ReadSprites(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope)
    {
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        var module = envelope.Modules.FirstOrDefault(item => string.Equals(item.Name, "VIC-II", StringComparison.Ordinal));
        return module is { Major: 1, Minor: <= 3 }
            ? C64NativeVicSpriteContinuation.Read(original.Slice(module.Offset + header, module.Length - header))
            : null;
    }

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. Read GLUE 1.0 at the validated original module offset.</summary>
        /// <param name="original">The original validated snapshot bytes.</param>
    /// <param name="envelope">The validated snapshot module directory.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Make null-safe ordinal module-name equality explicit; preserve lookup, parsing and exception order.</remarks>
    private static C64ViceSnapshotStateBridge.GlueFields? ReadGlue(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope)
    {
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        const int length = header + 3;
        var module = envelope.Modules.FirstOrDefault(item => string.Equals(item.Name, "GLUE", StringComparison.Ordinal));
        if (module is null)
            return null; // The stock reader requires GLUE for a real C64 load.
        if (module is not { Major: 1, Minor: 0, Length: length })
            throw new InvalidDataException("Unsupported C64 GLUE module.");
        var fields = original.Slice(module.Offset + header, 3);
        if (fields[0] > 1 || fields[1] > 3)
            throw new InvalidDataException("Unsupported C64 GLUE logic type or video bank.");
        return new(fields[0], fields[1], fields[2] != 0);
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-02/ac-03. Run the native reader and
    /// detach the immutable READY state from the native lease and temporary file.
    /// </summary>
    internal ValueTask<C64ViceSnapshotStateBridge.State> ReadReadyAsync(
        PreparedInput input, ViceMachineModel model, CancellationToken cancellationToken)
        => _stager.ReadAsync(ViceMachineKind.C64Sc, model, input.Bytes,
            native =>
            {
                if (native is not IC64NativeSnapshotRuntime runtime)
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeRuntimeUnavailable,
                        "The acquired VICE runtime cannot load the C64SC continuation.");
                runtime.PrepareSnapshot(input.ViciiModel, input.DriveNoneMask);
            },
            native => C64ViceSnapshotStateBridge.CaptureReadyContinuation(native) with
            {
                Glue = input.Glue,
                VicSprites = input.Sprites,
                FsDrive = input.FsDrive,
                DigitalPorts = input.DigitalPorts,
                UserPort = input.UserPort,
                Rom = input.IncludesRom ? ((IC64NativeSnapshotRuntime)native).ReadSnapshotRom() : null,
                CpuJammed = input.CpuJammed
            }, cancellationToken);
}
