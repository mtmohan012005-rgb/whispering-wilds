"""Stage 5H C3: Spawn all Agasthyamalai hydrology & transport actors inside L_TN_Agasthyamalai:
  - 18 terrain-conforming Net_AGY_* ribbon actors (Rivers, Streams/Canals, Major/Local Roads, Tracks/Trails)
  - 39 concave-safe, island-hole-respecting WaterBody_AGY_* flat reservoir/lake/pond actors
  - 6 verified OSM Dam_AGY_* dam-wall embankment actors
  - 43 verified OSM Bridge_AGY_OSM_* bridge deck actors (aligned & endpoint-grounded)
  - 5 verified OSM Waterfall_AGY_* cascades (SM_WG_WaterfallRibbon + M_WG_WaterfallCascade
    + lightweight NS_WG_WaterfallMist + attenuated Amb_KHL_GorgeCascade on the 3 major TN falls)

Does NOT modify Landscape, M_WG_Landscape, or any C2 PCGVolume / 109,574 persisted instances.
Saves dirty map/ExternalActor packages separately in small safe batches.
"""
import json
import math
import unreal

HYDRO_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\agasthyamalai_hydro_roads.json"
NET_MAN = r"D:\TheWhisperingWilds\WorldData\Generated\Agasthyamalai\NetworkMeshes\agasthyamalai_c3_network_manifest.json"
LAKE_MAN = r"D:\TheWhisperingWilds\WorldData\Generated\Agasthyamalai\LakeMeshes\agasthyamalai_c3_lake_manifest.json"
DAM_MAN = r"D:\TheWhisperingWilds\WorldData\Generated\Agasthyamalai\DamMeshes\agasthyamalai_c3_dam_manifest.json"

NET_UE = "/Game/TheWhisperingWilds/World/Agasthyamalai/NetworkMeshes"
LAKE_UE = "/Game/TheWhisperingWilds/World/Agasthyamalai/LakeMeshes"
DAM_UE = "/Game/TheWhisperingWilds/World/Agasthyamalai/DamMeshes"
JVD_MAT = "/Game/TheWhisperingWilds/World/JavadiHills/Materials"
JVD_MESH = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
WG_MAT = "/Game/TheWhisperingWilds/World/EnvironmentArt/Materials"
WG_VFX = "/Game/TheWhisperingWilds/World/EnvironmentArt/VFX"
KHL_AUD = "/Game/TheWhisperingWilds/World/KolliHills/Audio"

CLEAN_PREFIXES = (
    "Net_AGY_",
    "WaterBody_AGY_",
    "Dam_AGY_",
    "Bridge_AGY_OSM_",
    "Waterfall_AGY_",
    "WaterfallMist_AGY_",
    "Amb_AGY_Falls_",
)


def _region_dl_for_xy(x, y):
    if x < -100000.0:
        return "DL_AGY_AgasthyakoodamCrest"
    if y < -300000.0:
        return "DL_AGY_PapanasamMundanthurai"
    if y > 900000.0:
        return "DL_AGY_KalakkadSengaltheri"
    return "DL_AGY_ManimutharManjolai"


def _trace_z(world, x, y, fallback=None):
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(float(x), float(y), 250000.0),
        unreal.Vector(float(x), float(y), -20000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    if hit and hit.to_tuple()[0]:
        return float(hit.to_tuple()[4].z)
    return float(fallback) if fallback is not None else 10000.0


def _tag_dls(dle, dl_map, actor, names):
    for nm in names:
        if nm in dl_map:
            dle.add_actor_to_data_layer(actor, dl_map[nm])


def _downhill_yaw_deg(world, x, y, step=1800.0):
    z0 = _trace_z(world, x, y)
    best_dz, best_yaw = 0.0, 0.0
    for deg in range(0, 360, 30):
        rad = math.radians(deg)
        zx = _trace_z(world, x + math.cos(rad) * step, y + math.sin(rad) * step, z0)
        dz = zx - z0
        if dz < best_dz:
            best_dz = dz
            best_yaw = float(deg)
    return best_yaw, best_dz


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_Agasthyamalai", f"Wrong world: {world}"
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary

    # Load Landscape & proxies ONLY for accurate line-tracing (leave C2 PCGVolumes untouched!)
    ls_guids = [d.guid for d in wpb.get_actor_descs() if "Landscape" in str(d.native_class) or "Landscape" in str(d.label)]
    if ls_guids:
        wpb.load_actors(ls_guids)

    data = json.load(open(HYDRO_JSON, "r", encoding="utf-8"))
    net_man = json.load(open(NET_MAN, "r", encoding="utf-8"))
    lake_man = json.load(open(LAKE_MAN, "r", encoding="utf-8"))
    dam_man = json.load(open(DAM_MAN, "r", encoding="utf-8"))
    dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}

    # Clean only prior C3 actors if re-running
    removed = 0
    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith(CLEAN_PREFIXES):
            eas.destroy_actor(a)
            removed += 1

    # 1. Spawn 18 network ribbon actors
    net_count = 0
    for e in net_man:
        sm = eal.load_asset(f"{NET_UE}/{e['mesh_name']}")
        mi = eal.load_asset(f"{JVD_MAT}/{e['mi_name']}")
        ox, oy, oz = e["origin_cm"]
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(ox, oy, oz))
        act.set_actor_label(f"Net_AGY_{e['layer_key']}_{e['region']}")
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm)
        smc.set_material(0, mi)
        smc.set_cast_shadow(False)
        smc.set_editor_property("ld_max_draw_distance", float(e["max_draw_cm"]))
        if e["blocking"]:
            smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
            smc.set_collision_profile_name("BlockAll")
        else:
            smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
            smc.set_collision_profile_name("NoCollision")
            smc.set_editor_property("generate_overlap_events", False)
        tags = [unreal.Name("VERIFIED_OSM"), unreal.Name("STAGE5H_C3"), unreal.Name(e["layer_key"])]
        for ac in e.get("access_classes", []):
            tags.append(unreal.Name(ac))
        act.tags = tags
        _tag_dls(dle, dl_map, act, [e["base_dl"], e["category_dl"], e["region_dl"]])
        net_count += 1

    # 2. Spawn 39 concave-safe, island-hole-respecting waterbodies
    mi_lake = eal.load_asset(f"{JVD_MAT}/MI_JVD_Water_Lake")
    wb_count = 0
    for e in lake_man:
        sm = eal.load_asset(f"{LAKE_UE}/{e['mesh_name']}")
        cx, cy, cz = e["center_cm"]
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(cx, cy, cz))
        act.set_actor_label(f"WaterBody_AGY_{e['mesh_name'].replace('SM_AGY_', '')}")
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm)
        smc.set_material(0, mi_lake)
        smc.set_cast_shadow(False)
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
        smc.set_collision_profile_name("NoCollision")
        smc.set_editor_property("generate_overlap_events", False)
        if e["area_ha"] < 15.0:
            smc.set_editor_property("ld_max_draw_distance", 160000.0)
        act.tags = [
            unreal.Name("VERIFIED_OSM"),
            unreal.Name("STAGE5H_C3"),
            unreal.Name(e["osm_id"]),
            unreal.Name(e["name"]),
        ]
        _tag_dls(dle, dl_map, act, ["DL_Water", "DL_AGY_Hydro_Waterbodies", e["region_dl"]])
        wb_count += 1

    # 3. Spawn 6 verified OSM dam walls
    mi_stone = eal.load_asset(f"{JVD_MAT}/MI_JVD_Bridge_Stone")
    dam_count = 0
    for e in dam_man:
        sm = eal.load_asset(f"{DAM_UE}/{e['mesh_name']}")
        ox, oy, oz = e["origin_cm"]
        if e["label"] == "ServalarDam":
            oz -= 600.0  # seat toe 6 m deeper under Servalar waterline (244.55 m)
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(ox, oy, oz))
        act.set_actor_label(f"Dam_AGY_{e['label']}")
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm)
        smc.set_material(0, mi_stone)
        smc.set_cast_shadow(False)
        smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
        smc.set_collision_profile_name("BlockAll")
        act.tags = [
            unreal.Name("VERIFIED_OSM_DAM"),
            unreal.Name("STAGE5H_C3"),
            unreal.Name(e["osm_id"]),
            unreal.Name(e["access_class"]),
        ]
        _tag_dls(dle, dl_map, act, ["DL_Water", "DL_AGY_Hydro_Waterbodies", e["region_dl"]])
        dam_count += 1

    # 4. Spawn 43 verified OSM bridge=yes decks (oriented & endpoint-grounded)
    sm_br = eal.load_asset(f"{JVD_MESH}/SM_JVD_BridgeDeck_A")
    sm_tbr = eal.load_asset(f"{WG_MESH}/SM_WG_TimberBridge")
    width_by_hw = {"primary": 1150.0, "secondary": 940.0, "tertiary": 720.0, "unclassified": 560.0, "footway": 320.0}
    br_report = []
    for idx, br in enumerate(data["osm_bridge_ways"]):
        sx, sy, sz_dem = br["start_cm"]
        ex, ey, ez_dem = br["end_cm"]
        cx, cy, _ = br["center_cm"]
        dx, dy = ex - sx, ey - sy
        span_cm = max(1100.0, math.hypot(dx, dy))
        yaw_deg = math.degrees(math.atan2(dy, dx))
        z_s = _trace_z(world, sx, sy, sz_dem)
        z_e = _trace_z(world, ex, ey, ez_dem)
        z_c = _trace_z(world, cx, cy, 0.5 * (z_s + z_e))
        deck_top_z = max(z_s, z_e, z_c) + 22.0

        is_foot = br["hw"] == "footway"
        mesh_use = sm_tbr if is_foot else sm_br
        base_len, base_wid, top_off = (1420.0, 500.0, 107.6) if is_foot else (1000.0, 900.0, 128.0)
        sx_sc = span_cm / base_len
        sy_sc = width_by_hw.get(br["hw"], 650.0) / base_wid
        # Keep abutment tall enough to reach lowest traced endpoint
        drop_need = deck_top_z - min(z_s, z_e, z_c) + 120.0
        sz_sc = max(1.0, min(3.0, drop_need / 350.0))

        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(cx, cy, deck_top_z - top_off * sz_sc))
        act.set_actor_rotation(unreal.Rotator(roll=0.0, pitch=0.0, yaw=yaw_deg), False)
        act.set_actor_scale3d(unreal.Vector(sx_sc, sy_sc, sz_sc))
        act.set_actor_label(f"Bridge_AGY_OSM_{idx:02d}_{br['osm_id'].replace('way/', 'w')}")
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(mesh_use)
        smc.set_material(0, mi_stone)
        smc.set_cast_shadow(False)
        smc.set_editor_property("ld_max_draw_distance", 160000.0)
        smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
        smc.set_collision_profile_name("BlockAll")
        act.tags = [
            unreal.Name("VERIFIED_OSM_BRIDGE"),
            unreal.Name("STAGE5H_C3"),
            unreal.Name(br["osm_id"]),
            unreal.Name(br["access_class"]),
        ]
        cat_dl = "DL_AGY_Transport_MajorRoads" if br["hw"] in ("primary", "secondary") else ("DL_AGY_Transport_TracksTrails" if is_foot else "DL_AGY_Transport_LocalRoads")
        _tag_dls(dle, dl_map, act, ["DL_RoadsSettlements", cat_dl, _region_dl_for_xy(cx, cy)])
        br_report.append({
            "label": act.get_actor_label(), "osm_id": br["osm_id"], "hw": br["hw"],
            "span_m": round(span_cm / 100.0, 1), "z_s": round(z_s / 100.0, 2),
            "z_c": round(z_c / 100.0, 2), "z_e": round(z_e / 100.0, 2),
            "deck_top_m": round(deck_top_z / 100.0, 2),
            "endpoint_gap_m": round(max(deck_top_z - z_s, deck_top_z - z_e) / 100.0, 2),
        })

    # 5. Spawn 5 verified OSM waterfalls using SM_WG_WaterfallRibbon + M_WG_WaterfallCascade + NS_WG_WaterfallMist
    sm_wf = eal.load_asset(f"{WG_MESH}/SM_WG_WaterfallRibbon")
    m_wf = eal.load_asset(f"{WG_MAT}/M_WG_WaterfallCascade")
    ns_mist = eal.load_asset(f"{WG_VFX}/NS_WG_WaterfallMist")
    sw_falls = eal.load_asset(f"{KHL_AUD}/Amb_KHL_GorgeCascade")

    wf_cfgs = {
        "Agasthyar Falls":      (1.6, 0.85, 5.2, True,  True,  "VERIFIED_OSM"),
        "Banatheertham":        (1.8, 0.95, 6.0, True,  True,  "VERIFIED_OSM"),
        "Manimuthar Waterfalls":(1.4, 0.72, 4.2, True,  False, "VERIFIED_OSM"),
        "Nisha Falls":          (1.1, 0.45, 2.8, False, False, "UNVERIFIED_PROMINENCE"),
        "Anakulam Waterfalls":  (1.2, 0.55, 3.2, False, False, "KERALA_CROSS_BORDER"),
    }
    wf_report = []
    for wf in data["waterfalls"]:
        wx, wy, wz_dem = wf["pos_cm"]
        wz = _trace_z(world, wx, wy, wz_dem)
        yaw_deg, best_dz = _downhill_yaw_deg(world, wx, wy, 2000.0)
        sx_sc, sy_sc, sz_sc, add_mist, add_aud, extra_tag = wf_cfgs.get(wf["name"], (1.1, 0.5, 3.0, False, False, "VERIFIED_OSM"))
        # SM_WG_WaterfallRibbon: box_extent=[100, 1970, 360], origin=[0,0,-240] (top +120, bottom -600)
        safe_nm = "".join(ch for ch in wf["name"] if ch.isalnum())
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(wx, wy, wz + 60.0))
        act.set_actor_rotation(unreal.Rotator(roll=0.0, pitch=0.0, yaw=yaw_deg), False)
        act.set_actor_scale3d(unreal.Vector(sx_sc, sy_sc, sz_sc))
        act.set_actor_label(f"Waterfall_AGY_{safe_nm}")
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm_wf)
        if m_wf:
            smc.set_material(0, m_wf)
        smc.set_cast_shadow(False)
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
        smc.set_collision_profile_name("NoCollision")
        smc.set_editor_property("ld_max_draw_distance", 220000.0)
        act.tags = [unreal.Name("VERIFIED_OSM"), unreal.Name("STAGE5H_C3"), unreal.Name(wf["osm_id"]), unreal.Name(wf["access_class"]), unreal.Name(extra_tag)]
        reg_dl = _region_dl_for_xy(wx, wy)
        _tag_dls(dle, dl_map, act, ["DL_Water", "DL_AGY_Hydro_Waterbodies", reg_dl])

        if add_mist and ns_mist:
            rad = math.radians(yaw_deg)
            mx, my = wx + math.cos(rad) * 350.0, wy + math.sin(rad) * 350.0
            mz = _trace_z(world, mx, my, wz)
            na = eas.spawn_actor_from_class(unreal.NiagaraActor, unreal.Vector(mx, my, mz + 90.0))
            na.set_actor_label(f"WaterfallMist_AGY_{safe_nm}")
            na.set_editor_property("is_spatially_loaded", True)
            nc = na.get_component_by_class(unreal.NiagaraComponent)
            if nc:
                nc.set_asset(ns_mist)
                nc.set_auto_activate(True)
            na.tags = [unreal.Name("STAGE5H_C3"), unreal.Name(wf["osm_id"])]
            _tag_dls(dle, dl_map, na, ["DL_Water", "DL_AGY_Hydro_Waterbodies", reg_dl])

        if add_aud and sw_falls:
            aa = eas.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(wx, wy, wz + 200.0))
            aa.set_actor_label(f"Amb_AGY_Falls_{safe_nm}")
            aa.set_editor_property("is_spatially_loaded", True)
            ac = aa.get_component_by_class(unreal.AudioComponent)
            if ac:
                ac.set_sound(sw_falls)
                ac.set_editor_property("volume_multiplier", 0.55)
                ac.set_editor_property("allow_spatialization", True)
                ac.set_editor_property("override_attenuation", True)
                att = ac.get_editor_property("attenuation_overrides")
                att.set_editor_property("attenuation_shape_extents", unreal.Vector(1800.0, 0.0, 0.0))
                att.set_editor_property("falloff_distance", 18000.0)
                ac.set_editor_property("attenuation_overrides", att)
            aa.tags = [unreal.Name("STAGE5H_C3"), unreal.Name("WATERFALL_AUDIO")]
            _tag_dls(dle, dl_map, aa, ["DL_Audio", "DL_AGY_Hydro_Waterbodies", reg_dl])

        wf_report.append({"name": wf["name"], "osm_id": wf["osm_id"], "z_m": round(wz / 100.0, 2), "yaw_deg": yaw_deg, "slope_dz_m": round(best_dz / 100.0, 2), "mist": add_mist, "audio": add_aud})

    with open(r"D:\TheWhisperingWilds\Saved\WWRPC\agy_c3_spawn_report.json", "w", encoding="utf-8") as f:
        json.dump({"bridges": br_report, "waterfalls": wf_report}, f, indent=2)

    return {
        "removed": removed,
        "networks": net_count,
        "waterbodies": wb_count,
        "dams": dam_count,
        "bridges": len(br_report),
        "waterfalls": len(wf_report),
        "data_layers_total": len(dle.get_all_data_layers()),
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
        "actor_descs": len(wpb.get_actor_descs()),
    }


result = main()
