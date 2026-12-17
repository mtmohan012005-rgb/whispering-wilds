# CHARACTER ROSTER

Seven characters. Six are revealed in the opening cinematic; the seventh, **Kannan**, is revealed
last, at frame 134, and is canon — see `GAME_STORY_BIBLE.md` §4.3 for why the roster is seven.

Source of truth for roles and reveal timing: `DA_*` data assets plus the frozen Unity-era registry
(`docs/unreal-migration/METAHUMAN_CHARACTER_REGISTRY.md` in the Unity repository). Every value below
was read back from the Unreal project, not copied from design intent.

---

## 1. Summary

| # | Name | Tamil | Role | Region | Reveal | In-level actor | Stage position (x, y) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Arun | அருண் | Player hero | Chennai | frame 8 (0.33 s) | `CHAR_Arun` | −680, 300 |
| 2 | Murugan | முருகன் | Farmer | Cauvery delta / Thanjavur | frame 29 (1.21 s) | `CHAR_Murugan` | −410, 90 |
| 3 | Velu | வேலு | Craft worker | Chettinad | frame 50 (2.08 s) | `CHAR_Velu` | −145, −30 |
| 4 | Selvam | செல்வம் | Fisherman | Pichavaram | frame 71 (2.96 s) | `CHAR_Selvam` | 145, −30 |
| 5 | Meenakshi | மீனாட்சி | Shopkeeper | Chennai | frame 92 (3.83 s) | `CHAR_Meenakshi` | 410, 90 |
| 6 | Forest Guide | வன வழிகாட்டி | Forest ranger | Nilgiris | frame 113 (4.71 s) | `CHAR_ForestGuide` | 680, 300 |
| 7 | Kannan | கண்ணன் | Tea worker | Nilgiris estate | frame 134 (5.58 s) | `CHAR_Kannan` | 0, 470 |

All seven stand upright at `z = 184` (`Mesh.relative_location = (0, 0, −88)`, matching `CapsuleHalfHeight = 88`) flush on `ENV_Stage` (`z = 96` top surface) facing `-Y` toward cameras in `L_WhisperingWilds`, and are bound by name into `LS_SixCharacterReveal` with visibility tracks and per-character `CAM_Shot_*` portrait cameras.

---

## 2. Per-character detail

### 2.1 Arun — அருண்

- **Role:** player hero; the one who carries the choice.
- **Region:** Chennai (George Town, Madras High Court).
- **Data assets:** `DA_Arun`, `BP_Character_Arun`.
- **Registry animation baseline:** `Emote_Wave`.
- **Audio cue:** none specified (Arun is the player; his sound is the player's).
- **Function:** the camera's anchor. He is revealed first so the audience knows whose eyes the film
  is seen through.
- **Written voice:** precise, deferential to expertise, slow to accept that a document can be a
  moral object. He apologises when he disagrees.

### 2.2 Murugan — முருகன்

- **Role:** farmer.
- **Region:** Cauvery delta / Thanjavur.
- **Data assets:** `DA_Murugan`, `BP_Character_Murugan`.
- **Registry animation baseline:** `Talk`.
- **Audio cue:** `sfx_flower_gather`, weight 0.38.
- **Function:** teaches that water is scheduled, not owned. Breaks the "wise farmer" archetype by
  being the character most willing to say no.
- **Written voice:** short sentences, agricultural verbs, no metaphors he hasn't tested in a field.

### 2.3 Velu — வேலு

- **Role:** craft worker.
- **Region:** Chettinad (and the Pallava stone of Mamallapuram).
- **Data assets:** `DA_Velu`, `BP_Character_Velu`.
- **Registry animation baseline:** `Fish`.
- **Audio cue:** `sfx_fishing_cast`, weight 0.40.
- **Function:** reads material as evidence. The joinery marks date the archive; the chisel marks
  date the carving.
- **Written voice:** works with his hands while talking; corrects the player's vocabulary about
  materials without being asked.

### 2.4 Selvam — செல்வம்

- **Role:** fisherman.
- **Region:** Pichavaram wetlands.
- **Data assets:** `DA_Selvam`, `BP_Character_Selvam`.
- **Registry animation baseline:** `Farm`.
- **Audio cue:** `sfx_farm_tool`, weight 0.36.
- **Function:** the first proof that the blueprint is a map. Extracts the plot's only promise from
  Arun and is the character most damaged by the Open ending.
- **Written voice:** tidal. He answers in whatever order the water allows, and repeats the
  important thing twice.

### 2.5 Meenakshi — மீனாட்சி

- **Role:** shopkeeper (tea kadai facing the High Court gate).
- **Region:** Chennai.
- **Data assets:** `DA_Meenakshi`, `BP_Character_Meenakshi`.
- **Registry animation baseline:** `Talk`.
- **Audio cue:** `stone_click`, weight 0.30.
- **Function:** the first witness and the only character who sees the rider's face. She is the
  city's memory and its gatekeeper: nothing enters George Town without her noticing.
- **Written voice:** fast, funny, unsentimental; hands busy; she narrates other people's business
  as public record.

### 2.6 Forest Guide — வன வழிகாட்டி

- **Role:** forest ranger.
- **Region:** Nilgiris / Western Ghats.
- **Data assets:** `DA_ForestGuide`, `BP_Character_ForestGuide`.
- **Registry animation baseline:** `Walk`.
- **Audio cue:** `call_nilgiri_tahr`, weight 0.28 (diegetic wildlife, not a voice).
- **Function:** walks Arun to the ridge, refuses to enter the sanctuary, and names the reason in one
  line: *"If I go in, it becomes my discovery."*
- **Written voice:** a working ranger — distances, weather, animal behaviour. He never says
  "sacred". He says "not ours to walk on".

### 2.7 Kannan — கண்ணன்

- **Role:** tea worker on the Nilgiri estate; the seventh keeper.
- **Region:** Nilgiris estate above the ridge.
- **Data assets:** `DA_Kannan`, `BP_Character_Kannan`.
- **Registry animation baseline:** `Talk`.
- **Audio cue:** `sfx_flower_gather`, weight 0.30.
- **Function:** the rider who took the blueprint; the man who has been maintaining the sanctuary
  with a basket and a torch. He is the plot's antagonist only until he is its co-protagonist.
- **Written voice:** tea-estate practical. Explains everything with quantities — baskets, hours,
  kilos, days.

---

## 3. Registry baselines that look mismatched (preserved on purpose)

The frozen registry assigns animations by index, not by occupation:

| Character | Occupation | Registry animation | Note |
| --- | --- | --- | --- |
| Murugan | Farmer | `Talk` | a talking farmer is plausible |
| Velu | Craft worker | `Fish` | a craft worker miming a fishing cast is not |
| Selvam | Fisherman | `Farm` | a fisherman miming farm work is not |

These are **documented, not silently corrected**. They are frozen values from the port; the Unreal
build currently uses no per-character animation at all (see §4), so nothing in the running game
depends on them yet. When animations are authored, the recommendation is `Farm` for Murugan,
`Talk`/craft idle for Velu, `Fish` for Selvam — recorded here as a proposal, not as canon.

Two more discrepancies with the shipped README are recorded in `GAME_STORY_BIBLE.md` §10:

- the README calls Murugan a tea stall owner and Velu an auto driver; the registry (and therefore
  this project) makes Murugan a farmer and Velu a craft worker;
- the brief asks for six characters; the project keeps seven.

## 4. What is actually in the Unreal project today

| Layer | State |
| --- | --- |
| Data assets | 7 × `DA_*` present, with `bAudioPending = true` |
| Character blueprints | 7 × `BP_Character_*` present, compiled, mesh component named `Mesh` |
| Skeletal mesh | **All seven use the engine mannequin `TutorialTPP`** (placeholder) |
| Skeleton | `TutorialTPP_Skeleton` — identical for all seven, so assets are swappable one by one |
| Animation | **`Tutorial_Idle`** (Arun, Murugan, Velu, Selvam, Meenakshi, Kannan) and **`Tutorial_Walk_Fwd`** (`CHAR_ForestGuide`), assigned via `ANIMATION_SINGLE_NODE` on `TutorialTPP_Skeleton` |
| Per-character animations (`Emote_Wave`, `Talk`, `Fish`, `Farm`, `Walk`) | **Do not exist in the project** |
| MetaHuman / Control Rig / facial | **None** |
| Audio | **None**; every cue above is a specification, not a file |
| In-level copies | 7 × `CHAR_*` actors using the same mannequin and idle |

Swapping in real art does not require touching the sequences: the seven actors are bound by name,
so replacing each actor's skeletal mesh (and, when authored, its animation blueprint) preserves the
reveal tracks. The skeleton must remain compatible with `TutorialTPP_Skeleton` until the sequence
bindings are re-pointed — the reveal is a visibility track, not a mesh track, so a mesh swap alone is
safe.

## 5. Naming and UI

- English name and Tamil name are both canon and always appear together in UI.
- The Forest Guide's English display name is two words ("FOREST GUIDE"); the caption asset stores it
  that way. Tamil display name: வன வழிகாட்டி.
- Tamil is rendered with `/Game/TheWhisperingWilds/UI/Font_Tamil` (a runtime `UFont` composite wrapping `F_Tamil`, a `UFontFace` imported from the system Nirmala face). Every Tamil run in the UI explicitly assigns `Font_Tamil` so Slate never falls back to `LastResort`.
