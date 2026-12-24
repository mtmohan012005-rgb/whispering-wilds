# STAGE 2 — MCP DISCOVERY REPORT

**The Whispering Wilds** — Unity 6 → Unreal Engine 5.8.4 + MetaHuman
Project: `D:\TheWhisperingWilds` · Engine 5.8.4 · Blueprint-only
Executed: 2026-12-10 · Scope: **read-only discovery**

**Result: COMPLETE.** 53 toolsets enumerated, 836 tools catalogued with schemas, every tool
classified. **Zero project-modifying tools were called.** No asset created, no config edited,
no plugin changed, no file written inside the project.

**Headline finding: MetaHuman has no MCP surface at all.** The plugins are loaded, but zero of
the 836 tools can create or edit a MetaHuman. That single fact reshapes Stage 3.

---

## 1. Connection verification

| Check | Measured |
| --- | --- |
| Endpoint | `http://127.0.0.1:8000/mcp` |
| Transport | MCP Streamable HTTP (JSON-RPC 2.0 over POST) |
| `initialize` HTTP status | **200** |
| Content-Type | `application/json;charset=utf-8` |
| Negotiated protocol | **`2025-11-25`** |
| `MCP-Session-Id` issued | yes — e.g. `e16392044e853b9d2d8463876cdcd166` |
| Server capabilities | `resources`, `tools` (no `prompts`, no `sampling`) |
| Server name/version | **empty strings** — the server does not populate `serverInfo` |
| `initialize` latency | 759 ms (first call, cold) |
| `tools/list` latency | 324 ms |
| `describe_toolset` latency | 333 ms |
| Editor process | PID 4176, `UnrealEditor.exe`, responding |
| Listener bind | `127.0.0.1:8000` only |

### Loopback-only re-verified

```text
POST http://10.214.201.212:8000/mcp  →  ECONNREFUSED
```

The LAN interface refuses the port. The server is not exposed. This matches the Stage 1 result
and confirms the setting survived the relaunch.

### Agent transport vs direct client

The OpenCode-side `unreal` server was **not connected** when this stage began (`list_mcp_events`
returned *"MCP server \"unreal\" is not connected"*). It connected partway through the stage.
Discovery was therefore run twice against the same endpoint by two different clients — the
agent transport and a direct loopback JSON-RPC client. **Both returned 53 toolsets and 836
tools**, so the catalogue below is not an artefact of one client.

---

## 2. Engine and project facts

| Item | Value | Source |
| --- | --- | --- |
| Engine version | **5.8.4-58902052+++UE5+Release-5.8** | `LogInit: Engine Version` |
| Branch / changelist | `++UE5+Release-5.8` / CL **58902052** | `Engine/Build/Build.version` |
| Compatible version | 5.8.0-55116800 | `Build.version` |
| Build type | Installed, promoted (`IsPromotedBuild: 1`) | `Build.version` |
| Project | `TheWhisperingWilds.uproject`, `EngineAssociation: "5.8"`, `Modules: []` | file read |
| Plugin list | ModelingToolsEditorMode, ModelContextProtocol, ToolsetRegistry, AllToolsets, MetaHuman, MetaHumanCharacter, MetaHumanSDK | `.uproject` |
| Project config | DX12, `+D3D12TargetedShaderFormats=PCD3D_SM6` | `Config/DefaultEngine.ini` |

### Plugins actually mounted at runtime (log-verified)

MetaHuman set: `MetaHuman`, `MetaHumanCharacter`, `MetaHumanCoreTech`, `MetaHumanSDK`,
`MetaHumanCore`, `MetaHumanPipeline`, `MetaHumanIdentity`, `MetaHumanDefaultPipeline`.
Tooling set: `ModelContextProtocol`, `ToolsetRegistry`, `AllToolsets`, `EditorToolset`,
`AnimationAssistantToolset`, `AutomationTestToolset`, `ConfigSettingsToolset`,
`ConversationToolset`, `DataRegistryToolset`, `GameplayTagsToolset`, `GASToolsets`,
`NiagaraToolsets`, `SemanticSearchToolset`, `PCGToolset`, `PluginToolset`, `PhysicsToolsets`,
`SlateInspectorToolset`, `UMGToolSet`, `StateTreeToolset`, `WorldConditionsToolset`,
`GameFeaturesToolset`, `AIModuleToolset`, `DataflowAgent`, `MCPClientToolset`.

Also mounted and relevant: `PythonScriptPlugin`, `EditorScriptingUtilities`,
`SequencerScripting`, `ControlRig`, `RigLogic`, `DNACalib`, `IKRig`, `LiveLink`,
`Metasound`, `Synthesis`, `WaveTable`, `HairStrands`, `ChaosCloth`.

---

## 3. Registered tool count

Three different numbers are all correct, because the server nests one level deep:

| Layer | Count |
| --- | --- |
| Top-level MCP tools in `tools/list` | **3** — `list_toolsets`, `describe_toolset`, `call_tool` |
| Toolsets enumerated by `list_toolsets` | **53** |
| Tools addressable inside those toolsets | **836** |
| Total callable tool surface | **839** |
| Entries printed by `list_toolsets` | **56** (53 toolsets + 3 duplicate names, see §12) |

Every one of the 836 was retrieved with its full input schema. Nothing was inferred,
guessed, or filled in from engine knowledge.

**Schemas:** `STAGE2_TOOL_SCHEMAS.md` (53 sections, every tool with arguments and required
flags) · `STAGE2_TOOL_INVENTORY.csv` (836 rows: toolset, tool, class, arguments, reason,
description).

---

## 4. Toolset inventory

`R` = read-only · `M` = modifying · `D` = destructive. Classification method in §9.

| # | Toolset | Tools | R | M | D |
| --- | --- | --- | --- | --- | --- |
| 1 | `ToolsetRegistry.AgentSkillToolset` | 4 | 2 | 2 | 0 |
| 2 | `FabToolset.FabToolset` | 6 | 4 | 1 | 1 |
| 3 | `AutomationTestToolset.AutomationTestToolset` | 7 | 4 | 3 | 0 |
| 4 | `ConfigSettingsToolset.ConfigSettingsToolset` | 8 | 5 | 2 | 1 |
| 5 | `EditorToolset.EditorAppToolset` | 21 | 10 | 11 | 0 |
| 6 | `EditorToolset.LogsToolset` | 4 | 3 | 1 | 0 |
| 7 | `DataflowAgent.DataflowAgentToolset` | 22 | 7 | 11 | 4 |
| 8 | `DataRegistryToolset.DataRegistryTools` | 7 | 7 | 0 | 0 |
| 9 | `GameplayTagsToolset.GameplayTagsToolset` | 6 | 3 | 2 | 1 |
| 10 | `GASToolsets.GameplayCueToolset` | 8 | 4 | 3 | 1 |
| 11 | `GASToolsets.AttributeSetToolset` | 2 | 2 | 0 | 0 |
| 12 | `GASToolsets.AbilitySystemInspectorToolset` | 4 | 4 | 0 | 0 |
| 13 | `NiagaraToolsets.NiagaraToolset_Info` | 1 | 1 | 0 | 0 |
| 14 | `NiagaraToolsets.NiagaraToolset_Component` | 4 | 2 | 2 | 0 |
| 15 | `NiagaraToolsets.NiagaraToolset_Blueprint` | 2 | 0 | 2 | 0 |
| 16 | `NiagaraToolsets.NiagaraToolset_System` | 46 | 28 | 13 | 5 |
| 17 | `NiagaraToolsets.NiagaraToolset_Assets` | 3 | 3 | 0 | 0 |
| 18 | `SemanticSearchToolset.SemanticSearchToolset` | 2 | 2 | 0 | 0 |
| 19 | `PCGToolset.PCGToolset` | 30 | 10 | 15 | 5 |
| 20 | `PCGToolset.PCGSpatialToolset` | 1 | 0 | 1 | 0 |
| 21 | `PluginToolset.PluginToolset` | 17 | 12 | 4 | 1 |
| 22 | `PhysicsToolsets.PhysicsAssetToolset` | 17 | 5 | 9 | 3 |
| 23 | `SlateInspectorToolset.SlateInspectorToolset` | 14 | 2 | 6 | 6 |
| 24 | `WorldConditionsToolset.WorldConditionTools` | 2 | 2 | 0 | 0 |
| 25 | `GameFeaturesToolset.GameFeaturesToolset` | 7 | 5 | 2 | 0 |
| 26 | `UMGToolSet.UMGToolSet` | 23 | 7 | 11 | 5 |
| 27 | `state_tree_toolset.toolsets.state_tree.StateTreeTools` | 9 | 9 | 0 | 0 |
| 28 | `editor_toolset.toolsets.actor.ActorTools` | 17 | 9 | 6 | 2 |
| 29 | `editor_toolset.toolsets.asset.AssetTools` | 21 | 13 | 6 | 2 |
| 30 | `editor_toolset.toolsets.blueprint.BlueprintTools` | 53 | 22 | 24 | 7 |
| 31 | `editor_toolset.toolsets.curve_table.CurveTableTools` | 9 | 2 | 6 | 1 |
| 32 | `editor_toolset.toolsets.data_asset.DataAssetTools` | 1 | 0 | 1 | 0 |
| 33 | `editor_toolset.toolsets.data_table.DataTableTools` | 10 | 4 | 5 | 1 |
| 34 | `editor_toolset.toolsets.material.MaterialTools` | 22 | 8 | 9 | 5 |
| 35 | `editor_toolset.toolsets.material_instance.MaterialInstanceTools` | 13 | 5 | 7 | 1 |
| 36 | `editor_toolset.toolsets.object.ObjectTools` | 6 | 4 | 1 | 1 |
| 37 | `editor_toolset.toolsets.primitive.PrimitiveTools` | 4 | 0 | 4 | 0 |
| 38 | `editor_toolset.toolsets.scene.SceneTools` | 20 | 8 | 9 | 3 |
| 39 | `editor_toolset.toolsets.skeletal_mesh.SkeletalMeshTools` | 22 | 15 | 6 | 1 |
| 40 | `editor_toolset.toolsets.static_mesh.StaticMeshTools` | 16 | 8 | 6 | 2 |
| 41 | `editor_toolset.toolsets.string_table.StringTableTools` | 8 | 4 | 3 | 1 |
| 42 | `editor_toolset.toolsets.programmatic.ProgrammaticToolset` | 2 | 1 | 0 | 1 |
| 43 | `editor_toolset.toolsets.texture.TextureTools` | 2 | 1 | 1 | 0 |
| 44 | `conversation_toolset.toolsets.conversation.ConversationTools` | 7 | 7 | 0 | 0 |
| 45 | `animation_toolset.toolsets.controlrig.ControlRigTools` | 44 | 21 | 20 | 3 |
| 46 | `animation_toolset.toolsets.sequencer.SequencerTools` | 140 | 55 | 73 | 12 |
| 47 | `animation_toolset.toolsets.keyframing.SequencerKeyframingTools` | 22 | 9 | 12 | 1 |
| 48 | `animation_toolset.toolsets.controlrig_sequencer.SequencerControlRigTools` | 72 | 26 | 44 | 2 |
| 49 | `animation_toolset.toolsets.outliner.SequencerOutlinerTools` | 18 | 11 | 7 | 0 |
| 50 | `animation_toolset.toolsets.conditions.SequencerConditionTools` | 9 | 3 | 3 | 3 |
| 51 | `animation_toolset.toolsets.custom_bindings.SequencerCustomBindingTools` | 8 | 3 | 5 | 0 |
| 52 | `animation_toolset.toolsets.import_export.SequencerImportExportTools` | 6 | 2 | 4 | 0 |
| 53 | `aimodule_toolset.toolsets.behavior_tree.BehaviorTreeTools` | 7 | 7 | 0 | 0 |
| | **Total** | **836** | **391** | **363** | **82** |

---

## 5. MetaHuman capabilities — **none**

This is the most consequential result of the stage.

| Question | Answer |
| --- | --- |
| MetaHuman toolsets registered | **0** |
| MetaHuman tools in the 836 | **0** |
| Mentions of "MetaHuman" in any tool name or description | **1** — `FabToolset.InstallFabListing`, in prose about downloading MetaHuman content from Fab |
| Create MetaHuman identity | **not available** |
| Edit MetaHuman face / body / genetics | **not available** |
| MetaHuman DNA import/export | **not available** |
| MetaHuman groom / hair authoring | **not available** |
| MetaHuman animator / performance capture | **not available** |
| MetaHuman LOD / material pipeline | **not available** |

The MetaHuman plugins are unquestionably loaded (`MetaHumanCharacter`, `MetaHuman`,
`MetaHumanCoreTech`, `MetaHumanSDK`, plus ten MetaHuman modules) — they simply expose **no
toolset**. The `AllToolsets` plugin registers 53 toolsets and MetaHuman is not among them.

### Secondary blocker: the GPU

At module load the engine logged:

```text
LogMetaHumanCore: Warning: Unsupported RHI. Set RHI to DirectX 12
```

RHI *is* D3D12 (`LogRHI: Using Default RHI: D3D12`), so the warning is not about the RHI
selection. The adapter is the problem:

```text
Found D3D12 adapter 0: Intel(R) UHD Graphics
  Max supported Feature Level 12_1, shader model 6.7
  Adapter has 128MB of dedicated video memory, 0MB dedicated system, 3965MB shared
  Adapter only supports up to Feature Level 'SM5', requested Feature Level was 'SM6'
```

The first editor run executed at `PCD3D_SM5`; a later run compiled `PCD3D_SM6` autogen
headers. Either way: **128 MB of dedicated VRAM, integrated UMA graphics, SM5-class
throughput.** MetaHuman authoring — real-time strand hair, subsurface skin, the MetaHuman
Character editor's viewport — is not viable on this hardware.

I did not attempt to open a MetaHuman asset to confirm, because that would be an editor
interaction outside the read-only scope. The evidence above is from the engine log, not a test.

**Consequence:** Stage 3 cannot be executed through MCP, and probably not on this machine at
all. Options are in §13.

---

## 6. Blueprint capabilities — strong, and the best-covered area

**53 tools** in `editor_toolset.toolsets.blueprint.BlueprintTools`, plus 23 in `UMGToolSet`
for widget blueprints.

| Capability | Tools |
| --- | --- |
| Create blueprint | `create` (with parent class) |
| Compile | `compile_blueprint` |
| Whole-graph read/write | `read_graph_dsl`, `write_graph_dsl`, `get_graph_dsl_docs` |
| Node authoring | `create_node`, `delete_node`, `get_node_infos`, `find_node_types`, `find_node_categories`, `find_nodes`, `get_node_type_pins`, `add_node_pin`, `remove_node_pin`, `set_node_position`, `arrange_nodes`, `retarget_node_class` |
| Wiring | `connect_pins`, `break_pins`, `get_pin_value`, `set_pin_value`, `get_connected_subgraph` |
| Variables | `add_variable`, `add_object_variable`, `add_struct_variable`, `remove_variable`, `list_variables`, `set_variable_replication`, `get_variable_replication`, `set_variable_instance_editable`, `set_variable_category`, `get_variable_category` |
| Functions | `add_function_graph`, `remove_function_graph`, `add_function_param`, `add_object_function_param`, `add_struct_function_param`, `remove_function_param`, `list_functions` |
| Events | `add_event`, `list_events`, `list_compatible_event_functions`, `set_create_event_function`, `get_create_event_function`, `add_component_bound_event`, `list_component_events` |
| Dispatchers | `add_event_dispatcher`, `list_event_dispatchers` |
| Inheritance / defaults | `set_parent`, `get_parent`, `get_default_object`, `get_graph`, `list_graphs` |

**Notable gap in this area:** there is no tool to add or implement an **interface**, no
tool to set blueprint description/metadata, and no tool to create an **Anim Blueprint**
specifically (it would have to go through `create` with an AnimInstance parent — unverified,
since that requires a write call).

---

## 7. Python capabilities — sandboxed glue only, no general script execution

Two tools exist:

| Tool | Reality |
| --- | --- |
| `ProgrammaticToolset.get_execution_environment` | Reports the sandbox contract |
| `ProgrammaticToolset.execute_tool_script` | Runs a Python script that **batches other tool calls** |
| `ProgrammaticToolset` description (verbatim) | *"…through a small sandboxed Python script that glues them together with custom logic. The script's purpose is tool orchestration, not general Python execution."* |

I called `get_execution_environment` (read-only introspection) to get the authoritative
contract rather than describing it from assumption:

- Entry point must be `def run() -> Dict[str, Any]`
- The only bridge is `execute_tool(tool_name, json_input)`
- **Allowed imports: `json`, `math`, `datetime`, `copy`, `re`, `time`** — nothing else
- No `unreal` module, no filesystem, no `subprocess`, no network

So: **there is no general Python Editor Scripting capability over MCP.**

But Python *is* available in the editor itself:

```text
LogPluginManager: Mounting Engine plugin PythonScriptPlugin
LogPluginManager: Mounting Engine plugin EditorScriptingUtilities
```

Both are mounted, even though neither appears in `TheWhisperingWilds.uproject`. That means
`py` and `unreal` are usable interactively or via a commandlet — **but no MCP tool can invoke
them.** The only indirect route would be `SlateInspector` typing into the console, which is
covered in §10.

This corrects an assumption in the migration plan: *"Python Editor Scripting"* cannot be used
as an automation bridge in Stage 3 unless we (a) add a dedicated toolset, or (b) drive the
editor UI.

---

## 8. Sequencer, animation, material and audio

### Sequencer / animation — 319 tools, the largest area by far

| Toolset | Tools | Covers |
| --- | --- | --- |
| `SequencerTools` | 140 | Level sequences, tracks, sections, bindings, playback, sub-sequences, camera cuts, folders |
| `SequencerControlRigTools` | 72 | Control Rig tracks, anim layers, spaces, spaces switching, baking, mirroring, keying |
| `ControlRigTools` | 44 | Rig graph authoring: nodes, pins, variables, hierarchy |
| `SequencerKeyframingTools` | 22 | Curve editor, keyframes, interpolation |
| `SequencerOutlinerTools` | 18 | Outliner tree, track filters, folder structure |
| `SequencerConditionTools` | 9 | Track/section conditions |
| `SequencerCustomBindingTools` | 8 | Custom bindings and templates |
| `SequencerImportExportTools` | 6 | FBX import/export, linked anim sequences |
| `SkeletalMeshTools` | 22 | Skeletal mesh import, sockets, morph targets, materials, bone names |

This is enough to **build the 7-character reveal sequence entirely through MCP** — camera
cuts, bindings, keyframes, timing — which is exactly what Stage 3 needs for the 0.40 s →
6.70 s stagger.

**Animation asset gap:** no tools for Animation Montages, Blend Spaces, or Anim Blueprint
graph editing. `anim_sequence` appears only inside Sequencer import/export. Baseline
animations must arrive as imported FBX or be built inside Sequencer.

### Material — 35 tools

`MaterialTools` (22): create material/function, expression graph (add/delete/connect/
disconnect expressions and outputs), parameter collections, parameter groups, recompile,
layout, referencing materials.
`MaterialInstanceTools` (13): create, set parent, scalar/vector/texture/static-switch
parameters, list/clear parameters.

### Audio — **0 tools**

No tool references sound cues, MetaSounds, wave assets, attenuation, or audio components.
The single "audio" hit in 836 descriptions is `SequencerTools.set_clock_source`, which selects
An audio time source for playback — not audio authoring.

Audio plugins are mounted (`Metasound`, `Synthesis`, `WaveTable`, `SoundFields`,
`ResonanceAudio`) and are entirely unreachable through MCP.

---

## 9. Permission classification

### Definitions used

| Class | Meaning |
| --- | --- |
| **READ** | Cannot change project or editor state. Queries, searches, log reads, geometry math, schema inspection. |
| **MODIFY** | Creates or changes state without deleting an existing named object. Includes `set_*`, `add_*`, `create_*`, `connect_*`, import, save, compile, PIE start/stop, selection and playback. Reversible by undo, by setting the old value back, or by `git checkout`. |
| **DESTRUCTIVE** | Deletes, removes, clears, resets to default, severs existing wiring, replaces/merges an existing object, overwrites a file or graph wholesale, installs third-party content, or executes arbitrary orchestration. |

Classification is by tool name + description, with a curated override table for the 60-odd
ambiguous cases (e.g. `save_assets` is MODIFY not destructive; `clear_selection` is selection
only; `execute_tool_script` is destructive despite the innocuous name). Every row carries its
reason in `STAGE2_TOOL_INVENTORY.csv`.

**Totals: 391 READ · 363 MODIFY · 82 DESTRUCTIVE · 0 unclassified.** No tool was classed by
default; if a name matched no rule it was assigned by hand.

### All 82 destructive tools

| Area | Tools |
| --- | --- |
| Sequencer (12) | `remove_binding_tag`, `remove_invalid_bindings`, `remove_all_bindings`, `remove_actors_from_binding`, `replace_binding_with_actors`, `remove_root_folder`, `remove_section`, `remove_track_from_sequence`, `remove_track`, `remove_binding`, `delete_all_marked_frames`, `delete_marked_frame` |
| Blueprint (7) | `write_graph_dsl`, `remove_variable`, `break_pins`, `remove_node_pin`, `delete_node`, `remove_function_param`, `remove_function_graph` |
| SlateInspector (6) | `Windows`, `Type`, `PressKey`, `FillForm`, `Drag`, `Click` |
| Niagara (5) | `RemoveUserVariables`, `RemoveSetParameterEntry`, `RemoveRenderer`, `RemoveModule`, `RemoveEmitter` |
| PCG (5) | `ResetGraphInstanceParams`, `RemoveNode`, `RemoveGraphParams`, `RemoveCommentBox`, `DisconnectNodePins` |
| Material (5) | `delete_unused_expressions`, `disconnect_from_output`, `disconnect_expressions`, `delete_parameter_group`, `delete_expression` |
| UMG (5) | `ReplaceWidgetWithTemplate`, `ReplaceWidgetWithNamedSlot`, `ReplaceWidgetWithChild`, `RemoveWidget`, `RemoveUIComponent` |
| Dataflow (4) | `RemoveVariable`, `RemoveNode`, `RemoveCommentBox`, `DisconnectNodePins` |
| ControlRig (3) | `remove_variable`, `disconnect_pins`, `delete_node` |
| Scene (3) | `merge_actors`, `delete_folder`, `remove_from_scene` |
| Physics (3) | `RemoveShape`, `RemoveConstraint`, `RemoveBody` |
| Sequencer conditions (3) | `clear_track_row_condition`, `clear_track_condition`, `clear_section_condition` |
| StaticMesh (2) | `remove_collisions`, `remove_lods` |
| Sequencer/ControlRig (2) | `delete_anim_layer`, `delete_space` |
| Asset (2) | `write_file`, `delete` |
| Actor (2) | `remove_component`, `remove_tag` |
| CurveTable (1) | `remove_row` |
| DataTable (1) | `remove_rows` |
| MaterialInstance (1) | `clear_parameters` |
| Object (1) | `reset_properties` |
| SkeletalMesh (1) | `remove_socket` |
| StringTable (1) | `remove_entry` |
| Sequencer keyframing (1) | `remove_key_at_frame` |
| Programmatic (1) | `execute_tool_script` |
| Fab (1) | `InstallFabListing` |
| GameplayTags (1) | `RemoveTag` |
| GameplayCue (1) | `RemoveCueTag` |
| Plugin (1) | `RemovePluginDependency` |
| Config (1) | `ResetSectionToDefaults` |

### Tools that need more than a label

Five tools are not "dangerous" so much as *unbounded*. They are listed separately because a
class of `DESTRUCTIVE` understates them:

| Tool | Why |
| --- | --- |
| `ProgrammaticToolset.execute_tool_script` | Runs Python that can call **any** of the 839 tools in a batch, in one call, with no per-call review. Equivalent to giving the model a shell over the whole API. |
| `SlateInspector.Click / Type / PressKey / Drag / FillForm / SelectOption` | Drives the editor UI by synthesising Slate events. Whatever the UI can do, this can do — including things no tool exposes, like typing `py` into the console. This is the escape hatch around every other permission boundary. |
| `ConfigSettingsToolset.SetSectionProperties` | Edits and **saves** project/editor settings sections. Can change `DefaultEngine.ini`-level config through the settings API. |
| `PluginToolset.SetPluginEnabled / CreatePlugin / UpdatePluginDescriptor` | Changes the plugin list and rewrites `.uplugin` files. `SetPluginEnabled` takes effect on restart — a change that survives the session and is easy to miss. |
| `FabToolset.InstallFabListing` | Downloads and installs third-party content from the internet into the project. Licensing and external-charge implications. |

---

## 10. Asset inspection and management

Well covered, with two real boundaries.

| Capability | Tools |
| --- | --- |
| Find / inspect | `find_assets` (folder, name, type, tags, recursive), `get_asset_class`, `get_asset_tags`, `get_metadata_tags`, `get_size`, `exists` |
| Dependency graph | `get_dependencies`, `get_referencers` |
| State | `is_dirty`, `is_checked_out`, `can_edit_asset` |
| Mutate | `move`, `duplicate`, `create_folder`, `update_metadata_tags`, `save_assets` |
| Files | `read_file`, `write_file` — **restricted to `/Game/`, enabled plugin Content, and `Saved/`; plain text only** |
| Editor view | `GetSelectedAssets`, `GetOpenAssets`, `GetContentBrowserPath`, `SetContentBrowserPath`, `OpenEditorForAsset`, `CaptureAssetImage` |
| Logs | `GetLogEntries`, `GetLogCategories`, `GetVerbosity`, `SetVerbosity` |

Two boundaries worth stating plainly:

1. **`read_file` / `write_file` cannot reach arbitrary disk paths.** They are scoped to content
   directories and `Saved/`. That is good containment — but it also means the toolset cannot
   read the Unity source, so a "read the FBX and import it" workflow must go through
   `SkeletalMeshTools.import_file`, which takes an absolute path on disk.
2. **There is no asset *validation* tool.** No static-mesh or skeletal-mesh sanity check, no
   material analysis beyond `get_referencing_materials`. Content correctness has to be verified
   by other means.

---

## 11. Build and automation testing

| Need | Available |
| --- | --- |
| Discover tests | `DiscoverTests` (initialises automation workers once per session) |
| List tests | `ListTests(nameFilter, tagFilter, limit)` |
| Run tests | `RunTests(testNames[])`, `RunTestsByFilter(filterExpression)` |
| Monitor | `GetTestStatus`, `GetTestResults` |
| Abort | `StopTests` |
| **Cook / package / build** | **none** |
| **Project Launcher / staging** | **none** |
| **Commandlet execution** | **none** |

Automation tests are fully covered. **Packaging is not exposed at all** — no cook, no stage, no
build. Combined with `KI-11` (no MSVC / Windows SDK), a shipping build remains unproven by two
independent mechanisms.

---

## 12. Errors and incomplete discovery

Reported as found, not smoothed over.

| # | Issue | Detail | Impact |
| --- | --- | --- | --- |
| E1 | `prompts/list` rejected | HTTP 400, server log: `Error: Call to unknown method "prompts/list"` | Server implements `tools` + `resources` only. Not a fault — just no prompt templates. |
| E2 | `resources/list` empty | `{"resources":[]}` | Zero MCP resources. All discovery must go through `tools/call`. |
| E3 | `serverInfo` blank | `name`, `title`, `version` all empty strings | No way to identify server build from the protocol. Version had to come from `Build.version` + log. |
| E4 | Duplicate entries in `list_toolsets` | `GetAssetDiscoveryInfo`, `FindNiagaraScripts`, `GetNiagaraScriptDigest` appear as top-level names but are **not** resolvable toolsets; `describe_toolset` returns *"Toolset not found"*. They are tools inside `NiagaraToolsets.NiagaraToolset_Assets`. | 56 printed entries, 53 real toolsets. Any script that trusts the printed count will be wrong. |
| E5 | First discovery client hung | A PowerShell client stalled on the first `describe_toolset` call and wrote 0 files over 10 minutes. Abandoned and replaced with a Node HTTP client, which completed all 53 in 18.7 s. | No data lost, no tool double-called destructively. Worth knowing that naive HTTP clients can stall against this server. |
| E6 | Agent-side MCP late to connect | `unreal` was not connected at stage start; `list_mcp_resources` returned empty and `list_mcp_events` errored. | Discovery ran twice (agent + direct client) and agreed. Still a `KI-01` remnant: config was not reloaded with the session. |
| E7 | `server/discover` unknown | Log shows `Error: Call to unknown method "server/discover"` at 01:46 — a probe from a client that expects a discovery extension. | Cosmetic; the server has no discovery method. |
| E8 | MetaHuman RHI warning unexplained by config | `LogMetaHumanCore: Warning: Unsupported RHI. Set RHI to DirectX 12` fires at module load even though RHI is D3D12. Most likely an adapter capability check failing (SM5-class integrated GPU), but **that is inference, not measurement.** | Unverified root cause. Must be settled before any MetaHuman work. |

**Incomplete:** I did not call a single non-read tool, so behaviour is unproven for *every*
modifying and destructive tool. Their schemas are known; their actual effects are not. That is
by design for this stage, and it means "it works" cannot be claimed for anything until Stage 3
tests it.

---

## 13. Security risks

| # | Risk | Severity | Detail |
| --- | --- | --- | --- |
| S1 | **No authentication on the MCP endpoint** | LOW *while loopback-only* | Any local process can connect and call all 839 tools, including `execute_tool_script` and `AssetTools.delete`. Verified loopback-only today; one misconfiguration (bind `0.0.0.0`, port forward, tunnel) exposes full project control with no credential. |
| S2 | **SlateInspector bypasses every other boundary** | HIGH | Synthesised clicks and keystrokes can reach functionality with no tool — console commands, `py`, editor dialogs, anything. Read-only enforcement cannot be guaranteed by inspecting the tool list alone while this toolset is enabled. |
| S3 | **`execute_tool_script` collapses 839 tools into one call** | HIGH | One invocation can chain arbitrary destructive operations with no intermediate review. If a prompt injection ever reaches this tool, the blast radius is the whole API. |
| S4 | **Config mutation through settings API** | MEDIUM | `SetSectionProperties` + `SaveSection` can change project config and persist it. Not file-scoped like `write_file`. A model-driven config change would survive restarts and look like authored config. |
| S5 | **Plugin mutation** | MEDIUM | `SetPluginEnabled` / `CreatePlugin` / `UpdatePluginDescriptor` rewrite project structure. Changes take effect on restart — a silent difference between sessions. |
| S6 | **Fab egress and licensing** | MEDIUM | `SearchFabListings`, `GetFabListingDetails`, `FabSignIn` contact Epic over the network using the signed-in account. `InstallFabListing` installs content — potentially paid, potentially licensed. Directly conflicts with "no purchases / no external charges without approval". |
| S7 | **`MCPClientToolset` is mounted** | MEDIUM | Unreal can act as an MCP *client* and connect **outward** to other MCP servers. Outbound capability exists in the running editor even though we only use the inbound server. |
| S8 | **EULA / data-handling warning from the plugin itself** | MEDIUM | Quote: *"Data transmitted via this plugin to your connected LLM service is Licensed Technology under the UE EULA. You are responsible for ensuring your LLM provider does not use it as training input."* Any content passed through this MCP server carries that obligation. |
| S9 | **`write_file` is a text-file write primitive inside content dirs** | LOW | Scoped to `/Game/`, plugin Content, and `Saved/`, plain-text only. Cannot escape to arbitrary disk. Still a write primitive that can overwrite project text data. |
| S10 | **No audit log of MCP calls** | LOW | The server does not record who called what. The only evidence of agent actions is the agent's own transcript. |
| S11 | **Repo on removable exFAT** (carried from Stage 1.5, `KI-15`) | MEDIUM | Every destructive call lands on a volume with no journaling. Deletion plus an unplugged drive is unrecoverable. |

### What is NOT a risk

- The endpoint refused `10.214.201.212:8000` — no LAN exposure.
- `write_file` and `read_file` are path-scoped; they cannot touch the Unity source or system files.
- No credential is stored in the project. The AndroidFileServer token was removed before the
  baseline commit and the plugin is disabled.
- `SemanticSearchToolset` has no API key configured (`CAPTION API KEY MISSING` /
  `EMBED API KEY MISSING` in the log), so it cannot transmit content to a third party even if
  called.

---

## 14. Missing and unsupported capabilities

| ID | Gap | Consequence for Stage 3 |
| --- | --- | --- |
| `GAP-01` | **No MetaHuman toolset** | Cannot create or edit MetaHumans through MCP. This is the central Stage 3 dependency and it does not exist. |
| `GAP-02` | **No audio toolset** | Sound cues, MetaSounds, attenuation, audio components cannot be authored or assigned by any tool. The frozen audio values would have to be applied by hand in the editor. |
| `GAP-03` | **No cook / package / stage** | Shipping build cannot be produced or verified through MCP. Compounds `KI-11`. |
| `GAP-04` | **No general Python over MCP** | `PythonScriptPlugin` is mounted but unreachable. No escape hatch for unsupported operations except the sandbox or UI automation. |
| `GAP-05` | **No animation-asset tools** | No montage, blend space, or Anim Blueprint authoring. Anims must be imported FBX or Sequencer-driven. |
| `GAP-06` | **No localization tooling** | String tables exist (8 tools) but there is no gather/export/import pipeline. English/Tamil parity must be checked another way. |
| `GAP-07` | **No interface tools for Blueprint** | Cannot add/implement a Blueprint interface through tools. |
| `GAP-08` | **No asset validation** | No mesh/material/reference validation tool. |
| `GAP-09` | **MetaHuman RHI warning** | Cause unconfirmed; adapter is SM5-class with 128 MB dedicated VRAM. |
| `GAP-10` | **No prompt/resource endpoints** | Discovery and orchestration must be scripted over `tools/call`. |
| `GAP-11` | **`serverInfo` empty** | Cannot assert server build from protocol. |
| `GAP-12` | **Behaviour still unproven** | 0 of 82 destructive and 0 of 363 modifying tools have been exercised. |

---

## 15. What this stage did NOT do

- Called **no** modifying tool. `save_assets`, `create`, `import_file`, `set_*`, `compile_*` — none invoked.
- Called **no** destructive tool.
- Created, imported, moved, renamed, deleted or saved **no** asset. `Content/` is still empty (verified).
- Edited no config, no plugin, no `.uproject`.
- Did not start PIE, did not open an asset editor, did not screenshot.
- Did not add a Git remote, commit, or push. Working tree still clean at `44d7e76`.
- Did not touch the Unity source.
- The only tool calls made against the project were: `initialize`, `notifications/initialized`,
  `tools/list`, `list_toolsets`, `describe_toolset` ×53, `get_execution_environment`,
  `resources/list`, `prompts/list`. All read-only. `get_execution_environment` is the only
  non-catalogue call and it returns static documentation.

---

## 16. Recommended next-stage workflow

The plan assumed MCP could build MetaHumans. It cannot. Proposal, in order:

### Step 0 — decide the MetaHuman route (blocking, owner decision)

| Option | What it means | Cost |
| --- | --- | --- |
| **A. Hand-authored MetaHumans** | Create the 7 MetaHumans in the editor UI (MetaHuman Character), one at a time. MCP builds everything *around* them: Blueprints, Data Assets, Sequencer. | Slow, manual, requires a capable GPU. Does not use the toolchain we just mapped. |
| **B. MetaHuman via Fab / ready-made** | Acquire MetaHuman presets and adapt. Still needs editor UI for identity work. | Licensing + external download — needs explicit approval. |
| **C. Build a MetaHuman toolset** | Write a C++/plugin toolset that wraps `MetaHumanCharacter` APIs and registers with `ToolsetRegistry`. Would make Stage 3 fully automatable. | Requires MSVC + Windows SDK (`KI-11`) and real engine API work. Weeks, not hours. |
| **D. Defer MetaHuman, build the game first** | Build characters as placeholder skeletal meshes; treat MetaHuman as a content swap later. Keeps 7-character logic, timing, and data structures testable now. | Loses the "native MetaHuman" promise until swapped. |

My recommendation: **D now, A later, C only if you commit to a toolchain.** The data layer,
Blueprint layer and Sequencer layer are all well covered by MCP and can be built and verified
today; MetaHuman is the one area with zero coverage.

### Step 1 — harden the boundary before any write (30 min, recommended)

1. Add an explicit allow-list in `opencode.jsonc`/session policy for the toolsets Stage 3 needs.
2. Treat `SlateInspector` and `execute_tool_script` as **outside** the allow-list by default.
3. Keep `ConfigSettingsToolset`, `PluginToolset`, `FabToolset` outside the allow-list.
4. Re-verify `git status` clean before and after every write batch.
5. Commit after every logical unit with a message that names the toolsets used.

### Step 2 — Stage 3a: data layer, no MetaHuman needed

1. `DataAssetTools.create` for the character registry, then populate via the Data Asset tools.
2. `DataTableTools` / `CurveTableTools` / `StringTableTools` for the frozen numeric baselines and
   the English/Tamil strings.
3. Verify with `AssetTools.find_assets` + `get_asset_tags`, then `save_assets`, then commit.

Every value copied verbatim: reveal times 0.40 → 6.70 s, Kannan at 6.70 s, no re-mapping.

### Step 3 — Stage 3b: Blueprints

1. `BlueprintTools.create` for the game mode, player controller, and 7 character actors.
2. Graph authoring through `read_graph_dsl` → `write_graph_dsl` for the reveal controller.
3. `compile_blueprint` after each graph write; `GetLogEntries` to catch compile errors.
4. Commit per blueprint.

### Step 4 — Stage 3c: Sequencer

1. `SequencerTools` to build one master level sequence with 7 camera cuts at the frozen times.
2. `SequencerKeyframingTools` for fades; `SequencerConditionTools` for gating.
3. Verify by `GetTestResults` after running the automation suite.

### Step 5 — only then, MetaHuman (blocked)

Needs the Step 0 decision **and** a GPU that can run the MetaHuman editor. On Intel UHD with
128 MB dedicated VRAM, expect this to fail regardless of which route is chosen.

---

## 17. Bottom line

| Item | State |
| --- | --- |
| Connection | **verified**, HTTP 200, protocol `2025-11-25`, loopback-only |
| Engine | 5.8.4-58902052, promoted build |
| Toolsets | **53 / 53 enumerated** |
| Tools with schema | **836 / 836** |
| Classification | **836 / 836, zero unclassified** |
| MetaHuman | **0 tools — `GAP-01`, blocking** |
| Blueprint | 53 tools, strong |
| Python | sandboxed orchestration only — `GAP-04` |
| Audio | 0 tools — `GAP-02` |
| Build/package | 0 tools — `GAP-03` |
| Project modified | **nothing** — repo clean, `Content/` empty |

**Stopped here.** No implementation started, no asset created, no MetaHuman attempted.
Awaiting authorisation and a decision on §16 Step 0.
