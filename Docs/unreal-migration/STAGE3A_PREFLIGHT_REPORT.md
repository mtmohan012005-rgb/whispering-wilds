# STAGE 3A — PREFLIGHT AND CONTROLLED WRITE-POLICY PREPARATION

**The Whispering Wilds** — Unity 6 → Unreal Engine 5.8.4
Project: `D:\TheWhisperingWilds` · Blueprint-only · MetaHuman route: **PLACEHOLDER-FIRST**
Executed: 2026-12-10 · Scope: **preflight only**

**Result: COMPLETE, with one blocker.** Storage has no suitable NTFS destination (`BLOCKED`,
§1.4). The write allow-list is defined at 222 of 836 tools with zero destructive tools
permitted (§3). The seven-character architecture is specified but **not created** (§4).
Hardware cannot run the MetaHuman editor (§5). Audio is specified as data-only with the gap
recorded (§6).

**Project modified: nothing.** Repo clean at `44d7e76`, `Content/` still empty, 0 files.

---

## 0. Scope and authorization

This stage was authorised to *prepare* and *report*. It was not authorised to create.

| Constraint | Held? | Evidence |
| --- | --- | --- |
| No Blueprint created | yes | `Content/` contains 0 files |
| No Data Asset created | yes | same |
| No placeholder created | yes | same |
| No Unreal configuration modified | yes | repo clean vs `44d7e76` |
| No RHI / render setting changed | yes | `DefaultGraphicsRHI_DX12` untouched |
| No project file moved or copied | yes | `D:` layout unchanged |
| No Unity project modification | yes | newest write in `unity/` predates this session |
| No drive formatted, no file deleted | yes | read-only enumeration only |
| No global Git config change | yes | no `git config --global` executed |

The only operations performed were: volume/partition/disk queries, file-size measurement,
read-only reads of engine headers and engine content paths, reads of the frozen registry, and
`Select-String`/`rg` searches inside the Unity project. No MCP tool was called in this stage.

---

## 1. Storage preflight

### 1.1 Volumes present

Measured with `Get-Volume` / `Get-CimInstance Win32_LogicalDisk`.

| Drive | File system | Type | Label | Size | Free | Status |
| --- | --- | --- | --- | --- | --- | --- |
| `C:` | **NTFS** | Fixed | ACER | 236.87 GB | **26.99 GB** | Healthy, boot volume |
| `D:` | **exFAT** | Removable | — | 114.61 GB | **78.5 GB** | Healthy, **current project** |
| `E:` | FAT | Removable | RUFUS_BOOT | ~0 GB | 0 GB | Rufus boot remainder, no space |
| *(none)* | NTFS | Fixed | — | 1.09 GB | 0.11 GB | **Recovery partition** — not usable |

There is no fourth volume. The `1.09 GB` NTFS entry is Windows Recovery (`Get-Partition` →
`Type: Recovery`), has no drive letter, and holds 0.11 GB free. It is not a candidate.

### 1.2 Physical disks

| Disk | Model | Bus | Media | Size | Partitions |
| --- | --- | --- | --- | --- | --- |
| 0 | `BIWIN AP423 CE480TC8800-256G` | NVMe | **SSD** | 238.5 GB | System 0.5 GB · Reserved 0.02 GB · `C:` 236.87 GB · Recovery 1.09 GB |
| 1 | `USB SanDisk 3.2Gen1` | USB | Unspecified | 114.6 GB | `D:` 114.61 GB · `E:` ~0 GB |

Only two physical devices exist. The NTFS volume (`C:`) and the volume holding the project
(`D:`) are **different devices with different file systems** — the project is not on the NTFS
disk.

### 1.3 Current footprint (measured, not estimated)

| Item | Size |
| --- | --- |
| `D:\TheWhisperingWilds` (whole project, 70 files) | **131.49 MB** |
| `…\Content` | **0.00 MB — 0 files** |
| `…\Intermediate` | 129.2 MB (10 files, generated) |
| `…\DerivedDataCache` (project-local) | 1.8 MB |
| `…\Saved` | 0.5 MB |
| Local DDC `%LOCALAPPDATA%\UnrealEngine\Common\DerivedDataCache` | 4.7 MB |
| Engine install `C:\Users\mohan\Epic Games\UE_5.8` | **35.4 GB** |
| Engine DDC `…\UE_5.8\Engine\DerivedDataCache` | 1.67 GB |

So an *empty* 5.8 project on `C:` already occupies ≈ 0.13 GB of project data plus DDC growth,
on top of a 35.4 GB engine. Free space on `C:` is 26.99 GB.

### 1.4 Verdict — **BLOCKED**

> **No suitable NTFS destination exists for this project and its future MetaHuman assets.**

| Candidate | Suitable? | Why |
| --- | --- | --- |
| `C:` NTFS, fixed SSD | **Partly** | Correct file system, journaled, on NVMe. But **26.99 GB free** total, shared with Windows, the page file and a 35.4 GB engine. Sufficient for Stage 3a-3c; **not** sufficient for MetaHuman asset import or packaging. |
| `D:` exFAT, removable USB | **No** | Correct capacity (78.5 GB) but the wrong file system: no journaling, no atomic-rename guarantees, and the volume can be removed mid-write. This is `KI-15`, already on the register. |
| `E:` FAT, removable | No | 0 GB free; boot-media remainder. |
| Recovery partition | No | 0.11 GB free, no drive letter. |
| New internal disk | Not present | No third physical device is attached. |

The blocker is not capacity — it is that **the only large volume is exFAT on removable media,
and the only journaled volume has 27 GB free against a requirement that will exceed it.**

### 1.5 Recommendation

Three options, in the order I would take them:

| Option | Action | Consequence |
| --- | --- | --- |
| **1. Proceed on `D:`, gate the move on MetaHuman** *(recommended)* | Keep the project where it is for Stage 3a-3c. Revisit storage before any MetaHuman import or packaging. | Zero risk of filling `C:`. Carries the exFAT risk of `KI-15` for the duration of Stage 3a-3c, which is all text and small binary assets — recoverable from Git. |
| 2. Free `C:` then relocate | Needs ≥ 80 GB free on `C:` before relocating a MetaHuman-bearing project. Today: 27 GB. | Correct file system, but requires deleting ≥ 53 GB of data the owner has not authorised me to touch. |
| 3. Add an internal NTFS SSD | 250 GB-1 TB NVMe or SATA. | The only option that removes both the exFAT risk and the capacity risk. External charge — requires approval. |

**Measured trigger to revisit:** relocate before free space on `C:` would drop below 20 GB
during a build, or before the first MetaHuman asset is imported — whichever comes first.

**Not done in this stage, by instruction:** no drive formatted, no file deleted, no project
moved or copied, no global Git configuration changed.

---

## 2. MCP allow-list

### 2.1 Method

Every permitted tool was selected by name from `STAGE2_TOOL_INVENTORY.csv`, then **validated
against the Stage 2 catalogue** by a script that refused to emit the list if any tool name was
unknown, if any tool appeared twice, or if any selected tool was classified `DESTRUCTIVE`. The
validation passed on all three checks, and the emitted file is
`docs/unreal-migration/STAGE3_ALLOWLIST.csv` (222 rows: group, toolset, tool, class, arguments,
purpose, restriction).

Signatures in §3.4 are copied from the catalogue, not retyped from memory. `*` marks a required
argument.

### 2.2 Totals

| Measure | Count |
| --- | --- |
| Tools in the engine | **836** |
| **Permitted** | **222** (26.6 %) |
| — of which read-only | 127 |
| — of which state-modifying | 95 |
| — of which destructive | **0** |
| Denied | **614** |
| — of which destructive | **82 (all of them)** |
| Toolsets fully permitted | 2 (`DataAssetTools`, `AutomationTestToolset`) |
| Toolsets partly permitted | 11 |
| Toolsets fully denied | 40 |
| Unclassified | 0 |

222 + 614 = 836. The counts reconcile exactly.

### 2.3 Default-deny rule

> A tool is permitted **only** if it appears in `STAGE3_ALLOWLIST.csv`. Everything else —
> including every read-only tool — is denied. The list is the whole policy; there is no
> "obviously safe" category.

This matters because "read-only" is not automatically safe to grant: `SlateInspector.WaitFor`
is `READ` and is still denied, because it enables UI-driven workflows that no other tool can
reach.

### 2.4 Explicit denials — the named cases

Each of these was denied by the brief. Full signatures, from the catalogue.

| Tool | Signature | Why denied |
| --- | --- | --- |
| `ProgrammaticToolset.execute_tool_script` | `script:string*` | One call can invoke any of the 836 tools in an unreviewed batch. Collapses the whole policy into a single permission. |
| `SlateInspectorToolset.Click` | `ref:string*, button:string, doubleClick:boolean, modifiers:object` | Synthesises real Slate clicks. Reaches functionality with no tool at all. |
| `SlateInspectorToolset.Type` | `ref:string*, text:string*, submit:boolean` | Synthesised text entry, including into the console. |
| `SlateInspectorToolset.PressKey` | `key:string*` | Synthesised keystrokes. |
| `SlateInspectorToolset.Drag` | `startRef:string*, endRef:string*, modifiers:object` | Synthesised drag. |
| `SlateInspectorToolset.FillForm` | `fields:array*` | Multi-field synthetic entry. |
| `SlateInspectorToolset.SelectOption` | `ref:string*, value:string*` | Synthetic combo selection. |
| `ConfigSettingsToolset.SetSectionProperties` | `containerName:string*, categoryName:string*, sectionName:string*, propertiesJson:string*` | Writes project/editor settings through the settings API, bypassing file scope. |
| `ConfigSettingsToolset.SaveSection` | `containerName:string*, categoryName:string*, sectionName:string*` | Persists those settings to disk. |
| `ConfigSettingsToolset.ResetSectionToDefaults` | `containerName:string*, categoryName:string*, sectionName:string*` | Destructive reset of a whole config section. |
| `PluginToolset.SetPluginEnabled` | `pluginName:string*, bEnabled:boolean*` | Changes the plugin list; takes effect on restart and is easy to miss. |
| `PluginToolset.CreatePlugin` | `pluginName:string*, relativePluginLocation:string*, bPlaceInEngine:boolean*, templateInfo:object*, description:string*` | Creates plugin scaffolding and modifies project structure. |
| `PluginToolset.UpdatePluginDescriptor` | `pluginName:string*, newDescriptor:object*` | Rewrites `.uplugin` files. |
| `FabToolset.InstallFabListing` | `listingId:string*, assetFormat:string*, engineVersion:string, distributionMethod:string, title:string, fileId:string` | Network egress and third-party content install; licensing and charge implications. |
| `BlueprintTools.write_graph_dsl` | `graph:object*, code:string*` | Replaces an entire graph wholesale from text. A single typo can erase a verified graph; classified DESTRUCTIVE for that reason. |
| `AssetTools.write_file` | `file_path:string*, content:string*` | Overwrites a file in place; classified DESTRUCTIVE. Text writes are not needed for asset authoring — assets are created by typed tools, not by writing files. |
| `AssetTools.delete` | `path:string*` | Deletes an asset. |
| `ObjectTools.reset_properties` | `instance:object*, properties:array*` | Resets properties to class defaults, silently discarding authored values. |

**`SlateInspectorToolset` is denied in full — all 14 tools**, not only the six interactive ones.
The remaining eight (`WaitFor`, `Observe`, `Unobserve`, `ListObservers`, `Snapshot`,
`Screenshot`, `Hover`, `SelectOption`) exist only to drive or observe the UI and add nothing
that a typed tool does not already provide. Denying the whole toolset removes any ambiguity
about whether `KI-20` is closed.

### 2.5 The 82 destructive tools — all denied

Listed exhaustively so the denial is auditable rather than asserted.

| # | Toolset | Tool | Signature |
| --- | --- | --- | --- |
| 1 | `SequencerConditionTools` | `clear_section_condition` | `section:object*` |
| 2 | `SequencerConditionTools` | `clear_track_condition` | `track:object*` |
| 3 | `SequencerConditionTools` | `clear_track_row_condition` | `track:object*, row_index:integer*` |
| 4 | `SequencerControlRigTools` | `delete_anim_layer` | `index:integer*` |
| 5 | `SequencerControlRigTools` | `delete_space` | `sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*` |
| 6 | `ControlRigTools` | `delete_node` | `control_rig:object*, graph:object*, node:object*` |
| 7 | `ControlRigTools` | `disconnect_pins` | `control_rig:object*, graph:object*, source_pin:object*, target_pin:object*` |
| 8 | `ControlRigTools` | `remove_variable` | `control_rig:object*, name:string*` |
| 9 | `SequencerKeyframingTools` | `remove_key_at_frame` | `section:object*, channel_name:string*, frame:integer*` |
| 10 | `SequencerTools` | `delete_all_marked_frames` | `sequence:object*` |
| 11 | `SequencerTools` | `delete_marked_frame` | `sequence:object*, index:integer*` |
| 12 | `SequencerTools` | `remove_actors_from_binding` | `actors:array*, binding:object*` |
| 13 | `SequencerTools` | `remove_all_bindings` | `binding:object*` |
| 14 | `SequencerTools` | `remove_binding` | `binding:object*` |
| 15 | `SequencerTools` | `remove_binding_tag` | `sequence:object*, tag_name:string*` |
| 16 | `SequencerTools` | `remove_invalid_bindings` | `binding:object*` |
| 17 | `SequencerTools` | `remove_root_folder` | `sequence:object*, folder:object*` |
| 18 | `SequencerTools` | `remove_section` | `track:object*, section:object*` |
| 19 | `SequencerTools` | `remove_track` | `binding:object*, track:object*` |
| 20 | `SequencerTools` | `remove_track_from_sequence` | `sequence:object*, track:object*` |
| 21 | `SequencerTools` | `replace_binding_with_actors` | `actors:array*, binding:object*` |
| 22 | `ConfigSettingsToolset` | `ResetSectionToDefaults` | `containerName:string*, categoryName:string*, sectionName:string*` |
| 23 | `DataflowAgentToolset` | `DisconnectNodePins` | `fromNode:object*, fromPin:string*, toNode:object*, toPin:string*` |
| 24 | `DataflowAgentToolset` | `RemoveCommentBox` | `graph:object*, commentId:string*` |
| 25 | `DataflowAgentToolset` | `RemoveNode` | `graph:object*, node:object*` |
| 26 | `DataflowAgentToolset` | `RemoveVariable` | `graph:object*, name:string*` |
| 27 | `ActorTools` | `remove_component` | `component:object*` |
| 28 | `ActorTools` | `remove_tag` | `actor:object*, tag:string*` |
| 29 | `AssetTools` | `delete` | `path:string*` |
| 30 | `AssetTools` | `write_file` | `file_path:string*, content:string*` |
| 31 | `BlueprintTools` | `break_pins` | `output_pin:object*, input_pin:object*` |
| 32 | `BlueprintTools` | `delete_node` | `node:object*` |
| 33 | `BlueprintTools` | `remove_function_graph` | `blueprint:object*, graph_name:string*` |
| 34 | `BlueprintTools` | `remove_function_param` | `graph:object*, param_name:string*, input_param:boolean*` |
| 35 | `BlueprintTools` | `remove_node_pin` | `node:object*, pin:object*` |
| 36 | `BlueprintTools` | `remove_variable` | `blueprint:object*, name:string*, graph:object` |
| 37 | `BlueprintTools` | `write_graph_dsl` | `graph:object*, code:string*` |
| 38 | `CurveTableTools` | `remove_row` | `curve_table:object*, row_name:string*` |
| 39 | `DataTableTools` | `remove_rows` | `data_table:object*, row_names:array*` |
| 40 | `MaterialInstanceTools` | `clear_parameters` | `instance:object*` |
| 41 | `MaterialTools` | `delete_expression` | `material_or_function:object*, expression:object*` |
| 42 | `MaterialTools` | `delete_parameter_group` | `material_or_function:object*, group_name:string*` |
| 43 | `MaterialTools` | `delete_unused_expressions` | `material:object*` |
| 44 | `MaterialTools` | `disconnect_expressions` | `to_expression:object*, to_input_name:string*` |
| 45 | `MaterialTools` | `disconnect_from_output` | `material:object*, material_property:string*` |
| 46 | `ObjectTools` | `reset_properties` | `instance:object*, properties:array*` |
| 47 | `ProgrammaticToolset` | `execute_tool_script` | `script:string*` |
| 48 | `SceneTools` | `delete_folder` | `folder_path:string*` |
| 49 | `SceneTools` | `merge_actors` | `actors:array*, output_path:string*, name:string*, destroy_source_actors:boolean` |
| 50 | `SceneTools` | `remove_from_scene` | `actor:object*` |
| 51 | `SkeletalMeshTools` | `remove_socket` | `mesh:object*, socket_name:string*` |
| 52 | `StaticMeshTools` | `remove_collisions` | `mesh:object*` |
| 53 | `StaticMeshTools` | `remove_lods` | `mesh:object*` |
| 54 | `StringTableTools` | `remove_entry` | `string_table:object*, key:string*` |
| 55 | `FabToolset` | `InstallFabListing` | `listingId:string*, assetFormat:string*, engineVersion:string, distributionMethod:string, title:string, fileId:string` |
| 56 | `GameplayTagsToolset` | `RemoveTag` | `tagName:string*` |
| 57 | `GameplayCueToolset` | `RemoveCueTag` | `cueTag:string*` |
| 58 | `NiagaraToolset_System` | `RemoveEmitter` | `emitterToRemove:object*` |
| 59 | `NiagaraToolset_System` | `RemoveModule` | `moduleToRemove:object*` |
| 60 | `NiagaraToolset_System` | `RemoveRenderer` | `rendererToRemove:object*` |
| 61 | `NiagaraToolset_System` | `RemoveSetParameterEntry` | `moduleRef:object*, parameterName:string*` |
| 62 | `NiagaraToolset_System` | `RemoveUserVariables` | `system:object*, variablesToRemove:array*` |
| 63 | `PCGToolset` | `DisconnectNodePins` | `fromNode:object*, fromPinLabel:string*, toNode:object*, toPinLabel:string*` |
| 64 | `PCGToolset` | `RemoveCommentBox` | `graph:object*, commentId:string*` |
| 65 | `PCGToolset` | `RemoveGraphParams` | `graph:object*, paramNames:array*` |
| 66 | `PCGToolset` | `RemoveNode` | `graph:object*, node:object*` |
| 67 | `PCGToolset` | `ResetGraphInstanceParams` | `pCGVolume:object*, paramNames:array*` |
| 68 | `PhysicsAssetToolset` | `RemoveBody` | `physicsAsset:object*, boneName:string*` |
| 69 | `PhysicsAssetToolset` | `RemoveConstraint` | `physicsAsset:object*, bone1Name:string*, bone2Name:string*` |
| 70 | `PhysicsAssetToolset` | `RemoveShape` | `physicsAsset:object*, boneName:string*, shapeName:string*` |
| 71 | `PluginToolset` | `RemovePluginDependency` | `pluginName:string*, dependencyName:string*` |
| 72 | `SlateInspectorToolset` | `Click` | `ref:string*, button:string, doubleClick:boolean, modifiers:object` |
| 73 | `SlateInspectorToolset` | `Drag` | `startRef:string*, endRef:string*, modifiers:object` |
| 74 | `SlateInspectorToolset` | `FillForm` | `fields:array*` |
| 75 | `SlateInspectorToolset` | `PressKey` | `key:string*` |
| 76 | `SlateInspectorToolset` | `Type` | `ref:string*, text:string*, submit:boolean` |
| 77 | `SlateInspectorToolset` | `Windows` | `action:string, index:integer` |
| 78 | `UMGToolSet` | `RemoveUIComponent` | `widgetBlueprint:object*, widgetName:string*, componentClass:object*` |
| 79 | `UMGToolSet` | `RemoveWidget` | `widgetBlueprint:object*, widget:object*` |
| 80 | `UMGToolSet` | `ReplaceWidgetWithChild` | `widgetBlueprint:object*, widgetToReplace:object*` |
| 81 | `UMGToolSet` | `ReplaceWidgetWithNamedSlot` | `widgetBlueprint:object*, widgetToReplace:object*, namedSlot:string*` |
| 82 | `UMGToolSet` | `ReplaceWidgetWithTemplate` | `widgetBlueprint:object*, widgetToReplace:object*, templateClass:object*` |

### 2.6 Remaining denials, by toolset

Everything below is denied under the default-deny rule. This table is the negative space of
the allow-list: it shows what the agent cannot do.

| Toolset | Denied | of which READ | of which MODIFY | of which DESTRUCTIVE |
| --- | --- | --- | --- | --- |
| `ConfigSettingsToolset` | 8 | 5 | 2 | 1 |
| `DataRegistryTools` | 7 | 7 | 0 | 0 |
| `DataflowAgentToolset` | 22 | 7 | 11 | 4 |
| `EditorAppToolset` | 11 | 3 | 8 | 0 |
| `LogsToolset` | 1 | 0 | 1 | 0 |
| `FabToolset` | 6 | 4 | 1 | 1 |
| `AbilitySystemInspectorToolset` | 4 | 4 | 0 | 0 |
| `AttributeSetToolset` | 2 | 2 | 0 | 0 |
| `GameplayCueToolset` | 8 | 4 | 3 | 1 |
| `GameFeaturesToolset` | 7 | 5 | 2 | 0 |
| `GameplayTagsToolset` | 6 | 3 | 2 | 1 |
| `NiagaraToolset_Assets` | 3 | 3 | 0 | 0 |
| `NiagaraToolset_Blueprint` | 2 | 0 | 2 | 0 |
| `NiagaraToolset_Component` | 4 | 2 | 2 | 0 |
| `NiagaraToolset_Info` | 1 | 1 | 0 | 0 |
| `NiagaraToolset_System` | 46 | 28 | 13 | 5 |
| `PCGSpatialToolset` | 1 | 0 | 1 | 0 |
| `PCGToolset` | 30 | 10 | 15 | 5 |
| `PhysicsAssetToolset` | 17 | 5 | 9 | 3 |
| `PluginToolset` | 17 | 12 | 4 | 1 |
| `SemanticSearchToolset` | 2 | 2 | 0 | 0 |
| `SlateInspectorToolset` | 14 | 2 | 6 | 6 |
| `AgentSkillToolset` | 4 | 2 | 2 | 0 |
| `UMGToolSet` | 23 | 7 | 11 | 5 |
| `WorldConditionTools` | 2 | 2 | 0 | 0 |
| `BehaviorTreeTools` | 7 | 7 | 0 | 0 |
| `SequencerConditionTools` | 9 | 3 | 3 | 3 |
| `ControlRigTools` | 44 | 21 | 20 | 3 |
| `SequencerControlRigTools` | 72 | 26 | 44 | 2 |
| `SequencerCustomBindingTools` | 8 | 3 | 5 | 0 |
| `SequencerImportExportTools` | 6 | 2 | 4 | 0 |
| `SequencerKeyframingTools` | 12 | 4 | 7 | 1 |
| `SequencerOutlinerTools` | 18 | 11 | 7 | 0 |
| `SequencerTools` | 42 | 8 | 22 | 12 |
| `ConversationTools` | 7 | 7 | 0 | 0 |
| `ActorTools` | 11 | 4 | 5 | 2 |
| `AssetTools` | 4 | 0 | 2 | 2 |
| `BlueprintTools` | 7 | 0 | 0 | 7 |
| `CurveTableTools` | 9 | 2 | 6 | 1 |
| `DataTableTools` | 10 | 4 | 5 | 1 |
| `MaterialTools` | 22 | 8 | 9 | 5 |
| `MaterialInstanceTools` | 13 | 5 | 7 | 1 |
| `ObjectTools` | 1 | 0 | 0 | 1 |
| `PrimitiveTools` | 4 | 0 | 4 | 0 |
| `ProgrammaticToolset` | 2 | 1 | 0 | 1 |
| `SceneTools` | 14 | 4 | 7 | 3 |
| `SkeletalMeshTools` | 14 | 7 | 6 | 1 |
| `StaticMeshTools` | 11 | 3 | 6 | 2 |
| `StringTableTools` | 8 | 4 | 3 | 1 |
| `TextureTools` | 2 | 1 | 1 | 0 |
| `StateTreeTools` | 9 | 9 | 0 | 0 |

### 2.7 Consequences of the denials — what Stage 3 can no longer do

Three consequences are not obvious from the tool list and change the implementation approach.

| # | Consequence | Workaround |
| --- | --- | --- |
| `L-1` | **`write_graph_dsl` is denied**, so Blueprint graphs cannot be authored by writing a DSL block. Graph authoring must be node-by-node: `create_node` → `add_node_pin` → `set_pin_value` → `connect_pins` → `arrange_nodes`, then `compile_blueprint`. | Slower, but every node is individually reviewable and reversible. If the DSL is wanted, it needs an explicit owner exception, because it replaces a graph wholesale. |
| `L-2` | **There is no tool that adds a component to a Blueprint class.** `ActorTools.add_component` takes an actor owner; Simple Construction Script editing is not exposed. Confirmed absent by reading all 17 `ActorTools` tools and all 4 `PrimitiveTools`. | Design around it: `BP_MainCharacterBase` inherits `Character`, so the capsule, skeletal mesh and movement components already exist and nothing needs to be added (§4.5). |
| `L-3` | **No tool saves a level.** The catalogue has `AssetTools.save_assets`, `SceneTools.save_actor` and `ConfigSettingsToolset.SaveSection` — no `save_current_level`. Confirmed by searching all 836 tool names for `save`. | Prefer Sequencer **spawnables** (persisted with the sequence asset via `save_assets`) over level actors. If level actors are used, saving is a manual editor step (Ctrl+S) and must be stated as such. |

Two further gaps, already recorded in Stage 2, matter here: **no Blueprint interface tooling**
(`GAP-07`) and **no asset validation tooling** (`GAP-08`).

### 2.8 What the allow-list does not prove

The 95 permitted modifying tools have **never been executed**. Their schemas are known; their
behaviour is not. `GAP-12` from Stage 2 still stands: nothing in this list is a tested
procedure. Stage 3 must execute them one at a time, verify with a read-back
(`ObjectTools.get_properties`, `AssetTools.get_asset_class`, `LogsToolset.GetLogEntries`), and
stop on the first unexpected result.

---

## 3. Exact permitted tool signatures

222 tools, grouped by purpose. Every row carries its class, its exact signature, its purpose in
this project, and the argument restriction that applies to it. A permitted tool used outside
its restriction is a policy violation even though the tool is allow-listed.

#### Asset inspection — 50 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `AssetTools.read_file` | READ | `file_path:string*` | Read text assets/notes inside the project | paths must resolve under /Game/TheWhisperingWilds/{Characters,Data,Blueprints,Sequences,Placeholders,Tests} or Saved/ |
| `AssetTools.load_asset` | MODIFY | `asset_path:string*` | Load a DA/LS/BP before inspecting or editing it | paths must resolve under /Game/TheWhisperingWilds/; text assets only for read_file |
| `AssetTools.get_asset_class` | READ | `asset_path:string*` | Confirm an asset is the expected class before writing | paths must resolve under /Game/TheWhisperingWilds/ |
| `AssetTools.get_asset_tags` | READ | `asset_path:string*` | Read asset registry tags for the 7 DAs | paths must resolve under /Game/TheWhisperingWilds/ |
| `AssetTools.get_metadata_tags` | READ | `asset_path:string*` | Read provenance tags (WWMigration.*) | paths must resolve under /Game/TheWhisperingWilds/ |
| `AssetTools.get_dependencies` | READ | `asset_path:string*` | Confirm a DA has no unexpected dependencies | paths must resolve under /Game/TheWhisperingWilds/ |
| `AssetTools.get_referencers` | READ | `asset_path:string*` | Confirm nothing references a placeholder before swap | paths must resolve under /Game/TheWhisperingWilds/ |
| `AssetTools.find_assets` | READ | `folder_path:string*, name:string*, asset_type:object, recursive:boolean, tags:object` | Locate the registry, DAs, BPs and sequence | folder_path restricted to /Game/TheWhisperingWilds/ |
| `AssetTools.exists` | READ | `path:string*` | Pre-write existence check — never create over an existing asset | paths must resolve under /Game/TheWhisperingWilds/ |
| `AssetTools.list_folders` | READ | `root_path:string*, recursive:boolean` | Confirm folder layout | root_path restricted to /Game/TheWhisperingWilds/ |
| `AssetTools.is_dirty` | READ | `asset_path:string*` | Detect unsaved edits before saving or reverting | paths must resolve under /Game/TheWhisperingWilds/ |
| `AssetTools.is_checked_out` | READ | `asset_path:string*` | Source-control guard (no SCC configured — always false) | paths must resolve under /Game/TheWhisperingWilds/ |
| `AssetTools.can_edit_asset` | READ | `asset_path:string*` | Pre-write guard | paths must resolve under /Game/TheWhisperingWilds/ |
| `AssetTools.get_plugin_content_paths` | READ | `include_engine:boolean` | Discover engine/plugin content roots for placeholder lookup | include_engine may be true |
| `ObjectTools.get_properties` | READ | `instance:object*, properties:array*` | Read DA field values after writing — the verification step | instance must be under /Game/TheWhisperingWilds/ |
| `ObjectTools.list_properties` | READ | `instance:object*` | Discover available fields on BP_CharacterDefinition | instance must be under /Game/TheWhisperingWilds/ |
| `ObjectTools.get_class` | READ | `instance:object*` | Confirm the class of a loaded object | paths must resolve under /Game/TheWhisperingWilds/ |
| `ObjectTools.search_subclasses` | READ | `base_class:object*, class_name:string*` | Find valid parent classes (e.g. PrimaryDataAsset subclasses) | read-only |
| `EditorAppToolset.GetSelectedAssets` | READ | `—` | Context for the operator | read-only |
| `EditorAppToolset.GetOpenAssets` | READ | `—` | Confirm which asset editors are open | read-only |
| `EditorAppToolset.GetContentBrowserPath` | READ | `—` | Confirm browser location before creating assets | read-only |
| `EditorAppToolset.GetVisibleActors` | READ | `—` | Verify what is in the level | read-only |
| `EditorAppToolset.GetSelectedActors` | READ | `—` | Context for the operator | read-only |
| `EditorAppToolset.GetCameraTransform` | READ | `—` | Record viewport state for screenshots | read-only |
| `EditorAppToolset.IsPIERunning` | READ | `—` | Guard: never write while PIE is running | read-only |
| `LogsToolset.GetLogEntries` | READ | `category:string, pattern:string*, maxEntries:integer` | Read compile/import errors after every write | filter to last 2000 lines |
| `LogsToolset.GetLogCategories` | READ | `filter:string*` | Pick the right log category when diagnosing | read-only |
| `LogsToolset.GetVerbosity` | READ | `category:string` | Read current verbosity | read-only |
| `SkeletalMeshTools.get_bone_names` | READ | `mesh:object*` | Verify the placeholder has a skeleton | read-only |
| `SkeletalMeshTools.get_skeleton` | READ | `mesh:object*` | Confirm placeholder skeleton before assigning | read-only |
| `SkeletalMeshTools.get_bounds` | READ | `mesh:object*` | Confirm placeholder scale for framing | read-only |
| `SkeletalMeshTools.get_lod_count` | READ | `mesh:object*` | Record placeholder complexity in the report | read-only |
| `SkeletalMeshTools.get_material_slots` | READ | `mesh:object*` | Record placeholder materials | read-only |
| `SkeletalMeshTools.get_material` | READ | `mesh:object*, slot_name:string*` | Read a placeholder material slot | read-only |
| `SkeletalMeshTools.get_socket_names` | READ | `mesh:object*` | Check for attachment sockets before the MetaHuman swap | read-only |
| `SkeletalMeshTools.get_morph_target_names` | READ | `mesh:object*` | Record available morphs (expected none on placeholder) | read-only |
| `StaticMeshTools.get_bounds` | READ | `mesh:object*` | Framing reference if a static placeholder is used | read-only |
| `StaticMeshTools.get_material_slots` | READ | `mesh:object*` | Read static placeholder materials | read-only |
| `StaticMeshTools.get_material` | READ | `mesh:object*, slot_name:string*` | Read a static placeholder material slot | read-only |
| `StaticMeshTools.get_lod_count` | READ | `mesh:object*` | Record placeholder complexity | read-only |
| `StaticMeshTools.get_triangle_count` | READ | `mesh:object*, lod_index:integer` | Record placeholder complexity | read-only |
| `SceneTools.find_actors` | READ | `root:object, name:string*, actor_type:object, tag:string*, bounds:object, collision_channels:array*` | Locate spawned characters in the level | read-only |
| `SceneTools.get_folders` | READ | `—` | Confirm world outliner organisation | read-only |
| `SceneTools.get_actors_in_folder` | READ | `folder_path:string*, recursive:boolean` | Verify the 7 character actors are grouped | read-only |
| `SceneTools.get_current_level` | READ | `—` | Confirm which level is open before any scene write | read-only |
| `ActorTools.get_components` | READ | `actor:object*, component_type:object` | Confirm the inherited Character components on a spawned BP | read-only |
| `ActorTools.get_actor_transform` | READ | `actor:object*` | Verify placement of spawned characters | read-only |
| `ActorTools.get_label` | READ | `actor:object*` | Verify actor naming | read-only |
| `ActorTools.get_tags` | READ | `actor:object*` | Verify actor tags | read-only |
| `ActorTools.has_tag` | READ | `actor:object*, tag:string*` | Check for an approved tag | read-only |

#### Asset creation — 7 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `AssetTools.create_folder` | MODIFY | `path:string*` | Create the six approved content folders | path must be exactly one of the six approved roots; no nesting beyond one level |
| `AssetTools.save_assets` | MODIFY | `asset_paths:array*` | Persist created/edited assets to disk | asset_paths restricted to /Game/TheWhisperingWilds/; never called with an empty list (that saves every dirty asset in the project) |
| `AssetTools.update_metadata_tags` | MODIFY | `asset_path:string*, set_tags:object, remove_tags:array` | Tag assets with WWMigration.* provenance | tag names must start with WWMigration.; values plain text; no removal of non-WWMigration tags |
| `DataAssetTools.create` | MODIFY | `folder_path:string*, asset_name:string*, asset_type:object*` | Create DA_MainCharacterRegistry and the 7 character DAs | folder_path=/Game/TheWhisperingWilds/Data; asset_type must be BP_CharacterDefinition only |
| `ObjectTools.set_properties` | MODIFY | `instance:object*, values:string*` | Populate DA fields from the frozen baseline table | instance must be an approved DA; only the 19 schema fields; reveal times must equal the 7 frozen values; volumes must equal 0.38/0.40/0.36/0.30/0.28/0.30 |
| `EditorAppToolset.SetContentBrowserPath` | MODIFY | `path:string*` | Navigate the browser to an approved folder for verification | path restricted to the six approved roots |
| `EditorAppToolset.OpenEditorForAsset` | MODIFY | `assetPath:string*` | Open a DA/BP for operator visual verification | asset restricted to /Game/TheWhisperingWilds/ |

#### Blueprint — read — 22 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `BlueprintTools.read_graph_dsl` | READ | `graph:object*` | Read a graph in DSL form before editing | graph must belong to an approved BP |
| `BlueprintTools.get_graph_dsl_docs` | READ | `—` | Learn the DSL so read_graph_dsl output is interpretable | read-only |
| `BlueprintTools.list_variables` | READ | `blueprint:object*, graph:object` | Enumerate variables before adding one | approved BP only |
| `BlueprintTools.get_variable_category` | READ | `blueprint:object*, variable_name:string*` | Verify variable grouping | approved BP only |
| `BlueprintTools.get_variable_replication` | READ | `blueprint:object*, variable_name:string*` | Verify replication setting | approved BP only |
| `BlueprintTools.list_event_dispatchers` | READ | `blueprint:object*` | Enumerate dispatchers | approved BP only |
| `BlueprintTools.list_functions` | READ | `blueprint:object*` | Enumerate functions | approved BP only |
| `BlueprintTools.list_events` | READ | `blueprint:object*` | Enumerate events | approved BP only |
| `BlueprintTools.list_graphs` | READ | `blueprint:object*` | Enumerate graphs | approved BP only |
| `BlueprintTools.get_graph` | READ | `blueprint:object*, graph_name:string*` | Fetch a specific graph object | approved BP only |
| `BlueprintTools.get_parent` | READ | `blueprint:object*` | Confirm the parent class of each BP | approved BP only |
| `BlueprintTools.get_pin_value` | READ | `pin:object*` | Read a pin value before changing it | approved BP only |
| `BlueprintTools.find_node_categories` | READ | `graph:object*, category_filter:string*, context_pins:array*` | Discover node categories | approved BP only |
| `BlueprintTools.find_node_types` | READ | `graph:object*, type_id_filter:string*, context_pins:array*` | Discover exact node type ids (never guess a type_id) | approved BP only |
| `BlueprintTools.find_nodes` | READ | `graph:object*, title:string*, node_class:object, entry_points_only:boolean` | Locate an existing node | approved BP only |
| `BlueprintTools.get_node_type_pins` | READ | `graph:object*, type_id:string*` | Read a node type signature before creating it | approved BP only |
| `BlueprintTools.get_connected_subgraph` | READ | `node:object*` | Read wiring around a node | approved BP only |
| `BlueprintTools.get_node_infos` | READ | `nodes:array*` | Inspect created nodes | approved BP only |
| `BlueprintTools.list_compatible_event_functions` | READ | `node:object*` | Pick a valid event override | approved BP only |
| `BlueprintTools.list_component_events` | READ | `component:object*` | Pick a valid inherited-component event | approved BP only |
| `BlueprintTools.get_create_event_function` | READ | `node:object*` | Read the Construction Script function | approved BP only |
| `BlueprintTools.get_default_object` | READ | `blueprint:object*` | Obtain the CDO reference for property verification | approved BP only |

#### Blueprint — write — 24 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `BlueprintTools.create` | MODIFY | `folder_path:string*, asset_name:string*, asset_type:object*` | Create BP_MainCharacterBase, BP_MainCharacterManager, BP_IntroSequenceController, BP_CharacterDefinition | folder_path=/Game/TheWhisperingWilds/Blueprints (BP_CharacterDefinition in /Data); asset_type restricted to: PrimaryDataAsset, Character, Actor |
| `BlueprintTools.set_parent` | MODIFY | `blueprint:object*, parent_class:object*` | Set the BP parent class at creation time | parent_class restricted to PrimaryDataAsset, Character, Actor, or an approved project BP |
| `BlueprintTools.compile_blueprint` | MODIFY | `blueprint:object*, warnings_as_errors:boolean` | Compile after every graph batch | approved BP only; warnings_as_errors=false so warnings are surfaced not fatal |
| `BlueprintTools.add_variable` | MODIFY | `blueprint:object*, name:string*, type_name:string*, graph:object, container_type:string` | Add typed variables (float/int/bool/name/text) | approved BP only; names must match the approved schema list |
| `BlueprintTools.add_object_variable` | MODIFY | `blueprint:object*, name:string*, object_class:object*, graph:object, container_type:string` | Add object-reference variables (DA, BP class refs) | approved BP only; object_class restricted to BP_CharacterDefinition / approved BP classes |
| `BlueprintTools.add_struct_variable` | MODIFY | `blueprint:object*, name:string*, struct_type:object*, graph:object, container_type:string` | Add an array-of-object variable container | approved BP only; struct_type restricted to approved engine structs |
| `BlueprintTools.set_variable_category` | MODIFY | `blueprint:object*, variable_name:string*, category:string*` | Group variables for readability | approved BP only |
| `BlueprintTools.set_variable_replication` | MODIFY | `blueprint:object*, variable_name:string*, replication:string*` | Replication must stay None (single-player intro) | replication must be "None"; any other value is a stop condition |
| `BlueprintTools.set_variable_instance_editable` | MODIFY | `blueprint:object*, variable_name:string*, instance_editable:boolean*` | Expose DA fields as instance-editable | approved BP only |
| `BlueprintTools.add_function_graph` | MODIFY | `blueprint:object*, graph_name:string*` | Create the ApplyCharacterDefinition / RevealAt / GetCharacterById functions | approved BP only; names from the approved function list |
| `BlueprintTools.add_function_param` | MODIFY | `graph:object*, param_name:string*, param_type:string*, input_param:boolean*, container_type:string` | Add typed function parameters | approved BP only; names/types from the approved schema |
| `BlueprintTools.add_object_function_param` | MODIFY | `graph:object*, param_name:string*, object_class:object*, input_param:boolean*, container_type:string` | Add object parameters to functions | approved BP only; object_class from the approved list |
| `BlueprintTools.add_struct_function_param` | MODIFY | `graph:object*, param_name:string*, struct_type:object*, input_param:boolean*, container_type:string` | Add struct parameters | approved BP only; struct_type from the approved list |
| `BlueprintTools.add_event` | MODIFY | `blueprint:object*, event_name:string*, position:object` | Add custom events (OnRevealRequested, OnMetaHumanAssigned) | approved BP only; names from the approved event list |
| `BlueprintTools.add_event_dispatcher` | MODIFY | `blueprint:object*, name:string*` | Add dispatchers for sequence→manager notification | approved BP only; names from the approved list |
| `BlueprintTools.add_component_bound_event` | MODIFY | `component:object*, event_name:string*, graph:object*` | Bind to inherited component events (SkeletalMesh hit/begin overlap) | component must be an inherited component; no component may be added — see LIMIT-1 |
| `BlueprintTools.set_create_event_function` | MODIFY | `node:object*, function_name:string*` | Choose the Construction Script entry when required | approved BP only |
| `BlueprintTools.create_node` | MODIFY | `graph:object*, type_id:string*, pos:object*, declaring_class:object` | Create individual nodes (type_id must come from find_node_types) | approved BP only; type_id must have been returned by find_node_types in the same session |
| `BlueprintTools.add_node_pin` | MODIFY | `node:object*` | Add a pin when a node type requires one | approved BP only |
| `BlueprintTools.set_pin_value` | MODIFY | `pin:object*, value:string*` | Set literal pin values (times, ids, names) | approved BP only; values must match frozen baseline; no asset paths outside the approved roots |
| `BlueprintTools.connect_pins` | MODIFY | `output_pin:object*, input_pin:object*` | Wire nodes | approved BP only; pins must belong to the same graph |
| `BlueprintTools.set_node_position` | MODIFY | `node:object*, pos:object*` | Lay out nodes for readability | approved BP only |
| `BlueprintTools.arrange_nodes` | MODIFY | `nodes:array*` | Auto-layout a graph | approved BP only |
| `BlueprintTools.retarget_node_class` | MODIFY | `node:object*, old_class:object*, new_class:object*` | Correct a node class after a failed create | approved BP only; replacement class must come from find_node_types |

#### Sequencer — read — 47 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `SequencerTools.get_current_sequence` | READ | `—` | Confirm the focused sequence | read-only |
| `SequencerTools.get_focused_sequence` | READ | `—` | Confirm the focused sequence | read-only |
| `SequencerTools.get_playback_range` | READ | `sequence:object*` | Verify the intro window | read-only |
| `SequencerTools.get_work_range` | READ | `sequence:object*` | Verify the authored work window | read-only |
| `SequencerTools.get_view_range` | READ | `sequence:object*` | Verify the view window | read-only |
| `SequencerTools.get_display_rate` | READ | `sequence:object*` | Confirm sequence fps before converting the 7 reveal times | read-only |
| `SequencerTools.get_tick_resolution` | READ | `sequence:object*` | Confirm tick resolution | read-only |
| `SequencerTools.get_playhead_frame` | READ | `—` | Verify playhead during review | read-only |
| `SequencerTools.is_playing` | READ | `—` | Guard: never author while playing | read-only |
| `SequencerTools.get_playback_speed` | READ | `—` | Verify playback speed is 1.0 | read-only |
| `SequencerTools.get_loop_mode` | READ | `—` | Verify loop is disabled for a one-shot intro | read-only |
| `SequencerTools.get_marked_frames` | READ | `sequence:object*` | Read the 7 reveal markers | read-only |
| `SequencerTools.find_marked_frame_by_label` | READ | `sequence:object*, label:string*` | Locate a reveal marker by character id | read-only |
| `SequencerTools.is_sequence_locked` | READ | `—` | Check lock state before writing | read-only |
| `SequencerTools.is_playback_range_locked` | READ | `sequence:object*` | Check range lock | read-only |
| `SequencerTools.is_camera_cut_locked` | READ | `—` | Check camera-cut lock | read-only |
| `SequencerTools.get_bindings` | READ | `sequence:object*` | Enumerate character/camera bindings | read-only |
| `SequencerTools.find_binding_by_name` | READ | `sequence:object*, name:string*` | Resolve a binding by character id | read-only |
| `SequencerTools.get_binding_name` | READ | `binding:object*` | Read a binding name | read-only |
| `SequencerTools.get_bound_objects` | READ | `binding:object*` | Confirm which actor a binding points at | read-only |
| `SequencerTools.get_binding_id` | READ | `sequence:object*, binding:object*` | Resolve a binding id for camera-cut assignment | read-only |
| `SequencerTools.get_child_possessables` | READ | `binding:object*` | Inspect component bindings | read-only |
| `SequencerTools.get_binding_tags` | READ | `binding:object*` | Read binding tags | read-only |
| `SequencerTools.get_all_binding_tags` | READ | `sequence:object*` | Enumerate all binding tags | read-only |
| `SequencerTools.find_bindings_by_tag` | READ | `sequence:object*, tag_name:string*` | Select the 7 character bindings by tag | read-only |
| `SequencerTools.find_binding_by_tag` | READ | `sequence:object*, tag_name:string*` | Select one character binding by tag | read-only |
| `SequencerTools.get_root_folders` | READ | `sequence:object*` | Read folder structure | read-only |
| `SequencerTools.get_folder_contents` | READ | `folder:object*` | Read folder contents | read-only |
| `SequencerTools.get_tracks_on_sequence` | READ | `sequence:object*` | Enumerate tracks on the master sequence | read-only |
| `SequencerTools.get_tracks_on_binding` | READ | `binding:object*` | Enumerate tracks on a character binding | read-only |
| `SequencerTools.find_tracks_by_type` | READ | `binding:object*, track_type:object*` | Locate camera-cut / audio / event tracks | read-only |
| `SequencerTools.get_track_display_name` | READ | `track:object*` | Read a track name | read-only |
| `SequencerTools.get_sections` | READ | `track:object*` | Enumerate sections on a track | read-only |
| `SequencerTools.get_section_range` | READ | `section:object*` | Verify a section covers the intended reveal window | read-only |
| `SequencerTools.has_section_start_frame` | READ | `section:object*` | Verify bounded start | read-only |
| `SequencerTools.has_section_end_frame` | READ | `section:object*` | Verify bounded end | read-only |
| `SequencerTools.get_section_completion_mode` | READ | `section:object*` | Verify section completion mode | read-only |
| `SequencerTools.get_section_blend_type` | READ | `section:object*` | Verify blend type | read-only |
| `SequencerTools.get_section_ease_in` | READ | `section:object*` | Verify ease-in length | read-only |
| `SequencerTools.get_section_ease_out` | READ | `section:object*` | Verify ease-out length | read-only |
| `SequencerTools.get_section_pre_roll_frames` | READ | `section:object*` | Verify pre-roll | read-only |
| `SequencerTools.get_section_post_roll_frames` | READ | `section:object*` | Verify post-roll | read-only |
| `SequencerTools.get_section_properties` | READ | `section:object*` | Inspect section properties | read-only |
| `SequencerTools.get_section_to_key` | READ | `track:object*` | Identify keyable sections | read-only |
| `SequencerTools.get_selected_bindings` | READ | `—` | Read current selection | read-only |
| `SequencerTools.get_selected_tracks` | READ | `—` | Read current selection | read-only |
| `SequencerTools.get_selected_sections` | READ | `—` | Read current selection | read-only |

#### Sequencer — write — 48 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `SequencerTools.create_level_sequence` | MODIFY | `package_path:string*, asset_name:string*` | Create LS_IntroReveal | package_path=/Game/TheWhisperingWilds/Sequences; asset_name must be LS_IntroReveal |
| `SequencerTools.open_sequence` | MODIFY | `sequence:object*` | Open the sequence for editing | approved sequence only |
| `SequencerTools.close_sequence` | MODIFY | `—` | Close the sequence after a batch | approved sequence only |
| `SequencerTools.refresh_sequence` | MODIFY | `—` | Refresh the editor after programmatic edits | approved sequence only |
| `SequencerTools.set_display_rate` | MODIFY | `sequence:object*, numerator:integer*, denominator:integer` | Set the display rate before authoring any frame | numerator must be 20 or 30, denominator=1. 20 fps preferred: all seven reveal times land on exact integer frames (8/29/50/71/92/113/134); 30 fps forces rounding at 1.45/3.55/5.65 s |
| `SequencerTools.set_tick_resolution` | MODIFY | `sequence:object*, numerator:integer*, denominator:integer` | Match tick resolution to the display rate before keying | must be chosen so 0.01 s is a whole number of ticks (e.g. 2400/1 gives 24 ticks per 0.01 s and 120 per 20 fps frame) |
| `SequencerTools.set_playback_range` | MODIFY | `sequence:object*, start_frame:integer*, end_frame:integer*` | Set the intro playback window (0 to 140 frames at 20 fps) | start_frame must be 0; end_frame 140 at 20 fps or 210 at 30 fps (= 7.00 s = 6.70 s final reveal + 0.30 s tail) |
| `SequencerTools.set_playback_range_locked` | MODIFY | `sequence:object*, locked:boolean*` | Lock the intro window after authoring | must be set to true at the end of Stage 3c |
| `SequencerTools.set_work_range` | MODIFY | `sequence:object*, start_seconds:number*, end_seconds:number*` | Set the work window to the intro window | start_seconds must be 0.0; end_seconds must be 6.70 |
| `SequencerTools.set_view_range` | MODIFY | `sequence:object*, start_seconds:number*, end_seconds:number*` | Set the review view window | start_seconds must be 0.0; end_seconds must be <= 7.0 |
| `SequencerTools.set_playhead_frame` | MODIFY | `frame:integer*` | Move the playhead for review | frame must be within 0-140 at 20 fps (0-210 at 30 fps) |
| `SequencerTools.set_playback_speed` | MODIFY | `speed:number*` | Playback speed for review only | speed must be 1.0 |
| `SequencerTools.set_loop_mode` | MODIFY | `loop:boolean*` | Ensure the intro does not loop | loop must be false |
| `SequencerTools.play` | MODIFY | `—` | Review the sequence | approved sequence only; must not be running while authoring |
| `SequencerTools.pause` | MODIFY | `—` | Pause review | approved sequence only |
| `SequencerTools.play_to` | MODIFY | `frame:integer*` | Scrub to a reveal frame for verification | frame must equal one of the seven frozen reveal frames |
| `SequencerTools.force_evaluate` | MODIFY | `—` | Force evaluation so properties reflect authored state | approved sequence only |
| `SequencerTools.set_sequence_locked` | MODIFY | `lock:boolean*` | Lock the sequence once Stage 3c is verified | lock must be true; unlocking requires approval |
| `SequencerTools.add_marked_frame` | MODIFY | `sequence:object*, frame:integer*` | Mark the seven frozen reveal times | frame must be one of 8/29/50/71/92/113/134 at 20 fps, or 12/44/75/107/138/170/201 at 30 fps; one marker per character id |
| `SequencerTools.add_actors` | MODIFY | `actors:array*` | Bind the 7 spawned character actors | actors must be the 7 approved character actors only |
| `SequencerTools.add_actors_by_name` | MODIFY | `actor_names:array*` | Bind characters by approved actor name | names must match the 7 approved actor names |
| `SequencerTools.add_spawnable_from_class` | MODIFY | `sequence:object*, actor_class_path:string*` | Create the camera-cut spawnable | actor_class_path restricted to CameraActor / CineCameraActor |
| `SequencerTools.add_spawnable_from_instance` | MODIFY | `sequence:object*, obj:object*` | Create a spawnable from an approved instance | obj must be a camera or approved character actor |
| `SequencerTools.create_camera` | MODIFY | `spawnable:boolean` | Create the master camera binding | spawnable=true only |
| `SequencerTools.set_binding_name` | MODIFY | `binding:object*, name:string*` | Name bindings by character id | name must be a frozen character id or "CAM_Intro" |
| `SequencerTools.add_root_folder` | MODIFY | `sequence:object*, name:string*` | Create /Characters and /Cameras folders | name restricted to Characters or Cameras |
| `SequencerTools.add_binding_to_folder` | MODIFY | `folder:object*, binding:object*` | Group bindings | folder/binding must belong to LS_IntroReveal |
| `SequencerTools.add_track_to_folder` | MODIFY | `folder:object*, track:object*` | Group tracks | folder/track must belong to LS_IntroReveal |
| `SequencerTools.add_track_to_sequence` | MODIFY | `sequence:object*, track_type:object*` | Add camera-cut / event tracks to the master sequence | track_type must come from find_tracks_by_type |
| `SequencerTools.add_track_to_binding` | MODIFY | `binding:object*, track_type:object*` | Add transform/anim tracks to a character binding | track_type must come from find_tracks_by_type |
| `SequencerTools.set_track_display_name` | MODIFY | `track:object*, name:string*` | Name tracks by character id | approved sequence only |
| `SequencerTools.add_section` | MODIFY | `track:object*` | Add sections to tracks | approved sequence only; section range must derive from the frozen reveal times |
| `SequencerTools.set_section_range` | MODIFY | `section:object*, start_frame:integer*, end_frame:integer*` | Set a section to a character reveal window | start/end frames must derive from the frozen reveal times (8/29/50/71/92/113/134 at 20 fps) |
| `SequencerTools.set_section_start_bounded` | MODIFY | `section:object*, bounded:boolean*` | Bound section start | bounded must be true |
| `SequencerTools.set_section_end_bounded` | MODIFY | `section:object*, bounded:boolean*` | Bound section end | bounded must be true |
| `SequencerTools.set_section_completion_mode` | MODIFY | `section:object*, completion_mode:string*` | Choose KeepState for the final character | completion_mode restricted to KeepState or Reset |
| `SequencerTools.set_section_blend_type` | MODIFY | `section:object*, blend_type:string*` | Set blend type (no blending for hard cuts) | blend_type must not introduce cross-fades the design forbids |
| `SequencerTools.set_section_ease_in` | MODIFY | `section:object*, duration:integer*` | Ease in for a fade reveal | duration 0-15 display frames |
| `SequencerTools.set_section_ease_out` | MODIFY | `section:object*, duration:integer*` | Ease out for a fade reveal | duration 0-15 display frames |
| `SequencerTools.set_section_pre_roll_frames` | MODIFY | `section:object*, frames:integer*` | Pre-roll for cut accuracy | frames 0-30 |
| `SequencerTools.set_section_post_roll_frames` | MODIFY | `section:object*, frames:integer*` | Post-roll for cut accuracy | frames 0-30 |
| `SequencerTools.set_section_animation` | MODIFY | `section:object*, anim_sequence_path:string*` | Assign a placeholder animation to a character section | anim_sequence_path restricted to approved placeholder anims or empty |
| `SequencerTools.set_camera_cut_binding` | MODIFY | `section:object*, camera_binding_id:string*` | Bind a camera-cut section to the master camera | camera_binding_id must be the CAM_Intro binding only |
| `SequencerTools.set_camera_lock` | MODIFY | `lock:boolean*` | Lock camera cuts after authoring | lock must be true at the end of Stage 3c |
| `SequencerTools.set_byte_track_enum` | MODIFY | `track:object*, enum_class_path:string*` | Configure an enum byte track when required | approved sequence only |
| `SequencerTools.set_property_name_and_path` | MODIFY | `track:object*, display_name:string*, property_path:string*` | Configure a property track targeting a character property | property_path must target an approved BP_MainCharacterBase property |
| `SequencerTools.add_event_trigger_section` | MODIFY | `track:object*` | Add an event section to drive reveal callbacks | approved sequence only |
| `SequencerTools.add_event_repeater_section` | MODIFY | `track:object*` | Add a repeating event section | approved sequence only |

#### Sequencer — selection only — 3 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `SequencerTools.select_bindings` | MODIFY | `bindings:array*` | Target a binding for inspection before a write | approved sequence only |
| `SequencerTools.select_tracks` | MODIFY | `tracks:array*` | Target tracks for inspection | approved sequence only |
| `SequencerTools.select_sections` | MODIFY | `sections:array*` | Target sections for inspection | approved sequence only |

#### Scene assembly (approved) — 4 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `SceneTools.add_to_scene_from_class` | MODIFY | `actor_type:object*, name:string*, xform:object*, parent:object, snap_to_ground:boolean` | Place one character placeholder instance in the intro level | actor_type restricted to BP_MainCharacterBase subclasses or CineCameraActor; name must be CHAR_<character id> or CAM_Intro; xform must match the approved staging layout; snap_to_ground=false |
| `SceneTools.set_actor_folder` | MODIFY | `actor:object*, folder_path:string*` | Group the seven spawned actors in the World Outliner | folder_path restricted to /Game/TheWhisperingWilds/Intro/Characters or .../Intro/Cameras |
| `EditorAppToolset.CaptureViewport` | MODIFY | `captureTransform:object, annotations:object, bShowUI:boolean` | Capture evidence screenshots for the Stage 3 report | output restricted to Saved/Screenshots; bShowUI=false; called only after a verified state |
| `ActorTools.set_actor_transform` | MODIFY | `actor:object*, xform:object*, worldspace:boolean` | Align an already-placed character before Sequencer binding | actor must be one of the seven approved CHAR_ actors; worldspace must be true |

#### Keyframing — read — 5 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `SequencerKeyframingTools.get_channel_names` | READ | `section:object*` | Enumerate keyable channels on a section | read-only |
| `SequencerKeyframingTools.get_keys` | READ | `section:object*, channel_name:string*` | Read all keys on a channel | read-only |
| `SequencerKeyframingTools.get_keys_by_index` | READ | `section:object*, channel_name:string*, indices:array*` | Read specific keys | read-only |
| `SequencerKeyframingTools.get_default_value` | READ | `section:object*, channel_name:string*` | Read the channel default | read-only |
| `SequencerKeyframingTools.is_curve_editor_open` | READ | `—` | Confirm curve editor state | read-only |

#### Keyframing — write — 5 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `SequencerKeyframingTools.add_key_float` | MODIFY | `section:object*, channel_name:string*, frame:integer*, value:number*, interpolation:string*` | Key float channels (fades, opacity, transforms) | frame within 0-140 at 20 fps; interpolation restricted to Linear, Cubic or Constant |
| `SequencerKeyframingTools.add_key_integer` | MODIFY | `section:object*, channel_name:string*, frame:integer*, value:integer*` | Key integer channels | frame within 0-140 at 20 fps |
| `SequencerKeyframingTools.add_key_bool` | MODIFY | `section:object*, channel_name:string*, frame:integer*, value:boolean*` | Key boolean visibility channels | frame within 0-140 at 20 fps |
| `SequencerKeyframingTools.add_key_string` | MODIFY | `section:object*, channel_name:string*, frame:integer*, value:string*` | Key string channels | frame within 0-140 at 20 fps; value must not exceed 64 characters |
| `SequencerKeyframingTools.set_default_value` | MODIFY | `section:object*, channel_name:string*, value:number*` | Set a channel default | value within the property range |

#### Automation testing — 7 tools

| Tool | Class | Signature | Purpose | Argument restriction |
| --- | --- | --- | --- | --- |
| `AutomationTestToolset.DiscoverTests` | READ | `bForceRediscover:boolean` | Enumerate available automation tests | bForceRediscover=false unless the list is stale |
| `AutomationTestToolset.ListTests` | READ | `nameFilter:string*, tagFilter:string*, limit:integer` | Find tests by name/tag | limit ≤ 200 |
| `AutomationTestToolset.GetTestStatus` | READ | `—` | Poll run status | read-only |
| `AutomationTestToolset.GetTestResults` | READ | `—` | Collect pass/fail per test | read-only |
| `AutomationTestToolset.RunTests` | MODIFY | `testNames:array*` | Run the project verification tests | testNames must start with TheWhisperingWilds.; max 20 per run |
| `AutomationTestToolset.RunTestsByFilter` | MODIFY | `filterExpression:string*` | Run a filtered suite | filterExpression must resolve only to TheWhisperingWilds.* tests |
| `AutomationTestToolset.StopTests` | MODIFY | `—` | Abort a hung test run | only after GetTestStatus shows no progress for 5 min |

---

## 4. Seven-character foundation architecture

Nothing in this section exists. It is a specification to be built in Stage 3.

### 4.1 Asset manifest

`/Game/TheWhisperingWilds/` does not exist yet; `Content/` is empty. Six content roots are
approved:

`Characters` · `Data` · `Blueprints` · `Sequences` · `Placeholders` · `Tests`

| Asset | Kind | Parent / class | Path |
| --- | --- | --- | --- |
| `BP_CharacterDefinition` | Blueprint class | `PrimaryDataAsset` | `/Game/TheWhisperingWilds/Data` |
| `BP_CharacterRegistry` | Blueprint class | `PrimaryDataAsset` | `/Game/TheWhisperingWilds/Data` |
| `DA_Arun` | Data Asset | instance of `BP_CharacterDefinition` | `/Game/TheWhisperingWilds/Data` |
| `DA_Murugan` | Data Asset | instance of `BP_CharacterDefinition` | `/Game/TheWhisperingWilds/Data` |
| `DA_Velu` | Data Asset | instance of `BP_CharacterDefinition` | `/Game/TheWhisperingWilds/Data` |
| `DA_Selvam` | Data Asset | instance of `BP_CharacterDefinition` | `/Game/TheWhisperingWilds/Data` |
| `DA_Meenakshi` | Data Asset | instance of `BP_CharacterDefinition` | `/Game/TheWhisperingWilds/Data` |
| `DA_ForestGuide` | Data Asset | instance of `BP_CharacterDefinition` | `/Game/TheWhisperingWilds/Data` |
| `DA_Kannan` | Data Asset | instance of `BP_CharacterDefinition` | `/Game/TheWhisperingWilds/Data` |
| `DA_MainCharacterRegistry` | Data Asset | instance of `BP_CharacterRegistry` | `/Game/TheWhisperingWilds/Data` |
| `BP_MainCharacterBase` | Blueprint class | `Character` | `/Game/TheWhisperingWilds/Blueprints` |
| `BP_MainCharacterManager` | Blueprint class | `Actor` | `/Game/TheWhisperingWilds/Blueprints` |
| `BP_IntroSequenceController` | Blueprint class | `Actor` | `/Game/TheWhisperingWilds/Blueprints` |
| `LS_IntroReveal` | Level Sequence | — | `/Game/TheWhisperingWilds/Sequences` |

**Two Blueprint classes beyond the brief's list are required, not optional.** The engine
declares `UDataAsset` as `UCLASS(abstract, ...)` and `UPrimaryDataAsset` as
`UCLASS(abstract, Blueprintable)` (`Engine/Source/Runtime/Engine/Classes/Engine/DataAsset.h`).
A Data Asset instance must be an instance of *some* concrete class, and only
`UPrimaryDataAsset` is `Blueprintable` — so `BP_CharacterDefinition` and `BP_CharacterRegistry`
are the minimum viable classes for eight Data Asset instances. `BP_CharacterDefinition` is the
per-character schema; `BP_CharacterRegistry` exists only to hold the ordered array and
lookup-by-id.

Total: **5 Blueprint classes, 8 Data Assets, 1 Level Sequence.** No villagers, no additional
characters (`KI-12`, brief: "do not create additional generated villagers").

### 4.2 `BP_CharacterDefinition` — 19 fields

The field set is closed. `ObjectTools.set_properties` is restricted to exactly these 19.

| # | Field | Type | Purpose |
| --- | --- | --- | --- |
| 1 | `CharacterId` | `Name` | Frozen id — `arun`, `murugan`, `velu`, `selvam`, `meenakshi`, `forest-guide`, `kannan` |
| 2 | `DisplayNameEN` | `Text` | Frozen English name |
| 3 | `DisplayNameTA` | `Text` | Frozen Tamil name |
| 4 | `RevealTimeSeconds` | `float` | Frozen reveal time — one of 0.40/1.45/2.50/3.55/4.60/5.65/6.70 |
| 5 | `RevealFrame` | `int32` | Same value expressed in frames at the chosen display rate |
| 6 | `RevealOrder` | `int32` | 1-7, ascending with time |
| 7 | `AnimationId` | `Name` | Frozen animation name — `Emote_Wave`, `Talk`, `Fish`, `Farm`, `Walk` |
| 8 | `FallbackAnimationId` | `Name` | Frozen fallback — `Ground`, `Idle`, `Work` |
| 9 | `SoundId` | `Name` | Frozen sound id — `sfx_flower_gather`, `sfx_fishing_cast`, `sfx_farm_tool`, `stone_click`, `call_nilgiri_tahr`, or `None` |
| 10 | `SoundVolume` | `float` | Frozen volume — 0.38/0.40/0.36/0.30/0.28/0.30, or -1 for "none" |
| 11 | `SoundAsset` | `TSoftObjectPtr<USoundBase>` | Empty until the audio workflow in §6 is executed |
| 12 | `PlaceholderMesh` | `TSoftObjectPtr<USkeletalMesh>` | Placeholder visual, empty until §4.6 is resolved |
| 13 | `MetaHumanClass` | `TSoftClassPtr<AActor>` | Empty. The future replacement slot (§4.7) |
| 14 | `MeshComponentName` | `Name` | Which component on `BP_MainCharacterBase` carries the visual (`Mesh`) |
| 15 | `bIsPlayer` | `bool` | True for `arun` only |
| 16 | `RevealCameraOffset` | `Vector` | Per-character framing offset for the intro camera |
| 17 | `bHasFrozenBaseline` | `bool` | Provenance guard — true for all seven |
| 18 | `SourceReference` | `String` | Unity evidence path (prefab / registry id / script) |
| 19 | `bAudioPending` | `bool` | **True for all seven.** The data states that audio is not implemented rather than implying it is |

Field 19 is deliberate. A reader of the Data Asset should not be able to conclude that audio
was integrated.

### 4.3 Frozen baseline — verbatim

Copied from `METAHUMAN_CHARACTER_REGISTRY.md` §1. No value is altered, re-ordered or re-mapped.

| # | Name (EN) | Name (TA) | Id | Reveal (s) | Animation | Fallback | Sound | Volume |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Arun | அருண் | `arun` | **0.40** | `Emote_Wave` | `Ground` | — | — |
| 2 | Murugan | முருகன் | `murugan` | **1.45** | `Talk` | `Idle` | `sfx_flower_gather` | **0.38** |
| 3 | Velu | வேலு | `velu` | **2.50** | `Fish` | `Idle` | `sfx_fishing_cast` | **0.40** |
| 4 | Selvam | செல்வம் | `selvam` | **3.55** | `Farm` | `Work` | `sfx_farm_tool` | **0.36** |
| 5 | Meenakshi | மீனாட்சி | `meenakshi` | **4.60** | `Talk` | `Idle` | `stone_click` | **0.30** |
| 6 | Forest Guide | வன வழிகாட்டி | `forest-guide` | **5.65** | `Walk` | `Idle` | `call_nilgiri_tahr` | **0.28** |
| 7 | **Kannan** | கண்ணன் | `kannan` | **6.70** | `Talk` | `Idle` | `sfx_flower_gather` | **0.30** |

Kannan is the seventh main character at **6.70 s**, continuing the +1.05 s stride
(5.65 + 1.05 = 6.70). The sequence window is 0.40 s → 6.70 s.

### 4.4 Timing model — 20 fps gives exact frames, 30 fps does not

The seven reveal times are decimal seconds. Converting them to frames requires a display rate,
and the choice is not free:

| Reveal | ×20 fps | ×30 fps | 30 fps error |
| --- | --- | --- | --- |
| 0.40 s | **8** | 12.0 → 12 | 0 |
| 1.45 s | **29** | 43.5 → 44 | +0.017 s |
| 2.50 s | **50** | 75.0 → 75 | 0 |
| 3.55 s | **71** | 106.5 → 107 | +0.017 s |
| 4.60 s | **92** | 138.0 → 138 | 0 |
| 5.65 s | **113** | 169.5 → 170 | +0.017 s |
| 6.70 s | **134** | 201.0 → 201 | 0 |

At 20 fps every frozen value is an **exact integer frame** and the 1.05 s stride is exactly 21
frames. At 30 fps three of the seven values must be rounded, which either moves a character by
a frame or forces a non-integer tick key.

**Proposal (needs approval, nothing changed):** display rate `20/1`, tick resolution `2400/1`
(120 ticks per frame, 24 ticks per 0.01 s), playback range `0 → 140` frames (7.00 s = 6.70 s
final reveal + 0.30 s tail). This preserves the frozen values exactly instead of approximating
them. If 30 fps is preferred for other reasons, the rounded frames above are the recorded
fallback and the three 0.017 s deviations must be accepted in writing.

### 4.5 Class responsibilities

| Class | Parent | Responsibility | Notes |
| --- | --- | --- | --- |
| `BP_CharacterDefinition` | `PrimaryDataAsset` | Holds the 19 fields of §4.2 | Instanced 7 times. Never spawned. |
| `BP_CharacterRegistry` | `PrimaryDataAsset` | Ordered array of `BP_CharacterDefinition` + `GetById(Name)` | Instanced once as `DA_MainCharacterRegistry`. Order = reveal order. |
| `BP_MainCharacterBase` | `Character` | One character in the sequence. Applies its Data Asset, exposes `GetCharacterId`, `ApplyDefinition`, `SetVisual` | **Inherits `Character` so no component has to be added** — see `L-2`. Contains no character-specific logic; all differences come from the Data Asset. |
| `BP_MainCharacterManager` | `Actor` | Reads the registry, owns the seven base instances, routes `RevealCharacter(id)` | The single place that knows about all seven. |
| `BP_IntroSequenceController` | `Actor` | Drives `LS_IntroReveal`: play, pause, and fire reveal callbacks at the seven times | Owns the timing contract; must not contain per-character special cases. |

### 4.6 Placeholder skeletal mesh integration

**What is actually reachable matters here.** The project's `Content/` is empty and there is no
humanoid skeletal mesh in the engine's mounted content:

| Candidate | State | Assessment |
| --- | --- | --- |
| `/Engine/BasicShapes/Cube`, `/Engine/EngineMeshes/SkeletalCube` | Present in the engine install | Reachable. `SkeletalCube` is a skeletal mesh with a skeleton — usable as a *visual* placeholder, but non-humanoid, so none of the frozen animation names can play on it. |
| `/Engine/Content/Characters/Mannequins/...` | **Does not exist** — `Engine/Content/Characters` is absent in this install | The Manny/Quinn mannequin ships in **template** content, not engine content. |
| `Templates/TemplateResources/High/Characters/…` | Present as template source (`SKM_Manny`, `SK_Mannequin`, anims) | **Not a mounted content root.** Not addressable at runtime. Copying the `.uasset` files onto disk is a project modification outside MCP and would drag in cross-references (skeleton, physics asset, materials). |
| `AnimToTexture` / `MoverExamples` plugin content | Contains `SKM_Mannequin`, `SKM_Manny_Simple` | Both plugins are **Experimental and not mounted** (log-verified). Enabling a plugin is denied (`PluginToolset`), so this path is closed under the current policy. |

**Recommended placeholder (two tiers):**

1. **Primary — `SkeletalCube`** assigned through the Data Asset (`PlaceholderMesh`) and applied
   by `BP_MainCharacterBase`. Proves the skeletal pipeline end to end: a real
   `USkeletalMeshComponent`, real asset references, real Sequencer bindings. The animation
   *names* are carried as data but cannot play; that is stated, not hidden.
2. **Fallback — a level `StaticMeshActor` per character** (`/Engine/BasicShapes/Cube`) bound in
   Sequencer, with the actor label carrying the character name. Used only if tier 1 fails,
   because it bypasses the skeletal pipeline and therefore proves less.

**Unproven, and must be verified in Stage 3 before anything is built on it:** no allowed tool
sets a skeletal mesh on an existing component. The intended route is a Construction Script or
an `ApplyDefinition` function that assigns `Mesh → SetSkeletalMeshAsset(PlaceholderMesh)`,
authored node-by-node (`L-1`). If that cannot be built, tier 2 applies.

**Animation mapping is deliberately not attempted.** `Emote_Wave`, `Talk`, `Fish`, `Farm` and
`Walk` have no Unreal assets, and two of the fallbacks (`Ground`, `Work`) have no Unity source
asset either (`KI-06`). They remain strings in the Data Asset until a mesh exists that can play
them.

### 4.7 MetaHuman replacement contract

The brief asks for a "future MetaHuman replacement interface". Two facts shape it:

- **There is no Blueprint interface tooling** (`GAP-07`) — no tool adds or implements a
  `UInterface`. A real `BPI_` interface would be a manual editor step.
- **There is no MetaHuman tooling at all** (`KI-16`) — nothing in Stage 3 can create one.

So the contract is defined so that the swap is a **data change, not a code change**:

| Element | Definition |
| --- | --- |
| Slot | `MetaHumanClass` (`TSoftClassPtr<AActor>`) on each `BP_CharacterDefinition`, default empty |
| Resolution | `BP_MainCharacterManager` checks `MetaHumanClass` per character. Non-null → spawn that class; null → keep the placeholder. No branch anywhere else in the project. |
| Stability | Sequencer bindings must resolve **by binding tag** (`char.<id>` via `tag_binding` / `find_binding_by_tag`, both permitted), never by a hard actor pointer. A binding keyed by tag survives a class swap; a binding keyed by object does not. |
| Verification | After a swap, `AssetTools.get_referencers` on the placeholder must list **only** the Data Asset. Any other referencer is a hard pointer that will block removal of the placeholder. |
| Optional upgrade | A `BPI_CharacterVisual` interface (`GetCharacterId`, `SetVisual`) can be added later by hand, once MetaHuman authoring is possible. It is an improvement, not a prerequisite. |

### 4.8 Naming reconciliation — `DA_MainCharacterRegistry` vs `DA_MainCharacterRoster`

`METAHUMAN_CHARACTER_REGISTRY.md` §1 calls the shared registry **`DA_MainCharacterRoster`**;
this stage's brief calls it **`DA_MainCharacterRegistry`**.

**Decision: the brief's name wins** — `DA_MainCharacterRegistry` — because it is the later,
explicit instruction and the only name referenced by this stage's authorisation.
`METAHUMAN_CHARACTER_REGISTRY.md` is not edited in this preflight stage; the one-line rename is
to be applied in Stage 3 so that exactly one name exists before the asset is created. Creating
an asset under one name and documenting the other would guarantee a broken reference.

---

## 5. Hardware limitation

Measured on this workstation, with the editor running:

| Component | Value | Requirement for MetaHuman authoring |
| --- | --- | --- |
| CPU | **Intel Core i3-N305**, 8 cores / 8 threads, 1.8 GHz base | Epic recommends a 6-core ≥3.4 GHz class CPU |
| RAM | **7.7 GB total**, 0.8 GB free with the editor open | Epic recommends **32 GB**; 16 GB is the practical floor |
| GPU | **Intel(R) UHD Graphics** (integrated, UMA) | Discrete GPU |
| Dedicated VRAM | **128 MB** (engine log) · 3965 MB shared · WMI reports 2 GB (a known capped value) | ≥ 8 GB VRAM |
| Driver | 32.0.101.7088 (2026-06-17) | — |
| Display | 1366 × 768 | — |
| Engine log | `Adapter only supports up to Feature Level 'SM5', requested Feature Level was 'SM6'` and `LogMetaHumanCore: Warning: Unsupported RHI. Set RHI to DirectX 12` | — |

**Conclusion: full MetaHuman assembly on this workstation is not viable.** With 8 GB of RAM
the MetaHuman Character editor's viewport and strand-groom evaluation have no working set to
run in, before VRAM is even considered. The engine's own warning fires at module load, before
any MetaHuman asset is opened.

**Honest limit:** the exact check that `LogMetaHumanCore` fails is *inferred*, not measured. It
fires while RHI is already D3D12, which points at an adapter-capability test rather than a
configuration error. Confirming it requires opening the MetaHuman editor, which this stage does
not do.

**What this workstation can still do:** Blueprint class creation, graph authoring node-by-node,
Data Asset creation, Sequencer authoring, automation tests. All of it text and small binary
assets, all of it slow on an i3-N305 with 8 GB of RAM, none of it blocked.

**Not changed, by instruction:** the project RHI (`DefaultGraphicsRHI_DX12`,
`+D3D12TargetedShaderFormats=PCD3D_SM6`) and every rendering setting. No attempt was made to
force `PCD3D_SM5`, disable MetaHuman features, or alter `DefaultEngine.ini`. Any such change is
a proposal, not an action.

**Minimum realistic configuration for the MetaHuman stage:** discrete GPU with ≥ 8 GB VRAM,
32 GB RAM, internal NVMe with ≥ 80 GB free. That is the same machine that would also resolve
§1.4.

---

## 6. Audio limitation

**Zero audio tools exist.** None of the 836 tools can import a sound, create a `USoundCue` or
`UMetaSoundSource`, set attenuation, or assign a sound to a component. The single "audio" hit
in the whole catalogue is `SequencerTools.set_clock_source`, which picks an audio time source
for playback.

**The source files do exist in Unity and are importable by hand.** Measured:

| Frozen sound id | Source file | Size | Notes |
| --- | --- | --- | --- |
| `sfx_flower_gather` | `Resources/Audio/SFX/Occupations/sfx_flower_gather.wav` | 30.2 KB | Murugan, Kannan |
| `sfx_fishing_cast` | `Resources/Audio/SFX/Occupations/sfx_fishing_cast.wav` | 47.4 KB | Velu |
| `sfx_farm_tool` | `Resources/Audio/SFX/Occupations/sfx_farm_tool.wav` | 32.8 KB | Selvam |
| `stone_click` | `Resources/Audio/Interactions/stone_click.wav` | 19.0 KB | Meenakshi |
| `call_nilgiri_tahr` | `Resources/Audio/Wildlife/call_nilgiri_tahr.wav` | 129.2 KB | Forest Guide |
| — | `Resources/Audio/Music/bgm_intro_cinematic.wav` | 6.2 MB | Intro bed. **Not in the frozen baseline and has no assigned volume** — recorded as an available, unassigned source |

These are **synthetic placeholder sound design, not field recordings.** The Unity project says
so itself in `Assets/_Project/Audio/Wildlife/README.md`: the wildlife calls are "synthetically
modeled procedural sound-design cues … **NOT** authentic wild bioacoustic field recordings",
and `GenerateAudioAssets.cs` synthesises `stone_click.wav` at build time. Migrating them means
migrating placeholders, and that should be stated wherever they are listed.

**What Stage 3 will do about audio: nothing, deliberately.**

- The five sound ids and six volume values are stored **as data** (fields 9 and 10 of §4.2).
  They are preserved, not implemented.
- `SoundAsset` (field 11) stays **empty**.
- `bAudioPending` (field 19) is **true** for all seven characters.
- The intro sequence will contain **no audio track**. No silent placeholder track either, since
  a track that exists but is muted is more misleading than an absent one.

**Pending audio workflow** (manual, after Stage 3), recorded here so it is not rediscovered:

1. Import the six `.wav` files through the editor Content Browser (drag-and-drop). No MCP tool
   imports audio; `SkeletalMeshTools.import_file` is mesh-only and `AssetTools` has no generic
   import.
2. Create sound cues / MetaSounds per id in the editor (no tool).
3. Assign `SoundAsset` per Data Asset (by hand, or via the permitted
   `ObjectTools.set_properties` on a soft object path once the assets exist).
4. Add an audio track to `LS_IntroReveal` and place the six cues at their reveal frames
   (8/29/50/71/92/113/134 at 20 fps). `SequencerTools` can add the track and sections, but
   **cannot create the cue** — so this step is blocked until step 2 is done by hand.
5. Only then set `bAudioPending = false`.

Arun has no sound and no volume in the baseline. That is preserved as `SoundId = None` and
`SoundVolume = -1`, not as a default of 0.0 — the two mean different things.

---

## 7. Remaining risks

| ID | Risk | Severity | Mitigation in this plan |
| --- | --- | --- | --- |
| `R-01` | **Project sits on exFAT removable media** — no journaling, drive can be unplugged mid-write (`KI-15`) | HIGH | Commit after every logical unit; relocate before MetaHuman (§1.5) |
| `R-02` | **No usable NTFS destination with sufficient space** (§1.4) | HIGH | Proceed on `D:` for Stage 3a-3c only; gate MetaHuman on storage |
| `R-03` | **MetaHuman has zero MCP tools** (`KI-16`) — placeholder-first is the only route that proceeds today | HIGH | §4.6/§4.7 keep the swap a data change |
| `R-04` | **Hardware cannot run the MetaHuman editor** (`KI-17`) | HIGH | Do not attempt; §5 |
| `R-05` | **95 modifying tools have never been executed** (`GAP-12`) — the allow-list is policy, not procedure | HIGH | Execute one tool at a time, read back, stop on first surprise (§2.8) |
| `R-06` | **No tool saves a level** (`L-3`) — level assembly may not persist | MEDIUM | Prefer Sequencer spawnables; treat Ctrl+S as a manual step if actors are used |
| `R-07` | **No component-add to Blueprints** (`L-2`) — visual assignment path is unproven | MEDIUM | Inherit `Character`; two-tier placeholder plan (§4.6) |
| `R-08` | **No Blueprint interfaces** (`GAP-07`) — a real `BPI_` needs a manual step | LOW | Data-driven swap contract (§4.7) |
| `R-09` | **Audio cannot be authored** (`KI-18`) — frozen values become inert data | MEDIUM | `bAudioPending` flag; §6 workflow documented, nothing faked |
| `R-10` | **20 fps vs 30 fps is undecided** — 30 fps forces three 0.017 s deviations | MEDIUM | §4.4; needs approval before the sequence is created |
| `R-11` | **Naming collision** `DA_MainCharacterRegistry` / `DA_MainCharacterRoster` (§4.8) | LOW | Brief's name adopted; registry doc reconciled in Stage 3 |
| `R-12` | **State validation is weak** — no asset validation tool (`GAP-08`); correctness rests on read-back and automation tests | MEDIUM | Read-back after every write; `RunTests` at the end of each Stage 3 sub-stage |
| `R-13` | **Agent transport is intermittent** — `KI-01` closed, but the MCP client connected late in Stage 2 | LOW | Verify the connection before each batch; a direct loopback client remains available |
| `R-14` | **No authentication on the MCP endpoint** (`KI-21`) | LOW *while loopback-only* | Never forward or proxy port 8000; re-verify LAN refusal when config changes |
| `R-15` | **Placeholder likeness** — no sculpted source faces exist; no MetaHuman can be an accurate likeness (`KI-09`) | HIGH (product, not engineering) | Recorded; placeholder-first makes it explicit rather than late |

---

## 8. Stage 3 implementation checklist

Not started. Each step lists its tools (all permitted), its verification, and its stop
condition. **No step may begin until the §9 authorisation is given.**

### 8.0 Pre-flight, every session

| # | Step | Verify |
| --- | --- | --- |
| 0.1 | Confirm MCP connected: `list_toolsets` returns 53 | 53 toolsets |
| 0.2 | `AutomationTestToolset.GetTestStatus` — no stale run | idle |
| 0.3 | `EditorAppToolset.IsPIERunning` | false |
| 0.4 | `git status` in `D:\TheWhisperingWilds` | clean |
| 0.5 | Record the allow-list hash so the running policy is provable | hash of `STAGE3_ALLOWLIST.csv` |

### 8.1 Data layer — no MetaHuman required

| # | Step | Tools | Verify | Stop if |
| --- | --- | --- | --- | --- |
| 1.1 | Create the six content folders | `AssetTools.create_folder` ×6 | `AssetTools.list_folders` | any folder appears outside the six roots |
| 1.2 | Create `BP_CharacterDefinition` (`PrimaryDataAsset`) | `BlueprintTools.create`, `compile_blueprint` | `AssetTools.get_asset_class`, `GetLogEntries` | compile error, or parent != `PrimaryDataAsset` |
| 1.3 | Add the 19 fields of §4.2 | `add_variable`, `add_object_variable`, `add_struct_variable`, `set_variable_category`, `set_variable_instance_editable` | `list_variables` returns exactly 19 | any extra field, or a type mismatch |
| 1.4 | Create `BP_CharacterRegistry` + its array and `GetById` | same, plus `add_function_graph`, `add_function_param`, `create_node`, `connect_pins` | `list_functions`, `compile_blueprint` | compile error |
| 1.5 | Create 8 Data Assets | `DataAssetTools.create` ×8 | `AssetTools.exists`, `get_asset_class` | any asset created without the pre-write `exists` check |
| 1.6 | Populate the 7 character DAs from §4.3 | `ObjectTools.set_properties` | `get_properties` returns every frozen value **exactly** | any reveal time, volume or id differs by one character |
| 1.7 | Populate `DA_MainCharacterRegistry` in reveal order | `set_properties` | `get_properties` — order 1-7 ascending | order != 1..7 |
| 1.8 | Tag provenance | `AssetTools.update_metadata_tags` | `get_metadata_tags` | a tag without the `WWMigration.` prefix |
| 1.9 | Save and commit | `AssetTools.save_assets`, `git commit` | `is_dirty` false, repo clean | any dirty asset |

### 8.2 Blueprints

| # | Step | Tools | Verify | Stop if |
| --- | --- | --- | --- | --- |
| 2.1 | Create `BP_MainCharacterBase` (`Character`) | `BlueprintTools.create`, `set_parent` | `get_parent` == `Character` | parent is `Actor` (breaks `L-2`) |
| 2.2 | Add `ApplyDefinition`, `GetCharacterId`, `SetVisual` | `add_function_graph`, `add_function_param`, `create_node`, `connect_pins`, `set_pin_value` | `list_functions`, `compile_blueprint` | compile error |
| 2.3 | Create `BP_MainCharacterManager` and `BP_IntroSequenceController` | `create`, `set_parent`, `add_event`, `add_event_dispatcher` | `list_events`, `compile_blueprint` | compile error |
| 2.4 | Compile and log-check after **every** graph unit | `compile_blueprint`, `LogsToolset.GetLogEntries` | zero errors, warnings recorded | any error |
| 2.5 | Commit per blueprint | `save_assets`, `git commit` | clean tree | — |

### 8.3 Sequencer

| # | Step | Tools | Verify | Stop if |
| --- | --- | --- | --- | --- |
| 3.1 | Create `LS_IntroReveal` | `SequencerTools.create_level_sequence` | `get_current_sequence` | wrong asset |
| 3.2 | Set display rate **20/1**, tick **2400/1**, range **0→140** | `set_display_rate`, `set_tick_resolution`, `set_playback_range` | `get_display_rate`, `get_playback_range` | rate ≠ 20/1 (unless 30 fps is approved in writing) |
| 3.3 | Add the 7 character bindings and tag them `char.<id>` | `add_spawnable_from_class`, `set_binding_name`, `tag_binding` | `find_binding_by_tag` returns exactly 7 | a binding without a tag |
| 3.4 | Add the camera binding `CAM_Intro` | `create_camera`, `set_binding_name` | `get_bound_objects` | — |
| 3.5 | Mark the 7 reveal frames 8/29/50/71/92/113/134 | `add_marked_frame` | `get_marked_frames` returns 7, ascending | any frame off by one |
| 3.6 | Build camera-cut sections | `add_track_to_sequence`, `add_section`, `set_section_range`, `set_camera_cut_binding` | `get_sections`, `get_section_range` | a cut not aligned to a marked frame |
| 3.7 | Key the fades | `add_key_float` (Linear/Cubic/Constant only) | `get_keys` | a key outside 0-140 |
| 3.8 | Lock the cut, range and sequence | `set_playback_range_locked`, `set_camera_lock`, `set_sequence_locked` | the three read-backs are `true` | — |
| 3.9 | Commit | `save_assets`, `git commit` | clean tree | — |

### 8.4 Verification and exit criteria

| # | Step | Tools | Exit criterion |
| --- | --- | --- | --- |
| 4.1 | Read back all 7 DAs | `ObjectTools.get_properties` | every frozen value matches §4.3 exactly, character for character |
| 4.2 | Read back the sequence | `get_marked_frames`, `get_display_rate`, `get_playback_range`, `get_bindings` | 7 markers at the exact frames; 20/1; 0→140; 7 bindings tagged |
| 4.3 | Confirm no audio was faked | `get_properties` on `bAudioPending` / `SoundAsset` | all 7 `bAudioPending = true`, all 7 `SoundAsset` empty |
| 4.4 | Confirm no extra characters | `AssetTools.find_assets` in `Data` | exactly 8 Data Assets, exactly 7 character definitions |
| 4.5 | Confirm no MetaHuman asset exists | `find_assets` for `MHC_*` | zero results |
| 4.6 | Run the automation suite | `RunTestsByFilter`, `GetTestResults` | recorded pass/fail; failures reported, not hidden |
| 4.7 | Capture evidence | `EditorAppToolset.CaptureViewport` | screenshots under `Saved/Screenshots` |
| 4.8 | Commit the verified state | `save_assets`, `git commit` | clean tree, commit hash recorded |

Stage 3 is complete when 4.1-4.8 pass. **It is not complete if any step is skipped** — a
partially verified stage is reported as partial, not as done.

---

## 9. What this stage did not do

- Created no Blueprint, no Data Asset, no level, no sequence, no folder in `Content/`.
- Created no placeholder mesh and no MetaHuman.
- Called **no** MCP tool of any class.
- Modified no Unreal configuration, no `.uproject`, no plugin state, no RHI setting.
- Did not format, partition, mount, move, copy or delete any file or volume.
- Did not touch the Unity project — it was read only, and reads do not change mtimes.
- Did not add a Git remote, commit, or push. `D:\TheWhisperingWilds` remains clean at
  `44d7e76` with `Content/` empty.

Files produced by this stage:

| File | Content |
| --- | --- |
| `STAGE3A_PREFLIGHT_REPORT.md` | this document |
| `STAGE3_ALLOWLIST.csv` | 222 permitted tools with class, signature, purpose, restriction |

---

## 10. Authorization boundary

This stage was **preflight only** and has stopped.

Implementation requires explicit authorisation, and three items require a decision before that
authorisation is useful:

| # | Decision needed | Why it blocks |
| --- | --- | --- |
| 1 | **Storage**: accept `D:` (exFAT, removable) for Stage 3a-3c with relocation gated on MetaHuman, or free `C:`, or add a disk | §1.4 is a standing blocker for the MetaHuman half of the project |
| 2 | **Display rate**: 20 fps (exact) or 30 fps (three 0.017 s deviations, recorded) | §4.4 — the sequence cannot be created without it |
| 3 | **Allow-list**: confirm 222 permitted / 614 denied, and in particular confirm that `write_graph_dsl` stays denied (§2.7 `L-1`) | Graph authoring is node-by-node under this policy; approving the DSL changes the work substantially |

**Awaiting explicit Stage 3 implementation authorization.**
