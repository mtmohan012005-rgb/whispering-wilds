"""Stage 5H Checkpoint 2: Build 8 Agasthyamalai-KMTR PCG Biome Graphs & 16 Focused PCGVolumes.

Every graph clones PCG_KAL_DryDeciduous -> 12 connected nodes / 12 connected edges:
  GetLandscape -> SurfaceSampler -> ForestMaxZ -> ForestMinZ -> ClearZoneDiff (PCGClearZone) ->
  NormalToDensity (Z) -> DensityFilter (biome slope window) -> DensityNoise -> TransformPoints ->
  StaticMeshSpawner.

Ecology basis: Champion & Seth (1968) / NTCA / KMTR forest types across 50.46 - 1,818.68 m.
NOTE: Reused Nanite=False meshes act as visual stand-ins for Cullenia, Hopea, Ochlandra,
Calophyllum, and Calamus species (species-level botanical mesh gap documented in C2 report).
Intel UHD D3D11 SM5 safe: distance-culled non-shadow undergrowth, zero overlapping/empty volumes.
"""
import math
import unreal

MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai"
SRC_TEMPLATE = "/Game/TheWhisperingWilds/World/KalrayanHills/PCG/PCG_KAL_DryDeciduous"
PCG_DIR = "/Game/TheWhisperingWilds/World/Agasthyamalai/PCG"

ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
JVD_MESH = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
KAL_MESH = "/Game/TheWhisperingWilds/World/KalrayanHills/Meshes"
KHL_MESH = "/Game/TheWhisperingWilds/World/KolliHills/Meshes"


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


def build_agy_graph(
    dest_name, min_z, max_z, ppsm, slope_lo, slope_hi,
    scale_min, scale_max, max_tilt_deg, uniform_scale,
    entries_cfg, noise_min=0.52, noise_max=1.0, seed=801,
):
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
            s.set_editor_property("looseness", 1.28)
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
            s.set_editor_property("offset_min", unreal.Vector(0.0, 0.0, -10.0))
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
        "seed": seed,
    }


def _trace_z(world, x_cm, y_cm):
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(x_cm, y_cm, 380000.0),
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


def _get_graph_specs():
    return {
        "PCG_AGY_Evergreen_Lowland": (
            18000.0, 72000.0, 0.0028, _cos_deg(32.0), 1.0,
            (0.76, 0.76, 0.82), (1.30, 1.30, 1.38), 3.0, False,
            [
                (f"{ANM_MESH}/SM_ANM_RainforestGiant_A", 110, 21000, 34000, True, True),
                (f"{ANM_MESH}/SM_ANM_DeciduousTree_A",   75, 20000, 32000, True, True),
                (f"{ANM_MESH}/SM_ANM_PalmUndergrowth_A", 70,  6500, 11500, False, False),
                (f"{WG_MESH}/SM_WG_Fern_A",              65,  5500, 10000, False, False),
                (f"{JVD_MESH}/SM_JVD_ExposedRoots_A",    22,  7500, 12500, False, False),
                (f"{JVD_MESH}/SM_JVD_FallenLog_A",       16,  9000, 14500, False, True),
            ], 801,
        ),
        "PCG_AGY_Evergreen_MidElevation": (
            65000.0, 135000.0, 0.0030, _cos_deg(34.0), 1.0,
            (0.78, 0.78, 0.84), (1.28, 1.28, 1.35), 3.5, False,
            [
                (f"{ANM_MESH}/SM_ANM_RainforestGiant_A", 120, 21000, 34000, True, True),
                (f"{WG_MESH}/SM_WG_SholaTree_A",          80, 20000, 32000, True, True),
                (f"{ANM_MESH}/SM_ANM_MossCliff_A",        28, 15000, 26000, False, True),
                (f"{WG_MESH}/SM_WG_Fern_A",               78,  5500, 10000, False, False),
                (f"{JVD_MESH}/SM_JVD_FallenLog_A",        18,  9000, 14500, False, True),
            ], 811,
        ),
        "PCG_AGY_SemiEvergreen": (
            22000.0, 95000.0, 0.0028, _cos_deg(30.0), 1.0,
            (0.74, 0.74, 0.80), (1.26, 1.26, 1.32), 3.5, False,
            [
                (f"{ANM_MESH}/SM_ANM_DeciduousTree_A",   105, 20000, 32000, True, True),
                (f"{ANM_MESH}/SM_ANM_RainforestGiant_A",  65, 21000, 33000, True, True),
                (f"{KAL_MESH}/SM_KAL_TeakTree_A",         55, 20000, 31000, True, True),
                (f"{ANM_MESH}/SM_ANM_BambooClump_A",      45, 16000, 26000, True, False),
                (f"{WG_MESH}/SM_WG_Fern_A",               58,  5500, 10000, False, False),
            ], 821,
        ),
        "PCG_AGY_MoistDeciduous": (
            10000.0, 70000.0, 0.0026, _cos_deg(28.0), 1.0,
            (0.72, 0.72, 0.78), (1.28, 1.28, 1.34), 3.8, False,
            [
                (f"{KAL_MESH}/SM_KAL_DeciduousTree_A",   110, 20000, 32000, True, True),
                (f"{KAL_MESH}/SM_KAL_TeakTree_A",         75, 20000, 32000, True, True),
                (f"{KHL_MESH}/SM_KHL_DryDeciduous_A",     55, 19000, 30000, True, True),
                (f"{JVD_MESH}/SM_JVD_ScrubBush_A",        62,  6500, 11500, False, False),
                (f"{WG_MESH}/SM_WG_DeadwoodSnag_A",       14, 12000, 20000, False, True),
            ], 831,
        ),
        "PCG_AGY_SholaForest": (
            125000.0, 180000.0, 0.0034, _cos_deg(36.0), 1.0,
            (0.72, 0.72, 0.76), (1.22, 1.22, 1.24), 4.0, False,
            [
                (f"{WG_MESH}/SM_WG_SholaTree_A",          95, 21000, 33000, True, True),
                (f"{WG_MESH}/SM_WG_SholaTree_B",          70, 21000, 33000, True, True),
                (f"{KAL_MESH}/SM_KAL_SholaTree_A",        65, 19000, 31000, True, True),
                (f"{WG_MESH}/SM_WG_Fern_A",               85,  5500, 10000, False, False),
                (f"{JVD_MESH}/SM_JVD_ExposedRoots_A",     24,  7500, 12500, False, False),
                (f"{JVD_MESH}/SM_JVD_FallenLog_A",        18,  9000, 14500, False, True),
            ], 841,
        ),
        "PCG_AGY_MontaneGrassland": (
            122000.0, 182000.0, 0.0040, _cos_deg(38.0), 1.0,
            (0.74, 0.74, 0.76), (1.30, 1.30, 1.24), 4.5, False,
            [
                (f"{WG_MESH}/SM_WG_GrassClump_A",        185,  6500, 11500, False, False),
                (f"{JVD_MESH}/SM_JVD_ScrubBush_A",        44,  6500, 11500, False, False),
                (f"{KAL_MESH}/SM_KAL_SholaTree_A",        16, 18000, 28000, True, True),
                (f"{KAL_MESH}/SM_KAL_CharnockiteRock_A",  34, 14000, 24000, False, True),
            ], 851,
        ),
        "PCG_AGY_BambooCane": (
            25000.0, 105000.0, 0.0032, _cos_deg(32.0), 1.0,
            (0.76, 0.76, 0.80), (1.28, 1.28, 1.32), 3.5, False,
            [
                (f"{ANM_MESH}/SM_ANM_BambooClump_A",     110, 17000, 28000, True, False),
                (f"{JVD_MESH}/SM_JVD_BambooCluster_A",    95, 16500, 27000, True, False),
                (f"{ANM_MESH}/SM_ANM_PalmUndergrowth_A",  65,  6500, 11500, False, False),
                (f"{WG_MESH}/SM_WG_Fern_A",               58,  5500, 10000, False, False),
                (f"{ANM_MESH}/SM_ANM_RiverBoulder_A",     26, 12000, 20000, False, True),
            ], 861,
        ),
        "PCG_AGY_RiparianForest": (
            5500.0, 48000.0, 0.0036, _cos_deg(24.0), 1.0,
            (0.76, 0.76, 0.80), (1.26, 1.26, 1.30), 3.0, False,
            [
                (f"{ANM_MESH}/SM_ANM_RiverReed_A",       120,  6500, 11500, False, False),
                (f"{JVD_MESH}/SM_JVD_BambooCluster_A",    60, 16000, 26000, True, False),
                (f"{ANM_MESH}/SM_ANM_DeciduousTree_A",    40, 20000, 31000, True, True),
                (f"{WG_MESH}/SM_WG_Fern_A",               72,  5500, 10000, False, False),
                (f"{ANM_MESH}/SM_ANM_RiverBoulder_A",     55, 12000, 20000, False, True),
            ], 871,
        ),
    }


# 16 focused non-overlapping PCGVolumes across 32.256 km (-1612800 .. +1612800 cm)
VOLUMES_CFG = [
    ("PCG_AGY_EvergreenLow_Banatheertham", "PCG_AGY_Evergreen_Lowland",      -420000.0,   80000.0, 170000.0, 170000.0,  90000.0, "DL_AGY_PapanasamMundanthurai"),
    ("PCG_AGY_EvergreenLow_ServalarWest",  "PCG_AGY_Evergreen_Lowland",      -680000.0, -480000.0, 170000.0, 170000.0,  95000.0, "DL_AGY_PapanasamMundanthurai"),
    ("PCG_AGY_EvergreenMid_KaraiyarS",     "PCG_AGY_Evergreen_MidElevation", -520000.0,  340000.0, 175000.0, 175000.0, 110000.0, "DL_AGY_AgasthyakoodamCrest"),
    ("PCG_AGY_EvergreenMid_KalakkadW",     "PCG_AGY_Evergreen_MidElevation", 1060000.0,  960000.0, 175000.0, 175000.0, 105000.0, "DL_AGY_KalakkadSengaltheri"),
    ("PCG_AGY_SemiEvg_MundanthuraiS",      "PCG_AGY_SemiEvergreen",           -80000.0, -280000.0, 170000.0, 170000.0,  85000.0, "DL_AGY_PapanasamMundanthurai"),
    ("PCG_AGY_SemiEvg_ManimutharGhat",     "PCG_AGY_SemiEvergreen",           520000.0,  160000.0, 170000.0, 170000.0,  95000.0, "DL_AGY_ManimutharManjolai"),
    ("PCG_AGY_MoistDec_PapanasamW",        "PCG_AGY_MoistDeciduous",          180000.0, -980000.0, 170000.0, 170000.0,  85000.0, "DL_AGY_PapanasamMundanthurai"),
    ("PCG_AGY_MoistDec_SengaltheriE",      "PCG_AGY_MoistDeciduous",         1280000.0,  860000.0, 170000.0, 170000.0,  85000.0, "DL_AGY_KalakkadSengaltheri"),
    ("PCG_AGY_Shola_AgasthyaSlope",        "PCG_AGY_SholaForest",            -560000.0,  660000.0, 160000.0, 160000.0,  95000.0, "DL_AGY_AgasthyakoodamCrest"),
    ("PCG_AGY_Shola_KodayarNorth",         "PCG_AGY_SholaForest",             160000.0,  760000.0, 160000.0, 160000.0,  90000.0, "DL_AGY_ManimutharManjolai"),
    ("PCG_AGY_Grass_AgasthyaCrest",        "PCG_AGY_MontaneGrassland",       -920000.0,  160000.0, 155000.0, 155000.0, 115000.0, "DL_AGY_AgasthyakoodamCrest"),
    ("PCG_AGY_Grass_KakkachiRidge",        "PCG_AGY_MontaneGrassland",        440000.0,  940000.0, 155000.0, 155000.0,  85000.0, "DL_AGY_ManimutharManjolai"),
    ("PCG_AGY_Bamboo_PothigaiRavine",      "PCG_AGY_BambooCane",             -220000.0,  360000.0, 155000.0, 155000.0,  95000.0, "DL_AGY_PapanasamMundanthurai"),
    ("PCG_AGY_Bamboo_ManjolaiFoothill",    "PCG_AGY_BambooCane",              960000.0,  460000.0, 155000.0, 155000.0,  95000.0, "DL_AGY_ManimutharManjolai"),
    ("PCG_AGY_Riparian_ThamirabaraniMid",  "PCG_AGY_RiparianForest",          140000.0, -760000.0, 150000.0, 150000.0,  75000.0, "DL_AGY_PapanasamMundanthurai"),
    ("PCG_AGY_Riparian_ManimutharRiver",   "PCG_AGY_RiparianForest",          620000.0, -480000.0, 150000.0, 150000.0,  75000.0, "DL_AGY_ManimutharManjolai"),
]


def _ensure_ready():
    wpb = unreal.WorldPartitionBlueprintLibrary
    world = unreal.EditorLevelLibrary.get_editor_world()
    if not world or world.get_name() != "L_TN_Agasthyamalai":
        raise RuntimeError("L_TN_Agasthyamalai must be open")
    guids = [d.guid for d in wpb.get_actor_descs()]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)
    return world


def build_all_graphs():
    _ensure_ready()
    graphs_meta = {}
    for gname, args in _get_graph_specs().items():
        # Explicitly bind last tuple element to seed (leaving noise_min=0.52, noise_max=1.0!)
        _, meta = build_agy_graph(gname, *args[:-1], noise_min=0.52, noise_max=1.0, seed=args[-1])
        graphs_meta[gname] = meta
    return {"graph_count": len(graphs_meta), "graphs": graphs_meta}


def fix_graph_noise_and_seeds():
    """Patch existing 8 PCG_AGY_* graphs in-place: restore noise_min=0.52, noise_max=1.0, distinct seeds."""
    eal = unreal.EditorAssetLibrary
    report = {}
    for gname, args in _get_graph_specs().items():
        seed = int(args[-1])
        path = f"{PCG_DIR}/{gname}"
        g = unreal.load_asset(path)
        if not g:
            raise RuntimeError(f"Missing {path}")
        g.modify()
        for node in g.nodes:
            s = node.get_settings()
            cname = s.get_class().get_name()
            if cname == "PCGSurfaceSamplerSettings":
                s.set_editor_property("seed", seed)
            elif cname == "PCGAttributeNoiseSettings":
                s.set_editor_property("noise_min", 0.52)
                s.set_editor_property("noise_max", 1.0)
                s.set_editor_property("seed", seed + 17)
            elif cname == "PCGTransformPointsSettings":
                s.set_editor_property("seed", seed + 31)
            elif cname == "PCGStaticMeshSpawnerSettings":
                s.set_editor_property("seed", seed + 53)
        eal.save_loaded_asset(g, False)
        report[gname] = {"seed": seed, "noise": [0.52, 1.0]}
    return report


def generate_volumes(only_labels=None):
    import time
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    world = _ensure_ready()
    dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}

    if only_labels is None:
        for a in list(eas.get_all_level_actors()):
            if a.get_actor_label().startswith("PCG_AGY_"):
                eas.destroy_actor(a)
        targets = VOLUMES_CFG
    else:
        targets = [v for v in VOLUMES_CFG if v[0] in only_labels]
        for a in list(eas.get_all_level_actors()):
            if a.get_actor_label() in only_labels:
                eas.destroy_actor(a)

    vol_report = {}
    total_instances = 0
    t0 = time.time()
    for lbl, gname, px, py, sx, sy, sz, reg_dl in targets:
        grp = unreal.load_asset(f"{PCG_DIR}/{gname}")
        if not grp:
            raise RuntimeError(f"Missing graph {PCG_DIR}/{gname}")
        pz = _trace_z(world, px, py)
        vt0 = time.time()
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
        dt = round(time.time() - vt0, 2)
        total_instances += cnt
        vol_report[lbl] = {
            "graph": gname,
            "center_cm": [px, py, round(pz, 1)],
            "size_cm": [sx, sy, sz],
            "region_dl": reg_dl,
            "instances": cnt,
            "gen_sec": dt,
        }

    # Check AABB overlaps among all PCG_AGY_ volumes in level
    vols = [a for a in eas.get_all_level_actors() if a.get_actor_label().startswith("PCG_AGY_")]
    overlaps = []
    for i in range(len(vols)):
        oi, ei = vols[i].get_actor_bounds(False)
        for j in range(i + 1, len(vols)):
            oj, ej = vols[j].get_actor_bounds(False)
            if abs(oi.x - oj.x) < (ei.x + ej.x) and abs(oi.y - oj.y) < (ei.y + ej.y) and abs(oi.z - oj.z) < (ei.z + ej.z):
                overlaps.append((vols[i].get_actor_label(), vols[j].get_actor_label()))

    return {
        "volume_count": len(vol_report),
        "empty_volumes": [k for k, v in vol_report.items() if v["instances"] == 0],
        "overlaps": overlaps,
        "total_instances": total_instances,
        "total_gen_sec": round(time.time() - t0, 2),
        "volumes": vol_report,
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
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
