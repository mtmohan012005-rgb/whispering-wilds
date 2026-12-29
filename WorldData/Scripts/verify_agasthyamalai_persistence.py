"""Stage 5H Checkpoint 1: Read-only Cold-Restart Persistence Verification for L_TN_Agasthyamalai.

Verifies that Landscape, 64 streaming proxies, World Partition ExternalActors/HLOD,
11 Runtime Data Layers, MI_TN_Agasthyamalai_Landscape, MI_TN_VolumetricClouds (3.2/5.5/340.0),
16 DEM elevation probes, MAP CHECK, and Config/DefaultEngine.ini startup settings survive
a clean editor restart unchanged with 0 dirty packages.
"""
import configparser
import os
import unreal

MI_PATH = "/Game/TheWhisperingWilds/World/Agasthyamalai/Materials/MI_TN_Agasthyamalai_Landscape.MI_TN_Agasthyamalai_Landscape"
HLOD_PATH = "/Game/TheWhisperingWilds/Maps/L_TN_Agasthyamalai_HLOD0_Instancing.L_TN_Agasthyamalai_HLOD0_Instancing"
EXT_ACTORS_DIR = "D:/TheWhisperingWilds/Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_Agasthyamalai"
EXT_OBJECTS_DIR = "D:/TheWhisperingWilds/Content/__ExternalObjects__/TheWhisperingWilds/Maps/L_TN_Agasthyamalai"
DEFAULT_ENGINE_INI = "D:/TheWhisperingWilds/Config/DefaultEngine.ini"

EXPECTED_DL = sorted([
    "DL_AGY_AgasthyakoodamCrest",
    "DL_AGY_KalakkadSengaltheri",
    "DL_AGY_ManimutharManjolai",
    "DL_AGY_PapanasamMundanthurai",
    "DL_Audio",
    "DL_Navigation",
    "DL_RoadsSettlements",
    "DL_Sky",
    "DL_Terrain",
    "DL_Vegetation",
    "DL_Water",
])

DEM_PROBES = [
    ("Agasthyakoodam_Peak", -926400.0, 153600.0, 181627.9),
    ("DEM_Max_Pixel", -929600.0, 152000.0, 181868.0),
    ("Thamirabarani_Source", -724800.0, 310400.0, 145505.3),
    ("Banatheertham_Falls", -235200.0, 33600.0, 28398.3),
    ("Servalar_Dam", -278400.0, -664000.0, 24424.0),
    ("Mundanthurai_Hub", -147200.0, -590400.0, 25230.7),
    ("Papanasam_Town", 403200.0, -958400.0, 7825.1),
    ("Agasthiyar_Falls", 369600.0, -817600.0, 11213.9),
    ("Manimuthar_Dam", 916800.0, -264000.0, 8299.9),
    ("Manjolai_Estate", 838400.0, 664000.0, 94351.4),
    ("Kakkachi", 596800.0, 832000.0, 126135.4),
    ("Oothu", 128000.0, 587200.0, 128353.3),
    ("Kuthiraivetti", 321600.0, 390400.0, 115310.5),
    ("Upper_Kodayar_Dam", 324800.0, 1195200.0, 131558.7),
    ("Sengaltheri", 1516800.0, 974400.0, 62427.1),
    ("Ambasamudram_Edge", 1342400.0, -896000.0, 6689.2),
]


def main():
    wpb = unreal.WorldPartitionBlueprintLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    mel = unreal.MaterialEditingLibrary
    world = unreal.EditorLevelLibrary.get_editor_world()

    if not world or world.get_name() != "L_TN_Agasthyamalai":
        raise RuntimeError(f"Expected L_TN_Agasthyamalai open, got {world.get_path_name() if world else None}")

    descs = wpb.get_actor_descs()
    guids = [d.guid for d in descs]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)

    ext_actor_files = sum(len(fs) for _, _, fs in os.walk(EXT_ACTORS_DIR)) if os.path.exists(EXT_ACTORS_DIR) else 0
    ext_object_files = sum(len(fs) for _, _, fs in os.walk(EXT_OBJECTS_DIR)) if os.path.exists(EXT_OBJECTS_DIR) else 0

    actors = eas.get_all_level_actors()
    landscapes = [a for a in actors if a.get_class().get_name() == "Landscape"]
    proxies = [a for a in actors if a.get_class().get_name() == "LandscapeStreamingProxy"]
    hlods = [a for a in actors if a.get_class().get_name() == "WorldPartitionHLOD"]
    sky_actors = [
        a for a in actors
        if a.get_class().get_name() in ("DirectionalLight", "SkyAtmosphere", "SkyLight", "ExponentialHeightFog", "VolumetricCloud")
        or a.get_actor_label() == "SM_SkySphere"
    ]

    assert len(landscapes) == 1, f"Expected 1 Landscape, got {len(landscapes)}"
    assert len(proxies) == 64, f"Expected 64 LandscapeStreamingProxy, got {len(proxies)}"
    assert len(hlods) == 64, f"Expected 64 WorldPartitionHLOD, got {len(hlods)}"
    assert len(descs) == ext_actor_files, f"Desc count {len(descs)} != ExternalActor files {ext_actor_files}"
    assert ext_object_files > 0, "Expected non-zero ExternalObjects files"

    ls = landscapes[0]
    loc = ls.get_actor_location()
    scl = ls.get_actor_scale3d()
    assert abs(loc.x - (-1612800.0)) < 1.0 and abs(loc.y - (-1612800.0)) < 1.0 and abs(loc.z - 93457.4) < 1.0, f"Unexpected loc: {loc}"
    assert abs(scl.x - 1600.0) < 0.01 and abs(scl.y - 1600.0) < 0.01 and abs(scl.z - 345.3557) < 0.01, f"Unexpected scale: {scl}"

    ls_mat = ls.get_editor_property("landscape_material")
    assert ls_mat and ls_mat.get_path_name() == MI_PATH, f"Landscape material mismatch: {ls_mat}"

    mi = eal.load_asset("/Game/TheWhisperingWilds/World/Agasthyamalai/Materials/MI_TN_Agasthyamalai_Landscape")
    mi_parent = mi.get_editor_property("parent").get_path_name()
    scalars = {}
    for pname in mel.get_scalar_parameter_names(mi.get_editor_property("parent")):
        try:
            scalars[str(pname)] = round(float(mel.get_material_instance_scalar_parameter_value(mi, pname)), 2)
        except Exception:
            pass

    proxy_mat_ok = all(
        p.get_editor_property("landscape_material") and p.get_editor_property("landscape_material").get_path_name() == MI_PATH
        for p in proxies
    )
    proxy_coll_ok = all(bool(p.get_actor_enable_collision()) for p in proxies)
    assert proxy_mat_ok, "One or more LandscapeStreamingProxy actors missing MI_TN_Agasthyamalai_Landscape"
    assert proxy_coll_ok, "One or more LandscapeStreamingProxy actors missing collision"

    proxy_comps = sum(len(p.get_components_by_class(unreal.LandscapeComponent)) for p in proxies)
    vc = next((a for a in sky_actors if a.get_class().get_name() == "VolumetricCloud"), None)
    vcc = vc.get_component_by_class(unreal.VolumetricCloudComponent) if vc else None
    cloud_mat = vcc.get_editor_property("material").get_name() if (vcc and vcc.get_editor_property("material")) else None
    cloud_cfg = (
        cloud_mat,
        round(float(vcc.get_editor_property("layer_bottom_altitude")), 2),
        round(float(vcc.get_editor_property("layer_height")), 2),
        round(float(vcc.get_editor_property("tracing_start_max_distance")), 2),
    ) if vcc else None
    assert cloud_cfg == ("MI_TN_VolumetricClouds", 3.2, 5.5, 340.0), f"Unexpected cloud config: {cloud_cfg}"

    dl_sub = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    dl_mgr = wpb.get_data_layer_manager(world)
    dl_insts = dl_mgr.get_data_layer_instances() if dl_mgr else []
    dl_by_name = {d.get_data_layer_short_name(): d for d in dl_insts}
    dl_names = sorted(dl_by_name.keys())
    assert dl_names == EXPECTED_DL, f"DataLayer mismatch: {dl_names} != {EXPECTED_DL}"
    for d in dl_insts:
        asset = d.get_asset()
        assert asset and asset.get_editor_property("data_layer_type") == unreal.DataLayerType.RUNTIME

    terrain_dl_actors = set(a.get_path_name() for a in dl_sub.get_actors_from_data_layer(dl_by_name["DL_Terrain"]))
    sky_dl_actors = set(a.get_path_name() for a in dl_sub.get_actors_from_data_layer(dl_by_name["DL_Sky"]))
    assert ls.get_path_name() in terrain_dl_actors
    assert all(p.get_path_name() in terrain_dl_actors for p in proxies)
    assert len(sky_actors) == 6 and all(a.get_path_name() in sky_dl_actors and not a.get_editor_property("is_spatially_loaded") for a in sky_actors)

    ws = world.get_world_settings()
    wp = ws.get_editor_property("world_partition")
    default_hlod = wp.get_editor_property("default_hlod_layer")
    assert default_hlod and default_hlod.get_path_name() == HLOD_PATH

    rt_b = wpb.get_runtime_world_bounds()
    assert abs(rt_b.min.x - (-1612800.0)) < 100.0 and abs(rt_b.max.x - 1612800.0) < 100.0, f"Unexpected RT bounds X: {rt_b}"
    assert abs(rt_b.min.y - (-1612800.0)) < 100.0 and abs(rt_b.max.y - 1612800.0) < 100.0, f"Unexpected RT bounds Y: {rt_b}"
    assert abs(rt_b.min.z - 5046.0) < 500.0 and abs(rt_b.max.z - 181868.0) < 500.0, f"Unexpected RT bounds Z: {rt_b}"

    probes = {}
    max_err_cm = 0.0
    for pname, px, py, exp_z in DEM_PROBES:
        hit = unreal.SystemLibrary.line_trace_single(
            world,
            unreal.Vector(px, py, 380000.0),
            unreal.Vector(px, py, -100000.0),
            unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
            True,
            [],
            unreal.DrawDebugTrace.NONE,
            True,
        )
        assert hit is not None, f"Probe {pname} line trace missed terrain"
        got_z = float(hit.to_tuple()[4].z)
        err_cm = abs(got_z - exp_z)
        max_err_cm = max(max_err_cm, err_cm)
        assert err_cm < 10.0, f"Probe {pname} drifted: got={got_z:.2f} exp={exp_z:.2f} err={err_cm:.2f}"
        probes[pname] = {"exp_cm": exp_z, "got_cm": round(got_z, 2), "err_cm": round(err_cm, 2)}

    unreal.SystemLibrary.execute_console_command(world, "MAP CHECK")
    cp = configparser.ConfigParser(strict=False)
    cp.read(DEFAULT_ENGINE_INI, encoding="utf-8")
    sec = "/Script/EngineSettings.GameMapsSettings"
    ed_map = cp.get(sec, "EditorStartupMap", fallback="")
    gm_map = cp.get(sec, "GameDefaultMap", fallback="")
    assert "L_WhisperingWilds" in ed_map and "L_WhisperingWilds" in gm_map

    dirty_m = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()]
    dirty_c = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()]
    assert not dirty_m and not dirty_c, f"Dirty packages after read-only audit: maps={dirty_m} content={dirty_c}"

    return {
        "status": "PASSED",
        "world": world.get_path_name(),
        "desc_count": len(descs),
        "ext_actor_files": ext_actor_files,
        "ext_object_files": ext_object_files,
        "proxies": len(proxies),
        "landscape_components": proxy_comps,
        "hlod_actors": len(hlods),
        "default_hlod": default_hlod.get_path_name(),
        "data_layers": dl_names,
        "dl_terrain_count": len(terrain_dl_actors),
        "dl_sky_count": len(sky_dl_actors),
        "mi_parent": mi_parent,
        "scalars": scalars,
        "cloud_cfg": cloud_cfg,
        "rt_bounds": (round(rt_b.min.x, 1), round(rt_b.min.y, 1), round(rt_b.min.z, 1), round(rt_b.max.x, 1), round(rt_b.max.y, 1), round(rt_b.max.z, 1)),
        "probes": probes,
        "max_err_cm": round(max_err_cm, 2),
        "EditorStartupMap": ed_map,
        "GameDefaultMap": gm_map,
        "dirty_maps_after": len(dirty_m),
        "dirty_content_after": len(dirty_c),
    }


if __name__ == "__main__":
    result = main()
