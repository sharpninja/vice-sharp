using ViceSharp.Abstractions;
using ViceSharp.Tests.Shared;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, Phase E Step 1, FR-VICE-001 ac-04, TR-VICE-ORACLE-001
/// ac-03/ac-05 and TEST-VICE-001 ac-04. Compare the observation fields
/// emitted by pinned x64sc over a fully specified capture window.
/// </summary>
/// <remarks>2026-12-12: FR-VICE-001 (ac-03, ac-04); TEST-VICE-001 (ac-03, ac-04); TR-VICE-ORACLE-001 (ac-03, ac-04, ac-05). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
public sealed partial class LockstepValidator
{
    /// <summary>
    /// 2026-11-24, Phase E Step 1, TEST-VICE-001 ac-04. Compare managed
    /// observations with a line-oriented x64sc stderr capture. Diagnostic
    /// records outside the VICE_OBS stream consume no comparison slots.
    /// </summary>
    /// <exception cref="InvalidDataException">An observer record cannot be decoded.</exception>
    internal static C64ObserverDifference? CompareC64ObserverTrace(
        IEnumerable<C64ObserverRecord> managed, IEnumerable<string> nativeLogLines, int requiredLength)
    {
        ArgumentNullException.ThrowIfNull(nativeLogLines);
        return CompareC64ObserverRecords(managed, ReadC64ObserverTrace(nativeLogLines), requiredLength);
    }

    /// <summary>Runs the existing ReadC64ObserverTrace contract operation while retaining its inputs and assertions.</summary>
    /// <param name="nativeLogLines">The existing nativeLogLines input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: FR-VICE-001 (ac-03, ac-04); TEST-VICE-001 (ac-03, ac-04, ac-ordered-reset-bus-extras); TR-CYCLE-001 (ac-03, ac-04, ac-05); TR-VICE-ORACLE-001 (ac-03, ac-04, ac-05, ac-ordered-reset-bus-extras). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    private static IEnumerable<C64ObserverRecord> ReadC64ObserverTrace(IEnumerable<string> nativeLogLines)
    {
        long lineNumber = 0;
        long observation = 0;
        foreach (var line in nativeLogLines)
        {
            lineNumber++;
            if (!line.StartsWith("VICE_OBS,", StringComparison.Ordinal) && !string.Equals(line, "VICE_OBS", global::System.StringComparison.Ordinal))
                continue;

            var (record, error) = DecodeC64ObserverLine(line + "\n");
            if (record is null)
                throw new InvalidDataException($"Native observation {observation} at log line {lineNumber}: {error}.");

            observation++;
            yield return record.Value;
        }
    }

    /// <summary>
    /// 2026-11-24, Phase E Step 1, TEST-VICE-001 ac-04. Project actual
    /// x64sc wire fields into the comparison contract. Preserve the
    /// missing data byte on idle PHI2 records.
    /// </summary>
    /// <param name="line">The existing line input.</param>
    /// <returns>The original contract result, with values and ordering unchanged.</returns>
    /// <remarks>2026-12-12: TEST-VICE-001 (ac-04). Analyzer repair preserves assertions, case identity, original defaults, shared cells and ordered lifetime boundaries. No acceptance claim.</remarks>
    internal static (C64ObserverRecord? Record, string? Error) DecodeC64ObserverLine(string line)
    {
        var (row, error) = ObservationLineCodec.Decode(line, allowMissingIdlePhi2Data: true);
        if (row is null)
            return (null, error);

        var phase = string.Equals(row.Phase, "PHI1", global::System.StringComparison.Ordinal) ? ClockPhase.Phi1 : ClockPhase.Phi2;
        var access = row.Access switch
        {
            "idle" => C64ObserverAccess.Idle,
            "read" => C64ObserverAccess.Read,
            "write" => C64ObserverAccess.Write,
            "dummy" => C64ObserverAccess.Dummy,
            _ => throw new InvalidDataException("The shared decoder returned an invalid CPU bus access.")
        };
        return (new(row.HalfCycle, phase, row.Aec, row.Ba, access, row.Address, row.Data,
            row.InterruptMask, row.StolenCycle, row.Clock), null);
    }

    /// <summary>
    /// 2026-11-24, TEST-VICE-001 ac-04. Compare both streams in capture order.
    /// Report the first missing, extra, invalid or different observation.
    /// Only an idle PHI2 record may omit its data byte.
    /// 2026-11-24, TEST-VICE-001 ac-04. Require one absolute clock per
    /// PHI1/PHI2 pair and consecutive clocks between pairs.
    /// </summary>
    internal static C64ObserverDifference? CompareC64ObserverRecords(
        IEnumerable<C64ObserverRecord> managed, IEnumerable<C64ObserverRecord> native, int requiredLength)
    {
        ArgumentNullException.ThrowIfNull(managed);
        ArgumentNullException.ThrowIfNull(native);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(requiredLength);

        using var managedRows = managed.GetEnumerator();
        using var nativeRows = native.GetEnumerator();
        ulong firstClock = 0;
        for (var halfCycle = 0; halfCycle < requiredLength; halfCycle++)
        {
            var hasManaged = managedRows.MoveNext();
            var hasNative = nativeRows.MoveNext();
            if (!hasManaged || !hasNative)
            {
                return new(halfCycle, "Observation", hasManaged ? managedRows.Current : null,
                    hasNative ? nativeRows.Current : null);
            }

            if (halfCycle == 0)
                firstClock = nativeRows.Current.Clock;

            var expectedClock = unchecked(firstClock + (ulong)(halfCycle / 2));
            var difference = CompareC64ObserverRecord(halfCycle, managedRows.Current, nativeRows.Current, expectedClock);
            if (difference is not null)
                return difference;
        }

        var extraManaged = managedRows.MoveNext();
        var extraNative = nativeRows.MoveNext();
        return extraManaged || extraNative
            ? new(requiredLength, "Observation", extraManaged ? managedRows.Current : null,
                extraNative ? nativeRows.Current : null)
            : null;
    }

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04. Compare
    /// fields in VICE_OBS wire order and distinguish idle data from missing
    /// evidence on a real access.
    /// 2026-11-24, TEST-VICE-001 ac-04. Check the observed clocks against
    /// the expected gate for this half-cycle even if the streams agree.
    /// 2026-11-28, TEST-VICE-001 ac-ordered-reset-bus-extras. Compare additional
    /// reset transfers in their original order.
    /// </summary>
    private static C64ObserverDifference? CompareC64ObserverRecord(
        int halfCycle, C64ObserverRecord managed, C64ObserverRecord native, ulong expectedClock)
    {
        if (managed.HalfCycle != halfCycle || native.HalfCycle != halfCycle)
            return new(halfCycle, nameof(managed.HalfCycle), managed.HalfCycle, native.HalfCycle);

        var expectedPhase = halfCycle % 2 == 0 ? ClockPhase.Phi1 : ClockPhase.Phi2;
        if (managed.Phase != expectedPhase || native.Phase != expectedPhase)
            return new(halfCycle, nameof(managed.Phase), managed.Phase, native.Phase);
        if (managed.Aec != native.Aec)
            return new(halfCycle, nameof(managed.Aec), managed.Aec, native.Aec);
        if (managed.Ba != native.Ba)
            return new(halfCycle, nameof(managed.Ba), managed.Ba, native.Ba);
        if (managed.Access != native.Access)
            return new(halfCycle, nameof(managed.Access), managed.Access, native.Access);
        if (managed.Address != native.Address)
            return new(halfCycle, nameof(managed.Address), managed.Address, native.Address);

        var dataRequired = expectedPhase == ClockPhase.Phi1 || managed.Access != C64ObserverAccess.Idle;
        if (managed.Data != native.Data || (dataRequired && managed.Data is null))
            return new(halfCycle, nameof(managed.Data), managed.Data, native.Data);
        if ((managed.ResetTransfers is not null || native.ResetTransfers is not null) &&
            !(managed.ResetTransfers ?? []).SequenceEqual(native.ResetTransfers ?? []))
            return new(halfCycle, nameof(managed.ResetTransfers), managed.ResetTransfers, native.ResetTransfers);
        if (managed.InterruptMask != native.InterruptMask)
            return new(halfCycle, nameof(managed.InterruptMask), managed.InterruptMask, native.InterruptMask);
        if (managed.Stolen != native.Stolen)
            return new(halfCycle, nameof(managed.Stolen), managed.Stolen, native.Stolen);
        if (managed.Clock != native.Clock || native.Clock != expectedClock)
            return new(halfCycle, nameof(managed.Clock), managed.Clock, native.Clock);

        return null;
    }
}
