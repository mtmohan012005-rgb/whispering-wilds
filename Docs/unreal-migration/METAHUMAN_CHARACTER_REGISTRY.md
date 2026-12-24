# METAHUMAN_CHARACTER_REGISTRY.md

The authoritative record for the main characters. Values marked **BASELINE** are frozen by
owner instruction and must not be altered without explicit written approval.

> **Roster is SEVEN, not six — explicit owner decision (2026-12-10).**
> The original brief said "exactly six original main-character identities". The owner
> directed that **Kannan be retained as a 7th main character** rather than retired, because
> Kannan exists in the shipped Unity game and removing him would be a silent feature
> removal. This is a deliberate, recorded deviation from the brief. If the "exactly six"
> rule must be honoured instead, say so and Kannan reverts to a resident NPC.

Verification status for every character: **DATA LAYER CREATED AND VERIFIED; VISUAL LAYER NOT
CREATED.**

As of Stage 3B (2026-12-10) the seven characters exist as data only:

- `DA_Arun` … `DA_Kannan` in `/Game/TheWhisperingWilds/Data`, every frozen value in §1 read
  back and matched.
- `BP_Character_Arun` … `BP_Character_Kannan` in `/Game/TheWhisperingWilds/Characters`, each
  defaulting to its own data asset.
- `LS_MainCharacterIntroduction` binds all seven by name `char.<id>` at the frozen frames.

Still **not created**: every `MHC_*` MetaHuman asset, every placeholder mesh, every audio
asset. No character has a visual representation and `bAudioPending` is `true` for all seven.
See `STAGE3B_IMPLEMENTATION_REPORT.md`.

---

## 1. Baseline — the seven main characters

| # | Name (EN) | Name (TA) | Character ID | Reveal (s) | Animation | Fallback | Sound | Volume |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Arun | அருண் | `arun` | 0.40 | `Emote_Wave` | `Ground` | *(none)* | — |
| 2 | Murugan | முருகன் | `murugan` | 1.45 | `Talk` | `Idle` | `sfx_flower_gather` | 0.38 |
| 3 | Velu | வேலு | `velu` | 2.50 | `Fish` | `Idle` | `sfx_fishing_cast` | 0.40 |
| 4 | Selvam | செல்வம் | `selvam` | 3.55 | `Farm` | `Work` | `sfx_farm_tool` | 0.36 |
| 5 | Meenakshi | மீனாட்சி | `meenakshi` | 4.60 | `Talk` | `Idle` | `stone_click` | 0.30 |
| 6 | Forest Guide | வன வழிகாட்டி | `forest-guide` | 5.65 | `Walk` | `Idle` | `call_nilgiri_tahr` | 0.28 |
| 7 | Kannan | கண்ணன் | `kannan` | 6.70 | `Talk` | `Idle` | `sfx_flower_gather` | 0.30 |

Reveal order is exactly the table order (ascending time). Intro character window:
0.40 s → 6.70 s.

Entries **1-6 are the frozen original baseline**. Entry **7 is owner-specified on
2026-12-10**; it was not in the brief. Its 6.70 s reveal continues the existing
**+1.05 s stride** exactly (5.65 + 1.05 = 6.70), so the sequence rhythm is unbroken.

### Asset targets

| # | MetaHuman Character asset | Assembled Blueprint | Data Asset |
| --- | --- | --- | --- |
| 1 | `MHC_Arun` | `BP_Arun` | `DA_Arun` |
| 2 | `MHC_Murugan` | `BP_Murugan` | `DA_Murugan` |
| 3 | `MHC_Velu` | `BP_Velu` | `DA_Velu` |
| 4 | `MHC_Selvam` | `BP_Selvam` | `DA_Selvam` |
| 5 | `MHC_Meenakshi` | `BP_Meenakshi` | `DA_Meenakshi` |
| 6 | `MHC_ForestGuide` | `BP_ForestGuide` | `DA_ForestGuide` |
| 7 | `MHC_Kannan` | `BP_Kannan` | `DA_Kannan` |

Shared infrastructure: `BP_MainCharacterBase`, `BP_MainCharacterManager`,
`BP_IntroSequenceController`, `DA_MainCharacterRegistry`.

> **Naming reconciled 2026-12-10.** This line previously said `DA_MainCharacterRoster`. The
> asset created in Stage 3B is **`DA_MainCharacterRegistry`** (the brief's name); `KI-25` is
> resolved. `BP_IntroSequenceController` is still not built.

> **Implemented asset names (Stage 3B).** The *data* assets use the names in the table above
> (`DA_<Name>`). The *player-facing Blueprint* for each character is
> `BP_Character_<Name>` — not `BP_<Name>`, which is reserved for the future MetaHuman
> assembly so that the two cannot collide.

**Blueprint-only note (`KI-11`):** with no C++ toolchain installed, the shared
infrastructure and per-character logic ship as Blueprint classes plus Blueprint function
libraries instead of a C++ module. Asset names are unchanged, so a later C++ port
substitutes behaviour without renaming any reference.

---

## 2. Per-character design brief and Unity reference evidence

Each entry records (a) the frozen baseline, (b) the actual reference evidence available in
the Unity project, and (c) the resulting design position. Reference evidence is limited
because the Unity characters are **procedurally generated heads on a shared body**, not
sculpted likenesses. No character below can be called an exact likeness reconstruction.

### 2.1 Arun — அருண் — `arun`

- Baseline: reveal **0.40**, animation **Emote_Wave**, fallback **Ground**, sound **none**.
- Unity reference: Arun exists as the **player hero** — `PlayerCharacter.prefab`,
  labelled "Arun Kumar (Player Hero)" in `SceneVisualCapturePipeline.cs` and used as the
  login display name in `CaptureLoginInEngine.cs`. Nearest head profile is
  `Mesh_Head_GenericMale` ("neat modern hairline", per `CharacterFactory.cs`).
- `Emote_Wave` source: `PlayerEmoteController.EmoteType.Wave` (procedural bone posing, no clip).
- Design position: young adult male, modern short hairline, player-hero build. Wave must be
  authored as a new montage — there is no animation asset to migrate.
- **`Ground` fallback has no Unity equivalent.** Source gap; must be designed.
- Arun has **no** entry in `MainCharacterRegistry.cs`. He is not an NPC there.

### 2.2 Murugan — முருகன் — `murugan`

- Baseline: reveal **1.45**, animation **Talk**, fallback **Idle**, sound **sfx_flower_gather**, volume **0.38**.
- Unity reference: `NPC_Murugan.prefab`, `Mesh_Head_Murugan`, registry entry
  `murugan` — occupation **Farmer**, region `thanjavur` (delta), home `delta.home.murugan`,
  work `delta.field.murugan`, social `delta.social.waterside`. Paddy-field schedule,
  daylight work blocks.
- Design position: adult male farmer, delta-plains build, work-worn wardrobe (veshti +
  shirt, thundu at shoulder). Field-dirt material variation.
- **Discrepancy noted, not corrected:** Murugan is the farmer yet the baseline gives him
  `Talk` + `sfx_flower_gather` while Selvam gets `Farm` + `sfx_farm_tool`. See KI-04.

### 2.3 Velu — வேலு — `velu`

- Baseline: reveal **2.50**, animation **Fish**, fallback **Idle**, sound **sfx_fishing_cast**, volume **0.40**.
- Unity reference: `NPC_Velu.prefab`, `Mesh_Head_Velu`, registry entry `velu` —
  occupation **CraftWorker**, region `chettinad`, work `chettinad.workshop.velu`,
  social `chettinad.social.courtyard`. Long craft sessions, workshop rhythm.
- Design position: adult male craftsman, wiry workshop build, lungi + shirt, artisan
  wardrobe with tool wear.
- **Discrepancy noted, not corrected:** Velu is a Chettinad *craftsman* in Unity but the
  baseline assigns him the fishing animation and fishing sound. See KI-04.

### 2.4 Selvam — செல்வம் — `selvam`

- Baseline: reveal **3.55**, animation **Farm**, fallback **Work**, sound **sfx_farm_tool**, volume **0.36**.
- Unity reference: `NPC_Selvam.prefab`, `Mesh_Head_Selvam`, registry entry `selvam` —
  occupation **Fisherman**, region `pichavaram`, work `pichavaram.waterfront.selvam`,
  social `pichavaram.social.jetty`. Pre-dawn start (04:00), first-light market.
- Design position: adult male fisherman, sun-weathered skin tone, lungi + bare torso or
  vest, mangrove-water wear.
- **Discrepancy noted, not corrected:** Selvam is the *fisherman* yet receives
  `Farm` + `sfx_farm_tool`. This is the mirror of 2.3. See KI-04.

### 2.5 Meenakshi — மீனாட்சி — `meenakshi`

- Baseline: reveal **4.60**, animation **Talk**, fallback **Idle**, sound **stone_click**, volume **0.30**.
- Unity reference: `NPC_Meenakshi.prefab`, `Mesh_Head_Meenakshi` (female head),
  `Mesh_UpperBlouse` + `Mesh_LowerSariSkirt` + `Mesh_AccessoryPallu`. Registry entry
  `meenakshi` — occupation **Shopkeeper**, region `chennai`, `chennai.shop.tea_kadai`.
  Opens 05:00, closes 23:00.
- Design position: adult woman, tea-kadai owner, **sari** (not shared with the male cast),
  bindi, hair tied back, apron/utensil wear on the materials.
- She is the only female main character — identity and wardrobe must read as clearly
  distinct from the six male characters.

### 2.6 Forest Guide — வன வழிகாட்டி — `forest-guide`

- Baseline: reveal **5.65**, animation **Walk**, fallback **Idle**, sound **call_nilgiri_tahr**, volume **0.28**.
- Unity reference: `NPC_ForestGuide.prefab`, `Mesh_Head_ForestGuide`, catalog key
  `forest-guide`. Quest identity `forest_guide` in `NilgirisSanctuaryContent.cs`
  ("The Forest Guide" / வன வழிகாட்டி, objective `meet_guide` at the trailhead).
  Also visible in `AssembleAllRegions.cs` (Nilgiris placement) and
  `SceneVisualCapturePipeline.cs` ("ForestGuide (Nilgiris Ranger) — Montane Field Ranger Cap").
- Design position: adult male forest ranger, montane field build, khaki/olive ranger
  uniform, field cap. Beat: the Nilgiri tahr call is diegetic — a wildlife cue, not a
  body sound, so position the cue in the world, not on the character.
- **No entry in `MainCharacterRegistry.cs`.** He is an NPC model + quest id only, so no
  schedule/home/work/social locations exist for him. See KI-03.

### 2.7 Kannan — கண்ணன் — `kannan`

- Baseline (**owner-specified 2026-12-10, not in the original brief**): reveal **6.70**,
  animation **Talk**, fallback **Idle**, sound **sfx_flower_gather**, volume **0.30**.
- Unity reference: registry entry `kannan` — occupation **TeaWorker**, region `nilgiris`,
  home `nilgiris.home.kannan`, work `nilgiris.estate.kannan`, social
  `nilgiris.social.tea_stall`. Schedule 05:00-22:00, staggered start.
  `AssetBindingRequired` in the registry (`modelPath = null`), but
  `CharacterPrefabCatalog` maps the key `kannan` → `NPC_TeaWorker.prefab`, and
  `CharacterAssetBuilder` builds `Mesh_Head_TeaWorker`.
- Design position: adult male tea-estate worker, highland build, Nilgiri estate wardrobe,
  tea-picking basket as an optional accessory.
- **Asset-binding caveat carried over from Unity:** the source registry does not consider
  Kannan to have authored art. `NPC_TeaWorker.prefab` is a role-generic prefab, not a
  Kannan-specific model. His MetaHuman identity is therefore the most provisional of the
  seven — treat the face as a new design, not a reconstruction (`KI-09`).
- Note: he shares the `sfx_flower_gather` cue with Murugan but at a **different volume**
  (0.30 vs 0.38). Both cues may overlap in the intro — see the audio caution in
  `MIGRATION_PLAN.md` §6.

---

## 3. Roster discrepancy — RESOLVED (deviation recorded)

The Unity registry's five main characters are:

`meenakshi`, `murugan`, `selvam`, `velu`, `kannan`

The brief's six were:

`arun`, `murugan`, `velu`, `selvam`, `meenakshi`, `forest-guide`

### What was decided

| Difference | Resolution |
| --- | --- |
| `arun` added (was the player hero, not a registry NPC) | **Accepted** — Arun is a main character *in addition to* being the player. His Unity baseline `Emote_Wave` / `Ground` / no sound is preserved verbatim. |
| `forest-guide` added (was an NPC prefab + Nilgiris quest id) | **Accepted** — promoted to main character. His Unity baseline `Walk` / `Idle` / `call_nilgiri_tahr` is preserved verbatim. |
| `kannan` was to be dropped | **Reverted** — retained as the **7th** main character at 6.70 s, per owner decision. No shipped character is removed. |

`MainCharacterRegistry.cs` was **not** modified. The Unity project remains untouched and
still contains exactly its original five mains; the seven-character roster is a property of
the new Unreal project only.

---

## 4. MetaHuman construction workflow (planned, not executed)

Per-character work, in this order, using the UE 5.8 MetaHuman Python surface:

1. **Inspect** the existing character asset and record current settings.
2. **Register** the character with `MetaHumanCharacterEditorSubsystem` for interactive edit.
3. **Edit** only supported properties: face identity sliders, body proportion parameters,
   groom selection, clothing asset assignment, material parameters.
4. **Commit** the changes through the subsystem.
5. **Unregister** and save.
6. **Verify** in the editor (viewport / screenshot) and record the result.
7. **Report** anything that needs manual visual art direction.

Supported-versus-unsupported must be confirmed from the installed engine's Python API at
the time of work. UE 5.8 MetaHuman does not accept arbitrary scripted sculpted faces; it
drives rig controls. Any step that the API does not expose will be reported as manual
work, not simulated.

Differentiation requirement per character: individual facial identity, individual body
proportions, individual hairstyle/groom, individual clothing (no shared outfits),
unique material configuration, separate animation configuration, appropriate facial and
body rig, and per-character LOD/performance budget.

---

## 5. Placeholder policy

If a character's reference is insufficient — which, given procedural source heads, is
**all seven** — the character is created as an explicit provisional design and recorded as:

- asset named `MHC_<Name>` (never a fake "final" claim),
- a `PLACEHOLDER:` note in the character's Data Asset description,
- an entry in `KNOWN_ISSUES.md` under the visual-review list.

A provisional design is **never** described as matching the original character, because no
side-by-side visual verification has been performed.
