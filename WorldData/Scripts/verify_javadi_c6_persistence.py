"""Stage 5F Checkpoint 6: Read-only Cold-Restart Full Persistence & Regression Audit.

Verifies C2/C3/C3B/C4/C5 + C6 sky/weather/directors/audio/World Map integration:
- 315 WP actor descriptors == 315 ExternalActors (+ 5 ExternalObjects)
- 64 LandscapeStreamingProxy + 64 HLOD + 20 Runtime Data Layers
- C4 intact (15 net, 4 lakes, 24 bridges)
- C5 intact (47 props, 9 clear zones, 12 safe lanterns, 7 NavMesh, 14 bilingual POIs [11/3], 7 NoCollision habitats)
- 10 Amb_JVD_* AmbientSounds (8 C5 spatial + 2 C6 global weather hooks)
- C6 sky/weather/directors (1 each, zero duplicates) + C3B VolumetricCloud strictly preserved (3.2/5.5/340.0 km)
- 225,730 persisted PCG instances (0 regen, 0 empty volumes)
- T_JVD_WorldMap_Atlas, DA_Region_JavadiHills, DA_WorldRegionRegistry (TN_JAVADI), WBP_WorldMap (0 errors, FT locked)
- WBP_MainMenu, WBP_CharacterGallery, WBP_TitleScreen, WBP_DialogueSubtitle (0 errors)
- DefaultEngine.ini startup maps unchanged, MAP CHECK executed, zero dirty packages.
"""
import configparser
import os
import unreal

EXT_ACTORS_DIR = "D:/TheWhisperingWilds/Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills"
EXT_OBJECTS_DIR = "D:/TheWhisperingWilds/Content/__ExternalObjects__/TheWhisperingWilds/Maps/L_TN_JavadiHills"
DEFAULT_ENGINE_INI = "D:/TheWhisperingWilds/Config/DefaultEngine.ini"
MESH_DIR = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
AUDIO_DIR = "/Game/TheWhisperingWilds/World/JavadiHills/Audio"

EXPECTED_DL_COUNT = 20
EXPECTED_PCG_TOTAL = 225730
EXPECTED_C5_MESHES = [
    "SM_JVD_HillHouse_A",
    "SM_JVD_MarketShelter_A",
    "SM_JVD_GrainStore_A",
    "SM_JVD_PublicHall_A",
    "SM_JVD_FenceCourtyard_A",
    "SM_JVD_ViewpointShelter_A",
    "SM_JVD_Signboard_A",
]
EXPECTED_C5_AUDIO = [
    "Amb_JVD_VillageAmbience",
    "Amb_JVD_DryForestBirds",
    "Amb_JVD_AgriMeadow",
    "Amb_JVD_NightHillAmbience",
]


def main():
    wpb = unreal.WorldPartitionBlueprintLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    bge = unreal.BlueprintGraphEditor
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_JavadiHills", f"Unexpected world: {world}"

    descs = wpb.get_actor_descs()
    guids = [d.guid for d in descs]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)

    ea_files = sum(len(fs) for _, _, fs in os.walk(EXT_ACTORS_DIR))
    eo_files = sum(len(fs) for _, _, fs in os.walk(EXT_OBJECTS_DIR))
    assert len(descs) == ea_files == 315, f"WP descs {len(descs)} != ExternalActors {ea_files} (expected 315)"
    assert eo_files == 5, f"Expected 5 ExternalObjects, got {eo_files}"

    actors = eas.get_all_level_actors()
    proxies = [a for a in actors if a.get_class().get_name() == "LandscapeStreamingProxy"]
    hlods = [a for a in actors if a.get_class().get_name() == "WorldPartitionHLOD"]
    assert len(proxies) == 64 and len(hlods) == 64

    dl_mgr = wpb.get_data_layer_manager(world)
    dl_names = sorted(d.get_data_layer_short_name() for d in dl_mgr.get_data_layer_instances())
    assert len(dl_names) == EXPECTED_DL_COUNT, f"Expected {EXPECTED_DL_COUNT} DLs, got {len(dl_names)}"

    # Verify C5 assets (Nanite=False, looping=True)
    for mn in EXPECTED_C5_MESHES:
        sm = eal.load_asset(f"{MESH_DIR}/{mn}")
        assert sm is not None and not bool(sm.get_editor_property("nanite_settings").get_editor_property("enabled")), f"Bad mesh {mn}"
    for an in EXPECTED_C5_AUDIO:
        sw = eal.load_asset(f"{AUDIO_DIR}/{an}")
        assert sw is not None and bool(sw.get_editor_property("looping")), f"Bad audio {an}"

    # Verify C4 intact
    c4_net = [a for a in actors if a.get_actor_label().startswith("Net_JVD_")]
    c4_wb = [a for a in actors if a.get_actor_label().startswith("WaterBody_JVD_")]
    c4_br = [a for a in actors if a.get_actor_label().startswith("Bridge_JVD_OSM_")]
    assert len(c4_net) == 15 and len(c4_wb) == 4 and len(c4_br) == 24

    # Verify C5 intact
    set_props = [a for a in actors if a.get_actor_label().startswith("Set_JVD_")]
    clear_zones = [a for a in actors if a.get_actor_label().startswith("ClearZone_JVD_")]
    lanterns = [a for a in actors if a.get_actor_label().startswith("Lantern_JVD_")]
    nav_vols = [a for a in actors if a.get_actor_label().startswith("NavMesh_JVD_")]
    pois = [a for a in actors if a.get_actor_label().startswith("POI_JVD_")]
    habs = [a for a in actors if a.get_actor_label().startswith("HAB_JVD_")]
    ambs = [a for a in actors if a.get_actor_label().startswith("Amb_JVD_")]
    assert len(set_props) == 47 and len(clear_zones) == 9 and len(lanterns) == 12
    assert len(nav_vols) == 7 and len(pois) == 14 and len(habs) == 7 and len(ambs) == 10

    real_pois = sum(1 for p in pois if bool(p.get_editor_property("bIsRealGeography")))
    fict_pois = len(pois) - real_pois
    assert real_pois == 11 and fict_pois == 3
    for p in pois:
        assert str(p.get_editor_property("DisplayName")) and str(p.get_editor_property("TamilName"))
    for h in habs:
        sc = h.get_component_by_class(unreal.SphereComponent)
        assert bool(h.get_editor_property("bIsRealSpecies")) and sc and sc.get_collision_enabled() == unreal.CollisionEnabled.NO_COLLISION
    for sp in set_props:
        rt = sp.get_actor_rotation()
        assert abs(rt.pitch) < 1.0 and abs(rt.roll) < 1.0, f"Tilted {sp.get_actor_label()}: {rt}"
    for ln in lanterns:
        plc = ln.get_component_by_class(unreal.PointLightComponent)
        assert not bool(plc.cast_shadows) and float(plc.intensity) <= 500.0

    # Verify C6 sky, weather, directors (zero duplicates) & preserved C3B VolumetricCloud
    by_label = {}
    for a in actors:
        by_label.setdefault(a.get_actor_label(), []).append(a)
    for req in (
        "DirectionalLight",
        "MoonDirectionalLight",
        "SkyLight",
        "SkyAtmosphere",
        "VolumetricCloud",
        "ExponentialHeightFog",
        "SM_WG_NightSkyDome",
        "PPV_Javadi_Exposure",
        "Env_DayNight",
        "Env_Weather",
        "Env_WeatherFX_JVD",
        "WorldMapController",
        "Amb_JVD_WindGlobal",
        "Amb_JVD_ForestGlobal",
        "PlayerStart",
    ):
        assert len(by_label.get(req, [])) == 1, f"Expected exactly 1 {req}, got {len(by_label.get(req, []))}"

    vc = by_label["VolumetricCloud"][0]
    vcc = vc.get_component_by_class(unreal.VolumetricCloudComponent)
    cloud_mat = vcc.get_editor_property("material").get_name()
    cloud_bottom = round(float(vcc.get_editor_property("layer_bottom_altitude")), 2)
    cloud_height = round(float(vcc.get_editor_property("layer_height")), 2)
    cloud_trace = round(float(vcc.get_editor_property("tracing_start_max_distance")), 2)
    assert cloud_mat == "MI_TN_VolumetricClouds", f"Unexpected cloud mat: {cloud_mat}"
    assert (cloud_bottom, cloud_height, cloud_trace) == (3.2, 5.5, 340.0), f"Cloud tuning drifted: {(cloud_bottom, cloud_height, cloud_trace)}"

    # Verify PCG persisted total untouched (zero regen)
    pcg_vols = [a for a in actors if a.get_class().get_name() == "PCGVolume" and a.get_actor_label().startswith("PCG_JVD_")]
    assert len(pcg_vols) == 16
    per_vol = {
        v.get_actor_label(): sum(int(c.get_instance_count()) for c in v.get_components_by_class(unreal.InstancedStaticMeshComponent))
        for v in pcg_vols
    }
    total_pcg = sum(per_vol.values())
    assert total_pcg == EXPECTED_PCG_TOTAL, f"PCG total drifted: {total_pcg} != {EXPECTED_PCG_TOTAL}"
    assert all(c > 0 for c in per_vol.values()), "Empty PCG volume found"

    # Verify World Map integration & existing UI widgets
    jvd_tex = eal.load_asset("/Game/TheWhisperingWilds/UI/T_JVD_WorldMap_Atlas")
    da_jvd = eal.load_asset("/Game/TheWhisperingWilds/World/Data/DA_Region_JavadiHills")
    reg = eal.load_asset("/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry")
    assert jvd_tex is not None and da_jvd is not None and reg is not None
    assert str(da_jvd.get_editor_property("RegionId")) == "TN_JAVADI"
    assert str(da_jvd.get_editor_property("DisplayNameTa")) == "ஜவ்வாது மலை"
    assert "TN_JAVADI" in str(reg.get_editor_property("RegionIdsCsv"))

    ui_report = {}
    for wn in ("WBP_WorldMap", "WBP_MainMenu", "WBP_CharacterGallery", "WBP_TitleScreen", "WBP_DialogueSubtitle"):
        bp = eal.load_asset(f"/Game/TheWhisperingWilds/UI/{wn}")
        assert bp is not None, f"Missing UI widget {wn}"
        errs = warns = 0
        for g in (getattr(bp, "ubergraph_pages", []) or []) + (getattr(bp, "function_graphs", []) or []):
            ge = bge.get_graph_editor(g)
            errs += len(list(ge.list_nodes_with_errors()))
            warns += len(list(ge.list_nodes_with_warnings()))
        assert errs == 0 and warns == 0, f"UI widget {wn} has errs={errs} warns={warns}"
        ui_report[wn] = {"errs": errs, "warns": warns}

    wbp_wm = eal.load_asset("/Game/TheWhisperingWilds/UI/WBP_WorldMap")
    wt = unreal.find_object(wbp_wm, "WidgetTree")
    btn_ft = unreal.find_object(wt, "BTN_FastTravelLocked")
    ft_enabled = bool(btn_ft.get_is_enabled()) if btn_ft else None
    assert ft_enabled is False, f"Fast travel must remain disabled, got {ft_enabled}"

    # MAP CHECK
    unreal.SystemLibrary.execute_console_command(world, "MAP CHECK")

    # Startup maps check
    cp = configparser.ConfigParser(strict=False)
    cp.read(DEFAULT_ENGINE_INI, encoding="utf-8")
    assert "L_WhisperingWilds" in cp.get("/Script/EngineSettings.GameMapsSettings", "EditorStartupMap", fallback="")
    assert "L_WhisperingWilds" in cp.get("/Script/EngineSettings.GameMapsSettings", "GameDefaultMap", fallback="")

    dm = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()]
    dc = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()]
    assert not dm and not dc, f"Dirty packages after cold reload: maps={dm} content={dc}"

    return {
        "status": "PASSED",
        "wp_descs": len(descs),
        "ext_actor_files": ea_files,
        "ext_object_files": eo_files,
        "proxies": len(proxies),
        "hlods": len(hlods),
        "data_layers": len(dl_names),
        "c4_intact": {"net": len(c4_net), "wb": len(c4_wb), "bridges": len(c4_br)},
        "c5_intact": {
            "props": len(set_props),
            "clear_zones": len(clear_zones),
            "lanterns": len(lanterns),
            "nav_vols": len(nav_vols),
            "pois": len(pois),
            "pois_real": real_pois,
            "pois_fict": fict_pois,
            "habitats": len(habs),
        },
        "ambient_sounds_total": len(ambs),
        "volumetric_cloud": {"mat": cloud_mat, "bottom": cloud_bottom, "height": cloud_height, "trace": cloud_trace},
        "pcg_total_persisted": total_pcg,
        "world_map": {
            "atlas_ok": True,
            "region_id": "TN_JAVADI",
            "ft_enabled": ft_enabled,
        },
        "ui_widgets": ui_report,
        "dirty_maps_after": len(dm),
        "dirty_content_after": len(dc),
    }


if __name__ == "__main__":
    result = main()
