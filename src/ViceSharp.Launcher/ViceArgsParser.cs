namespace ViceSharp.Launcher;

/// <summary>
/// Parses VICE-compatible command-line argument arrays into a
/// <see cref="ViceArgs"/> bundle. Mirrors VICE 3.x flag conventions for
/// the subset of flags the current ViceSharp substrate consumes:
///
///   -8 path                attach D64 to drive 8
///   -9 path                attach D64 to drive 9
///   -cart path             attach cartridge image
///   +truedrive             enable true-drive emulation
///   -truedrive             disable true-drive emulation
///   --machine-yaml path    explicit machine topology YAML
///   -m path                short form of --machine-yaml
///   --cycles N             cycle budget for the run
///   -v / --verbose         verbose output
///   --help / -h / -?       show help
///   -debugcart / +debugcart   enable / disable debugcart (ARCH-TESTBENCH-001 / CLI-LAUNCHER-001 / FR-CFG-005 AC6)
///   --limitcycles / -limitcycles N   (ARCH-TESTBENCH-001 / CLI-LAUNCHER-001 / FR-CFG-005 AC7)
///   trailing *.prg or -autostart   (ARCH-TESTBENCH-001 / CLI-LAUNCHER-001 / FR-CFG-005 AC8)
///
/// VICE sources: debugcart.c (regression $D7FF signaling), autostart/mon_file.c,
/// vice.texi, testbench harness patterns ("x64sc -debugcart -limitcycles 100000000 program.prg").
///
/// Unknown flags are collected into <see cref="ViceArgs.Unknown"/> rather
/// than thrown - VICE itself is lenient about unrecognised flags.
/// </summary>
/// <remarks>2026-12-12: Preserve behavior while making analyzer metadata explicit. Context: FR-CFG-001/ac-02. Retain public contracts, comparison/culture semantics and execution order; factor methods and separate type declarations without changing their data.</remarks>
public static class ViceArgsParser
{
    public static ViceArgs Parse(string binaryName, string[] args)
    {
        ArgumentNullException.ThrowIfNull(binaryName);
        ArgumentNullException.ThrowIfNull(args);

        ParseState state = default;
        var unknown = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            ParseArgument(args, ref i, ref state, unknown);
        }

        return new ViceArgs
        {
            BinaryName = NormalizeBinaryName(binaryName),
            Drive8Image = state.Drive8,
            Drive9Image = state.Drive9,
            CartridgeImage = state.Cart,
            TrueDrive = state.TrueDrive,
            MachineYamlPath = state.MachineYaml,
            Cycles = state.Cycles,
            // ARCH-TESTBENCH-001 etc: wire the three testbench flags (minimal addition only for this gated slice)
            DebugCart = state.DebugCart,
            LimitCycles = state.LimitCycles,
            AutostartPrg = state.AutostartPrg,
            Verbose = state.Verbose,
            ShowHelp = state.Help,
            Unknown = unknown,
        };
    }

    /// <summary>Consumes one option, preserving argument order and missing-value handling.</summary>
    private static void ParseArgument(string[] args, ref int i, ref ParseState state, List<string> unknown)
    {
        var a = args[i];
        switch (a)
        {
            case "-8":
                state.Drive8 = TakeArgument(args, ref i);
                break;
            case "-9":
                state.Drive9 = TakeArgument(args, ref i);
                break;
            case "-cart":
                state.Cart = TakeArgument(args, ref i);
                break;
            case "+truedrive":
                state.TrueDrive = true;
                break;
            case "-truedrive":
                state.TrueDrive = false;
                break;
            case "--machine-yaml":
            case "-m":
                state.MachineYaml = TakeArgument(args, ref i);
                break;
            case "--cycles":
                ParseNumericArgument(args, ref i, ref state.Cycles, unknown, "--cycles (non-numeric)");
                break;
            case "-v":
            case "--verbose":
                state.Verbose = true;
                break;
            case "--help":
            case "-h":
            case "-?":
                state.Help = true;
                break;
            // ARCH-TESTBENCH-001 / CLI-LAUNCHER-001 / FR-CFG-005 AC6: -debugcart enables, +debugcart disables.
            // (enables $D7FF result writes for automatic regression test harness signaling per debugcart.c)
            case "-debugcart":
                state.DebugCart = true;
                break;
            case "+debugcart":
                state.DebugCart = false;
                break;
            // ARCH-TESTBENCH-001 / CLI-LAUNCHER-001 / FR-CFG-005 AC7: limitcycles (testbench bounded execution)
            case "--limitcycles":
            case "-limitcycles":
                ParseNumericArgument(args, ref i, ref state.LimitCycles, unknown, "--limitcycles (non-numeric)");
                break;
            // ARCH-TESTBENCH-001 / CLI-LAUNCHER-001 / FR-CFG-005 AC8: basic -autostart for prg
            case "-autostart":
                state.AutostartPrg = TakeArgument(args, ref i);
                break;
            default:
                ParseInlineArgument(a, ref state, unknown);
                break;
        }
    }


    /// <summary>Resolves inline and positional forms with the original precedence.</summary>
    private static void ParseInlineArgument(string a, ref ParseState state, List<string> unknown)
    {
        if (a.StartsWith("--machine-yaml=", StringComparison.Ordinal))
            state.MachineYaml = a["--machine-yaml=".Length..];
        else if (a.StartsWith("--cycles=", StringComparison.Ordinal) && long.TryParse(a["--cycles=".Length..], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.CurrentCulture, out var nv))
            state.Cycles = nv;
        // AC7 = form for consistency with cycles
        else if (a.StartsWith("--limitcycles=", StringComparison.Ordinal) && long.TryParse(a["--limitcycles=".Length..], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.CurrentCulture, out var lcv))
            state.LimitCycles = lcv;
        // AC8 / AC6-8: trailing .prg positional (classic VICE "x64sc ... testcase.prg" autostart)
        // or any bare *.prg arg; do not treat as unknown (testbench recognition gate)
        else if (a.EndsWith(".prg", StringComparison.OrdinalIgnoreCase))
            state.AutostartPrg = a;
        else
            unknown.Add(a);
    }


    /// <summary>Updates a numeric option only on success, retaining the original error message.</summary>
    private static void ParseNumericArgument(string[] args, ref int i, ref long? target, List<string> unknown, string error)
    {
        if (long.TryParse(TakeArgument(args, ref i), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.CurrentCulture, out long value))
            target = value;
        else
            unknown.Add(error);
    }

    /// <summary>Consumes a following value only when one is present.</summary>
    private static string? TakeArgument(string[] args, ref int i) =>
        i + 1 < args.Length ? args[++i] : null;

    /// <summary>Holds parser locals without allocating an additional object.</summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct ParseState
    {
        public string? Drive8;
        public string? Drive9;
        public string? Cart;
        public bool? TrueDrive;
        public string? MachineYaml;
        public long? Cycles;
        public bool Verbose;
        public bool Help;
        // ARCH-TESTBENCH-001 / CLI-LAUNCHER-001 / FR-CFG-005 AC6-8: testbench flags for gated recognition
        // (prevents landing in Unknown for harness invocations using debug cart + bounded cycles + prg autostart)
        public bool? DebugCart;
        public long? LimitCycles;
        public string? AutostartPrg;
    }

    /// <summary>
    /// Returns a usage/help text string listing all recognized flags.
    /// VICE convention: help is printed when --help / -h / -? is present.
    /// CLI-LAUNCHER-001 / FR-CFG-005.
    /// </summary>
    public static string GetHelpText() =>
        """
        ViceSharp - VICE-compatible C64 substrate

        Usage: x64sc [options] [program.prg]

          -8 path             Attach disk image to drive 8
          -9 path             Attach disk image to drive 9
          -cart path          Attach cartridge image
          +truedrive          Enable true-drive emulation
          -truedrive          Disable true-drive emulation
          --machine-yaml path Machine topology YAML file (-m path)
          --cycles N          Cycle budget for the run
          -v / --verbose      Verbose output
          --help / -h / -?    Show this help text
          -debugcart          Enable debug cartridge device ($D7FF signaling)
          +debugcart          Disable debug cartridge device
          --limitcycles N     Bounded execution cycle limit (testbench)
          -autostart path     Autostart PRG/SID/T64 file
          [program.prg]       Positional PRG autostart (testbench style)
        """;

    private static string NormalizeBinaryName(string name)
    {
        var trimmed = Path.GetFileNameWithoutExtension(name).ToLowerInvariant();
        return trimmed;
    }
}
