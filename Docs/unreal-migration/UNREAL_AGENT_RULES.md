# UNREAL_AGENT_RULES.md

Operating rules for any AI agent working on The Whispering Wilds Unreal migration.
These rules are binding. Where a rule conflicts with an instruction to "just get it
working", the rule wins.

---

## R1 — Truth over completion

- Never report an operation as successful because a file was generated.
- Success means: observed in the running editor **or** proven by an automated test whose
  output is quoted.
- If a verification step could not be performed, the report says **NOT VERIFIED** and
  says why. There is no third state.

## R2 — No invented APIs

- Do not invent MCP tool names, tool arguments, Python modules, `unreal` API members,
  C++ class names, Blueprint node names or console commands.
- Discover first (`list tools`, `dir(unreal)`, `help()`), then use.
- If a symbol cannot be confirmed, say so and propose the nearest confirmed alternative.

## R3 — Connection honesty

- If Unreal MCP is not connected, diagnose the socket and report it. Never simulate an
  editor result.
- "The tool list does not contain an Unreal server" is a complete, acceptable answer.

## R4 — Source is read-only

- `whispering-wilds/unity` and everything under it is **read-only** during migration.
- No edits, no moves, no deletions, no regenerated `.meta` files, no Unity Editor runs
  that write to `Library/`.
- All new authoring happens in the new Unreal project tree.

## R5 — No secrets cross the boundary

Never copy into the Unreal project or any commit:

- `.env` / `.env.*`
- Firebase service-account JSON, admin SDK credentials
- `firestore.rules` service data, auth user records, password hashes
- PostgreSQL dumps, connection strings with credentials
- Private keys, tokens, API secrets, user personal data

Backend functionality is preserved by a documented, credential-free integration
contract (endpoint shapes, payload schemas), never by copying the secrets.

## R6 — Identity is immutable unless the owner says otherwise

The main-character identifiers, names (English + Tamil), reveal times, sound ids
and volumes are a frozen baseline. They may only change on explicit written instruction.
If a value looks wrong, raise it — do not "fix" it silently.

## R7 — Single authority for spawning

Exactly one system is allowed to spawn a main character during the intro. If the
character manager and the intro controller could both spawn the same character, that is
a defect, not a feature. Duplicate spawns and duplicate character ids are hard failures.

## R8 — Every destructive action needs approval

Ask before: deleting assets, replacing original files, modifying the Unity project,
buying marketplace assets, incurring paid cloud usage, publishing builds, uploading to
GitHub, or changing security settings.

## R9 — Reversible changes only

Before editing an existing asset in the editor: record its current state, identify which
properties are actually editable, change only those, save, verify, and note how to undo.

## R10 — Placeholders must be labelled

A missing asset becomes an explicitly named placeholder (`PLACEHOLDER_*`) plus a
`KNOWN_ISSUES.md` entry. Primitive stand-ins are never silently substituted for authored
art, and MetaHuman reconstruction is never described as an exact likeness without
side-by-side visual verification.

## R11 — Do not silently drop features

Every Unity system either migrates, gets rewritten natively, gets an explicit replacement,
or is recorded as incomplete in `UNITY_TO_UNREAL_MAPPING.md`. Deletion without a row in
that table is a bug.

## R12 — Engine version discipline

Target is the installed UE 5.8.4. Do not write APIs from 5.0-5.7 from memory — confirm
against the installed engine headers under `Engine/Source` before use. MetaHuman APIs in
particular changed shape in 5.6+ (`MetaHumanCharacterEditorSubsystem` replaced the old
Grooms/Body pipeline).

## R13 — Local network only

The MCP endpoint stays on loopback. Never bind it publicly, never tunnel it, never leave
it running unattended on a shared machine.

## R14 — Report the negative results

Failed operations, skipped tests and unavailable references go in the report with the same
prominence as the successes. Especially: if a test was not run because the editor was not
connected, that is stated, not omitted.
