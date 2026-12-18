using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness;

public sealed partial class C64NativeDriveRotationResumeTests
{
    private sealed record ReferenceCircuit(ulong Lead, uint Index, int Ue7Reload, int Ue7, int Uf4,
        int FilterCounter, uint NoFluxCounter, int SoDelay, int HeadPosition);
    private sealed record PortBTransition(ulong SourceClock, ushort Address, byte Value, byte BusLatch,
        Rotation Before, Rotation After, ReferenceCircuit BeforeCircuit, ReferenceCircuit AfterCircuit);

    // Stock x64sc observations before and after VIA2 reads Port B following the first PCR write.
    private static readonly ReferenceCircuit StockBeforeCircuit = new(0, 0, 3, 0, 0, 0, 0, 0, 0);
    private static readonly ReferenceCircuit StockAfterCircuit = new(14, 1406, 3, 15, 11, 1406, 4294965890, 0, 0);
    private static Rotation StockAfterPortB => StockAfter with
    {
        Clock = 5617, Accumulator = 692014, BitCount = 6, WriteShift = 0x40,
        ReadyLevel = false, ReadyEdge = true
    };
    private static PortBTransition StockPortBTransition => new(5617, 0x1c00, 0xff, 0xff,
        StockAfter, StockAfterPortB, StockBeforeCircuit, StockAfterCircuit);

    /// <summary>2026-11-27, ac-c64-native-c1541-first-port-b-rotation. Check the two reference-clock boundaries.</summary>
    private static void AssertStockPortB(PortBTransition actual) => Assert.Equal(StockPortBTransition, actual);

    /// <summary>
    /// Use case: First port b rotation mock rejects wrong reference phase and ready edge.
    /// Acceptance:
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-first-port-b-rotation.
    /// Reject lost reference delays, counter saturation, bad shifters and acknowledging the pending edge.
    /// </summary>
    [Fact]
    public void First_port_b_rotation_mock_rejects_wrong_reference_phase_and_ready_edge()
    {
        AssertStockPortB(StockPortBTransition with
        {
            Before = StockAfter with { }, After = StockAfterPortB with { },
            BeforeCircuit = StockBeforeCircuit with { }, AfterCircuit = StockAfterCircuit with { }
        });
        Reject(StockPortBTransition with { SourceClock = 5616 });
        Reject(StockPortBTransition with { Address = 0x1c01 });
        Reject(StockPortBTransition with { Value = 0xef });
        Reject(StockPortBTransition with { BusLatch = 0x1c });
        Reject(StockPortBTransition with { Before = StockBefore });
        Reject(StockPortBTransition with { BeforeCircuit = StockAfterCircuit });
        foreach (var wrong in new[]
        {
            StockAfterPortB with { Clock = 5618 },
            StockAfterPortB with { Accumulator = 692000 },
            StockAfterPortB with { BitCount = 5 },
            StockAfterPortB with { ReadShift = 0 },
            StockAfterPortB with { WriteShift = 0xa8 },
            StockAfterPortB with { ReadLatch = 0 },
            StockAfterPortB with { ReadyMask = 0x04 },
            StockAfterPortB with { ReadyLevel = true },
            StockAfterPortB with { ReadyEdge = false },
            StockAfterPortB with { ReadMode = false },
            StockAfterPortB with { Complex = false }
        })
            Reject(StockPortBTransition with { After = wrong });
        foreach (var wrong in new[]
        {
            StockAfterCircuit with { Lead = 0 },
            StockAfterCircuit with { Index = 1392 },
            StockAfterCircuit with { Ue7Reload = 0 },
            StockAfterCircuit with { Ue7 = 14 },
            StockAfterCircuit with { Uf4 = 10 },
            StockAfterCircuit with { FilterCounter = 40 },
            StockAfterCircuit with { NoFluxCounter = 0 },
            StockAfterCircuit with { SoDelay = 1 },
            StockAfterCircuit with { HeadPosition = 1 }
        })
            Reject(StockPortBTransition with { AfterCircuit = wrong });

        static void Reject(PortBTransition wrong) =>
            Assert.Throws<EqualException>(() => AssertStockPortB(wrong));
    }
}
