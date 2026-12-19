"""Spawn Stage 5C Kolli Hills cultural villages, shandy market, stone shrine, NavMesh, 7 WildlifeHabitats & 12 POIs."""

import json
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\kolli_hills_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_KolliHills"
KHL_MESH = "/Game/TheWhisperingWilds/World/KolliHills/Meshes"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
DATA_UE = "/Game/TheWhisperingWilds/World/Data"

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


def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, -50000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    return float(hit.to_tuple()[4].z) if (hit and hit.to_tuple()[0]) else 108000.0


PREFIXES = ("Set_KHL_", "ClearZone_KHL_Set_", "NavMesh_KHL_", "Lantern_KHL_", "POI_KHL_", "HAB_KHL_")
removed = 0
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)
        removed += 1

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


spawn_pad_clear("ClearZone_KHL_Set_MalaiyoorHub", wp["Malaiyoor_VillageHub"]["x"], wp["Malaiyoor_VillageHub"]["y"], 5600.0, 5600.0)
spawn_pad_clear("ClearZone_KHL_Set_KaravalliGate", wp["Karavalli_GhatGate"]["x"], wp["Karavalli_GhatGate"]["y"], 6500.0, 6500.0)
spawn_pad_clear("ClearZone_KHL_Set_CoffeeCamp", wp["Solakkadu_CoffeeCamp"]["x"], wp["Solakkadu_CoffeeCamp"]["y"], 4200.0, 4200.0)
spawn_pad_clear("ClearZone_KHL_Set_VellaiyoorAgri", wp["Vellaiyoor_AgriHamlet"]["x"], wp["Vellaiyoor_AgriHamlet"]["y"], 8000.0, 8000.0)
spawn_pad_clear("ClearZone_KHL_Set_GorgeOverlook", wp["Gorge_Overlook"]["x"], wp["Gorge_Overlook"]["y"], 5500.0, 5500.0)
spawn_pad_clear("ClearZone_KHL_Set_SeekuparaCrest", wp["Seekupara_SholaLookout"]["x"], wp["Seekupara_SholaLookout"]["y"], 4800.0, 4800.0)

# Load curated cultural & forestry meshes
sm_home = unreal.load_asset(f"{KHL_MESH}/SM_KHL_HillHome_A")
sm_shandy = unreal.load_asset(f"{KHL_MESH}/SM_KHL_MarketShandy")
sm_shrine = unreal.load_asset(f"{KHL_MESH}/SM_KHL_VillageShrine")
sm_jack = unreal.load_asset(f"{KHL_MESH}/SM_KHL_JackfruitTree_A")
sm_crop = unreal.load_asset(f"{KHL_MESH}/SM_KHL_CropPlot_A")
sm_coffee = unreal.load_asset(f"{KHL_MESH}/SM_KHL_CoffeeBush_A")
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
    if mesh in (sm_crop, sm_coffee):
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
    plc.set_editor_property("attenuation_radius", 3200.0)
    plc.set_light_color(unreal.LinearColor(1.0, 0.62, 0.22, 1.0))
    plc.set_cast_shadows(False)
    tag_dls(pl, ["DL_RoadsSettlements", region_dl_for_xy(x, y)])


# A. Malaiyoor Hill Village, Weekly Shandy Market & Stone Shrine Mandapam [FICTIONAL] (-68800, 36800)
mx, my = wp["Malaiyoor_VillageHub"]["x"], wp["Malaiyoor_VillageHub"]["y"]
_ps = next((a for a in unreal.EditorLevelLibrary.get_all_level_actors() if "PlayerStart" in a.get_class().get_name()), None)
if _ps:
    _ps.set_actor_location(unreal.Vector(mx, my, trace_z(mx, my) + 110.0), False, False)
    _ps.set_editor_property("is_spatially_loaded", False)

spawn_sm("Set_KHL_Malaiyoor_Home0", sm_home, mx - 1350.0, my - 1100.0, yaw=35.0, scale=(1.05, 1.05, 1.05))
spawn_sm("Set_KHL_Malaiyoor_Home1", sm_home, mx - 1450.0, my + 950.0, yaw=-35.0)
spawn_sm("Set_KHL_Malaiyoor_Home2", sm_home, mx + 1450.0, my + 1250.0, yaw=-140.0)
spawn_sm("Set_KHL_Malaiyoor_Shandy0", sm_shandy, mx + 850.0, my - 750.0, yaw=-125.0)
spawn_sm("Set_KHL_Malaiyoor_Shandy1", sm_shandy, mx + 1400.0, my - 150.0, yaw=-95.0)
spawn_sm("Set_KHL_Malaiyoor_Shrine", sm_shrine, mx - 150.0, my - 1650.0, yaw=90.0)
spawn_sm("Set_KHL_Malaiyoor_SacredJackfruit", sm_jack, mx - 750.0, my - 1850.0, yaw=15.0, scale=(1.1, 1.1, 1.1), z_bias=0.0)
spawn_sm("Set_KHL_Malaiyoor_WatchTower", sm_tower, mx + 2150.0, my + 1650.0, yaw=-150.0)
spawn_sm("Set_KHL_Malaiyoor_MarketPlot0", sm_crop, mx + 1900.0, my - 1300.0, yaw=20.0, z_bias=-5.0)
spawn_lantern("Lantern_KHL_MalaiyoorShandy", mx + 950.0, my - 650.0, 310.0)
spawn_lantern("Lantern_KHL_MalaiyoorShrine", mx - 150.0, my - 1650.0, 310.0)
spawn_lantern("Lantern_KHL_MalaiyoorHome", mx - 1250.0, my + 850.0, 320.0)

# B. Karavalli Foothill Ghat Gate [FICTIONAL] (-380800, 70400)
kx, ky = wp["Karavalli_GhatGate"]["x"], wp["Karavalli_GhatGate"]["y"]
spawn_sm("Set_KHL_Karavalli_Checkpost", sm_home, kx - 800.0, ky - 700.0, yaw=40.0, scale=(0.95, 0.95, 0.95))
spawn_sm("Set_KHL_Karavalli_Tower", sm_tower, kx + 900.0, ky + 650.0, yaw=-125.0)
spawn_lantern("Lantern_KHL_KaravalliGate", kx, ky, 320.0)

# C. Solakkadu-Inspired Coffee Plantation Camp [FICTIONAL] (161600, -212800)
cx, cy = wp["Solakkadu_CoffeeCamp"]["x"], wp["Solakkadu_CoffeeCamp"]["y"]
spawn_sm("Set_KHL_Coffee_DryingHouse", sm_station, cx - 1050.0, cy - 850.0, yaw=35.0)
spawn_sm("Set_KHL_Coffee_SortingStall", sm_shandy, cx + 950.0, cy - 600.0, yaw=145.0)
spawn_sm("Set_KHL_Coffee_GrowerHome", sm_home, cx + 150.0, cy + 1250.0, yaw=-95.0)
spawn_sm("Set_KHL_Coffee_SampleRow0", sm_coffee, cx - 150.0, cy + 250.0, yaw=10.0, z_bias=0.0)
spawn_sm("Set_KHL_Coffee_SampleRow1", sm_coffee, cx + 180.0, cy + 280.0, yaw=55.0, z_bias=0.0)
spawn_lantern("Lantern_KHL_CoffeeCamp", cx, cy, 310.0)

# D. Vellaiyoor Agricultural & Jackfruit Check-Dam Hamlet [FICTIONAL] (320000, -11200)
vx, vy = wp["Vellaiyoor_AgriHamlet"]["x"], wp["Vellaiyoor_AgriHamlet"]["y"]
spawn_sm("Set_KHL_Vellaiyoor_Home0", sm_home, vx - 1150.0, vy + 700.0, yaw=-45.0)
spawn_sm("Set_KHL_Vellaiyoor_Home1", sm_home, vx + 1150.0, vy - 700.0, yaw=140.0)
spawn_sm("Set_KHL_Vellaiyoor_Granary", sm_station, vx - 300.0, vy - 1250.0, yaw=80.0)
spawn_sm("Set_KHL_Vellaiyoor_FieldShrine", sm_shrine, vx + 1550.0, vy + 850.0, yaw=-135.0, scale=(0.82, 0.82, 0.82))
spawn_sm("Set_KHL_Vellaiyoor_CropDemo0", sm_crop, vx - 1500.0, vy - 800.0, yaw=15.0, z_bias=-5.0)
spawn_sm("Set_KHL_Vellaiyoor_JackDemo0", sm_jack, vx + 1850.0, vy - 250.0, yaw=30.0, z_bias=0.0)
spawn_lantern("Lantern_KHL_Vellaiyoor", vx, vy, 310.0)

# E. Gorge Overlook & Seekupara Crest Towers [FICTIONAL]
ox, oy = wp["Gorge_Overlook"]["x"], wp["Gorge_Overlook"]["y"]
spawn_sm("Set_KHL_GorgeOverlook_Tower", sm_tower, ox, oy, yaw=-125.0)
spawn_sm("Set_KHL_GorgeOverlook_Shrine", sm_shrine, ox + 650.0, oy - 300.0, yaw=20.0, scale=(0.75, 0.75, 0.75))
spawn_sm("Set_KHL_GorgeOverlook_Cairn", sm_cairn, ox - 450.0, oy + 250.0, yaw=15.0)
spawn_lantern("Lantern_KHL_GorgeOverlook", ox, oy, 560.0)

sx, sy = wp["Seekupara_SholaLookout"]["x"], wp["Seekupara_SholaLookout"]["y"]
spawn_sm("Set_KHL_Seekupara_Tower", sm_tower, sx, sy, yaw=-145.0, z_bias=-20.0)
spawn_sm("Set_KHL_Seekupara_Cairn", sm_cairn, sx - 550.0, sy - 350.0, yaw=40.0)
spawn_lantern("Lantern_KHL_Seekupara", sx, sy, 560.0)

# NavMeshBoundsVolumes (DL_Navigation) covering villages, camps & gate
for nlbl, nx, ny, n_sx, n_sy in [
    ("NavMesh_KHL_MalaiyoorHub", mx, my, 24000.0, 24000.0),
    ("NavMesh_KHL_KaravalliGate", kx, ky, 18000.0, 18000.0),
    ("NavMesh_KHL_CoffeeCamp", cx, cy, 20000.0, 20000.0),
    ("NavMesh_KHL_VellaiyoorAgri", vx, vy, 22000.0, 22000.0),
]:
    nz = trace_z(nx, ny)
    nav = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.NavMeshBoundsVolume, unreal.Vector(nx, ny, nz))
    nav.set_actor_label(nlbl)
    nav.set_actor_scale3d(unreal.Vector(n_sx / 200.0, n_sy / 200.0, 8000.0 / 200.0))
    tag_dls(nav, ["DL_Navigation", region_dl_for_xy(nx, ny)])

# =========================================================================
# LIVING WORLD: 12 POI MARKERS (REAL/FICTIONAL tagged honestly) & 7 HABITATS
# =========================================================================
bp_poi = unreal.load_asset(f"{DATA_UE}/BP_WorldPOIMarker")
bp_hab = unreal.load_asset(f"{DATA_UE}/BP_WildlifeHabitatZone")
poi_cls = bp_poi.generated_class()
hab_cls = bp_hab.generated_class()

poi_defs = [
    ("POI_KHL_MalaiyoorVillage", mx, my, "Malaiyoor Village & Weekly Shandy [FICTIONAL]", "மலையூர் கிராமம் மற்றும் சந்தை", "Settlement", "TN_KOLLI_HILLS", False, True, "Hill village hub with thinnai veranda houses, market stalls, shrine & jackfruit grove"),
    ("POI_KHL_KaravalliGhatGate", kx, ky, "West Escarpment Ghat Foot [FICTIONAL Gate]", "மலைப்பாதை அடிவாரம்", "Exploration", "TN_KOLLI_HILLS", False, True, "Arrival terrace at 731 m below the serpentine Eastern Ghats switchback climb"),
    ("POI_KHL_GhatHairpins", wp["Ghat_HairpinMid"]["x"], wp["Ghat_HairpinMid"]["y"], "Kolli Escarpment Hairpins (Archetype)", "கொல்லிமலை கொண்டைஊசி வளைவுகள்", "Landmark", "TN_KOLLI_HILLS", True, False, "Real Eastern Ghats escarpment topography (~506-1111 m) with scenic switchbacks"),
    ("POI_KHL_GorgeFalls", wp["Gorge_WaterfallCrest"]["x"], wp["Gorge_WaterfallCrest"]["y"], "Peryaaru Gorge Cascade (NW Gorge DEM)", "பெரியாறு அருவிப் பள்ளத்தாக்கு", "Landmark", "TN_KOLLI_HILLS", True, False, "Real NW Copernicus DEM escarpment amphitheater with 335 m waterfall drop"),
    ("POI_KHL_GorgeOverlook", ox, oy, "Aruvikarai Gorge Overlook [FICTIONAL]", "அருவிக்கரை காட்சிமுனை", "Exploration", "TN_KOLLI_HILLS", False, False, "Plateau rim watchtower & shrine platform facing the NW waterfall gorge"),
    ("POI_KHL_CoffeeEstates", cx, cy, "Solakkadu Shade Coffee Estate [FICTIONAL]", "சோளக்காடு காபி தோட்டம்", "Farming", "TN_KOLLI_HILLS", False, False, "Northern shaded Coffea plantations & bean drying house (~1171 m)"),
    ("POI_KHL_VellaiyoorAgri", vx, vy, "Vellaiyoor Jackfruit Hamlet [FICTIONAL]", "வெள்ளையூர் பலா தோட்டக் கிராமம்", "Settlement", "TN_KOLLI_HILLS", False, False, "Agricultural village bordering eastern jackfruit orchards & millet plots"),
    ("POI_KHL_CheckDam", wp["CheckDam_Reservoir"]["x"], wp["CheckDam_Reservoir"]["y"], "East Valley Check-Dam Basin [FICTIONAL]", "கிழக்குப் பள்ளத்தாக்கு தடுப்பணை", "Fishing", "TN_KOLLI_HILLS", False, False, "Small plateau irrigation check-dam placed in closed 977 m Eastern valley sink"),
    ("POI_KHL_SeekuparaCrest", sx, sy, "Seekupara Shola Ridge Overlook (REAL terrain)", "சீக்குப்பாறை சோலை சிகரம்", "Landmark", "TN_KOLLI_HILLS", True, False, "Upper Eastern Ghats shola-grassland crest (1275 m overlook / 1338 m DEM ridge)"),
    ("POI_KHL_VillageShrine", mx - 150.0, my - 1650.0, "Sacred Grove Stone Mandapam [FICTIONAL]", "சோலைக் கல் மண்டபம்", "Exploration", "TN_KOLLI_HILLS", False, False, "Quiet granite pillared shrine beside village jackfruit grove"),
    ("POI_KHL_PepperSpicePlot", 80000.0, -95000.0, "Plateau Pepper & Jackfruit Terraces", "மிளகு மற்றும் பலா தோட்டப் பகுதி", "Resource", "TN_KOLLI_HILLS", False, False, "Mixed agroforestry jackfruit and shaded creeper plots across central plateau"),
    ("POI_KHL_HillSurveyMission", -210000.0, 95000.0, "Ghat Monsoon Watershed Survey", "மலை நீர்வள ஆய்வுப் பணி", "Mission", "TN_KOLLI_HILLS", False, False, "Survey seasonal drainage feeding the NW canyon cascade and plateau check-dam"),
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
    ("HAB_KHL_IndianElephant", -235000.0, 185000.0, "Indian Elephant", "இந்திய யானை", "TN_KOLLI_HILLS", "SWDeciduousBambooPassage", 34000.0, "Crepuscular"),
    ("HAB_KHL_IndianGaur", -120000.0, 225000.0, "Indian Gaur", "காட்டெருமை", "TN_KOLLI_HILLS", "UpperSholaMeadowClearing", 30000.0, "Crepuscular"),
    ("HAB_KHL_SambarDeer", 255000.0, -35000.0, "Sambar Deer", "கடமான்", "TN_KOLLI_HILLS", "EastCheckDamRiparian", 25000.0, "DawnDusk"),
    ("HAB_KHL_WildBoar", 145000.0, 115000.0, "Wild Boar", "காட்டுப் பன்றி", "TN_KOLLI_HILLS", "ScrubAgriBorderEcotone", 24000.0, "Nocturnal"),
    ("HAB_KHL_Macaques", -330000.0, -60000.0, "Bonnet Macaque", "குரங்கு (குல்லாய் குரங்கு)", "TN_KOLLI_HILLS", "WesternGhatCliffCanopy", 24000.0, "Diurnal"),
    ("HAB_KHL_IndianGiantSquirrel", 45000.0, -145000.0, "Indian Giant Squirrel", "மலையணில்", "TN_KOLLI_HILLS", "EvergreenRavineJackfruitCanopy", 24000.0, "Diurnal"),
    ("HAB_KHL_NativeBirds", -240000.0, -240000.0, "Eastern Ghats Birds", "மலைப் பறவைகள் (குயில் / சின்னான்)", "TN_KOLLI_HILLS", "NWGorgeAndSholaCanopy", 30000.0, "Diurnal"),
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
