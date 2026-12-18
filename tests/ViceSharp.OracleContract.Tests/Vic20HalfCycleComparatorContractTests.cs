using NSubstitute;
using static ViceSharp.OracleContract.Tests.ContractAssertions;

namespace ViceSharp.OracleContract.Tests;

/// <summary>Partial FR-SNP-005 AC3 / TEST-SNP-002 AC4. Not TR-CYCLE-001 AC4 or real VSF proof.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class Vic20HalfCycleComparatorContractTests
{
    /// <summary>Equal CPU registers do not hide an actual bus-address mismatch.</summary>
    public sealed record Registers(ushort Pc, byte A, byte X, byte Y, byte Sp, byte Flags);
    /// <summary>Test-local observation, preserving the original half-cycle37 fixture.</summary>
    public sealed record BusSample(long HalfCycle, Registers Cpu, ushort Address);
    /// <summary>Only the result DTO is mocked; no comparison algorithm is implemented here.</summary>
    public sealed record Mismatch(long HalfCycle, string Field, ushort Expected, ushort Actual);
    /// <summary>Future adapter seam to the single production LockstepValidator.</summary>
    public interface IComparator { Mismatch? Compare(BusSample native, BusSample managed); }

    /// <summary>Correct result passes; each single-field corruption is independently detected.</summary>
    [Fact]
    public void EqualRegistersDifferentAddressAtHalfCycle37()
    {
        var (native, managed, correct) = OracleContractFixtures.ComparatorCase;
        Assert.Equal(native.Cpu, managed.Cpu);
        var comparator = Substitute.For<IComparator>();
        comparator.Compare(native, managed).Returns(correct);
        AssertComparator(comparator, native, managed, correct);
        foreach (var wrong in new Mismatch?[]
        {
            null, correct with { HalfCycle = 38 }, correct with { Field = "Pc" },
            correct with { Expected = 0x1001 }, correct with { Actual = 0x1000 }
        })
        {
            comparator.Compare(native, managed).Returns(wrong);
            Rejects(() => AssertComparator(comparator, native, managed, correct));
        }
    }
}
