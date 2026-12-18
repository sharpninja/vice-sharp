using System.Diagnostics;
using NSubstitute;
using Xunit.Sdk;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>Mocks first: the real-stdio assertion discriminates before any process runs.</summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
public sealed class RealStdioContractTests
{
    [Theory]
    [MemberData(nameof(RealStdioFixtures.Cases), MemberType = typeof(RealStdioFixtures))]
    public void Correct_mock_passes_and_wrong_observations_are_rejected(string name)
    {
        var (c, e) = RealStdioFixtures.Get(name);
        var probe = Substitute.For<RealStdioFixtures.IRealStdioProbe>();
        foreach (var code in e.ExitCodes)
        {
            var ok = new RealStdioFixtures.RealObservation(code, e.Stderr, e.Stdout ?? "measured");
            probe.Run(c).Returns(ok);
            RealStdioFixtures.AssertReal(probe, name);
        }
        var good = new RealStdioFixtures.RealObservation(e.ExitCodes[0], e.Stderr, e.Stdout ?? "measured");

        var wrongs = new List<RealStdioFixtures.RealObservation?>
        {
            null, good with { ExitCode = 0 }, good with { ExitCode = 71 }, good with { Stderr = (good.Stderr ?? "") + "x" },
        };
        if (string.Equals(name, "continue-both", global::System.StringComparison.Ordinal)) wrongs.Remove(wrongs[1]);
        if (e.ForbiddenStdout is not null) wrongs.Add(good with { Stdout = $"NATIVE_BEFORE{RealStdioFixtures.Nl}NATIVE_AFTER,7{RealStdioFixtures.Nl}" });
        if (e.Stderr is not null)
        {
            wrongs.Add(good with { Stderr = null });
            wrongs.Add(good with { Stderr = e.Stderr.Replace("\r\n", "\n").Replace("\n", "\r\n\r\n") });
            wrongs.Add(good with { Stderr = e.Stderr[..e.Stderr.LastIndexOf("VICE_GATE", StringComparison.Ordinal)] });
        }
        if (e.Stdout is not null) wrongs.Add(good with { Stdout = e.Stdout + "NATIVE_AFTER,9" + RealStdioFixtures.Nl });
        foreach (var wrong in wrongs)
        {
            probe.Run(c).Returns(wrong!);
            Assert.ThrowsAny<XunitException>(() => RealStdioFixtures.AssertReal(probe, name));
        }
    }
}
