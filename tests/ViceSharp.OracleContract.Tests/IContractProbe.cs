using NSubstitute;
using Xunit.Sdk;
using static ViceSharp.OracleContract.Tests.ImmutableViceOraclePreflightTests;
using static ViceSharp.OracleContract.Tests.Vic20HalfCycleComparatorContractTests;

namespace ViceSharp.OracleContract.Tests;

/// <summary>Substitution seam for future real adapters; no production implementation exists here.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public interface IContractProbe<in T>
{
    /// <summary>Returns the adapter's reported acceptance or exact failure.</summary>
    Decision Evaluate(T input);
}
