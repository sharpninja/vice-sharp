using ViceSharp.Abstractions;
using ViceSharp.Chips.Cia;
using ViceSharp.Core;

namespace ViceSharp.Core.Wiring;

/// <summary>
/// 2026-11-27, FR-RUNTIME-TAPE-002 ac-02. Connect the shared READ scheduler
/// to the C64 CIA1 FLAG pin. Each falling READ edge sets CIA1 ICR bit 4.
/// </summary>
public sealed class DatasetteCia1FlagBinding : DatasetteReadBinding
{
    /// <summary>Wire the C64 Datasette's READ pulses to its CIA1.</summary>
    /// <param name="datasette">The C2N datasette source.</param>
    /// <param name="cia1">The CIA that receives the falling FLAG edges.</param>
    public DatasetteCia1FlagBinding(Datasette datasette, Mos6526 cia1)
        : base(datasette, (cia1 ?? throw new ArgumentNullException(nameof(cia1))).TriggerFlagPin)
    {
    }

    /// <inheritdoc />
    public override string Name => "Datasette to CIA1 FLAG binding";
}
