namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public sealed record RpcStatus(RpcStatusCode Code, string Message)
{
    public bool IsSuccess => Code == RpcStatusCode.Ok;

    public static RpcStatus Ok() => new(RpcStatusCode.Ok, string.Empty);

    public static RpcStatus InvalidArgument(string message) => new(RpcStatusCode.InvalidArgument, message);

    public static RpcStatus NotFound(string message) => new(RpcStatusCode.NotFound, message);

    public static RpcStatus FailedPrecondition(string message) => new(RpcStatusCode.FailedPrecondition, message);

    public static RpcStatus Unavailable(string message) => new(RpcStatusCode.Unavailable, message);

    public static RpcStatus NotImplemented(string message) => new(RpcStatusCode.NotImplemented, message);
}
