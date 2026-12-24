# STAGE 2 — MCP TOOL SCHEMA APPENDIX

Companion to `STAGE2_MCP_DISCOVERY_REPORT.md`. Generated from live `describe_toolset` responses
against `http://127.0.0.1:8000/mcp` on 2026-12-10. Engine 5.8.4.

**836 tools across 53 resolvable toolsets.** Argument names are exactly as
reported by the server. `*` marks a required argument.

Classes: **READ** = query only · **MODIFY** = creates or changes state · **DESTRUCTIVE** = deletes,
overwrites, replaces, resets, or executes arbitrary code.

Machine-readable version with full descriptions: `STAGE2_TOOL_INVENTORY.csv`.

---

## Index

| Toolset | Tools | R | M | D |
| --- | --- | --- | --- | --- |
| `ToolsetRegistry.AgentSkillToolset` | 4 | 2 | 2 | 0 |
| `FabToolset.FabToolset` | 6 | 4 | 1 | 1 |
| `AutomationTestToolset.AutomationTestToolset` | 7 | 4 | 3 | 0 |
| `ConfigSettingsToolset.ConfigSettingsToolset` | 8 | 5 | 2 | 1 |
| `EditorToolset.EditorAppToolset` | 21 | 10 | 11 | 0 |
| `EditorToolset.LogsToolset` | 4 | 3 | 1 | 0 |
| `DataflowAgent.DataflowAgentToolset` | 22 | 7 | 11 | 4 |
| `DataRegistryToolset.DataRegistryTools` | 7 | 7 | 0 | 0 |
| `GameplayTagsToolset.GameplayTagsToolset` | 6 | 3 | 2 | 1 |
| `GASToolsets.GameplayCueToolset` | 8 | 4 | 3 | 1 |
| `GASToolsets.AttributeSetToolset` | 2 | 2 | 0 | 0 |
| `GASToolsets.AbilitySystemInspectorToolset` | 4 | 4 | 0 | 0 |
| `NiagaraToolsets.NiagaraToolset_Info` | 1 | 1 | 0 | 0 |
| `NiagaraToolsets.NiagaraToolset_Component` | 4 | 2 | 2 | 0 |
| `NiagaraToolsets.NiagaraToolset_Blueprint` | 2 | 0 | 2 | 0 |
| `NiagaraToolsets.NiagaraToolset_System` | 46 | 28 | 13 | 5 |
| `NiagaraToolsets.NiagaraToolset_Assets` | 3 | 3 | 0 | 0 |
| `SemanticSearchToolset.SemanticSearchToolset` | 2 | 2 | 0 | 0 |
| `PCGToolset.PCGToolset` | 30 | 10 | 15 | 5 |
| `PCGToolset.PCGSpatialToolset` | 1 | 0 | 1 | 0 |
| `PluginToolset.PluginToolset` | 17 | 12 | 4 | 1 |
| `PhysicsToolsets.PhysicsAssetToolset` | 17 | 5 | 9 | 3 |
| `SlateInspectorToolset.SlateInspectorToolset` | 14 | 2 | 6 | 6 |
| `WorldConditionsToolset.WorldConditionTools` | 2 | 2 | 0 | 0 |
| `GameFeaturesToolset.GameFeaturesToolset` | 7 | 5 | 2 | 0 |
| `UMGToolSet.UMGToolSet` | 23 | 7 | 11 | 5 |
| `state_tree_toolset.toolsets.state_tree.StateTreeTools` | 9 | 9 | 0 | 0 |
| `editor_toolset.toolsets.actor.ActorTools` | 17 | 9 | 6 | 2 |
| `editor_toolset.toolsets.asset.AssetTools` | 21 | 13 | 6 | 2 |
| `editor_toolset.toolsets.blueprint.BlueprintTools` | 53 | 22 | 24 | 7 |
| `editor_toolset.toolsets.curve_table.CurveTableTools` | 9 | 2 | 6 | 1 |
| `editor_toolset.toolsets.data_asset.DataAssetTools` | 1 | 0 | 1 | 0 |
| `editor_toolset.toolsets.data_table.DataTableTools` | 10 | 4 | 5 | 1 |
| `editor_toolset.toolsets.material.MaterialTools` | 22 | 8 | 9 | 5 |
| `editor_toolset.toolsets.material_instance.MaterialInstanceTools` | 13 | 5 | 7 | 1 |
| `editor_toolset.toolsets.object.ObjectTools` | 6 | 4 | 1 | 1 |
| `editor_toolset.toolsets.primitive.PrimitiveTools` | 4 | 0 | 4 | 0 |
| `editor_toolset.toolsets.scene.SceneTools` | 20 | 8 | 9 | 3 |
| `editor_toolset.toolsets.skeletal_mesh.SkeletalMeshTools` | 22 | 15 | 6 | 1 |
| `editor_toolset.toolsets.static_mesh.StaticMeshTools` | 16 | 8 | 6 | 2 |
| `editor_toolset.toolsets.string_table.StringTableTools` | 8 | 4 | 3 | 1 |
| `editor_toolset.toolsets.programmatic.ProgrammaticToolset` | 2 | 1 | 0 | 1 |
| `editor_toolset.toolsets.texture.TextureTools` | 2 | 1 | 1 | 0 |
| `conversation_toolset.toolsets.conversation.ConversationTools` | 7 | 7 | 0 | 0 |
| `animation_toolset.toolsets.controlrig.ControlRigTools` | 44 | 21 | 20 | 3 |
| `animation_toolset.toolsets.sequencer.SequencerTools` | 140 | 55 | 73 | 12 |
| `animation_toolset.toolsets.keyframing.SequencerKeyframingTools` | 22 | 9 | 12 | 1 |
| `animation_toolset.toolsets.controlrig_sequencer.SequencerControlRigTools` | 72 | 26 | 44 | 2 |
| `animation_toolset.toolsets.outliner.SequencerOutlinerTools` | 18 | 11 | 7 | 0 |
| `animation_toolset.toolsets.conditions.SequencerConditionTools` | 9 | 3 | 3 | 3 |
| `animation_toolset.toolsets.custom_bindings.SequencerCustomBindingTools` | 8 | 3 | 5 | 0 |
| `animation_toolset.toolsets.import_export.SequencerImportExportTools` | 6 | 2 | 4 | 0 |
| `aimodule_toolset.toolsets.behavior_tree.BehaviorTreeTools` | 7 | 7 | 0 | 0 |

---


## `ToolsetRegistry.AgentSkillToolset`

4 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `UpdateSkill` | MODIFY | skillPath:string*, description:string*, details:object* |
| `ListSkills` | READ | — |
| `GetSkills` | READ | skillPaths:array* |
| `CreateSkill` | MODIFY | folderPath:string*, assetName:string*, description:string*, details:object* |

## `FabToolset.FabToolset`

6 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `SearchFabListings` | READ | keywords:string, sortBy:string, bFreeOnly:boolean, assetFormats:string, count:integer, cursor:string, listingTypes:string, categories:string, sellers:string, excludedSellers:string, licenses:string, minAverageRating:integer, tags:string |
| `SearchFabSellers` | READ | sellerName:string*, count:integer, cursor:string |
| `GetFabListingDetails` | READ | listingId:string* |
| `SearchFabMyLibrary` | READ | keywords:string, assetFormats:string, sortBy:string, count:integer, cursor:string, listingTypes:string, categories:string, sellers:string, excludedSellers:string, licenses:string, tags:string, addedSince:string, minAverageRating:integer |
| `InstallFabListing` | DESTRUCTIVE | listingId:string*, assetFormat:string*, engineVersion:string, distributionMethod:string, title:string, fileId:string |
| `FabSignIn` | MODIFY | — |

## `AutomationTestToolset.AutomationTestToolset`

7 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `StopTests` | MODIFY | — |
| `RunTestsByFilter` | MODIFY | filterExpression:string* |
| `RunTests` | MODIFY | testNames:array* |
| `ListTests` | READ | nameFilter:string*, tagFilter:string*, limit:integer |
| `GetTestStatus` | READ | — |
| `GetTestResults` | READ | — |
| `DiscoverTests` | READ | bForceRediscover:boolean |

## `ConfigSettingsToolset.ConfigSettingsToolset`

8 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `SetSectionProperties` | MODIFY | containerName:string*, categoryName:string*, sectionName:string*, propertiesJson:string* |
| `SaveSection` | MODIFY | containerName:string*, categoryName:string*, sectionName:string* |
| `ResetSectionToDefaults` | DESTRUCTIVE | containerName:string*, categoryName:string*, sectionName:string* |
| `ListSections` | READ | containerName:string*, categoryName:string* |
| `ListContainers` | READ | — |
| `ListCategories` | READ | containerName:string* |
| `GetSectionSchema` | READ | containerName:string*, categoryName:string*, sectionName:string* |
| `GetSectionPropertyValues` | READ | containerName:string*, categoryName:string*, sectionName:string*, propertyNames:array* |

## `EditorToolset.EditorAppToolset`

21 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `WorldPosToScreenCoords` | READ | position:object* |
| `StopPIE` | MODIFY | — |
| `StartPIE` | MODIFY | options:object* |
| `SetContentBrowserPath` | MODIFY | path:string* |
| `SetCameraTransform` | MODIFY | transform:object* |
| `SelectAssets` | MODIFY | assetPaths:array* |
| `SelectActors` | MODIFY | actors:array* |
| `SearchCVars` | READ | name:string* |
| `ScreenCoordsToWorld` | READ | coords:object*, traceDistance:number |
| `OpenEditorForAsset` | MODIFY | assetPath:string* |
| `IsPIERunning` | READ | — |
| `GetVisibleActors` | READ | — |
| `GetSelectedAssets` | READ | — |
| `GetSelectedActors` | READ | — |
| `GetOpenAssets` | READ | — |
| `GetContentBrowserPath` | READ | — |
| `GetCameraTransform` | READ | — |
| `FocusOnActors` | MODIFY | actors:array* |
| `CaptureViewport` | MODIFY | captureTransform:object, annotations:object, bShowUI:boolean |
| `CaptureEditorImage` | MODIFY | — |
| `CaptureAssetImage` | MODIFY | assetPath:string* |

## `EditorToolset.LogsToolset`

4 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `SetVerbosity` | MODIFY | category:string, verbosity:string* |
| `GetVerbosity` | READ | category:string |
| `GetLogEntries` | READ | category:string, pattern:string*, maxEntries:integer |
| `GetLogCategories` | READ | filter:string* |

## `DataflowAgent.DataflowAgentToolset`

22 tools · 4 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `UpdateNode` | MODIFY | node:object*, jsonParams:string* |
| `SetVariable` | MODIFY | graph:object*, name:string*, value:string* |
| `RepositionNode` | MODIFY | node:object*, x:integer*, y:integer* |
| `RemoveVariable` | DESTRUCTIVE | graph:object*, name:string* |
| `RemoveNode` | DESTRUCTIVE | graph:object*, node:object* |
| `RemoveCommentBox` | DESTRUCTIVE | graph:object*, commentId:string* |
| `ListVariables` | READ | graph:object* |
| `ListNodeTypes` | READ | bCommonOnly:boolean |
| `ListDataflowTemplatesForAssetClass` | READ | className:string*, bIncludeBlank:boolean |
| `ListDataflowCompatibleAssetTypes` | READ | — |
| `GetNodeTypeSchema` | READ | typeName:string* |
| `GetNodeInfo` | READ | node:object* |
| `GetGraphStructure` | READ | graph:object* |
| `DisconnectNodePins` | DESTRUCTIVE | fromNode:object*, fromPin:string*, toNode:object*, toPin:string* |
| `CreateGraph` | MODIFY | name:string*, path:string* |
| `CreateDataflowCompatibleAssetFromTemplate` | MODIFY | className:string*, name:string*, path:string*, templateId:string* |
| `CreateDataflowCompatibleAsset` | MODIFY | className:string*, name:string*, path:string |
| `ConnectNodePins` | MODIFY | fromNode:object*, fromPin:string*, toNode:object*, toPin:string* |
| `AssignDataflowTemplate` | MODIFY | asset:object*, templateId:string* |
| `AddVariable` | MODIFY | graph:object*, name:string*, type:string* |
| `AddNode` | MODIFY | graph:object*, typeName:string*, nodeName:string*, jsonParams:string*, x:integer, y:integer |
| `AddCommentBox` | MODIFY | graph:object*, nodes:array*, comment:string, color:object |

## `DataRegistryToolset.DataRegistryTools`

7 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `ListRuntimeSources` | READ | registryName:string* |
| `ListRegistries` | READ | structFilter:object |
| `ListItems` | READ | registryName:string* |
| `ListDataSources` | READ | registryName:string* |
| `GetSchema` | READ | registryName:string* |
| `GetRegistryInfo` | READ | registryName:string* |
| `GetItems` | READ | registryName:string*, itemNames:array* |

## `GameplayTagsToolset.GameplayTagsToolset`

6 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `RenameTag` | MODIFY | oldTagName:string*, newTagName:string* |
| `RemoveTag` | DESTRUCTIVE | tagName:string* |
| `ListTags` | READ | parentTag:string* |
| `GetTagInfo` | READ | tagName:string* |
| `FindReferencersByTag` | READ | tagName:string* |
| `AddTag` | MODIFY | tagName:string*, comment:string, tagSource:string* |

## `GASToolsets.GameplayCueToolset`

8 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `RemoveCueTag` | DESTRUCTIVE | cueTag:string* |
| `ListCues` | READ | parentTag:string* |
| `GetCueInfo` | READ | cueTag:string* |
| `FindCueTagsWithoutNotifies` | READ | — |
| `FindCueNotifyAssets` | READ | parentTag:string* |
| `ExecuteCueOnSelectedActor` | MODIFY | cueTag:string*, normalizedMagnitude:number*, location:object*, normal:object* |
| `CreateCueNotifyAsset` | MODIFY | cueTag:string*, packagePath:string*, assetName:string*, bIsActor:boolean* |
| `AddCueTag` | MODIFY | cueTag:string*, comment:string |

## `GASToolsets.AttributeSetToolset`

2 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `ListAttributes` | READ | className:string* |
| `FindAttributeSetClasses` | READ | — |

## `GASToolsets.AbilitySystemInspectorToolset`

4 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `GetGrantedAbilities` | READ | actor:object* |
| `GetAttributeValues` | READ | actor:object* |
| `GetActiveTags` | READ | actor:object* |
| `GetActiveEffects` | READ | actor:object* |

## `NiagaraToolsets.NiagaraToolset_Info`

1 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `UEnum_Info` | READ | enum:object* |

## `NiagaraToolsets.NiagaraToolset_Component`

4 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `SetVariable` | MODIFY | component:object*, variable:object* |
| `SetSystem` | MODIFY | niagaraComponent:object*, system:object*, bResetExistingOverrideParameters:boolean* |
| `GetVariable` | READ | component:object*, var:object* |
| `GetUserVariables` | READ | component:object* |

## `NiagaraToolsets.NiagaraToolset_Blueprint`

2 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `ConstructNiagaraBPWrapperFromSystem` | MODIFY | newAssetPath:string*, system:object*, parentClass:object* |
| `ConstructNiagaraBPWrapperFromComponent` | MODIFY | newAssetPath:string*, component:object*, parentClass:object* |

## `NiagaraToolsets.NiagaraToolset_System`

46 tools · 5 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `SetSystemData` | MODIFY | system:object*, systemData:object* |
| `SetStackInputData` | MODIFY | stackInputRef:object*, inputData:object* |
| `SetRendererData` | MODIFY | renderer:object*, rendererData:object* |
| `SetModuleEnabled` | MODIFY | moduleRef:object*, bEnabled:boolean* |
| `SetEmitterData` | MODIFY | emitter:object*, emitterData:object* |
| `RemoveUserVariables` | DESTRUCTIVE | system:object*, variablesToRemove:array* |
| `RemoveSetParameterEntry` | DESTRUCTIVE | moduleRef:object*, parameterName:string* |
| `RemoveRenderer` | DESTRUCTIVE | rendererToRemove:object* |
| `RemoveModule` | DESTRUCTIVE | moduleToRemove:object* |
| `RemoveEmitter` | DESTRUCTIVE | emitterToRemove:object* |
| `GetUserVariables` | READ | system:object* |
| `GetSystemSummary` | READ | system:object* |
| `GetSystemSchema` | READ | — |
| `GetSystemDependencies` | READ | system:object* |
| `GetSystemData` | READ | system:object* |
| `GetSystemCompileState` | READ | system:object* |
| `GetStackIssues` | READ | system:object* |
| `GetStackInputTopology` | READ | stackInputRef:object* |
| `GetStackInputSchema` | READ | inputReference:object* |
| `GetStackInputData` | READ | stackInputRef:object* |
| `GetScriptStackTopology` | READ | scriptRef:object* |
| `GetScriptStackInputValues` | READ | scriptRef:object* |
| `GetRendererSchema` | READ | rendererClass:object* |
| `GetRendererData` | READ | rendererRef:object* |
| `GetModuleTopology` | READ | moduleRef:object* |
| `GetModuleSchemaFromAsset` | READ | moduleAsset:object* |
| `GetModuleSchema` | READ | moduleReference:object* |
| `GetModuleInputValues` | READ | moduleRef:object* |
| `GetEmitterTopology` | READ | emitterRef:object* |
| `GetEmitterSummary` | READ | emitterRef:object* |
| `GetEmitterSchema` | READ | — |
| `GetEmitterInputValues` | READ | emitterRef:object* |
| `GetEmitterData` | READ | emitterRef:object* |
| `GetDynamicInputSchemaFromAsset` | READ | dynamicInputAsset:object* |
| `GetDynamicInputSchema` | READ | dynamicInputReference:object* |
| `GetDynamicInputChain` | READ | stackInputRef:object* |
| `GetDataInterfaceSchema` | READ | dataInterfaceClass:object* |
| `GetAvailableDynamicInputs` | READ | type:object* |
| `CreateNiagaraSystem` | MODIFY | assetName:string*, assetPath:string*, templateSystem:object* |
| `ApplyStackIssueFix` | MODIFY | system:object*, issueId:string*, fixId:string* |
| `AddUserVariables` | MODIFY | system:object*, variablesToAdd:array* |
| `AddSetParametersModule` | MODIFY | moduleLocationRef:object*, parameters:array* |
| `AddSetParameterEntry` | MODIFY | moduleRef:object*, entry:object* |
| `AddRenderer` | MODIFY | newRendererLocation:object*, rendererClass:object* |
| `AddModule` | MODIFY | moduleLocationRef:object*, moduleAsset:object* |
| `AddEmitter` | MODIFY | system:object*, templateEmitter:object*, emitterName:string* |

## `NiagaraToolsets.NiagaraToolset_Assets`

3 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `GetNiagaraScriptDigest` | READ | objectPath:string* |
| `GetAssetDiscoveryInfo` | READ | — |
| `FindNiagaraScripts` | READ | folderPath:string*, name:string*, usages:array*, visibilities:array*, moduleUsageBitmask:integer*, bRecursive:boolean*, bIncludeDeprecated:boolean* |

## `SemanticSearchToolset.SemanticSearchToolset`

2 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `Search` | READ | query:string*, classFilter:array*, pathRegexes:array*, k:integer |
| `FindSimilar` | READ | assetPath:object*, classFilter:array*, pathRegexes:array*, k:integer |

## `PCGToolset.PCGToolset`

30 tools · 5 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `UpdateNode` | MODIFY | node:object*, jsonParams:string*, nodeTitle:string* |
| `UpdateCommentBox` | MODIFY | graph:object*, commentId:string*, nodes:array*, comment:string, color:object |
| `SpawnGraphInstance` | MODIFY | graph:object*, name:string*, transform:object*, jsonParams:string* |
| `SetNodeComment` | MODIFY | node:object*, nodeComment:string* |
| `SetGraphParams` | MODIFY | graph:object*, params:array* |
| `SetGraphInstanceParams` | MODIFY | pCGVolume:object*, jsonParams:string* |
| `SetGraphDescription` | MODIFY | graph:object*, description:string* |
| `ResetGraphInstanceParams` | DESTRUCTIVE | pCGVolume:object*, paramNames:array* |
| `RepositionNode` | MODIFY | node:object*, xPositionIdx:integer*, yPositionIdx:integer* |
| `RemoveNode` | DESTRUCTIVE | graph:object*, node:object* |
| `RemoveGraphParams` | DESTRUCTIVE | graph:object*, paramNames:array* |
| `RemoveCommentBox` | DESTRUCTIVE | graph:object*, commentId:string* |
| `ListNativeNodes` | READ | bCommonOnly:boolean |
| `ListGraphInstances` | READ | — |
| `ListAvailableSubgraphs` | READ | — |
| `GetNodeInfo` | READ | node:object* |
| `GetNodeDataView` | READ | pCGVolume:object*, node:object*, pinLabel:string, attributeName:string*, startIndex:integer, endIndex:integer |
| `GetNativeNodeSchema` | READ | nodeName:string* |
| `GetGraphStructure` | READ | graph:object* |
| `GetGraphSchema` | READ | graph:object* |
| `GetGraphInstanceParams` | READ | pCGVolume:object* |
| `GetGraphDescription` | READ | graph:object* |
| `ExecuteGraphInstance` | MODIFY | pCGVolume:object* |
| `DrawSpline` | MODIFY | actorLabel:string*, actorTag:string*, bRedraw:boolean*, bClosedSpline:boolean* |
| `DisconnectNodePins` | DESTRUCTIVE | fromNode:object*, fromPinLabel:string*, toNode:object*, toPinLabel:string* |
| `CreateGraph` | MODIFY | name:string*, path:string |
| `ConnectNodePins` | MODIFY | fromNode:object*, fromPinLabel:string*, toNode:object*, toPinLabel:string* |
| `AddSubgraphNode` | MODIFY | graph:object*, subGraphForNode:object*, nodeName:string*, jsonParams:string*, nodeTitle:string*, nodeComment:string*, xPositionIdx:integer, yPositionIdx:integer |
| `AddNode` | MODIFY | graph:object*, nativeNodeType:string*, nodeName:string*, jsonParams:string*, nodeTitle:string*, nodeComment:string*, xPositionIdx:integer, yPositionIdx:integer |
| `AddCommentBox` | MODIFY | graph:object*, nodes:array*, comment:string, color:object |

## `PCGToolset.PCGSpatialToolset`

1 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `RunPCGInstantGraph` | MODIFY | graph:object*, params:object* |

## `PluginToolset.PluginToolset`

17 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `ValidateNewPluginNameAndLocation` | READ | pluginName:string*, relativePluginLocation:string*, bPlaceInEngine:boolean*, templateInfo:object* |
| `UpdatePluginDescriptor` | MODIFY | pluginName:string*, newDescriptor:object* |
| `SetPluginEnabled` | MODIFY | pluginName:string*, bEnabled:boolean* |
| `RemovePluginDependency` | DESTRUCTIVE | pluginName:string*, dependencyName:string* |
| `ListEnabledPlugins` | READ | — |
| `ListDiscoveredPlugins` | READ | — |
| `IsPluginModificationAllowed` | READ | — |
| `IsPluginCreationAllowed` | READ | — |
| `IsEnabled` | READ | pluginName:string* |
| `GetPluginTemplateDescriptions` | READ | — |
| `GetPluginInfo` | READ | pluginName:string* |
| `GetPluginForAsset` | READ | assetPath:string* |
| `GetPluginDescriptor` | READ | pluginName:string* |
| `GetPluginDependents` | READ | pluginName:string* |
| `GetPluginDependencies` | READ | pluginName:string* |
| `CreatePlugin` | MODIFY | pluginName:string*, relativePluginLocation:string*, bPlaceInEngine:boolean*, templateInfo:object*, description:string* |
| `AddPluginDependency` | MODIFY | pluginName:string*, dependencyName:string*, bOptional:boolean*, bEnabled:boolean* |

## `PhysicsToolsets.PhysicsAssetToolset`

17 tools · 3 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `SetSphere` | MODIFY | physicsAsset:object*, boneName:string*, shapeName:string*, center:object*, radius:number* |
| `SetConstraintLimits` | MODIFY | physicsAsset:object*, info:object* |
| `SetCapsule` | MODIFY | physicsAsset:object*, boneName:string*, shapeName:string*, center:object*, rotation:object*, radius:number*, length:number* |
| `SetBox` | MODIFY | physicsAsset:object*, boneName:string*, shapeName:string*, center:object*, rotation:object*, extentX:number*, extentY:number*, extentZ:number* |
| `SetBodyPhysicsMode` | MODIFY | physicsAsset:object*, boneName:string*, mode:string* |
| `SetBodyMassScale` | MODIFY | physicsAsset:object*, boneName:string*, massScale:number* |
| `RemoveShape` | DESTRUCTIVE | physicsAsset:object*, boneName:string*, shapeName:string* |
| `RemoveConstraint` | DESTRUCTIVE | physicsAsset:object*, bone1Name:string*, bone2Name:string* |
| `RemoveBody` | DESTRUCTIVE | physicsAsset:object*, boneName:string* |
| `GetConstraints` | READ | physicsAsset:object* |
| `GetBodyShapes` | READ | physicsAsset:object*, boneName:string* |
| `GetBodyPhysicsMode` | READ | physicsAsset:object*, boneName:string* |
| `GetBodyNames` | READ | physicsAsset:object* |
| `GetBodyMassScale` | READ | physicsAsset:object*, boneName:string* |
| `CreateFromMesh` | MODIFY | meshPath:string*, bAssignToMesh:boolean* |
| `AddConstraint` | MODIFY | physicsAsset:object*, bone1Name:string*, bone2Name:string* |
| `AddBody` | MODIFY | physicsAsset:object*, boneName:string* |

## `SlateInspectorToolset.SlateInspectorToolset`

14 tools · 6 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `Windows` | DESTRUCTIVE | action:string, index:integer |
| `WaitFor` | READ | text:string*, textGone:string* |
| `Unobserve` | MODIFY | identifier:string* |
| `Type` | DESTRUCTIVE | ref:string*, text:string*, submit:boolean |
| `Snapshot` | MODIFY | ref:string*, maxDepth:integer, bIncludeSourceLocations:boolean |
| `SelectOption` | MODIFY | ref:string*, value:string* |
| `Screenshot` | MODIFY | ref:string* |
| `PressKey` | DESTRUCTIVE | key:string* |
| `Observe` | MODIFY | ref:string*, maxDepth:integer |
| `ListObservers` | READ | — |
| `Hover` | MODIFY | ref:string* |
| `FillForm` | DESTRUCTIVE | fields:array* |
| `Drag` | DESTRUCTIVE | startRef:string*, endRef:string*, modifiers:object |
| `Click` | DESTRUCTIVE | ref:string*, button:string, doubleClick:boolean, modifiers:object |

## `WorldConditionsToolset.WorldConditionTools`

2 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `GetQueryDescription` | READ | queryDefinition:object* |
| `GetConditionDescription` | READ | condition:object* |

## `GameFeaturesToolset.GameFeaturesToolset`

7 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `RequestDeactivateGameFeature` | MODIFY | pluginName:string* |
| `RequestActivateGameFeature` | MODIFY | pluginName:string* |
| `ListEnabledGameFeaturePlugins` | READ | — |
| `ListDiscoveredGameFeaturePlugins` | READ | — |
| `IsGameFeaturePlugin` | READ | pluginName:string* |
| `IsGameFeatureActive` | READ | pluginName:string* |
| `GetGameFeatureState` | READ | pluginName:string* |

## `UMGToolSet.UMGToolSet`

23 tools · 5 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `WrapWidgets` | MODIFY | widgetBlueprint:object*, widgets:array*, wrapperClass:object* |
| `ToggleWidgetAsVariable` | MODIFY | widgetBlueprint:object*, widget:object*, bIsVariable:boolean* |
| `SetNamedSlotContent` | MODIFY | widgetBlueprint:object*, hostWidget:object*, slotName:string*, widgetClass:object*, widgetName:string* |
| `ReplaceWidgetWithTemplate` | DESTRUCTIVE | widgetBlueprint:object*, widgetToReplace:object*, templateClass:object* |
| `ReplaceWidgetWithNamedSlot` | DESTRUCTIVE | widgetBlueprint:object*, widgetToReplace:object*, namedSlot:string* |
| `ReplaceWidgetWithChild` | DESTRUCTIVE | widgetBlueprint:object*, widgetToReplace:object* |
| `RenameWidget` | MODIFY | widgetBlueprint:object*, widget:object*, newDisplayName:string* |
| `RemoveWidget` | DESTRUCTIVE | widgetBlueprint:object*, widget:object* |
| `RemoveUIComponent` | DESTRUCTIVE | widgetBlueprint:object*, widgetName:string*, componentClass:object* |
| `MoveWidget` | MODIFY | widgetBlueprint:object*, widget:object*, newParent:object*, childIndex:integer |
| `MoveUIComponent` | MODIFY | widgetBlueprint:object*, widgetName:string*, componentClassToMove:object*, relativeToComponentClass:object*, bMoveAfter:boolean* |
| `ListWidgetClasses` | READ | filter:string* |
| `ListWidgetBlueprints` | READ | folderPath:string* |
| `GetWidgetTreeDepth` | READ | widgetBlueprint:object*, startWidget:object |
| `GetWidgets` | READ | widgetBlueprint:object* |
| `GetWidgetDescription` | READ | widgetBlueprint:object*, startWidget:object, maxDepth:integer |
| `GetWidgetClassInfo` | READ | widgetClass:object* |
| `GetNamedSlots` | READ | widgetBlueprint:object* |
| `CreateWidgetBlueprint` | MODIFY | folderPath:string*, assetName:string*, parentClass:object* |
| `CompileWidgetBlueprint` | MODIFY | widgetBlueprint:object* |
| `BindToEventProperty` | MODIFY | widgetBlueprint:object*, eventName:string*, propertyName:string*, propertyClass:object* |
| `AddWidget` | MODIFY | widgetBlueprint:object*, widgetClass:object*, widgetDisplayName:string*, parentWidget:object, childIndex:integer |
| `AddUIComponent` | MODIFY | widgetBlueprint:object*, widgetName:string*, componentClass:object* |

## `state_tree_toolset.toolsets.state_tree.StateTreeTools`

9 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `get_node_description` | READ | state_tree:object*, node:object* |
| `get_evaluators` | READ | state_tree:object* |
| `get_global_tasks` | READ | state_tree:object* |
| `get_transitions` | READ | state:object* |
| `get_enter_conditions` | READ | state:object* |
| `get_tasks` | READ | state:object* |
| `get_children` | READ | state:object* |
| `get_root_states` | READ | state_tree:object* |
| `get_editor_data` | READ | state_tree:object* |

## `editor_toolset.toolsets.actor.ActorTools`

17 tools · 2 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `remove_component` | DESTRUCTIVE | component:object* |
| `add_component` | MODIFY | owner:object*, component_type:object*, name:string* |
| `get_components` | READ | actor:object*, component_type:object |
| `get_actor_bounds` | READ | actor:object* |
| `set_parent_component` | MODIFY | component:object*, parent:object |
| `get_parent_component` | READ | component:object* |
| `get_component_actor` | READ | component:object* |
| `get_root_component` | READ | actor:object* |
| `look_at` | MODIFY | actor:object*, target:object* |
| `set_actor_transform` | MODIFY | actor:object*, xform:object*, worldspace:boolean |
| `get_actor_transform` | READ | actor:object* |
| `remove_tag` | DESTRUCTIVE | actor:object*, tag:string* |
| `add_tag` | MODIFY | actor:object*, tag:string* |
| `has_tag` | READ | actor:object*, tag:string* |
| `get_tags` | READ | actor:object* |
| `set_label` | MODIFY | actor:object*, label:string* |
| `get_label` | READ | actor:object* |

## `editor_toolset.toolsets.asset.AssetTools`

21 tools · 2 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `write_file` | DESTRUCTIVE | file_path:string*, content:string* |
| `read_file` | READ | file_path:string* |
| `get_plugin_content_paths` | READ | include_engine:boolean |
| `get_dependencies` | READ | asset_path:string* |
| `get_referencers` | READ | asset_path:string* |
| `is_checked_out` | READ | asset_path:string* |
| `can_edit_asset` | READ | asset_path:string* |
| `is_dirty` | READ | asset_path:string* |
| `save_assets` | MODIFY | asset_paths:array* |
| `load_asset` | MODIFY | asset_path:string* |
| `update_metadata_tags` | MODIFY | asset_path:string*, set_tags:object, remove_tags:array |
| `get_metadata_tags` | READ | asset_path:string* |
| `get_asset_class` | READ | asset_path:string* |
| `get_asset_tags` | READ | asset_path:string* |
| `find_assets` | READ | folder_path:string*, name:string*, asset_type:object, recursive:boolean, tags:object |
| `delete` | DESTRUCTIVE | path:string* |
| `move` | MODIFY | path:string*, new_path:string* |
| `duplicate` | MODIFY | path:string*, new_path:string* |
| `exists` | READ | path:string* |
| `list_folders` | READ | root_path:string*, recursive:boolean |
| `create_folder` | MODIFY | path:string* |

## `editor_toolset.toolsets.blueprint.BlueprintTools`

53 tools · 7 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `read_graph_dsl` | READ | graph:object* |
| `write_graph_dsl` | DESTRUCTIVE | graph:object*, code:string* |
| `get_graph_dsl_docs` | READ | — |
| `list_event_dispatchers` | READ | blueprint:object* |
| `add_event_dispatcher` | MODIFY | blueprint:object*, name:string* |
| `remove_variable` | DESTRUCTIVE | blueprint:object*, name:string*, graph:object |
| `set_variable_category` | MODIFY | blueprint:object*, variable_name:string*, category:string* |
| `get_variable_category` | READ | blueprint:object*, variable_name:string* |
| `set_variable_replication` | MODIFY | blueprint:object*, variable_name:string*, replication:string* |
| `get_variable_replication` | READ | blueprint:object*, variable_name:string* |
| `set_variable_instance_editable` | MODIFY | blueprint:object*, variable_name:string*, instance_editable:boolean* |
| `list_variables` | READ | blueprint:object*, graph:object |
| `add_object_variable` | MODIFY | blueprint:object*, name:string*, object_class:object*, graph:object, container_type:string |
| `add_struct_variable` | MODIFY | blueprint:object*, name:string*, struct_type:object*, graph:object, container_type:string |
| `add_variable` | MODIFY | blueprint:object*, name:string*, type_name:string*, graph:object, container_type:string |
| `set_parent` | MODIFY | blueprint:object*, parent_class:object* |
| `get_parent` | READ | blueprint:object* |
| `get_pin_value` | READ | pin:object* |
| `set_pin_value` | MODIFY | pin:object*, value:string* |
| `break_pins` | DESTRUCTIVE | output_pin:object*, input_pin:object* |
| `connect_pins` | MODIFY | output_pin:object*, input_pin:object* |
| `arrange_nodes` | MODIFY | nodes:array* |
| `set_node_position` | MODIFY | node:object*, pos:object* |
| `retarget_node_class` | MODIFY | node:object*, old_class:object*, new_class:object* |
| `remove_node_pin` | DESTRUCTIVE | node:object*, pin:object* |
| `add_node_pin` | MODIFY | node:object* |
| `delete_node` | DESTRUCTIVE | node:object* |
| `create_node` | MODIFY | graph:object*, type_id:string*, pos:object*, declaring_class:object |
| `add_component_bound_event` | MODIFY | component:object*, event_name:string*, graph:object* |
| `list_component_events` | READ | component:object* |
| `find_node_categories` | READ | graph:object*, category_filter:string*, context_pins:array* |
| `get_node_type_pins` | READ | graph:object*, type_id:string* |
| `find_node_types` | READ | graph:object*, type_id_filter:string*, context_pins:array* |
| `get_connected_subgraph` | READ | node:object* |
| `find_nodes` | READ | graph:object*, title:string*, node_class:object, entry_points_only:boolean |
| `list_compatible_event_functions` | READ | node:object* |
| `set_create_event_function` | MODIFY | node:object*, function_name:string* |
| `get_create_event_function` | READ | node:object* |
| `get_node_infos` | READ | nodes:array* |
| `add_object_function_param` | MODIFY | graph:object*, param_name:string*, object_class:object*, input_param:boolean*, container_type:string |
| `add_struct_function_param` | MODIFY | graph:object*, param_name:string*, struct_type:object*, input_param:boolean*, container_type:string |
| `remove_function_param` | DESTRUCTIVE | graph:object*, param_name:string*, input_param:boolean* |
| `add_function_param` | MODIFY | graph:object*, param_name:string*, param_type:string*, input_param:boolean*, container_type:string |
| `remove_function_graph` | DESTRUCTIVE | blueprint:object*, graph_name:string* |
| `add_event` | MODIFY | blueprint:object*, event_name:string*, position:object |
| `add_function_graph` | MODIFY | blueprint:object*, graph_name:string* |
| `list_events` | READ | blueprint:object* |
| `list_functions` | READ | blueprint:object* |
| `get_graph` | READ | blueprint:object*, graph_name:string* |
| `list_graphs` | READ | blueprint:object* |
| `get_default_object` | READ | blueprint:object* |
| `compile_blueprint` | MODIFY | blueprint:object*, warnings_as_errors:boolean |
| `create` | MODIFY | folder_path:string*, asset_name:string*, asset_type:object* |

## `editor_toolset.toolsets.curve_table.CurveTableTools`

9 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `get_keys` | READ | curve_table:object*, row_name:string* |
| `set_keys` | MODIFY | curve_table:object*, row_name:string*, keys:array* |
| `add_key` | MODIFY | curve_table:object*, row_name:string*, key:object* |
| `rename_row` | MODIFY | curve_table:object*, row_name:string*, new_row_name:string* |
| `remove_row` | DESTRUCTIVE | curve_table:object*, row_name:string* |
| `add_row` | MODIFY | curve_table:object*, row_name:string*, default_value:number |
| `list_rows` | READ | curve_table:object* |
| `create` | MODIFY | folder_path:string*, asset_name:string* |
| `import_file` | MODIFY | folder_path:string*, asset_name:string*, source_file:string*, interp_mode:string* |

## `editor_toolset.toolsets.data_asset.DataAssetTools`

1 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `create` | MODIFY | folder_path:string*, asset_name:string*, asset_type:object* |

## `editor_toolset.toolsets.data_table.DataTableTools`

10 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `set_rows` | MODIFY | data_table:object*, values:string* |
| `get_rows` | READ | data_table:object*, row_names:array* |
| `rename_rows` | MODIFY | data_table:object*, renames:object* |
| `remove_rows` | DESTRUCTIVE | data_table:object*, row_names:array* |
| `add_rows` | MODIFY | data_table:object*, row_names:array* |
| `list_rows` | READ | data_table:object* |
| `get_schema` | READ | data_table:object* |
| `create` | MODIFY | folder_path:string*, asset_name:string*, schema:object* |
| `import_file` | MODIFY | folder_path:string*, asset_name:string*, source_file:string*, schema:object* |
| `search_row_structs` | READ | struct_name:string |

## `editor_toolset.toolsets.material.MaterialTools`

22 tools · 5 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `get_referencing_materials` | READ | material_function:object* |
| `recompile` | MODIFY | material_or_function:object* |
| `delete_unused_expressions` | DESTRUCTIVE | material:object* |
| `disconnect_from_output` | DESTRUCTIVE | material:object*, material_property:string* |
| `connect_to_output` | MODIFY | expression:object*, output_name:string*, material_property:string* |
| `get_property_input` | READ | material:object*, material_property:string* |
| `get_expression_inputs` | READ | material_or_function:object*, expression:object* |
| `disconnect_expressions` | DESTRUCTIVE | to_expression:object*, to_input_name:string* |
| `connect_expressions` | MODIFY | from_expression:object*, from_output_name:string*, to_expression:object*, to_input_name:string* |
| `get_expression_output_names` | READ | expression:object* |
| `get_expression_input_names` | READ | expression:object* |
| `delete_parameter_group` | DESTRUCTIVE | material_or_function:object*, group_name:string* |
| `rename_parameter_group` | MODIFY | material_or_function:object*, old_name:string*, new_name:string* |
| `list_parameter_groups` | READ | material_or_function:object* |
| `layout_expressions` | MODIFY | material_or_function:object* |
| `get_expressions` | READ | material_or_function:object* |
| `delete_expression` | DESTRUCTIVE | material_or_function:object*, expression:object* |
| `add_expression` | MODIFY | material_or_function:object*, expression_class:object*, x:integer, y:integer |
| `list_expression_classes` | READ | material_or_function:object*, search:string* |
| `create_parameter_collection` | MODIFY | folder_path:string*, asset_name:string* |
| `create_function` | MODIFY | folder_path:string*, asset_name:string* |
| `create_material` | MODIFY | folder_path:string*, asset_name:string* |

## `editor_toolset.toolsets.material_instance.MaterialInstanceTools`

13 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `set_parameter_override` | MODIFY | instance:object*, name:string*, override:boolean* |
| `clear_parameters` | DESTRUCTIVE | instance:object* |
| `set_parent` | MODIFY | instance:object*, parent:object* |
| `set_static_switch_parameter` | MODIFY | instance:object*, name:string*, value:boolean* |
| `get_static_switch_parameter` | READ | instance:object*, name:string* |
| `set_texture_parameter` | MODIFY | instance:object*, name:string*, value:object* |
| `get_texture_parameter` | READ | instance:object*, name:string* |
| `set_vector_parameter` | MODIFY | instance:object*, name:string*, value:object* |
| `get_vector_parameter` | READ | instance:object*, name:string* |
| `set_scalar_parameter` | MODIFY | instance:object*, name:string*, value:number* |
| `get_scalar_parameter` | READ | instance:object*, name:string* |
| `list_parameters` | READ | material:object* |
| `create` | MODIFY | folder_path:string*, asset_name:string*, parent:object* |

## `editor_toolset.toolsets.object.ObjectTools`

6 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `reset_properties` | DESTRUCTIVE | instance:object*, properties:array* |
| `set_properties` | MODIFY | instance:object*, values:string* |
| `get_properties` | READ | instance:object*, properties:array* |
| `list_properties` | READ | instance:object* |
| `get_class` | READ | instance:object* |
| `search_subclasses` | READ | base_class:object*, class_name:string* |

## `editor_toolset.toolsets.primitive.PrimitiveTools`

4 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `add_cone` | MODIFY | actor:object*, name:string*, radius:number, height:number, local_transform:object |
| `add_cylinder` | MODIFY | actor:object*, name:string*, radius:number, height:number, local_transform:object |
| `add_sphere` | MODIFY | actor:object*, name:string*, radius:number, local_transform:object |
| `add_cube` | MODIFY | actor:object*, name:string*, dimensions:object, local_transform:object |

## `editor_toolset.toolsets.scene.SceneTools`

20 tools · 3 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `save_actor` | MODIFY | actor:object* |
| `is_checked_out` | READ | actor:object* |
| `can_edit` | READ | actor:object* |
| `commit_level_instance` | MODIFY | level_instance:object*, discard:boolean |
| `edit_level_instance` | MODIFY | level_instance:object* |
| `create_level_instance` | MODIFY | level_path:string*, name:string*, xform:object*, parent:object |
| `merge_actors` | DESTRUCTIVE | actors:array*, output_path:string*, name:string*, destroy_source_actors:boolean |
| `trace_world` | READ | start:object*, end:object* |
| `delete_folder` | DESTRUCTIVE | folder_path:string* |
| `rename_folder` | MODIFY | old_path:string*, new_path:string* |
| `set_actor_folder` | MODIFY | actor:object*, folder_path:string* |
| `get_actors_in_folder` | READ | folder_path:string*, recursive:boolean |
| `get_folders` | READ | — |
| `remove_from_scene` | DESTRUCTIVE | actor:object* |
| `add_to_scene_from_asset` | MODIFY | asset_path:string*, name:string*, xform:object*, parent:object, snap_to_ground:boolean |
| `add_to_scene_from_class` | MODIFY | actor_type:object*, name:string*, xform:object*, parent:object, snap_to_ground:boolean |
| `find_actors` | READ | root:object, name:string*, actor_type:object, tag:string*, bounds:object, collision_channels:array* |
| `get_collision_channels` | READ | — |
| `get_current_level` | READ | — |
| `load_level` | MODIFY | level_path:string* |

## `editor_toolset.toolsets.skeletal_mesh.SkeletalMeshTools`

22 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `rename_socket` | MODIFY | mesh:object*, old_name:string*, new_name:string* |
| `remove_socket` | DESTRUCTIVE | mesh:object*, socket_name:string* |
| `set_socket_transform` | MODIFY | mesh:object*, socket_name:string*, transform:object* |
| `get_socket_transform` | READ | mesh:object*, socket_name:string* |
| `get_socket_bone` | READ | mesh:object*, socket_name:string* |
| `get_socket_names` | READ | mesh:object* |
| `add_socket` | MODIFY | mesh:object*, socket_name:string*, bone_name:string* |
| `get_morph_target_names` | READ | mesh:object* |
| `assign_physics_asset` | MODIFY | mesh:object*, physics_asset:object* |
| `get_physics_asset` | READ | mesh:object* |
| `set_material` | MODIFY | mesh:object*, slot_name:string*, material:object* |
| `get_material` | READ | mesh:object*, slot_name:string* |
| `get_material_slots` | READ | mesh:object* |
| `get_bone_children` | READ | mesh:object*, bone_name:string* |
| `get_bone_parent` | READ | mesh:object*, bone_name:string* |
| `get_bone_names` | READ | mesh:object* |
| `get_skeleton` | READ | mesh:object* |
| `get_bounds` | READ | mesh:object* |
| `get_section_count` | READ | mesh:object*, lod_index:integer |
| `get_vertex_count` | READ | mesh:object*, lod_index:integer |
| `get_lod_count` | READ | mesh:object* |
| `import_file` | MODIFY | folder_path:string*, asset_name:string*, source_file:string*, skeleton:object, import_materials:boolean, import_textures:boolean, import_animations:boolean, create_physics_asset:boolean |

## `editor_toolset.toolsets.static_mesh.StaticMeshTools`

16 tools · 2 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `set_nanite_enabled` | MODIFY | mesh:object*, enabled:boolean* |
| `is_nanite_enabled` | READ | mesh:object* |
| `remove_collisions` | DESTRUCTIVE | mesh:object* |
| `generate_convex_collisions` | MODIFY | mesh:object*, hull_count:integer, max_hull_verts:integer, hull_precision:integer |
| `remove_lods` | DESTRUCTIVE | mesh:object* |
| `generate_lods` | MODIFY | mesh:object*, triangle_percents:array* |
| `set_lod_thresholds` | MODIFY | mesh:object*, thresholds:array* |
| `get_lod_thresholds` | READ | mesh:object* |
| `set_material` | MODIFY | mesh:object*, slot_name:string*, material:object* |
| `get_material` | READ | mesh:object*, slot_name:string* |
| `get_material_slots` | READ | mesh:object* |
| `get_bounds` | READ | mesh:object* |
| `get_vertex_count` | READ | mesh:object*, lod_index:integer |
| `get_triangle_count` | READ | mesh:object*, lod_index:integer |
| `get_lod_count` | READ | mesh:object* |
| `import_file` | MODIFY | folder_path:string*, asset_name:string*, source_file:string*, import_materials:boolean, import_textures:boolean, combine_meshes:boolean |

## `editor_toolset.toolsets.string_table.StringTableTools`

8 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `remove_entry` | DESTRUCTIVE | string_table:object*, key:string* |
| `set_entry` | MODIFY | string_table:object*, key:string*, value:string* |
| `get_entry` | READ | string_table:object*, key:string* |
| `list_keys` | READ | string_table:object* |
| `get_namespace` | READ | string_table:object* |
| `get_table_id` | READ | string_table:object* |
| `create` | MODIFY | folder_path:string*, asset_name:string* |
| `import_file` | MODIFY | folder_path:string*, asset_name:string*, source_file:string* |

## `editor_toolset.toolsets.programmatic.ProgrammaticToolset`

2 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `execute_tool_script` | DESTRUCTIVE | script:string* |
| `get_execution_environment` | READ | — |

## `editor_toolset.toolsets.texture.TextureTools`

2 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `get_size` | READ | texture:object* |
| `import_file` | MODIFY | folder_path:string*, asset_name:string*, source_file:string* |

## `conversation_toolset.toolsets.conversation.ConversationTools`

7 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `get_sub_nodes` | READ | node:object* |
| `get_node_connections` | READ | node:object* |
| `get_node_by_guid` | READ | conversation:object*, guid:string* |
| `get_node_guids` | READ | conversation:object* |
| `get_all_nodes` | READ | conversation:object* |
| `list_speakers` | READ | conversation:object* |
| `list_entry_points` | READ | conversation:object* |

## `animation_toolset.toolsets.controlrig.ControlRigTools`

44 tools · 3 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `remove_variable` | DESTRUCTIVE | control_rig:object*, name:string* |
| `change_variable_type` | MODIFY | control_rig:object*, name:string*, new_type:string* |
| `get_variable` | READ | control_rig:object*, name:string* |
| `list_variables` | READ | control_rig:object* |
| `add_variable` | MODIFY | control_rig:object*, name:string*, type_path:string*, is_public:boolean, is_read_only:boolean, default_value:string* |
| `get_connected_pins` | READ | control_rig:object*, pin:object* |
| `disconnect_pins` | DESTRUCTIVE | control_rig:object*, graph:object*, source_pin:object*, target_pin:object* |
| `connect_pins` | MODIFY | control_rig:object*, graph:object*, source_pin:object*, target_pin:object* |
| `set_pin_value` | MODIFY | control_rig:object*, graph:object*, pin:object*, value:string* |
| `get_pin_value` | READ | control_rig:object*, pin:object* |
| `list_pins` | READ | control_rig:object*, node:object* |
| `add_variable_node` | MODIFY | control_rig:object*, graph:object*, variable_name:string*, is_getter:boolean, position:object |
| `add_event_node` | MODIFY | control_rig:object*, graph:object*, event_type:string*, position:object |
| `set_node_position` | MODIFY | control_rig:object*, graph:object*, node:object*, position:object* |
| `get_node_position` | READ | control_rig:object*, node:object* |
| `delete_node` | DESTRUCTIVE | control_rig:object*, graph:object*, node:object* |
| `list_nodes` | READ | control_rig:object*, graph:object* |
| `create_node` | MODIFY | control_rig:object*, graph:object*, node_type:string*, position:object, node_name:string* |
| `add_interaction_graph` | MODIFY | control_rig:object*, name:string |
| `add_backward_solve_graph` | MODIFY | control_rig:object*, name:string |
| `add_event_graph` | MODIFY | control_rig:object*, event_type:string*, name:string |
| `get_interaction_graph` | READ | control_rig:object* |
| `get_backward_solve_graph` | READ | control_rig:object* |
| `get_event_graph` | READ | control_rig:object*, event_type:string* |
| `get_forward_solve_graph` | READ | control_rig:object* |
| `add_graph` | MODIFY | control_rig:object*, name:string* |
| `list_graphs` | READ | control_rig:object* |
| `get_graph` | READ | control_rig:object*, graph_name:string* |
| `get_children` | READ | control_rig:object*, item:object*, recursive:boolean |
| `get_parent` | READ | control_rig:object*, item:object* |
| `set_local_transform` | MODIFY | control_rig:object*, item:object*, transform:object*, initial:boolean |
| `get_local_transform` | READ | control_rig:object*, item:object*, initial:boolean |
| `set_global_transform` | MODIFY | control_rig:object*, item:object*, transform:object*, initial:boolean |
| `get_global_transform` | READ | control_rig:object*, item:object*, initial:boolean |
| `add_control` | MODIFY | control_rig:object*, name:string*, parent:object, settings:object |
| `add_null` | MODIFY | control_rig:object*, name:string*, parent:object, transform:object |
| `add_bone` | MODIFY | control_rig:object*, name:string*, parent:object, transform:object |
| `add_element` | MODIFY | control_rig:object*, name:string*, element_type:string*, parent:object, transform:object |
| `get_all_controls` | READ | control_rig:object* |
| `get_all_nulls` | READ | control_rig:object* |
| `get_all_bones` | READ | control_rig:object* |
| `get_elements` | READ | control_rig:object*, element_type:string |
| `import_bones_from_asset` | MODIFY | control_rig:object*, skeletal_mesh:object* |
| `create` | MODIFY | path:string* |

## `animation_toolset.toolsets.sequencer.SequencerTools`

140 tools · 12 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `paste_folders` | MODIFY | paste_token:string*, sequence:object*, parent_folder:object |
| `copy_folders` | MODIFY | folders:array* |
| `paste_sections` | MODIFY | paste_token:string*, target_tracks:array*, paste_frame:integer |
| `copy_sections` | MODIFY | sections:array* |
| `paste_tracks` | MODIFY | paste_token:string*, sequence:object*, target_bindings:array*, parent_folder:object |
| `copy_tracks` | MODIFY | tracks:array* |
| `paste_bindings` | MODIFY | paste_token:string*, sequence:object*, parent_folder:object |
| `copy_bindings` | MODIFY | bindings:array* |
| `remove_binding_tag` | DESTRUCTIVE | sequence:object*, tag_name:string* |
| `untag_binding` | MODIFY | binding:object*, tag_name:string* |
| `tag_binding` | MODIFY | binding:object*, tag_name:string* |
| `get_binding_tags` | READ | binding:object* |
| `get_all_binding_tags` | READ | sequence:object* |
| `find_bindings_by_tag` | READ | sequence:object*, tag_name:string* |
| `find_binding_by_tag` | READ | sequence:object*, tag_name:string* |
| `get_section_post_roll_frames` | READ | section:object* |
| `set_section_post_roll_frames` | MODIFY | section:object*, frames:integer* |
| `get_section_pre_roll_frames` | READ | section:object* |
| `set_section_pre_roll_frames` | MODIFY | section:object*, frames:integer* |
| `set_section_animation` | MODIFY | section:object*, anim_sequence_path:string* |
| `set_byte_track_enum` | MODIFY | track:object*, enum_class_path:string* |
| `set_property_name_and_path` | MODIFY | track:object*, display_name:string*, property_path:string* |
| `get_section_to_key` | READ | track:object* |
| `get_binding_id` | READ | sequence:object*, binding:object* |
| `get_child_possessables` | READ | binding:object* |
| `bake_transform` | MODIFY | bindings:array* |
| `set_sequence_locked` | MODIFY | lock:boolean* |
| `is_sequence_locked` | READ | — |
| `set_track_filter_active` | MODIFY | name:string*, active:boolean* |
| `is_track_filter_active` | READ | name:string* |
| `get_track_filter_names` | READ | — |
| `fix_actor_references` | MODIFY | — |
| `rebind_component` | MODIFY | component_bindings:array*, component_name:string* |
| `remove_invalid_bindings` | DESTRUCTIVE | binding:object* |
| `remove_all_bindings` | DESTRUCTIVE | binding:object* |
| `remove_actors_from_binding` | DESTRUCTIVE | actors:array*, binding:object* |
| `replace_binding_with_actors` | DESTRUCTIVE | actors:array*, binding:object* |
| `add_actors_to_binding` | MODIFY | actors:array*, binding:object* |
| `add_event_repeater_section` | MODIFY | track:object* |
| `add_event_trigger_section` | MODIFY | track:object* |
| `get_sequence_lock_state` | READ | — |
| `get_sub_sequence_hierarchy` | READ | — |
| `focus_parent_sequence` | MODIFY | — |
| `focus_sub_sequence` | MODIFY | sub_section:object* |
| `get_folder_contents` | READ | folder:object* |
| `add_binding_to_folder` | MODIFY | folder:object*, binding:object* |
| `add_track_to_folder` | MODIFY | folder:object*, track:object* |
| `remove_root_folder` | DESTRUCTIVE | sequence:object*, folder:object* |
| `get_root_folders` | READ | sequence:object* |
| `add_root_folder` | MODIFY | sequence:object*, name:string* |
| `add_actors_by_name` | MODIFY | actor_names:array* |
| `set_selection_range` | MODIFY | start_frame:integer*, end_frame:integer* |
| `get_selection_range` | READ | — |
| `play_to` | MODIFY | frame:integer* |
| `is_camera_cut_locked` | READ | — |
| `select_folders` | MODIFY | folders:array* |
| `set_camera_lock` | MODIFY | lock:boolean* |
| `force_evaluate` | MODIFY | — |
| `empty_selection` | MODIFY | — |
| `select_bindings` | MODIFY | bindings:array* |
| `select_sections` | MODIFY | sections:array* |
| `select_tracks` | MODIFY | tracks:array* |
| `get_selected_folders` | READ | — |
| `get_selected_bindings` | READ | — |
| `get_selected_sections` | READ | — |
| `get_selected_tracks` | READ | — |
| `get_section_properties` | READ | section:object* |
| `get_section_completion_mode` | READ | section:object* |
| `set_section_completion_mode` | MODIFY | section:object*, completion_mode:string* |
| `get_section_blend_type` | READ | section:object* |
| `set_section_blend_type` | MODIFY | section:object*, blend_type:string* |
| `get_section_ease_out` | READ | section:object* |
| `get_section_ease_in` | READ | section:object* |
| `set_section_ease_out` | MODIFY | section:object*, duration:integer* |
| `set_section_ease_in` | MODIFY | section:object*, duration:integer* |
| `set_camera_cut_binding` | MODIFY | section:object*, camera_binding_id:string* |
| `set_section_end_bounded` | MODIFY | section:object*, bounded:boolean* |
| `set_section_start_bounded` | MODIFY | section:object*, bounded:boolean* |
| `has_section_end_frame` | READ | section:object* |
| `has_section_start_frame` | READ | section:object* |
| `get_section_range` | READ | section:object* |
| `set_section_range` | MODIFY | section:object*, start_frame:integer*, end_frame:integer* |
| `remove_section` | DESTRUCTIVE | track:object*, section:object* |
| `get_sections` | READ | track:object* |
| `add_section` | MODIFY | track:object* |
| `set_track_display_name` | MODIFY | track:object*, name:string* |
| `get_track_display_name` | READ | track:object* |
| `remove_track_from_sequence` | DESTRUCTIVE | sequence:object*, track:object* |
| `remove_track` | DESTRUCTIVE | binding:object*, track:object* |
| `find_tracks_by_type` | READ | binding:object*, track_type:object* |
| `get_tracks_on_sequence` | READ | sequence:object* |
| `get_tracks_on_binding` | READ | binding:object* |
| `add_track_to_sequence` | MODIFY | sequence:object*, track_type:object* |
| `add_track_to_binding` | MODIFY | binding:object*, track_type:object* |
| `get_bound_objects` | READ | binding:object* |
| `remove_binding` | DESTRUCTIVE | binding:object* |
| `set_binding_name` | MODIFY | binding:object*, name:string* |
| `get_binding_name` | READ | binding:object* |
| `find_binding_by_name` | READ | sequence:object*, name:string* |
| `get_bindings` | READ | sequence:object* |
| `create_camera` | MODIFY | spawnable:boolean |
| `add_spawnable_from_class` | MODIFY | sequence:object*, actor_class_path:string* |
| `add_spawnable_from_instance` | MODIFY | sequence:object*, obj:object* |
| `add_actors` | MODIFY | actors:array* |
| `set_playback_range_locked` | MODIFY | sequence:object*, locked:boolean* |
| `is_playback_range_locked` | READ | sequence:object* |
| `set_clock_source` | MODIFY | sequence:object*, clock_source:string* |
| `get_clock_source` | READ | sequence:object* |
| `set_evaluation_type` | MODIFY | sequence:object*, eval_type:string* |
| `get_evaluation_type` | READ | sequence:object* |
| `set_tick_resolution` | MODIFY | sequence:object*, numerator:integer*, denominator:integer |
| `get_tick_resolution` | READ | sequence:object* |
| `find_marked_frame_by_label` | READ | sequence:object*, label:string* |
| `delete_all_marked_frames` | DESTRUCTIVE | sequence:object* |
| `delete_marked_frame` | DESTRUCTIVE | sequence:object*, index:integer* |
| `get_marked_frames` | READ | sequence:object* |
| `add_marked_frame` | MODIFY | sequence:object*, frame:integer* |
| `get_work_range` | READ | sequence:object* |
| `set_work_range` | MODIFY | sequence:object*, start_seconds:number*, end_seconds:number* |
| `get_view_range` | READ | sequence:object* |
| `set_view_range` | MODIFY | sequence:object*, start_seconds:number*, end_seconds:number* |
| `set_playback_range` | MODIFY | sequence:object*, start_frame:integer*, end_frame:integer* |
| `get_playback_range` | READ | sequence:object* |
| `set_display_rate` | MODIFY | sequence:object*, numerator:integer*, denominator:integer |
| `get_display_rate` | READ | sequence:object* |
| `get_loop_mode` | READ | — |
| `set_loop_mode` | MODIFY | loop:boolean* |
| `get_playback_speed` | READ | — |
| `set_playback_speed` | MODIFY | speed:number* |
| `get_playhead_frame` | READ | — |
| `set_playhead_frame` | MODIFY | frame:integer* |
| `is_playing` | READ | — |
| `pause` | MODIFY | — |
| `play` | MODIFY | — |
| `refresh_sequence` | MODIFY | — |
| `close_sequence` | MODIFY | — |
| `open_sequence` | MODIFY | sequence:object* |
| `get_focused_sequence` | READ | — |
| `get_current_sequence` | READ | — |
| `create_level_sequence` | MODIFY | package_path:string*, asset_name:string* |

## `animation_toolset.toolsets.keyframing.SequencerKeyframingTools`

22 tools · 1 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `get_keys_by_index` | READ | section:object*, channel_name:string*, indices:array* |
| `bake_channel_keys` | MODIFY | section:object*, channel_name:string*, start_frame:integer*, end_frame:integer* |
| `is_curve_shown` | READ | channel:object* |
| `show_curve` | MODIFY | channel:object*, show:boolean* |
| `curve_editor_empty_selection` | MODIFY | — |
| `curve_editor_select_keys` | MODIFY | channel:object*, indices:array* |
| `get_curve_editor_selected_keys` | READ | channel:object* |
| `get_selected_key_channels` | READ | — |
| `is_curve_editor_open` | READ | — |
| `close_curve_editor` | MODIFY | — |
| `open_curve_editor` | MODIFY | — |
| `select_channels` | MODIFY | channels:array* |
| `get_selected_channels` | READ | — |
| `get_default_value` | READ | section:object*, channel_name:string* |
| `set_default_value` | MODIFY | section:object*, channel_name:string*, value:number* |
| `remove_key_at_frame` | DESTRUCTIVE | section:object*, channel_name:string*, frame:integer* |
| `get_keys` | READ | section:object*, channel_name:string* |
| `add_key_string` | MODIFY | section:object*, channel_name:string*, frame:integer*, value:string* |
| `add_key_integer` | MODIFY | section:object*, channel_name:string*, frame:integer*, value:integer* |
| `add_key_bool` | MODIFY | section:object*, channel_name:string*, frame:integer*, value:boolean* |
| `add_key_float` | MODIFY | section:object*, channel_name:string*, frame:integer*, value:number*, interpolation:string* |
| `get_channel_names` | READ | section:object* |

## `animation_toolset.toolsets.controlrig_sequencer.SequencerControlRigTools`

72 tools · 2 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `set_anim_mode_local_spaces` | MODIFY | enabled:boolean* |
| `get_anim_mode_local_spaces` | READ | — |
| `set_anim_mode_only_rig_sel` | MODIFY | only_rig:boolean* |
| `get_anim_mode_only_rig_sel` | READ | — |
| `set_anim_mode_hide_manips` | MODIFY | hide:boolean* |
| `get_anim_mode_hide_manips` | READ | — |
| `set_anim_mode_nulls` | MODIFY | enabled:boolean* |
| `get_anim_mode_nulls` | READ | — |
| `set_anim_mode_hierarchy` | MODIFY | enabled:boolean* |
| `get_anim_mode_hierarchy` | READ | — |
| `set_anim_mode_gizmo_scale` | MODIFY | scale:number* |
| `get_anim_mode_gizmo_scale` | READ | — |
| `get_transform` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `set_transform` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, location_x:number, location_y:number, location_z:number, rotation_pitch:number, rotation_yaw:number, rotation_roll:number, set_key:boolean |
| `get_controls_info` | READ | sequence:object*, control_rig_asset_path:string* |
| `get_control_rigs` | READ | sequence:object* |
| `find_or_create_track` | READ | sequence:object*, binding:object*, control_rig_asset_path:string*, is_layered:boolean |
| `import_fbx_to_rig` | MODIFY | sequence:object*, control_rig_asset_path:string*, import_file_path:string*, selected_controls:array* |
| `export_fbx_from_rig` | MODIFY | sequence:object*, control_rig_asset_path:string*, export_file_path:string*, ascii:boolean |
| `frame_selection` | MODIFY | — |
| `clear_selection` | MODIFY | — |
| `select_control` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, selected:boolean |
| `get_selected_controls` | READ | sequence:object*, control_rig_asset_path:string* |
| `zero_transforms` | MODIFY | selection_only:boolean, include_channels:boolean |
| `mirror_selected_controls` | MODIFY | — |
| `select_mirrored_controls` | MODIFY | — |
| `merge_anim_layers` | MODIFY | indices:array* |
| `reorder_anim_layers` | MODIFY | old_index:integer*, new_index:integer* |
| `duplicate_anim_layer` | MODIFY | index:integer* |
| `delete_anim_layer` | DESTRUCTIVE | index:integer* |
| `add_layer_from_selection` | MODIFY | — |
| `get_anim_layers` | READ | — |
| `snap_control_rig` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_names:array*, target_actor_name:string*, start_frame:integer*, end_frame:integer*, keep_offset:boolean, snap_position:boolean, snap_rotation:boolean, snap_scale:boolean |
| `blend_values_on_selected` | MODIFY | sequence:object*, operation:string*, blend_value:number* |
| `tween_control_rig` | MODIFY | sequence:object*, control_rig_asset_path:string*, tween_value:number* |
| `bake_space` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_names:array*, start_frame:integer*, end_frame:integer*, reduce_keys:boolean, tolerance:number |
| `delete_space` | DESTRUCTIVE | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `move_space` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, old_frame:integer*, new_frame:integer* |
| `set_space` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, space_type:string*, frame:integer*, space_target:string* |
| `is_fk_control_rig` | READ | sequence:object*, control_rig_asset_path:string* |
| `set_priority_order` | MODIFY | sequence:object*, control_rig_asset_path:string*, order:integer* |
| `get_priority_order` | READ | sequence:object*, control_rig_asset_path:string* |
| `set_layered_mode` | MODIFY | sequence:object*, control_rig_asset_path:string*, is_layered:boolean* |
| `is_layered_control_rig` | READ | sequence:object*, control_rig_asset_path:string* |
| `hide_all_controls` | MODIFY | section:object* |
| `show_all_controls` | MODIFY | section:object* |
| `set_controls_mask` | MODIFY | section:object*, control_names:array*, visible:boolean* |
| `get_controls_mask` | READ | section:object*, control_name:string* |
| `collapse_anim_layers` | MODIFY | sequence:object*, control_rig_asset_path:string*, reduce_keys:boolean, tolerance:number |
| `load_anim_into_rig` | MODIFY | cr_section:object*, anim_sequence_path:string*, start_frame:integer, reset_controls:boolean, key_reduce:boolean, tolerance:number |
| `bake_to_control_rig` | MODIFY | sequence:object*, binding:object*, control_rig_asset_path:string*, reduce_keys:boolean, tolerance:number, reset_controls:boolean |
| `key_controls_at_frames` | MODIFY | section:object*, control_names:array*, frames:array* |
| `key_controls` | MODIFY | section:object*, control_names:array* |
| `get_actor_transform_at_frame` | READ | sequence:object*, actor_name:string*, frame:integer* |
| `set_world_transform` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, location_x:number, location_y:number, location_z:number, rotation_pitch:number, rotation_yaw:number, rotation_roll:number, set_key:boolean |
| `get_world_transform` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `set_euler_transform` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, location_x:number, location_y:number, location_z:number, rotation_pitch:number, rotation_yaw:number, rotation_roll:number, scale_x:number, scale_y:number, scale_z:number, set_key:boolean |
| `get_euler_transform` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `set_scale` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, x:number, y:number, z:number, set_key:boolean |
| `get_scale` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `set_rotator` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, pitch:number, yaw:number, roll:number, set_key:boolean |
| `get_rotator` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `set_position` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, x:number, y:number, z:number, set_key:boolean |
| `get_position` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `set_vector2d` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, x:number, y:number, set_key:boolean |
| `get_vector2d` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `set_int` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, value:integer*, set_key:boolean |
| `get_int` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `set_bool` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, value:boolean*, set_key:boolean |
| `get_bool` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |
| `set_float` | MODIFY | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer*, value:number*, set_key:boolean |
| `get_float` | READ | sequence:object*, control_rig_asset_path:string*, control_name:string*, frame:integer* |

## `animation_toolset.toolsets.outliner.SequencerOutlinerTools`

18 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `get_sections_for_nodes` | READ | nodes:array* |
| `get_pinned_nodes` | READ | — |
| `set_node_pinned` | MODIFY | nodes:array*, pinned:boolean* |
| `get_locked_nodes` | READ | — |
| `set_node_locked` | MODIFY | nodes:array*, locked:boolean* |
| `get_deactivated_nodes` | READ | — |
| `set_node_deactivated` | MODIFY | nodes:array*, deactivated:boolean* |
| `get_soloed_nodes` | READ | — |
| `get_muted_nodes` | READ | — |
| `set_node_solo` | MODIFY | nodes:array*, soloed:boolean* |
| `set_node_muted` | MODIFY | nodes:array*, muted:boolean* |
| `is_node_expanded` | READ | node:object* |
| `set_node_expanded` | MODIFY | nodes:array*, expanded:boolean* |
| `get_node_label` | READ | node:object* |
| `set_outliner_selection` | MODIFY | nodes:array* |
| `get_outliner_selection` | READ | — |
| `get_outliner_children` | READ | node:object*, type_filter:string |
| `get_outliner_tree` | READ | — |

## `animation_toolset.toolsets.conditions.SequencerConditionTools`

9 tools · 3 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `clear_track_row_condition` | DESTRUCTIVE | track:object*, row_index:integer* |
| `set_track_row_condition` | MODIFY | track:object*, row_index:integer*, condition_class:string* |
| `get_track_row_condition` | READ | track:object*, row_index:integer* |
| `clear_track_condition` | DESTRUCTIVE | track:object* |
| `set_track_condition` | MODIFY | track:object*, condition_class:string* |
| `get_track_condition` | READ | track:object* |
| `clear_section_condition` | DESTRUCTIVE | section:object* |
| `set_section_condition` | MODIFY | section:object*, condition_class:string* |
| `get_section_condition` | READ | section:object* |

## `animation_toolset.toolsets.custom_bindings.SequencerCustomBindingTools`

8 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `save_default_spawnable_state` | MODIFY | binding:object* |
| `change_actor_template_class` | MODIFY | binding:object*, actor_class:string* |
| `get_custom_bindings_of_type` | READ | binding_type_class:string* |
| `get_custom_binding_objects` | READ | binding:object* |
| `get_custom_binding_type` | READ | binding:object* |
| `convert_to_custom_binding` | MODIFY | binding:object*, binding_type_class:string* |
| `convert_to_possessable` | MODIFY | binding:object* |
| `convert_to_spawnable` | MODIFY | binding:object* |

## `animation_toolset.toolsets.import_export.SequencerImportExportTools`

6 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `get_linked_level_sequence` | READ | anim_sequence:object* |
| `get_linked_anim_sequences` | READ | sequence:object* |
| `link_anim_sequence` | MODIFY | sequence:object*, anim_sequence:object*, binding:object* |
| `export_anim_sequence` | MODIFY | world:object*, sequence:object*, anim_sequence:object*, binding:object*, create_link:boolean |
| `import_fbx` | MODIFY | world:object*, sequence:object*, bindings:array*, import_settings:object*, fbx_file_path:string* |
| `export_fbx` | MODIFY | world:object*, sequence:object*, bindings:array*, fbx_file_path:string*, override_options:object |

## `aimodule_toolset.toolsets.behavior_tree.BehaviorTreeTools`

7 tools · 0 destructive

| Tool | Class | Arguments |
| --- | --- | --- |
| `get_subtree` | READ | node:object* |
| `get_children` | READ | composite:object* |
| `get_node_depths` | READ | behavior_tree:object* |
| `get_node_depth` | READ | behavior_tree:object*, node_index:integer* |
| `list_nodes` | READ | behavior_tree:object* |
| `get_root_decorators` | READ | behavior_tree:object* |
| `get_blackboard` | READ | behavior_tree:object* |
