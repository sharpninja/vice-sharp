<# .SYNOPSIS Copy and hash retain authored C4 artifacts before documentation-only refinement. #>
[CmdletBinding(SupportsShouldProcess)]
param()
$ErrorActionPreference='Stop'
if(-not $PSCmdlet.ShouldProcess($PSScriptRoot,'Retain DSL, tooling and rendered first revision without moving or deleting')){return}
$target=Join-Path $PSScriptRoot ('retained-revision-'+(Get-Date -Format yyyyMMddTHHmmss));$null=New-Item -ItemType Directory -Path $target
$paths=@((Join-Path $PSScriptRoot 'workspace.dsl'),(Join-Path $PSScriptRoot 'Invoke-Structurizr.ps1'))+@(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'exports') -File|ForEach-Object FullName)
$items=foreach($path in $paths){$relative=[IO.Path]::GetRelativePath($PSScriptRoot,$path);$destination=Join-Path $target $relative;$null=New-Item -ItemType Directory -Path (Split-Path $destination) -Force;Copy-Item -LiteralPath $path -Destination $destination;$sha=(Get-FileHash -LiteralPath $path).Hash;if((Get-FileHash -LiteralPath $destination).Hash -cne $sha){throw 'Revision copy mismatch'};[ordered]@{source=$path;copy=$destination;sha256=$sha}}
$items|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $target 'manifest.json')
Write-Output "Retained $($items.Count) original authored artifacts in $target"
