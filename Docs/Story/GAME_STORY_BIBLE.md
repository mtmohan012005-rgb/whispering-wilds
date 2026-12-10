# THE WHISPERING WILDS — GAME STORY BIBLE

> **Canon status:** this document is the story source of truth for the Unreal Engine build in
> `D:\TheWhisperingWilds`. It is grounded in the shipped Unity game's premise (the prologue at the
> Madras High Court, the *Pasumai Thadam* sanctuary, the six-region journey) and in the frozen
> character registry (`docs/unreal-migration/METAHUMAN_CHARACTER_REGISTRY.md`).
> Where the two disagree, the registry wins for roles, names and reveal timing, and the
> disagreement is recorded rather than silently patched.

---

## 1. Logline

A young architect inherits a century-old blueprint of a lost Tamil water system, loses it to a
rider in the Chennai rain, and follows the tyre tracks across six regions of Tamil Nadu — through
mangrove backwaters, delta paddy, Chettinad courtyards, Pallava stone and Nilgiri cloud forest —
to a buried sanctuary called **Pasumai Thadam**, and to the choice of whether it is opened,
sealed, or handed over.

## 2. Premise

**Place:** Tamil Nadu, India — Chennai, the Cauvery delta, Chettinad, Pichavaram, Mamallapuram and
the Nilgiris.

**Time:** the present, in the last weeks of the north-east monsoon.

**Situation:** the six regions of the state share a single old water logic — Chola-era channels,
temple tanks, mangrove sluices, and mountain springs that were engineered to be read as one system.
That system was never fully dismantled; it was *disremembered*. The blueprint in Arun's hands is the
reading key. Pasumai Thadam is what the key opens.

**Tone:** warm, patient, observational. Tamil is not decoration — it is the language the world
thinks in. Violence is rare, consequence is permanent, and the land is a character.

## 3. Themes

| Theme | How the game expresses it |
| --- | --- |
| Inheritance vs. ownership | The blueprint is inherited, not earned. Arun can only learn what it means by asking people who remember. |
| Water as memory | Every region's puzzle is a hydraulics problem that doubles as a history lesson. |
| Labour and dignity | Every main character is named with their work: farmer, craft worker, fisherman, shopkeeper, ranger, tea worker. |
| The cost of being seen | Pasumai Thadam survives by not being found. Opening it saves it and ends it. |
| Small permanence | The game's cosmetic rule (five permanent appearance changes) mirrors the plot: most choices are reversible, five are not. |

## 4. Canon rules

1. **No magic.** Nothing in the world violates physics. The "whispering" of the wilds is wind,
   water, insects and architecture — a design language, not a supernatural force.
2. **No invented districts.** Every region in the game corresponds to a real Tamil Nadu place and a
   real material culture: Athangudi tile, Thanjavur bronze, Pichavaram mangrove, Nilgiri shola.
3. **The roster is seven, not six.** Source material and the shipped game contain seven main
   characters. The opening cinematic reveals the first six; **Kannan** is the seventh, revealed at
   frame 134 of the reveal sequence and documented here rather than dropped. See §7.
4. **Tamil is co-authorial.** Every player-facing line exists in English and Tamil. Neither is a
   translation of the other; both are written to be spoken.
5. **Five permanences.** Character creation gives five permanent appearance changes. Cosmetics such
   as regional attire swaps are free. This rule is surfaced in the main menu footer.
6. **No silent removals.** If a shipped character, place or mechanic is cut from the Unreal build,
   it is recorded in this document. Kannan's retention is the canonical example.

## 5. Story shape

**Act I — Chennai.** Inciting incident: the blueprint is stolen outside the Madras High Court.
**Act II — The six regions.** Each region yields one piece of the water logic and one relationship.
**Act III — Pasumai Thadam.** The sanctuary is found; the choice is made; the seventh character
(Kannan) is the one who has been keeping its fire.

The opening cinematic that ships with the Unreal build is **Act I, shot zero**: the state of the
world before the theft, seen as a portrait of the people who hold it.

## 6. Geography of the story

| # | Region | Signature material | Story function |
| --- | --- | --- | --- |
| 1 | Chennai — George Town & Madras High Court | Indo-Saracenic red brick, wet asphalt, tea kadai | The theft; the first witness |
| 2 | Pichavaram wetlands & delta | Mangrove root, catamaran, tidal sluice | The water is tidal before it is engineered |
| 3 | Cauvery delta & Thanjavur | Paddy, canal, Brihadisvara gopuram, bronze | The system was administered, not just built |
| 4 | Chettinad mansions | Teak, Athangudi tile, courtyard | The archive; the family that kept the copy |
| 5 | Mamallapuram shore | Granite, rock-cut cave, sea | The key is a carving, not a document |
| 6 | Nilgiris & Western Ghats | Tea terraces, shola, Toda *mund*, Nilgiri tahr | Pasumai Thadam; the seventh keeper |

## 7. The seven

| # | Name | Tamil | Role | Region | Reveal frame (24 fps) |
| --- | --- | --- | --- | --- | --- |
| 1 | Arun | அருண் | Player hero — the blueprint carrier | Chennai | 8 |
| 2 | Murugan | முருகன் | Farmer | Cauvery delta | 29 |
| 3 | Velu | வேலு | Craft worker | Chettinad | 50 |
| 4 | Selvam | செல்வம் | Fisherman | Pichavaram | 71 |
| 5 | Meenakshi | மீனாட்சி | Shopkeeper | Chennai | 92 |
| 6 | Forest Guide | வன வழிகாட்டி | Forest ranger | Nilgiris | 113 |
| 7 | Kannan | கண்ணன் | Tea worker | Nilgiris estate | 134 |

Full detail: `CHARACTER_ROSTER.md`. Relationships: `CHARACTER_RELATIONSHIPS.md`.

## 8. Language and naming policy

- **Place names** stay in their real form (Chennai, Thanjavur, Chettinad, Pichavaram, Mamallapuram,
  Nilgiris). The one invented place is **Pasumai Thadam** (பசுமைத் தடம், "the green path").
- **Character names** are Tamil names written in English orthography and Tamil script; both forms
  are canon and appear together in UI.
- **UI pattern:** English line above, Tamil line below, Tamil rendered with a Tamil-capable font
  asset (`/Game/TheWhisperingWilds/UI/F_Tamil`). Never machine-translate on the fly.
- **Work titles** are part of the name: "Murugan, farmer" is how the world introduces him.

## 9. The five permanences (cosmetic canon)

The shipping rule from the Unity game is preserved: five permanent appearance changes per save,
consumed only by irreversible edits (hair, face, build, skin tone). Regional attire — Chennai veshti,
delta cotton, Thanjavur silk, Pichavaram boatman's wear, Nilgiri wool — is free to swap anywhere.
The menu surfaces this as `Permanent appearance changes remaining: 5 / 5`.

## 10. Discrepancies recorded (not hidden)

| Item | Source A | Source B | Decision |
| --- | --- | --- | --- |
| Murugan's job | README prologue: "Murugan the tea stall owner" | Registry: Farmer, `thanjavur` | Registry wins: **Murugan is a farmer**. The tea kadai belongs to Meenakshi. |
| Velu's job | README prologue: "Velu the auto driver" | Registry: CraftWorker, `chettinad` | Registry wins: **Velu is a craft worker**. |
| Roster size | Brief: "exactly six" | Registry + shipped game: seven | **Seven retained**; Kannan is the seventh, revealed at frame 134. |
| Animation mismatch | Registry baseline: Murugan `Talk`, Velu `Fish`, Selvam `Farm` | Registry occupations: Murugan farmer, Velu craft worker, Selvam fisherman | **Preserved verbatim** as frozen baseline values; see `CHARACTER_ROSTER.md` §4. Not silently "fixed". |

## 11. What is implemented today (the honest ledger)

| Layer | State |
| --- | --- |
| Story documents | This set — complete. |
| Level | `L_WhisperingWilds` — built stage: ground, backdrop, gopuram tiers, pillars, 5 lights, 4 cine cameras, title/end-title text, 7 character actors, 3 director actors. |
| Sequences | `LS_OpeningCinematic` (0–120), `LS_SixCharacterReveal` (0–200), `LS_EndTitle` (0–140), all 24 fps, camera-cut bound and verified. |
| UI | `WBP_TitleScreen`, `WBP_MainMenu`, `WBP_CharacterGallery`, 7 × `WBP_Caption_*`, all compiled. |
| Blueprints | `BP_OpeningCinematic`, `BP_CharacterRevealManager`, `BP_TitleSequence`, all compiled (`BS_UP_TO_DATE`). |
| Character art | **Placeholder**: all seven use the engine mannequin `TutorialTPP` and `Tutorial_Idle`. No MetaHuman assets exist. |
| Audio | **Not implemented**: no Sound Cues, MetaSounds or audio assets exist in the project yet. |
| Tamil text | Rendered through `F_Tamil` (imported from the system Nirmala face). |
| Runtime flow | Verified in PIE: opening → six-character reveal with captions → end title → title card → main menu. See §13. |
| Menu navigation | `CHARACTERS` is bound to open `WBP_CharacterGallery`; `Quit` has an event stub with no body; `Continue`, `New Journey`, `Settings` are inert. There is no gameplay to start. |
| Dialogue | Written in `DIALOGUE/INTRO_DIALOGUE.md`; **not implemented** as voice or subtitles. On screen, characters get name/role captions only. |
| Automated tests | No project-specific tests exist. The only automation tests discoverable in the editor are the MCP plugin's own unit tests (49 of them), which do not exercise this project. |

## 12. Document map

| File | Contents |
| --- | --- |
| `GAME_STORY_BIBLE.md` | This file — premise, themes, canon rules, ledger. |
| `WORLD_LORE.md` | The six regions, the water logic, Pasumai Thadam, material culture. |
| `MAIN_PLOT.md` | Beat-by-beat plot, the theft, the six-region chain, three endings. |
| `CHARACTER_ROSTER.md` | Seven characters: roles, regions, animation/audio baselines, assets. |
| `CHARACTER_RELATIONSHIPS.md` | Who knows whom, trust graph, scene-level chemistry. |
| `CINEMATIC_SCRIPT.md` | Shot list and timing of the implemented opening cinematic. |
| `DIALOGUE/INTRO_DIALOGUE.md` | Bilingual intro dialogue and caption text, line by line. |

## 13. Verification record (how each claim was checked)

Verification was done in the running editor through its MCP tooling and by reading saved assets, not
by inspection of source alone. The distinction matters: an asset that only exists in memory is lost,
so every asset named in this document was saved to disk and re-read afterwards.

| Claim | How it was verified | Result |
| --- | --- | --- |
| Map is the startup map | `Config/DefaultEngine.ini` sets `GameDefaultMap` / `EditorStartupMap` to `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds` | Pass |
| Stage exists | Level loaded, 33 actors returned: stage geometry, sun/skylight/sky atmosphere/volumetric fog/2 rim spots, 4 cine cameras, 3 title text actors, 7 `CHAR_*`, 3 `DIR_*`, 1 player start | Pass |
| Sequences exist and run at 24 fps | Each sequence loaded; display rate 24/1; playback ranges 120 / 200 / 140 frames | Pass |
| Camera cuts point at the right cameras | `camera_binding_id.guid` compared to each camera's binding id by export text, per sequence | Pass (3/3 match) |
| Characters have a compatible mesh and an animation | Each `CHAR_*` skeletal mesh component read back: `TutorialTPP` on `TutorialTPP_Skeleton` with `Tutorial_Idle` | Pass (placeholder art) |
| Captions appear per character | Slate text present for ARUN, MURUGAN, VELU, SELVAM, MEENAKSHI, FOREST GUIDE, KANNAN and for all seven Tamil names | Pass (7/7, both languages) |
| Flow order is opening → reveal → end title → title card → menu | PIE with timestamped polling: captions present first (≈9.7 s), title card at ≈21.8 s, main menu at ≈27.7 s; menu absent during the reveal. PIE startup and polling resolution add ~2–3 s to the designed times (19.6 s / 24.6 s) | Pass |
| No duplicate driver runs the flow | `BP_TitleSequence` was placed in the map *and* implemented BeginPlay, which raised the main menu over the reveal. Its BeginPlay nodes were deleted; graph re-read confirms only `ShowTitle`, `ShowMainMenu`, and engine stubs remain | Fixed and re-verified |
| Blueprints compile without errors | `BlueprintEditorLibrary.compile_blueprint` on all six blueprints, then `LogBlueprint` filtered for `rror` | Pass (no errors) |
| Blueprint references resolve | Every widget path used by `BP_OpeningCinematic` and `WBP_MainMenu` resolves; a widget whose asset name changed (`FORESTGUIDE` → `FOREST GUIDE`) was corrected and re-saved | Pass |
| Tamil font is wired | Every Tamil text block carries `fontObject = /Game/TheWhisperingWilds/UI/F_Tamil`; log filtered for `missing glyph` | No warnings (visual glyph shape **not** confirmed — see limits) |
| Menu button opens the gallery | Read graph: `OnClicked(BTN_CharacterGallery)` creates and adds `WBP_CharacterGallery` at Z 30, compiles clean | Bound (click not simulated — see limits) |
| Assets are on disk | `Content/TheWhisperingWilds/**` listed after saves; `.uasset` sizes and timestamps match the rebuilt assets | Pass |

### Limits of this verification

1. **No visual inspection.** The agent could not view captured screenshots in this session, so
   composition, framing, text overlap and actual Tamil glyph shapes are unconfirmed. Screenshots
   exist in `C:\Users\mohan\AppData\Local\Temp\opencode\ww_*.png` for a human to check.
2. **A UMG click could not be simulated.** Game-viewport widgets are not exposed in the editor's
   Slate accessibility tree, so the `CHARACTERS` button is verified structurally (binding present,
   compiles, target widget complete) but not by clicking.
3. **No project-specific automated tests exist.** The editor's automation framework only lists the
   MCP plugin's unit tests, so there was nothing meaningful to run against this content.
4. **No audio to verify.** Nothing in the flow produces sound.
5. **Timing figures are wall-clock from PIE**, not frame-accurate capture; they are good to a few
   seconds and confirm order, not frame precision.

### Reproducing the check

```powershell
& "C:\Users\mohan\Epic Games\UE_5.8\Engine\Binaries\Win64\UnrealEditor.exe" `
  '"D:\TheWhisperingWilds\TheWhisperingWilds.uproject"' -ModelContextProtocolPort=8000
```

Then start PIE from the editor (or through MCP `StartPIE`), let it run 30 s, and watch the flow:
seven captions fill the left column, the title card holds, the main menu arrives.
