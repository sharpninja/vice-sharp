using static ViceSharp.NativeClockProbe.Tests.BusObserverContractTests;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// The identical mock-proven assertions execute the external C bus observer through the real
/// linker's --wrap of vic_cycle, mem_initialize_memory and mem_mmu_translate against a VICE-shaped
/// double in its single-row (xvic) shape: global table pointers, static rows, intra-object toggle.
/// The double is not VICE. No VICE sources, objects, build targets or emulator binaries are used here.
/// </summary>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
[Trait("Category", "Integration")]
public sealed class BusObserverImplementationTests
{
    private static readonly CompiledCFixture Fixture = CompiledBusProbe.Build("bus-probe");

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
    public void Compiled_observer_satisfies_identical_mock_proven_contract(string name) =>
        AssertProbe(new CompiledBusProbe(Fixture), name);
}
