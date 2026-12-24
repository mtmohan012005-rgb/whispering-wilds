# Unreal Migration Documentation

The Whispering Wilds — Unity 6 → Unreal Engine 5.8.4 + MetaHuman.

**Status: STAGE 3C IMPLEMENTATION BLOCKED — no map, no runtime sequence, no runtime proof.** The
seven-character foundation is intact and unchanged (20 `.uasset`, 0 `.umap`, HEAD `15ad708`,
clean). No permitted tool can create or save a map (`KI-41`), the runtime sequence name is
policy-bound to the wrong asset (`KI-42`), `/Game/Maps` is outside the MCP save roots (`KI-43`),
and PIE start/stop is denied (`KI-39`). `LS_MainCharacterIntroduction` is preserved byte-identical
(hash `799230BA…`). No controller, no tracks, no level actors were created. Policy: 222 of 836
tools, 0 destructive.

## Documents

| File | Purpose |
| --- | --- |
| [STAGE3C_IMPLEMENTATION_REPORT.md](STAGE3C_IMPLEMENTATION_REPORT.md) | **Latest.** Implementation attempt: map/sequence blocked, exact reveal-track values, manual steps, stop conditions |
| [STAGE3C_FEASIBILITY_REPORT.md](STAGE3C_FEASIBILITY_REPORT.md) | Controller feasibility audit (read-only): required nodes/references, four gates |
| [STAGE3B_IMPLEMENTATION_REPORT.md](STAGE3B_IMPLEMENTATION_REPORT.md) | What Stage 3B built, verified values, deviations, and what remains unverified |
| [STAGE3A_PREFLIGHT_REPORT.md](STAGE3A_PREFLIGHT_REPORT.md) | Storage verdict, per-tool allow-list, seven-character architecture, hardware/audio limits, Stage 3 checklist |
| [STAGE3_ALLOWLIST.csv](STAGE3_ALLOWLIST.csv) | Machine-readable: 222 permitted tools, class + signature + purpose + restriction |
| [STAGE2_MCP_DISCOVERY_REPORT.md](STAGE2_MCP_DISCOVERY_REPORT.md) | Full toolset/tool catalogue, capability gaps, security risks |
| [STAGE2_TOOL_SCHEMAS.md](STAGE2_TOOL_SCHEMAS.md) | Every one of the 836 tools with arguments and required flags |
| [STAGE2_TOOL_INVENTORY.csv](STAGE2_TOOL_INVENTORY.csv) | Machine-readable: 836 rows, class + reason + description |
| [GIT_INITIALIZATION_REPORT.md](GIT_INITIALIZATION_REPORT.md) | Git baseline `44d7e76`, LFS, secret scan |
| [STAGE1_BOOTSTRAP_REPORT.md](STAGE1_BOOTSTRAP_REPORT.md) | Project creation, plugin status, listener verification |
| [MIGRATION_PLAN.md](MIGRATION_PLAN.md) | Phased plan, exit criteria, risk register |
| [UNITY_TO_UNREAL_MAPPING.md](UNITY_TO_UNREAL_MAPPING.md) | System-by-system translation table |
| [METAHUMAN_CHARACTER_REGISTRY.md](METAHUMAN_CHARACTER_REGISTRY.md) | The seven characters, frozen baseline |
| [UNREAL_AGENT_SETUP.md](UNREAL_AGENT_SETUP.md) | MCP connection: findings + exact fix steps |
| [UNREAL_AGENT_RULES.md](UNREAL_AGENT_RULES.md) | Binding rules for AI agents on this project |
| [ASSET_MIGRATION_REPORT.md](ASSET_MIGRATION_REPORT.md) | Measured Unity asset inventory |
| [BUILD_REPORT.md](BUILD_REPORT.md) | Build status + toolchain verification |
| [KNOWN_ISSUES.md](KNOWN_ISSUES.md) | Blockers, discrepancies, unverified claims |

## Where things are

| Thing | Path |
| --- | --- |
| Unity source (read-only, untouched) | `C:\Users\mohan\.gemini\antigravity\scratch\whispering-wilds\unity` |
| Unreal engine | `C:\Users\mohan\Epic Games\UE_5.8` (5.8.4) |
| Unreal project | `D:\TheWhisperingWilds` — **created**, 20 character-foundation assets in `Content/` |
| MCP endpoint | `http://127.0.0.1:8000/mcp` — **live, loopback only** |

## Stage 1 result

| Check | Result |
| --- | --- |
| Project created from `TP_BlankBP` | ✅ |
| Six plugins mounted (MCP + MetaHuman) | ✅ verified in editor log, not just declared |
| `bAutoStartServer=True` | ✅ server starts with the editor |
| Loopback socket binding (`[HTTPServer.Listeners]`) | ✅ `Created new HttpListener on 127.0.0.1:8000` |
| JSON-RPC `initialize` handshake | ✅ HTTP 200, protocol `2025-11-25` |
| Reachable on LAN IP | ❌ refused — correctly not exposed |
| Toolsets registered | 53 — **all 53 now enumerated in Stage 2** |
| Content migrated | none |
| Unity source modified | none |

## Stage 2 result

| Check | Result |
| --- | --- |
| Toolsets enumerated | **53 / 53** |
| Tools with full input schema | **836 / 836** |
| Tools classified | **836 / 836** — 391 read · 363 modify · 82 destructive, 0 unclassified |
| MetaHuman tools | **0** — `KI-16` |
| Audio tools | **0** — `KI-18` |
| Cook/package tools | **0** — `KI-19` |
| General Python over MCP | **0** (sandboxed orchestration only) — sandbox imports limited to `json, math, datetime, copy, re, time` |
| Blueprint tools | 53 (graph DSL, nodes, pins, variables, functions, events, compile) |
| Sequencer/animation tools | 319 |
| Material tools | 35 |
| Project modified | **none** — repo clean at `44d7e76`, `Content/` empty |

## Stage 3A result (preflight)

| Check | Result |
| --- | --- |
| Volumes measured | 4 — `C:` NTFS fixed 27.0 GB free · `D:` exFAT removable 78.5 GB free · `E:` FAT 0 GB · Recovery 1.09 GB |
| Suitable NTFS destination | **none** — `KI-22` |
| Project footprint | 131.49 MB, 70 files, `Content/` = 0 files |
| Tools permitted | **222 / 836** (127 read · 95 modify · **0 destructive**) |
| Tools denied | **614**, including **all 82 destructive** |
| Allow-list validated against catalogue | yes — 0 unknown names, 0 duplicates, 0 destructive (`STAGE3_ALLOWLIST.csv`) |
| SlateInspector | **entire toolset denied** (14 tools), not just the interactive six |
| `execute_tool_script` | denied |
| `ConfigSettings` / `Plugin` / `Fab` | denied |
| `write_graph_dsl` | denied — graphs must be authored node-by-node (§2.7 `L-1`) |
| Seven-character architecture | **specified, not created** — 5 Blueprint classes, 8 Data Assets, 1 Level Sequence |
| Kannan | 7th main character at **6.70 s** — preserved |
| Frozen values | all 7 reveal times, 5 animation ids, 3 fallbacks, 5 sound ids, 6 volumes preserved verbatim |
| Audio | **0 tools**; 5 source WAVs do exist in Unity and are importable by hand (§6) |
| Hardware | i3-N305 · 7.7 GB RAM · Intel UHD 128 MB dedicated · 1366×768 — MetaHuman editor not viable |
| Project modified | **none** — no Blueprint, no Data Asset, no config, no RHI change |

## Decisions taken (2026-12-10)

| Question | Decision |
| --- | --- |
| Destination path | `D:\TheWhisperingWilds` |
| Scripting mode | **Blueprint-only** for now; C++ once a toolchain exists (`KI-11`) |
| Baseline animation/sound values | **Kept exactly as written** — no re-mapping (`KI-04`) |
| Kannan | **Retained as a 7th main character** at 6.70 s (`KI-12`) |
| MetaHuman route | **PLACEHOLDER-FIRST** (`STAGE3A_PREFLIGHT_REPORT.md` §4.6) |
| MCP exposure | Loopback only, never forwarded or proxied |
| Version control | **Git `main` @ `44d7e76`**, LFS 37 patterns, no remote (`GIT_INITIALIZATION_REPORT.md`) |
| AndroidFileServer token | **Excluded before first commit** — plugin disabled, no auth record in history |
| Tool classification | **READ / MODIFY / DESTRUCTIVE**, defined in `STAGE2_MCP_DISCOVERY_REPORT.md` §9 |
| Stage 3 write policy | **Defined, not authorised** — 222-tool allow-list with default-deny (`STAGE3_ALLOWLIST.csv`) |
| Registry asset name | **`DA_MainCharacterRegistry`** — the brief's name wins over the registry doc (`KI-25`) |
| Display rate | **Undecided** — 20 fps gives exact frames, 30 fps forces three 0.017 s deviations (§4.4) |

## Open issues that need you

| ID | Issue | Needs |
| --- | --- | --- |
| `KI-22` | **No suitable NTFS destination** — only journaled volume has 27 GB free; the large one is exFAT on USB | Free ≥80 GB on `C:` and relocate, or add an internal NTFS disk |
| `KI-16` | **MetaHuman has 0 MCP tools** — placeholder-first chosen as the route | Route decision now made; MetaHuman authoring still needs a workstation that can run it |
| `KI-17` | Intel UHD, 128 MB dedicated VRAM, 8 GB RAM, SM5-class — cannot run the MetaHuman editor | Discrete GPU ≥8 GB VRAM + 32 GB RAM, or accept |
| `KI-11` | No MSVC / Windows SDK → packaging unproven (`KI-19`: no build tools either) | Install VS + C++ workload, or accept |
| `KI-15` | Repo sits on a **removable exFAT** volume (`D:`) | Relocate to NTFS, or accept and revisit before MetaHuman work |
| `KI-02` | The brief's `UnityCharacterSystem` prototype path does not exist | Supply correct path or confirm obsolete |
| — | **Display rate** for the intro sequence: 20 fps (exact) or 30 fps (3 rounded frames) | Choose before Stage 3c |
| — | **Stage 3 write authorisation** | Explicit go-ahead; the allow-list is defined but not armed |

## Reading the status correctly

Every row in `UNITY_TO_UNREAL_MAPPING.md` is `PLANNED`, `BLOCKED` or `GAP`. There is no
`DONE`. That is accurate: no game asset has been created, no gameplay code written, no test
run. The project shell exists and the control channel works — nothing more.

## Notable deviations from the original brief

| Brief said | Reality / decision |
| --- | --- |
| "exactly six" main characters | **Seven.** Kannan retained so no shipped character is removed (`KI-12`) |
| Reveal times are a "migration" | They are **new authoring** — the Unity intro has no character reveals (`KI-05`) |
| "Primary scripting: C++" | Deferred; Blueprint-only (`KI-11`) |
| `C:\Users\mohan.cline\...\UnityCharacterSystem` | **Path does not exist** (`KI-02`) |
| Source path `C:\Users\mohan.gemini\...` | Wrong — missing dot in `.gemini` |
