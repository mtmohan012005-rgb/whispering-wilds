"""Stage 5F Checkpoint 2: Read-only Fresh-Reload Persistence Verification for L_TN_JavadiHills.

Verifies that Landscape, 64 streaming proxies, World Partition ExternalActors/HLOD,
11 Runtime Data Layers, MI_TN_JavadiHills_Landscape, 6 DEM elevation probes, and
Config/DefaultEngine.ini startup settings survive a clean editor restart unchanged
with 0 dirty packages.
"""
import configparser
import os
import unreal

MAP_PATH = "/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills"
MI_PATH = "/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_TN_JavadiHills_Landscape.MI_TN_JavadiHills_Landscape"
HLOD_PATH = "/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills_HLOD0_Instancing.L_TN_JavadiHills_HLOD0_Instancing"
EXT_ACTORS_DIR = "D:/TheWhisperingWilds/Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills"
EXT_OBJECTS_DIR = "D:/TheWhisperingWilds/Content/__ExternalObjects__/TheWhisperingWilds/Maps/L_TN_JavadiHills"
DEFAULT_ENGINE_INI = "D:/TheWhisperingWilds/Config/DefaultEngine.ini"

EXPECTED_DL = sorted([
    "DL_Audio",
    "DL_JVD_CheyyarEscarpment",
    "DL_JVD_JamunamarathurValley",
    "DL_JVD_KavalurPlateau",
    "DL_JVD_KomutteriBasin",
    "DL_Navigation",
    "DL_RoadsSettlements",
    "DL_Sky",
    "DL_Terrain",
    "DL_Vegetation",
    "DL_Water",
])

DEM_PROBES = [
    ("Kavalur_VBO", -429800.0, -274400.0, 70479.4),
    ("Jamunamarathur", 302400.0, -522200.0, 70342.3),
    ("Komutteri_Lake", 270200.0, -543200.0, 69305.2),
    ("Bheemanmadavu_Falls", 75600.0, -628600.0, 63888.0),
    ("Candidate_SW_HighPoint", -1211000.0, 604800.0, 116412.0),
    ("Cheyyar_SE_Outflow", 543200.0, 884800.0, 40719.7),
]


def main():
    wpb = unreal.WorldPartitionBlueprintLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    mel = unreal.MaterialEditingLibrary
    world = unreal.EditorLevelLibrary.get_editor_world()

    if not world or world.get_name() != "L_TN_JavadiHills":
        raise RuntimeError(f"Expected L_TN_JavadiHills open, got {world.get_path_name() if world else None}")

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
    assert abs(loc.x - (-1411200.0)) < 1.0 and abs(loc.y - (-1411200.0)) < 1.0 and abs(loc.z - 68617.0) < 1.0, f"Unexpected loc: {loc}"
    assert abs(scl.x - 1400.0) < 0.01 and abs(scl.y - 1400.0) < 0.01 and abs(scl.z - 186.6966) < 0.01, f"Unexpected scale: {scl}"

    ls_mat = ls.get_editor_property("landscape_material")
    assert ls_mat and ls_mat.get_path_name() == MI_PATH, f"Landscape material mismatch: {ls_mat}"

    mi = eal.load_asset("/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_TN_JavadiHills_Landscape")
    mi_parent = mi.get_editor_property("parent").get_path_name()
    water_cm = mel.get_material_instance_scalar_parameter_value(mi, "WaterLevelCm")
    forest_cm = mel.get_material_instance_scalar_parameter_value(mi, "ForestElevCm")

    proxy_mat_ok = all(
        p.get_editor_property("landscape_material") and p.get_editor_property("landscape_material").get_path_name() == MI_PATH
        for p in proxies
    )
    proxy_coll_ok = all(bool(p.get_actor_enable_collision()) for p in proxies)
    assert proxy_mat_ok, "One or more LandscapeStreamingProxy actors missing MI_TN_JavadiHills_Landscape"
    assert proxy_coll_ok, "One or more LandscapeStreamingProxy actors missing collision"

    # DataLayers check (read-only via DataLayerEditorSubsystem & DataLayerManager)
    dl_sub = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    dl_mgr = wpb.get_data_layer_manager(world)
    dl_insts = dl_mgr.get_data_layer_instances() if dl_mgr else []
    dl_by_name = {d.get_data_layer_short_name(): d for d in dl_insts}
    dl_names = sorted(dl_by_name.keys())
    assert dl_names == EXPECTED_DL, f"DataLayer mismatch: {dl_names} != {EXPECTED_DL}"
    for d in dl_insts:
        asset = d.get_asset()
        assert asset and asset.get_editor_property("data_layer_type") == unreal.DataLayerType.RUNTIME, f"Non-runtime DataLayer: {d.get_data_layer_short_name()}"

    terrain_dl_actors = set(a.get_path_name() for a in dl_sub.get_actors_from_data_layer(dl_by_name["DL_Terrain"]))
    sky_dl_actors = set(a.get_path_name() for a in dl_sub.get_actors_from_data_layer(dl_by_name["DL_Sky"]))
    assert ls.get_path_name() in terrain_dl_actors, f"Landscape missing from DL_Terrain"
    assert all(p.get_path_name() in terrain_dl_actors for p in proxies), "Proxy missing from DL_Terrain"
    assert len(sky_actors) == 6 and all(a.get_path_name() in sky_dl_actors and not a.get_editor_property("is_spatially_loaded") for a in sky_actors), "Sky actors DataLayer / spatial mismatch"

    # HLOD check
    ws = world.get_world_settings()
    wp = ws.get_editor_property("world_partition")
    default_hlod = wp.get_editor_property("default_hlod_layer")
    assert default_hlod and default_hlod.get_path_name() == HLOD_PATH, f"HLOD mismatch: {default_hlod}"

    # Bounds check
    rt_b = wpb.get_runtime_world_bounds()
    assert abs(rt_b.min.x - (-1411200.0)) < 100.0 and abs(rt_b.max.x - 1411200.0) < 100.0, f"Unexpected RT bounds X: {rt_b}"
    assert abs(rt_b.min.z - 20822.7) < 500.0 and abs(rt_b.max.z - 116410.0) < 500.0, f"Unexpected RT bounds Z: {rt_b}"

    # Elevation probe check
    probes = {}
    max_err_cm = 0.0
    for pname, px, py, exp_z in DEM_PROBES:
        hit = unreal.SystemLibrary.line_trace_single(
            world,
            unreal.Vector(px, py, 300000.0),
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

    # Map Check & Startup Maps intact
    unreal.SystemLibrary.execute_console_command(world, "MAP CHECK")
    cp = configparser.ConfigParser(strict=False)
    cp.read(DEFAULT_ENGINE_INI, encoding="utf-8")
    sec = "/Script/EngineSettings.GameMapsSettings"
    ed_map = cp.get(sec, "EditorStartupMap", fallback="")
    gm_map = cp.get(sec, "GameDefaultMap", fallback="")
    assert "L_WhisperingWilds" in ed_map and "L_WhisperingWilds" in gm_map, f"Startup maps changed: {ed_map} / {gm_map}"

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
        "hlod_actors": len(hlods),
        "default_hlod": default_hlod.get_path_name(),
        "data_layers": dl_names,
        "mi_parent": mi_parent,
        "WaterLevelCm": water_cm,
        "ForestElevCm": forest_cm,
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
