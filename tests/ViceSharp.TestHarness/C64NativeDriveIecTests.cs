using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using ViceSharp.Host.Runtime;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec and TEST-SNP-002.
/// Check C64SC CIA2 IEC sync clocks, effective pins and line ordering under guest accesses.
/// </summary>
/// <remarks>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed class C64NativeDriveIecTests
{
    private sealed record Request(long Source, long Sync, bool Read, byte HostPulls, byte Input);
    private sealed record Edge(long Sync, string Line, bool High);
    private sealed record Trace(long PublicationSync, long PublicationDrive, int PublicationPulls,
        Request[] Requests, Edge[] Edges);

    /// <summary>Use pinned CIA2 traces and the IEC port projection in c64iec.c:121-135.</summary>
    private static Trace Expected(bool asl)
    {
        Request[] common = [new(3373, 3374, false, 0, 0), new(3381, 3381, true, 0, 0x40),
            new(3387, 3388, false, 0x08, 0), new(3395, 3395, true, 0x08, 0x40)];
        Edge[] edges = [new(3374, IecInterSystemBus.Atn, true), new(3374, IecInterSystemBus.Clk, true),
            new(3388, IecInterSystemBus.Atn, false)];
        return asl
            ? new(3359, 3407, 0x38, [.. common, new(3397, 3398, false, 0x18, 0),
                new(3401, 3401, true, 0x18, 0), new(3407, 3408, false, 0x18, 0)],
                [.. edges, new(3398, IecInterSystemBus.Clk, false)])
            : new(3359, 3407, 0x38, [.. common, new(3401, 3401, true, 0x08, 0x40),
                new(3407, 3408, false, 0x08, 0)], edges);
    }

    /// <summary>Compare publication, synchronization and cable edge observations in the same order.</summary>
    private static void AssertTrace(bool asl, Trace trace)
    {
        var expected = Expected(asl);
        Assert.Equal(expected.PublicationSync, trace.PublicationSync);
        Assert.Equal(expected.PublicationDrive, trace.PublicationDrive);
        Assert.Equal(expected.PublicationPulls, trace.PublicationPulls);
        Assert.Equal(expected.Requests.AsEnumerable(), trace.Requests);
        Assert.Equal(expected.Edges.AsEnumerable(), trace.Edges);
    }

    /// <summary>
    /// Use case: Iec mock rejects wrong clock pin and extra writes.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec. Reject lost pins, early sampling and extra writes.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Iec_mock_rejects_wrong_clock_pin_and_extra_writes(bool asl)
    {
        var stock = Expected(asl);
        AssertTrace(asl, stock);
        foreach (var wrong in new[]
        {
            stock with { PublicationSync = 3360 },
            stock with { PublicationDrive = 3408 },
            stock with { PublicationPulls = 0 },
            stock with { Requests = [.. stock.Requests.Take(1), stock.Requests[1] with { Sync = 3382 }, .. stock.Requests.Skip(2)] },
            stock with { Requests = [stock.Requests[0] with { Sync = 3373 }, .. stock.Requests.Skip(1)] },
            stock with { Requests = [.. stock.Requests.Take(4), new(3396, 3397, false, 0x08, 0), .. stock.Requests.Skip(4)] },
            stock with { Requests = stock.Requests[..^1] },
            stock with { Requests = [.. stock.Requests[..^2], stock.Requests[^2] with { Input = (byte)(stock.Requests[^2].Input ^ 0x40) }, stock.Requests[^1]] },
            stock with { Edges = [.. stock.Edges[..^1], stock.Edges[^1] with { Sync = stock.Edges[^1].Sync - 1 }] }
        })
            Assert.Throws<EqualException>(() => AssertTrace(asl, wrong));
    }

    /// <summary>
    /// Use case: Restored drive observes stock cia2 port order.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-cia2-iec.
    /// Run the stock monitor program on the staged CPU and collect its physical CIA2 and IEC effects.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Restored_drive_observes_stock_cia2_port_order(bool asl)
    {
        var fixture = new IecHostBuilder(asl);
        var rig = C64TrueDriveRigBuilder.Build(fixture, new C64Descriptor("c64c"));
        var coordinator = rig.Coordinator;
        var bus = Assert.IsAssignableFrom<IInterSystemBus>(rig.IecBus);
        var drive = Assert.Single(coordinator.Systems.Skip(1));
        var via = Assert.Single(drive.Devices.GetAll<Via6522>(), device => device.BaseAddress == 0x1800);
        via.Write(0x1802, 0x1A);
        via.Write(0x1800, 0x02);

        var clock = Assert.IsType<SystemClock>(rig.Clock);
        var cia = Assert.IsType<Mos6526>(rig.Devices.GetByRole(DeviceRole.Cia2));
        clock.AdoptElapsedCycles(3360);
        coordinator.RestorePeripheralClock(drive, 3407, new(3359, 3407, 13474, 66517));
        cia.InjectSnapshotState(0, 0, 0, 0, 0xffff, 0xffff, 0xffff, 0xffff, 0, 0, 0, 0);
        long publicationSync = Schedule();
        long publicationDrive = drive.Clock.TotalCycles;
        byte publicationPulls = HostPulls();
        coordinator.RestorePeripheralClock(drive, 3407, new(3360, 3407, 13474, 66517));

        var requests = new List<Request>();
        var edges = new List<Edge>();
        long previous = Schedule();
        fixture.ObserveTransfer = transfer =>
        {
            if (transfer.Address is not (0xDD00 or 0xDD02))
                return;
            long sync = Schedule();
            if (sync == previous)
                return;
            bool read = transfer.Access == Mos6502.BusCycleAccess.Read;
            requests.Add(new((long)clock.CpuBusSourceClock, sync, read, HostPulls(),
                read ? (byte)(transfer.Data & 0xC0) : (byte)0));
            previous = sync;
        };
        bus.LineChanged += (_, edge) =>
        {
            if (edge.Signal is IecInterSystemBus.Atn or IecInterSystemBus.Clk)
                edges.Add(new(Schedule(), edge.Signal, edge.NewState));
        };

        coordinator.Step(50);
        AssertTrace(asl, new Trace(publicationSync, publicationDrive, publicationPulls, [.. requests], [.. edges]));

        long Schedule() => coordinator.ReadPeripheralClock(drive)!.Value.LastHost;

        byte HostPulls()
        { return ReadC64HostPullMask(bus); }
    }

    /// <summary>Supply a clocked MOS6510 and CIA2 to the production rig without a host ROM dependency.</summary>
    private sealed class IecHostBuilder(bool asl) : IArchitectureBuilder
    {
        public Action<Mos6502.BusCycleTransfer>? ObserveTransfer { get; set; }

        public IMachine Build(IArchitectureDescriptor descriptor)
        {
            if (descriptor is IDriveArchitectureDescriptor)
                return new ArchitectureBuilder(new C64NativeDriveVsyncTests.IdleDriveRom()).Build(descriptor);

            var bus = new BasicBus();
            var irq = new InterruptLine(InterruptType.Irq);
            var nmi = new InterruptLine(InterruptType.Nmi);
            var cia = new Mos6526(bus, nmi) { BaseAddress = 0xDD00, PortAExternalInputMask = 0xC0, PortAInput = () => 0x3F };
            var ram = new byte[0x10000];
            byte[] program = [
                0x78, 0xA9, 0x00, 0x8D, 0x00, 0xDD, 0xA9, 0x38, 0x8D, 0x02, 0xDD, 0x8D, 0x02, 0xDD,
                0xAD, 0x00, 0xDD, 0xA9, 0x08, 0x8D, 0x00, 0xDD, 0x8D, 0x00, 0xDD,
                asl ? (byte)0x0E : (byte)0xCE, 0x00, 0xDD, 0xAD, 0x00, 0xDD, 0xA9, 0x39,
                0x8D, 0x02, 0xDD, 0x4C, 0x24, 0x08
            ];
            program.CopyTo(ram, 0x0800);
            ram[0xFFFD] = 0x08;
            bus.RegisterDevice(new RamDevice(0, 0xFFFF, ram));
            bus.RegisterDevice(cia);
            var devices = new DeviceRegistry();
            devices.Add(cia, DeviceRole.Cia2);
            devices.Add(new C64Cia2InterfaceDevice());
            var cpu = new Mos6502(bus);
            var clock = new SystemClock(descriptor.MasterClockHz, cpu, irq, nmi);
            clock.Register(cia);
            clock.RegisterStagedCpu(new Mos6502.CycleExecution(cpu, sample => ObserveTransfer?.Invoke(sample)));
            return new Machine(descriptor, bus, clock, devices, cpu);
        }
    }

    /// <summary>2026-12-12, TEST-SNP-002 ac-01. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    private static byte ReadC64HostPullMask(IInterSystemBus bus)
    {
            byte result = 0;
            foreach (var line in bus.Snapshot().Lines)
            {
                if (!line.Pullers.Contains("c64", global::System.StringComparer.Ordinal))
                    continue;
                result |= line.Signal switch
                {
                    IecInterSystemBus.Atn => (byte)0x08,
                    IecInterSystemBus.Clk => (byte)0x10,
                    IecInterSystemBus.Data => (byte)0x20,
                    _ => (byte)0
                };
            }
            return result;
        }
}
