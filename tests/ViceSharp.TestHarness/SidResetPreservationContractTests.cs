using System.Buffers.Binary;
using System.Runtime.InteropServices;
using ViceSharp.Chips.Audio;
using ViceSharp.Core;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// Checks one fixed reSID reset history through independent scripted observations
/// and the same assertion contract bound to an in-memory SID.
/// </summary>
/// <remarks>
/// 2026-12-13: FR-SID-006/ac-reset-preserves-envelope-history, TEST-SID-001/ac-1,
/// TR-SID-ORACLE-001/envelope-pipeline and test-internal-access. Pinned VICE
/// cc67418cba58e71d8e70fd353e9de47199ad2075: vice/src/resid/envelope.cc:159-215,
/// envelope.h:114-193, voice.cc:121-124 and wave.cc:301-332. Construction seeds AA;
/// reset preserves the counter and first-phase ENV3 latch. The literal checkpoints
/// are source-derived, without using the production ReSidEnvelope as an oracle.
/// Seven deliberately wrong scripts check assertion discrimination. This fixture
/// adds coverage only; it does not claim a mock gate, real gate or acceptance.
/// 2026-12-13, FR-SID-006/ac-reset-preserves-envelope-history and TEST-SID-001/ac-1: explicitly mark the three managed observation records with Auto layout. They have no unmanaged ABI; preserve their fields, value equality, fixtures and every assertion while satisfying the required analyzer.
/// </remarks>
[Trait("Category", "Unit")]
public sealed class SidResetPreservationContractTests
{
    /// <summary>
    /// FR-SID-006/ac-reset-preserves-envelope-history, TEST-SID-001/ac-1.
    /// Use case: independently script the pinned SID construction and reset history.
    /// Acceptance: the shared assertions accept every literal checkpoint and the exact ordered command transcript.
    /// </summary>
    /// <remarks>2026-12-13: document the existing mock entry point under the current requirement and zero-violation test documentation convention.</remarks>
    [Fact]
    [Trait("Binding", "Mock")]
    public void Mock_CorrectResetObservations_MatchPinnedHistory()
    {
        AssertResetHistory(new ScriptedResetScenario(0));
    }

    /// <summary>
    /// FR-SID-006/ac-reset-preserves-envelope-history, TEST-SID-001/ac-1.
    /// Use case: alter one source-derived reset observation or interaction at a time.
    /// Acceptance: the same assertions reject each of the seven stale-reference, counter, latch, clock and waveform controls.
    /// </summary>
    /// <remarks>2026-12-13: preserve the seven deliberate wrong scripts and their expected assertion rejections; no case or predicate changes.</remarks>
    /// <param name="defect">One-based stale-copy, reseed, zero, latch, counter, clock or waveform fault.</param>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [Trait("Binding", "Mock")]
    public void Mock_WrongResetObservations_AreRejected(int defect)
    {
        var scenario = new ScriptedResetScenario(defect);
        Assert.ThrowsAny<XunitException>(() => AssertResetHistory(scenario));
    }

    /// <summary>
    /// FR-SID-006/ac-reset-preserves-envelope-history, TR-SID-ORACLE-001/envelope-pipeline and TEST-SID-001/ac-1.
    /// Use case: replay the independently defined reset stimulus against the managed SID with controlled in-memory dependencies.
    /// Acceptance: the real provider satisfies exactly the same checkpoints and ordered interaction assertions as the correct script.
    /// </summary>
    /// <remarks>2026-12-13: document real binding without changing its stimulus, provider, expected values or acceptance status.</remarks>
    [Fact]
    [Trait("Binding", "Real")]
    public void Real_ResetPreservesPinnedEnvelopeHistory()
    {
        AssertResetHistory(new ManagedResetScenario());
    }

    /// <summary>Runs the unchanged primitive history against either observation provider.</summary>
    /// <param name="scenario">Scripted observations or a real managed SID with the same command seam.</param>
    private static void AssertResetHistory(IResetScenario scenario)
    {
        Observation[] expected = PinnedObservations();
        WriteAllControls(scenario, 0x08);
        scenario.Clock(1);
        WriteAllControls(scenario, 0x00);
        Assert.Equal(expected[0], scenario.Observe(includeWave: false));
        WriteGatedSawtooth(scenario);
        scenario.Clock(1000);
        Assert.Equal(expected[1], scenario.Observe(includeWave: true));
        WriteAllControls(scenario, 0x08);
        scenario.Clock(1);
        Assert.Equal(expected[2], scenario.Observe(includeWave: false));
        scenario.Reset();
        Assert.Equal(expected[3], scenario.Observe(includeWave: true));
        scenario.Clock(1);
        Assert.Equal(expected[4], scenario.Observe(includeWave: false));
        scenario.Clock(11);
        Assert.Equal(expected[5], scenario.Observe(includeWave: false));
        scenario.Clock(1);
        Assert.Equal(expected[6], scenario.Observe(includeWave: false));
        Assert.Equal(PinnedOperations(), scenario.Operations);
    }

    /// <summary>Writes all three voice controls in the original ascending voice order.</summary>
    /// <param name="scenario">Provider receiving the register writes.</param>
    /// <param name="value">Test-bit control byte, with gate clear.</param>
    private static void WriteAllControls(IResetScenario scenario, byte value)
    {
        scenario.Write(0xD404, value);
        scenario.Write(0xD40B, value);
        scenario.Write(0xD412, value);
    }

    /// <summary>Programs voice three at frequency 2000 with zero ADSR and sawtooth plus gate.</summary>
    /// <param name="scenario">Provider receiving frequency, ADSR and final gate writes in order.</param>
    private static void WriteGatedSawtooth(IResetScenario scenario)
    {
        scenario.Write(0xD40E, 0x00);
        scenario.Write(0xD40F, 0x20);
        scenario.Write(0xD413, 0x00);
        scenario.Write(0xD414, 0x00);
        scenario.Write(0xD412, 0x21);
    }

    /// <summary>Returns immutable literal snapshots derived from the pinned single-cycle source.</summary>
    /// <returns>Idle, ramp, parking, immediate reset, and post-reset clocks one, twelve and thirteen.</returns>
    /// <remarks>
    /// With the idle clock numbered one, attack first increments at12 and every9 clocks;
    /// increment85 reaches FF at768. Decay at777 through993 makes E6 at1001.
    /// Clock1002 samples E6 before decrementing to E5. Reset retains both values.
    /// After reset, clock12 samples E5 before decrementing to E4; clock13 samples E4.
    /// Wave state is asserted only at the original ramp and reset boundaries.
    /// </remarks>
    private static Observation[] PinnedObservations() =>
    [
        new(0xAA, 0xAA, null),
        new(0xE6, 0xE6, new WaveState(0x7D, 0x20, 0x21, 0x7D0000)),
        new(0xE6, 0xE5, null),
        new(0xE6, 0xE5, new WaveState(0x00, 0x00, 0x00, 0x000000)),
        new(0xE5, 0xE5, null),
        new(0xE5, 0xE4, null),
        new(0xE4, 0xE4, null),
    ];

    /// <summary>Returns the independent literal command transcript, including all checkpoint requests.</summary>
    /// <returns>Twenty-eight operations with1002 clocks before reset and13 clocks afterward.</returns>
    private static Operation[] PinnedOperations() =>
    [
        new(Command.Write, 0xD404, 0x08),
        new(Command.Write, 0xD40B, 0x08),
        new(Command.Write, 0xD412, 0x08),
        new(Command.Clock, 1),
        new(Command.Write, 0xD404, 0x00),
        new(Command.Write, 0xD40B, 0x00),
        new(Command.Write, 0xD412, 0x00),
        new(Command.Observe, 0),
        new(Command.Write, 0xD40E, 0x00),
        new(Command.Write, 0xD40F, 0x20),
        new(Command.Write, 0xD413, 0x00),
        new(Command.Write, 0xD414, 0x00),
        new(Command.Write, 0xD412, 0x21),
        new(Command.Clock, 1000),
        new(Command.Observe, 1),
        new(Command.Write, 0xD404, 0x08),
        new(Command.Write, 0xD40B, 0x08),
        new(Command.Write, 0xD412, 0x08),
        new(Command.Clock, 1),
        new(Command.Observe, 0),
        new(Command.Reset),
        new(Command.Observe, 1),
        new(Command.Clock, 1),
        new(Command.Observe, 0),
        new(Command.Clock, 11),
        new(Command.Observe, 0),
        new(Command.Clock, 1),
        new(Command.Observe, 0),
    ];

    /// <summary>Creates correct or deliberately wrong primitive observations without executing a SID.</summary>
    /// <param name="defect">Zero for correct data or one through seven for a single named control.</param>
    /// <returns>A private array of immutable snapshots; expected data remains unchanged.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The control identity is outside zero through seven.</exception>
    private static Observation[] ScriptedObservations(int defect)
    {
        Observation[] values = PinnedObservations();
        switch (defect)
        {
            case 0:
            case 6: // Clock omission is supplied by the scripted command transcript.
                break;
            case 1: // A copied envelope reference never receives the gated ramp.
                values[1] = values[1] with { Env3 = 0xAA, Counter = 0xAA };
                break;
            case 2: // Reset incorrectly reapplies power-up.
                values[3] = values[3] with { Env3 = 0xAA, Counter = 0xAA };
                break;
            case 3: // Reset incorrectly clears preserved envelope history.
                values[3] = values[3] with { Env3 = 0x00, Counter = 0x00 };
                break;
            case 4: // Reset overwrites the first-phase latch with the current counter.
                values[3] = values[3] with { Env3 = 0xE5 };
                break;
            case 5: // Latch appears right while the parked counter is wrong.
                values[3] = values[3] with { Counter = 0xE6 };
                break;
            case 7: // Reset leaves a nonzero waveform readback.
                values[3] = values[3] with { Wave = new WaveState(0x01, 0x00, 0x00, 0x000000) };
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(defect), defect, "Unknown reset control.");
        }
        return values;
    }

    /// <summary>Primitive commands crossing the test-local provider boundary.</summary>
    private enum Command
    {
        Write,
        Clock,
        Reset,
        Observe,
    }

    /// <summary>An immutable provider command with explicit ordered arguments.</summary>
    /// <param name="Kind">Write, clock batch, reset or checkpoint observation.</param>
    /// <param name="Argument">Register address, clock count or wave-observation flag.</param>
    /// <param name="Value">Register byte for a write; otherwise zero.</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly record struct Operation(Command Kind, int Argument = 0, int Value = 0);

    /// <summary>Waveform values asserted at the ramp and reset checkpoints.</summary>
    /// <param name="Osc3">Voice-three waveform readback byte.</param>
    /// <param name="FrequencyHigh">Side-effect-free high frequency register inspection.</param>
    /// <param name="Control">Side-effect-free control register inspection.</param>
    /// <param name="Accumulator">Architectural24-bit phase accumulator from state capture.</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly record struct WaveState(byte Osc3, byte FrequencyHigh, byte Control, uint Accumulator);

    /// <summary>Separates the first-phase ENV3 latch from the current envelope counter.</summary>
    /// <param name="Env3">Value readable at D41C after the preceding clock or reset.</param>
    /// <param name="Counter">Current counter, which can differ from the first-phase latch.</param>
    /// <param name="Wave">Waveform inspection at designated checkpoints; otherwise absent.</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly record struct Observation(byte Env3, byte Counter, WaveState? Wave);

    /// <summary>Common command and observation seam for the same scripted and managed assertions.</summary>
    private interface IResetScenario
    {
        /// <summary>Gets every provider command in its original execution order.</summary>
        IReadOnlyList<Operation> Operations { get; }

        /// <summary>Writes one register without advancing a clock.</summary>
        /// <param name="address">SID register address.</param>
        /// <param name="value">Register byte.</param>
        void Write(ushort address, byte value);

        /// <summary>Advances the requested number of single-cycle clocks.</summary>
        /// <param name="count">Exact number of clocks.</param>
        void Clock(int count);

        /// <summary>Resets machinery without advancing a clock or repeating construction.</summary>
        void Reset();

        /// <summary>Observes the envelope and optionally waveform state without ticking.</summary>
        /// <param name="includeWave">Whether to inspect the designated waveform checkpoint.</param>
        /// <returns>One immutable snapshot supplied by this provider.</returns>
        Observation Observe(bool includeWave);
    }

    /// <summary>Supplies literal observations and a deliberate command fault, without a SID algorithm.</summary>
    private sealed class ScriptedResetScenario : IResetScenario
    {
        /// <summary>Retains the ordered provider commands.</summary>
        private readonly List<Operation> _operations = [];
        /// <summary>Holds independent per-instance literal snapshots.</summary>
        private readonly Observation[] _observations;
        /// <summary>Identifies the optional missing-clock transcript control.</summary>
        private readonly int _defect;
        /// <summary>Indexes the next scripted observation.</summary>
        private int _observationIndex;

        /// <summary>Creates an isolated correct or deliberately wrong script.</summary>
        /// <param name="defect">Zero for correct data or the one-based wrong control identity.</param>
        public ScriptedResetScenario(int defect)
        {
            _observations = ScriptedObservations(defect);
            _defect = defect;
        }

        /// <inheritdoc />
        public IReadOnlyList<Operation> Operations => _operations;

        /// <inheritdoc />
        public void Write(ushort address, byte value) => _operations.Add(new(Command.Write, address, value));

        /// <inheritdoc />
        public void Clock(int count) => _operations.Add(new(Command.Clock, _defect == 6 && count == 11 ? 10 : count));

        /// <inheritdoc />
        public void Reset() => _operations.Add(new(Command.Reset));

        /// <inheritdoc />
        public Observation Observe(bool includeWave)
        {
            _operations.Add(new(Command.Observe, includeWave ? 1 : 0));
            return _observations[_observationIndex++];
        }
    }

    /// <summary>Adapts the real in-memory SID using only register operations and managed state capture.</summary>
    private sealed class ManagedResetScenario : IResetScenario
    {
        /// <summary>Retains the same ordered commands as the scripted provider.</summary>
        private readonly List<Operation> _operations = [];
        /// <summary>Owns the managed SID with no audio backend or native dependency.</summary>
        private readonly Sid6581 _sid = new(new BasicBus()) { BaseAddress = 0xD400 };

        /// <inheritdoc />
        public IReadOnlyList<Operation> Operations => _operations;

        /// <inheritdoc />
        public void Write(ushort address, byte value)
        {
            _operations.Add(new(Command.Write, address, value));
            _sid.Write(address, value);
        }

        /// <inheritdoc />
        public void Clock(int count)
        {
            _operations.Add(new(Command.Clock, count));
            for (int cycle = 0; cycle < count; cycle++)
            {
                _sid.Tick();
            }
        }

        /// <inheritdoc />
        public void Reset()
        {
            _operations.Add(new(Command.Reset));
            _sid.Reset();
        }

        /// <inheritdoc />
        public Observation Observe(bool includeWave)
        {
            _operations.Add(new(Command.Observe, includeWave ? 1 : 0));
            byte env3 = _sid.Read(0xD41C);
            Span<byte> state = stackalloc byte[_sid.StateSize];
            _sid.CaptureState(state);
            WaveState? wave = includeWave
                ? new WaveState(_sid.Read(0xD41B), _sid.Peek(0xD40F), _sid.Peek(0xD412),
                    BinaryPrimitives.ReadUInt32LittleEndian(state.Slice(44, 4)) & 0xFFFFFFu)
                : null;
            return new(env3, state[48], wave);
        }
    }
}
