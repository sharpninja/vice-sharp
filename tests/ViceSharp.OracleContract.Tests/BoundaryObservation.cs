using NSubstitute;
using Xunit.Sdk;
using static ViceSharp.OracleContract.Tests.ImmutableViceOraclePreflightTests;
using static ViceSharp.OracleContract.Tests.Vic20HalfCycleComparatorContractTests;

namespace ViceSharp.OracleContract.Tests;

/// <summary>The resolved destination is observed output, never trusted caller input.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed record BoundaryObservation(string ResolvedPath, Decision Decision);
