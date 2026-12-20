"""Spawn Stage 5E L_TN_KalrayanHills WaterZone, Gomukhi Dam Reservoir + Bund Wall, Periyar Pool, 5 Watershed Rivers, Dual Waterfalls, Smoothed SplineMeshActor Roads/Trails & Bridges."""

import json
import math
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\kalrayan_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills"
KAL_MESH = "/Game/TheWhisperingWilds/World/KalrayanHills/Meshes"
KAL_AUD = "/Game/TheWhisperingWilds/World/KalrayanHills/Audio"

lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_KalrayanHills" not in world.get_path_name():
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
    if x > 550000.0 and y > -150000.0:
        return "DL_KAL_GomukhiWatershed"
    if y < -150000.0 and x > 0.0:
        return "DL_KAL_ManimukthaValley"
    if y < -200000.0 and x <= 0.0:
        return "DL_KAL_ChinnaKalrayan"
    return "DL_KAL_PeriyaKalrayan"


PREFIXES = (
    "WaterZone_KAL", "WaterBodyLake_KAL_", "WaterBodyRiver_KAL_", "GomukhiDamWall_KAL_",
    "WaterfallRibbon_KAL_", "WaterfallRock_KAL_", "WaterfallMist_KAL_", "Amb_KAL_Waterfall",
    "RoadSeg_KAL_", "TrailSeg_KAL_", "Bridge_KAL_", "Signpost_KAL_",
    "Milestone_KAL_", "HairpinPost_KAL_", "Cairn_KAL_", "ClearZone_KAL_",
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
    return float(hit.to_tuple()[4].z) if (hit and hit.to_tuple()[0]) else 67292.0


sm_road = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_RoadSegment")
sm_trail = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TrailSegment")
sm_wfall = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WaterfallRibbon")
sm_bridge = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TimberBridge")
sm_sign = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WoodenSignpost")
sm_mile = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_MilestonePost")
sm_cube = unreal.load_asset("/Engine/BasicShapes/Cube")
ns_mist = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_WaterfallMist")
snd_casc = unreal.load_asset(f"{KAL_AUD}/Amb_KAL_PeriyarCascade")
sm_cliff = unreal.load_asset(f"{KAL_MESH}/SM_KAL_CharnockiteRock_A")
sm_dambund = unreal.load_asset(f"{KAL_MESH}/SM_KAL_DamBundSegment")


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
# 1. HYDROLOGY (DL_Water): WaterZone + Gomukhi Reservoir + Dam Bund Wall + Periyar Pool + 5 Rivers
# =========================================================================
wz = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.WaterZone, unreal.Vector(0.0, 0.0, 71085.0))
wz.set_actor_label("WaterZone_KAL")
wz.set_editor_property("zone_extent", unreal.Vector2D(2920000.0, 2920000.0))
wz.set_editor_property("is_spatially_loaded", False)
tag_dls(wz, ["DL_Water"])


def build_water_lake(name, cx, cy, rx, ry, target_z_cm, n_pts=16):
    gz = trace_z(cx, cy)
    lz = max(gz + 200.0, target_z_cm)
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
    spawn_clear_box(f"ClearZone_KAL_{name}", cx, cy, lz, rx * 1.35, ry * 1.35, 6500.0)
    return lz


lz_gomukhi = build_water_lake("WaterBodyLake_KAL_GomukhiDam", wp["Gomukhi_ReservoirBasin"]["x"], wp["Gomukhi_ReservoirBasin"]["y"], 44000.0, 32000.0, 18650.0)
lz_periyar = build_water_lake("WaterBodyLake_KAL_PeriyarPool", wp["PeriyarFalls_PlungePool"]["x"], wp["PeriyarFalls_PlungePool"]["y"], 16500.0, 13500.0, 26250.0)

# Masonry Dam Bund Segments along verified Gomukhi Dam crest (11.78503 N, 78.82342 E -> 1181318, 441964)
dm_x, dm_y = wp["Gomukhi_DamWall"]["x"], wp["Gomukhi_DamWall"]["y"]
if sm_dambund:
    for idx, off in enumerate((-3600.0, -1800.0, 0.0, 1800.0, 3600.0)):
        ang_rad = math.radians(-58.0)
        bx = dm_x + math.cos(ang_rad) * off
        by = dm_y + math.sin(ang_rad) * off
        bz = max(trace_z(bx, by), lz_gomukhi - 80.0)
        da = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(bx, by, bz))
        da.set_actor_label(f"GomukhiDamWall_KAL_{idx}")
        da.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=-58.0, roll=0.0), True)
        da.set_actor_scale3d(unreal.Vector(0.95, 1.35, 1.25))
        da.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_dambund)
        tag_dls(da, ["DL_Water", "DL_RoadsSettlements", "DL_KAL_GomukhiWatershed"])
    spawn_clear_box("ClearZone_KAL_GomukhiDamWall", dm_x, dm_y, lz_gomukhi, 9600.0, 3400.0, 5000.0, yaw=-58.0)


def build_water_river(name, raw_pts, extra_z=38.0):
    sampled = []
    prev_z = None
    step_i = max(1, len(raw_pts) // 22)
    for i in range(0, len(raw_pts), step_i):
        x, y = raw_pts[i][0], raw_pts[i][1]
        z = trace_z(x, y) + extra_z
        if prev_z is not None:
            z = min(z, prev_z - 25.0)
        prev_z = z
        sampled.append(unreal.Vector(x, y, z))
    ex, ey = raw_pts[-1][0], raw_pts[-1][1]
    if not sampled or math.hypot(ex - sampled[-1].x, ey - sampled[-1].y) > 150.0:
        ez = min(trace_z(ex, ey) + extra_z, prev_z - 25.0 if prev_z else 67000.0)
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
    return len(sampled)


riv_counts = {}
for rname, label, ez in [
    ("River_PeriyaPlateau_to_GomukhiDam", "WaterBodyRiver_KAL_GomukhiUpper", 40.0),
    ("River_PeriyarPool_to_GomukhiDam", "WaterBodyRiver_KAL_PeriyarToGomukhi", 40.0),
    ("River_GomukhiDam_Outflow", "WaterBodyRiver_KAL_GomukhiOutflow", 35.0),
    ("River_Manimuktha_NE_Tributary", "WaterBodyRiver_KAL_ManimukthaTrib", 38.0),
    ("River_Karumandurai_UplandBrook", "WaterBodyRiver_KAL_KarumanduraiBrook", 35.0),
]:
    riv_counts[label] = build_water_river(label, routes[rname], extra_z=ez)

# =========================================================================
# 2. DUAL WATERFALLS (Periyar Real Escarpment Cascade + Megam Gorge Cascade [FICTIONAL])
# =========================================================================
def build_waterfall(wf_name, top_xy, bot_xy, n_segs, bot_z_override=None, mist_scale=6.0):
    t_z = trace_z(top_xy[0], top_xy[1]) + 150.0
    b_z = (bot_z_override if bot_z_override is not None else trace_z(bot_xy[0], bot_xy[1])) + 160.0
    dx_w = bot_xy[0] - top_xy[0]
    dy_w = bot_xy[1] - top_xy[1]
    yaw_wf = math.degrees(math.atan2(dy_w, dx_w))
    horiz_w = math.hypot(dx_w, dy_w) / n_segs
    for i in range(n_segs):
        u0, u1 = i / n_segs, (i + 1) / n_segs
        px = top_xy[0] + dx_w * (u0 + 0.5 / n_segs)
        py = top_xy[1] + dy_w * (u0 + 0.5 / n_segs)
        z0 = trace_z(top_xy[0] + dx_w * u0, top_xy[1] + dy_w * u0) + 120.0
        z1 = trace_z(top_xy[0] + dx_w * u1, top_xy[1] + dy_w * u1) + 120.0
        pz = 0.5 * (z0 + z1) + 220.0
        seg_len = math.hypot(horiz_w, abs(z0 - z1)) * 1.18
        pitch_wf = math.degrees(math.atan2(z1 - z0, horiz_w))
        act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(px, py, pz))
        act.set_actor_label(f"WaterfallRibbon_KAL_{wf_name}_{i}")
        act.set_actor_rotation(unreal.Rotator(pitch=pitch_wf, yaw=yaw_wf, roll=0.0), True)
        act.set_actor_scale3d(unreal.Vector(seg_len / 160.0, 2.8, 1.35))
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm_wfall)
        smc.set_collision_profile_name("NoCollision")
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
        smc.set_editor_property("generate_overlap_events", False)
        smc.set_cast_shadow(False)
        tag_dls(act, ["DL_Water", region_dl_for_xy(px, py)])

    if sm_cliff:
        for i, (sx, sy) in enumerate(((-1400, -2800), (1400, 2800))):
            rx, ry = top_xy[0] + sx, top_xy[1] + sy
            rk = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(rx, ry, trace_z(rx, ry) - 180.0))
            rk.set_actor_label(f"WaterfallRock_KAL_{wf_name}_{i}")
            rk.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw_wf + 35.0 * i, roll=0.0), True)
            rk.set_actor_scale3d(unreal.Vector(2.4, 2.2, 2.6))
            rk.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_cliff)
            tag_dls(rk, ["DL_Water", region_dl_for_xy(rx, ry)])

    if ns_mist:
        for tag, (mx, my, mz, sc) in (("Crest", (top_xy[0], top_xy[1], t_z - 160.0, mist_scale * 0.7)), ("Plunge", (bot_xy[0], bot_xy[1], b_z + 420.0, mist_scale))):
            na = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.NiagaraActor, unreal.Vector(mx, my, mz))
            na.set_actor_label(f"WaterfallMist_KAL_{wf_name}_{tag}")
            na.get_component_by_class(unreal.NiagaraComponent).set_asset(ns_mist)
            na.set_actor_scale3d(unreal.Vector(sc, sc, sc))
            tag_dls(na, ["DL_Water", region_dl_for_xy(mx, my)])

    if snd_casc:
        sa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(bot_xy[0], bot_xy[1], b_z + 320.0))
        sa.set_actor_label(f"Amb_KAL_Waterfall_{wf_name}")
        ac = sa.get_component_by_class(unreal.AudioComponent)
        ac.set_editor_property("sound", snd_casc)
        ac.set_editor_property("override_attenuation", True)
        att = ac.get_editor_property("attenuation_overrides")
        att.set_editor_property("attenuation_shape_extents", unreal.Vector(16000.0, 0.0, 0.0))
        att.set_editor_property("falloff_distance", 68000.0)
        ac.set_editor_property("attenuation_overrides", att)
        tag_dls(sa, ["DL_Audio", "DL_Water", region_dl_for_xy(bot_xy[0], bot_xy[1])])


build_waterfall("Periyar", (wp["PeriyarFalls_Rim"]["x"], wp["PeriyarFalls_Rim"]["y"]), (wp["PeriyarFalls_PlungePool"]["x"] - 10000.0, wp["PeriyarFalls_PlungePool"]["y"] + 4500.0), 12, bot_z_override=lz_periyar, mist_scale=7.0)
build_waterfall("Megam", (wp["MegamFalls_Overlook"]["x"] + 28000.0, wp["MegamFalls_Overlook"]["y"] + 6000.0), (wp["MegamFalls_Overlook"]["x"] + 92000.0, wp["MegamFalls_Overlook"]["y"] + 30000.0), 8, mist_scale=5.5)

# =========================================================================
# 3. CHAIKIN-SMOOTHED SPLINEMESHACTOR HIGHWAYS, TRAILS & 4 TIMBER BRIDGES
# =========================================================================
road_count = 0
trail_count = 0
clear_count = 0

_SETTLEMENT_CENTERS = [
    (wp["Vellimalai_VillageHub"]["x"], wp["Vellimalai_VillageHub"]["y"], 3200.0),
    (wp["Karumandurai_OrchardHub"]["x"], wp["Karumandurai_OrchardHub"]["y"], 2800.0),
    (wp["ChinnaKalrayan_Hamlet"]["x"], wp["ChinnaKalrayan_Hamlet"]["y"], 2200.0),
    (wp["Gomukhi_GateSettlement"]["x"], wp["Gomukhi_GateSettlement"]["y"], 2200.0),
    (wp["Manimuktha_NE_Outpost"]["x"], wp["Manimuktha_NE_Outpost"]["y"], 1800.0),
    (wp["PeriyaKalrayan_OverlookPad"]["x"], wp["PeriyaKalrayan_OverlookPad"]["y"], 1400.0),
    (wp["MegamFalls_Overlook"]["x"], wp["MegamFalls_Overlook"]["y"], 1200.0),
]


def _inside_hub_plaza(x, y):
    return any(math.hypot(x - hx, y - hy) < hr for hx, hy, hr in _SETTLEMENT_CENTERS)


def _chaikin_smooth(xy_pts, passes=2):
    cur = list(xy_pts)
    for _ in range(passes):
        if len(cur) < 3:
            break
        nxt = [cur[0]]
        for i in range(len(cur) - 1):
            p0, p1 = cur[i], cur[i + 1]
            nxt.append((0.75 * p0[0] + 0.25 * p1[0], 0.75 * p0[1] + 0.25 * p1[1]))
            nxt.append((0.25 * p0[0] + 0.75 * p1[0], 0.25 * p0[1] + 0.75 * p1[1]))
        nxt.append(cur[-1])
        cur = nxt
    return cur


def _resample_spacing(xy_pts, target_cm):
    if len(xy_pts) < 2:
        return list(xy_pts)
    out = [xy_pts[0]]
    acc = 0.0
    for i in range(1, len(xy_pts)):
        x0, y0 = out[-1]
        x1, y1 = xy_pts[i]
        d = math.hypot(x1 - x0, y1 - y0)
        if i == len(xy_pts) - 1:
            if d < 1800.0 and len(out) > 1:
                out[-1] = (x1, y1)
            else:
                out.append((x1, y1))
        elif acc + d >= target_cm:
            out.append((x1, y1))
            acc = 0.0
        else:
            acc += d
    return out


def build_spline_corridor(prefix, raw_pts, sm_mesh, lift_cm=-10.0, spacing_cm=6800.0, is_trail=False):
    global road_count, trail_count, clear_count
    dls = ["DL_RoadsSettlements"]
    trimmed = [(float(p[0]), float(p[1])) for p in raw_pts if not _inside_hub_plaza(float(p[0]), float(p[1]))]
    if len(trimmed) < 2:
        trimmed = [(float(p[0]), float(p[1])) for p in raw_pts]

    smoothed = _chaikin_smooth(trimmed, passes=2)
    dense_xy = _resample_spacing(smoothed, target_cm=spacing_cm)

    n_p = len(dense_xy)
    vec_pts = []
    for idx, (x, y) in enumerate(dense_xy):
        end_taper = -140.0 if (idx == 0 or idx == n_p - 1) else 0.0
        vec_pts.append(unreal.Vector(x, y, trace_z(x, y) + lift_cm + end_taper))

    tans = []
    for idx in range(n_p):
        p_prev = vec_pts[max(0, idx - 1)]
        p_next = vec_pts[min(n_p - 1, idx + 1)]
        tans.append((p_next - p_prev) * 0.5)

    for i in range(n_p - 1):
        p0, p1 = vec_pts[i], vec_pts[i + 1]
        dp = p1 - p0
        seg_d = dp.length()
        if seg_d < 200.0:
            continue
        t0, t1 = tans[i], tans[i + 1]
        if t0.length() > seg_d * 0.85:
            t0 = t0 * (seg_d * 0.85 / t0.length())
        if t1.length() > seg_d * 0.85:
            t1 = t1 * (seg_d * 0.85 / t1.length())
        sma = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.SplineMeshActor, p0)
        sma.set_actor_label(f"{prefix}_{i}")
        sma.set_editor_property("enable_auto_lod_generation", False)
        smc = sma.spline_mesh_component
        smc.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
        smc.set_static_mesh(sm_mesh)
        smc.set_forward_axis(unreal.SplineMeshAxis.X, True)
        smc.set_start_and_end(unreal.Vector(0.0, 0.0, 0.0), t0, dp, t1, True)
        w_sc = 0.90 if is_trail else 0.78
        smc.set_start_scale(unreal.Vector2D(w_sc, 1.0), False)
        smc.set_end_scale(unreal.Vector2D(w_sc, 1.0), True)
        smc.set_cast_shadow(False)
        smc.set_editor_property("ld_max_draw_distance", 45000.0 if is_trail else 75000.0)
        smc.set_collision_enabled(unreal.CollisionEnabled.QUERY_AND_PHYSICS)
        smc.set_collision_profile_name("BlockAll")
        tag_dls(sma, dls + [region_dl_for_xy(p0.x, p0.y)])
        if is_trail:
            trail_count += 1
        else:
            road_count += 1
        if i % 2 == 0 or i == n_p - 2:
            mid = (p0 + p1) * 0.5
            yaw = math.degrees(math.atan2(dp.y, dp.x))
            cz_w = 900.0 if is_trail else 1350.0
            spawn_clear_box(f"ClearZone_KAL_R_{clear_count}", mid.x, mid.y, mid.z, max(1200.0, seg_d * 2.15), cz_w, 3400.0, yaw=yaw)
            clear_count += 1


for rname, sp_cm in (
    ("Road_GomukhiGate_to_Vellimalai", 6400.0),
    ("Road_Vellimalai_to_Karumandurai", 7800.0),
    ("Road_Vellimalai_to_ChinnaHamlet", 7600.0),
    ("Road_Karumandurai_to_PeriyaPeak", 6600.0),
    ("Road_Chinna_to_ManimukthaOutpost", 7200.0),
):
    build_spline_corridor(f"RoadSeg_KAL_{rname[:12]}", routes[rname], sm_road, lift_cm=-10.0, spacing_cm=sp_cm, is_trail=False)

for tname in (
    "Trail_Vellimalai_to_PeriyarRim",
    "Trail_GomukhiGate_to_PeriyarPool",
    "Trail_Vellimalai_to_MegamFalls",
    "Trail_ChinnaHamlet_to_NorthCrest",
):
    build_spline_corridor(f"TrailSeg_KAL_{tname[:12]}", routes[tname], sm_trail, lift_cm=-8.0, spacing_cm=5600.0, is_trail=True)

ghat_pts = routes["Road_GomukhiGate_to_Vellimalai"]
for idx in range(12, len(ghat_pts) - 12, 22):
    px, py = ghat_pts[idx][0], ghat_pts[idx][1]
    px2, py2 = ghat_pts[idx + 1][0], ghat_pts[idx + 1][1]
    yaw = math.degrees(math.atan2(py2 - py, px2 - px))
    nx, ny = -math.sin(math.radians(yaw)) * 520.0, math.cos(math.radians(yaw)) * 520.0
    m = sm_mile if idx % 44 == 12 else sm_sign
    lbl_pre = "Milestone_KAL_Ghat" if m == sm_mile else "HairpinPost_KAL_Ghat"
    a = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(px + nx, py + ny, trace_z(px + nx, py + ny)))
    a.set_actor_label(f"{lbl_pre}_{idx}")
    a.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw + 90.0, roll=0.0), True)
    a.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(m)
    tag_dls(a, ["DL_RoadsSettlements", region_dl_for_xy(px, py)])

crossing_routes = {
    "Bridge_GomukhiUpperHighway": routes["Road_GomukhiGate_to_Vellimalai"],
    "Bridge_PeriyarGorgeTrail": routes["Trail_GomukhiGate_to_PeriyarPool"],
    "Bridge_ManimukthaNEStream": routes["Road_Chinna_to_ManimukthaOutpost"],
    "Bridge_KarumanduraiBrook": routes["Road_Karumandurai_to_PeriyaPeak"],
}
for bname, cinfo in crossings.items():
    pt, rpt = cinfo["road_pt"], cinfo["river_pt"]
    bx, by = pt[0], pt[1]
    bz = max(trace_z(bx, by), rpt[2] + 95.0) + 28.0
    r_list = crossing_routes.get(bname, [])
    yaw = 35.0
    for k_i, k_pt in enumerate(r_list):
        if math.hypot(k_pt[0] - bx, k_pt[1] - by) < 10.0:
            p_a = r_list[max(0, k_i - 1)]
            p_b = r_list[min(len(r_list) - 1, k_i + 1)]
            yaw = math.degrees(math.atan2(p_b[1] - p_a[1], p_b[0] - p_a[0]))
            break
    ba = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(bx, by, bz))
    ba.set_actor_label(f"Bridge_KAL_{bname}")
    ba.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
    ba.set_actor_scale3d(unreal.Vector(1.55, 1.38, 1.12))
    ba.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_bridge)
    tag_dls(ba, ["DL_RoadsSettlements", region_dl_for_xy(bx, by)])
    spawn_clear_box(f"ClearZone_KAL_{bname}", bx, by, bz, 3800.0, 2600.0, 3200.0, yaw=yaw)

saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {
    "removed": removed,
    "lz_gomukhi": round(lz_gomukhi, 1),
    "lz_periyar": round(lz_periyar, 1),
    "rivers": riv_counts,
    "roads": road_count,
    "trails": trail_count,
    "clear_zones": clear_count,
    "bridges": len(crossings),
    "saved": saved,
}
