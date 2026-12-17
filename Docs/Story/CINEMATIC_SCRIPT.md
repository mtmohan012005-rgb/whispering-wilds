# CINEMATIC SCRIPT — OPENING SEQUENCE

**Build:** Unreal Engine 5.8, `D:\TheWhisperingWilds`
**Map:** `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds`
**Frame rate:** 24 fps (all three sequences)
**Total runtime:** 5.00 s + 8.33 s + 5.83 s = **19.16 s** of Sequencer, then a 5.0 s title card
**Driver:** `BP_OpeningCinematic` (placed as `DIR_Cinematic` in the map)

This document describes what is *actually implemented*, not an aspiration. Anything not yet in
the build is marked **[not implemented]**.

---

## 1. Runtime flow

```
BeginPlay
  └─ LS_OpeningCinematic                    0.0 – 5.0 s
       └─ timer 5.1 s → PlayReveal
            ├─ LS_SixCharacterReveal        5.1 – 13.43 s
            ├─ caption 0 … 6                5.43 / 6.31 / 7.18 / 8.06 / 8.93 / 9.81 / 10.68 s
            └─ timer 8.5 s → PlayEndTitle
                 ├─ LS_EndTitle             13.6 – 19.43 s
                 └─ timer 6.0 s → CinematicFinished
                      ├─ WBP_TitleScreen (title card, 5.0 s, Z 10)
                      ├─ bCinematicComplete = true
                      └─ timer 5.0 s → ShowMainMenu
                           ├─ WBP_MainMenu (Z 20)
                           ├─ ShowMouseCursor = true
                           └─ SetInputModeUIOnly
```

Caption timings are the reveal frames converted to seconds (`frame / 24`) measured from the start
of `PlayReveal`, which is the same instant `LS_SixCharacterReveal` starts.

`BP_TitleSequence` exists as a designer-callable alternative driver (`ShowTitle` →
`ShowMainMenu`) and is placed in the map as `DIR_TitleSequence`, but **it has no BeginPlay
override**, so only one driver runs. This was deliberate: the first build had both blueprints
starting on BeginPlay, which raised the main menu over the middle of the reveal.

---

## 2. Shot list

### Shot 1 — `LS_OpeningCinematic` (frames 0–120, 5.00 s)

| Property | Value |
| --- | --- |
| Camera | `CAM_Opening` (cine camera, FOV 28) |
| Camera actor transform | (0, −2600, 560), looking at (0, 200, 260) |
| Move | (0, −2900, 620) at frame 0 → (0, −2150, 505) at frame 120 |
| Fade | fade-in over 30 frames (1.25 s) |
| Set | Wide establishing view of the gopuram silhouette, ground plane, pillars, seven character marks |

**Action:** slow push-in over the empty stage while the title rises out of the dark.

**On-screen text (3D TextRenderActors in the world):**

- `TXT_TitleMain` — "THE WHISPERING WILDS" — visible from frame 18 (0.75 s)
- `TXT_TitleSub` — "KATTU VAZHI  ·  A Tamil Nadu Story" — visible from frame 38 (1.58 s)
- `TXT_EndTitle` — hidden for this shot

### Shot 2 — `LS_SixCharacterReveal` (frames 0–200, 8.33 s)

| Property | Value |
| --- | --- |
| Camera | `CAM_Reveal` (frames 0–8 & 165–200) + `CAM_Shot_Arun` .. `CAM_Shot_Kannan` (frames 8–165) |
| Camera transforms | `CAM_Reveal` drifts `(0, −1620, 300) → (0, −1180, 285)` with explicit rotation aiming at stage; each `CAM_Shot_*` frames torso-to-head at `(cx+60, cy−430, 215)` aiming at `(cx+60, cy, 205)`, focal length `32 mm` |
| Fade | fade-in over 18 frames (0.75 s) |
| Set | Line of characters grounded upright (`z = 184`, `Mesh.relative_location.z = −88`, `yaw` facing `−Y` cameras) on `ENV_Stage` (`z = 96` top), gopuram behind, rim lights left and right |

**Action:** cuts from `CAM_Reveal` into individual portrait cameras left-to-right as each character becomes visible (`bVisible = true`), holding each reveal frame while `CHAR_ForestGuide` loops `Tutorial_Walk_Fwd` and the other six stand in `Tutorial_Idle`, then cuts back to `CAM_Reveal` (`165–200`). Each reveal uses an in-place visibility key on the character's binding — no spawning, so the cast stays
stable for future animation tracks.

| Frame | Time (local) | Character | Caption panel |
| --- | --- | --- | --- |
| 8 | 0.33 s | Arun | `WBP_Caption_Arun` |
| 29 | 1.21 s | Murugan | `WBP_Caption_Murugan` |
| 50 | 2.08 s | Velu | `WBP_Caption_Velu` |
| 71 | 2.96 s | Selvam | `WBP_Caption_Selvam` |
| 92 | 3.83 s | Meenakshi | `WBP_Caption_Meenakshi` |
| 113 | 4.71 s | Forest Guide | `WBP_Caption_ForestGuide` |
| 134 | 5.58 s | Kannan | `WBP_Caption_Kannan` |

**Caption design:** the seven caption widgets are added to the viewport once and stay, forming a
left-hand roll call (`x 1.2%–39.8%`, rows from 3% to 94% of screen height, 13% apart). Each panel
is a dark translucent border holding four lines: English name, Tamil name, English role, Tamil role.
This is a deliberate deviation from "one name at a time": the cast reads as a growing list, and the
seventh name lands last.

**Bilingual dialogue subtitles:** `BP_OpeningCinematic` spawns `WBP_DialogueSubtitle` during `LS_OpeningCinematic` and calls `SetLine(Speaker, LineEN, LineTA)` for the opening narration line and each character's reveal line from `DIALOGUE/INTRO_DIALOGUE.md`. Voice audio tracks are still **not** present (`bAudioPending = true`). `PlayEndTitle` removes `SubtitleWidget` and all seven `CaptionWidgets`, and `ShowMainMenu` removes `TitleWidget`.

### Shot 3 — `LS_EndTitle` (frames 0–140, 5.83 s)

| Property | Value |
| --- | --- |
| Camera | `CAM_EndTitle` (cine camera, FOV 22) |
| Camera actor transform | (0, −3000, 900), looking at (0, 400, 400) |
| Move | (0, −2700, 760) at frame 0 → (0, −2350, 900) at frame 140 |
| Fade | fade-out over 30 frames (1.25 s) at the end |
| Set | High wide shot of the full stage |

**On-screen text:** `TXT_EndTitle` — "THE JOURNEY BEGINS" — visible from frame 20 (0.83 s).

### Shot 4 — title card (2D, after Sequencer)

`WBP_TitleScreen` is added at Z 10 and holds for 5.0 s:

- `TXT_Title` — "THE WHISPERING WILDS" (Roboto, 58)
- `TXT_TitleTA` — "காட்டு வழி" (`Font_Tamil` `UFont` wrapping `F_Tamil`, 42)
- `TXT_Subtitle` — "A Tamil Nadu Story" (Roboto, 22)
- `TXT_Hint` — "THE JOURNEY BEGINS" (Roboto, 20)
- `TXT_HintTA` — "பயணம் தொடங்குகிறது" (`Font_Tamil` `UFont` wrapping `F_Tamil`, 18)

The hint previously read "PRESS ENTER TO BEGIN". That was false — nothing listened for Enter — so
it was changed to a statement.

### Shot 5 — main menu

`WBP_MainMenu` at Z 20, mouse cursor on, UI-only input. Header "THE WHISPERING WILDS" / "காட்டு
வழி", five bound buttons (`Continue` & `New Journey` -> `OpenLevel("L_TN_TestRegion_Nilgiris")`,
`Characters` -> `WBP_CharacterGallery` with `BTN_Back` (`BACK` / `திரும்பு`), `Settings` -> toggles `bEnglishOnly` visibility on all six Tamil menu labels, `Quit` -> `QuitGame`), footer
"Permanent appearance changes remaining: 5 / 5" and version "Unreal Engine 5.8 · v0.1".

---

## 3. Build notes (implemented assets)

| Asset | Role |
| --- | --- |
| `LS_OpeningCinematic` | Shot 1, camera cut bound to `CAM_Opening` |
| `LS_SixCharacterReveal` | Shot 2, 9 camera cuts (`CAM_Reveal` + `CAM_Shot_Arun`..`CAM_Shot_Kannan`), 7 character visibility tracks |
| `LS_EndTitle` | Shot 3, camera cut bound to `CAM_EndTitle` |
| `BP_OpeningCinematic` | Runtime driver (sequence players, `WBP_DialogueSubtitle`, caption/title cleanup) |
| `BP_CharacterRevealManager` | Cast data: `CastIds`, `CastFrames`, `CastTamilNames`, `CastRoles` |
| `BP_TitleSequence` | Optional title → menu driver (`ShowTitle`, `ShowMainMenu`) |
| `WBP_TitleScreen`, `WBP_MainMenu`, `WBP_CharacterGallery`, `WBP_DialogueSubtitle` | Bilingual UI (`Font_Tamil` `UFont` + Roboto) |
| `WBP_Caption_*` × 7 | Per-character bilingual name cards |

Sequences are played with `Sequencer|Player|CreateLevelSequencePlayer` using the asset path, so
there are no LevelSequenceActors in the map and no cross-actor binding to maintain. The camera cut
tracks still bind to the camera actors by binding GUID; all three were verified to match the
`CAM_*` binding ids.

## 4. What is not in the cinematic

- **No audio.** No Sound Cue, MetaSound, ambient bed or voice track exists in the project.
  `bAudioPending = true` on all seven character data assets.
- **No character art or authored animations beyond engine placeholders.** All seven actors use the
  engine mannequin `TutorialTPP` (`TutorialTPP_Skeleton`): `CHAR_ForestGuide` plays
  `Tutorial_Walk_Fwd` and the other six play `Tutorial_Idle`. The registry's per-character
  animations (`Emote_Wave`, `Talk`, `Fish`, `Farm`, `Walk`) remain to be authored for MetaHumans.
- **No facial performance, no Control Rig, no MetaHuman.** No MetaHuman assets exist in `Content/`.
- **No interactive skip.** The flow always runs to the end title card and main menu.

## 5. Editing the cinematic

1. Open `Content/TheWhisperingWilds/Maps/L_WhisperingWilds`.
2. Open a sequence in `Content/TheWhisperingWilds/Sequences/` and edit in Sequencer.
3. Keep reveal frames equal to `frame × 24` in `BP_OpeningCinematic`'s caption timers and in
   `BP_CharacterRevealManager.CastFrames`; the three lists are hand-synced today.
4. Recompile and save; PIE from the map to test.
