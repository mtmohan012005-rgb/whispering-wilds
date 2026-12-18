"""Spawn Stage 5B Anamalai fictional settlements, overlook towers, NavMesh, 7 WildlifeHabitats & 12 POIs."""

import json
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\anamalai_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_Anamalai"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
DATA_UE = "/Game/TheWhisperingWilds/World/Data"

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


def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, 0.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    if hit and hit.to_tuple()[0]:
        return float(hit.to_tuple()[4].z)
    return 111000.0


# Clean previous runs idempotently
PREFIXES = ("Set_ANM_", "ClearZone_ANM_Set_", "NavMesh_ANM_", "Lantern_ANM_", "POI_ANM_", "HAB_ANM_")
removed = 0
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)
        removed += 1

# =========================================================================
# 1. SETTLEMENT & LANDMARK CLEARZONES
# =========================================================================
sm_cube = unreal.load_asset("/Engine/BasicShapes/Cube")


def spawn_pad_clear(label, x, y, sx, sy, sz=3400.0):
    z = trace_z(x, y)
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
    act.set_actor_label(label)
    act.set_actor_scale3d(unreal.Vector(sx / 100.0, sy / 100.0, sz / 100.0))
    smc = act.get_component_by_class(unreal.StaticMeshComponent)
    smc.set_static_mesh(sm_cube)
    smc.set_visibility(False); smc.set_hidden_in_game(True); smc.set_cast_shadow(False)
    smc.set_collision_profile_name("NoCollision")
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    smc.set_editor_property("generate_overlap_events", False)
    act.tags = [unreal.Name("PCGClearZone")]
    tag_dls(act, ["DL_Vegetation", region_dl_for_xy(x, y)])


spawn_pad_clear("ClearZone_ANM_Set_ValparaiStation", wp["Valparai_Timber_Station"]["x"], wp["Valparai_Timber_Station"]["y"], 7200.0, 7200.0)
spawn_pad_clear("ClearZone_ANM_Set_KadamparaiHamlet", wp["Kadamparai_Ridge_Hamlet"]["x"], wp["Kadamparai_Ridge_Hamlet"]["y"], 9500.0, 9500.0)
spawn_pad_clear("ClearZone_ANM_Set_SholayarWatch", wp["Sholayar_Reservoir_Watch"]["x"], wp["Sholayar_Reservoir_Watch"]["y"], 7000.0, 7000.0)
spawn_pad_clear("ClearZone_ANM_Set_TopslipCamp", wp["Topslip_Range_Camp"]["x"], wp["Topslip_Range_Camp"]["y"], 8500.0, 8500.0)
spawn_pad_clear("ClearZone_ANM_Set_GrassHillsPeak", wp["GrassHills_Peak_Lookout"]["x"], wp["GrassHills_Peak_Lookout"]["y"], 4500.0, 4500.0)
spawn_pad_clear("ClearZone_ANM_Set_GorgeOverlook", wp["Sholayar_Gorge_Overlook"]["x"], wp["Sholayar_Gorge_Overlook"]["y"], 6000.0, 6000.0)

# =========================================================================
# 2. FICTIONAL TIMBER STATIONS, OUTPOSTS, OVERLOOKS & NAVMESH
# =========================================================================
sm_station = unreal.load_asset(f"{ANM_MESH}/SM_ANM_TimberStation")
sm_bamboo = unreal.load_asset(f"{ANM_MESH}/SM_ANM_BambooClump_A")
sm_tower = unreal.load_asset(f"{WG_MESH}/SM_WG_WatchTower")
sm_cairn = unreal.load_asset(f"{WG_MESH}/SM_WG_CairnStones")
sm_log = unreal.load_asset(f"{WG_MESH}/SM_WG_FallenLog_A")


def spawn_sm(label, mesh, x, y, yaw=0.0, scale=(1.0, 1.0, 1.0), z_bias=0.0):
    z = trace_z(x, y) + z_bias
    a = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
    a.set_actor_label(label)
    a.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
    a.set_actor_scale3d(unreal.Vector(*scale))
    a.get_component_by_class(unreal.StaticMeshComponent).set_static_mesh(mesh)
    tag_dls(a, ["DL_RoadsSettlements", region_dl_for_xy(x, y)])
    return a, z


def spawn_lantern(label, x, y, z_off=340.0):
    z = trace_z(x, y) + z_off
    pl = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PointLight, unreal.Vector(x, y, z))
    pl.set_actor_label(label)
    plc = pl.get_component_by_class(unreal.PointLightComponent)
    plc.set_editor_property("intensity", 45000.0)
    plc.set_editor_property("attenuation_radius", 3200.0)
    plc.set_light_color(unreal.LinearColor(1.0, 0.58, 0.16, 1.0))
    plc.set_cast_shadows(False)
    tag_dls(pl, ["DL_RoadsSettlements", region_dl_for_xy(x, y)])


# A. Valparai Timber Station [FICTIONAL] — Player Arrival Hub (26800, 6800)
vx, vy = wp["Valparai_Timber_Station"]["x"], wp["Valparai_Timber_Station"]["y"]
_ps = next((a for a in unreal.EditorLevelLibrary.get_all_level_actors() if "PlayerStart" in a.get_class().get_name()), None)
if _ps:
    _ps.set_actor_location(unreal.Vector(vx, vy, trace_z(vx, vy) + 100.0), False, False)
    _ps.set_editor_property("is_spatially_loaded", False)
spawn_sm("Set_ANM_Valparai_StationMain", sm_station, vx + 1150.0, vy - 1050.0, yaw=-145.0, scale=(1.1, 1.1, 1.1), z_bias=-15.0)
spawn_sm("Set_ANM_Valparai_StationAnnex", sm_station, vx - 1350.0, vy + 1200.0, yaw=35.0, scale=(0.95, 0.95, 0.95), z_bias=-15.0)
spawn_sm("Set_ANM_Valparai_WatchTower", sm_tower, vx - 1650.0, vy - 1200.0, yaw=50.0, z_bias=-15.0)
spawn_sm("Set_ANM_Valparai_HearthCairn", sm_cairn, vx + 250.0, vy + 200.0, yaw=15.0, scale=(1.35, 1.35, 1.25))
spawn_sm("Set_ANM_Valparai_TimberStack", sm_log, vx - 400.0, vy - 1900.0, yaw=20.0, scale=(1.2, 1.2, 1.2))
spawn_lantern("Lantern_ANM_ValparaiVeranda", vx + 950.0, vy - 900.0, 320.0)
spawn_lantern("Lantern_ANM_ValparaiTower", vx - 1650.0, vy - 1200.0, 560.0)

# B. Kadamparai-Inspired Ridge Hamlet [FICTIONAL] (-223200, 216800)
kx, ky = wp["Kadamparai_Ridge_Hamlet"]["x"], wp["Kadamparai_Ridge_Hamlet"]["y"]
spawn_sm("Set_ANM_Kadamparai_Lodge0", sm_station, kx - 1200.0, ky - 900.0, yaw=35.0, scale=(1.0, 1.0, 1.0), z_bias=-15.0)
spawn_sm("Set_ANM_Kadamparai_Lodge1", sm_station, kx + 1250.0, ky - 750.0, yaw=145.0, scale=(0.95, 0.95, 0.95), z_bias=-15.0)
spawn_sm("Set_ANM_Kadamparai_Lodge2", sm_station, kx + 150.0, ky + 1350.0, yaw=-95.0, scale=(1.0, 1.0, 1.0), z_bias=-15.0)
spawn_sm("Set_ANM_Kadamparai_Tower", sm_tower, kx - 1800.0, ky + 1100.0, yaw=-35.0, z_bias=-15.0)
spawn_sm("Set_ANM_Kadamparai_Cairn", sm_cairn, kx, ky, yaw=0.0, scale=(1.4, 1.4, 1.3))
spawn_lantern("Lantern_ANM_KadamparaiSquare", kx, ky, 260.0)

# C. Sholayar Reservoir Watch [FICTIONAL] (-253200, -103200)
sx, sy = wp["Sholayar_Reservoir_Watch"]["x"], wp["Sholayar_Reservoir_Watch"]["y"]
spawn_sm("Set_ANM_Sholayar_Station", sm_station, sx + 850.0, sy + 650.0, yaw=-165.0, scale=(1.0, 1.0, 1.0), z_bias=-15.0)
spawn_sm("Set_ANM_Sholayar_Tower", sm_tower, sx - 900.0, sy - 600.0, yaw=-135.0, z_bias=-15.0)
spawn_lantern("Lantern_ANM_SholayarWatch", sx + 650.0, sy + 500.0, 320.0)

# D. Topslip-Inspired Range Camp [FICTIONAL] (206800, -183200)
tx, ty = wp["Topslip_Range_Camp"]["x"], wp["Topslip_Range_Camp"]["y"]
spawn_sm("Set_ANM_Topslip_Cabin0", sm_station, tx - 950.0, ty - 750.0, yaw=40.0, scale=(0.95, 0.95, 0.95), z_bias=-15.0)
spawn_sm("Set_ANM_Topslip_Cabin1", sm_station, tx + 1100.0, ty + 650.0, yaw=-140.0, scale=(0.95, 0.95, 0.95), z_bias=-15.0)
spawn_sm("Set_ANM_Topslip_Tower", sm_tower, tx + 900.0, ty - 1100.0, yaw=125.0, z_bias=-15.0)
spawn_sm("Set_ANM_Topslip_BambooGate", sm_bamboo, tx - 1900.0, ty + 900.0, yaw=20.0, scale=(1.0, 1.0, 1.0))
spawn_lantern("Lantern_ANM_TopslipCamp", tx, ty, 280.0)

# E. Grass Hills Crest Lookout & Gorge Overlook Towers
gx, gy = wp["GrassHills_Peak_Lookout"]["x"], wp["GrassHills_Peak_Lookout"]["y"]
spawn_sm("Set_ANM_GrassHills_Tower", sm_tower, gx, gy, yaw=-135.0, z_bias=-25.0)
spawn_sm("Set_ANM_GrassHills_Cairn", sm_cairn, gx - 550.0, gy - 350.0, yaw=45.0)
spawn_lantern("Lantern_ANM_GrassHills", gx, gy, 560.0)

ox, oy = wp["Sholayar_Gorge_Overlook"]["x"], wp["Sholayar_Gorge_Overlook"]["y"]
spawn_sm("Set_ANM_GorgeOverlook_Tower", sm_tower, ox, oy, yaw=-110.0, z_bias=-15.0)
spawn_sm("Set_ANM_GorgeOverlook_Cairn", sm_cairn, ox + 450.0, oy - 300.0, yaw=15.0)

# NavMeshBoundsVolumes (DL_Navigation)
for nlbl, nx, ny, n_sx, n_sy in [
    ("NavMesh_ANM_ValparaiHub", vx, vy, 22000.0, 22000.0),
    ("NavMesh_ANM_Kadamparai", kx, ky, 20000.0, 20000.0),
    ("NavMesh_ANM_SholayarWatch", sx, sy, 18000.0, 18000.0),
    ("NavMesh_ANM_TopslipCamp", tx, ty, 20000.0, 20000.0),
]:
    nz = trace_z(nx, ny)
    nav = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.NavMeshBoundsVolume, unreal.Vector(nx, ny, nz))
    nav.set_actor_label(nlbl)
    nav.set_actor_scale3d(unreal.Vector(n_sx / 200.0, n_sy / 200.0, 8000.0 / 200.0))
    tag_dls(nav, ["DL_Navigation", region_dl_for_xy(nx, ny)])

# =========================================================================
# 3. LIVING WORLD: 12 POI MARKERS & 7 WILDLIFE HABITAT ZONES
# =========================================================================
bp_poi = unreal.load_asset(f"{DATA_UE}/BP_WorldPOIMarker")
bp_hab = unreal.load_asset(f"{DATA_UE}/BP_WildlifeHabitatZone")
poi_cls = bp_poi.generated_class()
hab_cls = bp_hab.generated_class()

poi_defs = [
    ("POI_ANM_ValparaiStation", vx, vy, "Valparai Timber Station [FICTIONAL]", "வால்பாறை வன ஆய்வு நிலையம்", "Settlement", "TN_ANAMALAI", False, True, "Player arrival forestry hub on natural 3.3 deg Valparai valley terrace"),
    ("POI_ANM_SholayarReservoir", wp["Sholayar_Reservoir_Center"]["x"], wp["Sholayar_Reservoir_Center"]["y"], "Upper Sholayar Reservoir (REAL)", "மேல் சோலையார் நீர்த்தேக்கம்", "Fishing", "TN_ANAMALAI", True, True, "Real DEM-verified flooded reservoir basin (~994m)"),
    ("POI_ANM_SholayarGorgeWaterfall", wp["Sholayar_Gorge_Crest"]["x"], wp["Sholayar_Gorge_Crest"]["y"], "Sholayar Gorge Spillway Cascade", "சோலையார் அருவிப் பள்ளத்தாக்கு", "Landmark", "TN_ANAMALAI", False, False, "250m steep spillway drop from Sholayar gorge rim into plunge basin"),
    ("POI_ANM_SholayarWatch", sx, sy, "Sholayar Reservoir Watch [FICTIONAL]", "சோலையார் கண்காணிப்பு முகாம்", "Settlement", "TN_ANAMALAI", False, False, "Watershed monitoring station along eastern Sholayar shoreline"),
    ("POI_ANM_KadamparaiHamlet", kx, ky, "Kadamparai Ridge Hamlet [FICTIONAL]", "காடம்பாறை மலைக் கிராமம்", "Settlement", "TN_ANAMALAI", False, False, "Fictional valley hamlet connected by southern mountain highway"),
    ("POI_ANM_TopslipCamp", tx, ty, "Topslip Range Camp [FICTIONAL]", "டாப்சிலிப் வன முகாம்", "Settlement", "TN_ANAMALAI", False, False, "Moist-deciduous & bamboo belt ranger outpost inspired by Topslip"),
    ("POI_ANM_GrassHillsPeak", gx, gy, "Anamalai Grass Hills Crest (REAL)", "ஆனைமலை புல்வெளி சிகரம்", "Landmark", "TN_ANAMALAI", True, False, "High montane shola-grassland escarpment (shoulder 1,549m; peak 1,650m REAL DEM)"),
    ("POI_ANM_GorgeOverlook", ox, oy, "Sholayar Gorge Overlook", "சோலையார் பள்ளத்தாக்கு காட்சிமுனை", "Exploration", "TN_ANAMALAI", False, False, "Panoramic overlook facing the northwest gorge cascade"),
    ("POI_ANM_BambooStand", 215000.0, -90000.0, "Topslip Riparian Bamboo Grove", "மூங்கில் காடு வளப் பகுதி", "Resource", "TN_ANAMALAI", False, False, "Dense Bambusa harvest zone between Topslip camp and East Valley"),
    ("POI_ANM_CardamomClearing", -60000.0, -35000.0, "Rainforest Cardamom Understory", "ஏலக்காய் மற்றும் பசுமை வளம்", "Farming", "TN_ANAMALAI", False, False, "Shade-grown cardamom & wet evergreen botanical clearing"),
    ("POI_ANM_MonsoonSurge", -355000.0, -310000.0, "Gorge Monsoon Squall Anchor", "பருவமழை பள்ளத்தாக்கு நிகழ்வு", "DynamicEvent", "TN_ANAMALAI", False, False, "Dynamic monsoon downpour & dense mist hazard zone"),
    ("POI_ANM_CorridorMission", -165000.0, 65000.0, "Elephant Corridor Survey Mission", "யானை வழித்தட ஆய்வுப் பணி", "Mission", "TN_ANAMALAI", False, False, "Mission location: track elephant & gaur habitat signs between Valparai and Sholayar"),
]

for pid, x, y, dn_s, ta_s, cat, rid, is_real, is_disc, notes in poi_defs:
    gz = trace_z(x, y)
    a = unreal.EditorLevelLibrary.spawn_actor_from_class(poi_cls, unreal.Vector(x, y, gz + 120.0))
    a.set_actor_label(pid)
    a.set_editor_property("MarkerId", pid)
    a.set_editor_property("DisplayName", dn_s)
    a.set_editor_property("TamilName", ta_s)
    a.set_editor_property("Category", cat)
    a.set_editor_property("RegionId", rid)
    a.set_editor_property("ElevationMeters", round(gz / 100.0, 1))
    a.set_editor_property("bIsRealGeography", is_real)
    a.set_editor_property("bDiscoveredByDefault", is_disc)
    a.set_editor_property("Notes", notes)
    tag_dls(a, ["DL_RoadsSettlements", region_dl_for_xy(x, y)])

hab_defs = [
    ("HAB_ANM_LionTailedMacaque", -65000.0, -45000.0, "Lion-tailed Macaque", "சிங்கவால் குரங்கு", "TN_ANAMALAI", "WetEvergreenCanopy", 26000.0, "Diurnal"),
    ("HAB_ANM_AsianElephant", -165000.0, 65000.0, "Indian Elephant", "இந்திய யானை", "TN_ANAMALAI", "ValparaiSholayarCorridor", 36000.0, "Crepuscular"),
    ("HAB_ANM_IndianGaur", 185000.0, -145000.0, "Indian Gaur", "காட்டெருமை", "TN_ANAMALAI", "MoistDeciduousBamboo", 30000.0, "Crepuscular"),
    ("HAB_ANM_SambarDeer", 195000.0, 155000.0, "Sambar Deer", "கடமான்", "TN_ANAMALAI", "RiparianStreamCorridor", 24000.0, "Crepuscular"),
    ("HAB_ANM_NilgiriLangur", -245000.0, -245000.0, "Nilgiri Langur", "கருமந்தி", "TN_ANAMALAI", "GorgeEvergreenRim", 25000.0, "Diurnal"),
    ("HAB_ANM_NilgiriTahr", 355000.0, 255000.0, "Nilgiri Tahr", "வரையாடு", "TN_ANAMALAI", "MontaneGrassHillsCliff", 28000.0, "Diurnal"),
    ("HAB_ANM_GreatHornbill", 85000.0, 45000.0, "Great Hornbill", "இருவாச்சி", "TN_ANAMALAI", "EmergentRainforestCanopy", 24000.0, "Diurnal"),
]

for hid, x, y, sp_s, ta_s, rid, biome, rad, cyc in hab_defs:
    gz = trace_z(x, y)
    a = unreal.EditorLevelLibrary.spawn_actor_from_class(hab_cls, unreal.Vector(x, y, gz + 80.0))
    a.set_actor_label(hid)
    a.set_editor_property("HabitatId", hid)
    a.set_editor_property("SpeciesName", sp_s)
    a.set_editor_property("TamilSpeciesName", ta_s)
    a.set_editor_property("RegionId", rid)
    a.set_editor_property("BiomeType", biome)
    a.set_editor_property("ZoneRadiusCm", rad)
    a.set_editor_property("ActivityCycle", cyc)
    a.set_editor_property("bIsRealSpecies", True)
    sc = a.get_component_by_class(unreal.SphereComponent)
    if sc:
        sc.set_sphere_radius(rad)
        sc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    tag_dls(a, ["DL_Vegetation", region_dl_for_xy(x, y)])

saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {"removed": removed, "pois": len(poi_defs), "habitats": len(hab_defs), "saved": saved}
