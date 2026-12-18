namespace ViceSharp.Protocol;

/// <summary>One selectable video-recording driver and the codecs it offers (x64sc parity).</summary>
/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record CaptureVideoFormatDto(
    string Id,
    string Container,
    IReadOnlyList<string> VideoCodecs,
    IReadOnlyList<string> AudioCodecs,
    bool RequiresFfmpeg,
    bool SupportsMicrophone = false);
