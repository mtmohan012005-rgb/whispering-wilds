# AGENTS.md

Guidance for coding agents operating in `D:\TheWhisperingWilds`.

## Authoritative Project & Engine

- **Game:** The Whispering Wilds (காட்டு வழி / தடம்)
- **Active Engine:** **Unreal Engine `5.8.4` ONLY** (`TheWhisperingWilds.uproject`, `"Modules": []`, Blueprint-first, `D3D11 SM5`, `Nanite=False`)
- **Authoritative Unreal Branch:** `unreal-main` (development branches e.g. `stage5h-agasthyamalai`)
- **Legacy Unity Policy:** `unity/` and branch `unity-legacy-archive` (`f6a94003`) are **preserved historical artifacts only**. Never open, edit, build, import from, or delete `unity/`, `assets/`, `server/`, or legacy Unity files unless explicitly instructed.

## Repository Layout

- `TheWhisperingWilds.uproject` — UE `5.8.4` descriptor (zero C++ modules; `10` enabled plugins).
- `Config/` — Engine, renderer, and input config.
- `Content/TheWhisperingWilds/` — Maps, Blueprints, UMG widgets, Cinematics, PCG graphs, Materials, Audio.
- `Content/__ExternalActors__/`, `Content/__ExternalObjects__/` — World Partition packages (never delete or manually rename).
- `WorldData/DEM/` — Source Copernicus GLO-30 DSM GeoTIFFs (preserve intact).
- `WorldData/Derived/` — Heightmaps, hillshades, atlases, OSM extracts, benchmark JSONs.
- `WorldData/Generated/` — Regional dam, waterbody, and network `.obj` meshes.
- `WorldData/Scripts/` — Reproducible Python & PowerShell automation/verification scripts.
- `Docs/World/Stage5/` .. `Docs/World/Stage5H/` — Stage-by-stage audits, manifests, and verification reports.
- `Docs/Development/Stage3/` — Pre-existing untracked docs; **always preserve untouched and excluded** unless explicitly requested.

## Mandatory Safety & Verification Rules

1. **No destructive Git operations:** Never run `git reset --hard`, `git clean`, `git push --force`, `git add .`, or `git add -A`. Never amend historical commits or push to `origin/main` or `unity-legacy-archive`.
2. **Exact changed-file manifests:** Always stage explicit path lists, reconcile exact added/modified/deleted counts, run `git diff --cached --check`, and verify each commit's file list.
3. **Git LFS for binaries:** Ensure `.uasset`, `.umap`, `.png`, `.obj`, `.wav`, `.tif`, and all binary extensions listed in `.gitattributes` resolve to `filter: lfs` and pass `git lfs fsck --pointers`. Never bypass LFS or use `GIT_LFS_SKIP_PUSH=1` unless explicitly approved by the user.
4. **Checkpoint verification before reporting done:** Run cold-reload persistence checks, `MAP CHECK` (`0 Error(s), 0 Warning(s)`), PIE verification, visual screenshot inspection, and prior-region regression checks (e.g., `L_TN_ShevaroyHills`). Confirm `dirty=[]` before shutting down Unreal Editor.
5. **Memory & hardware discipline:** Target baseline is Intel Core i3-N305, Intel UHD Graphics, `7.75 GiB` RAM. Keep `Nanite=False`, `D3D11 SM5`, and `1280×720` benchmark targets (`>= 32 FPS` mean). Never terminate user browser tabs.
6. **Bilingual UI & cultural integrity:** Keep English and Tamil UTF-8 strings consistent. Clearly label `[REAL]` vs `[FICTIONAL]` vs `[RESTRICTED]` POIs and never expose sensitive ancestral dwellings.
7. **Secrets & generated artifacts:** Never commit `.env`, keys, tokens, `Saved/`, `Intermediate/`, `DerivedDataCache/`, `Builds/`, crash dumps, logs, or `__pycache__/`.
8. **Asset path integrity:** Never move, rename, or reorganize `.uasset`/`.umap` files or `WorldData/` paths merely for aesthetics — preserve `/Game/...` Blueprint references.
