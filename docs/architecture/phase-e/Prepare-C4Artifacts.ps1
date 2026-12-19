<#+.SYNOPSIS Retains source originals and creates representation-only Phase E C4 traceability and verification artifacts.
.DESCRIPTION 2026-12-13: existing PLAN-PHASEE-001 FR/TR/TEST architecture allocation, not acceptance or canonical mutation.
#>
[CmdletBinding(SupportsShouldProcess)]
param([ValidateSet('Preserve','Map','Verify')][string]$Mode='Preserve')
$ErrorActionPreference='Stop'
$root='/home/sharpninja/github/vice-sharp';$candidate=Join-Path $root '.worktrees/phase-e-c64'
if(-not $PSCmdlet.ShouldProcess($PSScriptRoot,"Create own C4 $Mode receipts; retain all originals")){return}
function Write-Json([object]$Value,[string]$Name){$Value|ConvertTo-Json -Depth 100|Set-Content -LiteralPath (Join-Path $PSScriptRoot $Name)}
function Get-Pin([string]$Path){$f=Get-Item -LiteralPath $Path -Force;[ordered]@{path=$f.FullName;bytes=$f.Length;sha256=(Get-FileHash -LiteralPath $Path).Hash}}
if($Mode -eq 'Preserve'){
 $folder=Join-Path $PSScriptRoot ('originals-'+(Get-Date -Format yyyyMMddTHHmmss));$null=New-Item -ItemType Directory -Path $folder
 $sources=@(
 'src/ViceSharp.Core/ArchitectureBuilder.cs','src/ViceSharp.Core/BasicBus.cs','src/ViceSharp.Core/SystemClock.cs',
 'src/ViceSharp.Architectures/C64/C64SystemCoreDefinition.cs','src/ViceSharp.Chips/Cpu/Mos6502.CycleExecution.cs',
 'src/ViceSharp.Host.InProcess/Runtime/DefaultEmulatorRuntimeFactory.cs','src/ViceSharp.Host.InProcess/Services/EmulationPumpService.cs',
 'src/ViceSharp.Host.InProcess/Runtime/NativeSnapshotStager.cs','src/ViceSharp.Host.InProcess/Runtime/C64ViceSnapshotReader.cs',
 'src/ViceSharp.Host.InProcess/Runtime/NativeSnapshotRestoreTransaction.cs','src/ViceSharp.Host.InProcess/Services/SnapshotServiceHost.Native.cs',
 'src/ViceSharp.Core/Snapshots/ViceNativeFactory.cs','src/ViceSharp.Core/Snapshots/C64ViceSnapshotStateBridge.cs',
 'src/ViceSharp.Host/Services/GrpcHostServiceAdapters.cs','src/ViceSharp.Avalonia/Host/InProcessGrpcHost.cs',
 'tests/ViceSharp.TestHarness/LockstepValidator.C64Observer.cs','tests/ViceSharp.TestHarness/LockstepValidator.C64ExactObserver.cs',
 'tools/immutable-vice/clock-observer-x64sc.c','tools/immutable-vice/bus-observer.c','tools/immutable-vice/snapshot-runtime.c',
 'native/Link-PinnedSnapshotRuntime.ps1','native/build-vice-observer.ps1')
 foreach($project in @('Core','Chips','Architectures','Abstractions','Host','Host.InProcess','Protocol','Avalonia','Console','ViceCompatibility','Peripherals.C64')){$sources+=('src/ViceSharp.'+$project+'/ViceSharp.'+$project+'.csproj')}
 $paths=@($sources|ForEach-Object{Join-Path $candidate $_})+@((Join-Path $root 'docs/plans/PLAN-PHASEE-001.yaml'),(Join-Path $root 'docs/plans/PLAN-PHASEE-001.requirements.json'),(Join-Path $PSScriptRoot 'workspace.dsl'),(Join-Path $PSScriptRoot 'Invoke-Structurizr.ps1'))
 $pins=foreach($path in $paths){$pin=Get-Pin $path;$relative=if($path.StartsWith($candidate,[StringComparison]::Ordinal)){'candidate/'+[IO.Path]::GetRelativePath($candidate,$path)}else{'root/'+[IO.Path]::GetRelativePath($root,$path)};$target=Join-Path $folder $relative;$null=New-Item -ItemType Directory -Path (Split-Path $target) -Force;Copy-Item -LiteralPath $path -Destination $target;if((Get-FileHash -LiteralPath $target).Hash -cne $pin.sha256){throw "Copy mismatch $path"};$pin.copy=$target;$pin}
 Write-Json @($pins) 'source-originals-manifest.json';Write-Output "Retained $($pins.Count) original files, all copy hashes match";return
}
$effectiveFile=Join-Path $root 'docs/receipts/phase-e-resume/20261212T174819/phase-e-current-exit-map/live-effective.yaml'
if($Mode -eq 'Map'){
 . '/home/sharpninja/.codex/plugins/cache/mcpserver-codex-plugin/mcpserver/1.122.0/lib/yaml-object-mutation.ps1';Import-McpYamlSerializer
 $plan=ConvertFrom-Yaml -Yaml (Get-Content -LiteralPath (Join-Path $root 'docs/plans/PLAN-PHASEE-001.yaml') -Raw)
 $baseline=Get-Content -LiteralPath (Join-Path $root 'docs/plans/PLAN-PHASEE-001.requirements.json') -Raw|ConvertFrom-Json -AsHashtable
 $live=(ConvertFrom-Yaml -Yaml (Get-Content -LiteralPath $effectiveFile -Raw)).payload.result
 $phaseElements=@{
 'PHASE-C64E-001'=@('contracts','capture','reader','comparator','observer','evidence')
 'PHASE-C64E-002'=@('board','clock','cpu','bus','modifiers','chips','contracts','subject')
 'PHASE-C64E-003'=@('board','clock','cpu','bus','modifiers','chips','capture','comparator')
 'PHASE-C64E-004'=@('cpu','clock','bus','modifiers','contracts','subject','capture')
 'PHASE-C64E-005'=@('snapshot','stager','nativeRuntime','transaction','board','clock','chips','expansion','contracts','subject')}
 $phases=foreach($phase in $plan.delivery.phases){$refs=$phase.defaultSlice.requirementRefs;[ordered]@{phaseId=$phase.phaseId;title=$phase.title;requirementRefs=$refs;c4ElementRefs=$phaseElements[$phase.phaseId];taskBinding='Parent owns exact persisted TODO/native Task binding; no identity queried or inferred here';allocationSource='Existing delivery.phases.defaultSlice.requirementRefs; not a new task or completion assertion'}}
 $specific=@{
 'FR-CIA-005'=@('chips','board','clock');'FR-CIA-007'=@('chips','board','clock','cpu');
 'FR-MOS6510-INTERRUPT-001'=@('cpu','clock','chips','board');'FR-MOS6510-ISA-001'=@('cpu','bus');
 'FR-MOS6510-PORT-001'=@('cpu','bus','modifiers','board');'FR-MOS6510-TIMING-001'=@('cpu','clock','bus');
 'FR-SNP-002'=@('snapshot','transaction','board');'FR-SNP-005'=@('snapshot','stager','nativeRuntime','transaction');
 'FR-VIC-006'=@('chips','clock','bus','board');'FR-VIC-007'=@('chips','board','clock');'FR-VIC-010'=@('chips','clock','bus','board');
 'FR-VICE-001'=@('observer','reader','comparator','capture','contracts');'FR-VSFLOCKSTEP-001'=@('stager','nativeRuntime','subject','comparator');
 'TR-CYCLE-001'=@('cpu','clock','bus','capture','comparator');'TR-DET-001'=@('board','clock','contracts','comparator');
 'TR-LOCKSTEP-VSF-001'=@('snapshot','stager','nativeRuntime','transaction','expansion','subject','comparator');
 'TR-STATE-001'=@('host','transaction');'TR-VIC-BOOTSTART-002'=@('chips','clock','board');'TR-VICE-ORACLE-001'=@('observer','reader','comparator');
 'TR-VIC-SNAPRESUME-001'=@('chips','transaction','clock');'TR-VSFLOCKSTEP-RESUME-001'=@('snapshot','stager','nativeRuntime','transaction');
 'TEST-CIA-001'=@('contracts','subject','chips','board');'TEST-CPU-001'=@('contracts','subject','cpu','bus','comparator');
 'TEST-SNP-001'=@('contracts','snapshot','transaction');'TEST-SNP-002'=@('contracts','snapshot','stager','transaction','nativeRuntime');
 'TEST-VIC-001'=@('contracts','subject','chips','capture','comparator');'TEST-VICE-001'=@('contracts','observer','reader','comparator');
 'TEST-VSFLOCKSTEP-001'=@('contracts','subject','stager','nativeRuntime','comparator');'TEST-X64SC-LOCKSTEP-001'=@('contracts','subject','observer','comparator')}
 $records=foreach($pair in @(@('functional','FR'),@('technical','TR'),@('testing','TEST'))){foreach($record in $baseline[$pair[0]]){
   $id=$record.id;$elements=if($id -match '^(FR|TEST)-MOS6510-OP-'){@('cpu','bus','clock','modifiers','contracts','subject','capture')}else{$specific[$id]};if(-not $elements){throw "Unallocated $id"}
   $phaseIds=@($phases|Where-Object{($id -cin @($_.requirementRefs.functional)) -or ($id -cin @($_.requirementRefs.technical)) -or ($id -cin @($_.requirementRefs.testing))}|ForEach-Object phaseId)
   if($phaseIds.Count -eq 0){throw "No existing phase requirement reference $id"}
   $current=@($live[$pair[0]]|Where-Object id -CEQ $id);if($current.Count -ne 1){throw "Canonical selected identity missing/duplicate $id"}
   [ordered]@{kind=$pair[1];requirementId=$id;title=$record.title;c4ElementRefs=@($elements);phaseIds=$phaseIds;baselineCriterionIds=@($record.acceptanceCriteria|ForEach-Object id);currentCriterionIds=@($current[0].acceptanceCriteria|ForEach-Object id);zeroBaselineCriteria=@($record.acceptanceCriteria).Count -eq 0;coverageMeaning='Architecture responsibility allocation only. Shared records may include future Phase F/G, other machine, desktop or broader state criteria. No AC acceptance, execution claim or new Phase E prerequisite.'}
 }}
 $edges=foreach($m in $baseline.mappings){[ordered]@{frId=$m.frId;trIds=@($m.trIds);testIds=@($m.testIds)}}
 Write-Json ([ordered]@{planId='PLAN-PHASEE-001';generatedAt=(Get-Date -Format s);baseline=Get-Pin (Join-Path $root 'docs/plans/PLAN-PHASEE-001.requirements.json');liveEffective=Get-Pin $effectiveFile;liveRequestId='req-20261213T140805Z-fd3a';phases=@($phases);records=@($records);mappings=@($edges);notes=@('Preserve exact canonical IDs and source text; no new requirement, task ID or acceptance criterion.','Parent integrates exact task bindings into YAML/ledger. This map deliberately performs no TODO queries.','Explicit native VSF restore is represented; future default UI/protocol routing remains outside this artifact intent.')}) 'coverage-mapping.json'
 $projects=foreach($proj in Get-ChildItem -LiteralPath (Join-Path $candidate 'src') -Filter '*.csproj' -Recurse -File){if($proj.Directory.Name -cin @('ViceSharp.Core','ViceSharp.Chips','ViceSharp.Architectures','ViceSharp.Abstractions','ViceSharp.Host','ViceSharp.Host.InProcess','ViceSharp.Protocol','ViceSharp.Avalonia','ViceSharp.Console','ViceSharp.ViceCompatibility','ViceSharp.Peripherals.C64')){[xml]$xml=Get-Content -LiteralPath $proj.FullName -Raw;[ordered]@{project=$proj.Directory.Name;source=Get-Pin $proj.FullName;outputType=@($xml.SelectNodes('//OutputType')|ForEach-Object InnerText);projectReferences=@($xml.SelectNodes('//ProjectReference')|ForEach-Object Include);direction='Compile-time project references only; runtime calls are separately labeled in workspace.dsl'}}}
 Write-Json @($projects) 'project-dependencies.json'
 $anchors=@(
 @('desktop','src/ViceSharp.Avalonia/Host/InProcessGrpcHost.cs',59,95,'Existing in-process loopback HTTP/2 host bootstrap'),
 @('grpc','src/ViceSharp.Host/Services/GrpcHostServiceAdapters.cs',16,64,'DI registration and protocol mapping to local services'),
 @('host','src/ViceSharp.Host.InProcess/Runtime/DefaultEmulatorRuntimeFactory.cs',36,170,'Selected model and machine/rig construction'),
 @('host','src/ViceSharp.Host.InProcess/Services/EmulationPumpService.cs',28,135,'Host-owned worker and per-session advancement'),
 @('board','src/ViceSharp.Core/ArchitectureBuilder.cs',96,196,'Shared bus construction, modifier injection, profile-bound CPU scheduling'),
 @('modifiers','src/ViceSharp.Architectures/C64/C64SystemCoreDefinition.cs',1,67,'Board parameters, expansion selector, staged/fetch profile policy'),
 @('bus','src/ViceSharp.Core/BasicBus.cs',1,150,'Shared IBus, modifier dictionary and existing C64 memory fast path'),
 @('clock','src/ViceSharp.Core/SystemClock.cs',247,356,'System-clock ordering, arbitration and device phases'),
 @('cpu','src/ViceSharp.Chips/Cpu/Mos6502.CycleExecution.cs',8,105,'Machine-supplied callbacks and optional transfer observer'),
 @('chips','src/ViceSharp.Core/ArchitectureBuilder.cs',120,165,'Machine composition and wiring of shared device instances'),
 @('expansion','src/ViceSharp.Core/Snapshots/C64ViceSnapshotStateBridge.cs',139,181,'Optional device/drive preparation and ordered continuation installation'),
 @('snapshot','src/ViceSharp.Host.InProcess/Services/SnapshotServiceHost.Native.cs',1,160,'Explicit public native restore path'),
 @('snapshot','src/ViceSharp.Host.InProcess/Runtime/C64ViceSnapshotReader.cs',1,119,'Input validation and topology/module staging'),
 @('stager','src/ViceSharp.Host.InProcess/Runtime/NativeSnapshotStager.cs',1,98,'Private file, lease and detached state lifetime'),
 @('stager','src/ViceSharp.Core/Snapshots/ViceNativeFactory.cs',1,131,'Serialized native lease acquisition and release'),
 @('nativeRuntime','tools/immutable-vice/snapshot-runtime.c',1,95,'In-process pinned-stock-object ABI and single active native instance'),
 @('transaction','src/ViceSharp.Host.InProcess/Runtime/NativeSnapshotRestoreTransaction.cs',1,111,'Guarded managed commit, rollback and rollback-failure fault'),
 @('transaction','src/ViceSharp.Core/Snapshots/C64ViceSnapshotStateBridge.cs',128,181,'Explicit ordered state application'),
 @('reader','tests/ViceSharp.TestHarness/LockstepValidator.C64ExactObserver.cs',1,145,'Exact raw native observations and ordered bus extras'),
 @('comparator','tests/ViceSharp.TestHarness/LockstepValidator.C64Observer.cs',77,163,'Ordered equal-length field comparison and first difference'),
 @('capture','src/ViceSharp.Chips/Cpu/Mos6502.CycleExecution.cs',95,105,'Existing completed-transfer observer seam'),
 @('observer','tools/immutable-vice/clock-observer-x64sc.c',1,49,'External native clock wrappers'),
 @('observer','tools/immutable-vice/bus-observer.c',1,325,'External bus wrapper source; pinned by full file hash'),
 @('console','src/ViceSharp.Console/ViceSharp.Console.csproj',1,29,'Executable and actual project references'),
 @('subject','src/ViceSharp.Host.InProcess/ViceSharp.Host.InProcess.csproj',1,32,'Reused in-process implementation dependencies, not independent deployment'))
 $links=foreach($anchor in $anchors){[ordered]@{elementId=$anchor[0];source=Get-Pin (Join-Path $candidate $anchor[1]);lineStart=$anchor[2];lineEnd=$anchor[3];observation=$anchor[4]}}
 Write-Json @($links) 'source-element-links.json'
 $guidance=@('/home/sharpninja/.agents/skills/qbrain-plan-migration/SKILL.md','/home/sharpninja/.agents/skills/qbrain-plan-migration/references/migration.md','/home/sharpninja/.agents/skills/qbrain-plan-migration/references/schema-design-transformations.md','/home/sharpninja/.agents/skills/qbrain-plan-migration/assets/BDPv4-QBrain-Implementation-Plan-Template.yaml',(Join-Path $root 'docs/plans/BDPv4-QBrain-Implementation-Plan.schema.json'))
 Write-Json @($guidance|ForEach-Object{Get-Pin $_}) 'schema-guidance-pins.json'
 Write-Output "Mapped $($records.Count) records across $($phases.Count) existing phases";return
}
$mapping=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'coverage-mapping.json') -Raw|ConvertFrom-Json
$checks=[Collections.Generic.List[object]]::new()
function Add-Check([string]$Name,[bool]$Pass,[object]$Detail){$checks.Add([ordered]@{name=$Name;status=if($Pass){'PASS'}else{'FAIL'};detail=$Detail})}
Add-Check 'Unique selected records' (@($mapping.records).Count -eq 541 -and @($mapping.records|ForEach-Object{ $_.kind+'/'+$_.requirementId }|Sort-Object -Unique).Count -eq 541) @($mapping.records).Count
$criteria=@($mapping.records|ForEach-Object{$r=$_;foreach($id in $r.baselineCriterionIds){$r.kind+'/'+$r.requirementId+'/'+$id}})
Add-Check 'Exact baseline AC allocation' ($criteria.Count -eq 2237 -and @($criteria|Sort-Object -Unique).Count -eq 2237) $criteria.Count
Add-Check 'Zero AC identities retained without invention' (@($mapping.records|Where-Object zeroBaselineCriteria).Count -eq 2) @($mapping.records|Where-Object zeroBaselineCriteria|ForEach-Object requirementId)
$dsl=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'workspace.dsl') -Raw
foreach($element in @($mapping.records.c4ElementRefs|Sort-Object -Unique)){Add-Check ('Declared element '+$element) ($dsl -match ('(?m)^\s*'+[regex]::Escape($element)+'\s*=')) $element}
foreach($pin in (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'source-originals-manifest.json') -Raw|ConvertFrom-Json)){if($pin.path.StartsWith($candidate,[StringComparison]::Ordinal)){Add-Check ('Original source unchanged '+[IO.Path]::GetRelativePath($candidate,$pin.path)) ((Get-FileHash -LiteralPath $pin.path).Hash -ceq $pin.sha256 -and (Get-FileHash -LiteralPath $pin.copy).Hash -ceq $pin.sha256) $pin.sha256}}
$views=@('PhaseEContext','PhaseEContainers','PhaseERuntimeComponents','PhaseEValidationComponents')
foreach($view in $views){$svg=Join-Path $PSScriptRoot ('exports/structurizr-'+$view+'.svg');[xml]$doc=Get-Content -LiteralPath $svg -Raw;$text=@($doc.SelectNodes('//*[local-name()="text"]')|ForEach-Object InnerText)-join ' ';Add-Check ('Rendered valid SVG '+$view) ($doc.DocumentElement.LocalName -ceq 'svg' -and $text -notmatch 'Syntax Error|An error has occurred' -and $text.Length -gt 200) (Get-Pin $svg)}
$currentDsl=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'workspace.dsl')).Hash
$commands=@(Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.command.json' -Recurse -File|ForEach-Object{Get-Content -LiteralPath $_.FullName -Raw|ConvertFrom-Json}|Where-Object workspaceDslSha256 -CEQ $currentDsl)
foreach($toolAction in @('validate','export')){Add-Check ('Installed CLI '+$toolAction) (@($commands|Where-Object{ $_.arguments -contains $toolAction -and $_.exitCode -eq 0 }).Count -ge 1) @($commands|Where-Object{ $_.arguments -contains $toolAction })}
foreach($view in $views){Add-Check ('Render process '+$view) (@($commands|Where-Object{ $_.arguments -contains '-tsvg' -and ($_.arguments -join ' ') -match ('structurizr-'+$view+'\.puml$') -and $_.exitCode -eq 0 }).Count -eq 1) 'Offline PlantUML Smetana, not Graphviz'}
$summary=[ordered]@{generatedAt=(Get-Date -Format s);scope='Representation verification, not HV or product acceptance';pass=@($checks|Where-Object status -CEQ 'PASS').Count;fail=@($checks|Where-Object status -CEQ 'FAIL').Count;checks=@($checks);dsl=Get-Pin (Join-Path $PSScriptRoot 'workspace.dsl');tooling=@((Get-Pin '/home/sharpninja/.local/share/AssetReview/plantuml.jar'),(Get-Pin '/home/sharpninja/.local/share/AssetReview/jre/bin/java'));warnings=@('Initial CLI invocation exit0 emitted container-hostname logging error; retain raw stderr.','PlantUML default -version exit16 reports missing Graphviz; actual Smetana SVG render processes exit0.');acceptanceAuthorization=$false}
$reference=[ordered]@{tool='Structurizr DSL';workspaceDslRef='docs/architecture/phase-e/workspace.dsl';modelRevision='phase-e-existing-20261213-1';toolVersion='Structurizr CLI 2025.11.09; structurizr-java 5.0.2';viewKeys=@{systemContext=@('PhaseEContext');container=@('PhaseEContainers');component=@('PhaseERuntimeComponents','PhaseEValidationComponents');supplemental=@()};renderedViewRefs=@($views|ForEach-Object{'docs/architecture/phase-e/exports/structurizr-'+$_+'.svg'});coverageMappingRef='docs/architecture/phase-e/coverage-mapping.json'}
Write-Json $reference 'c4-model-reference.json'
$fullSchema=Get-Content -LiteralPath (Join-Path $root 'docs/plans/BDPv4-QBrain-Implementation-Plan.schema.json') -Raw|ConvertFrom-Json -AsHashtable
$fragmentSchema=@{'$schema'=$fullSchema['$schema'];'$defs'=$fullSchema['$defs'];'$ref'='#/$defs/c4Model'}
$schemaText=$fragmentSchema|ConvertTo-Json -Depth 100
Add-Check 'C4 fragment matches current c4Model schema' (Test-Json -Json ($reference|ConvertTo-Json -Depth 20) -Schema $schemaText -ErrorAction Stop) '#/$defs/c4Model; no extra fields'
Add-Check 'Required Context and Container views and rendered refs nonempty' ($reference.viewKeys.systemContext.Count -ge 1 -and $reference.viewKeys.container.Count -ge 1 -and $reference.renderedViewRefs.Count -ge 1) 'Architecture fields only, not overall plan readiness'
$summary.pass=@($checks|Where-Object status -CEQ 'PASS').Count;$summary.fail=@($checks|Where-Object status -CEQ 'FAIL').Count;$summary.checks=@($checks)
Write-Json $summary 'verification.json'
[pscustomobject]$summary|Select-Object pass,fail,dsl|ConvertTo-Json -Depth 5
if($summary.fail -gt 0){throw 'Representation verification has failures'}
