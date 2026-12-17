import unreal

wpbl = unreal.WorldPartitionBlueprintLibrary
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}

# Check all descriptors for SplineMeshActors, Env_*, Amb_*, Landscape*
descs = wpbl.get_actor_descs()
load_guids = []
for d in descs:
    cls_str = str(d.native_class)
    lbl = str(d.label)
    if "SplineMeshActor" in cls_str or any(lbl.startswith(k) for k in ("Env_", "Amb_", "Landscape", "WaterZone", "WaterBody", "PCG_", "Outpost_", "Hamlet_")):
        load_guids.append(d.guid)

if load_guids:
    wpbl.load_actors(load_guids)

all_acts = unreal.EditorLevelLibrary.get_all_level_actors()
by_lbl = {a.get_actor_label(): a for a in all_acts}

touched = set()
report = {}

# 1. Inspect Landscape & Landscape_WaterBrushManager Data Layers -> match WaterBrushManager to Landscape!
land = by_lbl.get("Landscape")
wbm = by_lbl.get("Landscape_WaterBrushManager")
if land and wbm:
    l_dls = [x.get_name() for x in land.get_editor_property("data_layer_assets")]
    w_dls = [x.get_name() for x in wbm.get_editor_property("data_layer_assets")]
    report["before_land_wbm"] = {"Landscape": l_dls, "WaterBrushManager": w_dls}
    if l_dls != w_dls:
        wbm.modify()
        for dn in w_dls:
            if dn in dl_map:
                dle.remove_actor_from_data_layer(wbm, dl_map[dn])
        for dn in l_dls:
            if dn in dl_map:
                dle.add_actor_to_data_layer(wbm, dl_map[dn])
        touched.add(wbm.get_outermost())
    report["after_land_wbm"] = {
        "Landscape": [x.get_name() for x in land.get_editor_property("data_layer_assets")],
        "WaterBrushManager": [x.get_name() for x in wbm.get_editor_property("data_layer_assets")],
    }

# 2. Match Env_Weather + Amb_WG_MountainWind + Amb_WG_SholaForest Runtime Data Layers cleanly!
# Keep Env_Weather & its controlled ambient audio in DL_Sky (or identical DL set)
ew = by_lbl.get("Env_Weather")
amw = by_lbl.get("Amb_WG_MountainWind")
ams = by_lbl.get("Amb_WG_SholaForest")
if ew:
    ew_dls = [x.get_name() for x in ew.get_editor_property("data_layer_assets")]
    report["before_weather_amb"] = {
        "Env_Weather": ew_dls,
        "Amb_WG_MountainWind": [x.get_name() for x in amw.get_editor_property("data_layer_assets")] if amw else None,
        "Amb_WG_SholaForest": [x.get_name() for x in ams.get_editor_property("data_layer_assets")] if ams else None,
    }
    # Give global weather-controlled audio the exact same data layers as Env_Weather
    for amb in (amw, ams):
        if amb:
            cur = [x.get_name() for x in amb.get_editor_property("data_layer_assets")]
            if set(cur) != set(ew_dls):
                amb.modify()
                for dn in cur:
                    if dn not in ew_dls and dn in dl_map:
                        dle.remove_actor_from_data_layer(amb, dl_map[dn])
                for dn in ew_dls:
                    if dn not in cur and dn in dl_map:
                        dle.add_actor_to_data_layer(amb, dl_map[dn])
                touched.add(amb.get_outermost())

# 3. Also check if ANY other actor referenced by Env_DayNight or Env_Weather has mismatched sp or data layers!
dn = by_lbl.get("Env_DayNight")
if dn and ew:
    for prop in ("SunLight", "MoonLight", "SkyLight", "SkyAtmosphere", "HeightFog", "VolCloud", "WindAudio", "ForestAudio"):
        for holder_name, holder in (("Env_DayNight", dn), ("Env_Weather", ew)):
            try:
                ref = holder.get_editor_property(prop)
                if ref and isinstance(ref, unreal.Actor):
                    rdls = [x.get_name() for x in ref.get_editor_property("data_layer_assets")]
                    hdls = [x.get_name() for x in holder.get_editor_property("data_layer_assets")]
                    if set(rdls) != set(hdls) or ref.get_editor_property("is_spatially_loaded"):
                        report[f"mismatch_{holder_name}.{prop}"] = (ref.get_actor_label(), ref.get_editor_property("is_spatially_loaded"), rdls, hdls)
            except Exception:
                pass

# 4. Disable HLOD generation on SplineMeshActors so HLOD Instancing warnings clear cleanly
sma_fixed = 0
for a in all_acts:
    if a.get_class().get_name() == "SplineMeshActor":
        if a.get_editor_property("enable_auto_lod_generation"):
            a.modify()
            a.set_editor_property("enable_auto_lod_generation", False)
            touched.add(a.get_outermost())
            sma_fixed += 1

saved = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False) if touched else True
result = {"report": report, "sma_hlod_disabled": sma_fixed, "touched": len(touched), "saved": saved}
