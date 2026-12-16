using System.CommandLine;
using Avalonia.RemoteControl.Protocol.V1;

namespace ViceSharp.RemoteControlCli.Commands;

/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal static class SetCommand
{
    /// <summary>Builds the existing RemoteControl command with its original options and callback.</summary>
    /// <returns>The original command graph entry.</returns>
    /// <remarks>2026-12-13, FR-UISETTINGS-001/ac-01 and TEST-UISET-002/ac-inventory (existing driver context). Make the original captured asynchronous disposal explicit while preserving the typed session, callback, arguments, errors, I/O order and cleanup boundary. Analyzer-only equivalence; no acceptance change.</remarks>
    public static Command Create()
    {
        var command = new Command("set", "Set a control property by AutomationId or match.");
        command.Options.Add(RemoteControlCommandFactory.MatchOption);
        command.Options.Add(RemoteControlCommandFactory.PropertyOption);
        command.Options.Add(RemoteControlCommandFactory.ValueOption);
        command.SetAction(async (parse, ct) =>
        {
            var session = RemoteControlSession.Open(parse);
            await using var sessionDisposal = session.ConfigureAwait(true);
            await (DumpCommand.WriteCapabilitiesAsync(session)).ConfigureAwait(true);
            var snapshot = await (session.Inner.GetSnapshotAsync(session.Token)).ConfigureAwait(true);
            var match = parse.GetValue(RemoteControlCommandFactory.MatchOption) ?? "";
            var propertyName = parse.GetValue(RemoteControlCommandFactory.PropertyOption) ?? "Text";
            var propertyValue = parse.GetValue(RemoteControlCommandFactory.ValueOption) ?? "";
            var found = Find(snapshot.Nodes, match);
            if (found is null)
            {
                Console.Error.WriteLine($"NO_MATCH:{match}");
                return 3;
            }

            Console.WriteLine($"SET {found.Id} {propertyName}={propertyValue} type={found.TypeName}");
            var result = await (session.Inner.SetPropertyAsync(found.Id, propertyName, propertyValue, session.Token)).ConfigureAwait(true);
            Console.WriteLine($"ok={result.Succeeded} message={result.Message}");
            return result.Succeeded ? 0 : 4;
        });
        return command;
    }

    internal static TreeNode? Find(IEnumerable<TreeNode> nodes, string match)
    {
        return nodes.FirstOrDefault(n =>
            string.Equals(n.Id, match, StringComparison.Ordinal)
            || string.Equals(n.AutomationId, match, StringComparison.Ordinal)
            || n.AutomationName.Contains(match, StringComparison.OrdinalIgnoreCase)
            || n.Name.Contains(match, StringComparison.OrdinalIgnoreCase)
            || n.Properties.Any(p =>
                (p.Name is "Text" or "Watermark" or "Name") &&
                p.Value.Contains(match, StringComparison.OrdinalIgnoreCase)));
    }
}
