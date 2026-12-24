# MIGRATION_PLAN.md

The Whispering Wilds — Unity 6 → Unreal Engine 5.8.4 + MetaHuman.

**Current mode: AUDIT. No implementation has begun.**
Reason: the destination Unreal project does not exist and the Unreal MCP connection is not
established (`KI-01`). See `UNREAL_AGENT_SETUP.md`.

---

## 0. Facts this plan is built on

| Fact | Value | Source |
| --- | --- | --- |
| Source project | `C:\Users\mohan\.gemini\antigravity\scratch\whispering-wilds\unity` | verified on disk |
| Source engine | Unity `6000.6.3f1` | `ProjectSettings/ProjectVersion.txt` |
| Source size | 74.9 MB / 2,270 files in `Assets` | measured |
| C# scripts | 334 under `_Project/Scripts` | measured |
| Destination engine | `C:\Users\mohan\Epic Games\UE_5.8` — **5.8.4** | `Engine/Build/Build.version` |
| Destination project | **does not exist** | no `*.uproject` on `C:` or `D:` |
| Unreal MCP | engine plugin present, **disabled**; agent now registered, needs restart | plugin `.uplugin` + MCP discovery |
| Destination path | `D:\TheWhisperingWilds` **(owner-approved)** | decision 2026-12-10 |
| Scripting target | **Blueprint-only** until a C++ toolchain exists (`KI-11`) | owner decision 2026-12-10 |
| Main characters | **7** (brief said 6; Kannan retained — `KI-12`) | owner decision 2026-12-10 |
| Free disk | `C:` 21.4 GB · `D:` 78.6 GB | measured |
| Version control | **none** (`no .git`) | measured |

---

## 1. Phase 0 — Audit *(current phase)*

Completed in this phase:

- [x] Verified source and engine paths; corrected three wrong paths in the brief (`KI-02`).
- [x] Inventoried the Unity project: scripts, scenes, prefabs, materials, models,
      textures, audio (see `ASSET_MIGRATION_REPORT.md`).
- [x] Confirmed the engine version and the MetaHuman plugin set.
- [x] Located and read the engine's MCP server implementation and its exact defaults
      (port 8000, path `/mcp`, auto-start off).
- [x] Diagnosed the MCP disconnect with evidence rather than assuming it.
- [x] Verified all five intro sound assets exist on disk with sizes.
- [x] Verified which Unity animation names are real states and which are not.
- [x] Established the seven-character baseline and its conflict with the Unity roster.
- [x] Produced this documentation set.

Deliberately **not** done in Phase 0: no file copies, no project creation, no Unity
modification, no plugin settings changed, no config edited.

**Exit criteria to leave Phase 0:** MCP listener reachable after session restart and tool
discovery returns a live tool list. Path, scripting mode and roster are already decided
(`D:\TheWhisperingWilds`, Blueprint-only, seven characters). Phase 1 can then begin on the
owner's `IMPLEMENT MIGRATION` instruction.

---

## 2. Phase 1 — Project bootstrap

**Precondition gate:** `KI-11` — there is no MSVC compiler and no Windows SDK, so a C++
project cannot be compiled. This must be resolved (install VS + "Game development with
C++" workload) or explicitly downgraded to Blueprint-only **before** Phase 1 starts.

1. Create the Unreal project at **`D:\TheWhisperingWilds`** — Blueprint template (no C++
   module, since no compiler exists; `KI-11`).
2. Enable plugins: `ModelContextProtocol`, `ToolsetRegistry`, `AllToolsets`,
   `MetaHumanCharacter`, `MetaHumanSDK`, `MetaHumanAnimator`, `EnhancedInput`.
3. Set `bAutoStartServer=True`; keep the port on loopback (`UNREAL_AGENT_SETUP.md` §3).
4. Initialise Git in the new project **before** any content lands (`KI-07`). Add a
   `.gitignore` covering `Binaries/`, `Intermediate/`, `Saved/`, `DerivedDataCache/`,
   `*.sln`.
5. Create the folder skeleton: `Content/_WW/{Characters,Data,Blueprints,Animation,Audio,
   Cinematic,Maps,UI,AI,Materials}`.
6. Verify the project opens (no compile step exists in Blueprint-only mode).

**Exit criteria:** `UnrealEditor.exe <proj>` opens, MCP listener confirmed on
`Get-NetTCPConnection -State Listen`, agent tool discovery returns a tool list, empty
project compiles, Git commit exists.

---

## 3. Phase 2 — Character data layer (no visuals yet)

Build the data model before any MetaHuman, so the roster is testable without art:

1. `DA_WWCharacterData : UPrimaryDataAsset` — id, EN/TA name, reveal time, animation label,
   fallback label, sound, volume, MetaHuman soft ref, blueprint soft ref.
2. `BP_WWCharacterRegistry` (Game Instance Subsystem) — register, reject duplicate ids,
   `FindById`, visibility control, interaction, state tracking, safe spawn/despawn with
   duplicate-spawn guard.
3. `DA_MainCharacterRegistry` + the seven `DA_*` assets from
   `METAHUMAN_CHARACTER_REGISTRY.md` §1.
4. `BP_MainCharacterBase`, `BP_MainCharacterManager`.

**Automation test gates:** seven registrations; duplicate id rejected; lookup by stable id
returns the right asset; reveal times equal the baseline exactly
(0.40 / 1.45 / 2.50 / 3.55 / 4.60 / 5.65 / 6.70); spawn twice → one instance.

**Exit criteria:** tests pass in the editor, not merely compile.

---

## 4. Phase 3 — MetaHuman characters

Seven characters, sequential, each with inspect → record → edit → commit → save → verify.
Full brief per character in `METAHUMAN_CHARACTER_REGISTRY.md` §2.

Order (fewest unknowns first, so a mistake is cheap): Murugan → Velu → Selvam →
Meenakshi → Forest Guide → Kannan → Arun (Arun last because his wave and `Ground` fallback
are new authoring, `KI-06`; Kannan second-to-last because his Unity art binding is the
weakest, `KI-09`).

Constraints:
- Individual face, body, hair, clothing, material, animation config per character.
- Meenakshi is the only female main — sari and distinct silhouette, not a shared outfit.
- Every character is provisional until visually reviewed (`KI-09`).
- Anything the Python API cannot do is reported as manual work, never simulated.

**Exit criteria:** seven `MHC_*` assets exist, seven assembled `BP_*` resolve in the Data
Assets, no broken soft references, and a screenshot of each is captured and reviewed.

---

## 5. Phase 4 — Animation

1. Import the Unity clips that actually exist (`NPCTalk`, `NPCFish`, `NPCWork`, `NPCIdle`,
   `NPCWalk`, `NPCRun`, `NPCEat`, `NPCSit`, `NPCSleep`, tahr clips, player clips).
2. Build the retarget chain: IK Rig on the Unity/`GenericAvatar` skeleton + IK Retargeter
   to the MetaHuman skeleton. Humanoid bone names do not carry over.
3. Create the mapped assets in `UNITY_TO_UNREAL_MAPPING.md` §3, including the three that
   must be authored from scratch (`AM_Wave_Friendly`, `AS_NPC_Farm`, ground pose).
4. `ABP_MainCharacter` + locomotion blendspace + montage slots.
5. Facial animation: MetaHuman facial rig; no facial capture exists in the source, so any
   facial animation is authored, not migrated.

**Exit criteria:** each character's mapped animation plays in-editor and is visually
confirmed.

---

## 6. Phase 5 — Intro sequence (new authoring, `KI-05`)

This is **not** a migration of existing behaviour. The Unity intro is a title card; the
multi-character reveal is new.

1. `BP_IntroSequenceController` acting as the **single authority** that spawns intro
   characters. `BP_MainCharacterManager` must not also spawn them.
2. `LS_Intro_CharacterReveals` — Sequencer, seven spawnable binds, reveal keys at
   0.40 / 1.45 / 2.50 / 3.55 / 4.60 / 5.65 / 6.70 s.
3. Audio cues at the matching times: none (Arun), `sfx_flower_gather` @0.38,
   `sfx_fishing_cast` @0.40, `sfx_farm_tool` @0.36, `stone_click` @0.30,
   `call_nilgiri_tahr` @0.28 (world-placed, it is a wildlife call),
   `sfx_flower_gather` @0.30 (Kannan).

   > Audio caution: Murugan (1.45 s, 0.38) and Kannan (6.70 s, 0.30) share the
   > `sfx_flower_gather` cue. Their 5.25 s separation should avoid overlap, but the actual
   > clip length has not been measured — verify before calling the audio pass complete.
4. `RestartIntro()` with a re-entrancy guard; no character may appear twice.
5. UMG title card preserving the antique-gold `(0.96, 0.83, 0.40)` shimmer and the
   submit-to-start gate.

**Exit criteria:** timing verified frame-by-frame against the baseline (automation test on
the cue track + screenshot at each reveal), restart produces no duplicates.

---

## 7. Phase 6 — Game systems

Ordered by dependency, not by size. Full table in `UNITY_TO_UNREAL_MAPPING.md` §2.

1. Player: `UCharacterMovementComponent`, Enhanced Input, camera rig, interaction traces.
2. World: World Partition, `L_Persistent`, 12 region Level Instances, landscape, lighting.
3. AI: Behavior Trees, `AIPerception`, navigation, wildlife pawns.
4. Data-driven systems: inventory, economy, quests, schedule, dialogue.
5. Environment: weather, time-of-day, vegetation growth.
6. UI/UMG: menus, HUD, dialogue, map — **Tamil font must be verified first** (`KI-10`).
7. Audio: MetaSounds, submixes, ambience.
8. Persistence: `USaveGame`.
9. Backend: credential-free integration only, gated on approval (`KI-02`-adjacent risk).

Each system is only marked done when its automation test passes in-editor.

---

## 8. Phase 7 — Verification and build

1. Run the automation suite; capture the results.
2. Verify the seven identities, seven `MHC_*` refs, zero broken soft refs, intro timing,
   no duplicates.
3. Compile: all Blueprints compiling (no C++ step in Blueprint-only mode, `KI-11`).
4. Screenshot the intro at each reveal.
5. Package Win64 via `RunUAT BuildCookRun`; record the exit code and the log path.
6. Write `BUILD_REPORT.md` with real numbers.

---

## 9. Risk register

| Risk | Likelihood | Impact | Mitigation |
| --- | --- | --- | --- |
| MCP never connects → entire phase blocked | Medium | Severe | commandlet fallback in `UNREAL_AGENT_SETUP.md` §4 |
| No C++ toolchain → cannot build the specified architecture | **Certain today** | **Severe** | install VS C++ workload (`KI-11`) or explicitly accept Blueprint-only |
| MetaHuman API does not expose needed edits | High | High | inspect API first, report manual steps honestly |
| No sculpted source faces → likeness impossible | Certain | High | provisional designs + explicit visual review |
| `C:` fills during build | Medium | High | project on `D:` |
| Tamil font missing | Medium | Medium | resolve before UI phase |
| Backend credentials leaked into project | Low | Severe | hard rule R5; contract-only integration |
| Retarget quality poor for procedural clips | Medium | Medium | IK Rig tuning; re-author where needed |
| Scope: 334 scripts is a full port, not a task | Certain | High | phase gates; no phase called done without tests |

---

## 10. What "done" means

The migration is done when, in a running packaged Windows build:

- all seven characters from `METAHUMAN_CHARACTER_REGISTRY.md` appear, in order, at their
  baseline times, each as its own distinct MetaHuman,
- each uses its mapped animation and audio cue at the specified volume,
- restarting the intro produces no duplicate characters,
- the automation suite passes and the build report contains measured results,
- every remaining gap is listed in `KNOWN_ISSUES.md`.

Until then, the honest status is: **audited, not migrated.**
