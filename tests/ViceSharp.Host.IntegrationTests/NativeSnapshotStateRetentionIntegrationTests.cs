using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.C64;
using ViceSharp.Chips.VicIi;
using ViceSharp.Core;
using ViceSharp.Core.Snapshots;
using ViceSharp.Host.Runtime;
using ViceSharp.RomFetch;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.SnapshotStateRetentionContract;

namespace ViceSharp.Host.IntegrationTests;

/// <summary>
/// 2026-12-12, FR-SNP-002/ac-9. Observe release of actual previous managed C64
/// restore graphs while retaining the receiver. Uses production native reading,
/// bridge application and transactional rollback capture, not scripted native data.
/// This is reachability evidence for the exercised managed graphs, not a bound on
/// VICE's process-static native heap or unexercised peripheral configurations.
/// </summary>
/// <param name="output">Retained per-object ownership and liveness evidence.</param>
public sealed class NativeSnapshotStateRetentionIntegrationTests(ITestOutputHelper output)
{
    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9.
    /// Use case: repeated C64 restores release exclusively previous state.
    /// Acceptance: observe every discovered owned reference after eight restores,
    /// retain the same registered receiver, and prove deliberately retained prior
    /// state, RAM and rollback controls fail the identical release assertion.
    /// Controls: 0 none, 1 detached state, 2 physical RAM, 3 rollback root.
    /// </summary>
    [Theory]
    [InlineData("c64", ViceMachineModel.C64Pal, 0)]
    [InlineData("c64", ViceMachineModel.C64Pal, 1)]
    [InlineData("c64", ViceMachineModel.C64Pal, 2)]
    [InlineData("c64", ViceMachineModel.C64Pal, 3)]
    [InlineData("c64c", ViceMachineModel.C64CPal, 0)]
    [InlineData("c64c", ViceMachineModel.C64CPal, 1)]
    [InlineData("c64c", ViceMachineModel.C64CPal, 2)]
    [InlineData("c64c", ViceMachineModel.C64CPal, 3)]
    [Trait("Category", "Integration")]
    [Trait("Host", "Linux")]
    public void Repeated_restores_release_previous_owned_graphs_and_detect_retention(
        string profile, ViceMachineModel model, int retainedControl)
    {
        Assert.InRange(retainedControl, 0, 3);
        byte[] fixture = ReadFixture(profile);
        var board = CreateReadyBoard(profile);
        var session = new EmulatorRuntimeSession(FormattableString.Invariant($"retention-{profile}-{retainedControl}"),
            board.Architecture, board);
        var registry = new EmulatorRuntimeRegistry();
        registry.Add(session);
        var transaction = new NativeSnapshotRestoreTransaction(registry);
        var reader = new C64ViceSnapshotReader(new ViceNativeFactory(), new ViceVsfEnvelopeValidator());
        var control = new DeliberateRetention();
        var history = new List<OwnershipGraph>();
        try
        {
            for (int iteration = 0; iteration < Repetitions; iteration++)
            {
                TestContext.Current.CancellationToken.ThrowIfCancellationRequested();
                var graph = RestoreOnce(reader, transaction, session, fixture, model, iteration, retainedControl, control);
                history.Add(graph);
                AssertRestored(profile, iteration, new(profile, iteration, session.SnapshotMutationGeneration,
                    ReferenceEquals(board, session.Machine),
                    registry.TryGet(session.SessionId, out var registered) && ReferenceEquals(session, registered), graph.Paths));
                output.WriteLine(JsonSerializer.Serialize(new { iteration, profile, graph.Paths, graph.ExcludedPaths }));
                CollectUnreachableState();
                VerifyPreviousGraphs(history, graph, retainedControl, control.IsHolding);
            }

            control.Release();
            CollectUnreachableState();
            VerifyPreviousGraphs(history, history[^1], retainedControl, holdingControl: false);
            Assert.True(registry.TryGet(session.SessionId, out var current));
            Assert.Same(session, current);
            Assert.Same(board, current.Machine);
        }
        finally
        {
            control.Release();
            GC.KeepAlive(reader);
            GC.KeepAlive(transaction);
            GC.KeepAlive(registry);
            GC.KeepAlive(session);
            GC.KeepAlive(board);
        }
    }

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9. Put every strong staged-state and rollback
    /// local behind a non-inlined call boundary before collection. The graph
    /// returned to the caller contains only weak object references and metadata.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static OwnershipGraph RestoreOnce(C64ViceSnapshotReader reader, NativeSnapshotRestoreTransaction transaction,
        EmulatorRuntimeSession session, byte[] fixture, ViceMachineModel model, int iteration,
        int retainedControl, DeliberateRetention control)
    {
        var cancellation = TestContext.Current.CancellationToken;
        var starting = transaction.Begin(session);
        var prepared = reader.Prepare(fixture, new ViceSnapshotManifest(ViceMachineKind.C64Sc, []));
        // This synchronous non-inlined boundary lets the completed async reader
        // frame die before GC. No test-owned Task/ValueTask is kept in history.
        var state = reader.ReadReadyAsync(prepared, model, cancellation).GetAwaiter().GetResult();
        var graph = new OwnershipGraph();
        graph.AddOwnedGraph("prepared", prepared);
        graph.AddOwnedGraph("state", state);
        byte[] ram = ImmutableCollectionsMarshal.AsArray(state.PhysicalRam)
            ?? throw new InvalidOperationException("Native capture did not supply physical RAM.");
        graph.AddOwnedGraph("state.Ram", ram);
        if (iteration == 0 && retainedControl is 1 or 2)
            control.Hold(retainedControl == 1 ? state : ram);

        transaction.Commit(starting, CaptureRollback,
            () => C64ViceSnapshotStateBridge.Apply(session.Machine, state, preserveDestinationPowerContext: true), cancellation);
        Assert.Equal(state.Port.Clk, checked((ulong)session.Machine.Clock.TotalCycles));
        return graph;

        Action CaptureRollback()
        {
            var rollback = new C64NativeSnapshotRollback(session.Machine);
            graph.AddRollbackGraph(rollback, session.Machine);
            graph.AddOwnedGraph("rollback.payload", ReadRollbackPayload(rollback));
            if (iteration == 0 && retainedControl == 3)
                control.Hold(rollback);
            return rollback.Restore;
        }
    }

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9. Observe the actual captured rollback payload
    /// without recursively entering the rollback root's live-board references or
    /// closures. Fail explicitly if this private diagnostic seam changes.
    /// </summary>
    private static object ReadRollbackPayload(C64NativeSnapshotRollback rollback)
    {
        var field = typeof(C64NativeSnapshotRollback).GetField("_runtime", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The rollback payload observation seam changed.");
        return Assert.IsType<RuntimeSnapshot>(field.GetValue(rollback));
    }

    /// <summary>2026-12-12, FR-SNP-002/ac-9. Same assertion on real released and deliberately retained observations.</summary>
    private void VerifyPreviousGraphs(IReadOnlyList<OwnershipGraph> history, OwnershipGraph current,
        int retainedControl, bool holdingControl)
    {
        for (int previous = 0; previous < history.Count - 1; previous++)
        {
            var actual = history[previous].Observe(current);
            output.WriteLine(JsonSerializer.Serialize(new { previous, afterRestore = history.Count - 1, actual }));
            if (previous == 0 && retainedControl != 0 && holdingControl)
            {
                string retainedPath = retainedControl switch { 1 => "state", 2 => "state.Ram", _ => "rollback" };
                Assert.Contains(actual.Objects, item => string.Equals(item.Path, retainedPath, StringComparison.Ordinal)
                    && item.IsAlive && item.CurrentOwnerPath is null);
                Assert.ThrowsAny<XunitException>(() => AssertReleased(actual));
            }
            else
            {
                AssertReleased(actual);
            }
        }
    }

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9. Full compacting collections and finalizers
    /// establish object reachability, not an arbitrary memory or timing threshold.
    /// Observation helpers return before the next collection, avoiding JIT roots.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CollectUnreachableState()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
    }

    /// <summary>2026-12-12, FR-SNP-002/ac-9. Require explicit fixture staging and retain its raw SHA-256 in test output.</summary>
    private byte[] ReadFixture(string profile)
    {
        string root = Environment.GetEnvironmentVariable("VICESHARP_SNAPSHOT_RETENTION_FIXTURE_DIR")
            ?? Path.Combine(AppContext.BaseDirectory, "Fixtures", "Vsf");
        string file = Path.Combine(root, $"active-sid-{profile}.vsf");
        byte[] bytes = File.ReadAllBytes(file);
        string expected = profile switch
        {
            "c64" => "E7B0A75E5D2795186C65410DFA3A8CA24A4EEE44EA54466A8079B920F8E919FF",
            "c64c" => "A9EBA655CCFEAE58579EB2496BE33F5CDAE6D6DFEEC34A944A4BF33B9E4AC33B",
            _ => throw new ArgumentOutOfRangeException(nameof(profile))
        };
        string actual = Convert.ToHexString(SHA256.HashData(bytes));
        output.WriteLine("Raw fixture {0}: {1}", file, actual);
        Assert.Equal(expected, actual);
        return bytes;
    }

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9. Reproduce the existing native-runtime fixture
    /// board configuration without linking its lockstep test class: staged CPU,
    /// mapped instruction fetch, and deterministic startup seed one.
    /// </summary>
    private static IMachine CreateReadyBoard(string profileId)
    {
        string romRoot = Environment.GetEnvironmentVariable("VICESHARP_ROM_PATH")
            ?? throw new InvalidOperationException("Set VICESHARP_ROM_PATH to the pinned VICE data directory.");
        var profile = C64MachineProfiles.Resolve(profileId);
        var core = Assert.IsType<C64SystemCoreDefinition>(profile.SystemCore);
        return new ArchitectureBuilder(new RomProvider(romRoot)).Build(new C64Descriptor(profile with
        {
            CoreDefinition = core with
            {
                UseStagedCpu = true,
                UsePackedInstructionFetch = false,
                StartupRandomSeed = 1
            }
        }));
    }

    /// <summary>2026-12-12, FR-SNP-002/ac-9. Explicit strong owner used only by the negative controls.</summary>
    private sealed class DeliberateRetention
    {
        private object? _held;
        internal bool IsHolding => _held is not null;

        /// <summary>2026-12-12, FR-SNP-002/ac-9. Retain exactly the selected earlier object.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal void Hold(object value) => _held = value;

        /// <summary>2026-12-12, FR-SNP-002/ac-9. Drop the control owner before requiring recovery.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal void Release() => _held = null;
    }

    /// <summary>
    /// 2026-12-12, FR-SNP-002/ac-9. Reflection walks every instance field in the
    /// detached DTO graphs, including immutable-array backing storage and nested
    /// struct/reference-array elements. Rollback closures are traversed too,
    /// with exact borrowed live-board/device identities excluded and recorded.
    /// Unknown reference types fail instead of silently truncating coverage.
    /// </summary>
    private sealed class OwnershipGraph
    {
        private readonly List<WeakObject> _objects = [];
        private readonly List<string> _excludedPaths = [];
        internal string[] Paths => _objects.Select(value => value.Path).ToArray();
        internal IReadOnlyList<string> ExcludedPaths => _excludedPaths;

        /// <summary>
        /// 2026-12-12, FR-SNP-002/ac-9. Track the rollback root independently,
        /// then all of its owned fields, including IEC and delegate payloads.
        /// The temporary borrowed-owner set is discarded before collection.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal void AddRollbackGraph(C64NativeSnapshotRollback root, IMachine board)
        {
            var borrowed = BorrowedBoardOwners(board);
            _objects.Add(new("rollback", root));
            var visited = new HashSet<object>(ReferenceEqualityComparer.Instance) { root };
            VisitFields("rollback", root, root.GetType(), visited, borrowed);
        }

        /// <summary>2026-12-12, FR-SNP-002/ac-9. Cycle guards and traversal stacks are discarded before any GC barrier.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal void AddOwnedGraph(string path, object root) =>
            Visit(path, root, new(ReferenceEqualityComparer.Instance), new(ReferenceEqualityComparer.Instance));

        /// <summary>
        /// 2026-12-12, FR-SNP-002/ac-9. Exclude only receiver identities that
        /// rollback borrows, never their captured arrays or checkpoint payloads.
        /// Clock topology is read explicitly because staged adapters need not
        /// appear in the board's public device registry.
        /// 2026-12-16, FR-SNP-002/ac-9 and TR-LOCKSTEP-VSF-001/ac-c64-native-vic-raster-canvas.
        /// The receiving VIC-II owns its renderer, so track the rollback canvas
        /// and frame copies while leaving the renderer with the live board.
        /// </summary>
        private static HashSet<object> BorrowedBoardOwners(IMachine board)
        {
            var borrowed = new HashSet<object>(ReferenceEqualityComparer.Instance)
                { board, board.Clock, board.Bus, board.Devices, board.Architecture };
            foreach (var device in board.Devices.All)
                borrowed.Add(device);
            var clockDevices = typeof(SystemClock).GetField("_devices", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("The clock topology observation seam changed.");
            foreach (var device in Assert.IsAssignableFrom<IEnumerable<IClockedDevice>>(clockDevices.GetValue(board.Clock)))
                borrowed.Add(device);
            var vic = Assert.IsAssignableFrom<Mos6569>(board.Devices.GetByRole(DeviceRole.VideoChip));
            var renderer = typeof(Mos6569).GetField("_renderer", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("The VIC-II renderer ownership observation seam changed.");
            borrowed.Add(Assert.IsType<VideoRenderer>(renderer.GetValue(vic)));
            var memory = Assert.IsType<C64MemoryMap>(board.Devices.GetByRole(DeviceRole.SystemRam));
            foreach (object? owner in new object?[] { memory.Datasette, memory.SerialTrap, memory.SerialDrive, memory.Reu1764Port })
            {
                if (owner is not null)
                    borrowed.Add(owner);
            }
            return borrowed;
        }

        /// <summary>2026-12-12, FR-SNP-002/ac-9. Capture every owned reference once per named root, retaining no target.</summary>
        private void Visit(string path, object? value, HashSet<object> visited, HashSet<object> borrowed)
        {
            if (value is null)
                return;
            Type type = value.GetType();
            if (type == typeof(IntPtr) || type == typeof(UIntPtr))
                throw new InvalidOperationException($"Unobservable native storage at {path}.");
            if (type.IsPrimitive || type.IsEnum)
                return;
            if (!type.IsValueType)
            {
                if (borrowed.Contains(value))
                {
                    _excludedPaths.Add($"{path}: borrowed live receiver identity ({type.FullName})");
                    return;
                }
                if (!visited.Add(value))
                    return;
                if (value is string text && ReferenceEquals(text, string.IsInterned(text)))
                {
                    _excludedPaths.Add($"{path}: process-interned string metadata");
                    return; // Proven process-interned metadata, never a per-restore owner.
                }
                if (value is Delegate callback)
                {
                    VisitDelegate(path, callback, visited, borrowed);
                    return;
                }
                if (value is IMachine or Type)
                    throw new InvalidOperationException($"Live ownership escaped detached state at {path}.");
                _objects.Add(new(path, value));
            }
            if (value is string)
                return;
            if (value is Array array)
            {
                VisitArray(path, array, visited, borrowed);
                return;
            }
            if (!type.IsValueType && type.Namespace?.StartsWith("ViceSharp.", StringComparison.Ordinal) != true
                && !string.Equals(type.Namespace, "System.Collections.Generic", StringComparison.Ordinal))
                throw new InvalidOperationException($"Unmodelled owned reference type {type.FullName} at {path}.");
            VisitFields(path, value, type, visited, borrowed);
        }

        /// <summary>
        /// 2026-12-12, FR-SNP-002/ac-9. Traverse owned closure targets rather
        /// than delegate runtime pointer fields; static callbacks own no prior
        /// instance state. Each exclusion is retained in the raw test output.
        /// </summary>
        private void VisitDelegate(string path, Delegate callback, HashSet<object> visited, HashSet<object> borrowed)
        {
            var callbacks = callback.GetInvocationList();
            if (callbacks.Length != 1)
                throw new InvalidOperationException($"Multicast rollback ownership needs explicit coverage at {path}.");
            if (callback.Target is not { } target)
            {
                _excludedPaths.Add($"{path}: static callback with no instance target");
                return;
            }
            _objects.Add(new(path, callback));
            Visit($"{path}.Target", target, visited, borrowed);
        }

        /// <summary>2026-12-12, FR-SNP-002/ac-9. Primitive arrays are fully observed by their backing-object identity.</summary>
        private void VisitArray(string path, Array array, HashSet<object> visited, HashSet<object> borrowed)
        {
            var element = array.GetType().GetElementType()!;
            if (element.IsPrimitive || element.IsEnum)
                return;
            int index = 0;
            foreach (object? value in array)
                Visit(FormattableString.Invariant($"{path}[{index++}]"), value, visited, borrowed);
        }

        /// <summary>2026-12-12, FR-SNP-002/ac-9. Read fields, never invoke DTO property getters or native accessors.</summary>
        private void VisitFields(string path, object value, Type type, HashSet<object> visited, HashSet<object> borrowed)
        {
            for (Type? current = type; current is not null && current != typeof(object); current = current.BaseType)
            {
                var fields = current.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                    | BindingFlags.DeclaredOnly).OrderBy(field => field.Name, StringComparer.Ordinal);
                foreach (var field in fields)
                {
                    if (field.FieldType.IsPointer || field.FieldType.IsByRef || field.FieldType.IsFunctionPointer)
                        throw new InvalidOperationException($"Unobservable storage at {path}.{field.Name}.");
                    Visit($"{path}.{DisplayFieldName(field.Name)}", field.GetValue(value), visited, borrowed);
                }
            }
        }

        /// <summary>2026-12-12, FR-SNP-002/ac-9. Stable field paths retain semantic property names in raw receipts.</summary>
        private static string DisplayFieldName(string name)
        {
            int end = name.IndexOf('>');
            return name.StartsWith('<') && end > 1 ? name[1..end] : name;
        }

        /// <summary>2026-12-12, FR-SNP-002/ac-9. Capture measured rows separately from the original inventory.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal ReleaseObservation Observe(OwnershipGraph current) => new(Paths,
            _objects.Select(value => ObserveOne(value, current)).ToArray(), current.Paths);

        /// <summary>2026-12-12, FR-SNP-002/ac-9. Strong TryGetTarget locals cannot survive this non-inlined measurement call.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static ObjectLiveness ObserveOne(WeakObject value, OwnershipGraph current)
        {
            if (!value.Reference.TryGetTarget(out var target))
                return new(value.Path, value.TypeName, value.ArrayLength, false);
            string? currentPath = target is Array { Length: 0 } ? current.FindIdenticalObject(target) : null;
            return new(value.Path, value.TypeName, value.ArrayLength, true, currentPath);
        }

        /// <summary>2026-12-12, FR-SNP-002/ac-9. An exemption needs actual shared identity, not equal contents or matching names.</summary>
        private string? FindIdenticalObject(object target)
        {
            foreach (var value in _objects)
            {
                if (value.Reference.TryGetTarget(out var current) && ReferenceEquals(target, current))
                    return value.Path;
            }
            return null;
        }
    }

    /// <summary>2026-12-12, FR-SNP-002/ac-9. Per-object observer retains metadata and a weak reference only.</summary>
    private sealed class WeakObject(string path, object target)
    {
        internal string Path { get; } = path;
        internal string TypeName { get; } = target.GetType().FullName ?? target.GetType().Name;
        internal int? ArrayLength { get; } = target is Array array ? array.Length : null;
        internal WeakReference<object> Reference { get; } = new(target);
    }
}
