# ViceSharp dependency upgrade plan

Status: proposed for approval. The baseline is `develop` at `888465f2`. The version manifests were identical on that revision and `origin/main` at the time of the inventory. The plan makes no changes to existing work in the checkout.

Keep `net10.0`, the existing .NET 10 platform TFMs, the generator's `netstandard2.0` package target, and the existing language version settings. The only SDK proposal is the .NET 10 servicing SDK `10.0.405`, with the current `latestFeature` roll-forward policy. No .NET 11 SDK, workload, runtime, or framework migration is in scope. A package whose major version is 11 is eligible only if NuGet resolves its compatible .NET 10 assets and the .NET 10 runtime gate passes. The SDK release metadata lists `10.0.405` with runtime `10.0.16`. [Microsoft .NET 10 release metadata](https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/10.0/releases.json)

## Scope and acceptance

The inventory covers 42 distinct direct package IDs and 137 project-level reference occurrences across 49 tracked project files, including the WiX SDK and packages declared directly by the Nuke project. The shared Meziantou reference is imported into every C# project through `Directory.Build.targets`. Conditional project declarations are counted by occurrence. No tracked NuGet lockfile or .NET tool manifest participates. The appendix records each declaration and consumer. Published package versions, target frameworks and dependency ranges were read from NuGet.org. Registry compatibility is a prerequisite. Restore, compiler, runtime, and packaging compatibility are established by the implementation gates below.

QBrain confirmed `TR-DEPS-202607-001` and `TEST-DEPS-202607-001` for stable dependency currency, plus `TR-BUILD-001`, `TR-PLAT-001`, `TEST-BASELINE-CORRECTNESS-001`, `TEST-GRPC-001`, `TEST-UISET-002`, and `TR-ROMM-SEC-001`. Use the existing product acceptance criteria for the behavior affected by each upgrade. SDK, analyzers, installers, test runners, and build tools have validation checks without additional product acceptance criteria. If a regression is found and repaired, use the most directly responsible product requirement and record a regression criterion only when it is missing.

For each task group, branch from its prerequisite commit, capture a green unchanged baseline using its listed commands, and retain the exact commands, SDK, package graph, test identities, TRX, diagnostics, and exit codes. Where a product assertion needs strengthening, prove it first with correct mock and deliberately incorrect mock data, then bind the same assertion to the real implementation. Run one focused validation batch per task group. Require zero warnings promoted to errors, zero failures and zero skips in the selected applicable lanes, and no test discovery loss. Exclude opt-in and platform-inapplicable integration tests from the selected denominator and show those exclusions. Preserve VICE parity and matched fixture behavior. Stop the group and revert its commit on any unresolved compatibility failure. Groups 10 through 12 have explicit prerequisites before they may start.

## Ordered task groups

Run the Nuke commands below from the root using `pwsh -NoProfile -NonInteractive -File ./build.ps1`. Resolve a fresh `TestResults` path per run with `--test-results-directory` where supported. Project-specific `dotnet test` commands use `-c Release --logger trx --results-directory <fresh-result-directory>` and retain the stated filter. Use an explicitly checked unused X11 display number on Wayland for visible desktop tests. Windows parity validation applies to desktop changes only. Build the Windows desktop test binaries on Linux, copy over SSH, and execute on LEGION2 with C: or E: scratch. The WiX installer gate itself runs on Windows. Keep ordinary emulator and package-only validation on Linux.

1. **SDK and tool host.** Move the SDK floor from `10.0.301` to `10.0.405`, retaining `latestFeature`. Verify the selected SDK and runtime on both hosts with `dotnet --version` and `dotnet --list-runtimes`. Run `Compile`, `BuildTest`, `Test`, and `PackNuget --package-version-override 1.5.0` on Linux in local scratch. The `1.5.0` pack is a reproducible local inspection only and must not be pushed. Capture SDK assembly identities before and after. Keep Nuke `10.1.0` and `NuGet.Packaging 7.9.0`. The current SDK supplies `NuGet.Frameworks`, `NuGet.Packaging`, `NuGet.Configuration`, and `NuGet.Versioning` at `7.9.0.0`. The `10.0.405` SDK source still pins its NuGet components to the 7.9.0 train. The published `7.9.1` Frameworks and Packaging DLLs have identity `7.9.1.0`. Keep them and 8.0.1 out of the shared Nuke/MSBuild load context. Bump build-only `System.Security.Cryptography.Xml` to `10.0.16`, the servicing line aligned with the SDK-hosted `System.Security.Cryptography.Xml` and `Pkcs` 10.0 assembly identities. Keep dependency versions direct in `_build.csproj` for the existing central-management opt-out. [SDK component manifest](https://github.com/dotnet/sdk/blob/v10.0.405/eng/Version.Details.xml)

2. **VSTest and coverage infrastructure.** Bump `Microsoft.NET.Test.Sdk` to `18.13.0`, the Visual Studio xUnit adapter to `4.0.2`, and `coverlet.collector` to `10.1.1`. Hold the xUnit core at `3.2.2`. `Avalonia.Headless.XUnit 12.2.2` requires extensibility core `[3.2.2, 4.0.0)`, and the newest `xunit.v3` package is `4.0.4`. Keep the current VSTest workflow. Run `Test`, `BuildTest`, `HostIntegrationTest`, and `RommDesktopTest`. Run `dotnet test tests/ViceSharp.Library.Tests/ViceSharp.Library.Tests.csproj --collect 'XPlat Code Coverage'` and confirm the TRX and `coverage.cobertura.xml`. Compare project and method identities against the unchanged baseline. [xUnit adapter release notes](https://xunit.net/releases/visualstudio/4.0.2)

3. **Assertion and mocking packages.** Bump `FluentAssertions` to `8.12.0` and `NSubstitute` to `6.2.0` in separate PRs after group 2. Both have compatible assets. The NSubstitute major changes argument matching, so run `Test`, `HostIntegrationTest`, and `AppExceptionMockTest`, and explicitly confirm existing negative controls reject wrong interaction counts, generic arguments, and unexpected exceptions. FluentAssertions uses its existing major and policy. Run `Test` and `RommDesktopTest` for assertion and failure-message consumers. Preserve all product assertions. [NSubstitute releases](https://github.com/nsubstitute/NSubstitute/releases)

4. **Roslyn consumers and analyzers.** In the ordinary test processes that reference Roslyn as a library, use `Microsoft.CodeAnalysis.CSharp 5.13.0`. Keep the packaged `ViceSharp.SourceGen` compiler API reference at `5.6.0` using a project override tied to a centrally declared version property. That preserves the current external compiler floor. The .NET 10 SDK in use has Roslyn assembly `5.9.0.0`, and 10.0.405 remains on the 5.9 compiler train. A generator referencing 5.13 cannot load in that compiler. Bump `Microsoft.CodeAnalysis.Analyzers` to `5.13.0` in this same group. Its inspected analyzer references compiler API `4.12.0.0`. Bump `Meziantou.Analyzer` separately to `3.0.358`, whose package contains compiler-specific 5.6 and 5.9 assets. Run `Compile`, `Test`, `BuildTest`, and `PackNuget`. Verify the generator still produces device registrations in real Core/Host builds and is packed under `analyzers/dotnet/cs`. Run `dotnet test tests/ViceSharp.Library.IntegrationTests/ViceSharp.Library.IntegrationTests.csproj --filter 'FullyQualifiedName~Packaging'`. Retain the before/after analyzer diagnostics and reject missing analyzers, suppressions, or weakened tests. [Compiler compatibility diagnostics](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-messages/source-generator-errors)

5. **Configuration, logging, and hosted services.** Bump the six direct `Microsoft.Extensions.*` references together to `11.0.1`. Their NuGet manifests explicitly include `net10.0` groups. Keep `Microsoft.AspNetCore.TestHost` on `10.0.16` in group 6 because its `11.0.1` package only has `net11.0`. Restore first and confirm a single coherent Extensions graph with no downgrades. Run `Compile`, `Test`, `HostIntegrationTest`, `RommDesktopTest`, and `PackNuget`. Specifically compare config precedence and defaults, logging provider activation, host startup and disposal, and package consumer startup in a separate `net10.0` project. If the .NET 10 shared framework or a runtime consumer rejects the 11.0.1 graph, record the exact exception or solver edge and roll this group back to the same-family `10.0.16` servicing baseline for a reviewed ceiling confirmation. Do not change the runtime target to make a restore pass.

6. **Protocol and host transport.** After group 5, bump `Google.Protobuf` to `3.37.1`, the four gRPC runtime/client/server packages to `2.85.0`, `Grpc.Tools` to `2.86.0`, and `Microsoft.AspNetCore.TestHost` to `10.0.16`. `Grpc.AspNetCore 2.85.0` declares floors of Protobuf `3.36.2` and Tools `2.85.0` and its server/client dependencies stay on `2.85.0`. `Grpc.Tools` is independent build-time generation. Retain `PrivateAssets=All`. Run `Compile`, `HostIntegrationTest`, and `PackNuget`, plus Harness with `FullyQualifiedName~GrpcContractTests|FullyQualifiedName~GrpcHostProtocolClientTests|FullyQualifiedName~GrpcHostServiceAdaptersTests|FullyQualifiedName~InProcessGrpcHostTests|FullyQualifiedName~GrpcSessionLossRecoveryTests`. Compare generated message descriptors, reflection, native/Kestrel connection lifetime, disconnect projection, and the exported protocol package. No changes to protocol definitions are planned.

7. **YAML and RomM.** Bump `YamlDotNet` and `Vecc.YamlDotNet.Analyzers.StaticGenerator` together to `18.1.1`. Keep both RomM client packages at `1.0.1`, their newest stable versions. In a separate PR bump `System.Security.Cryptography.ProtectedData` to `11.0.1`, which has `net10.0` assets. Validate existing platform dispatch and stored connection compatibility. Run `Compile`, `Test`, and `PackNuget` for YAML and check the architecture generator, fixture parsing, and snapshot configuration without changing formats. Run `RommDesktopTest --romm-contract-mocks` before any RomM production edits, then `RommDesktopTest` and `HostIntegrationTest`. Retain tests for bearer token isolation, explicit connection scopes and the Linux secret-service path. If Windows desktop behavior is affected, run the copied Windows desktop scope against protected settings round-trip on LEGION2. Do not put absolute host paths in unit tests.

8. **Avalonia desktop family and visual validation.** After groups 2 and 6, move all seven `Avalonia*` references together to `12.2.2`. The Android package requires `net10.0-android36.0` and the iOS package requires `net10.0-ios26.0`, the same asset floors as the current pins. Validate fallback and real workloads separately and report an unavailable SDK/workload as a blocked applicable lane. Bump `SharpNinja.Avalonia.RemoteControl.Server` to `0.8.0` in a follow-up PR using the same desktop gates. It declares Avalonia `12.0.5` and gRPC `2.80.0` as minimums and brings in sibling protocol/runtime packages at `0.8.0`. Run `Compile`, `Test`, `HostIntegrationTest`, `RommDesktopTest`, and `AppExceptionMockTest`. Capture the desktop smoke or screenshots for window startup, dialogs, input, settings inventory, both VIC-II models where they exercise the render surface, and RomM launch. On Linux run `PrepareDesktopValidation --desktop-validation-output <fresh-directory> --desktop-validation-execution-root <LEGION2-C-or-E-path>`, copy over SSH, and invoke `RunPrebuiltTests --prebuilt-test-assembly <copied-dll> --prebuilt-test-filter <baseline-filter> --prebuilt-required-methods <baseline-methods> --prebuilt-test-output <fresh-result-directory>` for the desktop unit and integration lanes. Run `PackAppImage` on a branch that includes the current `main` packaging target and verify the packaged desktop starts.

9. **CLI and review tool.** Use separate PRs to move `System.CommandLine` to `3.0.1` and `SharpNinja.aiUnit` to `3.0.0`. These are major packages with `net10.0` assets. For the CLI run `dotnet test tests/ViceSharp.RemoteControlCli.Tests/ViceSharp.RemoteControlCli.Tests.csproj` and verify `RemoteControlCommandFactoryTests`, option/argument defaults, stdout, error and exit-code contracts for caps, dump, click, set, and frame. Run the live readback scope tied to `TEST-UISET-002` against group 8. For aiUnit run `dotnet test tests/ViceSharp.AiReview.Tests/ViceSharp.AiReview.Tests.csproj`, exercising mock provider response, cancellation, and configuration without live model calls. aiUnit 3.0.0 declares xUnit extensibility 3.2.2 as its floor. Do not advance the shared xUnit core to adopt it.

10. **Benchmark reproduction.** Keep `BenchmarkDotNet 0.15.8`; it is the latest stable. Run a Release build of `tests/ViceSharp.Benchmarks/ViceSharp.Benchmarks.csproj` and one existing baseline benchmark if adjacent analyzer or shared library groups affect the benchmark lane. Retain its host/build inputs and treat performance variation separately from emulator cycle parity.

11. **Windows installer migration.** Target `WixToolset.Sdk 7.0.1` after the desktop build is green, in a separate PR starting from `5.0.2`. Confirm the owner can accept the upstream EULA and applicable maintenance terms before implementing. The v7 `Files` relative-path behavior changed. Keep the existing absolute `PublishedRoot` from Nuke, application payload, upgrade identity, and production/debug settings. Run `PublishMsi --configuration Release --msi-version-override 1.5.0` on LEGION2 using isolated scratch, inspect MSI `ProductVersion`, `UpgradeCode`, component roster and ARM/x64 claims, then test the Windows x64 install, launch, upgrade from `1.4.0`, and uninstall in an isolated environment. Run `PublishWinget --publish-dry-run --msi-version-override 1.5.0 --skip PublishGitHubRelease` against that local MSI and validate its manifests. No tag, release, installer overwrite, or upstream submission is part of this gate. If the legal prerequisite is unmet or the upgrade fails this gate, retain `5.0.2` and record why. [WiX release notes](https://docs.firegiant.com/wix/whatsnew/releasenotes/)

12. **Cumulative gates and rollback.** Merge group PRs only after their prerequisites pass. Rerun ordinary Linux `Test`, `BuildTest`, `HostIntegrationTest`, `RommDesktopTest`, `DeterminismTest`, `NativeSnapshotFixtureContractTest`, and `NativeSnapshotCompatibilityTest`, plus the desktop and installer checks appropriate to the changes. Retain raw TRX, discovery comparison, current result denominators, per-PR dependency deltas, and SHA-256 pins for candidate packages/fixtures. If a group is red, revert that group's isolated commit or PR and run its baseline gate again. Never suppress a restore downgrade, analyzer warning, failed assertion, or skipped case to advance. Recompute later groups against the last green graph and record any lower version ceiling with exact registry or runtime evidence. Before any tracked done state, run independent hostile validation under the current plan, supplying all unit TRX and in-scope integration TRX. The reviewer reads the evidence without rerunning builds or tests. Require AGREE at or above 98 percent accuracy and completeness.

## Dependency and consumer inventory

“Registry latest” means highest numeric non-prerelease version reported by the NuGet.org flat-container index on 2026-12-18. References with conditional framework or build selectors retain those selectors. Linux and Windows use the same package pins.

### `Avalonia`

Current `12.0.5`. Proposed [12.2.2](https://www.nuget.org/packages/Avalonia/12.2.2). Registry latest `12.2.2`.

- `src/ViceSharp.AdhocHelper/ViceSharp.AdhocHelper.csproj` on `net10.0`.
- `src/ViceSharp.Avalonia/ViceSharp.Avalonia.csproj` on `net10.0`.
- `src/ViceSharp.Host.Android/ViceSharp.Host.Android.csproj` on `net10.0`, `net10.0-android` with `'$(ViceSharpHostAndroidFallback)' != 'false'`.
- `src/ViceSharp.Host.Android/ViceSharp.Host.Android.csproj` on `net10.0`, `net10.0-android` with `'$(ViceSharpHostAndroidFallback)' == 'false'`.
- `src/ViceSharp.Host.iOS/ViceSharp.Host.iOS.csproj` on `net10.0`, `net10.0-ios` with `'$(ViceSharpHostIosFallback)' != 'false'`.
- `src/ViceSharp.Host.iOS/ViceSharp.Host.iOS.csproj` on `net10.0`, `net10.0-ios` with `'$(ViceSharpHostIosFallback)' == 'false'`.
- `src/ViceSharp.Host.MacOS/ViceSharp.Host.MacOS.csproj` on `net10.0`.
- `src/ViceSharp.Host.Xbox/ViceSharp.Host.Xbox.csproj` on `net10.0`.

### `Avalonia.Android`

Current `12.0.5`. Proposed [12.2.2](https://www.nuget.org/packages/Avalonia.Android/12.2.2). Registry latest `12.2.2`.

- `src/ViceSharp.Host.Android/ViceSharp.Host.Android.csproj` on `net10.0`, `net10.0-android` with `'$(ViceSharpHostAndroidFallback)' == 'false'`.

### `Avalonia.Desktop`

Current `12.0.5`. Proposed [12.2.2](https://www.nuget.org/packages/Avalonia.Desktop/12.2.2). Registry latest `12.2.2`.

- `src/ViceSharp.AdhocHelper/ViceSharp.AdhocHelper.csproj` on `net10.0`.
- `src/ViceSharp.Avalonia/ViceSharp.Avalonia.csproj` on `net10.0`.
- `src/ViceSharp.Host.Android/ViceSharp.Host.Android.csproj` on `net10.0`, `net10.0-android` with `'$(ViceSharpHostAndroidFallback)' != 'false'`.
- `src/ViceSharp.Host.iOS/ViceSharp.Host.iOS.csproj` on `net10.0`, `net10.0-ios` with `'$(ViceSharpHostIosFallback)' != 'false'`.
- `src/ViceSharp.Host.MacOS/ViceSharp.Host.MacOS.csproj` on `net10.0`.
- `src/ViceSharp.Host.Xbox/ViceSharp.Host.Xbox.csproj` on `net10.0`.

### `Avalonia.Fonts.Inter`

Current `12.0.5`. Proposed [12.2.2](https://www.nuget.org/packages/Avalonia.Fonts.Inter/12.2.2). Registry latest `12.2.2`.

- `src/ViceSharp.AdhocHelper/ViceSharp.AdhocHelper.csproj` on `net10.0`.
- `src/ViceSharp.Avalonia/ViceSharp.Avalonia.csproj` on `net10.0`.
- `src/ViceSharp.Host.Android/ViceSharp.Host.Android.csproj` on `net10.0`, `net10.0-android` with `'$(ViceSharpHostAndroidFallback)' != 'false'`.
- `src/ViceSharp.Host.Android/ViceSharp.Host.Android.csproj` on `net10.0`, `net10.0-android` with `'$(ViceSharpHostAndroidFallback)' == 'false'`.
- `src/ViceSharp.Host.iOS/ViceSharp.Host.iOS.csproj` on `net10.0`, `net10.0-ios` with `'$(ViceSharpHostIosFallback)' != 'false'`.
- `src/ViceSharp.Host.iOS/ViceSharp.Host.iOS.csproj` on `net10.0`, `net10.0-ios` with `'$(ViceSharpHostIosFallback)' == 'false'`.
- `src/ViceSharp.Host.MacOS/ViceSharp.Host.MacOS.csproj` on `net10.0`.
- `src/ViceSharp.Host.Xbox/ViceSharp.Host.Xbox.csproj` on `net10.0`.

### `Avalonia.Headless.XUnit`

Current `12.0.5`. Proposed [12.2.2](https://www.nuget.org/packages/Avalonia.Headless.XUnit/12.2.2). Registry latest `12.2.2`.

- `tests/ViceSharp.Heads.IntegrationTests/ViceSharp.Heads.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.Tests/ViceSharp.Heads.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Host.IntegrationTests/ViceSharp.Host.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.TestHarness/ViceSharp.TestHarness.csproj` on `net10.0`.

### `Avalonia.iOS`

Current `12.0.5`. Proposed [12.2.2](https://www.nuget.org/packages/Avalonia.iOS/12.2.2). Registry latest `12.2.2`.

- `src/ViceSharp.Host.iOS/ViceSharp.Host.iOS.csproj` on `net10.0`, `net10.0-ios` with `'$(ViceSharpHostIosFallback)' == 'false'`.

### `Avalonia.Themes.Fluent`

Current `12.0.5`. Proposed [12.2.2](https://www.nuget.org/packages/Avalonia.Themes.Fluent/12.2.2). Registry latest `12.2.2`.

- `src/ViceSharp.AdhocHelper/ViceSharp.AdhocHelper.csproj` on `net10.0`.
- `src/ViceSharp.Avalonia/ViceSharp.Avalonia.csproj` on `net10.0`.
- `src/ViceSharp.Host.Android/ViceSharp.Host.Android.csproj` on `net10.0`, `net10.0-android` with `'$(ViceSharpHostAndroidFallback)' != 'false'`.
- `src/ViceSharp.Host.Android/ViceSharp.Host.Android.csproj` on `net10.0`, `net10.0-android` with `'$(ViceSharpHostAndroidFallback)' == 'false'`.
- `src/ViceSharp.Host.iOS/ViceSharp.Host.iOS.csproj` on `net10.0`, `net10.0-ios` with `'$(ViceSharpHostIosFallback)' != 'false'`.
- `src/ViceSharp.Host.iOS/ViceSharp.Host.iOS.csproj` on `net10.0`, `net10.0-ios` with `'$(ViceSharpHostIosFallback)' == 'false'`.
- `src/ViceSharp.Host.MacOS/ViceSharp.Host.MacOS.csproj` on `net10.0`.
- `src/ViceSharp.Host.Xbox/ViceSharp.Host.Xbox.csproj` on `net10.0`.

### `BenchmarkDotNet`

Current `0.15.8`. Proposed [0.15.8](https://www.nuget.org/packages/BenchmarkDotNet/0.15.8). Registry latest `0.15.8`.

- `tests/ViceSharp.Benchmarks/ViceSharp.Benchmarks.csproj` on `net10.0`.

### `coverlet.collector`

Current `10.0.1`. Proposed [10.1.1](https://www.nuget.org/packages/coverlet.collector/10.1.1). Registry latest `10.1.1`.

- `tests/ViceSharp.AiReview.Tests/ViceSharp.AiReview.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.IntegrationTests/ViceSharp.Heads.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.Tests/ViceSharp.Heads.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.IntegrationTests/ViceSharp.Library.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.Tests/ViceSharp.Library.Tests.csproj` on `net10.0`.

### `FluentAssertions`

Current `8.10.0`. Proposed [8.12.0](https://www.nuget.org/packages/FluentAssertions/8.12.0). Registry latest `8.12.0`.

- `tests/ViceSharp.Heads.IntegrationTests/ViceSharp.Heads.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.Tests/ViceSharp.Heads.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Host.IntegrationTests/ViceSharp.Host.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.IntegrationTests/ViceSharp.Library.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.Tests/ViceSharp.Library.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.TestHarness/ViceSharp.TestHarness.csproj` on `net10.0`.

### `Google.Protobuf`

Current `3.35.1`. Proposed [3.37.1](https://www.nuget.org/packages/Google.Protobuf/3.37.1). Registry latest `3.37.1`.

- `src/ViceSharp.Protocol/ViceSharp.Protocol.csproj` on `net10.0`.

### `Grpc.AspNetCore`

Current `2.80.0`. Proposed [2.85.0](https://www.nuget.org/packages/Grpc.AspNetCore/2.85.0). Registry latest `2.85.0`.

- `src/ViceSharp.Host/ViceSharp.Host.csproj` on `net10.0`.

### `Grpc.AspNetCore.Server.Reflection`

Current `2.80.0`. Proposed [2.85.0](https://www.nuget.org/packages/Grpc.AspNetCore.Server.Reflection/2.85.0). Registry latest `2.85.0`.

- `src/ViceSharp.Host/ViceSharp.Host.csproj` on `net10.0`.

### `Grpc.Core.Api`

Current `2.80.0`. Proposed [2.85.0](https://www.nuget.org/packages/Grpc.Core.Api/2.85.0). Registry latest `2.85.0`.

- `src/ViceSharp.Protocol/ViceSharp.Protocol.csproj` on `net10.0`.

### `Grpc.Net.Client`

Current `2.80.0`. Proposed [2.85.0](https://www.nuget.org/packages/Grpc.Net.Client/2.85.0). Registry latest `2.85.0`.

- `src/ViceSharp.Avalonia/ViceSharp.Avalonia.csproj` on `net10.0`.
- `tests/ViceSharp.TestHarness/ViceSharp.TestHarness.csproj` on `net10.0`.

### `Grpc.Tools`

Current `2.82.0`. Proposed [2.86.0](https://www.nuget.org/packages/Grpc.Tools/2.86.0). Registry latest `2.86.0`.

- `src/ViceSharp.Protocol/ViceSharp.Protocol.csproj` on `net10.0`.

### `Meziantou.Analyzer`

Current `3.0.320`. Proposed [3.0.358](https://www.nuget.org/packages/Meziantou.Analyzer/3.0.358). Registry latest `3.0.358`.

- Imported into every C# project by `Directory.Build.targets`. Central and opt-out projects use the same `MeziantouAnalyzerVersion`.

### `Microsoft.AspNetCore.TestHost`

Current `10.0.9`. Proposed [10.0.16](https://www.nuget.org/packages/Microsoft.AspNetCore.TestHost/10.0.16). Registry latest `11.0.1`.

- `tests/ViceSharp.TestHarness/ViceSharp.TestHarness.csproj` on `net10.0`.

### `Microsoft.CodeAnalysis.Analyzers`

Current `5.6.0`. Proposed [5.13.0](https://www.nuget.org/packages/Microsoft.CodeAnalysis.Analyzers/5.13.0). Registry latest `5.13.0`.

- `src/ViceSharp.SourceGen/ViceSharp.SourceGen.csproj` on `netstandard2.0`.

### `Microsoft.CodeAnalysis.CSharp`

Current `5.6.0`. Proposed [5.6.0 for the generator, 5.13.0 for the runtime test consumer](https://www.nuget.org/packages/Microsoft.CodeAnalysis.CSharp). Registry latest `5.13.0`.

- `src/ViceSharp.SourceGen/ViceSharp.SourceGen.csproj` on `netstandard2.0`.
- `tests/ViceSharp.Library.IntegrationTests/ViceSharp.Library.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.Tests/ViceSharp.Library.Tests.csproj` on `net10.0`.

### `Microsoft.Extensions.Configuration`

Current `10.0.9`. Proposed [11.0.1](https://www.nuget.org/packages/Microsoft.Extensions.Configuration/11.0.1). Registry latest `11.0.1`.

- `src/ViceSharp.Core.Package/ViceSharp.Core.Package.csproj` on `net10.0`.
- `src/ViceSharp.Core/ViceSharp.Core.csproj` on `net10.0`.

### `Microsoft.Extensions.Configuration.Abstractions`

Current `10.0.9`. Proposed [11.0.1](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Abstractions/11.0.1). Registry latest `11.0.1`.

- `src/ViceSharp.Core.Package/ViceSharp.Core.Package.csproj` on `net10.0`.
- `src/ViceSharp.Core/ViceSharp.Core.csproj` on `net10.0`.

### `Microsoft.Extensions.Hosting.Abstractions`

Current `10.0.9`. Proposed [11.0.1](https://www.nuget.org/packages/Microsoft.Extensions.Hosting.Abstractions/11.0.1). Registry latest `11.0.1`.

- `src/ViceSharp.Host.InProcess/ViceSharp.Host.InProcess.csproj` on `net10.0`.

### `Microsoft.Extensions.Logging`

Current `10.0.9`. Proposed [11.0.1](https://www.nuget.org/packages/Microsoft.Extensions.Logging/11.0.1). Registry latest `11.0.1`.

- `src/ViceSharp.Abstractions/ViceSharp.Abstractions.csproj` on `net10.0`.
- `src/ViceSharp.Xbox/ViceSharp.Xbox.csproj` on `net10.0`, `net10.0-windows10.0.26100.0`.

### `Microsoft.Extensions.Logging.Console`

Current `10.0.9`. Proposed [11.0.1](https://www.nuget.org/packages/Microsoft.Extensions.Logging.Console/11.0.1). Registry latest `11.0.1`.

- `src/ViceSharp.Xbox/ViceSharp.Xbox.csproj` on `net10.0`, `net10.0-windows10.0.26100.0`.

### `Microsoft.Extensions.Logging.Debug`

Current `10.0.9`. Proposed [11.0.1](https://www.nuget.org/packages/Microsoft.Extensions.Logging.Debug/11.0.1). Registry latest `11.0.1`.

- `src/ViceSharp.Xbox/ViceSharp.Xbox.csproj` on `net10.0`, `net10.0-windows10.0.26100.0`.

### `Microsoft.NET.Test.Sdk`

Current `18.7.0`. Proposed [18.13.0](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/18.13.0). Registry latest `18.13.0`.

- `build.integration.tests/ViceSharp.Build.IntegrationTests.csproj` on `net10.0`.
- `build.tests/ViceSharp.Build.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.AiReview.Tests/ViceSharp.AiReview.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.IntegrationTests/ViceSharp.Heads.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.Tests/ViceSharp.Heads.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Host.IntegrationTests/ViceSharp.Host.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.IntegrationTests/ViceSharp.Library.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.Tests/ViceSharp.Library.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.NativeClockProbe.IntegrationTests/ViceSharp.NativeClockProbe.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.NativeClockProbe.Tests/ViceSharp.NativeClockProbe.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.OracleContract.Tests/ViceSharp.OracleContract.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.RemoteControlCli.Tests/ViceSharp.RemoteControlCli.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.TestHarness/ViceSharp.TestHarness.csproj` on `net10.0`.
- `tests/ViceSharp.VsfCompatibility.IntegrationTests/ViceSharp.VsfCompatibility.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.VsfCompatibility.Tests/ViceSharp.VsfCompatibility.Tests.csproj` on `net10.0`.

### `NSubstitute`

Current `5.3.0`. Proposed [6.2.0](https://www.nuget.org/packages/NSubstitute/6.2.0). Registry latest `6.2.0`.

- `tests/ViceSharp.Host.IntegrationTests/ViceSharp.Host.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.NativeClockProbe.IntegrationTests/ViceSharp.NativeClockProbe.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.NativeClockProbe.Tests/ViceSharp.NativeClockProbe.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.OracleContract.Tests/ViceSharp.OracleContract.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.TestHarness/ViceSharp.TestHarness.csproj` on `net10.0`.
- `tests/ViceSharp.VsfCompatibility.Tests/ViceSharp.VsfCompatibility.Tests.csproj` on `net10.0`.

### `NuGet.Packaging`

Current `7.9.0`. Proposed [7.9.0](https://www.nuget.org/packages/NuGet.Packaging/7.9.0). Registry latest `8.0.1`.

- `build/_build.csproj` on `net10.0`.

### `Nuke.Common`

Current `10.1.0`. Proposed [10.1.0](https://www.nuget.org/packages/Nuke.Common/10.1.0). Registry latest `10.1.0`.

- `build/_build.csproj` on `net10.0`.

### `RomM.Client`

Current `1.0.1`. Proposed [1.0.1](https://www.nuget.org/packages/RomM.Client/1.0.1). Registry latest `1.0.1`.

- `src/ViceSharp.RomM/ViceSharp.RomM.csproj` on `net10.0`.

### `RomM.Client.Csdb`

Current `1.0.1`. Proposed [1.0.1](https://www.nuget.org/packages/RomM.Client.Csdb/1.0.1). Registry latest `1.0.1`.

- `src/ViceSharp.RomM/ViceSharp.RomM.csproj` on `net10.0`.

### `SharpNinja.aiUnit`

Current `2.1.3`. Proposed [3.0.0](https://www.nuget.org/packages/SharpNinja.aiUnit/3.0.0). Registry latest `3.0.0`.

- `tests/ViceSharp.AiReview.Tests/ViceSharp.AiReview.Tests.csproj` on `net10.0`.

### `SharpNinja.Avalonia.RemoteControl.Server`

Current `0.7.4`. Proposed [0.8.0](https://www.nuget.org/packages/SharpNinja.Avalonia.RemoteControl.Server/0.8.0). Registry latest `0.8.0`.

- `src/ViceSharp.Avalonia/ViceSharp.Avalonia.csproj` on `net10.0`.

### `System.CommandLine`

Current `2.0.11`. Proposed [3.0.1](https://www.nuget.org/packages/System.CommandLine/3.0.1). Registry latest `3.0.1`.

- `tests/ViceSharp.RemoteControlCli.Tests/ViceSharp.RemoteControlCli.Tests.csproj` on `net10.0`.
- `tools/ViceSharp.RemoteControlCli/ViceSharp.RemoteControlCli.csproj` on `net10.0`.

### `System.Security.Cryptography.ProtectedData`

Current `10.0.4`. Proposed [11.0.1](https://www.nuget.org/packages/System.Security.Cryptography.ProtectedData/11.0.1). Registry latest `11.0.1`.

- `src/ViceSharp.RomM/ViceSharp.RomM.csproj` on `net10.0`.

### `System.Security.Cryptography.Xml`

Current `10.0.13`. Proposed [10.0.16](https://www.nuget.org/packages/System.Security.Cryptography.Xml/10.0.16). Registry latest `11.0.1`.

- `build/_build.csproj` on `net10.0`.

### `Vecc.YamlDotNet.Analyzers.StaticGenerator`

Current `18.1.0`. Proposed [18.1.1](https://www.nuget.org/packages/Vecc.YamlDotNet.Analyzers.StaticGenerator/18.1.1). Registry latest `18.1.1`.

- `src/ViceSharp.Architectures/ViceSharp.Architectures.csproj` on `net10.0`.

### `WixToolset.Sdk`

Current `5.0.2`. Proposed [7.0.1 after the EULA prerequisite, otherwise retain 5.0.2](https://www.nuget.org/packages/WixToolset.Sdk). Registry latest `7.0.1`.

- `installer/ViceSharp.Installer.wixproj` on `MSBuild SDK`.

### `xunit.runner.visualstudio`

Current `3.1.5`. Proposed [4.0.2](https://www.nuget.org/packages/xunit.runner.visualstudio/4.0.2). Registry latest `4.0.2`.

- `build.integration.tests/ViceSharp.Build.IntegrationTests.csproj` on `net10.0`.
- `build.tests/ViceSharp.Build.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.AiReview.Tests/ViceSharp.AiReview.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.IntegrationTests/ViceSharp.Heads.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.Tests/ViceSharp.Heads.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Host.IntegrationTests/ViceSharp.Host.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.IntegrationTests/ViceSharp.Library.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.Tests/ViceSharp.Library.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.NativeClockProbe.IntegrationTests/ViceSharp.NativeClockProbe.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.NativeClockProbe.Tests/ViceSharp.NativeClockProbe.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.OracleContract.Tests/ViceSharp.OracleContract.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.RemoteControlCli.Tests/ViceSharp.RemoteControlCli.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.TestHarness/ViceSharp.TestHarness.csproj` on `net10.0`.
- `tests/ViceSharp.VsfCompatibility.IntegrationTests/ViceSharp.VsfCompatibility.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.VsfCompatibility.Tests/ViceSharp.VsfCompatibility.Tests.csproj` on `net10.0`.

### `xunit.v3`

Current `3.2.2`. Proposed [3.2.2](https://www.nuget.org/packages/xunit.v3/3.2.2). Registry latest `4.0.4`.

- `build.integration.tests/ViceSharp.Build.IntegrationTests.csproj` on `net10.0`.
- `build.tests/ViceSharp.Build.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.AiReview.Tests/ViceSharp.AiReview.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.IntegrationTests/ViceSharp.Heads.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Heads.Tests/ViceSharp.Heads.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.Host.IntegrationTests/ViceSharp.Host.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.IntegrationTests/ViceSharp.Library.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.Library.Tests/ViceSharp.Library.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.NativeClockProbe.IntegrationTests/ViceSharp.NativeClockProbe.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.NativeClockProbe.Tests/ViceSharp.NativeClockProbe.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.OracleContract.Tests/ViceSharp.OracleContract.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.RemoteControlCli.Tests/ViceSharp.RemoteControlCli.Tests.csproj` on `net10.0`.
- `tests/ViceSharp.TestHarness/ViceSharp.TestHarness.csproj` on `net10.0`.
- `tests/ViceSharp.VsfCompatibility.IntegrationTests/ViceSharp.VsfCompatibility.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.VsfCompatibility.Tests/ViceSharp.VsfCompatibility.Tests.csproj` on `net10.0`.

### `YamlDotNet`

Current `18.1.0`. Proposed [18.1.1](https://www.nuget.org/packages/YamlDotNet/18.1.1). Registry latest `18.1.1`.

- `src/ViceSharp.AdhocHelper/ViceSharp.AdhocHelper.csproj` on `net10.0`.
- `src/ViceSharp.Architectures/ViceSharp.Architectures.csproj` on `net10.0`.
- `src/ViceSharp.Core.Package/ViceSharp.Core.Package.csproj` on `net10.0`.
- `tests/ViceSharp.Host.IntegrationTests/ViceSharp.Host.IntegrationTests.csproj` on `net10.0`.
- `tests/ViceSharp.TestHarness/ViceSharp.TestHarness.csproj` on `net10.0`.
