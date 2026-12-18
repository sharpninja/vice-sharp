using ViceSharp.Abstractions;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, FR-VICE-001 ac-04, TEST-VICE-001 ac-04 and TR-CYCLE-001 ac-04.
/// A CPU-only capture must preserve completed transfers and their actual bytes.
/// </summary>
public sealed class C64CpuBusCaptureTests
{
    private sealed record ProbeResult(byte Read, byte Peek, bool ReadFailureRetained, bool WriteFailureRetained,
        string[] BackingCalls, string[] Transfers);

    /// <summary>
    /// 2026-11-24, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Verify the CPU capture assertions with independent bus responses.
    /// Acceptance: Reject extra reads, invented observations and swallowed failures.
    /// </summary>
    [Fact]
    public void Cpu_bus_capture_assertions_reject_invented_transfers()
    {
        var observed = new ProbeResult(0x42, 0x19, true, true,
            ["read:DC0D", "peek:DC0D", "write:D020:07", "read:FFFF", "write:FFFE:80"],
            ["read:DC0D:42", "write:D020:07"]);
        AssertCapture(observed);

        Assert.ThrowsAny<XunitException>(() => AssertCapture(observed with { Transfers = ["read:DC0D:19", "write:D020:07"] }));
        Assert.ThrowsAny<XunitException>(() => AssertCapture(observed with { Transfers = ["write:D020:07", "read:DC0D:42"] }));
        Assert.ThrowsAny<XunitException>(() => AssertCapture(observed with { Transfers = ["read:DC0D:42", "read:DC0D:42", "write:D020:07"] }));
        Assert.ThrowsAny<XunitException>(() => AssertCapture(observed with { Transfers = ["read:DC0D:42", "peek:DC0D:19", "write:D020:07"] }));
        Assert.ThrowsAny<XunitException>(() => AssertCapture(observed with { Transfers = ["read:DC0D:42", "write:D020:07", "read:FFFF:00"] }));
        Assert.ThrowsAny<XunitException>(() => AssertCapture(observed with { Transfers = ["read:DC0D:42", "write:D020:07", "write:FFFE:80"] }));
        Assert.ThrowsAny<XunitException>(() => AssertCapture(observed with
        {
            BackingCalls = ["read:DC0D", "read:DC0D", "peek:DC0D", "write:D020:07", "read:FFFF", "write:FFFE:80"]
        }));
        Assert.ThrowsAny<XunitException>(() => AssertCapture(observed with { ReadFailureRetained = false }));
        Assert.ThrowsAny<XunitException>(() => AssertCapture(observed with { WriteFailureRetained = false }));
    }

    /// <summary>
    /// 2026-11-24, FR-VICE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Use case: Bind the same assertions to the actual CPU bus decorator.
    /// Acceptance: Only completed CPU reads and writes appear in the captured transfers.
    /// </summary>
    [Fact]
    public void Cpu_bus_capture_forwards_only_real_cpu_transfers()
    {
        var bus = new ScriptedBus();
        var transfers = new List<string>();
        var capture = new C64CpuBusCapture(bus, transfer =>
            transfers.Add($"{(transfer.IsWrite ? "write" : "read")}:{transfer.Address:X4}:{transfer.Data:X2}"));
        var read = capture.Read(0xDC0D);
        var peek = capture.Peek(0xDC0D);
        capture.Write(0xD020, 0x07);
        var readFailure = Record.Exception(() => capture.Read(0xFFFF));
        var writeFailure = Record.Exception(() => capture.Write(0xFFFE, 0x80));
        AssertCapture(new(read, peek, ReferenceEquals(bus.ReadFailure, readFailure),
            ReferenceEquals(bus.WriteFailure, writeFailure), [.. bus.Calls], [.. transfers]));
    }

    private static void AssertCapture(ProbeResult result)
    {
        Assert.Equal(0x42, result.Read);
        Assert.Equal(0x19, result.Peek);
        Assert.True(result.ReadFailureRetained);
        Assert.True(result.WriteFailureRetained);
        Assert.Equal(["read:DC0D", "peek:DC0D", "write:D020:07", "read:FFFF", "write:FFFE:80"], result.BackingCalls);
        Assert.Equal(["read:DC0D:42", "write:D020:07"], result.Transfers);
    }

    private sealed class ScriptedBus : IBus
    {
        public InvalidOperationException ReadFailure { get; } = new("read failed");
        public InvalidOperationException WriteFailure { get; } = new("write failed");
        public List<string> Calls { get; } = [];

        public byte Read(ushort address)
        {
            Calls.Add($"read:{address:X4}");
            return address == 0xDC0D ? (byte)0x42 : throw ReadFailure;
        }

        public void Write(ushort address, byte value)
        {
            Calls.Add($"write:{address:X4}:{value:X2}");
            if (address != 0xD020)
                throw WriteFailure;
        }

        public byte Peek(ushort address)
        {
            Calls.Add($"peek:{address:X4}");
            return 0x19;
        }

        public void RegisterDevice(IAddressSpace device) => throw new NotSupportedException();

        public void UnregisterDevice(IAddressSpace device) => throw new NotSupportedException();
    }
}
