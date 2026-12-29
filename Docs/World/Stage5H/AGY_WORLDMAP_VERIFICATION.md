# Stage 5H — Checkpoint 5 World Map & Regional Atlas Verification
## `TN_AGASTHYAMALAI_KMTR` — `T_AGY_WorldMap_Atlas` & `WBP_WorldMap` Integration

- **Project:** `D:\TheWhisperingWilds` (Unreal Engine `5.8.4`, Blueprint-first, `"Modules": []`)
- **Branch / HEAD:** `stage5h-agasthyamalai` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (**local-only, uncommitted, not pushed**)
- **Companion Report:** [STAGE5H_WEATHER_DAYNIGHT_VERIFICATION.md](file:///D:/TheWhisperingWilds/Docs/World/Stage5H/STAGE5H_WEATHER_DAYNIGHT_VERIFICATION.md)
- **Playability Status:** `TN_AGASTHYAMALAI_KMTR` is **NOT** added to `DA_WorldRegionRegistry`, `WBP_WorldRegionSelect`, or `BP_TWW_GameInstance`. Fast travel remains **DISABLED**.

## 1. Regional Atlas Asset (`T_AGY_WorldMap_Atlas`)

- **Generator Script:** [build_agasthyamalai_world_map_atlas.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/build_agasthyamalai_world_map_atlas.py)
- **Source PNG:** [T_AGY_WorldMap_Atlas.png](file:///D:/TheWhisperingWilds/WorldData/Derived/T_AGY_WorldMap_Atlas.png) (`1,386,995` B, `1400 × 920` RGBA/RGB PNG)
- **SHA-256:** `8ECA134C279F800E947BE2737543B759EFE7B4BF6AEF81199FE5DB6459654FAA`
- **Unreal Asset:** `/Game/TheWhisperingWilds/UI/T_AGY_WorldMap_Atlas` (`1400 × 920`, `TC_EDITOR_ICON`, `sRGB=True`, `TMGS_NO_MIPMAPS`, saved via [import_c5_atlas_and_inspect_map.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/import_c5_atlas_and_inspect_map.py))
- **Unregistered Region DataAsset:** `/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai_KMTR` (`RegionId=TN_AGASTHYAMALAI_KMTR`, `ExtentKm=32.256`, `50.46–1,818.68 m`, saved — **NOT registered** in `DA_WorldRegionRegistry`).
- **Original 8 km Placeholder Preserved:** `/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai` (`RegionId=TN_AGASTHYAMALAI`, `ExtentKm=8.064`) verified **untouched**.
- **Visual Features:** Bilingual English + Windows Uniscribe Tamil (`Nirmala UI`), north arrow, `0–5–10 km` scale bar, `50–1,819 m` elevation ramp, Tamil Nadu state inset (`5A–5H`), hatched restricted zones (KMTR core, Manjolai/Upper Kodayar restoration, Kerala-permit peak), **zero Kani ancestral dwellings exposed**, ODbL + Copernicus DEM GLO-30 DSM attribution, and `STATUS: Stage 5H C5 Integration (Unplayable in Region Selector)` footer.

## 2. Coordinate Transform Math (`WBP_WorldMap`)

- **Map bounds (`L_TN_Agasthyamalai`):** `32.256 × 32.256 km` (`halfExt = 1,612,800.0 cm`, `span = 3,225,600.0 cm`).
- **Atlas active map box inside `1400 × 920`:** `x = 36..860 px`, `y = 52..876 px`.
- **`Map_Frame` canvas anchors:** `[0.08, 0.16] .. [0.68, 0.88]`.
- **Exact transform used in both `PIN_AGY_*` placement and `UpdatePlayerMarker`:**
  - $n_x = \mathrm{clamp}((X_{\mathrm{cm}} + 1{,}612{,}800) / 3{,}225{,}600,\ 0,\ 1)$
  - $n_y = \mathrm{clamp}((Y_{\mathrm{cm}} + 1{,}612{,}800) / 3{,}225{,}600,\ 0,\ 1)$
  - $a_x = 0.095429 + 0.353143 \cdot n_x$
  - $a_y = 0.200696 + 0.644870 \cdot n_y$
- **Z-Order Layering Fix (Zero Impact on Prior 6 Regions):**
  - During visual inspection of the first capture, `14` legacy Stage 5A–5F static Tamil Nadu inset pins (`z=4..5`) and `ROAD_CorridorLine` (`z=4`) rendered over `IMG_AgasthyamalaiAtlas` (`z=1`).
  - Fixed cleanly by raising `IMG_AgasthyamalaiAtlas` to **`z=6`**, all `14` `PIN_AGY_*` to **`z=8`**, and `PIN_PlayerMarker` to **`z=10`** (`saved: True, dirty: [0, 0]`, synced in [upgrade_stage5h_world_map.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/upgrade_stage5h_world_map.py)).
  - Because `IMG_AgasthyamalaiAtlas` is **`COLLAPSED`** on all 6 other regions (confirmed in `L_TN_ShevaroyHills` regression), legacy inset pins and prior branches (`WG`, `Anamalai`, `Kolli`, `Pachaimalai`, `Kalrayan`, `Javadi`) behave identically to before.

## 3. `WBP_WorldMap` Blueprint Wiring & Live PIE Test

- **Upgrade Script:** [upgrade_stage5h_world_map.py](file:///D:/TheWhisperingWilds/WorldData/Scripts/upgrade_stage5h_world_map.py)
- **Existing Branches Preserved (`6`):** `WG`, `Anamalai`, `Kolli`, `Pachaimalai`, `Kalrayan`, `Javadi` (`IMG_*Atlas` all present & `COLLAPSED` when Agasthyamalai active). *(Note: `Shevaroy` was not wired into `WBP_WorldMap` prior to C5 and was not altered.)*
- **Exec Chain Wiring (`13/13` links `True`):** `SetText -> agy -> ApplyAgasthyamalaiPins / jvd -> ApplyJavadiPins / kal -> ApplyKalrayanPins / pcm -> ApplyPachaimalaiPins / khl -> ApplyKolliPins / anm -> ApplyAnamalaiPins / ApplyWGPins`.
- **Compile & Validation:** `tot_errs=0`, `tot_warns=0`, `12/12` Unreal Content Validators passed, `saved=True`.
- **Live PIE Verification ([stage5h_c5_sky_weather_map_report.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c5_sky_weather_map_report.json)):**

| Check | Result | Measured Value |
|---|---|---|
| Open via Win32 `PostMessage(0x4D)` (`M`) | **NOT TESTED** *(fallback used)* | `opened_by_m=false` (Slate focus did not capture synthetic Win32 key); opened cleanly via `WorldMapController.ToggleWorldMap()` |
| Widget in viewport & clean close | **PASS** | `in_viewport=true`, `closed_cleanly=true` |
| Atlas branch isolation | **PASS** | `IMG_AgasthyamalaiAtlas=VISIBLE`; `IMG_Javadi/Kalrayan/Pachaimalai/Kolli/Anamalai=COLLAPSED` |
| `PIN_AGY_*` visibility | **PASS** | **`14 / 14`** `VISIBLE` |
| Fast travel disabled | **PASS** | `BTN_FastTravelLocked.bIsEnabled = false` |
| Player marker at Papanasam | **PASS** | `pm_papanasam=[0.2991, 0.3176]`, `X=4122, Y=-9181, Elev=85m \| Fast Travel Locked` |
| Player marker moved to Karaiyar Lookout | **PASS** | `pm_karaiyar=[0.2327, 0.4519]`, `X=-1940, Y=-2465, Elev=238m \| Fast Travel Locked` |

## 4. All `14` Agasthyamalai POI Markers & Access Classifications

Verified from [stage5h_c4_persistence_report.json](file:///D:/TheWhisperingWilds/WorldData/Derived/stage5h_c4_persistence_report.json) (`poi_bad=[]`, `kani_exposure_hits=[]`, all `RegionId=TN_AGASTHYAMALAI_KMTR`):

| Widget (`WBP_WorldMap`) | World Actor (`BP_WorldPOIMarker`) | English Name | Tamil Name (UTF-8) | World Pos (cm) | Elev (m) | Access / Classification |
|---|---|---|---|---|---:|---|
| `PIN_AGY_Papanasam` | `POI_AGY_Papanasam` | Papanasam Foothill Village | பாபநாசம் கிராமம் | `(412159, -918109)` | `82.2` | `[REAL]` `PUBLIC` (discovered) |
| `PIN_AGY_Checkpost` | `POI_AGY_Checkpost` | Papanasam Forest Checkpost | பாபநாசம் வனச் சோதனைச் சாவடி | `(398500, -923900)` | `86.9` | `[FICTIONAL]` `REGULATED_KMTR_CHECKPOST` |
| `PIN_AGY_Ambasamudram` | `POI_AGY_Ambasamudram` | Ambasamudram Gateway | அம்பாசமுத்திரம் | `(1293708, -817005)` | `70.8` | `[REAL]` `PUBLIC` (discovered) |
| `PIN_AGY_Vikramasingapuram` | `POI_AGY_Vikramasingapuram` | Vikramasingapuram | விக்கிரமசிங்கபுரம் | `(652507, -930803)` | `85.5` | `[REAL]` `PUBLIC` |
| `PIN_AGY_AgasthiyarFalls` | `POI_AGY_AgasthiyarFalls` | Agasthyar Falls | அகத்தியர் அருவி | `(373394, -818349)` | `108.4` | `[REAL]` `REGULATED_FOREST_ENTRY` |
| `PIN_AGY_ManimutharDam` | `POI_AGY_ManimutharDam` | Manimuthar Dam Overlook | மணிமுத்தாறு அணை காட்சி முனை | `(888500, -296500)` | `81.1` | `[REAL]` `REGULATED_FOREST_ENTRY` |
| `PIN_AGY_ManimutharFalls` | `POI_AGY_ManimutharFalls` | Manimuthar Waterfalls | மணிமுத்தாறு நீர் வீழ்ச்சி | `(905037, 120153)` | `118.6` | `[REAL]` `REGULATED_FOREST_ENTRY` |
| `PIN_AGY_MundanthuraiGate` | `POI_AGY_MundanthuraiGate` | Mundanthurai Sanctuary Gate | முண்டந்துறை சரணாலய நுழைவாயில் | `(169693, -550800)` | `212.9` | `[REAL]` `REGULATED_KMTR_CHECKPOST` |
| `PIN_AGY_KaraiyarDamView` | `POI_AGY_KaraiyarDamView` | Karaiyar Upper Dam Lookout | காரையாறு மேல் அணை காட்சி முனை | `(-194000, -246500)` | `233.7` | `[REAL]` `REGULATED_KMTR_CHECKPOST` |
| `PIN_AGY_Banatheertham` | `POI_AGY_Banatheertham` | Banatheertham Falls | பாணதீர்த்தம் அருவி | `(-234329, 34374)` | `283.2` | `[REAL]` `RESTRICTED_KMTR_CORE` / `RESTRICTED_NO_FAST_TRAVEL` |
| `PIN_AGY_ServalarValley` | `POI_AGY_ServalarValley` | Servalar Valley | சேர்வலாறு பள்ளத்தாக்கு | `(-422139, -719223)` | `244.0` | `[REAL]` `RESTRICTED_KMTR_CORE` / `RESTRICTED_NO_FAST_TRAVEL` |
| `PIN_AGY_UpperKodayar` | `POI_AGY_UpperKodayar` | Upper Kodayar Reservoir | மேல் கோதையாறு நீர்த்தேக்கம் | `(612005, 1374514)` | `1315.5` | `[REAL]` `RESTRICTED_KMTR_RESTORATION` / `RESTRICTED_NO_FAST_TRAVEL` |
| `PIN_AGY_ManjolaiCorridor` | `POI_AGY_ManjolaiCorridor` | Manjolai Corridor | மாஞ்சோலை மறுசீரமைப்பு மண்டலம் | `(838919, 661700)` | `944.7` | `[REAL]` `RESTRICTED_KMTR_RESTORATION` / `RESTRICTED_NO_FAST_TRAVEL` |
| `PIN_AGY_AgasthyamalaPeak` | `POI_AGY_AgasthyamalaPeak` | Agasthyamala Peak | அகத்தியமலைச் சிகரம் | `(-926482, 154804)` | `1816.3` | `[REAL]` `RESTRICTED_KERALA_PERMIT` / `RESTRICTED_NO_FAST_TRAVEL` |

## 5. Visually Inspected Atlas & World Map Screenshots (`3`)

1. [s5h_c5_10_regional_atlas.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_10_regional_atlas.png) (`1,386,995` B) — `1400 × 920` standalone bilingual regional atlas with Uniscribe Tamil text, scale bar, elevation bar, TN inset, restricted boxes, and attribution.
2. [s5h_c5_11_world_map_pois.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_11_world_map_pois.png) (`694,134` B) — Live PIE `WBP_WorldMap` (`z=6/8/10`) with **zero legacy pin overlap**, `14/14` `PIN_AGY_*` aligned, `[PLY] ARUN (YOU)` on Papanasam (`85 m`), and `FAST TRAVEL [LOCKED]`.
3. [s5h_c5_12_player_marker_restricted.png](file:///D:/TheWhisperingWilds/Docs/World/Screenshots/s5h_c5_12_player_marker_restricted.png) (`704,692` B) — Live PIE `WBP_WorldMap` after moving player to Karaiyar Upper Dam Lookout (`238 m`); marker accurately tracks south-west into the regulated zone while fast travel remains disabled.

## 6. Known Limitations & Non-Goals Preserved

- Shared `TXT_MapHeader` / `TXT_MapHeaderTA` / `TXT_MapLegend` remain the Stage 5F Tamil Nadu strings so the 6 earlier regions' chrome was not changed.
- Synthetic Win32 `M` keypress did not focus Slate EnhancedInput during headless automation (`opened_by_m=false`); interactive manual `M`-key test in focused PIE window can be confirmed in C6.
- `DA_WorldRegionRegistry`, `DA_Region_Agasthyamalai` (`8.064 km`), `WBP_WorldRegionSelect`, and `BP_TWW_GameInstance` were **not modified**.
- `Shevaroy` was not previously wired into `WBP_WorldMap` and was not added during C5.
- **No commit, no push, no playability enablement. Stopping cleanly after C5 for review before C6.**
