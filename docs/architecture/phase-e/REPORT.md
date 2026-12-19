2026-12-13 - Existing Phase E C4 representation for PLAN-PHASEE-001.

The source-backed model is available for parent migration integration. This changes representation only. It does not approve architecture, assert product acceptance, change task bindings or satisfy the overall plan readiness gate. Candidate source, canonical records, plan YAML, migration ledger and Git state were not mutated. No product build, test, emulator, Nuke or HV was launched.

Artifacts:

- `workspace.dsl`: model revision `phase-e-existing-20261213-1`, SHA-256 `824361637270F860876143D5C30D4AD5FC56786CD7C520925BC69BB1D767AE36`.
- `c4-model-reference.json`: exact schema-shaped `architecture.c4Model` integration object, without extra fields. Parent owns incorporation into the plan and ledger.
- `coverage-mapping.json`: all 541 baseline owning records (269 FR, 8 TR, 264 TEST), all 2,237 unique baseline AC identities and the five existing phase requirement allocations. Original plural `trIds`/`testIds` mappings are preserved. Current effective criterion IDs are included separately. This is architecture responsibility allocation, not an acceptance audit or a claim that every criterion of a shared record belongs to current Phase E.
- `source-element-links.json`: 25 source/line anchors for model elements, each with actual file SHA-256. `project-dependencies.json` records the 11 selected production project declarations and their compile-time references.
- `schema-guidance-pins.json`: matching migration skill, transformation guidance, template and current schema hashes. No schema or template was changed.
- `verification.json`: 66 PASS, 0 FAIL. It verifies unique coverage, retained zero-AC identities, declared elements, 33 unchanged selected candidate files and their retained copies, four actual SVGs, exact-revision CLI validation/export/render receipts, and the integration object's current `c4Model` schema.
- `source-originals-manifest.json`: 37 original files copied and hash verified, originals retained. `retained-revision-20261213T084209/manifest.json` additionally preserves the first authored DSL/tool/export/render revision (18 files). No files were moved or deleted.

Rendered views, generated from the exact final DSL:

- `exports/structurizr-PhaseEContext.svg`: operator, ViceSharp and pinned native reference boundary.
- `exports/structurizr-PhaseEContainers.svg`: existing desktop and console executables, selected managed validation process role, native observer boundary, file inputs and retained evidence.
- `exports/structurizr-PhaseERuntimeComponents.svg`: existing local Host services, composition, CPU, shared bus, board policy, clock, chips/peripherals and explicit public native VSF restore lifetime/transaction.
- `exports/structurizr-PhaseEValidationComponents.svg`: cases/independent fixtures, in-process subject, managed capture, raw native decoder and comparator. Components are warranted because Phase E concerns observation and restored-state boundaries inside these processes.

The associated `.puml` files and four rendered legend SVGs are also retained. The SVG XML is valid and contains actual diagram text; no image was fabricated or substituted. No remote PlantUML includes or network render service were used.

Installed tools and exact execution evidence:

- Actual CLI `version` output: Structurizr CLI `2025.11.09`, structurizr-java `5.0.2`, container Java `21.0.8/Eclipse Adoptium`. Receipt `tool-version-20261213T083905/cli-version.stdout.log`. Immutable cached Docker image `sha256:0399ac8e24c16e41277cfcec22caa29e4775013e5395c0720016828426d62749`, inspected before use. No pull or install was performed.
- Final DSL validation: `tool-validate-20261213T084307/validate.command.json`, exit 0, empty stdout/stderr, exact final DSL hash recorded.
- Final export: `tool-export-20261213T084308/export.command.json`, exit 0; actual `StructurizrPlantUMLExporter` wrote all four views and their legends.
- Actual renderer: bundled PlantUML `1.2026.10`, commit `a00edda`, using bundled Temurin Java `21.0.13.1+2`. `tool-render-20261213T084351/` contains each exact command, input PlantUML hash, final DSL hash, exit code and raw streams. All four view and four legend render processes exited 0 with empty stderr. Native Smetana layout was selected explicitly. Java executable and PlantUML jar hashes are in `verification.json`.
- Docker commands were isolated with `--pull=never --network none --hostname localhost`; only this architecture artifact directory was mounted. Candidate source and managed/native product outputs were not mounted.

Read commands, run from the root workspace in PowerShell:

```powershell
Get-Content -LiteralPath docs/architecture/phase-e/REPORT.md -Raw
Get-Content -LiteralPath docs/architecture/phase-e/workspace.dsl -Raw
Get-Content -LiteralPath docs/architecture/phase-e/c4-model-reference.json -Raw
Get-Content -LiteralPath docs/architecture/phase-e/verification.json -Raw
Get-Content -LiteralPath docs/architecture/phase-e/session-readback.json -Raw
```

Reproduction commands for documentation only, after script parser and PSScriptAnalyzer checks:

```powershell
& docs/architecture/phase-e/Invoke-Structurizr.ps1 -Mode Validate -WhatIf
& docs/architecture/phase-e/Invoke-Structurizr.ps1 -Mode Validate
& docs/architecture/phase-e/Invoke-Structurizr.ps1 -Mode Export -WhatIf
& docs/architecture/phase-e/Invoke-Structurizr.ps1 -Mode Export
& docs/architecture/phase-e/Invoke-Structurizr.ps1 -Mode Render -WhatIf
& docs/architecture/phase-e/Invoke-Structurizr.ps1 -Mode Render
```

All authored PowerShell scripts were parsed and checked with PSScriptAnalyzer at Warning and Error before execution; findings 0. Mutation helpers received WhatIf before actual receipt writes. Retain the current authored revision before rerunning export/render because those tool outputs use stable filenames.

Actual semantic qualifications and remaining parent integration work:

1. Host, Host.InProcess, Core and Chips are libraries. The desktop executable starts its gRPC host in the same process (`InProcessGrpcHost.cs:59-95` and `GrpcHostServiceAdapters.cs:16-64`). They must not become separate service containers merely because project names contain Host. Console has a different project dependency set and directly composes emulation. The validation container denotes each selected existing test/operational process, not a new persistent service or a claim that all tests execute together.
2. Runtime components and the validation subject reuse the same libraries. Runtime-call arrows in the DSL are distinct from compile-time `ProjectReference` edges in the dependency artifact. An instantiated chip object used by a board does not imply a Chips-to-Core compile dependency. No CQRS architecture is invented for the current code.
3. The bus is parameterized and the board supplies modifiers/callbacks. Actual `BasicBus` still has its C64 memory fast path. This representation preserves that source fact rather than claiming complete machine independence. CPU staging and packed fetch remain profile choices, not universal behavior for every machine/profile.
4. The externally instrumented native observer executable and loaded native snapshot library are different boundaries. Both derive authority from pinned VICE `cc67418cba58e71d8e70fd353e9de47199ad2075`. External clock wrappers include the already-existing steal-loop observation path; the model does not claim every wrapper is a simple call-through or that upstream native sources were modified.
5. The VSF view represents explicit public native restore: validate/prepare, lease/private-file native stage, detached READY capture, lease release, guarded managed commit/rollback. It does not assert completion of future default UI/protocol routing or future Phase F/G work. Existing broader shared TR/TEST criteria retain their scope; diagram allocation is not acceptance authorization.
6. Parent owns exact existing task identities and integration. The five phase IDs and their literal current requirement sets are read from `delivery.phases`; no TODO/native TaskGroup binding query was duplicated, no task identity was invented, and no binding state was changed. Binding readback and full plan readiness remain outside this worker's verification. The original `uiImpact: none` intent is preserved. Showing the pre-existing desktop process does not request UI work.
7. The requirement denominator is the frozen plan baseline, SHA `D1EED589D2A1B2BE0CB0244DDB2D8E6CA53969BA1B2BAF14BCE1C829E6C2BCEC`. The selected IDs are joined to the retained live effective read `req-20261213T140805Z-fd3a`, SHA `F593FED75B6F542A6FA909ECF4718E70F624B6962D1F0F13BD044AFD9FD3E19E`. The baseline's two zero-AC records, `TEST-SNP-001` and `TEST-X64SC-LOCKSTEP-001`, remain present without fabricated AC or completion state. The map is not a new whole-workspace requirements inventory.

Retained failed diagnostics and corrections:

- Initial Structurizr validation/export exited 0 but emitted an offline container-hostname logging error. Those initial streams remain under `tool-validate-20261213T083906/` and `tool-export-20261213T083922/`. Giving the documentation container its own resolvable localhost hostname removed that error. Final exact-revision validation/export have empty stderr.
- PlantUML's default `-version` check exits 16 and reports missing Graphviz. This is a real tool-environment diagnostic, not a product failure. The actual Smetana SVG rendering commands all exit 0; no Graphviz availability is claimed.
- The first local receipt-verification attempt hit a PowerShell parameter-name collision (`Mode` versus a loop variable). I corrected that receipt helper to use a distinct local name. The subsequent artifact verification is 66 PASS/0 FAIL. The command failure was not a product test or DSL validation failure; its chronology is retained in `operational-notes.json` and the linked MCP turn.

Current representation checks have no FAIL. Two intentionally unadjudicated items are parent task-binding/full-plan integration and independent semantic/acceptance review. Neither was executed or claimed by this worker. No architecture redesign decision was needed; the distinctions above resolve the source/model ambiguities without changing the architecture.

Own session `Codex-20261212T131440Z-plugin-session`, request `req-20261213T142751Z-phase-e-c4-representation`, linked parent session `Codex-20261129T160833Z-plugin-session`, request `req-20261213T054838Z-unit-test-paths`. Exact completed live readback is in `session-readback.json`; final artifact hashes are in `artifact-manifest.json`.

Accuracy 98% for the bounded representation: actual source/tool/schema pins and process results retained, with inference limits explicit. Completeness 98% for this worker's scope: requested DSL, coverage, Context/Container and warranted Component renders present; parent bindings and independent acceptance intentionally excluded. This is self-verification, not an HV verdict or approval.
