using System.CommandLine;

namespace ViceSharp.RemoteControlCli.Commands;

/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal static class ClickCommand
{
    /// <summary>Builds the existing RemoteControl command with its original options and callback.</summary>
    /// <returns>The original command graph entry.</returns>
    /// <remarks>2026-12-13, FR-UISETTINGS-001/ac-01 and TEST-UISET-002/ac-inventory (existing driver context). Make the original captured asynchronous disposal explicit while preserving the typed session, callback, arguments, errors, I/O order and cleanup boundary. Analyzer-only equivalence; no acceptance change.</remarks>
    public static Command Create()
    {
        var command = new Command("click", "Click a control by AutomationId or node id.");
        command.Options.Add(RemoteControlCommandFactory.IdOption);
        command.SetAction(async (parse, ct) =>
        {
            var session = RemoteControlSession.Open(parse);
            await using var sessionDisposal = session.ConfigureAwait(true);
            await (DumpCommand.WriteCapabilitiesAsync(session)).ConfigureAwait(true);
            var snapshot = await (session.Inner.GetSnapshotAsync(session.Token)).ConfigureAwait(true);
            var id = parse.GetValue(RemoteControlCommandFactory.IdOption) ?? "";
            var found = snapshot.Nodes.FirstOrDefault(n =>
                string.Equals(n.Id, id, StringComparison.Ordinal) || string.Equals(n.AutomationId, id, StringComparison.Ordinal));
            if (found is null)
            {
                Console.Error.WriteLine($"NO_MATCH:{id}");
                return 3;
            }

            Console.WriteLine($"CLICK {found.Id} auto={found.AutomationName} type={found.TypeName}");
            var result = await (session.Inner.InvokeClickAsync(found.Id, session.Token)).ConfigureAwait(true);
            Console.WriteLine($"ok={result.Succeeded} message={result.Message}");
            return result.Succeeded ? 0 : 4;
        });
        return command;
    }
}
