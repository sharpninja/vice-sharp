namespace ViceSharp.Abstractions;

/// <summary>
/// 2026-11-28: TR-APP-EXCEPTION-002/isolate-before-resume commits prepared
/// machine input only while its owning session accepts it.
/// </summary>
/// <remarks>Resolve input and acquire device locks before invoking this delegate.</remarks>
public delegate bool CommitMachineInput(Func<bool> mutation);
