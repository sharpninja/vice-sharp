workspace "ViceSharp Phase E existing architecture" "2026-12-13 representation for PLAN-PHASEE-001. Source-observed architecture only; no acceptance or product change." {
    model {
        operator = person "Operator / developer" "Runs existing emulator hosts and source-pinned validation."
        viceSharp = softwareSystem "ViceSharp" "Existing managed VICE-derived emulator and validation tooling." {
            desktop = container "Desktop host process" "Existing ViceSharp.Avalonia executable. Local gRPC server and emulator runtime share this process; no new UI work." "C# / .NET / Avalonia / ASP.NET Core" {
                grpc = component "Local gRPC adapters" "Existing loopback HTTP/2 bootstrap and protocol-to-service adapters." "ViceSharp.Host / ViceSharp.Protocol"
                host = component "Host services and session pump" "Session registry, runtime factory and dedicated emulation worker. Host libraries are not standalone services." "ViceSharp.Host.InProcess"
                board = component "Machine composition and board parameters" "ArchitectureBuilder composes C64 profiles, memory map, wiring, devices and optional peripherals." "ViceSharp.Core / ViceSharp.Architectures"
                clock = component "Shared system clock" "PHI1/PHI2 scheduling, bus ownership, interrupts, DMA and restored continuation timing." "ViceSharp.Core.SystemClock"
                cpu = component "Shared MOS CPU" "Mos6502 registers/instructions and selected staged CycleExecution; board supplies bus and trap callbacks." "ViceSharp.Chips.Cpu"
                bus = component "Shared bus" "BasicBus parameters, mapped devices and address modifiers; existing C64 fast path retained." "ViceSharp.Core / IBus"
                modifiers = component "Board policy and modifiers" "C64 memory mapping, FF00 REU trigger, ROM traps and board-specific BA/AEC wiring." "Core adapters / architecture metadata"
                chips = component "Shared chip devices" "VIC-II, CIA, SID and VIA behavior reused through machine-owned wiring." "ViceSharp.Chips"
                expansion = component "Optional board peripherals" "Existing REU1764 and coordinated 1541/IEC/tape/user-port continuations, selected by profile/topology." "Core / Peripherals.C64"
                snapshot = component "Public native VSF restore" "SnapshotServiceHost, envelope/model/topology checks and C64ViceSnapshotReader." "Host.InProcess"
                stager = component "Native snapshot staging" "Acquire bounded native lease, prepare/read private VSF, capture detached READY state, then release lease and temporary file." "NativeSnapshotStager / ViceNativeFactory"
                nativeRuntime = component "Pinned native snapshot runtime" "Loaded native library linked from pinned stock VICE objects plus external ABI wrapper; not the observer executable." "Native library / pinned VICE"
                transaction = component "Managed restore transaction and bridge" "Guard generation/profile/media under locks; capture rollback, ordered state apply, rollback on error and fault if rollback fails." "NativeSnapshotRestoreTransaction / C64ViceSnapshotStateBridge"
            }
            console = container "Console emulator process" "Existing ViceSharp.Console executable composes managed emulation directly; it does not reference Host.InProcess." "C# / .NET"
            validation = container "Managed validation process role" "Selected existing test/operational host process. Core/Chips/Host code is instantiated in-process where the case requires it; this is not a permanent service." "TestHarness / Host integration / runtime leaves" {
                contracts = component "Cases and independent fixtures" "Existing opcode contracts, mock controls, reset/restored checkpoints, native regressions and workload inputs." "FR / TR / TEST-bound test sources"
                subject = component "Managed subject composition" "In-process reuse of existing machine/clock/CPU/bus and selected Host restore libraries. Same library boundaries as runtime view." "Core / Chips / Host.InProcess"
                capture = component "Managed observation capture" "Capture completed CPU transfers, PHI1/PHI2, BA/AEC, interrupts and ordered reset extras through existing observation seams." "Clock / CycleExecution observer callbacks"
                reader = component "Raw native observation decoder" "Decode actual VICE_OBS and exact observer rows; keep missing/invalid records distinguishable." "LockstepValidator reader partials"
                comparator = component "Exact comparator and receipts" "Compare ordered field contracts and required lengths; fail closed on missing, extra or different observations." "LockstepValidator"
            }
            inputs = container "ROM, VSF and workload inputs" "Existing pinned ROM/media/snapshot/program files and source manifests; no regenerated fixtures." "Files" {
                tags "Store"
            }
            evidence = container "Retained validation evidence" "Existing raw logs, ordered ledgers, TRX and manifests with provenance. Passing execution is not acceptance." "Files" {
                tags "Store"
            }
        }
        oracle = softwareSystem "Pinned VICE reference" "Stock VICE cc67418cba58e71d8e70fd353e9de47199ad2075; externally instrumented observer executable." {
            observer = container "Native observer process" "Pinned x64sc with external clock/bus wrappers emits raw observations. Native sources remain unchanged." "C / stock VICE objects / external wrappers"
        }
        operator -> viceSharp "Uses existing hosts and validation routes"
        operator -> desktop "Runs existing desktop host"
        operator -> console "Runs existing console host"
        operator -> validation "Runs selected existing validation leaves"
        viceSharp -> oracle "Compares against pinned reference observations"
        desktop -> inputs "Reads ROM/media/VSF files"
        console -> inputs "Reads ROM/media files"
        validation -> inputs "Reads pinned inputs and manifests"
        validation -> observer "Starts selected external reference captures"
        observer -> evidence "Writes raw observer output"
        validation -> evidence "Reads native captures and retains managed comparison results"
        grpc -> host "Adapts protocol operations to local services"
        grpc -> snapshot "Adapts explicit snapshot restore request"
        host -> board "Creates selected machine topology"
        host -> clock "Advances selected session machine via pump"
        board -> clock "Configures clock and device schedule"
        board -> cpu "Constructs shared CPU with board bus"
        board -> bus "Constructs bus with address modifier metadata"
        board -> modifiers "Composes board mapping and callbacks"
        board -> chips "Constructs and connects device instances"
        board -> expansion "Selects optional peripherals and coordinated rig"
        clock -> cpu "Schedules selected CPU execution engine"
        clock -> chips "Schedules device phases and interrupt ownership"
        clock -> expansion "Coordinates peripheral clocks and DMA ownership"
        cpu -> bus "Issues ordered bus transfers through IBus"
        bus -> modifiers "Applies composed address policy and callbacks"
        bus -> chips "Routes device-mapped reads and writes"
        modifiers -> expansion "Triggers selected board expansion policy"
        snapshot -> stager "Validates input then requests detached READY state"
        stager -> nativeRuntime "Acquires lease, reads VSF and captures native continuation"
        snapshot -> transaction "Commits detached state only after staging lease ends"
        transaction -> board "Validates destination board/topology and applies state"
        transaction -> clock "Restores clock, alarms and interrupt ownership"
        transaction -> cpu "Restores CPU boundary and continuation"
        transaction -> chips "Restores ordered represented device state"
        transaction -> expansion "Restores represented peripheral continuation"
        contracts -> subject "Binds existing cases to selected managed implementation"
        contracts -> comparator "Supplies independent expected contracts and negative controls"
        subject -> capture "Supplies actual managed observation callbacks"
        capture -> comparator "Supplies ordered managed observations"
        reader -> comparator "Supplies decoded raw native observations"
        reader -> evidence "Reads retained native observation streams"
        comparator -> evidence "Retains differences, lengths and execution receipts"
    }
    views {
        systemContext viceSharp "PhaseEContext" {
            include *
            autoLayout lr
        }
        container viceSharp "PhaseEContainers" {
            include *
            autoLayout lr
        }
        component desktop "PhaseERuntimeComponents" {
            include *
            autoLayout lr
        }
        component validation "PhaseEValidationComponents" {
            include *
            autoLayout lr
        }
        styles {
            element "Person" {
                shape Person
                background #164b63
                color #ffffff
            }
            element "Software System" {
                background #dbeef5
                color #172f3a
            }
            element "Container" {
                background #b9ddeb
                color #172f3a
            }
            element "Component" {
                background #dbeef5
                color #172f3a
            }
            element "Store" {
                shape Cylinder
            }
        }
    }
}
