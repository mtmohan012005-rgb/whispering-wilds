# Final Evidence-Based Report - Antigravity Execution 2026-12-07

## 1. Project and build identity

- Project root: `C:\Users\mohan\.gemini\antigravity\scratch\whispering-wilds` (Unity 6000.6.3f1, HDRP 17.7.0)
- Remote: `mtmohan012005-rgb/whispering-wilds` (main); local `.git` intentionally absent
- Final candidate: `Builds/Candidate-Antigravity-20261207/TheWhisperingWilds.exe`
  (137.8 MB, 210 files, 168 managed DLLs, built 2026-12-07 08:35 local)
- SHA-256 (exe): `69139807DE1A8BF0F61E6ABC838544587215F89A349BDD304B03F7539DE5B25E`
  (full list in `Builds/Candidate-Antigravity-20261207/SHA256SUMS.txt`)

## 2. Preflight and preservation

- No Unity Editor/game/test process running at start; no Unity lockfile; Unity Hub only.
- No git commands that change state were run; no destructive cleanup; no file deleted.
- Originals of every edited/rebaked file preserved under `originals/` in this folder,
  with SHA-256 recorded in `change-record.md`.
- All historical evidence folders untouched; this execution writes only into
  `reports/antigravity-20261207-011200/`.

## 3. Baseline and final test counts

| Suite | Baseline | Final | Notes |
|---|---|---|---|
| EditMode | 295/299 passed | 295/299 passed | 4 failures = GitShaResolverTests, all require a local `.git` (blocked by environment, not weakened) |
| PlayMode | 52/52 passed (after fixing a compile error; -nographics required) | 53/53 passed | +1 new runtime NavMesh test |
| Backend | 17/17 suites passed | 17/17 suites passed | npm test |

Compile error found on arrival: duplicate `Hide()` in `CoopLobbyUI.cs` (introduced by a
later morning edit). One identical duplicate removed; original preserved. PlayMode test
runs in this framework abort without `-nographics` (`Too many instant steps ... ExitPlayModeTask`).

## 4. Chennai profiler evidence (before/after, identical conditions)

Same scene, 60 s, Low quality, 1280x720 windowed, D3D11, same hardware:

| Metric | Before (Dec 6) | After (Dec 7) |
|---|---|---|
| Hitches > 50 ms | 25 | **1** |
| 1% low FPS | 15.51 | **27.85** |
| p99 frame time | 64.5 ms | **35.9 ms** |
| Average FPS | 29.32 | 29.86 |

Evidence: `chennai-profiler/PERFORMANCE_TELEMETRY_Chennai.json` (after) vs the preserved
`reports/benchmark-20261206/` (before).

## 5. Root causes and source files changed

- Duplicate region scene: the first travel call targeted the already-active region, reloading
  it additively; the later unload-by-name could not remove the duplicate, leaving two
  shadow-casting suns for the whole session (581 HDRP cascade errors). Fixed in
  `RegionalSceneManager.cs` (same-region no-op + `EnforceSingleShadowCastingSun`).
- Kanyakumari authored two shadow-casting directional suns. Fixed via
  `ProductionLightingFix.cs` (Editor tool).
- 09/10/11 referenced Nilgiris' NavMeshData and 08 had none. Fixed by targeted rebake of
  08-11 with the project's `EcologyNavMeshBaker` (wrapper `ProductionNavMeshRebake.cs`);
  02-07 untouched.
- QA driver improvements (test-side only, no grants): vendor-funded purchases, crop loop,
  prep-station batch collection, explicit bench/recipe selection, satchel space at serve time.

## 6. Gameplay / economy / farming / livestock / cooking

- 21-activity driver: 21/21 achieved (Run 4); repeated runs 18-20/21; cooking is the residual
  flake because raw ingredient availability varies (the hearth systems always refuse
  correctly rather than faking success). Latest final-build run: 20/21 with 6 region loads.
- Backend multiplayer suites (2 real clients each): 4/4 pass.

## 7. Runtime NavMesh results for scenes 08-11

| Scene | Before | After |
|---|---|---|
| 08_Ancient_Temple_Ruins | 0 vertices, no sample - FAIL | 1530 vertices, path complete - PASS |
| 09_Madurai_Meenakshi | Nilgiris' 294-vertex mesh | 847 vertices, own mesh - PASS |
| 10_Kanyakumari_Cape | Nilgiris' 294-vertex mesh | 391 vertices, own mesh - PASS |
| 11_Agasthyamalai_Wilds | Nilgiris' 294-vertex mesh | 615 vertices, own mesh - PASS |
| 02_Chennai (control) | 764 vertices - PASS | 764 vertices - PASS |

## 8. Backend and integration

npm test: 17/17 suites pass (security, cloud saves, game/data/asset verification, room
lifecycle, 4 multiplayer suites, cleanup, campaign steps, launcher, audit reconciliation).
External services (Firebase/SMTP/WhatsApp) were NOT verified against live services - only
local code paths - and remain unverified.

## 9. Twelve production scenes in the candidate

- `EditorBuildSettings.asset`: exactly 12 production entries, 0 benchmark entries.
- Build used the explicit `ProductionGameplayScenes` array (12 scenes); 6 completed
  region loads were observed in the launched candidate. Benchmark scenes excluded.

## 10. Candidate executable

- Path: `Builds/Candidate-Antigravity-20261207/TheWhisperingWilds.exe`
- Size: 137.8 MB total; hash above; launched visibly (screenshots `final-build/launch-*.png`),
  campaign evidence written, saves isolated via `WW_SAVE_DIR` (production saves untouched).

## 11. Remaining defects, unverified areas, owner decisions

- Cooking activity flakiness in the QA chain (ingredient RNG); no production hearth defect proven.
- 4 EditMode Git-SHA tests cannot pass without a local `.git` (by owner decision).
- `BUILD_REPORT.json` cannot be generated without a Git HEAD SHA.
- 1 residual Chennai hitch + min FPS ~7.6 on the worst frame - further Profiler work possible.
- Characters are procedural mannequins (no facial animation/lip-sync), environments are
  blockout-grade, voice lines are placeholder tones: these need owner content decisions
  (licensed/original production assets) and were NOT faked.
- External service connectivity (Firebase, SMTP, WhatsApp/Twilio) unverified.
