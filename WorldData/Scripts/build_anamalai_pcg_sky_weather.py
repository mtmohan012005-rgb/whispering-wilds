"""Build 7 Anamalai PCG biome graphs (distance-culled for Intel UHD), populate PCGVolumes, and wire Sky & Monsoon Weather."""

import unreal

MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_Anamalai"
PCG_DIR = "/Game/TheWhisperingWilds/World/Anamalai/PCG"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
AUD_UE = "/Game/TheWhisperingWilds/World/Anamalai/Audio"
ENV_UE = "/Game/TheWhisperingWilds/World/Environment"

eal = unreal.EditorAssetLibrary
lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
eal.make_directory(PCG_DIR)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_Anamalai" not in world.get_path_name():
    lsys.load_level(MAP_UE)
    world = unreal.EditorLevelLibrary.get_editor_world()
wpbl = unreal.WorldPartitionBlueprintLibrary
_guids = [d.guid for d in wpbl.get_actor_descs()]
if _guids:
    wpbl.load_actors(_guids)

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


# Clean previous PCGVolumes / global sky & weather actors idempotently
PREFIXES = ("PCG_ANM_", "Env_DayNight", "Env_Weather", "Env_WeatherFX_ANM", "SM_WG_NightSkyDome", "MoonDirectionalLight", "PPV_Anamalai_", "Amb_ANM_WindGlobal", "Amb_ANM_RainforestGlobal", "WorldMapController")
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)

# =========================================================================
# 1. BUILD 7 CURATED ANAMALAI PCG GRAPHS (Distance-Culled, Shadow-Tuned)
# =========================================================================
def build_anm_pcg(src_template, dest_name, min_z, max_z, ppsm, entries_cfg, force=False):
    dest_path = f"{PCG_DIR}/{dest_name}"
    exists = eal.does_asset_exist(dest_path)
    if not force and exists:
        return unreal.load_asset(dest_path)
    if not exists:
        eal.duplicate_asset(src_template, dest_path)
    graph = unreal.load_asset(dest_path)
    graph.modify()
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
            new_entries = []
            for sm_path, weight, c0, c1, shadow in entries_cfg:
                e = unreal.PCGMeshSelectorWeightedEntry()
                desc = e.get_editor_property("descriptor")
                desc.set_editor_property("static_mesh", unreal.load_asset(sm_path))
                desc.set_editor_property("instance_start_cull_distance", int(c0))
                desc.set_editor_property("instance_end_cull_distance", int(c1))
                desc.set_editor_property("cast_shadow", bool(shadow))
                e.set_editor_property("descriptor", desc)
                e.set_editor_property("weight", int(weight))
                new_entries.append(e)
            ms.set_editor_property("mesh_entries", new_entries)
    eal.save_loaded_asset(graph, False)
    return graph


pcg_evergreen = build_anm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_ANM_TropicalEvergreen",
    74000.0, 136000.0, 0.0022,
    [
        (f"{ANM_MESH}/SM_ANM_RainforestGiant_A", 145, 26000, 42000, True),
        (f"{ANM_MESH}/SM_ANM_DeciduousTree_A", 55, 24000, 38000, True),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 40, 16000, 28000, False),
        (f"{WG_MESH}/SM_WG_DeadwoodSnag_A", 10, 16000, 26000, False),
    ],
    force=True,
)

pcg_deciduous = build_anm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_ANM_MoistDeciduous",
    88000.0, 138000.0, 0.0020,
    [
        (f"{ANM_MESH}/SM_ANM_DeciduousTree_A", 135, 26000, 42000, True),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 75, 17000, 28000, False),
        (f"{ANM_MESH}/SM_ANM_RainforestGiant_A", 40, 26000, 42000, True),
        (f"{ANM_MESH}/SM_ANM_MossCliff_A", 16, 18000, 30000, True),
    ],
    force=True,
)

pcg_undergrowth = build_anm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_ANM_Undergrowth",
    76000.0, 136000.0, 0.0075,
    [
        (f"{ANM_MESH}/SM_ANM_PalmUndergrowth_A", 120, 7500, 12500, False),
        (f"{WG_MESH}/SM_WG_Fern_A", 75, 6500, 10500, False),
        (f"{WG_MESH}/SM_WG_FallenLog_A", 12, 8000, 14000, True),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 18, 10000, 17000, True),
    ],
    force=True,
)

pcg_riparian = build_anm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_ANM_RiparianBank",
    73000.0, 126000.0, 0.0095,
    [
        (f"{ANM_MESH}/SM_ANM_RiverReed_A", 140, 7500, 12500, False),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 85, 11000, 19000, True),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 35, 16000, 27000, False),
    ],
    force=True,
)

pcg_estate = build_anm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_ANM_ValleyEstate",
    101000.0, 128000.0, 0.0045,
    [
        (f"{ANM_MESH}/SM_ANM_PalmUndergrowth_A", 90, 7500, 12500, False),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 32, 16000, 27000, False),
        (f"{ANM_MESH}/SM_ANM_DeciduousTree_A", 24, 24000, 38000, True),
    ],
    force=True,
)

pcg_montane = build_anm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_ANM_MontaneShola",
    122000.0, 158000.0, 0.0018,
    [
        (f"{ANM_MESH}/SM_ANM_RainforestGiant_A", 95, 24000, 38000, True),
        (f"{ANM_MESH}/SM_ANM_DeciduousTree_A", 75, 24000, 38000, True),
        (f"{ANM_MESH}/SM_ANM_MossCliff_A", 40, 20000, 32000, True),
    ],
    force=True,
)

pcg_grasshills = build_anm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_HighlandRock", "PCG_ANM_GrassHills",
    126000.0, 165500.0, 0.0055,
    [
        (f"{WG_MESH}/SM_WG_GrassClump_A", 140, 7500, 12500, False),
        (f"{ANM_MESH}/SM_ANM_MossCliff_A", 42, 18000, 30000, True),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 58, 12000, 20000, True),
    ],
    force=True,
)

pcg_volumes_cfg = [
    ("PCG_ANM_Valparai_Evergreen", pcg_evergreen, 26800.0, 6800.0, 180000.0, 180000.0, 55000.0),
    ("PCG_ANM_Valparai_Understory", pcg_undergrowth, 26800.0, 6800.0, 145000.0, 145000.0, 50000.0),
    ("PCG_ANM_Valparai_Estate", pcg_estate, 18000.0, 45000.0, 105000.0, 95000.0, 45000.0),
    ("PCG_ANM_Sholayar_Evergreen", pcg_evergreen, -260000.0, -140000.0, 180000.0, 180000.0, 65000.0),
    ("PCG_ANM_Sholayar_Riparian", pcg_riparian, -295000.0, -105000.0, 140000.0, 140000.0, 50000.0),
    ("PCG_ANM_Gorge_Riparian", pcg_riparian, -352000.0, -320000.0, 130000.0, 150000.0, 65000.0),
    ("PCG_ANM_Kadamparai_Evergreen", pcg_evergreen, -205000.0, 195000.0, 165000.0, 165000.0, 55000.0),
    ("PCG_ANM_Kadamparai_Under", pcg_undergrowth, -215000.0, 210000.0, 120000.0, 120000.0, 50000.0),
    ("PCG_ANM_Topslip_Deciduous", pcg_deciduous, 195000.0, -155000.0, 180000.0, 180000.0, 55000.0),
    ("PCG_ANM_Topslip_Understory", pcg_undergrowth, 200000.0, -170000.0, 130000.0, 130000.0, 50000.0),
    ("PCG_ANM_EastValley_Riparian", pcg_riparian, 210000.0, 160000.0, 135000.0, 135000.0, 55000.0),
    ("PCG_ANM_GrassHills_Montane", pcg_montane, 305000.0, 210000.0, 150000.0, 150000.0, 65000.0),
    ("PCG_ANM_GrassHills_Crest", pcg_grasshills, 377600.0, 278800.0, 145000.0, 145000.0, 70000.0),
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
        for item in pc.get_generated_graph_output().tagged_data:
            if hasattr(item.data, "get_points"):
                pts_cnt += len(item.data.get_points())
    except Exception:
        pass
    pcg_counts[lbl] = pts_cnt

# =========================================================================
# 2. SKY, NIGHT DOME, MOON, PPV, ANAMALAI WEATHER PROFILE & AUDIO GLOBALS
# =========================================================================
def find_first(cls_name):
    for a in unreal.EditorLevelLibrary.get_all_level_actors():
        if a.get_class().get_name() == cls_name:
            return a
    return None

dir_light = find_first("DirectionalLight")
sky_light = find_first("SkyLight")
vol_cloud = find_first("VolumetricCloud")
height_fog = find_first("ExponentialHeightFog")

if dir_light:
    dlc = dir_light.get_component_by_class(unreal.DirectionalLightComponent)
    dlc.set_editor_property("atmosphere_sun_light", True)
    dlc.set_editor_property("atmosphere_sun_light_index", 0)
    dlc.set_editor_property("forward_shading_priority", 1)
    dlc.set_editor_property("dynamic_shadow_distance_movable_light", 42000.0)
    dlc.set_editor_property("dynamic_shadow_cascades", 4)
    dlc.set_editor_property("cast_cloud_shadows", True)
    dlc.set_editor_property("cloud_shadow_strength", 0.68)
    dlc.set_editor_property("intensity", 8.2)
    dir_light.set_actor_rotation(unreal.Rotator(pitch=-38.0, yaw=-52.0, roll=0.0), True)
    dir_light.set_editor_property("is_spatially_loaded", False)
    tag_dls(dir_light, ["DL_Sky"])

if sky_light:
    slc = sky_light.get_component_by_class(unreal.SkyLightComponent)
    slc.set_editor_property("real_time_capture", True)
    slc.set_editor_property("intensity", 1.15)
    sky_light.set_editor_property("is_spatially_loaded", False)
    tag_dls(sky_light, ["DL_Sky"])

if vol_cloud:
    mi_cloud = unreal.load_asset(f"{ENV_UE}/MI_TN_VolumetricClouds")
    vcc = vol_cloud.get_component_by_class(unreal.VolumetricCloudComponent)
    if mi_cloud:
        vcc.set_editor_property("material", mi_cloud)
    vcc.set_editor_property("layer_bottom_altitude", 2.8)
    vcc.set_editor_property("layer_height", 5.5)
    vcc.set_editor_property("tracing_start_max_distance", 320.0)
    vol_cloud.set_editor_property("is_spatially_loaded", False)
    tag_dls(vol_cloud, ["DL_Sky"])

if height_fog:
    hfc = height_fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    height_fog.set_actor_location(unreal.Vector(0.0, 0.0, 42000.0), False, True)
    hfc.set_editor_property("fog_density", 0.0020)
    hfc.set_editor_property("fog_height_falloff", 0.045)
    hfc.set_editor_property("start_distance", 7500.0)
    hfc.set_editor_property("second_fog_data", unreal.ExponentialHeightFogData(fog_density=0.0009, fog_height_falloff=0.032, fog_height_offset=68000.0))
    height_fog.set_editor_property("is_spatially_loaded", False)
    tag_dls(height_fog, ["DL_Sky"])

# Moon DirectionalLight (AtmosphereIndex=1, ForwardPriority=0)
moon = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.DirectionalLight, unreal.Vector(0.0, 0.0, 180000.0))
moon.set_actor_label("MoonDirectionalLight")
moon.set_editor_property("is_spatially_loaded", False)
mlc = moon.get_component_by_class(unreal.DirectionalLightComponent)
mlc.set_editor_property("atmosphere_sun_light", True)
mlc.set_editor_property("atmosphere_sun_light_index", 1)
mlc.set_editor_property("forward_shading_priority", 0)
mlc.set_light_color(unreal.LinearColor(0.55, 0.72, 1.0, 1.0))
mlc.set_editor_property("intensity", 0.55)
moon.set_actor_rotation(unreal.Rotator(pitch=-38.0, yaw=128.0, roll=0.0), True)
tag_dls(moon, ["DL_Sky"])

# Night Star Dome (45000 scale encloses entire 8km map, NoCollision, NoShadow, non-spatial)
sm_sphere = unreal.load_asset("/Engine/BasicShapes/Sphere")
mi_night_sky = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/M_SkyStars")
dome = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0.0, 0.0, 110000.0))
dome.set_actor_label("SM_WG_NightSkyDome")
dome.set_actor_scale3d(unreal.Vector(45000.0, 45000.0, 45000.0))
dome.set_editor_property("is_spatially_loaded", False)
dmc = dome.get_component_by_class(unreal.StaticMeshComponent)
if sm_sphere:
    dmc.set_static_mesh(sm_sphere)
if mi_night_sky:
    dmc.set_material(0, mi_night_sky)
dmc.set_cast_shadow(False)
dmc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
dmc.set_collision_profile_name("NoCollision")
tag_dls(dome, ["DL_Sky"])

# PostProcessVolume with M_PP_NightGrade & M_PP_Rain
ppv = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PostProcessVolume, unreal.Vector(0.0, 0.0, 110000.0))
ppv.set_actor_label("PPV_Anamalai_Exposure")
ppv.set_editor_property("unbound", True)
ppv.set_editor_property("is_spatially_loaded", False)
pps = ppv.get_editor_property("settings")
m_night = unreal.load_asset(f"{ENV_UE}/M_PP_NightGrade")
m_rain = unreal.load_asset(f"{ENV_UE}/M_PP_Rain")
wbs = []
if m_night:
    wbs.append(unreal.WeightedBlendable(weight=1.0, object=m_night))
if m_rain:
    wbs.append(unreal.WeightedBlendable(weight=1.0, object=m_rain))
if wbs:
    pps.set_editor_property("weighted_blendables", unreal.WeightedBlendables(array=wbs))
pps.set_editor_property("override_auto_exposure_bias", True)
pps.set_editor_property("auto_exposure_bias", 0.25)
ppv.set_editor_property("settings", pps)
tag_dls(ppv, ["DL_Sky"])

# Global Anamalai Weather AmbientSound actors (matched identically to Env_Weather DL_Sky!)
snd_wind = unreal.load_asset(f"{AUD_UE}/Amb_ANM_ForestWind")
snd_rainforest = unreal.load_asset(f"{AUD_UE}/Amb_ANM_RainforestChorus")

wind_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(0.0, 0.0, 145000.0))
wind_snd.set_actor_label("Amb_ANM_WindGlobal")
wind_snd.set_editor_property("is_spatially_loaded", False)
wind_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_wind)
tag_dls(wind_snd, ["DL_Sky"])

rf_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(26800.0, 6800.0, 114000.0))
rf_snd.set_actor_label("Amb_ANM_RainforestGlobal")
rf_snd.set_editor_property("is_spatially_loaded", False)
rf_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_rainforest)
tag_dls(rf_snd, ["DL_Sky"])

# Directors & WorldMapController
mpc_env = unreal.load_asset(f"{ENV_UE}/MPC_Environment")
dn = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.load_asset(f"{ENV_UE}/BP_DayNightDirector").generated_class(), unreal.Vector(0.0, 0.0, 160000.0))
dn.set_actor_label("Env_DayNight")
dn.set_editor_property("is_spatially_loaded", False)
tag_dls(dn, ["DL_Sky"])

wd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.load_asset(f"{ENV_UE}/BP_WeatherDirector").generated_class(), unreal.Vector(0.0, 0.0, 160000.0))
wd.set_actor_label("Env_Weather")
wd.set_editor_property("is_spatially_loaded", False)
tag_dls(wd, ["DL_Sky"])

cube_mesh = unreal.load_asset("/Engine/BasicShapes/Cube")
for smc in wd.get_components_by_class(unreal.StaticMeshComponent):
    if cube_mesh:
        smc.set_static_mesh(cube_mesh)
    smc.set_visibility(False); smc.set_hidden_in_game(True); smc.set_cast_shadow(False)
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)

wfx = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.load_asset(f"{ENV_UE}/BP_WG_WeatherFX").generated_class(), unreal.Vector(0.0, 0.0, 160000.0))
wfx.set_actor_label("Env_WeatherFX_ANM")
wfx.set_editor_property("is_spatially_loaded", False)
wfx.set_editor_property("WeatherDirectorRef", wd)
wfx.set_editor_property("EnvMPC", mpc_env)
tag_dls(wfx, ["DL_Sky"])

wmc = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.load_asset("/Game/TheWhisperingWilds/UI/BP_WorldMapController").generated_class(), unreal.Vector(0.0, 0.0, 160000.0))
wmc.set_actor_label("WorldMapController")
wmc.set_editor_property("is_spatially_loaded", False)
tag_dls(wmc, ["DL_Navigation"])

# Wire Anamalai humid tropical baseline into DayNight + WeatherDirector
dn.set_editor_property("EnvMPC", mpc_env)
dn.set_editor_property("SunLight", dir_light)
dn.set_editor_property("SkyLight", sky_light)
dn.set_editor_property("HeightFog", height_fog)
dn.set_editor_property("WeatherDirector", wd)
dn.set_editor_property("Hour", 9.2)
dn.set_editor_property("AutoAdvance", False)
dn.set_editor_property("SkyIntensityNight", 0.20)

wd.set_editor_property("EnvMPC", mpc_env)
wd.set_editor_property("SunLight", dir_light)
wd.set_editor_property("SkyLight", sky_light)
wd.set_editor_property("HeightFog", height_fog)
wd.set_editor_property("VolCloud", vol_cloud)
wd.set_editor_property("WindAudio", wind_snd)
wd.set_editor_property("ForestAudio", rf_snd)
wd.set_editor_property("WeatherState", 0)
wd.set_editor_property("Cloud", 0.35)
wd.set_editor_property("Wetness", 0.10)
wd.set_editor_property("FogMul", 1.35)

# Match WaterBrushManager to Landscape DL_Terrain cleanly if present
all_acts = unreal.EditorLevelLibrary.get_all_level_actors()
by_lbl = {a.get_actor_label(): a for a in all_acts}
wbm = by_lbl.get("Landscape_WaterBrushManager")
if wbm and "DL_Terrain" in dl_map:
    dle.add_actor_to_data_layer(wbm, dl_map["DL_Terrain"])

saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {
    "pcg_graphs": 7,
    "pcg_volumes": len(pcg_counts),
    "total_pcg_points": sum(pcg_counts.values()),
    "pcg_counts": pcg_counts,
    "mi_night_sky": bool(mi_night_sky),
    "wbm_matched": bool(wbm),
    "saved": saved,
}
