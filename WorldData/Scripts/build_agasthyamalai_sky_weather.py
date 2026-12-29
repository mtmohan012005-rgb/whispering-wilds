"""Stage 5H C5: Wire shared Day/Night, Dynamic Weather, Niagara WeatherFX, Moon,
NightSkyDome, Exposure PPV, Global Rainforest/Wind Audio, and WorldMapController
inside L_TN_Agasthyamalai.

Strictly reuses existing shared Blueprints & materials (ZERO duplicate controllers,
ZERO edits to M_WG_Landscape or MI_TN_VolumetricClouds 3.2/5.5/340.0 km!).
Uses explicit Rotator(roll=..., pitch=..., yaw=...) keyword args everywhere.
"""
import unreal

ENV_UE = "/Game/TheWhisperingWilds/World/Environment"
ANM_AUD = "/Game/TheWhisperingWilds/World/Anamalai/Audio"
UI_UE = "/Game/TheWhisperingWilds/UI"

CLEAN_PREFIXES = (
    "Env_DayNight",
    "Env_Weather",
    "Env_WeatherFX_AGY",
    "MoonDirectionalLight",
    "SM_WG_NightSkyDome",
    "PPV_Agasthyamalai_",
    "Amb_AGY_WindGlobal",
    "Amb_AGY_ForestGlobal",
    "WorldMapController",
)


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_Agasthyamalai", f"Wrong world: {world}"
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary

    sky_guids = [
        d.guid for d in wpb.get_actor_descs()
        if any(k in str(d.label) for k in ("DirectionalLight", "SkyLight", "VolumetricCloud", "ExponentialHeightFog", "SkyAtmosphere", "Env_", "Moon", "NightSky", "PPV_", "WorldMapController", "Amb_AGY_WindGlobal", "Amb_AGY_ForestGlobal"))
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

    removed = 0
    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith(CLEAN_PREFIXES):
            eas.destroy_actor(a)
            removed += 1

    dir_light = find_first("DirectionalLight")
    sky_light = find_first("SkyLight")
    vol_cloud = find_first("VolumetricCloud")
    height_fog = find_first("ExponentialHeightFog")
    assert dir_light and sky_light and vol_cloud and height_fog, "Missing core sky actor(s)!"

    dlc = dir_light.get_component_by_class(unreal.DirectionalLightComponent)
    dlc.set_editor_property("atmosphere_sun_light", True)
    dlc.set_editor_property("atmosphere_sun_light_index", 0)
    dlc.set_editor_property("forward_shading_priority", 1)
    dlc.set_editor_property("dynamic_shadow_distance_movable_light", 46000.0)
    dlc.set_editor_property("dynamic_shadow_cascades", 4)
    dlc.set_editor_property("cast_cloud_shadows", True)
    dlc.set_editor_property("cloud_shadow_strength", 0.52)
    dlc.set_editor_property("cloud_shadow_map_resolution_scale", 0.5)
    dlc.set_editor_property("cloud_shadow_ray_sample_count_scale", 0.35)
    dlc.set_editor_property("cloud_shadow_extent", 60.0)
    dlc.set_editor_property("intensity", 8.8)
    dir_light.set_actor_rotation(unreal.Rotator(roll=0.0, pitch=-36.0, yaw=-42.0), True)
    dir_light.set_editor_property("is_spatially_loaded", False)
    tag_dls(dir_light, ["DL_Sky"])

    slc = sky_light.get_component_by_class(unreal.SkyLightComponent)
    slc.set_editor_property("real_time_capture", True)
    slc.set_editor_property("intensity", 1.22)
    sky_light.set_editor_property("is_spatially_loaded", False)
    tag_dls(sky_light, ["DL_Sky"])

    # Preserve shared MI_TN_VolumetricClouds (3.2 / 5.5 / 340.0 km) unchanged!
    mi_cloud = eal.load_asset(f"{ENV_UE}/MI_TN_VolumetricClouds")
    vcc = vol_cloud.get_component_by_class(unreal.VolumetricCloudComponent)
    vcc.set_editor_property("material", mi_cloud)
    vcc.set_editor_property("layer_bottom_altitude", 3.2)
    vcc.set_editor_property("layer_height", 5.5)
    vcc.set_editor_property("tracing_start_max_distance", 340.0)
    vcc.set_editor_property("view_sample_count_scale", 0.35)
    vcc.set_editor_property("shadow_view_sample_count_scale", 0.25)
    vcc.set_editor_property("stop_tracing_transmittance_threshold", 0.04)
    vcc.set_editor_property("shadow_tracing_distance", 8.0)
    vol_cloud.set_editor_property("is_spatially_loaded", False)
    tag_dls(vol_cloud, ["DL_Sky"])

    # Wet Western Ghats regional fog profile (valley-hugging, never whites out whole map)
    hfc = height_fog.get_component_by_class(unreal.ExponentialHeightFogComponent)
    height_fog.set_actor_location(unreal.Vector(0.0, 0.0, 48000.0), False, True)
    hfc.set_editor_property("fog_density", 0.0013)
    hfc.set_editor_property("fog_height_falloff", 0.032)
    hfc.set_editor_property("start_distance", 10000.0)
    hfc.set_editor_property("second_fog_data", unreal.ExponentialHeightFogData(fog_density=0.00055, fog_height_falloff=0.024, fog_height_offset=118000.0))
    height_fog.set_editor_property("is_spatially_loaded", False)
    tag_dls(height_fog, ["DL_Sky"])

    moon = eas.spawn_actor_from_class(unreal.DirectionalLight, unreal.Vector(0.0, 0.0, 260000.0))
    moon.set_actor_label("MoonDirectionalLight")
    moon.set_editor_property("is_spatially_loaded", False)
    mlc = moon.get_component_by_class(unreal.DirectionalLightComponent)
    mlc.set_editor_property("atmosphere_sun_light", True)
    mlc.set_editor_property("atmosphere_sun_light_index", 1)
    mlc.set_editor_property("forward_shading_priority", 0)
    mlc.set_light_color(unreal.LinearColor(0.58, 0.74, 1.0, 1.0))
    mlc.set_editor_property("intensity", 0.60)
    moon.set_actor_rotation(unreal.Rotator(roll=0.0, pitch=-38.0, yaw=128.0), True)
    tag_dls(moon, ["DL_Sky"])

    dome = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(0.0, 0.0, 120000.0))
    dome.set_actor_label("SM_WG_NightSkyDome")
    dome.set_actor_scale3d(unreal.Vector(65000.0, 65000.0, 65000.0))  # encompasses 32.256 km world!
    dome.set_editor_property("is_spatially_loaded", False)
    dmc = dome.get_component_by_class(unreal.StaticMeshComponent)
    dmc.set_static_mesh(eal.load_asset("/Engine/BasicShapes/Sphere"))
    mi_night_sky = eal.load_asset(f"{ENV_UE}/M_SkyStars")
    if mi_night_sky:
        dmc.set_material(0, mi_night_sky)
    dmc.set_cast_shadow(False)
    dmc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
    dmc.set_collision_profile_name("NoCollision")
    tag_dls(dome, ["DL_Sky"])

    ppv = eas.spawn_actor_from_class(unreal.PostProcessVolume, unreal.Vector(0.0, 0.0, 120000.0))
    ppv.set_actor_label("PPV_Agasthyamalai_Exposure")
    ppv.set_editor_property("unbound", True)
    ppv.set_editor_property("is_spatially_loaded", False)
    pps = ppv.get_editor_property("settings")
    wbs = [unreal.WeightedBlendable(weight=1.0, object=m) for m in (eal.load_asset(f"{ENV_UE}/M_PP_NightGrade"), eal.load_asset(f"{ENV_UE}/M_PP_Rain")) if m]
    if wbs:
        pps.set_editor_property("weighted_blendables", unreal.WeightedBlendables(array=wbs))
    pps.set_editor_property("override_auto_exposure_bias", True)
    pps.set_editor_property("auto_exposure_bias", 0.18)
    ppv.set_editor_property("settings", pps)
    tag_dls(ppv, ["DL_Sky"])

    # Reuse wet-forest Anamalai SoundWaves for Agasthyamalai global wind & rainforest beds
    wind_snd = eas.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(0.0, 0.0, 190000.0))
    wind_snd.set_actor_label("Amb_AGY_WindGlobal")
    wind_snd.set_editor_property("is_spatially_loaded", False)
    wind_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", eal.load_asset(f"{ANM_AUD}/Amb_ANM_ForestWind"))
    wind_snd.get_component_by_class(unreal.AudioComponent).set_volume_multiplier(0.28)
    tag_dls(wind_snd, ["DL_Sky"])

    for_snd = eas.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(412159.0, -918109.0, 22000.0))
    for_snd.set_actor_label("Amb_AGY_ForestGlobal")
    for_snd.set_editor_property("is_spatially_loaded", False)
    for_snd.get_component_by_class(unreal.AudioComponent).set_editor_property("sound", eal.load_asset(f"{ANM_AUD}/Amb_ANM_RainforestChorus"))
    for_snd.get_component_by_class(unreal.AudioComponent).set_volume_multiplier(0.32)
    tag_dls(for_snd, ["DL_Sky"])

    mpc_env = eal.load_asset(f"{ENV_UE}/MPC_Environment")
    dn = eas.spawn_actor_from_class(eal.load_asset(f"{ENV_UE}/BP_DayNightDirector").generated_class(), unreal.Vector(0.0, 0.0, 210000.0))
    dn.set_actor_label("Env_DayNight")
    dn.set_editor_property("is_spatially_loaded", False)
    dn.tags = [unreal.Name("STAGE5H_C5")]
    tag_dls(dn, ["DL_Sky"])

    wd = eas.spawn_actor_from_class(eal.load_asset(f"{ENV_UE}/BP_WeatherDirector").generated_class(), unreal.Vector(0.0, 0.0, 210000.0))
    wd.set_actor_label("Env_Weather")
    wd.set_editor_property("is_spatially_loaded", False)
    wd.tags = [unreal.Name("STAGE5H_C5")]
    tag_dls(wd, ["DL_Sky"])
    cube = eal.load_asset("/Engine/BasicShapes/Cube")
    for smc in wd.get_components_by_class(unreal.StaticMeshComponent):
        if cube:
            smc.set_static_mesh(cube)
        smc.set_visibility(False)
        smc.set_hidden_in_game(True)
        smc.set_cast_shadow(False)
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)

    wfx = eas.spawn_actor_from_class(eal.load_asset(f"{ENV_UE}/BP_WG_WeatherFX").generated_class(), unreal.Vector(0.0, 0.0, 210000.0))
    wfx.set_actor_label("Env_WeatherFX_AGY")
    wfx.set_editor_property("is_spatially_loaded", False)
    wfx.set_editor_property("WeatherDirectorRef", wd)
    wfx.set_editor_property("EnvMPC", mpc_env)
    lt_comp = wfx.get_component_by_class(unreal.PointLightComponent)
    if lt_comp:
        lt_comp.set_cast_shadows(False)
    wfx.tags = [unreal.Name("STAGE5H_C5")]
    tag_dls(wfx, ["DL_Sky"])

    wmc = eas.spawn_actor_from_class(eal.load_asset(f"{UI_UE}/BP_WorldMapController").generated_class(), unreal.Vector(0.0, 0.0, 210000.0))
    wmc.set_actor_label("WorldMapController")
    wmc.set_editor_property("is_spatially_loaded", False)
    wmc.tags = [unreal.Name("STAGE5H_C5")]
    tag_dls(wmc, ["DL_Navigation"])

    # Wire director references cleanly (default: clear morning 09:30, wet Western Ghats baseline)
    dn.set_editor_property("EnvMPC", mpc_env)
    dn.set_editor_property("SunLight", dir_light)
    dn.set_editor_property("SkyLight", sky_light)
    dn.set_editor_property("HeightFog", height_fog)
    dn.set_editor_property("WeatherDirector", wd)
    dn.set_editor_property("Hour", 9.5)
    dn.set_editor_property("AutoAdvance", False)
    dn.set_editor_property("SkyIntensityNight", 0.24)

    wd.set_editor_property("EnvMPC", mpc_env)
    wd.set_editor_property("SunLight", dir_light)
    wd.set_editor_property("SkyLight", sky_light)
    wd.set_editor_property("HeightFog", height_fog)
    wd.set_editor_property("VolCloud", vol_cloud)
    wd.set_editor_property("WindAudio", wind_snd)
    wd.set_editor_property("ForestAudio", for_snd)
    wd.set_editor_property("WeatherState", 0)
    wd.set_editor_property("Cloud", 0.32)
    wd.set_editor_property("Wetness", 0.10)
    wd.set_editor_property("FogMul", 1.15)

    dirty_m = list(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages())
    ok = unreal.EditorLoadingAndSavingUtils.save_packages(dirty_m, False) if dirty_m else True

    return {
        "removed": removed,
        "saved_map_pkgs": len(dirty_m),
        "saved_ok": bool(ok),
        "dirty_after": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "actor_descs_after": len(wpb.get_actor_descs()),
    }


result = main()
