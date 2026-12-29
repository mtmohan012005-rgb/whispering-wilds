# Stage 5H Checkpoint 0 — Preflight Audit (`TN_AGASTHYAMALAI`)

**Date:** `2026-12-28`
**Audit Mode:** Strictly read-only on all project assets (zero `.uasset`/`.umap` edits, zero terrain/PCG/road/settlement creation, zero C++ changes, zero `unity/` touches, zero GitHub pushes)
**Project:** `D:\TheWhisperingWilds` (`TheWhisperingWilds.uproject`, Unreal Engine `5.8.4`, Blueprint-first, `"Modules": []`)
**Target Region:** `TN_AGASTHYAMALAI` — Agasthyamalai & Southern Western Ghats (`அகத்தியமலை மற்றும் தெற்கு மேற்குத் தொடர்ச்சி மலை`)
**Proposed Map (C1+):** `/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai` *(not created)*
**Proposed Asset Prefix:** `AGY` *(distinct from `WG`, `ANM`, `KHL`, `PCM`, `KAL`, `JVD`, `SHV`)*
**Verdict:** **`PASS — READY FOR C1 APPROVAL (WITH RECOMMENDED FOOTPRINT SHIFT)`** *(see Sections 2–3 & 7)*

---

## 1. Git, LFS, Unreal Baseline & System Audit

| Check | Expected | Observed | Result |
| --- | --- | --- | --- |
| Previous branch & `HEAD` | `main` with Stage 5G committed | `main` @ `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` | PASS |
| Latest commits | Stage 5G + milestone commits | `6b6cbd25` `Step 01: Archive Unity main to unity-legacy-archive and sync Unreal history to unreal-main (LFS local)`<br>`6341b801` `Step 00: Initialize Git milestone workflow, Unreal .gitignore, progress log and changelog`<br>`37ee8ac8` `Complete Stage 5G Shevaroy Hills open world expansion` | PASS |
| Tracked working tree | Clean (`0` modified, `0` staged) | Clean (`0` modified, `0` staged) | PASS |
| Pre-existing untracked files | Preserve `Docs/Development/Stage3/` (`4` files) | `?? Docs/Development/` (`4` `.md` files, untouched) | PASS |
| Local Stage 5H branch | Create `stage5h-agasthyamalai` (no push) | Created locally at `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f` (not pushed) | PASS |
| Remote / Push status | Do not push | `origin` = `https://github.com/mtmohan012005-rgb/whispering-wilds.git`; `remotes/origin/unreal-main` untouched (`0` pushes) | PASS |
| `git lfs status` | Clean (`0` pending) | `Objects to be committed:` empty; `Objects not staged:` empty | PASS |
| `.gitattributes` LFS coverage | All UE binary assets covered | Tracks `*.uasset`, `*.umap`, `*.ubulk`, `*.uexp`, `*.uptnl`, `*.fbx`, `*.obj`, `*.wav`, `*.ogg`, `*.png`, `*.tga`, `*.tif`, `*.tiff`, `*.exr`, `*.hdr`, `*.jpg`, `*.jpeg`, etc. | PASS |
| UE version & modules | `5.8.4`, Blueprint-first (`"Modules": []`) | `EngineAssociation: "5.8"`, `"Modules": []`; plugins: `PCG`, `Niagara`, `Water`, `MetaHuman*`, `ModelContextProtocol`, `ToolsetRegistry`, `AllToolsets`, `ModelingToolsEditorMode` | PASS |
| Renderer & startup config | `D3D11 SM5`, `Nanite=False`, `L_WhisperingWilds` | `DefaultGraphicsRHI=DefaultGraphicsRHI_DX11`, `r.Nanite.ProjectEnabled=False`, `r.Nanite.Foliage=False`, `r.DynamicGlobalIlluminationMethod=0`, `r.Shadow.Virtual.Enable=0`, `EditorStartupMap` & `GameDefaultMap` = `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds.L_WhisperingWilds`, `GameInstanceClass` = `BP_TWW_GameInstance_C` | PASS |
| Running UE processes | `0` | `0` (`UnrealEditor*`, `CrashReportClient*` none) | PASS |
| Disk health & free space | Healthy, adequate buffer | `D:` (`exFAT`, `Healthy / OK`): **`32.43 GB` free** / `114.60 GB` (`82.17 GB` used) — *down from `43.24 GB` on Dec 21*<br>`C:` (`NTFS`): **`43.40 GB` free** / `236.87 GB` (`193.47 GB` used) | PASS (Monitor `D:`) |
| Host RAM snapshot | `>= 2,048 MB` free before UE launch | `7,931.4 MB` total, **`2,381.6 MB` free**; virtual `21,755.4 MB` total, `15,465.3 MB` free | PASS |
| Python GIS interpreter | Working Python + `rasterio` | `C:\Users\mohan\Epic Games\UE_5.8\Engine\Binaries\ThirdParty\Python3\Win64\python.exe` (**works**, `rasterio` + `numpy` + `PIL`). *Note: Windows launcher `py -3.11`/`py -3.14` registry entries point to missing executables.* | PASS (Use UE Python) |

### Existing `TN_AGASTHYAMALAI` Registration & Pre-Existing Artifacts
- **`Content/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai.uasset`:** **Already exists** (`3,887` B) — **reuse and update only in C5** (do not create a duplicate DataAsset).
- **`DA_WorldRegionRegistry` / `WBP_WorldRegionSelect`:** Per `Docs/Project/Progress/INTRO_MENU_UI_WORLD_VERIFICATION.md` and `Docs/World/Stage5G/STAGE5G_FINAL_VERIFICATION.md`, `TN_AGASTHYAMALAI` is already registered as **`PLANNED / UNAVAILABLE`** (`BTN_Launch` **DISABLED**). **Status unchanged in C0.**
- **`WorldData/Scripts/upgrade_stage5a_world_map.py` (line 261):** Places `[REAL] Agasthyamalai` label pin (`PIN_Agasthyamalai`) on `WBP_WorldMap`.
- **`WorldData/Scripts/build_region_heightmap.py` (lines 277–287):** Already contains preset `TN_AGASTHYAMALAI` (`8.6180° N, 77.2460° E`, `8,064 m`, `2017×2017`, `out_prefix = Agasthyamalai_8km_2017x2017`). **Not modified in C0.**
- **`Docs/World/WORLD_REGION_CATALOG.md` (§3.8):** Specifies `TN_AGASTHYAMALAI` as `REAL` massif reference (`8.6180 N, 77.2460 E`, `~300–1,866 m`), referencing `DA_Region_Agasthyamalai`.
- **Stage 5H Map / Content folders:** None exist yet (`L_TN_Agasthyamalai.umap` absent; no `Content/TheWhisperingWilds/World/Agasthyamalai/`).

---

## 2. DEM & Existing Derived Data Audit

### 2.1 Source DEM Tile (Measured Directly via UE Bundled Python + `rasterio`)

| Property | Measured Value |
| --- | --- |
| Exact file path | `D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N08_00_E077_00_DEM.tif` |
| File format & size | Cloud-Optimised GeoTIFF (`GTiff`, single-band `float32`), **`38,110,725` bytes** (`36.35 MiB`), modified `2026-12-17 10:43:18` |
| SHA-256 (computed) | `3A2B6EF731804315D6437EBADC051E3239DD8E62BF3D0674BC38C9FCB562463D` *(exact match with existing `metadata.json`)* |
| Provider & licence | Copernicus DEM GLO-30 Public (`COP-DEM_GLO-30-DGED`), ESA / European Commission (`https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N08_00_E077_00_DEM/Copernicus_DSM_COG_10_N08_00_E077_00_DEM.tif`). Free, worldwide, royalty-free use with attribution: `(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA.` |
| Horizontal CRS | `EPSG:4326` (WGS 84 geographic degrees) |
| Vertical datum / units | Metres; `EGM2008` (`EPSG:3855`) orthometric geoid height per Copernicus DEM Product Handbook *(TIFF band tags are empty `{}` — no vertical offset applied)* |
| Surface type | **DSM (Digital Surface Model)** — includes canopy, buildings, and superstructures; **not** a bare-earth DTM |
| Grid definition | `AREA_OR_POINT = 'Point'` (pixel-centre grid) |
| Dimensions & resolution | `3600 × 3600` pixels; `0.0002777777777777778°` (~`30 m` native ground spacing) |
| Tile bounds (`EPSG:4326`) | `lon [76.99986111, 77.99986111] E`, `lat [8.00013889, 9.00013889] N` |
| NoData / masked / NaN | `NODATA = None`; **`0` masked**, **`0` NaN** across entire `3600 × 3600` tile |
| Full-tile elevation range | `min = -18.07 m`, `max = 1,828.08 m`, `mean = 157.46 m` |
| Full-tile max pixel | **`1,828.08 m`** at `8.47639° N, 77.43778° E` *(south-central Kalakkad/KMTR crest — NOT Agasthyakoodam, which samples `1,816.91 m` at `8.61611° N, 77.24583° E`!)* |
| Preprocessing / reprojection | **None required for horizontal CRS** (matches Stages 4–5G cubic `EPSG:4326` window extraction pipeline). **New window crop IS recommended** (see §2.3). |

### 2.2 Existing `8.064 km` Derived Files (`WorldData/Derived/Agasthyamalai_8km_2017x2017_*`)

All four files from Stage 5A are intact on disk and match metadata:

| File | Size (B) | Format / Range | SHA-256 |
| --- | ---: | --- | --- |
| `Agasthyamalai_8km_2017x2017_height16.png` | `4,197,785` | `2017×2017`, `I;16` (`uint16`), `0..65535` | `4F4158FD43255A59A74BDD58CCDDCCDBCD7CCD737F8B727F7E20D367AED0ECC6` |
| `Agasthyamalai_8km_2017x2017_packed_rgba.png` | `4,748,629` | `2017×2017`, `RGBA` (`uint8`), `0..255` | `72955B6155CBDACA0F663C1B9B7E7282BB5BE580889B4B077561247E4E886DE9` |
| `Agasthyamalai_8km_2017x2017_hillshade.png` | `1,087,077` | `2017×2017`, `L` (`uint8`), `93..254` (visually inspected: sharp N–S ridge, zero seams) | `AEB00C039225656C6DCB10FA1E090BB599E00447A335FD3E09CC0E0661DBED19` |
| `Agasthyamalai_8km_2017x2017_metadata.json` | `3,141` | JSON provenance (`260.60–1,818.75 m`, `max_slope=77.7°`, `p95=43.03°`, `scaleZ=304.3257`, `actor_z=1,039.674 m`) | `1A390312B446606EADFFCF52F56CB9A392287D362F846307560C4C0E4DA97E05` |

### 2.3 Why the Existing `8.064 km` Crop Is **NOT** Suitable for Stage 5H

The existing `8.064 km` window (`lat 8.5815–8.6545° N, lon 77.2094–77.2826° E`) centered on `8.6180° N, 77.2460° E`:
1. **Excludes nearly every Tamil Nadu foothill, reservoir, road, and settlement feature requested in Stage 5H:** `Banatheertham Falls` (`77.3086° E`), `Servalar Dam` (`8.6900° N, 77.3047° E`), `Mundanthurai` (`8.6833° N, 77.3167° E`), `Papanasam` (`8.7167° N, 77.3667° E`), `Manimuthar Dam` (`8.6539° N, 77.4133° E`), `Manjolai` (`8.5700° N, 77.4061° E`), `Kakkachi–Oothu–Kuthiraivetti`, `Upper Kodayar` (`8.5219° N, 77.3594° E`), and `Sengaltheri` (`8.5419° N, 77.4678° E`) all fall **outside**.
2. **Straddles the Kerala–Tamil Nadu interstate crest:** Its western half lies in Kerala (`Thiruvananthapuram` district — Neyyar/Peppara side), leaving only steep, inaccessible core forest on the Tamil Nadu side with **zero public road access** (`p95 slope = 42.9°`, `max = 77.5°`, `0%` terrain below `200 m`).
3. **Oversamples `30 m` data by `7.5×`:** `4.0 m/quad` adds vertex density without adding real survey accuracy.

### 2.4 Candidate Footprint Evaluation (`2017 × 2017` Vertices, `boundless=False`, `0` Masked / `0` NaN)

| Center | Side (km) | Quad (m) | Lat Bounds (°N) | Lon Bounds (°E) | Elev Min–Max (m) | Relief (m) | Mean (m) | `p95` / Max Slope | `scale_z` / vPrec | Key Coverage Notes |
| --- | ---: | ---: | --- | --- | --- | ---: | ---: | --- | --- | --- |
| `8.618, 77.246` *(ref)* | `8.064` | `4.00` | `8.5815–8.6545` | `77.2094–77.2826` | `260.9–1,818.7` | `1,557.8` | `1,031.4` | `42.9° / 77.5°` | `304.26 / 0.0238 m` | Existing crop; peak + source only; no dams/roads |
| `8.618, 77.246` | `20.160` | `10.00` | `8.5268–8.7092` | `77.1544–77.3376` | `70.8–1,818.6` | `1,747.8` | `697.2` | `39.0° / 77.2°` | `341.37 / 0.0267 m` | Misses Papanasam, Manimuthar, Manjolai; ~40% Kerala |
| `8.618, 77.246` | `28.224` | `14.00` | `8.4904–8.7456` | `77.1178–77.3742` | `35.5–1,818.5` | `1,783.0` | `611.6` | `37.4° / 76.3°` | `348.23 / 0.0272 m` | Still misses Manimuthar & Manjolai; includes Bonacaud (KL) |
| **`8.630, 77.330` *(Rec.)*** | **`28.224`** | **`14.00`** | **`8.5024–8.7576`** | **`77.2018–77.4582`** | **`53.5–1,818.7`** | **`1,765.2`** | **`676.5`** | **`37.6° / 76.6°`** | **`344.77 / 0.0269 m`** | **Matches Stages 5E/5F (`14 m/quad`).** Covers Agasthyakoodam, Thamirabarani source, Banatheertham, Servalar, Mundanthurai, Papanasam, Ambasamudram edge, Manimuthar Dam, Manjolai–Oothu–Kuthiraivetti, Upper Kodayar! Excludes Bonacaud (KL) |
| `8.630, 77.330` *(Alt.)* | `32.256` | `16.00` | `8.4841–8.7759` | `77.1835–77.4765` | `51.1–1,818.6` | `1,767.5` | `657.6` | `37.0° / 75.6°` | `345.22 / 0.0270 m` | Adds Sengaltheri (`8.542° N, 77.468° E`), slightly coarser (`16 m/quad`) & more plain (`23.7% <200 m`) |
| `8.610, 77.360` | `40.320` | `20.00` | `8.4277–8.7923` | `77.1768–77.5432` | `45.3–1,826.8` | `1,781.5` | `556.0` | `36.2° / 74.5°` | `347.95 / 0.0272 m` | Nearly reaches Kalakkad (`77.558° E`), but loses ghat resolution (`20 m/quad`) & dilutes mountain focus |

**Recommended Stage 5H Footprint (Pending User Approval):**
- **Center:** `8.6300° N, 77.3300° E` (east-shifted ~`9.3 km` from the catalog peak point so the gameplay world centers on Tamil Nadu's KMTR–Papanasam–Manimuthar basin while still framing Agasthyakoodam peak along the western crest).
- **Dimensions:** **`28.224 km × 28.224 km`** (`2017 × 2017` vertices, `2016 × 2016` quads, **`14.00 m/quad`**, `actor_scale_xy = 1400.0`, `actor_scale_z ≈ 344.77`, `actor_location_z ≈ 936.1 m` — exact values to be finalized on full `2017×2017` extraction in C1).
- **Elevation Distribution (`1009×1009` preflight sample):** `<200 m`: `19.7%` · `200–500 m`: `24.3%` · `500–900 m`: `21.4%` · `900–1,200 m`: `13.7%` · `1,200–1,500 m`: `18.2%` · `1,500–2,000 m`: `2.8%`.
- **Note on Existing Preset:** Keep `TN_AGASTHYAMALAI` (`8 km`) untouched in `build_region_heightmap.py` (or confirm whether to append `TN_AGASTHYAMALAI_KMTR` as preset `#9` so old `8 km` outputs remain reproducible).
- **Tile Boundary Safety:** `28.224 km` window is completely contained inside `N08_00_E077_00` (`> 22 km` west margin, `> 59 km` east margin, `> 26 km` north margin, `> 55 km` south margin) — **no second DEM tile needed**.

---

## 3. Real-World Geographic Research, Access Governance & Feature Classification

### 3.1 Key Regulatory & Ecological Context (Critical for Gameplay Access)
- **UNESCO Agasthyamalai Biosphere Reserve (ABR, designated `2016`, ~`3,500 km²`):** Spans Kerala (Shendurney, Peppara, Neyyar WLS) and Tamil Nadu (**Kalakkad Mundanthurai Tiger Reserve, KMTR**).
- **KMTR Legal Zoning (NTCA / Tamil Nadu Forest Department / Wildlife Protection Act, 1972):**
  - **Core / Critical Tiger Habitat:** **`895.00 km²`** — **inviolate**; general public entry prohibited. Only Forest Dept patrols, anti-poaching watchers, and permitted researchers enter.
  - **Buffer / Peripheral Zone:** **`706.54 km²`** (`1,601.54 km²` total KMTR). Regulated daytime eco-tourism via range offices (`Ambasamudram`, `Mundanthurai`, `Papanasam`, `Kalakad`, `Thirukurungudi`); strict bans on plastics, alcohol, loud noise, spotlights, and night movement outside rooms after `7:00 PM`.
- **Agasthyakoodam Peak Trekking:** Managed by **Kerala Forest Department** (Bonacaud/Vithura route), limited to ~`45` days/year (`~100` permits/day, medical certificate required). **No public trekking access from the Tamil Nadu (KMTR) side.**
- **Manjolai Tea Estates (BBTCL 99-year lease, `8,373.57` acres):** Operations ceased mid-`2024`; Madras High Court (`Dec 2024`) directed worker rehabilitation + ecological restoration; physical handover back to Tamil Nadu Forest Department finalized by mid-`2026` (Supreme Court proceedings addressed legacy lease rent disputes). Therefore Manjolai / Kakkachi / Nalumukku / Oothu / Kuthiraivetti must **NOT** be depicted as thriving open commercial plantations; treat them as **historical/restricted restoration-zone transition settlements** with ranger checkposts!
- **Kani (`Kanikaran`) Indigenous Settlements (`Inchikuzhi`, `Mayilar`, `Servalar`, `Agasthiyarnagar`):** Protected traditional forest dwellers with deep ethnobotanical heritage (*Trichopus zeylanicus* / *Arogyapacha*). Represent respectfully only as **restricted/heritage reference markers or visual distance cues** — do **not** invent intrusive free-roam tourist access or fictionalized tribal stereotypes.
- **Myristica Swamps & High-Elevation Montane Swamps (Muthukuzhivayal / Upper Kodayar):** Ancient freshwater swamp ecosystems (*Myristica fatua* var. *magnifica*, *Gymnacranthera canarica*, *Elaeocarpus venustus*). Fragile ecological refugia — represent visually or as restricted conservation research pockets, not heavy road/settlement pads.

### 3.2 Feature Classification Table (`N08_E077` DEM Cross-Checked)

| Feature | Label & Access Class | Coord (Lat, Lon) | DEM Sample (m) | In `28.224 km` Rec. | Source & Confidence / Notes |
| --- | --- | --- | ---: | :---: | --- |
| **Agasthyakoodam / Agasthyamalai Peak** | `[REAL / RESTRICTED]` Visual landmark + restricted summit | `8.61611, 77.24583` (`8°36′58″N 77°14′45″E`) | **`1,816.91`** | Yes (W crest) | Wikipedia / peak refs (**High** — matches crest; ~`51 m` below cited `1,868 m` due to 30 m DSM pinnacle smoothing + EGM2008). **Reject** alt `8.650, 77.217` (`1,312.6 m`). |
| **Thamirabarani River Source (Pothigai)** | `[REAL / RESTRICTED]` Headwater gorge | `8.60194, 77.26417` | `1,454.32` | Yes | Wikipedia / river studies (**Medium** — verify exact headwater stream via OSM in C3). |
| **Banatheertham Falls** | `[REAL / RESTRICTED]` Regulated boat/visual POI | `8.62694, 77.30861` | `286.20` | Yes | Mapcarta / KMTR refs (**Medium** — verify exact waterfall lip in OSM C3). |
| **Servalar Dam & Reservoir** | `[REAL / RESTRICTED]` Checkpost / dam viewpoint | `8.69000, 77.30472` | `244.00` | Yes | Wikipedia / Wikidata (**Medium-High** — verify dam wall polygon in OSM C3). |
| **Mundanthurai (Range / Eco-tourism)** | `[REAL]` Regulated buffer hub & checkpost | `8.68333, 77.31667` | `253.31` | Yes | KMTR / Wikipedia (**Medium** — verify exact range office node in OSM). |
| **Karaiyar (Papanasam Upper) Dam** | `[REAL / RESTRICTED]` End of public motor road | *Conflict — verify OSM!* (`~8.7119, 77.3931` conflated!) | `87.32` *(wrongly low!)* | Yes | **UNRESOLVED COORD:** Wikipedia lists `8°42′43″N 77°23′35″E` (`87.3 m`, foothill!) for Karaiyar Dam — likely Papanasam Lower Dam! Must resolve true Upper Karaiyar Dam (~`250–300 m`) via OSM in C1/C3. |
| **Papanasam Town & Lower Dam** | `[REAL]` **Primary playable gateway hub** | `8.71667, 77.36667` | `78.11` | Yes | GeoNames / TN refs (**Medium-High** — verify lower dam & temple town in OSM). |
| **Agasthiyar Falls (Papanasam Falls)** | `[REAL]` Regulated playable waterfall landmark | `8.70389, 77.36361` (`8°42′14″N 77°21′49″E`) | *Sample in C1* | Yes | Wikipedia / Topographic refs (**Medium** — verify drop & base `~173 m` via OSM C3). |
| **Manimuthar Dam & Reservoir** | `[REAL]` **Playable foothill hub & reservoir** | `8.65389, 77.41333` | `80.92` | Yes | Wikipedia (**Medium-High** — verify reservoir polygon in OSM). |
| **Manjolai / Kakkachi / Nalumukku / Oothu / Kuthiraivetti** | `[REAL / RESTRICTED]` Former estate restoration belt; permit-gated | `8.5489–8.5947 N, 77.3417–77.4061 E` | `943.35–1,285.61` | Yes | Regional refs (**Medium**; **post-2024–2026 lease handover** — depict as quiet restoration / forest-checkpost corridor, not active private tea industry). |
| **Upper Kodayar Dam & Reservoir** | `[REAL / RESTRICTED]` Remote hydro/upland plateau | `8.52194, 77.35944` | `1,315.50` | Yes (S edge) | Maplogs / TN hydro (**Medium** — verify polygon in OSM C3). |
| **Muthukuzhivayal Swamps & Grasslands** | `[REAL / RESTRICTED]` Visual / research-only sensitive wetland | `~8.43–8.53 N, ~77.33 E` *(conflict!)* | *Verify OSM* | Borderline S | **Reject** blogspot `8.390, 77.370` (`181.68 m` — wrong! Real elevation `1,200–1,300 m`). |
| **Ambasamudram** | `[REAL]` Regional eastern town edge / signposted link | `8.71100, 77.45200` | `67.00` | Edge (E) | Gazetteer (**High** — eastern edge connection toward Tirunelveli). |
| **SH-40 Corridor (Ambasamudram–Papanasam–Karaiyar)** | `[REAL]` Primary access road spine | Corridor `~11–22 km` | `67–250 m` | Yes | TN Highways / KMTR refs (**High** — vector polyline required from OSM C3). |
| **Kani Tribal Hamlets (`Inchikuzhi`, `Mayilar`, `Servalar`)** | `[REAL / RESTRICTED]` Cultural heritage markers (no free-roam intrusion) | *Unpinned — verify ethically/only general zone* | — | Yes | Academic/press refs (**Low coord precision** — do NOT fabricate pinpoint village layouts). |
| **Sengaltheri (Kalakkad Range)** | `[REAL / EXCLUDED]` (in `28.224 km`; inside `32.256 km`) | `8.54194, 77.46778` | `623.00` | No (`1.1 km` E) | PlantNet/Wikimedia (**Medium** — option to include if choosing `32.256 km`). |
| **Kalakkad Town & Thirukurungudi** | `[REAL / EXCLUDED]` Distant SE gateway references | `8.512, 77.558` / `8.448, 77.562` | `128.94` / `113.10` | No | Gazetteer (**High** — signpost direction only). |
| **Courtallam / Tenkasi / Tirunelveli** | `[REAL / EXCLUDED]` Offsite regional connections | `8.934, 77.278` / `8.959, 77.313` / `8.727, 77.700` | `175 / 162 / 38` | No | Gazetteer (**High** — regional context/map pins only, no urbanization). |
| **Bonacaud (Kerala side)** | `[REAL / VISUAL BACKGROUND / EXCLUDED]` | `8.67800, 77.18500` | `968.76` | No (W edge) | Kerala Forest Dept (**Medium** — outside `28.224 km` west edge). |
| **Foothill Ranger Checkpost / Research Camp / Trailhead Kiosks** | `[FICTIONAL]` Stylized gameplay hubs & missions | Inside playable buffer (`Papanasam` / `Manimuthar` / `Mundanthurai` edges) | TBD in C4 | Yes | Invented for *The Whispering Wilds*; **always tagged `[FICTIONAL]`** in UI & POIs. |

### 3.3 Authoritative Sources Cited
- Copernicus DEM GLO-30 Public (`N08_00_E077_00`, ESA / DLR / Airbus DS Geo)
- UNESCO Man and the Biosphere (`Agasthyamalai Biosphere Reserve`, 2016, `3,500 km²`)
- National Tiger Conservation Authority (`ntca.gov.in`) & Kalakkad Mundanthurai Tiger Conservation Foundation (`kmtr.co.in`)
- Wildlife Institute of India (`wii.gov.in`) — KMTR core/buffer conservation documentation
- Kerala Forest Department (`forest.kerala.gov.in`) — Agasthyakoodam seasonal trekking restrictions
- Madras High Court (`Dec 2024`) & Supreme Court (`2025–2026`) reporting on BBTCL Manjolai lease closure/handover (`The Hindu`, `The News Minute`, `Business Standard`)
- *OpenStreetMap ODbL extract:* **NOT yet downloaded** — required in C1/C3 (`© OpenStreetMap contributors`) to resolve dam polygons, waterfalls, `SH-40`, and Manjolai hairpins.

---

## 4. Existing Unreal Architecture Compatibility (Stage 5A & 5G Audit)

| System | Existing Reusable Asset / Pattern | Stage 5H Action (`Reuse` vs `New`) |
| --- | --- | --- |
| **Landscape material** | `M_WG_Landscape` (`EnvironmentArt/Materials/`, `29,316` B) & `M_KAL_Landscape` (used by Stage 5G `MI_TN_ShevaroyHills_Landscape`) | **Reuse parent** (zero edits to master); create new **`MI_TN_Agasthyamalai_Landscape`** calibrated for `53–1,819 m` (prefer `M_WG_Landscape` if parameters match wet evergreen palette, else `M_KAL_Landscape` verified in C1) |
| **Landscape tiling & proxies** | `OpenWorld` template, `2017×2017`, `8×8` = `64` `LandscapeStreamingProxy` (`build_shevaroy_terrain.py`, `M_HeightmapDecodeToRT`) | **Reuse script pattern & decode material**; create new `L_TN_Agasthyamalai.umap` (`64` proxies, `14.0 m/quad`) |
| **HLOD** | `L_TN_ShevaroyHills_HLOD0_Instancing` (`64` HLOD actors) | **Reuse pattern**; generate new `L_TN_Agasthyamalai_HLOD0_Instancing` |
| **Runtime Data Layers** | `7` shared (`DL_Terrain`, `DL_Water`, `DL_Sky`, `DL_Vegetation`, `DL_RoadsSettlements`, `DL_Navigation`, `DL_Audio`) | **Reuse all `7` shared** + create ~`12` new `DL_AGY_*` Runtime Data Layers (4 terrain zones + hydro/transport/settlement/POI/habitat) |
| **PCG biome graphs** | `PCG_ANM_*` (evergreen, shola, moist deciduous, grass hills, riparian), `PCG_WG_*`, `PCG_SHV_*`, `build_shevaroy_pcg.py` | **Reuse graph architecture**; author `8` new region-specific **`PCG_AGY_*`** graphs (wet evergreen, Myristica/montane swamp pocket, shola, montane grassland, moist deciduous, rain-shadow dry scrub, riparian Thamirabarani, rocky cliff ridges) |
| **Vegetation & rock meshes** | `SM_ANM_RainforestGiant_A`, `SM_ANM_BambooClump_A`, `SM_ANM_DeciduousTree_A`, `SM_ANM_PalmUndergrowth_A`, `SM_ANM_RiverReed_A`, `SM_ANM_MossCliff_A`, `SM_ANM_RiverBoulder_A`, `SM_WG_SholaTree_{A,B}`, `SM_WG_Fern_A`, `SM_WG_GrassClump_A`, `SM_WG_CliffOutcrop_A`, `SM_WG_TeaBush_A` (former Manjolai!), `SM_JVD_ExposedRoots_A`, `SM_JVD_FallenLog_A`, `SM_JVD_ScrubBush_A` | **Heavy direct reuse (`Nanite=False`)**! Create only `2–4` minimal Stage 5H hero/accent meshes if justified (e.g. *Myristica* stilt-root buttress tree, stone dam bund/gatehouse facade, forest checkpost gate) |
| **Hydrology & waterfalls** | `Water` plugin, Stage 5G lake fan-OBJ pattern (`build_shevaroy_lake_meshes.py`), `SM_WG_WaterfallRibbon`, `M_WG_WaterfallCascade`, `NS_WG_WaterfallMist` | **Reuse assets & pipeline**; author new OSM-verified reservoir/river/waterfall meshes (`Papanasam`, `Servalar`, `Manimuthar`, `Upper Kodayar`, `Agasthiyar Falls`, `Banatheertham Falls`) |
| **Road & trail splines** | Stage 5G terrain-conforming OBJ pipeline (`build_stage5g_c4_network_meshes.py`), `MI_WG_MountainHighway`, `MI_WG_TrailRoad`, `SM_JVD_BridgeDeck_A`, `SM_WG_TimberBridge` | **Reuse materials, bridges & pipeline**; generate new `SM_AGY_Net_*` chunks (`SH-40`, Manjolai hairpins, regulated trails, `PCGClearZone` pads) |
| **Navigation** | `NavMeshBoundsVolume` (`is_spatially_loaded=False`) around playable hubs (`build_shevaroy_settlements_habitats.py`) | **Reuse pattern**; restrict NavMesh to **public/regulated playable hubs & trails** (not inviolate core wilderness!) |
| **Wildlife habitat zones** | `BP_WildlifeHabitatZone` (`NoCollision`, no AI) | **Reuse Blueprint**; place conservation metadata zones (Nilgiri tahr, lion-tailed macaque, tiger/leopard buffer, elephant corridor, great hornbill, endemic amphibians) |
| **POI markers** | `BP_WorldPOIMarker` (EN + TA, `REAL`/`FICTIONAL` tags) | **Reuse Blueprint**; author bilingual POIs explicitly labeling `REAL`, `RESTRICTED`, and `FICTIONAL` |
| **Regional map atlas** | `build_shevaroy_world_map_atlas.py` (`1400×920`, imported via `L_WhisperingWilds` + `C:` scratch copy) | **Reuse pipeline**; generate & import new `T_AGY_WorldMap_Atlas` |
| **Weather & day/night** | `BP_DayNightDirector`, `BP_WeatherDirector`, `BP_WG_WeatherFX`, `MPC_Environment`, `MI_TN_VolumetricClouds` (`3.2/5.5/340.0 km`), `M_SkyStars`, `M_PP_NightGrade`, `M_PP_Rain` | **100% reuse (DO NOT modify or duplicate!)** — tune per-map instance parameters for heavy SW + NE monsoon overlap & ridge mist |
| **Ambient audio** | `Amb_ANM_RainforestChorus`, `Amb_ANM_MonsoonRiver`, `Amb_ANM_ForestWind`, `Amb_KHL_GorgeCascade`, `Amb_JVD_NightHillAmbience` | **Reuse SoundWaves** (no duplicate giant `.wav`s unless genuinely new field audio acquired) |
| **Region selection & travel** | `DA_Region_Agasthyamalai` *(exists!)*, `DA_WorldRegionRegistry`, `BP_TWW_GameInstance.IsVerifiedPlayableLevel`, `WBP_WorldRegionSelect`, `WBP_WorldMap` | **Reuse & extend in C5 only** (also address queued `WBP_WorldRegionSelect` `ThumbOverlay` & `WBP_WorldMap` 7th/8th branch!) |

---

## 5. Performance, Storage & Technical Risk Assessment

### 5.1 Measured Project Baseline vs Stage 5H Resource Budget Estimates

| Metric | **Measured Baseline (Disk / Reports)** | **Stage 5H Estimate (`28.224 km`, `D3D11 SM5`)** |
| --- | --- | --- |
| Total project `Content/` | `889.74 MB` (`12,739` files) | `+90–145 MB` (`~980–1,035 MB` total) |
| Existing `.git` / `.git/lfs/objects` | `1,617.49 MB` / `1.556 GB` (`13,737` objects) | `+100–160 MB` local LFS (`~1.66–1.72 GB`, **kept local** via `GIT_LFS_SKIP_PUSH=1`) |
| `WorldData/` + `Docs/` | `405.62 MB` + `212.61 MB` | `+12–25 MB` derived PNGs/OSM/OBJs + `~10–18 MB` screenshots |
| Comparable WP maps | `L_TN_KalrayanHills` (`28.22 km`): `133.88 MB` (`4,448` actors)<br>`L_TN_JavadiHills` (`28.22 km`): `116.86 MB` (`315` actors)<br>`L_TN_ShevaroyHills` (`20.16 km`): `77.94 MB` (`274` actors) | `L_TN_Agasthyamalai`: **`~85–135 MB`** (`~280–380` ExternalActors using baked network OBJs, not thousands of SplineMeshActors) |
| **Total new `D:` disk footprint** | `D:` free = **`32.43 GB` (`Healthy / OK`)** | **`~0.25–0.45 GiB` total** (`< 1.4%` of free `D:` space; still leaves `> 31.9 GB`) |
| **`C:` free space (pagefile/scratch)** | `C:` free = **`43.40 GB`**; RAM `2.38 GB` free / `7.75 GiB` | Safe if browsers closed before UE launch (`>= 2,048 MB` gate) |
| **Target frame rate (`1280×720`, Intel UHD)** | `Stage 5E Kalrayan`: `36.78 FPS` (`1,239.5 MB` peak)<br>`Stage 5F C3B Opt1`: `37.41 FPS` (`1,498.1 MB` peak)<br>`Stage 5F C6` (Chrome load): `24.68 FPS` (`1,708.1 MB` peak)<br>`Stage 5G` (initial warm tick): `14.3 FPS` *(unbenchmarked clean)* | Target: **`>= 32.0 FPS` mean** in clean-RAM (`>= 1.2 GB` free), `<= 1,500 MB` WS, `<= 100 ms` worst hitch |
| **PCG instance budget** | `Stage 5F`: `225,730` · `Stage 5G`: `116,678` | Target: **`130,000–190,000` persisted instances** across `16` focused `1.3–2.0 km` ecosystem pockets (`Nanite=False`, culled non-shadow undergrowth `65–115 m`) |

### 5.2 Key Technical Risks
1. **Extreme vertical relief (`1,765 m`, `max slope 76.6°`):** Highest relief in the entire project so far (`scale_z ≈ 344.77`, `vPrec ≈ 0.0269 m`). Steep gorges around Agasthyakoodam and Banatheertham risk texture stretching (mitigate with triplanar rock shader check in `M_WG_Landscape` / `M_KAL_Landscape`) and road/water clipping.
2. **Dense wet-evergreen canopy vs `Intel UHD` overdraw (`D3D11 SM5`, `Nanite=False`):** Multi-layered rainforest canopy causes heavy alpha-mask overdraw. Mitigate with tight `set_lods` chains, conservative shadow-casting ISM counts, and focused ecosystem pockets (never scatter full `28.224 km` blanket canopy).
3. **Reservoir elevation & dam-coordinate conflicts:** `Karaiyar Upper Dam` vs `Papanasam Lower Dam` and `Muthukuzhivayal` secondary coordinates conflict with the DEM — **zero waterbody generation until OSM polygons are pulled and cross-checked in C1/C3!**
4. **Ecological/access accuracy:** Accidentally exposing inviolate KMTR core forest or active private Manjolai estates violates the geographic accuracy mandate. Enforce physical checkpost gates, restricted-zone map overlays, and clear `[REAL / RESTRICTED]` vs `[FICTIONAL]` UI labels.
5. **World Map UI backlog (`WBP_WorldMap` & `WBP_WorldRegionSelect`):** `WBP_WorldMap.UpdatePlayerMarker` currently covers only 6 regions (missing Shevaroy + Agasthyamalai), and `WBP_WorldRegionSelect.ThumbOverlay` needs resizing — resolve cleanly as part of C5 without regressing prior regions.
6. **`exFAT` USB `D:` I/O & `Python311`/`314` registry mismatch:** Always run GIS scripts via UE bundled Python (`C:\Users\mohan\Epic Games\UE_5.8\Engine\Binaries\ThirdParty\Python3\Win64\python.exe`), import atlas PNGs via `C:` scratch copy on `L_WhisperingWilds`, and never leave UE dirty or crash-prone.
7. **GitHub Free `1 GB` LFS cap:** Keep `GIT_LFS_SKIP_PUSH=1` (`tww_git_milestone.ps1`) and back up `D:\TheWhisperingWilds\.git\lfs\objects` externally. Note: **`D:` lost `10.8 GB` free space since Dec 21** (now `32.43 GB`) — monitor before adding larger assets.
8. **UE 5.8 engine caveats (inherited):** OBJ import Y-mirror `(x, -y, z)` + winding flip `(v0, v2, v1)`; never call `import_lod` on multi-material OBJs (use `StaticMeshEditorSubsystem.set_lods`); use `MI_TN_VolumetricClouds` (`3.2/5.5/340.0 km`) from Day 1; keep global weather `AmbientSound`s on `DL_Sky` only.

---

## 6. Checkpoint 0 Files Changed & Confirmation

- **Created (only these `2` files):**
  - `Docs/World/Stage5H/STAGE5H_PREFLIGHT_AUDIT.md`
  - `Docs/World/Stage5H/STAGE5H_IMPLEMENTATION_PLAN.md`
- **Branch created (local-only, NOT pushed):** `stage5h-agasthyamalai` at `6b6cbd2538d8ab2e34460a1290cd1e96d93b845f`
- **Unmodified:** Zero `.uasset`/`.umap` files, zero `Config/` files, zero `WorldData/` files, zero `unity/` files, zero `Docs/Development/Stage3/` files, zero C++ files, `TN_AGASTHYAMALAI` remains **UNAVAILABLE** in `WBP_WorldRegionSelect`, and **nothing pushed to GitHub**.
