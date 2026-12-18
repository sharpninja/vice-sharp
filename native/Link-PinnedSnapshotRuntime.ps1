<#
.SYNOPSIS
Relink the pinned Linux position-independent VICE object sets as isolated snapshot runtimes.
.DESCRIPTION
TR-LOCKSTEP-VSF-001. Uses the recorded x64sc and xvic stock link lines.
The input VICE source and build trees are read only, and the ordinary observer binaries are preserved.
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string] $ViceSource,
    [Parameter(Mandatory)][string] $BuildDirectory,
    [Parameter(Mandatory)][string] $StockLinkLines,
    [Parameter(Mandatory)][string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
if (!$IsLinux) { throw 'This linker recipe expects the Linux PIC VICE object sets.' }
$source = (Resolve-Path -LiteralPath $ViceSource).Path
$buildSource = (Resolve-Path -LiteralPath (Join-Path $BuildDirectory 'src')).Path
$stockLines = Get-Content -Raw -LiteralPath $StockLinkLines | ConvertFrom-Json
$glue = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../tools/immutable-vice/snapshot-runtime.c')).Path
$reuGlue = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../tools/immutable-vice/snapshot-reu.c')).Path
$datasetteGlue = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../tools/immutable-vice/snapshot-datasette.c')).Path
$rotationGlue = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../tools/immutable-vice/snapshot-rotation.c')).Path
$vic20IecGlue = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../tools/immutable-vice/snapshot-vic20-iec.c')).Path
$memoryExpansionGlue = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../tools/immutable-vice/snapshot-memory-expansion.c')).Path
if (Test-Path -LiteralPath $OutputDirectory) { throw "The runtime output directory already exists: $OutputDirectory" }
if (!$PSCmdlet.ShouldProcess($OutputDirectory, 'Compile and link both pinned VICE snapshot libraries')) { return }
$null = New-Item -ItemType Directory -Path $OutputDirectory
$output = (Resolve-Path -LiteralPath $OutputDirectory).Path
$includes = @('-I' + $buildSource) +
    @('.', 'arch/headless', 'arch/shared', 'arch', 'raster', 'viciisc', 'c64', 'c64/cart', 'vic20', 'drive', 'core',
        'core/rtc', 'lib/p64', 'video', 'tapeport', 'tape' | ForEach-Object { '-isystem'; Join-Path $source $_ })

$exports = Join-Path $output 'snapshot-runtime.exports'
@'
{
    global: vice_machine_try_create_model; vice_machine_destroy; vice_machine_prepare_snapshot;
        vice_machine_read_snapshot; vice_machine_write_snapshot; vice_machine_peek_ram; vice_machine_read;
        vice_machine_attach_disk;
        vice_snapshot_last_error; vice_snapshot_get_clock; vice_snapshot_get_c64_devices; vice_snapshot_get_c64_reu;
        vice_snapshot_get_c64_memory_expansion;
        vice_snapshot_get_c64_sid; vice_snapshot_get_c64_sid_configuration;
        vice_snapshot_get_c64_1541_cpu; vice_snapshot_get_c64_1541_via; vice_cpu_get_*;
        vice_snapshot_get_c64_raster_irq; vice_snapshot_get_c64_vic_collision;
        vice_snapshot_get_c64_vic_light_pen; vice_snapshot_get_c64_cia1_input;
        vice_snapshot_get_c64_1541_mechanism; vice_snapshot_get_c64_1541_rotation;
        vice_snapshot_get_c64_1541_gcr_track;
        vice_snapshot_get_c64_tape; vice_snapshot_get_c64_tape_port; vice_snapshot_get_c64_cia_serial;
        vice_snapshot_get_c64_cia_interrupt; vice_snapshot_get_c64_cia_tod; vice_snapshot_get_c64_cia_portb;
        vice_vic_get_state; vice_vic20_get_video_state; vice_snapshot_get_vic20_via; vice_snapshot_get_vic20_video_aux;
        vice_snapshot_get_board_rom; vice_snapshot_get_vic20_rom; vice_snapshot_get_vic20_iec;
        vice_snapshot_get_c64_processor_port;
        vice_snapshot_get_vic20_joyport; vice_cia_get_state;
    local: *;
};
'@ | Set-Content -LiteralPath $exports

$results = foreach ($machine in 'x64sc', 'xvic') {
    $stock = $stockLines.$machine.Trim() -split '\s+'
    $nameIndex = [array]::IndexOf($stock, '-o') + 1
    if ($nameIndex -lt 2 -or $stock[0] -cne 'c++' -or $stock[$nameIndex] -cne $machine) {
        throw "The stock $machine link line does not have the expected structure."
    }
    $object = Join-Path $output "$machine-snapshot-runtime.o"
    $name = if ($machine -eq 'x64sc') { 'libvice_x64.so' } else { 'libvice_xvic.so' }
    $library = Join-Path $output $name
    $machineDefine = if ($machine -eq 'xvic') { @('-DVICE_SHARP_SNAPSHOT_XVIC') } else { @() }
    $compile = @('-std=gnu11','-Wall','-Wextra','-Werror','-DHAVE_CONFIG_H','-fPIC') +
        $includes + $machineDefine + @('-c', $glue, '-o', $object)
    $compileLog = Join-Path $output "compile-$machine.log"
    & gcc @compile *> $compileLog
    if ($LASTEXITCODE -ne 0) {
        Get-Content $compileLog
        throw "The $machine snapshot wrapper did not compile."
    }
    # Resolve stock device definitions and their read-only accessors before archive lookup.
    $snapshotObjects = @($object)
    # 2026-11-27, TR-LOCKSTEP-VSF-001 ac-02. Both machines load the same DATASETTE module.
    $datasetteObject = Join-Path $output "$machine-snapshot-datasette.o"
    $datasetteLog = Join-Path $output "compile-$machine-datasette.log"
    & gcc -std=gnu11 -Wall -Wextra -Werror -DHAVE_CONFIG_H -fPIC @includes -c $datasetteGlue -o $datasetteObject *> $datasetteLog
    if ($LASTEXITCODE -ne 0) {
        Get-Content -LiteralPath $datasetteLog
        throw "The $machine pinned datasette snapshot accessor did not compile."
    }
    $snapshotObjects += $datasetteObject
    # 2026-11-27, TR-LOCKSTEP-VSF-001 ac-vic20-native-1540-export.
    # Both drive families use the live stock rotation layout.
    $rotationObject = Join-Path $output "$machine-snapshot-rotation.o"
    $rotationLog = Join-Path $output "compile-$machine-rotation.log"
    & gcc -std=gnu11 -Wall -Wextra -Werror -DHAVE_CONFIG_H -fPIC @includes -c $rotationGlue -o $rotationObject *> $rotationLog
    if ($LASTEXITCODE -ne 0) {
        Get-Content -LiteralPath $rotationLog
        throw "The pinned $machine live rotation accessor did not compile."
    }
    $snapshotObjects += $rotationObject
    if ($machine -eq 'x64sc') {
        $reuObject = Join-Path $output 'x64sc-snapshot-reu.o'
        & gcc -std=gnu11 -Wall -Wextra -Werror -DHAVE_CONFIG_H -fPIC @includes -c $reuGlue -o $reuObject *> (Join-Path $output 'compile-reu.log')
        if ($LASTEXITCODE -ne 0) {
            Get-Content -LiteralPath (Join-Path $output 'compile-reu.log')
            throw 'The pinned REU snapshot accessor did not compile.'
        }
        $snapshotObjects += $reuObject
        # 2026-11-27, TR-LOCKSTEP-VSF-001 ac-c64-native-memhacks-readout.
        # Keep each stock expansion in its own translation unit.
        foreach ($variant in 'PIA', 'PLUS60', 'PLUS256') {
            $expansionObject = Join-Path $output "x64sc-snapshot-memory-$variant.o"
            $expansionLog = Join-Path $output "compile-memory-$variant.log"
            & gcc -std=gnu11 -Wall -Wextra -Werror -DHAVE_CONFIG_H -fPIC @includes "-DVICE_SHARP_MEMEXP_$variant" -c $memoryExpansionGlue -o $expansionObject *> $expansionLog
            if ($LASTEXITCODE -ne 0) {
                Get-Content -LiteralPath $expansionLog
                throw "The pinned memory-expansion accessor $variant did not compile."
            }
            $snapshotObjects += $expansionObject
        }
        # 2026-11-26, TR-LOCKSTEP-VSF-001 ac-c64-native-cia-tod.
        # Change symbol visibility on an isolated copy. The version script
        # keeps the underlying state private to the resulting library.
        $randomObject = Join-Path $output 'x64sc-snapshot-lib.o'
        $randomIndex = [array]::IndexOf($stock, 'lib.o')
        if ($randomIndex -le $nameIndex) { throw 'The stock link line does not identify the VICE random object.' }
        & objcopy '--globalize-symbol=rand_state' (Join-Path $buildSource 'lib.o') $randomObject
        if ($LASTEXITCODE -ne 0) { throw 'The pinned VICE random symbol was not made available to the isolated link.' }
        $stock[$randomIndex] = $randomObject
    } else {
        # 2026-11-27, ac-vic20-native-public-ready-restore. Copy the private stock IEC latches.
        $iecObject = Join-Path $output 'xvic-snapshot-iec.o'
        $iecLog = Join-Path $output 'compile-xvic-iec.log'
        & gcc -std=gnu11 -Wall -Wextra -Werror -DHAVE_CONFIG_H -fPIC @includes -c $vic20IecGlue -o $iecObject *> $iecLog
        if ($LASTEXITCODE -ne 0) {
            Get-Content -LiteralPath $iecLog
            throw 'The pinned VIC-20 IEC snapshot accessor did not compile.'
        }
        $snapshotObjects += $iecObject
    }
    # VICE's SID snapshot writer receives the intact latch before reSID's live readback can change it.
    $sidObserver = if ($machine -eq 'x64sc') { @('-Wl,--wrap=sid_state_write') } else { @() }
    # 2026-11-28, TR-LOCKSTEP-VSF-001/ac-native-snapshot-log-channel. The
    # embedded runtime sends VICE diagnostics to stderr, including early startup.
    $link = @('-shared','-Wl,-Bsymbolic','-Wl,--no-undefined',"-Wl,--version-script=$exports",
        '-Wl,--wrap=archdep_default_logger') + $sidObserver +
        $stock[1..($nameIndex-1)] + @($library) + $snapshotObjects + $stock[($nameIndex+1)..($stock.Length-1)]
    Push-Location $buildSource
    try {
        $linkLog = Join-Path $output "link-$machine.log"
        & c++ @link *> $linkLog
        if ($LASTEXITCODE -ne 0) {
            Get-Content $linkLog
            throw "The stock $machine PIC object set did not link as a shared library."
        }
    } finally {
        Pop-Location
    }
    [pscustomobject][ordered]@{
        Machine = $machine
        Runtime = $library
        SHA256 = (Get-FileHash -LiteralPath $library).Hash
        CompileCommand = @('gcc') + $compile
        LinkCommand = @('c++') + $link
    }
}
$json = $results | ConvertTo-Json -Depth 5
$json | Set-Content -LiteralPath (Join-Path $output 'snapshot-runtimes.json')
$results | Select-Object Machine,Runtime,SHA256
