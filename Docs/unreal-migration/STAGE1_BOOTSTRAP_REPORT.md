# STAGE 1 — PROJECT BOOTSTRAP REPORT

**The Whispering Wilds** — Unity 6 → Unreal Engine 5.8.4 + MetaHuman
Stage authorized: *"IMPLEMENT MIGRATION — Stage 1 project bootstrap only."*
Executed: 2026-12-10 · Duration: ~6 min to listener

**Result: SUCCESS.** Listener verified active on `127.0.0.1:8000`, loopback-only,
speaking MCP protocol `2025-11-25`.

Stopped exactly at the instruction boundary: **no MetaHuman asset created, no content
migrated, no character asset touched, no gameplay code written, no MCP tool discovery
performed.**

---

## 1. Project creation

| Item | Value |
| --- | --- |
| Status | **CREATED** |
| Path | `D:\TheWhisperingWilds` |
| Project file | `D:\TheWhisperingWilds\TheWhisperingWilds.uproject` (621 bytes) |
| Template | `TP_BlankBP` (Blueprint, no C++ module) |
| `EngineAssociation` | `5.8` |
| Modules | none (Blueprint-only, per `KI-11`) |
| Project size on disk | 131.4 MB / 30 files (almost all `Intermediate` + `DerivedDataCache`) |
| `D:` free before → after | 78.6 GB → 78.5 GB |

Copy of template configs was used rather than the launcher's project wizard, so the result
is a byte-faithful `TP_BlankBP` project. `TemplateDefs.ini` and the template `Media/` preview
images were deliberately **not** copied — they are launcher gallery metadata, not project
content.

Directory structure produced by the editor on first open:

```
D:\TheWhisperingWilds\
  TheWhisperingWilds.uproject
  Config\
  Content\            <- empty; no assets created
  Intermediate\
  Saved\              <- logs
  DerivedDataCache\
```

---

## 2. Engine

| Item | Value |
| --- | --- |
| Version | **5.8.4** (`++UE5+Release-5.8`, CL 58902052) |
| Install | `C:\Users\mohan\Epic Games\UE_5.8` |
| Editor binary | `Engine\Binaries\Win64\UnrealEditor.exe` |
| Process | PID **4176**, running |
| RHI | D3D12 / SM6 (from template `DefaultEngine.ini`) |

---

## 3. Plugin status

All six requested plugins are declared enabled in the `.uproject` **and** confirmed
`MOUNTED` in the live editor log — not merely written to a file.

| Plugin | Declared | Log evidence | Notes |
| --- | --- | --- | --- |
| `ModelContextProtocol` | ✅ | `Mounting Engine plugin ModelContextProtocol` | 6 module DLLs loaded |
| `ToolsetRegistry` | ✅ | `Mounting Engine plugin ToolsetRegistry` | 1 DLL |
| `AllToolsets` | ✅ | `Mounting Engine plugin AllToolsets` | descriptor-only aggregator; all 21 dependency toolsets have prebuilt Win64 binaries (verified before launch) |
| `MetaHumanCharacter` | ✅ | `Mounting Engine plugin MetaHumanCharacter` | 7 DLLs; Beta |
| `MetaHuman` | ✅ | `Mounting Engine plugin MetaHuman` | 28 DLLs; friendly name "MetaHuman Animator" |
| `MetaHumanSDK` | ✅ | `Mounting Engine plugin MetaHumanSDK` | 3 DLLs |

`MCPClientToolset` mounted automatically as a dependency. Runtime confirmation from the log:

```
LogModelContextProtocol: Tool search enabled: registered 3 meta-tools (53 toolsets discoverable via list_toolsets)
```

53 toolsets are registered and discoverable. **They have not been enumerated** — that is
Stage 2 and was explicitly not authorized yet.

---

## 4. MCP endpoint

| Item | Value |
| --- | --- |
| URL | `http://127.0.0.1:8000/mcp` |
| Host binding | `127.0.0.1` (loopback) |
| Port | `8000` |
| Path | `/mcp` |
| Transport | Streamable HTTP (+ SSE) |
| Protocol version | `2025-11-25` |
| Auto-start | `bAutoStartServer=True` — server started with the editor, no manual action |

### Configuration written

`D:\TheWhisperingWilds\Config\DefaultEditorPerProjectUserSettings.ini` (new):

```ini
[/Script/ModelContextProtocolEngine.ModelContextProtocolSettings]
ServerUrlPath=/mcp
ServerPortNumber=8000
bAutoStartServer=True
bEnableToolSearch=True
```

The section name and property names were read from
`Source/ModelContextProtocolEngine/Public/ModelContextProtocolSettings.h`
(`UCLASS(... config=EditorPerProjectUserSettings ...)`). `bAutoStartServer` defaults to
`false`; without this file the server would never start.

`D:\TheWhisperingWilds\Config\DefaultEngine.ini` (appended):

```ini
[HTTPServer.Listeners]
DefaultBindAddress=localhost
```

This is the important one for security. Verified in
`Engine\Source\Runtime\Online\HTTPServer\Private\HttpListener.cpp`:

```cpp
else if (0 == Config.BindAddress.Compare(TEXT("localhost"), ESearchCase::IgnoreCase))
{
    BindAddress->SetLoopbackAddress();
}
```

So the **socket itself** binds to loopback. This is not merely the `Host`-header check in
`ModelContextProtocolServer.cpp`; the machine is not listening on any external interface at
all.

---

## 5. Listener verification

Three independent checks, each sufficient on its own.

### 5.1 Socket

```
Get-NetTCPConnection -LocalPort 8000 -State Listen

LocalAddress   LocalPort   OwningProcess
127.0.0.1      8000        4176          <- the editor we launched
```

### 5.2 Editor log

```
LogModelContextProtocol: Starting MCP server on port 8000 (override with -ModelContextProtocolPort=N).
LogHttpListener:         Created new HttpListener on 127.0.0.1:8000
```

### 5.3 Live protocol handshake

`POST http://127.0.0.1:8000/mcp` with a JSON-RPC `initialize` → **HTTP 200**:

```json
{
  "jsonrpc": "2.0", "id": 1,
  "result": {
    "protocolVersion": "2025-11-25",
    "capabilities": { "resources": {}, "tools": { "listChanged": true } },
    "serverInfo": { "name": "", "title": "", "version": "" }
  }
}
```

Response header `Mcp-Session-Id: f46ff5684ae7715a7a649f9825db0101` — session handling is
working, so this is a functional MCP server, not just an open port.

### 5.4 Negative test — not exposed off-machine

`POST http://10.214.201.212:8000/mcp` (the machine's LAN address) → **connection refused**.

Confirmed loopback-only. Port 8000 is not forwarded, not bound to `0.0.0.0`, not proxied.

---

## 6. Errors and warnings

### Nothing fatal. The bootstrap is clean.

Every error line in the log was inspected individually and classified:

| Log line | Verdict |
| --- | --- |
| `Failed to load 'aqProf.dll'` (126) | Benign — Intel Amplifier profiler, optional |
| `Failed to load 'VtuneApi.dll'` / `'VtuneApi32e.dll'` | Benign — VTune profiler, optional |
| `Failed to load 'WinPixGpuCapturer.dll'` | Benign — PIX capture tool, optional |
| `Failed to load 'Wintab32.dll'` | Benign — tablet input, optional |
| `FSCTL_QUERY_USN_JOURNAL failed for volume 'D:'` | Benign — `D:` is not NTFS-journaled; affects only file-change monitoring |
| `Missing cached shadermap for /Engine/...` | **Informational** — first-run shader compilation, expected |
| `CAPTION API KEY MISSING, EMBED API KEY MISSING` | Not an error. `SemanticSearch` plugin has no OpenAI key — **left unset deliberately**, no credentials were added |
| `LogTemp: Error test: UE::UnifiedErrorTest::...` | Engine's own self-test harness output, not our code |

No plugin failed to load. No module was missing. No rebuild was required or attempted.

### Two things worth your attention

1. **`serverInfo` returns empty strings.** Epic's plugin reports a blank `name`/`title`/
   `version` in the handshake. Harmless for connecting, but it means the agent cannot
   identify the server by name — only by URL. Documented as `KI-13`.

2. **EULA notice emitted by the engine itself** at server start (quoted verbatim):
   > *"Warning: Data transmitted via this plugin to your connected LLM service is Licensed
   > Technology under the UE EULA. You are responsible for ensuring your LLM provider does
   > not use it as training input. See Section 6(e) of the UE EULA for full terms."*

   This is Epic's own warning, not mine. When MCP tools are used, engine asset data leaves
   the machine to the model provider. Recording it now so it is a decision you have seen,
   rather than a surprise later.

---

## 7. Preservation checks

| Requirement | Verified |
| --- | --- |
| Original Unity project unmodified | ✅ zero files under `whispering-wilds\unity` modified in the last 3 h |
| Source documentation preserved | ✅ all 9 existing docs in `docs/unreal-migration/` untouched; this report is additive |
| Seven-character registry intact | ✅ `METAHUMAN_CHARACTER_REGISTRY.md` unmodified this stage |
| Announcement/animation/audio/reveal/volume values intact | ✅ no Data Asset exists yet, so no value could have changed |
| No MetaHuman assets created | ✅ `Content\` is empty |
| No gameplay content migrated | ✅ nothing copied from Unity |
| No character assets modified | ✅ none exist |
| No secrets or credentials written | ✅ SemanticSearch remains unconfigured |

---

## 8. What was deliberately NOT done

- No MCP tool discovery (`tools/list` not called). Awaiting your authorization.
- No `Content/` structure created — not in the Stage 1 scope you set.
- No Git repository initialized. Worth doing before Stage 2 writes assets; see `KI-07`.
- No project settings beyond MCP: no GameMode, no default map, no input mappings.
- No C++ module, no compile attempt (`KI-11` still open).

---

## 9. Current state, ready for Stage 2

```
Editor      : running, PID 4176
MCP listener: 127.0.0.1:8000  (loopback only)
Protocol    : 2025-11-25
Toolsets    : 53 registered, 0 enumerated
Content     : empty
Agent side  : `unreal` MCP entry present in opencode.jsonc — needs session restart
```

**Next step is yours:** restart the session so the `unreal` MCP server is picked up, then
authorize Stage 2. My first action then will be read-only tool discovery — enumerate all 53
toolsets and their exact schemas — before any tool is called. No tool name, Python API
member or Blueprint operation will be used until it appears in that discovery output.

Note: the editor must stay running for MCP to remain reachable. If it is closed, the
listener disappears and the agent will get connection-refused — that is expected, not a
regression.
