# ViceSharp Documentation

## User guides

- [USER-GUIDE.md](USER-GUIDE.md) - install, first run, CLI launcher, machine YAML, disk images, desktop drag-drop (including `*.prg` load/RUN), capture, diagnostics attach, what works today
- [FlashCart-Builder.md](FlashCart-Builder.md) - VIC-20 FE3 / Ultimem / Mega-Cart flash image builder for the Avalonia product UI
- [VICE-MIGRATION.md](VICE-MIGRATION.md) - swap classic VICE for ViceSharp: binary + flag mapping, behaviour caveats, bug compatibility
- [ROMs.md](ROMs.md) - legal ROM options, environment variable, expected directory layout
- [RomM Library](../src/ViceSharp.RomM/README.md) - connect, browse, cache and launch library images, with platform credential storage
- [Avalonia desktop](../src/ViceSharp.Avalonia/README.md) - desktop tool installation, ROM startup and library entry points
- [PRIVACY.md](PRIVACY.md) - privacy policy (historical Store listing source; Microsoft Store track cancelled)

## Archival (cancelled tracks)

Microsoft Store and Xbox/UWP were removed from product scope (`PLAN-XBOXUWP-END-001`, `IMPL-XBOXUWP-042`). Files under `xbox/` and `xbox-store-publishing.md` remain only as historical records; they are intentionally excluded from the current wiki manifest.

## Architecture and Design

- [Architecture.md](Architecture.md) - POCO model, MVVM, mutation queue, device model, architectures
- [Public-API.md](Public-API.md) - foundational reference for the 55 public interface declarations in `ViceSharp.Abstractions`
- [StateWindow.md](StateWindow.md) - Configuration surface, presets, memory math
- [Decoupling.md](Decoupling.md) - Video and audio decoupling, refresh strategies
- [PubSub.md](PubSub.md) - Pool, arena, handle lifecycle, refcount, hot-path cost

## Reference

- [RomM desktop validation](testing/RomM-Desktop.md) - mock-first contract checks, production-bound Heads/Library suites, Windows exclusions and retained evidence
- [Phase D exit receipt](receipts/native-vice/20261021T075500-phase-d-exit-linux/README.md) - ordinary, host integration, and cumulative Slice 1 results on Linux and Windows

- [ROMs.md](ROMs.md) - Legal ROM options, environment variable setup
- [ROL.md](ROL.md) - Registry of Lore (122+ entries)
- [AI-Review.md](AI-Review.md) - aiUnit AI Code Review + Project Review tests, and running them with the Grok Build CLI
- [wiki.yaml](wiki.yaml) - wiki export manifest (`mcp-wiki-export/v1`)

## Iteration Plans

- [Iteration-00-Foundations.md](Iteration-00-Foundations.md) - Scaffolding, interfaces, source generator, CI/CD
- [Iteration-Roadmap.md](Iteration-Roadmap.md) - roadmap plus bounded historical evidence; broad C64/VIC-20 completion is reopened pending the current parity audit
- [plans/PLAN-VICE-IMMUTABLE-001.md](plans/PLAN-VICE-IMMUTABLE-001.md) - restore the immutable native VICE oracle boundary and move integration into external wrappers
- [plans/PLAN-VSFLOCKSTEP-001.md](plans/PLAN-VSFLOCKSTEP-001.md) - make native VICE `.vsf` the canonical product snapshot format and prove deterministic x64sc/xvic resume
- [plans/PLAN-NATIVERESTORE-001.md](plans/PLAN-NATIVERESTORE-001.md) - preserve and restore pinned native VICE, validate Slice 1, and evaluate each host's approved ordinary discovery baseline

The current plans are the controlling forward-looking documents. Historical iteration plans and receipts remain evidence for their named slices only; they are not proof of whole-machine parity or current release completion.

## Lockstep receipts (durable)

The historical lockstep receipts are linked below. Local copies of the three lockstep text files are under `docs/receipts/legacy-docs-root/` in the checkout that retained them.

- [receipts-lockstep-10s-2026-08-06.txt](https://github.com/sharpninja/vice-sharp/blob/74eafc9e72ad6f45dfce68832ab234ac22024a92/docs/receipts-lockstep-10s-2026-08-06.txt) - VIC-20 PAL 10 s every-cycle A/X/Y/S/P/PC vs xvic
- [receipts-lockstep-10s-ntsc-2026-08-06.txt](https://github.com/sharpninja/vice-sharp/blob/74eafc9e72ad6f45dfce68832ab234ac22024a92/docs/receipts-lockstep-10s-ntsc-2026-08-06.txt) - VIC-20 NTSC 10 s (soft-BIT / VIA bus-visible realign)
- [receipts-lockstep-vice-realign-2026-08-06.txt](https://github.com/sharpninja/vice-sharp/blob/74eafc9e72ad6f45dfce68832ab234ac22024a92/docs/receipts-lockstep-vice-realign-2026-08-06.txt) - VICE realign notes (V-bus, color RAM, order)
- [audit-vic20-vs-vice-2026-08-07.md](audit-vic20-vs-vice-2026-08-07.md) - VIC-20 vs xvic Exact/Partial/Missing matrix (rebaselined 2026-08-08)
- [receipts/hostile-validator-20260808T094911Z.md](https://github.com/sharpninja/vice-sharp/blob/109a4118459179ebe4aac7241c44d5546345e5af/docs/receipts/hostile-validator-20260808T094911Z.md) - hostile AGREE: READY first_x borders
- [receipts/hostile-validator-20260808T103211Z.md](https://github.com/sharpninja/vice-sharp/blob/109a4118459179ebe4aac7241c44d5546345e5af/docs/receipts/hostile-validator-20260808T103211Z.md) - hostile AGREE: flash cart builder
- [receipts/wrapup-fe3-flash040-pixel-fb-20260811.txt](https://github.com/sharpninja/vice-sharp/blob/109a4118459179ebe4aac7241c44d5546345e5af/docs/receipts/wrapup-fe3-flash040-pixel-fb-20260811.txt) - FE3 flash040 + xvic pixel FB focused gate

Intermediate probe logs from the former top level of `docs/` were moved to the same local archive.

## Continuity

- [HANDOFF.md](../HANDOFF.md) (repo root) - canonical session continuity; do not use retired `docs/handoff.md`

## Session Logs

MCP session logs live in the MCP Server store (not on-disk under this tree for active work). Historical files under `session-logs/` if present are archival only.
