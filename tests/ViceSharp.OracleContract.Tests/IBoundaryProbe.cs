using NSubstitute;
using Xunit.Sdk;
using static ViceSharp.OracleContract.Tests.ImmutableViceOraclePreflightTests;
using static ViceSharp.OracleContract.Tests.Vic20HalfCycleComparatorContractTests;

namespace ViceSharp.OracleContract.Tests;

/// <summary>Shared mock/real-adapter seam for destination resolution and immutable-target decisions.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public interface IBoundaryProbe
{
    /// <summary>Resolve the requested destination and return the observed path and decision.</summary>
    BoundaryObservation Evaluate(BoundaryRequest input);
}
