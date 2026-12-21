# Stage 5G Checkpoint 1 — Verification Summary (`Shevaroy Hills`)

**Date:** `2026-12-21`
**Project:** `D:\TheWhisperingWilds` (`Unreal Engine 5.8.4`)
**Branch:** `stage5g-shevaroy-hills` (Parent commit: **`9c5786f461b709b180cdab7f273c8981efb2a0aa`**)
**Git State:** **UNCOMMITTED — stopped for Checkpoint 1 review** (zero Unreal assets created, no landscape import, no remote, no push).
**Overall Status:** **PASSED**

---

## 1. Checkpoint 1 Verification Matrix

| Check | Expected | Observed | Result |
| --- | --- | --- | --- |
| Branch & Parent Commit | `stage5g-shevaroy-hills` from `9c5786f4` | `stage5g-shevaroy-hills` at `9c5786f461b709b180cdab7f273c8981efb2a0aa` | PASS |
| Previous Commits / Remote | Untouched, no remote | `git remote -v` empty; no amendments | PASS |
| Source DEM Reused (No Redownload) | `N11_00_E078_00` verified | `44,046,827` B, `SHA256 = DCC1E8C6...7692A`, `EPSG:4326`, `EGM2008`, `3600×3600` | PASS |
| Approved `20.160 km` Window | Inside tile, Manjavadi excluded | `11.703839°–11.886161° N`, `78.127497°–78.312503° E`, `0` masked / `0` NaN | PASS |
| Preset Isolation | Append `TN_SHEVAROY` only | `8` presets total; all `7` prior presets untouched | PASS |
| Scratch-First + Official Match | Identical checksums & lossless RGBA | `I;16 uint16 (2017×2017)`, `LOSSLESS_MATCH=True`, `B=0`, `A=255`, matching SHA-256s | PASS |
| Horizontal / Vertical Transform | `10 m/quad`, exact Z mapping | `scale_xy=1000.0`, `scale_z=261.096`, `actor_location_z_m=973.491`, `0.0204 m` precision | PASS |
| Visual Hillshade & OSM Check | Ridges, plateau, `SH-188`, Killiyur | Verified visually; zero seams, `SH-188` hairpins & `Kiliyur Falls` gorge align | PASS |
| Key Landmark Verification | Resolve conflicts, flag unknowns | `Yercaud Lake` (`rel/3458277`), `Kiliyur Falls` (`n/6881503985`), `SH-188`, `Lady's Seat`, `Pagoda Point`, `Anna Park`, `Kuppanur`, `Nagalur PHC`, `Orchidarium` resolved; `Kaveri Peak` unregistered | PASS |
| No Premature UE Assets / Maps | `0` `.uasset`/`.umap` touched | `0` Unreal assets created/modified; UE closed | PASS |
| Preserved Untracked Files | `102` legacy/pycache untouched | All `102` preserved (`96` legacy + `6` `__pycache__/*.pyc`) | PASS |

---

## 2. Storage, RAM, Pagefile & Stage 5G Footprint Budget

| Resource | Measured Value |
| --- | --- |
| `D:` (`exFAT`, `Healthy`) | **`43.24 GB` free** / `114.60 GB` |
| `C:` (`NTFS`, `Healthy`) | **`58.53 GB` free** / `236.87 GB` |
| Host RAM | `7,931.4 MB` total, `1,908.0 MB` free at Checkpoint 1 snapshot |
| Pagefile (`C:\pagefile.sys`) | `14,848 MB` allocated (`93 MB` current, `1,548 MB` peak) |
| Existing `Content/` Size | **`0.78 GiB`** |
| Existing `.git/lfs/objects/` Size | **`1.34 GiB`** |
| Checkpoint 1 New Outputs | `12,566,785` B (~`11.98 MiB` across `3` PNGs + `1` JSON) |
| Estimated Full Stage 5G Footprint | `~0.18–0.30 GiB` (well within `43.24 GB` free on `D:`) |

---

## 3. Exact Checkpoint 1 Changed/New Files (Uncommitted for Review)

- **Modified tracked (`1`):** `WorldData/Scripts/build_region_heightmap.py` (appended `TN_SHEVAROY` preset)
- **New `WorldData/Derived/` (`4`):**
  - `Shevaroy_EasternGhats_20km_2017x2017_height16.png` (`5,126,250` B, LFS)
  - `Shevaroy_EasternGhats_20km_2017x2017_packed_rgba.png` (`5,877,781` B, LFS)
  - `Shevaroy_EasternGhats_20km_2017x2017_hillshade.png` (`1,559,544` B, LFS)
  - `Shevaroy_EasternGhats_20km_2017x2017_metadata.json` (`3,210` B)
- **New `Docs/World/Stage5G/` (`5`):**
  - `STAGE5G_SHEVAROY_AUDIT.md` (from pre-implementation audit)
  - `STAGE5G_DEM_VALIDATION.md`
  - `SHEVAROY_GEOGRAPHIC_MANIFEST.md`
  - `SHEVAROY_TERRAIN_DESIGN.md`
  - `STAGE5G_CHECKPOINT1_VERIFICATION.md`
- **Excluded & Preserved (`102`):** `96` legacy untracked files + `6` `WorldData/Scripts/__pycache__/*.pyc`.

### Remaining Uncertainties Before Checkpoint 4/5
- Exact OSM polygons/nodes for `Botanical Garden` (`11.8006, 78.2144` vs `BSI Orchidarium` `11.77479, 78.20970`), `Servarayan Temple`, `Solaikaradu`, `Karadiyur View Point`, `Kottachedu`, `Bear's Cave`, and `Kaveri Peak` (kept unregistered).
- Named river centerlines (`Thirumanimutharu`, `Vaniyar`, `Vashishta Nadi`) pending full Overpass waterway query in Checkpoint 4 (no DEM flow line claimed as a named river).

---

## Companion Stage 5G Reports
- [STAGE5G_SHEVAROY_AUDIT.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5G/STAGE5G_SHEVAROY_AUDIT.md)
- [STAGE5G_DEM_VALIDATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5G/STAGE5G_DEM_VALIDATION.md)
- [SHEVAROY_GEOGRAPHIC_MANIFEST.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5G/SHEVAROY_GEOGRAPHIC_MANIFEST.md)
- [SHEVAROY_TERRAIN_DESIGN.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5G/SHEVAROY_TERRAIN_DESIGN.md)
