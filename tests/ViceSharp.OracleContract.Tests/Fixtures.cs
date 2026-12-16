using NSubstitute;
using Xunit.Sdk;
using static ViceSharp.OracleContract.Tests.ImmutableViceOraclePreflightTests;
using static ViceSharp.OracleContract.Tests.Vic20HalfCycleComparatorContractTests;

namespace ViceSharp.OracleContract.Tests;

/// <summary>Fixture constants are expectations, not live environment discovery.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public static class Fixtures
{
    /// <summary>Pinned upstream reference from the approved immutable plan.</summary>
    public const string Commit = "cc67418cba58e71d8e70fd353e9de47199ad2075";
    /// <summary>Synthetic hash-shaped fixture value, not a claimed file hash.</summary>
    public static readonly string Hash = new('a', 64);
    /// <summary>Valid synthetic immutable-target state.</summary>
    public static OracleState Clean => new(Commit, true, true, Hash, Hash, "upstream-vice", false);
}
