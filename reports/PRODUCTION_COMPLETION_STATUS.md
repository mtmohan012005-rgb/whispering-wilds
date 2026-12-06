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

## §3 Development pipeline / CI — VERIFIED locally; GitHub re-run pending this push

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

Also fixed: Pages workflow now recreates an orphan `gh-pages` branch when missing
(it was deleted earlier), and `docs/landing/` was restored so the workflow can pass.

## §4 M8 21 gameplay checks — NOT STARTED / BLOCKED

- Controller exists: `unity/Assets/_Project/Scripts/Profiling/M8Step3FullGameplayController.cs`.
- Blockers (exact): no Unity Editor run is possible until the project is re-imported
  (`unity/Library/` was deleted in the earlier user-directed cleanup — first Editor
  open rebuilds it, a long one-time import the user has deferred); prior `artifacts/`
  evidence (incl. Run10 and the Mamallapuram satchel-capacity record) was deleted in
  that same user-directed cleanup. No success telemetry was fabricated.
- Next step when Editor is available: reproduce Run10, investigate satchel capacity,
  then run the 21 real player workflows with per-check evidence.

## §5 Ten-region world — NOT STARTED (existence verified only)

- Verified by filesystem: `00_Boot`, `01_StateMap_TamilNadu`, and all ten region
  scenes (Chennai, Pichavaram, Thanjavur, Chettinad, Mamallapuram, Nilgiris,
  Ancient Temple Ruins, Madurai Meenakshi, Kanyakumari, Agasthyamalai) plus four
  `WW_Benchmark_*` QA scenes exist under `unity/Assets/_Project/Scenes/`.
- Transitions, spawns, NavMesh, streaming, and memory behavior are **not verified** —
  they require Editor play-mode runs (blocked as in §4). No scene was replaced with placeholders.

## §6 Character/environment realism — NOT STARTED

Requires in-game rendering inspection in the Editor (blocked as in §4).
No photorealism or facial-animation claim is made.

## §7 Audio system — NOT STARTED (files present, runtime unverified)

Mixer/assets/scripts from the latest-work push (e.g. `WW_AudioMixer.mixer`,
`Scripts/Audio/`, Resources/Audio categories) exist in tree but volume buses,
persistence, mute behavior, and dialogue authenticity were not runtime-verified.
Placeholder/generated audio is not claimed as recorded human dialogue.

## §8 Performance (i3-N305, 720p Low, 30 FPS target) — NOT STARTED / BLOCKED

Requires licensed Editor + Profiler runs on the target hardware (blocked as in §4).
No FPS claim is made.

## §9 Documentation & release — IN PROGRESS

- Done: restored `docs/ARCHITECTURE.md`; created `docs/LOCAL_SETUP.md`
  (setup for Unity, backend, tests, candidate packaging); corrected README
  release status — **v1.0.0 (Windows x64) is the published Latest release**
  (verified via GitHub releases, preserved untouched); restored `docs/landing/`.
- Not done: new release-candidate build + independent launch verification —
  requires Unity Editor build (blocked as in §4). No protected build was overwritten;
  the earlier local `artifacts/releases/` zip was deleted in the user-directed cleanup.

## §10 This report — VERIFIED (living document)

Evidence locations: CI logs (GitHub runs above), local validation commands and
counts in §3, commits `da55b3d`, `f5f6575`, `b3c8265` on `main`.
Implemented ≠ tested ≠ verified: §4–§8 remain not started/blocked until Editor runs occur.
