"""Spawn Stage 5A L_TN_WesternGhats hydrology, cliff waterfall, mountain roads, trails, bridges & clear zones."""

import json
import math
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\western_ghats_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats"

eal = unreal.EditorAssetLibrary
lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_WesternGhats" not in world.get_path_name():
    lsys.load_level(MAP_UE)
    world = unreal.EditorLevelLibrary.get_editor_world()

data = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
wp = data["waypoints"]
routes = data["routes"]

# Resolve DataLayerInstances cleanly
dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}

def tag_dls(actor, dl_keys):
    for k in dl_keys:
        if k in dl_map:
            dle.add_actor_to_data_layer(actor, dl_map[k])

# Idempotent cleanup of previously generated hydro/road/waterfall actors (preserving terrain/sky)
PREFIXES = (
    "WaterZone_WG", "WaterBodyLake_WG_", "WaterBodyRiver_WG_",
    "WaterfallRibbon_", "WaterfallMist_", "Amb_WG_Waterfall",
    "RoadSeg_", "TrailSeg_", "Bridge_WG_", "Signpost_WG_",
    "Milestone_WG_", "Cairn_WG_", "ClearZone_WG_"
)
removed = 0
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)
        removed += 1

def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 350000.0), unreal.Vector(x, y, 0.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    if hit and hit.to_tuple()[0]:
        return float(hit.to_tuple()[4].z)
    return 180000.0

def region_dl_for_xy(x, y):
    if x > 200000.0 and y > 100000.0:
        return "DL_Region_CoonoorGhat"
    if y > 200000.0:
        return "DL_Region_AvalancheValleys"
    if x < -450000.0:
        return "DL_Region_MudumalaiShola"
    return "DL_Region_OotyDoddabetta"

# Load assets
sm_road = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_RoadSegment")
sm_trail = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TrailSegment")
sm_wfall = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WaterfallRibbon")
sm_bridge = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TimberBridge")
sm_sign = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WoodenSignpost")
sm_mile = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_MilestonePost")
sm_cairn = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_CairnStones")
sm_cube = unreal.load_asset("/Engine/BasicShapes/Cube")
ns_mist = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_WaterfallMist")
snd_stream = unreal.load_asset("/Game/TheWhisperingWilds/World/Audio/Ambience/Amb_StreamLoop_TEMP")

def spawn_clear_box(label, x, y, z, sx, sy, sz, yaw=0.0, dl_key="DL_Vegetation"):
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
    act.set_actor_label(label)
    act.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
    act.set_actor_scale3d(unreal.Vector(sx / 100.0, sy / 100.0, sz / 100.0))
    smc = act.get_component_by_class(unreal.StaticMeshComponent)
    smc.set_static_mesh(sm_cube)
    smc.set_visibility(False)
    smc.set_hidden_in_game(True)
    smc.set_cast_shadow(False)
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    act.tags = [unreal.Name("PCGClearZone")]
    tag_dls(act, [dl_key, region_dl_for_xy(x, y)])
    return act

# =========================================================================
# 1. HYDROLOGY (DL_Water): WaterZone + 2 Lakes + 3 Rivers (non-carving)
# =========================================================================
wz = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.WaterZone, unreal.Vector(0.0, 0.0, 150000.0))
wz.set_actor_label("WaterZone_WG")
wz.set_editor_property("zone_extent", unreal.Vector2D(2100000.0, 2100000.0))
tag_dls(wz, ["DL_Water"])

def build_water_lake(name, cx, cy, rx, ry, z_offset_cm=150.0, n_pts=12):
    gz = trace_z(cx, cy)
    lz = gz + z_offset_cm
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.WaterBodyLake, unreal.Vector(cx, cy, lz))
    act.set_actor_label(name)
    wbc = act.get_water_body_component()
    try: wbc.set_editor_property("affects_landscape", False)
    except Exception: pass
    wbc.set_water_zone_override(wz)
    wbc.set_editor_property("always_generate_water_mesh_tiles", True)
    wbc.set_water_body_static_mesh_enabled(True)
    wsc = act.get_water_spline()
    pts = []
    for i in range(n_pts):
        ang = (2.0 * math.pi * i) / n_pts
        pts.append(unreal.Vector(cx + rx * math.cos(ang), cy + ry * math.sin(ang), lz))
    wsc.set_spline_world_points(pts)
    wsc.update_spline()
    act.on_water_body_changed(True, True)
    tag_dls(act, ["DL_Water", region_dl_for_xy(cx, cy)])
    spawn_clear_box(f"ClearZone_WG_{name}", cx, cy, lz, rx * 2.15, ry * 2.15, 6000.0)
    return lz

lz_pykara = build_water_lake("WaterBodyLake_WG_Pykara", wp["Pykara_Lake"]["x"], wp["Pykara_Lake"]["y"], 14500.0, 11500.0, z_offset_cm=165.0)
lz_kallar = build_water_lake("WaterBodyLake_WG_KallarPool", wp["Waterfall_Plunge"]["x"], wp["Waterfall_Plunge"]["y"], 11500.0, 9500.0, z_offset_cm=195.0)

def build_water_river(name, raw_pts, extra_z=85.0):
    sampled = []
    prev_z = None
    # Trace exact ground and maintain monotonic downstream profile
    for i in range(0, len(raw_pts), max(1, len(raw_pts) // 16)):
        x, y = raw_pts[i][0], raw_pts[i][1]
        z = trace_z(x, y) + extra_z
        if prev_z is not None:
            z = min(z, prev_z - 25.0)
        prev_z = z
        sampled.append(unreal.Vector(x, y, z))
    # Ensure exact endpoint
    ex, ey = raw_pts[-1][0], raw_pts[-1][1]
    ez = min(trace_z(ex, ey) + extra_z, prev_z - 25.0 if prev_z else 180000.0)
    sampled.append(unreal.Vector(ex, ey, ez))

    mid = sampled[len(sampled) // 2]
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.WaterBodyRiver, mid)
    act.set_actor_label(name)
    wbc = act.get_water_body_component()
    try: wbc.set_editor_property("affects_landscape", False)
    except Exception: pass
    wbc.set_water_zone_override(wz)
    wbc.set_editor_property("always_generate_water_mesh_tiles", True)
    wbc.set_water_body_static_mesh_enabled(True)
    wsc = act.get_water_spline()
    wsc.set_spline_world_points(sampled)
    wsc.update_spline()
    act.on_water_body_changed(True, True)
    tag_dls(act, ["DL_Water", region_dl_for_xy(mid.x, mid.y)])
    return sampled

build_water_river("WaterBodyRiver_WG_OotyAvalanche", routes["River_OotySaddle_to_Avalanche"], extra_z=75.0)
build_water_river("WaterBodyRiver_WG_CoonoorCascade", routes["River_CoonoorSpring_to_WaterfallCrest"], extra_z=85.0)
build_water_river("WaterBodyRiver_WG_KallarOutflow", routes["River_WaterfallPlunge_to_KallarOutflow"], extra_z=90.0)

# =========================================================================
# 2. COONOOR ESCARPMENT WATERFALL CASCADE + MIST + AUDIO
# =========================================================================
wf_crest = wp["Waterfall_Crest"]
wf_plunge = wp["Waterfall_Plunge"]
n_wf_steps = 8
wf_pts = []
for i in range(n_wf_steps + 1):
    t = i / float(n_wf_steps)
    x = wf_crest["x"] + (wf_plunge["x"] - wf_crest["x"]) * t
    y = wf_crest["y"] + (wf_plunge["y"] - wf_crest["y"]) * t
    gz = trace_z(x, y)
    # Keep ribbon floating slightly proud of granite cliff face so cascade stays unobstructed
    z_lin = wf_crest["z"] * (1.0 - t) + lz_kallar * t
    z = max(gz + 280.0, z_lin) if 0 < i < n_wf_steps else (wf_crest["z"] + 85.0 if i == 0 else lz_kallar)
    wf_pts.append(unreal.Vector(x, y, z))

for i in range(len(wf_pts) - 1):
    p0, p1 = wf_pts[i], wf_pts[i + 1]
    t0 = (wf_pts[min(i + 1, len(wf_pts) - 1)] - wf_pts[max(i - 1, 0)]) * 0.5
    t1 = (wf_pts[min(i + 2, len(wf_pts) - 1)] - wf_pts[i]) * 0.5
    sma = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.SplineMeshActor, p0)
    sma.set_actor_label(f"WaterfallRibbon_{i:02d}")
    smc = sma.spline_mesh_component
    smc.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
    smc.set_static_mesh(sm_wfall)
    smc.set_forward_axis(unreal.SplineMeshAxis.X, True)
    smc.set_start_and_end(unreal.Vector(0, 0, 0), t0, p1 - p0, t1, True)
    smc.set_cast_shadow(False)
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    tag_dls(sma, ["DL_Water", "DL_Region_CoonoorGhat"])

if ns_mist:
    for lbl, loc, sc in [
        ("WaterfallMist_Crest", wf_pts[0] + unreal.Vector(0, 0, 200), unreal.Vector(5.0, 5.0, 4.0)),
        ("WaterfallMist_Plunge", wf_pts[-1] + unreal.Vector(0, 0, 450), unreal.Vector(9.5, 9.5, 7.0)),
    ]:
        na = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.NiagaraActor, loc)
        na.set_actor_label(lbl)
        na.set_actor_scale3d(sc)
        na.get_component_by_class(unreal.NiagaraComponent).set_asset(ns_mist)
        tag_dls(na, ["DL_Water", "DL_Region_CoonoorGhat"])

if snd_stream:
    for lbl, loc in [
        ("Amb_WG_WaterfallCrest", wf_pts[0]),
        ("Amb_WG_WaterfallPlunge", wf_pts[-1]),
    ]:
        sa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, loc)
        sa.set_actor_label(lbl)
        sa.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_stream)
        tag_dls(sa, ["DL_Audio", "DL_Region_CoonoorGhat"])

# =========================================================================
# 3. ROADS, HAIRPIN MOUNTAIN HIGHWAY, FOREST TRAILS, SIGNS & BRIDGES
# =========================================================================
def build_spline_corridor(route_name, pts_raw, sm_mesh, prefix, stride=2, lift_cm=6.0, place_props=True):
    # Thin raw polyline every `stride` while keeping endpoints cleanly
    pts_sub = [pts_raw[i] for i in range(0, len(pts_raw), stride)]
    if pts_sub[-1] != pts_raw[-1]:
        pts_sub.append(pts_raw[-1])

    vec_pts = []
    n_p = len(pts_sub)
    for idx, (x, y, *_) in enumerate(pts_sub):
        end_taper = -55.0 if (idx == 0 or idx == n_p - 1) else 0.0
        vec_pts.append(unreal.Vector(x, y, trace_z(x, y) + lift_cm + end_taper))

    segs = 0
    for i in range(len(vec_pts) - 1):
        p0, p1 = vec_pts[i], vec_pts[i + 1]
        span_len = max(100.0, (p1 - p0).length())
        tan0 = (vec_pts[min(i + 1, len(vec_pts) - 1)] - vec_pts[max(i - 1, 0)]) * 0.45
        tan1 = (vec_pts[min(i + 2, len(vec_pts) - 1)] - vec_pts[i]) * 0.45
        if tan0.length() > span_len * 1.1:
            tan0 = tan0 / tan0.length() * (span_len * 1.1)
        if tan1.length() > span_len * 1.1:
            tan1 = tan1 / tan1.length() * (span_len * 1.1)
        sma = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.SplineMeshActor, p0)
        sma.set_actor_label(f"{prefix}_{route_name}_{i:02d}")
        smc = sma.spline_mesh_component
        smc.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
        smc.set_static_mesh(sm_mesh)
        smc.set_forward_axis(unreal.SplineMeshAxis.X, True)
        smc.set_start_and_end(unreal.Vector(0, 0, 0), tan0, p1 - p0, tan1, True)
        smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
        smc.set_collision_profile_name("BlockAll")
        tag_dls(sma, ["DL_RoadsSettlements", region_dl_for_xy(p0.x, p0.y)])
        segs += 1

        # Add PCG clear box covering spans so forests frame the road cleanly
        if i % 3 == 0:
            mid = (p0 + p1) * 0.5
            seg_len = max(600.0, (p1 - p0).length() * 3.2)
            yaw = math.degrees(math.atan2(p1.y - p0.y, p1.x - p0.x))
            w_clear = 1800.0 if sm_mesh == sm_road else 950.0
            spawn_clear_box(f"ClearZone_WG_{route_name}_{i:02d}", mid.x, mid.y, mid.z, seg_len, w_clear, 2600.0, yaw=yaw)

        # Roadside milestones & cairns
        if place_props and i > 0 and i % 6 == 0:
            dir_v = (p1 - p0)
            dir_v = dir_v / max(1.0, dir_v.length())
            side = unreal.Vector(-dir_v.y, dir_v.x, 0.0) * (520.0 if sm_mesh == sm_road else 260.0)
            px, py = p0.x + side.x, p0.y + side.y
            pz = trace_z(px, py)
            yaw = math.degrees(math.atan2(dir_v.y, dir_v.x))
            prop_sm = sm_mile if sm_mesh == sm_road else sm_cairn
            lbl_p = f"{'Milestone' if sm_mesh == sm_road else 'Cairn'}_WG_{route_name}_{i:02d}"
            pa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(px, py, pz))
            pa.set_actor_label(lbl_p)
            pa.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
            pa.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(prop_sm)
            tag_dls(pa, ["DL_RoadsSettlements", region_dl_for_xy(px, py)])
    return segs, vec_pts

road_stats = {}
for rname, rmesh, rpref, rstride in [
    ("MudumalaiOoty", sm_road, "RoadSeg", 4),
    ("OotyAvalanche", sm_road, "RoadSeg", 4),
    ("OotyCoonoorTea", sm_road, "RoadSeg", 4),
    ("CoonoorHairpin", sm_road, "RoadSeg", 3),
    ("AvalancheAnamalai", sm_trail, "TrailSeg", 4),
    ("PykaraMudumalai", sm_trail, "TrailSeg", 3),
]:
    key_map = {
        "MudumalaiOoty": "Road_Mudumalai_to_Ooty",
        "OotyAvalanche": "Road_Ooty_to_Avalanche",
        "OotyCoonoorTea": "Road_Ooty_to_CoonoorTea",
        "CoonoorHairpin": "Road_CoonoorTea_to_KallarHairpin",
        "AvalancheAnamalai": "Trail_Avalanche_to_AnamalaiLookout",
        "PykaraMudumalai": "Trail_Pykara_to_Mudumalai",
    }[rname]
    road_stats[rname], _ = build_spline_corridor(rname, routes[key_map], rmesh, rpref, stride=rstride)

# Spawn 2 Timber Bridges & 4 Junction Wooden Signposts
bridges = [
    ("Bridge_WG_AvalancheValley", -96000.0, 74000.0, 32.0),
    ("Bridge_WG_CoonoorStream", 448000.0, 406000.0, 118.0),
    ("Bridge_WG_KallarOutflow", 664000.0, 862000.0, 28.0),
]
for bname, bx, by, byaw in bridges:
    bz = trace_z(bx, by) + 120.0
    ba = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(bx, by, bz))
    ba.set_actor_label(bname)
    ba.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=byaw, roll=0.0), True)
    ba.set_actor_scale3d(unreal.Vector(1.35, 1.45, 1.1))
    ba.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_bridge)
    tag_dls(ba, ["DL_RoadsSettlements", region_dl_for_xy(bx, by)])
    spawn_clear_box(f"ClearZone_WG_{bname}", bx, by, bz, 2600.0, 2200.0, 2400.0, yaw=byaw)

signposts = [
    ("Signpost_WG_OotyHub", wp["Ooty_Saddle_Hub"]["x"] + 900.0, wp["Ooty_Saddle_Hub"]["y"] - 650.0, 45.0),
    ("Signpost_WG_Mudumalai", wp["Mudumalai_Shola_Clearing"]["x"] + 750.0, wp["Mudumalai_Shola_Clearing"]["y"] + 400.0, 140.0),
    ("Signpost_WG_AvalancheHamlet", wp["Avalanche_Hamlet_Flat"]["x"] + 850.0, wp["Avalanche_Hamlet_Flat"]["y"] - 700.0, -35.0),
    ("Signpost_WG_CoonoorTea", wp["Coonoor_Upper_Tea"]["x"] - 800.0, wp["Coonoor_Upper_Tea"]["y"] + 600.0, 80.0),
]
for sname, sx, sy, syaw in signposts:
    sz = trace_z(sx, sy)
    sa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(sx, sy, sz))
    sa.set_actor_label(sname)
    sa.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=syaw, roll=0.0), True)
    sa.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_sign)
    tag_dls(sa, ["DL_RoadsSettlements", region_dl_for_xy(sx, sy)])

saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {"removed": removed, "road_stats": road_stats, "waterfall_segs": n_wf_steps, "lz_pykara": round(lz_pykara, 1), "lz_kallar": round(lz_kallar, 1), "saved": saved}
