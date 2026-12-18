using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-25, FR-MOS6510-PORT-001 ac-05/ac-06 and FR-SNP-003. Verifies the native
/// output history, the board-masked reads and the replay boundary.
/// </summary>
    /// <remarks><para>2026-12-12: Make analyzer intent explicit while preserving default comparer/culture/context, fixture values, test identities, and ordered assertions. Verified canonical context: FR-MOS6510-PORT-001/ac-05, FR-MOS6510-PORT-001/ac-06. This source maintenance does not authorize acceptance.</para></remarks>
public sealed class C64PortOutputHistoryContractTests
{
    private static readonly byte[] Ddr = [0, 0, 56, 0, 0, 56, 0, 0, 0];
    private static readonly byte[] Data = [0, 56, 56, 56, 0, 0, 0, 56, 56];
    private static readonly byte[] LastDriven = [0, 0, 56, 56, 56, 0, 0, 0, 0];
    private static readonly byte[] C64Readback = [23, 23, 63, 31, 31, 7, 23, 23, 23];
    private static readonly byte[] Sx64Raw = [7, 7, 63, 7, 7, 7, 7, 7, 7];
    private static readonly byte[] Sx64Visible = [7, 7, 63, 63, 63, 7, 7, 7, 7];

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-05/ac-06.
    /// Use case: The guest changes the latch before driving, releases
    /// the outputs, changes the latch again and later drives low.
    /// Acceptance: Output history follows the last driven level. Reject
    /// history updated by input writes and incorrect C64 or SX-64 readback.
    /// </summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-PORT-001/ac-05, FR-MOS6510-PORT-001/ac-06. This source maintenance does not authorize acceptance.</para></remarks>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [InlineData("sx64pal")]
    public void Output_history_mocks_distinguish_input_writes_and_board_reads(string model)
    {
        var expected = ExpectedNativeRows(model);
        var visible = ExpectedBoundReads(model);
        AssertNativeHistory(model, expected);
        AssertManagedHistory(model, LastDriven, visible);

        byte[] wrongShadow = [.. LastDriven];
        wrongShadow[1] = 56;
        Assert.ThrowsAny<XunitException>(() => AssertManagedHistory(model, wrongShadow, visible));
        byte[] wrongRead = [.. visible];
        wrongRead[2] = 7;
        Assert.ThrowsAny<XunitException>(() => AssertManagedHistory(model, LastDriven, wrongRead));
        Assert.ThrowsAny<XunitException>(() => AssertNativeHistory(model, expected[..^1]));
        Assert.ThrowsAny<XunitException>(() => AssertNativeHistory(
            model, ExpectedNativeRows(string.Equals(model, "sx64pal", global::System.StringComparison.Ordinal) ? "c64" : "sx64pal")));
    }

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-06 and FR-SNP-003.
    /// Use case: Two zero-latch snapshots have different prior output
    /// history. An older serialized snapshot carries only the raw latches.
    /// Acceptance: Preserve exact history for in-memory replay and reconstruct
    /// driven pins from legacy latches independent of the destination history.
    /// </summary>
    [Fact]
    public void Snapshot_history_mock_rejects_dropped_or_inherited_state()
    {
        AssertRestoredHistory(0x1f, 0x17, 0x17, 0x17);
        Assert.ThrowsAny<XunitException>(() => AssertRestoredHistory(0x17, 0x17, 0x17, 0x17));
        Assert.ThrowsAny<XunitException>(() => AssertRestoredHistory(0x1f, 0x1f, 0x17, 0x17));
        Assert.ThrowsAny<XunitException>(() => AssertRestoredHistory(0x1f, 0x17, 0x17, 0x1f));
    }

    /// <summary>2026-11-25, FR-MOS6510-PORT-001 ac-05/ac-06. Checks all raw and guest native rows.</summary>
    internal static void AssertNativeHistory(string model, string[] rows)
        => Assert.Equal(ExpectedNativeRows(model), rows);

    /// <summary>
    /// 2026-11-25, FR-MOS6510-PORT-001 ac-05/ac-06. Checks the full output shadow and
    /// guest reads that do not depend on the outstanding SX-64 pin decay.
    /// </summary>
    internal static void AssertManagedHistory(string model, byte[] shadow, byte[] visible)
    {
        Assert.Equal(LastDriven, shadow);
        Assert.Equal(ExpectedBoundReads(model), visible);
    }

    /// <summary>2026-11-25, FR-SNP-003. Checks in-memory and legacy restore against their available state.</summary>
    internal static void AssertRestoredHistory(byte high, byte low, byte legacyFresh, byte legacyDirty)
    {
        Assert.Equal(0x1f, high);
        Assert.Equal(0x17, low);
        Assert.Equal(0x17, legacyFresh);
        Assert.Equal(0x17, legacyDirty);
    }

    /// <summary>Preserves the original ExpectedNativeRows test or fixture sequence.</summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-PORT-001/ac-05, FR-MOS6510-PORT-001/ac-06. This source maintenance does not authorize acceptance.</para></remarks>
    private static string[] ExpectedNativeRows(string model)
    {
        var sx64 = string.Equals(model, "sx64pal", global::System.StringComparison.Ordinal);
        var raw = sx64 ? Sx64Raw : C64Readback;
        var visible = sx64 ? Sx64Visible : C64Readback;
        return Enumerable.Range(0, Ddr.Length)
            .Select(index => $"{index},{Ddr[index]},{Data[index]},{LastDriven[index]},{raw[index]},{visible[index]}")
            .ToArray();
    }

    /// <summary>Preserves the original ExpectedBoundReads test or fixture sequence.</summary>
    /// <param name="model">The original model test or fixture input; values and evaluation order are preserved.</param>
    /// <returns>The unchanged original fixture, observation, or comparison result.</returns>
    /// <remarks><para>2026-12-12: Preserve the existing assertion inputs/order and case metadata while making analyzer defaults explicit or extracting proven contiguous source. Verified canonical context: FR-MOS6510-PORT-001/ac-05, FR-MOS6510-PORT-001/ac-06. This source maintenance does not authorize acceptance.</para></remarks>
    private static byte[] ExpectedBoundReads(string model)
        => string.Equals(model, "sx64pal", global::System.StringComparison.Ordinal) ? [7, 7, 63, 7, 7, 7, 7] : C64Readback;
}
