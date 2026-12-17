"""Stage 5A Step 5A+5B: SkyDome, Moonlight, Rain/Night PPV, and Living World POI/Wildlife Marker Blueprints + placement."""

import json
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\western_ghats_routes.json"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats"
DATA_DIR = "/Game/TheWhisperingWilds/World/Data"

eal = unreal.EditorAssetLibrary
bel = unreal.BlueprintEditorLibrary
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
sds = unreal.get_engine_subsystem(unreal.SubobjectDataSubsystem)
lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_WesternGhats" not in world.get_path_name():
    lsys.load_level(MAP_UE)
    world = unreal.EditorLevelLibrary.get_editor_world()

data = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
wp = data["waypoints"]

dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}
by_label = {a.get_actor_label(): a for a in unreal.EditorLevelLibrary.get_all_level_actors()}
touched = set()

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
    return float(hit.to_tuple()[4].z) if hit and hit.to_tuple()[0] else 180000.0

# =========================================================================
# 1. SKY DOME (STARS), MOONLIGHT, SUN CLOUD SHADOWS & RAIN/NIGHT POST-PROCESS
# =========================================================================
# 1A. SM_WG_NightSkyDome
sm_sphere = unreal.load_asset("/Engine/BasicShapes/Sphere")
m_stars = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/M_SkyStars")
dome = by_label.get("SM_WG_NightSkyDome")
if not dome:
    dome = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0.0, 0.0, 150000.0))
    dome.set_actor_label("SM_WG_NightSkyDome")
dome.set_actor_scale3d(unreal.Vector(18000.0, 18000.0, 18000.0))
smc = dome.get_component_by_class(unreal.StaticMeshComponent)
smc.set_static_mesh(sm_sphere)
if m_stars:
    smc.set_material(0, m_stars)
smc.set_cast_shadow(False)
smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
tag_dls(dome, ["DL_Sky"])
touched.add(dome.get_outermost())

# 1B. MoonDirectionalLight (Atmosphere Sun Index 1)
moon = by_label.get("MoonDirectionalLight")
if not moon:
    moon = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.DirectionalLight, unreal.Vector(0.0, 0.0, 240000.0))
    moon.set_actor_label("MoonDirectionalLight")
moon.set_actor_rotation(unreal.Rotator(pitch=-42.0, yaw=128.0, roll=0.0), True)
mlc = moon.get_component_by_class(unreal.DirectionalLightComponent)
mlc.set_editor_property("atmosphere_sun_light", True)
mlc.set_atmosphere_sun_light_index(1)
mlc.set_editor_property("intensity", 0.45)
mlc.set_light_color(unreal.LinearColor(0.54, 0.72, 1.0, 1.0))
mlc.set_cast_shadows(False)
tag_dls(moon, ["DL_Sky"])
touched.add(moon.get_outermost())

# 1C. Sun DirectionalLight Cloud Shadow coverage across 20km
sun = by_label.get("DirectionalLight")
if sun:
    dlc = sun.get_component_by_class(unreal.DirectionalLightComponent)
    dlc.set_atmosphere_sun_light_index(0)
    dlc.set_editor_property("cast_cloud_shadows", True)
    dlc.set_editor_property("cloud_shadow_extent", 160.0)
    dlc.set_editor_property("cloud_shadow_on_surface_strength", 0.55)
    dlc.set_editor_property("cloud_shadow_on_atmosphere_strength", 0.45)
    touched.add(sun.get_outermost())

# 1D. Env_DayNight tuning for 20km Ghats relief
dn = by_label.get("Env_DayNight")
if dn:
    dn.set_editor_property("FogDensityDay", 0.00038)
    dn.set_editor_property("FogDensityNight", 0.0012)
    dn.set_editor_property("SkyIntensityDay", 1.15)
    dn.set_editor_property("SkyIntensityNight", 0.18)
    touched.add(dn.get_outermost())

# 1E. PPV_WesternGhats_Exposure Post-Process Blendables (M_PP_NightGrade & M_PP_Rain)
ppv = by_label.get("PPV_WesternGhats_Exposure")
m_night = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/M_PP_NightGrade")
m_rain = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/M_PP_Rain")
if ppv and m_night and m_rain:
    pps = ppv.get_editor_property("settings")
    wbs = unreal.WeightedBlendables(array=[
        unreal.WeightedBlendable(weight=1.0, object=m_night),
        unreal.WeightedBlendable(weight=1.0, object=m_rain),
    ])
    pps.set_editor_property("weighted_blendables", wbs)
    pps.set_editor_property("override_auto_exposure_bias", True)
    pps.set_editor_property("auto_exposure_bias", 0.25)
    ppv.set_editor_property("settings", pps)
    touched.add(ppv.get_outermost())

# =========================================================================
# 2. CREATE LIVING WORLD BLUEPRINTS (BP_WorldPOIMarker & BP_WildlifeHabitatZone)
# =========================================================================
def add_bp_vars(bp, specs):
    existing = set(str(n) for n in bel.list_member_variable_names(bp))
    for vname, vtype, default_val in specs:
        if vname not in existing:
            bel.add_member_variable(bp, unreal.Name(vname), vtype)
            bel.set_blueprint_variable_instance_editable(bp, unreal.Name(vname), True)
            bel.set_blueprint_variable_category(bp, unreal.Name(vname), unreal.Text("LivingWorld"))
    bel.compile_blueprint(bp)
    cdo = unreal.get_default_object(bp.generated_class())
    for vname, _, default_val in specs:
        try:
            cdo.set_editor_property(vname, default_val)
        except Exception:
            pass

pin_str = bel.get_basic_type_by_name("string")
pin_flt = bel.get_basic_type_by_name("real")
pin_bool = bel.get_basic_type_by_name("bool")

def make_marker_bp(bp_name, var_specs, comp_cls):
    bp_path = f"{DATA_DIR}/{bp_name}"
    if eal.does_asset_exist(bp_path):
        bp = unreal.load_asset(bp_path)
    else:
        bp = bel.create_blueprint_asset_with_parent(bp_path, unreal.Actor)
        handles = sds.k2_gather_subobject_data_for_blueprint(bp)
        root_h = handles[0] if handles else unreal.SubobjectDataHandle()
        params = unreal.AddNewSubobjectParams()
        params.blueprint_context = bp
        params.new_class = unreal.SceneComponent
        params.parent_handle = root_h
        scene_h, _ = sds.add_new_subobject(params)
        p2 = unreal.AddNewSubobjectParams()
        p2.blueprint_context = bp
        p2.new_class = comp_cls
        p2.parent_handle = scene_h
        sds.add_new_subobject(p2)
    add_bp_vars(bp, var_specs)
    bel.compile_blueprint(bp)
    touched.add(bp.get_outermost())
    return bp

bp_poi = make_marker_bp("BP_WorldPOIMarker", [
    ("MarkerId", pin_str, "POI_DEFAULT"),
    ("DisplayName", pin_str, "Point of Interest"),
    ("TamilName", pin_str, "இடம்"),
    ("Category", pin_str, "Landmark"),
    ("RegionId", pin_str, "TN_NILGIRIS"),
    ("ElevationMeters", pin_flt, 1800.0),
    ("bIsRealGeography", pin_bool, False),
    ("bDiscoveredByDefault", pin_bool, False),
    ("Notes", pin_str, "Data-driven world exploration marker"),
], unreal.BillboardComponent)

bp_hab = make_marker_bp("BP_WildlifeHabitatZone", [
    ("HabitatId", pin_str, "HAB_DEFAULT"),
    ("SpeciesName", pin_str, "Nilgiri Tahr"),
    ("TamilSpeciesName", pin_str, "வரையாடு"),
    ("RegionId", pin_str, "TN_NILGIRIS"),
    ("BiomeType", pin_str, "MontaneGrassland"),
    ("ZoneRadiusCm", pin_flt, 18000.0),
    ("ActivityCycle", pin_str, "Diurnal"),
    ("bIsRealSpecies", pin_bool, True),
], unreal.SphereComponent)

# Remove old instances if re-running cleanly
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(("POI_WG_", "HAB_WG_")):
        unreal.EditorLevelLibrary.destroy_actor(a)

# =========================================================================
# 3. PLACE 14 CURATED LIVING-WORLD POI MARKERS & 6 WILDLIFE HABITATS
# =========================================================================
poi_defs = [
    ("POI_WG_OotyHub", wp["Ooty_Saddle_Hub"]["x"], wp["Ooty_Saddle_Hub"]["y"], "Ooty Saddle Staging Post", "ஊட்டி கணவாய் முகாம்", "Settlement", "TN_NILGIRIS", False, True, "Player arrival hub overlooking Nilgiri hills"),
    ("POI_WG_DoddabettaSummit", wp["Doddabetta_Peak"]["x"], wp["Doddabetta_Peak"]["y"], "Doddabetta Peak Observatory", "தொட்டபெட்டா சிகரம்", "Landmark", "TN_NILGIRIS", True, True, "Highest Nilgiris summit (2,633m Copernicus DEM)"),
    ("POI_WG_AvalancheHamlet", wp["Avalanche_Hamlet_Flat"]["x"], wp["Avalanche_Hamlet_Flat"]["y"], "Avalanche Ghats Hamlet", "அவலாஞ்சி மலைக் கிராமம்", "Settlement", "TN_WG_AVALANCHE", False, False, "Remote Shola valley settlement near mountain stream"),
    ("POI_WG_AvalancheBridge", -96000.0, 74000.0, "Avalanche Timber River Crossing", "அவலாஞ்சி மரப் பாலம்", "Exploration", "TN_WG_AVALANCHE", False, False, "Main highway crossing over Avalanche headwaters"),
    ("POI_WG_CoonoorTeaEstate", wp["Coonoor_Upper_Tea"]["x"], wp["Coonoor_Upper_Tea"]["y"], "Coonoor Terraced Tea Estate", "குன்னூர் தேயிலைத் தோட்டம்", "Farming", "TN_COONOOR_GHAT", False, False, "Highland terraced tea & shade-tree agricultural plateau"),
    ("POI_WG_CoonoorStreamTerrace", 448000.0, 406000.0, "Upper Escarpment Spice Terraces", "மலை மசாலா பண்ணை", "Farming", "TN_COONOOR_GHAT", False, False, "Stream-fed cardamom & tea plots above the ghat"),
    ("POI_WG_PykaraFishing", wp["Pykara_Lake"]["x"], wp["Pykara_Lake"]["y"], "Pykara Reservoir Fishing Jetty", "பைக்காரா ஏரி மீன்பிடித் தளம்", "Fishing", "TN_DENSE_FORESTS", True, False, "Highland reservoir shoreline fishing zone"),
    ("POI_WG_KallarPlunge", wp["Waterfall_Plunge"]["x"], wp["Waterfall_Plunge"]["y"], "Kallar Plunge Pool Crossing", "கல்லார் அருவி குளம்", "Fishing", "TN_COONOOR_GHAT", False, False, "Lower cascade basin fed by Kallar falls"),
    ("POI_WG_MudumalaiShola", wp["Mudumalai_Shola_Clearing"]["x"], wp["Mudumalai_Shola_Clearing"]["y"], "Mudumalai Shola Timber & Herbs", "முதுமலை சோலை வளம்", "Resource", "TN_DENSE_FORESTS", True, False, "Dense evergreen wood, medicinal herbs & trailhead"),
    ("POI_WG_FoothillResource", 740000.0, 885000.0, "Kallar Foothill Bamboo Stand", "கல்லார் மூங்கில் காடு", "Resource", "TN_WG_ESCARPMENT", False, False, "Lower moist-deciduous harvesting stand"),
    ("POI_WG_CoonoorWaterfall", wp["Waterfall_Crest"]["x"], wp["Waterfall_Crest"]["y"], "Kallar Escarpment Waterfall", "கல்லார் மலை அருவி", "Landmark", "TN_COONOOR_GHAT", False, False, "1,100m monsoon-fed granite waterfall overlook"),
    ("POI_WG_HairpinMonsoonEvent", 572000.0, 622000.0, "Coonoor Hairpin Monsoon Hazard", "கொண்டைஊசி வளைவு மழை அபாயம்", "DynamicEvent", "TN_COONOOR_GHAT", False, False, "Dynamic storm fog & wet-slope rockfall event trigger anchor"),
    ("POI_WG_AnamalaiMission", wp["Anamalai_Lookout"]["x"], wp["Anamalai_Lookout"]["y"], "Southern Ridge Survey Watchtower", "தெற்கு மலை ஆய்வு கோபுரம்", "Mission", "TN_ANAMALAI", False, False, "Mission location: survey southern ghats passes"),
    ("POI_WG_PasumaiMission", -190000.0, 290000.0, "Pasumai Thadam Trailhead", "பசுமைத் தடம் பாதை", "Mission", "TN_PASUMAI_THADAM", False, False, "Narrative route linking Nilgiris Saddle to fictional valley settlement"),
]

poi_cls = bp_poi.generated_class()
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
    touched.add(a.get_outermost())

hab_defs = [
    ("HAB_WG_NilgiriTahr", 24000.0, -370000.0, "Nilgiri Tahr", "வரையாடு", "TN_NILGIRIS", "AlpineGraniteCliffs", 28000.0, "Diurnal"),
    ("HAB_WG_IndianGaur", -660000.0, -690000.0, "Indian Gaur", "காட்டெருமை", "TN_DENSE_FORESTS", "SholaForestMeadow", 32000.0, "Crepuscular"),
    ("HAB_WG_AsianElephant", -885000.0, -790000.0, "Asian Elephant", "ஆசிய யானை", "TN_DENSE_FORESTS", "ReservoirForestCorridor", 38000.0, "Crepuscular"),
    ("HAB_WG_LionTailedMacaque", -265000.0, 540000.0, "Lion-tailed Macaque", "சிங்கவால் குரங்கு", "TN_WG_AVALANCHE", "EvergreenCanopy", 24000.0, "Diurnal"),
    ("HAB_WG_GreatHornbill", 645000.0, 745000.0, "Great Hornbill", "இருவாச்சி", "TN_COONOOR_GHAT", "GorgeCanopy", 26000.0, "Diurnal"),
    ("HAB_WG_NilgiriLangur", -95000.0, -75000.0, "Nilgiri Langur", "கருமந்தி", "TN_NILGIRIS", "MontaneShola", 25000.0, "Diurnal"),
]

hab_cls = bp_hab.generated_class()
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
    touched.add(a.get_outermost())

# Also inspect exact UFUNCTION path lookup helper for Script 5C (BP_WG_WeatherFX & WorldMap)
saved = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False)
result = {
    "touched": len(touched),
    "saved": saved,
    "pois": len(poi_defs),
    "habitats": len(hab_defs),
    "sky_actors": ["SM_WG_NightSkyDome", "MoonDirectionalLight", "PPV_WesternGhats_Exposure(Night+Rain)"],
}
