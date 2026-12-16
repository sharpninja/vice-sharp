using System.Diagnostics;

namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Native-free C fixture build/run helper shared by wrapper and gate contracts. On Windows every compile runs
/// inside the MSYS2 MINGW64 login shell (Payton directive 2026-10-20T08:07, "always use msys to compile native
/// VICE code", extended to fixtures at 08:14); on Linux the system compiler runs directly. The resolved compiler
/// and MSYSTEM are recorded in compile.log so a receipt can prove where the build ran.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
internal sealed partial class CompiledCFixture
{
    /// <summary>A process invocation: executable, ordered arguments, extra environment, and a label for the log.</summary>
    internal sealed record Invocation(string FileName, string[] ArgumentList, IReadOnlyDictionary<string, string> Environment, string Description);

    /// <summary>Pure: builds the compile invocation for the platform without starting anything.</summary>
    internal static Invocation BuildCompileInvocation(bool isWindows, string msysRoot, string linuxCompiler, string[] compilerArguments)
    {
        if (!isWindows)
            return new(linuxCompiler, compilerArguments, new Dictionary<string, string>(global::System.StringComparer.Ordinal), linuxCompiler);
        // Lab rule (Payton 2026-10-20T08:19): forward slashes on Windows, for the shell path and every path argument.
        const string script = "printf 'resolved compiler: %s\\nMSYSTEM=%s\\n' \"$(command -v gcc)\" \"$MSYSTEM\"; exec gcc \"$@\"";
        return new(msysRoot.Replace('\\', '/').TrimEnd('/') + '/' + "usr/bin/bash.exe",
            ["-lc", script, "bash", .. compilerArguments.Select(a => a.Replace('\\', '/'))],
            new Dictionary<string, string>(global::System.StringComparer.Ordinal) { ["MSYSTEM"] = "MINGW64", ["CHERE_INVOKING"] = "1", ["MSYS2_PATH_TYPE"] = "minimal" },
            "MSYS2 MINGW64 gcc");
    }
}
