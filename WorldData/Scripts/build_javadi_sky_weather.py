"""Stage 5F Checkpoint 6: Wire shared sky, day/night, weather, Niagara WeatherFX, moon,
night sky dome, exposure PPV, global weather audio refs, and WorldMapController inside
L_TN_JavadiHills.

STRICTLY preserves C3B optimized VolumetricCloud (MI_TN_VolumetricClouds, 3.2/5.5/340.0 km),
all 306 existing C2-C5 actors, all 225,730 PCG instances, and zero shared material edits!
"""
import unreal

ENV_UE = "/Game/TheWhisperingWilds/World/Environment"
JVD_AUD = "/Game/TheWhisperingWilds/World/JavadiHills/Audio"
UI_UE = "/Game/TheWhisperingWilds/UI"

CLEAN_PREFIXES = (
    "Env_DayNight",
    "Env_Weather",
    "Env_WeatherFX_JVD",
    "MoonDirectionalLight",
    "SM_WG_NightSkyDome",
    "PPV_Javadi_",
    "Amb_JVD_WindGlobal",
    "Amb_JVD_ForestGlobal",
    "WorldMapController",
)


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_JavadiHills", f"Open L_TN_JavadiHills first: {world}"
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary

    # Load existing sky/director actors only (no need to pin all 306!)
    descs = wpb.get_actor_descs()
    sky_guids = [
        d.guid for d in descs
        if any(k in str(d.label) for k in ("DirectionalLight", "SkyLight", "VolumetricCloud", "ExponentialHeightFog", "SkyAtmosphere", "Env_", "Moon", "NightSky", "PPV_", "WorldMapController", "Amb_JVD_WindGlobal", "Amb_JVD_ForestGlobal"))
    ]
    if sky_guids:
        wpb.load_actors(sky_guids)

    dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}

    def tag_dls(actor, names):
        for nm in names:
            if nm in dl_map:
                dle.add_actor_to_data_layer(actor, dl_map[nm])

    def find_first(cls_name):
        for a in eas.get_all_level_actors():
            if a.get_class().get_name() == cls_name:
                return a
        return None

    # Clean only prior C6 actors on rerun
    removed = 0
    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith(CLEAN_PREFIXES):
            eas.destroy_actor(a)
            removed += 1

    dir_light = find_first("DirectionalLight")
    sky_light = find_first("SkyLight")
    vol_cloud = find_first("VolumetricCloud")
    height_fog = find_first("ExponentialHeightFog")
    assert dir_light and sky_light and vol_cloud and height_fog, "Missing core sky actor(s) in L_TN_JavadiHills!"

    # Sun DirectionalLight
    dlc = dir_light.get_component_by_class(unreal.DirectionalLightComponent)
    dlc.set_editor_property("atmosphere_sun_light", True)
    dlc.set_editor_property("atmosphere_sun_light_index", 0)
    dlc.set_editor_property("forward_shading_priority", 1)
    dlc.set_editor_property("dynamic_shadow_distance_movable_light", 46000.0)
    dlc.set_editor_property("dynamic_shadow_cascades", 4)
    dlc.set_editor_property("cast_cloud_shadows", True)
    dlc.set_editor_property("cloud_shadow_strength", 0.60)
    dlc.set_editor_property("intensity", 8.5)
    dir_light.set_actor_rotation(unreal.Rotator(pitch=-38.0, yaw=-40.0, roll=0.0), True)
    dir_light.set_editor_property("is_spatially_loaded", False)
    tag_dls(dir_light, ["DL_Sky"])

    # SkyLight
    slc = sky_light.get_component_by_class(unreal.SkyLightComponent)
    slc.set_editor_property("real_time_capture", True)
    slc.set_editor_property("intensity", 1.15)
    sky_light.set_editor_property("is_spatially_loaded", False)
    tag_dls(sky_light, ["DL_Sky"])

    # VolumetricCloud: STRICTLY preserve C3B optimized MI_TN_VolumetricClouds & 3.2/5.5/340.0 km!
    mi_cloud = eal.load_asset(f"{ENV_UE}/MI_TN_VolumetricClouds")
    vcc = vol_cloud.get_component_by_class(unreal.VolumetricCloudComponent)
    assert mi_cloud, "Missing MI_TN_VolumetricClouds!"
    vcc.set_editor_property("material", mi_cloud)
    vcc.set_editor_property("layer_bottom_altitude", 3.2)
    vcc.set_editor_property("layer_height", 5.5)
    vcc.set_editor_property("tracing_start_max_distance", 340.0)
    vol_cloud.set_editor_property("is_spatially_loaded", False)
    tag_dls(vol_cloud, ["DL_Sky"])

    # ExponentialHeightFog (Javadi valley mist & dry-hill clarity)
    hfc = height_fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    height_fog.set_actor_location(unreal.Vector(0.0, 0.0, 22000.0), False, True)
    hfc.set_editor_property("fog_density", 0.0011)
    hfc.set_editor_property("fog_height_falloff", 0.036)
    hfc.set_editor_property("start_distance", 9500.0)
    hfc.set_editor_property("second_fog_data", unreal.ExponentialHeightFogData(fog_density=0.0005, fog_height_falloff=0.024, fog_height_offset=48000.0))
    height_fog.set_editor_property("is_spatially_loaded", False)
    tag_dls(height_fog, ["DL_Sky"])

    # MoonDirectionalLight (sun index 1)
    moon = eas.spawn_actor_from_class(unreal.DirectionalLight, unreal.Vector(0.0, 0.0, 180000.0))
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

    # Starry NightSkyDome
    sm_sphere = eal.load_asset("/Engine/BasicShapes/Sphere")
    mi_night_sky = eal.load_asset(f"{ENV_UE}/M_SkyStars")
    dome = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0.0, 0.0, 68000.0))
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

    # Exposure & Night/Rain PostProcessVolume
    ppv = eas.spawn_actor_from_class(unreal.PostProcessVolume, unreal.Vector(0.0, 0.0, 68000.0))
    ppv.set_actor_label("PPV_Javadi_Exposure")
    ppv.set_editor_property("unbound", True)
    ppv.set_editor_property("is_spatially_loaded", False)
    pps = ppv.get_editor_property("settings")
    m_night = eal.load_asset(f"{ENV_UE}/M_PP_NightGrade")
    m_rain = eal.load_asset(f"{ENV_UE}/M_PP_Rain")
    wbs = [unreal.WeightedBlendable(weight=1.0, object=m) for m in (m_night, m_rain) if m]
    if wbs:
        pps.set_editor_property("weighted_blendables", unreal.WeightedBlendables(array=wbs))
    pps.set_editor_property("override_auto_exposure_bias", True)
    pps.set_editor_property("auto_exposure_bias", 0.22)
    ppv.set_editor_property("settings", pps)
    tag_dls(ppv, ["DL_Sky"])

    # Global weather audio hooks (reusing Javadi C5 SoundWaves; zero duplicate audio manager)
    snd_wind = eal.load_asset(f"{JVD_AUD}/Amb_JVD_AgriMeadow")
    snd_forest = eal.load_asset(f"{JVD_AUD}/Amb_JVD_DryForestBirds")
    wind_snd = eas.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(0.0, 0.0, 120000.0))
    wind_snd.set_actor_label("Amb_JVD_WindGlobal")
    wind_snd.set_editor_property("is_spatially_loaded", False)
    wind_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_wind)
    wind_snd.get_component_by_class(unreal.AudioComponent).set_volume_multiplier(0.28)
    tag_dls(wind_snd, ["DL_Sky"])

    for_snd = eas.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(315436.0, -513608.0, 74000.0))
    for_snd.set_actor_label("Amb_JVD_ForestGlobal")
    for_snd.set_editor_property("is_spatially_loaded", False)
    for_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", snd_forest)
    for_snd.get_component_by_class(unreal.AudioComponent).set_volume_multiplier(0.32)
    tag_dls(for_snd, ["DL_Sky"])

    # Shared global directors: BP_DayNightDirector, BP_WeatherDirector, BP_WG_WeatherFX, BP_WorldMapController
    mpc_env = eal.load_asset(f"{ENV_UE}/MPC_Environment")
    dn = eas.spawn_actor_from_class(eal.load_asset(f"{ENV_UE}/BP_DayNightDirector").generated_class(), unreal.Vector(0.0, 0.0, 140000.0))
    dn.set_actor_label("Env_DayNight")
    dn.set_editor_property("is_spatially_loaded", False)
    tag_dls(dn, ["DL_Sky"])

    wd = eas.spawn_actor_from_class(eal.load_asset(f"{ENV_UE}/BP_WeatherDirector").generated_class(), unreal.Vector(0.0, 0.0, 140000.0))
    wd.set_actor_label("Env_Weather")
    wd.set_editor_property("is_spatially_loaded", False)
    tag_dls(wd, ["DL_Sky"])

    cube_mesh = eal.load_asset("/Engine/BasicShapes/Cube")
    for smc in wd.get_components_by_class(unreal.StaticMeshComponent):
        if cube_mesh:
            smc.set_static_mesh(cube_mesh)
        smc.set_visibility(False)
        smc.set_hidden_in_game(True)
        smc.set_cast_shadow(False)
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)

    wfx = eas.spawn_actor_from_class(eal.load_asset(f"{ENV_UE}/BP_WG_WeatherFX").generated_class(), unreal.Vector(0.0, 0.0, 140000.0))
    wfx.set_actor_label("Env_WeatherFX_JVD")
    wfx.set_editor_property("is_spatially_loaded", False)
    wfx.set_editor_property("WeatherDirectorRef", wd)
    wfx.set_editor_property("EnvMPC", mpc_env)
    tag_dls(wfx, ["DL_Sky"])

    wmc = eas.spawn_actor_from_class(eal.load_asset(f"{UI_UE}/BP_WorldMapController").generated_class(), unreal.Vector(0.0, 0.0, 140000.0))
    wmc.set_actor_label("WorldMapController")
    wmc.set_editor_property("is_spatially_loaded", False)
    tag_dls(wmc, ["DL_Navigation"])

    # Wire DayNightDirector & WeatherDirector properties (Northeast Monsoon / dry plateau defaults)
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
    wd.set_editor_property("Cloud", 0.28)
    wd.set_editor_property("Wetness", 0.04)
    wd.set_editor_property("FogMul", 1.10)

    dirty_m = list(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages())
    ok = unreal.EditorLoadingAndSavingUtils.save_packages(dirty_m, False) if dirty_m else True

    return {
        "removed": removed,
        "saved_map_pkgs": len(dirty_m),
        "saved_ok": bool(ok),
        "cloud_mat": vcc.get_editor_property("material").get_name(),
        "cloud_bottom": round(float(vcc.get_editor_property("layer_bottom_altitude")), 2),
        "cloud_height": round(float(vcc.get_editor_property("layer_height")), 2),
        "cloud_trace": round(float(vcc.get_editor_property("tracing_start_max_distance")), 2),
        "m_sky_stars": bool(mi_night_sky),
        "m_pp_night": bool(m_night),
        "m_pp_rain": bool(m_rain),
        "dirty_maps_after": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content_after": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }


if __name__ == "__main__":
    result = main()
