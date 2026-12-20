"""Populate Stage 5E Kalrayan Hills settlements, NavMeshes, 12 REAL/FICTIONAL POIs & 7 Wildlife Habitat Zones."""

import json
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\kalrayan_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills"
KAL_MESH = "/Game/TheWhisperingWilds/World/KalrayanHills/Meshes"
PCM_MESH = "/Game/TheWhisperingWilds/World/Pachaimalai/Meshes"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
DATA_UE = "/Game/TheWhisperingWilds/World/Data"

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

wp = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))["waypoints"]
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


def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, -50000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    return float(hit.to_tuple()[4].z) if (hit and hit.to_tuple()[0]) else 67292.0


PREFIXES = ("Set_KAL_", "ClearZone_KAL_Set_", "NavMesh_KAL_", "Lantern_KAL_", "POI_KAL_", "HAB_KAL_")
removed = 0
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)
        removed += 1

sm_cube = unreal.load_asset("/Engine/BasicShapes/Cube")


def spawn_pad_clear(label, x, y, sx, sy, sz=3800.0):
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


spawn_pad_clear("ClearZone_KAL_Set_Vellimalai", wp["Vellimalai_VillageHub"]["x"], wp["Vellimalai_VillageHub"]["y"], 5600.0, 5600.0)
spawn_pad_clear("ClearZone_KAL_Set_Karumandurai", wp["Karumandurai_OrchardHub"]["x"], wp["Karumandurai_OrchardHub"]["y"], 5400.0, 5400.0)
spawn_pad_clear("ClearZone_KAL_Set_Chinna", wp["ChinnaKalrayan_Hamlet"]["x"], wp["ChinnaKalrayan_Hamlet"]["y"], 4800.0, 4800.0)
spawn_pad_clear("ClearZone_KAL_Set_GomukhiGate", wp["Gomukhi_GateSettlement"]["x"], wp["Gomukhi_GateSettlement"]["y"], 5000.0, 5000.0)
spawn_pad_clear("ClearZone_KAL_Set_ManimukthaOut", wp["Manimuktha_NE_Outpost"]["x"], wp["Manimuktha_NE_Outpost"]["y"], 4600.0, 4600.0)
spawn_pad_clear("ClearZone_KAL_Set_PeriyaPad", wp["PeriyaKalrayan_OverlookPad"]["x"], wp["PeriyaKalrayan_OverlookPad"]["y"], 4200.0, 4200.0)

sm_hut = unreal.load_asset(f"{KAL_MESH}/SM_KAL_MalayaliHut_A")
sm_stall = unreal.load_asset(f"{KAL_MESH}/SM_KAL_SanthaiStall")
sm_orch = unreal.load_asset(f"{KAL_MESH}/SM_KAL_OrchardTree_A")
sm_millet = unreal.load_asset(f"{KAL_MESH}/SM_KAL_MilletPlot_A")
sm_shrine = unreal.load_asset(f"{PCM_MESH}/SM_PCM_ForestPillarShrine")
sm_station = unreal.load_asset(f"{ANM_MESH}/SM_ANM_TimberStation")
sm_tower = unreal.load_asset(f"{WG_MESH}/SM_WG_WatchTower")
sm_cairn = unreal.load_asset(f"{WG_MESH}/SM_WG_CairnStones")


def spawn_sm(label, mesh, x, y, yaw=0.0, scale=(1.0, 1.0, 1.0), z_bias=-12.0):
    z = trace_z(x, y) + z_bias
    a = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
    a.set_actor_label(label)
    a.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
    a.set_actor_scale3d(unreal.Vector(*scale))
    smc = a.get_component_by_class(unreal.StaticMeshComponent)
    smc.set_static_mesh(mesh)
    if mesh == sm_millet:
        smc.set_collision_profile_name("NoCollision")
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    tag_dls(a, ["DL_RoadsSettlements", region_dl_for_xy(x, y)])
    return a, z


def spawn_lantern(label, x, y, z_off=330.0):
    z = trace_z(x, y) + z_off
    pl = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PointLight, unreal.Vector(x, y, z))
    pl.set_actor_label(label)
    plc = pl.get_component_by_class(unreal.PointLightComponent)
    plc.set_editor_property("intensity", 45000.0)
    plc.set_editor_property("attenuation_radius", 3400.0)
    plc.set_light_color(unreal.LinearColor(1.0, 0.65, 0.24, 1.0))
    plc.set_cast_shadows(False)
    tag_dls(pl, ["DL_RoadsSettlements", region_dl_for_xy(x, y)])


# A. Vellimalai Plateau Market Hub (-49000, 267400) [REAL loc / FICTIONAL layout]
vx, vy = wp["Vellimalai_VillageHub"]["x"], wp["Vellimalai_VillageHub"]["y"]
_ps = next((a for a in unreal.EditorLevelLibrary.get_all_level_actors() if "PlayerStart" in a.get_class().get_name()), None)
if _ps:
    _ps.set_actor_location(unreal.Vector(vx, vy, trace_z(vx, vy) + 120.0), False, False)
    _ps.set_editor_property("is_spatially_loaded", False)

spawn_sm("Set_KAL_Vellimalai_Hut0", sm_hut, vx - 1400.0, vy - 1050.0, yaw=30.0, scale=(1.05, 1.05, 1.05))
spawn_sm("Set_KAL_Vellimalai_Hut1", sm_hut, vx - 1450.0, vy + 980.0, yaw=-35.0)
spawn_sm("Set_KAL_Vellimalai_Hut2", sm_hut, vx + 1450.0, vy + 1150.0, yaw=-145.0)
spawn_sm("Set_KAL_Vellimalai_Santhai", sm_stall, vx + 920.0, vy - 720.0, yaw=-125.0)
spawn_sm("Set_KAL_Vellimalai_Granary", sm_station, vx - 150.0, vy - 1750.0, yaw=88.0)
spawn_sm("Set_KAL_Vellimalai_Shrine", sm_shrine, vx + 1650.0, vy - 1400.0, yaw=180.0)
spawn_sm("Set_KAL_Vellimalai_SacredOrchard", sm_orch, vx + 1150.0, vy - 1850.0, yaw=20.0, scale=(1.1, 1.1, 1.1), z_bias=0.0)
spawn_sm("Set_KAL_Vellimalai_WatchTower", sm_tower, vx + 2150.0, vy + 1550.0, yaw=-150.0)
spawn_sm("Set_KAL_Vellimalai_Millet0", sm_millet, vx - 1900.0, vy - 250.0, yaw=15.0, z_bias=-5.0)
spawn_lantern("Lantern_KAL_VellimalaiSanthai", vx + 940.0, vy - 660.0, 310.0)
spawn_lantern("Lantern_KAL_VellimalaiGranary", vx - 150.0, vy - 1650.0, 310.0)
spawn_lantern("Lantern_KAL_VellimalaiHut", vx - 1250.0, vy + 860.0, 320.0)

# B. Karumandurai Orchard & Fruit Hub (-971600, -56000) [REAL loc / FICTIONAL layout]
kx, ky = wp["Karumandurai_OrchardHub"]["x"], wp["Karumandurai_OrchardHub"]["y"]
spawn_sm("Set_KAL_Karumandurai_Depot", sm_station, kx - 950.0, ky - 820.0, yaw=35.0)
spawn_sm("Set_KAL_Karumandurai_Hut0", sm_hut, kx + 1100.0, ky - 620.0, yaw=-140.0)
spawn_sm("Set_KAL_Karumandurai_Hut1", sm_hut, kx + 1050.0, ky + 950.0, yaw=135.0)
spawn_sm("Set_KAL_Karumandurai_Orchard0", sm_orch, kx - 1500.0, ky + 750.0, yaw=20.0, z_bias=0.0)
spawn_sm("Set_KAL_Karumandurai_Orchard1", sm_orch, kx - 1050.0, ky + 1250.0, yaw=65.0, z_bias=0.0)
spawn_sm("Set_KAL_Karumandurai_Millet0", sm_millet, kx + 1650.0, ky + 150.0, yaw=10.0, z_bias=-5.0)
spawn_lantern("Lantern_KAL_Karumandurai", kx, ky, 320.0)

# C. Chinna Kalrayan Terrace Hamlet (-494200, -562800) [FICTIONAL]
cx, cy = wp["ChinnaKalrayan_Hamlet"]["x"], wp["ChinnaKalrayan_Hamlet"]["y"]
spawn_sm("Set_KAL_Chinna_Hut0", sm_hut, cx - 1050.0, cy + 680.0, yaw=-45.0)
spawn_sm("Set_KAL_Chinna_Hut1", sm_hut, cx + 1050.0, cy - 640.0, yaw=135.0)
spawn_sm("Set_KAL_Chinna_Santhai", sm_stall, cx - 200.0, cy - 1100.0, yaw=90.0)
spawn_sm("Set_KAL_Chinna_Millet0", sm_millet, cx - 1400.0, cy - 820.0, yaw=25.0, z_bias=-5.0)
spawn_lantern("Lantern_KAL_Chinna", cx, cy, 310.0)

# D. Gomukhi Dam Gate & Floodgate Outpost (1187200, 473200) [FICTIONAL Gate near REAL Dam]
gx, gy = wp["Gomukhi_GateSettlement"]["x"], wp["Gomukhi_GateSettlement"]["y"]
spawn_sm("Set_KAL_GomukhiGate_Checkpost", sm_hut, gx - 820.0, gy - 680.0, yaw=35.0, scale=(0.95, 0.95, 0.95))
spawn_sm("Set_KAL_GomukhiGate_Stall", sm_stall, gx + 850.0, gy + 650.0, yaw=-135.0)
spawn_sm("Set_KAL_GomukhiGate_Tower", sm_tower, gx + 920.0, gy - 720.0, yaw=-55.0)
spawn_lantern("Lantern_KAL_GomukhiGate", gx, gy, 320.0)

# E. Manimuktha NE Watershed Outpost (793800, -788200) [FICTIONAL NE stream camp]
mx, my = wp["Manimuktha_NE_Outpost"]["x"], wp["Manimuktha_NE_Outpost"]["y"]
spawn_sm("Set_KAL_Manimuktha_Stall", sm_stall, mx - 850.0, my - 650.0, yaw=40.0)
spawn_sm("Set_KAL_Manimuktha_Hut", sm_hut, mx + 920.0, my + 580.0, yaw=-140.0)
spawn_sm("Set_KAL_Manimuktha_Cairn", sm_cairn, mx - 350.0, my + 320.0, yaw=20.0)
spawn_lantern("Lantern_KAL_Manimuktha", mx, my, 320.0)

# F. Periya Kalrayan Summit Lookout & Megam Falls Cairn [FICTIONAL structures at overlook]
px, py = wp["PeriyaKalrayan_OverlookPad"]["x"], wp["PeriyaKalrayan_OverlookPad"]["y"]
spawn_sm("Set_KAL_PeriyaPeak_Tower", sm_tower, px, py, yaw=-135.0, z_bias=-18.0)
spawn_sm("Set_KAL_PeriyaPeak_Cairn", sm_cairn, px - 520.0, py - 340.0, yaw=35.0)
spawn_lantern("Lantern_KAL_PeriyaPeak", px, py, 540.0)

mgx, mgy = wp["MegamFalls_Overlook"]["x"], wp["MegamFalls_Overlook"]["y"]
spawn_sm("Set_KAL_Megam_Cairn", sm_cairn, mgx, mgy, yaw=20.0)

# 5 NavMeshBoundsVolumes (DL_Navigation)
for nlbl, nx, ny, n_sx, n_sy in [
    ("NavMesh_KAL_Vellimalai", vx, vy, 26000.0, 26000.0),
    ("NavMesh_KAL_Karumandurai", kx, ky, 24000.0, 24000.0),
    ("NavMesh_KAL_ChinnaHamlet", cx, cy, 20000.0, 20000.0),
    ("NavMesh_KAL_GomukhiGate", gx, gy, 20000.0, 20000.0),
    ("NavMesh_KAL_ManimukthaOutpost", mx, my, 18000.0, 18000.0),
]:
    nz = trace_z(nx, ny)
    nav = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.NavMeshBoundsVolume, unreal.Vector(nx, ny, nz))
    nav.set_actor_label(nlbl)
    nav.set_actor_scale3d(unreal.Vector(n_sx / 200.0, n_sy / 200.0, 8500.0 / 200.0))
    tag_dls(nav, ["DL_Navigation", region_dl_for_xy(nx, ny)])

# =========================================================================
# LIVING WORLD: 12 POI MARKERS (REAL/FICTIONAL tagged honestly) & 7 HABITATS
# =========================================================================
bp_poi = unreal.load_asset(f"{DATA_UE}/BP_WorldPOIMarker")
bp_hab = unreal.load_asset(f"{DATA_UE}/BP_WildlifeHabitatZone")
poi_cls = bp_poi.generated_class()
hab_cls = bp_hab.generated_class()

poi_defs = [
    ("POI_KAL_Vellimalai", vx, vy, "Vellimalai Hill Hub (REAL 11.80N)", "வெள்ளிமலை (உண்மை இடம்)", "Settlement", "TN_KALRAYAN", True, True, "Verified Vellimalai settlement area in Kalrayan Hills (Kallakurichi); village buildings fictionalized"),
    ("POI_KAL_Karumandurai", kx, ky, "Karumandurai Orchards (REAL 11.83N)", "கருமந்துறை பழத்தோட்டம்", "Farming", "TN_KALRAYAN", True, True, "Verified Karumandurai horticulture panchayat (11.8261 N, 78.6272 E, Salem); orchard props fictional"),
    ("POI_KAL_GomukhiDam", wp["Gomukhi_DamWall"]["x"], wp["Gomukhi_DamWall"]["y"], "Gomukhi Dam Reservoir (REAL 11.785N)", "கோமுகி அணைக்கட்டு (உண்மை)", "Water", "TN_KALRAYAN", True, True, "Verified Gomukhi Dam reservoir site (11.78503 N, 78.82342 E) at Eastern Foothills"),
    ("POI_KAL_PeriyarFalls", wp["PeriyarFalls_Rim"]["x"], wp["PeriyarFalls_Rim"]["y"], "Periyar Falls Scarp (REAL 11.808N)", "பெரியார் அருவிப் பள்ளத்தாக்கு", "Landmark", "TN_KALRAYAN", True, False, "Verified Periyar Falls eastern escarpment drop (~625m to ~262m plunge pool)"),
    ("POI_KAL_PeriyaPeak", wp["PeriyaKalrayan_PeakRef"]["x"], wp["PeriyaKalrayan_PeakRef"]["y"], "Periya Kalrayan Crest (REAL 1210m)", "பெரிய கல்வராயன் சிகரம்", "Landmark", "TN_KALRAYAN", True, False, "Southern Periya Kalrayan massif crest (~1210 m DEM summit)"),
    ("POI_KAL_ChinnaRidge", wp["ChinnaKalrayan_NorthCrest"]["x"], wp["ChinnaKalrayan_NorthCrest"]["y"], "Chinna Kalrayan North Ridge (REAL)", "சின்ன கல்வராயன் வடக்கு", "Landmark", "TN_KALRAYAN", True, False, "Northern Chinna Kalrayan section ridges (11.915 N, 78.660 E, ~823 m)"),
    ("POI_KAL_ChinnaHamlet", cx, cy, "Chinna Plateau Millet Hamlet [FICTIONAL]", "சின்ன கல்வராயன் திணை கிராமம்", "Settlement", "TN_KALRAYAN", False, False, "Fictional Malayali millet & sorghum farming hamlet on northern plateau bench"),
    ("POI_KAL_GomukhiGate", gx, gy, "Gomukhi Foothill Checkpost [FICTIONAL]", "கோமுகி அடிவார நுழைவு [கற்பனை]", "Exploration", "TN_KALRAYAN", False, True, "Fictional dam checkpost & roadside shandy overlooking Gomukhi spillway"),
    ("POI_KAL_MegamCascade", mgx, mgy, "Megam Gorge Cascade [FICTIONAL pos]", "மேகம் அருவிப் பார்வை [கற்பனை]", "Landmark", "TN_KALRAYAN", False, False, "Fictionalized deep-gorge cascade overlook inspired by Megam Falls in Kalrayan Hills"),
    ("POI_KAL_ManimukthaHeadwaters", mx, my, "Manimuktha Tributary Camp [FICTIONAL]", "மணிமுக்தா நீரோடை முகாம்", "Exploration", "TN_KALRAYAN", False, False, "Fictional NE watershed outpost tracking tributaries flowing east toward offsite Manimuktha Dam"),
    ("POI_KAL_VellimalaiSanthai", vx + 920.0, vy - 720.0, "Vellimalai Hill Shandy [FICTIONAL]", "வெள்ளிமலை வாரச் சந்தை [கற்பனை]", "Resource", "TN_KALRAYAN", False, False, "Weekly mountain market stalls trading ragi, millet, tamarind & orchard produce"),
    ("POI_KAL_WatershedMission", 218400.0, 604800.0, "Gomukhi Headwaters Bridge [FICTIONAL]", "கோமுகி நீர்வள ஆய்வு", "Mission", "TN_KALRAYAN", False, False, "Fictional mission bridge spanning Periya-to-Gomukhi headwater stream"),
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
    ("HAB_KAL_IndianGaur", -880000.0, 820000.0, "Indian Gaur", "காட்டெருமை", "TN_KALRAYAN", "PeriyaUpperDeciduousMeadow", 42000.0, "Crepuscular"),
    ("HAB_KAL_SpottedDeer", -120000.0, 180000.0, "Spotted Deer (Chital)", "புள்ளிமான்", "TN_KALRAYAN", "VellimalaiClearingWoodland", 35000.0, "DawnDusk"),
    ("HAB_KAL_SambarDeer", 420000.0, -320000.0, "Sambar Deer", "கடமான்", "TN_KALRAYAN", "ManimukthaUpperRavineForest", 36000.0, "DawnDusk"),
    ("HAB_KAL_WildBoar", -780000.0, -280000.0, "Wild Boar", "காட்டுப் பன்றி", "TN_KALRAYAN", "KarumanduraiMilletEdge", 32000.0, "Nocturnal"),
    ("HAB_KAL_SlenderLoris", 980000.0, 210000.0, "Slender Loris", "தேவாங்கு", "TN_KALRAYAN", "GomukhiFoothillScrubAcacia", 30000.0, "Nocturnal"),
    ("HAB_KAL_BonnetMacaque", 660000.0, 200000.0, "Bonnet Macaque", "குல்லாய் குரங்கு", "TN_KALRAYAN", "PeriyarEscarpmentGallery", 30000.0, "Diurnal"),
    ("HAB_KAL_GiantSquirrelAndBirds", -460000.0, -640000.0, "Indian Giant Squirrel & Hill Birds", "மலை அணில் மற்றும் பறவைகள்", "TN_KALRAYAN", "ChinnaTeakSholaCanopy", 36000.0, "Diurnal"),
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
