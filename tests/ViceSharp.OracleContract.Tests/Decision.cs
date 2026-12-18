using NSubstitute;
using Xunit.Sdk;
using static ViceSharp.OracleContract.Tests.ImmutableViceOraclePreflightTests;
using static ViceSharp.OracleContract.Tests.Vic20HalfCycleComparatorContractTests;

namespace ViceSharp.OracleContract.Tests;

/// <summary>Test-only response contract. Null is not an inferred observation.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed record Decision(bool Accepted, string? Error = null, long? HalfCycle = null);
