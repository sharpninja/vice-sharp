using ViceSharp.Abstractions;
using Xunit;
using Xunit.Sdk;
using static ViceSharp.TestHarness.C64ObserverAccess;

namespace ViceSharp.TestHarness;

/// <summary>
/// 2026-11-24, FR-CPU-002, TR-CYCLE-001 ac-02/ac-04 and TEST-VICE-001 ac-04.
/// Pin the x64sc JSR bus sequence before and during a VIC-II badline.
/// Pinned VICE cc67418cba58e71d8e70fd353e9de47199ad2075, 6510dtvcore.c JSR().
/// </summary>
public sealed class C64JsrBusContractTests
{
    private const string Uncontended = """
        VICE_OBS,1,57,PHI2,1,1,read,32790,32,0,0,35
        VICE_OBS,1,59,PHI2,1,1,read,32791,0,0,0,36
        VICE_OBS,1,61,PHI2,1,1,dummy,505,90,0,0,37
        VICE_OBS,1,63,PHI2,1,1,write,505,128,0,0,38
        VICE_OBS,1,65,PHI2,1,1,write,504,24,0,0,39
        VICE_OBS,1,67,PHI2,1,1,read,32792,144,0,0,40
        VICE_OBS,1,69,PHI2,1,1,read,36864,169,0,0,41
        """;

    private const string HeldHighOperand = """
        VICE_OBS,1,6427,PHI2,1,1,read,34383,32,0,0,3220
        VICE_OBS,1,6429,PHI2,1,1,read,34384,0,0,0,3221
        VICE_OBS,1,6431,PHI2,1,1,dummy,505,90,0,0,3222
        VICE_OBS,1,6433,PHI2,1,1,write,505,134,0,0,3223
        VICE_OBS,1,6435,PHI2,1,0,write,504,81,0,0,3224
        VICE_OBS,1,6437,PHI2,1,0,idle,0,,0,1,3225
        VICE_OBS,1,6439,PHI2,1,0,idle,0,,0,1,3226
        VICE_OBS,1,6441,PHI2,0,0,idle,0,,0,1,3227
        VICE_OBS,1,6443,PHI2,0,0,idle,0,,0,1,3228
        VICE_OBS,1,6445,PHI2,0,0,idle,0,,0,1,3229
        VICE_OBS,1,6447,PHI2,0,0,idle,0,,0,1,3230
        VICE_OBS,1,6449,PHI2,0,0,idle,0,,0,1,3231
        VICE_OBS,1,6451,PHI2,0,0,idle,0,,0,1,3232
        VICE_OBS,1,6453,PHI2,0,0,idle,0,,0,1,3233
        VICE_OBS,1,6455,PHI2,0,0,idle,0,,0,1,3234
        VICE_OBS,1,6457,PHI2,0,0,idle,0,,0,1,3235
        VICE_OBS,1,6459,PHI2,0,0,idle,0,,0,1,3236
        VICE_OBS,1,6461,PHI2,0,0,idle,0,,0,1,3237
        VICE_OBS,1,6463,PHI2,0,0,idle,0,,0,1,3238
        VICE_OBS,1,6465,PHI2,0,0,idle,0,,0,1,3239
        VICE_OBS,1,6467,PHI2,0,0,idle,0,,0,1,3240
        VICE_OBS,1,6469,PHI2,0,0,idle,0,,0,1,3241
        VICE_OBS,1,6471,PHI2,0,0,idle,0,,0,1,3242
        VICE_OBS,1,6473,PHI2,0,0,idle,0,,0,1,3243
        VICE_OBS,1,6475,PHI2,0,0,idle,0,,0,1,3244
        VICE_OBS,1,6477,PHI2,0,0,idle,0,,0,1,3245
        VICE_OBS,1,6479,PHI2,0,0,idle,0,,0,1,3246
        VICE_OBS,1,6481,PHI2,0,0,idle,0,,0,1,3247
        VICE_OBS,1,6483,PHI2,0,0,idle,0,,0,1,3248
        VICE_OBS,1,6485,PHI2,0,0,idle,0,,0,1,3249
        VICE_OBS,1,6487,PHI2,0,0,idle,0,,0,1,3250
        VICE_OBS,1,6489,PHI2,0,0,idle,0,,0,1,3251
        VICE_OBS,1,6491,PHI2,0,0,idle,0,,0,1,3252
        VICE_OBS,1,6493,PHI2,0,0,idle,0,,0,1,3253
        VICE_OBS,1,6495,PHI2,0,0,idle,0,,0,1,3254
        VICE_OBS,1,6497,PHI2,0,0,idle,0,,0,1,3255
        VICE_OBS,1,6499,PHI2,0,0,idle,0,,0,1,3256
        VICE_OBS,1,6501,PHI2,0,0,idle,0,,0,1,3257
        VICE_OBS,1,6503,PHI2,0,0,idle,0,,0,1,3258
        VICE_OBS,1,6505,PHI2,0,0,idle,0,,0,1,3259
        VICE_OBS,1,6507,PHI2,0,0,idle,0,,0,1,3260
        VICE_OBS,1,6509,PHI2,0,0,idle,0,,0,1,3261
        VICE_OBS,1,6511,PHI2,0,0,idle,0,,0,1,3262
        VICE_OBS,1,6513,PHI2,0,0,idle,0,,0,1,3263
        VICE_OBS,1,6515,PHI2,0,0,idle,0,,0,1,3264
        VICE_OBS,1,6517,PHI2,0,0,idle,0,,0,1,3265
        VICE_OBS,1,6519,PHI2,0,0,idle,0,,0,1,3266
        VICE_OBS,1,6521,PHI2,1,1,idle,0,,0,1,3267
        VICE_OBS,1,6523,PHI2,1,1,read,34385,144,0,0,3268
        VICE_OBS,1,6525,PHI2,1,1,read,36864,169,0,0,3269
        """;

    /// <summary>
    /// 2026-11-24, TR-CYCLE-001 ac-02/ac-04.
    /// Use case: Execute JSR before DMA and while a badline holds its high operand.
    /// Acceptance: The access, phase and arbitration clocks match the pinned observations.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Jsr_assertions_detect_incorrect_stack_and_operand_transfers(bool held)
    {
        var records = (held ? HeldHighOperand : Uncontended).Split('\n').Select(line =>
        {
            var decoded = LockstepValidator.DecodeC64ObserverLine(line.TrimEnd('\r') + "\n");
            Assert.Null(decoded.Error);
            return Assert.NotNull(decoded.Record);
        }).ToArray();
        AssertJsrWindow(held, records);

        Assert.ThrowsAny<XunitException>(() => AssertJsrWindow(held, records.Where((_, index) => index != 2).ToArray()));
        Reject(1, row => row with { Access = Idle, Address = 0, Data = null });
        Reject(2, row => row with { Access = Read });
        Reject(2, row => row with { Phase = ClockPhase.Phi1 });
        Reject(3, row => row with { HalfCycle = row.HalfCycle - 2 });
        Reject(3, row => row with { Data = records[4].Data });
        Reject(4, row => row with { Aec = false });
        Reject(records.Length - 1, row => row with { Address = 0x9001 });
        if (held)
        {
            Reject(4, row => row with { Ba = true });
            Reject(5, row => row with { Stolen = false });
            Reject(20, row => row with { Data = 0 });
            Reject(records.Length - 3, row => row with { Access = Read, Address = 0x8651, Data = 0x90, Stolen = false });
        }

        void Reject(int index, Func<C64ObserverRecord, C64ObserverRecord> change)
        {
            var wrong = (C64ObserverRecord[])records.Clone();
            wrong[index] = change(wrong[index]);
            Assert.ThrowsAny<XunitException>(() => AssertJsrWindow(held, wrong));
        }
    }

    private static void AssertJsrWindow(bool held, C64ObserverRecord[] actual)
    {
        var expected = ExpectedWindow(held).ToArray();
        Assert.Equal(expected.Length, actual.Length);
        for (var index = 0; index < expected.Length; index++)
            Assert.Equal(expected[index], actual[index]);
    }

    private static IEnumerable<C64ObserverRecord> ExpectedWindow(bool held)
    {
        var opcode = held ? 0x864F : 0x8016;
        var first = held ? 3220 : 35;
        var last = held ? 3269 : 41;
        var returnAddress = opcode + 2;
        yield return Observe(first, Read, (ushort)opcode, 0x20);
        yield return Observe(first + 1, Read, (ushort)(opcode + 1), 0x00);
        yield return Observe(first + 2, Dummy, 0x01F9, 0x5A);
        yield return Observe(first + 3, Write, 0x01F9, (byte)(returnAddress >> 8));
        yield return Observe(first + 4, Write, 0x01F8, (byte)returnAddress, ba: !held);
        if (held)
        {
            for (var clock = 3225; clock <= 3267; clock++)
                yield return Observe(clock, Idle, 0, null, ba: clock == 3267,
                    aec: clock is 3225 or 3226 or 3267, stolen: true);
        }
        yield return Observe(last - 1, Read, (ushort)returnAddress, 0x90);
        yield return Observe(last, Read, 0x9000, 0xA9);
    }

    private static C64ObserverRecord Observe(int clock, C64ObserverAccess access, ushort address, byte? data,
        bool ba = true, bool aec = true, bool stolen = false) =>
        new((2L * (clock - 7)) + 1, ClockPhase.Phi2, aec, ba, access, address, data, 0, stolen, (ulong)clock);
}
