using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.ViceCompatibility;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64NativeReadyStateGateTests
{
    /// <summary>
    /// 2026-12-15, TR-LOCKSTEP-VSF-001 AC4 and TEST-SNP-002/ac-c64-ready-raw-continuation.
    /// Use case: A scripted MOS6569 closing gate provides the scheduled device state.
    /// Acceptance: The exact gate passes and each altered VIC-II or CIA field fails.
    /// </summary>
    [Fact]
    public void Mock_ready_continuation_rejects_each_wrong_scheduled_device_value()
    {
        const long clock = 2_142_507;
        // Closing gate immediately following the pinned MOS6569 READY restore.
        var expected = new ReadyScheduledContinuation(311, 0, 155, 1, 1, 1,
            2_147_506, 2_147_844, 2_147_506, 2_147_886);

        CheckReadyScheduledContinuation(clock, expected, expected);
        Reject("VicRasterIrqLine", expected with { RasterIrqLine = 310 });
        Reject("VicRasterIrqTriggered", expected with { RasterIrqTriggered = 1 });
        Reject("VicReg11Delay", expected with { Reg11Delay = 154 });
        Reject("VicVBorder", expected with { VerticalBorder = 0 });
        Reject("VicPendingVBorder", expected with { NextVerticalBorder = 0 });
        Reject("VicMainBorder", expected with { MainBorder = 0 });
        Reject("CIA1.idle_alarm", expected with { CiaOneIdle = 2_147_507 });
        Reject("CIA1.tod_alarm", expected with { CiaOneTod = expected.CiaTwoTod });
        Reject("CIA2.idle_alarm", expected with { CiaTwoIdle = ulong.MaxValue });
        Reject("CIA2.tod_alarm", expected with { CiaTwoTod = expected.CiaOneTod });

        void Reject(string field, ReadyScheduledContinuation wrong)
        {
            var exception = Assert.ThrowsAny<XunitException>(() =>
                CheckReadyScheduledContinuation(clock, expected, wrong));
            Assert.StartsWith($"READY clock {clock}, {field}:", exception.Message, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// 2026-12-15, TR-LOCKSTEP-VSF-001 AC4 and TEST-SNP-002/ac-c64-ready-raw-continuation.
    /// Use case: Restore each pinned PAL READY fixture through the public session.
    /// Acceptance: The physical bus, VIC-II latches, and CIA deadlines agree at the closing clocks.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public async Task PalPublicReadyRestoreMatchesScheduledContinuation(string model)
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(
            RequiredPath("VICESHARP_C64_READY_STATE_GATES"), cancellation));
        using var extension = JsonDocument.Parse(await File.ReadAllBytesAsync(
            RequiredPath("VICESHARP_C64_READY_SCHEDULED_GATES"), cancellation));
        Assert.Equal(PinnedRevision, manifest.RootElement.GetProperty("Revision").GetString());
        Assert.Equal(PinnedRevision, extension.RootElement.GetProperty("revision").GetString());
        var original = Assert.Single(manifest.RootElement.GetProperty("Cases").EnumerateArray(),
            row => string.Equals(row.GetProperty("Model").GetString(), model, StringComparison.Ordinal));
        var native = Assert.Single(extension.RootElement.GetProperty("models").EnumerateArray(),
            row => string.Equals(row.GetProperty("model").GetString(), model, StringComparison.Ordinal));
        Assert.Equal("951A0DE1D9F0C33E47CB9D8EBCDC802F317986827527757A6261F71431636381",
            native.GetProperty("observerSHA256").GetString());
        Assert.True(native.GetProperty("stoppedAtFinalGate").GetBoolean());
        Assert.Equal(ReadyClocks, native.GetProperty("count").GetInt32());
        long first = original.GetProperty("FirstGate").GetInt64();
        Assert.Equal(first, native.GetProperty("firstClock").GetInt64());
        Assert.Equal(first + ReadyClocks - 1, native.GetProperty("lastClock").GetInt64());
        string gates = ReadHashedInput(native, "state", "stateSHA256");
        bool c64 = string.Equals(model, "c64", StringComparison.Ordinal);
        string fixturePath = c64 ? RequiredPath("VICESHARP_C64_MOS6569_READY_VSF") :
            Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf", "ready-c64sc-truedrive.vsf");
        byte[] fixture = await File.ReadAllBytesAsync(fixturePath, cancellation);
        Assert.Equal(original.GetProperty("OriginalFixtureSHA256").GetString(), Convert.ToHexString(SHA256.HashData(fixture)));
        string stockBus = c64 ? RequiredPath("VICESHARP_C64_MOS6569_READY_TRACE") : RequiredPath("VICESHARP_C64_READY_TRACE");
        AssertFileHash(stockBus, c64 ? "5B6347E106A7913318A9A379ED89C1EE9C97ACC761D6DE209028F7994723B510" :
            "D1597DB8ADFE1803A42161E970B812A89EF3018509CE103F47534A19A2EA72C8");
        var board = await RestorePublicReady(model, fixture, first - 1, cancellation, PalOraclePower,
            preparePendingWrite: true);
        AssertReadyCpuBoundary(X64ScNativeLaunch.ReadMainCpu(fixture).Pc, ObserveReadyCpuBoundary(board));

        var mismatch = LockstepValidator.CompareC64ExactObserverTrace(ObserveScheduledContinuation(board, gates),
            File.ReadLines(stockBus), 2 * ReadyClocks, (ulong)first, waitForResume: true);
        Assert.True(mismatch is null, mismatch?.ToString());
    }

    /// <summary>2026-12-15, TEST-SNP-002/ac-c64-ready-raw-continuation. Read each stock gate at the corresponding managed bus close.</summary>
    private static IEnumerable<C64ObserverRecord> ObserveScheduledContinuation(IMachine board, string path)
    {
        using var rows = File.ReadLines(path).GetEnumerator();
        Assert.True(rows.MoveNext());
        var columns = rows.Current.Split(',').Select((name, index) => (name, index))
            .ToDictionary(column => column.name, column => column.index, StringComparer.Ordinal);
        var clock = Assert.IsType<SystemClock>(board.Clock);
        var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
        var cia1 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia1));
        var cia2 = Assert.IsType<Mos6526>(board.Devices.GetByRole(DeviceRole.Cia2));
        foreach (var bus in C64NativeSnapshotRuntimeBindingTests.ObserveManagedBoard(board, clock, vic, ReadyClocks))
        {
            if (bus.Phase == ClockPhase.Phi2)
            {
                Assert.True(rows.MoveNext(), $"Missing extended READY state at clock {clock.TotalCycles}.");
                string[] values = rows.Current.Split(',');
                Assert.Equal(columns.Count, values.Length);
                ulong Read(string name) => ulong.Parse(values[columns[name]], CultureInfo.InvariantCulture);
                CheckField(clock.TotalCycles, "Clock", Read("Clock"), (ulong)clock.TotalCycles);
                var expected = new ReadyScheduledContinuation(Read("VicRasterIrqLine"), Read("VicRasterIrqTriggered"),
                    Read("VicReg11Delay"), Read("VicVBorder"), Read("VicPendingVBorder"), Read("VicMainBorder"),
                    Read("CIA1.idle_alarm"), Read("CIA1.tod_alarm"), Read("CIA2.idle_alarm"), Read("CIA2.tod_alarm"));
                CheckReadyScheduledContinuation(clock.TotalCycles, expected, SampleScheduledContinuation(clock.TotalCycles, vic, cia1, cia2));
            }
            yield return bus;
        }
        Assert.False(rows.MoveNext(), "Unexpected extra extended READY state gate.");
    }

    /// <summary>2026-12-15, TR-LOCKSTEP-VSF-001 AC4. Project the live managed CIA clocks into the native board clock domain.</summary>
    private static ReadyScheduledContinuation SampleScheduledContinuation(long clock, Mos6569 vic, Mos6526 cia1, Mos6526 cia2)
    {
        var raster = vic.CaptureRasterCompare();
        var delay = vic.CaptureReg11Delay();
        var border = vic.CaptureBorder();
        return new(raster.Line, raster.Triggered ? 1UL : 0UL, delay.Delay,
            border.VerticalBorder ? 1UL : 0UL, border.VerticalBorderNext ? 1UL : 0UL, border.MainBorder ? 1UL : 0UL,
            Idle(cia1), Tod(cia1), Idle(cia2), Tod(cia2));

        ulong Idle(Mos6526 cia)
        {
            var irq = cia.CaptureIrqPipeline();
            return checked((ulong)(clock - irq.Clock + irq.IdleAlarm));
        }

        ulong Tod(Mos6526 cia)
        {
            var tod = cia.CaptureTod();
            return checked((ulong)(clock + tod.PowerPeriod - tod.CycleCounter));
        }
    }

    /// <summary>2026-12-15, TR-LOCKSTEP-VSF-001 AC4. State sampled at the close of a READY clock.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct ReadyScheduledContinuation(
        ulong RasterIrqLine, ulong RasterIrqTriggered, ulong Reg11Delay,
        ulong VerticalBorder, ulong NextVerticalBorder, ulong MainBorder,
        ulong CiaOneIdle, ulong CiaOneTod, ulong CiaTwoIdle, ulong CiaTwoTod);

    /// <summary>2026-12-15, TEST-SNP-002/ac-c64-ready-raw-continuation. Compare the independent closing-gate values.</summary>
    private static void CheckReadyScheduledContinuation(long clock, ReadyScheduledContinuation expected,
        ReadyScheduledContinuation actual)
    {
        CheckField(clock, "VicRasterIrqLine", expected.RasterIrqLine, actual.RasterIrqLine);
        CheckField(clock, "VicRasterIrqTriggered", expected.RasterIrqTriggered, actual.RasterIrqTriggered);
        CheckField(clock, "VicReg11Delay", expected.Reg11Delay, actual.Reg11Delay);
        CheckField(clock, "VicVBorder", expected.VerticalBorder, actual.VerticalBorder);
        CheckField(clock, "VicPendingVBorder", expected.NextVerticalBorder, actual.NextVerticalBorder);
        CheckField(clock, "VicMainBorder", expected.MainBorder, actual.MainBorder);
        CheckField(clock, "CIA1.idle_alarm", expected.CiaOneIdle, actual.CiaOneIdle);
        CheckField(clock, "CIA1.tod_alarm", expected.CiaOneTod, actual.CiaOneTod);
        CheckField(clock, "CIA2.idle_alarm", expected.CiaTwoIdle, actual.CiaTwoIdle);
        CheckField(clock, "CIA2.tod_alarm", expected.CiaTwoTod, actual.CiaTwoTod);
    }
}
