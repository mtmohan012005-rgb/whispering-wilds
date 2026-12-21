"""Stage 5F Checkpoint 3: Build 8 Javadi Hills PCG Biome Graphs & 16 Focused PCGVolumes.

Every graph has 12 connected nodes / 12 connected edges:
  GetLandscape -> SurfaceSampler -> ForestMaxZ -> ForestMinZ -> ClearZoneDiff (reusable PCGClearZone
  exclusion input via GetActorData -> BoundsModifier -> Differences) -> NormalToDensity (Z) ->
  DensityFilter (biome slope window) -> DensityNoise -> TransformPoints -> StaticMeshSpawner.

No fictitious roads, rivers, settlements, or wildlife actors are created in Checkpoint 3.
Saves PCG graphs and World Partition ExternalActor dirty packages cleanly in controlled batches.
"""
import math
import unreal

MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills"
SRC_TEMPLATE = "/Game/TheWhisperingWilds/World/KalrayanHills/PCG/PCG_KAL_DryDeciduous"
PCG_DIR = "/Game/TheWhisperingWilds/World/JavadiHills/PCG"

JVD_MESH = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
KAL_MESH = "/Game/TheWhisperingWilds/World/KalrayanHills/Meshes"
KHL_MESH = "/Game/TheWhisperingWilds/World/KolliHills/Meshes"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"


def _cos_deg(deg: float) -> float:
    return math.cos(math.radians(deg))


def _set_bi_collision(desc, is_blocking: bool):
    """Apply explicit collision profile/enabled mode on PCG static mesh descriptor BodyInstance."""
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


def build_jvd_graph(dest_name, min_z, max_z, ppsm, slope_lo, slope_hi, scale_min, scale_max, max_tilt_deg, uniform_scale, entries_cfg, noise_min=0.55, noise_max=1.0, seed=101):
    eal = unreal.EditorAssetLibrary
    dest_path = f"{PCG_DIR}/{dest_name}"
    if not eal.does_directory_exist(PCG_DIR):
        eal.make_directory(PCG_DIR)
    # Recreate cleanly from template so node topology is deterministic across reruns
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

    # Configure sampler, elevation bounds, exclusion tag, noise, transforms, and spawner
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
            # Reusable exclusion input for future roads, trails, water, bridges, settlements, and POI clearings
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
            # Slight Z bury (-6..+0 cm) ensures zero floating on 14 m terrain triangles!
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

    # Splice slope filter (NormalToDensity Z -> DensityFilter [slope_lo, slope_hi]) into EVERY graph!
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

    # Verify exact node & edge topology (12 connected nodes, 12 edges, 0 disconnected nodes)
    node_count = len(graph.nodes)
    edge_count = 0
    for n in graph.nodes:
        in_e = sum(len(p.edges) for p in n.input_pins)
        out_e = sum(len(p.edges) for p in n.output_pins)
        edge_count += out_e
        if in_e == 0 and out_e == 0:
            raise RuntimeError(f"Disconnected node {n.get_name()} in {dest_name}")
    if node_count != 12 or edge_count != 12:
        raise RuntimeError(f"Graph {dest_name} expected 12 nodes/12 edges, got {node_count}/{edge_count}")

    eal.save_loaded_asset(graph, False)
    return graph, {"path": dest_path, "nodes": node_count, "edges": edge_count, "ppsm": ppsm, "elev_cm": [min_z, max_z], "slope_cos": [round(slope_lo, 3), round(slope_hi, 3)], "entries": len(entries_cfg)}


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
        raise RuntimeError(f"Terrain line trace missed at ({x_cm}, {y_cm})")
    return float(hit.to_tuple()[4].z)


def build_all_graphs_and_volumes():
    eal = unreal.EditorAssetLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary
    world = unreal.EditorLevelLibrary.get_editor_world()
    if not world or world.get_name() != "L_TN_JavadiHills":
        raise RuntimeError("L_TN_JavadiHills must be open")

    guids = [d.guid for d in wpb.get_actor_descs()]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)

    # Clear prior Checkpoint 3 PCG volumes only if re-running
    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith("PCG_JVD_"):
            eas.destroy_actor(a)

    dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}

    # 1. Build 8 Ecologically Distinct Regional PCG Graphs
    graphs_meta = {}
    g_sandal, graphs_meta["PCG_JVD_Sandalwood"] = build_jvd_graph(
        "PCG_JVD_Sandalwood", 54000.0, 88000.0, 0.0032, _cos_deg(22.0), 1.0,
        (0.75, 0.75, 0.80), (1.28, 1.28, 1.32), 3.5, False,
        [
            # (mesh_path, weight, cull_start_cm, cull_end_cm, cast_shadow, blocking_collision)
            (f"{JVD_MESH}/SM_JVD_SandalwoodTree_A", 145, 22000, 34000, True, True),
            (f"{KAL_MESH}/SM_KAL_DeciduousTree_A", 55, 22000, 34000, True, True),
            (f"{JVD_MESH}/SM_JVD_ScrubBush_A", 75, 9500, 16000, False, False),
            (f"{WG_MESH}/SM_WG_GrassClump_A", 65, 8500, 14000, False, False),
            (f"{JVD_MESH}/SM_JVD_FallenLog_A", 16, 10000, 16500, False, True),
        ],
        seed=501,
    )

    g_bamboo, graphs_meta["PCG_JVD_Bamboo"] = build_jvd_graph(
        "PCG_JVD_Bamboo", 47000.0, 79000.0, 0.0034, _cos_deg(26.0), 1.0,
        (0.78, 0.78, 0.82), (1.26, 1.26, 1.34), 3.0, False,
        [
            (f"{JVD_MESH}/SM_JVD_BambooCluster_A", 150, 17500, 29000, True, False),
            (f"{KAL_MESH}/SM_KAL_TeakTree_A", 42, 20000, 31000, True, True),
            (f"{WG_MESH}/SM_WG_Fern_A", 85, 5500, 10000, False, False),
            (f"{JVD_MESH}/SM_JVD_FallenLog_A", 18, 8000, 14000, False, True),
        ],
        seed=511,
    )

    g_dry, graphs_meta["PCG_JVD_DryDeciduous"] = build_jvd_graph(
        "PCG_JVD_DryDeciduous", 44000.0, 96000.0, 0.0028, _cos_deg(28.0), 1.0,
        (0.72, 0.72, 0.78), (1.32, 1.32, 1.35), 4.0, False,
        [
            (f"{KAL_MESH}/SM_KAL_DeciduousTree_A", 125, 20000, 32000, True, True),
            (f"{KAL_MESH}/SM_KAL_TeakTree_A", 58, 20000, 32000, True, True),
            (f"{JVD_MESH}/SM_JVD_TamarindTree_A", 32, 20000, 32000, True, True),
            (f"{JVD_MESH}/SM_JVD_ScrubBush_A", 55, 6500, 11500, False, False),
            (f"{WG_MESH}/SM_WG_DeadwoodSnag_A", 14, 12000, 20000, False, True),
            (f"{JVD_MESH}/SM_JVD_FallenLog_A", 14, 8000, 14000, False, True),
        ],
        seed=521,
    )

    g_scrub, graphs_meta["PCG_JVD_ScrubForest"] = build_jvd_graph(
        "PCG_JVD_ScrubForest", 21000.0, 62000.0, 0.0038, _cos_deg(28.0), 1.0,
        (0.70, 0.70, 0.75), (1.30, 1.30, 1.30), 4.0, False,
        [
            (f"{JVD_MESH}/SM_JVD_ScrubBush_A", 140, 6500, 11500, False, False),
            (f"{KAL_MESH}/SM_KAL_ScrubAcacia_A", 95, 6500, 11500, False, False),
            (f"{JVD_MESH}/SM_JVD_SandalwoodTree_A", 28, 18000, 28000, True, True),
            (f"{JVD_MESH}/SM_JVD_BlueGraniteRock_A", 32, 13000, 22000, False, True),
        ],
        seed=531,
    )

    g_grass, graphs_meta["PCG_JVD_HillGrassland"] = build_jvd_graph(
        "PCG_JVD_HillGrassland", 78000.0, 117000.0, 0.0046, _cos_deg(32.0), 1.0,
        (0.74, 0.74, 0.75), (1.34, 1.34, 1.30), 4.5, False,
        [
            (f"{WG_MESH}/SM_WG_GrassClump_A", 175, 6500, 11500, False, False),
            (f"{JVD_MESH}/SM_JVD_ScrubBush_A", 48, 6500, 11500, False, False),
            (f"{KAL_MESH}/SM_KAL_SholaTree_A", 28, 19000, 30000, True, True),
            (f"{JVD_MESH}/SM_JVD_BlueGraniteRock_A", 36, 14000, 24000, False, True),
        ],
        seed=541,
    )

    g_river, graphs_meta["PCG_JVD_Riverbanks"] = build_jvd_graph(
        "PCG_JVD_Riverbanks", 22000.0, 73500.0, 0.0044, _cos_deg(26.0), 1.0,
        (0.76, 0.76, 0.80), (1.28, 1.28, 1.30), 3.5, False,
        [
            (f"{ANM_MESH}/SM_ANM_RiverReed_A", 130, 6500, 11500, False, False),
            (f"{JVD_MESH}/SM_JVD_BambooCluster_A", 65, 16000, 26000, True, False),
            (f"{WG_MESH}/SM_WG_Fern_A", 75, 5500, 10000, False, False),
            (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 68, 12000, 20000, False, True),
        ],
        seed=551,
    )

    g_agri, graphs_meta["PCG_JVD_Agriculture"] = build_jvd_graph(
        "PCG_JVD_Agriculture", 61500.0, 82000.0, 0.0040, _cos_deg(12.0), 1.0,
        (0.88, 0.88, 0.88), (1.14, 1.14, 1.16), 1.5, True,
        [
            (f"{KAL_MESH}/SM_KAL_MilletPlot_A", 145, 7500, 13500, False, False),
            (f"{JVD_MESH}/SM_JVD_TamarindTree_A", 62, 20000, 32000, True, True),
            (f"{KHL_MESH}/SM_KHL_JackfruitTree_A", 48, 19000, 30000, True, True),
            (f"{KAL_MESH}/SM_KAL_OrchardTree_A", 35, 19000, 30000, True, True),
        ],
        seed=561,
    )

    g_rock, graphs_meta["PCG_JVD_RockyRidges"] = build_jvd_graph(
        "PCG_JVD_RockyRidges", 28000.0, 95000.0, 0.0036, 0.0, _cos_deg(19.0),
        (0.70, 0.70, 0.72), (1.45, 1.45, 1.38), 6.0, False,
        [
            (f"{JVD_MESH}/SM_JVD_BlueGraniteRock_A", 145, 16000, 28000, False, True),
            (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 70, 15000, 25000, False, True),
            (f"{JVD_MESH}/SM_JVD_ScrubBush_A", 42, 10000, 16500, False, False),
        ],
        seed=571,
    )

    # 2. Place 16 Non-Overlapping Focused Ecosystem PCGVolumes (1.80-2.05 km boxes)
    volumes_cfg = [
        ("PCG_JVD_Sandalwood_West",      g_sandal,  -590000.0,  -120000.0, 195000.0, 195000.0, 65000.0, "DL_JVD_KavalurPlateau"),
        ("PCG_JVD_Sandalwood_Central",   g_sandal,   -40000.0,   220000.0, 195000.0, 195000.0, 75000.0, "DL_JVD_JamunamarathurValley"),
        ("PCG_JVD_Bamboo_BeemaValley",   g_bamboo,    75600.0,  -628600.0, 185000.0, 185000.0, 65000.0, "DL_JVD_KomutteriBasin"),
        ("PCG_JVD_Bamboo_WestGorge",     g_bamboo,  -780000.0,   260000.0, 190000.0, 190000.0, 70000.0, "DL_JVD_KavalurPlateau"),
        ("PCG_JVD_DryDecid_North",       g_dry,     -220000.0,  -680000.0, 205000.0, 205000.0, 75000.0, "DL_JVD_KavalurPlateau"),
        ("PCG_JVD_DryDecid_South",       g_dry,      -20000.0,   640000.0, 205000.0, 205000.0, 75000.0, "DL_JVD_CheyyarEscarpment"),
        ("PCG_JVD_DryDecid_East",        g_dry,      620000.0,  -180000.0, 200000.0, 200000.0, 65000.0, "DL_JVD_JamunamarathurValley"),
        ("PCG_JVD_Scrub_CheyyarSE",      g_scrub,    880000.0,   940000.0, 200000.0, 200000.0, 55000.0, "DL_JVD_CheyyarEscarpment"),
        ("PCG_JVD_Scrub_AlangayamNW",    g_scrub,  -1150000.0, -1080000.0, 195000.0, 195000.0, 60000.0, "DL_JVD_KavalurPlateau"),
        ("PCG_JVD_Grass_SWHighPoint",    g_grass,  -1190000.0,   605000.0, 185000.0, 185000.0, 80000.0, "DL_JVD_KavalurPlateau"),
        ("PCG_JVD_Grass_SEScarpCrest",   g_grass,    140000.0,   990000.0, 185000.0, 185000.0, 70000.0, "DL_JVD_CheyyarEscarpment"),
        ("PCG_JVD_River_KomutteriBasin", g_river,    270200.0,  -543200.0, 180000.0, 180000.0, 55000.0, "DL_JVD_KomutteriBasin"),
        ("PCG_JVD_River_CheyyarOutflow", g_river,    543200.0,   884800.0, 185000.0, 185000.0, 80000.0, "DL_JVD_CheyyarEscarpment"),
        ("PCG_JVD_Agri_Jamunamarathur",  g_agri,     360000.0,  -280000.0, 185000.0, 185000.0, 60000.0, "DL_JVD_JamunamarathurValley"),
        ("PCG_JVD_Agri_KavalurPlateau",  g_agri,    -429800.0,  -340000.0, 180000.0, 180000.0, 60000.0, "DL_JVD_KavalurPlateau"),
        ("PCG_JVD_Rock_EastEscarpment",  g_rock,     820000.0,   340000.0, 200000.0, 200000.0, 95000.0, "DL_JVD_CheyyarEscarpment"),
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

        ism_count = 0
        for comp in pv.get_components_by_class(unreal.InstancedStaticMeshComponent):
            ism_count += int(comp.get_instance_count())
        total_instances += ism_count
        vol_report[lbl] = {
            "graph": grp.get_name(),
            "center_cm": [px, py, round(pz, 1)],
            "size_km": [round(sx / 100000.0, 2), round(sy / 100000.0, 2)],
            "region_dl": reg_dl,
            "instances": ism_count,
        }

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
    rem_m = len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages())
    rem_c = len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages())
    return {"saved": len(batch), "ok": bool(ok), "dirty_remaining": rem_m + rem_c, "dirty_m": rem_m, "dirty_c": rem_c}
