using System.Buffers.Binary;
using System.Security.Cryptography;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C1541;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Chips.Serial;
using ViceSharp.Chips.Vic;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Core.Vic20;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

/// <summary>
/// 2026-11-28, TR-LOCKSTEP-VSF-001 ac-01/ac-02/ac-03 and TEST-SNP-002.
/// Compare the detached board state from both retained stock xvic fixtures.
/// </summary>
public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>2026-11-28, ac-vic20-native-maincpu-pending-nmi. Check the first fetch and the sequenced vector without an asserted VIA pin.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-01, ac-02, ac-03, ac-vic20-native-maincpu-pending-nmi). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData(2, 0xea, true)]
    [InlineData(1, 0xea, false)]
    [InlineData(2, 0x1d0, false)]
    [InlineData(3, 0x1d0, true)]
    [InlineData(3, 0x00, false)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Saved_nmi_is_latched_independently_of_its_via_pin(int age, int opcode, bool admitted)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-xvic-pal-unexpanded.vsf");
        byte[] bytes = await File.ReadAllBytesAsync(path, cancellation);
        var validator = new ViceVsfEnvelopeValidator();
        var manifest = new ViceSnapshotManifest(ViceMachineKind.Vic20, []);
        var module = Assert.Single(validator.Validate(bytes, ViceMachineKind.Vic20, manifest).Modules,
            item => string.Equals(item.Name, "MAINCPU", StringComparison.Ordinal));
        int offset = module.Offset + ViceVsfEnvelopeValidator.ModuleHeaderLength;
        ulong clock = BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(offset));
        bytes[offset + 14] = 0x20;
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + 15), opcode);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(offset + 39), clock - (uint)age);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset + 79), 1);
        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), validator);
        var input = reader.Prepare(bytes);
        var staged = await reader.ReadAsync(input, ViceMachineModel.Vic20Pal, cancellation);

        var builder = new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider());
        var factory = new DefaultEmulatorRuntimeFactory(builder, [new Vic20Descriptor("vic20")], "vic20");
        var session = factory.Create(new CreateEmulatorSessionRequest("vic20", TrueDrive: true));
        var machine = session.Machine;
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var before = machine.GetState();
        var revert = Vic20NativeBoardRestore.Apply(machine, staged.Board, input.Memory, input.KeyboardRows,
            input.KeyboardColumns, input.JoyPort, staged.VisibleRaster, input.FsDrive, input.UserPort);
        var via = Assert.IsType<Via6522>(machine.Devices.GetByRole(DeviceRole.Via1));
        Assert.Equal(0, via.Peek(0x911d) & 0x80);
        machine.Clock.Step();
        Assert.Equal(admitted ? 6 : 0, cpu.DebugInterruptSequenceRemaining);
        if (admitted)
        {
            machine.Clock.Step(5);
            Assert.Equal(unchecked((byte)(staged.Board.Cpu.S - 3)), cpu.S);
            Assert.Equal(0, cpu.P & 4);
            machine.Clock.Step();
            Assert.Equal(4, cpu.P & 4);
            Assert.Equal((ushort)(machine.Bus.Peek(0xfffa) | machine.Bus.Peek(0xfffb) << 8), cpu.PC);
        }
        revert();
        Assert.Equal(before, machine.GetState());
    }

    /// <summary>2026-11-28, ac-vic20-native-maincpu-released-irq. Test saved IRQ eligibility at the first resumed fetch.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-01, ac-02, ac-03, ac-vic20-native-maincpu-released-irq). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData(2, 0xea, false, 1, true)]
    [InlineData(2, 0xea, false, 0, false)]
    [InlineData(2, 0x1d0, false, 2, false)]
    [InlineData(3, 0x1d0, false, 1, true)]
    [InlineData(2, 0x458, false, 1, false)]
    [InlineData(2, 0xea, true, 1, false)]
    [InlineData(2, 0x278, true, 1, true)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Saved_released_irq_obeys_first_fetch_boundary(int age, int opcode, bool masked,
        int clocksUntilExpiry, bool admitted)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-xvic-pal-unexpanded.vsf");
        byte[] bytes = await File.ReadAllBytesAsync(path, cancellation);
        var validator = new ViceVsfEnvelopeValidator();
        var manifest = new ViceSnapshotManifest(ViceMachineKind.Vic20, []);
        var module = Assert.Single(validator.Validate(bytes, ViceMachineKind.Vic20, manifest).Modules,
            item => string.Equals(item.Name, "MAINCPU", StringComparison.Ordinal));
        int offset = module.Offset + ViceVsfEnvelopeValidator.ModuleHeaderLength;
        ulong clock = BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(offset));
        bytes[offset + 14] = (byte)(masked ? 0x24 : 0x20);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(offset + 15), opcode);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(offset + 31), clock - (uint)age);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(offset + 47), clock + (uint)clocksUntilExpiry);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset + 79), 0x40);
        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), validator);
        var input = reader.Prepare(bytes);
        var staged = await reader.ReadAsync(input, ViceMachineModel.Vic20Pal, cancellation);

        var builder = new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider());
        var factory = new DefaultEmulatorRuntimeFactory(builder, [new Vic20Descriptor("vic20")], "vic20");
        var session = factory.Create(new CreateEmulatorSessionRequest("vic20", TrueDrive: true));
        var machine = session.Machine;
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var before = machine.GetState();
        var revert = Vic20NativeBoardRestore.Apply(machine, staged.Board, input.Memory, input.KeyboardRows,
            input.KeyboardColumns, input.JoyPort, staged.VisibleRaster, input.FsDrive, input.UserPort);
        machine.Clock.Step();
        Assert.Equal(admitted ? 6 : 0, cpu.DebugInterruptSequenceRemaining);
        if (admitted)
        {
            Assert.Equal(staged.Board.Cpu.S, cpu.S);
            machine.Clock.Step(4);
            Assert.Equal(unchecked((byte)(staged.Board.Cpu.S - 3)), cpu.S);
            Assert.Equal(staged.Board.Cpu.PC >> 8, machine.Bus.Peek((ushort)(0x100 | staged.Board.Cpu.S)));
            machine.Clock.Step(2);
            Assert.Equal((ushort)(machine.Bus.Peek(0xfffe) | machine.Bus.Peek(0xffff) << 8), cpu.PC);
        }
        revert();
        Assert.Equal(before, machine.GetState());
    }

    /// <summary>2026-11-28, ac-vic20-native-standard-cart. Restore a stock generic ROM through the public VIC-20 service.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-01, ac-02, ac-03, ac-vic20-native-standard-cart). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData("pal", "vic20", 0x10, 0xa000, 0x0000, 0x2000)]
    [InlineData("ntsc", "vic20ntsc", 0x06, 0x2000, 0x2000, 0x4000)]
    [InlineData("ntsc", "vic20ntsc", 0x0e, 0x2000, 0x2000, 0x6000)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Stock_generic_block_rom_restores_through_the_public_service(string standard, string profile,
        int blocks, int guestStart, int cartOffset, int length)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", $"ready-xvic-{standard}-unexpanded.vsf");
        byte[] original = await File.ReadAllBytesAsync(path, cancellation);
        var builder = new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider());
        var factory = new DefaultEmulatorRuntimeFactory(builder, [new Vic20Descriptor(profile)], profile);
        var registry = new EmulatorRuntimeRegistry();
        var session = factory.Create(new CreateEmulatorSessionRequest(profile, TrueDrive: true));
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        var manifest = new ViceSnapshotManifest(ViceMachineKind.Vic20, []);
        var modules = new ViceVsfEnvelopeValidator().Validate(original, ViceMachineKind.Vic20, manifest);
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        var carts = Assert.Single(modules.Modules, module => string.Equals(module.Name, "VIC20CART", StringComparison.Ordinal));
        byte[] selector = new byte[header + 9];
        PopulateOriginalCartridgeSelector(selector, header);
        byte[] cart = new byte[header + 8 + 0x12000];
        PopulateOriginalCartridgeHeader(cart, header, blocks);
        int romStart = header + 8 + 0x9000 + cartOffset;
        cart[romStart] = 0x66;
        cart[romStart + length - 1] = 0x5a;
        byte[] withCart = [.. original.AsSpan(0, carts.Offset), .. selector,
            .. original.AsSpan(carts.Offset + carts.Length), .. cart];
        byte[] withoutPayload = withCart[..^cart.Length];
        var rejected = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 100002, withoutPayload)), cancellation);
        Assert.Equal(RpcStatusCode.InvalidArgument, rejected.Status.Code);
        await AssertUnsupportedCartSelectorsRejectBeforeNative(registry, session, withCart, carts.Offset, cart.Length, cancellation);

        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var input = reader.Prepare(withCart);
        var model = string.Equals(standard, "ntsc", StringComparison.Ordinal) ? ViceMachineModel.Vic20Ntsc : ViceMachineModel.Vic20Pal;
        var staged = await reader.ReadAsync(input, model, cancellation);
        var port = Assert.Single(session.Machine.Devices.GetAll<Vic20ExpansionCartPort>());
        byte before = session.Machine.Bus.Peek((ushort)guestStart);
        var transfer = Vic20NativeBoardRestore.Prepare(session.Machine, staged.Board, input.Memory, input.KeyboardRows,
            input.KeyboardColumns, input.JoyPort, staged.VisibleRaster, input.FsDrive, input.UserPort, input.StandardCartridge);
        AssertOriginalCartridgeTransferRollback(transfer, port, before, session, guestStart);

        var result = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
            new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 100002, withCart)), cancellation);
        Assert.True(result.Status.Code == RpcStatusCode.Ok, result.Status.Message);
        var bus = session.Machine.Bus;
        AssertOriginalStandardCartridgeMap(bus, guestStart, length, port);
        var attachment = session.MediaAttachments[MediaSlot.Cartridge];
        Assert.True(attachment.IsAttached && attachment.IsReadOnly && attachment.AppliedToRuntime);
        Assert.Equal(cart.AsSpan(romStart, length).ToArray(), await File.ReadAllBytesAsync(attachment.FilePath, cancellation));
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-public-ready-restore.
    /// Exercise the normal public restore request on the VIC-20 and its coordinated 1540.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-vic20-native-public-ready-restore). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore. Contiguous typed helpers preserve prior repairs, assertions, fixtures and callback argument aliases; no acceptance claim.</remarks>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore. Contiguous typed helpers preserve prior repairs, assertions, fixtures and callback argument aliases; no acceptance claim.</remarks>
    [Theory]
    [InlineData("pal", "vic20", 79936L, 88608L)]
    [InlineData("ntsc", "vic20ntsc", 82934L, 84825L)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Public_ready_restore_installs_the_1540_checkpoint(string standard, string profile,
        long driveClock, long lastHostClock)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf",
            $"ready-xvic-{standard}-unexpanded.vsf");
        byte[] bytes = await File.ReadAllBytesAsync(fixture, cancellation);
        var builder = new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider());
        List<(ReadyHostFetch Fetch, bool IsWrite)> transfers = [];
        IClock? observingClock = null;
        var capture = new Vic20CpuBusBuilder(builder, transfer =>
        {
            if (observingClock is not null)
                transfers.Add((new(observingClock.TotalCycles, transfer.Address, transfer.Data), transfer.IsWrite));
        });

        var (registry, standalone, session, rig, drive, saved, service) = CreateReadyRestoreSessions(capture, profile, bytes);
        var before = standalone.Machine.GetState();
        var denied = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(standalone.SessionId, saved), cancellation);
        Assert.Equal(RpcStatusCode.FailedPrecondition, denied.Status.Code);
        Assert.Equal(before, standalone.Machine.GetState());

        var model = string.Equals(standard, "ntsc", StringComparison.Ordinal) ? ViceMachineModel.Vic20Ntsc : ViceMachineModel.Vic20Pal;
        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var input = reader.Prepare(bytes);
        var staged = await reader.ReadAsync(input, model, cancellation);
        // 2026-11-28, ac-vic20-native-maincpu-empty-trap. Both retained READY files carry this host-only flag.
        Assert.Equal(8u, staged.Board.Pipeline.GlobalPendingInt);
        var driveRam = Assert.IsAssignableFrom<IMemory>(drive.Devices.GetByRole(DeviceRole.DriveRam));
        var bus = Assert.IsType<InterSystemBus>(rig.IecBus);

        AssertReadyRollbackProbe(rig, drive, driveRam, bus, registry, session, input, staged, cancellation);

        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId, saved), cancellation);

        AssertReadyInstalledClocks(restored, rig, drive, driveClock, lastHostClock);

        AssertReadyIecPulls(staged, driveRam, drive, bus);

        // 2026-11-28, ac-vic20-native-ready-host-branch-clocks. Keep the
        // mapped ROM object, so a KERNAL read still leaves the C-bus latch alone.
        var hostBus = Assert.IsType<BasicBus>(rig.Bus);
        byte savedData = hostBus.LastBusValue;
        observingClock = rig.Clock;
        try
        {
            rig.Coordinator.Step(7);
        }
        finally
        {
            observingClock = null;
        }
        Assert.DoesNotContain(transfers, transfer => transfer.IsWrite);
        AssertReadyHostFetches(transfers.Select(transfer => transfer.Fetch).ToArray());
        Assert.Equal(savedData, hostBus.LastBusValue);
    }

    /// <summary>2026-11-28, ac-vic20-native-ready-host-branch-clocks. One physical host ROM read at a closing gate.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-01, ac-02, ac-03, ac-vic20-native-ready-host-branch-clocks). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct ReadyHostFetch(long ClosingGate, ushort Address, byte Value);

    /// <summary>
    /// 2026-11-28, ac-vic20-native-ready-host-branch-clocks. Verify that the comparator rejects a grouped,
    /// missing, extra or changed fetch from the published READY boundary.
    /// </summary>
    [Fact]
    public void Mock_ready_host_fetches_reject_missing_and_grouped_reads()
    {
        ReadyHostFetch[] observed =
        [
            new(100003, 0xFDBA, 0xF0), new(100004, 0xFDBB, 0x22), new(100005, 0xFDBC, 0xB0),
            new(100006, 0xFDDE, 0x90), new(100007, 0xFDDF, 0xCF), new(100008, 0xFDE0, 0xA5),
            new(100009, 0xFDAF, 0xE6)
        ];
        AssertReadyHostFetches(observed);
        Assert.ThrowsAny<XunitException>(() => AssertReadyHostFetches([.. observed, observed[^1]]));
        for (var index = 0; index < observed.Length; index++)
        {
            var earlier = observed[index];
            Reject(earlier with { ClosingGate = earlier.ClosingGate - 1 });
            Reject(earlier with { Address = (ushort)(earlier.Address ^ 1) });
            Reject(earlier with { Value = (byte)(earlier.Value ^ 1) });
            Assert.ThrowsAny<XunitException>(() => AssertReadyHostFetches(
                [.. observed[..index], .. observed[(index + 1)..]]));

            void Reject(ReadyHostFetch wrong)
            {
                var changed = (ReadyHostFetch[])observed.Clone();
                changed[index] = wrong;
                Assert.ThrowsAny<XunitException>(() => AssertReadyHostFetches(changed));
            }
        }
    }

    /// <summary>2026-11-28, ac-vic20-native-ready-host-branch-clocks. Match the exact bus window observed on both stock xvic standards.</summary>
    private static void AssertReadyHostFetches(IReadOnlyList<ReadyHostFetch> reads)
    {
        ReadyHostFetch[] stock =
        [
            new(100003, 0xFDBA, 0xF0), new(100004, 0xFDBB, 0x22), new(100005, 0xFDBC, 0xB0),
            new(100006, 0xFDDE, 0x90), new(100007, 0xFDDF, 0xCF), new(100008, 0xFDE0, 0xA5),
            new(100009, 0xFDAF, 0xE6)
        ];
        Assert.Equal(stock, reads);
    }

    /// <summary>
    /// 2026-11-28, ac-vic20-native-ready-host-branch-clocks. Observe the host CPU without changing device mappings.
    /// 2026-12-22, TR-LOCKSTEP-VSF-001/ac-vic20-ready-mapped-fetch-observer. Select the mapped fetch reference used by the retained physical reads.
    /// </summary>
    private sealed class Vic20CpuBusBuilder(ArchitectureBuilder inner, Action<C64CpuBusTransfer> observe) : IArchitectureBuilder
    {
        /// <inheritdoc />
        public IMachine Build(IArchitectureDescriptor descriptor) => descriptor is Vic20Descriptor
            ? inner.BuildVic20Machine(descriptor, bus => new C64CpuBusCapture(bus, observe), usePackedKernalFetch: false)
            : inner.Build(descriptor);
    }

    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-board-rom. Stage the
    /// pinned reader's optional ROM images and check the CPU and video maps.
    /// </summary>
    [Theory]
    [InlineData("pal", "vic20", ViceMachineModel.Vic20Pal)]
    [InlineData("ntsc", "vic20ntsc", ViceMachineModel.Vic20Ntsc)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Restores_optional_stock_board_roms(string standard, string profile, ViceMachineModel model)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf",
            $"ready-xvic-{standard}-unexpanded.vsf");
        byte[] original = await File.ReadAllBytesAsync(fixture, cancellation);
        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var machine = MachineTestFactory.CreateVic20Machine(profile);
        var vic = Assert.IsType<Mos6561>(machine.Devices.GetByRole(DeviceRole.VideoChip));
        byte[] oldKernal = ReadRom(0xE000, 0x2000);
        byte[] oldBasic = ReadRom(0xC000, 0x2000);
        byte[] oldChargen = ReadRom(0x8000, 0x1000);

        var noRom = await reader.ReadAsync(reader.Prepare(original), model, cancellation);
        Assert.Null(noRom.Board.Rom);
        var undoNoRom = Apply(noRom);
        AssertOriginalRoms();
        undoNoRom();
        var (kernal, basic, chargen) = CreateOriginalOptionalRomBytes(oldKernal, oldBasic, oldChargen);
        byte[] modified = MakeSnapshotWithRoms(1 + 0x5000);
        CopyOriginalOptionalRomPayload(kernal, basic, chargen, modified, original);
        var shortRom = Assert.Throws<ViceSnapshotCompatibilityException>(() =>
            reader.Prepare(MakeSnapshotWithRoms(0x5000)));
        Assert.Equal(ViceSnapshotErrorCode.InvalidLength, shortRom.Code);

        var staged = await reader.ReadAsync(reader.Prepare(modified), model, cancellation);
        var rom = Assert.IsType<NativeBoardRomImages>(staged.Board.Rom);
        AssertOriginalOptionalRomExport(rom, kernal, basic, chargen);
        var undoRom = Apply(staged);
        Assert.Equal(kernal, ReadRom(0xE000, 0x2000));
        Assert.Equal(basic, ReadRom(0xC000, 0x2000));
        Assert.Equal(chargen, ReadRom(0x8000, 0x1000));
        Assert.Equal(chargen[0x5A], vic.VideoMemoryRead!(0x805A).Data);
        Assert.Equal(Vic20ExpansionCartKind.None,
            Assert.Single(machine.Devices.GetAll<Vic20ExpansionCartPort>()).AttachedKind);
        undoRom();
        AssertOriginalRoms();

        Action Apply(Vic20ViceSnapshotReader.StagedState state)
        {
            var input = state.Input;
            return Vic20NativeBoardRestore.Apply(machine, state.Board, input.Memory, input.KeyboardRows,
                input.KeyboardColumns, input.JoyPort, state.VisibleRaster, input.FsDrive);
        }

        byte[] ReadRom(int address, int count) =>
            Enumerable.Range(address, count).Select(address => machine.Bus.Peek((ushort)address)).ToArray();

        void AssertOriginalRoms()
        {
            Assert.Equal(oldKernal, ReadRom(0xE000, 0x2000));
            Assert.Equal(oldBasic, ReadRom(0xC000, 0x2000));
            Assert.Equal(oldChargen, ReadRom(0x8000, 0x1000));
            Assert.Equal(oldChargen[0x5A], vic.VideoMemoryRead!(0x805A).Data);
        }

        byte[] MakeSnapshotWithRoms(int payloadLength)
        {
            return CreateOriginalSnapshotWithRoms(original, payloadLength);
        }
    }

    /// <summary>
    /// Check xvic's saved CPU and video clocks, the two in-order VIA
    /// contexts, and the shared input, memory and drive launch fields.
    /// Check the managed checkpoint installation and exact rollback at that boundary.
    /// 2026-11-27, ac-vic20-native-fsdrive-filename. Use the installed KERNAL transfer
    /// binding to exercise the restored cursor and the saved bytes beyond it.
    /// </summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001 (existing criteria: ac-01, ac-02, ac-03, ac-vic20-native-fsdrive-filename). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename. Contiguous typed helpers preserve prior repairs, assertions, fixtures and callback argument aliases; no acceptance claim.</remarks>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename. Contiguous typed helpers preserve prior repairs, assertions, fixtures and callback argument aliases; no acceptance claim.</remarks>
    [Theory]
    [InlineData("pal", ViceMachineModel.Vic20Pal, 160, 34, 79936UL, 88608UL,
        "20932DC3E8634F9024EA1E82D57B953CAAB7C796A912F0884E0516934EDF8014")]
    [InlineData("ntsc", ViceMachineModel.Vic20Ntsc, 233, 32, 82934UL, 84825UL,
        "338A26D1CD576BDED98E7C079E23345B3E82A38AC0A0737FBB41287A5D31AC41")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Stages_the_pinned_xvic_board_and_launch_fields(string standard, ViceMachineModel model,
        int rasterLine, int rasterCycle, ulong driveClock, ulong driveLastHost, string expectedHash)
    {
        var cancellation = TestContext.Current.CancellationToken;
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf",
            $"ready-xvic-{standard}-unexpanded.vsf");
        byte[] bytes = await File.ReadAllBytesAsync(fixture, cancellation);
        Assert.Equal(expectedHash, Convert.ToHexString(SHA256.HashData(bytes)));

        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var prepared = reader.Prepare(bytes);
        var staged = await reader.ReadAsync(prepared, model, cancellation);
        var board = staged.Board;

        AssertStagedVic20Header(prepared, board, rasterLine, rasterCycle);

        AssertStaged1540Export(board, prepared, bytes, driveClock, driveLastHost);

        var machine = CreateVic20AtStartupBoundary(standard);
        var bus = Assert.IsType<BasicBus>(machine.Bus);
        var physicalRam = Assert.IsType<Vic20SystemRam>(machine.Devices.GetByRole(DeviceRole.SystemRam));
        var colorRam = Assert.IsType<Vic20ColorRam>(bus.FindAddressSpace<Vic20ColorRam>());
        var keyboard = Assert.Single(machine.Devices.GetAll<Vic20KeyboardMatrix>());
        var tape = Assert.Single(machine.Devices.GetAll<Datasette>());
        var serialPort = Assert.Single(machine.Devices.GetAll<Vic20SerialPort>());
        var serial = serialPort.Server;
        var drive = Assert.Single(machine.Devices.GetAll<IecDrive>(), drive => drive.DriveNumber == 8);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var vic = Assert.IsType<Mos6561>(machine.Devices.GetByRole(DeviceRole.VideoChip));
        byte previousRam = (byte)(board.PhysicalRam[0x1000] ^ 0xFF);
        byte previousColor = (byte)((board.PhysicalRam[Vic20ColorRam.StartAddress] ^ 0x0F) & 0x0F);

        SeedVic20RollbackState(physicalRam, colorRam, bus, keyboard, tape, vic, staged, previousRam, previousColor);
        byte priorPixel = vic.IndexFrameBuffer[0];
        var priorVideo = vic.CaptureVideoLockstepState();
        var previousState = machine.GetState();
        var previousFilename = new VirtualDriveServer.FilenameState(
            prepared.FsDrive.Buffer.SetItem(0, 0x53).SetItem(255, 0xFE), 1);

        SetPriorVic20FilenameChannel(serial, previousFilename);

        var rollback = Vic20NativeBoardRestore.Apply(machine, board, prepared.Memory,
            prepared.KeyboardRows, prepared.KeyboardColumns, prepared.JoyPort, staged.VisibleRaster, prepared.FsDrive);

        AssertVic20InstalledState(machine, board, prepared, staged, physicalRam, colorRam, bus, keyboard, tape, vic);
        AssertFilename(prepared.FsDrive);
        AssertChannelRestored();

        rollback();

        AssertVic20RollbackState(previousState, machine, previousRam, previousColor, physicalRam, colorRam, bus, keyboard, tape, vic, priorPixel, priorVideo);
        AssertFilename(previousFilename);
        AssertChannelRestored();

        ExerciseVic20FilenameContinuation(machine, board, prepared, staged, serial, serialPort, drive, cpu, bus, previousFilename);

        void AssertFilename(VirtualDriveServer.FilenameState expected)
        { AssertVic20Filename(serial, expected); }

        void AssertChannelRestored()
        { AssertVic20ChannelState(serialPort); }
    }

    /// <summary>Writes the unchanged stock cartridge selector bytes in the original order.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-vic20-native-standard-cart. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="selector">Original selector value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="header">Original header value, reference or alias supplied at the unchanged execution point.</param>
    private static void PopulateOriginalCartridgeSelector(byte[] selector, int header)
    {
        "VIC20CART"u8.CopyTo(selector);
        selector[16] = 2;
        selector[17] = 1;
        BinaryPrimitives.WriteInt32LittleEndian(selector.AsSpan(18), selector.Length);
        BinaryPrimitives.WriteInt32LittleEndian(selector.AsSpan(header), -2);
        selector[header + 4] = 1;
        BinaryPrimitives.WriteInt32LittleEndian(selector.AsSpan(header + 5), -2);
    }

    /// <summary>2026-12-22, TR-LOCKSTEP-VSF-001 ac-vic20-native-standard-cart. Unsupported selectors fail preflight without acquiring xvic.</summary>
    private static async Task AssertUnsupportedCartSelectorsRejectBeforeNative(EmulatorRuntimeRegistry registry,
        EmulatorRuntimeSession session, byte[] supported, int selectorOffset, int cartModuleSize, CancellationToken cancel)
    {
        const int header = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        int cartPayload = supported.Length - cartModuleSize + header;
        var factory = new CartPreflightNativeProbe();
        var reader = new Vic20ViceSnapshotReader(factory, new ViceVsfEnvelopeValidator());
        var service = new SnapshotServiceHost(registry, factory);
        const string message = "The VIC-20 snapshot cartridge is outside the supported standard ROM layouts.";
        foreach (int offset in new[] { selectorOffset + header, cartPayload, cartPayload + sizeof(uint) })
        {
            var unsupported = (byte[])supported.Clone();
            BinaryPrimitives.WriteInt32LittleEndian(unsupported.AsSpan(offset), 1);
            var failure = Assert.Throws<ViceSnapshotCompatibilityException>(() => reader.Prepare(unsupported));
            Assert.Equal(ViceSnapshotErrorCode.ManagedValidationFailed, failure.Code);
            Assert.Equal(message, failure.Message);
            var response = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
                new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 100002, unsupported)), cancel).ConfigureAwait(false);
            Assert.Equal(RpcStatusCode.FailedPrecondition, response.Status.Code);
            Assert.Equal(message, response.Status.Message);
            Assert.Equal(0, factory.Acquisitions);
        }
    }

    /// <summary>2026-12-22, ac-vic20-native-standard-cart. Count every forbidden native acquisition at the public boundary.</summary>
    private sealed class CartPreflightNativeProbe : IViceNativeFactory
    {
        internal int Acquisitions { get; private set; }

        public ValueTask<IViceNativeLease> AcquireAsync(ViceMachineKind machine, ViceMachineModel model,
            TimeSpan timeout, CancellationToken cancellationToken)
        {
            Acquisitions++;
            throw new InvalidOperationException("Unsupported cartridge media passed preflight.");
        }
    }

    /// <summary>Writes the unchanged generic cartridge module header before its ROM fixture bytes.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-vic20-native-standard-cart. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="cart">Original cart value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="header">Original header value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="blocks">Original blocks value, reference or alias supplied at the unchanged execution point.</param>
    private static void PopulateOriginalCartridgeHeader(byte[] cart, int header, int blocks)
    {
        "GENERICCART"u8.CopyTo(cart);
        cart[16] = 2;
        BinaryPrimitives.WriteInt32LittleEndian(cart.AsSpan(18), cart.Length);
        BinaryPrimitives.WriteInt32LittleEndian(cart.AsSpan(header + 4), blocks);
    }

    /// <summary>Runs the original readonly prepared-board action references and checks exact cartridge rollback.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-vic20-native-standard-cart. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="transfer">Original transfer value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="port">Original port value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="before">Original before value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="session">Original session value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="guestStart">Original guestStart value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertOriginalCartridgeTransferRollback(Vic20NativeBoardRestore.PreparedBoard transfer, Vic20ExpansionCartPort port, byte before, EmulatorRuntimeSession session, int guestStart)
    {
        transfer.Apply();
        Assert.Equal(Vic20ExpansionCartKind.StandardBlock, port.AttachedKind);
        transfer.Rollback();
        Assert.Equal(Vic20ExpansionCartKind.None, port.AttachedKind);
        Assert.Equal(before, session.Machine.Bus.Peek((ushort)guestStart));
    }

    /// <summary>Checks the unchanged restored readonly ROM map and attempted write.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-vic20-native-standard-cart. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="bus">Original bus value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="guestStart">Original guestStart value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="length">Original length value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="port">Original port value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertOriginalStandardCartridgeMap(IBus bus, int guestStart, int length, Vic20ExpansionCartPort port)
    {
        Assert.Equal(0x66, bus.Peek((ushort)guestStart));
        Assert.Equal(0x5a, bus.Peek((ushort)(guestStart + length - 1)));
        bus.Write((ushort)guestStart, 0xf0);
        Assert.Equal(0x66, bus.Peek((ushort)guestStart));
        Assert.Equal(Vic20ExpansionCartKind.StandardBlock, port.AttachedKind);
    }

    /// <summary>Copies and changes the same three optional ROM bytes without changing original rollback captures.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-vic20-native-board-rom. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="oldKernal">Original oldKernal value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="oldBasic">Original oldBasic value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="oldChargen">Original oldChargen value, reference or alias supplied at the unchanged execution point.</param>
    /// <returns>The unchanged original result or reference aliases, preserving their construction and evaluation order.</returns>
    private static (byte[] kernal, byte[] basic, byte[] chargen) CreateOriginalOptionalRomBytes(byte[] oldKernal, byte[] oldBasic, byte[] oldChargen)
    {

        byte[] kernal = oldKernal.ToArray();
        byte[] basic = oldBasic.ToArray();
        byte[] chargen = oldChargen.ToArray();
        kernal[0x1FE0] ^= 0xFF;
        basic[0x0123] ^= 0xFF;
        chargen[0x005A] ^= 0xFF;
        return (kernal, basic, chargen);
    }

    /// <summary>Builds the identical appended ROM module while the original local factory still captures the same original bytes.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-vic20-native-board-rom. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="original">Original original value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="payloadLength">Original payloadLength value, reference or alias supplied at the unchanged execution point.</param>
    /// <returns>The original fixture expression, constructed once at the original call position.</returns>
    private static byte[] CreateOriginalSnapshotWithRoms(byte[] original, int payloadLength)
{
        const int headerLength = ViceVsfEnvelopeValidator.ModuleHeaderLength;
        byte[] snapshot = new byte[original.Length + headerLength + payloadLength];
        original.CopyTo(snapshot, 0);
        var module = snapshot.AsSpan(original.Length);
        "VIC20ROM"u8.CopyTo(module);
        module[16] = 1;
        module[17] = 1;
        BinaryPrimitives.WriteInt32LittleEndian(module[18..], headerLength + payloadLength);
        module[headerLength] = 0xFF; // Pinned reader ignores the legacy cartridge bits.
        return snapshot;
}

    /// <summary>Checks the unchanged exported ROM arrays before applying and rolling back the original board.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-vic20-native-board-rom. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="rom">Original rom value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="kernal">Original kernal value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="basic">Original basic value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="chargen">Original chargen value, reference or alias supplied at the unchanged execution point.</param>
    private static void AssertOriginalOptionalRomExport(NativeBoardRomImages rom, byte[] kernal, byte[] basic, byte[] chargen)
    {
        Assert.Equal(kernal, rom.Kernal.ToArray());
        Assert.Equal(basic, rom.Basic.ToArray());
        Assert.Equal(chargen, rom.Character.ToArray());
    }

    /// <summary>Copies the same three optional ROM payloads at the original offsets and execution point.</summary>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-vic20-native-board-rom. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="kernal">Original kernal value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="basic">Original basic value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="chargen">Original chargen value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="modified">Original modified value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="original">Original original value, reference or alias supplied at the unchanged execution point.</param>
    private static void CopyOriginalOptionalRomPayload(byte[] kernal, byte[] basic, byte[] chargen, byte[] modified, byte[] original)
    {
        kernal.CopyTo(modified, original.Length + 23);
        basic.CopyTo(modified, original.Length + 23 + 0x2000);
        chargen.CopyTo(modified, original.Length + 23 + 0x4000);
    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertReadyRollbackProbe(CoordinatorMachine rig, IMachine drive, IMemory driveRam, InterSystemBus bus, EmulatorRuntimeRegistry registry, EmulatorRuntimeSession session, Vic20ViceSnapshotReader.PreparedInput input, Vic20ViceSnapshotReader.StagedState staged, CancellationToken cancellation)
    {
        var beforePulls = ReadPulls();
        var beforeHost = rig.GetState();
        var beforeDrive = drive.GetState();
        byte[] beforeDriveRam = driveRam.Span.ToArray();
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var start = transaction.Begin(session);
        Vic20NativeBoardRestore.PreparedBoard transfer = default;
        bool applied = false;
        var failure = Assert.Throws<ViceSnapshotCompatibilityException>(() => transaction.Commit(start, () =>
        {
            transfer = Vic20NativeBoardRestore.Prepare(rig, staged.Board, input.Memory, input.KeyboardRows,
                input.KeyboardColumns, input.JoyPort, staged.VisibleRaster, input.FsDrive, input.UserPort);
            return transfer.Rollback;
        }, () =>
        {
            transfer.Apply();
            applied = true;
            throw new InvalidOperationException("Simulated media projection failure after installing both boards.");
        }, cancellation));
        Assert.True(applied);
        Assert.Equal(ViceSnapshotErrorCode.ManagedApplyFailed, failure.Code);
        Assert.Equal(beforeHost, rig.GetState());
        Assert.Equal(beforeDrive, drive.GetState());
        Assert.Equal(beforeDriveRam, driveRam.Span.ToArray());
        Assert.Equal(beforePulls, ReadPulls());
        Assert.Null(rig.Coordinator.ReadPeripheralClock(drive));


        string[] ReadPulls() => bus.Snapshot().Lines.Select(line =>
            $"{line.Signal}={line.IsHigh}:{string.Join(',', line.Pullers)}").ToArray();

    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertReadyInstalledClocks(RestoreSnapshotResponse restored, CoordinatorMachine rig, IMachine drive, long driveClock, long lastHostClock)
    {
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        Assert.Equal(100002L, rig.Clock.TotalCycles);
        Assert.Equal((ushort)0xFDBA, rig.GetState().PC);
        Assert.Equal(driveClock, drive.Clock.TotalCycles);
        Assert.Equal((ushort)0xEAB9, drive.GetState().PC);
        var schedule = rig.Coordinator.ReadPeripheralClock(drive);
        Assert.True(schedule.HasValue);
        Assert.Equal(lastHostClock, schedule.Value.LastHost);
        Assert.Null(Assert.Single(drive.Devices.GetAll<C1541DriveMechanismDevice>()).CaptureCheckpoint().Disk);


    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertReadyIecPulls(Vic20ViceSnapshotReader.StagedState staged, IMemory driveRam, IMachine drive, InterSystemBus bus)
    {
        var stockDrive = Assert.Single(staged.Board.DriveCpus);
        Assert.Equal(stockDrive.Ram.ToArray(), driveRam.Span.ToArray());
        Assert.Equal(stockDrive.LastData, Assert.IsType<BasicBus>(drive.Bus).LastBusValue);
        bool hostAtn = (staged.Board.IecPulls & 0x80) != 0;
        bool hostData = (staged.Board.IecPulls & 0x02) != 0;
        bool hostClock = (staged.Board.IecPulls & 0x01) != 0;
        byte drivePort = stockDrive.Vias[0].OldPb;
        AssertPull(IecInterSystemBus.Atn, "vic20", hostAtn);
        AssertPull(IecInterSystemBus.Data, "vic20", hostData);
        AssertPull(IecInterSystemBus.Clk, "vic20", hostClock);
        AssertPull(IecInterSystemBus.Data, "drive-8", (drivePort & 0x02) != 0 || ((drivePort & 0x10) != 0) != hostAtn);
        AssertPull(IecInterSystemBus.Clk, "drive-8", (drivePort & 0x08) != 0);


        void AssertPull(string signal, string endpoint, bool pulled) =>
            Assert.Equal(pulled, Assert.Single(bus.Snapshot().Lines, line => string.Equals(line.Signal, signal, StringComparison.Ordinal)).Pullers.Contains(endpoint, StringComparer.Ordinal));

    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertStagedVic20Header(Vic20ViceSnapshotReader.PreparedInput prepared, Vic20NativeSnapshotState board, int rasterLine, int rasterCycle)
    {

        Assert.Equal(100002UL, prepared.Clock);
        Assert.Equal(100002, board.Cpu.Cycle);
        Assert.Equal((ushort)0xFDBA, board.Cpu.PC);
        Assert.Equal(0xA5U, board.Pipeline.LastOpcodeInfo);
        Assert.Equal((ushort)rasterLine, board.Video.RasterLine);
        Assert.Equal((byte)rasterCycle, board.Video.RasterCycle);
        Assert.Equal(100002UL, board.Via1.Clock);
        Assert.Equal(100002UL, board.Via2.Clock);
        Assert.Equal((ushort)0xFFFF, board.Via1.Timer1Latch);
        Assert.Equal((ushort)0xFFFF, board.Via2.Timer1Latch);
        Assert.Equal(0x10000, board.PhysicalRam.Length);
        Assert.Equal(Vic20RamBlocks.None, prepared.Memory.Banks);
        Assert.All(prepared.KeyboardRows, row => Assert.Equal(0U, row));
        Assert.All(prepared.KeyboardColumns, column => Assert.Equal(0U, column));
        Assert.Equal(new Vic20ViceSnapshotReader.PortSelector(1, 1), prepared.TapePort);
        Assert.True(board.TapePort.Active);
        Assert.Equal(C64NativeTapePort.Datasette, board.TapePort.Device);
        Assert.Null(board.Tape);
        Assert.Equal((byte)1, prepared.JoyPort);
        Assert.Equal(new UserPortSelection(1, 0), prepared.UserPort);
        Assert.Equal(256, prepared.FsDrive.Buffer.Length);
        Assert.Equal((ushort)0, prepared.FsDrive.Cursor);


    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-1540-export. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertStaged1540Export(Vic20NativeSnapshotState board, Vic20ViceSnapshotReader.PreparedInput prepared, byte[] bytes, ulong driveClock, ulong driveLastHost)
    {
        // 2026-11-27, ac-vic20-native-1540-export. Compare the detached state
        // against the unmodified DRIVECPU0 words and both physical VIA anchors.
        var stockDrive = Assert.Single(board.DriveCpus);
        var driveModule = Assert.Single(prepared.Envelope.Modules, module => string.Equals(module.Name, "DRIVECPU0", StringComparison.Ordinal));
        int drivePayload = driveModule.Offset + ViceVsfEnvelopeValidator.ModuleHeaderLength;
        Assert.Equal(8, stockDrive.Unit);
        Assert.Equal(driveClock, stockDrive.Clock);
        Assert.Equal(driveLastHost, stockDrive.LastHost);
        Assert.Equal((ushort)0xEAB9, stockDrive.Pc);
        Assert.Equal(bytes[drivePayload + 51], stockDrive.LastData);
        Assert.Equal(BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(drivePayload + 52)), stockDrive.IrqClock);
        Assert.Equal(BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(drivePayload + 60)), stockDrive.NmiClock);
        Assert.Equal(bytes.AsSpan(drivePayload + 92, 2048).ToArray(), stockDrive.Ram.ToArray());
        Assert.Collection(stockDrive.Vias,
            first => Assert.Equal(driveClock, first.Clock), second => Assert.Equal(driveClock, second.Clock));
        var mechanism = Assert.IsType<C64Native1541MechanismContinuation>(stockDrive.Mechanism);
        Assert.False(mechanism.HasImage);
        Assert.False(mechanism.HasGcrImage);
        Assert.False(mechanism.HasP64Image);
        Assert.True(mechanism.Rotation.Clock <= driveClock);


    }

    /// <summary>Exercise the restored filename state through the guest's real serial ROM entry points.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.
    /// 2026-12-22, ac-vic20-fsdrive-two-clock-trap. Enter through the translated register import and observe both stock fetch clocks before asserting the trap continuation.</remarks>
    private static void SeedVic20RollbackState(Vic20SystemRam physicalRam, Vic20ColorRam colorRam, BasicBus bus, Vic20KeyboardMatrix keyboard, Datasette tape, Mos6561 vic, Vic20ViceSnapshotReader.StagedState staged, byte previousRam, byte previousColor)
    {
        physicalRam.Write(0x1000, previousRam);
        colorRam.Span[0] = previousColor;
        bus.AdoptVic20BusLatches(0xA5, 0x52, 0x0D);
        keyboard.SetKey(2, 7, pressed: true);
        keyboard.JoystickMask = 0x08;
        tape.MotorEnabled = true;
        tape.PlayPressed = true;
        tape.MotorTiming = new(30000, 29000);
        vic.AdoptNativeSnapshot(vic.CaptureVideoLockstepState(),
            new Mos6561.RasterPipelineCheckpoint(0, 0, 22, 0, 0, 22, 23,
                new Mos6561.LightPenCheckpoint(false, true, 0x12, 0x34, 1, null)),
            vic.IndexFrameBuffer);
        vic.Write(0x900F, 0x17);
        vic.IndexFrameBuffer[0] = (byte)(staged.VisibleRaster[0] ^ 0x0F);


    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertVic20InstalledState(IMachine machine, Vic20NativeSnapshotState board, Vic20ViceSnapshotReader.PreparedInput prepared, Vic20ViceSnapshotReader.StagedState staged, Vic20SystemRam physicalRam, Vic20ColorRam colorRam, BasicBus bus, Vic20KeyboardMatrix keyboard, Datasette tape, Mos6561 vic)
    {

        var restored = machine.GetState();
        Assert.Equal(board.Cpu.Cycle, restored.Cycle);
        Assert.Equal(board.Cpu.PC, restored.PC);
        Assert.Equal(board.Cpu.A, restored.A);
        Assert.Equal(board.PhysicalRam[0x1000], physicalRam.Read(0x1000));
        Assert.Equal(board.PhysicalRam[Vic20ColorRam.StartAddress], colorRam.Span[0]);
        Assert.Equal(prepared.Memory.CpuLastData, bus.LastBusValue);
        Assert.Equal(prepared.Memory.VicLastData, bus.VBusLastData);
        Assert.Equal(prepared.Memory.VicLastHigh, bus.Vic20VideoBusHigh);
        Assert.Equal(0xFF, keyboard.ScanRowsForColumns(0x7F));
        Assert.Equal(board.Joyport.Buttons, keyboard.JoystickMask);
        Assert.Equal(board.TapePort.Motor, tape.MotorEnabled);
        Assert.Equal(board.TapePort.EmptyTiming, tape.MotorTiming);
        Assert.Equal((int)board.Video.RasterLine, vic.CurrentRasterLine);
        Assert.Equal((int)board.Video.RasterCycle, vic.CycleInLine);
        Assert.Equal((int)board.Video.Aux.BufferOffset, vic.DebugVBusBufOffset);
        Assert.Equal(0x57, vic.Peek(0x9006));
        Assert.Equal(0xEA, vic.Peek(0x9007));
        Assert.Equal(staged.VisibleRaster.ToArray(), vic.IndexFrameBuffer);


    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertVic20RollbackState(MachineState previousState, IMachine machine, byte previousRam, byte previousColor, Vic20SystemRam physicalRam, Vic20ColorRam colorRam, BasicBus bus, Vic20KeyboardMatrix keyboard, Datasette tape, Mos6561 vic, byte priorPixel, Vic20VideoLockstepState priorVideo)
    {

        Assert.Equal(previousState, machine.GetState());
        Assert.Equal(previousRam, physicalRam.Read(0x1000));
        Assert.Equal(previousColor, colorRam.Span[0]);
        Assert.Equal(0xA5, bus.LastBusValue);
        Assert.Equal(0x52, bus.VBusLastData);
        Assert.Equal(0x0D, bus.Vic20VideoBusHigh);
        Assert.Equal(0xFB, keyboard.ScanRowsForColumns(0x7F));
        Assert.Equal(0x08, keyboard.JoystickMask);
        Assert.True(tape.MotorEnabled);
        Assert.True(tape.PlayPressed);
        Assert.Equal(new DatasetteMotorTiming(30000, 29000), tape.MotorTiming);
        Assert.Equal(priorPixel, vic.IndexFrameBuffer[0]);
        Assert.Equal(priorVideo.RasterCycle, vic.CycleInLine);
        Assert.Equal(priorVideo.Regs, vic.CaptureVideoLockstepState().Regs);
        Assert.Equal(0x12, vic.Peek(0x9006));
        Assert.Equal(0x34, vic.Peek(0x9007));


    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertVic20Filename(VirtualDriveServer serial, VirtualDriveServer.FilenameState expected)
    {

            var actual = serial.CaptureFilename();
            Assert.Equal(expected.Cursor, actual.Cursor);
            Assert.Equal(expected.Buffer.AsSpan().ToArray(), actual.Buffer.AsSpan().ToArray());


    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void AssertVic20ChannelState(Vic20SerialPort serialPort)
    {

            var device = Assert.Single(serialPort.Traps.CaptureCheckpoint().Server.Devices,
                saved => saved.Number == 9);
            Assert.Equal(VirtualDriveServer.ChannelState.AwaitingName, device.Channels[5].State);


    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void ExerciseVic20FilenameContinuation(IMachine machine, Vic20NativeSnapshotState board, Vic20ViceSnapshotReader.PreparedInput prepared, Vic20ViceSnapshotReader.StagedState staged, VirtualDriveServer serial, Vic20SerialPort serialPort, IecDrive drive, Mos6502 cpu, BasicBus bus, VirtualDriveServer.FilenameState previousFilename)
    {

        var disk = new D64Image(new byte[D64Image.DiskSize35Track]);
        disk.Format();
        drive.InsertDisk(disk.RawData);
        var savedName = new VirtualDriveServer.FilenameState(
            prepared.FsDrive.Buffer.SetItem(0, 0x41).SetItem(4, 0x44).SetItem(255, 0xDC), 4);
        Assert.Throws<ViceSnapshotCompatibilityException>(() => ApplyFilename(savedName with { Cursor = 256 }));
        AssertVic20Filename(serial, previousFilename);
        var undoShort = ApplyFilename(savedName);
        AssertVic20Filename(serial, savedName);
        SendFilenameByte();
        AssertVic20Filename(serial, savedName with { Cursor = 5, Buffer = savedName.Buffer.SetItem(4, 0x45) });
        undoShort();
        AssertVic20Filename(serial, previousFilename);
        AssertVic20ChannelState(serialPort);

        var fullName = savedName with { Cursor = 255 };
        var undoFull = ApplyFilename(fullName);
        SendFilenameByte();
        AssertVic20Filename(serial, fullName);
        undoFull();
        AssertVic20Filename(serial, previousFilename);
        AssertVic20ChannelState(serialPort);


        Action ApplyFilename(VirtualDriveServer.FilenameState filename) =>
            Vic20NativeBoardRestore.Apply(machine, board, prepared.Memory,
                prepared.KeyboardRows, prepared.KeyboardColumns, prepared.JoyPort, staged.VisibleRaster, filename);


        void SendFilenameByte()
        {
            InvokeKernalPrimitive(0xEE2E, 0x28); // LISTEN 8
            InvokeKernalPrimitive(0xEE40, 0xF0); // OPEN secondary 0
            InvokeKernalPrimitive(0xEE49, 0x45); // Send the buffered byte.
        }


        void InvokeKernalPrimitive(ushort address, byte value)
        {
            cpu.SetNextInstructionAddress(address);
            bus.Write(0x95, value);
            machine.Clock.Step();
            Assert.Equal(address, cpu.PC);
            machine.Clock.Step();
            Assert.Equal((ushort)0xEEB2, cpu.PC);
        }

    }

    /// <summary>2026-12-22, TR-LOCKSTEP-VSF-001/ac-vic20-fsdrive-two-clock-trap. Finish both stock reset epochs and retire the second LDX before redirecting to a serial entry point.</summary>
    private static IMachine CreateVic20AtStartupBoundary(string standard)
    {
        var machine = MachineTestFactory.CreateVic20Machine(string.Equals(standard, "pal", StringComparison.Ordinal) ? "vic20" : "vic20ntsc");
        MachineTestFactory.CompleteVic20Startup(machine);
        machine.Clock.Step();
        return machine;
    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-public-ready-restore. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static (EmulatorRuntimeRegistry registry, EmulatorRuntimeSession standalone, EmulatorRuntimeSession session, CoordinatorMachine rig, IMachine drive, SnapshotDto saved, ISnapshotService service) CreateReadyRestoreSessions(IArchitectureBuilder capture, string profile, byte[] bytes)
    {
        var factory = new DefaultEmulatorRuntimeFactory(capture, [new Vic20Descriptor(profile)], profile);
        var registry = new EmulatorRuntimeRegistry();
        var standalone = factory.Create(new CreateEmulatorSessionRequest(profile));
        registry.Add(standalone);
        var session = factory.Create(new CreateEmulatorSessionRequest(profile, TrueDrive: true));
        registry.Add(session);
        var rig = Assert.IsType<CoordinatorMachine>(session.Machine);
        var drive = rig.Coordinator.Systems[1];
        Assert.Equal(C1541ViceRomNames.Dos1540, Assert.IsType<C1541Descriptor>(drive.Architecture).DosRomName);
        var saved = new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 100002, bytes);
        ISnapshotService service = new SnapshotServiceHost(registry);

        return (registry, standalone, session, rig, drive, saved, service);

    }

    /// <summary>Runs the original contiguous operation at the same execution point.</summary>
    /// <remarks>2026-12-12 size follow-up, TR-LOCKSTEP-VSF-001/ac-vic20-native-fsdrive-filename. Preserve the original ordered observations, fixture literals, assertions, argument aliases and synchronous callback boundaries. No await or acceptance change.</remarks>
    private static void SetPriorVic20FilenameChannel(VirtualDriveServer serial, VirtualDriveServer.FilenameState previousFilename)
    {
        serial.RestoreFilename(previousFilename);
        serial.Open(9, 0xF5);



    }
}
