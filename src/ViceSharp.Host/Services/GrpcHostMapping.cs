using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ViceSharp.Host.Diagnostics;
using ViceSharp.Host.Runtime;
using ViceSharp.Protocol;
using HostMap = ViceSharp.Host.Services.GrpcHostMapping;
using GrpcContracts = ViceSharp.Protocol.Grpc;

namespace ViceSharp.Host.Services;

/// <remarks>2026-12-12, TR-GRPC-BOUNDARY-001/tr-grpc-boundary-ac-1: separate the existing declaration while preserving its versioned host boundary, public API, mapping order, and defaults.</remarks>
internal static class GrpcHostMapping
{
    public static GrpcContracts.RpcStatus Map(RpcStatus status)
        => new() { Code = (GrpcContracts.RpcStatusCode)(int)status.Code, Message = status.Message };

    public static GrpcContracts.MachineStateDto? Map(MachineStateDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.MachineStateDto
        {
            A = value.A,
            X = value.X,
            Y = value.Y,
            S = value.S,
            P = value.P,
            Pc = value.Pc,
            Cycle = value.Cycle
        };
    }

    public static GrpcContracts.MonitorDisassemblyLineDto Map(MonitorDisassemblyLineDto value)
        => new()
        {
            Address = (uint)Math.Max(0, value.Address),
            InstructionBytes = ByteString.CopyFrom(value.Bytes),
            Text = value.Text,
            Length = (uint)Math.Max(0, value.Length),
            NextAddress = (uint)Math.Max(0, value.NextAddress)
        };

    public static GrpcContracts.MonitorBreakpointDto Map(MonitorBreakpointDto value)
        => new()
        {
            Address = (uint)Math.Max(0, value.Address),
            IsEnabled = value.IsEnabled
        };

    public static GrpcContracts.EmulatorStatusDto? Map(EmulatorStatusDto? value)
    {
        if (value is null)
            return null;

        var grpc = new GrpcContracts.EmulatorStatusDto
        {
            SessionId = value.SessionId,
            Architecture = value.Architecture,
            RunState = (GrpcContracts.EmulatorRunState)(int)value.RunState,
            Cycle = value.Cycle,
            MachineState = new GrpcContracts.MachineStateDto
            {
                A = value.MachineState.A,
                X = value.MachineState.X,
                Y = value.MachineState.Y,
                S = value.MachineState.S,
                P = value.MachineState.P,
                Pc = value.MachineState.Pc,
                Cycle = value.MachineState.Cycle
            },
            PowerState = value.PowerState,
            LimiterRatePercent = value.LimiterRatePercent,
            MeasuredFps = value.MeasuredFps,
            FrameCount = value.FrameCount,
            NominalClockHz = value.NominalClockHz,
            EffectiveClockHz = value.EffectiveClockHz,
            EffectiveClockPercent = value.EffectiveClockPercent,
            Pc = value.Pc,
            ModelId = value.ModelId,
            HostAutomationDescription = value.HostAutomationDescription,
            HostAutomationActive = value.HostAutomationActive,
            LastHostAutomationError = value.LastHostAutomationError,
            IecBusActive = value.IecBusActive,
            IecBusTransitionCount = value.IecBusTransitionCount,
            IecBusActivityState = value.IecBusActivityState
        };

        foreach (var rate in value.PerCpuRates)
        {
            grpc.PerCpuRates.Add(new GrpcContracts.PerCpuRateDto
            {
                Label = rate.Label,
                EffectiveClockHz = rate.EffectiveClockHz,
                EffectiveClockPercent = rate.EffectiveClockPercent
            });
        }

        foreach (var line in value.IecBusLines)
        {
            grpc.IecBusLines.Add(new GrpcContracts.IecBusLineDto
            {
                Signal = line.Signal,
                IsHigh = line.IsHigh,
                Pullers = line.Pullers
            });
        }

        return grpc;
    }

    public static GrpcContracts.MediaAttachmentDto? Map(MediaAttachmentDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.MediaAttachmentDto
        {
            Slot = Map(value.Slot),
            FilePath = value.FilePath,
            DisplayName = value.DisplayName,
            IsAttached = value.IsAttached,
            IsReadOnly = value.IsReadOnly,
            AppliedToRuntime = value.AppliedToRuntime,
            Error = value.Error
        };
    }

    public static GrpcContracts.HostInfoDto? Map(HostInfoDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.HostInfoDto
        {
            ProcessId = value.ProcessId,
            Endpoint = value.Endpoint,
            ProtocolPackage = value.ProtocolPackage,
            ProtocolVersion = value.ProtocolVersion,
            AppVersion = value.AppVersion,
            BuildSha = value.BuildSha,
            StartedAtUtc = value.StartedAtUtc.ToString("O")
        };
    }

    public static GrpcContracts.SessionSummaryDto? Map(SessionSummaryDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.SessionSummaryDto
        {
            SessionId = value.SessionId,
            DisplayName = value.DisplayName,
            Architecture = value.Architecture,
            RunState = (GrpcContracts.EmulatorRunState)(int)value.RunState,
            Cycle = value.Cycle,
            FrameCount = value.FrameCount,
            CurrentMedia = value.CurrentMedia
        };
    }

    public static GrpcContracts.PerformanceSnapshotResponse Map(PerformanceSnapshotResponse value)
    {
        return new GrpcContracts.PerformanceSnapshotResponse
        {
            Status = Map(value.Status),
            Snapshot = Map(value.Snapshot)
        };
    }

    public static GrpcContracts.PerformanceSnapshotDto? Map(PerformanceSnapshotDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.PerformanceSnapshotDto
        {
            HostInfo = Map(value.HostInfo),
            EmulatorStatus = Map(value.EmulatorStatus),
            Process = Map(value.Process),
            Pump = Map(value.Pump),
            Ui = Map(value.Ui)
        };
    }

    public static GrpcContracts.ProcessDiagnosticsDto? Map(ProcessDiagnosticsDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.ProcessDiagnosticsDto
        {
            TotalProcessorTimeMs = value.TotalProcessorTimeMs,
            WorkingSetBytes = value.WorkingSetBytes,
            PrivateMemoryBytes = value.PrivateMemoryBytes,
            ManagedMemoryBytes = value.ManagedMemoryBytes,
            Gen0Collections = value.Gen0Collections,
            Gen1Collections = value.Gen1Collections,
            Gen2Collections = value.Gen2Collections,
            ThreadCount = value.ThreadCount
        };
    }

    public static GrpcContracts.PumpDiagnosticsDto? Map(PumpDiagnosticsDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.PumpDiagnosticsDto
        {
            WorkerAlive = value.WorkerAlive,
            ActiveSessionCount = value.ActiveSessionCount,
            LastTickAtUtc = value.LastTickAtUtc.ToString("O")
        };
    }

    public static GrpcContracts.UiDiagnosticsDto? Map(UiDiagnosticsDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.UiDiagnosticsDto
        {
            CurrentSessionId = value.CurrentSessionId,
            LastStatusUpdateUtc = value.LastStatusUpdateUtc.ToString("O"),
            LastFrameUpdateUtc = value.LastFrameUpdateUtc.ToString("O")
        };
    }

    public static GrpcContracts.InputStateDto? Map(InputStateDto? value)
    {
        if (value is null)
            return null;

        var result = new GrpcContracts.InputStateDto();
        result.Keys.AddRange(value.Keys.Select(key => new GrpcContracts.KeyStateDto
        {
            Key = key.Key,
            IsPressed = key.IsPressed,
            AppliedToRuntime = key.AppliedToRuntime,
            PhysicalKey = key.PhysicalKey,
            Text = key.Text,
            Modifiers = key.Modifiers
        }));
        result.Joysticks.AddRange(value.Joysticks.Select(joystick => new GrpcContracts.JoystickPortStateDto
        {
            Port = (GrpcContracts.InputPort)(int)joystick.Port,
            State = new GrpcContracts.JoystickStateDto
            {
                DirectionMask = joystick.State.DirectionMask,
                FireButton = joystick.State.FireButton,
                AppliedToRuntime = joystick.State.AppliedToRuntime
            }
        }));
        result.SelectedKeyboardMap = Map(value.SelectedKeyboardMap);
        return result;
    }

    public static GrpcContracts.KeyboardMapDto? Map(KeyboardMapDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.KeyboardMapDto
        {
            Id = value.Id,
            DisplayName = value.DisplayName,
            Machine = value.Machine,
            Kind = value.Kind,
            SourcePath = value.SourcePath,
            IsSelected = value.IsSelected,
            IsBuiltin = value.IsBuiltin,
            Error = value.Error
        };
    }

    public static GrpcContracts.SettingsProfileDto Map(SettingsProfileDto value)
        => new()
        {
            Id = value.Id,
            DisplayName = value.DisplayName,
            Machine = value.Machine,
            IsCurrent = value.IsCurrent,
            IsAvailable = value.IsAvailable,
            Description = value.Description
        };

    public static GrpcContracts.SessionSettingsDto? Map(SessionSettingsDto? value)
    {
        if (value is null)
            return null;

        return new GrpcContracts.SessionSettingsDto
        {
            ProfileId = value.ProfileId,
            Limiter = Map(value.Limiter),
            Display = Map(value.Display),
            Input = Map(value.Input),
            Audio = Map(value.Audio ?? new AudioSettingsDto()),
            Resources = Map(value.Resources ?? new ResourceSettingsDto()),
            Vic20MemorySpec = value.Vic20MemorySpec ?? "",
            FileSystemIecRootPath = value.FileSystemIecRootPath ?? "",
            FileSystemIecUnit = value.FileSystemIecUnit,
            Vic20ExpansionCartKind = value.Vic20ExpansionCartKind ?? "none",
            Vic20ExpansionWriteBack = value.Vic20ExpansionWriteBack,
            Vic20ExpansionConfigPreset = value.Vic20ExpansionConfigPreset ?? "start"
        };
    }

    public static GrpcContracts.LimiterSettingsDto Map(LimiterSettingsDto value)
        => new() { RatePercent = value.RatePercent, IsEnabled = value.IsEnabled, PacingStrategy = value.PacingStrategy };

    public static GrpcContracts.DisplaySettingsDto Map(DisplaySettingsDto value)
        => new()
        {
            Renderer = value.Renderer,
            Palette = value.Palette,
            ShowBorder = value.ShowBorder,
            MaintainAspectRatio = value.MaintainAspectRatio,
            Scale = value.Scale,
            CropMode = value.CropMode,
            AspectMode = value.AspectMode
        };

    public static GrpcContracts.InputSettingsDto Map(InputSettingsDto value)
        => new()
        {
            KeyboardMapId = value.KeyboardMapId,
            PrimaryJoystickPort = (GrpcContracts.InputPort)(int)value.PrimaryJoystickPort,
            SwapJoystickPorts = value.SwapJoystickPorts,
            Mode = value.Mode
        };

    public static GrpcContracts.AudioSettingsDto Map(AudioSettingsDto value)
        => new() { Mode = value.Mode };

    public static GrpcContracts.ResourceSettingsDto Map(ResourceSettingsDto value)
        => new() { Mode = value.Mode };

    public static GrpcContracts.ChipStateDto Map(ChipStateDto value)
    {
        var dto = new GrpcContracts.ChipStateDto { ChipName = value.ChipName };
        dto.Fields.AddRange(value.Fields.Select(f => new GrpcContracts.ChipStateFieldDto
        {
            Name = f.Name,
            Value = f.Value,
            Width = f.Width
        }));
        return dto;
    }

    public static GrpcContracts.TickHistoryEntryDto Map(TickHistoryEntryDto value)
        => new()
        {
            Index = value.Index,
            InstructionAddress = (uint)value.InstructionAddress,
            Opcode = (uint)value.Opcode,
            A = (uint)value.A,
            X = (uint)value.X,
            Y = (uint)value.Y,
            S = (uint)value.S,
            P = (uint)value.P,
            Pc = (uint)value.Pc,
            WriteCount = value.WriteCount
        };

    public static GrpcContracts.SettingApplyDiagnosticDto Map(SettingApplyDiagnosticDto value)
        => new()
        {
            Setting = value.Setting,
            Scope = (GrpcContracts.SettingApplyScope)(int)value.Scope,
            AppliedLive = value.AppliedLive,
            RestartRequired = value.RestartRequired,
            Message = value.Message
        };

    public static GrpcContracts.SettingsResourceValidationDto Map(SettingsResourceValidationDto value)
        => new()
        {
            ResourceKey = value.ResourceKey,
            Kind = (GrpcContracts.SettingsResourceKind)(int)value.Kind,
            IsValid = value.IsValid,
            RestartRequired = value.RestartRequired,
            Message = value.Message
        };

    public static LimiterSettingsDto Map(GrpcContracts.LimiterSettingsDto value)
        => new(value.RatePercent, value.IsEnabled, DefaultIfBlank(value.PacingStrategy, new LimiterSettingsDto().PacingStrategy));

    public static DisplaySettingsDto Map(GrpcContracts.DisplaySettingsDto value)
    {
        var defaults = new DisplaySettingsDto();
        return new DisplaySettingsDto(
            DefaultIfBlank(value.Renderer, defaults.Renderer),
            DefaultIfBlank(value.Palette, defaults.Palette),
            value.ShowBorder,
            value.MaintainAspectRatio,
            DefaultIfBlank(value.Scale, defaults.Scale),
            DefaultIfBlank(value.CropMode, defaults.CropMode),
            DefaultIfBlank(value.AspectMode, defaults.AspectMode));
    }

    public static InputSettingsDto Map(GrpcContracts.InputSettingsDto value)
    {
        var defaults = new InputSettingsDto();
        return new InputSettingsDto(
            DefaultIfBlank(value.KeyboardMapId, defaults.KeyboardMapId),
            (InputPort)(int)value.PrimaryJoystickPort,
            value.SwapJoystickPorts,
            DefaultIfBlank(value.Mode, defaults.Mode));
    }

    public static AudioSettingsDto Map(GrpcContracts.AudioSettingsDto value)
        => new(DefaultIfBlank(value.Mode, new AudioSettingsDto().Mode));

    public static ResourceSettingsDto Map(GrpcContracts.ResourceSettingsDto value)
        => new(DefaultIfBlank(value.Mode, new ResourceSettingsDto().Mode));

    private static string DefaultIfBlank(string value, string fallback)
        => string.IsNullOrWhiteSpace(value) ? fallback : value;

    public static MediaSlot Map(GrpcContracts.MediaSlot slot) => slot switch
    {
        GrpcContracts.MediaSlot.Drive8 => MediaSlot.Drive8,
        GrpcContracts.MediaSlot.Drive9 => MediaSlot.Drive9,
        GrpcContracts.MediaSlot.Tape => MediaSlot.Tape,
        GrpcContracts.MediaSlot.Cartridge => MediaSlot.Cartridge,
        _ => MediaSlot.Drive8
    };

    private static GrpcContracts.MediaSlot Map(MediaSlot slot) => slot switch
    {
        MediaSlot.Drive8 => GrpcContracts.MediaSlot.Drive8,
        MediaSlot.Drive9 => GrpcContracts.MediaSlot.Drive9,
        MediaSlot.Tape => GrpcContracts.MediaSlot.Tape,
        MediaSlot.Cartridge => GrpcContracts.MediaSlot.Cartridge,
        _ => GrpcContracts.MediaSlot.Drive8
    };
}
