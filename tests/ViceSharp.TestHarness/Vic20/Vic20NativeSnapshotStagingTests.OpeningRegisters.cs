using System.Globalization;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Chips.Cpu;
using ViceSharp.Chips.IEC;
using ViceSharp.Core;
using Xunit;

namespace ViceSharp.TestHarness.Vic20;

public sealed partial class Vic20NativeSnapshotStagingTests
{
    /// <summary>
    /// 2026-12-22, TEST-VICE-001 ac-04. Authenticate the full opening CPU track
    /// extracted from the paired native preparation and transfer captures.
    /// </summary>
    private static StreamReader OpenVerifiedOpeningTrace(string model, bool boot)
    {
        var setting = boot ? "VICESHARP_VIC20_BOOT_OPENING_DIRECTORY" : "VICESHARP_VIC20_RESTORE_OPENING_DIRECTORY";
        var root = Environment.GetEnvironmentVariable(setting);
        Assert.False(string.IsNullOrEmpty(root), $"Set {setting} for the source-aligned opening trace.");
        var sha256 = (model, boot) switch
        {
            ("vic20", true) => "F6B372BA1AA5F69EDFEF70257B22D8E8A6FF04A4F0D655590D7432D1ED9BD60D",
            ("vic20ntsc", true) => "4E5CDE66DF4DFF92FB52D967EBDCE4E30D31E110A4D1721F245DB279FC7F80C4",
            ("vic20" or "vic20ntsc", false) => "0193B9434DB92EF0A99EBEF87B87EAD6D30CE57AB7C4034F58286875C4092760",
            _ => throw new ArgumentOutOfRangeException(nameof(model), model, "No pinned opening trace for this model.")
        };
        return OpenHashedTrace(Path.Combine(root, $"{model}.opening.csv"), sha256);
    }

    /// <summary>
    /// 2026-12-19, TEST-VICE-001 ac-04 and ac-ordered-reset-bus-extras.
    /// Observe the CPU at the opening PHI1 dispatch after board reset work
    /// and before the CPU prepares the next clocked transfer.
    /// 2026-12-22, TEST-VICE-001 ac-04. Compare source-aligned opcode age and IRQ/NMI idle state.
    /// </summary>
    private sealed class OpeningCpuProbe(IMachine rig, Mos6502 cpu) : IClockedDevice
    {
        public DeviceId Id => new(0xFF08);
        public string Name => nameof(OpeningCpuProbe);
        public ClockPhase Phase => ClockPhase.Phi1;
        public uint ClockDivisor => 1;
        private long _count;
        private long _clock;
        private readonly SystemClock _clockSource = Assert.IsType<SystemClock>(rig.Clock);
        private readonly IInterruptLine _irq = Assert.IsType<Via6522>(rig.Devices.GetByRole(DeviceRole.Via2)).ConnectedLines.Single();
        private readonly IInterruptLine _nmi = Assert.IsType<Via6522>(rig.Devices.GetByRole(DeviceRole.Via1)).ConnectedLines.Single();
        private readonly OpcodePhase _nativePhase = new();
        private readonly OpcodePhase _managedPhase = new();
        private long _instructionOpenings;
        private RegisterValues _registers;
        private byte _opcode;
        private uint _irqStage;
        private uint _nmiStage;
        private int _interruptSequenceRemaining;
        private readonly List<OpeningDifference> _differences = [];

        public void Tick()
        {
            _count++;
            _clock = _clockSource.TotalCycles;
            _registers = new(cpu.PC, cpu.A, cpu.X, cpu.Y, cpu.S, cpu.P);
            _opcode = cpu.DebugOpcode;
            var timing = _clockSource.CaptureInterruptTiming();
            _irqStage = _irq.IsAsserted || timing.RestoredVicIrq.HasValue ? 1u : 0u;
            _nmiStage = _nmi.IsAsserted || timing.NmiPending || timing.VicNmiAssertionClock.HasValue ? 1u : 0u;
            _interruptSequenceRemaining = cpu.DebugInterruptSequenceRemaining;
        }

        // The test's physical observations continue across board reset epochs.
        public void Reset() { }

        /// <summary>Require a source-aligned observation at this exact half-cycle and identify any difference.</summary>
        public void Compare(TextReader reader, long gate, long expectedClock, bool managedFetch, bool resetOpening = false)
        {
            Assert.Equal((gate, expectedClock), (_count, _clock));
            var raw = reader.ReadLine();
            Assert.NotNull(raw);
            var fields = raw.Split(',');
            Assert.Equal(14, fields.Length);
            Assert.Equal("XVIC_OPEN", fields[0]);
            Assert.Equal(gate, long.Parse(fields[1], CultureInfo.InvariantCulture));
            Assert.Equal(expectedClock, long.Parse(fields[2], CultureInfo.InvariantCulture));
            Assert.True(resetOpening ? string.Equals(fields[9], "post-vector", StringComparison.Ordinal) : fields[9] is "pre-transfer" or "pre-preparation",
                $"Unexpected opening sample origin {fields[9]} at gate {gate}.");
            var native = new RegisterValues(ParseField(fields[3]), ParseField(fields[4]), ParseField(fields[5]),
                ParseField(fields[6]), ParseField(fields[7]), ParseField(fields[8]));
            // At the mapped FETCH_OPCODE entry (offset 4308 in the captured xvic),
            // the automatic opcode packet has not been assigned. The following
            // PHI2 has a separate comparison of the actual opcode transfer.
            bool nativeFetch = ParseField(fields[13]) == 4308;
            if (nativeFetch)
                _instructionOpenings++;
            var half = 2 * (gate - 1);
            var expected = ToCpuState(half, native,
                nativeFetch ? (byte)0 : (byte)(uint.Parse(fields[12], CultureInfo.InvariantCulture) & 0xFF),
                _nativePhase.Advance(nativeFetch));
            // This boot/READY trace verifies IRQ/NMI idle. Active entry is
            // exercised separately against native timer-interrupt checkpoints.
            int mask = ParseField(fields[10]);
            Assert.True((mask & 0x43) == 0, $"Native IRQ/NMI is active at opening half-cycle {half}: mask {mask}.");
            Assert.True(_interruptSequenceRemaining == 0,
                $"Managed interrupt entry is active at opening half-cycle {half}: {_interruptSequenceRemaining} cycles remain.");
            var observed = ToCpuState(half, _registers, managedFetch ? (byte)0 : _opcode, _managedPhase.Advance(managedFetch));
            observed.IrqStage = _irqStage;
            observed.NmiStage = _nmiStage;
            if (LockstepValidator.CompareHalfCycleStates(observed, expected) is { } mismatch)
                _differences.Add(new(mismatch, expectedClock, fields[9]));
        }

        /// <summary>2026-12-22, TEST-VICE-001 ac-04. Project the actual register state and already completed interrupt entry transfers.</summary>
        public HalfCycleState ReadInterruptOpening(long half, long expectedClock, bool nmi)
        {
            Assert.Equal(expectedClock, _clock);
            Assert.Equal(half / 2 + 1, _count);
            var state = ToCpuState(half, _registers, 0, 0);
            uint completed = _interruptSequenceRemaining > 0 ? (uint)(7 - _interruptSequenceRemaining) : 0;
            state.IrqStage = nmi ? 0 : completed;
            state.NmiStage = nmi ? completed : 0;
            return state;
        }

        /// <summary>Retain opening coverage counts and differences before asserting equivalence.</summary>
        public void AssertEquivalent(string model, bool boot)
        {
            var output = Environment.GetEnvironmentVariable("VICESHARP_VIC20_CHECKPOINT_CPU_OUTPUT");
            Assert.False(string.IsNullOrEmpty(output));
            string path = Path.Combine(output, $"{model}-{(boot ? "boot" : "restored")}-opening-state.json");
            File.WriteAllText(path, JsonSerializer.Serialize(new
            {
                compared = _count,
                instructionOpenings = _instructionOpenings,
                activeOpcodeSamples = _count - _instructionOpenings,
                differences = _differences
            }));
            if (_differences.Count == 0)
                return;
            var first = _differences[0];
            Assert.Fail(string.Create(CultureInfo.InvariantCulture,
                $"{model}: {_differences.Count}/{_count} opening CPU state differences. First difference at clock {first.Clock}: {first.Mismatch.Message} Evidence: {path}"));
        }
    }

    /// <summary>2026-12-19, TEST-VICE-001 ac-04. Retain the source cut and the first differing field for each divergent opening.</summary>
    private sealed record OpeningDifference(HalfCycleMismatch Mismatch, long Clock, string Source);
}
