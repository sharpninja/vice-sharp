namespace ViceSharp.TestHarness;

using Xunit;

/// <summary>Retain the isolated parity attribute trait and quarantine contract.</summary>
/// <remarks>2026-12-13, MEMORY-BESTPRACTICE-100 section 4: repository artifact and cross-assembly coverage checks have separate integration ownership; this original unit assertion and its prior method documentation are unchanged.</remarks>
public sealed class ParityCoverageManifestTests
{

    /// <summary>
    /// FR: FR-SID-ENV (representative), TR: TR-PARITY-GATE-001, TEST: TEST-PARITY-MANIFEST-04.
    /// Use case: the CI quarantine depends on the exact traits the attribute
    /// emits; the blocking Test filter excludes Category=ParityPending while
    /// ParityTest selects all Category=Parity tests.
    /// Acceptance: Pending emits Category=Parity + Ac + Category=ParityPending;
    /// non-Pending emits no ParityPending; constructing a FAITHFUL Pending
    /// attribute throws (locks can never be quarantined).
    /// </summary>
    [Fact]
    public void ParityAcAttribute_EmitsQuarantineTraitsExactly()
    {
        var pending = new ParityAcAttribute("TEST-SID-ENV-07", ParityTag.Divergent, pending: true).GetTraits();
        Assert.Contains(new KeyValuePair<string, string>("Category", "Parity"), pending);
        Assert.Contains(new KeyValuePair<string, string>("Ac", "TEST-SID-ENV-07"), pending);
        Assert.Contains(new KeyValuePair<string, string>("Category", "ParityPending"), pending);

        var admitted = new ParityAcAttribute("TEST-SID-ENV-07", ParityTag.Divergent, pending: false).GetTraits();
        Assert.Contains(new KeyValuePair<string, string>("Category", "Parity"), admitted);
        Assert.DoesNotContain(new KeyValuePair<string, string>("Category", "ParityPending"), admitted);

        Assert.Throws<ArgumentException>(() => new ParityAcAttribute("TEST-SID-ENV-01", ParityTag.Faithful, pending: true));
    }

}
