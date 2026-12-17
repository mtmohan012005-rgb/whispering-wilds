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
| Level | `L_WhisperingWilds` — built stage: ground, `ENV_Stage` pedestal (`z = 96` top), backdrop, gopuram tiers, pillars, lights, 3 master cine cameras + 7 `CAM_Shot_*` portrait cameras, 3 title/end-title text actors, 7 grounded upright `CHAR_*` actors (`z = 184`), 3 director actors. |
| Sequences | `LS_OpeningCinematic` (0–120), `LS_SixCharacterReveal` (0–200, 9 camera cuts), `LS_EndTitle` (0–140), all 24 fps, explicit rotation keys and verified `bVisible` tracks. |
| UI | `WBP_TitleScreen`, `WBP_MainMenu`, `WBP_CharacterGallery`, `WBP_DialogueSubtitle`, 7 × `WBP_Caption_*` — 11 UI widgets, all compiled and using `Font_Tamil` (`UFont`). |
| Blueprints | All 27 project Blueprints and WidgetBlueprints (`BP_OpeningCinematic`, `BP_CharacterRevealManager`, `BP_TitleSequence`, 7 `BP_Character_*`, 11 UI widgets, directors/data) compiled cleanly (`0` compile failures). |
| Character art | **Placeholder**: all seven use engine mannequin `TutorialTPP` on `TutorialTPP_Skeleton` (`Tutorial_Walk_Fwd` on `CHAR_ForestGuide`, `Tutorial_Idle` on the other six). No MetaHuman assets exist. |
| Audio | **Not implemented**: no Sound Cues, MetaSounds or audio assets exist in the project yet (`bAudioPending = true`). |
| Tamil text | Rendered crisply through `/Game/TheWhisperingWilds/UI/Font_Tamil` (`UFont` wrapping `F_Tamil`), visually verified in PIE across subtitles, captions, title screen, gallery, and main menu. |
| Runtime flow | Verified in PIE: opening (`WBP_DialogueSubtitle`) → seven-character reveal with portrait cuts, bilingual captions & subtitles → end title → title card → main menu (cleaning up subtitles/captions/title widgets on transition). See §13. |
| Menu navigation | `CHARACTERS` opens `WBP_CharacterGallery` (`BTN_Back` returns to menu); `SETTINGS` toggles `bEnglishOnly` collapsing/restoring all six Tamil menu labels; `CONTINUE` and `NEW JOURNEY` are bound to `OpenLevel("L_TN_TestRegion_Nilgiris")`; `QUIT` is bound to `QuitGame`. |
| Dialogue | Bilingual lines in `DIALOGUE/INTRO_DIALOGUE.md` are **implemented on screen** via `WBP_DialogueSubtitle`; voice recording remains **not implemented**. |
| Automated tests | `Project.Maps.PIE` discovered and executed via `AutomationTestToolset` in UE 5.8.4: `1/1` passed (`Success`, `0` errors). Project has no C++ `Source/` modules (`"Modules": []`); host lacks MSVC/Windows SDK so C++ compilation is not available/not verified. |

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
| Stage, actors & cameras grounded/oriented | Level inspected via Python RPC after fixes: `ENV_Stage` top at `z = 96`, 7 `CHAR_*` at `z = 184` (`Mesh.relative_location.z = −88`, `yaw` facing `−Y`), 7 portrait `CAM_Shot_*` framing upper body | Pass |
| Sequences exist, rotate cameras & control visibility | Loaded `LS_OpeningCinematic` (`11` bindings, `1` cut `[0..120]`), `LS_SixCharacterReveal` (`18` bindings, `9` cuts `[0..200]`), `LS_EndTitle` (`11` bindings, `1` cut `[0..140]`); verified camera-cut tracks & `bVisible` keys | Pass |
| Characters have compatible mesh, skeleton & animation | All 7 `CHAR_*` skeletal mesh components read back: `TutorialTPP` (`TutorialTPP_Skeleton`) paired with `Tutorial_Walk_Fwd` (`CHAR_ForestGuide`) or `Tutorial_Idle` (6 standing); `anim_skeleton_match = True` (7/7) | Pass (placeholder art) |
| Tamil glyphs, captions, subtitles, title & menu render cleanly | Visual PrintWindow captures in live PIE (`pw_01_opening` .. `pw_06_mainmenu`, `pw_nav_01` .. `pw_nav_04`) confirm legible Tamil script (`Font_Tamil` `UFont`), portrait framing, subtitle display, title card, and menu spacing | Pass (visual inspection) |
| Flow order is opening → reveal → end title → title card → menu | Live PIE run checked runtime state (`bCinematicComplete = True`, `bShowMouseCursor = True`, `captions_len = 0` cleaned up on transition) plus sequential PIE screenshots | Pass |
| Gallery & Settings interactive navigation | Live mouse clicks simulated on running PIE window: `CHARACTERS` opened `WBP_CharacterGallery`, `BACK` (`திரும்பு`) returned to `WBP_MainMenu`, `SETTINGS` toggled `bEnglishOnly` and collapsed all 6 Tamil labels | Pass (`Continue`/`New Journey`/`Quit` structurally compiled, not clicked to preserve PIE session) |
| Blueprints compile without errors | `BlueprintEditorLibrary.compile_blueprint` across all 27 project Blueprints & WidgetBlueprints under `/Game/TheWhisperingWilds`; `0` failures, `dirty_content_after = 0` | Pass (27/27) |
| PIE runtime log clean | Audited last 1,200 lines of `Saved/Logs/TheWhisperingWilds.log` covering live PIE sessions: `0` `Accessed None`, `Blueprint Runtime Error`, `LastResort`, or `missing glyph` entries | Pass |
| Unreal Automation Test | Ran `Project.Maps.PIE` via `AutomationTestToolset`: `1/1` passed (`Success`, `0` errors, `13.97 s`) | Pass (1/1; 31 other discovered plugin/engine tests not project-specific) |
| C++ module compilation | Inspected `.uproject` (`"Modules": []`) and checked host build tools (`Saved/Logs/AutoSDKInfo.txt` shows `Win64 INVALID 10.0.22621.0`, no MSVC/Windows SDK) | **Not possible / Not verified** (Blueprint-only project; no compiler toolchain on host) |

### Remaining gaps & limits

1. **No C++ toolchain on host:** `.uproject` currently declares `"Modules": []` (Blueprint-only) and no MSVC / Windows SDK is installed (`AutoSDKInfo.txt`), so C++ compilation could not be performed.
2. **Placeholder art & animations:** No MetaHumans, custom Control Rigs, or custom `Emote_Wave`/`Talk`/`Fish`/`Farm`/`Walk` animations exist (`TutorialTPP` placeholder only).
3. **No audio assets:** Voice lines and `sfx_*` specifications exist in docs/`DA_*` only (`bAudioPending = true`).
4. **Menu `Continue` / `New Journey` / `Quit` level transition:** Event graphs are compiled and wired (`OpenLevel("L_TN_TestRegion_Nilgiris")`, `QuitGame`), verified structurally/on compile rather than triggered via mouse click so the PIE validation loop remained in `L_WhisperingWilds`.

### Reproducing the check

```powershell
& "C:\Users\mohan\Epic Games\UE_5.8\Engine\Binaries\Win64\UnrealEditor.exe" `
  '"D:\TheWhisperingWilds\TheWhisperingWilds.uproject"' -ModelContextProtocolPort=8000
```

Then start PIE from the editor (or through MCP `StartPIE`), let it run 30 s, and watch the flow:
seven captions fill the left column, the title card holds, the main menu arrives.
