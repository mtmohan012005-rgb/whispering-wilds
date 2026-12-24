# UNITY_TO_UNREAL_MAPPING.md

Translation map from Unity systems to their Unreal 5.8 equivalents. Every row states the
Unity source, the Unreal target, the strategy, and the current status.

Status legend:
`PLANNED` = not started · `IN PROGRESS` · `DONE` = implemented **and** verified ·
`BLOCKED` = cannot proceed (reason given) · `GAP` = source feature does not exist to migrate

> **Nothing in this project is `DONE`.** `DONE` requires implementation **and** verification by
> execution, and the project has no automation tests at all. Stage 3B built the character data
> layer, the character Blueprints and the introduction sequence, all of which are compiled and
> read back (`IN PROGRESS`). Nothing is `DONE` because no function has been run, no character
> has a visual, and no audio exists. See `STAGE3B_IMPLEMENTATION_REPORT.md` §8.

---

## 1. Engine-level concepts

| Unity | Unreal 5.8 | Notes |
| --- | --- | --- |
| `GameObject` + `Transform` | `AActor` + `USceneComponent` | hierarchy via component attachment |
| `MonoBehaviour` | `UActorComponent` / `UObject` | logic components preferred over actor inheritance |
| Prefab | Blueprint class (`BP_*`) | plus Data Assets for pure data |
| ScriptableObject | `UPrimaryDataAsset` / `UDataAsset` | `DA_*` naming |
| `[SerializeField]` | `UPROPERTY(EditAnywhere)` | |
| Unity `Update()` | `Tick(float)` / `PrimaryActorTick` | disable tick where unused |
| `LateUpdate()` | `Tick` with `AddTickPrerequisiteActor` | emote bone override needs post-anim tick |
| Coroutine | `FTimerHandle` / latent `UBlueprintAsyncActionBase` | |
| `AudioSource.PlayOneShot` | `UGameplayStatics::PlaySound2D` / `UAudioComponent` | |
| `Animator` + `.controller` | `UAnimInstance` + Animation Blueprint | state machines are not portable |
| Animation clip (`.anim`) | Anim Sequence / Montage | must be re-targeted to UE skeleton |
| `Physics.Raycast` | `LineTraceSingleByChannel` | |
| `NavMeshAgent` | `AAIController` + `UNavigationSystemV1` + Behavior Tree | |
| `Canvas`/`UGUI` | UMG (`WBP_*`) + Slate | full re-authoring |
| `Input System` actions | Enhanced Input (`IA_*`, `IMC_*`) | guard pattern from Unity carries over as `IsValid` checks |
| `PlayerPrefs` | `USaveGame` | |
| Tamil TMP font atlas | UMG Font asset + localisation | glyph coverage must be verified separately |
| `LocalizationManager` | `FText` + String Tables + Culture (`ta`) | keep key names identical |

---

## 2. Gameplay systems

> **Naming note (`KI-11`).** Class names below use Unreal conventions (`UWW*`, `AWW*`) for
> clarity, but implementation is **Blueprint-only** until a C++ toolchain is installed.
> The same names are used for Blueprint classes, Blueprint function libraries and Data
> Assets, so a later C++ port substitutes implementation without renaming references.

| Unity source | Unreal target | Strategy | Status |
| --- | --- | --- | --- |
| `Player/` (13 scripts: movement, input, camera, interact) | `WWPlayerCharacter` (C++) + `BP_WWPlayer` + Enhanced Input | REBUILD | PLANNED |
| `PlayerMovement.cs` | `UCharacterMovementComponent` | REPLACE | PLANNED |
| `PlayerCamera` / `Camera/` | `USpringArmComponent` + `UCameraComponent`, or `CineCamera` for the intro | REPLACE | PLANNED |
| `UI/CinematicIntroController.cs` (1352 lines, `IntroPhase` state machine) | `BP_IntroSequenceController` (Blueprint, `Actor`, Blueprint-only) + Level Sequence | REBUILD, state machine preserved | BLOCKED — design feasible, cannot run: no map (`KI-36`), no PIE control (`KI-39`). See `STAGE3C_FEASIBILITY_REPORT.md` |
| `NPC/MainCharacterRegistry.cs` (static, **5** mains + 12 residents) | `BP_CharacterRegistry` (PrimaryDataAsset) — **7 mains** + 12 residents | REBUILD — raw lookup by stable `CharacterId` and duplicate-rejecting registration are built; the 12 residents are not | IN PROGRESS |
| `Data/MainCharacterData.cs` | `BP_CharacterDefinition : PrimaryDataAsset` + 7 `DA_*` | REBUILD — 20 fields, frozen values verified | IN PROGRESS |
| `Characters/CharacterPrefabCatalog.cs` | `BP_MainCharacterManager` (`Registry` + `GetCharacterDefinition`) | REBUILD — per-character resolution goes through the data asset instead of a prefab catalog | IN PROGRESS |
| `Characters/CharacterProceduralEmoteAnimator.cs` (bone posing) | Anim Montage + `AnimNode` modification, or MetaHuman facial rig | REBUILD (no asset to convert) | PLANNED |
| `NPC/` schedules, social catalog, dialogue | `UWWNPCScheduleComponent` + DataTable + `UWWNPCDialogueComponent` | REBUILD | PLANNED |
| `Wildlife/` (15 scripts) | `AWWWildlifePawn` + Behavior Tree + `AIPerception` | REBUILD | PLANNED |
| `Vegetation/` (8 scripts, growth/species) | Data-driven: `UWWPlantSpecies` DataAsset + ISM foliage | REBUILD | PLANNED |
| `Inventory/` (4 scripts) | `UWWInventoryComponent` + DataTable | REBUILD | PLANNED |
| `Economy/`, `Gameplay/MarketEconomyManager.cs` | `UWWMarketSubsystem` | REBUILD | PLANNED |
| `Quests/`, `Campaign/`, `Investigation/` | Quest subsystem + DataTable + BT decorators | REBUILD | PLANNED |
| `World/` climate + `RegionalClimateProfile` | Weather actor + `UMaterialParameterCollection` + curve assets | REBUILD | PLANNED |
| `Geography/`, `Traversal/` | Landscape + Nav Link Proxies + traversal components | REBUILD | PLANNED |
| `Physics/`, `PhysicsProfiles/` | Physical materials + Chaos | REPLACE | PLANNED |
| `Audio/` (6 scripts) | MetaSounds + Sound Classes / Submixes | REBUILD | PLANNED |
| `Persistence/` (2 scripts) | `USaveGame` + `UGameplayStatics::SaveGameToSlot` | REPLACE | PLANNED |
| `Online/` (11 scripts) | HTTP/WebSocket client subsystem — **credential-free contract only** | REBUILD, security-gated | BLOCKED (needs approval) |
| `Localization/` (3 scripts) | String Tables + `FText`, culture `ta` | REBUILD | PLANNED |
| `Quality/`, `Profiling/`, `Monitoring/`, `Diagnostics/` | Scalability groups + `stat` commands + automation tests | REBUILD | PLANNED |
| `Editor/` (44 scripts, scene builders) | Python editor scripts / commandlets | REBUILD | PLANNED |
| `QA/`, `Tests/` | Unreal Automation Spec (`IMPLEMENT_SIMPLE_AUTOMATION_TEST`) | REBUILD | PLANNED |

---

## 3. Animation name mapping

Unity animation state names **are** valid Unity state names (confirmed in
`NPCCharacter.controller`), but Unreal needs its own assets. Explicit mapping:

| Baseline label | Unity source | Reality check | Unreal asset to create | Notes |
| --- | --- | --- | --- | --- |
| `Emote_Wave` | `PlayerEmoteController.EmoteType.Wave` + procedural bone posing | **no clip exists** | `AM_Wave_Friendly` (Montage) | must be authored; consider MetaHuman Animator from a take |
| `Talk` | `NPCTalk.anim` / state `Talk` | clip exists | `AS_NPC_Talk` + `AM_NPC_Talk` | retarget to MetaHuman skeleton |
| `Fish` | `NPCFish.anim` / state `Fish` | clip exists | `AS_NPC_Fish` + `AM_NPC_Fish` | hands need IK to the rod |
| `Farm` | state `Farm` (no dedicated clip; `NPCWork.anim` is the work clip) | **no `NPCFarm.anim`** | `AS_NPC_Farm` derived from `NPCWork`, or author new | source gap — call out |
| `Walk` | `NPCWalk.anim` / state `Walk` | clip exists | `AS_NPC_Walk` | drives locomotion `BS_NPC_Locomotion` |
| `Ground` (Arun fallback) | no Unity equivalent | **GAP** in source | `BS_NPC_Ground` / idle-ground pose | Arun has no Unity animation at all |
| `Idle` (fallbacks) | `NPCIdle.anim` / state `Idle` | clip exists | `AS_NPC_Idle` | shared base idle, per-character additive variants |
| `Work` (Selvam fallback) | `NPCWork.anim` / state `Work` | clip exists | `AS_NPC_Work` | |

Supporting clips also available to migrate: `NPCRun`, `NPCEat`, `NPCSit`, `NPCSleep`,
`NilgiriTahr_Graze`, `NilgiriTahr_Walk`, and the player set
(`PlayerIdle/Walk/Run/Sprint/Jump/Fall/Land/CrouchIdle/CrouchWalk/HarvestSickle/InteractInspect/AimCamera`).

Retargeting requirement: Unity humanoid → UE `SKM_Manny`-family / MetaHuman skeleton.
Humanoid bone names do not carry over; a retarget chain (IK Rig + IK Retargeter) is
mandatory before any of the above is usable.

---

## 4. Intro sequence mapping

| Unity | Unreal | Status |
| --- | --- | --- |
| `CinematicIntroController` `IntroPhase` enum: `PlayingIntro → TitleScreenReady → TransitioningToMenu → Completed` | Same order, in `BP_IntroSequenceController`; **no enum possible** — no `UserDefinedEnum` tooling (`KI-37`), so `int`/`byte` with documented constants | BLOCKED — `KI-37`; design recorded in `STAGE3C_FEASIBILITY_REPORT.md` §6.7 |
| Title card with antique-gold shimmer (`0.96, 0.83, 0.40`) | UMG `WBP_IntroTitle` with material shimmer | PLANNED |
| `IsConfirmOrStartPressed()` gate | Enhanced Input action `IA_UISubmit` | PLANNED |
| Restart support (`_currentPhase = PlayingIntro` re-entry) | `BP_IntroSequenceController::RestartIntro` with a re-entrancy guard: `Stop` → `SetPlaybackPosition(0)` → clear reveal flags → `Play`. Safe because `LevelSequence` defaults to `DefaultCompletionMode=RestoreState` (`BaseEngine.ini:3694`), so stopping destroys the spawnables | BLOCKED — design verified statically, not run (`KI-36`, `KI-39`) |
| Character reveals at 0.40 / 1.45 / 2.50 / 3.55 / 4.60 / 5.65 / 6.70 s | `LS_MainCharacterIntroduction`: 20 fps, tick 24 000/s, range 0–140, 7 spawnable binds `char.<id>`, marked frames 8/29/50/71/92/113/134 | IN PROGRESS — sequence asset built and verified after reopen; no character visual, no audio, not yet driven by any controller |

> Reveals 1-6 (0.40-5.65 s) are from the brief. Reveal 7 (6.70 s, Kannan) is
> owner-specified and continues the +1.05 s stride exactly. See
> `METAHUMAN_CHARACTER_REGISTRY.md` §1.

**Critical source-of-truth finding:** the multi-character reveal sequence does **not exist**
in the Unity project. `CinematicIntroController.cs` (1352 lines) is a title-card/menu
intro and contains no per-character reveal, no character spawn and no animation cue.
Searches for `0.40`, `1.45`, `2.50`, `3.55`, `4.60`, `5.65` as reveal timings across
`Assets/_Project` return no matches. The reveal timings in the brief are therefore a
**design specification for new work**, not a migration of existing behaviour. They must be
implemented as authored, and the documentation must not call this a "preserved" sequence.

The *phase machine* and the title-card presentation **are** genuine source behaviour and
are migrated as such; only the character reveal layer is new.

---

## 5. Scene mapping

| Unity scene | Unreal map | Status |
| --- | --- | --- |
| `00_Boot` | `L_Boot` + `UGameInstance` init | PLANNED |
| `01_StateMap_TamilNadu` | `L_WorldMap` (UMG) or `L_TamilNadu_Overview` | PLANNED |
| `02_Chennai_GeorgeTown` | `L_Chennai` (Level Instance) | PLANNED |
| `03_Pichavaram_Wetlands` | `L_Pichavaram` | PLANNED |
| `04_Thanjavur_Delta` | `L_Thanjavur` | PLANNED |
| `05_Chettinad_Mansion` | `L_Chettinad` | PLANNED |
| `06_Mamallapuram_Shore` | `L_Mamallapuram` | PLANNED |
| `07_Nilgiris_Sanctuary` | `L_Nilgiris` | PLANNED |
| `08_Ancient_Temple_Ruins` | `L_TempleRuins` | PLANNED |
| `09_Madurai_Meenakshi` | `L_Madurai` | PLANNED |
| `10_Kanyakumari_Cape` | `L_Kanyakumari` | PLANNED |
| `11_Agasthyamalai_Wilds` | `L_Agasthyamalai` | PLANNED |
| `WW_Benchmark_*` (4) | `L_Bench_*` or automation perf maps | PLANNED |

Recommended structure: **World Partition** + **Level Instances** per region, with a
`L_Persistent` world map. Unity scenes cannot be imported; terrain, lighting and
composition are re-authored.

---

## 6. Audio mapping

| Unity | Unreal | Notes |
| --- | --- | --- |
| `sfx_flower_gather.wav` (30.2 KB) | `S_WW_FlowerGather` (Sound Wave) | 1:1 import |
| `sfx_fishing_cast.wav` (47.4 KB) | `S_WW_FishingCast` | 1:1 import |
| `sfx_farm_tool.wav` (32.8 KB) | `S_WW_FarmTool` | 1:1 import |
| `stone_click.wav` (19.0 KB) | `S_WW_StoneClick` | 1:1 import |
| `call_nilgiri_tahr.wav` (129.2 KB) | `S_WW_NilgiriTahrCall` | 1:1 import |
| `AudioSource` + mixer | `UAudioComponent` + Submix + Sound Class | REBUILD |
| Swara/music library (`CarnaticSwaraLibrary`) | MetaSound + `USoundWave` set | REBUILD |

Import settings to apply on import: correct loudness normalisation, loop points for
ambience, and — importantly — Unity's `.wav` assets are already PCM, so no transcode is
required.

---

## 7. Input mapping

| Unity | Unreal |
| --- | --- |
| Unity Input System action asset | `IA_*` Input Actions + `IMC_*` Input Mapping Context |
| `PlayerInputHandler` | `UEnhancedInputComponent` bindings |
| `IsConfirmOrStartPressed()` | `IA_UISubmit` triggered + completed |
| Guarded input reads (AGENTS.md rule) | `IsValid(Controller)` / `IsValid(EnhancedInput)` checks before every bind |

The Unity project's guard pattern for New Input System calls must be repeated in C++:
bind only when the subsystem and controller are both valid, and unbind explicitly in
`EndPlay`.
