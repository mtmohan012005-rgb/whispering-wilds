# STAGE3B_IMPLEMENTATION_REPORT.md

Stage 3B — seven original main-character Blueprint foundation.

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine 5.8.4, Blueprint-only)
- **Date:** 2026-12-10
- **Policy:** `STAGE3_ALLOWLIST.csv` (222 tools: 127 READ / 95 MODIFY / **0 destructive**),
  SHA-256 `8526DCF6D163C58C9C84BD007E042E580AF9125FB56F3D0E8EB1DD2A0F644EFC`
- **Scope executed:** character data layer, character Blueprints, introduction sequence.
- **Not executed:** MetaHuman assembly, audio integration, gameplay migration, level placement.

Status legend: `VERIFIED` = created, read back, and compared against the frozen baseline.
`COMPILED` = Blueprint compiles cleanly, graph inspection confirms wiring, **but the function
has never been executed**. `PENDING` = not started. `BLOCKED` = cannot proceed (reason given).

> **Nothing in this stage was run.** The Unreal project has **no automation tests** — the
> automation subsystem reports `total: 0` for an empty `nameFilter`/`tagFilter` — so no
> function below is claimed as behaviourally verified. Every Blueprint function is
> `COMPILED` only. Section 8 lists exactly what a runtime test would have to prove.

---

## 1. What was created

Twenty assets, all under `/Game/TheWhisperingWilds`. Nothing pre-existing was modified or
deleted.

| Folder | Asset | Class / type | Status |
| --- | --- | --- | --- |
| `Data` | `BP_CharacterDefinition` | Blueprint, parent `PrimaryDataAsset` | VERIFIED (20 fields) |
| `Data` | `BP_CharacterRegistry` | Blueprint, parent `PrimaryDataAsset` | VERIFIED (2 functions) |
| `Data` | `DA_Arun` … `DA_Kannan` (7) | Data Assets of `BP_CharacterDefinition_C` | VERIFIED |
| `Data` | `DA_MainCharacterRegistry` | Data Asset of `BP_CharacterRegistry_C` | VERIFIED (7 ordered refs) |
| `Blueprints` | `BP_MainCharacterBase` | Blueprint, parent `Character` | COMPILED (3 functions) |
| `Blueprints` | `BP_MainCharacterManager` | Blueprint, parent `Actor` | COMPILED (1 function) |
| `Characters` | `BP_Character_Arun` … `BP_Character_Kannan` (7) | Children of `BP_MainCharacterBase` | VERIFIED (own `Definition`) |
| `Sequences` | `LS_MainCharacterIntroduction` | Level Sequence | VERIFIED |

Folders `Placeholders` and `Tests` were created and are **empty** (see §6).

---

## 2. Data architecture

`BP_CharacterDefinition` derives from `PrimaryDataAsset` and carries 20 instance-editable
fields. `DataAssetTools.create` refuses any class that is not a `DataAsset` child, so the
type is enforced by the tool itself, not by convention.

| Field | Type | Purpose |
| --- | --- | --- |
| `CharacterId` | `Name` | stable lookup key |
| `DisplayNameEN` / `DisplayNameTA` | `Text` | bilingual display (Tamil stored as real UTF-16 text) |
| `OccupationId` | `Name` | `PlayerHero`, `Farmer`, `CraftWorker`, `Fisherman`, `Shopkeeper`, `ForestRanger`, `TeaWorker` |
| `RevealTimeSeconds` | `float` | frozen reveal time |
| `RevealFrame` | `int` | frozen reveal frame at 20 fps |
| `RevealOrder` | `int` | 1…7 |
| `AnimationId` / `FallbackAnimationId` | `Name` | frozen animation ids |
| `SoundId` / `SoundVolume` | `Name` / `float` | frozen audio identity (data only) |
| `SoundAssetPath` | `string` | reserved soft path — **see `KI-28`** |
| `PlaceholderMeshPath` | `string` | reserved soft path — **see `KI-28`** |
| `MetaHumanClassPath` | `string` | reserved soft path — **see `KI-28`** |
| `MeshComponentName` | `Name` | intended mesh socket name (`Mesh`) |
| `bIsPlayer` | `bool` | true for `arun` only |
| `RevealCameraOffset` | `Vector` | reserved camera framing offset |
| `bHasFrozenBaseline` | `bool` | true for all seven |
| `SourceReference` | `string` | provenance back to the Unity prefab |
| `bAudioPending` | `bool` | true for all seven |

### Verified baseline (read back from the saved assets, 0 mismatches)

| ID | EN | Occupation | Reveal s | Frame | Order | Anim | Fallback | Sound | Vol |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `arun` | Arun | PlayerHero | 0.40 | 8 | 1 | `Emote_Wave` | `Ground` | *(none)* | −1 |
| `murugan` | Murugan | Farmer | 1.45 | 29 | 2 | `Talk` | `Idle` | `sfx_flower_gather` | 0.38 |
| `velu` | Velu | CraftWorker | 2.50 | 50 | 3 | `Fish` | `Idle` | `sfx_fishing_cast` | 0.40 |
| `selvam` | Selvam | Fisherman | 3.55 | 71 | 4 | `Farm` | `Work` | `sfx_farm_tool` | 0.36 |
| `meenakshi` | Meenakshi | Shopkeeper | 4.60 | 92 | 5 | `Talk` | `Idle` | `stone_click` | 0.30 |
| `forest-guide` | Forest Guide | ForestRanger | 5.65 | 113 | 6 | `Walk` | `Idle` | `call_nilgiri_tahr` | 0.28 |
| `kannan` | Kannan | TeaWorker | 6.70 | 134 | 7 | `Talk` | `Idle` | `sfx_flower_gather` | 0.30 |

Seven distinct `CharacterId` values, no duplicates, no extra identities. The animation/sound
cross-swap noted in `KI-04` is preserved exactly as frozen — it was **not** "corrected".

`DA_MainCharacterRegistry.Characters` holds the seven data assets in reveal order
(`Arun → Murugan → Velu → Selvam → Meenakshi → ForestGuide → Kannan`), verified by reading
the array back.

---

## 3. Blueprint behaviour

### `BP_MainCharacterBase` (parent `Character`)

| Function | Implementation | Status |
| --- | --- | --- |
| `GetCharacterId : Name` | `Definition.CharacterId` | COMPILED |
| `SetCharacterVisible(bVisible)` | `SetActorHiddenInGame(NOT bVisible)` | COMPILED |
| `ApplyDefinition(NewDefinition) : bool` | sets `Definition`, returns `true` | COMPILED |

Identity and visibility are read from the Data Asset only. No function reads a mesh, an
animation or a sound, so replacing the visual layer cannot change identity or gameplay.

### `BP_CharacterRegistry` (parent `PrimaryDataAsset`)

| Function | Implementation | Status |
| --- | --- | --- |
| `GetCharacterById(CharacterId) : (Definition, bFound)` | `ForEachLoop` over `Characters`, `Equal(==)` on `Name`, `Branch`, local `ResultDefinition`/`bFoundResult` | COMPILED |
| `RegisterCharacter(NewDefinition) : bool` | scans `Characters` for an equal `CharacterId`; on a hit returns `false`; otherwise `Array Add` and returns `true` | COMPILED |

Duplicate rejection is by **`CharacterId`**, not by object reference, so two different data
assets claiming the same id cannot both register.

### `BP_MainCharacterManager` (parent `Actor`)

| Member | Implementation | Status |
| --- | --- | --- |
| `Registry` (`BP_CharacterRegistry` ref, instance-editable) | set in level | COMPILED |
| `GetCharacterDefinition(CharacterId) : (Definition, bFound)` | forwards to `Registry.GetCharacterById` | COMPILED |

### `BP_Character_<Name>` (seven children)

Each child Blueprint's class default object sets `Definition` to its own data asset
(`BP_Character_ForestGuide` → `DA_ForestGuide`, and so on; all seven read back correctly).
This is what lets a Sequencer spawnable carry the correct identity without any level edit —
see §4.

---

## 4. `LS_MainCharacterIntroduction`

| Property | Required | Verified |
| --- | --- | --- |
| Display rate | 20 fps | `20/1` |
| Tick resolution | 24 000/s | `24000/1` |
| Playback range | must include Kannan at frame 134 | `0 → 140` |
| Marked frames | 8, 29, 50, 71, 92, 113, 134 | exactly those seven |
| Bindings | 7 spawnables | 7, named `char.arun` … `char.kannan` |
| Audio track | none | `get_tracks_on_sequence` returns `[]` |
| `bAudioPending` | true for all seven | true for all seven |

Each spawnable was verified to resolve to the **matching** class, e.g. `char.forest-guide` →
`BP_Character_ForestGuide_C`, `char.kannan` → `BP_Character_Kannan_C`. The asset was then
closed and reopened and every property above re-read unchanged, so the sequence is
persistently valid rather than only correct in memory.

Marked frames cannot be labelled through MCP (`KI-31`), so they carry the editor's automatic
`A`–`G` labels; the character-to-frame mapping lives in the data assets and in this table.

---

## 5. Tool-policy compliance

- Every call used a tool present in `STAGE3_ALLOWLIST.csv`. No call was made outside the
  allow-list, and no restriction attached to an allow-listed tool was violated.
- Denied tools were **not** used: `write_graph_dsl`, all `SlateInspector`,
  `execute_tool_script`, `ConfigSettingsToolset.SetSectionProperties`,
  `PluginToolset.SetPluginEnabled`, `FabToolset.InstallFabListing`.
- Three tools the plan needed are **not** in the allow-list: `BlueprintTools.delete_node`,
  `BlueprintTools.list_nodes`, `SequencerTools.tag_binding` (`KI-26`, `KI-27`).
- **No destructive tool was run.** `AssetTools.delete`, `remove_binding`,
  `delete_marked_frame`, `remove_track`, `remove_variable`, `remove_function_graph` were all
  left untouched.
- Graph nodes were authored one at a time: node type ids were discovered with
  `find_node_types`, their signatures read with `get_node_type_pins`, each created node's
  actual pins read with `get_node_infos`, and only then wired. One trap was found during this
  process: the boolean-variable node ids are case-folded (`bFoundResult` →
  `GetFoundResult`/`SetFoundResult`), so ids are always discovered, never guessed.

---

## 6. Deviations from the Stage 3A plan

1. **Soft reference fields are `string`, not soft object/class pointers** (`KI-28`). No
   permitted tool can create a soft object reference, soft class reference, or even a hard
   class reference variable. `SoundAssetPath`, `PlaceholderMeshPath` and
   `MetaHumanClassPath` therefore hold path strings. They are empty today and are not
   resolved by any code, so nothing can silently load a wrong asset.
2. **Binding tags → binding names** (`KI-26`). `tag_binding` is not permitted, so bindings
   are identified by the stable names `char.<id>`.
3. **Seven extra child Blueprints.** The Stage 3A asset list named the base class and the
   data assets only. Spawnables created from a single base class would all share one
   `Definition`, i.e. seven identical characters. `add_spawnable_from_instance` requires
   actors placed in a level, which needs level editing (`KI-24`), so the seven
   `BP_Character_<Name>` children were added instead. This is additive and uses no new
   asset class.
4. **`OccupationId` added** to the definition schema. The brief requires occupations and the
   19-field Stage 3A schema had no field for them.
5. **`BP_IntroSequenceController` deferred.** Not part of the Stage 3B foundation; the
   title-card/phase machine remains `PLANNED` in `UNITY_TO_UNREAL_MAPPING.md` §4.
6. **Registry asset name reconciled** to the brief's `DA_MainCharacterRegistry` (`KI-25`
   resolved).

---

## 7. Git trail

| Commit | Content |
| --- | --- |
| `44d7e76` | baseline (verified unchanged before work started) |
| `f3d01dd` | seven-character data foundation (10 assets) |
| `bb7761a` | base, manager, seven character Blueprints |
| `15ad708` | `LS_MainCharacterIntroduction` |

Each commit was staged explicitly, scanned for credential patterns (clean), committed
locally, and followed by a clean-tree check. No remote exists; nothing was pushed.
`*.uasset` files are routed through Git LFS by the existing `.gitattributes`.

---

## 8. What is not verified

| Item | Why | What would verify it |
| --- | --- | --- |
| `GetCharacterById`, `RegisterCharacter` | compiled only, never executed | PIE: lookup each frozen id, then attempt a duplicate registration and expect `false` |
| `SetCharacterVisible`, `ApplyDefinition`, `GetCharacterId` | compiled only, never executed | PIE: toggle visibility, apply two different definitions and confirm identity changes |
| `BP_MainCharacterManager.GetCharacterDefinition` | compiled only, no instance in a level | place the manager, assign `Registry`, call the function |
| Tamil glyph rendering in-engine | no UI was built (`KI-10`) | render `DisplayNameTA` in a UMG widget |
| Character visuals | no mesh component can be added (`KI-23`) | needs a component-add capability |
| Audio | no audio toolset (`KI-18`) | needs audio import + Sound Cue support |
| Automation tests | **the project contains 0 tests** | author tests, then run them |

No function in this stage is marked as tested behaviour.

---

## 9. Blocked / pending for the next stage

**Blocked:** MetaHuman asset creation (`KI-16`), MetaHuman editor on this GPU (`KI-17`),
audio import and assignment (`KI-18`), component-add for placeholder meshes (`KI-23`),
level save for placement (`KI-24`), MetaHuman-sized storage (`KI-22`).

**Pending by design of Stage 3B:** MetaHuman assembly, audio integration, gameplay
migration, level placement of the manager and the seven characters, interaction function on
`BP_MainCharacterBase` (visibility exists; interaction does not).

Work stops here, as instructed.
