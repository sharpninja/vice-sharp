namespace ViceSharp.TestHarness;


using Xunit.v3;


/// <summary>
/// Requirement tag for a VICE-parity acceptance criterion
/// (artifacts/vice-parity-requirements/requirements.yaml).
/// </summary>
    /// <remarks><para>2026-12-12: Retain enum tokens in the correctly named file and retain the original attribute file. The retained historical parity tag has no explicit current canonical owner; no new requirement is created. This source maintenance does not authorize acceptance.</para></remarks>
public enum ParityTag
{
    /// <summary>Managed already matches VICE; the test is a green-now regression lock.</summary>
    Faithful,

    /// <summary>Managed diverges from VICE; the test starts red and is a remediation target.</summary>
    Divergent,
}
