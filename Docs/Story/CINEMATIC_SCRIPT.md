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
| Camera | `CAM_Reveal` (cine camera, FOV 45) |
| Camera actor transform | (0, −1500, 300), looking at (0, 120, 150) |
| Move | (0, −1620, 300) at frame 0 → (0, −1180, 285) at frame 200 |
| Fade | fade-in over 18 frames (0.75 s) |
| Set | Line of characters on the raised stage, gopuram behind, rim lights left and right |

**Action:** the cast becomes visible one at a time, left to right, while the camera drifts in. Each
reveal is a visibility key on the character's binding in the sequence — no spawning, so the cast is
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

**Known limitation:** the captions are *name and role* cards. The spoken dialogue written in
`DIALOGUE/INTRO_DIALOGUE.md` is **not** displayed as subtitles and is **not** voiced — the project
has no audio assets. The caption text is the only dialogue-like text on screen.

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
- `TXT_TitleTA` — "காட்டு வழி" (F_Tamil, 42)
- `TXT_Subtitle` — "A Tamil Nadu Story" (Roboto, 22)
- `TXT_Hint` — "THE JOURNEY BEGINS" (Roboto, 20)
- `TXT_HintTA` — "பயணம் தொடங்குகிறது" (F_Tamil, 18)

The hint previously read "PRESS ENTER TO BEGIN". That was false — nothing listened for Enter — so
it was changed to a statement.

### Shot 5 — main menu

`WBP_MainMenu` at Z 20, mouse cursor on, UI-only input. Header "THE WHISPERING WILDS" / "காட்டு
வழி", five buttons (Continue, New Journey, Characters, Settings, Quit), footer
"Permanent appearance changes remaining: 5 / 5" and version "Unreal Engine 5.8 · v0.1".

---

## 3. Build notes (implemented assets)

| Asset | Role |
| --- | --- |
| `LS_OpeningCinematic` | Shot 1, camera cut bound to `CAM_Opening` |
| `LS_SixCharacterReveal` | Shot 2, camera cut bound to `CAM_Reveal`, 7 visibility tracks |
| `LS_EndTitle` | Shot 3, camera cut bound to `CAM_EndTitle` |
| `BP_OpeningCinematic` | Runtime driver (sequence players created by asset path) |
| `BP_CharacterRevealManager` | Cast data: `CastIds`, `CastFrames`, `CastTamilNames`, `CastRoles` |
| `BP_TitleSequence` | Optional title → menu driver (`ShowTitle`, `ShowMainMenu`) |
| `WBP_TitleScreen`, `WBP_MainMenu`, `WBP_CharacterGallery` | UI |
| `WBP_Caption_*` × 7 | Per-character bilingual name cards |

Sequences are played with `Sequencer|Player|CreateLevelSequencePlayer` using the asset path, so
there are no LevelSequenceActors in the map and no cross-actor binding to maintain. The camera cut
tracks still bind to the camera actors by binding GUID; all three were verified to match the
`CAM_*` binding ids.

## 4. What is not in the cinematic

- **No audio.** No Sound Cue, MetaSound, ambient bed or voice track exists in the project.
  `bAudioPending = true` on all seven character data assets.
- **No character animation beyond idle.** All seven actors use the engine mannequin
  `TutorialTPP` with `Tutorial_Idle`; the registry's per-character animation baselines
  (`Emote_Wave`, `Talk`, `Fish`, `Farm`, `Walk`) are documented but not authored.
- **No facial performance, no Control Rig, no MetaHuman.** No MetaHuman assets exist.
- **No dialogue subtitles.** See §2, Shot 2.
- **No interactive skip.** The flow always runs to the end.

## 5. Editing the cinematic

1. Open `Content/TheWhisperingWilds/Maps/L_WhisperingWilds`.
2. Open a sequence in `Content/TheWhisperingWilds/Sequences/` and edit in Sequencer.
3. Keep reveal frames equal to `frame × 24` in `BP_OpeningCinematic`'s caption timers and in
   `BP_CharacterRevealManager.CastFrames`; the three lists are hand-synced today.
4. Recompile and save; PIE from the map to test.
