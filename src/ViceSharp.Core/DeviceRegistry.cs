using ViceSharp.Abstractions;
using ViceSharp.Chips.Audio;
using ViceSharp.Chips.Vic;
using ViceSharp.Chips.VicIi;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Pla;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.Tape;
using ViceSharp.Core.Vic20;
using ViceSharp.Core.Wiring;
using ViceSharp.Peripherals.C64;
using ViceSharp.RomFetch;

namespace ViceSharp.Core;
// 2026-12-12: Filename-only analyzer repair; declaration, XML documentation and contracts retained.

/// <summary>
/// Default IDeviceRegistry implementation.
/// </summary>
/// <remarks>Analyzer repair context (2026-12-12): TR-SYSTEM-CORE-001 ac-01. Preserve the documented contract while making declarations, comparisons, synchronization or method structure explicit; this records change context, not acceptance.</remarks>
internal sealed class DeviceRegistry : IDeviceRegistry
{
    private readonly List<IDevice> _devices = new();
    private readonly Dictionary<DeviceId, IDevice> _byId = new();
    private readonly Dictionary<DeviceRole, IDevice> _byRole = new();
    private int _ciaIndex;

    public IDevice? GetById(DeviceId id) => _byId.TryGetValue(id, out var device) ? device : null;
    public IReadOnlyList<T> GetAll<T>() where T : IDevice => _devices.OfType<T>().ToList().AsReadOnly();
    public IReadOnlyList<IDevice> All => _devices.AsReadOnly();
    public IDevice? GetByRole(DeviceRole role) => _byRole.TryGetValue(role, out var device) ? device : null;
    public int Count => _devices.Count;

    public void Replace(DeviceRole role, IDevice device)
    {
        if (!_byRole.TryGetValue(role, out var previous))
        {
            Add(device, role);
            return;
        }

        var index = _devices.IndexOf(previous);
        if (index >= 0)
            _devices[index] = device;
        else
            _devices.Add(device);

        _byId.Remove(previous.Id);
        _byId[device.Id] = device;
        _byRole[role] = device;
    }

    public void Add(IDevice device, params DeviceRole[] roles)
    {
        _devices.Add(device);
        _byId[device.Id] = device;

        foreach (var role in roles)
        {
            _byRole[role] = device;
        }

        if (roles.Length != 0)
            return;

        // Register devices by their role for lookup
        if (device is IVideoChip)
            _byRole[DeviceRole.VideoChip] = device;
        else if (device is IAudioChip)
            _byRole[DeviceRole.AudioChip] = device;
        else if (device is ICpu)
            _byRole[DeviceRole.Cpu] = device;
        else if (device is Mos906114)
            _byRole[DeviceRole.Pla] = device;
        else if (device is ICartridgePort)
            _byRole[DeviceRole.CartridgePort] = device;
        else if (device is ICiaChip)
        {
            // Register CIA chips in order (CIA1 first, then CIA2)
            _byRole[_ciaIndex == 0 ? DeviceRole.Cia1 : DeviceRole.Cia2] = device;
            _ciaIndex++;
        }
    }
}
