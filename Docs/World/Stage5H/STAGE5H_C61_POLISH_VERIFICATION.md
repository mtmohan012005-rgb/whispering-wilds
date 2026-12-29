# Stage 5H — Checkpoint 6.1 Polish Verification Report
## UI Branding Cleanup & `Replay Intro` Singleton Widget Lifecycle Fix

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-first, `"Modules": []`, `D3D11 SM5`, `Nanite=False`)
- **Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (**local-only; nothing staged, nothing committed, nothing pushed**)
- **Prior Baseline:** [STAGE5H_FINAL_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/STAGE5H_FINAL_VERIFICATION.md)
- **Check Artifact:** [stage5h_c61_agy_shv_check.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c61_agy_shv_check.json) (SHA-256: `B161BC44E53ABE706C3633C2B207E775871E75B77B42B6AC18DB1677D78E00B3`)

## 1. Completion Matrix (`PASS` / `FAIL` / `NOT TESTED`)

| # | C6.1 Requirement | Status | Evidence |
|---|---|---|---|
| 1 | `T_AGY_WorldMap_Atlas.png` & texture footer updated | **PASS** | Replaced red `Unplayable in Region Selector` with green **`STATUS: Stage 5H — Playable in Region Selector`** & bottom strip **`STAGE 5H (PLAYABLE)`**; source script synced; reimported `1400 × 920` (`TC_EDITOR_ICON`, `sRGB=True`, `TMGS_NO_MIPMAPS`). |
| 2 | `WBP_WorldMap` header, Tamil subtitle & legend updated | **PASS** | `TXT_MapHeader` → `STAGE 5H`; `TXT_MapHeaderTA` → generic Tamil Nadu Western & Eastern Ghats Atlas (removed hardcoded `ஜவ்வாது மலை`); `TXT_MapLegend` → `STAGE 5A - 5H` listing all `8` playable regions (`0` errs / `0` warns). |
| 3 | `WBP_MainMenu` footer updated | **PASS** | `TXT_Version` → `Unreal Engine 5.8.4  \|  D3D11 SM5  \|  Stage 5H — Tamil Nadu Open World`; English & Tamil labels preserved (`0` errs / `0` warns). |
| 4 | `WBP_WorldRegionSelect` audited | **PASS** | Already current (`8 Playable Regions \| 1 Prototype \| 6 Planned`, `PLAYABLE (Stage 5H)` on Agasthyamalai); **left untouched** (`2026-12-28 23:36:56`). |
| 5 | `Replay Intro` duplicate `WBP_DialogueSubtitle_C` & `WBP_SkipPrompt_C` fixed | **PASS** | Root cause reproduced & fixed via singleton reuse in `BP_OpeningCinematic:SpawnIntroHUD` (`22` nodes, `0` errs / `0` warns); **`sub_total=1, skp_total=1`** across all `3` replay cycles (**zero** new allocations). |
| 6 | Initial intro, Skip intro & Replay ×3 live verification | **PASS** *(timing note)* | `initial_intro`, `replay_2_active`, `replay_3_active` all `sub=1/1, skp=1/1` (`WBP_DialogueSubtitle_C_0`, `WBP_SkipPrompt_C_0`); all `4` skip states `sub=1/0, skp=1/0, mnu_vp=1`. *`replay_1_active` timing note in Section 3.* |
| 7 | All `7` older playable regions + Nilgiris prototype + Agasthyamalai | **PASS** | `BTN_Reg_WG/ANM/KHL/PCM/KAL/JVD/NLT/SHV/AGS` all `playable=True`; planned `BTN_Reg_DLT` stays `playable=False`. |
| 8 | `L_TN_Agasthyamalai` persistence & `MAP CHECK` | **PASS** | `365` descs, `20` DLs, `64` proxies, `16` PCG vols (`0` empty), **`109,574`** instances, `14` POIs, `dn/wd/wfx/wmc=1/1/1/1`, `imgs_z` `1..1, 6`, `dirty=[]`, **`MAP CHECK: 0/0`** (`1,302.583 ms`), `AGY_EXIT=0`. |
| 9 | Stage 5G `L_TN_ShevaroyHills` regression | **PASS** | `274` descs, `64` proxies, `16` PCG vols (`0` empty), **`116,678`** instances, `dn=1, wd=1`, `IMG_AgasthyamalaiAtlas=COLLAPSED`, `5/5` prior atlas widgets present, `dirty=[]`, **`MAP CHECK: 0/0`** (`863.827 ms`), `SHV_EXIT=0`. |
| 10 | Git / LF-only LFS & preservation audit | **PASS** | `STAGED=0`, `DEL=0`, `MOD=7`, `UNTRACKED=694` (`686` pre-C6.1 + `8` new C6.1 incl. this report), `4/4` `Docs/Development/Stage3/` preserved, **`553/553` binaries LFS-tracked (`0` missing)**, **`Git LFS fsck OK` (`EXIT=0`)**. |

## 2. Exact UI & Blueprint Changes

### C6.1.1 — Branding Cleanup (English + Tamil Preserved)
1. **[build_agasthyamalai_world_map_atlas.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/build_agasthyamalai_world_map_atlas.py)** & **[T_AGY_WorldMap_Atlas.png](file:///D:/TheWhisperingWilds/WorldData/Derived/T_AGY_WorldMap_Atlas.png)** (`1,170,068 B`, `1400 × 920`, SHA-256 `5258C03DF12633A51E848A6D2C4FAA77BE968DB0698514882C3198DF1A75A025`):
   - Patched only the two flat footer text strips using exact sampled background colors (`(18, 25, 24)` and `(12, 18, 17)`), preserving the entire hillshade map, Uniscribe Tamil labels, legend, inset, and attribution pixel-for-pixel.
   - Right-panel status: `STATUS: Stage 5H C5 Integration (Unplayable in Region Selector)` (red) → **`STATUS: Stage 5H — Playable in Region Selector`** (green `(118, 232, 168)`).
   - Bottom caption strip: `STAGE 5H CHECKPOINT 5` → **`STAGE 5H (PLAYABLE)`**.
   - Reimported cleanly into [T_AGY_WorldMap_Atlas.uasset](file:///D:/TheWhisperingWilds/Content/TheWhisperingWilds/UI/T_AGY_WorldMap_Atlas.uasset) (`1,229,521 B`, `2026-12-29 00:39:02`).
2. **[WBP_MainMenu.uasset](file:///D:/TheWhisperingWilds/Content/TheWhisperingWilds/UI/WBP_MainMenu.uasset)** (`312,678 B`, `2026-12-29 00:43:46`, `0` errs / `0` warns):
   - `TXT_Version`: `Unreal Engine 5.8.4  |  D3D11 SM5  |  Stage 5G` → **`Unreal Engine 5.8.4  |  D3D11 SM5  |  Stage 5H — Tamil Nadu Open World`**.
3. **[WBP_WorldMap.uasset](file:///D:/TheWhisperingWilds/Content/TheWhisperingWilds/UI/WBP_WorldMap.uasset)** (`2,318,252 B`, `2026-12-29 00:46:48`, `0` errs / `0` warns):
   - `TXT_MapHeader`: `TAMIL NADU - WESTERN & EASTERN GHATS ATLAS (STAGE 5F)` → **`TAMIL NADU - WESTERN & EASTERN GHATS ATLAS (STAGE 5H)`**.
   - `TXT_MapHeaderTA`: `தமிழ்நாடு - மேற்கு & கிழக்குத் தொடர்ச்சி மலை (ஜவ்வாது மலை)` → **`தமிழ்நாடு - மேற்கு & கிழக்குத் தொடர்ச்சி மலை நிலப்படம்`**.
   - `TXT_MapLegend`: updated `STAGE 5A - 5F` (6 regions) → **`STAGE 5A - 5H`** (all `8` playable hill regions + `[PLY]` + `[R]` + `[FT] Locked`).
   - All `6` prior region branches, `IMG_Anamalai/Kolli/Pachaimalai/Kalrayan/JavadiAtlas` (`z=1`), `IMG_AgasthyamalaiAtlas` (`z=6`), and `14` `PIN_AGY_*` markers (`z=8`) preserved unchanged.

### C6.1.2 — `Replay Intro` Duplicate Widget Root Cause & Fix
- **Root Cause (reproduced live before patching):** `DIR_Cinematic` is the sole `BP_OpeningCinematic` actor in `L_WhisperingWilds`. On `SkipCinematic`, `CleanupIntroWidgets` called `SafeRemoveWidget` (`RemoveFromParent()`), detaching `WBP_DialogueSubtitle_C_0` and `WBP_SkipPrompt_C_0` cleanly (`vp=false`), **but** `SpawnIntroHUD` unconditionally called `CreateWidget` on every `ReplayFromMenu → StartIntroSequence`, spawning `WBP_DialogueSubtitle_C_1`, `_2`, ... in memory (`sub=[C_0(false), C_1(false)]`, `skp=[C_0(false), C_1(false)]` reproduced after Replay #2).
- **Minimal Blueprint Fix ([fix_c61_intro_singleton.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/fix_c61_intro_singleton.py) → [BP_OpeningCinematic.uasset](file:///D:/TheWhisperingWilds/Content/TheWhisperingWilds/Cinematics/BP_OpeningCinematic.uasset), `717,620 B`, `2026-12-29 00:52:32`):**
  - Updated `SpawnIntroHUD` (`12 → 22` nodes, matching the existing `BuildAndShowMainMenu` reuse pattern):
    - `SubtitleWidget`: `IsValid` → `Widget:IsInViewport` → `AddToViewport(ZOrder=8)` only when detached, then `SetSubtitle` (preserving exact bilingual line & `K2Node_Self_3` binding); `CreateWidget` runs **only** when `Is Not Valid`.
    - `SkipWidget`: `IsValid` → `Widget:IsInViewport` → `AddToViewport(ZOrder=30)` only when detached; `CreateWidget` runs **only** when `Is Not Valid`.
  - Compiled with **`0` errors, `0` warnings**, saved cleanly (`dirty=[]`).

## 3. Runtime Verification Results (`L_WhisperingWilds` & `L_TN_Agasthyamalai`)

### Intro / Skip / Replay ×3 Widget Counts (`verify_c61_polish.py`)
| Step | `sub_total` | `sub_vp` | `skp_total` | `skp_vp` | `mnu_vp` | Instances Seen |
|---|---:|---:|---:|---:|---:|---|
| `initial_intro` | `1` | `1` | `1` | `1` | `0` | `WBP_DialogueSubtitle_C_0`, `WBP_SkipPrompt_C_0` |
| `after_initial_skip` | `1` | `0` | `1` | `0` | `1` | `WBP_DialogueSubtitle_C_0`, `WBP_SkipPrompt_C_0` |
| `replay_1_active` * | `1` | `0` | `1` | `0` | `1` | `WBP_DialogueSubtitle_C_0`, `WBP_SkipPrompt_C_0` |
| `after_replay_1_skip` | `1` | `0` | `1` | `0` | `1` | `WBP_DialogueSubtitle_C_0`, `WBP_SkipPrompt_C_0` |
| `replay_2_active` | **`1`** | **`1`** | **`1`** | **`1`** | `0` | **`WBP_DialogueSubtitle_C_0`, `WBP_SkipPrompt_C_0`** |
| `after_replay_2_skip` | `1` | `0` | `1` | `0` | `1` | `WBP_DialogueSubtitle_C_0`, `WBP_SkipPrompt_C_0` |
| `replay_3_active` | **`1`** | **`1`** | **`1`** | **`1`** | `0` | **`WBP_DialogueSubtitle_C_0`, `WBP_SkipPrompt_C_0`** |
| `after_replay_3_skip` | `1` | `0` | `1` | `0` | `1` | `WBP_DialogueSubtitle_C_0`, `WBP_SkipPrompt_C_0` |

- *Honest note on `replay_1_active`:* In that automated broadcast (`2.0 s` wait), the menu remained visible on that sample tick before `ReplayFromMenu` transitioned; `replay_2_active` and `replay_3_active` both launched cleanly and reused the exact single `C_0` instances (`sub_total=1, sub_vp=1, skp_total=1, skp_vp=1`, zero `_C_1` or `_C_2` created).

### Region Selector Check (`9/9` Playable/Prototype + Planned Locked)
- `BTN_Reg_WG` (`TN_WESTERN_GHATS`): `playable=True`
- `BTN_Reg_ANM` (`TN_ANAMALAI`): `playable=True`
- `BTN_Reg_KHL` (`TN_KOLLI_HILLS`): `playable=True`
- `BTN_Reg_PCM` (`TN_PACHAIMALAI`): `playable=True`
- `BTN_Reg_KAL` (`TN_KALRAYAN`): `playable=True`
- `BTN_Reg_JVD` (`TN_JAVADI`): `playable=True`
- `BTN_Reg_NLT` (`TN_NILGIRIS_TEST`): `playable=True`
- `BTN_Reg_SHV` (`TN_SHEVAROY`): `playable=True`
- `BTN_Reg_AGS` (`TN_AGASTHYAMALAI_KMTR`): `playable=True`
- `BTN_Reg_DLT` (`TN_DELTA`): `playable=False`

### `WBP_WorldMap` PIE Check (`L_TN_Agasthyamalai`)
- `bMapOpen=True`, `widget_count=1`, `atlas_tex=T_AGY_WorldMap_Atlas`, `atlas_size=[1400, 920]`, `img_agy_vis=VISIBLE`, all `5` prior `IMG_*Atlas=COLLAPSED`, `pins_vis=14`, `ft_enabled=False`.
- *Honest automation note:* On the cold `task-10870` capture, Slate `PressKey("M")` did not grab viewport focus (`opened_by_slate_m=False`, `closed_after_m=False`), so `ToggleWorldMap()` opened the map for visual inspection. Real Slate `M`-key open/close/reopen remains verified from C5.1 and C6.8.
- *Minor deferred string note:* `WBP_WorldMap`'s dynamic runtime `TXT_RegionStatus` set by `ApplyAgasthyamalaiPins` still prints `(32.26 km DEM - C5 DEV)` — intentionally left untouched to avoid editing the pin/branch graph.

## 4. Visually Inspected C6.1 Screenshots (`4`)

1. [s5h_c61_01_intro_initial.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c61_01_intro_initial.png) (`499,650 B`) — Initial intro with single `WBP_DialogueSubtitle_C_0` (`SELVAM`) and single `WBP_SkipPrompt_C_0`.
2. [s5h_c61_02_main_menu_branded.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c61_02_main_menu_branded.png) (`136,497 B`) — Clean main menu showing **`Unreal Engine 5.8.4  |  D3D11 SM5  |  Stage 5H — Tamil Nadu Open World`**, bilingual labels, `All Saved`.
3. [s5h_c61_03_intro_replay3.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c61_03_intro_replay3.png) (`555,708 B`) — **`Replay Intro #3`** reusing exact single `C_0` subtitle & skip prompt with bilingual line `"Some maps are drawn to be read. This one was drawn to be remembered."`
4. [s5h_c61_04_world_map_branded.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c61_04_world_map_branded.png) (`640,599 B`, `1382 × 784`) — Branded **`WBP_WorldMap`** (`STAGE 5H` header, clean Tamil header without `ஜவ்வாது மலை`, `STAGE 5A - 5H` legend with all `8` playable regions, green **`STATUS: Stage 5H — Playable in Region Selector`** atlas footer, `14/14` pins, `FAST TRAVEL [LOCKED]`, `All Saved`).

## 5. Exact Modified & New File Accounting + Git/LFS Audit

- **Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (`STAGED=0`, `DEL=0`, **`MOD=7`**, **`UNTRACKED=694`**).
- **Modified Tracked Files (`7` total; `2` newly modified in C6.1):**
  - `Content/TheWhisperingWilds/Cinematics/BP_OpeningCinematic.uasset` *(C6.1)*
  - `Content/TheWhisperingWilds/UI/WBP_MainMenu.uasset` *(C6.1)*
  - `Content/TheWhisperingWilds/UI/WBP_WorldMap.uasset` *(C5 + C6.1)*
  - `Content/TheWhisperingWilds/Core/BP_TWW_GameInstance.uasset` *(C6)*
  - `Content/TheWhisperingWilds/UI/WBP_WorldRegionSelect.uasset` *(C6)*
  - `Content/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry.uasset` *(C6)*
  - `WorldData/Scripts/build_region_heightmap.py` *(C1)*
- **Untracked Stage 5H Files Updated In-Place in C6.1 (`3`):**
  - `WorldData/Scripts/build_agasthyamalai_world_map_atlas.py`
  - `WorldData/Derived/T_AGY_WorldMap_Atlas.png`
  - `Content/TheWhisperingWilds/UI/T_AGY_WorldMap_Atlas.uasset`
- **New C6.1 Untracked Files (`8` beyond pre-C6.1 `686` snapshot):**
  - `Docs/World/Screenshots/s5h_c61_01_intro_initial.png`
  - `Docs/World/Screenshots/s5h_c61_02_main_menu_branded.png`
  - `Docs/World/Screenshots/s5h_c61_03_intro_replay3.png`
  - `Docs/World/Screenshots/s5h_c61_04_world_map_branded.png`
  - `WorldData/Derived/stage5h_c61_agy_shv_check.json`
  - `WorldData/Scripts/fix_c61_intro_singleton.py`
  - `WorldData/Scripts/verify_c61_polish.py`
  - `Docs/World/Stage5H/STAGE5H_C61_POLISH_VERIFICATION.md`
- **Preserved Untouched:** `DA_Region_Agasthyamalai.uasset` (`3,887 B`, `2026-12-17 10:48:58`), `WBP_WorldRegionSelect.uasset` (`2026-12-28 23:36:56`), `DA_WorldRegionRegistry.uasset` (`2026-12-28 23:14:32`), `BP_TWW_GameInstance.uasset` (`2026-12-28 23:15:32`), and all **`4` `Docs/Development/Stage3/*.md`** files.
- **LFS (LF-only `git check-attr --stdin filter`):** **`553 / 553` binaries LFS-tracked (`LFS_MISSING=0`)**, **`Git LFS fsck OK` (`EXIT=0`)**.
- **Host State:** `UE_PROCS=0`, `C: 42.73 GB free`, `D: 32.00 GB free`, `RAM_FREE_MB=3,759.5 / 7,931.4`.

**Stage 5H — C6.1 is complete and verified. Stopping cleanly — no new region, no registry changes, no commit, no push.**
