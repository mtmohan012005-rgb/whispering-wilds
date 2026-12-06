# Local Setup — The Whispering Wilds

How to run and test this project on a Windows development machine.

## Prerequisites

- Windows 11 64-bit (target development machine: Intel Core i3-N305, 8 GB RAM)
- **Unity 6000.6.3f1** (exact version in `unity/ProjectSettings/ProjectVersion.txt`;
  opening with a different editor may upgrade project assets/settings)
- Node.js >= 18 (see `engines` in `package.json`) and npm
- Git

## Unity game (client)

1. Open the **`unity/`** folder as the Unity project — via Unity Hub, or run
   `Launch-Game-Unity.ps1` from the repository root.
2. On first open Unity rebuilds the `unity/Library/` import cache. This is slow
   (tens of thousands of files) and expected; `Library/` is generated, gitignored,
   and must not be committed.
3. Play entry point is the Boot scene:
   `unity/Assets/_Project/Scenes/00_Boot.unity`, followed by
   `01_StateMap_TamilNadu.unity` and the ten region scenes.

## Backend server (multiplayer / cloud save)

1. Copy the environment template and fill in real values locally:
   `cp .env.example .env` — **never commit `.env` or any real database file.**
2. Install dependencies: `npm ci`
3. Start the server: `npm start` (runs `server.js`; tests use port 3000 via
   `TEST_SERVER_PORT`).
4. Local authentication data lives in `server/data/auth_database.json`
   (created automatically by `server/auth/db.js`). It is gitignored on purpose:
   it contains local user/session data and must never be committed. Production
   mode additionally requires PostgreSQL via `DATABASE_URL` (see
   `server/auth/db.js`); without it the server runs in local file mode.

## Tests

- `npm test` — full suite (`scripts/run-all-tests.js` auto-starts and stops the server)
- `npm run validate` — game + production + data verification
- `npm run test:backend` / `test:cloudsave` / `test:monitoring` — focused backend suites
- `npm run assets:validate` / `animations:validate` / `textures:validate` — asset pipelines
- Unity EditMode/PlayMode tests live in `unity/Assets/_Project/Tests/` and require
  a licensed Unity Editor; the GitHub Unity workflow performs static validation only.

## Release candidate build

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/package-release.ps1 -Version 1.0.1
```

Outputs `artifacts/releases/TheWhisperingWilds-v1.0.1-windows-x64.zip` plus a
`RELEASE_MANIFEST-<version>.json` provenance file. The published v1.0.0 release
identity must never be overwritten. Play a candidate with
`Play-Candidate-Build.bat` or `scripts/launch-candidate-playtest.ps1`, which
verifies the ZIP hash/manifest before extracting and launching.

## Known limitations

- Full first-import, PlayMode tests, NavMesh baking, and 30 FPS verification on
  the i3-N305 target hardware require a licensed Unity Editor run — CI does not
  execute Unity compilation or gameplay tests.
- Human Tamil/English dialogue recordings are not yet complete; generated
  placeholder audio must not be presented as recorded dialogue.
