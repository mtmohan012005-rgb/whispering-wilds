"""Build 9 Kolli Hills PCG biome graphs (distance-culled for Intel UHD), populate 15 PCGVolumes, and wire Sky & Eastern Ghats Weather."""

import unreal

MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_KolliHills"
PCG_DIR = "/Game/TheWhisperingWilds/World/KolliHills/PCG"
KHL_MESH = "/Game/TheWhisperingWilds/World/KolliHills/Meshes"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
AUD_UE = "/Game/TheWhisperingWilds/World/KolliHills/Audio"
ENV_UE = "/Game/TheWhisperingWilds/World/Environment"

eal = unreal.EditorAssetLibrary
lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
eal.make_directory(PCG_DIR)

world = unreal.EditorLevelLibrary.get_editor_world()
if not world or "L_TN_KolliHills" not in world.get_path_name():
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


# Clean previous PCGVolumes / global sky & weather actors idempotently
PREFIXES = (
    "PCG_KHL_", "Env_DayNight", "Env_Weather", "Env_WeatherFX_KHL",
    "SM_WG_NightSkyDome", "MoonDirectionalLight", "PPV_KolliHills_",
    "Amb_KHL_WindGlobal", "Amb_KHL_ForestGlobal", "WorldMapController",
)
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    if a.get_actor_label().startswith(PREFIXES):
        unreal.EditorLevelLibrary.destroy_actor(a)


# =========================================================================
# 1. BUILD 9 BIOME-SEGREGATED KOLLI HILLS PCG GRAPHS (Elevation, Exclusion, Slope)
# =========================================================================
def build_khl_pcg(src_template, dest_name, min_z, max_z, ppsm, entries_cfg, steep_only=False):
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

    # For RockyRidges escarpment outcrops, wire NormalToDensity -> DensityFilter so outcrops cluster on steep cliff walls
    if steep_only and "PCGDifferenceSettings" in node_map and "PCGAttributeNoiseSettings" in node_map and "PCGNormalToDensitySettings" not in node_map:
        diff_node = node_map["PCGDifferenceSettings"]
        noise_node = node_map["PCGAttributeNoiseSettings"]
        n2d_node, n2d_set = graph.add_node_of_type(unreal.PCGNormalToDensitySettings)
        df_node, df_set = graph.add_node_of_type(unreal.PCGDensityFilterSettings)
        n2d_set.set_editor_property("normal", unreal.Vector(0.0, 0.0, 1.0))
        n2d_set.set_editor_property("offset", 0.0)
        n2d_set.set_editor_property("strength", 1.0)
        # Keep cliff escarpment slopes (cos(theta) <= 0.90 -> slopes >= ~25.8 deg on 30m DEM)
        df_set.set_editor_property("lower_bound", 0.0)
        df_set.set_editor_property("upper_bound", 0.90)
        graph.remove_edge(diff_node, unreal.Name("Out"), noise_node, unreal.Name("In"))
        graph.add_edge(diff_node, unreal.Name("Out"), n2d_node, unreal.Name("In"))
        graph.add_edge(n2d_node, unreal.Name("Out"), df_node, unreal.Name("In"))
        graph.add_edge(df_node, unreal.Name("Out"), noise_node, unreal.Name("In"))

    eal.save_loaded_asset(graph, False)
    return graph


pcg_dry_scrub = build_khl_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KHL_LowerDryScrub",
    51000.0, 93500.0, 0.0052,
    [
        (f"{KHL_MESH}/SM_KHL_DryScrub_A", 140, 6500, 10500, False),
        (f"{KHL_MESH}/SM_KHL_DryDeciduous_A", 42, 20000, 34000, True),
        (f"{KHL_MESH}/SM_KHL_EasternGhatsCliff_A", 25, 14000, 24000, True),
    ],
)

pcg_deciduous = build_khl_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_KHL_DeciduousForest",
    88000.0, 118500.0, 0.0019,
    [
        (f"{KHL_MESH}/SM_KHL_DryDeciduous_A", 130, 22000, 36000, True),
        (f"{ANM_MESH}/SM_ANM_DeciduousTree_A", 65, 22000, 36000, True),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 45, 14000, 24000, False),
        (f"{WG_MESH}/SM_WG_DeadwoodSnag_A", 14, 14000, 22000, False),
    ],
)

pcg_evergreen = build_khl_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_KHL_EvergreenRavine",
    101500.0, 125500.0, 0.0020,
    [
        (f"{ANM_MESH}/SM_ANM_RainforestGiant_A", 110, 22000, 36000, True),
        (f"{KHL_MESH}/SM_KHL_JackfruitTree_A", 55, 22000, 35000, True),
        (f"{ANM_MESH}/SM_ANM_PalmUndergrowth_A", 85, 6500, 11000, False),
        (f"{WG_MESH}/SM_WG_Fern_A", 60, 6000, 9500, False),
    ],
)

pcg_shola = build_khl_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_KHL_UpperShola",
    118500.0, 134000.0, 0.0021,
    [
        (f"{WG_MESH}/SM_WG_SholaTree_A", 105, 22000, 35000, True),
        (f"{WG_MESH}/SM_WG_SholaTree_B", 85, 22000, 35000, True),
        (f"{WG_MESH}/SM_WG_Fern_A", 65, 6000, 9500, False),
        (f"{WG_MESH}/SM_WG_FallenLog_A", 15, 7500, 12500, True),
    ],
)

pcg_grass = build_khl_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KHL_MountainGrass",
    121500.0, 134500.0, 0.0055,
    [
        (f"{WG_MESH}/SM_WG_GrassClump_A", 150, 6500, 11500, False),
        (f"{KHL_MESH}/SM_KHL_EasternGhatsCliff_A", 35, 15000, 25000, True),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 42, 10000, 17500, True),
    ],
)

pcg_coffee = build_khl_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KHL_CoffeeShade",
    104000.0, 122500.0, 0.0046,
    [
        (f"{KHL_MESH}/SM_KHL_CoffeeBush_A", 165, 11000, 18500, False),
        (f"{KHL_MESH}/SM_KHL_DryDeciduous_A", 42, 22000, 36000, True),
        (f"{ANM_MESH}/SM_ANM_DeciduousTree_A", 28, 22000, 36000, True),
    ],
)

pcg_agri = build_khl_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KHL_AgriJackfruit",
    97200.0, 115500.0, 0.0038,
    [
        (f"{KHL_MESH}/SM_KHL_JackfruitTree_A", 75, 22000, 36000, True),
        (f"{KHL_MESH}/SM_KHL_CropPlot_A", 145, 10500, 17500, False),
        (f"{KHL_MESH}/SM_KHL_CoffeeBush_A", 35, 10500, 17000, False),
    ],
)

pcg_rock = build_khl_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_Forest", "PCG_KHL_RockyRidges",
    51000.0, 129000.0, 0.0028,
    [
        (f"{KHL_MESH}/SM_KHL_EasternGhatsCliff_A", 115, 18000, 30000, True),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 75, 12000, 20000, True),
        (f"{KHL_MESH}/SM_KHL_DryScrub_A", 40, 6500, 10500, False),
    ],
    steep_only=True,
)

pcg_river = build_khl_pcg(
    "/Game/TheWhisperingWilds/World/Vegetation/PCG_Nilgiris_GroundCover", "PCG_KHL_Riverbank",
    64000.0, 118500.0, 0.0068,
    [
        (f"{ANM_MESH}/SM_ANM_RiverReed_A", 145, 7000, 11500, False),
        (f"{ANM_MESH}/SM_ANM_RiverBoulder_A", 80, 10000, 17500, True),
        (f"{ANM_MESH}/SM_ANM_BambooClump_A", 38, 14000, 24000, False),
        (f"{WG_MESH}/SM_WG_Fern_A", 55, 6000, 9500, False),
    ],
)

pcg_volumes_cfg = [
    ("PCG_KHL_WestFoothill_Scrub", pcg_dry_scrub, -348000.0, 68000.0, 130000.0, 145000.0, 65000.0),
    ("PCG_KHL_WestEscarpment_Cliffs", pcg_rock, -320000.0, 35000.0, 140000.0, 190000.0, 75000.0),
    ("PCG_KHL_Gorge_Cliffs", pcg_rock, -335000.0, -265000.0, 135000.0, 145000.0, 75000.0),
    ("PCG_KHL_GorgePool_Riparian", pcg_river, -360000.0, -280000.0, 115000.0, 120000.0, 60000.0),
    ("PCG_KHL_NW_GorgeEvergreen", pcg_evergreen, -245000.0, -195000.0, 160000.0, 160000.0, 55000.0),
    ("PCG_KHL_MidSlope_Deciduous", pcg_deciduous, -215000.0, 95000.0, 165000.0, 155000.0, 55000.0),
    ("PCG_KHL_SW_ElephantCorridor", pcg_deciduous, -235000.0, 185000.0, 155000.0, 155000.0, 55000.0),
    ("PCG_KHL_Malaiyoor_Orchards", pcg_agri, -45000.0, 28000.0, 160000.0, 160000.0, 52000.0),
    ("PCG_KHL_Central_SacredGrove", pcg_evergreen, 15000.0, -120000.0, 165000.0, 165000.0, 55000.0),
    ("PCG_KHL_Solakkadu_Coffee", pcg_coffee, 161600.0, -212800.0, 155000.0, 155000.0, 55000.0),
    ("PCG_KHL_Vellaiyoor_AgriPlots", pcg_agri, 285000.0, -15000.0, 145000.0, 150000.0, 55000.0),
    ("PCG_KHL_CheckDam_Riparian", pcg_river, 345600.0, -57600.0, 120000.0, 120000.0, 55000.0),
    ("PCG_KHL_South_UpperShola", pcg_shola, -125000.0, 225000.0, 165000.0, 150000.0, 60000.0),
    ("PCG_KHL_NE_SholaPocket", pcg_shola, 80000.0, -305000.0, 145000.0, 130000.0, 55000.0),
    ("PCG_KHL_Seekupara_GrassCrest", pcg_grass, -150400.0, 255000.0, 150000.0, 145000.0, 65000.0),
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
# 2. SKY, NIGHT DOME, MOONLIGHT, PPV, EASTERN GHATS WEATHER PROFILE & AUDIO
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
    dlc.set_editor_property("cloud_shadow_strength", 0.65)
    dlc.set_editor_property("intensity", 8.5)
    dir_light.set_actor_rotation(unreal.Rotator(pitch=-38.0, yaw=-48.0, roll=0.0), True)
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
    vcc.set_editor_property("layer_bottom_altitude", 3.0)
    vcc.set_editor_property("layer_height", 5.5)
    vcc.set_editor_property("tracing_start_max_distance", 320.0)
    vol_cloud.set_editor_property("is_spatially_loaded", False)
    tag_dls(vol_cloud, ["DL_Sky"])

if height_fog:
    hfc = height_fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    height_fog.set_actor_location(unreal.Vector(0.0, 0.0, 42000.0), False, True)
    hfc.set_editor_property("fog_density", 0.0014)
    hfc.set_editor_property("fog_height_falloff", 0.042)
    hfc.set_editor_property("start_distance", 8500.0)
    hfc.set_editor_property("second_fog_data", unreal.ExponentialHeightFogData(fog_density=0.0007, fog_height_falloff=0.030, fog_height_offset=65000.0))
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
dome = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0.0, 0.0, 108000.0))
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

ppv = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PostProcessVolume, unreal.Vector(0.0, 0.0, 108000.0))
ppv.set_actor_label("PPV_KolliHills_Exposure")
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

snd_wind = unreal.load_asset(f"{AUD_UE}/Amb_KHL_GhatWindVillage")
snd_forest = unreal.load_asset(f"{AUD_UE}/Amb_KHL_EasternGhatsForest")

wind_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(0.0, 0.0, 140000.0))
wind_snd.set_actor_label("Amb_KHL_WindGlobal")
wind_snd.set_editor_property("is_spatially_loaded", False)
wind_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_wind)
tag_dls(wind_snd, ["DL_Sky"])

for_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(-68800.0, 36800.0, 110000.0))
for_snd.set_actor_label("Amb_KHL_ForestGlobal")
for_snd.set_editor_property("is_spatially_loaded", False)
for_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_forest)
tag_dls(for_snd, ["DL_Sky"])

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
wfx.set_actor_label("Env_WeatherFX_KHL")
wfx.set_editor_property("is_spatially_loaded", False)
wfx.set_editor_property("WeatherDirectorRef", wd)
wfx.set_editor_property("EnvMPC", mpc_env)
tag_dls(wfx, ["DL_Sky"])

wmc = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.load_asset("/Game/TheWhisperingWilds/UI/BP_WorldMapController").generated_class(), unreal.Vector(0.0, 0.0, 160000.0))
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
wd.set_editor_property("FogMul", 1.25)

wbm = next((a for a in unreal.EditorLevelLibrary.get_all_level_actors() if a.get_actor_label() == "Landscape_WaterBrushManager"), None)
if wbm and "DL_Terrain" in dl_map:
    dle.add_actor_to_data_layer(wbm, dl_map["DL_Terrain"])

# Note: PCG generation runs asynchronously over editor ticks; caller waits/verifies ISM counts before saving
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
