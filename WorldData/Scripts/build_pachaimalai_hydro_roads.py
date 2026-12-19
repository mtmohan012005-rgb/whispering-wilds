"""Spawn Stage 5D L_TN_Pachaimalai WaterZone, Koraiyar Plunge Pool, Check-Dam Reservoir, Rivers, Waterfall, Roads, Trails & Bridges."""

import json
import math
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\pachaimalai_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai"

lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_Pachaimalai" not in world.get_path_name():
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
    if x > 110000.0:
        return "DL_PCM_KoraiyarGorgeFalls"
    if x < -195000.0 and y > -150000.0:
        return "DL_PCM_TuraiyurFoothills"
    if y < -150000.0:
        return "DL_PCM_PachaiPeakShola"
    return "DL_PCM_PachaiyoorPlateau"


PREFIXES = (
    "WaterZone_PCM", "WaterBodyLake_PCM_", "WaterBodyRiver_PCM_",
    "WaterfallRibbon_PCM_", "WaterfallRock_PCM_", "WaterfallMist_PCM_", "Amb_PCM_Waterfall",
    "RoadSeg_PCM_", "TrailSeg_PCM_", "Bridge_PCM_", "Signpost_PCM_",
    "Milestone_PCM_", "HairpinPost_PCM_", "Cairn_PCM_", "ClearZone_PCM_",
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
    return float(hit.to_tuple()[4].z) if (hit and hit.to_tuple()[0]) else 74800.0


sm_road = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_RoadSegment")
sm_trail = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TrailSegment")
sm_wfall = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WaterfallRibbon")
sm_bridge = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TimberBridge")
sm_sign = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WoodenSignpost")
sm_mile = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_MilestonePost")
sm_cairn = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_CairnStones")
sm_cube = unreal.load_asset("/Engine/BasicShapes/Cube")
ns_mist = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_WaterfallMist")
snd_casc = unreal.load_asset("/Game/TheWhisperingWilds/World/Pachaimalai/Audio/Amb_PCM_KoraiyarCascade")
sm_cliff = unreal.load_asset("/Game/TheWhisperingWilds/World/Pachaimalai/Meshes/SM_PCM_GneissOutcrop_A")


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
# 1. HYDROLOGY (DL_Water): WaterZone + NE Koraiyar Plunge Pool + Foothill Check-Dam + 5 Rivers
# =========================================================================
wz = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.WaterZone, unreal.Vector(0.0, 0.0, 64600.0))
wz.set_actor_label("WaterZone_PCM")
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
    spawn_clear_box(f"ClearZone_PCM_{name}", cx, cy, lz, rx * 1.45, ry * 1.45, 5500.0)
    return lz


lz_plunge = build_water_lake("WaterBodyLake_PCM_KoraiyarPool", wp["Koraiyar_PlungePool"]["x"], wp["Koraiyar_PlungePool"]["y"], 12500.0, 10500.0, 29450.0)
lz_checkdam = build_water_lake("WaterBodyLake_PCM_VeeraRamarDam", wp["VeeraRamar_CheckDam"]["x"], wp["VeeraRamar_CheckDam"]["y"], 15500.0, 12500.0, 25100.0)


def build_water_river(name, raw_pts, extra_z=35.0):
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
    if not sampled or math.hypot(ex - sampled[-1].x, ey - sampled[-1].y) > 100.0:
        ez = min(trace_z(ex, ey) + extra_z, prev_z - 25.0 if prev_z else 72000.0)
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
    ("River_Plateau_to_KoraiyarCrest", "WaterBodyRiver_PCM_PlateauFeeder", 35.0),
    ("River_PlungePool_to_CheckDam", "WaterBodyRiver_PCM_GorgeToDam", 40.0),
    ("River_CheckDam_to_SwethaExit", "WaterBodyRiver_PCM_SwethaOutflow", 35.0),
    ("River_WestBasin_to_CentralValley", "WaterBodyRiver_PCM_WestValleyBrook", 32.0),
    ("River_SouthBasin_to_EastValley", "WaterBodyRiver_PCM_SouthValleyBrook", 35.0),
]:
    riv_counts[label] = build_water_river(label, routes[rname], extra_z=ez)

# =========================================================================
# 2. NE KORAIYAR-INSPIRED WATERFALL CASCADE, OUTCROP FRAME, MIST & AUDIO
# =========================================================================
wf_top = unreal.Vector(wp["Koraiyar_WaterfallCrest"]["x"], wp["Koraiyar_WaterfallCrest"]["y"], trace_z(wp["Koraiyar_WaterfallCrest"]["x"], wp["Koraiyar_WaterfallCrest"]["y"]) + 150.0)
wf_bot = unreal.Vector(wp["Koraiyar_PlungePool"]["x"] - 8000.0, wp["Koraiyar_PlungePool"]["y"] + 3000.0, lz_plunge + 180.0)
n_wf = 10
dx_w = wf_bot.x - wf_top.x
dy_w = wf_bot.y - wf_top.y
yaw_wf = math.degrees(math.atan2(dy_w, dx_w))
horiz_w = math.hypot(dx_w, dy_w) / n_wf
for i in range(n_wf):
    u0 = i / n_wf
    u1 = (i + 1) / n_wf
    px = wf_top.x + dx_w * (u0 + 0.5 / n_wf)
    py = wf_top.y + dy_w * (u0 + 0.5 / n_wf)
    z0 = trace_z(wf_top.x + dx_w * u0, wf_top.y + dy_w * u0) + 120.0
    z1 = trace_z(wf_top.x + dx_w * u1, wf_top.y + dy_w * u1) + 120.0
    pz = 0.5 * (z0 + z1)
    seg_len = math.hypot(horiz_w, abs(z0 - z1)) * 1.18
    pitch_wf = math.degrees(math.atan2(z1 - z0, horiz_w))
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(px, py, pz))
    act.set_actor_label(f"WaterfallRibbon_PCM_{i}")
    act.set_actor_rotation(unreal.Rotator(pitch=pitch_wf, yaw=yaw_wf, roll=0.0), True)
    act.set_actor_scale3d(unreal.Vector(seg_len / 600.0, 2.2, 1.3))
    smc = act.get_component_by_class(unreal.StaticMeshComponent)
    smc.set_static_mesh(sm_wfall)
    smc.set_collision_profile_name("NoCollision")
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    smc.set_editor_property("generate_overlap_events", False)
    smc.set_cast_shadow(False)
    tag_dls(act, ["DL_Water", "DL_PCM_KoraiyarGorgeFalls"])

for i, (ox, oy, sc) in enumerate([
    (wf_top.x - 1200.0, wf_top.y - 2400.0, (2.2, 2.0, 2.6)),
    (wf_top.x + 1200.0, wf_top.y + 2400.0, (2.0, 2.3, 2.4)),
    (wf_bot.x - 1600.0, wf_bot.y - 3200.0, (2.6, 2.2, 2.2)),
    (wf_bot.x + 1600.0, wf_bot.y + 3200.0, (2.4, 2.6, 2.1)),
]):
    rk = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(ox, oy, trace_z(ox, oy) - 180.0))
    rk.set_actor_label(f"WaterfallRock_PCM_{i}")
    rk.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw_wf + 32.0 * i, roll=0.0), True)
    rk.set_actor_scale3d(unreal.Vector(*sc))
    rk.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_cliff)
    tag_dls(rk, ["DL_Water", "DL_PCM_KoraiyarGorgeFalls"])

if ns_mist:
    for m_lbl, mx, my, mz, msc in [
        ("WaterfallMist_PCM_Crest", wf_top.x, wf_top.y, wf_top.z - 200.0, 4.0),
        ("WaterfallMist_PCM_Plunge", wf_bot.x, wf_bot.y, wf_bot.z + 500.0, 6.5),
    ]:
        na = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.NiagaraActor, unreal.Vector(mx, my, mz))
        na.set_actor_label(m_lbl)
        nc = na.get_component_by_class(unreal.NiagaraComponent)
        nc.set_asset(ns_mist)
        na.set_actor_scale3d(unreal.Vector(msc, msc, msc))
        tag_dls(na, ["DL_Water", "DL_PCM_KoraiyarGorgeFalls"])

if snd_casc:
    sa = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(wf_bot.x, wf_bot.y, wf_bot.z + 300.0))
    sa.set_actor_label("Amb_PCM_Waterfall")
    ac = sa.get_component_by_class(unreal.AudioComponent)
    ac.set_editor_property("sound", snd_casc)
    ac.set_editor_property("override_attenuation", True)
    att = ac.get_editor_property("attenuation_overrides")
    att.set_editor_property("attenuation_shape_extents", unreal.Vector(14000.0, 0.0, 0.0))
    att.set_editor_property("falloff_distance", 56000.0)
    ac.set_editor_property("attenuation_overrides", att)
    tag_dls(sa, ["DL_Audio", "DL_Water", "DL_PCM_KoraiyarGorgeFalls"])

# =========================================================================
# 3. ESCARPMENT GHAT ROAD, PLATEAU HIGHWAYS, FOREST TRAILS & TIMBER BRIDGES
# =========================================================================
road_count = 0
trail_count = 0
clear_count = 0

_SETTLEMENT_CENTERS = [
    (wp["Pachaiyoor_VillageHub"]["x"], wp["Pachaiyoor_VillageHub"]["y"], 2600.0),
    (wp["Turaiyur_GhatGate"]["x"], wp["Turaiyur_GhatGate"]["y"], 1700.0),
    (wp["Kombaiyoor_TapiocaHamlet"]["x"], wp["Kombaiyoor_TapiocaHamlet"]["y"], 2200.0),
    (wp["Pachaimalai_EcoOutpost"]["x"], wp["Pachaimalai_EcoOutpost"]["y"], 1600.0),
    (wp["PachaiPeak_SholaCrest"]["x"], wp["PachaiPeak_SholaCrest"]["y"], 1300.0),
    (wp["SouthCrest_Viewpoint"]["x"], wp["SouthCrest_Viewpoint"]["y"], 1100.0),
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


def _resample_spacing(xy_pts, target_cm=4200.0):
    if len(xy_pts) < 2:
        return list(xy_pts)
    out = [xy_pts[0]]
    acc = 0.0
    for i in range(1, len(xy_pts)):
        x0, y0 = out[-1]
        x1, y1 = xy_pts[i]
        d = math.hypot(x1 - x0, y1 - y0)
        if i == len(xy_pts) - 1:
            if d < 1400.0 and len(out) > 1:
                out[-1] = (x1, y1)
            else:
                out.append((x1, y1))
        elif acc + d >= target_cm:
            out.append((x1, y1))
            acc = 0.0
        else:
            acc += d
    return out


def build_spline_corridor(prefix, raw_pts, sm_mesh, lift_cm=-10.0, is_trail=False):
    global road_count, trail_count, clear_count
    dls = ["DL_RoadsSettlements"]
    trimmed = [(float(p[0]), float(p[1])) for p in raw_pts if not _inside_hub_plaza(float(p[0]), float(p[1]))]
    if len(trimmed) < 2:
        trimmed = [(float(p[0]), float(p[1])) for p in raw_pts]

    smoothed = _chaikin_smooth(trimmed, passes=2)
    dense_xy = _resample_spacing(smoothed, target_cm=3800.0 if is_trail else 4200.0)

    n_p = len(dense_xy)
    vec_pts = []
    for idx, (x, y) in enumerate(dense_xy):
        end_taper = -140.0 if (idx == 0 or idx == n_p - 1) else 0.0
        vec_pts.append(unreal.Vector(x, y, trace_z(x, y) + lift_cm + end_taper))

    # Catmull-Rom vertex tangents clamped to segment span for clean C1 curves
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
        t0 = tans[i]
        t1 = tans[i + 1]
        if t0.length() > seg_d * 0.85:
            t0 = t0 * (seg_d * 0.85 / t0.length())
        if t1.length() > seg_d * 0.85:
            t1 = t1 * (seg_d * 0.85 / t1.length())
        # Zero roll via right vector in XY; forward axis X matches native SM_WG_Road/TrailSegment
        sma = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.SplineMeshActor, p0)
        sma.set_actor_label(f"{prefix}_{i}")
        sma.set_editor_property("enable_auto_lod_generation", False)
        smc = sma.spline_mesh_component
        smc.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
        smc.set_static_mesh(sm_mesh)
        smc.set_forward_axis(unreal.SplineMeshAxis.X, True)
        smc.set_start_and_end(unreal.Vector(0.0, 0.0, 0.0), t0, dp, t1, True)
        if not is_trail:
            smc.set_start_scale(unreal.Vector2D(0.75, 1.0), False)
            smc.set_end_scale(unreal.Vector2D(0.75, 1.0), True)
        else:
            smc.set_start_scale(unreal.Vector2D(0.90, 1.0), False)
            smc.set_end_scale(unreal.Vector2D(0.90, 1.0), True)
        smc.set_cast_shadow(False)
        smc.set_editor_property("ld_max_draw_distance", 65000.0 if not is_trail else 42000.0)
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
            cz_w = 850.0 if is_trail else 1200.0
            spawn_clear_box(f"ClearZone_PCM_R_{clear_count}", mid.x, mid.y, mid.z, max(900.0, seg_d * 2.15), cz_w, 3000.0, yaw=yaw)
            clear_count += 1


for rname in ("Road_TuraiyurGhat_to_Pachaiyoor", "Road_Pachaiyoor_to_KombaiyoorAgri", "Road_Pachaiyoor_to_EcoOutpost", "Road_NorthClearing_to_PachaiPeak"):
    build_spline_corridor(f"RoadSeg_PCM_{rname[:12]}", routes[rname], sm_road, lift_cm=-10.0, is_trail=False)

for tname in ("Trail_Pachaiyoor_to_NorthClearing", "Trail_EcoOutpost_to_FallsCrest", "Trail_Kombaiyoor_to_SouthViewpoint", "Trail_PlungePool_to_CheckDam"):
    build_spline_corridor(f"TrailSeg_PCM_{tname[:12]}", routes[tname], sm_trail, lift_cm=-8.0, is_trail=True)

# Escarpment Ghat bend posts & highway milestones along Road_TuraiyurGhat_to_Pachaiyoor
ghat_pts = routes["Road_TuraiyurGhat_to_Pachaiyoor"]
for idx in range(10, len(ghat_pts) - 10, 18):
    px, py = ghat_pts[idx][0], ghat_pts[idx][1]
    px2, py2 = ghat_pts[idx + 1][0], ghat_pts[idx + 1][1]
    yaw = math.degrees(math.atan2(py2 - py, px2 - px))
    nx, ny = -math.sin(math.radians(yaw)) * 460.0, math.cos(math.radians(yaw)) * 460.0
    m = sm_mile if idx % 36 == 10 else sm_sign
    lbl_pre = "Milestone_PCM_Ghat" if m == sm_mile else "HairpinPost_PCM_Ghat"
    a = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(px + nx, py + ny, trace_z(px + nx, py + ny)))
    a.set_actor_label(f"{lbl_pre}_{idx}")
    a.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw + 90.0, roll=0.0), True)
    a.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(m)
    tag_dls(a, ["DL_RoadsSettlements", region_dl_for_xy(px, py)])

# 3 Timber Bridges aligned to crossing road/trail tangents
crossing_routes = {
    "Bridge_NorthPlateauTrailStream": routes["Trail_Pachaiyoor_to_NorthClearing"],
    "Bridge_WestPlateauStream": routes["Road_NorthClearing_to_PachaiPeak"],
    "Bridge_OutpostMidStream": routes["Road_Pachaiyoor_to_EcoOutpost"],
}
for bname, cinfo in crossings.items():
    pt = cinfo["road_pt"]
    rpt = cinfo["river_pt"]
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
    ba.set_actor_label(f"Bridge_PCM_{bname}")
    ba.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
    ba.set_actor_scale3d(unreal.Vector(1.5, 1.35, 1.1))
    ba.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(sm_bridge)
    tag_dls(ba, ["DL_RoadsSettlements", region_dl_for_xy(bx, by)])
    spawn_clear_box(f"ClearZone_PCM_{bname}", bx, by, bz, 3600.0, 2600.0, 3200.0, yaw=yaw)

saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {
    "removed": removed,
    "lz_plunge": round(lz_plunge, 1),
    "lz_checkdam": round(lz_checkdam, 1),
    "rivers": riv_counts,
    "roads": road_count,
    "trails": trail_count,
    "clear_zones": clear_count,
    "bridges": len(crossings),
    "saved": saved,
}
