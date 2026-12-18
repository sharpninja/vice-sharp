using NSubstitute;
using Xunit.Sdk;
using static ViceSharp.OracleContract.Tests.ImmutableViceOraclePreflightTests;
using static ViceSharp.OracleContract.Tests.Vic20HalfCycleComparatorContractTests;

namespace ViceSharp.OracleContract.Tests;

/// <summary>Synthetic oracle identity and inventory; never a real native acceptance receipt.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed record OracleState(string? Commit, bool CleanBefore, bool CleanAfter,
    string BeforeInventory, string AfterInventory, string Source, bool Patched);
