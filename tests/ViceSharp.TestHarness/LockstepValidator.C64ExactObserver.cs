using System.Globalization;
using ViceSharp.Abstractions;

namespace ViceSharp.TestHarness;

/// <summary>Retains the existing LockstepValidator contract declaration and behavior.</summary>
/// <remarks>2026-12-12: TEST-VICE-001 (ac-04, ac-ordered-reset-bus-extras); TR-CYCLE-001 (ac-04); TR-VICE-ORACLE-001 (ac-04, ac-ordered-reset-bus-extras). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed partial class LockstepValidator
{
    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04.
    /// Compare an explicitly anchored native window using raw CPU bus direction.
    /// Reset extras remain in the raw trace and cannot replace a gated transfer.
    /// For a restored window, use the matching native resume record as the anchor.
    /// 2026-11-28, TR-VICE-ORACLE-001 ac-ordered-reset-bus-extras.
    /// An explicit reset window compares the additional physical reads in order.
    /// 2026-11-28, TR-CYCLE-001 ac-04. Packed reset has one extra vector read;
    /// the forced mapped path also reads the first opcode through the bus.
    /// </summary>
    /// <exception cref="InvalidDataException">A required native observation is missing or inconsistent.</exception>
    internal static C64ObserverDifference? CompareC64ExactObserverTrace(
        IEnumerable<C64ObserverRecord> managed, IEnumerable<string> nativeLogLines,
        int requiredLength, ulong firstGate, bool waitForResume = false, int expectedResetExtras = 0) =>
        CompareC64ObserverRecords(managed,
            ReadC64ExactObserverTrace(nativeLogLines, requiredLength, firstGate, waitForResume, expectedResetExtras),
            requiredLength);

    /// <summary>
    /// 2026-11-24, TEST-VICE-001 ac-04. Validate each complete gate before yielding
    /// the two observations. Use the exact raw kind for the CPU transfer.
    /// 2026-11-28, TEST-VICE-001 ac-ordered-reset-bus-extras.
    /// Carry the marked transfers into the reset observation and reject extras elsewhere.
    /// </summary>
    /// <param name="lines">The raw native capture lines.</param>
    /// <param name="requiredLength">The required positive even number of half-cycle observations.</param>
    /// <param name="firstGate">The first nonzero clock in the requested window.</param>
    /// <param name="waitForResume">Whether to require the matching resume boundary before accepting the window.</param>
    /// <param name="expectedResetExtras">The exact number of additional raw reads permitted at the initial reset gate.</param>
    /// <returns>The deferred ordered PHI1 and PHI2 observations from complete validated gates.</returns>
    /// <remarks>2026-12-12: TEST-VICE-001 (ac-04, ac-ordered-reset-bus-extras). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    /// <remarks>2026-12-12, TEST-VICE-001 ac-ordered-reset-bus-extras: Preserve the iterator gate state, validation and two ordered yields, including deferred updates, disposal and partial-consumption behavior. Exact member-only size annotation; no assertion, input, lifetime or acceptance change.</remarks>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0051:Method is too long", Justification = "TEST-VICE-001 ac-ordered-reset-bus-extras: Preserve the iterator gate state, validation and two ordered yields, including deferred updates, disposal and partial-consumption behavior.")]
    internal static IEnumerable<C64ObserverRecord> ReadC64ExactObserverTrace(
        IEnumerable<string> lines, int requiredLength, ulong firstGate, bool waitForResume, int expectedResetExtras)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requiredLength);
        ArgumentOutOfRangeException.ThrowIfZero(firstGate);
        if (requiredLength % 2 != 0)
            throw new ArgumentOutOfRangeException(nameof(requiredLength), "Exact native windows require complete PHI1/PHI2 pairs.");
        ArgumentOutOfRangeException.ThrowIfNegative(expectedResetExtras);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(expectedResetExtras, 2);
        if (waitForResume && expectedResetExtras != 0)
            throw new ArgumentException("A resumed window cannot use an initial reset gate.", nameof(expectedResetExtras));

        var clock = firstGate;
        var resume = waitForResume ? $"VICE_SNAP,resume,{firstGate - 1}," : null;
        var inCycle = false;
        int index = 0;
        long? firstIndex = null;
        C64ObserverRawAccess? primaryAccess = null;
        C64ObserverRawAccess? extraAccess = null;
        List<C64ObserverRawAccess>? resetTransfers = null;
        C64ObserverRecord? phi1 = null;
        C64ObserverRecord? phi2 = null;
        foreach (var line in lines)
        {
            if (resume is not null)
            {
                if (line.StartsWith(resume, StringComparison.Ordinal))
                    resume = null;
                continue;
            }

            if (line.StartsWith("VICE_BUS,access,", StringComparison.Ordinal))
            {
                if (inCycle) throw InvalidNativeGate(clock, "raw access inside gate");
                var access = DecodeC64RawAccess(line, clock, isExtra: false);
                if (primaryAccess is null)
                    primaryAccess = access;
                else if (extraAccess is null)
                    extraAccess = access;
                else
                    throw InvalidNativeGate(clock, "unmarked extra raw access");
            }
            else if (line.StartsWith("VICE_BUS,extra,", StringComparison.Ordinal))
            {
                if (inCycle || extraAccess is not { } additional || DecodeC64RawAccess(line, clock, isExtra: true) != additional)
                    throw InvalidNativeGate(clock, "extra marker differs from its raw access");
                if (expectedResetExtras == 0 || clock != firstGate)
                    throw InvalidNativeGate(clock, "unexpected additional raw access");
                if (additional.Kind != C64ObserverAccess.Read)
                    throw InvalidNativeGate(clock, "expected additional reset read");
                (resetTransfers ??= new(expectedResetExtras)).Add(additional);
                extraAccess = null;
            }
            else if (line.StartsWith("VICE_BUS,cycle,", StringComparison.Ordinal))
            {
                if (inCycle || !string.Equals(line, $"VICE_BUS,cycle,{clock}", global::System.StringComparison.Ordinal))
                    throw InvalidNativeGate(clock, "expected ordered native cycle");
                if (extraAccess is not null)
                    throw InvalidNativeGate(clock, "unmarked extra raw access");
                inCycle = true;
            }
            else if (line.StartsWith("VICE_OBS,", StringComparison.Ordinal) || string.Equals(line, "VICE_OBS", global::System.StringComparison.Ordinal))
            {
                var (observation, error) = DecodeC64ObserverLine(line + "\n");
                if (observation is not { } row)
                    throw InvalidNativeGate(clock, $"invalid native observation ({error})");
                var isPhi1 = phi1 is null;
                var relativeIndex = index + (isPhi1 ? 0 : 1);
                firstIndex ??= row.HalfCycle;
                if (!inCycle || phi2 is not null || row.Clock != clock || row.HalfCycle - firstIndex != relativeIndex ||
                    row.Phase != (isPhi1 ? ClockPhase.Phi1 : ClockPhase.Phi2))
                    throw InvalidNativeGate(clock, "expected consecutive PHI1 and PHI2 observations");

                if (isPhi1)
                    phi1 = row with { HalfCycle = relativeIndex };
                else
                    phi2 = ProjectC64ExactPhi2(row with { HalfCycle = relativeIndex }, primaryAccess);
            }
            else if (line.StartsWith("VICE_GATE,", StringComparison.Ordinal))
            {
                if (phi1 is not { } first || phi2 is not { } second || !string.Equals(line, $"VICE_GATE,{clock}", global::System.StringComparison.Ordinal))
                    throw InvalidNativeGate(clock, "expected closing gate");
                if (clock == firstGate && (resetTransfers?.Count ?? 0) != expectedResetExtras)
                    throw InvalidNativeGate(clock, $"expected {expectedResetExtras} additional reset reads");
                yield return first;
                yield return second with { ResetTransfers = resetTransfers };
                index += 2;
                if (index == requiredLength)
                    yield break;
                clock++;
                (phi1, phi2, primaryAccess, inCycle) = (null, null, null, false);
                resetTransfers = null;
            }
            else if (line.StartsWith("VICE_BUS,missing,", StringComparison.Ordinal) ||
                line.StartsWith("VICE_BUS_STOP,", StringComparison.Ordinal) ||
                line.StartsWith("VICE_SNAP,resume,", StringComparison.Ordinal))
            {
                throw InvalidNativeGate(clock, "unexpected native bus status or resume boundary");
            }
        }

        throw InvalidNativeGate(clock, resume is null ? "capture ended before closing gate" : "matching resume boundary missing");
    }

    private static C64ObserverRawAccess DecodeC64RawAccess(string line, ulong gate, bool isExtra)
    {
        var fields = line.Split(',');
        if (fields.Length != (isExtra ? 5 : 6) ||
            !ushort.TryParse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture, out var address) ||
            !byte.TryParse(fields[4], NumberStyles.None, CultureInfo.InvariantCulture, out var data))
            throw InvalidNativeGate(gate, "invalid raw access");
        if (!isExtra && (!ulong.TryParse(fields[5], NumberStyles.None, CultureInfo.InvariantCulture, out var rawClock) ||
            rawClock != gate - 1))
            throw InvalidNativeGate(gate, "wrong raw access clock");

        return new(fields[2] switch
        {
            "read" => C64ObserverAccess.Read,
            "write" => C64ObserverAccess.Write,
            "dummy-read" => C64ObserverAccess.DummyRead,
            "dummy-write" => C64ObserverAccess.DummyWrite,
            _ => throw InvalidNativeGate(gate, "unknown raw access kind")
        }, address, data);
    }

    private static C64ObserverRecord ProjectC64ExactPhi2(C64ObserverRecord observation, C64ObserverRawAccess? access)
    {
        if (access is not { } raw)
        {
            if (observation.Access != C64ObserverAccess.Idle)
                throw InvalidNativeGate(observation.Clock, "missing raw PHI2 access");
            return observation;
        }

        var projectedKind = raw.Kind is C64ObserverAccess.DummyRead or C64ObserverAccess.DummyWrite
            ? C64ObserverAccess.Dummy : raw.Kind;
        if (observation.Access != projectedKind || observation.Address != raw.Address || observation.Data != raw.Data)
            throw InvalidNativeGate(observation.Clock, "raw access differs from PHI2");
        return observation with { Access = raw.Kind };
    }

    private static InvalidDataException InvalidNativeGate(ulong gate, string message) =>
        new($"Native gate {gate}: {message}.");
}
