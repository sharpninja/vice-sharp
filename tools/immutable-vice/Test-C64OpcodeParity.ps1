#Requires -Version 7.0
<#
.SYNOPSIS
Checks pinned VICE and ViceSharp instruction traces at their actual opcode fetch.
2026-11-24, TR-CYCLE-001 ac-04 and TEST-VICE-001 ac-04. Preserve every
ordered CPU access, including dummy reads and dummy writes, in the comparison.
.DESCRIPTION
Supply the native opcode-witnesses.json and the managed trace from the same
input fixture. Compares the clock of each transfer relative to the actual
opcode fetch, plus the terminal PC, A, X, Y, SP, status and completion or JAM
outcome. A missing transfer kind fails parity and is listed alongside any
measured divergence. The checker consumes existing traces and does not run
either emulator. It writes a JSON receipt before returning exit 1 for failed
parity. MockOnly exercises the same assertions without captures.
#>
[CmdletBinding(DefaultParameterSetName='Trace', SupportsShouldProcess)]
param(
    [Parameter(Mandatory, ParameterSetName='Trace')][string]$NativeWitness,
    [Parameter(Mandatory, ParameterSetName='Trace')][string]$ManagedTrace,
    [Parameter(Mandatory, ParameterSetName='Trace')][string]$Receipt,
    [Parameter(Mandatory, ParameterSetName='Mock')][switch]$MockOnly
)

$ErrorActionPreference = 'Stop'

function Get-InstructionDifference([System.Collections.IDictionary]$Native, [System.Collections.IDictionary]$Managed) {
    $nativeTransfers = @($Native.Transfers)
    $managedTransfers = @($Managed.MeasuredTransfers)
    $measuredDifference = $null
    $missingKind = $null
    for ($i = 0; $i -lt [Math]::Max($nativeTransfers.Count, $managedTransfers.Count); $i++) {
        $expected = $nativeTransfers[$i]
        $observed = $managedTransfers[$i]
        if ($null -eq $expected -or $null -eq $observed) {
            if (!$measuredDifference) {
                $measuredDifference = [ordered]@{ Index=$i; Field='TransferCount'; Native=$expected; Managed=$observed }
            }
            continue
        }
        if ($null -eq $missingKind -and !$observed.Kind) { $missingKind = $i }
        if ($measuredDifference) { continue }
        $observedClock = if ($null -ne $observed.Tick -and $null -ne $Managed.FirstOpcodeTick) {
            $observed.Tick - $Managed.FirstOpcodeTick
        }
        $fields = [ordered]@{
            Direction = @(($expected.Kind -like '*write'), $observed.Write)
            Address = @($expected.Address, $observed.Address)
            Value = @($expected.Data, $observed.Data)
            Clock = @(($expected.Clock - $Native.OpcodeClock), $observedClock)
        }
        if ($observed.Kind) { $fields.Kind = @($expected.Kind, $observed.Kind) }
        foreach ($field in $fields.Keys) {
            if ($fields[$field][0] -cne $fields[$field][1] -or $null -eq $fields[$field][1]) {
                $measuredDifference = [ordered]@{ Index=$i; Field=$field; Native=$expected; Managed=$observed }
                break
            }
        }
    }
    $nativeRegisters = $Native.Registers.Split(' ')
    $expectedRegisters = ($nativeRegisters[0..4] -join ' ') + ' ' + $nativeRegisters[-1]
    $registerMismatch = $expectedRegisters -cne $Managed.ManagedRegisters
    $outcomeMismatch = if ($Native.Jam) {
        $null -ne $Managed.EventTick -or $Managed.ManagedJam -ne $true
    } else {
        $null -eq $Managed.EventTick -or $Managed.ManagedJam -eq $true
    }
    [ordered]@{
        Case=$Managed.Case; Opcode=$Native.Opcode
        NativeRegisters=$expectedRegisters; ManagedRegisters=$Managed.ManagedRegisters
        RegistersDiffer=$registerMismatch; TerminalOutcomeDiffers=$outcomeMismatch
        FirstMeasuredBusDifference=$measuredDifference; FirstUnobservedAccessKind=$missingKind
        Match=(!$registerMismatch -and !$outcomeMismatch -and !$measuredDifference -and $null -eq $missingKind)
    }
}

if ($MockOnly) {
    $native = @{
        Opcode='FE'; OpcodeClock=6; Registers='8003 45 03 05 f8 00 17 10100101'; Jam=$false
        Transfers=@(
            @{ Kind='read'; Address=0x8000; Data=0xFE; Clock=6 }
            @{ Kind='read'; Address=0x8001; Data=0x40; Clock=7 }
            @{ Kind='read'; Address=0x8002; Data=0x90; Clock=8 }
            @{ Kind='dummy-read'; Address=0x9043; Data=0x96; Clock=9 }
            @{ Kind='read'; Address=0x9043; Data=0x96; Clock=10 }
            @{ Kind='dummy-write'; Address=0x9043; Data=0x96; Clock=11 }
            @{ Kind='write'; Address=0x9043; Data=0x97; Clock=12 }
        )
    }
    $good = @{
        Case='rmw'; FirstOpcodeTick=11; EventTick=18; ManagedRegisters='8003 45 03 05 f8 10100101'
        MeasuredTransfers=@(
            @{ Kind='read'; Write=$false; Address=0x8000; Data=0xFE; Tick=11 }
            @{ Kind='read'; Write=$false; Address=0x8001; Data=0x40; Tick=12 }
            @{ Kind='read'; Write=$false; Address=0x8002; Data=0x90; Tick=13 }
            @{ Kind='dummy-read'; Write=$false; Address=0x9043; Data=0x96; Tick=14 }
            @{ Kind='read'; Write=$false; Address=0x9043; Data=0x96; Tick=15 }
            @{ Kind='dummy-write'; Write=$true; Address=0x9043; Data=0x96; Tick=16 }
            @{ Kind='write'; Write=$true; Address=0x9043; Data=0x97; Tick=17 }
        )
    }
    if (!(Get-InstructionDifference $native $good).Match) { throw 'Matching mock was rejected.' }
    $mutations = [ordered]@{
        Direction=@{ Write=$false }
        Address=@{ Address=0x9001 }
        Value=@{ Data=0x97 }
        Clock=@{ Tick=17 }
        Kind=@{ Kind='write' }
        Unobserved=@{ Kind=$null }
    }
    foreach ($name in $mutations.Keys) {
        $bad = $good.Clone()
        $bad.MeasuredTransfers = @($good.MeasuredTransfers.Clone())
        $bad.MeasuredTransfers[5] = $good.MeasuredTransfers[5].Clone()
        foreach ($key in $mutations[$name].Keys) { $bad.MeasuredTransfers[5][$key] = $mutations[$name][$key] }
        $difference = Get-InstructionDifference $native $bad
        if ($difference.Match) { throw "Accepted the $name negative control." }
        if ($name -eq 'Unobserved') {
            if ($difference.FirstUnobservedAccessKind -ne 5 -or $difference.FirstMeasuredBusDifference) {
                throw 'Failed to distinguish missing evidence from a measured difference.'
            }
        } elseif ($difference.FirstMeasuredBusDifference.Index -ne 5 -or $difference.FirstMeasuredBusDifference.Field -cne $name) {
            throw "Reported the wrong first mismatch for $name."
        }
    }
    $missing = $good.Clone()
    $missing.MeasuredTransfers = @($good.MeasuredTransfers[0..4] + $good.MeasuredTransfers[6])
    $extra = $good.Clone()
    $extra.MeasuredTransfers = @($good.MeasuredTransfers + $good.MeasuredTransfers[2])
    $wrongOutcome = $good.Clone()
    $wrongOutcome.EventTick = $null
    $wrongRegister = $good.Clone()
    $wrongRegister.ManagedRegisters = '8003 00 03 05 f8 10100101'
    foreach ($control in $missing,$extra,$wrongOutcome,$wrongRegister) {
        if ((Get-InstructionDifference $native $control).Match) { throw 'Accepted a wrong transfer count or terminal result.' }
    }
    $nativeJam = @{
        Opcode='02'; OpcodeClock=6; Registers='8000 45 03 05 f8 00 17 00100101'; Jam=$true
        Transfers=@(
            @{ Kind='read'; Address=0x8000; Data=0x02; Clock=6 }
            @{ Kind='read'; Address=0x8001; Data=0x40; Clock=7 }
        )
    }
    $managedJam = @{
        Case='jam'; FirstOpcodeTick=11; EventTick=$null; ManagedRegisters='8000 45 03 05 f8 00100101'; ManagedJam=$true
        MeasuredTransfers=@(
            @{ Kind='read'; Write=$false; Address=0x8000; Data=0x02; Tick=11 }
            @{ Kind='read'; Write=$false; Address=0x8001; Data=0x40; Tick=12 }
        )
    }
    if (!(Get-InstructionDifference $nativeJam $managedJam).Match) { throw 'Matching JAM mock was rejected.' }
    $noJamEvidence = $managedJam.Clone()
    $noJamEvidence.Remove('ManagedJam')
    if ((Get-InstructionDifference $nativeJam $noJamEvidence).Match) {
        throw 'JAM was accepted without an observed jam state.'
    }
    $completedJam = $noJamEvidence.Clone()
    $completedJam.EventTick = 13
    if ((Get-InstructionDifference $nativeJam $completedJam).Match) { throw 'Ordinary completion was accepted for JAM.' }
    'Exact comparison accepted 2 matching mocks and rejected all 12 negative controls.'
    return
}

$nativeHash = (Get-FileHash -LiteralPath $NativeWitness).Hash
$nativeData = Get-Content -LiteralPath $NativeWitness -Raw | ConvertFrom-Json -AsHashtable
$managedData = Get-Content -LiteralPath $ManagedTrace -Raw | ConvertFrom-Json -AsHashtable
if ($nativeHash -cne $managedData.NativeFixtureSHA256) { throw 'The managed trace names different native input bytes.' }
if ($nativeData.Model -and $nativeData.Model -cne $managedData.Model) { throw 'The trace machine models differ.' }
if (Test-Path -LiteralPath $Receipt) { throw "Receipt already exists: $Receipt" }
if (!$PSCmdlet.ShouldProcess($Receipt, 'Compare every native and managed opcode access and retain the result')) { return }

$expectedByCase = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
foreach ($expected in $nativeData.Cases) {
    if (!$expected.Transfers.Count -or $null -eq $expected.OpcodeClock -or
        $expected.Registers -cnotmatch '^[0-9a-f]{4}( [0-9a-f]{2}){6} [01]{8}$') {
        throw "Incomplete pinned instruction witness for opcode $($expected.Opcode)."
    }
    foreach ($transfer in $expected.Transfers) {
        if ($transfer.Kind -cnotin 'read','dummy-read','write','dummy-write' -or
            $null -eq $transfer.Clock -or $null -eq $transfer.Address -or $null -eq $transfer.Data) {
            throw "Incomplete pinned bus transfer for opcode $($expected.Opcode)."
        }
    }
    $expectedByCase.Add(($expected.Case ?? $expected.Opcode), $expected)
}
if (!$expectedByCase.Count) { throw 'No pinned native instruction cases were selected.' }
$seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
$results = foreach ($observed in $managedData.Cases) {
    if (!$seen.Add($observed.Case) -or !$expectedByCase.ContainsKey($observed.Case)) {
        throw "Duplicate or unexpected managed case $($observed.Case)."
    }
    $reference = $expectedByCase[$observed.Case]
    if ($reference.Opcode -cne $observed.Opcode) { throw "Opcode differs from the fixture for $($observed.Case)." }
    Get-InstructionDifference $reference $observed
}
$missingCases = @($expectedByCase.Keys | Where-Object { !$seen.Contains($_) })
$matched = @($results | Where-Object { $_.Match }).Count
[ordered]@{
    Timestamp=[DateTimeOffset]::Now.ToString('o'); Model=$managedData.Model; Head=$managedData.Head
    NativeWitnessSHA256=$nativeHash; ManagedTraceSHA256=(Get-FileHash -LiteralPath $ManagedTrace).Hash
    ExpectedCases=$expectedByCase.Count; MatchedCases=$matched; MissingCases=$missingCases
    MeasuredBusDifferences=@($results | Where-Object { $_.FirstMeasuredBusDifference }).Count
    CasesWithUnobservedAccessKind=@($results | Where-Object { $null -ne $_.FirstUnobservedAccessKind }).Count
    Results=@($results)
} | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $Receipt
"Exact parity: $matched/$($expectedByCase.Count). Receipt: $Receipt"
if ($matched -ne $expectedByCase.Count) { exit 1 }
