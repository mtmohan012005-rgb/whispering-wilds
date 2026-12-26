"""Stage 5G Checkpoint 4: Import 11 terrain-conforming Shevaroy OBJ network meshes (225,624 tris)
+ 9 OSM waterbody OBJs (Yercaud Lake, Montfort Lake, Valasaiyur Lake, Vedapatti Pond, etc.),
place 6 verified OSM bridge crossings + Kiliyur Falls marker inside L_TN_ShevaroyHills.
"""
import json
import unreal

HYDRO_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\shevaroy_hydro_roads.json"
NET_MAN = r"D:\TheWhisperingWilds\WorldData\Generated\ShevaroyHills\NetworkMeshes\shevaroy_c4_network_manifest.json"
LAKE_MAN = r"D:\TheWhisperingWilds\WorldData\Generated\ShevaroyHills\LakeMeshes\shevaroy_c4_lake_manifest.json"

NET_UE = "/Game/TheWhisperingWilds/World/ShevaroyHills/NetworkMeshes"
LAKE_UE = "/Game/TheWhisperingWilds/World/ShevaroyHills/LakeMeshes"
JVD_MAT = "/Game/TheWhisperingWilds/World/JavadiHills/Materials"
JVD_MESH = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
DL_UE = "/Game/TheWhisperingWilds/World/DataLayers"

NEW_DL_NAMES = [
    "DL_SHV_Hydro_Streams",
    "DL_SHV_Hydro_Waterbodies",
    "DL_SHV_Transport_MajorRoads",
    "DL_SHV_Transport_LocalRoads",
    "DL_SHV_Transport_TracksTrails",
]

CLEAN_PREFIXES = ("Net_SHV_", "WaterBody_SHV_", "Bridge_SHV_OSM_", "Waterfall_SHV_")


def _region_dl_for_xy(x, y):
    if y > 350000.0:
        return "DL_SHV_GhatApproach"
    if x < -250000.0:
        return "DL_SHV_KaradiyurEscarpment"
    if y < -180000.0:
        return "DL_SHV_ServarayanCrest"
    return "DL_SHV_YercaudPlateau"


def _trace_z(world, x, y, fallback=135000.0):
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(x, y, 240000.0),
        unreal.Vector(x, y, -20000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    if hit and hit.to_tuple()[0]:
        return float(hit.to_tuple()[4].z)
    return float(fallback)


def _register_dls(dle, eal):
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


def _import_obj_mesh(at, eal, obj_path, dest_ue, mname, mi, blocking, touched_content):
    task = unreal.AssetImportTask()
    task.filename = obj_path
    task.destination_path = dest_ue
    task.destination_name = mname
    task.replace_existing = True
    task.automated = True
    task.save = False
    at.import_asset_tasks([task])

    sm = eal.load_asset(f"{dest_ue}/{mname}")
    if not sm:
        raise RuntimeError(f"Failed importing {mname}")
    ns = sm.get_editor_property("nanite_settings")
    ns.set_editor_property("enabled", False)
    sm.set_editor_property("nanite_settings", ns)

    smats = list(sm.get_editor_property("static_materials"))
    for slot in smats:
        slot.material_interface = mi
    sm.set_editor_property("static_materials", smats)

    bs = sm.get_editor_property("body_setup")
    if bs:
        bs.set_editor_property(
            "collision_trace_flag",
            unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE if blocking else unreal.CollisionTraceFlag.CTF_USE_DEFAULT,
        )
    if hasattr(sm, "build"):
        sm.build()
    touched_content.add(sm.get_outermost())
    return sm


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_ShevaroyHills", f"Open L_TN_ShevaroyHills first: {world}"
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    at = unreal.AssetToolsHelpers.get_asset_tools()
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary

    ls_guids = [d.guid for d in wpb.get_actor_descs() if "Landscape" in str(d.native_class) or "Landscape" in str(d.label)]
    if ls_guids:
        wpb.load_actors(ls_guids)

    data = json.load(open(HYDRO_JSON, "r", encoding="utf-8"))
    net_man = json.load(open(NET_MAN, "r", encoding="utf-8"))
    lake_man = json.load(open(LAKE_MAN, "r", encoding="utf-8"))
    dl_map = _register_dls(dle, eal)

    for folder in (NET_UE, LAKE_UE):
        if not eal.does_directory_exist(folder):
            eal.make_directory(folder)

    removed = 0
    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith(CLEAN_PREFIXES):
            eas.destroy_actor(a)
            removed += 1

    touched_content = set()
    imported_nets = {}
    for entry in net_man:
        mi = eal.load_asset(f"{JVD_MAT}/{entry['mi_name']}")
        sm = _import_obj_mesh(at, eal, entry["obj_path"], NET_UE, entry["mesh_name"], mi, entry["blocking"], touched_content)
        imported_nets[entry["mesh_name"]] = (sm, mi)

    mi_lake = eal.load_asset(f"{JVD_MAT}/MI_JVD_Water_Lake")
    imported_lakes = {}
    for entry in lake_man:
        sm = _import_obj_mesh(at, eal, entry["obj_path"], LAKE_UE, entry["mesh_name"], mi_lake, False, touched_content)
        imported_lakes[entry["mesh_name"]] = sm

    ok_content = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched_content), False)

    # Spawn 11 network batch actors
    net_count = 0
    for entry in net_man:
        sm, mi = imported_nets[entry["mesh_name"]]
        ox, oy, oz = entry["origin_cm"]
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(ox, oy, oz))
        act.set_actor_label(f"Net_SHV_{entry['layer_key']}_{entry['region']}")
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
        act.tags = [unreal.Name("VERIFIED_OSM"), unreal.Name(entry["layer_key"])]
        _tag_dls(dle, dl_map, act, [entry["base_dl"], entry["category_dl"], entry["region_dl"]])
        net_count += 1

    # Spawn 9 OSM waterbodies (including Yercaud Lake rel/3458277!)
    wb_count = 0
    for entry in lake_man:
        sm = imported_lakes[entry["mesh_name"]]
        cx, cy, _ = entry["center_cm"]
        cz = _trace_z(world, cx, cy)
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(cx, cy, cz + 45.0))
        act.set_actor_label(f"WaterBody_SHV_{entry['mesh_name'].replace('SM_SHV_', '')}")
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm)
        smc.set_material(0, mi_lake)
        smc.set_cast_shadow(False)
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
        smc.set_collision_profile_name("NoCollision")
        smc.set_editor_property("generate_overlap_events", False)
        act.tags = [unreal.Name("VERIFIED_OSM"), unreal.Name(entry["name"])]
        _tag_dls(dle, dl_map, act, ["DL_Water", "DL_SHV_Hydro_Waterbodies", _region_dl_for_xy(cx, cy)])
        wb_count += 1

    # Spawn 6 verified OSM bridge crossings
    sm_bridge = eal.load_asset(f"{JVD_MESH}/SM_JVD_BridgeDeck_A")
    mi_br = eal.load_asset(f"{JVD_MAT}/MI_JVD_Bridge_Stone")
    br_count = 0
    for idx, br in enumerate(data["bridges"]):
        bx, by, _ = br["pos_cm"]
        bz = _trace_z(world, bx, by) + 22.0
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(bx, by, bz))
        act.set_actor_label(f"Bridge_SHV_OSM_{idx}")
        act.set_actor_scale3d(unreal.Vector(1.4, 0.72, 1.0))
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm_bridge)
        smc.set_material(0, mi_br)
        smc.set_cast_shadow(False)
        smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
        smc.set_collision_profile_name("BlockAll")
        act.tags = [unreal.Name("VERIFIED_OSM_BRIDGE"), unreal.Name(br.get("tier", "local"))]
        _tag_dls(dle, dl_map, act, ["DL_RoadsSettlements", "DL_SHV_Transport_LocalRoads", _region_dl_for_xy(bx, by)])
        br_count += 1

    # Spawn Kiliyur Falls cascade/basin marker
    wf = data["waterfalls"][0] if isinstance(data["waterfalls"], list) else data["waterfalls"]
    wx, wy, _ = wf["pos_cm"]
    wz = _trace_z(world, wx, wy)
    wf_act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(wx, wy, wz + 150.0))
    wf_act.set_actor_label("Waterfall_SHV_KiliyurFalls")
    wf_act.set_actor_scale3d(unreal.Vector(12.0, 4.0, 26.0))
    wf_act.set_editor_property("is_spatially_loaded", True)
    wf_smc = wf_act.get_component_by_class(unreal.StaticMeshComponent)
    wf_smc.set_static_mesh(eal.load_asset("/Engine/BasicShapes/Cube"))
    wf_smc.set_material(0, mi_lake)
    wf_smc.set_cast_shadow(False)
    wf_smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    wf_smc.set_collision_profile_name("NoCollision")
    wf_act.tags = [unreal.Name("VERIFIED_OSM"), unreal.Name("KiliyurFalls")]
    _tag_dls(dle, dl_map, wf_act, ["DL_Water", "DL_SHV_Hydro_Waterbodies", _region_dl_for_xy(wx, wy)])

    return {
        "removed": removed,
        "content_saved": len(touched_content),
        "content_ok": bool(ok_content),
        "network_actors": net_count,
        "waterbodies": wb_count,
        "bridges": br_count,
        "waterfalls": 1,
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
    }


result = main()
