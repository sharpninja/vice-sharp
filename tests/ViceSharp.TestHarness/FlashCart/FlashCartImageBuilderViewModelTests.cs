namespace ViceSharp.TestHarness.FlashCart;

using System.Collections.Specialized;
using ViceSharp.Core.FlashCarts;
using ViceSharp.Host.Services;
using Xunit;

/// <summary>
/// FR-FLASHCART-001 Slice B: portable builder ViewModel.
/// </summary>
/// <remarks>2026-12-12, FR-FLASHCART-001 profile-geometry. Analyzer-only maintenance preserves existing assertions, fixtures, case identities, public contracts, culture, captured context and operation order. Existing requirement links are retained; no acceptance claim.</remarks>
/// <remarks>2026-12-13: FR-FLASHCART-001/portable-bank-builder. Use relative synthetic fixture paths without machine roots; preserve assertions, case identities, path aliases and mock controls. No new criterion or acceptance claim.</remarks>
public sealed class FlashCartImageBuilderViewModelTests
{
    [Fact]
    public void ChangingProfile_RebuildsBankList()
    {
        var vm = new FlashCartImageBuilderViewModel();
        Assert.Equal(64, vm.Banks.Count);
        vm.SelectedProfileId = "ultimem";
        Assert.Equal(FlashCartProfiles.Ultimem.BankCount, vm.Banks.Count);
        Assert.Contains("Ultimem", vm.ImageSizeSummary, StringComparison.Ordinal);
    }

    [Fact]
    public void ImportRaw_SetsSourceAndFilled()
    {
        var vm = new FlashCartImageBuilderViewModel();
        vm.TreatAsPrg = false;
        vm.SelectedBankIndex = 0;
        vm.ImportBank(new byte[] { 1, 2, 3 }, "chunk.bin");
        Assert.True(vm.Banks[0].IsFilled);
        Assert.Equal("chunk.bin", vm.Banks[0].SourceName);
        Assert.Null(vm.LastError);
    }

    /// <summary>
    /// FR-FLASHCART-001 and TR-MVVM-001, D6/R18, 2026-11-23.
    /// Use case: The desktop imports bank data through its host-composed view model.
    /// Acceptance: Profile entries remain stable for selector bindings, the bank
    /// collection notifies observers, and the built bytes match the core image.
    /// </summary>
    [Fact]
    public void Build_MatchesCoreBuilderBytes()
    {
        var vm = FlashCartBuilderComposition.Create();
        Assert.Contains(vm.Profiles, profile => global::System.String.Equals(profile.Id, vm.SelectedProfileId, global::System.StringComparison.Ordinal));
        Assert.Same(vm.Profiles[0], vm.Profiles[0]);
        var banks = Assert.IsAssignableFrom<INotifyCollectionChanged>(vm.Banks);
        var bankChanged = false;
        banks.CollectionChanged += (_, args) => bankChanged = args.Action == NotifyCollectionChangedAction.Replace;
        vm.TreatAsPrg = false;
        var data = new byte[16];
        data[0] = 0x60;
        vm.ImportBank(data, "a.bin");
        var fromVm = vm.Build();

        Assert.True(bankChanged);
        Assert.Equal("a.bin", vm.Banks[0].SourceName);
        var core = new FlashImageBuilder(FlashCartProfiles.Fe3);
        core.WriteRaw(0, data, sourceName: "a.bin");
        var fromCore = core.Build();
        Assert.Equal(fromCore, fromVm);
    }

    [Fact]
    public void ClearBank_RestoresEmpty()
    {
        var vm = new FlashCartImageBuilderViewModel();
        vm.TreatAsPrg = false;
        vm.ImportBank(new byte[] { 9, 9, 9 }, "x.bin");
        vm.ClearSelectedBank();
        Assert.False(vm.Banks[0].IsFilled);
        Assert.Equal(0xFF, vm.Build()[0]);
    }

    [Fact]
    public async Task SaveAsync_WritesViaFileIo()
    {
        var io = new FakeFileIo();
        var vm = new FlashCartImageBuilderViewModel(io);
        await vm.SaveAsync(@"tmp/fe3.bin", TestContext.Current.CancellationToken);
        Assert.True(io.Writes.ContainsKey(@"tmp/fe3.bin"));
        Assert.Equal(FlashCartProfiles.Fe3.ImageSizeBytes, io.Writes[@"tmp/fe3.bin"].Length);
    }

    private sealed class FakeFileIo : IFlashBuilderFileIo
    {
        public Dictionary<string, byte[]> Writes { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Task WriteAllBytesAsync(string path, byte[] data, CancellationToken cancellationToken = default)
        {
            Writes[path] = data;
            return Task.CompletedTask;
        }
    }
}
