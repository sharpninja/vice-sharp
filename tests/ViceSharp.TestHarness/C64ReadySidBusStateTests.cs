using System;
using ViceSharp.Chips.Audio;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64c-ready-sid-bus-restore. Verify
/// the saved latch and decay at the managed SID execution-state boundary.
/// The TEST-SNP-002 production VSF restore gate proves the board-level read.
/// </summary>
/// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64c-ready-sid-bus-restore). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed class C64ReadySidBusStateTests
{
    private const ushort WriteOnlyRegister = 0xD402;
    private const byte SavedBusValue = 0x99;
    private const int SavedDecay = 663_552;
    private const int CyclesBeforeReadyRead = 109_166_178 - 109_163_946;

    /// <summary>
    /// Use case: Sid bus assertions discriminate restored value and decay.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64c-ready-sid-bus-restore.
    /// Prove that the expected VICE results reject a lost byte, a reset
    /// decay count, and a write-only read that refreshes the count.
    /// </summary>
    [Fact]
    public void Sid_bus_assertions_discriminate_restored_value_and_decay()
    {
        AssertRestoredLatch(_ => new BusRead(0x99, 661_320, 661_320), 0x99, 661_320);
        AssertRestoredLatch(_ => new BusRead(0, 0, 0), 0, 0);
        Assert.ThrowsAny<XunitException>(() =>
            AssertRestoredLatch(_ => new BusRead(0, 661_320, 661_320), 0x99, 661_320));
        Assert.ThrowsAny<XunitException>(() =>
            AssertRestoredLatch(_ => new BusRead(0x99, 0, 0), 0x99, 661_320));
        Assert.ThrowsAny<XunitException>(() =>
            AssertRestoredLatch(_ => new BusRead(0x99, 661_320, 663_552), 0x99, 661_320));
        Assert.ThrowsAny<XunitException>(() =>
            AssertRestoredLatch(_ => new BusRead(0x99, 0, 0), 0, 0));
    }

    /// <summary>
    /// Use case: Sid execution state keeps the ready bus value and remaining decay.
    /// Acceptance:
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64c-ready-sid-bus-restore.
    /// Bind the READY and expiry expectations to the real MOS8580 latch.
    /// </summary>
    [Fact]
    public void Sid_execution_state_keeps_the_ready_bus_value_and_remaining_decay()
    {
        var sid = RestoreLatch(SavedDecay);
        for (int index = 0; index < CyclesBeforeReadyRead; index++)
            sid.Tick();
        AssertRestoredLatch(address => ReadBus(sid, address), SavedBusValue, 661_320);

        var almostExpired = RestoreLatch(2);
        AssertRestoredLatch(address => ReadBus(almostExpired, address), SavedBusValue, 2);
        almostExpired.Tick();
        AssertRestoredLatch(address => ReadBus(almostExpired, address), SavedBusValue, 1);
        almostExpired.Tick();
        AssertRestoredLatch(address => ReadBus(almostExpired, address), 0, 0);
    }

    private static Sid8580 RestoreLatch(int remainingCycles)
    {
        var sid = new Sid8580(new BasicBus()) { BaseAddress = 0xD400 };
        var state = sid.CaptureExecutionState();
        state.BusValue = SavedBusValue;
        state.BusValueTtl = remainingCycles;
        sid.InjectExecutionState(state);
        return sid;
    }

    private static BusRead ReadBus(Sid8580 sid, ushort address)
    {
        int decayBefore = sid.DataBusValueTtl;
        byte value = sid.Read(address);
        return new(value, decayBefore, sid.DataBusValueTtl);
    }

    private static void AssertRestoredLatch(Func<ushort, BusRead> read, byte expectedValue, int expectedDecay)
    {
        Assert.Equal(new BusRead(expectedValue, expectedDecay, expectedDecay), read(WriteOnlyRegister));
    }

    /// <summary>Retains the existing BusRead contract declaration and behavior.</summary>
    /// <param name="Value">The existing Value input.</param>
    /// <param name="DecayBefore">The existing DecayBefore input.</param>
    /// <param name="DecayAfter">The existing DecayAfter input.</param>
    /// <remarks>2026-12-12: TEST-SNP-002; TR-LOCKSTEP-VSF-001 (ac-c64c-ready-sid-bus-restore). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct BusRead(byte Value, int DecayBefore, int DecayAfter);
}
