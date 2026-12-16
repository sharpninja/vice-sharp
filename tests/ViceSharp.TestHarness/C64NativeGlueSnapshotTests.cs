using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.Host.Services;
using ViceSharp.Protocol;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-glue-bank-alarm and TEST-SNP-002.
/// Verify the C64 VIC bank transitions recorded by pinned VICE around the stock GLUE checkpoints.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-glue-bank-alarm. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64NativeGlueSnapshotTests
{
    private sealed record WriteWitness(long Clock, ushort Address, byte Data, int BankAtWrite, long FinalClock, int FinalBank);

    private sealed record PendingWitness(long Clock, ushort Pc, int Kind, int OldBank, int Phi1Bank, int Phi2Bank,
        long? AlarmClock, bool ArmedAfter235, bool ArmedAfter236, long FinalClock, ushort FinalPc);

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock glue write assertions detect wrong clock or effective bank.Check both custom transitions and the discrete control against stock source clocks.</summary>
    /// Acceptance:
    [Theory]
    [InlineData("custom-pra", 0xDD00, 1, 3)]
    [InlineData("custom-ddra", 0xDD02, 2, 3)]
    [InlineData("discrete-pra", 0xDD00, 1, 2)]
    public void Mock_glue_write_assertions_detect_wrong_clock_or_effective_bank(
        string scenario, ushort address, byte data, int bank)
    {
        var observed = new WriteWitness(234, address, data, bank, 237, 2);
        AssertStockWrite(scenario, observed);
        foreach (var wrong in new[]
        {
            observed with { Clock = 235 },
            observed with { Address = (ushort)(address ^ 2) },
            observed with { Data = 0 },
            observed with { BankAtWrite = bank ^ 1 },
            observed with { FinalClock = 236 },
            observed with { FinalBank = 3 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertStockWrite(scenario, wrong));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Mock pending glue assertions distinguish the selected bank and next alarm.Check the independent alarm and selected bank values from the pinned pending reload.</summary>
    /// Acceptance:
    [Fact]
    public void Mock_pending_glue_assertions_distinguish_the_selected_bank_and_next_alarm()
    {
        var saved = new PendingWitness(235, 0x8016, 1, 2, 2, 2, 236, true, false, 239, 0x8019);
        AssertStockPending(saved);
        foreach (var wrong in new[]
        {
            saved with { Clock = 234 },
            saved with { Pc = 0x8019 },
            saved with { Kind = 0 },
            saved with { OldBank = 3 },
            saved with { Phi1Bank = 3 },
            saved with { Phi2Bank = 3 },
            saved with { AlarmClock = null },
            saved with { AlarmClock = 235 },
            saved with { ArmedAfter235 = false },
            saved with { ArmedAfter236 = true },
            saved with { FinalClock = 237 },
            saved with { FinalPc = 0x8016 }
        })
            Assert.ThrowsAny<XunitException>(() => AssertStockPending(wrong));
    }

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native public glue mos6569.Compare the CPU-visible CIA2 write and the VIC bank it selects through public restore.</summary>
    /// Acceptance:
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_glue_mos6569() =>
        await CompareNativeGlueAsync("c64", "VICESHARP_C64_GLUE_VSF_DIR");

    /// <summary>
    /// TR-LOCKSTEP-VSF-001.
    /// Use case: Native public glue mos8565.2026-11-27, ac-c64-native-glue-bank-alarm. Run the same restore test for MOS8565 in its own VICE process.</summary>
    /// Acceptance:
    [Fact]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task Native_public_glue_mos8565() =>
        await CompareNativeGlueAsync("c64c", "VICESHARP_C64C_GLUE_VSF_DIR");

    /// <summary>2026-11-27, ac-c64-native-glue-bank-alarm. Use the same write, alarm, and rollback assertions for both PAL systems.</summary>
    /// <param name="profile">The original profile test or fixture input; values and evaluation order are preserved.</param>
    /// <param name="environmentKey">The original environmentKey test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>A task representing the original asynchronous operation with its existing captured context.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: TR-LOCKSTEP-VSF-001/ac-c64-native-glue-bank-alarm. This source maintenance does not authorize acceptance.</para></remarks>
    private static async Task CompareNativeGlueAsync(string profile, string environmentKey)
    {
        string? directory = Environment.GetEnvironmentVariable(environmentKey);
        Assert.False(string.IsNullOrWhiteSpace(directory), $"BLOCKED: Supply the stock GLUE checkpoints through {environmentKey}.");
        var cancellation = TestContext.Current.CancellationToken;
        using var receipt = JsonDocument.Parse(await (File.ReadAllBytesAsync(Path.Combine(directory, "receipt.json"), cancellation)).ConfigureAwait(true));
        Assert.Equal(profile, receipt.RootElement.GetProperty("board").GetString());
        var (board, memory, clock, cpu, engine, session, service) = CreateGlueRestoreFixture(profile);
        var cases = receipt.RootElement.GetProperty("cases").EnumerateArray()
            .ToDictionary(item => item.GetProperty("name").GetString()!, StringComparer.Ordinal);
        List<(string Scenario, WriteWitness Witness)> observations = [];
        foreach (string name in new[] { "discrete-pra", "custom-pra", "custom-ddra" })
        {
            await (RestoreCheckedGlueAsync(name,"before","before-first-write.vsf",203,0x8000, cases, directory, cancellation, session, service)).ConfigureAwait(true);
            List<(long Clock, ushort Address, byte Data, int Bank)> writes = [];
            engine.TransferObserver = transfer =>
            {
                if (transfer.Access == Mos6502.BusCycleAccess.Write && transfer.Address is 0xDD00 or 0xDD02)
                    writes.Add((clock.TotalCycles - 1, transfer.Address, transfer.Data, memory.VicBankForDiagnostics));
            };
            try
            {
                clock.Step(34);
            }
            finally
            {
                engine.TransferObserver = null;
            }
            var last = Assert.Single(writes, write => write.Clock >= 230);
            observations.Add((name, new WriteWitness(last.Clock, last.Address, last.Data, last.Bank,
                clock.TotalCycles, memory.VicBankForDiagnostics)));
        }
        Assert.All(observations, item => AssertStockWrite(item.Scenario, item.Witness));

        foreach (string name in new[] { "custom-pra", "custom-ddra" })
        {
            await (RestoreCheckedGlueAsync(name,"pending","with-pending-alarm.vsf",235,0x8016, cases, directory, cancellation, session, service)).ConfigureAwait(true);
            var checkpoint = new C64NativeSnapshotRollback(board);
            AssertStockPending(ObservePendingGlueAlarm(memory, clock, cpu));
            checkpoint.Restore();
            AssertStockPending(ObservePendingGlueAlarm(memory, clock, cpu));

            await (RestoreCheckedGlueAsync(name,"pending","with-pending-alarm.vsf",235,0x8016, cases, directory, cancellation, session, service)).ConfigureAwait(true);
            Assert.True(memory.CaptureVicBanks().Armed);
            await (RestoreCheckedGlueAsync(name,"saved","after-write.vsf",235,0x8019, cases, directory, cancellation, session, service)).ConfigureAwait(true);
            var settled = memory.CaptureVicBanks();
            Assert.Equal((2, 2, 2), (settled.OldBank, settled.Phi1Bank, settled.Phi2Bank));
            Assert.False(settled.Armed);
            Assert.Null(settled.AlarmClock);
        }
    }

    /// <summary>Performs the unchanged contiguous CreateGlueRestoreFixture sequence for CompareNativeGlueAsync.</summary>
    /// <param name="profile">The original profile fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-glue-bank-alarm. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static (IMachine board, C64MemoryMap memory, SystemClock clock, Mos6502 cpu, Mos6502.CycleExecution engine, EmulatorRuntimeSession session, ISnapshotService service) CreateGlueRestoreFixture(string profile)
    {
        var board = C64NativeSnapshotRuntimeBindingTests.CreateReadyBoard(profileId: profile);
        var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var cpu = Assert.IsType<Mos6502>(board.PrimaryCpu);
        var engine = Assert.IsType<Mos6502.CycleExecution>(cpu.ActiveCycleExecution);
        var registry = new EmulatorRuntimeRegistry();
        var session = new EmulatorRuntimeSession($"c64-glue-{profile}", board.Architecture, board);
        registry.Add(session);
        ISnapshotService service = new SnapshotServiceHost(registry);
        return (board, memory, clock, cpu, engine, session, service);
    }

    /// <summary>Performs the unchanged RestoreCheckedAsync local-function body for CompareNativeGlueAsync with explicit stable captures.</summary>
    /// <param name="name">The unchanged name input to the original local function.</param>
    /// <param name="entry">The unchanged entry input to the original local function.</param>
    /// <param name="file">The unchanged file input to the original local function.</param>
    /// <param name="expectedClock">The unchanged expectedClock input to the original local function.</param>
    /// <param name="expectedPc">The unchanged expectedPc input to the original local function.</param>
    /// <param name="cases">The original cases fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="directory">The original directory fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="cancellation">The original cancellation fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="session">The original session fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="service">The original service fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-glue-bank-alarm. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static async Task RestoreCheckedGlueAsync(string name, string entry, string file, long expectedClock, ushort expectedPc, Dictionary<string, JsonElement> cases, string directory, CancellationToken cancellation, EmulatorRuntimeSession session, ISnapshotService service)         {
            string? hash = cases[name].GetProperty(entry).GetProperty("identity").GetProperty("Hash").GetString();
            string path = Path.Combine(directory, name, file);
            byte[] bytes = await (File.ReadAllBytesAsync(path, cancellation)).ConfigureAwait(true);
            Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(bytes)));
            var generation = session.SnapshotMutationGeneration;
            var result = await (service.RestoreSnapshotAsync(new RestoreSnapshotRequest(session.SessionId,
                new SnapshotDto(SnapshotServiceHost.NativeSnapshotFormat, 0, bytes)), cancellation)).ConfigureAwait(true);
            Assert.True(result.Status.Code == RpcStatusCode.Ok, result.Status.Message);
            Assert.NotNull(result.EmulatorStatus);
            Assert.Equal((expectedClock, expectedPc, generation + 1),
                (result.EmulatorStatus.Cycle, result.EmulatorStatus.Pc, session.SnapshotMutationGeneration));
            Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(await (File.ReadAllBytesAsync(path, cancellation)).ConfigureAwait(true))));
        }


    /// <summary>Performs the unchanged ObservePendingAlarm local-function body for CompareNativeGlueAsync with explicit stable captures.</summary>
    /// <param name="memory">The original memory fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="clock">The original clock fixture or observation input, passed without conversion or mutation.</param>
    /// <param name="cpu">The original cpu fixture or observation input, passed without conversion or mutation.</param>
    /// <returns>The unchanged result of the extracted fixture or observation sequence.</returns>
    /// <remarks>2026-12-12: TR-LOCKSTEP-VSF-001/ac-c64-native-glue-bank-alarm. Extract contiguous source without changing test identities, inputs, assertion order, lifetime boundaries, or acceptance state.</remarks>
    private static PendingWitness ObservePendingGlueAlarm(C64MemoryMap memory, SystemClock clock, Mos6502 cpu)         {
            var start = memory.CaptureVicBanks();
            var startClock = clock.TotalCycles;
            var startPc = cpu.PC;
            clock.Step(); // VICE source clock 235.
            bool beforeDue = memory.CaptureVicBanks().Armed;
            clock.Step(); // VICE source clock 236.
            var afterDue = memory.CaptureVicBanks();
            Assert.Equal((2, 2), (afterDue.Phi1Bank, afterDue.Phi2Bank));
            Assert.Null(afterDue.AlarmClock);
            clock.Step(2);
            return new PendingWitness(startClock, startPc, start.Kind, start.OldBank, start.Phi1Bank, start.Phi2Bank,
                start.AlarmClock, beforeDue, afterDue.Armed, clock.TotalCycles, cpu.PC);
        }


    /// <summary>Observe the bank after the last CIA2 store and after the native alarm window.</summary>
    private static void AssertStockWrite(string scenario, WriteWitness actual)
    {
        var expected = scenario switch
        {
            "custom-pra" => new WriteWitness(234, 0xDD00, 1, 3, 237, 2),
            "custom-ddra" => new WriteWitness(234, 0xDD02, 2, 3, 237, 2),
            "discrete-pra" => new WriteWitness(234, 0xDD00, 1, 2, 237, 2),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
        Assert.Equal(expected, actual);
    }

    /// <summary>Observe CIA2's effective bank and the separately armed stock alarm.</summary>
    private static void AssertStockPending(PendingWitness actual) =>
        Assert.Equal(new PendingWitness(235, 0x8016, 1, 2, 2, 2, 236, true, false, 239, 0x8019), actual);
}
