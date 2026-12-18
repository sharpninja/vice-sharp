namespace ViceSharp.NativeClockProbe.Tests;

/// <summary>
/// Payton directive 2026-10-20T08:07 ("You should always use msys to compile native VICE code"), extended to the
/// test fixtures at 08:14 ("Fixtures too"). On Windows every fixture compile runs inside the MSYS2 MINGW64 login
/// shell, with the compiler arguments passed through "$@" unchanged and the resolved compiler recorded; on Linux
/// the system compiler runs directly. Pure construction of the process invocation, tested on both branches.
/// </summary>
/// <remarks>2026-12-12: Analyzer-only maintenance preserves existing behavior, fixture data, and requirement mappings.</remarks>
/// <remarks>2026-12-13: Preserve the existing canonical requirement context and case assertions while separating isolated unit contracts from actual compiler, process and filesystem integration under the operator path correction.</remarks>
public sealed class CompiledCFixtureInvocationTests
{
    private static readonly string[] Arguments = ["-std=c11", "-Wall", "-c", @"work\a b\x.c", "-o", @"work\a b\x.o"];

    [Fact]
    public void Windows_compiles_inside_the_msys2_mingw64_login_shell_and_passes_arguments_unchanged()
    {
        var inv = CompiledCFixture.BuildCompileInvocation(isWindows: true, msysRoot: @"tools\msys64", linuxCompiler: "toolchain/gcc", Arguments);
        // Lab rule (Payton 2026-10-20T08:19): forward slashes on Windows, for the shell path and every path argument.
        Assert.Equal("tools/msys64/usr/bin/bash.exe", inv.FileName);
        Assert.Equal("-lc", inv.ArgumentList[0]);
        Assert.Contains("command -v gcc", inv.ArgumentList[1]);
        Assert.Contains("MSYSTEM", inv.ArgumentList[1]);
        Assert.EndsWith("exec gcc \"$@\"", inv.ArgumentList[1]);
        Assert.Equal("bash", inv.ArgumentList[2]);
        Assert.Equal(["-std=c11", "-Wall", "-c", "work/a b/x.c", "-o", "work/a b/x.o"], inv.ArgumentList.Skip(3), global::System.StringComparer.Ordinal);
        Assert.DoesNotContain(inv.ArgumentList.Skip(3), a => a.Contains('\\'));
        Assert.Equal("MINGW64", inv.Environment["MSYSTEM"]);
        Assert.Equal("1", inv.Environment["CHERE_INVOKING"]);
        Assert.Equal("MSYS2 MINGW64 gcc", inv.Description);
    }

    [Fact]
    public void Linux_runs_the_system_compiler_directly()
    {
        var inv = CompiledCFixture.BuildCompileInvocation(isWindows: false, msysRoot: @"tools\msys64", linuxCompiler: "toolchain/gcc", Arguments);
        Assert.Equal("toolchain/gcc", inv.FileName);
        Assert.Equal(Arguments, inv.ArgumentList);
        Assert.Empty(inv.Environment);
        Assert.Equal("toolchain/gcc", inv.Description);
    }

    [Fact]
    public void Wrong_shapes_are_distinguishable()
    {
        var inv = CompiledCFixture.BuildCompileInvocation(isWindows: true, msysRoot: @"tools\msys64", linuxCompiler: "toolchain/gcc", Arguments);
        Assert.NotEqual(@"tools\msys64\mingw64\bin\gcc.exe", inv.FileName, global::System.StringComparer.Ordinal);
        Assert.NotEqual(@"tools\msys64\usr\bin\bash.exe", inv.FileName, global::System.StringComparer.Ordinal);
        Assert.DoesNotContain(inv.ArgumentList, a => a.Contains("mingw64/bin/gcc", StringComparison.Ordinal));
        Assert.NotEqual("-c", inv.ArgumentList[0], global::System.StringComparer.Ordinal);
    }
}
