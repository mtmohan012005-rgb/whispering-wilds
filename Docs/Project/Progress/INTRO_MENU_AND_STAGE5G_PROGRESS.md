# The Whispering Wilds — Progress Report (Intro, Menus, World Selection & Stage 5G)

**Date:** `2026-12-26`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-first, `D3D11 SM5`)
**Branch:** `main`
**Reports:** [`INTRO_MENU_UI_WORLD_VERIFICATION.md`](INTRO_MENU_UI_WORLD_VERIFICATION.md) · [`../World/Stage5G/STAGE5G_FINAL_VERIFICATION.md`](../../World/Stage5G/STAGE5G_FINAL_VERIFICATION.md)

---

## 1. Milestone Status

| Phase | Commit / Status | Key Outcome |
| --- | --- | --- |
| Stage 4–5F (`WG`, `ANM`, `KHL`, `PCM`, `KAL`, `JVD`) | Committed (`a5e82bb`..`9c5786f4`) | `6` playable Tamil Nadu hill regions + Stage 4 Nilgiris prototype intact. |
| Stage 5G C1–C2 (Shevaroy terrain) | Committed (`89c5d7e5`) | `L_TN_ShevaroyHills` (`20.160 km`, `64` proxies, `64` HLODs) preserved. |
| Intro / Main Menu / Settings / Region Select | Committed (`2baca6cc`) | Live E2E PIE Tests A–H, K1, K2 **PASS (`0` UI/BP errors)**; `4` live bugs fixed. |
| **Stage 5G C3–C6 (Shevaroy Hills Playable)** | **VERIFIED — COMMITTING** | `16/16` PCG volumes (`116,678` instances), `11` road/stream OBJs, `9` lakes, `6` bridges, Kiliyur Falls ribbon, `14` bilingual POIs, `7` habitats, `7` NavMesh volumes, sky/weather directors, `T_SHV_WorldMap_Atlas`, live launch from `WBP_WorldRegionSelect` (`MAP CHECK: 0/0`, `NEW_UI_OR_BP_ERRORS=0`). |
| **Next Regional Checkpoint (`Stage 5H`)** | Planned | **`TN_AGASTHYAMALAI`** (`8.6180° N, 77.2460° E`, DEM already sourced). |

---

## 2. Preserved Items & Known Issues

- `Docs/Development/Stage3/*.md` (`4` untracked files) preserved untouched and excluded from all commits.
- `EditorStartupMap` & `GameDefaultMap` stay `L_WhisperingWilds`; `DefaultGraphicsRHI=DefaultGraphicsRHI_DX11`; `BTN_FastTravelLocked` stays disabled.
- `origin` remote typo (`https://github.commtmohan012005-rgb/whispering-wilds.git`) untouched; zero pushes performed.
- Known issues: UE 5.8 `LoadGameFromSlot` non-`GVAS` corrupt-header assertion (needs small C++ magic-byte check), `F_Tamil` temp source path, `bAudioPending = true` voices/music, `TutorialTPP` mannequins, `LS_OpeningCinematic` white-on-white title contrast, `WBP_WorldRegionSelect` thumbnail size/`IMG_Thumb_SHV`, `WBP_WorldMap` 7th Shevaroy branch, and clean-RAM FPS benchmark for Shevaroy Hills.
