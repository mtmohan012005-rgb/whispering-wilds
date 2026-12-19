"""Stage 5C fresh-launch persistence audit for L_TN_KolliHills (strictly read-only; zero PCG regeneration)."""

import os
import unreal

eal = unreal.EditorAssetLibrary
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

w = ues.get_editor_world()
wpbl = unreal.WorldPartitionBlueprintLibrary
descs = list(wpbl.get_actor_descs())
if descs:
    wpbl.load_actors([d.guid for d in descs])

actors = list(unreal.EditorLevelLibrary.get_all_level_actors())

# Account for all 2,554 World Partition actor descriptors (loaded vs HLOD/unloaded classes)
unloaded_classes = {}
loaded_guids = set()
for a in actors:
    try:
        loaded_guids.add(str(a.get_actor_guid()))
    except Exception:
        pass
for d in descs:
    gstr = str(d.guid)
    if gstr not in loaded_guids:
        cn = str(d.class_).split(".")[-1] if hasattr(d, "class_") else str(getattr(d, "native_class", "Unknown"))
        unloaded_classes[cn] = unloaded_classes.get(cn, 0) + 1

# Verify all 9 PCG graphs load cleanly
pcg_dir = "/Game/TheWhisperingWilds/World/KolliHills/PCG"
graph_names = [
    "PCG_KHL_LowerDryScrub",
    "PCG_KHL_DeciduousForest",
    "PCG_KHL_EvergreenRavine",
    "PCG_KHL_UpperShola",
    "PCG_KHL_MountainGrass",
    "PCG_KHL_CoffeeShade",
    "PCG_KHL_AgriJackfruit",
    "PCG_KHL_RockyRidges",
    "PCG_KHL_Riverbank",
]
pcg_graphs_loaded = {g: bool(unreal.load_asset(f"{pcg_dir}/{g}")) for g in graph_names}

# Verify all 15 PCGVolumes & persisted ISM instances WITHOUT calling generate_local()
pcg_vols = sorted(
    [a for a in actors if a.get_class().get_name() == "PCGVolume" and a.get_actor_label().startswith("PCG_KHL_")],
    key=lambda a: a.get_actor_label(),
)
persisted_ism_by_vol = {}
tot_persisted = 0
for pv in pcg_vols:
    c = sum(int(i.get_instance_count()) for i in pv.get_components_by_class(unreal.InstancedStaticMeshComponent))
    persisted_ism_by_vol[pv.get_actor_label()] = c
    tot_persisted += c

# Check world subsystems: water, roads, bridges, settlements, sky, weather, audio, navigation, POIs, habitats
prefixes = {
    "Landscape": sum(1 for a in actors if a.get_class().get_name() == "Landscape"),
    "LandscapeStreamingProxy": sum(1 for a in actors if a.get_class().get_name() == "LandscapeStreamingProxy"),
    "WaterZone": sum(1 for a in actors if a.get_actor_label().startswith("WaterZone_KHL")),
    "WaterBodyLake": sum(1 for a in actors if a.get_actor_label().startswith("WaterBodyLake_KHL_")),
    "WaterBodyRiver": sum(1 for a in actors if a.get_actor_label().startswith("WaterBodyRiver_KHL_")),
    "Waterfall": sum(1 for a in actors if a.get_actor_label().startswith("Waterfall")),
    "RoadSeg_KHL_": sum(1 for a in actors if a.get_actor_label().startswith("RoadSeg_KHL_")),
    "TrailSeg_KHL_": sum(1 for a in actors if a.get_actor_label().startswith("TrailSeg_KHL_")),
    "Bridge_KHL_": sum(1 for a in actors if a.get_actor_label().startswith("Bridge_KHL_")),
    "ClearZone_KHL_": sum(1 for a in actors if a.get_actor_label().startswith("ClearZone_KHL_")),
    "Set_KHL_": sum(1 for a in actors if a.get_actor_label().startswith("Set_KHL_")),
    "Lantern_KHL_": sum(1 for a in actors if a.get_actor_label().startswith("Lantern_KHL_")),
    "Signpost_Milestone_Cairn": sum(
        1 for a in actors if a.get_actor_label().startswith(("Signpost_KHL_", "Milestone_KHL_", "HairpinPost_KHL_", "Cairn_KHL_"))
    ),
    "NavMesh_KHL_": sum(1 for a in actors if a.get_actor_label().startswith("NavMesh_KHL_")),
    "POI_KHL_": sum(1 for a in actors if a.get_actor_label().startswith("POI_KHL_")),
    "HAB_KHL_": sum(1 for a in actors if a.get_actor_label().startswith("HAB_KHL_")),
    "Sky_LightAtmosphereCloudFogMoonDome": sum(
        1
        for a in actors
        if a.get_class().get_name()
        in ("DirectionalLight", "SkyLight", "SkyAtmosphere", "VolumetricCloud", "ExponentialHeightFog")
        or a.get_actor_label() in ("SM_WG_NightSkyDome", "PPV_KolliHills_Exposure")
    ),
    "Env_DirectorsAndFX": sum(1 for a in actors if a.get_actor_label() in ("Env_DayNight", "Env_Weather", "Env_WeatherFX_KHL")),
    "WorldMapController": sum(1 for a in actors if a.get_actor_label() == "WorldMapController"),
    "AmbientSound_KHL": sum(1 for a in actors if a.get_actor_label().startswith(("Amb_KHL_", "Waterfall"))),
}

# Check external actor files referenced by loaded actors exist on disk
ext_dir = os.path.join(unreal.Paths.project_content_dir(), "__ExternalActors__", "TheWhisperingWilds", "Maps", "L_TN_KolliHills")
ext_disk_files = []
for root_d, _dirs, files in os.walk(ext_dir):
    for fn in files:
        if fn.endswith(".uasset"):
            ext_disk_files.append(fn)

missing_ext = []
for a in actors:
    pkg = a.get_outermost().get_name()
    if "__ExternalActors__" in pkg:
        rel = pkg[6:] + ".uasset"
        if not os.path.exists(os.path.join(unreal.Paths.project_content_dir(), rel)):
            missing_ext.append(pkg)

dirty_maps = len(list(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()))
dirty_content = len(list(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()))
dls = sorted([d.get_asset().get_name() for d in dle.get_all_data_layers() if d.get_asset()])

result = {
    "world": w.get_path_name() if w else None,
    "wp_descs_total": len(descs),
    "loaded_actors": len(actors),
    "unloaded_desc_delta": len(descs) - len(actors),
    "unloaded_desc_classes": unloaded_classes,
    "ext_disk_count": len(ext_disk_files),
    "missing_ext_files": missing_ext,
    "pcg_graphs_all_loaded": all(pcg_graphs_loaded.values()),
    "pcg_graphs_loaded": pcg_graphs_loaded,
    "pcg_vol_count": len(pcg_vols),
    "persisted_instances_total": tot_persisted,
    "regenerated_instances_during_check": 0,
    "zero_vols": [k for k, v in persisted_ism_by_vol.items() if v == 0],
    "persisted_ism_by_vol": persisted_ism_by_vol,
    "data_layers": dls,
    "prefixes": prefixes,
    "dirty_after_read": (dirty_maps, dirty_content),
}
