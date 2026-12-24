# STAGE3C_IMPLEMENTATION_REPORT.md

**STAGE 3C IMPLEMENTATION — persistent map and introduction foundation**

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine 5.8.4, Blueprint-only)
- **Baseline commit:** `15ad708bb1e6e0b15fc40c2780202d0d21f1d171` — verified before and after, tree clean
- **Date:** 2026-12-10
- **Policy:** `STAGE3_ALLOWLIST.csv` — 222 permitted of 836 tools, 0 destructive
- **Outcome:** **BLOCKED at the first stop condition. No asset was created, modified, saved or deleted.**

---

## 0. Verdict

| Requirement | Result |
| --- | --- |
| Persistent map `/Game/Maps/L_WhisperingWilds` | **BLOCKED — cannot be created or saved by any permitted tool** (`KI-41`) |
| Map reopens after editor restart | **NOT TESTED** — no map exists |
| `LS_MainCharacterIntroduction` preserved | **YES — byte-identical**, hash `799230BA…F9EBEE`, tree clean |
| `LS_MainCharacterIntroduction_Runtime` created | **BLOCKED — the only permitted creation tool is policy-bound to the name `LS_IntroReveal`** (`KI-42`) |
| Seven possessable bindings from level actors | **BLOCKED** — requires seven placed actors, which requires a saved map |
| Visibility control at the frozen frames | **DESIGNED, NOT AUTHORED** — exact values in §5; blocked by §3 and `KI-46` |
| Characters persist after the cinematic | **DESIGNED (possessable + `KeepState`), NOT TESTED** |
| Sequence Actor resolves its sequence | **BLOCKED** — cannot place a `LevelSequenceActor` (`add_to_scene_from_class` is restricted to character BPs and cameras) |
| Actual PIE test | **IMPOSSIBLE VIA MCP** — `StartPIE`/`StopPIE` denied (`KI-39`) |
| Git commit | **NONE** — zero changes to commit |

**Why it stopped.** The directive's own stop conditions are met three times over: a necessary
operation (map creation/save) is not allow-listed; the mandated runtime-sequence name is not
permitted by the sequence-creation tool's restriction; and runtime verification requires PIE
control that is denied. No denied tool was used, and nothing was worked around.

---

## 1. Preservation and checkpoint evidence

### 1.1 Baseline

| Check | Result |
| --- | --- |
| `git rev-parse HEAD` | `15ad708bb1e6e0b15fc40c2780202d0d21f1d171` |
| `git status --porcelain` | empty (clean) |
| Log | `15ad708 → bb7761a → f3d01dd → 44d7e76` |
| Tracked files | 28 |
| `.uasset` on disk | 20 |
| `.umap` on disk | **0** |
| Secret scan (tracked files) | no credential-like strings |

### 1.2 Frozen sequence — unchanged

| Property | Value (re-read this session) |
| --- | --- |
| Display rate | `20/1` |
| Tick resolution | `24000/1` |
| Playback range | `0 → 140` |
| Marked frames | `8, 29, 50, 71, 92, 113, 134` (labels `A`–`G`) |
| Bindings | 7 |
| Dirty flag | `false` |
| SHA-256 | `799230BA661CACB7D3E9A9CEAB3016E7FDB01C83061F262BA77DC95300F9EBEE` |

### 1.3 Frozen data — unchanged

`is_dirty` was `false` for `BP_MainCharacterBase`, `BP_MainCharacterManager`,
`BP_CharacterRegistry`, `BP_CharacterDefinition` and `DA_MainCharacterRegistry` at the end of the
audit, exactly as at the start. All seven definitions, ids, Tamil names, occupations, sound ids,
volumes and reveal times are the Stage 3B values; nothing in this stage wrote to them.

### 1.4 What this stage actually executed

Only READ tools, plus `AssetTools.exists`/`is_dirty` (READ) and engine source inspection.
`SceneTools.add_to_scene_from_class` was **not** called, because anything it adds to the current
`/Temp/Untitled_1` world cannot be saved (no `save_actor`, and `/Temp/` is outside the save root).

### 1.5 Environmental interruption during final verification

While the closing checks were running, the host rebooted **uncleanly**:

| Evidence | Value |
| --- | --- |
| Kernel-Power event 41 | 2026-12-10 20:05:54 — "rebooted without cleanly shutting down first" |
| Event 6008 | previous shutdown at 08:51:12 was unexpected |
| Unreal Editor | no longer running; the MCP endpoint returns `ECONNREFUSED` |
| `D:` volume | briefly absent (USB disk re-enumerating), then remounted as `exFAT`, 78.5 GB free |

Post-remount integrity was re-verified independently of the editor:

| Check | Result |
| --- | --- |
| `D:\TheWhisperingWilds` present | yes |
| HEAD | `15ad708` |
| `git status --porcelain` | clean |
| `git fsck --no-progress` | exit `0`, no errors |
| Tracked files present | 28 / 28 |
| `.uasset` / `.umap` | 20 / **0** |
| Sequence SHA-256 | `799230BA…F9EBEE` — **identical to the pre-reboot value** |

`Config/DefaultEditor.ini` is a tracked **0-byte** file in `HEAD` (blob size 0), so it is an
original empty config, not crash damage.

**Conclusion:** the crash caused no data loss. However, the editor is now closed and the MCP
toolset is unreachable, so **no further Unreal work can be attempted in this session**. The only
viable storage is a removable exFAT USB disk with no git remote (`KI-22`), which makes an unclean
shutdown a genuine data-loss risk (R10).

---

## 2. Persistent map status

### 2.1 What exists

| Fact | Evidence |
| --- | --- |
| No `.umap` anywhere in `Content/` | filesystem count = 0 |
| `/Game/Maps` does not exist | `AssetTools.exists` = `false`; root folder listing has no `Maps` |
| `/Game/TheWhisperingWilds/Maps` does not exist | `AssetTools.exists` = `false` |
| Current level | `/Temp/Untitled_1` — transient, untitled |
| Level content | `WorldSettings`, `Brush_0`, lights, `StaticMeshActor`, `WorldPartitionMiniMap` — none persist |
| `IsPIERunning` | `false` |
| `GameDefaultMap` | `/Engine/Maps/Templates/OpenWorld` (an engine template, not project content) |

### 2.2 Why no permitted tool can fix this

Among all 836 inventoried tools, the only level-related entries are the SceneTools level-instance
group. The three tools that could create or persist a world are **outside** the allow-list:

| Tool | Class | Denied reason (inventory) |
| --- | --- | --- |
| `SceneTools.load_level` | MODIFY | mutating verb |
| `SceneTools.save_actor` | MODIFY | mutating verb |
| `EditorAppToolset.StartPIE` / `StopPIE` | MODIFY | runs/stops gameplay |

`SceneTools.create_level_instance` / `commit_level_instance` create a *level instance actor*, not
a map, and still require `save_actor` to persist. `AssetTools.duplicate` (which could have copied
an engine template map) and `AssetTools.move` are **denied**.

`AssetTools.save_assets` is allowed but restricted to `/Game/TheWhisperingWilds/`; the current
world is `/Temp/`, so saving it is impossible through that tool as well.

**Conclusion:** the persistent map is a hard, policy-level blocker. This is the same blocker
already recorded as `KI-36`, now confirmed against the actual tool inventory rather than inferred.

### 2.3 Exact manual Unreal Editor operation (requested by the brief)

This is the only compliant route. A human must perform it once:

1. **Create the map.** In the Editor: `File → New Level…` (`Ctrl+N`) → select **Empty Level** →
   **Create**. (A `Basic` level is also acceptable if lighting is wanted for the placeholder pass.)
2. **Create the folder.** In the Content Browser, right-click the `Content` root → **New Folder** →
   name it exactly `Maps`. This yields `/Game/Maps`.
3. **Save the map.** `File → Save Current Level As…` (`Ctrl+Shift+S`) → destination
   `/Game/Maps` → name `L_WhisperingWilds` → **Save**.
4. **Make it the project map.** `Edit → Project Settings → Maps & Modes` → set both
   **Editor Startup Map** and **Game Default Map** to `L_WhisperingWilds`.
5. **Prove persistence.** Close the editor completely, reopen the project, and confirm
   `L_WhisperingWilds` is the current level and still exists at `/Game/Maps`.
6. **Agent-side proof (read-only).** `SceneTools.get_current_level` must return
   `/Game/Maps/L_WhisperingWilds`; `AssetTools.exists` must return `true` for that path.

A `.umap` is a binary asset; it must be created and saved by the editor, not by the agent.

### 2.4 A path-policy conflict the owner must resolve

The mandated path `/Game/Maps/L_WhisperingWilds` is **outside** every approved content root:

- `AssetTools.create_folder` — *"path must be exactly one of the six approved roots; no nesting
  beyond one level"*. The six roots are `Characters/`, `Data/`, `Blueprints/`, `Sequences/`,
  `Placeholders/`, `Tests/` under `/Game/TheWhisperingWilds/`. `/Game/Maps` is none of them.
- `EditorAppToolset.OpenEditorForAsset` — *"asset restricted to `/Game/TheWhisperingWilds/`"*.
- `AssetTools.save_assets` — *"asset_paths restricted to `/Game/TheWhisperingWilds/`"*.

So even after a human creates and saves the mandated map, **the agent cannot open or save it**
through MCP. The functional options are:

- **Option A (recommended):** amend the policy to permit `/Game/Maps/` for map assets, keeping the
  mandated path.
- **Option B:** relocate the map to `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds`, which is
  one folder below an approved root but still a seventh folder, so `create_folder` would *still*
  be non-compliant and a policy amendment is needed anyway.

Either way the map path needs an explicit authorization. This is `KI-41`/`KI-43`.

---

## 3. Runtime sequence status

### 3.1 The mandated asset was not created

`/Game/TheWhisperingWilds/Sequences/LS_MainCharacterIntroduction_Runtime` does not exist
(`AssetTools.exists` = `false`). Creating it is blocked by an explicit policy restriction:

> `create_level_sequence` — *"package_path=/Game/TheWhisperingWilds/Sequences; asset_name must be
> **LS_IntroReveal**"*

The same restriction propagates through the entire sequencer-write batch: `add_section`,
`set_binding_name`, `add_binding_to_folder`, `add_track_to_folder`, and most review tools all say
*"approved sequence only"* and `add_binding_to_folder` names `LS_IntroReveal` as the only permitted
owner. `LS_IntroReveal` does not exist either, so the policy was written for a different asset
name than the one this stage mandates.

Creating `LS_IntroReveal` instead would (a) not satisfy the brief, and (b) create an unrequested
permanent artifact with no deletion tool (`KI-27`). **Not done.** This is `KI-42`.

### 3.2 Nothing was created to "test the tool"

`create_level_sequence` also silently deletes and replaces an asset of the same name. Running it
speculatively on the mandated name is forbidden by its own restriction, so it was not run at all.

### 3.3 Original sequence untouched

`LS_MainCharacterIntroduction` is open in the editor (it was already open at stage start) but was
never written. The seven markers remain `A`–`G` at 8/29/50/71/92/113/134, and its hash and git
state are unchanged (§1.2). The directive's "preserve the original" requirement is satisfied
because **no write of any kind was issued**.

---

## 4. Character binding type

### 4.1 Possessable is the correct type — and it is what the brief warns about

| Type | Actor lifetime | Suitable for continuing gameplay? |
| --- | --- | --- |
| **Possessable** (level actor bound into the sequence) | The map's actor; sequence never destroys it | **Yes** — this is the required architecture |
| **Spawnable** (`MovieSceneSpawnTrack`) | Spawned on the sequence, destroyed/restored on stop | **No** — not persistent |

The Stage 3B sequence uses **spawnables**, and this stage confirmed the exact lifecycle
mechanism: all seven spawn sections report `completionMode = ProjectDefault`, which resolves
through `UMovieSceneSequence::DefaultCompletionMode` to
`[/Script/LevelSequence.LevelSequence] DefaultCompletionMode=RestoreState`
(`BaseEngine.ini:3693–3694`, not overridden by the project). `RestoreState` means the spawnable is
**destroyed** when the sequence stops or finishes. That matches the brief's warning: the existing
spawnables must **not** be treated as the continuing gameplay character system.

### 4.2 Why possessables could not be created

The permitted path is `add_actors` / `add_actors_by_name`, both of which bind actors **that already
exist in the current level** (`LevelSequenceEditorSubsystem.add_actors`,
`EditorLevelLibrary.get_all_level_actors`). There is no level, and `add_to_scene_from_class`
writes only into the transient `/Temp/Untitled_1` world, which cannot be saved. Binding transient
actors would produce a sequence full of broken references after any restart. **Not attempted.**

`add_possessable` is **not** allow-listed, and `add_spawnable_from_class` is restricted to
`CameraActor`/`CineCameraActor` only, so a character spawnable cannot be created either.

### 4.3 Binding names

The frozen convention `char.<id>` remains mandatory (`KI-26` tags are unavailable). The seven ids
are `arun, murugan, velu, selvam, meenakshi, forest-guide, kannan`; `set_binding_name` permits
exactly those strings, so the runtime sequence can comply once its creation is authorized.

---

## 5. Reveal timing — exact track design (designed, not authored)

### 5.1 The core fact

Markers alone implement nothing. In the current asset the seven marked frames are inert, all
spawn/transform sections are **unbounded**, and there is no visibility, bool, property, audio or
master track. On playback every character is present from frame 0 (`KI-40`). This stage did not
change that, by design.

### 5.2 Exact values for the visibility tracks

Intended design: one **Bool property track** per possessable binding, animating `bHidden`
(`SetCharacterVisible(bVisible)` is implemented as `SetActorHiddenInGame(not bVisible)`, so
`bHidden = !bVisible`). One section per track, bounded `0 → 140`, completion mode **`KeepState`**,
so the last evaluated value survives the end of the cinematic.

| # | Character | Reveal frame (20 fps) | Reveal time | Key: `bHidden` @ frame 0 | Key: `bHidden` @ reveal frame | Reveal key in ticks (`frame × 1200`) |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | `arun` | 8 | 0.40 s | `true` | `false` | **9600** |
| 2 | `murugan` | 29 | 1.45 s | `true` | `false` | **34800** |
| 3 | `velu` | 50 | 2.50 s | `true` | `false` | **60000** |
| 4 | `selvam` | 71 | 3.55 s | `true` | `false` | **85200** |
| 5 | `meenakshi` | 92 | 4.60 s | `true` | `false` | **110400** |
| 6 | `forest-guide` | 113 | 5.65 s | `true` | `false` | **135600** |
| 7 | `kannan` | 134 | 6.70 s | `true` | `false` | **160800** |

Section bounds: start `0`, end `140` display frames. Sequence range stays `0 → 140`, rate `20/1`,
tick `24000/1`. Blend: constant/hard cut (no cross-fades, consistent with the Unity design).

Semantics: before its reveal frame the character evaluates `bHidden = true` (invisible); from the
reveal frame onward `bHidden = false` (visible). Because the actors are **possessables**, they
exist in the map regardless of the sequence; because the last section state is **`KeepState`**,
they stay visible after the cinematic. Replaying from frame 0 re-applies `true` at frame 0, so the
reveal repeats — and no actor is ever created or destroyed, so **duplicates are impossible by
construction**.

### 5.3 Two numeric traps that must be resolved before authoring

1. **Frame units.** `add_key_bool(section, channel_name, frame, value)` is implemented as
   `channel.add_key(time=unreal.FrameNumber(value=int(frame)))` — a **tick-space** frame number,
   with no display-rate conversion
   (`animation_toolset/toolsets/keyframing.py:105–127`). At tick `24000/1` and 20 fps there are
   **1200 ticks per display frame**, so the value `8` would key tick 8 (display frame 0.0067), not
   frame 8. The tick column in §5.2 is therefore the correct input; the allow-list's phrasing
   *"frame within 0-140 at 20 fps"* would, if taken literally, produce keys in the wrong place.
   Recorded as `KI-45`.
2. **Track type authorization.** `add_track_to_binding(binding, track_type)` calls
   `binding.add_track(track_type)` and accepts any track class, but the policy requires
   *"track_type must come from `find_tracks_by_type`"* — and `find_tracks_by_type` **only returns
   tracks that already exist** on the binding (`sequencer.py:857–872`). As written, the
   restriction cannot authorize adding a brand-new Bool/Visibility track, and
   `add_key_visibility` is not permitted at all. Recorded as `KI-46`.

### 5.4 Property-path ambiguity

`set_property_name_and_path` must satisfy *"property_path must target an approved
BP_MainCharacterBase property"*. `bHidden` is inherited from `AActor` and is **not** declared on
`BP_MainCharacterBase` (its only declared variable is `Definition`). Whether inherited properties
count as "approved BP_MainCharacterBase properties" is undefined. This must be answered before
authoring, otherwise the visibility track is non-compliant on paper even though the engine
supports it.

---

## 6. Sequence Actor and player connection

### 6.1 Placement is blocked

The brief prefers a `LevelSequenceActor` placed in the persistent map. `add_to_scene_from_class`
is restricted to *"BP_MainCharacterBase subclasses or CineCameraActor"*, so it **cannot place a
`LevelSequenceActor`**. There is also no map to place it in. Status: **not created, not tested**.

### 6.2 Discovery path remains unverified

The Stage 3C feasibility design (re-resolve the actor each Tick with
`GetAllActorsOfClass` → `CastToLevelSequenceActor` → `GetSequencePlayer`, no engine-class
variables) is unchanged and still plausible, but it has **never been executed**. The directive's
requirement — *"Do not modify the real controller until the object-reference approach has been
verified"* — is therefore satisfied trivially: no controller exists and none was modified.

No permanent experimental Blueprint was created.

---

## 7. Visual limitations and placeholder plan

### 7.1 Current state — do not claim visibility

The seven `BP_Character_<Name>` Blueprints are `BP_MainCharacterBase` children with **no mesh,
no camera, no animation component**. `ActorTools.add_component` is **not allow-listed**, so no
component can be added by the agent. Even with a map and a visibility track, a "revealed"
character is an **invisible actor**. No claim of in-game visibility is made or implied.

### 7.2 Placeholder plan (manual, per character — 7 repetitions)

1. Open `BP_Character_Arun` (repeat for Murugan, Velu, Selvam, Meenakshi, ForestGuide, Kannan).
2. `+ Add` → **Static Mesh** component (or **Skeletal Mesh** if a placeholder skeleton exists).
3. Assign `/Engine/BasicShapes/Cylinder` (humanoid-height placeholder) or an approved project
   placeholder; set relative location `Z = 90` and scale `(0.6, 0.6, 1.8)`.
4. Set **Actor Hidden In Game = true** in the level instance (or leave the bool track's frame-0
   key to hide it during playback).
5. **Compile** and **Save** each Blueprint.
6. Keep the mesh as a *cosmetic placeholder only*; it must be replaceable by MetaHuman later
   without touching `GetCharacterId`, `ApplyDefinition` or the reveal track.

MetaHuman assembly is out of scope on this hardware (`KI-17`: i3-N305, 7.7 GB RAM, 128 MB VRAM).

---

## 8. Runtime verification

### 8.1 Static verification performed

| Claim | Method | Result |
| --- | --- | --- |
| Baseline unchanged | git + hashes | **PROVEN** |
| Sequence unchanged | markers/bindings/rate/range/hash | **PROVEN** |
| No map | filesystem + `exists` + `get_current_level` | **PROVEN ABSENT** |
| No runtime sequence | `exists` | **PROVEN ABSENT** |
| Spawnable lifecycle | `ProjectDefault` + `BaseEngine.ini` + section reads | **PROVEN BY CONFIGURATION** |
| `SetCharacterVisible` semantics | `read_graph_dsl` → `SetActorHiddenInGame(not bVisible)` | **PROVEN** |
| Keyframe unit behaviour | `keyframing.py:105–127` | **PROVEN FROM SOURCE** |

### 8.2 Runtime verification not possible

| Brief requirement | Status | Blocker |
| --- | --- | --- |
| The map opens | NOT TESTED | no map (`KI-41`) |
| Sequence actor resolves its sequence | NOT TESTED | no map, no sequence actor placement |
| Introduction begins | NOT TESTED | no map, no player |
| Seven characters reveal at correct frames | NOT TESTED | no map, no tracks, no PIE |
| Characters visible after the introduction | NOT TESTED | no map, no mesh |
| No duplicates | NOT TESTED | no map |
| Replay works | NOT TESTED | no map |
| Stop and restart work | NOT TESTED | no map |

`StartPIE`/`StopPIE` are denied; only `IsPIERunning` (READ) is permitted. There are 0 automation
tests. A human must press Play. This report therefore contains **zero** runtime evidence, and
nothing here may be described as "working".

### 8.3 Static-vs-runtime honesty statement

Everything in §1–§7 is **static**: source, asset read-back, or configuration. No graph executed, no
frame evaluated, no actor spawned, no viewport captured. Any future stage must label each claim
`COMPILED` (graph shape proven) or `VERIFIED AT RUNTIME` (observed in PIE), and may not promote one
to the other without a run.

---

## 9. Remaining risks

| # | Risk | Severity | Note |
| --- | --- | --- | --- |
| R1 | A human saves the `/Temp/Untitled_1` world instead of creating a fresh level, inheriting a World Partition mini-map and template actors | MEDIUM | Use `File → New Level` as written in §2.3 |
| R2 | Keys authored in display frames land at tick 8 instead of frame 8 (`KI-45`) | HIGH | Always pass `frame × 1200` |
| R3 | A Bool/Visibility track cannot be authorized as a *new* track type (`KI-46`) | HIGH | Needs a policy clarification |
| R4 | `bHidden` rejected as an "approved BP_MainCharacterBase property" | MEDIUM | Confirm inherited properties are acceptable |
| R5 | Possessable bindings silently lose their actor if the map is re-saved with renamed labels | MEDIUM | Bind by id, never by label, once actors exist |
| R6 | A `KeepState` visibility section hides characters again if the map's default `bHidden` is false and the sequence is scrubbed backwards past frame 0 | LOW | Frame-0 key must be authored |
| R7 | `create_level_sequence` replaces an existing asset of the same name without confirmation | HIGH | Never re-run it on a populated name |
| R8 | Characters remain invisible placeholders even after a "successful" reveal | HIGH | §7; do not claim visual completion |
| R9 | No deletion tools — any wrong asset is permanent (`KI-27`) | HIGH | Author nothing until Gate 0 is answered |
| R10 | The project lives on a removable **exFAT** USB disk with **no git remote**; the host already rebooted uncleanly once during this stage (20:05:54) | HIGH | 0-byte configs exist in `HEAD` and `fsck` is clean, so nothing was lost — but commit locally after **every** asset batch and keep the drive safely mounted |

---

## 10. Exact policy conflicts requiring an owner decision

These are the only things standing between "designed" and "implemented". All are authorization
questions, not engineering unknowns.

| # | Conflict | Required authorization |
| --- | --- | --- |
| 1 | No tool creates/saves a map; `/Game/Maps` is outside every approved root | Create/save the map manually (§2.3) **and** permit `/Game/Maps` for `OpenEditorForAsset`/`save_assets` |
| 2 | `create_level_sequence` is bound to `asset_name = LS_IntroReveal` | Amend to permit `LS_MainCharacterIntroduction_Runtime` |
| 3 | `add_track_to_binding` requires the type to come from `find_tracks_by_type`, which only lists existing tracks | Clarify that approved new track classes (Bool/Visibility) may be added |
| 4 | `property_path` must be an "approved BP_MainCharacterBase property"; `bHidden` is inherited | Confirm `bHidden` is acceptable, or name the intended property |
| 5 | `add_to_scene_from_class` requires "the approved staging layout", which is not documented anywhere | Supply the seven `CHAR_<id>` transforms, or place the actors manually |
| 6 | No PIE start/stop and 0 automation tests | Human-run PIE, or authorize PIE control |

---

## 11. Recommended next step (do not proceed without it)

1. **Human, once:** perform §2.3 (create + save `/Game/Maps/L_WhisperingWilds`, set project maps,
   restart, verify).
2. **Owner, once:** answer the six items in §10.
3. **Then, in this order:** create the runtime sequence (authorized name) → place the seven
   `CHAR_<id>` actors using the approved staging transforms → `add_actors_by_name` to create seven
   possessable bindings → bind names to `char.<id>` → add Bool `bHidden` tracks with the §5.2 keys
   in **tick space** → `KeepState` → save → human PIE → verify reveal/persistence/replay.
4. **Only after** all of that: the controller (`BP_IntroSequenceController`), under the Stage 3C
   feasibility gates.

Nothing about this sequence can be validated by static inspection alone.

---

## 12. Git commit

**No commit was created.** There are no changes in `D:\TheWhisperingWilds`: `git status
--porcelain` is empty, HEAD remains `15ad708`, 20 `.uasset`, 0 `.umap`, 28 tracked files. Creating
an empty commit would misrepresent progress, so none was made.

**Files changed in this stage:** documentation only, in the workspace (`docs/unreal-migration/`),
never in the Unreal project.

---

## 13. New findings recorded

| ID | Severity | Summary |
| --- | --- | --- |
| `KI-41` | BLOCKER | No permitted tool can create or save a map; the current level is transient `/Temp/Untitled_1` and `/Game/Maps` is outside the approved roots |
| `KI-42` | HIGH | `create_level_sequence` is policy-bound to `LS_IntroReveal`, so the mandated `LS_MainCharacterIntroduction_Runtime` cannot be created |
| `KI-43` | HIGH | `OpenEditorForAsset` and `save_assets` are restricted to `/Game/TheWhisperingWilds/`, so a mandated `/Game/Maps` asset cannot be opened or saved via MCP |
| `KI-44` | MEDIUM | `add_to_scene_from_class` requires an "approved staging layout" whose coordinates are not documented anywhere |
| `KI-45` | HIGH | Keyframing tools treat `frame` as tick-space (`FrameNumber`), not display frames; at 20 fps the factor is 1200 |
| `KI-46` | HIGH | `add_track_to_binding` requires a type returned by `find_tracks_by_type`, which only returns existing tracks; `add_key_visibility` is not permitted |
| `KI-47` | HIGH | `add_component` is not allow-listed, so no placeholder mesh can be added; visible reveals remain impossible until a manual mesh pass |

---

## 14. Boundary statement

**Done:** baseline verification, full allow-list/inventory cross-check for map, level, scene,
sequence and keyframe capabilities; engine-source verification of spawnable lifecycle, visibility
semantics and keyframe units; preservation hashes; and this report.

**Not done, deliberately:** no map created (impossible), no runtime sequence created (name
forbidden), no spawnable or possessable written, no key authored, no controller created, no
component added, no project setting changed, no denied tool used, no commit made.

**Stop:** here, at the first stop condition, as instructed. The editor is currently closed and the
MCP endpoint is unreachable after the 20:05:54 unclean reboot; storage and project integrity were
re-verified from the filesystem (§1.5), and no Unreal work can resume until the editor is relaunched.
