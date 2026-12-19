"""Spawn Stage 5C L_TN_KolliHills WaterZone, Gorge Pool, CheckDam Reservoir, Rivers, Cascade Waterfall, Ghat Roads, Trails & Bridges."""

import json
import math
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\kolli_hills_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_KolliHills"

lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_KolliHills" not in world.get_path_name():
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
    if x < -220000.0 and y < -80000.0:
        return "DL_KHL_GorgeFalls"
    if x < -230000.0:
        return "DL_KHL_WestGhatEscarpment"
    if x > 95000.0:
        return "DL_KHL_EastCoffeeAgri"
    return "DL_KHL_MalaiyoorPlateau"


PREFIXES = (
    "WaterZone_KHL", "WaterBodyLake_KHL_", "WaterBodyRiver_KHL_",
    "WaterfallRibbon_KHL_", "WaterfallRock_KHL_", "WaterfallMist_KHL_", "Amb_KHL_Waterfall",
    "RoadSeg_KHL_", "TrailSeg_KHL_", "Bridge_KHL_", "Signpost_KHL_",
    "Milestone_KHL_", "HairpinPost_KHL_", "Cairn_KHL_", "ClearZone_KHL_",
)
removed = 0
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)
        removed += 1


def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, -50000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    return float(hit.to_tuple()[4].z) if (hit and hit.to_tuple()[0]) else 108000.0


sm_road = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_RoadSegment")
sm_trail = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TrailSegment")
sm_wfall = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WaterfallRibbon")
sm_bridge = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TimberBridge")
sm_sign = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WoodenSignpost")
sm_mile = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_MilestonePost")
sm_cairn = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_CairnStones")
sm_cube = unreal.load_asset("/Engine/BasicShapes/Cube")
ns_mist = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_WaterfallMist")
snd_casc = unreal.load_asset("/Game/TheWhisperingWilds/World/KolliHills/Audio/Amb_KHL_GorgeCascade")
sm_cliff = unreal.load_asset("/Game/TheWhisperingWilds/World/KolliHills/Meshes/SM_KHL_EasternGhatsCliff_A")


def spawn_clear_box(label, x, y, z, sx, sy, sz, yaw=0.0):
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
    act.set_actor_label(label)
    act.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
    act.set_actor_scale3d(unreal.Vector(sx / 100.0, sy / 100.0, sz / 100.0))
    smc = act.get_component_by_class(unreal.StaticMeshComponent)
    smc.set_static_mesh(sm_cube)
    smc.set_visibility(False); smc.set_hidden_in_game(True); smc.set_cast_shadow(False)
    smc.set_collision_profile_name("NoCollision")
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    smc.set_editor_property("generate_overlap_events", False)
    act.tags = [unreal.Name("PCGClearZone")]
    tag_dls(act, ["DL_Vegetation", region_dl_for_xy(x, y)])
    return act


# =========================================================================
# 1. HYDROLOGY (DL_Water): WaterZone + NW Gorge Pool + East Check-Dam + 4 Rivers
# =========================================================================
wz = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.WaterZone, unreal.Vector(0.0, 0.0, 108000.0))
wz.set_actor_label("WaterZone_KHL")
wz.set_editor_property("zone_extent", unreal.Vector2D(860000.0, 860000.0))
wz.set_editor_property("is_spatially_loaded", False)
tag_dls(wz, ["DL_Water"])


def build_water_lake(name, cx, cy, rx, ry, target_z_cm, n_pts=14):
    gz = trace_z(cx, cy)
    lz = max(gz + 180.0, target_z_cm)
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
    spawn_clear_box(f"ClearZone_KHL_{name}", cx, cy, lz, rx * 1.45, ry * 1.45, 5500.0)
    return lz


lz_gorge = build_water_lake("WaterBodyLake_KHL_GorgePool", -364000.0, -285000.0, 14500.0, 12500.0, 66800.0)
lz_checkdam = build_water_lake("WaterBodyLake_KHL_CheckDam", wp["CheckDam_Reservoir"]["x"], wp["CheckDam_Reservoir"]["y"], 16500.0, 14500.0, 98550.0)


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
    ez = min(trace_z(ex, ey) + extra_z, prev_z - 25.0 if prev_z else 105000.0)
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
        spawn_clear_box(f"ClearZone_KHL_Riv_{name}_{idx:02d}", m.x, m.y, m.z, seg_l, 2000.0, 2400.0, yaw=yaw)
    return sampled


build_water_river("WaterBodyRiver_KHL_EastValleyStream", routes["River_Plateau_to_CheckDam"], extra_z=85.0)
build_water_river("WaterBodyRiver_KHL_SouthSholaStream", routes["River_SouthCrest_to_CentralValley"], extra_z=85.0)
build_water_river("WaterBodyRiver_KHL_GorgeFeeder", routes["River_Plateau_to_GorgeCrest"], extra_z=85.0)
build_water_river("WaterBodyRiver_KHL_GorgeOutflow", routes["River_GorgePool_to_Exit"], extra_z=90.0)

# =========================================================================
# 2. NW ESCARPMENT GORGE WATERFALL CASCADE + MIST + CASCADE AUDIO
# =========================================================================
wf_crest = wp["Gorge_WaterfallCrest"]
wf_plunge_x, wf_plunge_y = -364000.0, -285000.0
n_wf = 10
wf_pts = []
for i in range(n_wf + 1):
    t = i / float(n_wf)
    x = wf_crest["x"] + (wf_plunge_x - wf_crest["x"]) * t
    y = wf_crest["y"] + (wf_plunge_y - wf_crest["y"]) * t
    gz = trace_z(x, y)
    z_lin = wf_crest["z"] * (1.0 - t) + lz_gorge * t
    z = max(gz + 110.0, 0.5 * z_lin + 0.5 * (gz + 110.0)) if 0 < i < n_wf else (wf_crest["z"] + 55.0 if i == 0 else lz_gorge)
    wf_pts.append(unreal.Vector(x, y, z))

for i in range(len(wf_pts) - 1):
    p0, p1 = wf_pts[i], wf_pts[i + 1]
    t0 = (wf_pts[min(i + 1, len(wf_pts) - 1)] - wf_pts[max(i - 1, 0)]) * 0.4
    t1 = (wf_pts[min(i + 2, len(wf_pts) - 1)] - wf_pts[i]) * 0.4
    sma = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.SplineMeshActor, p0)
    sma.set_actor_label(f"WaterfallRibbon_KHL_{i:02d}")
    sma.set_editor_property("enable_auto_lod_generation", False)
    smc = sma.spline_mesh_component
    smc.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
    smc.set_static_mesh(sm_wfall)
    smc.set_forward_axis(unreal.SplineMeshAxis.X, True)
    smc.set_start_scale(unreal.Vector2D(1.65, 1.10), False)
    smc.set_end_scale(unreal.Vector2D(1.95, 1.15), False)
    smc.set_start_and_end(unreal.Vector(0, 0, 0), t0, p1 - p0, t1, True)
    smc.set_cast_shadow(False)
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    tag_dls(sma, ["DL_Water", "DL_KHL_GorgeFalls"])
    if sm_cliff and i % 2 == 1:
        dir_wf = p1 - p0
        dlen = max(1.0, math.hypot(dir_wf.x, dir_wf.y))
        nx, ny = -dir_wf.y / dlen, dir_wf.x / dlen
        yaw_wf = math.degrees(math.atan2(dir_wf.y, dir_wf.x))
        for s_tag, sign in (("L", 1.0), ("R", -1.0)):
            rx, ry = p0.x + nx * 820.0 * sign, p0.y + ny * 820.0 * sign
            rz = trace_z(rx, ry) - 110.0
            ra = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(rx, ry, rz))
            ra.set_actor_label(f"WaterfallRock_KHL_{i:02d}_{s_tag}")
            ra.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw_wf + (25.0 * sign), roll=0.0), True)
            ra.set_actor_scale3d(unreal.Vector(2.1, 2.1, 2.5))
            ra.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_cliff)
            tag_dls(ra, ["DL_Water", "DL_KHL_GorgeFalls"])

if ns_mist:
    # Single well-tuned crest & plunge emitters to minimize Intel UHD particle overdraw while keeping cascade mist crisp
    for lbl, loc, sc in [
        ("WaterfallMist_KHL_Crest", wf_pts[0] + unreal.Vector(0, 0, 200), unreal.Vector(4.5, 4.5, 3.8)),
        ("WaterfallMist_KHL_Plunge", wf_pts[-1] + unreal.Vector(0, 0, 420), unreal.Vector(8.5, 8.5, 6.2)),
    ]:
        na = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.NiagaraActor, loc)
        na.set_actor_label(lbl)
        na.set_actor_scale3d(sc)
        na.get_component_by_class(unreal.NiagaraComponent).set_asset(ns_mist)
        tag_dls(na, ["DL_Water", "DL_KHL_GorgeFalls"])

if snd_casc:
    for lbl, loc in [
        ("Amb_KHL_WaterfallCrest", wf_pts[0]),
        ("Amb_KHL_WaterfallPlunge", wf_pts[-1]),
        ("Amb_KHL_CheckDamSound", unreal.Vector(wp["CheckDam_Reservoir"]["x"] - 14000.0, wp["CheckDam_Reservoir"]["y"] + 8000.0, lz_checkdam)),
    ]:
        sa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, loc)
        sa.set_actor_label(lbl)
        sa.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_casc)
        tag_dls(sa, ["DL_Audio", region_dl_for_xy(loc.x, loc.y)])

# =========================================================================
# 3. GHAT HAIRPIN HIGHWAY, VILLAGE ROADS, TRAILS, BRIDGES & SIGNPOSTS
# =========================================================================
_SETTLEMENT_CENTERS = [
    (wp["Malaiyoor_VillageHub"]["x"], wp["Malaiyoor_VillageHub"]["y"], 2800.0),
    (wp["Solakkadu_CoffeeCamp"]["x"], wp["Solakkadu_CoffeeCamp"]["y"], 1900.0),
    (wp["Vellaiyoor_AgriHamlet"]["x"], wp["Vellaiyoor_AgriHamlet"]["y"], 1900.0),
    (wp["Gorge_Overlook"]["x"], wp["Gorge_Overlook"]["y"], 1400.0),
    (wp["Seekupara_SholaLookout"]["x"], wp["Seekupara_SholaLookout"]["y"], 1200.0),
    (wp["Karavalli_GhatGate"]["x"], wp["Karavalli_GhatGate"]["y"], 1400.0),
]


def _inside_hub_plaza(x, y):
    return any(math.hypot(x - hx, y - hy) < hr for hx, hy, hr in _SETTLEMENT_CENTERS)


def build_spline_corridor(route_name, pts_raw, sm_mesh, prefix, lift_cm=-10.0, is_ghat=False):
    trimmed = [(float(p[0]), float(p[1])) for p in pts_raw if not _inside_hub_plaza(float(p[0]), float(p[1]))]
    if len(trimmed) < 2:
        trimmed = [(float(p[0]), float(p[1])) for p in pts_raw]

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
        sma = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.SplineMeshActor, p0)
        sma.set_actor_label(f"{prefix}_{route_name}_{i:02d}")
        sma.set_editor_property("enable_auto_lod_generation", False)
        smc = sma.spline_mesh_component
        smc.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
        smc.set_static_mesh(sm_mesh)
        smc.set_forward_axis(unreal.SplineMeshAxis.X, True)
        smc.set_start_and_end(unreal.Vector(0, 0, 0), dp, p1 - p0, dp, True)
        smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
        smc.set_collision_profile_name("BlockAll")
        tag_dls(sma, ["DL_RoadsSettlements", region_dl_for_xy(p0.x, p0.y)])
        segs += 1

        if i % 2 == 0:
            mid = (p0 + p1) * 0.5
            seg_len = max(700.0, dp.length() * 2.4)
            yaw = math.degrees(math.atan2(dp.y, dp.x))
            w_clear = 1800.0 if sm_mesh == sm_road else 950.0
            spawn_clear_box(f"ClearZone_KHL_{route_name}_{i:02d}", mid.x, mid.y, mid.z, seg_len, w_clear, 2600.0, yaw=yaw)

        post_mod = 12 if is_ghat else 8
        if i > 0 and i % post_mod == 0:
            dir_v = dp / max(1.0, dp.length())
            side = unreal.Vector(-dir_v.y, dir_v.x, 0.0) * (500.0 if sm_mesh == sm_road else 260.0)
            px, py = p0.x + side.x, p0.y + side.y
            pz = trace_z(px, py)
            yaw = math.degrees(math.atan2(dir_v.y, dir_v.x))
            prop_sm = sm_mile if sm_mesh == sm_road else sm_cairn
            lbl_p = f"{('HairpinPost' if is_ghat else 'Milestone') if sm_mesh == sm_road else 'Cairn'}_KHL_{route_name}_{i:02d}"
            pa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(px, py, pz))
            pa.set_actor_label(lbl_p)
            pa.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
            pa.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(prop_sm)
            tag_dls(pa, ["DL_RoadsSettlements", region_dl_for_xy(px, py)])
    return segs


road_stats = {}
for rname, key, mesh, pref, ghat_f in [
    ("GhatHairpins", "Road_GhatHairpins_to_Malaiyoor", sm_road, "RoadSeg_KHL", True),
    ("CoffeeCamp", "Road_Malaiyoor_to_CoffeeCamp", sm_road, "RoadSeg_KHL", False),
    ("AgriCheckDam", "Road_Malaiyoor_to_AgriCheckDam", sm_road, "RoadSeg_KHL", False),
    ("GorgeOverlook", "Road_Malaiyoor_to_GorgeOverlook", sm_road, "RoadSeg_KHL", False),
    ("SeekuparaCrest", "Trail_Malaiyoor_to_SeekuparaCrest", sm_trail, "TrailSeg_KHL", False),
    ("CoffeeToCheckDam", "Trail_CoffeeCamp_to_CheckDam", sm_trail, "TrailSeg_KHL", False),
    ("WaterfallSteps", "Trail_GorgeOverlook_to_WaterfallSteps", sm_trail, "TrailSeg_KHL", False),
]:
    road_stats[rname] = build_spline_corridor(rname, routes[key], mesh, pref, is_ghat=ghat_f)

# 3 Timber Bridges over DEM-verified stream crossings
bridge_defs = [
    ("Bridge_KHL_EastAgriStream", crossings["Bridge_EastAgriStream"]["road_pt"][0], crossings["Bridge_EastAgriStream"]["road_pt"][1], 36.0),
    ("Bridge_KHL_NWGorgeFeeder", crossings["Bridge_NWGorgeFeeder"]["road_pt"][0], crossings["Bridge_NWGorgeFeeder"]["road_pt"][1], -52.0),
    ("Bridge_KHL_CentralSouthStream", crossings["Bridge_CentralSouthStream"]["road_pt"][0], crossings["Bridge_CentralSouthStream"]["road_pt"][1], 112.0),
]
for bname, bx, by, byaw in bridge_defs:
    bz = trace_z(bx, by) + 125.0
    ba = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(bx, by, bz))
    ba.set_actor_label(bname)
    ba.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=byaw, roll=0.0), True)
    ba.set_actor_scale3d(unreal.Vector(1.35, 1.45, 1.1))
    ba.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_bridge)
    tag_dls(ba, ["DL_RoadsSettlements", region_dl_for_xy(bx, by)])
    spawn_clear_box(f"ClearZone_KHL_{bname}", bx, by, bz, 2600.0, 2200.0, 2400.0, yaw=byaw)

signposts = [
    ("Signpost_KHL_KaravalliGate", wp["Karavalli_GhatGate"]["x"] + 650.0, wp["Karavalli_GhatGate"]["y"] - 450.0, 25.0),
    ("Signpost_KHL_MalaiyoorVillage", wp["Malaiyoor_VillageHub"]["x"] - 850.0, wp["Malaiyoor_VillageHub"]["y"] - 650.0, 155.0),
    ("Signpost_KHL_CoffeeEstate", wp["Solakkadu_CoffeeCamp"]["x"] - 650.0, wp["Solakkadu_CoffeeCamp"]["y"] + 450.0, -45.0),
    ("Signpost_KHL_VellaiyoorAgri", wp["Vellaiyoor_AgriHamlet"]["x"] - 650.0, wp["Vellaiyoor_AgriHamlet"]["y"] - 450.0, 35.0),
    ("Signpost_KHL_GorgeOverlook", wp["Gorge_Overlook"]["x"] + 550.0, wp["Gorge_Overlook"]["y"] + 350.0, 130.0),
    ("Signpost_KHL_SeekuparaCrest", wp["Seekupara_SholaLookout"]["x"] - 450.0, wp["Seekupara_SholaLookout"]["y"] - 400.0, 110.0),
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

saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {
    "removed": removed,
    "lz_gorge": round(lz_gorge, 1),
    "lz_checkdam": round(lz_checkdam, 1),
    "waterfall_segs": n_wf,
    "road_stats": road_stats,
    "wbm_matched": bool(wbm),
    "saved": saved,
}
