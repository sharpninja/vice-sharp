using System.CommandLine;

namespace ViceSharp.RemoteControlCli.Commands;

/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
internal static class FrameCommand
{
    /// <summary>Builds the existing RemoteControl command with its original options and callback.</summary>
    /// <returns>The original command graph entry.</returns>
    /// <remarks>2026-12-13, FR-UISETTINGS-001/ac-01 and TEST-UISET-002/ac-inventory (existing driver context). Make the original captured asynchronous disposal and enumeration explicit while preserving the typed session, callback, arguments, errors, I/O order and cleanup boundary. Analyzer-only equivalence; no acceptance change.</remarks>
    public static Command Create()
    {
        var command = new Command("frame", "Capture one RemoteControl PNG frame.");
        command.Options.Add(RemoteControlCommandFactory.OutOption);
        command.SetAction(async (parse, ct) =>
        {
            var session = RemoteControlSession.Open(parse);
            await using var sessionDisposal = session.ConfigureAwait(true);
            await (DumpCommand.WriteCapabilitiesAsync(session)).ConfigureAwait(true);
            var path = parse.GetValue(RemoteControlCommandFactory.OutOption)
                ?? Path.Combine(Environment.CurrentDirectory, "remote-frame.png");
            Console.WriteLine("watch-frames...");
            await foreach (var frame in session.Inner.WatchFramesAsync(session.Token).ConfigureAwait(true))
            {
                await (File.WriteAllBytesAsync(path, frame.Png.ToByteArray(), session.Token)).ConfigureAwait(true);
                Console.WriteLine(
                    $"frame seq={frame.Sequence} px={frame.PixelWidth}x{frame.PixelHeight} root={frame.RootWidth}x{frame.RootHeight} scale={frame.RenderScale} path={path} bytes={frame.Png.Length}");
                return 0;
            }

            Console.Error.WriteLine("NO_FRAME");
            return 5;
        });
        return command;
    }
}
