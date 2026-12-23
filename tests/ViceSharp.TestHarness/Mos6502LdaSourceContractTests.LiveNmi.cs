using ViceSharp.Abstractions;
using ViceSharp.Architectures.Vic20;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class Mos6502LdaSourceContractTests
{
    private sealed record LiveNmiCase(ushort Start, byte Status, int InjectAt, int SourceStamp,
        bool ReleaseImmediately, byte PriorOpcode, Transfer[] BeforeNmi, ushort ReturnPc);

    /// <summary>2026-12-18. Exercise live VIA1 NMI boundary ages on both VIC-20 models.</summary>
    public static IEnumerable<object[]> LiveNmiCases()
    {
        foreach (var board in new[] { "vic20", "vic20ntsc" })
        foreach (var path in new[] { "short-fresh-pulse", "short-mature", "cross-mature", "untaken-fresh", "brk-guard" })
        foreach (var snapshot in new[] { false, true })
            yield return [board, path, snapshot];
    }

    /// <summary>
    /// 2026-12-18, TEST-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi.
    /// Reject an early NMI, missing dummy read, broken stack frame or bad vector.
    /// </summary>
    [Theory]
    [MemberData(nameof(LiveNmiCases))]
    public void Live_Vic20_nmi_comparator_rejects_wrong_entry(string board, string path, bool snapshot)
    {
        var scenario = MakeLiveNmiCase(path);
        var expected = ExpectedLiveNmi(scenario);
        CheckLiveNmi(expected, expected with { Transfers = [.. expected.Transfers] });
        var firstDummyIndex = scenario.BeforeNmi.Length;
        var first = expected.Transfers[firstDummyIndex];
        var write = expected.Transfers[firstDummyIndex + 2];
        Reject(expected with { Transfers = [.. expected.Transfers.Take(firstDummyIndex),
            first with { Clock = first.Clock - 1 }, .. expected.Transfers.Skip(firstDummyIndex + 1)] });
        Reject(expected with { Transfers = [.. expected.Transfers.Take(firstDummyIndex),
            .. expected.Transfers.Skip(firstDummyIndex + 1)] });
        Reject(expected with { Transfers = [.. expected.Transfers.Take(firstDummyIndex + 2),
            write with { Data = write.Data ^ 1 }, .. expected.Transfers.Skip(firstDummyIndex + 3)] });
        Reject(expected with { Completed = expected.Completed with { Pc = 0x0601 } });
        Reject(expected with { Completed = expected.Completed with { P = (byte)(expected.Completed.P ^ 4) } });
        Reject(expected with { ClosingClocks = [expected.ClosingClocks[0] with { Pc = expected.Completed.Pc }] });
        if (snapshot || string.Equals(board, "vic20ntsc", StringComparison.Ordinal))
            Reject(expected with { Completed = expected.Completed with { S = 0xFF } });
        return;

        void Reject(Observation wrong) => Assert.ThrowsAny<XunitException>(() => CheckLiveNmi(expected, wrong));
    }

    /// <summary>
    /// 2026-12-18, FR-MOS6502-OP-BNE-REL-001 ac-live-vic20-nmi.
    /// Feed the real board's NMI line and verify the entry trace and completed
    /// state reconstructed from pinned mainviccpu.c and 6510dtvcore.c.
    /// </summary>
    [Theory]
    [MemberData(nameof(LiveNmiCases))]
    public void Live_Vic20_nmi_matches_pinned_branch_and_vector_timing(string board, string path, bool snapshot)
    {
        var scenario = MakeLiveNmiCase(path);
        var expected = ExpectedLiveNmi(scenario);
        var transfers = new List<Transfer>();
        FetchAudit? audit = null;
        var machine = new ArchitectureBuilder(new FixtureRoms()).BuildVic20Machine(new Vic20Descriptor(board),
            bus => audit = new FetchAudit(bus, transfers));
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        var clock = Assert.IsType<SystemClock>(machine.Clock);
        clock.RestoreLegacyPosition(10);
        cpu.AdoptNativeInstructionBoundary(InitialA, 2, 3, 0xFF, scenario.Status, scenario.Start, scenario.PriorOpcode);
        machine.Bus.RegisterDevice(new MappedMemory(clock, expected.Transfers, expected.Completed.Pc));
        Assert.NotNull(audit);
        audit.Clock = clock;
        var origin = clock.TotalCycles;
        audit.Origin = origin;
        var via = Assert.IsAssignableFrom<IInterruptSource>(machine.Devices.GetByRole(DeviceRole.Via1));
        var nmi = Assert.IsType<InterruptLine>(Assert.Single(via.ConnectedLines));
        Assert.Equal(InterruptType.Nmi, nmi.Type);
        var pulse = new LiveNmiFixtureSource();
        var closing = new ClosingClockAudit(cpu);
        clock.Register(closing);

        clock.Step(scenario.InjectAt);
        nmi.Assert(pulse, origin + scenario.SourceStamp);
        if (scenario.ReleaseImmediately)
            nmi.Release(pulse, origin + scenario.SourceStamp);
        if (snapshot)
        {
            // Latch the source timestamp, then exercise the file format without
            // advancing the CPU or rewinding the scripted bus callbacks.
            clock.Step();
            var saved = clock.CaptureSnapshot();
            var rollback = clock.CaptureClockRollback();
            clock.RestoreLegacyPosition(clock.TotalCycles);
            rollback();
            Assert.Equal(saved, clock.CaptureSnapshot());
            clock.RestoreLegacyPosition(clock.TotalCycles);
            clock.RestoreSnapshot(saved);
        }

        clock.Step(expected.Transfers[^1].Clock - (clock.TotalCycles - origin));
        CheckLiveNmi(expected, new Observation([.. transfers], [closing.States[^1]],
            new State(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P)));
    }

    private static void CheckLiveNmi(Observation expected, Observation actual) => CheckNop(expected, actual);

    private static LiveNmiCase MakeLiveNmiCase(string path) => path switch
    {
        "short-fresh-pulse" => new(0x0400, 0x20, 1, 1, true, 0xEA,
            [new(1, Access.MappedFetch, 0x0400, 0xD0), new(2, Access.MappedFetch, 0x0401, 2),
                new(3, Access.DummyRead, 0x0402, 0xEA), new(4, Access.MappedFetch, 0x0404, 0xEA),
                new(5, Access.MappedFetch, 0x0405, 0xEA)], 0x0405),
        "short-mature" => new(0x0400, 0x20, 1, 0, false, 0xEA,
            [new(1, Access.MappedFetch, 0x0400, 0xD0), new(2, Access.MappedFetch, 0x0401, 2),
                new(3, Access.DummyRead, 0x0402, 0xEA)], 0x0404),
        "cross-mature" => new(0x04FC, 0x20, 2, 2, false, 0xEA,
            [new(1, Access.MappedFetch, 0x04FC, 0xD0), new(2, Access.MappedFetch, 0x04FD, 4),
                new(3, Access.DummyRead, 0x04FE, 0xEA), new(4, Access.DummyRead, 0x0402, 0xEA)], 0x0502),
        "untaken-fresh" => new(0x0400, 0x22, 1, 1, false, 0xEA,
            [new(1, Access.MappedFetch, 0x0400, 0xD0), new(2, Access.MappedFetch, 0x0401, 2),
                new(3, Access.MappedFetch, 0x0402, 0xEA), new(4, Access.MappedFetch, 0x0403, 0xEA)], 0x0403),
        "brk-guard" => new(0x0400, 0x24, 0, -2, false, 0,
            [new(1, Access.MappedFetch, 0x0400, 0xEA), new(2, Access.MappedFetch, 0x0401, 0xEA)], 0x0401),
        _ => throw new ArgumentOutOfRangeException(nameof(path))
    };

    private static Observation ExpectedLiveNmi(LiveNmiCase scenario)
    {
        var last = scenario.BeforeNmi[^1].Clock;
        var returnPc = scenario.ReturnPc;
        Transfer[] entry =
        [
            new(last + 1, Access.DummyRead, returnPc, 0xEA), new(last + 2, Access.DummyRead, returnPc, 0xEA),
            new(last + 3, Access.Write, 0x01FF, (uint)(returnPc >> 8)),
            new(last + 4, Access.Write, 0x01FE, (uint)(returnPc & 0xFF)),
            new(last + 5, Access.Write, 0x01FD, scenario.Status),
            new(last + 6, Access.Read, 0xFFFA, 0), new(last + 7, Access.Read, 0xFFFB, 6)
        ];
        return new([.. scenario.BeforeNmi, .. entry],
            [new(returnPc, InitialA, 2, 3, 0xFC, scenario.Status)],
            new(0x0600, InitialA, 2, 3, 0xFC, (byte)(scenario.Status | 0x04)));
    }

    private sealed class LiveNmiFixtureSource : IInterruptSource
    {
        public DeviceId Id => new(0xFE);
        public DeviceId SourceId => Id;
        public string Name => "VIC-20 NMI pulse fixture";
        public IReadOnlyList<IInterruptLine> ConnectedLines => [];
        public void Reset() { }
    }
}
