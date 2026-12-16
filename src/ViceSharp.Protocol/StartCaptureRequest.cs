namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record StartCaptureRequest(
    string SessionId,
    CaptureKind Kind,
    string TargetPath,
    string Format = "",
    IReadOnlyDictionary<string, string>? Options = null,
    bool CaptureMicrophone = false,
    string MicrophoneDevice = "",
    string MicrophoneInputFormat = "");
