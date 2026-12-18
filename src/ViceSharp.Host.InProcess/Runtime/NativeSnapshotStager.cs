using System.Buffers.Binary;
using System.Collections.Immutable;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Serial;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;

namespace ViceSharp.Host.Runtime;

/// <summary>
/// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-02/ac-03.
/// Load an owned VSF into a paused lease and copy its state before live apply.
/// </summary>
internal sealed class NativeSnapshotStager(IViceNativeFactory factory)
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-fsdrive-filename.
    /// 2026-11-28, ac-02. Both models install the exact FSDRIVE workspace and cursor.
    /// </summary>
        /// <param name="original">The original validated snapshot bytes.</param>
    /// <param name="envelope">The validated snapshot module directory.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Make null-safe ordinal module-name equality explicit; preserve lookup, parsing and exception order.</remarks>
    internal static VirtualDriveServer.FilenameState? ReadFsDrive(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope)
    {
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        const int bufferLength = VirtualDriveServer.FilenameBufferLength;
        var module = envelope.Modules.FirstOrDefault(item => string.Equals(item.Name, "FSDRIVE", StringComparison.Ordinal));
        if (module is null)
            return null; // The native loader handles missing mandatory modules.
        if (module is not { Major: 0, Minor: 0, Length: header + bufferLength + sizeof(ushort) })
            throw new InvalidDataException("Unsupported FSDRIVE module.");
        var payload = original.Slice(module.Offset + header, module.Length - header);
        ushort cursor = BinaryPrimitives.ReadUInt16LittleEndian(payload[bufferLength..]);
        if (cursor >= bufferLength)
            throw new InvalidDataException("The loaded FSDRIVE filename cursor exceeds its workspace.");
        return new(ImmutableArray.Create(payload[..bufferLength]), cursor);
    }

    /// <summary>2026-11-27, ac-native-userport-selection. Decode independent active byte and device ID before native acquisition.</summary>
        /// <param name="original">The original validated snapshot bytes.</param>
    /// <param name="envelope">The validated snapshot module directory.</param>
    /// <returns>The result of the existing operation, including its unchanged failure or default outcome.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-01. Make null-safe ordinal module-name equality explicit; preserve lookup, parsing and exception order.</remarks>
    internal static UserPortSelection? ReadUserPort(ReadOnlySpan<byte> original, ViceSnapshotEnvelope envelope)
    {
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        var module = envelope.Modules.FirstOrDefault(entry => string.Equals(entry.Name, "USERPORT", StringComparison.Ordinal));
        if (module is null)
            return null;
        if (module is not { Major: 1, Minor: 0, Length: header + 2 })
            throw new InvalidDataException("Invalid USERPORT framing.");
        var saved = original[(module.Offset + header)..];
        if (saved[1] != 0)
            throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.ManagedValidationFailed,
                "The selected USERPORT device has no managed state transfer.");
        return new UserPortSelection(saved[0], saved[1]);
    }

    /// <summary>
    /// Stage the input outside the live machine lock. The supplied callbacks
    /// prepare the selected machine and detach the post-load values.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-native-restore-after-session-close. Configure asynchronous lease disposal explicitly after the existing temporary-directory cleanup, retaining acquisition, callback and cancellation order.</remarks>
    internal async ValueTask<T> ReadAsync<T>(ViceMachineKind machine, ViceMachineModel model, ImmutableArray<byte> bytes, Action<IViceNative> prepare, Func<IViceNative, T> capture, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lease = await factory.AcquireAsync(machine, model, TimeSpan.FromSeconds(10), cancellationToken).ConfigureAwait(false);
        await using (lease.ConfigureAwait(false))
        {
            var native = lease.Native;
            var directory = Directory.CreateTempSubdirectory("vice-sharp-vsf-");
            try
            {
                var path = Path.Combine(directory.FullName, "input.vsf");
                await File.WriteAllBytesAsync(path, bytes.AsMemory(), cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                prepare(native);
                cancellationToken.ThrowIfCancellationRequested();
                int result = native.ReadSnapshot(path);
                cancellationToken.ThrowIfCancellationRequested();
                if (result != 0)
                    throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeReadFailed, $"The pinned {machine} snapshot reader returned {result}.");
                var state = capture(native);
                cancellationToken.ThrowIfCancellationRequested();
                return state;
            }
            catch (EntryPointNotFoundException)
            {
                throw new ViceSnapshotCompatibilityException(ViceSnapshotErrorCode.NativeRuntimeUnavailable, $"The acquired VICE runtime is missing the {machine} snapshot ABI.");
            }
            finally
            {
                directory.Delete(recursive: true);
            }
        }
    }
}
