namespace ViceSharp.TestHarness;

using Xunit.v3;

/// <summary>
/// PLAN-VICEPARITY-001 P0-8 / TR-PARITY-GATE-001. Binds a test method to
/// exactly one acceptance criterion in requirements.yaml and drives the CI
/// quarantine. Emits traits:
/// Category=Parity always; Ac=&lt;TestId&gt; always (the coverage manifest key);
/// Category=ParityPending only while <see cref="Pending"/> is true, which
/// excludes the not-yet-remediated red test from the blocking Nuke Test
/// filter. Slice exit flips Pending to false, admitting the test to the
/// permanent gate. FAITHFUL criteria are regression locks and may never be
/// quarantined; the constructor enforces that invariant.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. No current canonical requirement/criterion owner is explicit in the retained source; no traceability is invented. This source maintenance does not authorize acceptance.</para></remarks>
    /// <remarks><para>2026-12-12 traceability follow-up: Bind an existing parity-test ID/tag to xUnit traits and enforce the faithful/pending quarantine invariant. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Test-discovery/gate metadata infrastructure under the explicit no-build/test-product-AC policy. Historical PLAN-VICEPARITY-001/TR-PARITY-GATE-001 comments are retained as history, not invented current product criteria. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class ParityAcAttribute : Attribute, ITraitAttribute
{
    /// <summary>Bind an existing parity-test ID/tag to xUnit traits and enforce the faithful/pending quarantine invariant.</summary>
    /// <param name="testId">The existing testId input to ParityAcAttribute; values, defaults and evaluation order are preserved.</param>
    /// <param name="tag">The existing tag input to ParityAcAttribute; values, defaults and evaluation order are preserved.</param>
    /// <param name="pending">The existing pending input to ParityAcAttribute; values, defaults and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12 traceability follow-up: Bind an existing parity-test ID/tag to xUnit traits and enforce the faithful/pending quarantine invariant. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Test-discovery/gate metadata infrastructure under the explicit no-build/test-product-AC policy. Historical PLAN-VICEPARITY-001/TR-PARITY-GATE-001 comments are retained as history, not invented current product criteria. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    public ParityAcAttribute(string testId, ParityTag tag, bool pending = false)
    {
        if (string.IsNullOrWhiteSpace(testId))
            throw new ArgumentException("Parity AC test id is required.", nameof(testId));
        if (tag == ParityTag.Faithful && pending)
            throw new ArgumentException(
                $"FAITHFUL AC '{testId}' is a green-now regression lock and must never be quarantined (Pending).",
                nameof(pending));

        TestId = testId;
        Tag = tag;
        Pending = pending;
    }

    /// <summary>The requirements.yaml acceptance-criterion test id (e.g. TEST-SID-ENV-07).</summary>
    public string TestId { get; }

    /// <summary>FAITHFUL (regression lock) or DIVERGENT (remediation target).</summary>
    public ParityTag Tag { get; }

    /// <summary>True while the DIVERGENT test is still red and quarantined from the blocking gate.</summary>
    public bool Pending { get; }

    /// <summary>Bind an existing parity-test ID/tag to xUnit traits and enforce the faithful/pending quarantine invariant.</summary>
    /// <returns>The original query, fixture, trait or diagnostic result without a new acceptance claim.</returns>
    /// <remarks><para>2026-12-12 traceability follow-up: Bind an existing parity-test ID/tag to xUnit traits and enforce the faithful/pending quarantine invariant. Operator-directed build/test infrastructure. Workspace MEMORY-DECISION-002 (2026-11-24) and the explicit 2026-12-12 follow-up require no product AC for this infrastructure; ordinary verification remains required. Scope: Test-discovery/gate metadata infrastructure under the explicit no-build/test-product-AC policy. Historical PLAN-VICEPARITY-001/TR-PARITY-GATE-001 comments are retained as history, not invented current product criteria. Earlier changelog entries are retained; the earlier comment-scan limitation is not evidence of canonical absence. No acceptance state is changed.</para></remarks>
    public IReadOnlyCollection<KeyValuePair<string, string>> GetTraits()
    {
        var traits = new List<KeyValuePair<string, string>>
        {
            new("Category", "Parity"),
            new("Ac", TestId),
        };
        if (Pending)
        {
            traits.Add(new("Category", "ParityPending"));
        }

        return traits;
    }
}
