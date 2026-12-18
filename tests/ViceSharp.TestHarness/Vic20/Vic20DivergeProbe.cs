namespace ViceSharp.TestHarness.Vic20;

using System.Text;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.Vic;
using ViceSharp.Core;
using Xunit;

/// <summary>
/// Every-cycle CPU lockstep vs xvic (A/X/Y/S/P/PC) on the production create/step path.
/// </summary>
[Collection("NativeVice")]
public sealed class Vic20DivergeProbe
{
    /// <summary>~0.45s PAL machine time; keeps CI focused while proving past 5005/5023.</summary>
    public const int FocusedBudgetCycles = 500_000;

    /// <summary>~2s PAL machine time (2 * 1_108_405).</summary>
    public const int TwoSecondPalCycles = 2_216_810;

    /// <summary>~10s PAL machine time (10 * 1_108_405).</summary>
    public const int TenSecondPalCycles = 11_084_050;

    /// <summary>~10s NTSC machine time (10 * 1_022_727).</summary>
    public const int TenSecondNtscCycles = 10_227_270;

    /// <summary>
    /// Every-cycle CPU match for a focused multi-hundred-k window (past former 5005/5023 fails).
    /// Fails closed when any pinned oracle prerequisite is absent or stale.
    /// </summary>
    [Fact]
    [Trait("Category", "ShimLegacy")]
    public void EveryCycle_CpuRegs_Match_FocusedWindow()
    {
        XvicOraclePrerequisites.ValidateCurrent();

        var matched = RunEveryCycle(FocusedBudgetCycles);
        Assert.True(matched == FocusedBudgetCycles,
            $"expected full match for {FocusedBudgetCycles} cycles, matched={matched}");
    }

    /// <summary>
    /// Long every-cycle probe (~2s PAL). Skips unless VICESHARP_LOCKSTEP_2S=1
    /// so the default Vic20 filter stays fast.
    /// </summary>
    [Fact]
    [Trait("Category", "ShimLegacy")]
    public void EveryCycle_CpuRegs_Match_TwoSecondPal()
    {
        XvicOraclePrerequisites.ValidateCurrent();
        if (!string.Equals(Environment.GetEnvironmentVariable("VICESHARP_LOCKSTEP_2S"), "1", StringComparison.Ordinal))
            return;

        var matched = RunEveryCycle(TwoSecondPalCycles);
        Assert.True(matched == TwoSecondPalCycles,
            $"expected full match for {TwoSecondPalCycles} cycles, matched={matched}");
    }

    /// <summary>
    /// Long every-cycle probe (~10s PAL). Skips unless VICESHARP_LOCKSTEP_10S=1
    /// (wall ~30-90s; keep off default filters).
    /// </summary>
    [Fact]
    [Trait("Category", "ShimLegacy")]
    public void EveryCycle_CpuRegs_Match_TenSecondPal()
    {
        XvicOraclePrerequisites.ValidateCurrent();
        if (!string.Equals(Environment.GetEnvironmentVariable("VICESHARP_LOCKSTEP_10S"), "1", StringComparison.Ordinal))
            return;

        var matched = RunEveryCycle(TenSecondPalCycles, "vic20");
        Assert.True(matched == TenSecondPalCycles,
            $"expected full match for {TenSecondPalCycles} cycles, matched={matched}");
    }

    /// <summary>
    /// Long every-cycle probe (~10s NTSC). Skips unless VICESHARP_LOCKSTEP_10S=1.
    /// </summary>
    [Fact]
    [Trait("Category", "ShimLegacy")]
    public void EveryCycle_CpuRegs_Match_TenSecondNtsc()
    {
        XvicOraclePrerequisites.ValidateCurrent();
        if (!string.Equals(Environment.GetEnvironmentVariable("VICESHARP_LOCKSTEP_10S"), "1", StringComparison.Ordinal))
            return;

        var matched = RunEveryCycle(TenSecondNtscCycles, "vic20ntsc");
        Assert.True(matched == TenSecondNtscCycles,
            $"expected full match for {TenSecondNtscCycles} cycles (vic20ntsc), matched={matched}");
    }

    /// <summary>
    /// Steps managed Vic20 and native xvic together; returns matched cycle count.
    /// Throws with a ring dump on first A/X/Y/S/P/PC mismatch, and (unless
    /// VICESHARP_LOCKSTEP_VIDEO=0) on first VIC-I video pipeline mismatch.
    /// Video is tracked like CPU: every phi2 after step, not end-of-frame only.
    /// </summary>
    /// <remarks>2026-12-12: TR-CYCLE-001 (existing criteria: ac-01, ac-02, ac-03, ac-04, ac-05, ac-06, ac-07, ac-ten-profile-frame-bus-parity). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    public static int RunEveryCycle(int budget, string modelSelector = "vic20")
    {
        using var native = ViceNative.CreateInstance(modelSelector);
        native.Reset();
        var managed = MachineTestFactory.CreateVic20Machine(modelSelector);
        managed.Reset();
        var cpu = managed.Devices.GetAll<Mos6502>().First();
        var vic = managed.Devices.GetAll<Mos6561>().FirstOrDefault();
        var trackVideo = !string.Equals(
            Environment.GetEnvironmentVariable("VICESHARP_LOCKSTEP_VIDEO"),
            "0",
            StringComparison.Ordinal);

        var log = new StringBuilder();
        const int pre = 12;
        var ring = new string[pre];
        var ringAt = 0;
        var ringCount = 0;

        for (var i = 1; i <= budget; i++)
        {
            native.Step();
            managed.Clock.Step();
            var n = native.GetState();
            var m = managed.GetState();
            var mismatch = n.PC != m.PC || n.A != m.A || n.X != m.X || n.Y != m.Y || n.S != m.S || n.P != m.P;
            string? videoDetail = null;
            if (trackVideo && vic is not null)
            {
                var nv = native.GetVic20VideoState();
                var mv = vic.CaptureVideoLockstepState((uint)i);
                videoDetail = Vic20VideoLockstep.DescribeMismatch(nv, mv);
            }

            var line =
                $"c={i} nPC=${n.PC:X4} mPC=${m.PC:X4} nA=${n.A:X2} mA=${m.A:X2} nX=${n.X:X2} mX=${m.X:X2} " +
                $"nY=${n.Y:X2} mY=${m.Y:X2} nS=${n.S:X2} mS=${m.S:X2} nP=${n.P:X2} mP=${m.P:X2} " +
                $"dbgCyc={cpu.DebugCycle} op=${cpu.DebugOpcode:X2} trail={cpu.DebugPriorTrailingAtNextPc} " +
                $"nonOvlR={cpu.DebugNonOverlappedRegion} nonOvlF={cpu.DebugNonOverlappedFetchPhase} " +
                $"dly={cpu.DebugDelayNextFetch} stg={cpu.DebugStagedMemoryReadCompleted} " +
                $"irq={cpu.DebugInterruptSequenceRemaining} mis={mismatch} vmis={videoDetail is not null}";

            ring[ringAt] = line;
            ringAt = (ringAt + 1) % pre;
            if (ringCount < pre)
                ringCount++;
            WriteOriginalRequestedDump(native, managed, i, n, m, mismatch, videoDetail);

            if (videoDetail is not null)
            {
                ThrowOriginalVideoDivergence(ringAt, ringCount, pre, ring, log, videoDetail, i, budget);
            }

            if (!mismatch)
                continue;
            ThrowOriginalCpuDivergence(ringAt, ringCount, pre, ring, log, cpu, managed, native, n, m, vic, i, budget);
        }

        return budget;
    }

    /// <summary>Writes the unchanged optional checkpoint diagnostic at its original point without changing per-cycle observations.</summary>
    /// <remarks>2026-12-12: TR-CYCLE-001/ac-04. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="native">Original native value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="managed">Original managed value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="i">Original i value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="n">Original n value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="m">Original m value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="mismatch">Original mismatch value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="videoDetail">Original videoDetail value, reference or alias supplied at the unchanged execution point.</param>
    private static void WriteOriginalRequestedDump(ViceSharp.Abstractions.IViceNative native, ViceSharp.Abstractions.IMachine managed, int i, ViceSharp.Abstractions.MachineState n, ViceSharp.Abstractions.MachineState m, bool mismatch, string? videoDetail)
{

        // Optional checkpoint dump (VICESHARP_LOCKSTEP_DUMP=1316731,2055609;
        // VICESHARP_LOCKSTEP_DUMP_FILE=path).
        var dumpSpec = Environment.GetEnvironmentVariable("VICESHARP_LOCKSTEP_DUMP");
        var dumpFile = Environment.GetEnvironmentVariable("VICESHARP_LOCKSTEP_DUMP_FILE");
        if (!string.IsNullOrEmpty(dumpSpec) && !string.IsNullOrEmpty(dumpFile))
        {
            foreach (var part in dumpSpec.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (int.TryParse(part, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.CurrentCulture, out var dumpAt) && dumpAt == i)
                {
                    var bb = managed.Bus as BasicBus;
                    var vicChip = managed.Devices.GetAll<Mos6561>().FirstOrDefault();
                    var nv = native.GetVicState();
                    File.AppendAllText(dumpFile,
                        $"DUMP c={i} nA=${n.A:X2} mA=${m.A:X2} nP=${n.P:X2} mP=${m.P:X2} " +
                        $"mRast={vicChip?.CurrentRasterLine} nRast={nv.RasterLine} " +
                        $"mCyc={vicChip?.CycleInLine} nCyc={nv.RasterCycle} " +
                        $"mFetch={vicChip?.DebugVBusFetchState} nFetch={nv.IdleState} " +
                        $"m$9124=${managed.Bus.Peek(0x9124):X2} n$9124=${native.PeekBus(0x9124):X2} " +
                        $"m$9125=${managed.Bus.Peek(0x9125):X2} n$9125=${native.PeekBus(0x9125):X2} " +
                        $"m$912B=${managed.Bus.Peek(0x912B):X2} n$912B=${native.PeekBus(0x912B):X2} " +
                        $"m$912D=${managed.Bus.Peek(0x912D):X2} n$912D=${native.PeekBus(0x912D):X2} " +
                        $"m$912E=${managed.Bus.Peek(0x912E):X2} n$912E=${native.PeekBus(0x912E):X2} " +
                        $"mis={mismatch} vmis={videoDetail}{Environment.NewLine}");
                }
            }
        }
}

    /// <summary>Retains the original ordered CPU-divergence evidence and throws the same exception payload on the same branch.</summary>
    /// <remarks>2026-12-12: TR-CYCLE-001/ac-04. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="ringAt">Original ringAt value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="ringCount">Original ringCount value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="pre">Original pre value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="ring">Original ring value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="log">Original log value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="cpu">Original cpu value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="managed">Original managed value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="native">Original native value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="n">Original n value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="m">Original m value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="vic">Original vic value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="i">Original i value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="budget">Original budget value, reference or alias supplied at the unchanged execution point.</param>
    private static void ThrowOriginalCpuDivergence(int ringAt, int ringCount, int pre, string[] ring, StringBuilder log, Mos6502 cpu, ViceSharp.Abstractions.IMachine managed, ViceSharp.Abstractions.IViceNative native, ViceSharp.Abstractions.MachineState n, ViceSharp.Abstractions.MachineState m, Mos6561? vic, int i, int budget)
{

        var start = (ringAt - ringCount + pre) % pre;
        for (var k = 0; k < ringCount; k++)
            log.AppendLine(ring[(start + k) % pre]);

        // Extra bus evidence for load/store diverges.
        var op = cpu.DebugOpcode;
        var opAddr = cpu.DebugOpcodeAddress;
        ushort absAddr = 0;
        if (op is 0xAD or 0xAE or 0xAC or 0x8D or 0x8E or 0x8C or 0xEE or 0xCE
            or 0xBD or 0xB9 or 0xBC or 0xBE)
        {
            var lo = managed.Bus.Peek((ushort)(opAddr + 1));
            var hi = managed.Bus.Peek((ushort)(opAddr + 2));
            absAddr = (ushort)(lo | (hi << 8));
            if (op is 0xBD or 0xBC)
                absAddr = (ushort)(absAddr + m.X);
            else if (op is 0xB9 or 0xBE)
                absAddr = (ushort)(absAddr + m.Y);
        }
    AppendOriginalBusDivergence(log, managed, native, opAddr, absAddr);
    AppendOriginalInterruptDivergence(native, log, cpu);
    AppendOriginalIndirectDivergence(op, opAddr, managed, native, n, m, log, vic);

        throw new Xunit.Sdk.XunitException(
            $"DIV first={i} matchedCycles={i - 1} budget={budget}\n{log}");
}

    /// <summary>Appends the original indirect-address bus evidence only for the existing LDA diagnostic branch.</summary>
    /// <remarks>2026-12-12: TR-CYCLE-001/ac-04. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="op">Original op value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="opAddr">Original opAddr value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="managed">Original managed value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="native">Original native value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="n">Original n value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="m">Original m value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="log">Original log value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="vic">Original vic value, reference or alias supplied at the unchanged execution point.</param>
    private static void AppendOriginalIndirectDivergence(byte op, ushort opAddr, ViceSharp.Abstractions.IMachine managed, ViceSharp.Abstractions.IViceNative native, ViceSharp.Abstractions.MachineState n, ViceSharp.Abstractions.MachineState m, StringBuilder log, Mos6561? vic)
{

        // LDA (zp),Y effective-address evidence when A mismatches.
        if (op == 0xB1)
        {
            var zp = managed.Bus.Peek((ushort)(opAddr + 1));
            var ptrLo = managed.Bus.Peek(zp);
            var ptrHi = managed.Bus.Peek((byte)(zp + 1));
            var eff = (ushort)((ptrLo | (ptrHi << 8)) + m.Y);
            var nPtrLo = native.PeekBus(zp);
            var nPtrHi = native.PeekBus((byte)(zp + 1));
            var nEff = (ushort)((nPtrLo | (nPtrHi << 8)) + n.Y);
            var mVBus = managed.Bus is BasicBus bb ? bb.VBusLastData : (byte)0;
            log.AppendLine(
                $"indy: zp=${zp:X2} mPtr=${ptrHi:X2}{ptrLo:X2} nPtr=${nPtrHi:X2}{nPtrLo:X2} " +
                $"mEff=${eff:X4}=${managed.Bus.Peek(eff):X2} nEff=${nEff:X4}=${native.PeekBus(nEff):X2} " +
                $"mVBus=${mVBus:X2} mRast={vic?.CurrentRasterLine} mCycLine={vic?.CycleInLine} " +
                $"mFetch={vic?.DebugVBusFetchState} mBuf={vic?.DebugVBusBufOffset} " +
                $"n$9000=${native.PeekBus(0x9000):X2} m$9000=${managed.Bus.Peek(0x9000):X2} " +
                $"n$9001=${native.PeekBus(0x9001):X2} m$9001=${managed.Bus.Peek(0x9001):X2} " +
                $"n$9002=${native.PeekBus(0x9002):X2} m$9002=${managed.Bus.Peek(0x9002):X2} " +
                $"n$9003=${native.PeekBus(0x9003):X2} n$9004=${native.PeekBus(0x9004):X2} " +
                $"m$9003=${managed.Bus.Peek(0x9003):X2} m$9004=${managed.Bus.Peek(0x9004):X2}");
        }
}

    /// <summary>Appends the original bus diagnostic expression without moving or reordering its reads or culture-sensitive formatting.</summary>
    /// <remarks>2026-12-12: TR-CYCLE-001/ac-04. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="log">Original log value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="managed">Original managed value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="native">Original native value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="opAddr">Original opAddr value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="absAddr">Original absAddr value, reference or alias supplied at the unchanged execution point.</param>
    private static void AppendOriginalBusDivergence(StringBuilder log, ViceSharp.Abstractions.IMachine managed, ViceSharp.Abstractions.IViceNative native, ushort opAddr, ushort absAddr)
{

        log.AppendLine(
            $"bus: m$C1=${managed.Bus.Peek(0xC1):X2} m$C2=${managed.Bus.Peek(0xC2):X2} " +
            $"n$C1=${native.PeekBus(0xC1):X2} n$C2=${native.PeekBus(0xC2):X2} " +
            $"m$C3=${managed.Bus.Peek(0xC3):X2} m$C4=${managed.Bus.Peek(0xC4):X2} " +
            $"n$C3=${native.PeekBus(0xC3):X2} n$C4=${native.PeekBus(0xC4):X2} " +
            $"m$0314=${managed.Bus.Peek(0x0314):X2} n$0314=${native.PeekBus(0x0314):X2}" +
            (absAddr != 0
                ? $" opAddr=${opAddr:X4} abs=${absAddr:X4} m[${absAddr:X4}]=${managed.Bus.Peek(absAddr):X2} n[${absAddr:X4}]=${native.PeekBus(absAddr):X2}"
                : string.Empty));
}

    /// <summary>Captures the same native interrupt pipeline and appends the original IRQ diagnostic text in order.</summary>
    /// <remarks>2026-12-12: TR-CYCLE-001/ac-04. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="native">Original native value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="log">Original log value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="cpu">Original cpu value, reference or alias supplied at the unchanged execution point.</param>
    private static void AppendOriginalInterruptDivergence(ViceSharp.Abstractions.IViceNative native, StringBuilder log, Mos6502 cpu)
{

        // VICE last_opcode_info / IRQ delay evidence (c=577679 early IRQ).
        var pipe = native.GetCpuPipelineState();
        const uint delaysInterruptMsk = 1u << 8;
        log.AppendLine(System.Globalization.CultureInfo.CurrentCulture,
            $"irqdiag: nLastOp=0x{pipe.LastOpcodeInfo:X} nDelays={((pipe.LastOpcodeInfo & delaysInterruptMsk) != 0)} " +
            $"nPend=0x{pipe.GlobalPendingInt:X} nIrqClk={pipe.IrqClk} nClk={pipe.Clk} " +
            $"mDelays={cpu.LastOpcodeDelaysInterrupt} mBound={cpu.IsInstructionBoundary} " +
            $"mIrqSeq={cpu.DebugInterruptSequenceRemaining}");
}

    /// <summary>Retains the original ordered video-divergence ring and exception payload on the unchanged non-null branch.</summary>
    /// <remarks>2026-12-12: TR-CYCLE-001/ac-04. Contiguous extraction retains the original expressions, inputs, assertions, side effects and evaluation order. This maintenance does not claim acceptance.</remarks>
    /// <param name="ringAt">Original ringAt value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="ringCount">Original ringCount value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="pre">Original pre value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="ring">Original ring value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="log">Original log value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="videoDetail">Original videoDetail value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="i">Original i value, reference or alias supplied at the unchanged execution point.</param>
    /// <param name="budget">Original budget value, reference or alias supplied at the unchanged execution point.</param>
    private static void ThrowOriginalVideoDivergence(int ringAt, int ringCount, int pre, string[] ring, StringBuilder log, string videoDetail, int i, int budget)
    {
        var startV = (ringAt - ringCount + pre) % pre;
        for (var k = 0; k < ringCount; k++)
            log.AppendLine(ring[(startV + k) % pre]);
        log.AppendLine($"VIDEO: {videoDetail}");
        throw new Xunit.Sdk.XunitException(
            $"VIDEO DIV first={i} matchedCycles={i - 1} budget={budget}\n{log}");
    }
}
