using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Chips.Cpu;
using ViceSharp.Abstractions;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;
using Xunit;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>
    /// 2026-12-19, TR-SYSTEM-CORE-001/ac-vic20-live-via-timer1-interrupt.
    /// Restore the native checkpoint made while the real VIA pin was asserted
    /// and compare the resumed CPU entry against the pinned xvic observer.
    /// 2026-12-22, TEST-VICE-001 ac-04. Compare the active entry stages and full register state to the authenticated debugger capture.
    /// </summary>
    [Theory]
    [InlineData("vic20", "Irq", "ACEECB2C288A38579EAE099A38D330C0A42FB752483CD983064BB8C82B7D6A19", "AB563745918BCEB161AB48D7CC108FE59AE7FC6792EB0B35971D0C8705DA2F39")]
    [InlineData("vic20", "Nmi", "8A6530B53C02B3D00303FAD1B1F409E149DC9620F5F4F2DD800A389974C3A15A", "6278EAA8E3D8A5F93DC6FEDBB8310F3AB6CB8AEBE9B1E98EAF20BC216BED80E9")]
    [InlineData("vic20ntsc", "Irq", "0E801A2FD3355AB460C692916329C907C41994784942E78B90970A9FE3F2E6D9", "6DA5185E3453B4BCA760506D48C028F56C36FE78AB80F492BFA0629B80C56B52")]
    [InlineData("vic20ntsc", "Nmi", "634134DC60ADFEC8D12F1AC281EB6EEF5BE918882BDBCE9B8D6C826FF820EE2E", "34165284F94E01D42C5B6D9679A316C9E33669A5D162F27569956578EDCD5C5B")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Timer_interrupt_pending_at_native_checkpoint_resumes_in_lockstep(
        string model, string line, string fixtureHash, string traceHash)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var fixtureDirectory = Environment.GetEnvironmentVariable("VICESHARP_VIC20_INTERRUPT_VSF_DIRECTORY");
        var traceDirectory = Environment.GetEnvironmentVariable("VICESHARP_VIC20_INTERRUPT_TRACE_DIRECTORY");
        Assert.False(string.IsNullOrEmpty(fixtureDirectory));
        Assert.False(string.IsNullOrEmpty(traceDirectory));
        var bytes = await File.ReadAllBytesAsync(Path.Combine(fixtureDirectory, $"{model}-{line}.vsf"), cancellation);
        Assert.Equal(fixtureHash, Convert.ToHexString(SHA256.HashData(bytes)));
        using var stream = File.OpenRead(Path.Combine(traceDirectory, $"{model}-{line}.stock.stderr"));
        Assert.Equal(traceHash, Convert.ToHexString(SHA256.HashData(stream)));
        stream.Position = 0;
        using var nativeTrace = new StreamReader(stream);
        FindInterruptRestore(nativeTrace);
        string debugPath = Path.Combine(traceDirectory, $"{model}-{line}.gdb.log");
        string debugHash = InterruptCpuTraceHash(model, line);
        using var nativeCpu = OpenHashedTrace(debugPath, debugHash);
        using var nativeOpening = OpenHashedTrace(debugPath, debugHash);

        var transfers = new List<CheckpointTransfer>();
        var builder = new CheckpointBusBuilder(new ArchitectureBuilder(MachineTestFactory.CreateVic20RomProvider()), transfers.Add);
        var (_, _, session, rig, _, _, service) = CreateReadyRestoreSessions(builder, model, bytes);
        var saved = new SnapshotDto(ViceSharp.Host.Services.SnapshotServiceHost.NativeSnapshotFormat, 56, bytes);
        var restored = await service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId, saved), cancellation);
        if (restored.Status.Code != RpcStatusCode.Ok)
            await InspectRejectedInterruptRestore(rig, model, bytes, cancellation);
        Assert.True(restored.Status.Code == RpcStatusCode.Ok, restored.Status.Message);
        Assert.Equal(56L, rig.Clock.TotalCycles);
        var clock = Assert.IsType<SystemClock>(rig.Clock);
        var nmi = string.Equals(line, "Nmi", StringComparison.Ordinal);
        var timing = clock.CaptureInterruptTiming();
        Assert.Equal(55UL, nmi ? timing.VicNmiAssertionClock : (ulong?)timing.IrqAssertCycle);
        var cpu = Assert.IsType<Mos6502>(rig.PrimaryCpu);
        var phi2 = new CheckpointPhi2Registers(clock, cpu);
        clock.Register(phi2);
        var opening = new OpeningCpuProbe(rig, cpu);
        clock.Register(opening);
        CompareResumedInterruptEntry(nativeTrace, nativeCpu, nativeOpening, rig, phi2, opening, transfers, nmi, $"{model}-{line}");
    }

    /// <summary>2026-12-19, ac-vic20-live-via-timer1-interrupt. Identify the detached preparation failure masked by host status.</summary>
    private static async Task InspectRejectedInterruptRestore(CoordinatorMachine rig, string model, byte[] bytes, CancellationToken cancellation)
    {
        var reader = new Vic20ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var input = reader.Prepare(bytes);
        var profile = string.Equals(model, "vic20ntsc", StringComparison.Ordinal) ? ViceMachineModel.Vic20Ntsc : ViceMachineModel.Vic20Pal;
        var staged = await reader.ReadAsync(input, profile, cancellation).ConfigureAwait(false);
        _ = Vic20NativeBoardRestore.Prepare(rig, staged.Board, input.Memory, input.KeyboardRows, input.KeyboardColumns,
            input.JoyPort, staged.VisibleRaster, input.FsDrive, input.UserPort, input.StandardCartridge);
    }

    /// <summary>2026-12-22, TEST-VICE-001 ac-04. Authenticate the debugger stream whose transfers matched stock xvic.</summary>
    private static string InterruptCpuTraceHash(string model, string line) => (model, line) switch
    {
        ("vic20", "Irq") => "5C161500B0230A17269E4135BEF588B1F48327A0F2C470F75315503431ADA57F",
        ("vic20", "Nmi") => "821A18CBD2412DF7889E06D4AD562DFEE25DDAE0FF2F968677E08064E1DB21AE",
        ("vic20ntsc", "Irq") => "8EC92B82263643CD83EA5553C3D219850887C0732C2FCFC091F5D0B1BC5C2063",
        ("vic20ntsc", "Nmi") => "D3537B9D688E6A0DC83D2C938E5A12A724D0D20EAE3B226D6258D79D29FF7251",
        _ => throw new ArgumentOutOfRangeException(nameof(model), model, "No pinned VIC-20 interrupt trace for this case.")
    };

    // Pinned 6510dtvcore.c DO_INTERRUPT and DO_IRQBRK CLK_INC return sites,
    // in source execution order, relative to maincpu_mainloop in the diagnostic binary.
    private static readonly int[] IrqClosingSites = [1185, 1221, 1305, 1370, 1476, 1673, 1737];
    private static readonly int[] NmiClosingSites = [498, 534, 609, 674, 780, 823, 880];

    // Mapped read/write return sites before the corresponding native CLK_INC, in entry order.
    private static readonly int[] IrqTransferSites = [1162, 1198, 1282, 1347, 1453, 1640, 1690];
    private static readonly int[] NmiTransferSites = [475, 511, 586, 651, 757, 790, 833];

    /// <summary>2026-12-22, TEST-VICE-001 ac-04. Compare active entry registers and stages on both halves and the stock PHI2 transfers.</summary>
    private static void CompareResumedInterruptEntry(TextReader nativeTrace, TextReader nativeCpu, TextReader nativeOpening, CoordinatorMachine rig,
        CheckpointPhi2Registers phi2, OpeningCpuProbe opening, List<CheckpointTransfer> transfers, bool nmi, string testCase)
    {
        var expected = new List<CheckpointTransfer>();
        var source = new ReadyHalfCycleIndex();
        int previousRemaining = 0;
        int nativeEntryGates = 0;
        var differences = new List<HalfCycleMismatch>();
        for (var closing = 57; closing <= 66; closing++)
        {
            ReadCheckpointGate(nativeTrace, closing, expected, source.Observe);
            var (registers, caller, opcode) = ReadNativeInterruptCpuFields(nativeCpu, closing);
            transfers.Clear();
            rig.Coordinator.Step();
            Assert.Equal(closing, phi2.Clock);
            Assert.Equal(closing, rig.Clock.TotalCycles);
            long half = source.Close(closing, closing - 56);
            var expectedOpening = ReadNativeInterruptOpening(nativeOpening, half - 1, closing - 1);
            var observedOpening = opening.ReadInterruptOpening(half - 1, closing, nmi);
            if (LockstepValidator.CompareHalfCycleStates(observedOpening, expectedOpening) is { } openingDifference)
                differences.Add(openingDifference);
            var expectedState = ToPhi2State(half, registers, opcode ?? 0, 0, Assert.Single(expected), source.Stolen);
            expectedState.IrqStage = (uint)(Array.IndexOf(IrqClosingSites, caller) + 1);
            expectedState.NmiStage = (uint)(Array.IndexOf(NmiClosingSites, caller) + 1);
            if (expectedState.IrqStage != 0 || expectedState.NmiStage != 0)
                nativeEntryGates++;
            int remaining = phi2.InterruptSequenceRemaining;
            uint managedStage = remaining > 0 || previousRemaining == 1 ? (uint)(7 - remaining) : 0;
            previousRemaining = remaining;
            var managedState = ToPhi2State(half, phi2.Registers, opcode.HasValue ? phi2.Opcode : (byte)0, 0,
                Assert.Single(transfers), !phi2.ConsumedClock);
            managedState.IrqStage = nmi ? 0 : managedStage;
            managedState.NmiStage = nmi ? managedStage : 0;
            if (LockstepValidator.CompareHalfCycleStates(managedState, expectedState) is { } closingDifference)
                differences.Add(closingDifference);
            expected.Clear();
        }
        Assert.Equal(7, nativeEntryGates);
        string? output = Environment.GetEnvironmentVariable("VICESHARP_VIC20_CHECKPOINT_CPU_OUTPUT");
        Assert.False(string.IsNullOrEmpty(output));
        string path = Path.Combine(output, $"{testCase}-interrupt-entry.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new { compared = 20, entryStages = nativeEntryGates, differences }));
        Assert.True(differences.Count == 0, $"{testCase}: {differences.FirstOrDefault()?.Message} Evidence: {path}");
    }

    /// <summary>2026-12-22, TEST-VICE-001 ac-04. Select the pre-preparation register observation for the matching entry transfer.</summary>
    private static HalfCycleState ReadNativeInterruptOpening(TextReader trace, long half, int clock)
    {
        string[]? preparation = null;
        while (trace.ReadLine() is { } row)
        {
            if (!row.StartsWith("XVIC_ACTIVE_", StringComparison.Ordinal))
                continue;
            var fields = row.Split(',');
            if (ParseField(fields[2]) < clock)
                continue;
            Assert.Equal(clock, ParseField(fields[2]));
            if (string.Equals(fields[0], "XVIC_ACTIVE_PREP", StringComparison.Ordinal))
            {
                Assert.Equal(12, fields.Length);
                Assert.Null(preparation);
                preparation = fields;
                continue;
            }

            Assert.Equal("XVIC_ACTIVE_OPEN", fields[0]);
            Assert.Equal(17, fields.Length);
            int caller = ParseField(fields[11]);
            Assert.Equal(caller is 586 or 651 or 757 or 1282 or 1347 or 1453 or 1640, preparation is not null);
            var cpu = preparation ?? fields;
            var registers = new RegisterValues(ParseField(cpu[3]), ParseField(cpu[4]), ParseField(cpu[5]),
                ParseField(cpu[6]), ParseField(cpu[7]), DecodeNativeStatus(cpu[8], cpu[9], cpu[10]));
            var state = ToCpuState(half, registers, 0, 0);
            state.IrqStage = (uint)Math.Max(0, Array.IndexOf(IrqTransferSites, caller));
            state.NmiStage = (uint)Math.Max(0, Array.IndexOf(NmiTransferSites, caller));
            return state;
        }
        throw new InvalidDataException($"The native interrupt opening trace ended before clock {clock}.");
    }

    /// <summary>2026-12-22, TEST-VICE-001 ac-04. Read the debugger register and return site at the requested clock.</summary>
    private static (RegisterValues Registers, int Caller, byte? Opcode) ReadNativeInterruptCpuFields(TextReader trace, int clock)
    {
        while (trace.ReadLine() is { } row)
        {
            if (!row.StartsWith("XVIC_CPU,", StringComparison.Ordinal))
                continue;
            var fields = row.Split(',');
            Assert.Equal(17, fields.Length);
            var packet = trace.ReadLine();
            Assert.NotNull(packet);
            if (ParseField(fields[1]) < clock)
                continue;
            Assert.Equal(clock, ParseField(fields[1]));
            const string prefix = "opcode = ";
            byte? opcode = null;
            if (packet.StartsWith(prefix, StringComparison.Ordinal))
                opcode = (byte)(uint.Parse(packet[prefix.Length..], CultureInfo.InvariantCulture) & 0xFF);
            else
                Assert.Equal("No matching locals.", packet);
            return (new RegisterValues(ParseField(fields[2]), ParseField(fields[3]), ParseField(fields[4]),
                ParseField(fields[5]), ParseField(fields[6]), DecodeNativeStatus(fields[7], fields[8], fields[9])),
                ParseField(fields[10]), opcode);
        }
        throw new InvalidDataException($"The native interrupt CPU trace ended before clock {clock}.");
    }

    /// <summary>2026-12-19, ac-vic20-live-via-timer1-interrupt. Position the reader after the original native restore marker.</summary>
    private static void FindInterruptRestore(TextReader reader)
    {
        while (reader.ReadLine() is { } row)
        {
            if (!row.StartsWith("VICE_SNAP,resume,", StringComparison.Ordinal))
                continue;
            Assert.Equal(56L, long.Parse(row.Split(',')[2], CultureInfo.InvariantCulture));
            return;
        }
        Assert.Fail("Native trace has no pending interrupt restore marker.");
    }
}
