# KNOWN_ISSUES.md

Live register of defects, blockers, discrepancies and unverified claims.
Severity: **BLOCKER** (stops all work) · **HIGH** · **MEDIUM** · **LOW** · **INFO**

---

## Open

### KI-01 — Unreal MCP connection · **RESOLVED 2026-12-10** · HIGH

**Was BLOCKER.** Two independent gaps: (a) no project existed, so the engine's
`ModelContextProtocol` plugin (`EnabledByDefault: false`) had nothing to enable in;
(b) the agent harness had no MCP server entry.

**Resolved 2026-12-10 (Stage 1):**
- (a) Project created at `D:\TheWhisperingWilds`; plugin enabled with
  `bAutoStartServer=True`.
- Server **verified live**: listener on `127.0.0.1:8000`, JSON-RPC `initialize` returns
  `HTTP 200` / protocol `2025-11-25`, and LAN address refuses connection.
- (b) `unreal` entry added to `C:\Users\mohan\.config\opencode\opencode.jsonc`.

**Closed 2026-12-10 (Stage 2).** The `unreal` server connected to the agent session and
`list_toolsets` / `describe_toolset` were called through it. All 53 toolsets and 836 tools
were enumerated. Full results in `STAGE2_MCP_DISCOVERY_REPORT.md`.

Note for future runs: the connection appeared partway through the session, not on the first
call. A direct loopback JSON-RPC client was used in parallel and produced identical results,
so the catalogue does not depend on agent transport behaviour.

**Related.** `KI-13` (server reports empty `serverInfo`).

---

### KI-02 — The "existing character-system prototype" project cannot be found · HIGH

**Symptom.** The brief references
`C:\Users\mohan.cline\data\workspaces\chat\UnityCharacterSystem`.
**It does not exist.** Searched `C:\Users\mohan\.cline`, `C:\Users\mohan\.gemini`,
`Documents`, `Downloads`, `Desktop` and all of `C:\` / `D:\` to depth 6 — no directory
whose name starts with `UnityCharacterSystem`.

The other two paths in the brief are also wrong: `C:\Users\mohan.gemini\...` (missing
dot) does not exist; the real Unity project is
`C:\Users\mohan\.gemini\antigravity\scratch\whispering-wilds\unity`.

**Impact.** If that prototype contains reusable character work, it is not being used.
Treatment so far: none — nothing has been assumed about it.

**Fix.** Owner to supply the correct path, or confirm the prototype is obsolete.

---

### KI-03 — Roster mismatch · **RESOLVED** → moved to Resolved section below

### KI-04 — Animation/sound cross-swap · **RESOLVED** → moved to Resolved section below

---

### KI-05 — The multi-character reveal sequence does not exist in the Unity source · HIGH

**Symptom.** The brief describes revealing characters at 0.40 / 1.45 / 2.50 / 3.55 /
4.60 / 5.65 s as a *migration* of the original intro.

`CinematicIntroController.cs` (1352 lines) is a title-card / menu intro. Its state machine
is `PlayingIntro → TitleScreenReady → TransitioningToMenu → Completed`. It contains no
character spawn, no per-character reveal and no animation cue. A repository-wide search
for the reveal times as timing values returns no matches.

**Impact.** The intro character sequence is **new authoring**, not migration. Calling it
"preserved" or "migrated" in any report would be false.

**Fix.** Document as specified-new-work in `MIGRATION_PLAN.md` (done). Implement in
Sequencer once KI-01 clears.

---

### KI-06 — `Farm` and `Ground` animation baselines have no source asset · MEDIUM

**Symptom.**
- `Emote_Wave` is not a clip — it is runtime bone posing
  (`CharacterProceduralEmoteAnimator`). Nothing to convert.
- `Farm` is a controller *state*, but there is no `NPCFarm.anim`; the work clip is
  `NPCWork.anim`.
- `Ground` (Arun's fallback) has no Unity equivalent at all.

**Impact.** Three of the baseline animation slots must be authored from scratch.

**Fix.** Author `AM_Wave_Friendly`, `AS_NPC_Farm`, and a ground/fallen pose set. Tracked in
`UNITY_TO_UNREAL_MAPPING.md` §3.

---

### KI-07 — No Git repository: no rollback point · MEDIUM

**Symptom.** `whispering-wilds/.git` does not exist, despite `AGENTS.md` referencing a
branch (`feature/intro-menu-login-polish`).

**Impact.** The brief requires "a Git branch or equivalent rollback point in the new
project". There is currently no version control anywhere.

**Fix.** Initialise Git in the **new** Unreal project before any migration content lands.
Do not initialise over the Unity tree without approval.

---

### KI-08 — Disk space is tight on `C:` · MEDIUM

**Symptom.** `C:` has **21.4 GB** free. `D:` has **78.6 GB** free. The engine (5.8.4) is
already installed on `C:`.

**Impact.** A MetaHuman project, derived data cache, and a packaged Windows build can
easily exceed 21 GB. Creating the project on `C:` risks filling the system drive mid-build.

**Fix.** Create the Unreal project on `D:`. Recommended.

---

### KI-09 — Character identities will be provisional, not reconstructed · HIGH

**Symptom.** All Unity character heads are procedurally generated
(`Mesh_Head_*` built by `CharacterFactory`), sharing one body mesh. There are no sculpted
faces, no photogrammetry, no scan data and no MetaHuman-compatible references.

**Impact.** No MetaHuman built from these references can be called an accurate
reconstruction of the original character. Claiming otherwise would be a false result.

**Fix.** Every MetaHuman is delivered as a documented **provisional design informed by**
silhouette/proportion/wardrobe intent, and visually reviewed with the owner before being
called final. Record the review outcome in `METAHUMAN_CHARACTER_REGISTRY.md`.

---

### KI-10 — Tamil glyph coverage in Unreal UI is unverified · MEDIUM

**Symptom.** The Unity project ships Tamil strings and TMP font atlases. Unreal's UMG
needs a font asset with Tamil coverage; the engine's default fonts are Latin-only.

**Impact.** Every Tamil string (all seven character names among them) may render as tofu
boxes in UMG.

**Fix.** Source or build a Tamil-capable font asset (e.g. Noto Sans Tamil) and verify with
a render test before the UI work is called complete.

---

### KI-11 — No C++ toolchain installed: a C++ Unreal project cannot be compiled · BLOCKER

**Symptom.** Verified by direct inspection:

- `C:\Program Files\Microsoft Visual Studio\18` exists but is an **empty directory**
  (`dir` → 0 files).
- `vswhere.exe` not found in either standard location.
- `cl.exe` not on PATH and not present anywhere under the VS tree.
- `msbuild` not on PATH.
- `C:\Program Files (x86)\Windows Kits` and `C:\Program Files\Windows Kits` — **both missing**.
- Registry `HKLM:\SOFTWARE\Microsoft\Windows Kits\Installed Roots` — absent.
- `WindowsSdkDir` env var — empty.
- No .NET SDK (`C:\Program Files\dotnet` missing). Only legacy .NET Framework `csc.exe`
  at `C:\Windows\Microsoft.NET\Framework64\v4.0.30319`.

The engine *does* ship a bundled .NET runtime
(`Engine\Binaries\ThirdParty\DotNet\10.0`) which satisfies UnrealBuildTool, but that is
not a C++ compiler.

**Impact.** The brief requires "Primary scripting: C++ and Blueprint" and
"Build the Windows game". With no MSVC and no Windows SDK:
- A C++ project cannot be generated or built.
- Blueprint-only can open in the prebuilt editor, but **packaging is unverified and
  should be assumed to fail** until proven.
- No `BUILD_REPORT.md` result can be produced.

**Fix.** Install **Visual Studio 2026 (or 2022) with the "Game development with C++"
workload**, including MSVC v14x x64/x64 build tools and the Windows 10/11 SDK. Note disk
pressure: `C:` has 21.4 GB free (`KI-08`) and the workload needs roughly 10-40 GB — this
argues for installing to `D:` or freeing space first.

**Alternative if VS cannot be installed.** Proceed Blueprint-only for gameplay and accept
that C++ core logic is deferred and that packaging is unproven. This must be an explicit
decision, not a silent downgrade.

**Owner decision 2026-12-10: Blueprint-only for now, C++ later.** Accepted and recorded.
This is a documented downgrade of the brief's "Primary scripting: C++ and Blueprint".
Consequences to keep visible:
- Reusable core logic lives in Blueprint function libraries + Data Assets, not a C++ module.
- Packaging stays **unverified** until a toolchain exists or a Blueprint package is proven.
- Installing VS later is additive — it does not require renaming or reworking assets.
- Status remains OPEN until packaging is actually proven or a toolchain is installed.

---

### KI-12 — Roster is seven, but the brief said "exactly six" · INFO (deliberate deviation)

**Symptom.** The brief states: *"There must be exactly six original main-character
identities in the main-character registry."* The owner directed retaining Kannan as a 7th
main character, producing seven.

**Why.** Kannan exists in the shipped Unity game (`MainCharacterRegistry.cs`,
`kannan` → `NPC_TeaWorker.prefab`). Retiring him would be a silent feature removal, which
`UNREAL_AGENT_RULES.md` R11 forbids.

**Impact.** "Exactly six" and "do not remove a shipped character" cannot both hold. The
owner chose the latter. Recorded here so the deviation is visible rather than discovered
later during verification.

**Fix / reversal.** Say the word and Kannan reverts to a resident NPC, restoring exactly
six. No other character is affected; his Data Asset and MetaHuman asset would become
unreferenced by the intro only.

---

### KI-13 — MCP `serverInfo` is blank · LOW

**Symptom.** The live `initialize` response returns:

```json
"serverInfo": { "name": "", "title": "", "version": "" }
```

All three fields are empty strings. Protocol version and capabilities are correct.

**Impact.** Cosmetic/identifying only. Clients that key on server name (rather than URL)
cannot label the session. Does not affect tool calls, which are routed by URL.

**Origin.** Engine-side: Epic's `ModelContextProtocol` plugin populates these fields from
config that a fresh project leaves unset. Not a defect in our configuration and not
something to patch by editing engine files.

**Fix.** Ignore. Revisit only if a client refuses to connect without a non-empty name. In
that case set it through the plugin's project settings rather than editing engine source.

---

### KI-14 — No version control on the Unreal project · **RESOLVED 2026-12-10**

**Resolved.** Local Git repository initialized at `D:\TheWhisperingWilds`, branch `main`,
baseline commit `44d7e76a7ab9d230170dae962c8fe9334bcc537e`. Git LFS installed with 37
patterns. No remote, no push. See `GIT_INITIALIZATION_REPORT.md`.

Superseded by `KI-15` (repository lives on removable exFAT).

---

### KI-15 — Git repository is on a removable exFAT volume · MEDIUM

**Symptom.** `D:` is `FileSystem: exFAT`, `DriveType: Removable`, 114.6 GB. The only fixed
NTFS volume is `C:` with 20.7 GB free.

**Impact.**
- No journaling — unplugging the drive mid-write can corrupt the repo, i.e. the safety net is
  on the least reliable storage in the system.
- No file ownership, so Git refuses to operate without a `safe.directory` exception that
  would have to be added to the **global** config.
- No permission bits (`core.fileMode=false` compensates), no symlinks.
- Unreal is not validated on exFAT; DDC throughput and World Partition behaviour are
  expected to degrade once real content lands.

**Why it happened.** The Stage 0 audit recommended `D:` on free-space grounds without
checking the filesystem type. Recorded as an audit error, not a surprise.

**Mitigation.** `core.fileMode=false`, `core.autocrlf=false`, `core.ignoreCase=true`,
`core.longpaths=true` set repo-locally. Every Git command in Stage 1.5 used a per-invocation
`safe.directory` override so **no global Git security setting was weakened**.

**Unresolved by owner decision** (proceed, revisit before Stage 3). To close it properly,
either relocate the project to fixed NTFS, or free space on `C:`.

---

### KI-16 — MetaHuman exposes **no** MCP tools · **BLOCKER for Stage 3**

**Symptom.** All 53 registered toolsets and all 836 tools were enumerated in Stage 2. **Zero**
relate to MetaHuman. The only occurrence of the word "MetaHuman" in any tool name or
description is prose inside `FabToolset.InstallFabListing`.

**Evidence.** `MetaHuman`, `MetaHumanCharacter`, `MetaHumanCoreTech`, `MetaHumanSDK` plus ten
MetaHuman modules are all mounted (log-verified). The `AllToolsets` plugin simply registers no
MetaHuman toolset. See `STAGE2_MCP_DISCOVERY_REPORT.md` §5.

**Impact.** The 7-character pipeline cannot be automated through MCP. MetaHuman creation,
face/body editing, DNA export and groom authoring must be done by hand in the editor UI, or
wrapped in a custom toolset.

**Options.** (A) hand-author in the editor; (B) Fab presets — needs licensing approval;
(C) write a MetaHuman toolset — needs the toolchain from `KI-11`; (D) build with placeholder
skeletal meshes and swap MetaHuman in later.

**Recommendation.** (D) now, (A) later. Not resolved.

---

### KI-17 — GPU cannot run the MetaHuman editor · HIGH

**Symptom.** `LogMetaHumanCore: Warning: Unsupported RHI. Set RHI to DirectX 12` at startup,
despite D3D12 being the configured RHI. The adapter is `Intel(R) UHD Graphics` with
**128 MB dedicated VRAM**, 3965 MB shared, UMA, driver 32.0.101.7088 (2026-06-17). The engine
logged `Adapter only supports up to Feature Level 'SM5', requested Feature Level was 'SM6'`.

**Impact.** MetaHuman strand hair, subsurface skin and the MetaHuman Character editor viewport
are not viable on this hardware. Even if `KI-16` is solved by a custom toolset, the content
cannot be authored here.

**Caveat.** The RHI warning's exact failing check is **inferred**, not measured. It fires at
module load, before any MetaHuman asset is opened. Confirming it requires opening the editor —
out of scope for Stage 2.

**Fix.** A discrete GPU with ≥8 GB VRAM is the realistic requirement. Not resolved.

---

### KI-18 — No audio toolset over MCP · MEDIUM

**Symptom.** None of the 836 tools author or assign audio. The single "audio" hit is
`SequencerTools.set_clock_source`, which selects an audio time source for playback.

**Impact.** The frozen audio values (cues, volumes) cannot be applied through tools. `Metasound`,
`Synthesis`, `WaveTable`, `SoundFields` and `ResonanceAudio` are mounted but unreachable.

**Fix.** Apply audio in the editor UI, or accept a toolset gap for Stage 3 and revisit if a
custom toolset is ever written for `KI-16`. Not resolved.

---

### KI-19 — No cook / package / stage capability · MEDIUM

**Symptom.** No tool performs a cook, a stage, a package build, or a commandlet run. Automation
*testing* is fully covered (7 tools); building is not covered at all.

**Impact.** A shipping build cannot be produced or verified through the agent. Compounds
`KI-11` (no MSVC / Windows SDK), so packaging is unproven by two independent mechanisms.

**Fix.** Unreal GUI **Platforms → Windows → Package Project**, or a commandlet once the
toolchain exists. Not resolved.

---

### KI-20 — `SlateInspector` makes read-only enforcement unverifiable · HIGH (security)

**Symptom.** `SlateInspectorToolset` (14 tools) synthesises real Slate key and mouse events.
`Click`, `Type`, `PressKey`, `Drag`, `FillForm` and `SelectOption` can reach any editor
function — including ones no tool exposes, such as typing `py` into the console.

**Impact.** A tool list cannot prove what an agent can do while this toolset is callable. Any
"read-only" guarantee is a policy statement, not an enforced boundary.

**Mitigation.** Keep `SlateInspectorToolset` outside the Stage 3 allow-list. Classified
DESTRUCTIVE in `STAGE2_TOOL_INVENTORY.csv`. Not resolved (policy decision pending).

---

### KI-21 — MCP endpoint has no authentication · LOW while loopback-only

**Symptom.** Any local process can POST to `127.0.0.1:8000/mcp` and call all 839 tools. No
token, no session auth beyond the issued `Mcp-Session-Id`.

**Impact.** Acceptable only because the listener is verified loopback-only (LAN address returns
`ECONNREFUSED`). A single change to `DefaultBindAddress`, a port forward, or a tunnel would
expose full project control — including `AssetTools.delete` and `execute_tool_script` — with no
credential.

**Mitigation.** Never forward or proxy port 8000. Re-verify loopback-only whenever config
changes. Not resolved (inherent to the plugin).

---

### KI-22 — No suitable NTFS destination for the MetaHuman stage · HIGH

**Symptom.** The full volume inventory was measured in Stage 3A:

| Volume | File system | Type | Size | Free |
| --- | --- | --- | --- | --- |
| `C:` | NTFS | Fixed NVMe | 236.87 GB | **26.99 GB** |
| `D:` | **exFAT** | **Removable USB** | 114.61 GB | 78.5 GB — current project |
| `E:` | FAT | Removable | ~0 GB | 0 GB |
| *(none)* | NTFS | Fixed | 1.09 GB | 0.11 GB — Recovery partition, no letter |

The only journaled volume with a drive letter is `C:`, and it has 27 GB free against a 35.4 GB
engine install and a MetaHuman requirement that will exceed it. The only volume with space is
**exFAT on removable USB**.

**Impact.** Blocks the MetaHuman half of the project, not Stage 3a-3c. `KI-15` covers the exFAT
risk; this entry covers the *absence of an alternative*.

**Fix.** Either free ≥ 80 GB on `C:` and relocate, or attach an internal NTFS disk. Both need
owner action; neither was done here (nothing formatted, moved or deleted). Not resolved.

---

### KI-23 — No tool can add a component to a Blueprint class · MEDIUM

**Symptom.** All 17 `ActorTools` and 4 `PrimitiveTools` were enumerated. `add_component` takes an
**actor** owner (`owner:object*, component_type:object*, name:string*`); Simple Construction
Script editing is not exposed. `PrimitiveTools.add_cube/add_sphere/...` likewise operate on an
actor.

**Impact.** A Blueprint cannot gain a new component through MCP. This rules out adding a
`TextRenderComponent` nameplate, a second mesh slot, or any custom component.

**Mitigation used in the design.** `BP_MainCharacterBase` inherits `Character`, so the capsule,
skeletal mesh and movement components already exist and no component has to be added
(`STAGE3A_PREFLIGHT_REPORT.md` §2.7 `L-2`, §4.5). Not resolved; worked around.

---

### KI-24 — No tool saves a level · MEDIUM

**Symptom.** Searching all 836 tool names for `save` returns exactly four:
`AssetTools.save_assets`, `SceneTools.save_actor`, `ConfigSettingsToolset.SaveSection`,
`SequencerCustomBindingTools.save_default_spawnable_state`. None saves the current level map.

**Impact.** Actors spawned with `SceneTools.add_to_scene_from_class` may not persist to the
`.umap` through MCP. Either level assembly needs a manual Ctrl+S step, or the sequence must carry
its own spawnables so that `save_assets` on the sequence asset persists everything.

**Mitigation used in the design.** Prefer Sequencer spawnables
(`STAGE3A_PREFLIGHT_REPORT.md` §2.7 `L-3`, §8.3). Unproven until Stage 3 executes it. Not resolved.

---

### KI-25 — Registry asset name differs between documents · **RESOLVED 2026-12-10**

**Symptom.** `METAHUMAN_CHARACTER_REGISTRY.md` §1 named the shared registry
**`DA_MainCharacterRoster`**. The Stage 3A brief names it **`DA_MainCharacterRegistry`**.

**Impact.** Creating the asset under one name while another document references the other
guarantees a dangling reference.

**Resolution.** The brief's name won. `DA_MainCharacterRegistry` was created in Stage 3B and
the stale line in `METAHUMAN_CHARACTER_REGISTRY.md` §1 was corrected. `MIGRATION_PLAN.md` step 3
was also corrected in Stage 3C. Remaining mentions are historical notes only.

---

### KI-26 — Sequencer binding tags cannot be authored · LOW

**Symptom.** `SequencerTools.tag_binding` is not in `STAGE3_ALLOWLIST.csv`, so a binding cannot
carry a tag. Only `set_binding_name` / `get_binding_name` are permitted.

**Impact.** Any design that found characters by tag (e.g. `char.arun`) must use display names
instead. Names are unique here, so lookups still work, but names are weaker than stable ids: a
rename breaks a lookup, whereas a tag survives renaming.

**Mitigation used.** Bindings are named `char.<id>` with the frozen ids (`char.arun`,
`char.forest-guide`, `char.kannan`, …) and every name was verified after creation.

**Not resolved** — `find_binding_by_name` is name-based for the same reason.

---

### KI-27 — Mis-built graph nodes and assets cannot be removed · MEDIUM

**Symptom.** `BlueprintTools.delete_node`, `BlueprintTools.break_pins` and `AssetTools.delete`
are all absent from the allow-list, and removal tools that exist
(`remove_variable`, `remove_node_pin`, `remove_function_graph`, `remove_binding`,
`delete_marked_frame`, `remove_track`) are not permit-listed either.

**Impact.** A single wrong node is permanent. A mis-created asset cannot be recreated, because
`create` raises when the path exists and `create_level_sequence` would delete it first.

**Mitigation used.** Every node was authored as: discover the type id (`find_node_types`) →
read its signature (`get_node_type_pins`) → create → read the real pins back
(`get_node_infos`) → wire. No node was deleted or replaced in Stage 3B. Two naming traps were
caught before creating anything: boolean variable nodes are case-folded
(`bFoundResult` → `GetFoundResult`/`SetFoundResult`) and ocean-case class functions lose a
capital (`GetCharacterById` → `GetCharacterbyId`).

**Not resolved** — the risk is accepted for the remainder of the Blueprint work.

---

### KI-28 — No soft object, soft class or class-reference variable exists in the permitted tools · MEDIUM

**Symptom.** `BlueprintTools.add_variable` accepts only
`bool,int,float,byte,name,string,text,Vector,Rotator,Transform,Vector2D,LinearColor`;
`add_struct_variable` needs a `ScriptStruct`; `add_object_variable` produces a **hard** object
reference only. There is no way to author a `TSoftObjectPtr`, `TSoftClassPtr` or `TSubclassOf`
member.

**Impact.** The Stage 3A schema's `SoundAsset`, `PlaceholderMesh` and `MetaHumanClass` soft
pointers cannot be expressed. Storing them as hard references would force-load every audio and
MetaHuman asset on registry load — exactly what soft references exist to avoid.

**Mitigation used.** Three `string` fields hold paths: `SoundAssetPath`, `PlaceholderMeshPath`,
`MetaHumanClassPath`. All are empty and no code resolves them, so nothing can load the wrong
asset. When MetaHuman assembly starts, the conversion needs either a C++ module (`KI-11`) or a
tool that supports soft reference types.

**Not resolved.**

---

### KI-29 — `create_level_sequence` silently deletes an existing asset · HIGH (destructive inside a permitted tool)

**Symptom.** The toolset source shows `create_level_sequence` calling
`EditorAssetLibrary.delete_asset` when the target path already exists, "to avoid triggering a
modal overwrite dialog". The allow-list classifies the tool as MODIFY, not destructive.

**Impact.** Calling `create_level_sequence` twice on the same path destroys the first sequence
without a prompt and without a report. Every binding, marker and frame range is lost.

**Mitigation used.** `AssetTools.exists` was checked **before** the call and returned `false`,
so the create was safe. Any future run must preserve this guard.

**Not resolved** — the tool's behaviour is unchanged; only the calling convention protects us.

---

### KI-30 — `add_spawnable_from_class` silently no-ops unless the sequence is open · MEDIUM

**Symptom.** The toolset implementation calls
`LevelSequenceEditorSubsystem.add_spawnable_from_class`, which operates on the sequence open in
the Sequencer editor, not necessarily the sequence passed as an argument. Called on a
not-yet-opened asset it returns a proxy whose `bindingId` is
`00000000-0000-0000-0000-000000000000`, raises no error, and persists nothing.

**Impact.** A first pass reported seven "created" spawnables that did not exist
(`get_bindings` returned `[]`). Taken at face value, that is a silent data-loss bug: the
sequence would ship with no characters.

**Mitigation used.** `open_sequence` is called first; the bindings were then re-created,
re-named and verified (`get_bindings` = 7, each resolving the expected class), and the sequence
was closed and reopened to confirm persistence. The zero-GUID return is now the known
tell-tale of the no-op.

**Not resolved** — every future spawnable call must open the sequence first and verify
`bindingId` is non-zero.

---

### KI-31 — Marked frames cannot be labelled through MCP · LOW

**Symptom.** `add_marked_frame(sequence, frame)` takes no label. The created frames receive the
editor's automatic labels `A`, `B`, `C`, …

**Impact.** A reader of the sequence cannot tell which marker belongs to which character
without consulting `STAGE3B_IMPLEMENTATION_REPORT.md` §4 or the data assets' `RevealFrame`.

**Mitigation used.** The frames are exact and frozen (8/29/50/71/92/113/134) and the mapping is
documented. No tool was invented to work around it.

**Not resolved.**

---

### KI-32 — The project contains zero automation tests · HIGH (for verification claims)

**Symptom.** `AutomationTestToolset.ListTests` with `nameFilter: ""` and `tagFilter: ""` returns
`{"tests": [], "total": 0, "returned": 0}`. The automation subsystem was in state `Disabled`
with 0 enabled tests during preflight.

**Impact.** There is nothing to run. "Run the automation tests" therefore cannot produce a
pass/fail signal, and no Blueprint function can be upgraded from `COMPILED` to verified
behaviour by this route.

**Mitigation used.** Every function is reported as `COMPILED`, never as tested. The exact
runtime checks that would verify them are listed in `STAGE3B_IMPLEMENTATION_REPORT.md` §8.

**Not resolved** — the project would need authored tests, and running them on this hardware
(i3-N305, 7.7 GB RAM) would need a time budget.

---

### KI-33 — `Sequencer|Director|GetBoundActor(s)` look usable from an Actor Blueprint, but are not · MEDIUM

**Symptom.** `find_node_types` returns `Sequencer|Director|GetBoundActor` and
`…|GetBoundActors` in an `Actor` Blueprint graph, so they look like the obvious way to fetch a
spawned character. Both are `ULevelSequenceDirector` functions
(`LevelSequenceDirector.h:85,95`) and take an `FMovieSceneObjectBindingID`.

**Impact.** In an Actor graph there is no director instance to call them on, so a design that
relies on them cannot work. The player-side equivalents are
`Sequencer|Player|GetBoundObjects` / `GetObjectBindings`.

**Mitigation used in the Stage 3C design.** Characters are found with
`Actor|GetAllActorsOfClass` + `CastToBP_MainCharacterBase` + `GetCharacterId`. This needs no
binding proxy at all, and has the side benefit that identity survives any binding rename.

**Not resolved** — the trap remains for anyone reading only the palette.

---

### KI-34 — `get_node_type_pins` cannot be used as a read-only probe · MEDIUM

**Symptom.** The tool's implementation creates a real node in the **target** graph and removes
it afterwards (`blueprint.py:797–802`): `create_node(...)` then `remove_nodes([node])`.

**Impact.** Calling it dirties the Blueprint. During a read-only audit it is indistinguishable
from a write. Pin-level signatures therefore cannot be inspected without modifying an asset.

**Mitigation used.** The Stage 3C audit used only node **type ids** (`find_node_types`, whose
cache builds macros inside `/Engine/EngineMacros`, not the target graph) plus engine C++
headers. `is_dirty` stayed `false` on every watched asset.

**Not resolved** — pin verification must happen after creation, via `get_node_infos`.

---

### KI-35 — `add_object_variable` cannot hold engine classes, so the controller cannot store the sequence or player · HIGH

**Symptom.** The allow-list row for `BlueprintTools.add_object_variable` carries the
restriction *"object_class restricted to BP_CharacterDefinition / approved BP classes"*.
`LevelSequence`, `LevelSequencePlayer` and `LevelSequenceActor` are engine classes, not
approved BP classes.

**Impact.** A controller that keeps the sequence, the player or the sequence actor in a member
variable is non-compliant. Since a sequence reference is unavoidable, the whole
`BP_IntroSequenceController` task depends on an alternative route.

**Mitigation used in the Stage 3C design.** A stateless pattern: create the player in
`BeginPlay`, then re-resolve it each Tick through
`GetAllActorsOfClass` → `CastToLevelSequenceActor` → `GetSequencePlayer`; keep only `bool`
members (`add_variable` permits `bool`). The sequence itself would have to sit on an
**object-reference pin default** on `CreateLevelSequencePlayer`, which is allowed by signature
but has never been exercised in this project.

**Not resolved** — this is the decisive experiment for Stage 3D (`STAGE3C_FEASIBILITY_REPORT.md`
§8, Gate 1). Either the pin default works, or the policy needs an amendment naming
`LevelSequence` as a permitted `object_class`.

---

### KI-36 — No map exists and no permitted tool can create, open or save one · BLOCKER

**Symptom.** There is **no `.umap`** anywhere under `D:\TheWhisperingWilds\Content`. The open
level is `/Temp/Untitled_1` (`SceneTools.get_current_level`), a transient untitled world. No
allow-listed tool performs `new_level`, `open_level`, `save_actor` or level saving, and
`AssetTools.save_assets` is restricted to `/Game/TheWhisperingWilds/`, which a `/Temp/` world
is not.

**Impact.** Actors placed with `SceneTools.add_to_scene_from_class` cannot be persisted, and a
`BP_IntroSequenceController` cannot be placed at all. A Level Sequence is inert data, so with
no map there is no `ULevelSequencePlayer` and **nothing can be run**. `CaptureViewport`
evidence is also impossible.

**Mitigation used.** None available. The Stage 3C report treats this as Gate 0.

**Not resolved** — needs either one manual `Ctrl+S` of a real map under the approved content
root, or a level create/save capability.

---

### KI-37 — `E_WWIntroPhase` cannot be authored: no UserDefinedEnum tooling · MEDIUM

**Symptom.** The allow-list contains no enum creation tool (`add_enum`, `EnumTools`, any
`UserDefinedEnum` writer). `add_variable` accepts only primitives, structs and object refs.

**Impact.** The Unity `IntroPhase` state machine
(`PlayingIntro → TitleScreenReady → TransitioningToMenu → Completed`) cannot be reproduced as
an enum. A `byte`/`int` with documented constants is the only compliant substitute, which
weakens type safety and readability.

**Not resolved.**

---

### KI-38 — Event and dispatcher names are restricted to two approved strings · MEDIUM

**Symptom.** `BlueprintTools.add_event` is restricted to *"names from the approved event list"*,
whose only named examples are `OnRevealRequested` and `OnMetaHumanAssigned`.
`add_event_dispatcher` is restricted to *"names from the approved list"*. Neither list contains
a completion or failure event.

**Impact.** The controller cannot expose `OnIntroComplete`, `OnCharacterMissing` or similar
without a policy change. Binding the player's `OnFinished` dispatcher also needs a custom event
to bind to, so it is affected too.

**Mitigation used in the design.** Completion and failure are polled (`T ≥ Duration`, per-id
missing check) and stored in `bool`/`int` members. `ReceiveBeginPlay` and `ReceiveTick` are
inherited events that are already implemented on an `Actor` Blueprint, so the two entry points
need no `add_event` at all.

**Not resolved** — a public completion callback needs an approved name.

---

### KI-39 — Runtime verification is impossible through MCP · HIGH

**Symptom.** The only PIE-related allow-listed tool is
`EditorAppToolset.IsPIERunning` (READ). There is no start/stop/simulate tool. Combined with
`KI-32` (0 automation tests) and `KI-36` (no map), there is no way to execute gameplay.

**Impact.** No Blueprint behaviour — existing or future — can be upgraded from `COMPILED` to
verified at runtime by the agent. Reviews can only prove graph shape and data values.

**Mitigation used.** Every report separates static graph verification from runtime
verification, and no function is described as tested.

**Not resolved** — needs a PIE control tool plus a map, after which a human-run PIE pass can be
recorded with `CaptureViewport`.

---

### KI-40 — `LS_MainCharacterIntroduction` encodes no reveal timing · HIGH

**Symptom.** The seven marked frames (8/29/50/71/92/113/134) are inert labels; they carry no
keys. Each binding has exactly two tracks — `MovieSceneSpawnTrack` and
`MovieScene3DTransformTrack` — and **every section is unbounded** (`get_section_range` raises
"Section does not have a start frame"). Master track count is 0 and there is no audio or
visibility track.

**Impact.** On playback all seven spawnables appear at frame 0 and remain for the whole range.
The asset therefore does **not** deliver the frozen reveal timing on its own; Stage 3B verified
structure (bindings, markers, rate) but the reveal is not yet a behaviour. This also means the
"reveal" cannot be demonstrated until a controller or property tracks drive visibility.

**Mitigation used.** Stage 3C recommends controller-driven reveals (§4.1 Option A) so the
sequence asset stays byte-identical and the frozen markers are untouched.

**Not resolved** — the timing has to be implemented somewhere before it can be observed.

---

### KI-41 — No persistent map can be created or saved by permitted tools · BLOCKER

**Symptom.** No `.umap` exists in `Content/` and the open level is `/Temp/Untitled_1` (transient).
The only level-related allow-listed Scene tool is `add_to_scene_from_class`; `load_level`,
`save_actor`, `duplicate`, `move`, `StartPIE` and `StopPIE` are not allow-listed. `save_assets` is
restricted to `/Game/TheWhisperingWilds/`, so a `/Temp/` world cannot be saved through it.

**Impact.** A Level Sequence Actor or controller cannot be placed into a persistent map, so the
intro cannot run. This blocks the Stage 3C implementation objective entirely.

**Manual route.** Create and save `/Game/Maps/L_WhisperingWilds` in the editor
(`File → New Level` → `File → Save Current Level As…`), set it as Editor/Game default map, restart
and verify. See `STAGE3C_IMPLEMENTATION_REPORT.md` §2.3.

**Not resolved** — requires a human editor action and/or a map tool/policy amendment.

---

### KI-42 — `create_level_sequence` is policy-bound to `LS_IntroReveal`, not the mandated runtime sequence · HIGH

**Symptom.** The allow-list restricts `create_level_sequence` to
`package_path=/Game/TheWhisperingWilds/Sequences; asset_name must be LS_IntroReveal`. The Stage 3C
brief requires `LS_MainCharacterIntroduction_Runtime` and forbids modifying
`LS_MainCharacterIntroduction`.

**Impact.** The runtime possessable sequence cannot be created under the mandated name. Creating
`LS_IntroReveal` would be an unrequested permanent asset (no deletion tool, `KI-27`).

**Not resolved** — needs a policy amendment authorizing `LS_MainCharacterIntroduction_Runtime`.

---

### KI-43 — `/Game/Maps` is outside the approved MCP content roots · HIGH

**Symptom.** `create_folder` is limited to the six approved roots under `/Game/TheWhisperingWilds/`.
`OpenEditorForAsset` and `save_assets` are restricted to `/Game/TheWhisperingWilds/`.

**Impact.** Even after a human creates `/Game/Maps/L_WhisperingWilds`, the agent cannot open or
save that map through MCP. The mandated map path and the MCP path policy conflict.

**Not resolved** — owner must either permit `/Game/Maps/` or relocate the map under an approved
root (and amend `create_folder` accordingly).

---

### KI-44 — “Approved staging layout” for `add_to_scene_from_class` is undocumented · MEDIUM

**Symptom.** `add_to_scene_from_class` requires `name must be CHAR_<character id> or CAM_Intro;
xform must match the approved staging layout; snap_to_ground=false`. No document defines the
transforms.

**Impact.** The seven character actors cannot be placed compliantly by the agent even when a map
exists.

**Not resolved** — owner must supply the seven world transforms (or authorize manual placement).

---

### KI-45 — Sequencer keyframing tools use tick-space frame numbers, not display frames · HIGH

**Symptom.** `add_key_bool` / `add_key_float` / `add_key_integer` pass `frame` directly as
`unreal.FrameNumber(value=int(frame))` (`animation_toolset/toolsets/keyframing.py`). At the
project's `20/1` display rate and `24000/1` tick resolution there are **1200 ticks per display
frame**.

**Impact.** Passing display frame `8` would key tick 8 (≈ frame 0.0067), not frame 8. Correct
inputs for the frozen reveals are ticks `9600, 34800, 60000, 85200, 110400, 135600, 160800`.

**Not resolved** — any authoring pass must convert display frames to ticks; the allow-list wording
should be clarified.

---

### KI-46 — `add_track_to_binding` is policy-gated on `find_tracks_by_type`, which cannot discover a new track type · HIGH

**Symptom.** `add_track_to_binding` is restricted to *"track_type must come from
find_tracks_by_type"*, but `find_tracks_by_type` only returns tracks that already exist on the
binding. `add_key_visibility` is not allow-listed.

**Impact.** A new Bool/Visibility property track cannot be authorized as a "new" track type under
the literal restriction, blocking visibility-track authoring even after the map/sequence gates are
cleared.

**Not resolved** — needs a policy clarification permitting approved track classes (e.g.
`MovieSceneBoolTrack`) for `add_track_to_binding`.

---

### KI-47 — No component tool means no visible character placeholder · HIGH

**Symptom.** `ActorTools.add_component` is not allow-listed and `BP_MainCharacterBase` has no mesh
component. The seven character BPs are invisible actors.

**Impact.** Even a correct reveal cannot be visually observed in PIE. Runtime verification of
"visible after reveal" is impossible until meshes are added manually.

**Manual route.** Add a Static/Skeletal Mesh placeholder component to each `BP_Character_<Name>` in
the editor, compile and save. Do not claim visual completion before this. MetaHuman remains out of
scope (`KI-17`).

**Not resolved.**

---

## Resolved

### ~~KI-03~~ — Six-character roster did not match the Unity source · RESOLVED 2026-12-10

**Was.** Unity had 5 mains (`meenakshi, murugan, selvam, velu, kannan`); the brief had 6
(`arun, murugan, velu, selvam, meenakshi, forest-guide`) — adding `arun` and
`forest-guide`, dropping `kannan`.

**Owner decision.**
- `arun` **accepted** as a main character (in addition to being the player).
- `forest-guide` **accepted** as a main character.
- `kannan` **retained** as a **7th** main character at reveal **6.70 s** — no shipped
  character is removed.

**Roster is now seven.** See `KI-12` for the resulting deviation from "exactly six".

### ~~KI-04~~ — Animation/sound assignments cross-swapped · RESOLVED (accepted as-is)

**Was.** The fisherman (Selvam) received `Farm` + `sfx_farm_tool`, while the craftsman
(Velu) received `Fish` + `sfx_fishing_cast`.

**Owner decision: the baseline wins.** All values are kept exactly as written. No
re-mapping is performed. The continuity observation is retained here for the record and
must not be silently "corrected" later by anyone reading the source occupations.

