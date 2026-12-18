using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Text;
using ViceSharp.Abstractions;

namespace ViceSharp.Core.Snapshots;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01 and ac-03.
/// Checks VICE's exact container and inclusive module framing before invoking
/// a native reader. The pinned VICE reader remains responsible for each payload.
/// </summary>
public sealed class ViceVsfEnvelopeValidator : IViceSnapshotEnvelopeValidator
{
    private const int MachineOffset = 21;
    private const int MachineLength = 16;
    private const int LegacyHeaderLength = 37;
    private const int CurrentHeaderLength = 58;
    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-tape-session-projection. Byte offset of the payload within a validated module.</summary>
    internal const int ModuleHeaderLength = 22;
    private static ReadOnlySpan<byte> Magic => "VICE Snapshot File\x1a"u8;
    private static ReadOnlySpan<byte> VersionMarker => "VICE Version\x1a"u8;

    /// <inheritdoc />
    public ViceSnapshotEnvelope Validate(ReadOnlySpan<byte> payload, ViceMachineKind expectedMachine,
        ViceSnapshotManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        if (manifest.Machine != expectedMachine)
            throw new ArgumentException("The manifest belongs to a different VICE machine.", nameof(manifest));

        var container = ReadContainer(payload, expectedMachine);
        var rules = manifest.Modules.ToDictionary(rule => rule.Name, StringComparer.Ordinal);
        var missing = rules.Values.Where(rule => rule.Mandatory).Select(rule => rule.Name).ToHashSet(StringComparer.Ordinal);
        var modules = ImmutableArray.CreateBuilder<ViceSnapshotModuleDescriptor>();
        int offset = container.HeaderLength;
        while (offset < payload.Length)
        {
            var remaining = payload[offset..];
            if (remaining.Length < ModuleHeaderLength)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.TrailingData,
                    $"Incomplete VSF module header at offset {offset}.");
            uint length = BinaryPrimitives.ReadUInt32LittleEndian(remaining.Slice(18, 4));
            if (length < ModuleHeaderLength || length > (uint)remaining.Length)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.InvalidLength,
                    $"VSF module at offset {offset} has an invalid inclusive length of {length}.");

            var nameBytes = remaining[..MachineLength];
            int end = nameBytes.IndexOf((byte)0);
            string name = Encoding.ASCII.GetString(end >= 0 ? nameBytes[..end] : nameBytes);
            var module = new ViceSnapshotModuleDescriptor(name, remaining[16], remaining[17], offset, (int)length);
            if (rules.TryGetValue(name, out var rule))
            {
                if (rule.Mandatory && !missing.Remove(name))
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.DuplicateMandatoryModule,
                        $"VSF module '{name}' is required exactly once.");
                if (!rule.Versions.Any(version => version.Major == module.Major
                    && module.Minor >= version.FirstMinor && module.Minor <= version.LastMinor))
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.UnsupportedModuleVersion,
                        $"VSF module '{name}' has unsupported version {module.Major}.{module.Minor}.");
            }
            modules.Add(module);
            offset += module.Length;
        }

        if (missing.Count != 0)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.MissingMandatoryModule,
                $"VSF is missing required modules: {string.Join(", ", missing.Order(StringComparer.Ordinal))}.");
        return new ViceSnapshotEnvelope(container, modules.ToImmutable());
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-01. Apply pinned snapshot_open's
    /// machine terminator and VICE-version marker rules without reading modules.
    /// </summary>
    private static ViceSnapshotContainerDescriptor ReadContainer(ReadOnlySpan<byte> payload, ViceMachineKind machine)
    {
        if (payload.Length < LegacyHeaderLength || !payload[..Magic.Length].SequenceEqual(Magic))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.InvalidLength,
                "Missing or truncated VICE snapshot header.");

        ReadOnlySpan<byte> machineName;
        byte major;
        byte minor;
        switch (machine)
        {
            case ViceMachineKind.C64Sc:
                machineName = "C64SC\0"u8;
                major = 2;
                minor = 0;
                break;
            case ViceMachineKind.Vic20:
                machineName = "VIC20\0"u8;
                major = 3;
                minor = 1;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(machine));
        }

        if (!payload.Slice(MachineOffset, MachineLength).StartsWith(machineName))
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.WrongMachine,
                $"VICE snapshot machine does not match {machine}.");
        if (payload[19] != major || payload[20] != minor)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.UnsupportedContainerVersion,
                $"VICE snapshot version {payload[19]}.{payload[20]} does not match {major}.{minor}.");

        int headerLength = LegacyHeaderLength;
        if (payload[LegacyHeaderLength..].StartsWith(VersionMarker))
        {
            if (payload.Length < CurrentHeaderLength)
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.InvalidLength,
                    "Truncated VICE version block.");
            headerLength = CurrentHeaderLength;
        }
        return new ViceSnapshotContainerDescriptor(machine, major, minor, headerLength);
    }
}
