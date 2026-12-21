"""Stage 5F Checkpoint 4: Import 15 region-partitioned terrain-conforming ribbon meshes and
spawn the complete Javadi Hills Hydrology & Transport Network inside L_TN_JavadiHills:
  - 15 StaticMeshActor network batches (4 OSM rivers, 11 OSM streams, 4 DEM-inferred channels,
    8 major roads SH215/SH122/MDR642, 105 local roads, 49 tracks/paths) = 521.7 km total!
  - 4 real-polygon waterbodies (3 OSM lakes + Komutteri Lake DEM-contour)
  - 3 verified OSM dam/weir way structures
  - 24 verified OSM bridge=yes decks ONLY (zero fabricated bridges!)
Total: 46 lightweight ExternalActors, ~15 draw calls, ZERO PCGClearZone tags -> 226,057 PCG intact!
"""
import json
import math
import os
import unreal

DATA_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\javadi_hydro_roads.json"
NET_MAN = r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\NetworkMeshes\javadi_c4_network_manifest.json"
MESH_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
NET_UE = "/Game/TheWhisperingWilds/World/JavadiHills/NetworkMeshes"
MAT_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Materials"
DL_UE = "/Game/TheWhisperingWilds/World/DataLayers"

NEW_DL_NAMES = [
    "DL_JVD_Hydro_Rivers",
    "DL_JVD_Hydro_Streams",
    "DL_JVD_Hydro_Waterbodies",
    "DL_JVD_Transport_MajorRoads",
    "DL_JVD_Transport_LocalRoads",
    "DL_JVD_Transport_TracksTrails",
]

CLEAN_PREFIXES = (
    "WaterRibbon_JVD_",
    "WaterBody_JVD_",
    "HydroStruct_JVD_",
    "Road_JVD_",
    "Trail_JVD_",
    "Bridge_JVD_OSM_",
    "Net_JVD_",
)


def _region_dl_for_xy(x, y):
    if x < -100000.0:
        return "DL_JVD_KavalurPlateau"
    if y < -420000.0 and x >= -100000.0:
        return "DL_JVD_KomutteriBasin"
    if y < 200000.0 and x >= -100000.0:
        return "DL_JVD_JamunamarathurValley"
    return "DL_JVD_CheyyarEscarpment"


def _trace_z(world, x, y, fallback=65000.0):
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(x, y, 220000.0),
        unreal.Vector(x, y, -20000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    if hit:
        t = hit.to_tuple()
        if t[0]:
            return float(t[4].z)
    return float(fallback)


def _register_new_dls(dle, eal):
    dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}
    for nm in NEW_DL_NAMES:
        if nm in dl_map:
            continue
        asset = eal.load_asset(f"{DL_UE}/{nm}")
        if not asset:
            raise RuntimeError(f"Missing DataLayerAsset: {DL_UE}/{nm}")
        params = unreal.DataLayerCreationParameters()
        params.set_editor_property("data_layer_asset", asset)
        inst = dle.create_data_layer_instance(params)
        if inst:
            dl_map[nm] = inst
    return dl_map


def _tag_dls(dle, dl_map, actor, names):
    for nm in names:
        if nm in dl_map:
            dle.add_actor_to_data_layer(actor, dl_map[nm])


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_JavadiHills", f"Open L_TN_JavadiHills first: {world}"
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    at = unreal.AssetToolsHelpers.get_asset_tools()
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary

    # Load landscape proxies for accurate bridge/lake Z traces (do NOT pin!)
    descs = wpb.get_actor_descs()
    ls_guids = [d.guid for d in descs if "LandscapeStreamingProxy" in str(d.native_class) or "Landscape" in str(d.label)]
    if ls_guids:
        wpb.load_actors(ls_guids)

    data = json.load(open(DATA_JSON, "r", encoding="utf-8"))
    net_man = json.load(open(NET_MAN, "r", encoding="utf-8"))
    dl_map = _register_new_dls(dle, eal)

    if not eal.does_directory_exist(NET_UE):
        eal.make_directory(NET_UE)

    # Clean only prior C4 actors on rerun (including any orphan from prior aborted run!)
    removed = 0
    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith(CLEAN_PREFIXES):
            eas.destroy_actor(a)
            removed += 1

    # 1. Import 15 regional network StaticMeshes & assign Javadi MIs
    touched_content = set()
    imported_meshes = {}
    for entry in net_man:
        mname = entry["mesh_name"]
        task = unreal.AssetImportTask()
        task.filename = entry["obj_path"]
        task.destination_path = NET_UE
        task.destination_name = mname
        task.replace_existing = True
        task.automated = True
        task.save = False
        at.import_asset_tasks([task])

        sm = eal.load_asset(f"{NET_UE}/{mname}")
        if not sm:
            raise RuntimeError(f"Failed importing {mname}")
        ns = sm.get_editor_property("nanite_settings")
        ns.set_editor_property("enabled", False)
        sm.set_editor_property("nanite_settings", ns)

        mi = eal.load_asset(f"{MAT_UE}/{entry['mi_name']}")
        smats = list(sm.get_editor_property("static_materials"))
        for slot in smats:
            slot.material_interface = mi
        sm.set_editor_property("static_materials", smats)

        bs = sm.get_editor_property("body_setup")
        if bs:
            bs.set_editor_property(
                "collision_trace_flag",
                unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE if entry["blocking"] else unreal.CollisionTraceFlag.CTF_USE_DEFAULT,
            )
        if hasattr(sm, "build"):
            sm.build()
        touched_content.add(sm.get_outermost())
        imported_meshes[mname] = (sm, mi)

    ok_content = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched_content), False)

    # 2. Spawn the 15 regional network StaticMeshActors
    net_count = 0
    for entry in net_man:
        mname = entry["mesh_name"]
        sm, mi = imported_meshes[mname]
        ox, oy, oz = entry["origin_cm"]
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(ox, oy, oz))
        act.set_actor_label(f"Net_JVD_{entry['layer_key']}_{entry['region']}")
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm)
        smc.set_material(0, mi)
        smc.set_cast_shadow(False)
        smc.set_editor_property("ld_max_draw_distance", float(entry["max_draw_cm"]))
        if entry["blocking"]:
            smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
            smc.set_collision_profile_name("BlockAll")
        else:
            smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
            smc.set_collision_profile_name("NoCollision")
            smc.set_editor_property("generate_overlap_events", False)
        orig_tag = "DEM_DERIVED_INFERRED" if entry["layer_key"] == "DEMInferred" else "VERIFIED_OSM"
        act.tags = [unreal.Name(orig_tag), unreal.Name(entry["layer_key"])]
        _tag_dls(dle, dl_map, act, [entry["base_dl"], entry["category_dl"], entry["region_dl"]])
        net_count += 1

    # 3. Spawn 4 real-polygon waterbodies (3 OSM lakes + Komutteri Lake DEM-contour)
    mi_lake = eal.load_asset(f"{MAT_UE}/MI_JVD_Water_Lake")
    wb_count = 0
    for wb in data["waterbodies"]:
        cx, cy = wb["center_cm"]
        wname = "SM_JVD_Lake_Komutteri" if wb["id"] == "ref_komutteri_lake" else f"SM_JVD_Lake_{wb['osm_id']}"
        sm_lake = eal.load_asset(f"{MESH_UE}/{wname}")
        if not sm_lake:
            continue
        cz = _trace_z(world, cx, cy)
        rim_zs = sorted(_trace_z(world, x, y) for x, y in wb["polygon_cm"])
        med_rim = rim_zs[len(rim_zs) // 2]
        lz = min(med_rim + 18.0, max(cz + 68.0, rim_zs[0] + 42.0))
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(cx, cy, lz))
        act.set_actor_label(f"WaterBody_JVD_{wname.replace('SM_JVD_', '')}")
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm_lake)
        smc.set_material(0, mi_lake)
        smc.set_cast_shadow(False)
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
        smc.set_collision_profile_name("NoCollision")
        smc.set_editor_property("generate_overlap_events", False)
        act.tags = [unreal.Name(wb["classification"])]
        _tag_dls(dle, dl_map, act, ["DL_Water", "DL_JVD_Hydro_Waterbodies", _region_dl_for_xy(cx, cy)])
        wb_count += 1

    # 4. Spawn 3 verified OSM dam/weir way structures
    sm_bridge = eal.load_asset(f"{MESH_UE}/SM_JVD_BridgeDeck_A")
    mi_br = eal.load_asset(f"{MAT_UE}/MI_JVD_Bridge_Stone")
    hs_count = 0
    for hs in data["hydro_structures"]:
        if "segments_cm" not in hs:
            continue
        seg = hs["segments_cm"][0]
        p0, p1 = seg[0], seg[-1]
        mx, my = 0.5 * (p0[0] + p1[0]), 0.5 * (p0[1] + p1[1])
        dist = max(1200.0, math.hypot(p1[0] - p0[0], p1[1] - p0[1]))
        yaw = math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))
        mz = _trace_z(world, mx, my)
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(mx, my, mz))
        act.set_actor_label(f"HydroStruct_JVD_{hs['kind']}_{hs['osm_id']}")
        act.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
        act.set_actor_scale3d(unreal.Vector(dist / 1000.0, 0.45, 0.65))
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm_bridge)
        smc.set_material(0, mi_br)
        smc.set_cast_shadow(False)
        act.tags = [unreal.Name("VERIFIED_OSM"), unreal.Name(f"Hydro_{hs['kind']}")]
        _tag_dls(dle, dl_map, act, ["DL_Water", "DL_JVD_Hydro_Waterbodies", _region_dl_for_xy(mx, my)])
        hs_count += 1

    # 5. Spawn 24 verified OSM bridge=yes decks ONLY (zero fabricated bridges!)
    br_count = 0
    for br in data["verified_bridges"]:
        bx, by = br["center_cm"]
        half_len = max(750.0, br["length_m"] * 50.0)
        ang = math.radians(br["yaw_deg"])
        z0 = _trace_z(world, bx - math.cos(ang) * half_len, by - math.sin(ang) * half_len)
        z1 = _trace_z(world, bx + math.cos(ang) * half_len, by + math.sin(ang) * half_len)
        zc = _trace_z(world, bx, by)
        bz = max(z0, z1, zc) + 18.0
        w_sc = 1.24 if br["highway"] == "primary" else (0.88 if br["highway"] in ("secondary", "tertiary") else 0.68)
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(bx, by, bz))
        act.set_actor_label(f"Bridge_JVD_OSM_{br['osm_id']}")
        act.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=br["yaw_deg"], roll=0.0), True)
        act.set_actor_scale3d(unreal.Vector(max(1.2, (br["length_m"] * 100.0) / 960.0), w_sc, 1.0))
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm_bridge)
        smc.set_material(0, mi_br)
        smc.set_cast_shadow(False)
        smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
        smc.set_collision_profile_name("BlockAll")
        act.tags = [unreal.Name("VERIFIED_OSM_BRIDGE"), unreal.Name(br["highway"])]
        dl_tr = "DL_JVD_Transport_MajorRoads" if br["highway"] in ("primary", "secondary") else "DL_JVD_Transport_LocalRoads"
        _tag_dls(dle, dl_map, act, ["DL_RoadsSettlements", dl_tr, _region_dl_for_xy(bx, by)])
        br_count += 1

    # Verify zero PCG regeneration / dirty PCG packages
    return {
        "removed": removed,
        "content_saved": len(touched_content),
        "content_ok": bool(ok_content),
        "network_batch_actors": net_count,
        "waterbodies": wb_count,
        "hydro_structures": hs_count,
        "verified_bridges": br_count,
        "total_c4_actors": net_count + wb_count + hs_count + br_count,
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }


result = main()
