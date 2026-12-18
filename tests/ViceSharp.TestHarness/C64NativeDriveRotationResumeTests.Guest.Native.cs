using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;

namespace ViceSharp.TestHarness;

    /// <summary>Retains the original C64NativeDriveRotationResumeTests evidence contract.</summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-absolute-pcr-store, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-absolute-port-b-read, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-ca2-consumes-byte-ready-edge, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-guest-via2-resume, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-taken-branch-resume, TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-topology. This source maintenance does not authorize acceptance.</para></remarks>
public sealed partial class C64NativeDriveRotationResumeTests
{
    private const string DriveFixture = "active-1541-pending-irq-c64c.vsf";
    private const string DriveFixtureHash = "CF73B45BDAE4417D269C1A7283401954190D6760A977DB2DA56E4BC52440B375";

    /// <summary>
    /// Use case: Native public restore requires matching 1541.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-public-1541-topology and TEST-SNP-002.
    /// Use the same unmounted stock VSF with and without the registered drive hardware.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_restore_requires_matching_1541()
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", DriveFixture);
        byte[] payload = await File.ReadAllBytesAsync(path, cancellation);
        Assert.Equal(DriveFixtureHash, Convert.ToHexString(SHA256.HashData(payload)));
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard();
        var session = new EmulatorRuntimeSession("c64-standalone-native-drive-rejection", board.Architecture, board);
        var ram = Assert.IsAssignableFrom<IMemory>(board.Devices.GetByRole(DeviceRole.SystemRam));
        byte[] oldRam = ram.Span.ToArray();
        long oldClock = board.Clock.TotalCycles;
        ulong oldGeneration = session.SnapshotMutationGeneration;
        var native = new CountingDriveFactory();
        var rejected = await RestorePublicDriveAsync(session, payload, cancellation, native);
        AssertPublic1541Rejection(new(rejected.Status.Code, rejected.EmulatorStatus is not null,
            oldClock == board.Clock.TotalCycles, oldRam.AsSpan().SequenceEqual(ram.Span),
            session.SnapshotMutationGeneration - oldGeneration, native.Acquisitions));

        var branchReads = new List<DriveRomRead>(3);
        AssertGuestAccesses(await RunSavedFirmwareAsync(output, branchReads, publicSnapshot: payload));
        AssertTakenFirmwareBranch(branchReads);
    }

    /// <summary>2026-11-27, ac-c64-native-public-1541-topology. Invoke the same registered service on either board.</summary>
    private static ValueTask<RestoreSnapshotResponse> RestorePublicDriveAsync(EmulatorRuntimeSession session,
        byte[] payload, CancellationToken cancellation, IViceNativeFactory? factory = null)
    {
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        ISnapshotService service = factory is null ? new SnapshotServiceHost(registry) : new SnapshotServiceHost(registry, factory);
        return service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, payload)), cancellation);
    }

    /// <summary>2026-11-27, ac-c64-native-public-1541-topology. Count acquisitions without replacing the actual native runtime.</summary>
    private sealed class CountingDriveFactory : IViceNativeFactory
    {
        private readonly ViceNativeFactory _factory = new();
        public int Acquisitions { get; private set; }

        /// <inheritdoc />
        public ValueTask<IViceNativeLease> AcquireAsync(ViceMachineKind machine, ViceMachineModel model,
            TimeSpan timeout, CancellationToken cancellationToken)
        {
            Acquisitions++;
            return _factory.AcquireAsync(machine, model, timeout, cancellationToken);
        }
    }

    /// <summary>
    /// Use case: Native restore clocks the taken firmware branch dummy read.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-taken-branch-resume and TEST-SNP-002.
    /// Observe the first taken BEQ of the actual restored drive program.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_restore_clocks_the_taken_firmware_branch_dummy_read()
    {
        var branchReads = new List<DriveRomRead>(3);
        await RunSavedFirmwareAsync(output, branchReads);
        AssertTakenFirmwareBranch(branchReads);
    }

    /// <summary>
    /// Use case: Native restore clocks first absolute via2 accesses.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-absolute-pcr-store and ac-c64-native-c1541-absolute-port-b-read.
    /// Observe the real successor ordering both with a continuing run and at the exact store boundary.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_restore_clocks_first_absolute_via2_accesses()
    {
        var continuous = new List<AbsoluteVia2Transfer>(10);
        var stoppedAtStore = new List<AbsoluteVia2Transfer>(4);
        await RunSavedFirmwareAsync(output, absoluteTransfers: continuous);
        await RunSavedFirmwareAsync(output, absoluteTransfers: stoppedAtStore, stopAtDriveClock: 5530);
        AssertAbsoluteVia2([.. continuous], [.. stoppedAtStore]);
    }

    /// <summary>
    /// Use case: Native restore matches CA2 consumption of the pending byte ready edge.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-ca2-consumes-byte-ready-edge and TEST-SNP-002.
    /// Observe the real second PCR write after the native-loaded 1541 begins executing.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_restore_matches_CA2_consumption_of_the_pending_byte_ready_edge()
    {
        var pcrWrites = new List<PcrWrite>(2);
        AssertGuestAccesses(await RunSavedFirmwareAsync(output, pcrWrites: pcrWrites));
        Assert.Equal(2, pcrWrites.Count);
        AssertSecondPcr(pcrWrites[1]);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-guest-via2-resume.
    /// Run the registered coordinator from the saved checkpoints through the first stock VSYNC.
    /// </summary>
    /// <param name="output">The retained firmware trace output.</param>
    /// <param name="branchReads">Optional mapped reads at the first taken branch.</param>
    /// <param name="absoluteTransfers">Optional observer for the first absolute PCR store and Port B read.</param>
    /// <param name="stopAtDriveClock">Optional source boundary for a drive-only continuation.</param>
    /// <param name="pcrWrites">Optional observer for the first two PCR writes and the CPU overflow flag.</param>
    /// <param name="publicSnapshot">The untouched VSF when exercising the public restore route.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-absolute-pcr-store, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-absolute-port-b-read, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-ca2-consumes-byte-ready-edge, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-guest-via2-resume, TR-LOCKSTEP-VSF-001/ac-c64-native-c1541-taken-branch-resume, TR-LOCKSTEP-VSF-001/ac-c64-native-public-1541-topology. This source maintenance does not authorize acceptance.</para></remarks>
    private static async Task<GuestAccess[]> RunSavedFirmwareAsync(ITestOutputHelper output,
        List<DriveRomRead>? branchReads = null, List<AbsoluteVia2Transfer>? absoluteTransfers = null,
        ulong? stopAtDriveClock = null, List<PcrWrite>? pcrWrites = null, byte[]? publicSnapshot = null)
    {
        var drive = await (OpenRestoredDriveAsync(publicSnapshot)).ConfigureAwait(true);
        Assert.Equal(5391L, drive.Rig.Clock.TotalCycles);
        var accesses = new List<GuestAccess>(2);
        var driveMachine = Assert.Single(drive.Rig.Coordinator.Systems.Skip(1));
        var cpu = Assert.IsType<Mos6502>(driveMachine.PrimaryCpu);
        var recorder = new Via2AccessRecorder(drive, accesses, absoluteTransfers, cpu, pcrWrites);
        var rom = Assert.IsAssignableFrom<IAddressSpace>(driveMachine.Devices.GetByRole(DeviceRole.DriveRom));
        var romTrace = new List<string>();
        var romRecorder = new DriveRomAccessRecorder(rom, drive, cpu, romTrace, branchReads, absoluteTransfers);
        drive.Bus.UnregisterDevice(drive.Via);
        drive.Bus.RegisterDevice(recorder);
        drive.Bus.UnregisterDevice(rom);
        drive.Bus.RegisterDevice(romRecorder);
        try
        {
            if (stopAtDriveClock is { } stop)
            {
                while ((ulong)drive.Clock.TotalCycles < stop)
                    drive.Clock.Step();
            }
            else
            {
                drive.Rig.Coordinator.Step(FirstGuestWrite.HostClock - drive.Rig.Clock.TotalCycles);
            }
            return [.. accesses];
        }
        finally
        {
            drive.Bus.UnregisterDevice(recorder);
            drive.Bus.RegisterDevice(drive.Via);
            drive.Bus.UnregisterDevice(romRecorder);
            drive.Bus.RegisterDevice(rom);
            foreach (string access in romTrace)
                output.WriteLine(access);
        }
    }

    /// <summary>
    /// 2026-11-27, ac-c64-native-c1541-guest-via2-resume.
    /// Retain ROM read clocks and CPU phase up to the captured mechanism access window.
    /// 2026-11-27, ac-c64-native-c1541-taken-branch-resume. Sample the data latch before the branch's mapped reads.
    /// 2026-11-27, ac-c64-native-c1541-absolute-pcr-store and ac-c64-native-c1541-absolute-port-b-read. Retain the two absolute operand fetch windows.
    /// </summary>
    private sealed class DriveRomAccessRecorder(IAddressSpace rom, RestoredDrive drive, Mos6502 cpu, List<string> trace,
        List<DriveRomRead>? branchReads, List<AbsoluteVia2Transfer>? absoluteTransfers)
        : IAddressSpace
    {
        public DeviceId Id => rom.Id;
        public string Name => rom.Name;
        public bool HandlesAddress(ushort address) => rom.HandlesAddress(address);
        public byte Peek(ushort address) => rom.Peek(address);
        public void Write(ushort address, byte value) => rom.Write(address, value);
        public void Reset() => rom.Reset();

        /// <summary>Record the actual ROM read and legacy opcode phase without ticking or remapping the chip.</summary>
        public byte Read(ushort address)
        {
            byte latch = drive.Bus.LastBusValue;
            byte value = rom.Read(address);
            ulong clock = drive.Clock.CpuBusSourceClock;
            if (clock <= 5620)
                trace.Add($"MANAGED_DRIVE_ROM,{clock},{address:X4},{value:X2},{cpu.PC:X4},{cpu.DebugOpcodeAddress:X4},{cpu.DebugCycle},{cpu.S:X2}");
            if (clock is >= 5490 and <= 5500 && address is 0xfe71 or 0xfe73 or 0xfe76)
                branchReads?.Add(new DriveRomRead(drive.Rig.Clock.TotalCycles, clock, address, value, latch));
            if ((clock is >= 5520 and <= 5535 && address is >= 0xf2bb and <= 0xf2be)
                || (clock is >= 5610 and <= 5620 && address is >= 0xf9a2 and <= 0xf9a5))
            {
                absoluteTransfers?.Add(address switch
                {
                    0xf2be => new(clock, address, value, LatchBefore: latch),
                    0xf9a5 => new(clock, address, value, LatchBefore: latch, Accumulator: cpu.A, Nz: (byte)(cpu.P & 0x82)),
                    _ => new(clock, address, value)
                });
            }
            return value;
        }
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-guest-via2-resume.
    /// Delegate to the real mapped VIA and sample the first two mechanism accesses.
    /// 2026-11-27, ac-c64-native-c1541-absolute-pcr-store and ac-c64-native-c1541-absolute-port-b-read. Record the ordering of each mapped access with its ROM fetches.
    /// 2026-11-27, ac-c64-native-c1541-ca2-consumes-byte-ready-edge. Observe the second control write and the resulting overflow flag.
    /// </summary>
    private sealed class Via2AccessRecorder(RestoredDrive drive, List<GuestAccess> accesses,
        List<AbsoluteVia2Transfer>? absoluteTransfers, Mos6502 cpu, List<PcrWrite>? pcrWrites) : IAddressSpace
    {
        public DeviceId Id => drive.Via.Id;
        public string Name => drive.Via.Name;
        public bool HandlesAddress(ushort address) => drive.Via.HandlesAddress(address);
        public byte Peek(ushort address) => drive.Via.Peek(address);
        public void Reset() => drive.Via.Reset();

        /// <summary>2026-11-27, ac-c64-native-c1541-guest-via2-resume. Observe a real port read.</summary>
        public byte Read(ushort address)
        {
            if (accesses.Count >= 2 || (address & 15) is not (0 or 1 or 15))
                return drive.Via.Read(address);
            var before = Capture(drive);
            byte latch = drive.Bus.LastBusValue;
            var value = drive.Via.Read(address);
            if (address == 0x1c00)
                absoluteTransfers?.Add(new(drive.Clock.CpuBusSourceClock, address, value, LatchBefore: latch));
            accesses.Add(Measure(address, false, value, before));
            return value;
        }

        /// <summary>2026-11-27, ac-c64-native-c1541-guest-via2-resume. Observe a real mechanism-affecting write.</summary>
        public void Write(ushort address, byte value)
        {
            bool capturePcr = pcrWrites is { Count: < 2 } && address == 0x1c0c;
            bool captureMechanism = accesses.Count < 2 && (address & 15) is 0 or 1 or 2 or 3 or 12 or 15;
            if (!capturePcr && !captureMechanism)
            {
                drive.Via.Write(address, value);
                return;
            }
            var before = Capture(drive);
            bool overflowBefore = (cpu.P & 0x40) != 0;
            drive.Via.Write(address, value);
            if (captureMechanism && address == 0x1c0c)
                absoluteTransfers?.Add(new(drive.Clock.CpuBusSourceClock, address, value, Write: true));
            var measured = Measure(address, true, value, before);
            if (captureMechanism)
                accesses.Add(measured);
            if (capturePcr)
                pcrWrites!.Add(new PcrWrite(measured, overflowBefore, (cpu.P & 0x40) != 0, cpu.PC));
        }

        /// <summary>Capture the actual source clock, data and circuit after the VIA has completed the access.</summary>
        private GuestAccess Measure(ushort address, bool write, byte value, (Rotation Motion, ReferenceCircuit Circuit) before)
        {
            var after = Capture(drive);
            return new GuestAccess(drive.Rig.Clock.TotalCycles, drive.Clock.CpuBusSourceClock,
                address, write, value, before.Motion, after.Motion, before.Circuit, after.Circuit);
        }
    }
}
