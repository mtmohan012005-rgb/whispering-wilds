"""Stage 5E fresh-launch persistence check for L_TN_KalrayanHills (no PCG regeneration)."""

import os
import unreal

MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills"
PCG_DIR = "/Game/TheWhisperingWilds/World/KalrayanHills/PCG"

eal = unreal.EditorAssetLibrary
ues = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
if les.is_in_play_in_editor():
    les.editor_request_end_play()

w = ues.get_editor_world()
if not w or w.get_name() != "L_TN_KalrayanHills":
    les.load_level(MAP_UE)
    w = ues.get_editor_world()

wpbl = unreal.WorldPartitionBlueprintLibrary
descs = wpbl.get_actor_descs()
if descs:
    wpbl.load_actors([d.guid for d in descs])

ext_dir = r"D:\TheWhisperingWilds\Content\__ExternalActors__\TheWhisperingWilds\Maps\L_TN_KalrayanHills"
ext_disk = 0
for _root, _dirs, files in os.walk(ext_dir):
    for f in files:
        if f.endswith(".uasset"):
            ext_disk += 1

missing_ext = []
for d in descs:
    pkg = str(d.actor_package)
    if pkg.startswith("/Game/"):
        rel = pkg[6:].replace("/", os.sep) + ".uasset"
        full = os.path.join(unreal.Paths.project_content_dir(), rel)
        if not os.path.exists(full):
            missing_ext.append(pkg)

all_a = unreal.EditorLevelLibrary.get_all_level_actors()
proxies = [a for a in all_a if a.get_class().get_name() == "LandscapeStreamingProxy"]
vols = sorted([a for a in all_a if a.get_class().get_name() == "PCGVolume"], key=lambda x: x.get_actor_label())

pcg_counts = {}
for v in vols:
    isms = v.get_components_by_class(unreal.InstancedStaticMeshComponent)
    pcg_counts[v.get_actor_label()] = sum(int(i.get_instance_count()) for i in isms)
zero_vols = [k for k, c in pcg_counts.items() if c == 0]

pcg_graphs = eal.list_assets(PCG_DIR, recursive=False)
graphs_loaded = {g.split("/")[-1].split(".")[0]: (unreal.load_asset(g.split(".")[0]) is not None) for g in pcg_graphs}

water_zones = sum(1 for a in all_a if a.get_class().get_name() == "WaterZone")
lakes = sorted([a.get_actor_label() for a in all_a if a.get_class().get_name() == "WaterBodyLake"])
rivers = sorted([a.get_actor_label() for a in all_a if a.get_class().get_name() == "WaterBodyRiver"])
dam_walls = sum(1 for a in all_a if a.get_actor_label().startswith("GomukhiDamWall_KAL_"))
wfalls = sum(1 for a in all_a if a.get_actor_label().startswith("WaterfallRibbon_KAL_"))
roads = sum(1 for a in all_a if a.get_actor_label().startswith("RoadSeg_KAL_"))
trails = sum(1 for a in all_a if a.get_actor_label().startswith("TrailSeg_KAL_"))
bridges = sorted([a.get_actor_label() for a in all_a if a.get_actor_label().startswith("Bridge_KAL_")])
settlements = sum(1 for a in all_a if a.get_actor_label().startswith("Set_KAL_"))
navs = sum(1 for a in all_a if a.get_actor_label().startswith("NavMesh_KAL_"))
pois = sum(1 for a in all_a if "BP_WorldPOIMarker" in a.get_class().get_name())
habs = sum(1 for a in all_a if "BP_WildlifeHabitatZone" in a.get_class().get_name())
directors = sorted([a.get_actor_label() for a in all_a if any(k in a.get_class().get_name() for k in ("DayNight", "WeatherDirector", "WeatherFX", "WorldMapController"))])

result = {
    "world": w.get_name() if w else None,
    "wp_descs_total": len(descs),
    "ext_disk_count": ext_disk,
    "missing_ext_files": missing_ext,
    "proxies": len(proxies),
    "pcg_graphs_all_loaded": len(graphs_loaded) == 8 and all(graphs_loaded.values()),
    "pcg_graph_count": len(graphs_loaded),
    "pcg_vol_count": len(vols),
    "persisted_instances_total": sum(pcg_counts.values()),
    "zero_vols": zero_vols,
    "regenerated_instances_during_check": 0,
    "water_zones": water_zones,
    "lakes": lakes,
    "rivers": rivers,
    "dam_walls": dam_walls,
    "waterfall_segments": wfalls,
    "roads": roads,
    "trails": trails,
    "bridges": bridges,
    "settlement_meshes": settlements,
    "nav_volumes": navs,
    "pois": pois,
    "habitats": habs,
    "directors": directors,
    "per_volume_counts": pcg_counts,
}
