# The Whispering Wilds (காட்டு வழி • தடம்)

**Authoritative Engine:** Unreal Engine `5.8.4` (`D3D11 SM5`, `Nanite=False`, Blueprint-first, `"Modules": []`)
**Primary Project:** `TheWhisperingWilds.uproject`
**Unreal Branch:** `unreal-main` · **Active Feature Branch:** `stage5h-agasthyamalai`
**Legacy Unity Archive:** Preserved intact on branch `unity-legacy-archive` (`f6a94003`, untouched)

An atmospheric Tamil Nadu open-world narrative exploration game built on real Copernicus DEM GLO-30 terrain, OpenStreetMap hydrology and transport networks (ODbL 1.0), Procedural Content Generation (PCG) biomes, shared dynamic day/night and weather systems, and bilingual English + Tamil UI.

---

## 1. Engine Requirements & Setup

- **Unreal Engine:** `5.8.4` (Windows PC, x64)
- **Target Baseline Hardware Verified:** Intel Core i3-N305, Intel UHD Graphics, `7.75 GiB` RAM (`1280×720`, `D3D11 SM5`, `Nanite=False`)
- **Git & Git LFS:** Git `2.40+` and Git LFS `3.x` required for binary assets (`.uasset`, `.umap`, `.png`, `.obj`, `.wav`, `.tif`, etc.)
- **Enabled Plugins (`TheWhisperingWilds.uproject`):** `PCG`, `Niagara`, `Water`, `MetaHuman`, `MetaHumanCharacter`, `MetaHumanSDK`, `ModelingToolsEditorMode`, `ModelContextProtocol`, `ToolsetRegistry`, `AllToolsets` (zero C++ modules)

### Cloning & Opening the Project

```powershell
git clone --branch unreal-main https://github.com/mtmohan012005-rgb/whispering-wilds.git
cd whispering-wilds
git lfs install
git lfs pull
```

Open `TheWhisperingWilds.uproject` in **Unreal Engine `5.8.4`**.
- **Startup Map:** `/Game/TheWhisperingWilds/Maps/L_WhisperingWilds` (opening cinematic, main menu, character gallery, settings, world/region selection)
- **Safe Editor Launch (Windows):** pass `-AutoDeclinePackageRecovery` if prompted by stale autosaves.

---

## 2. Git LFS Requirements

All Unreal binary assets and large media files are tracked via [`.gitattributes`](.gitattributes):
- `.uasset`, `.umap`, `.ubulk`, `.uexp`, `.uptnl`, `.udic`
- `.obj`, `.fbx`, `.abc`, `.usd*`
- `.png`, `.tga`, `.tif`, `.tiff`, `.psd`, `.jpg`, `.jpeg`, `.exr`, `.hdr`
- `.wav`, `.mp3`, `.ogg`, `.flac`, `.mp4`, `.mov`

Local LFS store after Stage 5H is approximately **`1.77 GB`** (`13,745` prior objects = `1.565 GB` + Stage 5H binaries `~211 MB`). Current **GitHub Free** plans include **`10 GiB` storage / `10 GiB` monthly bandwidth** ([GitHub Docs: Git LFS billing](https://docs.github.com/en/billing/concepts/product-billing/git-lfs)). Confirm available quota and spending budget before pushing LFS binaries; generated folders (`Saved/`, `Intermediate/`, `DerivedDataCache/`, `Builds/`, `node_modules/`, `.env`) are excluded via [`.gitignore`](.gitignore).

---

## 3. Playable Tamil Nadu Open-World Regions

All `8` regional open-world maps plus the Stage 4 prototype are registered and launchable from **Main Menu → `WORLD / REGIONS`**:

| Region | Map Asset | Extent | Status |
|---|---|---:|---|
| Western Ghats & Nilgiris | `L_TN_WesternGhats.umap` | `20.16 km` | `PLAYABLE (Stage 5A)` |
| Anamalai & Valparai | `L_TN_Anamalai.umap` | `8.06 km` | `PLAYABLE (Stage 5B)` |
| Kolli Hills & Eastern Ghats | `L_TN_KolliHills.umap` | `8.06 km` | `PLAYABLE (Stage 5C)` |
| Pachaimalai Hills | `L_TN_Pachaimalai.umap` | `8.06 km` | `PLAYABLE (Stage 5D)` |
| Kalrayan Hills | `L_TN_KalrayanHills.umap` | `28.22 km` | `PLAYABLE (Stage 5E)` |
| Javadi Hills (Jawadhu) | `L_TN_JavadiHills.umap` | `28.22 km` | `PLAYABLE (Stage 5F)` |
| Nilgiris Stage 4 Prototype | `L_TN_TestRegion_Nilgiris.umap` | Prototype | `PROTOTYPE (Stage 4)` |
| Shevaroy Hills (Yercaud) | `L_TN_ShevaroyHills.umap` | `20.16 km` | `PLAYABLE (Stage 5G)` |
| **Agasthyamalai & KMTR** | **`L_TN_Agasthyamalai.umap`** | **`32.256 km`** | **`PLAYABLE (Stage 5H)`** |

- **Planned (locked / unavailable):** `TN_DELTA`, `TN_PICHAVARAM`, `TN_CHETTINAD`, `TN_MAMALLAPURAM`, `TN_CHENNAI`, `TN_PASUMAI_THADAM`.
- **Stage 5H Highlights (`L_TN_Agasthyamalai`):** `50.46–1,818.68 m` Copernicus DEM GLO-30 DSM, `64` proxies, `64` HLODs, `16` PCG volumes (`109,574` instances), `39` waterbodies, `18` network ribbons, `6` dams, `43` bridges, `5` waterfalls, `14` bilingual POIs (zero Kani ancestral dwellings exposed), `10` wildlife habitats, `6` restricted-area nav blocks, shared sky/weather (`48.27 FPS` mean across `8/8` weather states at `1280×720`), `T_AGY_WorldMap_Atlas` (`1400×920`), GVAS save/continue, and C6.1 UI branding + `Replay Intro` singleton widget fix.

---

## 4. Repository Structure

```text
TheWhisperingWilds.uproject   # Unreal Engine 5.8.4 project descriptor (0 C++ modules)
Config/                       # Engine, rendering (D3D11 SM5), and input configuration
Content/
├── TheWhisperingWilds/       # Maps, Blueprints, UI, Cinematics, PCG, Materials, Audio
├── __ExternalActors__/       # World Partition external actor packages (Stages 4–5H)
└── __ExternalObjects__/      # World Partition external object packages
WorldData/
├── DEM/                      # 5 Copernicus GLO-30 DSM GeoTIFFs (source elevation)
├── Derived/                  # Heightmaps, hillshades, atlases, OSM extracts, benchmarks
├── Generated/                # Regional dam, reservoir, and road/river OBJ meshes
└── Scripts/                  # Python & PowerShell build, verification, and Git scripts
Docs/
├── Story/                    # Narrative bible, character roster, dialogue
└── World/
    ├── Stage5/ .. Stage5H/   # Stage-by-stage audits, manifests & verification reports
    └── Screenshots/          # Verified PIE & editor captures
unity/                        # Legacy Unity 6 snapshot (preserved read-only; active archive on unity-legacy-archive)
```

---

## 5. Development Status, Verification & Known Limitations

- **Active docs:** [DEVELOPMENT_PROGRESS.md](DEVELOPMENT_PROGRESS.md) · [CHANGELOG.md](CHANGELOG.md) · [AGENTS.md](AGENTS.md)
- **Latest Stage 5H reports:** `Docs/World/Stage5H/STAGE5H_FINAL_VERIFICATION.md`, `STAGE5H_GAMEPLAY_E2E_VERIFICATION.md`, `STAGE5H_FINAL_ASSET_MANIFEST.md`, `STAGE5H_C51_PERFORMANCE_AND_INPUT_VERIFICATION.md`, `STAGE5H_C61_POLISH_VERIFICATION.md`
- **Known limitations:**
  - Dedicated `Rain` / `HeavyRain` / `Thunder` SoundWaves are not yet authored (live WASAPI wind, forest, village, and waterfall audio are active).
  - UE `5.8` `LoadGameFromSlot` can crash on arbitrary corrupt non-GVAS bytes (valid GVAS save/continue works end-to-end).
  - Dynamic runtime `TXT_RegionStatus` on `WBP_WorldMap` still prints `(C5 DEV)` for Agasthyamalai.
  - Placeholder `TutorialTPP` mannequins and `bAudioPending = true` voice/music entries remain in the prototype character roster.

---

## 6. Legacy Unity Archive, License & Security

- Legacy Unity 6 source (`v1.0.0`) is preserved non-destructively on branch `unity-legacy-archive` (`f6a94003`). Do not develop active features inside `unity/`.
- **License:** MIT — see [LICENSE](LICENSE).
- **Contributing & Security:** [CONTRIBUTING.md](CONTRIBUTING.md) · [SECURITY.md](SECURITY.md).
