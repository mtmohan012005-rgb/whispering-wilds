# ASSET_MIGRATION_REPORT.md

Read-only inventory of the Unity source project. **No file was copied, converted or
modified.** All figures below were measured on disk on 2026-12-10.

Source root (verified to exist):
`C:\Users\mohan\.gemini\antigravity\scratch\whispering-wilds\unity`

> Note: the two paths given in the brief were wrong and do not exist.
> `C:\Users\mohan.gemini\...` (missing dot) and
> `C:\Users\mohan.cline\data\workspaces\chat\UnityCharacterSystem` (not present anywhere
> on `C:\`, `D:` or the user profile). The real Unity project is the one above; the
> "existing character-system prototype" project **could not be located** — see
> `KNOWN_ISSUES.md#KI-02`.

---

## 1. Project identity

| Property | Value |
| --- | --- |
| Unity editor version | `6000.6.3f1` (Unity 6) |
| Render pipeline | HDRP (per project docs) |
| Total `Assets/` size | 74.9 MB / 2,270 files |
| `Assets/_Project/` size | 73.6 MB / 2,180 files |
| C# scripts under `_Project/Scripts` | 334 |
| Materials (`.mat`) | 187 |
| Prefabs (`.prefab`) | 23 |
| Model files (`.fbx/.obj/.glb/.gltf`) | 122 |
| Textures (`.png/.jpg/.tga`) | 81 / 19.61 MB |
| Audio (`.wav/.mp3/.ogg`) | 74 / 29.11 MB |
| Scenes (`.unity`) | 19 total, 12 in build settings |
| Git repository | **none** (`.git` absent) — no rollback point exists |

### Measured subfolder sizes

| Folder | Size | Files |
| --- | --- | --- |
| `_Project/Art` | 22.3 MB | 949 |
| `_Project/Audio` | 3.5 MB | 48 |
| `_Project/Prefabs` | 1.0 MB | 46 |
| `_Project/Resources` | 31.6 MB | 229 |
| `_Project/Scenes` | 9.2 MB | 50 |
| `_Project/Scripts` | 5.1 MB | 713 |

`_Project` top-level folders: `Art`, `Audio`, `Editor`, `Fonts`, `NavMeshData`,
`PhysicsProfiles`, `Prefabs`, `Resources`, `Scenes`, `Scripts`, `Tests`.

---

## 2. Script inventory by domain

334 `.cs` files under `Assets/_Project/Scripts`, distributed as:

| Domain | Files | Domain | Files |
| --- | --- | --- | --- |
| Gameplay | 48 | QA | 9 |
| Editor | 44 | Geography | 9 |
| UI | 37 | Vegetation | 8 |
| World | 21 | Characters | 7 |
| Data | 19 | Core | 7 |
| NPC | 19 | Audio | 6 |
| Wildlife | 15 | Profiling | 6 |
| Player | 13 | Monitoring | 5 |
| Online | 11 | Environment | 4 |
| Investigation | 10 | Inventory | 4 |
| Physics | 4 | Quality | 3 |
| Localization | 3 | Campaign | 3 |
| Traversal | 2 | Diagnostics | 2 |
| Photography | 2 | Economy | 2 |
| Persistence | 2 | Prototypes | 2 |
| Display | 1 | Camera | 1 |
| Vehicles | 1 | Quests | 1 |
| Platform | 1 | *(root)* | 2 |

---

## 3. Scenes

Production scenes listed in `ProjectSettings/EditorBuildSettings.asset`:

1. `00_Boot.unity` (1.32 MB)
2. `01_StateMap_TamilNadu.unity`
3. `02_Chennai_GeorgeTown.unity` (0.82 MB)
4. `03_Pichavaram_Wetlands.unity`
5. `04_Thanjavur_Delta.unity`
6. `05_Chettinad_Mansion.unity`
7. `06_Mamallapuram_Shore.unity`
8. `07_Nilgiris_Sanctuary.unity`
9. `08_Ancient_Temple_Ruins.unity` (0.86 MB)
10. `09_Madurai_Meenakshi.unity`
11. `10_Kanyakumari_Cape.unity`
12. `11_Agasthyamalai_Wilds.unity`

Non-production / benchmark scenes also present: `WW_Benchmark_Chennai`, `WW_Benchmark_Delta`,
`WW_Benchmark_Nilgiris`, `WW_Benchmark_Pichavaram`, `OutdoorsScene`, `mtmohan`,
`InitTestScene8c0a8d75-…`.

---

## 4. Character assets — what actually exists

### Authored character prefabs (12, `Assets/_Project/Prefabs/Characters/`)

`PlayerCharacter`, `NPC_Artisan`, `NPC_Farmer`, `NPC_Fisher`, `NPC_ForestGuide`,
`NPC_Kumaran`, `NPC_Meenakshi`, `NPC_Murugan`, `NPC_Selvam`, `NPC_Siddhar`,
`NPC_TeaWorker`, `NPC_Velu`.

These are the *authored* characters. `CharacterPrefabCatalog.cs` explicitly deprecates the
nine legacy GLBs as audited PLACEHOLDER and routes every character path to these prefabs.

### Procedural mesh library (`Characters/` + `Editor/Characters/`)

The project builds characters procedurally rather than importing sculpted meshes. Art
assets under `_Project/Art/Characters/Procedural/`:

- Body: `Mesh_Body`, `Mesh_Hands`
- Heads: `Mesh_HeadMale`, `Mesh_HeadFemale`, `Mesh_Head_GenericMale`, `Mesh_Head_Artisan`,
  `Mesh_Head_Farmer`, `Mesh_Head_Fisher`, `Mesh_Head_ForestGuide`, `Mesh_Head_Meenakshi`,
  `Mesh_Head_Murugan`, `Mesh_Head_Selvam`, `Mesh_Head_TeaWorker`, `Mesh_Head_Velu`
- Clothing: `Mesh_UpperShirt`, `Mesh_UpperBlouse`, `Mesh_LowerVeshti`, `Mesh_LowerLungi`,
  `Mesh_LowerSariSkirt`, `Mesh_AccessoryThundu`, `Mesh_AccessoryPallu`
- `GenericAvatar`

Generators: `CharacterFactory.cs`, `CharacterAssetBuilder.cs`, `ProductionCharacterBuilder.cs`
(all Editor-only).

**This is the single most important asset fact for the migration:** there are no
high-poly sculpted faces to retopologise. Reference value is in the *silhouette,
proportion and wardrobe differentiation* each head/clothing profile encodes — not in
mesh fidelity. MetaHuman identities must therefore be treated as **provisional designs
informed by** the procedural profiles, not as exact reconstructions.

### Animation assets

Clips live in `_Project/Art/Characters/Procedural/Clips/`:

`NPCIdle`, `NPCWalk`, `NPCRun`, `NPCTalk`, `NPCFish`, `NPCWork`, `NPCEat`, `NPCSit`,
`NPCSleep`, `NilgiriTahr_Graze`, `NilgiriTahr_Walk`, plus player clips
(`PlayerIdle`, `PlayerWalk`, `PlayerRun`, `PlayerSprint`, `PlayerJump`, `PlayerFall`,
`PlayerLand`, `PlayerCrouchIdle`, `PlayerCrouchWalk`, `PlayerAimCamera`,
`PlayerHarvestSickle`, `PlayerInteractInspect`).

Controllers: `PlayerCharacter.controller`, `PlayerLocomotionController.controller`,
`NPCCharacter.controller` (`_Project/Art/Animations/Characters/`).

`NPCCharacter.controller` states confirmed present: `Idle`, `Walk`, `Run`, `Talk`, `Fish`,
`Farm`, `Craft`, `Work`, `TeaWork`, `Sit`, `Eat`, `Buy`, `Sell`.
Parameters: `State`, `Speed`, `IsWalking`, `IsSleeping`, `IsWorking`, `IsTalking`,
`WorkAction`, `IdleAction`.

`Emote_Wave` is **not** an animation clip. It is `PlayerEmoteController.EmoteType.Wave`
(enum: `None, Wave, Greet, Nod, Point, Sit, Celebrate`) driven at runtime by
`CharacterProceduralEmoteAnimator.cs`, which poses humanoid bones in `LateUpdate`. This
distinction matters: there is no wave *asset* to convert — the behaviour must be rebuilt.

### Intro sound cues — all five verified to exist on disk

| Sound id | Path | Size |
| --- | --- | --- |
| `sfx_flower_gather` | `_Project/Resources/Audio/SFX/Occupations/sfx_flower_gather.wav` | 30.2 KB |
| `sfx_fishing_cast` | `_Project/Resources/Audio/SFX/Occupations/sfx_fishing_cast.wav` | 47.4 KB |
| `sfx_farm_tool` | `_Project/Resources/Audio/SFX/Occupations/sfx_farm_tool.wav` | 32.8 KB |
| `stone_click` | `_Project/Audio/Interactions/stone_click.wav` | 19.0 KB |
| `call_nilgiri_tahr` | `_Project/Resources/Audio/Wildlife/call_nilgiri_tahr.wav` | 129.2 KB |

Audio library structure: `Ambience`, `Footsteps`, `Interactions`, `Music`, `SFX`,
`Swaras`, `UI`, `Voice`, `Wildlife`.

---

## 5. Migration classification

| Class | Meaning | Examples |
| --- | --- | --- |
| **IMPORT** | asset transfers with format conversion | `.wav` audio (74), textures, `.fbx/.glb` props |
| **REBUILD** | behaviour must be re-authored natively | all 334 C# scripts; procedural emote posing |
| **REPLACE** | target tech supersedes the source | procedural heads/bodies → MetaHuman |
| **RECREATE** | scene composition re-authored in Unreal | 12 production scenes |
| **DO-NOT-COPY** | must never cross over | `Library/`, `Temp/`, `Logs/`, `Builds/`, `obj/`, `.env`, Firebase creds, auth DBs |

Do-not-copy verification: `unity/Library`, `unity/Build`, `unity/Logs`, `unity/UserSettings`,
root `Builds/`, `node_modules/`, `artifacts/`, `.env` — all excluded by rule, none touched.

---

## 6. Asset gaps identified in the source itself

The source project documents its own missing art, and the migration inherits these gaps:

- `MainCharacterRegistry.cs` marks **Kannan** as `AssetBindingRequired` — no authored model
  (`modelPath = null`).
- Residents `resident_02, 05, 06, 07, 08, 09` are `AssetBindingRequired`.
- Comment in source: *"Only four authored occupational models exist (farmer, fisher,
  artisan, forest-guide)"*.
- No Animator controllers exist for NPCs in the registry's bound state (model only;
  animation falls back through `NPCAnimationDriver`).

These are inherited gaps, not new ones, and they must not be papered over with primitives
in the Unreal project either.

---

## 7. Backend surface that must NOT be copied

Present in the source repo root and therefore inside the migration blast radius if
someone copies indiscriminately:

- `.env` (present, gitignored), `.env.example`
- `.firebaserc`, `firestore.rules`
- `server/`, `server.js` — Node/Express + Socket.io + Firebase + PostgreSQL
- `DATA_AUDIT_REPORT.json`, `PRODUCTION_3D_ASSET_MANIFEST.json`

Correct treatment: the Unreal project receives a **documented HTTP/socket contract only**
— endpoint paths, request/response schemas, auth *flow* description. No credentials, no
service-account JSON, no user records, no database dumps. Persistence in Unreal is local
(`SaveGame`) until a credential-free backend integration is explicitly approved.
