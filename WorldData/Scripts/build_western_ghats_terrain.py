"""Create Stage 5A map L_TN_WesternGhats, import 20.16 km Copernicus DEM, setup regional Data Layers and sky."""

import os
import json
import unreal

eal = unreal.EditorAssetLibrary
at = unreal.AssetToolsHelpers.get_asset_tools()
lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
rl = unreal.RenderingLibrary
ml = unreal.MaterialLibrary

PACKED_PNG = r"D:\TheWhisperingWilds\WorldData\Derived\WesternGhats_20km_2017x2017_packed_rgba.png"
HEIGHT_TEX_UE = "/Game/TheWhisperingWilds/World/Terrain/T_WesternGhats_HeightPacked"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats"
TEMPLATE_UE = "/Engine/Maps/Templates/OpenWorld"
MI_LANDSCAPE_UE = "/Game/TheWhisperingWilds/World/Terrain/MI_TN_WesternGhats_Landscape"
M_DECODE_UE = "/Game/TheWhisperingWilds/World/Terrain/M_HeightmapDecodeToRT"
DL_DIR = "/Game/TheWhisperingWilds/World/DataLayers"

# Verified DEM constants from WesternGhats_20km_2017x2017_metadata.json
LS_LOC = unreal.Vector(-1008000.0, -1008000.0, 151240.7)
LS_SCALE = unreal.Vector(1000.0, 1000.0, 437.7353)

# Step 1: Import T_WesternGhats_HeightPacked
tex_pack = unreal.load_asset(HEIGHT_TEX_UE)
if not tex_pack:
    task = unreal.AssetImportTask()
    task.filename = PACKED_PNG
    task.destination_path = "/Game/TheWhisperingWilds/World/Terrain"
    task.destination_name = "T_WesternGhats_HeightPacked"
    task.replace_existing = True
    task.automated = True
    task.save = False
    at.import_asset_tasks([task])
    tex_pack = unreal.load_asset(HEIGHT_TEX_UE)

tex_pack.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_VECTOR_DISPLACEMENTMAP)
tex_pack.set_editor_property("srgb", False)
tex_pack.set_editor_property("filter", unreal.TextureFilter.TF_NEAREST)
tex_pack.set_editor_property("mip_gen_settings", unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)
eal.save_loaded_asset(tex_pack, False)

# Step 2: Ensure 7 functional + 4 new Stage 5A regional DataLayerAssets
dl_names = [
    "DL_Terrain", "DL_Sky", "DL_Water", "DL_Vegetation",
    "DL_RoadsSettlements", "DL_Audio", "DL_Navigation",
    "DL_Region_OotyDoddabetta", "DL_Region_CoonoorGhat",
    "DL_Region_AvalancheValleys", "DL_Region_MudumalaiShola",
]
dl_assets = {}
dl_factory = unreal.DataLayerFactory()
for name in dl_names:
    p = f"{DL_DIR}/{name}"
    if eal.does_asset_exist(p):
        da = unreal.load_asset(p)
    else:
        da = at.create_asset(name, DL_DIR, unreal.DataLayerAsset, dl_factory)
        da.set_editor_property("data_layer_type", unreal.DataLayerType.RUNTIME)
        eal.save_loaded_asset(da, False)
    dl_assets[name] = da

# Step 3: Open existing or create fresh L_TN_WesternGhats from /Engine/Maps/Templates/OpenWorld
if eal.does_asset_exist(MAP_UE):
    w_cur = unreal.EditorLevelLibrary.get_editor_world()
    if not w_cur or "L_TN_WesternGhats" not in w_cur.get_path_name():
        lsys.load_level(MAP_UE)
else:
    ok_new = lsys.new_level_from_template(MAP_UE, TEMPLATE_UE)
    if not ok_new:
        raise RuntimeError(f"Failed creating level {MAP_UE} from {TEMPLATE_UE}")

world = unreal.EditorLevelLibrary.get_editor_world()

# Step 4: Register all 11 DataLayerInstances in L_TN_WesternGhats (Activated by default at runtime)
existing_instances = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}
dl_instances = {}
for name, da in dl_assets.items():
    if name in existing_instances:
        dli = existing_instances[name]
    else:
        params = unreal.DataLayerCreationParameters()
        params.data_layer_asset = da
        dli = dle.create_data_layer_instance(params)
    dle.set_data_layer_initial_runtime_state(dli, unreal.DataLayerRuntimeState.ACTIVATED)
    dle.set_data_layer_is_loaded_in_editor(dli, True, True)
    dl_instances[name] = dli

# Step 5: Remove starter template floor/mesh artifacts if any
removed = []
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    lbl = a.get_actor_label()
    cls = a.get_class().get_name()
    if cls == "StaticMeshActor" and ("Floor" in lbl or "SM_" in lbl or "Cube" in lbl or "Template" in lbl):
        unreal.EditorLevelLibrary.destroy_actor(a)
        removed.append(lbl)

# Step 6: Configure Landscape transform, decode heightmap, assign MI_TN_WesternGhats_Landscape
mi_ls = unreal.load_asset(MI_LANDSCAPE_UE)
m_dec = unreal.load_asset(M_DECODE_UE)

landscapes = [a for a in unreal.EditorLevelLibrary.get_all_level_actors() if a.get_class().get_name() == "Landscape"]
if not landscapes:
    raise RuntimeError("No Landscape found in OpenWorld template")
ls = landscapes[0]
# Decode packed heightmap if landscape is still flat/template scale
ok_hm = True
cur_scale = ls.get_actor_scale3d()
if abs(cur_scale.x - LS_SCALE.x) > 1.0 or abs(ls.get_actor_location().x - LS_LOC.x) > 10.0:
    ls.set_actor_location(LS_LOC, False, True)
    ls.set_actor_scale3d(LS_SCALE)
    ls.set_editor_property("landscape_material", mi_ls)
    rt = rl.create_render_target2d(world, 2017, 2017, unreal.TextureRenderTargetFormat.RTF_RGBA8)
    dmi = ml.create_dynamic_material_instance(world, m_dec)
    dmi.set_texture_parameter_value("HeightTex", tex_pack)
    rl.draw_material_to_render_target(world, rt, dmi)
    ok_hm = ls.landscape_import_heightmap_from_render_target(rt, False)
    rl.release_render_target2d(rt)
else:
    ls.set_editor_property("landscape_material", mi_ls)

# Update all LandscapeStreamingProxy actors to match material and DL_Terrain
dle.add_actor_to_data_layer(ls, dl_instances["DL_Terrain"])
proxies = [a for a in unreal.EditorLevelLibrary.get_all_level_actors() if a.get_class().get_name() == "LandscapeStreamingProxy"]
p0_loc = None
p7_loc = None
for p in proxies:
    p.set_editor_property("landscape_material", mi_ls)
    dle.add_actor_to_data_layer(p, dl_instances["DL_Terrain"])
    if p.get_actor_label().endswith("_0_0_0"):
        p0_loc = str(p.get_actor_location())
    elif p.get_actor_label().endswith("_7_7_0"):
        p7_loc = str(p.get_actor_location())

# Step 7: Wire existing template Sky/Light/Fog/Clouds + add DayNight/Weather/PPV/PlayerStart
def find_first(cls_name):
    for a in unreal.EditorLevelLibrary.get_all_level_actors():
        if a.get_class().get_name() == cls_name:
            return a
    return None

dir_light = find_first("DirectionalLight")
sky_light = find_first("SkyLight")
sky_atm = find_first("SkyAtmosphere")
vol_cloud = find_first("VolumetricCloud")
height_fog = find_first("ExponentialHeightFog")
player_start = find_first("PlayerStart")

for a in [dir_light, sky_light, sky_atm, vol_cloud, height_fog]:
    if a:
        dle.add_actor_to_data_layer(a, dl_instances["DL_Sky"])

if dir_light:
    dlc = dir_light.get_component_by_class(unreal.DirectionalLightComponent)
    dlc.set_editor_property("atmosphere_sun_light", True)
    dlc.set_editor_property("dynamic_shadow_distance_movable_light", 45000.0)
    dlc.set_editor_property("dynamic_shadow_cascades", 4)
    dlc.set_editor_property("cast_cloud_shadows", True)
    dlc.set_editor_property("cloud_shadow_strength", 0.65)
    dlc.set_editor_property("intensity", 8.5)
    dir_light.set_actor_rotation(unreal.Rotator(pitch=-38.0, yaw=-52.0, roll=0.0), True)

if sky_light:
    slc = sky_light.get_component_by_class(unreal.SkyLightComponent)
    slc.set_editor_property("real_time_capture", True)
    slc.set_editor_property("intensity", 1.15)

if vol_cloud:
    mi_cloud = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/MI_TN_VolumetricClouds")
    vcc = vol_cloud.get_component_by_class(unreal.VolumetricCloudComponent)
    if mi_cloud:
        vcc.set_editor_property("material", mi_cloud)
    vcc.set_editor_property("layer_bottom_altitude", 3.2)
    vcc.set_editor_property("layer_height", 6.0)
    vcc.set_editor_property("tracing_start_max_distance", 350.0)

if height_fog:
    hfc = height_fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    height_fog.set_actor_location(unreal.Vector(0.0, 0.0, 55000.0), False, True)
    hfc.set_editor_property("fog_density", 0.0018)
    hfc.set_editor_property("fog_height_falloff", 0.045)
    hfc.set_editor_property("start_distance", 8000.0)
    hfc.set_editor_property("second_fog_data", unreal.ExponentialHeightFogData(fog_density=0.0007, fog_height_falloff=0.03, fog_height_offset=95000.0))

# Expose PostProcessVolume unbound for balanced exposure across deep valleys & peaks
ppv = find_first("PostProcessVolume")
if not ppv:
    ppv = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PostProcessVolume, unreal.Vector(0.0, 0.0, 150000.0))
ppv.set_actor_label("PPV_WesternGhats_Exposure")
ppv.set_editor_property("unbound", True)
pps = ppv.get_editor_property("settings")
pps.set_editor_property("override_auto_exposure_bias", True)
pps.set_editor_property("auto_exposure_bias", 0.35)
ppv.set_editor_property("settings", pps)
dle.add_actor_to_data_layer(ppv, dl_instances["DL_Sky"])

# Spawn Ambient Sound drivers & BP_DayNightDirector + BP_WeatherDirector + BP_WorldMapController
def spawn_bp(asset_path, label, loc, dl_key):
    for a in unreal.EditorLevelLibrary.get_all_level_actors():
        if a.get_actor_label() == label:
            a.set_actor_location(loc, False, True)
            dle.add_actor_to_data_layer(a, dl_instances[dl_key])
            return a
    cls = unreal.load_asset(asset_path).generated_class()
    act = unreal.EditorLevelLibrary.spawn_actor_from_class(cls, loc)
    act.set_actor_label(label)
    dle.add_actor_to_data_layer(act, dl_instances[dl_key])
    return act

mpc_env = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/MPC_Environment")
amb_wind_cls = unreal.load_asset("/Game/TheWhisperingWilds/World/Audio/Ambience/Amb_GrasslandWindLoop_TEMP")
amb_for_cls = unreal.load_asset("/Game/TheWhisperingWilds/World/Audio/Ambience/Amb_ForestLoop_TEMP")

wind_snd = find_first("AmbientSound")
if not wind_snd:
    wind_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(0.0, 0.0, 195000.0))
wind_snd.set_actor_label("Amb_WG_MountainWind")
wind_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", amb_wind_cls)
dle.add_actor_to_data_layer(wind_snd, dl_instances["DL_Audio"])

for_snd = None
for a in unreal.EditorLevelLibrary.get_all_level_actors():
    if a.get_actor_label() == "Amb_WG_SholaForest":
        for_snd = a
        break
if not for_snd:
    for_snd = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(-229000.0, 647000.0, 173000.0))
    for_snd.set_actor_label("Amb_WG_SholaForest")
for_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", amb_for_cls)
dle.add_actor_to_data_layer(for_snd, dl_instances["DL_Audio"])

dn = spawn_bp("/Game/TheWhisperingWilds/World/Environment/BP_DayNightDirector", "Env_DayNight", unreal.Vector(0.0, 0.0, 220000.0), "DL_Sky")
wd = spawn_bp("/Game/TheWhisperingWilds/World/Environment/BP_WeatherDirector", "Env_Weather", unreal.Vector(0.0, 0.0, 220000.0), "DL_Sky")
wmc = spawn_bp("/Game/TheWhisperingWilds/UI/BP_WorldMapController", "WorldMapController", unreal.Vector(0.0, 0.0, 220000.0), "DL_Navigation")

# Assign hidden dummy cube mesh to CloudDMIHelper to silence MapCheck empty-mesh warning
cube_mesh = unreal.load_asset("/Engine/BasicShapes/Cube")
for smc in wd.get_components_by_class(unreal.StaticMeshComponent):
    if cube_mesh:
        smc.set_static_mesh(cube_mesh)
    smc.set_visibility(False)
    smc.set_hidden_in_game(True)
    smc.set_cast_shadow(False)
    smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)

dn.set_editor_property("EnvMPC", mpc_env)
dn.set_editor_property("SunLight", dir_light)
dn.set_editor_property("SkyLight", sky_light)
dn.set_editor_property("HeightFog", height_fog)
dn.set_editor_property("WeatherDirector", wd)
dn.set_editor_property("Hour", 9.5)
dn.set_editor_property("AutoAdvance", False)

wd.set_editor_property("EnvMPC", mpc_env)
wd.set_editor_property("SunLight", dir_light)
wd.set_editor_property("SkyLight", sky_light)
wd.set_editor_property("HeightFog", height_fog)
wd.set_editor_property("VolCloud", vol_cloud)
wd.set_editor_property("WindAudio", wind_snd)
wd.set_editor_property("ForestAudio", for_snd)
wd.set_editor_property("WeatherState", 0)

# Configure HLOD layer for L_TN_WesternGhats if needed and save current level
lsys.save_current_level()

# Step 8: Elevation Verification Line Traces across full 20.16 km Landscape
def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 350000.0), unreal.Vector(x, y, 0.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    if hit and hit.to_tuple()[0]:
        return round(hit.to_tuple()[4].z, 1)
    return None

# Put PlayerStart on ground at Ooty-Doddabetta Saddle (-110000, -129000)
z_hub = trace_z(-110000.0, -129000.0)
if player_start and z_hub is not None:
    player_start.set_actor_location(unreal.Vector(-110000.0, -129000.0, z_hub + 220.0), False, True)
    player_start.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=115.0, roll=0.0), True)
    lsys.save_current_level()

probes = {
    "DoddabettaPeak_expected_263301": trace_z(24000.0, -406000.0),
    "PykaraBasin_expected_213542": trace_z(-830000.0, -671000.0),
    "OotySaddleHub_expected_194388": z_hub,
    "AvalancheValley_expected_172507": trace_z(-229000.0, 647000.0),
    "CoonoorCliffRim_expected_199627": trace_z(489000.0, 562000.0),
    "KallarPlungePool_expected_83075": trace_z(648000.0, 841000.0),
    "NW_Corner": trace_z(-990000.0, -990000.0),
    "NE_Corner": trace_z(990000.0, -990000.0),
    "SW_Corner": trace_z(-990000.0, 990000.0),
    "SE_Corner": trace_z(990000.0, 990000.0),
}

saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {
    "map": world.get_path_name(),
    "ok_heightmap": ok_hm,
    "removed_template": removed,
    "num_proxies": len(proxies),
    "p0_loc": p0_loc,
    "p7_loc": p7_loc,
    "dl_count": len(dl_instances),
    "probes_cm": probes,
    "saved": saved,
}
