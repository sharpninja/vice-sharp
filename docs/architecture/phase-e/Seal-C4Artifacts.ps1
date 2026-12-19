<# .SYNOPSIS Seals documentation-only C4 evidence and all script preflights, without touching candidate or canonical state. #>
[CmdletBinding(SupportsShouldProcess)]
param([ValidateSet('Seal','Manifest')][string]$Mode='Seal')
$ErrorActionPreference='Stop'
if(-not $PSCmdlet.ShouldProcess($PSScriptRoot,"Seal own C4 $Mode receipts")){return}
if($Mode -eq 'Seal'){
 $preflights=foreach($script in Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.ps1' -File){$parseErrors=$null;$tokens=$null;[void][Management.Automation.Language.Parser]::ParseFile($script.FullName,[ref]$tokens,[ref]$parseErrors);$diagnostics=@(Invoke-ScriptAnalyzer -Path $script.FullName -Severity Warning,Error);if($parseErrors.Count -or $diagnostics.Count){throw "Script preflight failed $($script.Name)"};[ordered]@{path=$script.FullName;sha256=(Get-FileHash -LiteralPath $script.FullName).Hash;parserErrors=$parseErrors.Count;pssaWarningError=$diagnostics.Count}}
 $preflights|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'script-preflights.json')
 $notes=[ordered]@{recordedAt=(Get-Date -Format s);productExecution=$false;sourceMutation=$false;notes=@(
  [ordered]@{observation='Initial CLI calls exit0 emitted container hostname Log4j diagnostic';retained='tool-validate-20261213T083906/validate.stderr.log';disposition='Documentation tool container hostname set to localhost; final validation/export exit0 with empty stderr'},
  [ordered]@{observation='PlantUML default version command exit16: Dot executable does not exist';retained='tool-render-20261213T084351/plantuml-version.stdout.log';disposition='Actual offline Smetana renders all exit0. Graphviz remains unavailable; not claimed'},
  [ordered]@{observation='First receipt Verify execution stopped: The variable cannot be validated because the value validate is not a valid value for the Mode variable.';localFailureStreamFile=$null;disposition='Tool response retains original failure. Renamed foreach local Mode to toolAction, repeated parser/PSSA0/WhatIf, fresh verification66PASS0FAIL at08:45:32';productImpact='None. Failure happened inside representation receipt helper; no subject process was executed'},
  [ordered]@{observation='Receipt helper printed null fields using Select-Object on an ordered dictionary';disposition='verification.json itself had exact66PASS0FAIL. Cast dictionary to PSCustomObject for console projection; no checks/data altered'}
 )}
 $notes|ConvertTo-Json -Depth 20|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'operational-notes.json')
 $verify=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'verification.json') -Raw|ConvertFrom-Json
 if($verify.pass -ne 66 -or $verify.fail -ne 0){throw 'Unverified representation state'}
 $dsl=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'workspace.dsl')).Hash
 if($dsl -cne $verify.dsl.sha256){throw 'DSL drift after validation'}
 [ordered]@{generatedAt=(Get-Date -Format s);readyForParentC4Integration=$true;representationChecks=@{pass=$verify.pass;fail=$verify.fail};unadjudicated=@('Parent exact Task binding and full-plan integration','Independent semantic/acceptance review');acceptanceAuthorization=$false;modelRevision='phase-e-existing-20261213-1';dslSha256=$dsl;cliVersion='2025.11.09';sourceFilesPreserved=37;candidateFilesUnchanged=33;viewCount=4;baselineRecords=541;baselineAcKeys=2237;phaseCount=5;parentSessionId='Codex-20261129T160833Z-plugin-session';parentRequestId='req-20261213T054838Z-unit-test-paths'}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'readiness.json')
}
$files=foreach($file in Get-ChildItem -LiteralPath $PSScriptRoot -File -Recurse|Where-Object Name -CNE 'artifact-manifest.json'){[ordered]@{path=[IO.Path]::GetRelativePath($PSScriptRoot,$file.FullName);bytes=$file.Length;sha256=(Get-FileHash -LiteralPath $file.FullName).Hash}}
[ordered]@{generatedAt=(Get-Date -Format s);selfExcluded=$true;files=@($files)}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'artifact-manifest.json')
Write-Output "Sealed $($files.Count) files; manifest excludes only itself."
