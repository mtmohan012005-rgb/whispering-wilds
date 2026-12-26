"""Stage 5G Checkpoint 3: Build 8 Shevaroy Hills (Yercaud) PCG Biome Graphs & 16 Focused PCGVolumes.

Every graph clones PCG_KAL_DryDeciduous -> 12 connected nodes / 12 connected edges:
  GetLandscape -> SurfaceSampler -> ForestMaxZ -> ForestMinZ -> ClearZoneDiff (PCGClearZone) ->
  NormalToDensity (Z) -> DensityFilter (biome slope window) -> DensityNoise -> TransformPoints ->
  StaticMeshSpawner.

Intel UHD D3D11 SM5 safe: Nanite=False reused meshes, distance-culled non-shadow undergrowth.
"""
import math
import unreal

MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills"
SRC_TEMPLATE = "/Game/TheWhisperingWilds/World/KalrayanHills/PCG/PCG_KAL_DryDeciduous"
PCG_DIR = "/Game/TheWhisperingWilds/World/ShevaroyHills/PCG"

JVD_MESH = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
KAL_MESH = "/Game/TheWhisperingWilds/World/KalrayanHills/Meshes"
KHL_MESH = "/Game/TheWhisperingWilds/World/KolliHills/Meshes"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"


def _cos_deg(deg: float) -> float:
    return math.cos(math.radians(deg))


def _set_bi_collision(desc, is_blocking: bool):
    bi = desc.get_editor_property("body_instance")
    profile = "BlockAll" if is_blocking else "NoCollision"
    enabled = unreal.CollisionEnabled.QUERY_AND_PHYSICS if is_blocking else unreal.CollisionEnabled.NO_COLLISION
    try:
        bi.set_editor_property("collision_profile_name", profile)
    except Exception:
        pass
    try:
        bi.set_editor_property("collision_enabled", enabled)
    except Exception:
        pass
    try:
        desc.set_editor_property("body_instance", bi)
    except Exception:
        pass


def build_shv_graph(dest_name, min_z, max_z, ppsm, slope_lo, slope_hi, scale_min, scale_max, max_tilt_deg, uniform_scale, entries_cfg, noise_min=0.55, noise_max=1.0, seed=701):
    eal = unreal.EditorAssetLibrary
    dest_path = f"{PCG_DIR}/{dest_name}"
    if not eal.does_directory_exist(PCG_DIR):
        eal.make_directory(PCG_DIR)
    if eal.does_asset_exist(dest_path):
        eal.delete_asset(dest_path)
    if not eal.duplicate_asset(SRC_TEMPLATE, dest_path):
        raise RuntimeError(f"Failed duplicating {SRC_TEMPLATE} -> {dest_path}")

    graph = unreal.load_asset(dest_path)
    if not graph:
        raise RuntimeError(f"Failed loading {dest_path}")
    graph.modify()

    node_by_name = {n.get_name(): n for n in graph.nodes}
    diff_node = node_by_name["ClearZoneDiff"]
    noise_node = node_by_name["DensityNoise"]

    for node in graph.nodes:
        s = node.get_settings()
        cname = s.get_class().get_name()
        if cname == "PCGSurfaceSamplerSettings":
            s.set_editor_property("points_per_squared_meter", float(ppsm))
            s.set_editor_property("looseness", 1.25)
            s.set_editor_property("seed", int(seed))
        elif cname == "PCGFilterByAttributeSettings":
            fop = str(s.get_editor_property("filter_operator"))
            th = s.get_editor_property("threshold")
            at_v = th.get_editor_property("attribute_types")
            if "GREATER" in fop:
                at_v.set_editor_property("float_value", float(min_z))
            elif "LESSER" in fop:
                at_v.set_editor_property("float_value", float(max_z))
            th.set_editor_property("attribute_types", at_v)
            s.set_editor_property("threshold", th)
        elif cname == "PCGDataFromActorSettings":
            sel = s.get_editor_property("actor_selector")
            sel.set_editor_property("actor_selection_tag", unreal.Name("PCGClearZone"))
            s.set_editor_property("actor_selector", sel)
        elif cname == "PCGAttributeNoiseSettings":
            s.set_editor_property("noise_min", float(noise_min))
            s.set_editor_property("noise_max", float(noise_max))
            s.set_editor_property("seed", int(seed + 17))
        elif cname == "PCGTransformPointsSettings":
            s.set_editor_property("scale_min", unreal.Vector(*scale_min))
            s.set_editor_property("scale_max", unreal.Vector(*scale_max))
            s.set_editor_property("uniform_scale", bool(uniform_scale))
            s.set_editor_property("rotation_min", unreal.Rotator(pitch=-max_tilt_deg, yaw=0.0, roll=-max_tilt_deg))
            s.set_editor_property("rotation_max", unreal.Rotator(pitch=max_tilt_deg, yaw=360.0, roll=max_tilt_deg))
            s.set_editor_property("absolute_rotation", True)
            s.set_editor_property("seed", int(seed + 31))
            s.set_editor_property("offset_min", unreal.Vector(0.0, 0.0, -8.0))
            s.set_editor_property("offset_max", unreal.Vector(0.0, 0.0, -1.0))
        elif cname == "PCGStaticMeshSpawnerSettings":
            s.set_editor_property("seed", int(seed + 53))
            ms = s.get_editor_property("mesh_selector_instance")
            new_entries = []
            for sm_path, weight, c0, c1, shadow, blocking in entries_cfg:
                sm = unreal.load_asset(sm_path)
                if not sm:
                    raise RuntimeError(f"Missing PCG mesh {sm_path} for {dest_name}")
                e = unreal.PCGMeshSelectorWeightedEntry()
                desc = e.get_editor_property("descriptor")
                desc.set_editor_property("static_mesh", sm)
                desc.set_editor_property("instance_start_cull_distance", int(c0))
                desc.set_editor_property("instance_end_cull_distance", int(c1))
                desc.set_editor_property("cast_shadow", bool(shadow))
                _set_bi_collision(desc, blocking)
                e.set_editor_property("descriptor", desc)
                e.set_editor_property("weight", int(weight))
                new_entries.append(e)
            ms.set_editor_property("mesh_entries", new_entries)

    n2d_node, n2d_set = graph.add_node_of_type(unreal.PCGNormalToDensitySettings)
    df_node, df_set = graph.add_node_of_type(unreal.PCGDensityFilterSettings)
    n2d_set.set_editor_property("normal", unreal.Vector(0.0, 0.0, 1.0))
    n2d_set.set_editor_property("offset", 0.0)
    n2d_set.set_editor_property("strength", 1.0)
    df_set.set_editor_property("lower_bound", float(slope_lo))
    df_set.set_editor_property("upper_bound", float(slope_hi))

    graph.remove_edge(diff_node, unreal.Name("Out"), noise_node, unreal.Name("In"))
    graph.add_edge(diff_node, unreal.Name("Out"), n2d_node, unreal.Name("In"))
    graph.add_edge(n2d_node, unreal.Name("Out"), df_node, unreal.Name("In"))
    graph.add_edge(df_node, unreal.Name("Out"), noise_node, unreal.Name("In"))

    node_count = len(graph.nodes)
    edge_count = 0
    for n in graph.nodes:
        in_e = sum(len(p.edges) for p in n.input_pins)
        out_e = sum(len(p.edges) for p in n.output_pins)
        edge_count += out_e
        if in_e == 0 and out_e == 0:
            raise RuntimeError(f"Disconnected node {n.get_name()} in {dest_name}")
    if node_count != 12 or edge_count != 12:
        raise RuntimeError(f"Graph {dest_name} expected 12/12, got {node_count}/{edge_count}")

    eal.save_loaded_asset(graph, False)
    return graph, {
        "path": dest_path,
        "nodes": node_count,
        "edges": edge_count,
        "ppsm": ppsm,
        "elev_cm": [min_z, max_z],
        "slope_cos": [round(slope_lo, 3), round(slope_hi, 3)],
        "entries": len(entries_cfg),
    }


def _trace_z(world, x_cm, y_cm):
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(x_cm, y_cm, 300000.0),
        unreal.Vector(x_cm, y_cm, -100000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    if not hit:
        raise RuntimeError(f"Terrain trace missed at ({x_cm}, {y_cm})")
    return float(hit.to_tuple()[4].z)


def build_all_graphs_and_volumes():
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary
    world = unreal.EditorLevelLibrary.get_editor_world()
    if not world or world.get_name() != "L_TN_ShevaroyHills":
        raise RuntimeError("L_TN_ShevaroyHills must be open")

    guids = [d.guid for d in wpb.get_actor_descs()]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)

    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith("PCG_SHV_"):
            eas.destroy_actor(a)

    dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}

    # 8 ecologically authentic Shevaroy Hills / Yercaud biome graphs
    # NOTE: Non-shadow distance-culled undergrowth tuned for >= 32 FPS on Intel UHD D3D11 SM5
    graphs_meta = {}
    g_coffee, graphs_meta["PCG_SHV_CoffeePlantation"] = build_shv_graph(
        "PCG_SHV_CoffeePlantation", 115000.0, 152000.0, 0.0042, _cos_deg(22.0), 1.0,
        (0.84, 0.84, 0.86), (1.18, 1.18, 1.22), 2.0, True,
        [
            (f"{KHL_MESH}/SM_KHL_CoffeeBush_A", 180, 7000, 13000, False, False),
            (f"{KHL_MESH}/SM_KHL_JackfruitTree_A", 52, 20000, 32000, True, True),
            (f"{KAL_MESH}/SM_KAL_TeakTree_A", 42, 21000, 33000, True, True),
            (f"{JVD_MESH}/SM_JVD_TamarindTree_A", 24, 20000, 32000, True, True),
            (f"{WG_MESH}/SM_WG_Fern_A", 48, 5500, 10000, False, False),
        ],
        seed=701,
    )

    g_shola, graphs_meta["PCG_SHV_UpperShola"] = build_shv_graph(
        "PCG_SHV_UpperShola", 138000.0, 165000.0, 0.0036, _cos_deg(28.0), 1.0,
        (0.76, 0.76, 0.82), (1.28, 1.28, 1.32), 3.5, False,
        [
            (f"{KAL_MESH}/SM_KAL_SholaTree_A", 155, 21000, 33000, True, True),
            (f"{KHL_MESH}/SM_KHL_DryDeciduous_A", 40, 20000, 32000, True, True),
            (f"{WG_MESH}/SM_WG_Fern_A", 85, 5500, 10000, False, False),
            (f"{JVD_MESH}/SM_JVD_ExposedRoots_A", 26, 7500, 13000, False, False),
            (f"{JVD_MESH}/SM_JVD_FallenLog_A", 18, 9000, 15000, False, True),
        ],
        seed=711,
    )

    g_grass, graphs_meta["PCG_SHV_HillGrassland"] = build_shv_graph(
        "PCG_SHV_HillGrassland", 134000.0, 165000.0, 0.0044, _cos_deg(32.0), 1.0,
        (0.74, 0.74, 0.78), (1.32, 1.32, 1.28), 4.0, False,
        [
            (f"{WG_MESH}/SM_WG_GrassClump_A", 175, 6500, 11500, False, False),
            (f"{JVD_MESH}/SM_JVD_ScrubBush_A", 46, 6500, 11500, False, False),
            (f"{KAL_MESH}/SM_KAL_SholaTree_A", 26, 19000, 30000, True, True),
            (f"{KAL_MESH}/SM_KAL_CharnockiteRock_A", 38, 14000, 24000, False, True),
        ],
        seed=721,
    )

    g_moist, graphs_meta["PCG_SHV_MoistDeciduous"] = build_shv_graph(
        "PCG_SHV_MoistDeciduous", 82000.0, 140000.0, 0.0032, _cos_deg(28.0), 1.0,
        (0.76, 0.76, 0.80), (1.28, 1.28, 1.34), 3.5, False,
        [
            (f"{KAL_MESH}/SM_KAL_TeakTree_A", 110, 20000, 32000, True, True),
            (f"{KAL_MESH}/SM_KAL_DeciduousTree_A", 80, 20000, 32000, True, True),
            (f"{JVD_MESH}/SM_JVD_BambooCluster_A", 55, 16500, 27000, True, False),
            (f"{WG_MESH}/SM_WG_Fern_A", 65, 5500, 10000, False, False),
            (f"{JVD_MESH}/SM_JVD_FallenLog_A", 14, 8000, 14000, False, True),
        ],
        seed=731,
    )

    g_dry, graphs_meta["PCG_SHV_DryDeciduous"] = build_shv_graph(
        "PCG_SHV_DryDeciduous", 48000.0, 98000.0, 0.0029, _cos_deg(28.0), 1.0,
        (0.72, 0.72, 0.78), (1.30, 1.30, 1.35), 4.0, False,
        [
            (f"{KHL_MESH}/SM_KHL_DryDeciduous_A", 125, 20000, 32000, True, True),
            (f"{JVD_MESH}/SM_JVD_SandalwoodTree_A", 52, 20000, 31000, True, True),
            (f"{JVD_MESH}/SM_JVD_TamarindTree_A", 30, 20000, 31000, True, True),
            (f"{JVD_MESH}/SM_JVD_ScrubBush_A", 58, 6500, 11500, False, False),
            (f"{WG_MESH}/SM_WG_DeadwoodSnag_A", 14, 12000, 20000, False, True),
        ],
        seed=741,
    )

    g_scrub, graphs_meta["PCG_SHV_ScrubForest"] = build_shv_graph(
        "PCG_SHV_ScrubForest", 30500.0, 68000.0, 0.0038, _cos_deg(26.0), 1.0,
        (0.70, 0.70, 0.75), (1.30, 1.30, 1.30), 4.0, False,
        [
            (f"{JVD_MESH}/SM_JVD_ScrubBush_A", 138, 6500, 11500, False, False),
            (f"{KAL_MESH}/SM_KAL_ScrubAcacia_A", 95, 6500, 11500, False, False),
            (f"{JVD_MESH}/SM_JVD_SandalwoodTree_A", 22, 18000, 28000, True, True),
            (f"{KAL_MESH}/SM_KAL_CharnockiteRock_A", 32, 13000, 22000, False, True),
        ],
        seed=751,
    )

    g_river, graphs_meta["PCG_SHV_Riverbanks"] = build_shv_graph(
        "PCG_SHV_Riverbanks", 30500.0, 146000.0, 0.0042, _cos_deg(26.0), 1.0,
        (0.76, 0.76, 0.80), (1.28, 1.28, 1.30), 3.5, False,
        [
            (f"{ANM_MESH}/SM_ANM_RiverReed_A", 125, 6500, 11500, False, False),
            (f"{JVD_MESH}/SM_JVD_BambooCluster_A", 65, 16000, 26000, True, False),
            (f"{WG_MESH}/SM_WG_Fern_A", 75, 5500, 10000, False, False),
            (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 65, 12000, 20000, False, True),
        ],
        seed=761,
    )

    g_rock, graphs_meta["PCG_SHV_RockyRidges"] = build_shv_graph(
        "PCG_SHV_RockyRidges", 48000.0, 158000.0, 0.0036, 0.0, _cos_deg(19.0),
        (0.70, 0.70, 0.72), (1.42, 1.42, 1.36), 6.0, False,
        [
            (f"{KAL_MESH}/SM_KAL_CharnockiteRock_A", 130, 16000, 28000, False, True),
            (f"{KHL_MESH}/SM_KHL_EasternGhatsCliff_A", 55, 18000, 30000, False, True),
            (f"{JVD_MESH}/SM_JVD_BlueGraniteRock_A", 42, 15000, 25000, False, True),
            (f"{JVD_MESH}/SM_JVD_ScrubBush_A", 36, 10000, 16500, False, False),
        ],
        seed=771,
    )

    # 16 focused non-overlapping PCGVolumes across 20.16 km (-1008000 .. +1008000 cm)
    volumes_cfg = [
        ("PCG_SHV_Coffee_YercaudEast",      g_coffee,  160000.0,  160000.0, 155000.0, 155000.0, 65000.0, "DL_SHV_YercaudPlateau"),
        ("PCG_SHV_Coffee_Manjakuttai",      g_coffee,  260000.0, -180000.0, 155000.0, 155000.0, 65000.0, "DL_SHV_YercaudPlateau"),
        ("PCG_SHV_Coffee_SouthEstate",      g_coffee,  -40000.0,  260000.0, 145000.0, 145000.0, 60000.0, "DL_SHV_YercaudPlateau"),
        ("PCG_SHV_Shola_ServarayanCrest",   g_shola,   -40000.0, -240000.0, 155000.0, 155000.0, 70000.0, "DL_SHV_ServarayanCrest"),
        ("PCG_SHV_Shola_NorthRidge",        g_shola,   240000.0, -520000.0, 155000.0, 155000.0, 70000.0, "DL_SHV_ServarayanCrest"),
        ("PCG_SHV_Grass_ServarayanTop",     g_grass,  -120000.0, -440000.0, 145000.0, 145000.0, 65000.0, "DL_SHV_ServarayanCrest"),
        ("PCG_SHV_Grass_NEPlateau",         g_grass,   480000.0, -340000.0, 145000.0, 145000.0, 65000.0, "DL_SHV_ServarayanCrest"),
        ("PCG_SHV_Moist_KilliyurValley",    g_moist,  -320000.0,   40000.0, 155000.0, 155000.0, 75000.0, "DL_SHV_KaradiyurEscarpment"),
        ("PCG_SHV_Moist_EastSlope",         g_moist,   440000.0,   60000.0, 155000.0, 155000.0, 75000.0, "DL_SHV_YercaudPlateau"),
        ("PCG_SHV_Dry_SWGhatMid",           g_dry,    -480000.0,  520000.0, 160000.0, 160000.0, 75000.0, "DL_SHV_GhatApproach"),
        ("PCG_SHV_Dry_SEGhatMid",           g_dry,     520000.0,  420000.0, 160000.0, 160000.0, 75000.0, "DL_SHV_GhatApproach"),
        ("PCG_SHV_Scrub_DanishpetNW",       g_scrub,  -780000.0, -640000.0, 155000.0, 155000.0, 60000.0, "DL_SHV_KaradiyurEscarpment"),
        ("PCG_SHV_Scrub_KuppanurSE",        g_scrub,   720000.0,  700000.0, 160000.0, 160000.0, 55000.0, "DL_SHV_GhatApproach"),
        ("PCG_SHV_River_YercaudLake",       g_river,  -120891.0,  129126.0, 120000.0, 120000.0, 50000.0, "DL_SHV_YercaudPlateau"),
        ("PCG_SHV_River_GhatStream",        g_river,   568000.0,  645000.0, 145000.0, 145000.0, 55000.0, "DL_SHV_GhatApproach"),
        ("PCG_SHV_Rock_KaradiyurCliff",     g_rock,   -420000.0, -480000.0, 160000.0, 160000.0, 95000.0, "DL_SHV_KaradiyurEscarpment"),
    ]

    vol_report = {}
    total_instances = 0
    for lbl, grp, px, py, sx, sy, sz, reg_dl in volumes_cfg:
        pz = _trace_z(world, px, py)
        pv = eas.spawn_actor_from_class(unreal.PCGVolume, unreal.Vector(px, py, pz))
        pv.set_actor_label(lbl)
        pv.set_actor_scale3d(unreal.Vector(sx / 200.0, sy / 200.0, sz / 200.0))
        pv.set_editor_property("is_spatially_loaded", True)
        pc = pv.get_component_by_class(unreal.PCGComponent)
        pc.set_graph(grp)
        pc.set_editor_property("generation_trigger", unreal.PCGComponentGenerationTrigger.GENERATE_ON_DEMAND)
        if "DL_Vegetation" in dl_map:
            dle.add_actor_to_data_layer(pv, dl_map["DL_Vegetation"])
        if reg_dl in dl_map:
            dle.add_actor_to_data_layer(pv, dl_map[reg_dl])
        pc.generate_local(True)
        cnt = sum(int(c.get_instance_count()) for c in pv.get_components_by_class(unreal.InstancedStaticMeshComponent))
        total_instances += cnt
        vol_report[lbl] = {"graph": grp.get_name(), "center_cm": [px, py, round(pz, 1)], "region_dl": reg_dl, "instances": cnt}

    dirty_m = len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages())
    dirty_c = len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages())
    return {
        "graphs": graphs_meta,
        "volumes": vol_report,
        "volume_count": len(vol_report),
        "empty_volumes": [k for k, v in vol_report.items() if v["instances"] == 0],
        "total_instances": total_instances,
        "dirty_maps": dirty_m,
        "dirty_content": dirty_c,
    }


def save_dirty_batch(batch_size=8):
    dirty = list(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()) + list(
        unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()
    )
    batch = dirty[:batch_size]
    if not batch:
        return {"saved": 0, "ok": True, "dirty_remaining": 0}
    ok = unreal.EditorLoadingAndSavingUtils.save_packages(batch, False)
    return {
        "saved": len(batch),
        "ok": bool(ok),
        "dirty_remaining": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()) + len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }
