using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Mock-first assertions for the external bus observer of PLAN-OBSERVER-001 (Phase C step 3, option B).
/// FR-VICE-001 AC4, TR-VICE-ORACLE-001 AC3/AC5, TEST-VICE-001 AC4.
/// The observer patches the contents of the machine's memory table rows with trampolines that record
/// each access (kind, address, data byte, clock), withholds the bank-base fast path by returning limit 0
/// from the wrapped translate, re-patches every row only after the real table rebuild returns, re-points
/// the dummy pointers at its own rows so dummy accesses are distinguishable, and in the per-cycle hook
/// rescans the known rows: an unpatched entry or an aliased dummy pointer is a fail-closed event, never a gap.
/// Rules fixed here, implemented later by tools/immutable-vice/bus-observer.c against a VICE-shaped double.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed partial class BusObserverContractTests
{

    [Fact]
    public void Fixture_names_cover_every_rule_once()
    {
        Assert.Equal(FixtureNames.Length, FixtureNames.Distinct(global::System.StringComparer.Ordinal).Count());
        foreach (var name in FixtureNames) Assert.NotNull(GetFixture(name));
        Assert.Throws<ArgumentOutOfRangeException>(() => GetFixture("no-such-fixture"));
        var kinds = FixtureNames.SelectMany(n => GetFixture(n).Expected).Select(e => e.Kind).Distinct(global::System.StringComparer.Ordinal).Order(global::System.Collections.Generic.Comparer<string>.Default).ToArray();
        Assert.Equal(["access", "cycle", "foreign", "init", "missing", "repatch", "translate", "watch"], kinds);
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("init-only")]
    [InlineData("read")]
    [InlineData("fetch")]
    [InlineData("write-and-dummy")]
    [InlineData("translate")]
    [InlineData("rebuild-at-runtime")]
    [InlineData("rewrite-outside-init")]
    [InlineData("dummy-alias")]
    [InlineData("watch-toggle")]
    [InlineData("watch-flag1-after-rebuild")]
    [InlineData("foreign-row")]
    [InlineData("translate-keep")]
    [InlineData("bank-by-store")]
    public void Correct_mock_passes_and_every_wrong_mock_is_rejected(string name)
    {
        var fixture = GetFixture(name);
        var correct = Substitute.For<IBusObserverProbe>();
        correct.Run(Arg.Any<BusStep[]>()).Returns(new TraceResult(0, fixture.Expected.ToArray()));
        AssertProbe(correct, name);
        correct.Received(1).Run(Arg.Any<BusStep[]>());

        void Reject(TraceResult result)
        {
            var wrong = Substitute.For<IBusObserverProbe>();
            wrong.Run(Arg.Any<BusStep[]>()).Returns(result);
            Assert.ThrowsAny<XunitException>(() => AssertProbe(wrong, name));
        }

        Reject(new(1, fixture.Expected));
        Reject(new(0, null!));
        Reject(null!);
        Reject(new(0, [.. fixture.Expected, new("access", "read,0,0,0")]));
        for (var i = 0; i < fixture.Expected.Length; i++)
        {
            var wrongKind = fixture.Expected.ToArray();
            wrongKind[i] = wrongKind[i] with { Kind = "wrong-kind" };
            Reject(new(0, wrongKind));
            var wrongDetail = fixture.Expected.ToArray();
            wrongDetail[i] = wrongDetail[i] with { Detail = wrongDetail[i].Detail + ",1" };
            Reject(new(0, wrongDetail));
            Reject(new(0, fixture.Expected.Where((_, index) => index != i).ToArray()));
            Reject(new(0, [.. fixture.Expected.Take(i), fixture.Expected[i], .. fixture.Expected.Skip(i)]));
            if (i + 1 < fixture.Expected.Length && fixture.Expected[i] != fixture.Expected[i + 1])
            {
                var reordered = fixture.Expected.ToArray();
                (reordered[i], reordered[i + 1]) = (reordered[i + 1], reordered[i]);
                Reject(new(0, reordered));
            }
        }

        if (fixture.Steps.Length != 0)
        {
            var mutating = Substitute.For<IBusObserverProbe>();
            mutating.Run(Arg.Any<BusStep[]>()).Returns(call =>
            {
                var input = call.Arg<BusStep[]>();
                input[0] = input[0] with { A = input[0].A ^ 1UL };
                return new TraceResult(0, fixture.Expected.ToArray());
            });
            Assert.ThrowsAny<XunitException>(() => AssertProbe(mutating, name));
        }
    }

    /// <summary>The fail-closed rules are literal in the fixtures: a lenient variant of each must be rejected.</summary>
    [Fact]
    public void Lenient_variants_of_the_fail_closed_rules_are_rejected()
    {
        void RejectVariant(string name, Func<BusEvent[], BusEvent[]> variant)
        {
            var lenient = Substitute.For<IBusObserverProbe>();
            lenient.Run(Arg.Any<BusStep[]>()).Returns(new TraceResult(0, variant(GetFixture(name).Expected.ToArray())));
            Assert.ThrowsAny<XunitException>(() => AssertProbe(lenient, name));
        }

        // Translate must withhold the fast path (limit 0, base nulled) and report what the real call returned
        // (limit 8189, non-null base): a nonzero limit, a base left non-null, or a fabricated real result is wrong.
        RejectVariant("translate", e => e.Select(x => string.Equals(x.Kind, "translate", global::System.StringComparison.Ordinal) ? x with { Detail = "8189,1,8189,1" } : x).ToArray());
        RejectVariant("translate", e => e.Select(x => string.Equals(x.Kind, "translate", global::System.StringComparison.Ordinal) ? x with { Detail = "0,0,8189,1" } : x).ToArray());
        RejectVariant("translate", e => e.Select(x => string.Equals(x.Kind, "translate", global::System.StringComparison.Ordinal) ? x with { Detail = "0,1,0,0" } : x).ToArray());
        // The store that reassigns the pointers must keep its own kind and heal the dummies before the next access.
        RejectVariant("bank-by-store", e => e.Select(x => string.Equals(x.Detail, "write,1,7,0", global::System.StringComparison.Ordinal) ? x with { Detail = "missing,1,7,0" } : x).ToArray());
        RejectVariant("bank-by-store", e => e.Select(x => string.Equals(x.Detail, "read,256,165,0", global::System.StringComparison.Ordinal) ? x with { Detail = "missing,256,165,0" } : x).ToArray());
        // Keep mode must forward the real result, not withhold it, and must not be the default.
        RejectVariant("translate-keep", e => e.Select(x => string.Equals(x.Kind, "translate", global::System.StringComparison.Ordinal) ? x with { Detail = "0,1,8189,1" } : x).ToArray());
        // An untraced access must surface as missing, not be silently dropped.
        RejectVariant("rewrite-outside-init", e => e.Where(x => !string.Equals(x.Kind, "missing", global::System.StringComparison.Ordinal)).ToArray());
        // An aliased dummy pointer must not be reported as a plain read.
        RejectVariant("dummy-alias", e => e.Select(x => string.Equals(x.Detail, "missing,256,165,0", global::System.StringComparison.Ordinal) ? x with { Detail = "read,256,165,0" } : x).ToArray());
        // Trampolines present during the real rebuild would be reported by the double as a nonzero init count.
        RejectVariant("rebuild-at-runtime", e => e.Select((x, i) => i == 4 ? x with { Detail = "514" } : x).ToArray());
        // A foreign live row must be reported every cycle it is live.
        RejectVariant("foreign-row", e => e.Where(x => !string.Equals(x.Kind, "foreign", global::System.StringComparison.Ordinal)).ToArray());
        RejectVariant("foreign-row", e => e.Take(5).ToArray());
        // A delegating watch row is not foreign, after a toggle or after a rebuild under flag 1.
        RejectVariant("watch-toggle", e => [.. e.Take(4), new("foreign", "read"), new("foreign", "write"), .. e.Skip(4)]);
        RejectVariant("watch-flag1-after-rebuild", e => [.. e.Take(6), new("foreign", "read"), .. e.Skip(6)]);
    }
}
