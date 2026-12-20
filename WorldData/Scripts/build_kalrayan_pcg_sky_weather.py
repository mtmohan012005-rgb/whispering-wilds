"""Build 8 Kalrayan Hills biome PCG graphs, 16 PCGVolumes, Sky/NightDome/Moon/PPV, and Northeast Monsoon Weather."""

import unreal

MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills"
PCG_DIR = "/Game/TheWhisperingWilds/World/KalrayanHills/PCG"
KAL_MESH = "/Game/TheWhisperingWilds/World/KalrayanHills/Meshes"
KAL_AUD = "/Game/TheWhisperingWilds/World/KalrayanHills/Audio"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
ENV_UE = "/Game/TheWhisperingWilds/World/Environment"

eal = unreal.EditorAssetLibrary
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


PREFIXES = (
    "PCG_KAL_", "Env_DayNight", "Env_Weather", "Env_WeatherFX_KAL",
    "SM_WG_NightSkyDome", "MoonDirectionalLight", "PPV_Kalrayan_",
    "Amb_KAL_WindGlobal", "Amb_KAL_ForestGlobal", "WorldMapController",
)
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)


# =========================================================================
# 1. BUILD 8 REQUIRED KALRAYAN PCG GRAPHS (Elevation, Slope, Moisture & Exclusion)
# =========================================================================
def build_kal_pcg(src_template, dest_name, min_z, max_z, ppsm, entries_cfg, steep_only=False):
    dest_path = f"{PCG_DIR}/{dest_name}"
    if not eal.does_asset_exist(dest_path):
        eal.duplicate_asset(src_template, dest_path)
    graph = unreal.load_asset(dest_path)
    graph.modify()
    node_map = {}
    for node in graph.nodes:
        s = node.get_settings()
        cname = s.get_class().get_name()
        node_map[cname] = node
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
                sm = unreal.load_asset(sm_path)
                if not sm:
                    raise RuntimeError(f"Missing PCG mesh {sm_path} for {dest_name}")
                e = unreal.PCGMeshSelectorWeightedEntry()
                desc = e.get_editor_property("descriptor")
                desc.set_editor_property("static_mesh", sm)
                desc.set_editor_property("instance_start_cull_distance", int(c0))
                desc.set_editor_property("instance_end_cull_distance", int(c1))
                desc.set_editor_property("cast_shadow", bool(shadow))
                e.set_editor_property("descriptor", desc)
                e.set_editor_property("weight", int(weight))
                new_entries.append(e)
            ms.set_editor_property("mesh_entries", new_entries)

    if steep_only and "PCGDifferenceSettings" in node_map and "PCGAttributeNoiseSettings" in node_map and "PCGNormalToDensitySettings" not in node_map:
        diff_node = node_map["PCGDifferenceSettings"]
        noise_node = node_map["PCGAttributeNoiseSettings"]
        n2d_node, n2d_set = graph.add_node_of_type(unreal.PCGNormalToDensitySettings)
        df_node, df_set = graph.add_node_of_type(unreal.PCGDensityFilterSettings)
        n2d_set.set_editor_property("normal", unreal.Vector(0.0, 0.0, 1.0))
        n2d_set.set_editor_property("offset", 0.0)
        n2d_set.set_editor_property("strength", 1.0)
        df_set.set_editor_property("lower_bound", 0.0)
        df_set.set_editor_property("upper_bound", 0.89)
        graph.remove_edge(diff_node, unreal.Name("Out"), noise_node, unreal.Name("In"))
        graph.add_edge(diff_node, unreal.Name("Out"), n2d_node, unreal.Name("In"))
        graph.add_edge(n2d_node, unreal.Name("Out"), df_node, unreal.Name("In"))
        graph.add_edge(df_node, unreal.Name("Out"), noise_node, unreal.Name("In"))

    if not globals().get("WW_DEFER_SAVE", False):
        eal.save_loaded_asset(graph, False)
    return graph


pcg_scrub = build_kal_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KAL_ScrubForest",
    16200.0, 48000.0, 0.0046,
    [
        (f"{KAL_MESH}/SM_KAL_ScrubAcacia_A", 145, 6500, 11500, False),
        (f"{KAL_MESH}/SM_KAL_DeciduousTree_A", 58, 18000, 29000, True),
        (f"{KAL_MESH}/SM_KAL_CharnockiteRock_A", 28, 14000, 24000, False),
    ],
)

pcg_dry_decid = build_kal_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_KAL_DryDeciduous",
    42000.0, 96000.0, 0.0024,
    [
        (f"{KAL_MESH}/SM_KAL_DeciduousTree_A", 135, 20000, 32000, True),
        (f"{KAL_MESH}/SM_KAL_TeakTree_A", 62, 20000, 32000, True),
        (f"{KAL_MESH}/SM_KAL_ScrubAcacia_A", 45, 6500, 11000, False),
        (f"{WG_MESH}/SM_WG_DeadwoodSnag_A", 14, 12000, 20000, False),
    ],
)

pcg_rock = build_kal_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_KAL_RockyRidges",
    18000.0, 126500.0, 0.0032,
    [
        (f"{KAL_MESH}/SM_KAL_CharnockiteRock_A", 125, 16000, 26000, False),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 75, 11000, 19000, False),
        (f"{KAL_MESH}/SM_KAL_ScrubAcacia_A", 42, 6500, 11000, False),
    ],
    steep_only=True,
)

pcg_grass = build_kal_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KAL_Grassland",
    82000.0, 126500.0, 0.0056,
    [
        (f"{WG_MESH}/SM_WG_GrassClump_A", 165, 6500, 11500, False),
        (f"{KAL_MESH}/SM_KAL_ScrubAcacia_A", 55, 7000, 12500, False),
        (f"{KAL_MESH}/SM_KAL_SholaTree_A", 36, 20000, 31000, True),
        (f"{KAL_MESH}/SM_KAL_CharnockiteRock_A", 34, 14000, 23000, False),
    ],
)

pcg_river = build_kal_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KAL_Riverbanks",
    16200.0, 82000.0, 0.0048,
    [
        (f"{ANM_MESH}/SM_ANM_RiverReed_A", 130, 6500, 11500, False),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 75, 12000, 20000, False),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 55, 14000, 23000, False),
        (f"{KAL_MESH}/SM_KAL_ScrubAcacia_A", 45, 7000, 12000, False),
    ],
)

pcg_agri = build_kal_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KAL_Agriculture",
    58000.0, 88000.0, 0.0044,
    [
        (f"{KAL_MESH}/SM_KAL_MilletPlot_A", 145, 8000, 14000, False),
        (f"{KAL_MESH}/SM_KAL_OrchardTree_A", 95, 19000, 30000, True),
        (f"{KAL_MESH}/SM_KAL_ScrubAcacia_A", 38, 6500, 11500, False),
    ],
)

pcg_clearings = build_kal_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KAL_ForestClearings",
    62000.0, 98000.0, 0.0052,
    [
        (f"{WG_MESH}/SM_WG_GrassClump_A", 125, 6500, 11500, False),
        (f"{WG_MESH}/SM_WG_Fern_A", 70, 5500, 10000, False),
        (f"{KAL_MESH}/SM_KAL_TeakTree_A", 42, 19000, 30000, True),
        (f"{KAL_MESH}/SM_KAL_OrchardTree_A", 32, 18000, 29000, True),
    ],
)

pcg_valley = build_kal_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_KAL_ValleyVegetation",
    20000.0, 88000.0, 0.0028,
    [
        (f"{KAL_MESH}/SM_KAL_TeakTree_A", 120, 20000, 32000, True),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 68, 14000, 22000, False),
        (f"{WG_MESH}/SM_WG_Fern_A", 60, 6000, 10000, False),
        (f"{WG_MESH}/SM_WG_FallenLog_A", 18, 8000, 13500, False),
    ],
)

# 16 Focused Ecosystem Volumes across Kalrayan Hills (1.75-2.10 km zones, ~8k-16k inst/volume)
pcg_volumes_cfg = [
    ("PCG_KAL_Vellimalai_Clearings", pcg_clearings, -49000.0, 267400.0, 180000.0, 180000.0, 70000.0),
    ("PCG_KAL_Karumandurai_Agri", pcg_agri, -971600.0, -56000.0, 185000.0, 185000.0, 70000.0),
    ("PCG_KAL_Chinna_Agri", pcg_agri, -494200.0, -562800.0, 180000.0, 180000.0, 70000.0),
    ("PCG_KAL_PeriyaCrest_Grass", pcg_grass, -931000.0, 1003800.0, 185000.0, 185000.0, 75000.0),
    ("PCG_KAL_ChinnaCrest_Grass", pcg_grass, -599266.0, -995166.0, 175000.0, 175000.0, 75000.0),
    ("PCG_KAL_PeriyaSouth_Decid", pcg_dry_decid, -450000.0, 720000.0, 210000.0, 210000.0, 80000.0),
    ("PCG_KAL_Central_Decid", pcg_dry_decid, 180000.0, -100000.0, 210000.0, 210000.0, 80000.0),
    ("PCG_KAL_ChinnaNorth_Decid", pcg_dry_decid, -180000.0, -760000.0, 200000.0, 200000.0, 80000.0),
    ("PCG_KAL_PeriyarGorge_Valley", pcg_valley, 775000.0, 120000.0, 195000.0, 195000.0, 80000.0),
    ("PCG_KAL_MegamCanyon_Valley", pcg_valley, 310000.0, -240000.0, 195000.0, 195000.0, 80000.0),
    ("PCG_KAL_Manimuktha_Valley", pcg_valley, 740000.0, -740000.0, 200000.0, 200000.0, 80000.0),
    ("PCG_KAL_GomukhiDam_Scrub", pcg_scrub, 1165000.0, 455000.0, 185000.0, 185000.0, 65000.0),
    ("PCG_KAL_EastFoothill_Scrub", pcg_scrub, 880000.0, -280000.0, 195000.0, 195000.0, 65000.0),
    ("PCG_KAL_GomukhiDam_Riverbank", pcg_river, 1085000.0, 385000.0, 180000.0, 180000.0, 60000.0),
    ("PCG_KAL_Manimuktha_Riverbank", pcg_river, 860000.0, -775000.0, 185000.0, 180000.0, 60000.0),
    ("PCG_KAL_Periyar_RockyRidges", pcg_rock, 735000.0, 150000.0, 210000.0, 210000.0, 90000.0),
]

pcg_vols = []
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
    pcg_vols.append((lbl, pv, pc))

# =========================================================================
# 2. SKY, NIGHT DOME, MOONLIGHT, PPV & SEASONAL WEATHER (REUSE GLOBAL DIRECTORS)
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
    dlc.set_editor_property("dynamic_shadow_distance_movable_light", 46000.0)
    dlc.set_editor_property("dynamic_shadow_cascades", 4)
    dlc.set_editor_property("cast_cloud_shadows", True)
    dlc.set_editor_property("cloud_shadow_strength", 0.65)
    dlc.set_editor_property("intensity", 8.5)
    dir_light.set_actor_rotation(unreal.Rotator(pitch=-38.0, yaw=-40.0, roll=0.0), True)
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
    vcc.set_editor_property("layer_bottom_altitude", 3.2)
    vcc.set_editor_property("layer_height", 5.5)
    vcc.set_editor_property("tracing_start_max_distance", 340.0)
    vol_cloud.set_editor_property("is_spatially_loaded", False)
    tag_dls(vol_cloud, ["DL_Sky"])

if height_fog:
    hfc = height_fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    height_fog.set_actor_location(unreal.Vector(0.0, 0.0, 22000.0), False, True)
    hfc.set_editor_property("fog_density", 0.0012)
    hfc.set_editor_property("fog_height_falloff", 0.036)
    hfc.set_editor_property("start_distance", 9500.0)
    hfc.set_editor_property("second_fog_data", unreal.ExponentialHeightFogData(fog_density=0.0006, fog_height_falloff=0.025, fog_height_offset=46000.0))
    height_fog.set_editor_property("is_spatially_loaded", False)
    tag_dls(height_fog, ["DL_Sky"])

moon = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.DirectionalLight, unreal.Vector(0.0, 0.0, 180000.0))
moon.set_actor_label("MoonDirectionalLight")
moon.set_editor_property("is_spatially_loaded", False)
mlc = moon.get_component_by_class(unreal.DirectionalLightComponent)
mlc.set_editor_property("atmosphere_sun_light", True)
mlc.set_editor_property("atmosphere_sun_light_index", 1)
mlc.set_editor_property("forward_shading_priority", 0)
mlc.set_light_color(unreal.LinearColor(0.56, 0.72, 1.0, 1.0))
mlc.set_editor_property("intensity", 0.55)
moon.set_actor_rotation(unreal.Rotator(pitch=-38.0, yaw=128.0, roll=0.0), True)
tag_dls(moon, ["DL_Sky"])

sm_sphere = unreal.load_asset("/Engine/BasicShapes/Sphere")
mi_night_sky = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/M_SkyStars")
dome = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0.0, 0.0, 67292.0))
dome.set_actor_label("SM_WG_NightSkyDome")
dome.set_actor_scale3d(unreal.Vector(55000.0, 55000.0, 55000.0))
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

ppv = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PostProcessVolume, unreal.Vector(0.0, 0.0, 67292.0))
ppv.set_actor_label("PPV_Kalrayan_Exposure")
ppv.set_editor_property("unbound", True)
ppv.set_editor_property("is_spatially_loaded", False)
pps = ppv.get_editor_property("settings")
m_night = unreal.load_asset(f"{ENV_UE}/M_PP_NightGrade")
m_rain = unreal.load_asset(f"{ENV_UE}/M_PP_Rain")
wbs = [unreal.WeightedBlendable(weight=1.0, object=m) for m in (m_night, m_rain) if m]
if wbs:
    pps.set_editor_property("weighted_blendables", unreal.WeightedBlendables(array=wbs))
pps.set_editor_property("override_auto_exposure_bias", True)
pps.set_editor_property("auto_exposure_bias", 0.22)
ppv.set_editor_property("settings", pps)
tag_dls(ppv, ["DL_Sky"])

snd_wind = unreal.load_asset(f"{KAL_AUD}/Amb_KAL_RidgeMonsoonWind")
snd_forest = unreal.load_asset(f"{KAL_AUD}/Amb_KAL_ForestBreeze")

wind_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(0.0, 0.0, 120000.0))
wind_snd.set_actor_label("Amb_KAL_WindGlobal")
wind_snd.set_editor_property("is_spatially_loaded", False)
wind_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_wind)
tag_dls(wind_snd, ["DL_Sky"])

for_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(-49000.0, 267400.0, 72000.0))
for_snd.set_actor_label("Amb_KAL_ForestGlobal")
for_snd.set_editor_property("is_spatially_loaded", False)
for_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_forest)
tag_dls(for_snd, ["DL_Sky"])

mpc_env = unreal.load_asset(f"{ENV_UE}/MPC_Environment")
dn = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.load_asset(f"{ENV_UE}/BP_DayNightDirector").generated_class(), unreal.Vector(0.0, 0.0, 140000.0))
dn.set_actor_label("Env_DayNight")
dn.set_editor_property("is_spatially_loaded", False)
tag_dls(dn, ["DL_Sky"])

wd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.load_asset(f"{ENV_UE}/BP_WeatherDirector").generated_class(), unreal.Vector(0.0, 0.0, 140000.0))
wd.set_actor_label("Env_Weather")
wd.set_editor_property("is_spatially_loaded", False)
tag_dls(wd, ["DL_Sky"])

cube_mesh = unreal.load_asset("/Engine/BasicShapes/Cube")
for smc in wd.get_components_by_class(unreal.StaticMeshComponent):
    if cube_mesh:
        smc.set_static_mesh(cube_mesh)
    smc.set_visibility(False); smc.set_hidden_in_game(True); smc.set_cast_shadow(False)
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)

wfx = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.load_asset(f"{ENV_UE}/BP_WG_WeatherFX").generated_class(), unreal.Vector(0.0, 0.0, 140000.0))
wfx.set_actor_label("Env_WeatherFX_KAL")
wfx.set_editor_property("is_spatially_loaded", False)
wfx.set_editor_property("WeatherDirectorRef", wd)
wfx.set_editor_property("EnvMPC", mpc_env)
tag_dls(wfx, ["DL_Sky"])

wmc = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.load_asset("/Game/TheWhisperingWilds/UI/BP_WorldMapController").generated_class(), unreal.Vector(0.0, 0.0, 140000.0))
wmc.set_actor_label("WorldMapController")
wmc.set_editor_property("is_spatially_loaded", False)
tag_dls(wmc, ["DL_Navigation"])

dn.set_editor_property("EnvMPC", mpc_env)
dn.set_editor_property("SunLight", dir_light)
dn.set_editor_property("SkyLight", sky_light)
dn.set_editor_property("HeightFog", height_fog)
dn.set_editor_property("WeatherDirector", wd)
dn.set_editor_property("Hour", 9.0)
dn.set_editor_property("AutoAdvance", False)
dn.set_editor_property("SkyIntensityNight", 0.22)

wd.set_editor_property("EnvMPC", mpc_env)
wd.set_editor_property("SunLight", dir_light)
wd.set_editor_property("SkyLight", sky_light)
wd.set_editor_property("HeightFog", height_fog)
wd.set_editor_property("VolCloud", vol_cloud)
wd.set_editor_property("WindAudio", wind_snd)
wd.set_editor_property("ForestAudio", for_snd)
wd.set_editor_property("WeatherState", 0)
wd.set_editor_property("Cloud", 0.30)
wd.set_editor_property("Wetness", 0.05)
wd.set_editor_property("FogMul", 1.15)

wbm = next((a for a in unreal.EditorLevelLibrary.get_all_level_actors() if a.get_actor_label() == "Landscape_WaterBrushManager"), None)
if wbm and "DL_Terrain" in dl_map:
    dle.add_actor_to_data_layer(wbm, dl_map["DL_Terrain"])

saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {
    "pcg_graphs": 8,
    "pcg_volumes": len(pcg_vols),
    "mi_night_sky": bool(mi_night_sky),
    "wbm_matched": bool(wbm),
    "saved": saved,
}
