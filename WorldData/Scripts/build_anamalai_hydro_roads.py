"""Spawn Stage 5B L_TN_Anamalai WaterZone, Sholayar Reservoir, Rivers, Gorge Waterfall, Roads, Trails & Bridges."""

import json
import math
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\anamalai_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_Anamalai"

lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_Anamalai" not in world.get_path_name():
    lsys.load_level(MAP_UE)
    world = unreal.EditorLevelLibrary.get_editor_world()
wpbl = unreal.WorldPartitionBlueprintLibrary
_guids = [d.guid for d in wpbl.get_actor_descs()]
if _guids:
    wpbl.load_actors(_guids)

data = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
wp = data["waypoints"]
routes = data["routes"]
crossings = data["crossings"]

dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}


def tag_dls(actor, dl_keys):
    for k in dl_keys:
        if k in dl_map:
            dle.add_actor_to_data_layer(actor, dl_map[k])


def region_dl_for_xy(x, y):
    if x < -140000.0 and y < 20000.0:
        return "DL_ANM_SholayarGorge"
    if x > 80000.0 and y < -20000.0:
        return "DL_ANM_TopslipDeciduous"
    if x > 140000.0 and y > 110000.0:
        return "DL_ANM_GrassHills"
    return "DL_ANM_ValparaiRainforest"


PREFIXES = (
    "WaterZone_ANM", "WaterBodyLake_ANM_", "WaterBodyRiver_ANM_",
    "WaterfallRibbon_ANM_", "WaterfallRock_ANM_", "WaterfallMist_ANM_", "Amb_ANM_Waterfall",
    "RoadSeg_ANM_", "TrailSeg_ANM_", "Bridge_ANM_", "Signpost_ANM_",
    "Milestone_ANM_", "Cairn_ANM_", "ClearZone_ANM_",
)
removed = 0
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)
        removed += 1


def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, 0.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    if hit and hit.to_tuple()[0]:
        return float(hit.to_tuple()[4].z)
    return 111000.0


sm_road = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_RoadSegment")
sm_trail = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TrailSegment")
sm_wfall = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WaterfallRibbon")
sm_bridge = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TimberBridge")
sm_sign = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WoodenSignpost")
sm_mile = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_MilestonePost")
sm_cairn = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_CairnStones")
sm_cube = unreal.load_asset("/Engine/BasicShapes/Cube")
ns_mist = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_WaterfallMist")
snd_river = unreal.load_asset("/Game/TheWhisperingWilds/World/Anamalai/Audio/Amb_ANM_MonsoonRiver")
sm_moss_cliff = unreal.load_asset("/Game/TheWhisperingWilds/World/Anamalai/Meshes/SM_ANM_MossCliff_A")


def spawn_clear_box(label, x, y, z, sx, sy, sz, yaw=0.0):
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
    act.set_actor_label(label)
    act.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
    act.set_actor_scale3d(unreal.Vector(sx / 100.0, sy / 100.0, sz / 100.0))
    smc = act.get_component_by_class(unreal.StaticMeshComponent)
    smc.set_static_mesh(sm_cube)
    smc.set_visibility(False)
    smc.set_hidden_in_game(True)
    smc.set_cast_shadow(False)
    smc.set_collision_profile_name("NoCollision")
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    smc.set_editor_property("generate_overlap_events", False)
    act.tags = [unreal.Name("PCGClearZone")]
    tag_dls(act, ["DL_Vegetation", region_dl_for_xy(x, y)])
    return act


# =========================================================================
# 1. HYDROLOGY (DL_Water): Non-carving WaterZone + Reservoir + Gorge Pool + Rivers
# =========================================================================
wz = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.WaterZone, unreal.Vector(0.0, 0.0, 110000.0))
wz.set_actor_label("WaterZone_ANM")
wz.set_editor_property("zone_extent", unreal.Vector2D(860000.0, 860000.0))
wz.set_editor_property("is_spatially_loaded", False)
tag_dls(wz, ["DL_Water"])


def build_water_lake(name, cx, cy, rx, ry, z_offset_cm=155.0, n_pts=14):
    gz = trace_z(cx, cy)
    lz = gz + z_offset_cm
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.WaterBodyLake, unreal.Vector(cx, cy, lz))
    act.set_actor_label(name)
    wbc = act.get_water_body_component()
    try:
        wbc.set_editor_property("affects_landscape", False)
    except Exception:
        pass
    wbc.set_water_zone_override(wz)
    wbc.set_editor_property("always_generate_water_mesh_tiles", True)
    wsc = act.get_water_spline()
    pts = [unreal.Vector(cx + rx * math.cos(2.0 * math.pi * i / n_pts), cy + ry * math.sin(2.0 * math.pi * i / n_pts), lz) for i in range(n_pts)]
    wsc.set_spline_world_points(pts)
    wsc.update_spline()
    wbc.set_water_body_static_mesh_enabled(False)
    wbc.on_water_body_changed(True, True)
    wbc.set_water_body_static_mesh_enabled(True)
    wbc.on_water_body_changed(True, True)
    act.on_water_body_changed(True, True)
    tag_dls(act, ["DL_Water", region_dl_for_xy(cx, cy)])
    spawn_clear_box(f"ClearZone_ANM_{name}", cx, cy, lz, rx * 1.45, ry * 1.45, 6000.0)
    return lz


lz_sholayar = build_water_lake("WaterBodyLake_ANM_Sholayar", wp["Sholayar_Reservoir_Center"]["x"], wp["Sholayar_Reservoir_Center"]["y"], 46000.0, 36000.0, z_offset_cm=240.0)
lz_gorge = build_water_lake("WaterBodyLake_ANM_GorgePool", -362600.0, -370000.0, 11500.0, 13000.0, z_offset_cm=195.0)


def build_water_river(name, raw_pts, extra_z=85.0):
    sampled = []
    prev_z = None
    step_i = max(1, len(raw_pts) // 16)
    for i in range(0, len(raw_pts), step_i):
        x, y = raw_pts[i][0], raw_pts[i][1]
        z = trace_z(x, y) + extra_z
        if prev_z is not None:
            z = min(z, prev_z - 25.0)
        prev_z = z
        sampled.append(unreal.Vector(x, y, z))
    ex, ey = raw_pts[-1][0], raw_pts[-1][1]
    ez = min(trace_z(ex, ey) + extra_z, prev_z - 25.0 if prev_z else 110000.0)
    sampled.append(unreal.Vector(ex, ey, ez))

    mid = sampled[len(sampled) // 2]
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.WaterBodyRiver, mid)
    act.set_actor_label(name)
    wbc = act.get_water_body_component()
    try:
        wbc.set_editor_property("affects_landscape", False)
    except Exception:
        pass
    wbc.set_water_zone_override(wz)
    wbc.set_editor_property("always_generate_water_mesh_tiles", True)
    wsc = act.get_water_spline()
    wsc.set_spline_world_points(sampled)
    wsc.update_spline()
    wbc.set_water_body_static_mesh_enabled(False)
    wbc.on_water_body_changed(True, True)
    wbc.set_water_body_static_mesh_enabled(True)
    wbc.on_water_body_changed(True, True)
    act.on_water_body_changed(True, True)
    tag_dls(act, ["DL_Water", region_dl_for_xy(mid.x, mid.y)])

    for idx in range(0, len(sampled) - 1, 2):
        p0, p1 = sampled[idx], sampled[idx + 1]
        m = (p0 + p1) * 0.5
        seg_l = max(800.0, (p1 - p0).length() * 1.45)
        yaw = math.degrees(math.atan2(p1.y - p0.y, p1.x - p0.x))
        spawn_clear_box(f"ClearZone_ANM_Riv_{name}_{idx:02d}", m.x, m.y, m.z, seg_l, 2200.0, 2600.0, yaw=yaw)
    return sampled


build_water_river("WaterBodyRiver_ANM_GrassHillsStream", routes["River_GrassHills_to_Confluence"], extra_z=85.0)
build_water_river("WaterBodyRiver_ANM_ValparaiRiver", routes["River_Confluence_to_Sholayar"], extra_z=85.0)
build_water_river("WaterBodyRiver_ANM_GorgeSpillway", routes["River_GorgeSpillway_to_Crest"], extra_z=85.0)
build_water_river("WaterBodyRiver_ANM_GorgeOutflow", routes["River_GorgePlunge_to_Sink"], extra_z=90.0)


# =========================================================================
# 2. SHOLAYAR GORGE WATERFALL CASCADE + MIST + RIVER AUDIO
# =========================================================================
wf_crest = wp["Sholayar_Gorge_Crest"]
wf_plunge_x, wf_plunge_y = -362600.0, -370000.0
n_wf = 10
wf_pts = []
for i in range(n_wf + 1):
    t = i / float(n_wf)
    x = wf_crest["x"] + (wf_plunge_x - wf_crest["x"]) * t
    y = wf_crest["y"] + (wf_plunge_y - wf_crest["y"]) * t
    gz = trace_z(x, y)
    z_lin = wf_crest["z"] * (1.0 - t) + lz_gorge * t
    z = max(gz + 115.0, 0.5 * z_lin + 0.5 * (gz + 115.0)) if 0 < i < n_wf else (wf_crest["z"] + 55.0 if i == 0 else lz_gorge)
    wf_pts.append(unreal.Vector(x, y, z))

for i in range(len(wf_pts) - 1):
    p0, p1 = wf_pts[i], wf_pts[i + 1]
    t0 = (wf_pts[min(i + 1, len(wf_pts) - 1)] - wf_pts[max(i - 1, 0)]) * 0.4
    t1 = (wf_pts[min(i + 2, len(wf_pts) - 1)] - wf_pts[i]) * 0.4
    sma = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.SplineMeshActor, p0)
    sma.set_actor_label(f"WaterfallRibbon_ANM_{i:02d}")
    sma.set_editor_property("enable_auto_lod_generation", False)
    smc = sma.spline_mesh_component
    smc.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
    smc.set_static_mesh(sm_wfall)
    smc.set_forward_axis(unreal.SplineMeshAxis.X, True)
    smc.set_start_scale(unreal.Vector2D(1.85, 1.15), False)
    smc.set_end_scale(unreal.Vector2D(2.15, 1.20), False)
    smc.set_start_and_end(unreal.Vector(0, 0, 0), t0, p1 - p0, t1, True)
    smc.set_cast_shadow(False)
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    tag_dls(sma, ["DL_Water", "DL_ANM_SholayarGorge"])
    if sm_moss_cliff and i % 2 == 1:
        dir_wf = p1 - p0
        dlen = max(1.0, math.hypot(dir_wf.x, dir_wf.y))
        nx, ny = -dir_wf.y / dlen, dir_wf.x / dlen
        yaw_wf = math.degrees(math.atan2(dir_wf.y, dir_wf.x))
        for s_tag, sign in (("L", 1.0), ("R", -1.0)):
            rx, ry = p0.x + nx * 850.0 * sign, p0.y + ny * 850.0 * sign
            rz = trace_z(rx, ry) - 120.0
            ra = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(rx, ry, rz))
            ra.set_actor_label(f"WaterfallRock_ANM_{i:02d}_{s_tag}")
            ra.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw_wf + (25.0 * sign), roll=0.0), True)
            ra.set_actor_scale3d(unreal.Vector(2.2, 2.2, 2.6))
            ra.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_moss_cliff)
            tag_dls(ra, ["DL_Water", "DL_ANM_SholayarGorge"])

if ns_mist:
    for lbl, loc, sc in [
        ("WaterfallMist_ANM_Crest", wf_pts[0] + unreal.Vector(0, 0, 220), unreal.Vector(5.5, 5.5, 4.5)),
        ("WaterfallMist_ANM_Plunge", wf_pts[-1] + unreal.Vector(0, 0, 480), unreal.Vector(10.0, 10.0, 7.5)),
    ]:
        na = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.NiagaraActor, loc)
        na.set_actor_label(lbl)
        na.set_actor_scale3d(sc)
        na.get_component_by_class(unreal.NiagaraComponent).set_asset(ns_mist)
        tag_dls(na, ["DL_Water", "DL_ANM_SholayarGorge"])

if snd_river:
    for lbl, loc in [
        ("Amb_ANM_WaterfallCrest", wf_pts[0]),
        ("Amb_ANM_WaterfallPlunge", wf_pts[-1]),
        ("Amb_ANM_ValparaiRiverSound", unreal.Vector(wp["Valparai_Timber_Station"]["x"], wp["Valparai_Timber_Station"]["y"] + 4500.0, wp["Valparai_Timber_Station"]["z"])),
    ]:
        sa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, loc)
        sa.set_actor_label(lbl)
        sa.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_river)
        tag_dls(sa, ["DL_Audio", region_dl_for_xy(loc.x, loc.y)])


# =========================================================================
# 3. MOUNTAIN HIGHWAYS, FOREST TRAILS, BRIDGES & SIGNPOSTS
# =========================================================================
_SETTLEMENT_CENTERS = [
    (wp["Valparai_Timber_Station"]["x"], wp["Valparai_Timber_Station"]["y"], 2200.0),
    (wp["Topslip_Range_Camp"]["x"], wp["Topslip_Range_Camp"]["y"], 2000.0),
    (wp["Sholayar_Reservoir_Watch"]["x"], wp["Sholayar_Reservoir_Watch"]["y"], 1600.0),
    (wp["GrassHills_Peak_Lookout"]["x"], wp["GrassHills_Peak_Lookout"]["y"], 1400.0),
]


def _inside_hub_plaza(x, y):
    return any(math.hypot(x - hx, y - hy) < hr for hx, hy, hr in _SETTLEMENT_CENTERS)


def build_spline_corridor(route_name, pts_raw, sm_mesh, prefix, stride=1, lift_cm=-10.0):
    pts_sub = [pts_raw[i] for i in range(0, len(pts_raw), stride)]
    if pts_sub[-1] != pts_raw[-1]:
        pts_sub.append(pts_raw[-1])

    # Trim endpoints inside settlement building footprints, then subdivide long spans <= 24m for tight terrain hugging
    trimmed = [(float(p[0]), float(p[1])) for p in pts_sub if not _inside_hub_plaza(float(p[0]), float(p[1]))]
    if len(trimmed) < 2:
        trimmed = [(float(p[0]), float(p[1])) for p in pts_sub]

    dense_xy = [trimmed[0]]
    for i in range(len(trimmed) - 1):
        x0, y0 = trimmed[i]
        x1, y1 = trimmed[i + 1]
        n_div = max(1, int(math.ceil(math.hypot(x1 - x0, y1 - y0) / 2400.0)))
        for k in range(1, n_div + 1):
            t = k / float(n_div)
            dense_xy.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t))

    vec_pts = []
    n_p = len(dense_xy)
    for idx, (x, y) in enumerate(dense_xy):
        end_taper = -140.0 if (idx == 0 or idx == n_p - 1) else 0.0
        vec_pts.append(unreal.Vector(x, y, trace_z(x, y) + lift_cm + end_taper))

    segs = 0
    for i in range(len(vec_pts) - 1):
        p0, p1 = vec_pts[i], vec_pts[i + 1]
        dp = p1 - p0
        # Full-span Hermite tangent tracks terrain chords cleanly without skirt exposure
        tan0 = dp
        tan1 = dp
        sma = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.SplineMeshActor, p0)
        sma.set_actor_label(f"{prefix}_{route_name}_{i:02d}")
        sma.set_editor_property("enable_auto_lod_generation", False)
        smc = sma.spline_mesh_component
        smc.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
        smc.set_static_mesh(sm_mesh)
        smc.set_forward_axis(unreal.SplineMeshAxis.X, True)
        smc.set_start_and_end(unreal.Vector(0, 0, 0), tan0, p1 - p0, tan1, True)
        smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
        smc.set_collision_profile_name("BlockAll")
        tag_dls(sma, ["DL_RoadsSettlements", region_dl_for_xy(p0.x, p0.y)])
        segs += 1

        if i % 2 == 0:
            mid = (p0 + p1) * 0.5
            seg_len = max(700.0, (p1 - p0).length() * 2.4)
            yaw = math.degrees(math.atan2(p1.y - p0.y, p1.x - p0.x))
            w_clear = 1800.0 if sm_mesh == sm_road else 950.0
            spawn_clear_box(f"ClearZone_ANM_{route_name}_{i:02d}", mid.x, mid.y, mid.z, seg_len, w_clear, 2600.0, yaw=yaw)

        if i > 0 and i % 6 == 0:
            dir_v = (p1 - p0) / max(1.0, (p1 - p0).length())
            side = unreal.Vector(-dir_v.y, dir_v.x, 0.0) * (500.0 if sm_mesh == sm_road else 260.0)
            px, py = p0.x + side.x, p0.y + side.y
            pz = trace_z(px, py)
            yaw = math.degrees(math.atan2(dir_v.y, dir_v.x))
            prop_sm = sm_mile if sm_mesh == sm_road else sm_cairn
            lbl_p = f"{'Milestone' if sm_mesh == sm_road else 'Cairn'}_ANM_{route_name}_{i:02d}"
            pa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(px, py, pz))
            pa.set_actor_label(lbl_p)
            pa.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
            pa.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(prop_sm)
            tag_dls(pa, ["DL_RoadsSettlements", region_dl_for_xy(px, py)])
    return segs


road_stats = {}
for rname, key, mesh, pref, stride in [
    ("SW_Valparai", "Road_SW_to_Valparai", sm_road, "RoadSeg_ANM", 1),
    ("Valparai_Sholayar", "Road_Valparai_to_Sholayar", sm_road, "RoadSeg_ANM", 1),
    ("Valparai_Topslip", "Road_Valparai_to_Topslip", sm_road, "RoadSeg_ANM", 1),
    ("Valparai_GrassHills", "Trail_Valparai_to_GrassHills", sm_trail, "TrailSeg_ANM", 1),
    ("Sholayar_Gorge", "Trail_Sholayar_to_GorgeOverlook", sm_trail, "TrailSeg_ANM", 1),
    ("Topslip_EastValley", "Trail_Topslip_to_EastValley", sm_trail, "TrailSeg_ANM", 1),
]:
    road_stats[rname] = build_spline_corridor(rname, routes[key], mesh, pref, stride=stride)

# 3 Bridges over Anamalai streams & approaches
c_val = crossings["Bridge_ValparaiApproach"]
c_ev = crossings["Bridge_EastValleyCrossing"]
bridge_defs = [
    ("Bridge_ANM_ValparaiApproach", c_val["road_pt"][0], c_val["road_pt"][1], 34.0),
    ("Bridge_ANM_EastValley", c_ev["road_pt"][0], c_ev["road_pt"][1], 88.0),
    ("Bridge_ANM_GrassHillsApproach", 245000.0, 185000.0, 132.0),
]
for bname, bx, by, byaw in bridge_defs:
    bz = trace_z(bx, by) + 125.0
    ba = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(bx, by, bz))
    ba.set_actor_label(bname)
    ba.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=byaw, roll=0.0), True)
    ba.set_actor_scale3d(unreal.Vector(1.35, 1.45, 1.1))
    ba.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_bridge)
    tag_dls(ba, ["DL_RoadsSettlements", region_dl_for_xy(bx, by)])
    spawn_clear_box(f"ClearZone_ANM_{bname}", bx, by, bz, 2600.0, 2200.0, 2400.0, yaw=byaw)

signposts = [
    ("Signpost_ANM_ValparaiStation", wp["Valparai_Timber_Station"]["x"] + 850.0, wp["Valparai_Timber_Station"]["y"] - 650.0, 45.0),
    ("Signpost_ANM_SholayarWatch", wp["Sholayar_Reservoir_Watch"]["x"] + 700.0, wp["Sholayar_Reservoir_Watch"]["y"] + 450.0, 145.0),
    ("Signpost_ANM_TopslipCamp", wp["Topslip_Range_Camp"]["x"] - 650.0, wp["Topslip_Range_Camp"]["y"] + 500.0, -45.0),
    ("Signpost_ANM_KadamparaiHamlet", wp["Kadamparai_Ridge_Hamlet"]["x"] + 750.0, wp["Kadamparai_Ridge_Hamlet"]["y"] - 600.0, 30.0),
    ("Signpost_ANM_GrassHillsPeak", wp["GrassHills_Peak_Lookout"]["x"] - 500.0, wp["GrassHills_Peak_Lookout"]["y"] - 400.0, 110.0),
]
for sname, sx, sy, syaw in signposts:
    sz = trace_z(sx, sy)
    sa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(sx, sy, sz))
    sa.set_actor_label(sname)
    sa.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=syaw, roll=0.0), True)
    sa.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_sign)
    tag_dls(sa, ["DL_RoadsSettlements", region_dl_for_xy(sx, sy)])

wbm = next((a for a in unreal.EditorLevelLibrary.get_all_level_actors() if a.get_actor_label() == "Landscape_WaterBrushManager"), None)
if wbm and "DL_Terrain" in dl_map:
    dle.add_actor_to_data_layer(wbm, dl_map["DL_Terrain"])

# Save both map external actors AND content packages when not deferred
saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {
    "removed": removed,
    "lz_sholayar": round(lz_sholayar, 1),
    "lz_gorge": round(lz_gorge, 1),
    "waterfall_segs": n_wf,
    "road_stats": road_stats,
    "wbm_matched": bool(wbm),
    "saved": saved,
}
