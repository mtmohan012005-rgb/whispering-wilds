"""Spawn Stage 5D Pachaimalai cultural settlements, Eco-Pavilion, Stone Pillar Shrine, NavMesh, 7 WildlifeHabitats & 12 POIs."""

import json
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\pachaimalai_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai"
PCM_MESH = "/Game/TheWhisperingWilds/World/Pachaimalai/Meshes"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
DATA_UE = "/Game/TheWhisperingWilds/World/Data"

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


def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, -50000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    return float(hit.to_tuple()[4].z) if (hit and hit.to_tuple()[0]) else 74800.0


PREFIXES = ("Set_PCM_", "ClearZone_PCM_Set_", "NavMesh_PCM_", "Lantern_PCM_", "POI_PCM_", "HAB_PCM_")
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


spawn_pad_clear("ClearZone_PCM_Set_PachaiyoorHub", wp["Pachaiyoor_VillageHub"]["x"], wp["Pachaiyoor_VillageHub"]["y"], 5000.0, 5000.0)
spawn_pad_clear("ClearZone_PCM_Set_TuraiyurGate", wp["Turaiyur_GhatGate"]["x"], wp["Turaiyur_GhatGate"]["y"], 5400.0, 5400.0)
spawn_pad_clear("ClearZone_PCM_Set_KombaiyoorAgri", wp["Kombaiyoor_TapiocaHamlet"]["x"], wp["Kombaiyoor_TapiocaHamlet"]["y"], 4800.0, 4800.0)
spawn_pad_clear("ClearZone_PCM_Set_EcoOutpost", wp["Pachaimalai_EcoOutpost"]["x"], wp["Pachaimalai_EcoOutpost"]["y"], 4800.0, 4800.0)
spawn_pad_clear("ClearZone_PCM_Set_PachaiPeak", wp["PachaiPeak_SholaLookout" if "PachaiPeak_SholaLookout" in wp else "PachaiPeak_SholaCrest"]["x"], wp["PachaiPeak_SholaCrest"]["y"], 4600.0, 4600.0)
spawn_pad_clear("ClearZone_PCM_Set_SouthView", wp["SouthCrest_Viewpoint"]["x"], wp["SouthCrest_Viewpoint"]["y"], 4400.0, 4400.0)

# Load curated Pachaimalai cultural & forestry meshes
sm_hut = unreal.load_asset(f"{PCM_MESH}/SM_PCM_MalayaliHut_A")
sm_pavilion = unreal.load_asset(f"{PCM_MESH}/SM_PCM_EcoPavilion")
sm_shrine = unreal.load_asset(f"{PCM_MESH}/SM_PCM_ForestPillarShrine")
sm_jack = unreal.load_asset(f"{PCM_MESH}/SM_PCM_JackfruitTree_A")
sm_cashew = unreal.load_asset(f"{PCM_MESH}/SM_PCM_CashewOrchard_A")
sm_tapioca = unreal.load_asset(f"{PCM_MESH}/SM_PCM_TapiocaPlot_A")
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
    if mesh == sm_tapioca:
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
    plc.set_light_color(unreal.LinearColor(1.0, 0.65, 0.24, 1.0))
    plc.set_cast_shadows(False)
    tag_dls(pl, ["DL_RoadsSettlements", region_dl_for_xy(x, y)])


# A. Pachaiyoor Plateau Hub (Top Sengattupatti-inspired cultural village) [FICTIONAL] (-115200, 76800)
mx, my = wp["Pachaiyoor_VillageHub"]["x"], wp["Pachaiyoor_VillageHub"]["y"]
_ps = next((a for a in unreal.EditorLevelLibrary.get_all_level_actors() if "PlayerStart" in a.get_class().get_name()), None)
if _ps:
    _ps.set_actor_location(unreal.Vector(mx, my, trace_z(mx, my) + 110.0), False, False)
    _ps.set_editor_property("is_spatially_loaded", False)

spawn_sm("Set_PCM_Pachaiyoor_Hut0", sm_hut, mx - 1350.0, my - 1050.0, yaw=30.0, scale=(1.05, 1.05, 1.05))
spawn_sm("Set_PCM_Pachaiyoor_Hut1", sm_hut, mx - 1400.0, my + 980.0, yaw=-35.0)
spawn_sm("Set_PCM_Pachaiyoor_Hut2", sm_hut, mx + 1450.0, my + 1180.0, yaw=-145.0)
spawn_sm("Set_PCM_Pachaiyoor_EcoPavilion", sm_pavilion, mx + 900.0, my - 720.0, yaw=-125.0)
spawn_sm("Set_PCM_Pachaiyoor_Shrine", sm_shrine, mx - 150.0, my - 1600.0, yaw=90.0)
spawn_sm("Set_PCM_Pachaiyoor_SacredJackfruit", sm_jack, mx - 780.0, my - 1800.0, yaw=20.0, scale=(1.1, 1.1, 1.1), z_bias=0.0)
spawn_sm("Set_PCM_Pachaiyoor_WatchTower", sm_tower, mx + 2100.0, my + 1550.0, yaw=-150.0)
spawn_sm("Set_PCM_Pachaiyoor_TapiocaDemo0", sm_tapioca, mx + 1800.0, my - 1250.0, yaw=20.0, z_bias=-5.0)
spawn_lantern("Lantern_PCM_PachaiyoorPavilion", mx + 920.0, my - 650.0, 310.0)
spawn_lantern("Lantern_PCM_PachaiyoorShrine", mx - 150.0, my - 1600.0, 310.0)
spawn_lantern("Lantern_PCM_PachaiyoorHut", mx - 1250.0, my + 850.0, 320.0)

# B. Turaiyur Foothill Ghat Gate [FICTIONAL Gate] (-336000, 260000)
kx, ky = wp["Turaiyur_GhatGate"]["x"], wp["Turaiyur_GhatGate"]["y"]
spawn_sm("Set_PCM_Turaiyur_Checkpost", sm_hut, kx - 750.0, ky - 650.0, yaw=40.0, scale=(0.95, 0.95, 0.95))
spawn_sm("Set_PCM_Turaiyur_Tower", sm_tower, kx + 850.0, ky + 620.0, yaw=-125.0)
spawn_lantern("Lantern_PCM_TuraiyurGate", kx, ky, 320.0)

# C. Kombaiyoor Tapioca, Cashew & Jackfruit Hamlet [FICTIONAL] (-83200, 236800)
vx, vy = wp["Kombaiyoor_TapiocaHamlet"]["x"], wp["Kombaiyoor_TapiocaHamlet"]["y"]
spawn_sm("Set_PCM_Kombaiyoor_Hut0", sm_hut, vx - 1150.0, vy + 720.0, yaw=-40.0)
spawn_sm("Set_PCM_Kombaiyoor_Hut1", sm_hut, vx + 1150.0, vy - 680.0, yaw=140.0)
spawn_sm("Set_PCM_Kombaiyoor_Granary", sm_station, vx - 300.0, vy - 1250.0, yaw=80.0)
spawn_sm("Set_PCM_Kombaiyoor_FieldShrine", sm_shrine, vx + 1500.0, vy + 820.0, yaw=-135.0, scale=(0.82, 0.82, 0.82))
spawn_sm("Set_PCM_Kombaiyoor_TapiocaDemo0", sm_tapioca, vx - 1450.0, vy - 820.0, yaw=15.0, z_bias=-5.0)
spawn_sm("Set_PCM_Kombaiyoor_TapiocaDemo1", sm_tapioca, vx - 1150.0, vy - 820.0, yaw=15.0, z_bias=-5.0)
spawn_sm("Set_PCM_Kombaiyoor_CashewDemo0", sm_cashew, vx + 1750.0, vy - 320.0, yaw=35.0, z_bias=0.0)
spawn_lantern("Lantern_PCM_Kombaiyoor", vx, vy, 310.0)

# D. Pachaimalai Eco-Outpost & Koraiyar Gorge Overlook [FICTIONAL] (108800, -83200)
ox, oy = wp["Pachaimalai_EcoOutpost"]["x"], wp["Pachaimalai_EcoOutpost"]["y"]
spawn_sm("Set_PCM_EcoOutpost_Pavilion", sm_pavilion, ox - 950.0, oy - 750.0, yaw=35.0)
spawn_sm("Set_PCM_EcoOutpost_RangerHut", sm_hut, ox + 980.0, oy + 620.0, yaw=-135.0)
spawn_sm("Set_PCM_EcoOutpost_Tower", sm_tower, ox + 120.0, oy - 1350.0, yaw=-45.0)
spawn_sm("Set_PCM_EcoOutpost_Cairn", sm_cairn, ox - 450.0, oy + 350.0, yaw=20.0)
spawn_lantern("Lantern_PCM_EcoOutpost", ox, oy, 320.0)

# E. Pachai Peak Summit Tower & South Crest Viewpoint [FICTIONAL]
sx, sy = wp["PachaiPeak_SholaCrest"]["x"], wp["PachaiPeak_SholaCrest"]["y"]
spawn_sm("Set_PCM_PachaiPeak_Tower", sm_tower, sx, sy, yaw=-140.0, z_bias=-20.0)
spawn_sm("Set_PCM_PachaiPeak_Cairn", sm_cairn, sx - 520.0, sy - 320.0, yaw=40.0)
spawn_lantern("Lantern_PCM_PachaiPeak", sx, sy, 540.0)

vx2, vy2 = wp["SouthCrest_Viewpoint"]["x"], wp["SouthCrest_Viewpoint"]["y"]
spawn_sm("Set_PCM_SouthCrest_Tower", sm_tower, vx2, vy2, yaw=125.0, z_bias=-15.0)
spawn_sm("Set_PCM_SouthCrest_Cairn", sm_cairn, vx2 + 480.0, vy2 - 280.0, yaw=15.0)

# NavMeshBoundsVolumes (DL_Navigation) covering villages, gate & eco-outpost
for nlbl, nx, ny, n_sx, n_sy in [
    ("NavMesh_PCM_PachaiyoorHub", mx, my, 24000.0, 24000.0),
    ("NavMesh_PCM_TuraiyurGate", kx, ky, 18000.0, 18000.0),
    ("NavMesh_PCM_KombaiyoorAgri", vx, vy, 22000.0, 22000.0),
    ("NavMesh_PCM_EcoOutpost", ox, oy, 20000.0, 20000.0),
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
    ("POI_PCM_PachaiyoorVillage", mx, my, "Pachaiyoor Malayali Village [FICTIONAL]", "பச்சையூர் மலைக் கிராமம்", "Settlement", "TN_PACHAIMALAI", False, True, "Plateau village hub near Top Sengattupatti with huts, eco-shelter & shrine"),
    ("POI_PCM_TopSengattupattiRef", wp["TopSengattupatti_Ref"]["x"], wp["TopSengattupatti_Ref"]["y"], "Top Sengattupatti Plateau Axis (REAL ref)", "மேல் செங்காட்டுப்பட்டி (உண்மை இடம்)", "Landmark", "TN_PACHAIMALAI", True, True, "Verified real reference point (11.30704 N, 78.58738 E) on Uppiliyapuram uplands"),
    ("POI_PCM_TuraiyurGhatGate", kx, ky, "Turaiyur Foothill Ghat Gate [FICTIONAL]", "துறையூர் மலைப்பாதை நுழைவு", "Exploration", "TN_PACHAIMALAI", False, True, "Southwestern foothill entry gate climbing into Pachaimalai Hills"),
    ("POI_PCM_KombaiyoorAgri", vx, vy, "Kombaiyoor Tapioca Hamlet [FICTIONAL]", "கொம்பையூர் மரவள்ளி கிராமம்", "Farming", "TN_PACHAIMALAI", False, False, "Terraced tapioca, jackfruit & cashew agricultural hamlet (867.6 m flat bench)"),
    ("POI_PCM_EcoOutpost", ox, oy, "Pachaimalai Forest Eco-Outpost [FICTIONAL]", "பச்சைமலை வன சுற்றுச்சூழல் மையம்", "Exploration", "TN_PACHAIMALAI", False, False, "Forest department-inspired bamboo eco-pavilion & trailhead above NE gorge"),
    ("POI_PCM_KoraiyarFallsRim", wp["Koraiyar_WaterfallCrest"]["x"], wp["Koraiyar_WaterfallCrest"]["y"], "NE Gorge Monsoon Cascade (REAL escarpment)", "வடகிழக்கு அருவிப் பள்ளத்தாக்கு", "Landmark", "TN_PACHAIMALAI", True, False, "Copernicus GLO-30 rocky escarpment drop (~720m rim to ~292m valley); cascade placement fictionalized"),
    ("POI_PCM_VeeraRamarCheckDam", wp["VeeraRamar_CheckDam"]["x"], wp["VeeraRamar_CheckDam"]["y"], "Swetha Nadi Foothill Check-Dam [FICTIONAL]", "சுவேதா நதி தடுப்பணை [கற்பனை]", "Fishing", "TN_PACHAIMALAI", False, False, "NE foothill irrigation check-dam inspired by Veera Ramar Dam / Swetha Nadi basin"),
    ("POI_PCM_PachaiPeakCrest", sx, sy, "NW Pachai Peak Summit (REAL 1067m DEM)", "பச்சைமலை வடமேற்கு சிகரம் (1067 மீ)", "Landmark", "TN_PACHAIMALAI", True, False, "High Eastern Ghats granitic gneiss crest (~1011m overlook beside 1066.9m DEM apex)"),
    ("POI_PCM_SouthViewpoint", vx2, vy2, "Southern Ridge Viewpoint (REAL 978m ridge)", "தெற்கு மலைக் காட்சிமுனை", "Landmark", "TN_PACHAIMALAI", True, False, "Southern Trichy-Perambalur overlook crest at 977.9 m"),
    ("POI_PCM_VillageShrine", mx - 150.0, my - 1600.0, "Gneiss Pillar Shrine [FICTIONAL]", "கல் தூண் மண்டபம் [கற்பனை]", "Exploration", "TN_PACHAIMALAI", False, False, "Granitic pillared hill shrine shaded by ancient jackfruit grove"),
    ("POI_PCM_JackfruitOrchards", -45000.0, 145000.0, "Plateau Jackfruit & Cashew Groves", "பலா மற்றும் முந்திரி தோப்புகள்", "Resource", "TN_PACHAIMALAI", False, False, "Traditional agroforestry orchards across undulating red-loam plateau ridges"),
    ("POI_PCM_WatershedMission", -51200.0, -115200.0, "Cauvery-Palar Divide Survey [FICTIONAL]", "காவிரி-பாலாறு நீர்வள ஆய்வு", "Mission", "TN_PACHAIMALAI", False, False, "Track Northeast Monsoon runoff separating Cauvery & Palar drainage basins"),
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
    ("HAB_PCM_IndianGaur", -165000.0, -255000.0, "Indian Gaur", "காட்டெருமை", "TN_PACHAIMALAI", "UpperSalMeadowClearing", 30000.0, "Crepuscular"),
    ("HAB_PCM_SpottedDeer", -51200.0, -115200.0, "Spotted Deer (Chital)", "புள்ளிமான்", "TN_PACHAIMALAI", "NorthPlateauStreamClearing", 26000.0, "DawnDusk"),
    ("HAB_PCM_SambarDeer", 145000.0, -45000.0, "Sambar Deer", "கடமான்", "TN_PACHAIMALAI", "EasternSlopeDeciduous", 26000.0, "DawnDusk"),
    ("HAB_PCM_WildBoar", 15000.0, 175000.0, "Wild Boar", "காட்டுப் பன்றி", "TN_PACHAIMALAI", "TapiocaOrchardForestEdge", 24000.0, "Nocturnal"),
    ("HAB_PCM_BonnetMacaque", -235000.0, 95000.0, "Bonnet Macaque", "குல்லாய் குரங்கு", "TN_PACHAIMALAI", "GhatEscarpmentCanopy", 24000.0, "Diurnal"),
    ("HAB_PCM_SlenderLoris", -265000.0, 210000.0, "Slender Loris", "தேவாங்கு", "TN_PACHAIMALAI", "NocturnalFoothillScrubCanopy", 22000.0, "Nocturnal"),
    ("HAB_PCM_YellowThroatedBulbul", 165000.0, -165000.0, "Yellow-throated Bulbul & Hill Birds", "மஞ்சள் தொண்டை சின்னான் / பறவைகள்", "TN_PACHAIMALAI", "GneissGorgeScrubAvifauna", 28000.0, "Diurnal"),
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
