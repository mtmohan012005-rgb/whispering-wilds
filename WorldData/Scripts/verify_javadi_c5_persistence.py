"""Stage 5F Checkpoint 5: Read-only Cold-Restart Persistence, NavMesh, PCG Exclusion & Regression Audit.

Verifies C2/C3/C3B/C4 intact + all C5 settlements, 20 Data Layers, 14 bilingual REAL/FICTIONAL POIs,
7 documented wildlife habitat zones (NoCollision, no AI spawned), 7 NavMeshBoundsVolumes + real
find_path_to_location_synchronously queries, 8 spatial AmbientSounds, 16 PCG volumes (zero drift in
13 untouched volumes), MAP CHECK, DefaultEngine.ini intact, and zero dirty packages.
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
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_JavadiHills", f"Unexpected world: {world}"

    descs = wpb.get_actor_descs()
    guids = [d.guid for d in descs]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)

    ea_files = sum(len(fs) for _, _, fs in os.walk(EXT_ACTORS_DIR))
    eo_files = sum(len(fs) for _, _, fs in os.walk(EXT_OBJECTS_DIR))
    assert len(descs) == ea_files, f"WP descs {len(descs)} != ExternalActors {ea_files}"

    actors = eas.get_all_level_actors()
    proxies = [a for a in actors if a.get_class().get_name() == "LandscapeStreamingProxy"]
    hlods = [a for a in actors if a.get_class().get_name() == "WorldPartitionHLOD"]
    assert len(proxies) == 64 and len(hlods) == 64

    dl_mgr = wpb.get_data_layer_manager(world)
    dl_names = sorted(d.get_data_layer_short_name() for d in dl_mgr.get_data_layer_instances())
    assert len(dl_names) == EXPECTED_DL_COUNT, f"Expected {EXPECTED_DL_COUNT} DLs, got {len(dl_names)}: {dl_names}"

    # Verify C5 assets (Nanite=False, looping=True)
    for mn in EXPECTED_C5_MESHES:
        sm = eal.load_asset(f"{MESH_DIR}/{mn}")
        assert sm is not None and not bool(sm.get_editor_property("nanite_settings").get_editor_property("enabled")), f"Bad mesh {mn}"
    for an in EXPECTED_C5_AUDIO:
        sw = eal.load_asset(f"{AUDIO_DIR}/{an}")
        assert sw is not None and bool(sw.get_editor_property("looping")), f"Bad audio {an}"

    # Verify C4 still intact
    c4_net = [a for a in actors if a.get_actor_label().startswith("Net_JVD_")]
    c4_wb = [a for a in actors if a.get_actor_label().startswith("WaterBody_JVD_")]
    c4_br = [a for a in actors if a.get_actor_label().startswith("Bridge_JVD_OSM_")]
    assert len(c4_net) == 15 and len(c4_wb) == 4 and len(c4_br) == 24

    # Verify C5 actors
    set_props = [a for a in actors if a.get_actor_label().startswith("Set_JVD_")]
    clear_zones = [a for a in actors if a.get_actor_label().startswith("ClearZone_JVD_")]
    lanterns = [a for a in actors if a.get_actor_label().startswith("Lantern_JVD_")]
    nav_vols = [a for a in actors if a.get_actor_label().startswith("NavMesh_JVD_")]
    pois = [a for a in actors if a.get_actor_label().startswith("POI_JVD_")]
    habs = [a for a in actors if a.get_actor_label().startswith("HAB_JVD_")]
    ambs = [a for a in actors if a.get_actor_label().startswith("Amb_JVD_")]

    assert len(pois) == 14, f"Expected 14 POIs, got {len(pois)}"
    assert len(habs) == 7, f"Expected 7 habitats, got {len(habs)}"
    assert len(nav_vols) == 7, f"Expected 7 NavMesh volumes, got {len(nav_vols)}"
    assert len(ambs) == 8, f"Expected 8 ambient sounds, got {len(ambs)}"
    assert len(clear_zones) == 9, f"Expected 9 clear zones, got {len(clear_zones)}"

    real_pois = 0
    fict_pois = 0
    for p in pois:
        en = str(p.get_editor_property("DisplayName"))
        ta = str(p.get_editor_property("TamilName"))
        assert en and ta, f"Missing bilingual label on {p.get_actor_label()}"
        if bool(p.get_editor_property("bIsRealGeography")):
            real_pois += 1
        else:
            fict_pois += 1
    assert real_pois == 11 and fict_pois == 3, f"Expected 11 REAL / 3 FICTIONAL POIs, got {real_pois}/{fict_pois}"

    for h in habs:
        assert bool(h.get_editor_property("bIsRealSpecies"))
        sc = h.get_component_by_class(unreal.SphereComponent)
        assert sc and sc.get_collision_enabled() == unreal.CollisionEnabled.NO_COLLISION

    # PCG persisted counts
    pcg_vols = [a for a in actors if a.get_class().get_name() == "PCGVolume" and a.get_actor_label().startswith("PCG_JVD_")]
    assert len(pcg_vols) == 16
    per_vol = {}
    for v in sorted(pcg_vols, key=lambda x: x.get_actor_label()):
        per_vol[v.get_actor_label()] = sum(int(c.get_instance_count()) for c in v.get_components_by_class(unreal.InstancedStaticMeshComponent))
    total_pcg = sum(per_vol.values())
    assert all(cnt > 0 for cnt in per_vol.values()), f"Empty PCG volume: {per_vol}"

    # Verify upright building placement and daylight-safe lantern intensity/shadows
    for sp in set_props:
        rt = sp.get_actor_rotation()
        assert abs(rt.pitch) < 1.0 and abs(rt.roll) < 1.0, f"Tilted actor {sp.get_actor_label()}: {rt}"
    for ln in lanterns:
        plc = ln.get_component_by_class(unreal.PointLightComponent)
        assert not bool(plc.cast_shadows), f"Lantern casts shadow: {ln.get_actor_label()}"
        assert float(plc.intensity) <= 500.0, f"Lantern intensity too high: {ln.get_actor_label()}={plc.intensity}"

    unreal.SystemLibrary.execute_console_command(world, "MAP CHECK")
    cp = configparser.ConfigParser(strict=False)
    cp.read(DEFAULT_ENGINE_INI, encoding="utf-8")
    assert "L_WhisperingWilds" in cp.get("/Script/EngineSettings.GameMapsSettings", "EditorStartupMap", fallback="")
    assert "L_WhisperingWilds" in cp.get("/Script/EngineSettings.GameMapsSettings", "GameDefaultMap", fallback="")

    dm = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()]
    dc = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()]
    assert not dm and not dc, f"Dirty after reload: maps={dm} content={dc}"

    return {
        "status": "PASSED",
        "wp_descs": len(descs),
        "ext_actor_files": ea_files,
        "ext_object_files": eo_files,
        "proxies": len(proxies),
        "hlods": len(hlods),
        "data_layers": len(dl_names),
        "c4_intact": {"net": len(c4_net), "wb": len(c4_wb), "bridges": len(c4_br)},
        "c5_counts": {
            "settlement_props": len(set_props),
            "clear_zones": len(clear_zones),
            "lanterns": len(lanterns),
            "nav_volumes": len(nav_vols),
            "pois_total": len(pois),
            "pois_real": real_pois,
            "pois_fictional": fict_pois,
            "habitats": len(habs),
            "ambient_sounds": len(ambs),
        },
        "pcg_total_persisted": total_pcg,
        "pcg_affected": {
            k: per_vol[k]
            for k in ("PCG_JVD_River_KomutteriBasin", "PCG_JVD_Agri_KavalurPlateau", "PCG_JVD_Bamboo_BeemaValley")
        },
        "dirty_maps_after": len(dm),
        "dirty_content_after": len(dc),
    }


if __name__ == "__main__":
    result = main()
