"""Reimport the 15 Y-negated network meshes and 4 lake meshes, deepen the 4 water MIs,
save the 23 content packages, verify bounding-box exact match against OBJ (x,-y,z),
and run line-trace conformity checks across real OSM road, stream, and river coordinates.
"""
import json
import pathlib
import unreal

NET_UE = "/Game/TheWhisperingWilds/World/JavadiHills/NetworkMeshes"
MESH_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
MAT_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Materials"
MESH_SRC = pathlib.Path(r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\TransportHydroMeshes")
NET_MAN = json.loads(pathlib.Path(r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\NetworkMeshes\javadi_c4_network_manifest.json").read_text(encoding="utf-8"))
DATA = json.loads(pathlib.Path(r"D:\TheWhisperingWilds\WorldData\Derived\javadi_hydro_roads.json").read_text(encoding="utf-8"))


def _obj_bb_expected(p):
    xs, ys, zs = [], [], []
    for ln in pathlib.Path(p).read_text(encoding="utf-8").splitlines():
        if ln.startswith("v "):
            _, x, y, z = ln.split()
            xs.append(float(x))
            ys.append(-float(y))
            zs.append(float(z))
    return [round(min(xs), 1), round(min(ys), 1), round(min(zs), 1), round(max(xs), 1), round(max(ys), 1), round(max(zs), 1)]


def _trace_stack(world, x, y, ignore_actors=None):
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(x, y, 220000.0),
        unreal.Vector(x, y, -20000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        ignore_actors or [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    if hit and hit.to_tuple()[0]:
        t = hit.to_tuple()
        # t[4]=location, t[6]=impact_normal, t[9]=hit_actor
        return (float(t[4].z), str(t[9].get_actor_label()) if t[9] else "", round(float(t[6].z), 3))
    return None


def main():
    eal = unreal.EditorAssetLibrary
    mel = unreal.MaterialEditingLibrary
    at = unreal.AssetToolsHelpers.get_asset_tools()
    wpb = unreal.WorldPartitionBlueprintLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_JavadiHills", f"Unexpected world: {world}"

    touched = set()

    # 1. Update 4 water MIs to deeper natural slate-teal (no bright pastel sky-cyan)
    water_mis = [
        ("MI_JVD_Water_River",       (0.02, 0.11, 0.18), 0.18, 0.55, 0.04),
        ("MI_JVD_Water_Stream",      (0.04, 0.16, 0.21), 0.20, 0.50, 0.03),
        ("MI_JVD_Water_DEMInferred", (0.11, 0.22, 0.26), 0.28, 0.38, 0.01),
        ("MI_JVD_Water_Lake",        (0.015, 0.085, 0.145), 0.16, 0.58, 0.04),
    ]
    for mn, (r, g, b), rgh, spc, met in water_mis:
        mi = eal.load_asset(f"{MAT_UE}/{mn}")
        mel.set_material_instance_vector_parameter_value(mi, "BaseColor", unreal.LinearColor(r, g, b, 1.0))
        mel.set_material_instance_scalar_parameter_value(mi, "Roughness", float(rgh))
        mel.set_material_instance_scalar_parameter_value(mi, "Specular", float(spc))
        mel.set_material_instance_scalar_parameter_value(mi, "Metallic", float(met))
        mel.update_material_instance(mi)
        touched.add(mi.get_outermost())

    # 2. Reimport 15 Y-negated network meshes
    for entry in NET_MAN:
        mname = entry["mesh_name"]
        task = unreal.AssetImportTask()
        task.filename = entry["obj_path"]
        task.destination_path = NET_UE
        task.destination_name = mname
        task.replace_existing = True
        task.automated = True
        task.save = False
        at.import_asset_tasks([task])

        sm = eal.load_asset(f"{NET_UE}/{mname}")
        ns = sm.get_editor_property("nanite_settings")
        ns.set_editor_property("enabled", False)
        sm.set_editor_property("nanite_settings", ns)

        mi = eal.load_asset(f"{MAT_UE}/{entry['mi_name']}")
        smats = list(sm.get_editor_property("static_materials"))
        for slot in smats:
            slot.material_interface = mi
        sm.set_editor_property("static_materials", smats)

        bs = sm.get_editor_property("body_setup")
        if bs:
            bs.set_editor_property(
                "collision_trace_flag",
                unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE if entry["blocking"] else unreal.CollisionTraceFlag.CTF_USE_DEFAULT,
            )
        if hasattr(sm, "build"):
            sm.build()
        touched.add(sm.get_outermost())

    # 3. Reimport all 7 TransportHydroMeshes (3 modular + 4 real-polygon lakes)
    mesh_specs = [
        ("SM_JVD_RoadRibbon_A",   2, "MI_JVD_Road_Asphalt", True),
        ("SM_JVD_WaterRibbon_A",  2, "MI_JVD_Water_River",  False),
        ("SM_JVD_BridgeDeck_A",   2, "MI_JVD_Bridge_Stone", True),
        ("SM_JVD_Lake_387470791", 1, "MI_JVD_Water_Lake",   False),
        ("SM_JVD_Lake_387470792", 1, "MI_JVD_Water_Lake",   False),
        ("SM_JVD_Lake_531561049", 1, "MI_JVD_Water_Lake",   False),
        ("SM_JVD_Lake_Komutteri", 1, "MI_JVD_Water_Lake",   False),
    ]
    sm_sub = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
    lake_names = [s[0] for s in mesh_specs]
    for mn, nlods, def_mi, blocking in mesh_specs:
        task = unreal.AssetImportTask()
        task.filename = str(MESH_SRC / f"{mn}_LOD0.obj")
        task.destination_path = MESH_UE
        task.destination_name = mn
        task.replace_existing = True
        task.automated = True
        task.save = False
        at.import_asset_tasks([task])

        sm = eal.load_asset(f"{MESH_UE}/{mn}")
        if nlods >= 2:
            sm_sub.import_lod(sm, 1, str(MESH_SRC / f"{mn}_LOD1.obj"))
            sm_sub.set_lod_screen_sizes(sm, [1.0, 0.22])
        ns = sm.get_editor_property("nanite_settings")
        ns.set_editor_property("enabled", False)
        sm.set_editor_property("nanite_settings", ns)
        mi_obj = eal.load_asset(f"{MAT_UE}/{def_mi}")
        smats = list(sm.get_editor_property("static_materials"))
        for slot in smats:
            slot.material_interface = mi_obj
        sm.set_editor_property("static_materials", smats)
        bs = sm.get_editor_property("body_setup")
        if bs:
            bs.set_editor_property(
                "collision_trace_flag",
                unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE if blocking else unreal.CollisionTraceFlag.CTF_USE_DEFAULT,
            )
        if hasattr(sm, "build"):
            sm.build()
        touched.add(sm.get_outermost())

    saved_ok = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False)

    # Save any dirty ExternalActor packages touched by mesh rebuild!
    dirty_m = unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()
    saved_maps_ok = unreal.EditorLoadingAndSavingUtils.save_packages(dirty_m, False) if dirty_m else True

    # 4. Exact bounding-box comparison vs OBJ (x, -y, z)
    max_bb_err = 0.0
    bb_errors = {}
    for entry in NET_MAN:
        sm = eal.load_asset(f"{NET_UE}/{entry['mesh_name']}")
        b = sm.get_bounding_box()
        exp = _obj_bb_expected(entry["obj_path"])
        got = [round(b.min.x, 1), round(b.min.y, 1), round(b.min.z, 1), round(b.max.x, 1), round(b.max.y, 1), round(b.max.z, 1)]
        err = round(max(abs(a - c) for a, c in zip(exp, got)), 2)
        if err > max_bb_err:
            max_bb_err = err
        if err > 1.0:
            bb_errors[entry["mesh_name"]] = {"exp": exp, "got": got, "err": err}
    for mn in lake_names:
        sm = eal.load_asset(f"{MESH_UE}/{mn}")
        b = sm.get_bounding_box()
        exp = _obj_bb_expected(MESH_SRC / f"{mn}_LOD0.obj")
        got = [round(b.min.x, 1), round(b.min.y, 1), round(b.min.z, 1), round(b.max.x, 1), round(b.max.y, 1), round(b.max.z, 1)]
        err = round(max(abs(a - c) for a, c in zip(exp, got)), 2)
        if err > max_bb_err:
            max_bb_err = err
        if err > 1.0:
            bb_errors[mn] = {"exp": exp, "got": got, "err": err}

    # 5. Load Landscape + C4 actors and line-trace real OSM road/river/lake coords!
    descs = wpb.get_actor_descs()
    guids = [d.guid for d in descs if "Landscape" in str(d.label) or "Net_JVD_" in str(d.label) or "WaterBody_JVD_" in str(d.label) or "Bridge_JVD_" in str(d.label)]
    wpb.load_actors(guids)

    all_actors = {a.get_actor_label(): a for a in eas.get_all_level_actors()}

    # 5a. Roads (blocking collision -> trace directly hits Net_JVD_*)
    road_checks = []
    for grp_name, way_list in [("major", DATA["major_roads"]), ("local", DATA["local_roads"]), ("track", DATA["tracks_trails"])]:
        step = max(1, len(way_list) // 3)
        for w in way_list[::step][:3]:
            seg = w["segments_cm"][0]
            px, py = seg[len(seg) // 2]
            h1 = _trace_stack(world, px, py)
            ign = [all_actors[h1[1]]] if (h1 and h1[1] in all_actors and h1[1].startswith("Net_JVD_")) else []
            ht = _trace_stack(world, px, py, ign) if ign else h1
            road_checks.append({
                "grp": grp_name,
                "id": w["id"],
                "top_actor": h1[1] if h1 else None,
                "norm_z": h1[2] if h1 else None,
                "dz_cm": round(h1[0] - ht[0], 1) if (h1 and ht) else None,
            })

    # 5b. Non-blocking water meshes (verify bounding-box center & Z relative to terrain + check SH215 shot point!)
    sh_h = _trace_stack(world, 797174.0, 47476.0)
    sh_ign = [all_actors[sh_h[1]]] if (sh_h and sh_h[1] in all_actors and sh_h[1].startswith("Net_JVD_")) else []
    sh_t = _trace_stack(world, 797174.0, 47476.0, sh_ign) if sh_ign else sh_h

    # 5c. Check if any WaterBody actor Z needs adjustment against re-oriented terrain rim
    lake_checks = []
    for wb in DATA["waterbodies"]:
        cx, cy = wb["center_cm"]
        ht_c = _trace_stack(world, cx, cy)
        rim_zs = sorted(r[0] for p in wb["polygon_cm"] for r in [_trace_stack(world, p[0], p[1])] if r)
        wname = "WaterBody_JVD_Lake_Komutteri" if wb["id"] == "ref_komutteri_lake" else f"WaterBody_JVD_Lake_{wb['osm_id']}"
        act = all_actors.get(wname)
        lz = act.get_actor_location().z if act else None
        lake_checks.append({
            "name": wname,
            "center_terr_z": round(ht_c[0], 1) if ht_c else None,
            "rim_min": round(rim_zs[0], 1) if rim_zs else None,
            "rim_med": round(rim_zs[len(rim_zs) // 2], 1) if rim_zs else None,
            "lake_z": round(lz, 1) if lz is not None else None,
        })

    return {
        "saved_packages": len(touched),
        "saved_ok": bool(saved_ok),
        "saved_maps_count": len(dirty_m),
        "saved_maps_ok": bool(saved_maps_ok),
        "max_bb_err_cm": round(max_bb_err, 2),
        "bb_errors": bb_errors,
        "sh215_shot_point": {"top": sh_h, "terr": sh_t},
        "road_checks": road_checks,
        "lake_checks": lake_checks,
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }


result = main()
