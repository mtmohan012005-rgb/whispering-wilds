# The Whispering Wilds — Progress Report (Intro, Menus, World Selection & Stage 5G)

**Date:** `2026-12-26`
**Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-first, `D3D11 SM5`)
**Branch:** `main`
**Parent Commit:** `8774e14817e6de7d0e9a5d1179b345d372d0dc0f` (built on `89c5d7e5` Stage 5G C1–C2 terrain foundation)
**Detailed Verification Report:** [`INTRO_MENU_UI_WORLD_VERIFICATION.md`](INTRO_MENU_UI_WORLD_VERIFICATION.md)

---

## 1. Milestone Status

| Phase | Status | Key Outcome |
| --- | --- | --- |
| Stage 5G C1–C2 (Shevaroy terrain) | **COMMITTED (`89c5d7e5`)** | `L_TN_ShevaroyHills` (`20.160 km × 20.160 km`, `64` proxies, `64` HLODs) preserved intact. |
| Intro / Main Menu / Settings / Region Select | **VERIFIED & READY TO COMMIT** | Live E2E PIE Tests A–H, K1, K2 **PASS (`0` UI/BP errors)**; `4` live bugs fixed (`is_focusable`, `ReplayFromMenu` re-attach, `ClearCaptionsOnly`, `WBP_SkipPrompt` top-right). |
| Stage 5G C4 Data & Mesh Prep | **ON DISK (`8774e148`)** | `shevaroy_osm_extract.json`, `shevaroy_hydro_roads.json`, `11` terrain-conforming OBJ network meshes (`225,624` tris). |
| Stage 5G C3 (Shevaroy Vegetation & PCG) | **NEXT** | Adapt `build_javadi_pcg.py` → `build_shevaroy_pcg.py` (`8` graphs, `16` focused volumes, `Nanite=False`, `>= 32 FPS` clean-RAM benchmark). |
| Stage 5G C4 (Import & Place Hydro/Roads) | Pending C3 | Import `11` OBJ network meshes + `Yercaud Lake`, `Killiyur Falls`, `6` OSM bridge crossings. |
| Stage 5G C5 (Settlements, POIs, Nav, Wildlife) | Pending C4 | Yercaud hub, Lady's Seat, Pagoda Point, Karadiyur, Servarayan Temple approach, Nagalur/Kuppanur, `NavMeshBoundsVolume`s, bilingual POIs. |
| Stage 5G C6 (Sky/Weather, Atlas, World Map) | Pending C5 | `T_SHV_WorldMap_Atlas`, resize `WBP_WorldRegionSelect` atlas thumbnail, enable `TN_SHEVAROY`, update `WBP_WorldMap`, regression check & commit. |

---

## 2. Preserved Items & Disclosures

- `Docs/Development/Stage3/*.md` (`4` untracked files) preserved untouched and excluded from commits.
- `EditorStartupMap` & `GameDefaultMap` stay `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds`; `DefaultGraphicsRHI=DefaultGraphicsRHI_DX11`.
- `BTN_FastTravelLocked` stays disabled.
- `origin` remote typo (`https://github.commtmohan012005-rgb/whispering-wilds.git`) untouched; zero pushes performed.
- Known issues documented in [`INTRO_MENU_UI_WORLD_VERIFICATION.md`](INTRO_MENU_UI_WORLD_VERIFICATION.md#5-known-issues--honest-disclosures).
