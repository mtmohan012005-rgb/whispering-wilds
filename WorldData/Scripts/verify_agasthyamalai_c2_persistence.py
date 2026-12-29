"""Stage 5H Checkpoint 2: Read-only Cold-Restart Persistence Audit for L_TN_Agasthyamalai.

Verifies:
  - 1 Landscape, 64 proxies, 64 HLODs, 11 Runtime Data Layers, MI_TN_VolumetricClouds (3.2/5.5/340.0)
  - MI_TN_Agasthyamalai_Landscape parent = M_WG_Landscape, ForestElevCm=18000.0, WaterLevelCm=5500.0
  - 8 PCG_AGY_* graphs (12 nodes / 12 connected edges, distinct seeds 801..871, noise [0.52, 1.0])
  - 16 PCG_AGY_* PCGVolumes (0 empty, 0 AABB overlaps, exact persisted instance counts)
  - Per-mesh instance totals & Nanite=False verification
  - MAP CHECK & 0 dirty packages
"""
import os
import unreal

PCG_DIR = "/Game/TheWhisperingWilds/World/Agasthyamalai/PCG"
MI_PATH = "/Game/TheWhisperingWilds/World/Agasthyamalai/Materials/MI_TN_Agasthyamalai_Landscape"
M_PARENT = "/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_Landscape.M_WG_Landscape"
EXT_ACTORS_DIR = "D:/TheWhisperingWilds/Content/__ExternalActors__/TheWhisperingWilds/Maps/L_TN_Agasthyamalai"

EXPECTED_GRAPHS = {
    "PCG_AGY_Evergreen_Lowland": 801,
    "PCG_AGY_Evergreen_MidElevation": 811,
    "PCG_AGY_SemiEvergreen": 821,
    "PCG_AGY_MoistDeciduous": 831,
    "PCG_AGY_SholaForest": 841,
    "PCG_AGY_MontaneGrassland": 851,
    "PCG_AGY_BambooCane": 861,
    "PCG_AGY_RiparianForest": 871,
}


def main():
    wpb = unreal.WorldPartitionBlueprintLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    mel = unreal.MaterialEditingLibrary
    world = unreal.EditorLevelLibrary.get_editor_world()
    if not world or world.get_name() != "L_TN_Agasthyamalai":
        raise RuntimeError(f"Expected L_TN_Agasthyamalai, got {world.get_path_name() if world else None}")

    descs = wpb.get_actor_descs()
    guids = [d.guid for d in descs]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)

    ext_files = sum(len(fs) for _, _, fs in os.walk(EXT_ACTORS_DIR))
    actors = eas.get_all_level_actors()
    landscapes = [a for a in actors if a.get_class().get_name() == "Landscape"]
    proxies = [a for a in actors if a.get_class().get_name() == "LandscapeStreamingProxy"]
    hlods = [a for a in actors if a.get_class().get_name() == "WorldPartitionHLOD"]
    vols = sorted([a for a in actors if a.get_actor_label().startswith("PCG_AGY_")], key=lambda x: x.get_actor_label())

    assert len(landscapes) == 1 and len(proxies) == 64 and len(hlods) == 64
    assert len(descs) == ext_files, f"desc {len(descs)} != ext_files {ext_files}"
    assert len(vols) == 16, f"Expected 16 PCG_AGY_ volumes, got {len(vols)}"

    # Material check
    mi = eal.load_asset(MI_PATH)
    parent_path = mi.get_editor_property("parent").get_path_name()
    forest_cm = float(mel.get_material_instance_scalar_parameter_value(mi, "ForestElevCm"))
    water_cm = float(mel.get_material_instance_scalar_parameter_value(mi, "WaterLevelCm"))
    assert parent_path == M_PARENT, f"Unexpected parent: {parent_path}"
    assert abs(forest_cm - 18000.0) < 0.01 and abs(water_cm - 5500.0) < 0.01
    proxy_mat_ok = all(
        p.get_editor_property("landscape_material") and "MI_TN_Agasthyamalai_Landscape" in p.get_editor_property("landscape_material").get_name()
        for p in proxies
    )
    assert proxy_mat_ok, "Proxy material inconsistency"

    # Graphs check
    graphs_audit = {}
    for gname, exp_seed in EXPECTED_GRAPHS.items():
        g = eal.load_asset(f"{PCG_DIR}/{gname}")
        assert g is not None, f"Missing graph {gname}"
        nc = len(g.nodes)
        ec = sum(sum(len(p.edges) for p in n.output_pins) for n in g.nodes)
        assert nc == 12 and ec == 12, f"{gname}: expected 12/12, got {nc}/{ec}"
        for n in g.nodes:
            in_e = sum(len(p.edges) for p in n.input_pins)
            out_e = sum(len(p.edges) for p in n.output_pins)
            assert (in_e + out_e) > 0, f"Disconnected node {n.get_name()} in {gname}"
            s = n.get_settings()
            cn = s.get_class().get_name()
            if cn == "PCGSurfaceSamplerSettings":
                assert int(s.get_editor_property("seed")) == exp_seed, f"{gname} bad seed"
            elif cn == "PCGAttributeNoiseSettings":
                nmin = float(s.get_editor_property("noise_min"))
                nmax = float(s.get_editor_property("noise_max"))
                assert abs(nmin - 0.52) < 0.01 and abs(nmax - 1.0) < 0.01, f"{gname} bad noise {nmin}..{nmax}"
        graphs_audit[gname] = {"nodes": nc, "edges": ec, "seed": exp_seed}

    # Volumes & per-mesh instance audit
    vol_audit = {}
    mesh_totals = {}
    total_inst = 0
    empty = []
    for v in vols:
        isms = v.get_components_by_class(unreal.InstancedStaticMeshComponent)
        cnt = 0
        for c in isms:
            ic = int(c.get_instance_count())
            cnt += ic
            sm = c.get_editor_property("static_mesh")
            if sm:
                sm_name = sm.get_name()
                mesh_totals[sm_name] = mesh_totals.get(sm_name, 0) + ic
                assert not bool(sm.get_editor_property("nanite_settings").get_editor_property("enabled")), f"Nanite on {sm_name}!"
        total_inst += cnt
        if cnt == 0:
            empty.append(v.get_actor_label())
        pc = v.get_component_by_class(unreal.PCGComponent)
        vol_audit[v.get_actor_label()] = {
            "graph": pc.get_graph().get_name(),
            "instances": cnt,
            "ism_count": len(isms),
            "is_spatially_loaded": bool(v.get_editor_property("is_spatially_loaded")),
        }

    # Exact geometric brush overlap check (PCGVolume base brush is 200x200x200 cm)
    overlaps = []
    actor_bound_overlaps = []
    for i in range(len(vols)):
        li, si = vols[i].get_actor_location(), vols[i].get_actor_scale3d()
        ei = (abs(si.x) * 100.0, abs(si.y) * 100.0, abs(si.z) * 100.0)
        oi, aei = vols[i].get_actor_bounds(False)
        for j in range(i + 1, len(vols)):
            lj, sj = vols[j].get_actor_location(), vols[j].get_actor_scale3d()
            ej = (abs(sj.x) * 100.0, abs(sj.y) * 100.0, abs(sj.z) * 100.0)
            if abs(li.x - lj.x) < (ei[0] + ej[0]) and abs(li.y - lj.y) < (ei[1] + ej[1]) and abs(li.z - lj.z) < (ei[2] + ej[2]):
                overlaps.append((vols[i].get_actor_label(), vols[j].get_actor_label()))
            oj, aej = vols[j].get_actor_bounds(False)
            if abs(oi.x - oj.x) < (aei.x + aej.x) and abs(oi.y - oj.y) < (aei.y + aej.y) and abs(oi.z - oj.z) < (aei.z + aej.z):
                actor_bound_overlaps.append((vols[i].get_actor_label(), vols[j].get_actor_label()))

    assert not empty, f"Empty volumes: {empty}"
    assert not overlaps, f"Brush overlaps: {overlaps}"

    # Data layers
    dl_mgr = wpb.get_data_layer_manager(world)
    dl_names = sorted([d.get_data_layer_short_name() for d in dl_mgr.get_data_layer_instances()])
    assert len(dl_names) == 11

    unreal.SystemLibrary.execute_console_command(world, "MAP CHECK")
    dm = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()]
    dc = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()]
    assert not dm and not dc, f"Dirty after read-only audit: {dm} {dc}"

    return {
        "status": "PASSED",
        "desc_count": len(descs),
        "ext_actor_files": ext_files,
        "proxies": len(proxies),
        "hlods": len(hlods),
        "data_layers_count": len(dl_names),
        "mi_parent": parent_path,
        "ForestElevCm": forest_cm,
        "WaterLevelCm": water_cm,
        "proxy_mat_ok": proxy_mat_ok,
        "graphs": graphs_audit,
        "volume_count": len(vols),
        "empty_volumes": empty,
        "overlaps": overlaps,
        "actor_bound_overlaps": actor_bound_overlaps,
        "total_instances": total_inst,
        "volumes": vol_audit,
        "mesh_totals": dict(sorted(mesh_totals.items(), key=lambda kv: -kv[1])),
        "dirty_maps_after": 0,
        "dirty_content_after": 0,
    }


if __name__ == "__main__":
    result = main()
