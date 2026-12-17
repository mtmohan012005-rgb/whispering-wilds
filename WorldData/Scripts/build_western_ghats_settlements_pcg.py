"""Build Stage 5A PCG biome graphs, populate regional PCGVolumes, settlements, watchtowers & NavMesh."""

import json
import math
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\western_ghats_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats"
PCG_DIR = "/Game/TheWhisperingWilds/World/EnvironmentArt/PCG"
MESH_UE = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"

eal = unreal.EditorAssetLibrary
lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
eal.make_directory(PCG_DIR)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_WesternGhats" not in world.get_path_name():
    lsys.load_level(MAP_UE)
    world = unreal.EditorLevelLibrary.get_editor_world()

data = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
wp = data["waypoints"]

dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}

def tag_dls(actor, dl_keys):
    for k in dl_keys:
        if k in dl_map:
            dle.add_actor_to_data_layer(actor, dl_map[k])

def region_dl_for_xy(x, y):
    if x > 200000.0 and y > 100000.0:
        return "DL_Region_CoonoorGhat"
    if y > 200000.0:
        return "DL_Region_AvalancheValleys"
    if x < -450000.0:
        return "DL_Region_MudumalaiShola"
    return "DL_Region_OotyDoddabetta"

def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 350000.0), unreal.Vector(x, y, 0.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    if hit and hit.to_tuple()[0]:
        return float(hit.to_tuple()[4].z)
    return 180000.0

# Clean prior generated settlement/PCG/Nav actors if re-run
PREFIXES = ("Hamlet_", "Outpost_", "Lookout_", "PCG_WG_", "ClearZone_Set_", "NavMesh_WG_", "Lantern_WG_")
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)

# =========================================================================
# 1. CREATE CLEARZONES FIRST (so PCG_WG_* generation sees all pad exclusions)
# =========================================================================
sm_cube = unreal.load_asset("/Engine/BasicShapes/Cube")

def spawn_pad_clear(label, x, y, z, sx, sy, sz=3200.0):
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
    act.set_actor_label(label)
    act.set_actor_scale3d(unreal.Vector(sx / 100.0, sy / 100.0, sz / 100.0))
    smc = act.get_component_by_class(unreal.StaticMeshComponent)
    smc.set_static_mesh(sm_cube)
    smc.set_visibility(False); smc.set_hidden_in_game(True); smc.set_cast_shadow(False)
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    act.tags = [unreal.Name("PCGClearZone")]
    tag_dls(act, ["DL_Vegetation", region_dl_for_xy(x, y)])

spawn_pad_clear("ClearZone_Set_AvalancheHamlet", wp["Avalanche_Hamlet_Flat"]["x"], wp["Avalanche_Hamlet_Flat"]["y"], wp["Avalanche_Hamlet_Flat"]["z"], 11500.0, 11500.0)
spawn_pad_clear("ClearZone_Set_OotyHub", wp["Ooty_Saddle_Hub"]["x"], wp["Ooty_Saddle_Hub"]["y"], wp["Ooty_Saddle_Hub"]["z"], 8500.0, 8500.0)
spawn_pad_clear("ClearZone_Set_AnamalaiLookout", wp["Anamalai_Lookout"]["x"], wp["Anamalai_Lookout"]["y"], wp["Anamalai_Lookout"]["z"], 5500.0, 5500.0)
spawn_pad_clear("ClearZone_Set_DoddabettaPeak", wp["Doddabetta_Peak"]["x"], wp["Doddabetta_Peak"]["y"], wp["Doddabetta_Peak"]["z"], 7000.0, 7000.0)
spawn_pad_clear("ClearZone_Set_WaterfallLookout", 602000.0, 636000.0, trace_z(602000.0, 636000.0), 5500.0, 5500.0)

# =========================================================================
# 2. SETTLEMENTS, WATCHTOWERS, TEA ROWS, LANTERNS & NAVMESH
# =========================================================================
sm_cottage = unreal.load_asset(f"{MESH_UE}/SM_WG_HamletCottage")
sm_tower = unreal.load_asset(f"{MESH_UE}/SM_WG_WatchTower")
sm_tea = unreal.load_asset(f"{MESH_UE}/SM_WG_TeaBush_A")
sm_cairn = unreal.load_asset(f"{MESH_UE}/SM_WG_CairnStones")
sm_sign = unreal.load_asset(f"{MESH_UE}/SM_WG_WoodenSignpost")
sm_mile = unreal.load_asset(f"{MESH_UE}/SM_WG_MilestonePost")

def spawn_sm(label, mesh, x, y, yaw=0.0, scale=(1.0, 1.0, 1.0), z_bias=0.0, dls=("DL_RoadsSettlements",)):
    z = trace_z(x, y) + z_bias
    a = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
    a.set_actor_label(label)
    a.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
    a.set_actor_scale3d(unreal.Vector(*scale))
    a.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(mesh)
    tag_dls(a, list(dls) + [region_dl_for_xy(x, y)])
    return a, z

def spawn_lantern(label, x, y, z_off=260.0):
    z = trace_z(x, y) + z_off
    pl = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PointLight, unreal.Vector(x, y, z))
    pl.set_actor_label(label)
    plc = pl.get_component_by_class(unreal.PointLightComponent)
    plc.set_editor_property("intensity", 180.0)
    plc.set_editor_property("attenuation_radius", 1400.0)
    plc.set_light_color(unreal.LinearColor(1.0, 0.56, 0.14, 1.0))
    plc.set_cast_shadows(False)
    tag_dls(pl, ["DL_RoadsSettlements", region_dl_for_xy(x, y)])

# A. Avalanche Ghats Hamlet (-293000, 572000) - dead flat 0.0 deg valley pocket
ax, ay = wp["Avalanche_Hamlet_Flat"]["x"], wp["Avalanche_Hamlet_Flat"]["y"]
for idx, (dx, dy, yaw, sc) in enumerate([
    (-1400.0, -900.0, 35.0, (1.1, 1.1, 1.05)),
    (1350.0, -1100.0, 145.0, (1.0, 1.05, 1.0)),
    (-1100.0, 1300.0, -45.0, (1.05, 1.0, 1.0)),
    (1450.0, 1200.0, -135.0, (1.15, 1.1, 1.1)),
]):
    spawn_sm(f"Hamlet_Cottage_{idx:02d}", sm_cottage, ax + dx, ay + dy, yaw=yaw, scale=sc, z_bias=-15.0)
spawn_sm("Hamlet_WatchTower", sm_tower, ax + 2400.0, ay - 200.0, yaw=180.0, z_bias=-15.0)
spawn_sm("Hamlet_HearthCairn", sm_cairn, ax, ay, yaw=20.0, scale=(1.5, 1.5, 1.3), z_bias=-10.0)
spawn_lantern("Lantern_WG_HamletCourtyard", ax, ay, 240.0)
spawn_lantern("Lantern_WG_HamletTower", ax + 2400.0, ay - 200.0, 560.0)
# Village kitchen tea garden rows
for r_i in range(3):
    for c_i in range(4):
        spawn_sm(f"Hamlet_TeaBush_{r_i}_{c_i}", sm_tea, ax - 3200.0 + c_i * 280.0, ay - 2600.0 + r_i * 340.0, yaw=15.0 * c_i, scale=(0.85, 0.85, 0.85))

# B. Ooty Saddle Staging Outpost (-61000, -43000) near PlayerStart
ox, oy = wp["Ooty_Saddle_Hub"]["x"], wp["Ooty_Saddle_Hub"]["y"]
spawn_sm("Outpost_Ooty_Cottage", sm_cottage, ox + 1600.0, oy - 1200.0, yaw=-125.0, z_bias=-15.0)
spawn_sm("Outpost_Ooty_WatchTower", sm_tower, ox - 1500.0, oy - 1400.0, yaw=40.0, z_bias=-15.0)
spawn_sm("Outpost_Ooty_Cairn", sm_cairn, ox + 400.0, oy - 1500.0, yaw=0.0, scale=(1.2, 1.2, 1.1))
spawn_lantern("Lantern_WG_OotyOutpost", ox + 1250.0, oy - 1050.0, 260.0)

# C. Anamalai South Ridge Watchtower (-627000, 588000)
anx, any = wp["Anamalai_Lookout"]["x"], wp["Anamalai_Lookout"]["y"]
spawn_sm("Lookout_Anamalai_WatchTower", sm_tower, anx, any, yaw=-60.0, z_bias=-15.0)
spawn_sm("Lookout_Anamalai_Cairn", sm_cairn, anx + 650.0, any + 450.0, yaw=30.0)
spawn_lantern("Lantern_WG_AnamalaiLookout", anx, any, 560.0)

# D. Doddabetta Peak Observatory (24000, -406000) & Coonoor Waterfall Overlook (602000, 636000)
dx, dy = wp["Doddabetta_Peak"]["x"], wp["Doddabetta_Peak"]["y"]
spawn_sm("Lookout_Doddabetta_Tower", sm_tower, dx, dy, yaw=135.0, z_bias=-15.0)
spawn_sm("Lookout_Doddabetta_Milestone", sm_mile, dx + 520.0, dy + 260.0, yaw=90.0)
spawn_sm("Lookout_Waterfall_Tower", sm_tower, 602000.0, 636000.0, yaw=65.0, z_bias=-15.0)
spawn_sm("Lookout_Waterfall_Sign", sm_sign, 602700.0, 636600.0, yaw=145.0)

# NavMeshBoundsVolumes around hubs & hamlet (DL_Navigation)
for nlbl, nx, ny, sx, sy in [
    ("NavMesh_WG_OotyHub", ox, oy, 22000.0, 22000.0),
    ("NavMesh_WG_AvalancheHamlet", ax, ay, 24000.0, 24000.0),
    ("NavMesh_WG_WaterfallOverlook", 602000.0, 636000.0, 18000.0, 18000.0),
]:
    nz = trace_z(nx, ny)
    nav = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.NavMeshBoundsVolume, unreal.Vector(nx, ny, nz))
    nav.set_actor_label(nlbl)
    nav.set_actor_scale3d(unreal.Vector(sx / 200.0, sy / 200.0, 8000.0 / 200.0))
    tag_dls(nav, ["DL_Navigation", region_dl_for_xy(nx, ny)])

# =========================================================================
# 3. BUILD 5 PRODUCTION PCG BIOME GRAPHS & POPULATE REGIONAL VOLUMES
# =========================================================================
def build_wg_pcg(src_template, dest_name, min_z, max_z, ppsm, entries_cfg):
    dest_path = f"{PCG_DIR}/{dest_name}"
    if eal.does_asset_exist(dest_path):
        eal.delete_asset(dest_path)
    eal.duplicate_asset(src_template, dest_path)
    graph = unreal.load_asset(dest_path)
    for node in graph.nodes:
        s = node.get_settings()
        cname = s.get_class().get_name()
        if cname == "PCGSurfaceSamplerSettings":
            s.set_editor_property("points_per_squared_meter", float(ppsm))
        elif cname == "PCGFilterByAttributeSettings":
            fop = s.get_editor_property("filter_operator")
            th = s.get_editor_property("threshold")
            at_v = th.get_editor_property("attribute_types")
            if "GREATER" in str(fop):
                at_v.set_editor_property("float_value", float(min_z))
            elif "LESSER" in str(fop):
                at_v.set_editor_property("float_value", float(max_z))
            th.set_editor_property("attribute_types", at_v)
            s.set_editor_property("threshold", th)
        elif cname == "PCGStaticMeshSpawnerSettings":
            ms = s.get_editor_property("mesh_selector_instance")
            cur_entries = list(ms.get_editor_property("mesh_entries"))
            template_entry = cur_entries[0]
            new_entries = []
            for sm_name, weight, c0, c1, shadow in entries_cfg:
                e = unreal.PCGMeshSelectorWeightedEntry()
                desc = e.get_editor_property("descriptor")
                sm_asset = unreal.load_asset(f"{MESH_UE}/{sm_name}")
                desc.set_editor_property("static_mesh", sm_asset)
                desc.set_editor_property("instance_start_cull_distance", int(c0))
                desc.set_editor_property("instance_end_cull_distance", int(c1))
                desc.set_editor_property("cast_shadow", bool(shadow))
                e.set_editor_property("descriptor", desc)
                e.set_editor_property("weight", int(weight))
                new_entries.append(e)
            ms.set_editor_property("mesh_entries", new_entries)
    eal.save_loaded_asset(graph, False)
    return graph

pcg_shola = build_wg_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_WG_SholaForest",
    82000.0, 228000.0, 0.0024,
    [
        ("SM_WG_SholaTree_A", 140, 36000, 58000, True),
        ("SM_WG_SholaTree_B", 115, 36000, 58000, True),
        ("SM_WG_Conifer_A", 55, 36000, 58000, True),
        ("SM_WG_DeadwoodSnag_A", 12, 24000, 40000, True),
    ]
)
pcg_conifer = build_wg_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_WG_ConiferRidge",
    190000.0, 258000.0, 0.0019,
    [
        ("SM_WG_Conifer_A", 155, 38000, 62000, True),
        ("SM_WG_SholaTree_B", 45, 38000, 62000, True),
        ("SM_WG_Boulder_A", 22, 18000, 32000, True),
    ]
)
pcg_tea = build_wg_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_TeaPlantation", "PCG_WG_TeaPlantation",
    152000.0, 212000.0, 0.036,
    [
        ("SM_WG_TeaBush_A", 86, 11000, 18500, True),
        ("SM_WG_Fern_A", 14, 5500, 9500, False),
    ]
)
pcg_cliff = build_wg_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_HighlandRock", "PCG_WG_CliffOutcrops",
    72000.0, 264000.0, 0.0022,
    [
        ("SM_WG_CliffOutcrop_A", 72, 26000, 44000, True),
        ("SM_WG_Boulder_A", 92, 16000, 28000, True),
        ("SM_WG_DeadwoodSnag_A", 16, 18000, 30000, True),
    ]
)
pcg_ground = build_wg_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_WG_GroundCover",
    78000.0, 254000.0, 0.009,
    [
        ("SM_WG_Fern_A", 95, 6000, 10000, False),
        ("SM_WG_GrassClump_A", 130, 5500, 9500, False),
        ("SM_WG_FallenLog_A", 10, 9500, 16500, True),
        ("SM_WG_Boulder_A", 16, 11000, 18500, True),
    ]
)

# Spawn curated biome PCGVolumes across all key Western Ghats regions
pcg_volumes_cfg = [
    # (label, graph, x, y, sx_cm, sy_cm, sz_cm)
    ("PCG_WG_Ooty_Forest", pcg_shola, -85000.0, -70000.0, 160000.0, 160000.0, 75000.0),
    ("PCG_WG_Ooty_Ground", pcg_ground, -85000.0, -70000.0, 130000.0, 130000.0, 75000.0),
    ("PCG_WG_Doddabetta_Conifer", pcg_conifer, 24000.0, -340000.0, 170000.0, 170000.0, 85000.0),
    ("PCG_WG_Doddabetta_Rocks", pcg_cliff, 24000.0, -380000.0, 140000.0, 140000.0, 85000.0),
    ("PCG_WG_Mudumalai_Shola", pcg_shola, -660000.0, -690000.0, 180000.0, 180000.0, 70000.0),
    ("PCG_WG_Mudumalai_Ground", pcg_ground, -660000.0, -690000.0, 140000.0, 140000.0, 70000.0),
    ("PCG_WG_Avalanche_Forest", pcg_shola, -270000.0, 560000.0, 170000.0, 170000.0, 80000.0),
    ("PCG_WG_Avalanche_Ground", pcg_ground, -290000.0, 570000.0, 130000.0, 130000.0, 75000.0),
    ("PCG_WG_Avalanche_Rocks", pcg_cliff, -450000.0, 580000.0, 140000.0, 140000.0, 85000.0),
    ("PCG_WG_Coonoor_Tea", pcg_tea, 480000.0, 455000.0, 105000.0, 105000.0, 65000.0),
    ("PCG_WG_Coonoor_Forest", pcg_shola, 480000.0, 520000.0, 170000.0, 170000.0, 95000.0),
    ("PCG_WG_Coonoor_Cliffs", pcg_cliff, 640000.0, 740000.0, 170000.0, 180000.0, 155000.0),
    ("PCG_WG_Kallar_Forest", pcg_shola, 680000.0, 860000.0, 150000.0, 150000.0, 90000.0),
]

pcg_counts = {}
for lbl, grp, px, py, sx, sy, sz in pcg_volumes_cfg:
    pz = trace_z(px, py)
    pv = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PCGVolume, unreal.Vector(px, py, pz))
    pv.set_actor_label(lbl)
    pv.set_actor_scale3d(unreal.Vector(sx / 200.0, sy / 200.0, sz / 200.0))
    pc = pv.get_component_by_class(unreal.PCGComponent)
    pc.set_graph(grp)
    pc.set_editor_property("generation_trigger", unreal.PCGComponentGenerationTrigger.GENERATE_ON_DEMAND)
    tag_dls(pv, ["DL_Vegetation", region_dl_for_xy(px, py)])
    pc.generate_local(True)
    pts_cnt = 0
    try:
        td = pc.get_generated_graph_output().tagged_data
        for item in td:
            if hasattr(item.data, "get_points"):
                pts_cnt += len(item.data.get_points())
    except Exception:
        pass
    pcg_counts[lbl] = pts_cnt

mw = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_WaterfallCascade")
m_wf_exprs = unreal.MaterialEditingLibrary.get_num_material_expressions(mw) if mw else 0

saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {"pcg_volumes": len(pcg_counts), "pcg_points": pcg_counts, "m_wf_exprs": m_wf_exprs, "saved": saved}
