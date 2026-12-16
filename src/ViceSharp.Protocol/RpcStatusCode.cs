namespace ViceSharp.Protocol;

/// <remarks>2026-12-12: Declaration copied from ProtocolContracts.cs for required analyzer file naming. Existing API and requirement documentation are preserved.</remarks>
public enum RpcStatusCode
{
    Ok = 0,
    InvalidArgument = 1,
    NotFound = 2,
    FailedPrecondition = 3,
    Unavailable = 4,
    Internal = 5,
    NotImplemented = 6
}
