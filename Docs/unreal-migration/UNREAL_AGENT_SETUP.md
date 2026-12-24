# UNREAL_AGENT_SETUP.md

Status: **MCP SERVER LIVE on `127.0.0.1:8000` (Stage 1 verified).**
Agent-side connection pending a session restart (`KI-01`).
Last verified: 2026-12-10 (Stage 1 bootstrap)

This document records exactly what was found on the machine and exactly what must be
done before the agent can operate the Unreal Editor. Nothing here was inferred.

---

## 1. Verified environment (measured, not assumed)

| Item | Result |
| --- | --- |
| Unreal Engine install | `C:\Users\mohan\Epic Games\UE_5.8` |
| Engine version | **5.8.4** (`BranchName: ++UE5+Release-5.8`, CL 58902052) |
| Editor binary | `...\Engine\Binaries\Win64\UnrealEditor.exe` (present) |
| Cmd binary | `...\Engine\Binaries\Win64\UnrealEditor-Cmd.exe` (present) |
| Build.version | present and readable |
| Unreal projects on disk (`*.uproject`) | **none found** |
| Running `UnrealEditor.exe` process | **none** |
| Epic Games Launcher | running (PID 6276) |
| Registry `HKCU:\SOFTWARE\Epic Games\Unreal Engine\Builds` | `5.8 = C:\Users\mohan\Epic Games\UE_5.8` |

### MetaHuman plugins present in the engine

`Engine\Plugins\MetaHuman\` contains:
`MetaHumanCharacter`, `MetaHumanCharacterEditor` (module), `MetaHumanAnimator`,
`MetaHumanAnimationTools`, `MetaHumanCalibrationProcessing`, `MetaHumanCoreML`,
`MetaHumanCoreTechLib`, `MetaHumanCrowd`, `MetaHumanLiveLink`, `MetaHumanSDK`.

The MetaHuman Python surface (`MetaHumanCharacterEditorSubsystem`) ships inside the
`MetaHumanCharacter/Source/MetaHumanCharacterEditor` module, so it becomes available
to `unreal` Python once that plugin is enabled on a project.

### Unreal MCP server availability

The engine ships Epic's own MCP server, **disabled by default**:

```
Engine\Plugins\Experimental\ModelContextProtocol\ModelContextProtocol.uplugin
  FriendlyName : "Unreal MCP"
  Description  : "Anthropic MCP (Model Context Protocol) server implementation for Unreal Engine."
  EnabledByDefault : false
  IsExperimentalVersion : true
  NoRedist : true
  Plugin deps  : EngineAssetDefinitions, ToolsetRegistry
  Modules      : ModelContextProtocol, ModelContextProtocolEngine,
                 ModelContextProtocolEditor, + 3 test modules
  Binaries     : UnrealEditor-ModelContextProtocol.dll (+ 5 more) — prebuilt, Win64
```

Server contract read from source (`Source/ModelContextProtocol/Public/ModelContextProtocol.h`):

| Constant | Value |
| --- | --- |
| `DefaultServerPort` | `8000` |
| `DefaultServerUrlPath` | `/mcp` |
| `DefaultServerName` | `unreal-mcp` |
| `ProtocolVersion` | `2025-11-25` |
| Transport | Streamable HTTP + SSE (`text/event-stream`) |

Settings class `UModelContextProtocolSettings` (config `EditorPerProjectUserSettings`,
window: *Project Settings → Plugins → Model Context Protocol*):

| Property | Default | Meaning |
| --- | --- | --- |
| `ServerUrlPath` | `/mcp` | route |
| `ServerPortNumber` | `8000` | listening port |
| `bAutoStartServer` | `false` | does **not** start with the editor |
| `bEnableToolSearch` | `true` | tool-search capability |

Port can be overridden at launch with `-ModelContextProtocolPort=<N>`.

Related engine plugin that supplies the actual editor toolset surface:

```
Engine\Plugins\Experimental\Toolsets\AllToolsets\AllToolsets.uplugin
Engine\Plugins\Experimental\Toolsets\MCPClientToolset\MCPClientToolset.uplugin
```

---

## 2. Current connection state: DISCONNECTED

This is the honest diagnosis, not a placeholder.

Evidence gathered in this session:

1. `list_mcp_resources({})` returned **zero resources and zero templates**.
2. `list_mcp_events({ server: "unreal" })` returned
   `Error: MCP server not found: unreal`.
3. The OpenCode config at `C:\Users\mohan\.config\opencode\opencode.jsonc` contains
   only `{ "$schema": "https://opencode.ai/config.json" }` — **no `mcp` block at all**,
   so no MCP server of any kind is registered with this agent.
4. No `UnrealEditor.exe` process is running, so nothing could be listening on 8000.
5. No listener exists on any port in the 8000-9999 range.

Consequence: **no Unreal tool call has been made and none can be made yet.** No editor
inspection, no asset creation, no MetaHuman operation, no screenshot, no build has been
performed or claimed.

---

## 3. Required setup sequence (needs your approval — 2 steps are outside my permission)

### Step 0 — Install a C++ toolchain (blocker, `KI-11`)

Verified absent: MSVC compiler, Windows SDK, .NET SDK. Without them no C++ Unreal project
can be generated or compiled, and packaging is unproven.

Required: **Visual Studio 2022/2026 with the "Game development with C++" workload**
(MSVC x64 build tools + Windows 10/11 SDK).

Disk note: `C:` has 21.4 GB free, `D:` has 78.6 GB. Install to `D:` if possible.

### Step 1 — Create the Unreal project at `D:\TheWhisperingWilds` — **DONE**

`D:\TheWhisperingWilds`, created from `TP_BlankBP` on 2026-12-10. Details and measurements
in `STAGE1_BOOTSTRAP_REPORT.md`.

**Target is Blueprint-only for now** (owner decision). This is a documented downgrade from
the brief's "Primary scripting: C++ and Blueprint", recorded as `KI-11`, because no MSVC
compiler or Windows SDK is installed. C++ core logic is deferred until a toolchain exists.
Blueprint classes still carry the `BP_*`/`DA_*` names in
`METAHUMAN_CHARACTER_REGISTRY.md`; the reusable "core logic" that was to be C++ is
implemented in Blueprint function libraries and Data Assets instead, so a later C++ port is
a substitution rather than a redesign.

A Blueprint-only project needs no compiler, so `UnrealEditor.exe` can generate and open it.

### Step 2 — Enable the MCP plugins in that project — **DONE**

`D:\TheWhisperingWilds\TheWhisperingWilds.uproject` enables `ModelContextProtocol`,
`ToolsetRegistry`, `AllToolsets`, `MetaHuman`, `MetaHumanCharacter`, `MetaHumanSDK`.
All six confirmed **mounted** in the live editor log.

`Config/DefaultEditorPerProjectUserSettings.ini`:

```ini
[/Script/ModelContextProtocolEngine.ModelContextProtocolSettings]
ServerUrlPath=/mcp
ServerPortNumber=8000
bAutoStartServer=True
bEnableToolSearch=True
```

`Config/DefaultEngine.ini`:

```ini
[HTTPServer.Listeners]
DefaultBindAddress=localhost
```

`bAutoStartServer=True` is essential: the default is `false`, so without it the server
silently never starts and every agent call fails with "connection refused".

`DefaultBindAddress=localhost` maps to `FInternetAddr::SetLoopbackAddress()` in
`HttpListener.cpp`, so the **socket** is loopback-bound — a stronger guarantee than the
`Host`-header check alone.

### Step 3 — Launch the editor and confirm the listener — **DONE**

```
"C:\Users\mohan\Epic Games\UE_5.8\Engine\Binaries\Win64\UnrealEditor.exe" "D:\TheWhisperingWilds\TheWhisperingWilds.uproject"
```

Verified by socket, log **and** a live JSON-RPC handshake:

```
Get-NetTCPConnection -LocalPort 8000 -State Listen
  -> LocalAddress 127.0.0.1  LocalPort 8000

LogHttpListener: Created new HttpListener on 127.0.0.1:8000

POST /mcp initialize -> HTTP 200, protocolVersion 2025-11-25
```

LAN address refuses the connection, confirming loopback-only exposure.

### Step 4 — Register the server with this agent — **DONE (approved)**

`C:\Users\mohan\.config\opencode\opencode.jsonc` now contains:

```jsonc
{
  "$schema": "https://opencode.ai/config.json",
  "mcp": {
    "unreal": {
      "type": "remote",
      "url": "http://127.0.0.1:8000/mcp",
      "enabled": true
    }
  }
}
```

Applied with owner approval. **The session must be restarted** before an `unreal` MCP
server appears in the tool list. Until that restart, the connection is still absent and no
editor call can be made.

Loopback only — port 8000 must never be forwarded, bound to `0.0.0.0`, or proxied.

### Step 5 — Discover schemas before use

Once connected, the first action is always tool discovery — enumerate every tool and its
exact input schema, and record it in this file. No tool name, Python API method or
Blueprint operation will be used before it appears in that discovery output.

### Step 6 — Never expose the server

`ServerPortNumber` must stay bound to loopback. Do not port-forward 8000, do not bind it
to `0.0.0.0`, and do not add a reverse proxy in front of it. The MCP endpoint can create
and delete project assets; it is a local-only control surface.

---

## 4. Fallback if MCP cannot be enabled

If the MCP server proves unavailable, the supported alternative that still produces
*verified* results is **headless commandlet work**, which requires no MCP socket:

| Need | Command |
| --- | --- |
| Run a Python editor script | `UnrealEditor-Cmd.exe <proj> -run=pythonscript -script="<path>"` |
| Compile C++ / project | `UnrealEditor-Cmd.exe <proj> -projectcook` previous to `Build.bat` |
| Run automation tests | `UnrealEditor-Cmd.exe <proj> -ExecCmds="Automation RunTests <filter>;Quit" -unattended -nullrhi` |
| Cook content | `UnrealEditor-Cmd.exe <proj> -run=cook -targetplatform=Windows` |
| Package | `RunUAT.bat BuildCookRun -project=<proj> -platform=Win64 -clientconfig=Development -build -cook -stage -pak -archive` |

This path is fully scriptable from the shell and is verifiable from exit codes plus
`Saved/Logs/*.log`. It is slower and less interactive than MCP, but it is real. I will
use it only with your agreement, and I will label every result as "commandlet-verified"
rather than "editor-verified".

---

## 5. What I will never do in this setup

- Claim an editor operation succeeded because a file appeared on disk.
- Invent a tool name, Python API member or Blueprint node that is not in a verified schema.
- Report an MCP failure as a success.
- Write `.env` values, Firebase service accounts, auth database dumps or private keys
  into the Unreal project.
- Enable `NoRedist` engine content into a shipping package for redistribution.
