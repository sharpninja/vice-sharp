using System.Reflection;

namespace ViceSharp.Chips.Cpu;

public partial class Mos6502
{
    /// <summary>
    /// 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-c1541-irq-entry.
    /// Retain the runtime value fields and leave constructor-supplied timing on the destination.
    /// </summary>
    private static readonly FieldInfo[] ExecutionFields = typeof(Mos6502)
        .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        // The C64 execution image has no VIC-20/1541 translation state.
        .Where(static field => field.FieldType.IsValueType && !field.IsInitOnly
            && field.Name is not (nameof(_sharedTranslatedFetch) or nameof(_sharedLastOpcodeDisabledIrq) or nameof(_sharedJammedOpcode)))
        .OrderBy(static field => field.MetadataToken)
        .ToArray();

    /// <summary>
    /// FR-SNP-003. Copies mutable value-type CPU fields, including the in-flight
    /// instruction. The public PC setter restarts that instruction. Reference
    /// fields (bus, hooks) stay on the destination machine.
    /// 2026-12-18, FR-MOS6502-OP-SEI-IMP-001 ac-irq-admission.
    /// Append shared-core IRQ admission state only where the shared core uses it.
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-latch-and-interrupts.
    /// Append the saved shared JAM byte only when the latch is active.
    /// </summary>
    /// <returns>The image <see cref="RestoreExecutionImage"/> writes back.</returns>
    internal byte[] CaptureExecutionImage()
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        var hasSharedJam = _useSharedInstructionCoreTiming && _sharedJammedOpcode != 0;
        writer.Write(ExecutionFields.Length + (_useSharedInstructionCoreTiming ? 1 : 0) + (hasSharedJam ? 1 : 0));
        for (var i = 0; i < ExecutionFields.Length; i++)
            WriteField(writer, ExecutionFields[i].GetValue(this), ExecutionFields[i]);

        if (_useSharedInstructionCoreTiming)
            writer.Write(_sharedLastOpcodeDisabledIrq);
        if (hasSharedJam)
            writer.Write(_sharedJammedOpcode);

        return buffer.ToArray();
    }

    /// <summary>
    /// FR-SNP-003. Restores an image from <see cref="CaptureExecutionImage"/>.
    /// Does not call the PC setter and does not clear in-flight state.
    /// 2026-12-18, FR-MOS6502-OP-SEI-IMP-001 ac-irq-admission.
    /// Older images default to no pending shared SEI transition.
    /// 2026-12-19, FR-MOS6502-OP-JAM-IMP02-001 ac-jam-latch-and-interrupts.
    /// Older images load with the shared JAM latch clear.
    /// </summary>
    /// <param name="image">Bytes previously captured from this CPU type.</param>
    internal void RestoreExecutionImage(ReadOnlySpan<byte> image)
    {
        using var buffer = new MemoryStream(image.ToArray());
        using var reader = new BinaryReader(buffer);
        var count = reader.ReadInt32();
        var hasSharedJam = _useSharedInstructionCoreTiming && count == ExecutionFields.Length + 2;
        var hasSharedIrqAdmission = hasSharedJam || (_useSharedInstructionCoreTiming && count == ExecutionFields.Length + 1);
        if (count != ExecutionFields.Length && !hasSharedIrqAdmission)
            throw new InvalidOperationException("CPU execution image does not match this build.");

        for (var i = 0; i < ExecutionFields.Length; i++)
            ExecutionFields[i].SetValue(this, ReadField(reader, ExecutionFields[i]));

        _sharedLastOpcodeDisabledIrq = hasSharedIrqAdmission && reader.ReadBoolean();
        _sharedJammedOpcode = hasSharedJam ? reader.ReadByte() : (byte)0;
    }

    /// <summary>
    /// 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c1541-processor-bus-rollback.
    /// Retain the execution phase and registers on this CPU without touching its wired bus or callbacks.
    /// </summary>
    /// <returns>An action that restores the saved CPU without advancing its clock.</returns>
    internal Action CaptureExecutionRollback()
    {
        var image = CaptureExecutionImage();
        var sharedTranslatedFetch = _sharedTranslatedFetch;
        var engine = ActiveCycleExecution;
        var stagedState = engine?.CaptureReplayState();
        return () =>
        {
            if (!ReferenceEquals(engine, ActiveCycleExecution))
                throw new InvalidOperationException("The CPU execution engine changed during restore.");
            RestoreExecutionImage(image);
            _sharedTranslatedFetch = sharedTranslatedFetch;
            if (stagedState is { } saved)
                engine!.RestoreReplayState(saved);
        };
    }

    private static void WriteField(BinaryWriter writer, object? value, FieldInfo field)
    {
        var type = Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType;
        if (type.IsEnum)
            type = Enum.GetUnderlyingType(type);

        switch (Type.GetTypeCode(type))
        {
            case TypeCode.Boolean:
                writer.Write((bool)value!);
                return;
            case TypeCode.Byte:
                writer.Write((byte)value!);
                return;
            case TypeCode.SByte:
                writer.Write((sbyte)value!);
                return;
            case TypeCode.Int16:
                writer.Write((short)value!);
                return;
            case TypeCode.UInt16:
                writer.Write((ushort)value!);
                return;
            case TypeCode.Int32:
                writer.Write(Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture));
                return;
            case TypeCode.UInt32:
                writer.Write(Convert.ToUInt32(value, System.Globalization.CultureInfo.InvariantCulture));
                return;
            case TypeCode.Int64:
                writer.Write(Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture));
                return;
            case TypeCode.UInt64:
                writer.Write(Convert.ToUInt64(value, System.Globalization.CultureInfo.InvariantCulture));
                return;
            default:
                throw new InvalidOperationException($"CPU field {field.Name} has unsupported type {field.FieldType}.");
        }
    }

    private static object ReadField(BinaryReader reader, FieldInfo field)
    {
        var type = Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType;
        var enumType = type.IsEnum ? type : null;
        if (type.IsEnum)
            type = Enum.GetUnderlyingType(type);

        object raw = Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => reader.ReadBoolean(),
            TypeCode.Byte => reader.ReadByte(),
            TypeCode.SByte => reader.ReadSByte(),
            TypeCode.Int16 => reader.ReadInt16(),
            TypeCode.UInt16 => reader.ReadUInt16(),
            TypeCode.Int32 => reader.ReadInt32(),
            TypeCode.UInt32 => reader.ReadUInt32(),
            TypeCode.Int64 => reader.ReadInt64(),
            TypeCode.UInt64 => reader.ReadUInt64(),
            _ => throw new InvalidOperationException($"CPU field {field.Name} has unsupported type {field.FieldType}.")
        };

        if (enumType is not null)
            return Enum.ToObject(enumType, raw);

        return raw;
    }
}
