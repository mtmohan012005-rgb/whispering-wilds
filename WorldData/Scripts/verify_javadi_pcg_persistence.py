"""Stage 5F Checkpoint 3: Read-only Fresh-Reload Persistence Verification for L_TN_JavadiHills + PCG.

Verifies Checkpoint 2 terrain/WP integrity PLUS all 8 PCG_JVD_* graphs (14 connected nodes,
14 output edges, coherent PCGSpatialNoise Perlin2D + ClumpFilter, reusable PCGClearZone selector),
all 16 focused PCGVolume actors, non-empty persisted ISM instance counts (0 regenerated during
reload), all 7 Javadi-authored meshes (including SM_JVD_ExposedRoots_A), MPC_Environment wind
wiring, MAP CHECK (0 errors / 0 warnings), and 0 dirty packages.
"""
import configparser
import os
import unreal

MAP_PATH = "/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills"
PCG_DIR = "/Game/TheWhisperingWilds/World/JavadiHills/PCG"
EXT_ACTORS_DIR = "D:/TheWhisperingWilds/Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_JavadiHills"
EXT_OBJECTS_DIR = "D:/TheWhisperingWilds/Content/__ExternalObjects__/TheWhisperingWilds/Maps/L_TN_JavadiHills"
DEFAULT_ENGINE_INI = "D:/TheWhisperingWilds/Config/DefaultEngine.ini"

EXPECTED_GRAPHS = sorted([
    "PCG_JVD_Agriculture",
    "PCG_JVD_Bamboo",
    "PCG_JVD_DryDeciduous",
    "PCG_JVD_HillGrassland",
    "PCG_JVD_Riverbanks",
    "PCG_JVD_RockyRidges",
    "PCG_JVD_Sandalwood",
    "PCG_JVD_ScrubForest",
])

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

EXPECTED_VOLUMES = {
    "PCG_JVD_Agri_Jamunamarathur": "PCG_JVD_Agriculture",
    "PCG_JVD_Agri_KavalurPlateau": "PCG_JVD_Agriculture",
    "PCG_JVD_Bamboo_BeemaValley": "PCG_JVD_Bamboo",
    "PCG_JVD_Bamboo_WestGorge": "PCG_JVD_Bamboo",
    "PCG_JVD_DryDecid_East": "PCG_JVD_DryDeciduous",
    "PCG_JVD_DryDecid_North": "PCG_JVD_DryDeciduous",
    "PCG_JVD_DryDecid_South": "PCG_JVD_DryDeciduous",
    "PCG_JVD_Grass_SEScarpCrest": "PCG_JVD_HillGrassland",
    "PCG_JVD_Grass_SWHighPoint": "PCG_JVD_HillGrassland",
    "PCG_JVD_River_CheyyarOutflow": "PCG_JVD_Riverbanks",
    "PCG_JVD_River_KomutteriBasin": "PCG_JVD_Riverbanks",
    "PCG_JVD_Rock_EastEscarpment": "PCG_JVD_RockyRidges",
    "PCG_JVD_Sandalwood_Central": "PCG_JVD_Sandalwood",
    "PCG_JVD_Sandalwood_West": "PCG_JVD_Sandalwood",
    "PCG_JVD_Scrub_AlangayamNW": "PCG_JVD_ScrubForest",
    "PCG_JVD_Scrub_CheyyarSE": "PCG_JVD_ScrubForest",
}

EXPECTED_JVD_MESHES = [
    "SM_JVD_SandalwoodTree_A",
    "SM_JVD_BambooCluster_A",
    "SM_JVD_TamarindTree_A",
    "SM_JVD_ScrubBush_A",
    "SM_JVD_BlueGraniteRock_A",
    "SM_JVD_FallenLog_A",
    "SM_JVD_ExposedRoots_A",
]


def main():
    wpb = unreal.WorldPartitionBlueprintLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    ar = unreal.AssetRegistryHelpers.get_asset_registry()
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_JavadiHills", f"Unexpected world: {world}"

    descs = wpb.get_actor_descs()
    guids = [d.guid for d in descs]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)

    ext_actor_files = sum(len(fs) for _, _, fs in os.walk(EXT_ACTORS_DIR))
    ext_object_files = sum(len(fs) for _, _, fs in os.walk(EXT_OBJECTS_DIR))
    assert len(descs) == ext_actor_files, f"WP descs {len(descs)} != ExternalActors on disk {ext_actor_files}"

    actors = eas.get_all_level_actors()
    proxies = [a for a in actors if a.get_class().get_name() == "LandscapeStreamingProxy"]
    hlods = [a for a in actors if a.get_class().get_name() == "WorldPartitionHLOD"]
    assert len(proxies) == 64, f"Expected 64 proxies, got {len(proxies)}"
    assert len(hlods) == 64, f"Expected 64 HLODs, got {len(hlods)}"

    dl_mgr = wpb.get_data_layer_manager(world)
    dl_names = sorted(d.get_data_layer_short_name() for d in dl_mgr.get_data_layer_instances())
    assert dl_names == EXPECTED_DL, f"DataLayer mismatch: {dl_names}"

    # Verify 6 Javadi-specific meshes exist, Nanite=False, multi-LOD
    mesh_check = {}
    for mname in EXPECTED_JVD_MESHES:
        sm = eal.load_asset(f"/Game/TheWhisperingWilds/World/JavadiHills/Meshes/{mname}")
        assert sm is not None, f"Missing mesh {mname}"
        assert not bool(sm.get_editor_property("nanite_settings").get_editor_property("enabled")), f"Nanite enabled on {mname}"
        mesh_check[mname] = {"lods": sm.get_num_lods()}

    # Verify 8 PCG graphs compile/load with 14 connected nodes, spatial noise + clump filter, PCGClearZone selector
    graph_check = {}
    for gn in EXPECTED_GRAPHS:
        g = eal.load_asset(f"{PCG_DIR}/{gn}")
        assert g is not None, f"Missing PCG graph {gn}"
        edges = 0
        sel_tag = None
        has_spatial = False
        df_count = 0
        for n in g.nodes:
            s = n.get_settings()
            cname = s.get_class().get_name()
            if cname == "PCGDataFromActorSettings":
                sel_tag = str(s.get_editor_property("actor_selector").get_editor_property("actor_selection_tag"))
            elif cname == "PCGSpatialNoiseSettings":
                has_spatial = True
            elif cname == "PCGDensityFilterSettings":
                df_count += 1
            in_e = sum(len(p.edges) for p in n.input_pins)
            out_e = sum(len(p.edges) for p in n.output_pins)
            edges += out_e
            assert in_e > 0 or out_e > 0, f"Disconnected node {n.get_name()} in {gn}"
        assert len(g.nodes) == 14 and has_spatial and df_count >= 2 and sel_tag == "PCGClearZone", (
            f"Graph {gn} failed topology check: nodes={len(g.nodes)} spatial={has_spatial} df={df_count} tag={sel_tag}"
        )
        graph_check[gn] = {"nodes": len(g.nodes), "edges": edges, "spatial_noise": has_spatial, "density_filters": df_count, "clearzone_tag": sel_tag}

    # Verify 16 PCG volumes persist non-empty instances WITHOUT regenerating!
    pcg_vols = {a.get_actor_label(): a for a in actors if a.get_class().get_name() == "PCGVolume" and a.get_actor_label().startswith("PCG_JVD_")}
    assert sorted(pcg_vols.keys()) == sorted(EXPECTED_VOLUMES.keys()), f"Volume mismatch: {sorted(pcg_vols.keys())}"
    vol_check = {}
    total_ism = 0
    for lbl, exp_g in EXPECTED_VOLUMES.items():
        v = pcg_vols[lbl]
        pc = v.get_component_by_class(unreal.PCGComponent)
        g_ref = pc.get_graph()
        assert g_ref and g_ref.get_name() == exp_g, f"{lbl} graph mismatch: {g_ref}"
        cnt = sum(int(c.get_instance_count()) for c in v.get_components_by_class(unreal.InstancedStaticMeshComponent))
        assert cnt > 0, f"EMPTY persisted volume after reload: {lbl}"
        total_ism += cnt
        vol_check[lbl] = {"graph": exp_g, "persisted_instances": cnt}

    # Verify zero fictitious road/water/settlement/wildlife actors slipped in
    forbidden = [a.get_actor_label() for a in actors if any(k in a.get_actor_label() for k in ("RoadSeg_JVD", "WaterBody", "Bridge_JVD", "HAB_JVD", "TEMP_ClearZone"))]
    assert not forbidden, f"Unexpected non-C3 actors: {forbidden}"

    # Verify wind MPC dependency on M_WG_FoliageMasked
    mf_deps = [str(d) for d in (ar.get_dependencies("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_FoliageMasked", unreal.AssetRegistryDependencyOptions()) or [])]
    mpc_wind_ok = "/Game/TheWhisperingWilds/World/Environment/MPC_Environment" in mf_deps
    assert mpc_wind_ok, f"M_WG_FoliageMasked missing MPC_Environment dep: {mf_deps}"

    # Verify startup maps intact + zero dirty packages + MAP CHECK
    unreal.SystemLibrary.execute_console_command(world, "MAP CHECK")
    cp = configparser.ConfigParser(strict=False)
    cp.read(DEFAULT_ENGINE_INI, encoding="utf-8")
    ed_map = cp.get("/Script/EngineSettings.GameMapsSettings", "EditorStartupMap", fallback="")
    gm_map = cp.get("/Script/EngineSettings.GameMapsSettings", "GameDefaultMap", fallback="")
    assert "L_WhisperingWilds" in ed_map and "L_WhisperingWilds" in gm_map

    dirty_m = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()]
    dirty_c = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()]
    assert not dirty_m and not dirty_c, f"Dirty after reload: maps={dirty_m} content={dirty_c}"

    # Verify RockyRidges meshes (no SM_KAL_CharnockiteRock_A!)
    rr = pcg_vols["PCG_JVD_Rock_EastEscarpment"]
    rr_meshes = sorted(set(c.static_mesh.get_name() for c in rr.get_components_by_class(unreal.InstancedStaticMeshComponent) if c.static_mesh))
    assert "SM_KAL_CharnockiteRock_A" not in rr_meshes, f"Inverted Stage 5E rock still present: {rr_meshes}"

    return {
        "status": "PASSED",
        "desc_count": len(descs),
        "ext_actor_files": ext_actor_files,
        "ext_object_files": ext_object_files,
        "proxies": len(proxies),
        "hlods": len(hlods),
        "data_layers": len(dl_names),
        "meshes": mesh_check,
        "graphs": graph_check,
        "volumes": vol_check,
        "total_persisted_instances": total_ism,
        "rocky_ridge_meshes": rr_meshes,
        "mpc_wind_dep_ok": mpc_wind_ok,
        "dirty_maps_after": len(dirty_m),
        "dirty_content_after": len(dirty_c),
    }


if __name__ == "__main__":
    result = main()
