using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-02. Verifies the full written low-bit
/// DDR and data matrix against the pinned x64sc memory banks and data port.
/// </summary>
public sealed class C64ProcessorPortBankingContractTests
{
    private static readonly string[] Selectors =
    [
        "77777777", "67676767", "55775577", "45674567",
        "33337777", "23236767", "11335577", "01234567"
    ];

    private static readonly int[] Basic = [166, 166, 166, 148, 166, 166, 166, 148];
    private static readonly int[] Kernal = [183, 183, 133, 133, 183, 183, 133, 133];
    private static readonly int[] Io = [200, 120, 120, 120, 200, 249, 249, 249];

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-02.
    /// Use case: The guest writes each low DDR and data combination.
    /// Acceptance: Every combination selects the observed port and memory bytes.
    /// Reject an ignored DDR, wrong I/O mapping, wrong board pull-up or missing case.
    /// </summary>
    /// <remarks>2026-12-12: FR-MOS6510-PORT-001 (existing criteria: ac-01, ac-02). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [InlineData("sx64pal")]
    public void Mocks_require_the_complete_native_banking_matrix(string model)
    {
        var correct = ExpectedRows(model);
        AssertBanking(model, correct);
        Assert.ThrowsAny<XunitException>(() => AssertBanking(model, correct[..^1]));
        Assert.ThrowsAny<XunitException>(() => AssertBanking(model, ExpectedRows(string.Equals(model, "sx64pal", StringComparison.Ordinal) ? "c64" : "sx64pal")));

        string[] ignoredDirection = [.. correct];
        ignoredDirection[0] = ignoredDirection[56].Replace("7,0,", "0,0,", StringComparison.Ordinal);
        Assert.ThrowsAny<XunitException>(() => AssertBanking(model, ignoredDirection));

        string[] ioReplacedByRam = [.. correct];
        ioReplacedByRam[0] = ioReplacedByRam[0][..^3] + "200";
        Assert.ThrowsAny<XunitException>(() => AssertBanking(model, ioReplacedByRam));
    }

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-01/ac-02. Applies the same assertions to
    /// rows captured from the native handler or the actual managed machine.
    /// </summary>
    internal static void AssertBanking(string model, string[] rows) => Assert.Equal(ExpectedRows(model), rows);

    /// <remarks>2026-12-12: FR-MOS6510-PORT-001 (existing criteria: ac-01, ac-02). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static string[] ExpectedRows(string model)
    {
        var bias = string.Equals(model, "sx64pal", StringComparison.Ordinal) ? 0 : 16;
        var rows = new List<string>(64);
        for (var ddr = 0; ddr < 8; ddr++)
        {
            for (var data = 0; data < 8; data++)
            {
                var selector = Selectors[ddr][data] - '0';
                rows.Add($"{ddr},{data},{selector},{bias | selector},{Basic[selector]},{Kernal[selector]},{Io[selector]}");
            }
        }
        return [.. rows];
    }
}
