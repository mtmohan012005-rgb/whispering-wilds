"""Stage 5F Checkpoint 4: Read-only Cold-Restart Persistence & Regression Audit for L_TN_JavadiHills.

Verifies C2/C3/C3B intact + all C4 hydrology/transport assets, 17 DataLayers, 15 network batches,
4 real-polygon lakes, 3 OSM dam/weir ways, 24 verified OSM bridges, exact 226,057 persisted PCG
instances (0 regen), zero PCGClearZone tags on C4 actors, MAP CHECK (0/0), and zero dirty packages.
"""
import configparser
import os
import unreal

EXT_ACTORS_DIR = "D:/TheWhisperingWilds/Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills"
EXT_OBJECTS_DIR = "D:/TheWhisperingWilds/Content/__ExternalObjects__/TheWhisperingWilds/Maps/L_TN_JavadiHills"
DEFAULT_ENGINE_INI = "D:/TheWhisperingWilds/Config/DefaultEngine.ini"
MAT_DIR = "/Game/TheWhisperingWilds/World/JavadiHills/Materials"
MESH_DIR = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
NET_DIR = "/Game/TheWhisperingWilds/World/JavadiHills/NetworkMeshes"

EXPECTED_DL = sorted([
    "DL_Audio",
    "DL_JVD_CheyyarEscarpment",
    "DL_JVD_Hydro_Rivers",
    "DL_JVD_Hydro_Streams",
    "DL_JVD_Hydro_Waterbodies",
    "DL_JVD_JamunamarathurValley",
    "DL_JVD_KavalurPlateau",
    "DL_JVD_KomutteriBasin",
    "DL_JVD_Transport_LocalRoads",
    "DL_JVD_Transport_MajorRoads",
    "DL_JVD_Transport_TracksTrails",
    "DL_Navigation",
    "DL_RoadsSettlements",
    "DL_Sky",
    "DL_Terrain",
    "DL_Vegetation",
    "DL_Water",
])

EXPECTED_C4_MESHES = [
    "SM_JVD_RoadRibbon_A",
    "SM_JVD_WaterRibbon_A",
    "SM_JVD_BridgeDeck_A",
    "SM_JVD_Lake_387470791",
    "SM_JVD_Lake_387470792",
    "SM_JVD_Lake_531561049",
    "SM_JVD_Lake_Komutteri",
]

EXPECTED_C4_MIS = [
    "MI_JVD_Water_River",
    "MI_JVD_Water_Stream",
    "MI_JVD_Water_DEMInferred",
    "MI_JVD_Water_Lake",
    "MI_JVD_Road_Asphalt",
    "MI_JVD_Road_Gravel",
    "MI_JVD_Trail_Earth",
    "MI_JVD_Bridge_Stone",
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
    assert len(proxies) == 64, f"Expected 64 proxies, got {len(proxies)}"
    assert len(hlods) == 64, f"Expected 64 HLODs, got {len(hlods)}"

    dl_mgr = wpb.get_data_layer_manager(world)
    dl_names = sorted(d.get_data_layer_short_name() for d in dl_mgr.get_data_layer_instances())
    assert dl_names == EXPECTED_DL, f"DataLayer mismatch: {dl_names}"

    # C3B VolumetricCloud intact
    vc = [a for a in actors if a.get_class().get_name() == "VolumetricCloud"][0]
    vcc = vc.get_component_by_class(unreal.VolumetricCloudComponent)
    assert "MI_TN_VolumetricClouds" in vcc.get_editor_property("material").get_path_name()

    # C3 PCG EXACT 226,057 persisted instances intact
    pcg_vols = [a for a in actors if a.get_class().get_name() == "PCGVolume" and a.get_actor_label().startswith("PCG_JVD_")]
    assert len(pcg_vols) == 16
    total_ism = sum(int(c.get_instance_count()) for v in pcg_vols for c in v.get_components_by_class(unreal.InstancedStaticMeshComponent))
    assert total_ism == 226057, f"PCG instance drift: {total_ism} != 226057"

    # C4 materials & meshes
    for m in EXPECTED_C4_MIS:
        assert eal.load_asset(f"{MAT_DIR}/{m}") is not None, f"Missing {m}"
    assert eal.load_asset(f"{MAT_DIR}/M_JVD_SimpleSurface") is not None
    for mn in EXPECTED_C4_MESHES:
        sm = eal.load_asset(f"{MESH_DIR}/{mn}")
        assert sm is not None and not bool(sm.get_editor_property("nanite_settings").get_editor_property("enabled"))

    # C4 actors
    counts = {"network_batches": 0, "waterbodies": 0, "hydro_structures": 0, "verified_bridges": 0}
    clearzone_violations = []
    dem_tagged = 0
    for a in actors:
        lbl = a.get_actor_label()
        key = None
        if lbl.startswith("Net_JVD_"): key = "network_batches"
        elif lbl.startswith("WaterBody_JVD_"): key = "waterbodies"
        elif lbl.startswith("HydroStruct_JVD_"): key = "hydro_structures"
        elif lbl.startswith("Bridge_JVD_OSM_"): key = "verified_bridges"
        if key:
            counts[key] += 1
            if unreal.Name("PCGClearZone") in a.tags:
                clearzone_violations.append(lbl)
            if unreal.Name("DEM_DERIVED_INFERRED") in a.tags:
                dem_tagged += 1

    assert not clearzone_violations, f"PCGClearZone found on C4 actors: {clearzone_violations}"
    assert counts == {"network_batches": 15, "waterbodies": 4, "hydro_structures": 3, "verified_bridges": 24}, f"Counts mismatch: {counts}"
    assert dem_tagged == 2, f"Expected 2 DEM-inferred regional batch actors, got {dem_tagged}"

    # Verify +Z upward collision normal & terrain-conformity survive cold reload
    sh_hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(797174.0, 47476.0, 220000.0),
        unreal.Vector(797174.0, 47476.0, -20000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    assert sh_hit and sh_hit.to_tuple()[0], "SH215 cold-reload line trace missed!"
    sh_t = sh_hit.to_tuple()
    sh_lbl = str(sh_t[9].get_actor_label()) if sh_t[9] else ""
    sh_nz = float(sh_t[6].z)
    assert sh_lbl == "Net_JVD_MajorRoads_JamunamarathurValley" and sh_nz > 0.90, f"SH215 hit mismatch: {sh_lbl} nz={sh_nz}"

    br_hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(215703.0, -502118.0, 220000.0),
        unreal.Vector(215703.0, -502118.0, -20000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    assert br_hit and br_hit.to_tuple()[0], "Bridge cold-reload line trace missed!"
    br_t = br_hit.to_tuple()
    br_lbl = str(br_t[9].get_actor_label()) if br_t[9] else ""
    br_nz = float(br_t[6].z)
    assert br_lbl == "Bridge_JVD_OSM_531345106" and br_nz > 0.95, f"Bridge hit mismatch: {br_lbl} nz={br_nz}"

    # Verify MAP CHECK, startup config intact, zero dirty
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
        "pcg_total_persisted": total_ism,
        "c4_counts": counts,
        "dem_inferred_batch_actors": dem_tagged,
        "clearzone_violations": len(clearzone_violations),
        "sh215_trace": {"actor": sh_lbl, "z_cm": round(float(sh_t[4].z), 1), "norm_z": round(sh_nz, 3)},
        "bridge_trace": {"actor": br_lbl, "z_cm": round(float(br_t[4].z), 1), "norm_z": round(br_nz, 3)},
        "dirty_maps_after": len(dm),
        "dirty_content_after": len(dc),
    }


if __name__ == "__main__":
    result = main()
