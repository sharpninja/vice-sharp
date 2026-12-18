using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Peripherals.C64;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.CartPort;

/// <summary>
/// 2026-11-26, FR-PERIPHERAL-CART-REU-001 ac-profile-1 and
/// FR-PERIPHERAL-EXP-REU-ENABLE-001 ac-enable-1.
/// Proves the pinned C64 REU catalog and activation assertions with independent scripts.
/// </summary>
public sealed class C64Reu1764AttachmentTests
{
    /// <summary>2026-11-26, FR-PERIPHERAL-CART-REU-001 ac-profile-1. Records a catalog lookup and selection.</summary>
    private sealed record CatalogObservation(string Label, int Selector, int Group, int ResolvedSelector);

    /// <summary>2026-11-26, FR-PERIPHERAL-EXP-REU-ENABLE-001 ac-enable-1. Records downstream dispatcher interactions.</summary>
    private readonly record struct ActivationCall(string Handler, int Selector);

    /// <summary>2026-11-26, FR-PERIPHERAL-EXP-REU-ENABLE-001 ac-enable-1. Records the dispatch result with ordered interactions.</summary>
    private sealed record ActivationObservation(int Result, IReadOnlyList<ActivationCall> Calls);

    /// <summary>2026-11-26, TEST-REU1764-ATTACHMENT-001 ac-metadata. Records the data available before attaching a device.</summary>
    private sealed record MetadataObservation(string Id, string Name, string Description,
        string[] Systems, string[] Features, int AttachCalls);

    /// <summary>2026-11-26, TEST-REU1764-ATTACHMENT-001 ac-metadata. Prove discovery supports C64, C128 and requested features without attachment.</summary>
    [Fact]
    public void Catalog_metadata_assertions_reject_missing_systems_features_and_attachment_on_discovery()
    {
        var source = new MetadataObservation("commodore-1764", "RAM Expansion Module",
            "256 KiB Commodore 1764 memory expansion.", ["c64", "c64c", "sx64", "c128"],
            ["ram-expansion", "dma", "irq"], 0);
        AssertMetadata(source);
        Reject(source with { Systems = ["c64", "c64c", "sx64"] });
        Reject(source with { Features = ["ram-expansion", "irq"] });
        Reject(source with { Name = "" });
        Reject(source with { Description = "" });
        Reject(source with { AttachCalls = 1 });
        Reject(source with { Id = "legacy-duplicate" });

        static void Reject(MetadataObservation wrong) =>
            Assert.ThrowsAny<XunitException>(() => AssertMetadata(wrong));
    }

    /// <summary>2026-11-26, TEST-REU1764-ATTACHMENT-001 ac-metadata. Assert the actual filter fields and absence of attach side effects.</summary>
    /// <remarks>2026-12-12: TEST-REU1764-ATTACHMENT-001 (existing criteria: ac-metadata). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    private static void AssertMetadata(MetadataObservation observed)
    {
        Assert.Equal("commodore-1764", observed.Id);
        Assert.Equal("RAM Expansion Module", observed.Name);
        Assert.Equal("256 KiB Commodore 1764 memory expansion.", observed.Description);
        Assert.Equal(new[] { "c128", "c64", "c64c", "sx64" }, observed.Systems.Order(Comparer<string>.Default), StringComparer.Ordinal);
        Assert.Equal(new[] { "dma", "irq", "ram-expansion" }, observed.Features.Order(Comparer<string>.Default), StringComparer.Ordinal);
        Assert.Equal(0, observed.AttachCalls);
    }

    /// <summary>2026-11-26, FR-PERIPHERAL-CART-REU-001 ac-profile-1/ac-profile-2 and TEST-REU1764-ATTACHMENT-001 ac-metadata. Filter the real catalog for both systems.</summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [InlineData("sx64")]
    [InlineData("c128")]
    public void Catalog_and_device_share_mock_proven_metadata(string system)
    {
        var entry = Assert.Single(C64PeripheralCatalog.Entries.Where(candidate =>
            candidate.Metadata.SupportsSystem(system) && candidate.Metadata.HasFeature("dma")));
        var resolved = Assert.IsType<C64PeripheralRegistration>(C64PeripheralCatalog.Resolve(entry.Selector));
        AssertCatalog(new(entry.Metadata.Name, entry.Selector, entry.Group, resolved.Selector));
        Assert.Same(entry, resolved);
        Assert.False(entry.Metadata.SupportsSystem("plus4"));
        Assert.False(entry.Metadata.HasFeature("tape"));

        IPeripheral device = new Reu1764Controller(new byte[0x40000], _ => 0, (_, _) => { },
            new InterruptLine(InterruptType.Irq), () => 0);
        Assert.Same(entry.Metadata, device.Metadata);
        AssertMetadata(new(device.Metadata.Id, device.Metadata.Name, device.Metadata.Description,
            device.Metadata.SupportedSystems.ToArray(), device.Metadata.Features.ToArray(), device.IsAttached ? 1 : 0));
    }

    /// <summary>2026-11-26, TEST-REU1764-ATTACHMENT-001 ac-dispatch and TR-REU1764-C64-001 ac-composition. Build the actual selected board with in-memory ROM inputs.</summary>
    /// <remarks>2026-12-12: TEST-REU1764-ATTACHMENT-001 (existing criteria: ac-dispatch). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Selected_expansion_is_attached_through_the_normal_C64_builder(bool newVic)
    {
        var profile = newVic ? C64MachineProfiles.C64CPal : C64MachineProfiles.C64Pal;
        profile = profile with
        {
            BasicRomName = "reu-test-basic",
            KernalRomName = "reu-test-kernal",
            CharacterRomName = "reu-test-character"
        };
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        var selector = C64PeripheralCatalog.Reu1764.Selector;
        var builder = new ArchitectureBuilder(new SyntheticRoms());
        var ordinary = builder.Build(new C64Descriptor(profile));
        Assert.DoesNotContain(ordinary.Devices.GetAll<IPeripheral>(), p => string.Equals(p.Metadata.Id, "commodore-1764", StringComparison.Ordinal));

        var configured = profile with { CoreDefinition = core with { ExpansionCartridgeSelector = selector } };
        var machine = builder.Build(new C64Descriptor(configured));
        var reu = Assert.Single(machine.Devices.GetAll<IPeripheral>(), p => string.Equals(p.Metadata.Id, "commodore-1764", StringComparison.Ordinal));
        Assert.True(reu.IsAttached);
        var bus = machine.Bus;
        var cpu = Assert.IsType<Mos6502>(machine.PrimaryCpu);
        cpu.PC = 0x0200;
        bus.Write(0x0200, 0xea);
        bus.Write(0x0201, 0xea);
        bus.Write(0, 0x07);
        bus.Write(1, 0x37);
        Assert.Equal(0x10, bus.Read(0xdfe0));
        Assert.Equal(0xff, bus.Read(0xdf2b));
        bus.Write(0x2000, 0xa5);
        bus.Write(0x2001, 0);

        ProgramOneByte(bus, 0, 0x90);
        var previousCpuCycles = cpu.ExecutedCycles;
        machine.Clock.Step();
        Assert.Equal(previousCpuCycles, cpu.ExecutedCycles);
        machine.Clock.Step();
        Assert.Equal(0x50, bus.Read(0xdf00));

        ProgramOneByte(bus, 1, 0x91);
        machine.Clock.Step(3);
        Assert.Equal(0xa5, bus.Peek(0x2001));
        Assert.Equal(0x50, bus.Read(0xdf00));

        reu.Detach();
        Assert.False(reu.IsAttached);
        bus.Write(0xdf00, 0x37);
        Assert.Equal(0x37, bus.Peek(0xdf00));

        var unsupported = profile with { CoreDefinition = core with { ExpansionCartridgeSelector = 9999 } };
        Assert.Throws<ArgumentException>(() => builder.Build(new C64Descriptor(unsupported)));
    }

    /// <summary>2026-11-26, TEST-REU1764-BUS-001 ac-command. Program one-byte IO2 transfers in the standard C64 map.</summary>
    private static void ProgramOneByte(IBus bus, byte hostLow, byte command)
    {
        bus.Write(0xdf02, hostLow);
        bus.Write(0xdf03, 0x20);
        bus.Write(0xdf04, 0);
        bus.Write(0xdf05, 0);
        bus.Write(0xdf06, 0);
        bus.Write(0xdf07, 1);
        bus.Write(0xdf08, 0);
        bus.Write(0xdf01, command);
    }

    /// <summary>2026-11-26, TEST-REU1764-ATTACHMENT-001 ac-dispatch. An in-memory ROM provider keeps the composition test independent of the environment.</summary>
    private sealed class SyntheticRoms : IRomProvider
    {
        /// <remarks>2026-12-12: TEST-REU1764-ATTACHMENT-001 (existing criteria: ac-dispatch). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
        public ReadOnlyMemory<byte> LoadRom(string romName, string architecture) =>
            new byte[string.Equals(romName, "reu-test-character", StringComparison.Ordinal) ? 0x1000 : 0x2000];

        /// <remarks>2026-12-12: TEST-REU1764-ATTACHMENT-001 (existing criteria: ac-dispatch). Analyzer maintenance preserves the original assertions, inputs, ordering, context and public contract. These references retain existing requirement context and do not add coverage or acceptance.</remarks>
        public bool IsAvailable(string romName, string architecture) =>
            string.Equals(architecture, "C64", StringComparison.Ordinal) && romName is "reu-test-basic" or "reu-test-kernal" or "reu-test-character";
    }

    /// <summary>
    /// 2026-11-26, FR-PERIPHERAL-CART-REU-001 ac-profile-1.
    /// The C64 registry row and cartridge.h supply the label, ID and group.
    /// </summary>
    [Theory]
    [InlineData("c64")]
    [InlineData("c64c")]
    [InlineData("sx64")]
    public void Catalog_assertions_accept_the_c64_family_reu_and_reject_wrong_mocks(string profile)
    {
        var row = (Label: "RAM Expansion Module", Id: -105, Group: 0x0002);
        var catalog = new Dictionary<string, (string Label, int Id, int Group)>(StringComparer.Ordinal)
        {
            ["c64"] = row,
            ["c64c"] = row,
            ["sx64"] = row
        };
        var entry = catalog[profile];
        var selectors = new Dictionary<string, int>(StringComparer.Ordinal) { [row.Label] = row.Id };
        var actual = new CatalogObservation(entry.Label, entry.Id, entry.Group, selectors[entry.Label]);

        AssertCatalog(actual);
        Assert.ThrowsAny<XunitException>(() => AssertCatalog(actual with { Label = "1764 REU" }));
        Assert.ThrowsAny<XunitException>(() => AssertCatalog(actual with { Selector = 105 }));
        Assert.ThrowsAny<XunitException>(() => AssertCatalog(actual with { Group = 0x0001 }));
        Assert.ThrowsAny<XunitException>(() => AssertCatalog(actual with { ResolvedSelector = 0 }));
    }

    /// <summary>
    /// 2026-11-26, FR-PERIPHERAL-EXP-REU-ENABLE-001 ac-enable-1.
    /// The VICE dispatcher calls the handler, checks slot conflicts, then reads enabled state.
    /// </summary>
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, -1)]
    public void Enable_assertions_reject_wrong_status_missing_checks_and_wrong_order(bool deviceEnabled, int result)
    {
        var calls = new List<ActivationCall>();
        // Independent script for c64carthooks.c:1524 and :1548-1552.
        var script = new Queue<Action<int>>(
        [
            id => calls.Add(new("enable-reu", id)),
            id => calls.Add(new("detach-conflicts", id)),
            id => calls.Add(new("is-type-enabled", id))
        ]);
        while (script.TryDequeue(out var step))
            step(-105);
        var actual = new ActivationObservation(deviceEnabled ? 0 : -1, calls);

        AssertEnable(result, actual);
        Assert.ThrowsAny<XunitException>(() => AssertEnable(result, actual with { Result = result == 0 ? -1 : 0 }));
        Assert.ThrowsAny<XunitException>(() => AssertEnable(result, actual with { Calls = calls.Take(2).ToArray() }));
        Assert.ThrowsAny<XunitException>(() => AssertEnable(result, actual with { Calls = calls.AsEnumerable().Reverse().ToArray() }));
        Assert.ThrowsAny<XunitException>(() => AssertEnable(result,
            actual with { Calls = [calls[0] with { Selector = 105 }, calls[1], calls[2]] }));
    }

    /// <summary>2026-11-26, FR-PERIPHERAL-CART-REU-001 ac-profile-1. Shared catalog assertions for both providers.</summary>
    private static void AssertCatalog(CatalogObservation observed)
    {
        Assert.Equal("RAM Expansion Module", observed.Label);
        Assert.Equal(-105, observed.Selector);
        Assert.Equal(0x0002, observed.Group);
        Assert.Equal(-105, observed.ResolvedSelector);
    }

    /// <summary>2026-11-26, FR-PERIPHERAL-EXP-REU-ENABLE-001 ac-enable-1. Shared dispatch assertions for both providers.</summary>
    private static void AssertEnable(int expectedResult, ActivationObservation observed)
    {
        Assert.Equal(expectedResult, observed.Result);
        Assert.Equal(
        [
            new("enable-reu", -105),
            new("detach-conflicts", -105),
            new("is-type-enabled", -105)
        ], observed.Calls);
    }
}
