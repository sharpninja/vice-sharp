using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;

namespace ViceSharp.Architectures.Adhoc;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed class AdhocDeviceRegistry : IDeviceRegistry
{
    private readonly List<IDevice> _devices;
    private readonly Dictionary<DeviceId, IDevice> _byId = new();

    public AdhocDeviceRegistry(IReadOnlyList<IDevice> devices)
    {
        _devices = devices.ToList();
        foreach (var device in _devices)
        {
            _byId[device.Id] = device;
        }
    }

    public IDevice? GetById(DeviceId id) =>
        _byId.TryGetValue(id, out var device) ? device : null;

    public IReadOnlyList<T> GetAll<T>() where T : IDevice =>
        _devices.OfType<T>().ToList().AsReadOnly();

    public IReadOnlyList<IDevice> All => _devices.AsReadOnly();

    public IDevice? GetByRole(DeviceRole role) => null;

    public int Count => _devices.Count;
}
