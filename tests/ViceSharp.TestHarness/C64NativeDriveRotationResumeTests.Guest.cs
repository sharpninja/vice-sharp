using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64NativeDriveRotationResumeTests
{
    private sealed record GuestAccess(long HostClock, ulong DriveClock, ushort Address, bool Write, byte Data,
        Rotation Before, Rotation After, ReferenceCircuit BeforeCircuit, ReferenceCircuit AfterCircuit);

    /// <summary>2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-1541-topology. Report both saved clocks and one live commit.</summary>
    private sealed record DriveServiceRestore(RpcStatusCode Code, long? ReportedClock, long HostClock, long DriveClock,
        ulong Generation);

    /// <summary>2026-11-27, ac-c64-native-public-1541-topology. An incompatible registered board keeps its existing state.</summary>
    private sealed record DriveServiceRejection(RpcStatusCode Code, bool HasStatus, bool ClockUnchanged, bool RamUnchanged,
        ulong Generation, int NativeAcquisitions);

    /// <summary>2026-11-27, ac-c64-native-public-1541-topology. Check actual saved checkpoints at the public boundary.</summary>
    private static void AssertPublic1541Restore(DriveServiceRestore actual) =>
        Assert.Equal(new DriveServiceRestore(RpcStatusCode.Ok, 5391, 5391, 5468, 1), actual);

    /// <summary>2026-11-27, ac-c64-native-public-1541-topology. Check the mismatch without allowing host-only success.</summary>
    private static void AssertPublic1541Rejection(DriveServiceRejection actual) =>
        Assert.Equal(new DriveServiceRejection(RpcStatusCode.FailedPrecondition, false, true, true, 0, 0), actual);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Public 1541 restore mock rejects a lost drive or mutated host.2026-11-27, ac-c64-native-public-1541-topology. Prove the assertions reject bad host and drive outcomes.</summary>
    /// Acceptance:
    [Fact]
    public void Public_1541_restore_mock_rejects_a_lost_drive_or_mutated_host()
    {
        var good = new DriveServiceRestore(RpcStatusCode.Ok, 5391, 5391, 5468, 1);
        AssertPublic1541Restore(good);
        Assert.Throws<EqualException>(() => AssertPublic1541Restore(good with { Code = RpcStatusCode.Unavailable }));
        Assert.Throws<EqualException>(() => AssertPublic1541Restore(good with { ReportedClock = null }));
        Assert.Throws<EqualException>(() => AssertPublic1541Restore(good with { HostClock = 5468 }));
        Assert.Throws<EqualException>(() => AssertPublic1541Restore(good with { DriveClock = 5391 }));
        Assert.Throws<EqualException>(() => AssertPublic1541Restore(good with { Generation = 0 }));
        Assert.Throws<EqualException>(() => AssertPublic1541Restore(good with { Generation = 2 }));
        var rejected = new DriveServiceRejection(RpcStatusCode.FailedPrecondition, false, true, true, 0, 0);
        AssertPublic1541Rejection(rejected);
        Assert.Throws<EqualException>(() => AssertPublic1541Rejection(rejected with { Code = RpcStatusCode.Ok }));
        Assert.Throws<EqualException>(() => AssertPublic1541Rejection(rejected with { HasStatus = true }));
        Assert.Throws<EqualException>(() => AssertPublic1541Rejection(rejected with { ClockUnchanged = false }));
        Assert.Throws<EqualException>(() => AssertPublic1541Rejection(rejected with { RamUnchanged = false }));
        Assert.Throws<EqualException>(() => AssertPublic1541Rejection(rejected with { Generation = 1 }));
        Assert.Throws<EqualException>(() => AssertPublic1541Rejection(rejected with { NativeAcquisitions = 1 }));
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-taken-branch-resume.
    /// Record the mapped data and the latch immediately before a read.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-c64-native-c1541-taken-branch-resume). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct DriveRomRead(long HostClock, ulong DriveClock, ushort Address, byte Data, byte LatchBefore);

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-taken-branch-resume.
    /// The pinned 1541 branch consumes one mapped fall-through read before the target.
    /// </summary>
    private static void AssertTakenFirmwareBranch(IReadOnlyList<DriveRomRead> reads) =>
        Assert.Collection(reads,
            opcode =>
            {
                Assert.Equal((19656L, 5494UL, 0xfe71, 0xf0), (opcode.HostClock, opcode.DriveClock, (int)opcode.Address, (int)opcode.Data));
            },
            dummy => Assert.Equal(new DriveRomRead(19656, 5496, 0xfe73, 0x20, 0x03), dummy),
            target =>
            {
                Assert.Equal((19656L, 5497UL, 0xfe76, 0x20), (target.HostClock, target.DriveClock, (int)target.Address, (int)target.LatchBefore));
            });

    /// <summary>
    /// Use case: Taken firmware branch mock rejects wrong order and latch.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-taken-branch-resume and TEST-SNP-002.
    /// Reject an omitted, duplicated, mistimed or incorrectly latched branch read.
    /// </summary>
    [Fact]
    public void Taken_firmware_branch_mock_rejects_wrong_order_and_latch()
    {
        var opcode = new DriveRomRead(19656, 5494, 0xfe71, 0xf0, 0x02);
        var dummy = new DriveRomRead(19656, 5496, 0xfe73, 0x20, 0x03);
        var target = new DriveRomRead(19656, 5497, 0xfe76, 0x00, 0x20);
        AssertTakenFirmwareBranch([opcode, dummy, target]);
        Reject([opcode, target]);
        Reject([opcode, dummy, dummy, target]);
        Reject([opcode, target, dummy]);
        Reject([opcode with { DriveClock = 5495 }, dummy, target]);
        Reject([opcode, dummy with { HostClock = 19655 }, target]);
        Reject([opcode, dummy with { DriveClock = 5495 }, target]);
        Reject([opcode, dummy with { Address = 0xfe72 }, target]);
        Reject([opcode, dummy with { Data = 0x03 }, target]);
        Reject([opcode, dummy with { LatchBefore = 0x02 }, target]);
        Reject([opcode, dummy, target with { DriveClock = 5496 }]);
        Reject([opcode, dummy, target with { Address = 0xfe75 }]);
        Reject([opcode, dummy, target with { LatchBefore = 0x03 }]);

        static void Reject(DriveRomRead[] wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertTakenFirmwareBranch(wrong));
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-absolute-pcr-store and ac-c64-native-c1541-absolute-port-b-read.
    /// One transfer in the stock absolute-access windows and the relevant pre-access state.
    /// </summary>
    private readonly record struct AbsoluteVia2Transfer(ulong Clock, ushort Address, byte Data,
        bool Write = false, byte? LatchBefore = null, byte? Accumulator = null, byte? Nz = null);

    /// <summary>2026-11-27, ac-c64-native-c1541-absolute-pcr-store. Stock ROM and mapped bus sequence through the successor.</summary>
    private static AbsoluteVia2Transfer[] StockAbsoluteStore() =>
    [
        new(5526, 0xf2bb, 0x8d),
        new(5527, 0xf2bc, 0x0c),
        new(5528, 0xf2bd, 0x1c),
        new(5530, 0x1c0c, 0x0e, Write: true),
        new(5530, 0xf2be, 0xa0, LatchBefore: 0x0e)
    ];

    /// <summary>2026-11-27, ac-c64-native-c1541-absolute-port-b-read. Stock mapped read, then successor register and latch state.</summary>
    private static AbsoluteVia2Transfer[] StockAbsoluteLoad() =>
    [
        new(5614, 0xf9a2, 0xad),
        new(5615, 0xf9a3, 0x00),
        new(5616, 0xf9a4, 0x1c),
        new(5617, 0x1c00, 0xff, LatchBefore: 0x1c),
        new(5618, 0xf9a5, 0x29, LatchBefore: 0xff, Accumulator: 0xff, Nz: 0x80)
    ];

    /// <summary>2026-11-27, ac-c64-native-c1541-absolute-pcr-store and ac-c64-native-c1541-absolute-port-b-read. Check the continuous and bounded observations.</summary>
    private static void AssertAbsoluteVia2(AbsoluteVia2Transfer[] continuous, AbsoluteVia2Transfer[] stoppedAtStore)
    {
        var store = StockAbsoluteStore();
        Assert.Equal(store.Concat(StockAbsoluteLoad()), continuous);
        Assert.Equal(store[..^1], stoppedAtStore);
    }

    /// <summary>
    /// Use case: Absolute via2 mocks reject lumped fetch and late store.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-absolute-pcr-store and ac-c64-native-c1541-absolute-port-b-read.
    /// Reject incorrect operand clocks, transfer order, and boundary effects.
    /// </summary>
    [Fact]
    public void Absolute_via2_mocks_reject_lumped_fetch_and_late_store()
    {
        var store = StockAbsoluteStore();
        var load = StockAbsoluteLoad();
        var stop = store[..^1];
        var continuous = store.Concat(load).ToArray();
        AssertAbsoluteVia2(continuous, stop);

        RejectTransfer(1, store[1] with { Clock = 5528 });
        RejectTransfer(2, store[2] with { Address = 0xf2bc });
        RejectTransfer(3, store[3] with { Clock = 5528 });
        RejectTransfer(3, store[3] with { Write = false });
        RejectTransfer(3, store[3] with { Data = 0x0c });
        RejectTransfer(4, store[4] with { LatchBefore = 0x1c });
        RejectTransfer(6, load[1] with { Clock = 5616 });
        RejectTransfer(8, load[3] with { Clock = 5616 });
        RejectTransfer(8, load[3] with { Address = 0x1c01 });
        RejectTransfer(8, load[3] with { LatchBefore = 0x00 });
        RejectTransfer(9, load[4] with { Accumulator = 0x02 });
        RejectTransfer(9, load[4] with { Nz = 0x02 });
        RejectTransfer(9, load[4] with { LatchBefore = 0x1c });

        var reordered = (AbsoluteVia2Transfer[])continuous.Clone();
        (reordered[3], reordered[4]) = (reordered[4], reordered[3]);
        Assert.Throws<EqualException>(() => AssertAbsoluteVia2(reordered, stop));
        Assert.Throws<EqualException>(() => AssertAbsoluteVia2(continuous, stop[..^1]));
        Assert.Throws<EqualException>(() => AssertAbsoluteVia2(continuous, store));

        void RejectTransfer(int index, AbsoluteVia2Transfer wrong)
        {
            var altered = (AbsoluteVia2Transfer[])continuous.Clone();
            altered[index] = wrong;
            Assert.Throws<EqualException>(() => AssertAbsoluteVia2(altered, stop));
        }
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-ca2-consumes-byte-ready-edge.
    /// One real PCR write and its CPU pin effect.
    /// </summary>
    private sealed record PcrWrite(GuestAccess Access, bool OverflowBefore, bool OverflowAfter, ushort Successor);

    /// <summary>2026-11-27, ac-c64-native-c1541-ca2-consumes-byte-ready-edge. Native gate and reference phase after the second control write.</summary>
    private static PcrWrite StockSecondPcr() => new(
        new GuestAccess(19656, 5667, 0x1c0c, true, 0x0c, StockAfterPortB,
            StockAfterPortB with
            {
                Clock = 5667, Accumulator = 692800, BitCount = 5, ReadShift = 0x222, WriteShift = 0x20,
                ReadyMask = 0x04, ReadyLevel = true, ReadyEdge = false
            },
            StockAfterCircuit, new ReferenceCircuit(0, 2192, 3, 8, 8, 2192, 4294965104, 0, 0)),
        OverflowBefore: false, OverflowAfter: true, Successor: 0xfac6);

    /// <summary>2026-11-27, ac-c64-native-c1541-ca2-consumes-byte-ready-edge. Check the actual second PCR write and CPU state.</summary>
    private static void AssertSecondPcr(PcrWrite actual) => Assert.Equal(StockSecondPcr(), actual);

    /// <summary>
    /// Use case: Byte ready edge ca2 mock rejects lost or early overflow.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-ca2-consumes-byte-ready-edge and TEST-SNP-002.
    /// Reject wrong clock, pin and rotation outcomes in the next guest control write.
    /// </summary>
    [Fact]
    public void Byte_ready_edge_ca2_mock_rejects_lost_or_early_overflow()
    {
        var expected = StockSecondPcr();
        var access = expected.Access;
        AssertSecondPcr(expected with { });
        Reject(expected with { OverflowBefore = true });
        Reject(expected with { OverflowAfter = false });
        Reject(expected with { Successor = 0xfac3 });
        Reject(expected with { Access = access with { DriveClock = 5666 } });
        Reject(expected with { Access = access with { HostClock = 19655 } });
        Reject(expected with { Access = access with { Data = 0x0e } });
        Reject(expected with { Access = access with { Before = access.Before with { ReadyEdge = false } } });
        Reject(expected with { Access = access with { After = access.After with { ReadyEdge = true } } });
        Reject(expected with { Access = access with { After = access.After with { ReadyLevel = false } } });
        Reject(expected with { Access = access with { After = access.After with { ReadyMask = 0x06 } } });
        Reject(expected with { Access = access with { After = access.After with { ReadMode = false } } });
        Reject(expected with { Access = access with { After = access.After with { Accumulator = 692814 } } });
        Reject(expected with { Access = access with { After = access.After with { ReadShift = 0x044 } } });
        Reject(expected with { Access = access with { AfterCircuit = access.AfterCircuit with { Lead = 14 } } });

        static void Reject(PcrWrite wrong) => Assert.Throws<EqualException>(() => AssertSecondPcr(wrong));
    }

    // The first two stock mechanism accesses while the host runs the real saved program.
    private static GuestAccess FirstGuestWrite => new(19656, 5530, 0x1c0c, true, 0x0e,
        StockBefore, StockAfter, StockBeforeCircuit, StockBeforeCircuit);
    private static GuestAccess FirstGuestRead => new(19656, 5617, 0x1c00, false, 0xff,
        StockAfter, StockAfterPortB, StockBeforeCircuit, StockAfterCircuit);

    /// <summary>2026-11-27, ac-c64-native-c1541-guest-via2-resume. Check ordered firmware-originated bus events.</summary>
    private static void AssertGuestAccesses(GuestAccess[] actual) =>
        Assert.Equal(new[] { FirstGuestWrite, FirstGuestRead }, actual);

    /// <summary>
    /// Use case: Firmware via2 resume mock rejects missing or mistimed accesses.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-guest-via2-resume.
    /// Reject a missing, reordered, mistimed or state-inaccurate firmware access.
    /// </summary>
    [Fact]
    public void Firmware_via2_resume_mock_rejects_missing_or_mistimed_accesses()
    {
        AssertGuestAccesses([FirstGuestWrite with { }, FirstGuestRead with { }]);
        Reject([FirstGuestWrite]);
        Reject([FirstGuestRead, FirstGuestWrite]);
        Reject([FirstGuestWrite with { HostClock = 19655 }, FirstGuestRead]);
        Reject([FirstGuestWrite with { DriveClock = 5529 }, FirstGuestRead]);
        Reject([FirstGuestWrite with { Address = 0x1c0f }, FirstGuestRead]);
        Reject([FirstGuestWrite with { Write = false }, FirstGuestRead]);
        Reject([FirstGuestWrite with { Data = 0x0c }, FirstGuestRead]);
        Reject([FirstGuestWrite with { After = StockBefore }, FirstGuestRead]);
        Reject([FirstGuestWrite, FirstGuestRead with { DriveClock = 5618 }]);
        Reject([FirstGuestWrite, FirstGuestRead with { Data = 0xef }]);
        Reject([FirstGuestWrite, FirstGuestRead with { After = StockAfterPortB with { ReadyEdge = false } }]);
        Reject([FirstGuestWrite, FirstGuestRead with { AfterCircuit = StockBeforeCircuit }]);

        static void Reject(GuestAccess[] wrong) =>
            Assert.Throws<EqualException>(() => AssertGuestAccesses(wrong));
    }
}
