using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, TEST-REU1764-STASH-001, TEST-REU1764-FETCH-001,
/// TEST-REU1764-SWAP-001 and TEST-REU1764-VERIFY-001.
/// Establish transfer and completion observations using pinned reu.c:1243-1469.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-REU1764-ADDRESS-001/ac-length, FR-REU1764-BUS-001/ac-command, FR-REU1764-FETCH-001/ac-fetch, FR-REU1764-STASH-001/ac-stash, FR-REU1764-SWAP-001/ac-swap, FR-REU1764-VERIFY-001/ac-equal, FR-REU1764-VERIFY-001/ac-mismatch, TEST-REU1764-VERIFY-001/ac-equal, TEST-REU1764-VERIFY-001/ac-mismatch, TR-LOCKSTEP-VSF-001/ac-c64-reu-rollback. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64Reu1764TransferTests
{
    /// <summary>Source-observable host bus access. Unclocked verify lookahead is recorded separately.</summary>
    private readonly record struct HostTransfer(int Clock, bool Write, ushort Address, byte Value);

    /// <summary>Register, memory and bus observations at the end of an immediate three-byte transfer.</summary>
    private sealed record Result(byte[] Host, byte[] Expansion, HostTransfer[] Transfers, int DmaClocks,
        ushort HostAddress, int ExpansionAddress, ushort Remaining, byte Command, byte Status, byte Floating);

    /// <summary>Three-byte inputs at host $2000 and expansion $10200.</summary>
    private sealed record Transfer(byte Mode, byte[] Host, byte[] Expansion);

    /// <summary>
    /// 2026-11-26, FR-REU1764-STASH-001 ac-stash, FR-REU1764-FETCH-001 ac-fetch and
    /// FR-REU1764-SWAP-001 ac-swap. Prove the assertions reject wrong clock, direction,
    /// final data, cursor, length, status, command and floating latch.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Copy_and_swap_assertions_reject_corrupt_mock_observations(byte mode)
    {
        var input = new Transfer(mode, [0xa1, 0xb2, 0xc3], [0x11, 0x22, 0x33, 0x44]);
        var observed = RunScript(input);

        AssertCopyAndSwap(input, observed);
        Reject(observed with { Host = [0, .. observed.Host[1..]] });
        Reject(observed with { Expansion = [0, .. observed.Expansion[1..]] });
        Reject(observed with { DmaClocks = observed.DmaClocks + 1 });
        Reject(observed with { Transfers = observed.Transfers.Skip(1).ToArray() });
        Reject(observed with { HostAddress = 0x2002 });
        Reject(observed with { ExpansionAddress = 0x10202 });
        Reject(observed with { Remaining = 0 });
        Reject(observed with { Command = 0x90 });
        Reject(observed with { Status = 0x10 });
        Reject(observed with { Floating = 0x00 });

        void Reject(Result wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertCopyAndSwap(input, wrong));
    }

    /// <summary>2026-11-26, FR-REU1764-VERIFY-001 ac-equal and ac-mismatch. Distinguish the four verify outcomes.</summary>
    [Theory]
    [InlineData(0, 3, 3, 1, 0x50)] // All match.
    [InlineData(1, 3, 3, 1, 0x70)] // Last mismatch.
    [InlineData(2, 3, 2, 1, 0x70)] // Penultimate mismatch and last equal.
    [InlineData(3, 3, 2, 1, 0x30)] // Penultimate and last mismatch.
    [InlineData(4, 2, 1, 2, 0x30)] // First mismatch.
    public void Verify_assertions_reject_extra_clocks_wrong_status_and_wrong_lookahead(
        byte scenario, int clocks, int advance, ushort remaining, byte status)
    {
        var input = VerifyInput(scenario);
        var observed = RunScript(input);
        AssertObserved(observed);
        Assert.ThrowsAny<XunitException>(() => AssertObserved(observed with { Status = (byte)(status ^ 0x40) }));
        Assert.ThrowsAny<XunitException>(() => AssertObserved(observed with { DmaClocks = clocks + 1 }));
        Assert.ThrowsAny<XunitException>(() => AssertObserved(observed with { Transfers = observed.Transfers[..^1] }));
        Assert.ThrowsAny<XunitException>(() => AssertObserved(observed with { Remaining = 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertObserved(observed with { Host = [0, .. input.Host[1..]] }));

        void AssertObserved(Result result) => AssertVerify(input, result, scenario, clocks, advance, remaining, status);
    }

    /// <summary>2026-11-26, TEST-REU1764-STASH-001, TEST-REU1764-FETCH-001 and TEST-REU1764-SWAP-001. Check core transfers on granted clocks.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Core_transfer_matches_mock_proven_copy_and_swap_cases(byte mode)
    {
        var input = new Transfer(mode, [0xa1, 0xb2, 0xc3], [0x11, 0x22, 0x33, 0x44]);
        AssertCopyAndSwap(input, RunDma(input));
    }

    /// <summary>2026-11-26, TEST-REU1764-VERIFY-001 ac-equal and ac-mismatch. Check core verify timing and results.</summary>
    [Theory]
    [InlineData(0, 3, 3, 1, 0x50)]
    [InlineData(1, 3, 3, 1, 0x70)]
    [InlineData(2, 3, 2, 1, 0x70)]
    [InlineData(3, 3, 2, 1, 0x30)]
    [InlineData(4, 2, 1, 2, 0x30)]
    public void Core_verify_matches_mock_proven_clock_and_status_cases(
        byte scenario, int clocks, int advance, ushort remaining, byte status)
    {
        var input = VerifyInput(scenario);
        AssertVerify(input, RunDma(input), scenario, clocks, advance, remaining, status);
    }

    /// <summary>2026-11-26, FR-REU1764-VERIFY-001 ac-equal and ac-mismatch. Independently control mismatch position.</summary>
    private static Transfer VerifyInput(byte scenario)
    {
        var host = new byte[] { 0x11, 0x22, 0x33 };
        if (scenario == 4) host[0] = 0xa1;
        if (scenario is 2 or 3) host[1] = 0xb2;
        if (scenario is 1 or 3) host[2] = 0xc3;
        return new(3, host, [0x11, 0x22, 0x33, 0x44]);
    }

    /// <summary>2026-11-26, TEST-REU1764-VERIFY-001 ac-equal and ac-mismatch. Shared verify assertions.</summary>
    private static void AssertVerify(Transfer input, Result result, byte scenario,
        int clocks, int advance, ushort remaining, byte status)
    {
        var transfers = Enumerable.Range(0, advance)
            .Select(i => new HostTransfer(i, false, (ushort)(0x2000 + i), input.Host[i]))
            .ToList();
        if (scenario is 2 or 3)
            transfers.Add(new HostTransfer(clocks, false, 0x2002, input.Host[2]));
        AssertCommon(result, input, clocks, advance, remaining, status, 0xff);
        Assert.Equal(input.Host, result.Host);
        Assert.Equal(input.Expansion, result.Expansion);
        Assert.Equal(transfers, result.Transfers);
    }

    /// <summary>2026-11-26, TEST-REU1764-STASH-001, TEST-REU1764-FETCH-001, TEST-REU1764-SWAP-001 and TEST-REU1764-VERIFY-001. Clock the real DMA core with a controlled memory seam.</summary>
    private static Result RunDma(Transfer input)
    {
        const int hostBase = 0x2000;
        const int expansionBase = 0x10200;
        byte[] host = [.. input.Host];
        byte[] expansion = new byte[256 * 1024];
        input.Expansion.CopyTo(expansion, expansionBase);
        List<HostTransfer> accesses = [];
        int clock = 0;
        var dma = new Reu1764Dma(expansion, address =>
        {
            var value = host[address - hostBase];
            accesses.Add(new(clock, false, address, value));
            return value;
        }, (address, value) =>
        {
            host[address - hostBase] = value;
            accesses.Add(new(clock, true, address, value));
        });
        dma.Begin((byte)(0x90 | input.Mode), hostBase, expansionBase, (ushort)host.Length, addressControl: 0);
        while (dma.Phase != Reu1764DmaPhase.Inactive)
        {
            Assert.InRange(clock, 0, 6);
            var consumesClock = dma.Phase != Reu1764DmaPhase.VerifyLookahead;
            dma.Advance();
            if (consumesClock)
                clock++;
        }
        return new(host, expansion[expansionBase..(expansionBase + input.Expansion.Length)], [.. accesses],
            clock, dma.HostAddress, dma.ExpansionAddress, (ushort)dma.Remaining, dma.Command,
            (byte)(0x10 | dma.StatusBits), dma.FloatingBus);
    }

    /// <summary>2026-11-26, TEST-REU1764-STASH-001, TEST-REU1764-FETCH-001 and TEST-REU1764-SWAP-001. Shared checks with the real transfer provider.</summary>
    private static void AssertCopyAndSwap(Transfer input, Result observed)
    {
        var mode = input.Mode;
        AssertCommon(observed, input, mode == 2 ? 6 : 3, 3, 1, 0x50,
            mode switch { 0 => 0xc3, 1 => 0x44, _ => 0xff });
        Assert.Equal(mode == 0 ? input.Host : input.Expansion[..3], observed.Host);
        Assert.Equal(mode == 1 ? input.Expansion : [.. input.Host, 0x44], observed.Expansion);
        var expected = new List<HostTransfer>();
        for (int index = 0; index < 3; index++)
        {
            var address = (ushort)(0x2000 + index);
            if (mode != 1)
                expected.Add(new(mode == 2 ? index * 2 : index, false, address, input.Host[index]));
            if (mode != 0)
                expected.Add(new(mode == 2 ? index * 2 + 1 : index, true, address, input.Expansion[index]));
        }
        Assert.Equal(expected, observed.Transfers);
    }

    /// <summary>2026-11-26, FR-REU1764-ADDRESS-001 ac-length and FR-REU1764-BUS-001 ac-command. Check the finished transfer registers and duration.</summary>
    private static void AssertCommon(Result observed, Transfer input, int clocks, int advance, ushort remaining,
        byte status, byte floating)
    {
        Assert.Equal(clocks, observed.DmaClocks);
        Assert.Equal(0x2000 + advance, observed.HostAddress);
        Assert.Equal(0x10200 + advance, observed.ExpansionAddress);
        Assert.Equal(remaining, observed.Remaining);
        Assert.Equal((byte)(0x10 | input.Mode), observed.Command);
        Assert.Equal(status, observed.Status);
        Assert.Equal(floating, observed.Floating);
    }

    /// <summary>
    /// Independent fixed scripts derive each case from the native mode body.
    /// The observations are driven through separate host and expansion memory.
    /// </summary>
    /// <param name="input">The original input test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-REU1764-ADDRESS-001/ac-length, FR-REU1764-BUS-001/ac-command, FR-REU1764-FETCH-001/ac-fetch, FR-REU1764-STASH-001/ac-stash, FR-REU1764-SWAP-001/ac-swap, FR-REU1764-VERIFY-001/ac-equal, FR-REU1764-VERIFY-001/ac-mismatch, TEST-REU1764-VERIFY-001/ac-equal, TEST-REU1764-VERIFY-001/ac-mismatch, TR-LOCKSTEP-VSF-001/ac-c64-reu-rollback. This source maintenance does not authorize acceptance.</para></remarks>
    private static Result RunScript(Transfer input)
    {
        byte[] host = [.. input.Host];
        byte[] expansion = [.. input.Expansion];
        List<HostTransfer> bus = [];
        int clock = 0;

        byte Read(int index)
        {
            var value = host[index];
            bus.Add(new(clock, false, (ushort)(8192 + index), value));
            clock++;
            return value;
        }

        void Write(int index, byte value)
        {
            host[index] = value;
            bus.Add(new(clock, true, (ushort)(8192 + index), value));
            clock++;
        }

        switch (input.Mode)
        {
            case 0:
                expansion[0] = Read(0);
                expansion[1] = Read(1);
                expansion[2] = Read(2);
                return PublishScriptedTransfer(3,1,16,80,expansion[2], host, expansion, bus, clock);
            case 1:
                Write(0, expansion[0]);
                Write(1, expansion[1]);
                Write(2, expansion[2]);
                return PublishScriptedTransfer(3,1,17,80,expansion[3], host, expansion, bus, clock);
            case 2:
                var first = Read(0);
                Write(0, expansion[0]);
                expansion[0] = first;
                var second = Read(1);
                Write(1, expansion[1]);
                expansion[1] = second;
                var third = Read(2);
                Write(2, expansion[2]);
                expansion[2] = third;
                return PublishScriptedTransfer(3,1,18,80,255, host, expansion, bus, clock);
            default:
                if (Read(0) != expansion[0])
                {
                    clock++;
                    return PublishScriptedTransfer(1,2,19,48,255, host, expansion, bus, clock);
                }
                if (Read(1) != expansion[1])
                {
                    clock++;
                    bus.Add(new(clock, false, 8194, host[2]));
                    return PublishScriptedTransfer(2,1,19,host[2] == expansion[2] ? (byte)112 : (byte)48,255, host, expansion, bus, clock);
                }
                return PublishScriptedTransfer(3,1,19,Read(2) == expansion[2] ? (byte)80 : (byte)112,255, host, expansion, bus, clock);
        }
    }

    /// <summary>Performs the unchanged Publish local-function body for RunScript with explicit stable captures.</summary>
    /// <param name="progress">The unchanged progress input to the original local function.</param>
    /// <param name="count">The unchanged count input to the original local function.</param>
    /// <param name="command">The unchanged command input to the original local function.</param>
    /// <param name="status">The unchanged status input to the original local function.</param>
    /// <param name="latch">The unchanged latch input to the original local function.</param>
    /// <param name="host">The original host fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="expansion">The original expansion fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="bus">The original bus fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="clock">The original clock fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-reu-rollback. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static Result PublishScriptedTransfer(int progress, ushort count, byte command, byte status, byte latch, byte[] host, byte[] expansion, List<HostTransfer> bus, int clock) =>
            new(host, expansion, [.. bus], clock, (ushort)(8192 + progress), 66048 + progress,
                count, command, status, latch);
}
