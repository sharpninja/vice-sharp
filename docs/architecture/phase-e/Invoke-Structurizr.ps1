<# .SYNOPSIS Runs only installed C4 documentation tools against this artifact directory, preserving exact commands and streams. #>
[CmdletBinding(SupportsShouldProcess)]
param([ValidateSet('Inspect','Help','Version','Validate','Export','Render')][string]$Mode='Inspect',[string]$Image='sha256:0399ac8e24c16e41277cfcec22caa29e4775013e5395c0720016828426d62749')
$ErrorActionPreference='Stop'
if(-not $PSCmdlet.ShouldProcess($PSScriptRoot,"Retain installed C4 tool $Mode evidence")){return}
$out=Join-Path $PSScriptRoot ('tool-'+$Mode.ToLowerInvariant()+'-'+(Get-Date -Format yyyyMMddTHHmmss))
$null=New-Item -ItemType Directory -Path $out
function Invoke-Tool([string]$File,[string[]]$Arguments,[string]$Name){
 $start=[Diagnostics.ProcessStartInfo]::new();$start.FileName=$File;$start.UseShellExecute=$false;$start.RedirectStandardOutput=$true;$start.RedirectStandardError=$true;$start.WorkingDirectory=$PSScriptRoot
 foreach($arg in $Arguments){[void]$start.ArgumentList.Add($arg)}
 $process=[Diagnostics.Process]::new();$process.StartInfo=$start
 $begin=Get-Date
 [void]$process.Start();$stdout=$process.StandardOutput.ReadToEndAsync();$stderr=$process.StandardError.ReadToEndAsync();$process.WaitForExit()
 $stdout.GetAwaiter().GetResult()|Set-Content -LiteralPath (Join-Path $out ($Name+'.stdout.log')) -NoNewline
 $stderr.GetAwaiter().GetResult()|Set-Content -LiteralPath (Join-Path $out ($Name+'.stderr.log')) -NoNewline
 $result=@{file=$File;arguments=$Arguments;startedAt=$begin.ToString('s');finishedAt=(Get-Date -Format s);exitCode=$process.ExitCode;stdout=Join-Path $out ($Name+'.stdout.log');stderr=Join-Path $out ($Name+'.stderr.log')}
 $dsl=Join-Path $PSScriptRoot 'workspace.dsl'
 if(Test-Path -LiteralPath $dsl){$result.workspaceDslSha256=(Get-FileHash -LiteralPath $dsl).Hash}
 $result.inputFiles=@(foreach($arg in $Arguments){if($arg.EndsWith('.puml',[StringComparison]::Ordinal) -and (Test-Path -LiteralPath $arg)){@{path=$arg;sha256=(Get-FileHash -LiteralPath $arg).Hash}}})
 $result|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $out ($Name+'.command.json'))
 [pscustomobject]$result
}
if($Mode -eq 'Inspect'){
 foreach($tag in @('structurizr/cli:2025.11.09','structurizr/cli:latest','structurizr/structurizr:2026.09.19-noble')){Invoke-Tool '/usr/bin/docker' @('image','inspect',$tag) (($tag -replace '[/:]','-')+'-image')}
 Invoke-Tool '/home/sharpninja/.local/share/AssetReview/jre/bin/java' @('-version') 'bundled-java'
 return
}
$uid=(& id -u|Out-String).Trim();$gid=(& id -g|Out-String).Trim()
$base=@('run','--rm','--pull=never','--network','none','--hostname','localhost','--user',($uid+':'+$gid),'--mount',('type=bind,source='+$PSScriptRoot+',target=/workspace'),'--workdir','/workspace',$Image)
switch($Mode){
 'Help' {Invoke-Tool '/usr/bin/docker' ($base+@('help')) 'cli-help'}
 'Version' {Invoke-Tool '/usr/bin/docker' ($base+@('version')) 'cli-version'}
 'Validate' {Invoke-Tool '/usr/bin/docker' ($base+@('validate','-workspace','/workspace/workspace.dsl')) 'validate'}
 'Export' {Invoke-Tool '/usr/bin/docker' ($base+@('export','-workspace','/workspace/workspace.dsl','-format','plantuml/structurizr','-output','/workspace/exports')) 'export'}
 'Render' {
  foreach($file in @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'exports') -Filter '*.puml' -File)){
   Invoke-Tool '/home/sharpninja/.local/share/AssetReview/jre/bin/java' @('-Djava.awt.headless=true','-jar','/home/sharpninja/.local/share/AssetReview/plantuml.jar','-version') 'plantuml-version'
   Invoke-Tool '/home/sharpninja/.local/share/AssetReview/jre/bin/java' @('-Djava.awt.headless=true','-jar','/home/sharpninja/.local/share/AssetReview/plantuml.jar','-tsvg','-Playout=smetana',$file.FullName) $file.BaseName
  }
 }
}
