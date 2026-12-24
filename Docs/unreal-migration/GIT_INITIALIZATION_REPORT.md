# GIT INITIALIZATION REPORT — Stage 1.5

**The Whispering Wilds** — Unity 6 → Unreal Engine 5.8.4 + MetaHuman
Project: `D:\TheWhisperingWilds` · Blueprint-only · Engine 5.8.4
Executed: 2026-12-10

**Result: BASELINE COMMITTED.** Local repository only. No remote, no push, no publish.

---

## 1. Summary

| Item | Value |
| --- | --- |
| Repository status | **INITIALIZED** — new repo, previously absent |
| Repository path | `D:\TheWhisperingWilds\.git` |
| Branch | **`main`** |
| Commit hash (full) | `44d7e76a7ab9d230170dae962c8fe9334bcc537e` |
| Commit hash (short) | `44d7e76` |
| Commit message | `Initial Unreal Engine 5.8.4 project bootstrap` |
| Files in commit | 8 tracked files, 365 insertions |
| Git version | `2.56.0.windows.4` |
| Git LFS | **available** — `git-lfs/3.8.1` |
| LFS patterns configured | **37** |
| Working tree | **CLEAN** |
| Remotes | **NONE** (nothing to push to) |
| Repo size on disk | 0.03 MB |

---

## 2. Pre-flight checks

| Check | Result |
| --- | --- |
| `D:\TheWhisperingWilds` exists | ✅ |
| Existing `.git` present | ❌ none — clean slate, nothing overwritten |
| `git` installed | ✅ `C:\Program Files\Git\cmd\git.exe` |
| `git lfs` installed | ✅ `C:\Program Files\Git\cmd\git-lfs.exe` |

Contents at start: `Config\`, `Content\` (empty), `Intermediate\`, `Saved\`,
`DerivedDataCache\`, `TheWhisperingWilds.uproject`.

---

## 3. Repository configuration

`git init -b main` — branch created as `main` from the start, so no rename step was needed.

### Local config set (repo-scoped, not global)

| Setting | Value | Why |
| --- | --- | --- |
| `core.fileMode` | `false` | exFAT records no POSIX permission bits; without this every file looks modified |
| `core.autocrlf` | `false` | keeps Unreal `.ini`/`.uproject` bytes exactly as authored |
| `core.ignoreCase` | `true` | exFAT is case-insensitive |
| `core.longpaths` | `true` | Unreal asset paths exceed the 260-char Windows limit |
| `user.name` / `user.email` | repo-local placeholder | no global identity existed; **no global config was modified** |

### `safe.directory` — an exFAT consequence

Git refuses to operate on a repository whose directory it cannot prove is owned by the
current user. `D:` is exFAT and records no ownership, so every command failed with:

```
fatal: detected dubious ownership in repository at 'D:/TheWhisperingWilds'
```

**What I did:** ran each command with a per-invocation override
(`git -c safe.directory=D:/TheWhisperingWilds …`). This created **no persistent change** to
your global Git security configuration.

**What this means for you:** a plain `git status` in that folder will still fail. To work
normally you must one day run:

```powershell
git config --global --add safe.directory D:/TheWhisperingWilds
```

I did **not** run that. `safe.directory` is a security control, and weakening global Git
security config is your decision, not mine. The repo is committed and correct either way.

---

## 4. Git LFS

`git lfs install --local` — hooks installed for this repo only.

**37 patterns** registered in `.gitattributes` before any binary asset exists, so the first
MetaHuman import is tracked by LFS automatically rather than being committed as a raw blob
and rewritten later.

| Category | Patterns |
| --- | --- |
| Unreal packages | `*.uasset` `*.umap` `*.ubulk` `*.uexp` `*.uptnl` `*.udic` |
| Mesh / interchange | `*.fbx` `*.obj` `*.abc` `*.usd` `*.usdc` `*.usdz` |
| Audio | `*.wav` `*.mp3` `*.ogg` `*.flac` `*.aif` `*.aiff` |
| Cinematic source | `*.mov` `*.mp4` `*.avi` `*.m4v` `*.mkv` |
| High-bit-depth / HDR | `*.exr` `*.hdr` |
| Textures | `*.png` `*.tga` `*.tif` `*.tiff` `*.psd` `*.bmp` `*.jpg` `*.jpeg` `*.dds` |
| Character data | `*.dna` (MetaHuman DNA) `*.bvh` `*.groom` |

All entries carry `filter=lfs diff=lfs merge=lfs -text`.

**Caveat, stated plainly:** LFS is installed and configured, but it is **not yet exercised**.
No asset has been added, so no LFS object has been stored. First real proof comes with the
first `.uasset` commit — I will verify the object lands under `.git/lfs/objects` rather than
being stored as a raw blob, and report it then.

---

## 5. `.gitignore`

117 lines. Structure: generated output ignored; authored input always tracked.

### Ignored

- **Unreal build output** — `Binaries/`, `Intermediate/`, `DerivedDataCache/`, `Saved/`, `Build/Receipts/`
- **Compiled binaries** — `*.dll` `*.exe` `*.pdb` `*.lib` `*.exp` `*.obj` `*.o` `*.target` `*.modules` `*.dep` `*.so` `*.dylib`
- **IDE files** — `.vs/` `.vscode/` `.idea/` `*.sln` `*.suo` `*.user` `*.VC.db` `*.opensdf` `*.sdf` `*.code-workspace` `*.xcworkspace` `*.xcodeproj/`
- **Logs / temp / generated build files** — `*.log` `*.tmp` `*.bak` `*.orig` `*.rej` `*.swp` `*~` `*.dmp` `*.cache` `*.lock` `build.log` `Log*.txt`
- **Autosave / intermediate artefacts** — `AutoSaves/` `*.autosave` `*.sav` `*_BuiltData.umap`
- **Crash / automation output** — `Crashes/` `Automation/` `TestResults/`
- **OS noise** — `Thumbs.db` `Desktop.ini` `.DS_Store`
- **Secrets (defensive)** — `.env`, `*.pem`, `*.key`, `*.pfx`, `*.p12`, `*.keystore`, `*.jks`, `secrets.json`, `serviceAccount*.json`, `firebase-admin*.json`, `id_rsa*`, `credentials`, `.aws/`, `.npmrc`
- **Per-user config** — `Saved/Config/`, `UserSettings.ini`

### Explicitly NOT ignored (verified with `git check-ignore`)

| Path | Result |
| --- | --- |
| `TheWhisperingWilds.uproject` | **not ignored** ✅ |
| `Config/DefaultEngine.ini` | **not ignored** ✅ |
| `Content/` | **not ignored** ✅ |
| `Source/`, `Plugins/` | not ignored ✅ (will track when introduced) |

Ignore behaviour confirmed by `git status --ignored`: `Intermediate/`, `Saved/`,
`DerivedDataCache/` all correctly excluded.

---

## 6. Secret scan results

Scanned every candidate file for API keys, credentials, private keys, tokens, Firebase
service accounts and cloud provider secrets, before staging.

### Finding 1 — `SecurityToken` in `DefaultEngine.ini` · **REMEDIATED**

The Unreal editor auto-wrote this section into `Config\DefaultEngine.ini` during the Stage 1
launch:

```ini
[/Script/AndroidFileServerEditor.AndroidFileServerRuntimeSettings]
bEnablePlugin=True
bAllowNetworkConnection=True
SecurityToken=DFA1DB1B4B28BB487F1ECA9F634CCA0F
```

Assessment: a locally-generated authentication token for the **Android File Server**, an
Android-only device debug bridge. Not a cloud credential. But it is an authentication
record, it was machine-specific, and it had `bAllowNetworkConnection=True` — a network
surface this Windows-targeted project does not need.

Action, per your decision — **excluded before the first commit**, so it never entered
history:

- `bEnablePlugin=False`
- `bAllowNetworkConnection=False`
- `SecurityToken` line removed
- a comment left in place explaining why

### Finding 2 — no other secrets

Second scan after remediation: **no API keys, private keys, passwords, bearer tokens or
Firebase service accounts** in any tracked file.

`SemanticSearch` remains unconfigured (`CAPTION API KEY MISSING` / `EMBED API KEY MISSING`
in the editor log) — deliberately left unset. No credentials were added.

### Finding 3 — generated directories clean

Scanned `Intermediate/`, `Saved/` and `DerivedDataCache/` for credential patterns as a
defence-in-depth check, even though they are ignored: **no secrets found**.

Note: `Saved/` contains editor logs from the Stage 1 launch. They are ignored and were not
staged.

---

## 7. Working tree

```
$ git status --porcelain
(no output — clean)
```

| Snapshot | State |
| --- | --- |
| Before staging | 8 untracked candidate files |
| Staged | 8 files, 365 insertions |
| After commit | **clean** |
| Re-checked after ~1 min with editor running | **still clean** |

The live editor (PID 4176) did **not** rewrite `DefaultEngine.ini` after the commit. The
AndroidFileServer section could still be rewritten on editor shutdown — it would then
appear as a dirty file and be handled deliberately, not silently committed.

---

## 8. Remaining risks

### R1 — The repository is on a removable exFAT volume · MEDIUM

`D:` is exFAT, `DriveType: Removable`, 114.6 GB. Free: 78.5 GB.

My earlier recommendation of `D:` was based on free space alone; I did not check the
filesystem type. That was an error in the Stage 0 audit and it is recorded here.

Consequences:

- No journaling. Pulling the drive while Git writes can corrupt the repository — the very
  thing that is supposed to be the safety net.
- No ownership metadata (hence the `safe.directory` problem above).
- No POSIX permission bits (`core.fileMode=false` compensates).
- No symlink support.
- Slower asset writes and derived-data-cache performance for Unreal.
- Weaker data integrity than NTFS in general.

Mitigation taken: `core.*` settings tuned for exFAT; repo kept tiny (0.03 MB); commits are
small and frequent. **Unresolved by choice** — you elected to proceed and revisit before
Stage 3.

### R2 — `Content/` is empty and therefore untracked · LOW

Git cannot represent an empty directory. `Content/` exists on disk, is not ignored, and is
absent from the commit only because it holds no files. Unreal recreates it on launch, so
nothing is lost. First asset committed will populate it. I did **not** invent a `.gitkeep`,
to respect "do not modify project content".

### R3 — Placeholder commit identity · LOW

No Git identity existed. I set a repo-local placeholder
(`The Whispering Wilds Migration <migration@thewhisperingwilds.local>`). Your global config
is untouched. Amend the author later if you want your own name on the baseline:

```powershell
git commit --amend --reset-author
```

### R4 — LFS behaviour unproven · LOW

37 patterns configured, zero LFS objects stored. The mechanism is untested until the first
binary asset. Will be verified and reported at that point.

### R5 — exFAT and Unreal is not a supported configuration · MEDIUM

Epic does not document exFAT as a supported project volume. Some Unreal features
(World Partition streaming, DerivedDataCache throughput, asset registry performance) are
known to behave poorly on non-NTFS. Not observed yet — the project holds no content.
Expect it to matter from Stage 3 onward.

### R6 — No CI, no remote, no backup · MEDIUM

The repository is local-only by instruction. It protects against agent mistakes but not
against drive failure, drive loss, or corruption. A local repo on removable media is a
single point of failure.

### R7 — `DefaultEngine.ini` may be rewritten by the running editor · LOW

The editor is still running (PID 4176). If it rewrites the AndroidFileServer section on
shutdown, the working tree will become dirty. This is visible and recoverable, not silent.
Re-running the secret scan before any future commit will catch a re-added token.

---

## 9. What was NOT done

- **No remote added.** `git remote -v` → empty.
- **No push, no publish, no GitHub.**
- **No MetaHuman asset created.** `Content/` is empty.
- **No Blueprint created**, no asset imported, no gameplay content.
- **No MCP tool discovery performed.**
- **No Unreal engine files modified.**
- **No global Git config changed.**

---

## 10. Ready for the next step

| Component | State |
| --- | --- |
| Git repo | `main` @ `44d7e76` |
| Working tree | clean |
| LFS | installed, 37 patterns, 0 objects |
| Unreal editor | running, PID 4176, responding |
| MCP listener | `127.0.0.1:8000` — alive, loopback only |
| `Content/` | empty |
| Unity source | untouched |

**Stopped here** as instructed. No MCP discovery, no content migration.

Next session: restart OpenCode so the `unreal` MCP server is loaded, then authorise
read-only tool discovery across the 53 registered toolsets. First action will be enumeration
of tool schemas — no tool called before it appears in that output.
