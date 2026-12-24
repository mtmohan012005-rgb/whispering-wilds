# STAGE3C_FEASIBILITY_REPORT.md

Stage 3C — feasibility of a working seven-character introduction controller.

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine 5.8.4, Blueprint-only)
- **Baseline commit:** `15ad708bb1e6e0b15fc40c2780202d0d21f1d171` (verified, tree clean)
- **Date:** 2026-12-10
- **Policy:** `STAGE3_ALLOWLIST.csv` — 222 tools (127 READ / 95 MODIFY / 0 destructive),
  SHA-256 `8526DCF6D163C58C9C84BD007E042E580AF9125FB56F3D0E8EB1DD2A0F644EFC`
- **Mode:** **READ-ONLY.** No Blueprint, asset, sequence, setting or Unity file was modified.

---

## 0. Verdict

| Question | Answer |
| --- | --- |
| Can the controller be **authored** with permitted tools? | **Yes, in principle** — every required node exists and is discoverable in an `Actor` Blueprint context. |
| Can it be authored **fully compliantly** today? | **No.** One mechanic is unproven (object-reference pin default) and two policy restrictions bite (§3.5). |
| Can it be **run** today? | **No.** There is no map asset, no level-save tool, and the open level is transient (`KI-36`). |
| Can it be **verified** today? | **No.** Zero automation tests, no PIE start/stop tool (`KI-39`). |
| Should Stage 3D start building it now? | **Not until the four gates in §8 are cleared.** With no node deletion (`KI-27`) an un-runnable controller becomes permanent dead weight. |

**Headline:** the engine and the tool surface support the design; the *policy* and the
*missing map* do not. This is a governance gap, not an engine limitation.

---

## 1. Method and read-only proof

### 1.1 What was inspected

| Target | Tool | Result |
| --- | --- | --- |
| `BP_MainCharacterBase` | `list_functions`, `list_variables`, graph node probes | 3 implemented functions |
| `BP_MainCharacterManager` | `list_functions`, `list_variables`, `get_properties`, `list_events`, `list_event_dispatchers` | 1 function, 1 variable, `Registry = None` |
| `BP_CharacterRegistry` | `list_functions` | 2 functions |
| `BP_CharacterDefinition` | `list_variables` | 20 fields |
| `DA_MainCharacterRegistry` + 7 definitions | `get_properties` (16 fields each) | full matrix, §2.5 |
| `LS_MainCharacterIntroduction` | `get_playback_range`, `get_display_rate`, `get_tick_resolution`, `get_marked_frames`, `get_bindings`, `get_binding_name`, `get_tracks_on_binding`, `get_sections`, `list_properties`, `get_properties` | §2.4 |
| Node availability | `find_node_types` (≈60 filters) | §3.2 |
| Class existence | `search_subclasses` on `/Script/CoreUObject.Object` and `/Script/MovieScene.MovieSceneTrack` | §3.2 |

### 1.2 Proof that nothing was modified

- `AssetTools.is_dirty` was `false` for `BP_MainCharacterBase`, `BP_MainCharacterManager`,
  `BP_CharacterRegistry`, `BP_CharacterDefinition`, `LS_MainCharacterIntroduction`,
  `DA_MainCharacterRegistry` **before and after** every probe batch.
- `git status --porcelain` in `D:\TheWhisperingWilds` is empty; HEAD is still `15ad708`.
- No `open_sequence`, no `compile_blueprint`, no `create_node`, no `add_key_*`, no
  `save_assets`. No `MODIFY`-class tool was called at all.

### 1.3 Tools deliberately **not** used

| Tool | Why not |
| --- | --- |
| `BlueprintTools.get_node_type_pins` | It **creates a real node** in the target graph and then removes it (`blueprint.py:797–802`). Removal still dirties the Blueprint and is exactly the class of side effect a read-only audit must avoid. Pin-level signatures were therefore **not** read; only node type ids (§3.2) and engine C++ signatures. |
| `BlueprintTools.create_node`, `connect_pins`, `set_pin_value` | Write tools. |
| `SequencerTools.open_sequence` | Opens an editor that can capture the selection and mark the sequence dirty. All needed reads worked **without** opening it. |
| `SequencerKeyframingTools.*` | Would author reveal keys — forbidden this stage. |
| `AssetTools.load_asset` | Classified `MODIFY` in the allow-list; not needed, every asset was already loaded. |

### 1.4 A caveat about `find_node_types`

The node cache is built by spawning and removing **engine macro** nodes inside
`/Engine/EngineMacros`, not inside the audited Blueprint (`blueprint.py:50–69`). This is why
`find_node_types` is safe here while `get_node_type_pins` is not — the latter uses the
*target* graph. The `is_dirty = false` readings confirm the analysis.

---

## 2. Inspection of the existing foundation

### 2.1 Assets (all present, all clean)

`BP_CharacterDefinition`, `BP_CharacterRegistry`, `DA_Arun` … `DA_Kannan`,
`DA_MainCharacterRegistry`, `BP_MainCharacterBase`, `BP_MainCharacterManager`,
`BP_Character_Arun` … `BP_Character_Kannan`, `LS_MainCharacterIntroduction`.
`BP_IntroSequenceController` **does not exist** (checked with `AssetTools.exists`).

### 2.2 Data layer

`BP_CharacterDefinition` still has **20** fields. Values are unchanged from Stage 3B.

### 2.3 Behaviour

| Class | Implemented functions | Variables |
| --- | --- | --- |
| `BP_MainCharacterBase` (`Character`) | `GetCharacterId`, `SetCharacterVisible`, `ApplyDefinition` | `Definition` |
| `BP_CharacterRegistry` (`PrimaryDataAsset`) | `GetCharacterById`, `RegisterCharacter` | `Characters` |
| `BP_MainCharacterManager` (`Actor`) | `GetCharacterDefinition` | `Registry` — **default is `None`** |

`BP_MainCharacterManager` already has `ReceiveBeginPlay` and `ReceiveTick` event graphs
(`list_events` → `implemented: true`), and **no** event dispatchers
(`list_event_dispatchers` → `[]`). An `Actor` Blueprint therefore gets `BeginPlay`/`Tick`
for free; no `add_event` is needed for those, which sidesteps the event-name restriction
for the two entry points that matter most.

### 2.4 Sequence facts (read without opening it)

| Property | Value |
| --- | --- |
| Display rate | `20/1` |
| Tick resolution | `24000/1` |
| Playback range | `0 → 140` |
| Marked frames | `8, 29, 50, 71, 92, 113, 134` |
| Master tracks | `0` |
| Bindings | 7 — `char.arun`, `char.murugan`, `char.velu`, `char.selvam`, `char.meenakshi`, `char.forest-guide`, `char.kannan` |
| Tracks per binding | **2** — `MovieSceneSpawnTrack` ("Spawned") + `MovieScene3DTransformTrack` ("Transform") |
| Section ranges | **unbounded** — `get_section_range` raises "Section does not have a start frame" |
| Section completion mode (all 7) | `ProjectDefault` |

### 2.5 Consistency matrix — registry ↔ sequence

Read back from the saved assets; `CharacterId` uniqueness and ordering checked by index.

| # | ID | Frame | Frame from time | Marker at index | Binding `char.<id>` | Child class |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | `arun` | 8 | 8 | 8 | present | `BP_Character_Arun_C` |
| 2 | `murugan` | 29 | 29 | 29 | present | `BP_Character_Murugan_C` |
| 3 | `velu` | 50 | 50 | 50 | present | `BP_Character_Velu_C` |
| 4 | `selvam` | 71 | 71 | 71 | present | `BP_Character_Selvam_C` |
| 5 | `meenakshi` | 92 | 92 | 92 | present | `BP_Character_Meenakshi_C` |
| 6 | `forest-guide` | 113 | 113 | 113 | present | `BP_Character_ForestGuide_C` |
| 7 | `kannan` | 134 | 134 | 134 | present | `BP_Character_Kannan_C` |

Result: `uniqueIds = 7`, `allFramesConsistent = true`, `allBindingsPresent = true`,
`allSoftEmpty = true`, 0 mismatches. Reveal order is `1…7`. `arun` is the only
`bIsPlayer = true`; `bAudioPending = true` for all seven; all three reserved soft-path
strings are `""`.

### 2.6 The finding that shapes the whole design

**The sequence contains no reveal timing.** The markers are inert annotations; the seven
spawn sections are unbounded, so at playback all seven spawnables are spawned at frame 0
and stay visible for the entire range. Nothing in the asset hides or reveals them.

Consequence: "reveal" cannot be observed from the sequence as built. It must be produced by
the controller (hide all → reveal at the frozen times) or by property tracks added to the
sequence (a write, deferred to Stage 3D). Recorded as `KI-40`.

---

## 3. Controller feasibility

### 3.1 Required object references

| Reference | Class | Storage route | Policy status |
| --- | --- | --- | --- |
| `DA_MainCharacterRegistry` | `BP_CharacterRegistry` (approved BP class) | member object variable + CDO default via `set_properties` | **ALLOWED** — same pattern already used for `Definition` on the seven character BPs |
| `LS_MainCharacterIntroduction` | `LevelSequence` (engine class) | object **pin default** on the `CreateLevelSequencePlayer` node | **variable route NOT allowed** (`KI-35`); pin route allowed by signature, mechanism unproven |
| `LevelSequenceActor` / `LevelSequencePlayer` | engine classes | **none** — re-resolved each Tick | ALLOWED, but only via the stateless pattern below |
| The seven `BP_MainCharacterBase` actors | BP class | **none** — discovered via `GetAllActorsOfClass` + cast | ALLOWED |

`add_object_variable`'s allow-list restriction is explicit: *"object_class restricted to
BP_CharacterDefinition / approved BP classes"*. `LevelSequence`, `LevelSequencePlayer` and
`LevelSequenceActor` are engine classes, not approved BP classes. Holding any of them in a
variable would violate the restriction, so the controller must be **stateless with respect
to engine objects**.

**Stateless pattern (verified viable):** create the player in `BeginPlay`, discard the
returned actor into the world, then every Tick do

`Actor|GetAllActorsOfClass` (class pin defaults to `Actor`, so no class literal is needed)
→ `Utilities|Casting|CastToLevelSequenceActor`
→ `Class|LevelSequenceActor|GetSequencePlayer` → use the player.

Per-character reveal memory uses `bool` members only, which `add_variable` permits.

### 3.2 Required nodes — all confirmed present

Every id below was returned by `find_node_types` against a real `Actor` Blueprint graph
(`BP_MainCharacterManager:GetCharacterDefinition`) in this session.

| Purpose | Exact type id |
| --- | --- |
| Create the player | `Sequencer|Player|CreateLevelSequencePlayer` |
| Playback settings value | `Utilities|Struct|MakeMovieSceneSequencePlaybackSettings` |
| Play | `Sequencer|Player|Play` |
| Pause | `Sequencer|Player|Pause` |
| Stop | `Sequencer|Player|Stop` (also `…|StopatCurrentTime`) |
| Rewind | `Sequencer|Player|SetPlaybackPosition` |
| State | `Sequencer|Player|IsPlaying`, `Sequencer|Player|IsPaused` |
| Current time | `Sequencer|Player|GetCurrentTime` → `Utilities|TimeManagement|QualifiedFrameTimeToSeconds` |
| Duration | `Sequencer|Player|GetDuration` |
| Completion callback | `Sequencer|Player|BindEventtoOnFinished` |
| Branch | `Utilities|FlowControl|Branch` |
| Iterate | `Utilities|Array|ForEachLoop` |
| Compare time | `Utilities|Operators|GreaterEqual(>=)` |
| Actor discovery | `Actor|GetAllActorsOfClass` |
| Cast to character | `Utilities|Casting|CastToBP_MainCharacterBase` |
| Cast to sequence actor | `Utilities|Casting|CastToLevelSequenceActor` |
| Get player | `Class|LevelSequenceActor|GetSequencePlayer` |
| Validity | `Utilities|IsValid` |
| Failure reporting | `Development|PrintString` |
| Read identity | `Class|BPMainCharacterBase|GetCharacterId` |
| Reveal | `Class|BPMainCharacterBase|SetCharacterVisible` |
| Registry lookup | `Class|BPCharacterRegistry|GetCharacterbyId` (lower-case `by` — engine quirk) |
| Manager forward | `CallFunction|GetCharacterDefinition` |
| Name literal | `Utilities|Name|MakeLiteralName` |
| Indexed read | `Utilities|Array|Get(aref)` |

Engine-side signatures were cross-checked in `MovieSceneSequencePlayer.h`
(`Play`, `Pause`, `Stop`, `SetPlaybackPosition`, `GetCurrentTime`, `GetDuration`,
`BlueprintAssignable OnFinished` at line 426) and `LevelSequencePlayer.h`
(`CreateLevelSequencePlayer(WorldContext, LevelSequence, Settings, OutActor&)`).

### 3.3 Capability verdicts

| Requirement | Verdict | Notes |
| --- | --- | --- |
| Create `BP_IntroSequenceController` | **Feasible** | `BlueprintTools.create` with `Actor`; name must be approved |
| Sequence reference assignment | **UNPROVEN — decisive** | Only an object **pin default** is policy-compliant; `set_pin_value` with an object reference has never been exercised in this project |
| Level Sequence Player creation | **Feasible** | Node exists; `PlaybackSettings` from `Make…` node, no variable needed |
| Play / Pause / Stop | **Feasible** | Direct nodes |
| Restart | **Feasible** | No `Restart` node exists; compose `Stop` → `SetPlaybackPosition(0)` → reset flags → `Play` |
| Character reveal handling | **Feasible** | Poll `GetCurrentTime` → seconds, compare to `RevealTimeSeconds`, call `SetCharacterVisible(true)` |
| Character manager lookup | **Feasible** | `CallFunction|GetCharacterDefinition`; manager `Registry` must first be assigned (currently `None`) |
| Duplicate spawn prevention | **Feasible, with a condition** | See §4.4 — depends on `RestoreState`, which is verified |
| Failure reporting for missing characters | **Feasible** | `PrintString` + a `bool`/`int`; a dispatcher is policy-blocked (`KI-38`) |
| Completion event | **Feasible via polling** | `seconds ≥ duration` → set `bComplete`; `OnFinished` binding also exists but needs a custom event name (`KI-38`) |
| Phase state machine (`E_WWIntroPhase`) | **BLOCKED** | No UserDefinedEnum authoring tool (`KI-37`) — must use `int`/`byte` |

### 3.4 Proposed graph shape (design only — nothing built)

```
BeginPlay
  ├─ CreateLevelSequencePlayer(LS_MainCharacterIntroduction, MakePlaybackSettings, —)
  ├─ GetAllActorsOfClass(Actor) → ForEach → Cast BP_MainCharacterBase → SetCharacterVisible(false)
  ├─ Play
  └─ bIntroStarted = true

Tick
  ├─ Branch(bIntroStarted AND NOT bIntroComplete)
  ├─ GetAllActorsOfClass(Actor) → ForEach → Cast LevelSequenceActor → GetSequencePlayer
  ├─ GetCurrentTime → QualifiedFrameTimeToSeconds → T
  ├─ GetAllActorsOfClass(Actor) → ForEach → Cast BP_MainCharacterBase → GetCharacterId
  │     └─ for each of the 7 frozen ids:
  │           Branch(NOT bRevealed && T >= RevealTimeSeconds) → SetCharacterVisible(true), bRevealed = true
  └─ Branch(T >= Duration) → bIntroComplete = true

StartIntro / PauseIntro / ResumeIntro / StopIntro / RestartIntro
  RestartIntro: guard(bRestarting) → Stop → SetPlaybackPosition(0) → clear 7 bools → Play
```

No object variables are required. The `Registry` reference is the only object member, and
it is an approved BP class.

### 3.5 Policy conflicts and unproven mechanics

1. **`LevelSequence` in a variable — forbidden** (`KI-35`). The sequence must be a pin
   default, or the policy must be amended.
2. **Object-reference pin defaults — unproven.** `set_pin_value`'s documented contract is
   *"Set literal pin values (times, ids, names)"*. Whether it accepts an object reference
   has never been tested here. This single call decides whether the controller is
   implementable at all. It is also **reversible**: if it fails, the pin stays null and the
   node can be re-set later; no deletion is needed.
3. **Event/dispatcher names — restricted** (`KI-38`). The approved names are
   `OnRevealRequested` and `OnMetaHumanAssigned`. A completion/failure callback has no
   approved name, so completion must be a polled `bool`.
4. **`get_node_type_pins` is unavailable as a read probe** (`KI-34`) — pin signatures must be
   confirmed after creation via `get_node_infos`, which is a write step.

---

## 4. Event and sequence inspection

### 4.1 Seven reveal events

Supported, but **not by the sequence** in its current state: the marked frames carry no
labels (`KI-31`) and no tracks key anything. Two implementation options:

| Option | Mechanism | Cost |
| --- | --- | --- |
| **A — controller-driven (recommended)** | Controller hides all seven at BeginPlay and reveals each when `T ≥ RevealTimeSeconds` | No sequence change; markers stay untouched; timing comes from data assets |
| B — sequence-driven | Add a `MovieSceneVisibilityTrack`/bool property track per binding and `add_key_bool` at frames 8/29/… | Requires modifying the sequence (forbidden this stage), and property-track binding to `bHidden` is itself unverified |

Option A keeps the sequence byte-identical, which matters because the brief freezes it.

### 4.2 Stable character identification

Binding **names** are `char.<id>` and all seven were verified present. Tags are unavailable
(`KI-26`). The controller does **not** need binding lookups: it identifies actors with
`GetCharacterId`, which is bound to the data asset, so identity survives any rename of the
binding, the actor or the mesh.

### 4.3 Playback origin and completion

- Range starts at `0`; `CreateLevelSequencePlayer` + `Play` starts at `0`. `GetCurrentTime`
  returns a qualified frame time; `QualifiedFrameTimeToSeconds` converts it to the float the
  frozen baseline is expressed in.
- Completion: `OnFinished` is `BlueprintAssignable`, but binding it needs a custom event
  (`KI-38`). Polling `T ≥ GetDuration()` is fully permitted and needs no event name.

### 4.4 Restart without duplicates — **verified by evidence, not assumption**

`Stop` destroys the spawnables only if the spawn sections restore state.

- All seven spawn sections report `completionMode = ProjectDefault`.
- `ProjectDefault` resolves to the sequence's `DefaultCompletionMode`.
- `BaseEngine.ini:3693–3694` sets
  `[/Script/LevelSequence.LevelSequence] DefaultCompletionMode=RestoreState`; the project
  does not override it (`DefaultEngine.ini` has no `MovieScene` override).

Therefore `Stop()` restores state and **destroys** the seven spawnables; a subsequent `Play`
re-spawns exactly one set. Duplicate prevention is: `Stop` → rewind → clear the seven
`bool` flags → `Play`, plus a re-entrancy guard so two restarts cannot overlap.

This is still a **static** conclusion from configuration; it is not a runtime observation
(§5). It should be re-verified by watching the actor count across a real restart.

---

## 5. Runtime verification feasibility

### 5.1 What can be proven statically

| Claim | Method | Achievable now |
| --- | --- | --- |
| The controller compiles | `compile_blueprint` (warnings as errors) | Yes |
| Required nodes are wired | `find_nodes`, `get_node_infos`, `get_connected_subgraph` | Yes |
| Pin types are as expected | `get_node_infos` after creation | Yes (a write, but no deletion needed) |
| Data values match the baseline | `get_properties` read-back | Yes — already done |
| The sequence is unchanged | `get_marked_frames`, `get_bindings`, ranges | Yes |

### 5.2 What cannot be proven now

| Claim | Blocker |
| --- | --- |
| The intro starts | No way to start PIE (`KI-39`); no map (`KI-36`) |
| All seven identities resolve at runtime | Same |
| Each reveal happens at its frame | Same |
| No duplicate characters after restart | Same |
| The sequence completes | Same |

**Separation of evidence:** static graph verification proves *shape*, never *behaviour*.
Every statement in a future Stage 3D report must be labelled `COMPILED` or `VERIFIED AT
RUNTIME`, and nothing may be upgraded without an actual run.

### 5.3 Test strategy for when the gates clear

| # | Test | Method | Prerequisite |
| --- | --- | --- | --- |
| T1 | Seven identities resolve | After `Play`, count `BP_MainCharacterBase` actors, collect `GetCharacterId` | Runnable map |
| T2 | Reveal frames | Log `T` and the id at each first reveal; expect 0.40/1.45/2.50/3.55/4.60/5.65/6.70 s (frames 8/29/50/71/92/113/134) | Runnable map |
| T3 | No duplicates | Count actors per id after a full `RestartIntro` | Runnable map |
| T4 | Completion | `bIntroComplete` becomes true once, before/at the end of the range | Runnable map |
| T5 | Missing-character failure | Temporarily hide one definition; expect a failure report naming its id | Runnable map + failure path |
| T6 | No audio | The sequence still reports 0 audio tracks and 0 master tracks | Static, already true |

Automation could not be used: `AutomationTestToolset.ListTests` with empty
`nameFilter`/`tagFilter` returns `total: 0`. Authoring a test additionally requires a map
(`KI-36`), so automation is downstream of the same blocker.

---

## 6. Unresolved integration restrictions

### 6.1 Persistent level (the hard blocker)

- `find_assets`/filesystem: **there is no `.umap` anywhere in `Content/`**.
- `SceneTools.get_current_level` → **`/Temp/Untitled_1`** — a transient, untitled world.
- No allow-listed tool creates, opens or saves a level (`new_level`, `open_level`,
  `save_actor`, `EditorLevelSubsystem` are all absent).
- `AssetTools.save_assets` is restricted to `/Game/TheWhisperingWilds/`; a `/Temp/` world is
  not addressable.
- `SceneTools.add_to_scene_from_class` is permitted but only for
  `BP_MainCharacterBase` subclasses or `CineCameraActor`, and anything it adds to a transient
  world dies with the editor session.

**Therefore the controller can be authored but never executed**, and `CaptureViewport`
evidence of a reveal is impossible.

### 6.2 Can a sequence play without placing anything in a level?

**No.** A Level Sequence asset is inert data. Playback requires a `ULevelSequencePlayer`,
which requires a world and an instigator. The four possible entry points:

| Entry point | Blocked by |
| --- | --- |
| A `LevelSequenceActor` placed in the level with AutoPlay | No map / no level save (`KI-36`) |
| An `Actor` BP (the controller) calling `CreateLevelSequencePlayer` | Same — the actor must be placed and the map saved |
| GameMode / GameInstance hook | Requires a project-settings write (`ConfigSettingsToolset.SetSectionProperties` is denied, and settings changes are out of scope) |
| Level Blueprint | Requires editing and saving the map |

All four converge on the same missing capability: **one persistent map**. That is the
single most valuable next authorization.

### 6.3 Soft references

`SoundAssetPath`, `PlaceholderMeshPath`, `MetaHumanClassPath` remain empty strings
(`KI-28`). Nothing in the controller needs them; reveals are identity-driven, not
asset-driven. No action taken.

### 6.4 Visual mesh

No component can be added to a Blueprint (`KI-23`), so a "visible" character is still an
invisible actor. Reveal logic can be built and compiled, but **no visual reveal can be
observed** even with a map. This makes T2 untestable by eye until placeholder meshes exist.

### 6.5 Audio

No audio toolset (`KI-18`). `bAudioPending = true` for all seven; the sequence has no audio
track. The controller must not invent cues. Nothing in this design touches audio.

### 6.6 Actor placement

Runtime placement via `SpawnActorfromClass` exists as a node, but the controller has no
policy-compliant way to hold a `TSubclassOf`, and `add_object_variable` cannot store a class
reference. The sequence's spawnables are therefore the *only* permitted spawn mechanism —
which is also what keeps "single authority" true: the controller must never spawn.

### 6.7 Enum

`E_WWIntroPhase` cannot be authored: no `UserDefinedEnum`/enum toolset is allow-listed
(`KI-37`). The Unity phase machine
(`PlayingIntro → TitleScreenReady → TransitioningToMenu → Completed`) must be an `int` with
documented constants, or wait for tooling.

---

## 7. Exact unsupported operations

| # | Operation | Why unsupported |
| --- | --- | --- |
| 1 | Create/open/save a `.umap` | No such tool in the allow-list; none exists among the 836 |
| 2 | Place the controller in a level | Requires 1, plus `add_to_scene_from_class` cannot target an `Actor` BP |
| 3 | Start or stop PIE | Only `IsPIERunning` (READ) is permitted |
| 4 | Run automation tests | 0 tests exist; authoring them needs a map |
| 5 | Hold `LevelSequence` / `LevelSequencePlayer` / `LevelSequenceActor` in a variable | `add_object_variable` restriction (`KI-35`) |
| 6 | Give the sequence a variable-free reference except via a pin default | Pin-default object references unproven |
| 7 | Author `E_WWIntroPhase` | No enum tooling |
| 8 | Add a completion/failure dispatcher or custom event with a new name | Approved name list (`KI-38`) |
| 9 | Add a component / placeholder mesh | `KI-23` |
| 10 | Import or assign audio | `KI-18` |
| 11 | Read a node type's pins without dirtying a Blueprint | `get_node_type_pins` creates a node (`KI-34`) |
| 12 | Delete a wrong node or asset | `KI-27` — no rollback |
| 13 | Tag a binding | `KI-26` |
| 14 | Label a marked frame | `KI-31` |
| 15 | Call `Sequencer|Director|GetBoundActor` from an Actor BP | It is a `ULevelSequenceDirector` function; the node is palette-visible but has no director instance in an Actor graph (`KI-33`) |

---

## 8. Recommended implementation order

### Gate 0 — owner decisions (required before any write)

1. **Map provisioning.** Either allow one manual `Ctrl+S` of a real map under
   `/Game/TheWhisperingWilds/`, or add a level create/save tool. Without this, nothing is
   runnable.
2. **Policy amendment for the sequence reference.** Explicitly allow `LevelSequence` as an
   `object_class` for `add_object_variable`, **or** approve object-reference pin defaults as
   a compliant mechanism.
3. **Event/dispatcher names** for completion and failure, or confirm that polled `bool`s are
   acceptable.
4. **Placeholder mesh path** (`KI-23`), otherwise reveals are invisible and unverifiable by
   eye.

### Gate 1 — the single decisive experiment (cheap, reversible)

Create the `BP_IntroSequenceController` (`Actor`) skeleton, add **one**
`Sequencer|Player|CreateLevelSequencePlayer` node, and attempt `set_pin_value` on its
`Level Sequence` pin with `/Game/TheWhisperingWilds/Sequences/LS_MainCharacterIntroduction`.
Read it back with `get_pin_value`.

- **Pass** → the stateless design is implementable; continue to Gate 2.
- **Fail** → stop. Report that the controller requires a policy amendment (`KI-35`).
  Do **not** work around it with a forbidden variable.

This experiment touches only the new, empty controller asset; a failure leaves a null pin,
not an unfixable graph.

### Gate 2 — controller graph, node by node

1. Members: `Registry` (`BP_CharacterRegistry`, default `DA_MainCharacterRegistry`),
   `bIntroStarted`, `bIntroComplete`, `bRestarting`, seven `bRevealed` bools.
2. `BeginPlay`: create player → hide all seven → `Play`.
3. `Tick`: resolve actor → player → seconds → per-id reveal compare → completion.
4. `StartIntro`, `PauseIntro`, `ResumeIntro`, `StopIntro`, `RestartIntro` (with the guard).
5. Failure reporting: `PrintString` naming the missing id, plus an `int` counter.
6. Compile with `warnings_as_errors`; inspect with `get_node_infos`/`get_connected_subgraph`.
7. `save_assets` on the controller only.

### Gate 3 — runtime proof (only after Gate 0.1)

Place the controller in the map, set `Registry`, run PIE manually, execute T1–T5 from §5.3,
capture `CaptureViewport` evidence. Until this happens the controller is `COMPILED`, never
`VERIFIED`.

### Gate 4 — deferred by design

Enum/phase machine, dispatchers, audio, MetaHuman, placeholder meshes, property-track
reveals (Option B).

---

## 9. New findings recorded

| ID | Severity | Summary |
| --- | --- | --- |
| `KI-33` | MEDIUM | `Sequencer|Director|GetBoundActor(s)` are director functions — palette-visible in an Actor graph but unusable without a director instance |
| `KI-34` | MEDIUM | `get_node_type_pins` creates a node in the target graph, so it cannot be used as a read-only probe |
| `KI-35` | HIGH | `add_object_variable` excludes engine classes, so the controller cannot hold the sequence, player or sequence actor |
| `KI-36` | BLOCKER | No map asset, no level create/open/save tool, and the open level is `/Temp/Untitled_1` |
| `KI-37` | MEDIUM | No UserDefinedEnum tooling — `E_WWIntroPhase` cannot be authored |
| `KI-38` | MEDIUM | Event/dispatcher names are restricted to `OnRevealRequested`/`OnMetaHumanAssigned` |
| `KI-39` | HIGH | No PIE start/stop tool and 0 automation tests — runtime verification is impossible via MCP |
| `KI-40` | HIGH | The sequence stores no reveal timing: markers are inert and all seven spawn sections are unbounded, so every character is visible from frame 0 |

---

## 10. Audit boundary

**Done:** read-only inspection of every listed asset, a 60-filter node-availability survey,
engine-header confirmation of the sequence-player API, registry↔sequence consistency, and
this report.

**Not done, by instruction:** no Blueprint created or modified, no sequence modified, no
asset imported, no component added, no setting changed, no audio change, no Unity change,
no commit.

**Stop point:** here. Stage 3D should not begin until Gate 0 is answered.
