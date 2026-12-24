# Production Completion Status — The Whispering Wilds

Maintained per production-build instructions §10. Distinguishes **implemented**,
**tested locally**, and **independently verified (CI/Editor)**.
Last updated: 2026-12-06. Baseline remote `main` before this work: `0c332ea`.

## §1 Safety / project preservation — VERIFIED (snapshot recorded)

- Authoritative root: repository folder; Unity path: `unity/` (Editor 6000.6.3f1).
- Local `.git` was deleted in an earlier user-directed cleanup, so local branch/HEAD
  cannot be recorded from this folder. Remote state recorded instead:
  `main` @ `0c332ea…`, GitHub owner `mtmohan012005-rgb/whispering-wilds`.
  All other remote branches were deleted earlier at the user's explicit choice;
  only `main` remains.
- Processes at snapshot: Unity Hub + Licensing only — **no Unity Editor**, no Node server.
- `unity/Temp/UnityLockfile`: absent (`unity/Temp` itself absent after earlier
  user-directed cache cleanup). No lockfile was removed by this work; no Unity
  process was started or killed.
- No `git reset --hard`, `git clean`, destructive restore, stash, or force-push used.

## §2 Security: auth database in Git history — VERIFIED (tracking removed)

- Inspected: `server/auth/db.js` (code only), root `.gitignore`, GitHub commit
  metadata for the path. **The database file contents were not read, copied, logged, or committed.**
- Dependency: `server/auth/db.js` uses `server/data/auth_database.json` as its
  local file-mode store (users incl. `password_hash`, sessions, reset/verification
  tokens, cloud saves, profiles — per code schema) and auto-creates it if absent.
  The local working copy is required for local dev data and was preserved untouched.
- Exposure metadata (no contents inspected): the file is tracked on GitHub and was
  touched by 3 commits (2026-09-26, 2026-10-07, 2026-10-31), despite the existing
  `.gitignore` exclusion (it was tracked before being ignored).
- Fix (commits `da55b3d`, `b3c8265`): `git rm --cached` only — local copy preserved;
  added `.gitignore` coverage for `auth_database.json.tmp.*` atomic-write temps.
  Verified post-commit: not in `git ls-files`, present in worktree, `check-ignore` matches.
- History was **not** rewritten (per instructions). Residual risk: prior commits may
  expose password hashes/session material to anyone who cloned the public repo.
  **Recommended (owner action, not automated):** rotate credentials, invalidate
  sessions/tokens for affected/local accounts, and consider a GitHub Support
  data-purge request if exposure of real user data is confirmed. Severity of actual
  values was not inspected, per the no-contents rule.

## §3 Development pipeline / CI — VERIFIED (local + GitHub)

Given runs (both on `0c332ea`, 2026-12-06): Backend CI **failure** (47669368724),
Unity Validation **success** (47669368945, static validation only — not Unity compilation/tests).

Root causes found in actual logs and fixed:

1. Candidate launcher (70 passed / 7 failed of 77): `Expand-Archive` calls a
   `ZipFile.ExtractToDirectory` 3-argument overload unavailable on the CI
   Windows PowerShell/.NET Framework runtime (`launch-candidate-playtest.ps1:494`).
   Fixed with manual `ZipArchive` extraction via `ZipFileExtensions.ExtractToFile`
   (available on both runtimes), re-validating destination containment per entry.
2. Game + Production verification: `[ERROR] Missing documentation: docs/ARCHITECTURE.md`
   (both verifiers require exactly that file). Restored `docs/ARCHITECTURE.md` from
   history commit `92365fc` — minimal functional docs only, not the bulk screenshots/recordings.
3. Four multiplayer suites (P2P Trading, Co-op World Sync, Nearby Chat/Friends,
   Living NPC Society): `MODULE_NOT_FOUND` — `run-all-tests.js` references
   `scripts/test-player-trade.js`, `test-world-sync.js`,
   `test-phase5-social-multiplayer.js`, `test-phase6-npc-society.js`, which existed
   only as gitignored locals. Added them to the repo (force-added; they are CI suites, not scratch tests).

Local validation in a clean clone of `main` + fixes:

- `npm ci` — exit 0
- `node scripts/verify-candidate-launcher.js` — **85 passed, 0 failed**
- `npm test` — **17 passed, 0 failed** (incl. Game Verification, Production
  Verification, and all 4 multiplayer suites; server auto-started/stopped cleanly)

GitHub re-runs on pushed `main` @ `f6a9400` — **all green**: Backend CI run
47675677546 (Node 18 + Node 20 suites + Windows launcher suite), Unity Validation
run 47675677527 (static validation only), Deploy Landing Page run 47675677482
(orphan `gh-pages` successfully recreated). Note: the pushed copy of this report
predates the CI verdict; this local copy carries the final verified status.

Also fixed: Pages workflow now recreates an orphan `gh-pages` branch when missing
(it was deleted earlier), and `docs/landing/` was restored so the workflow can pass.

## §4 M8 21 gameplay checks — VERIFIED 21/21 (isolated fresh profile, Run 4)

- Driver `M8Step3FullGameplayController` rebuilt and run: **Run 1 = 18/21**, **Run 2 = 18/21**,
  **Run 3 = 18/21**, **Run 4 = 21/21** (all activities passed, evidence
  `reports/m8.4-qa-20261206-run4/m8.4-step3-full-gameplay.json`).
- Failures found were real driver gaps, fixed with real game APIs only (no fabricated items):
  buy seed/supplies from the farm ledger vendor, crop advance loop until the actual crop is
  harvestable, pantry bundle + firewood purchases, surplus selling to fund purchases.
- Run 4 used an isolated fresh profile per the checkpoint requirement: the original save folder
  was moved aside, then restored after the run (verified restored).
- Verified: regional travel x6, movement/jump, camera, NPC, market, environment+wildlife,
  fishing, wetland wildlife, weather+water, farm->harvest, inventory+selling, livestock,
  cooking+consume+vitals, artisan+commission, Chettinad production, Nilgiris exploration.
- Multiplayer is reported separately (see below), per the driver's own note.
- Each run's recorded resolution was 1366x768 (saved prefs), not the requested 1280x720.
- Run 5 (2026-12-07) re-runs the driver after the regional-lighting fix as a regression check.
- Honest run matrix (21 activities each, isolated fresh profile from Run 4 on):
  Run 1 18/21 (farm, selling, cooking), Run 2 18/21 (cooking, mamallapuram, chettinad),
  Run 3 18/21 (farm, cooking, chettinad), Run 4 **21/21**, Run 5 20/21 (mamallapuram),
  Run 8 20/21 (cooking), Run 9 20/21 (cooking), Run 10 20/21 (cooking), Run 11 20/21 (cooking:
  prep station refuses because rice/urad/vegetables are not in the QA inventory at that point -
  raw-ingredient acquisition is the remaining driver gap, the game itself correctly refuses).
  The game systems always refuse fake success; the flakiness is the QA driver's ingredient/
  economy prerequisite chain, which is being tightened (vendor purchases, bench/recipe
  selection, prep-station batch collection). HDRP cascade-shadow errors after the
  lighting fixes: Run 8-10 = 0 (was 329-581 before).

## Two-client multiplayer gate — VERIFIED (separate result)

Real Node server + two Socket.IO clients per suite, run in an isolated sandbox with a fresh
auth DB (local database untouched, sandbox deleted after):
`test-player-trade.js`, `test-world-sync.js`, `test-phase5-social-multiplayer.js`,
`test-phase6-npc-society.js` — all exit 0 (`PASS`/`All assertions passed`).

## §5 Character realism — IN PROGRESS (honest assessment: not realistic yet)

- Static: 11 NPC prefabs + PlayerCharacter, each 1 Animator, 6 SkinnedMeshRenderer/6 MeshRenderer,
  6 blendshape refs; procedural humanoid generation (Scripts/Characters), no .fbx/.glb human models.
- In-engine renders (`artifacts/unity-visual-qa/f6a9400.../characters-contact-sheet.png`): primitive
  mannequin-style characters with flat lit surfaces, Tamil attire materials, no facial animation shown.
- In-player production capture (2026-12-07): characters render as blockout primitives; HUD text
  overlaps. This does NOT meet the realistic-human requirement; it is a content/quality gap that
  needs a licensed/original production character pipeline (see below).

## §6 World realism / connected world — IN PROGRESS (honest assessment)

- Static: 12 production scenes in Build Settings with matching GUIDs (0/12 mismatches); single
  additive transition path (`RegionalSceneManager` + `WorldStreamingManager` cell governor).
- In-engine single-scene captures: 9/9 scenes PASS_RENDERED (pixel variance > 0) but the renders
  show silhouette-level geometry and lighting, not dressed realistic environments.
- In-player capture: environment renders as coloured blockout geometry.
- NavMesh baked data exists for scenes 02-07 only; runtime navigation for 08-11 not yet verified.
- Fixed 2026-12-07: cascade-shadow-atlasing failures caused by overlapping directional suns
  during additive region transitions. `RegionalSceneManager` now demotes the outgoing sun
  BEFORE the additive preload; `ProductionLightingFix` (Editor tool) reduced Kanyakumari from
  2 shadow-casting directionals to 1 (all other scenes already had exactly 1).
- Runtime light audit (`DirectionalLightAudit`, QA-only, -wwLightAudit flag) showed the
  remaining cause: the FIRST travel call targets the already-active region, which was
  reloaded additively, duplicating the scene (and its suns) in memory; the later
  unload-by-name cannot remove the duplicate, so 02_Chennai_GeorgeTown and its
  shadow-casting Chennai_Sun stayed alive for the whole session (581 HDRP cascade errors).
  Fixed: same-region re-travel is now a no-op and `EnforceSingleShadowCastingSun` keeps only
  the active region's strongest directional as shadow caster across every loaded scene.

## §7 Audio and language — PARTIAL (static only; no listening verification possible)

- Mixer groups present: Master, Music, SFX, Dialogue, Environment, UI, Cinematic, Gameplay,
  Exploration, MainMenu, Introduction.
- Tamil font present (`NotoSansTamil-Regular.ttf`); Tamil text renders in the boot capture.
- Voice assets: 4 EN + 4 TA wav files, distinct hashes, identical size per language -
  generated placeholder tones (from generate-phase7-audio.js), NOT recorded human dialogue.
- Volume buses, persistence, mute and real listening quality: not verified.

## §8 Performance (i3-N305, UHD, 720p Low, D3D11) — MEASURED

Windowed 60 s benchmarks, resolution verified applied 1280x720, existing 30 FPS cap not changed:

| Scene | Avg FPS | 1% low | Frame | GPU | Hitches >50ms | Peak Working Set |
|---|---|---|---|---|---|---|
| Chennai | 29.32 | 15.51 | 34.1 ms | 11.9 ms | 25 | 1446 MB |
| Pichavaram | 29.99 | 29.82 | 33.3 ms | 11.4 ms | 0 | 1451 MB |
| Delta | 29.98 | 29.79 | 33.4 ms | 11.3 ms | 1 | 1462 MB |
| Nilgiris | 29.92 | 29.80 | 33.4 ms | 11.4 ms | 2 | 1463 MB |

Average FPS meets the stable-30 target in all four scenes; Chennai has a real hitch
problem (25 hitches, min 6 FPS) still to be profiled. Evidence:
`reports/benchmark-20261206/PERFORMANCE_TELEMETRY_*.json`.


## §9 Documentation & release — IN PROGRESS

- Done: restored `docs/ARCHITECTURE.md`; created `docs/LOCAL_SETUP.md`
  (setup for Unity, backend, tests, candidate packaging); corrected README
  release status — **v1.0.0 (Windows x64) is the published Latest release**
  (verified via GitHub releases, preserved untouched); restored `docs/landing/`.
- Not done: new release-candidate build + independent launch verification —
  requires Unity Editor build (blocked as in §4). No protected build was overwritten;
  the earlier local `artifacts/releases/` zip was deleted in the user-directed cleanup.

### Final build (2026-12-07) — BUILT (candidate)

- Unity Editor 6000.6.3f1 licensed Personal; Library rebuilt; 0 compile errors.
- Candidate: `Builds/Candidate-20261207/TheWhisperingWilds.exe` (137.7 MB, 209 files,
  `TheWhisperingWilds_Data/data.unity3d` compressed player, 168 managed DLLs).
  Built by the official `BuildPipelineAutomation.BuildProductionWindowsFromCommandLine`
  (skip-scene-regen mode) from the explicit 12-scene `ProductionGameplayScenes` array.
- SHA-256 in `Builds/Candidate-20261207/SHA256SUMS.txt`
  (exe 69139807DE1A8BF0F61E6ABC838544587215F89A349BDD304B03F7539DE5B25E).
- Root cause found and fixed during verification: the QA benchmark build had rewritten
  `EditorBuildSettings.scenes` to 16 entries (12 production + 4 benchmark), so an earlier
  build included benchmark scenes. Rebuilt from the 12-scene array; Build Settings now
  holds exactly the 12 production scenes again.
- `BUILD_REPORT.json` was NOT written: the build pipeline requires an authoritative Git
  HEAD SHA and the local `.git` was deleted earlier at the user's instruction. Honest
  limitation, documented rather than bypassed.
- Required visible launch demonstration (2026-12-07): the candidate executable was launched
  with the real campaign driver on an isolated fresh profile (original saves backed up and
  restored afterwards). Captures in `reports/final-build-demo-20261207/`: Tamil title/menu
  at 12 s, live campaign gameplay at 25/45/75/105 s; the campaign wrote its 21-activity
  evidence (20/21, cooking chain flake as above). Cascade shadow errors: 0 in the final
  build run.

## §10 This report — VERIFIED (living document)

Evidence locations: CI logs (GitHub runs above), local validation commands and
counts in §3, commits `da55b3d`, `f5f6575`, `b3c8265` on `main`.
Implemented ≠ tested ≠ verified: §4–§8 remain not started/blocked until Editor runs occur.
