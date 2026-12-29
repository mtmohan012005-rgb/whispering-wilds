import unreal

eal = unreal.EditorAssetLibrary
wpb = unreal.WorldPartitionBlueprintLibrary
eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
w = unreal.EditorLevelLibrary.get_editor_world()

# 1. Map sky/env actors
descs = [str(d.label) for d in wpb.get_actor_descs()]
sky_like = [n for n in descs if any(k in n for k in ("Light", "Cloud", "Fog", "Sky", "Env_", "Moon", "Night", "PPV_", "WorldMap", "Weather", "DayNight"))]

# 2. DA_Region_Agasthyamalai & DA_WorldRegionRegistry
da = eal.load_asset("/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai")
reg = eal.load_asset("/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry")
da_info = {}
if da:
    for p in ("RegionId", "DisplayName", "DisplayNameTa", "TruthClassification", "ImplementationStatus", "WorldLevelPath", "ExtentKm", "ElevationMinM", "ElevationMaxM", "ReferenceLat", "ReferenceLon"):
        try:
            da_info[p] = str(da.get_editor_property(p))
        except Exception:
            pass
reg_csv = str(reg.get_editor_property("RegionIdsCsv")) if reg else None

# 3. WBP_WorldMap widgets & functions
wbp = eal.load_asset("/Game/TheWhisperingWilds/UI/WBP_WorldMap")
wt = unreal.find_object(wbp, "WidgetTree") if wbp else None
bel = unreal.BlueprintEditorLibrary
funcs = [g.get_name() for g in (getattr(wbp, "function_graphs", []) or [])] if wbp else []
atlases = []
if wt:
    for nm in ("IMG_AnamalaiAtlas", "IMG_KolliAtlas", "IMG_PachaimalaiAtlas", "IMG_KalrayanAtlas", "IMG_JavadiAtlas", "IMG_ShevaroyAtlas", "IMG_AgasthyamalaiAtlas", "Map_Frame", "PIN_PlayerMarker", "TXT_RegionStatus", "BTN_FastTravelLocked"):
        if unreal.find_object(wt, nm):
            atlases.append(nm)

# 4. Also check WBP_WorldMap Map_Frame anchors & offsets so our Agasthyamalai pin placement matches 100%!
mf = unreal.find_object(wt, "Map_Frame") if wt else None
mf_info = None
if mf and mf.slot and isinstance(mf.slot, unreal.CanvasPanelSlot):
    a = mf.slot.get_anchors()
    o = mf.slot.get_offsets()
    mf_info = {"min": [a.minimum.x, a.minimum.y], "max": [a.maximum.x, a.maximum.y], "off": [o.left, o.top, o.right, o.bottom]}

result = {
    "world": w.get_name() if w else None,
    "actor_descs_count": len(descs),
    "data_layers": len(unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem).get_all_data_layers()),
    "sky_like_descs": sky_like,
    "da_region_agy": da_info,
    "registry_csv": reg_csv,
    "wbp_funcs": funcs,
    "wbp_key_widgets": atlases,
    "map_frame": mf_info,
    "anm_audio": {
        "forest_wind": bool(eal.load_asset("/Game/TheWhisperingWilds/World/Anamalai/Audio/Amb_ANM_ForestWind")),
        "rainforest_chorus": bool(eal.load_asset("/Game/TheWhisperingWilds/World/Anamalai/Audio/Amb_ANM_RainforestChorus")),
    },
}
