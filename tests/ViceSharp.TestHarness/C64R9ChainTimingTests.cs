using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.RomFetch;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-28, FR-MOS6510-TIMING-001, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
/// Apply the exact archived R9 programs and observations to the staged PAL boards.
/// </summary>
/// <remarks>2026-12-12, FR-MOS6510-TIMING-001 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
public sealed partial class C64R9ChainTimingTests
{
    private const ushort Entry = 0x8000;
    private const int ClockBeforeFirstFetch = 6;
    private const string Revision = "cc67418cba58e71d8e70fd353e9de47199ad2075";
    private const string TestBasic = "r9-chain-basic";
    private const string TestKernal = "r9-chain-kernal";
    private const string TestCharacter = "r9-chain-character";

    /// <summary>2026-11-28, TR-CYCLE-001 ac-04. Preserve the physical transfer, including dummy direction.</summary>
    private readonly record struct Gate(int Clock, string Access, ushort Address, byte Data);

    /// <summary>2026-11-28, TR-CYCLE-001 ac-04. Record registers independently of the physical transfer.</summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Registers(int Clock, ushort PC, byte A, byte X, byte Y, byte S, byte P);

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Expand archived nonzero RAM bytes over the original zero image.</summary>
    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct RamByte(ushort Address, byte Data);

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Bind one original test to the exact stock observation window.</summary>
    private sealed record Fixture(string Name, string BaselineTest, byte InitialA, ushort LastInstruction,
        string RamSha256, RamByte[] Ram, Gate[] Transfers, Registers Successor);

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Preserve the pinned VICE revision and the complete fixture set.</summary>
    private sealed record Archive(string NativeRevision, Fixture[] Cases);

    private static readonly Archive Witness = ReadWitness();

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Exercise every captured sequence in each PAL profile.</summary>
    public static TheoryData<string, string> Cases
    {
        get
        {
            var cases = new TheoryData<string, string>();
            foreach (var fixture in Witness.Cases)
            {
                cases.Add(fixture.Name, "c64");
                cases.Add(fixture.Name, "c64c");
            }
            return cases;
        }
    }

    /// <summary>
    /// FR: FR-MOS6510-TIMING-001. TR: TR-CYCLE-001 ac-04.
    /// Use case: Prove the physical and register assertions against independent pinned observations.
    /// Acceptance: Accept the complete fixture and reject an altered clock, kind, address, byte or successor.
    /// 2026-11-28, TEST-VICE-001 ac-04. Check every measured program on both PAL profiles.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Mock_native_R9_chain_gate_rejects_changed_transfers_and_successor(string name, string model)
    {
        var fixture = GetFixture(name, model);
        var good = fixture.Transfers.ToArray();
        AssertResult(fixture, good, fixture.Successor);
        Assert.ThrowsAny<XunitException>(() => AssertResult(fixture, good.Skip(1), fixture.Successor));
        var step = good[1];
        foreach (var wrong in new[]
        {
            step with { Clock = step.Clock + 1 },
            step with { Access = "dummy-write" },
            step with { Address = (ushort)(step.Address ^ 1) },
            step with { Data = (byte)(step.Data ^ 1) },
        })
        {
            var changed = good.ToArray();
            changed[1] = wrong;
            Assert.ThrowsAny<XunitException>(() => AssertResult(fixture, changed, fixture.Successor));
        }
        Assert.ThrowsAny<XunitException>(() => AssertResult(fixture, good, fixture.Successor with { Clock = 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertResult(fixture, good, fixture.Successor with { P = (byte)(fixture.Successor.P ^ 1) }));
    }

    /// <summary>
    /// FR: FR-MOS6510-TIMING-001. TR: TR-CYCLE-001 ac-04.
    /// Use case: Observe each R9 sequence through the staged CPU on the two PAL boards.
    /// Acceptance: Match every clocked physical transfer, the native gate registers and the independent completion.
    /// 2026-11-28, TEST-VICE-001 ac-04. Retain the original RAM digest and verify every measured gate.
    /// </summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void Staged_PAL_board_matches_native_R9_chain(string name, string model) =>
        VerifyChain(name, model);

    /// <summary>
    /// 2026-11-28, TEST-VICE-001 ac-04. Retain each original R9 test identity
    /// and execute all source fixtures captured for its exact program.
    /// </summary>
    internal static void VerifyHistoricalChain(string baselineTest)
    {
        var fixtures = Witness.Cases.Where(fixture => global::System.String.Equals(fixture.BaselineTest, baselineTest, global::System.StringComparison.Ordinal)).ToArray();
        Assert.NotEmpty(fixtures);
        foreach (var fixture in fixtures)
            VerifyChain(fixture.Name, "c64");
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Bind a pinned R9 chain to the real board.</summary>
    private static void VerifyChain(string name, string model)
    {
        var fixture = GetFixture(name, model);
        List<C64CpuBusTransfer> physical = [];
        var machine = CreateStagedBoard(model, Entry, physical.Add);
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var execution = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var memory = Assert.IsType<C64MemoryMap>(machine.Devices.GetByRole(DeviceRole.SystemRam));
        InitializeChainRegistersAndRam(clock, cpu, memory, fixture);

        CpuInstructionCompletedEvent? completed = null;
        int completionClock = 0;
        var pubSub = Assert.IsAssignableFrom<IPubSub>(machine.PubSub);
        var handle = pubSub.Subscribe<CpuInstructionCompletedEvent>(CpuInstructionCompletedEvent.Topic, notification =>
        {
            if (notification.InstructionAddress == fixture.LastInstruction)
            {
                Assert.Null(completed);
                completed = notification;
                completionClock = checked((int)clock.TotalCycles);
            }
        });
        List<Gate> observed = [];
        execution.TransferObserver = transfer =>
        {
            int cycle = checked((int)clock.TotalCycles);
            observed.Add(new(cycle, AccessName(transfer.Access), transfer.Address, transfer.Data));
        };
        try
        {
            for (int cycle = ClockBeforeFirstFetch + 1; cycle <= fixture.Successor.Clock; cycle++)
            {
                physical.Clear();
                int before = observed.Count;
                clock.Step();
                Assert.Equal(cycle, clock.TotalCycles);
                Assert.Equal(before + 1, observed.Count);
                var gate = observed[^1];
                bool writing = gate.Access is "write" or "dummy-write";
                Assert.Equal(new C64CpuBusTransfer(writing, gate.Address, gate.Data), Assert.Single(physical));
            }
            // VICE GET_IND_Y assigns the destination immediately after LOAD,
            // before CLK_INC. The bus callback observes the earlier transfer.
            var live = new Registers(checked((int)clock.TotalCycles), cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
            if (completed is null)
            {
                int count = observed.Count;
                Assert.True(execution.TryCompleteInstructionForStep());
                Assert.Equal(count, observed.Count);
            }
            var commit = Assert.IsType<CpuInstructionCompletedEvent>(completed);
            AssertResult(fixture, observed, new(completionClock, commit.Pc, commit.A, commit.X, commit.Y, commit.S, commit.P));
            C64GateRegisterContractTests.AssertNativeGateRegisters(name, live.Clock,
                live.PC.ToString("x4", CultureInfo.InvariantCulture), live.A, live.Y, live.P);
        }
        finally
        {
            execution.TransferObserver = null;
            pubSub.Unsubscribe(handle);
        }
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Keep file provenance and inventory checks ahead of the assertions.</summary>
    private static Archive ReadWitness()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "C64", "r9-chains-pinned.json");
        var archive = JsonSerializer.Deserialize<Archive>(File.ReadAllBytes(path));
        if (archive is null || !global::System.String.Equals(archive.NativeRevision, Revision, global::System.StringComparison.Ordinal) || archive.Cases.Length != 12
            || archive.Cases.Select(item => item.BaselineTest).Distinct(StringComparer.Ordinal).Count() != 11
            || archive.Cases.Sum(item => item.Transfers.Length) != 191)
            throw new InvalidDataException("The R9 archive does not preserve the pinned test inventory.");
        return archive;
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Select one named fixture whose native transfers matched both models.</summary>
    private static Fixture GetFixture(string name, string model)
    {
        Assert.Contains(model, new[] { "c64", "c64c" }, global::System.StringComparer.Ordinal);
        return Assert.Single(Witness.Cases, fixture => global::System.String.Equals(fixture.Name, name, global::System.StringComparison.Ordinal));
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Apply the same assertions to mocked and clocked evidence.</summary>
    private static void AssertResult(Fixture fixture, IEnumerable<Gate> transfers, Registers completion)
    {
        Assert.Equal(fixture.Transfers.AsEnumerable(), transfers);
        Assert.Equal(fixture.Successor, completion);
    }

    /// <summary>2026-11-28, TR-CYCLE-001 ac-04. Use the observer's own distinct physical access labels.</summary>
    private static string AccessName(Mos6502.BusCycleAccess access) => access switch
    {
        Mos6502.BusCycleAccess.Read => "read",
        Mos6502.BusCycleAccess.Write => "write",
        Mos6502.BusCycleAccess.DummyRead => "dummy-read",
        Mos6502.BusCycleAccess.DummyWrite => "dummy-write",
        _ => throw new ArgumentOutOfRangeException(nameof(access)),
    };

    /// <summary>2026-11-28, TEST-CPU-001 ac-r9-wait-and-hold-reference. Use the PAL board and original monitor entry.</summary>
    private static IMachine CreateStagedBoard(string model, ushort entry, Action<C64CpuBusTransfer> observe)
    {
        var profile = new C64Descriptor(model).Profile;
        var policy = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        var descriptor = new C64Descriptor(profile with
        {
            BasicRomName = TestBasic,
            KernalRomName = TestKernal,
            CharacterRomName = TestCharacter,
            CoreDefinition = policy with { UseStagedCpu = true, UsePackedInstructionFetch = false, StartupRandomSeed = 1 },
        });
        return new ArchitectureBuilder(new TestRoms(entry))
            .BuildC64Machine(descriptor, bus => new C64CpuBusCapture(bus, observe));
    }

    /// <summary>2026-11-28, TEST-VICE-001 ac-04. Supply the original monitor entry without depending on installed ROMs.</summary>
    private sealed class TestRoms(ushort entry) : IRomProvider
    {
        /// <inheritdoc />
        public bool IsAvailable(string romName, string architecture) =>
            romName is TestBasic or TestKernal or TestCharacter;

        /// <inheritdoc />
        public ReadOnlyMemory<byte> LoadRom(string romName, string architecture)
        {
            var image = new byte[global::System.String.Equals(romName, TestCharacter, global::System.StringComparison.Ordinal) ? 0x1000 : 0x2000];
            if (global::System.String.Equals(romName, TestKernal, global::System.StringComparison.Ordinal))
            {
                image[0x1ffc] = (byte)entry;
                image[0x1ffd] = (byte)(entry >> 8);
            }
            return image;
        }
    }

    /// <summary>2026-12-12, FR-MOS6510-TIMING-001 ac-04. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim. Copies the original contiguous operation without reordering assertions or side effects.</summary>
    private static void InitializeChainRegistersAndRam(SystemClock clock, Mos6502 cpu, C64MemoryMap memory, Fixture fixture)
    {
        Assert.Equal(ClockBeforeFirstFetch, clock.TotalCycles);
        Assert.Equal(Entry, cpu.PC);
        cpu.S = cpu.X = cpu.Y = 0;
        cpu.A = fixture.InitialA;
        cpu.P = 0x26;
        memory.Span.Clear();
        foreach (var cell in fixture.Ram)
            memory.Span[cell.Address] = cell.Data;
        Assert.Equal(fixture.RamSha256, Convert.ToHexString(SHA256.HashData(memory.Span)));

    }
}
