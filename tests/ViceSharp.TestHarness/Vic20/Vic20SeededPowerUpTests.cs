using System.Buffers.Binary;
using System.Security.Cryptography;
using Xunit;
using Xunit.Sdk;

namespace ViceSharp.TestHarness.Vic20;

/// <summary>
/// 2026-12-19, TR-DET-001/ac-vic20-seeded-power-up-ram and
/// TEST-VICE-001/ac-vic20-seeded-power-up-ram. Exercise xvic seed 1,
/// the power clock guard, and exact replay of the next fill.
/// </summary>
public sealed partial class Vic20SeededPowerUpTests
{
    private const ulong InitialContinuation = 8307664444608815332;
    private const ulong NextContinuation = 11435349442973640750;
    private const long InitialPowerClock = 6;
    private const long NextPowerClock = 100002;
    private const string InitialHash = "39138BC27B5A4707163AD83EA2D1B5E3643CC8CD22BB49A3C16434D0CEE9FA5B";
    private const string EditedHash = "0A96C9A2B744A529D05E39E159A33230E3B50A3CCB38F363EBE070203096ECC9";
    private const string NextHash = "E9D0A5934561183F24F73151FD228F3A68EF23C7295C925056B58EA9C04D3515";

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Full RAM and the captured source-stream continuation.</summary>
    private sealed record Image(byte[] Ram, ulong Seed, ulong State, long LastPowerClock);

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Observe each power or restore boundary and the real mapped read.</summary>
    private sealed record Run(string Model, Image Initial, Image SameClock, Image Next, Image Restored,
        Image Repeated, Image StockRestoreContext, (long Clock, ushort Address, byte Data) FirstRead);

    /// <summary>
    /// 2026-12-19, ac-vic20-seeded-power-up-ram. The compact fixture contains the
    /// native differences from the alternating lower-RAM pattern. It is not generated
    /// by the managed PCG or RAM fill algorithm.
    /// </summary>
    [Theory]
    [InlineData("vic20")]
    [InlineData("vic20ntsc")]
    public void Mock_checks_the_full_power_fill_and_stream_continuation(string model)
    {
        var initial = new Image(DecodePatches(ColdPatches), 1, InitialContinuation, InitialPowerClock);
        var edited = initial with { Ram = [.. initial.Ram] };
        edited.Ram[0x0338] = 0x45;
        var next = new Image(DecodePatches(NextPatches), 1, NextContinuation, NextPowerClock);
        var stock = next with { Ram = [.. initial.Ram] };
        var exact = new Run(model, initial, edited, next, edited, next, stock, (1129, 0x0338, 0xBF));
        AssertRun(model, exact);
        var wrong = initial with { Ram = [.. initial.Ram] };
        wrong.Ram[0x0338] = 0xFF;
        Reject(exact with { Initial = wrong });
        Reject(exact with { Initial = initial with { Seed = 2 } });
        Reject(exact with { Initial = initial with { State = 2266553100892826571 } });
        Reject(exact with { SameClock = initial });
        Reject(exact with { SameClock = edited with { State = NextContinuation } });
        Reject(exact with { Next = next with { LastPowerClock = InitialPowerClock } });
        Reject(exact with { Restored = edited with { State = NextContinuation } });
        Reject(exact with { Repeated = initial });
        Reject(exact with { StockRestoreContext = initial });
        Reject(exact with { StockRestoreContext = next });
        Reject(exact with { FirstRead = (1128, 0x0338, 0xBF) });
        Reject(exact with { FirstRead = (1129, 0x0338, 0xFF) });
        return;

        void Reject(Run incorrect) => Assert.ThrowsAny<XunitException>(() => AssertRun(model, incorrect));
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Share the native facts across the mock and managed bindings.</summary>
    private static void AssertRun(string model, Run run)
    {
        Assert.Equal(model, run.Model);
        AssertImage(run.Initial, InitialHash, InitialContinuation, InitialPowerClock);
        AssertImage(run.SameClock, EditedHash, InitialContinuation, InitialPowerClock);
        AssertImage(run.Next, NextHash, NextContinuation, NextPowerClock);
        AssertImage(run.Restored, EditedHash, InitialContinuation, InitialPowerClock);
        AssertImage(run.Repeated, NextHash, NextContinuation, NextPowerClock);
        AssertImage(run.StockRestoreContext, InitialHash, NextContinuation, NextPowerClock);
        Assert.Equal((1129L, (ushort)0x0338, (byte)0xBF), run.FirstRead);
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Check the exact physical image, seed, state, and power clock.</summary>
    private static void AssertImage(Image image, string hash, ulong state, long clock)
    {
        Assert.Equal(0x10000, image.Ram.Length);
        Assert.Equal(hash, Convert.ToHexString(SHA256.HashData(image.Ram)));
        Assert.Equal(1UL, image.Seed);
        Assert.Equal(state, image.State);
        Assert.Equal(clock, image.LastPowerClock);
    }

    /// <summary>2026-12-19, ac-vic20-seeded-power-up-ram. Apply native three-byte address/value patches to fixture RAM.</summary>
    private static byte[] DecodePatches(string patches)
    {
        var ram = new byte[0x10000];
        for (var address = 0; address < 0x8000; address += 2)
            ram[address] = 0xFF;
        var changes = Convert.FromBase64String(patches);
        for (var index = 0; index < changes.Length; index += 3)
            ram[BinaryPrimitives.ReadUInt16LittleEndian(changes.AsSpan(index, 2))] = changes[index + 2];
        return ram;
    }

    // Packed little-endian offset and observed byte. Source: both pinned xvic
    // models at clock 7 before the first fetch closes, and the next mem_powerup.
    private const string ColdPatches = "FwGANgHvbgH3qQEEtwGAjgL3zwICOAO/dQMQ+gP3MgTfTQYIpQZADgf+SQcQKwggSwgCewgIMgnfTQmAegn9vgnfCAr+MAr7" +
        "PAr7lQqA2woIBgvvGAv7WwsI1gz7Uw0E9g77Fw8CvQ8CiRAEIhF/bRECwhH9vBLfMhP+ZhPfWRQECBX+FBW/HBV/thW/3hX7" +
        "OBf+hBf9jxcgnBe/qhf3/RcEGBj9OxgBzRgIHRkQjRlA/BnvDBr3MRoIAxsIXhv3qBv7OxwIlBx/LR0ImB3+Qx4gtR5Ayx4Q" +
        "SR8QXSAIuiD+4yAQ/CH3ACL9ISJALyIC3yIBIyNAuiP90iO/tCT7wyRA5CTvJyVAJyYQ7SYIjycgKygECysQKysQaSuAtytA" +
        "0ytAMywEwCy/xywg0iy//Cz+2i3vKi77cy4g9C7v2y9A/y8gvTBAAzGA2DF/KzMCXzOA4TMgcjTf3jT+xzUIjTcC4TcCIzgI" +
        "NTgQeji/gDj9azmAczkEpDn7NDr9Ojr7HTsIUjx/gDz76j1/AD77ET6Aoz4IrD7v6D79Cj+/XD+/aEB/+UAgb0Egd0EB3UEC" +
        "E0MEhkP+kUOA50MC8EP+70QBp0Ug3EX7q0YB3Eb75UaAdEe/mUdA8UcQpkj+PEn3XUkgxUoI3Er99Ev7/Ev+SUwBQk3ftE37" +
        "SE7fCU8gHE/v708BQFD3t1AExVEg9VEIHFL+RlLfOlPvaFP9slP3KlX9nlX34FX7zlZ/AFf7CFfvmFd/s1cgcFj9/Vggi1kQ" +
        "uFnvuFr3GVsBQVsCElzfs1wQ5lzvCV0CFl37aV2AbV0ID14ItF5/5V4EWV8Ba2AgomB/PGH+RWEgZWIErWKAomP7zGPf1WNA" +
        "5WMQ9WNAAWUQl2Ygamf37Gf3eGj+Wmn9eGn3ZmrvCGz9Lmz+J20CSm3+Vm3+rW0Cy22AzG3+Pm7v3W4gN29ATm/feG/ff28I" +
        "gG/363BAtHH+wnH9F3IBxHL+kHP7T3QChHT+zXSAtHXffXYBT3cQcHfv3XiAIHv7lHv9y3sI1XsC/3wgIX0CT30gW32APH7v" +
        "JX8gcn+/dH/vwX9A";
    private const string NextPatches = "BgD7TQAEigB/2wAQVwIIWgJ/YwIgUAP7vAN/PgR/WQWAWwVAxQUBBAf3PweAVAd/VAjvvwkEngq/MQtAkQsQHA33Zg3vjA3+" +
        "OQ4QDRABOBB/axAIrxAQCBHvgREB+REBdxMQQRQCjBT9HxUgyBb+khf3BRgIoBi/0RgC5hj3LBn3nRkgoRkEKRoEyhvvLhz+" +
        "gRwCYB1/CR8CTCC/syAQAiF/NCG/QCLfkiL+aSNAHSRAdCX7uSYBdif9sCh/zSgELSmAfCn9qSogrSoILSsgYCvfsiu/OSwI" +
        "jiz7+Cy/Oi39QC39VS0B6y0gHC7+XS4Iji733S6A7i9/1jHv5TEB7DH7CjPvMzMCnTMEtDP3+TQQFjX3IDW/SjX+ezUECzcE" +
        "zjfvhjj3qzgQxTgQJTkgYzoghDz+Yz2Awz0E0T0BwD7+tT8Q/kH3OELfW0JApkL9qEK/60IgFEP9kkP7n0QQz0RA8ETf/UQI" +
        "DkX+F0UEKEX9QkX+gEXvKEZ/oEb+XEf+yEjvtEm/CUsISkt/GEzfQ0wgwUwQ9Ey/KE2/kU1AnU0BKE793U4gf0+Axk/fG1AQ" +
        "eVAQTlH751EIGlL7kFL7olLfo1Ig2lK/u1RA5VRA/1UCJVcEg1cI71cgUVgEU1gQuljv6FjvBFn3alm/I1pAi1oIr1ogzlr7" +
        "5Fr39lr7bVwgilzfJl3+XF/71F/+HGD+Y2BAeGDvXGG/mmH9cGJ/rGJ/A2OAnWMBnGT32GT3aWUIwWUg6WUg82UgTmb3WGb+" +
        "/Gbv/mb35Ge/EmjvKGj7y2gQU2kgs2kB4Grv8WoIKmz9OWwIKW2AgW0g720Qdm7+CG/3gHDvs3AEQHH3YHH7oXGA8nG/e3IB" +
        "gXIQGnPfpnTfqnT7fnXvrnX97nX9j3YgsHb3Fnd/n3cIXHj933gEBXkCFHu/dHu/ZnzvkHy/Mn2/Nn33Mn7fc34E6X4g";
}
