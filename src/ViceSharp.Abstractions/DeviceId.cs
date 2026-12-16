namespace ViceSharp.Abstractions;

/// <summary>
/// Strongly typed identifier for devices.
/// </summary>
/// <remarks>2026-12-12: Declaration copied from IDevice.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public readonly struct DeviceId : IEquatable<DeviceId>
{
    public uint Value { get; }

    public DeviceId(uint value)
    {
        Value = value;
    }

    public bool Equals(DeviceId other) => Value == other.Value;
    public override bool Equals(object? obj) => obj is DeviceId other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode();
    public override string ToString() => $"Device#{Value}";

    public static bool operator ==(DeviceId left, DeviceId right) => left.Equals(right);
    public static bool operator !=(DeviceId left, DeviceId right) => !left.Equals(right);
}