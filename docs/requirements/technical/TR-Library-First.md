# TR-Library-First: Library-First Architecture Technical Requirement

## Document Information

| Field          | Value                          |
|----------------|--------------------------------|
| Quality Area   | Architecture / Reuse           |
| Version        | 0.1.0-draft                    |
| Last Updated   | 2026-07-08                     |

---

## TR-LIB-001: Emulator as Library, UI Shells as Thin Consumers

**ID:** TR-LIB-001
**Title:** Emulator Core as a Reusable Library with UI Shells as Thin Consumers
**Priority:** P0 -- Critical
**Category:** Architecture

### Description

The ViceSharp emulator core shall be packaged as a standalone .NET library (NuGet package) with no dependencies on any UI framework, windowing system, or platform-specific API. UI applications (desktop, web, headless test harness, embedded) consume the library and provide their own rendering, audio output, and input handling through well-defined abstractions.

### Rationale

A library-first design enables: (1) multiple UI frontends (Avalonia, MAUI, Blazor, headless), (2) embedding in other applications (game development tools, music production, testing harnesses), (3) clean separation of concerns, (4) independent versioning of core vs. UI, and (5) automated testing without any UI dependency.

### Technical Specification

1. **Core Library Assembly:** `ViceSharp.Core` contains the complete emulation engine with zero UI dependencies.
2. **Abstractions Assembly:** `ViceSharp.Abstractions` defines all interfaces and value types shared between core and consumers. The core depends on Abstractions; consumers depend on Abstractions.
3. **No UI Framework References:** The core library shall not reference `System.Windows`, `Avalonia`, `Microsoft.Maui`, `System.Drawing`, or any UI framework assembly.
4. **No Threading Assumptions:** The core library does not create threads. The host application controls the emulation thread and timing.
5. **Frame-Based API:**
   - `IMachine.RunFrame()` advances the emulation by one video frame (all cycles for one frame); frame and audio data flow through the host-provided sinks/buffers.
   - `IMachine.StepInstruction()` advances by one CPU instruction (for debugging).
   - `IMachine.GetState()` returns the full machine state snapshot; `IMachine.Reset()` restores the power-on state.
6. **Output Buffers:**
   - Video: The core writes to a pre-allocated pixel buffer (`Span<byte>` or `Memory<byte>`) provided by the host.
   - Audio: The core writes to a pre-allocated sample buffer provided by the host.
   - The core does not perform any rendering, blitting, or audio playback.
7. **Input Injection:**
   - The host injects input events via `IKeyboardMatrix`, `IJoystickPort`, `IMousePort`.
   - Events are queued and consumed at the correct emulation time.
8. **Host Boundary:**
   - Out-of-process UI shells communicate with `ViceSharp.Host` through TR-GRPC-BOUNDARY-001.
   - The core remains embeddable and does not know whether its host is local, headless, or serving a UI client.

### Acceptance Criteria

1. `ViceSharp.Core` compiles with zero references to any UI framework (verified by dependency analysis).
2. `ViceSharp.Core` can be consumed from a headless console application that runs the emulation and writes frame checksums to stdout.
3. `ViceSharp.Core` can be consumed from a unit test project that validates emulation behavior without any display or audio.
4. The `IMachine` API is sufficient to build a complete UI (demonstrated by at least one working UI shell).
5. The core library NuGet package size is under 5MB (excluding ROMs and test data).
6. The core library has zero transitive dependencies beyond the .NET BCL and `ViceSharp.Abstractions`.
7. A gRPC-hosted UI scenario can run without adding UI or transport dependencies to `ViceSharp.Core`.
8. `ac-step-after-vic-dma-hold`. An instruction step on the staged C64 waits through bus holds before the first opcode fetch and completes one instruction at the same boundary as the pinned VICE monitor. A stolen clock advances the system without an opcode read, instruction completion, or early return. After the grant, a NOP commits the successor PC exactly once without fetching the successor opcode. The standalone and coordinated machines must agree. In the pinned PAL DMA checkpoint at MAINCPU 6165 and PC $8112, one step ends at clock 6177 and PC $8113 on both VIC-II variants. Verify `C64StagedRuntimeEntryTests` under `TEST-CPU-001` and the pinned restore case under `TEST-SNP-002`.

### Verification Method

- Dependency analysis tool (e.g., `dotnet list package --include-transitive`) verifying no UI framework dependencies.
- Headless test harness in the CI pipeline that exercises the full emulation API without a UI.
- NuGet package size check in the build pipeline.

### Related TRs

- TR-PLAT-001 (Platform-agnostic core enables cross-platform UI shells)
- TR-MVVM-001 (UI shells use MVVM pattern on top of the library)
- TR-GRPC-BOUNDARY-001 (Host/UI process boundary preserves core library ownership)

### Design Decisions

- The core library does not implement a "run loop" -- the host application calls `RunFrame()` at the appropriate cadence (vsync, timer, or free-running).
- The core library exposes synchronous APIs only; the host is responsible for threading and async patterns.
- ROM images are not bundled with the library; the host provides ROM data via `IRomProvider.LoadRom(romName, architecture)`, with `IRomSet` validating per-architecture completeness.
- FR-CFG-002 desktop C64 acquisition belongs to the host composition layer and is explicitly enabled by local desktop startup. It reuses complete local sets before downloading the three default core ROMs through the built-in SHA256-pinned GitHub catalog into a per-user cache. Configured roots precede that cache, failures remain actionable, and generic runtime factories, headless hosts, and remote-host connections retain their existing local provisioning behavior. Verification: TEST-CFG-001.
- `ViceSharp.Host` may expose the core through gRPC, but that transport remains outside the core library.
