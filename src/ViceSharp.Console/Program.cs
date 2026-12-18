using System.Diagnostics.CodeAnalysis;
using ViceSharp.Abstractions;
using ViceSharp.Architectures.Adhoc;
using ViceSharp.Architectures.C64;
using ViceSharp.Architectures.Multisystem;
using ViceSharp.Chips.Cpu;
using ViceSharp.Core;
using ViceSharp.Launcher; // ARCH-TESTBENCH-001 / CLI-LAUNCHER-001: for ViceArgs + ViceArgsParser (testbench flag wiring)
using ViceSharp.Monitor;
using ViceSharp.RomFetch;

AppExceptionBoundary.Process.InstallProcessObservers();
return AppExceptionBoundary.Process.Run("console-entry", () => RunConsole(args));

/// <summary>2026-11-26: FR-APP-EXCEPTION-001 boundary-coverage preserves console exit results.</summary>
static int RunConsole(string[] args)
{
    Console.WriteLine("ViceSharp - Commodore 64 Debug Monitor");
    Console.WriteLine("=====================================");
    Console.WriteLine();

    var (cycles, traceFile, romPath, machineYamlPath, exportMachinesDir) = ParseConsoleOptions(args);
    if (exportMachinesDir is not null)
    {
        ExportMachineDefinitions(exportMachinesDir);
        return 0;
    }

    // FR-CFG-005 AC6-8 / CLI-LAUNCHER-001: consume the VICE testbench flags.
    var parsed = ViceArgsParser.Parse("x64sc", args);
    if (parsed.ShowHelp)
    {
        Console.WriteLine(ViceArgsParser.GetHelpText());
        return 0;
    }

    var (exitState, debugCartDevice) = ConfigureTestbench(parsed);
    if (CreateConsoleMachine(romPath, machineYamlPath) is not { } runtime)
        return 1;

    var (machine, coordinator) = runtime;
    machine.Reset();

    // Register after C64MemoryMap so the bus checks debugcart first on writes to $D7FF.
    if (debugCartDevice is not null)
    {
        machine.Bus.RegisterDevice(debugCartDevice);
    }

    DispatchPrg(machine, parsed.AutostartPrg);
    return ExecuteMachine(machine, coordinator, (int)(parsed.LimitCycles ?? cycles), traceFile, exitState);
}

static (int Cycles, string? TraceFile, string? RomPath, string? MachineYamlPath, string? ExportMachinesDir)
    ParseConsoleOptions(string[] args)
{
    int cycles = 100000;
    string? traceFile = null;
    string? romPath = null;
    string? machineYamlPath = null;
    string? exportMachinesDir = null;

    // 2026-12-12, FR-CFG-001/ac-02: make the existing ordinal option matching
    // and current-culture cycle parsing explicit without changing CLI behavior.
    for (int i = 0; i < args.Length; i++)
    {
        if (string.Equals(args[i], "--cycles", StringComparison.Ordinal) && i + 1 < args.Length)
        {
            cycles = int.Parse(args[++i], System.Globalization.CultureInfo.CurrentCulture);
        }
        else if (string.Equals(args[i], "--trace", StringComparison.Ordinal) && i + 1 < args.Length)
        {
            traceFile = args[++i];
        }
        else if (string.Equals(args[i], "--roms", StringComparison.Ordinal) && i + 1 < args.Length)
        {
            romPath = args[++i];
        }
        else if ((string.Equals(args[i], "--machine-yaml", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(args[i], "-m", StringComparison.OrdinalIgnoreCase)) && i + 1 < args.Length)
        {
            machineYamlPath = args[++i];
        }
        else if (args[i].StartsWith("--machine-yaml=", StringComparison.OrdinalIgnoreCase))
        {
            machineYamlPath = args[i]["--machine-yaml=".Length..];
        }
        else if (string.Equals(args[i], "--export-machines", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        {
            exportMachinesDir = args[++i];
        }
        else if (args[i].StartsWith("--export-machines=", StringComparison.OrdinalIgnoreCase))
        {
            exportMachinesDir = args[i]["--export-machines=".Length..];
        }
    }

    return (cycles, traceFile, romPath, machineYamlPath, exportMachinesDir);
}

// MACHINE-DEFS-001: emit one machine definition per C64 profile.
static void ExportMachineDefinitions(string exportMachinesDir)
{
    Directory.CreateDirectory(exportMachinesDir);
    var written = 0;
    foreach (var (id, yaml) in C64MachineDefinitionWriter.All())
    {
        File.WriteAllText(Path.Combine(exportMachinesDir, $"{id}.machine.yaml"), yaml);
        Console.WriteLine($"  {id}.machine.yaml");
        written++;
    }

    Console.WriteLine($"Wrote {written} C64 machine definitions to {exportMachinesDir}");
}

static (ExitState? ExitState, DebugCartDevice? Device) ConfigureTestbench(ViceArgs parsed)
{
    ExitState? exitState = null;
    DebugCartDevice? debugCartDevice = null;
    if (parsed.DebugCart == true)
    {
        // ARCH-TESTBENCH-001 / CLI-LAUNCHER-001: actual (minimal equivalent) debugcart device attachment
        // for $D7FF-style exit signaling in C64 topology. Matches VICE debugcart.c:74 store + exit(value).
        exitState = new ExitState();
        debugCartDevice = new DebugCartDevice(exitState);
        Console.WriteLine("[ARCH-TESTBENCH-001] DebugCart device attached (-debugcart) for $D7FF signaling");
    }
    if (parsed.DebugCart.HasValue)
    {
        // basic dispatch for debugcart (enables $D7FF signaling in full impl per debugcart.c)
        Console.WriteLine($"[ARCH-TESTBENCH-001/002] DebugCart={(parsed.DebugCart.Value ? "+" : "-")} (VICE debugcart for regression exit codes)");
    }
    if (!string.IsNullOrEmpty(parsed.AutostartPrg))
    {
        // real PRG autostart dispatch (beyond basic wiring): load + execution dispatch below
        Console.WriteLine($"[ARCH-TESTBENCH-001/002] AutostartPrg: {parsed.AutostartPrg}");
    }

    return (exitState, debugCartDevice);
}

static (IMachine Machine, ISystemCoordinator Coordinator)? CreateConsoleMachine(string? romPath, string? machineYamlPath)
{
    IMachine machine;
    ISystemCoordinator coordinator;
    MultiSystemBuildResult? multiBuild = null;
    var resolvedRomPath = romPath is null
        ? ViceDataPathResolver.FindDataRoot()
        : ViceDataPathResolver.NormalizeDataRootOrDefault(romPath);

    if (machineYamlPath is not null)
    {
        if (IsMultiSystemYamlSuppressed(machineYamlPath))
        {
            Console.WriteLine($"Loading multi-system topology from: {machineYamlPath}");
            var (built, errorMulti) = LoadMultiSystemSuppressed(machineYamlPath, resolvedRomPath);
            if (built is null)
            {
                Console.Error.WriteLine($"Failed to load multi-system YAML: {errorMulti}");
                return null;
            }
            multiBuild = built;
            machine = built.SystemsById.Values.First();
            coordinator = built.Coordinator;
        }
        else
        {
            Console.WriteLine($"Loading ad-hoc machine definition from: {machineYamlPath}");
            var (loaded, error) = LoadAdhocMachineSuppressed(machineYamlPath);
            if (loaded is null)
            {
                Console.Error.WriteLine($"Failed to load machine YAML: {error}");
                return null;
            }
            machine = loaded;
            coordinator = new SystemCoordinator();
            coordinator.AttachSystem(machine);
        }
    }
    else
    {
        Console.WriteLine($"Building C64 emulation...");
        var romProvider = new RomProvider(resolvedRomPath);
        var builder = new ArchitectureBuilder(romProvider);
        var descriptor = new C64Descriptor();
        machine = builder.Build(descriptor);
        coordinator = new SystemCoordinator();
        coordinator.AttachSystem(machine);
    }

    Console.WriteLine($"Machine: {machine.Architecture.MachineName}");
    Console.WriteLine($"Clock: {machine.Clock.FrequencyHz} Hz");
    Console.WriteLine($"Devices: {machine.Devices.Count}");
    if (multiBuild is not null)
    {
        Console.WriteLine($"Topology: {multiBuild.SystemsById.Count} systems, {multiBuild.BusesById.Count} buses");
    }
    Console.WriteLine();

    return (machine, coordinator);
}

// FR-CFG-005 AC8: load a PRG and update the CPU's next instruction address.
static void DispatchPrg(IMachine machine, string? path)
{
    if (!string.IsNullOrEmpty(path) && File.Exists(path))
    {
        try
        {
            var prg = File.ReadAllBytes(path);
            if (prg.Length >= 2)
            {
                ushort load = (ushort)(prg[0] | (prg[1] << 8));
                Console.WriteLine($"[ARCH-TESTBENCH-001] Dispatching PRG: {prg.Length - 2} bytes @ ${load:X4}");
                for (int i = 2; i < prg.Length; i++)
                {
                    machine.Bus.Write((ushort)(load + (i - 2)), prg[i]);
                }
                if (machine.Devices.All.OfType<Mos6502>().FirstOrDefault() is { } cpu)
                {
                    cpu.SetNextInstructionAddress(load);
                    Console.WriteLine($"[ARCH-TESTBENCH-001] PRG dispatch PC set to ${load:X4}");
                }
                Console.WriteLine($"[ARCH-TESTBENCH-001] PRG loaded for autostart (per mon_file.c / autostart patterns)");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ARCH-TESTBENCH-001] PRG dispatch warning (may require ROMs/KERNAL for full autostart): {ex.Message}");
        }
    }
}

static int ExecuteMachine(
    IMachine machine, ISystemCoordinator coordinator, int runCycles, string? traceFile, ExitState? exitState)
{
    var state = machine.GetState();
    Console.WriteLine($"Initial PC: ${state.PC:X4}");

    DeterministicTraceLogger? logger = null;
    if (traceFile != null)
    {
        logger = new DeterministicTraceLogger(machine, traceFile);
        Console.WriteLine($"Trace logging to: {traceFile}");
    }

    Console.WriteLine($"Executing up to {runCycles} cycles (debugcart $D7FF may terminate early for harness)...");

    for (int i = 0; i < runCycles; i++)
    {
        coordinator.Step();
        logger?.LogInstruction();
        if (exitState?.Requested == true)
        {
            Console.WriteLine($"[ARCH-TESTBENCH-001] DebugCart $D7FF exit signaled with code {exitState.Code}");
            break;
        }
    }

    logger?.Flush();

    var finalState = machine.GetState();
    Console.WriteLine($"Final PC: ${finalState.PC:X4}");
    Console.WriteLine($"Total cycles: {machine.Clock.TotalCycles}");
    Console.WriteLine($"Host cycles: {coordinator.TotalHostCycles}");
    Console.WriteLine();

    if (exitState?.Requested == true)
    {
        Console.WriteLine($"Emulation terminated via debugcart (VICE regression harness pattern) with exit code {exitState.Code}.");
        return exitState.Code;
    }

    Console.WriteLine("Emulation completed successfully!");
    return 0;
}

[UnconditionalSuppressMessage("Trimming", "IL2026",
    Justification = "AdhocMachineYamlLoader is an opt-in, non-AOT feature; only invoked when --machine-yaml is supplied.")]
[UnconditionalSuppressMessage("AOT", "IL3050",
    Justification = "AdhocMachineYamlLoader is an opt-in, non-AOT feature; only invoked when --machine-yaml is supplied.")]
static (IMachine? Machine, string? Error) LoadAdhocMachineSuppressed(string path)
{
    try
    {
        var loader = new AdhocMachineYamlLoader();
        var blueprint = loader.LoadFromFile(path);
        return (blueprint.BuildMachine(new ArchitectureBuilder()), null);
    }
    catch (AdhocMachineValidationException ex)
    {
        return (null, ex.Message);
    }
    catch (FileNotFoundException ex)
    {
        return (null, ex.Message);
    }
}

[UnconditionalSuppressMessage("Trimming", "IL2026",
    Justification = "MultiSystemYamlLoader is an opt-in, non-AOT feature; only invoked when --machine-yaml is supplied.")]
[UnconditionalSuppressMessage("AOT", "IL3050",
    Justification = "MultiSystemYamlLoader is an opt-in, non-AOT feature; only invoked when --machine-yaml is supplied.")]
static bool IsMultiSystemYamlSuppressed(string path)
{
    try
    {
        return new MultiSystemYamlLoader().IsMultiSystemFile(path);
    }
    catch
    {
        return false;
    }
}

[UnconditionalSuppressMessage("Trimming", "IL2026",
    Justification = "MultiSystemYamlLoader is an opt-in, non-AOT feature; only invoked when --machine-yaml is supplied.")]
[UnconditionalSuppressMessage("AOT", "IL3050",
    Justification = "MultiSystemYamlLoader is an opt-in, non-AOT feature; only invoked when --machine-yaml is supplied.")]
static (MultiSystemBuildResult? Build, string? Error) LoadMultiSystemSuppressed(string path, string romPath)
{
    try
    {
        var loader = new MultiSystemYamlLoader();
        var bp = loader.LoadFromFile(path);
        var builder = new ArchitectureBuilder(new RomProvider(romPath));
        return (bp.BuildCoordinatorAuto(builder), null);
    }
    catch (MultiSystemValidationException ex)
    {
        return (null, ex.Message);
    }
    catch (AdhocMachineValidationException ex)
    {
        return (null, ex.Message);
    }
    catch (FileNotFoundException ex)
    {
        return (null, ex.Message);
    }
}
