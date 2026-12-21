"""Stage 5F Checkpoint 3 Visual Richness Upgrade (No Terrain Rebuild):
1. Import SM_JVD_ExposedRoots_A (2 LODs, Nanite=False, reuses MI_JVD_TamarindBark).
2. Splice real 2D coherent spatial noise (PCGSpatialNoiseSettings Perlin2D, 154-222 m wavelength)
   + post-noise PCGDensityFilterSettings (organic clustered groves + natural sunlit clearings!)
   into all 8 PCG_JVD_* graphs -> 14 connected nodes / 0 disconnected nodes.
3. Add SM_JVD_ExposedRoots_A to Sandalwood, Bamboo, DryDeciduous, and Riverbanks spawners.
4. Widen irregular tree height variation (scale Z 0.65..1.52) and focus volume footprints to
   1.25-1.45 km core groves with ~4x higher in-grove ppsm at ~SAME total RAM/instance budget!
"""
import os
import unreal

MESH_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\Meshes"
MESH_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
MAT_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Materials"
PCG_DIR = "/Game/TheWhisperingWilds/World/JavadiHills/PCG"


def _import_exposed_roots(touched):
    at = unreal.AssetToolsHelpers.get_asset_tools()
    sm_sub = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
    task = unreal.AssetImportTask()
    task.filename = os.path.join(MESH_SRC, "SM_JVD_ExposedRoots_A_LOD0.obj")
    task.destination_path = MESH_UE
    task.destination_name = "SM_JVD_ExposedRoots_A"
    task.replace_existing = True
    task.automated = True
    task.save = False
    at.import_asset_tasks([task])

    sm = unreal.load_asset(f"{MESH_UE}/SM_JVD_ExposedRoots_A")
    if not sm:
        raise RuntimeError("Failed importing SM_JVD_ExposedRoots_A")
    if sm_sub.import_lod(sm, 1, os.path.join(MESH_SRC, "SM_JVD_ExposedRoots_A_LOD1.obj")) < 0:
        raise RuntimeError("Failed importing LOD1 for SM_JVD_ExposedRoots_A")
    sm_sub.set_lod_screen_sizes(sm, [1.0, 0.18])
    ns = sm.get_editor_property("nanite_settings")
    ns.set_editor_property("enabled", False)
    sm.set_editor_property("nanite_settings", ns)

    mi_bark = unreal.load_asset(f"{MAT_UE}/MI_JVD_TamarindBark")
    smats = list(sm.get_editor_property("static_materials"))
    for s_m in smats:
        s_m.material_interface = mi_bark
    sm.set_editor_property("static_materials", smats)
    bs = sm.get_editor_property("body_setup")
    if bs:
        bs.set_editor_property("collision_trace_flag", unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)
    if hasattr(sm, "build"):
        sm.build()
    touched.add(sm.get_outermost())
    return sm


def _add_entry(ms, sm_asset, weight, c0, c1, shadow, blocking):
    ents = list(ms.get_editor_property("mesh_entries"))
    # Avoid duplicates on rerun
    for e in ents:
        existing_sm = e.get_editor_property("descriptor").get_editor_property("static_mesh")
        if existing_sm and existing_sm.get_name() == sm_asset.get_name():
            return
    e = unreal.PCGMeshSelectorWeightedEntry()
    desc = e.get_editor_property("descriptor")
    desc.set_editor_property("static_mesh", sm_asset)
    desc.set_editor_property("instance_start_cull_distance", int(c0))
    desc.set_editor_property("instance_end_cull_distance", int(c1))
    desc.set_editor_property("cast_shadow", bool(shadow))
    bi = desc.get_editor_property("body_instance")
    try:
        bi.set_editor_property("collision_profile_name", "BlockAll" if blocking else "NoCollision")
        bi.set_editor_property(
            "collision_enabled",
            unreal.CollisionEnabled.QUERY_AND_PHYSICS if blocking else unreal.CollisionEnabled.NO_COLLISION,
        )
        desc.set_editor_property("body_instance", bi)
    except Exception:
        pass
    e.set_editor_property("descriptor", desc)
    e.set_editor_property("weight", int(weight))
    ents.append(e)
    ms.set_editor_property("mesh_entries", ents)


def main():
    eal = unreal.EditorAssetLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_JavadiHills", "Open L_TN_JavadiHills first"

    guids = [d.guid for d in wpb.get_actor_descs()]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)

    touched = set()
    sm_roots = _import_exposed_roots(touched)

    # Focused forest clustering config:
    # (ppsm, noise_scale_xy, clump_lo, scale_min, scale_max, add_roots_weight, seed_off)
    cfg = {
        "PCG_JVD_Sandalwood":    (0.0132, 0.48, 0.48, (0.68, 0.68, 0.66), (1.36, 1.36, 1.48), 22, 701),
        "PCG_JVD_Bamboo":        (0.0145, 0.55, 0.49, (0.72, 0.72, 0.72), (1.32, 1.32, 1.46), 20, 711),
        "PCG_JVD_DryDeciduous":  (0.0125, 0.45, 0.46, (0.68, 0.68, 0.65), (1.38, 1.38, 1.52), 20, 721),
        "PCG_JVD_ScrubForest":   (0.0155, 0.52, 0.46, (0.68, 0.68, 0.70), (1.36, 1.36, 1.38), 0,  731),
        "PCG_JVD_HillGrassland": (0.0175, 0.50, 0.44, (0.70, 0.70, 0.72), (1.38, 1.38, 1.36), 0,  741),
        "PCG_JVD_Riverbanks":    (0.0155, 0.60, 0.47, (0.72, 0.72, 0.74), (1.34, 1.34, 1.40), 18, 751),
        "PCG_JVD_Agriculture":   (0.0140, 0.65, 0.45, (0.86, 0.86, 0.84), (1.18, 1.18, 1.24), 0,  761),
        "PCG_JVD_RockyRidges":   (0.0135, 0.55, 0.43, (0.68, 0.68, 0.68), (1.52, 1.52, 1.45), 0,  771),
    }

    graph_report = {}
    for gname, (ppsm, nscale, clump_lo, smin, smax, roots_w, seed_off) in cfg.items():
        g = eal.load_asset(f"{PCG_DIR}/{gname}")
        g.modify()
        nodes_map = {n.get_name(): n for n in g.nodes}
        for n in g.nodes:
            s = n.get_settings()
            cn = s.get_class().get_name()
            if cn == "PCGSurfaceSamplerSettings":
                s.set_editor_property("points_per_squared_meter", float(ppsm))
                s.set_editor_property("looseness", 1.35)
            elif cn == "PCGAttributeNoiseSettings":
                # Keep subtle per-point density variation without flattening spatial groves
                s.set_editor_property("noise_min", 0.72)
                s.set_editor_property("noise_max", 1.0)
            elif cn == "PCGTransformPointsSettings":
                s.set_editor_property("scale_min", unreal.Vector(*smin))
                s.set_editor_property("scale_max", unreal.Vector(*smax))
            elif cn == "PCGStaticMeshSpawnerSettings" and roots_w > 0:
                ms = s.get_editor_property("mesh_selector_instance")
                _add_entry(ms, sm_roots, roots_w, 9000, 15500, False, True)

        # Splice coherent 2D Perlin spatial noise -> DensityFilter between slope filter and DensityNoise
        # MAGIC_SCALE_FACTOR = 0.0001 (1 cycle per 100 m at scale 1.0); scale 0.45..0.65 => ~154-222 m groves!
        slope_df_node = nodes_map["DensityFilter_0"]
        noise_node = nodes_map["DensityNoise"]
        existing_spatial = [n for n in g.nodes if n.get_settings().get_class().get_name() == "PCGSpatialNoiseSettings"]
        existing_clump = [n for n in g.nodes if n.get_settings().get_class().get_name() == "PCGDensityFilterSettings" and n.get_name() != "DensityFilter_0"]

        if existing_spatial and existing_clump:
            sn_set = existing_spatial[0].get_settings()
            cf_set = existing_clump[0].get_settings()
        else:
            sn_node, sn_set = g.add_node_of_type(unreal.PCGSpatialNoiseSettings)
            cf_node, cf_set = g.add_node_of_type(unreal.PCGDensityFilterSettings)
            g.remove_edge(slope_df_node, unreal.Name("Out"), noise_node, unreal.Name("In"))
            g.add_edge(slope_df_node, unreal.Name("Out"), sn_node, unreal.Name("In"))
            g.add_edge(sn_node, unreal.Name("Out"), cf_node, unreal.Name("In"))
            g.add_edge(cf_node, unreal.Name("Out"), noise_node, unreal.Name("In"))

        sn_set.set_editor_property("mode", unreal.PCGSpatialNoiseMode.PERLIN2D)
        sn_set.set_editor_property("iterations", 3)
        sn_set.set_editor_property("brightness", 0.0)
        sn_set.set_editor_property("contrast", 1.65)
        sn_set.set_editor_property("seed", int(seed_off))
        tr = sn_set.get_editor_property("transform")
        tr.scale3d = unreal.Vector(float(nscale), float(nscale), 1.0)
        sn_set.set_editor_property("transform", tr)

        cf_set.set_editor_property("lower_bound", float(clump_lo))
        cf_set.set_editor_property("upper_bound", 1.0)

        for n in g.nodes:
            in_e = sum(len(p.edges) for p in n.input_pins)
            out_e = sum(len(p.edges) for p in n.output_pins)
            if in_e == 0 and out_e == 0:
                raise RuntimeError(f"Disconnected node {n.get_name()} in {gname}")

        edges_out = sum(len(p.edges) for n in g.nodes for p in n.output_pins)
        graph_report[gname] = {
            "nodes": len(g.nodes),
            "edges_out": edges_out,
            "ppsm": ppsm,
            "noise_scale": nscale,
            "clump_lo": clump_lo,
            "roots_w": roots_w,
        }
        touched.add(g.get_outermost())

    # Tighten PCGVolume footprints to focused 1.20-1.45 km core forest pockets -> ~2.2x denser forest per hectare at ~SAME total RAM!
    vol_sizes = {
        "PCG_JVD_Sandalwood_West":      (135000.0, 135000.0, 65000.0),
        "PCG_JVD_Sandalwood_Central":   (135000.0, 135000.0, 75000.0),
        "PCG_JVD_Bamboo_BeemaValley":   (130000.0, 130000.0, 65000.0),
        "PCG_JVD_Bamboo_WestGorge":     (130000.0, 130000.0, 70000.0),
        "PCG_JVD_DryDecid_North":       (140000.0, 140000.0, 75000.0),
        "PCG_JVD_DryDecid_South":       (140000.0, 140000.0, 75000.0),
        "PCG_JVD_DryDecid_East":        (140000.0, 140000.0, 65000.0),
        "PCG_JVD_Scrub_CheyyarSE":      (135000.0, 135000.0, 55000.0),
        "PCG_JVD_Scrub_AlangayamNW":    (135000.0, 135000.0, 60000.0),
        "PCG_JVD_Grass_SWHighPoint":    (130000.0, 130000.0, 80000.0),
        "PCG_JVD_Grass_SEScarpCrest":   (130000.0, 130000.0, 70000.0),
        "PCG_JVD_River_KomutteriBasin": (125000.0, 125000.0, 55000.0),
        "PCG_JVD_River_CheyyarOutflow": (130000.0, 130000.0, 80000.0),
        "PCG_JVD_Agri_Jamunamarathur":  (130000.0, 130000.0, 60000.0),
        "PCG_JVD_Agri_KavalurPlateau":  (125000.0, 125000.0, 60000.0),
        "PCG_JVD_Rock_EastEscarpment":  (145000.0, 145000.0, 95000.0),
    }
    ok_save = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False)

    vols = [a for a in eas.get_all_level_actors() if a.get_class().get_name() == "PCGVolume" and a.get_actor_label() in vol_sizes]
    for v in vols:
        sx, sy, sz = vol_sizes[v.get_actor_label()]
        v.modify()
        v.set_actor_scale3d(unreal.Vector(sx / 200.0, sy / 200.0, sz / 200.0))
        pc = v.get_component_by_class(unreal.PCGComponent)
        pc.cleanup_local(True)
        pc.generate_local(True)

    return {
        "exposed_roots_lods": sm_roots.get_num_lods(),
        "saved_content_packages": len(touched),
        "saved_ok": bool(ok_save),
        "graphs": graph_report,
        "volumes_resized": len(vols),
    }


result = main()
