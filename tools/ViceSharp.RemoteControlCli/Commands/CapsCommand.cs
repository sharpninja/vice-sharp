using System.CommandLine;

namespace ViceSharp.RemoteControlCli.Commands;

/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal static class CapsCommand
{
    /// <summary>Builds the existing RemoteControl command with its original options and callback.</summary>
    /// <returns>The original command graph entry.</returns>
    /// <remarks>2026-12-13, FR-UISETTINGS-001/ac-01 and TEST-UISET-002/ac-inventory (existing driver context). Make the original captured asynchronous disposal explicit while preserving the typed session, callback, arguments, errors, I/O order and cleanup boundary. Analyzer-only equivalence; no acceptance change.</remarks>
    public static Command Create()
    {
        var command = new Command("caps", "Print RemoteControl capabilities.");
        command.SetAction(async (parse, ct) =>
        {
            var session = RemoteControlSession.Open(parse);
            await using var sessionDisposal = session.ConfigureAwait(true);
            var caps = await (session.Inner.GetCapabilitiesAsync(session.Token)).ConfigureAwait(true);
            Console.WriteLine("capabilities...");
            Console.WriteLine(
                $"protocol={caps.ProtocolVersion} identity={caps.AuthenticatedClientIdentity} " +
                $"snap={caps.SupportsTreeSnapshots} stream={caps.SupportsTreeStreaming} " +
                $"click={caps.SupportsClickInvocation} mutate={caps.SupportsPropertyMutation} " +
                $"frames={caps.SupportsFrameStreaming} input={caps.SupportsRemoteInput} logs={caps.SupportsLogStreaming}");
            return 0;
        });
        return command;
    }
}
