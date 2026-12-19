"""Build 9 Pachaimalai PCG biome graphs (distance-culled for Intel UHD), populate 15 PCGVolumes, and wire Sky & NE Monsoon Weather."""

import unreal

MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai"
PCG_DIR = "/Game/TheWhisperingWilds/World/Pachaimalai/PCG"
PCM_MESH = "/Game/TheWhisperingWilds/World/Pachaimalai/Meshes"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
AUD_UE = "/Game/TheWhisperingWilds/World/Pachaimalai/Audio"
ENV_UE = "/Game/TheWhisperingWilds/World/Environment"

eal = unreal.EditorAssetLibrary
lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
eal.make_directory(PCG_DIR)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_Pachaimalai" not in world.get_path_name():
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


# Clean previous PCGVolumes / global sky & weather actors idempotently
PREFIXES = (
    "PCG_PCM_", "Env_DayNight", "Env_Weather", "Env_WeatherFX_PCM",
    "SM_WG_NightSkyDome", "MoonDirectionalLight", "PPV_Pachaimalai_",
    "Amb_PCM_WindGlobal", "Amb_PCM_ForestGlobal", "WorldMapController",
)
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)


# =========================================================================
# 1. BUILD 9 BIOME-SEGREGATED PACHAIMALAI PCG GRAPHS (Elevation, Exclusion, Slope)
# =========================================================================
def build_pcm_pcg(src_template, dest_name, min_z, max_z, ppsm, entries_cfg, steep_only=False):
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
        df_set.set_editor_property("upper_bound", 0.90)
        graph.remove_edge(diff_node, unreal.Name("Out"), noise_node, unreal.Name("In"))
        graph.add_edge(diff_node, unreal.Name("Out"), n2d_node, unreal.Name("In"))
        graph.add_edge(n2d_node, unreal.Name("Out"), df_node, unreal.Name("In"))
        graph.add_edge(df_node, unreal.Name("Out"), noise_node, unreal.Name("In"))

    if not globals().get("WW_DEFER_SAVE", False):
        eal.save_loaded_asset(graph, False)
    return graph


pcg_scrub = build_pcm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_PCM_LowerGreenScrub",
    22500.0, 56000.0, 0.0046,
    [
        (f"{PCM_MESH}/SM_PCM_GreenScrub_A", 145, 7000, 11000, False),
        (f"{PCM_MESH}/SM_PCM_DryDeciduous_A", 52, 16000, 26000, True),
        (f"{PCM_MESH}/SM_PCM_GneissOutcrop_A", 24, 14000, 22000, False),
    ],
)

pcg_dry_decid = build_pcm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_PCM_DryDeciduous",
    42000.0, 81000.0, 0.0021,
    [
        (f"{PCM_MESH}/SM_PCM_DryDeciduous_A", 135, 17500, 28000, True),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 45, 11000, 19000, False),
        (f"{PCM_MESH}/SM_PCM_GreenScrub_A", 45, 6000, 10000, False),
        (f"{WG_MESH}/SM_WG_DeadwoodSnag_A", 12, 12000, 18000, False),
    ],
)

pcg_moist_sal = build_pcm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_PCM_SalMoistForest",
    66000.0, 96000.0, 0.0022,
    [
        (f"{PCM_MESH}/SM_PCM_SalTree_A", 125, 17500, 28000, True),
        (f"{PCM_MESH}/SM_PCM_DryDeciduous_A", 55, 17000, 27000, True),
        (f"{WG_MESH}/SM_WG_Fern_A", 65, 5500, 9000, False),
        (f"{WG_MESH}/SM_WG_FallenLog_A", 14, 7500, 12500, False),
    ],
)

pcg_grass = build_pcm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_PCM_HillGrasslands",
    86000.0, 107500.0, 0.0058,
    [
        (f"{WG_MESH}/SM_WG_GrassClump_A", 165, 6500, 11500, False),
        (f"{PCM_MESH}/SM_PCM_GreenScrub_A", 55, 7000, 12000, False),
        (f"{PCM_MESH}/SM_PCM_SalTree_A", 28, 17000, 28000, True),
        (f"{PCM_MESH}/SM_PCM_GneissOutcrop_A", 34, 14000, 22000, False),
    ],
)

pcg_rock = build_pcm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_PCM_RockyGneissRidges",
    22500.0, 104000.0, 0.0022,
    [
        (f"{PCM_MESH}/SM_PCM_GneissOutcrop_A", 115, 16000, 26000, False),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 75, 11000, 18000, False),
        (f"{PCM_MESH}/SM_PCM_GreenScrub_A", 42, 6000, 10500, False),
    ],
    steep_only=True,
)

pcg_river = build_pcm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_PCM_RiverbankKoraiyar",
    22500.0, 84000.0, 0.0046,
    [
        (f"{ANM_MESH}/SM_ANM_RiverReed_A", 130, 6000, 10500, False),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 75, 11000, 18500, False),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 50, 14000, 22000, False),
        (f"{PCM_MESH}/SM_PCM_GreenScrub_A", 45, 7000, 12000, False),
    ],
)

pcg_tapioca = build_pcm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_PCM_TapiocaMillets",
    69000.0, 91000.0, 0.0040,
    [
        (f"{PCM_MESH}/SM_PCM_TapiocaPlot_A", 155, 8000, 13500, False),
        (f"{PCM_MESH}/SM_PCM_CashewOrchard_A", 45, 15000, 24000, True),
        (f"{PCM_MESH}/SM_PCM_JackfruitTree_A", 35, 17500, 28000, True),
        (f"{PCM_MESH}/SM_PCM_GreenScrub_A", 40, 6000, 10000, False),
    ],
)

pcg_orchards = build_pcm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_PCM_JackfruitCashewOrchards",
    66000.0, 89500.0, 0.0042,
    [
        (f"{PCM_MESH}/SM_PCM_JackfruitTree_A", 78, 17500, 28000, True),
        (f"{PCM_MESH}/SM_PCM_CashewOrchard_A", 72, 15000, 24000, True),
        (f"{PCM_MESH}/SM_PCM_TapiocaPlot_A", 62, 8000, 13500, False),
        (f"{PCM_MESH}/SM_PCM_GreenScrub_A", 55, 6000, 10000, False),
    ],
)

pcg_clearings = build_pcm_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_PCM_ForestClearings",
    69500.0, 98000.0, 0.0048,
    [
        (f"{WG_MESH}/SM_WG_GrassClump_A", 125, 6000, 10500, False),
        (f"{WG_MESH}/SM_WG_Fern_A", 70, 5500, 9000, False),
        (f"{PCM_MESH}/SM_PCM_SalTree_A", 30, 17000, 28000, True),
    ],
)

pcg_volumes_cfg = [
    ("PCG_PCM_TuraiyurFoothill_Scrub", pcg_scrub, -330000.0, 265000.0, 130000.0, 135000.0, 55000.0),
    ("PCG_PCM_WestGhat_Deciduous", pcg_dry_decid, -245000.0, 165000.0, 160000.0, 160000.0, 60000.0),
    ("PCG_PCM_WestFlank_Cliffs", pcg_rock, -275000.0, 75000.0, 145000.0, 175000.0, 70000.0),
    ("PCG_PCM_KoraiyarGorge_Cliffs", pcg_rock, 165000.0, -155000.0, 140000.0, 145000.0, 75000.0),
    ("PCG_PCM_KoraiyarPool_Riparian", pcg_river, 214000.0, -178000.0, 115000.0, 115000.0, 55000.0),
    ("PCG_PCM_VeeraRamar_Riparian", pcg_river, 324000.0, -166000.0, 125000.0, 120000.0, 50000.0),
    ("PCG_PCM_NorthPlateau_Clearing", pcg_clearings, -51200.0, -115200.0, 160000.0, 155000.0, 52000.0),
    ("PCG_PCM_Pachaiyoor_Orchards", pcg_orchards, -95000.0, 95000.0, 165000.0, 165000.0, 52000.0),
    ("PCG_PCM_Kombaiyoor_Tapioca", pcg_tapioca, -83200.0, 236800.0, 155000.0, 155000.0, 52000.0),
    ("PCG_PCM_CentralPlateau_SalForest", pcg_moist_sal, -210000.0, -45000.0, 165000.0, 165000.0, 55000.0),
    ("PCG_PCM_NW_SalMassif", pcg_moist_sal, -175000.0, -255000.0, 165000.0, 160000.0, 60000.0),
    ("PCG_PCM_EastPlateau_Deciduous", pcg_dry_decid, 85000.0, 35000.0, 165000.0, 165000.0, 55000.0),
    ("PCG_PCM_SE_Foothill_Scrub", pcg_scrub, 275000.0, -115000.0, 165000.0, 165000.0, 55000.0),
    ("PCG_PCM_PachaiPeak_GrassCrest", pcg_grass, -251200.0, -371200.0, 155000.0, 155000.0, 60000.0),
    ("PCG_PCM_SouthCrest_Grass", pcg_grass, 68800.0, 268800.0, 145000.0, 140000.0, 55000.0),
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
# 2. SKY, NIGHT DOME, MOONLIGHT, PPV, NORTHEAST MONSOON WEATHER PROFILE & AUDIO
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
    dir_light.set_actor_rotation(unreal.Rotator(pitch=-38.0, yaw=-42.0, roll=0.0), True)
    dir_light.set_editor_property("is_spatially_loaded", False)
    tag_dls(dir_light, ["DL_Sky"])

if sky_light:
    slc = sky_light.get_component_by_class(unreal.SkyLightComponent)
    slc.set_editor_property("real_time_capture", True)
    slc.set_editor_property("intensity", 1.18)
    sky_light.set_editor_property("is_spatially_loaded", False)
    tag_dls(sky_light, ["DL_Sky"])

if vol_cloud:
    mi_cloud = unreal.load_asset(f"{ENV_UE}/MI_TN_VolumetricClouds")
    vcc = vol_cloud.get_component_by_class(unreal.VolumetricCloudComponent)
    if mi_cloud:
        vcc.set_editor_property("material", mi_cloud)
    vcc.set_editor_property("layer_bottom_altitude", 3.0)
    vcc.set_editor_property("layer_height", 5.5)
    vcc.set_editor_property("tracing_start_max_distance", 320.0)
    vol_cloud.set_editor_property("is_spatially_loaded", False)
    tag_dls(vol_cloud, ["DL_Sky"])

if height_fog:
    hfc = height_fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    height_fog.set_actor_location(unreal.Vector(0.0, 0.0, 26000.0), False, True)
    hfc.set_editor_property("fog_density", 0.0014)
    hfc.set_editor_property("fog_height_falloff", 0.042)
    hfc.set_editor_property("start_distance", 8500.0)
    hfc.set_editor_property("second_fog_data", unreal.ExponentialHeightFogData(fog_density=0.0007, fog_height_falloff=0.030, fog_height_offset=48000.0))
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
dome = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0.0, 0.0, 74800.0))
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

ppv = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PostProcessVolume, unreal.Vector(0.0, 0.0, 74800.0))
ppv.set_actor_label("PPV_Pachaimalai_Exposure")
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

snd_wind = unreal.load_asset(f"{AUD_UE}/Amb_PCM_MonsoonRidgeWind")
snd_forest = unreal.load_asset(f"{AUD_UE}/Amb_PCM_PachaiForestChorus")

wind_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(0.0, 0.0, 120000.0))
wind_snd.set_actor_label("Amb_PCM_WindGlobal")
wind_snd.set_editor_property("is_spatially_loaded", False)
wind_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_wind)
tag_dls(wind_snd, ["DL_Sky"])

for_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(-115200.0, 76800.0, 80000.0))
for_snd.set_actor_label("Amb_PCM_ForestGlobal")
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
wfx.set_actor_label("Env_WeatherFX_PCM")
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

# Northeast Monsoon humid seasonal baseline (lush cloud cover, gentle valley mist multiplier)
wd.set_editor_property("EnvMPC", mpc_env)
wd.set_editor_property("SunLight", dir_light)
wd.set_editor_property("SkyLight", sky_light)
wd.set_editor_property("HeightFog", height_fog)
wd.set_editor_property("VolCloud", vol_cloud)
wd.set_editor_property("WindAudio", wind_snd)
wd.set_editor_property("ForestAudio", for_snd)
wd.set_editor_property("WeatherState", 0)
wd.set_editor_property("Cloud", 0.35)
wd.set_editor_property("Wetness", 0.08)
wd.set_editor_property("FogMul", 1.20)

wbm = next((a for a in unreal.EditorLevelLibrary.get_all_level_actors() if a.get_actor_label() == "Landscape_WaterBrushManager"), None)
if wbm and "DL_Terrain" in dl_map:
    dle.add_actor_to_data_layer(wbm, dl_map["DL_Terrain"])

saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {
    "pcg_graphs": 9,
    "pcg_volumes": len(pcg_vols),
    "mi_night_sky": bool(mi_night_sky),
    "wbm_matched": bool(wbm),
    "saved": saved,
}
