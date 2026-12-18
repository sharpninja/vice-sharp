using System.Diagnostics;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>Mocks first: the adapter assertion discriminates before any process runs.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class BusAdapterContractTests
{
    [Theory]
    [MemberData(nameof(BusAdapterFixtures.Cases), MemberType = typeof(BusAdapterFixtures))]
    public void Correct_mock_passes_and_wrong_observations_are_rejected(string name)
    {
        var (c, e) = BusAdapterFixtures.Get(name);
        var probe = Substitute.For<BusAdapterFixtures.IBusAdapterProbe>();
        var good = new BusAdapterFixtures.AdapterObservation(e.ExitCodes[0], e.Stderr, e.Stdout ?? "measured");
        probe.Run(c).Returns(good);
        BusAdapterFixtures.AssertAdapter(probe, name);

        var nl = BusAdapterFixtures.Nl;
        var wrongs = new List<BusAdapterFixtures.AdapterObservation?>
        {
            null, good with { ExitCode = 71 }, good with { Stderr = (good.Stderr ?? "") + "x" },
        };
        if (name is not ("continue-both" or "resume-boundary")) wrongs.Add(good with { ExitCode = 0 });
        if (string.Equals(name, "resume-boundary", global::System.StringComparison.Ordinal))
        {
            // The pre-fix observation: the peek attributed to the cycle and the opcode fetch demoted to "extra".
            wrongs.Add(good with { Stderr = e.Stderr!
                .Replace($"VICE_BUS,preload,read,4660,145{nl}", "")
                .Replace($"VICE_BUS,access,read,4661,144,8{nl}", $"VICE_BUS,access,read,4661,144,8{nl}VICE_BUS,extra,read,4661,144{nl}")
                .Replace("PHI2,1,1,read,4661,144,0,0,8", "PHI2,1,1,read,4660,145,0,0,8") });
            wrongs.Add(good with { Stderr = e.Stderr!.Replace($"VICE_BUS,preload,read,4660,145{nl}", "") });
        }
        if (e.ForbiddenStdout is not null) wrongs.Add(good with { Stdout = $"init,0{nl}{e.ForbiddenStdout}{nl}" });
        if (e.Stderr is not null)
        {
            wrongs.Add(good with { Stderr = null });
            // Bus events after the gate record of their cycle are wrong: the host reads the record before permitting the next cycle.
            wrongs.Add(good with { Stderr = e.Stderr
                .Replace($"VICE_OBS,1,1,PHI2,1,1,read,4660,145,0,0,7{nl}VICE_GATE,7{nl}", $"VICE_OBS,1,1,PHI2,1,1,read,4660,145,0,0,7{nl}")
                .Replace($"VICE_BUS,access,read,4660,145,7{nl}VICE_BUS,cycle,7{nl}", $"VICE_GATE,7{nl}VICE_BUS,access,read,4660,145,7{nl}VICE_BUS,cycle,7{nl}") });
            // The VICE_OBS pair must precede the gate record and carry the cycle's access; dropped or guessed is wrong.
            wrongs.Add(good with { Stderr = e.Stderr.Replace($"VICE_OBS,1,1,PHI2,1,1,read,4660,145,0,0,7{nl}VICE_GATE,7{nl}", $"VICE_GATE,7{nl}VICE_OBS,1,1,PHI2,1,1,read,4660,145,0,0,7{nl}") });
            wrongs.Add(good with { Stderr = e.Stderr.Replace($"VICE_OBS,1,0,PHI1,0,1,idle,0,,0,0,7{nl}", "") });
            wrongs.Add(good with { Stderr = e.Stderr.Replace($"VICE_OBS,1,0,PHI1,0,1,idle,0,,0,0,7{nl}", $"VICE_OBS,1,0,PHI1,0,1,idle,0,0,0,0,7{nl}") });
            // Dropped access, dropped cycle, dropped repatch.
            wrongs.Add(good with { Stderr = e.Stderr.Replace($"VICE_BUS,access,read,4660,145,7{nl}", "") });
            wrongs.Add(good with { Stderr = e.Stderr.Replace($"VICE_BUS,cycle,7{nl}", "") });
            wrongs.Add(good with { Stderr = e.Stderr.Replace($"VICE_BUS,repatch,514,1{nl}", "") });
            // CRLF where the platform writes LF (or doubled line ends) is a framing fault.
            wrongs.Add(good with { Stderr = e.Stderr.Replace("\r\n", "\n").Replace("\n", "\r\n\r\n") });
        }
        if (e.Stdout is not null) wrongs.Add(good with { Stdout = e.Stdout + "NATIVE_AFTER,9" + nl });
        foreach (var wrong in wrongs)
        {
            probe.Run(c).Returns(wrong!);
            Assert.ThrowsAny<XunitException>(() => BusAdapterFixtures.AssertAdapter(probe, name));
        }
    }
}
