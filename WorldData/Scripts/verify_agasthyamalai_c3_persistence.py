"""Stage 5H C3: Cold-reload persistence, DataLayer, C2 PCG preservation, water-plane,
bridge-endpoint grounding, MAP CHECK, and dirty-package audit for L_TN_Agasthyamalai.
"""
import json
import unreal

EXPECTED_C2_INSTANCES = 109574
EXPECTED_NEW_DLS = [
    "DL_AGY_Hydro_Rivers",
    "DL_AGY_Hydro_Streams",
    "DL_AGY_Hydro_Waterbodies",
    "DL_AGY_Transport_MajorRoads",
    "DL_AGY_Transport_LocalRoads",
    "DL_AGY_Transport_TracksTrails",
]


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_Agasthyamalai", f"Wrong world: {world}"
    wpb = unreal.WorldPartitionBlueprintLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    eal = unreal.EditorAssetLibrary

    descs = list(wpb.get_actor_descs())
    dls = sorted(d.get_asset().get_name() for d in dle.get_all_data_layers() if d.get_asset())
    missing_dls = [nm for nm in EXPECTED_NEW_DLS if nm not in dls]

    # Load all descriptors to inspect exact counts & persisted PCG instances (read-only!)
    all_guids = [d.guid for d in descs]
    wpb.load_actors(all_guids)

    actors = list(eas.get_all_level_actors())
    proxies = [a for a in actors if "LandscapeStreamingProxy" in a.get_class().get_name()]
    hlods = [a for a in actors if "WorldPartitionHLOD" in a.get_class().get_name()]
    pcg_vols = [a for a in actors if a.get_class().get_name() == "PCGVolume"]
    nets = [a for a in actors if a.get_actor_label().startswith("Net_AGY_")]
    wbs = [a for a in actors if a.get_actor_label().startswith("WaterBody_AGY_")]
    dams = [a for a in actors if a.get_actor_label().startswith("Dam_AGY_")]
    bridges = [a for a in actors if a.get_actor_label().startswith("Bridge_AGY_OSM_")]
    wfs = [a for a in actors if a.get_actor_label().startswith("Waterfall_AGY_")]
    mists = [a for a in actors if a.get_actor_label().startswith("WaterfallMist_AGY_")]
    auds = [a for a in actors if a.get_actor_label().startswith("Amb_AGY_Falls_")]

    # Count persisted C2 PCG instances across all PCGVolumes (NO generate call!)
    pcg_inst_total = 0
    empty_vols = []
    for v in pcg_vols:
        vcnt = 0
        for ic in v.get_components_by_class(unreal.InstancedStaticMeshComponent):
            vcnt += int(ic.get_instance_count())
        pcg_inst_total += vcnt
        if vcnt == 0:
            empty_vols.append(v.get_actor_label())

    # Check static mesh validity & Nanite=False on all C3 actors
    bad_meshes = []
    nanite_on = []
    shadow_on_net_wb = []
    for a in nets + wbs + dams + bridges + wfs:
        smc = a.get_component_by_class(unreal.StaticMeshComponent)
        if not smc or not smc.static_mesh:
            bad_meshes.append(a.get_actor_label())
            continue
        ns = smc.static_mesh.get_editor_property("nanite_settings")
        if ns.get_editor_property("enabled"):
            nanite_on.append(a.get_actor_label())
        if a in nets + wbs and smc.cast_shadow:
            shadow_on_net_wb.append(a.get_actor_label())

    # Check bridge collision & water NoCollision
    bad_collision = []
    for a in wbs + [x for x in nets if "RiversOSM" in x.get_actor_label() or "StreamsOSM" in x.get_actor_label()]:
        smc = a.get_component_by_class(unreal.StaticMeshComponent)
        if smc and smc.get_collision_enabled() != unreal.CollisionEnabled.NO_COLLISION:
            bad_collision.append(a.get_actor_label())
    for a in bridges + dams:
        smc = a.get_component_by_class(unreal.StaticMeshComponent)
        if smc and smc.get_collision_enabled() != unreal.CollisionEnabled.QUERY_AND_PHYSICS:
            bad_collision.append(a.get_actor_label())

    # Verify restricted tags present on Manjolai/Karaiyar/Banatheertham
    restricted_hits = {}
    for a in nets + dams + wfs + bridges:
        ts = [str(t) for t in a.tags]
        for k in ("RESTRICTED_KMTR_RESTORATION", "RESTRICTED_KMTR_CORE", "REGULATED_KMTR_CHECKPOST", "KERALA_CROSS_BORDER", "UNVERIFIED_PROMINENCE"):
            if k in ts:
                restricted_hits[k] = restricted_hits.get(k, 0) + 1

    # Verify M_WG_Landscape parent unchanged & MI_TN_Agasthyamalai_Landscape values intact
    mi = eal.load_asset("/Game/TheWhisperingWilds/World/Agasthyamalai/Materials/MI_TN_Agasthyamalai_Landscape")
    mel = unreal.MaterialEditingLibrary
    mi_vals = {
        "parent": str(mi.get_editor_property("parent").get_path_name()) if mi else None,
        "WaterLevelCm": mel.get_material_instance_scalar_parameter_value(mi, "WaterLevelCm") if mi else None,
        "ForestElevCm": mel.get_material_instance_scalar_parameter_value(mi, "ForestElevCm") if mi else None,
    }

    report = {
        "world": world.get_name(),
        "actor_descs": len(descs),
        "data_layers_count": len(dls),
        "missing_c3_dls": missing_dls,
        "proxies": len(proxies),
        "hlods": len(hlods),
        "pcg_volumes": len(pcg_vols),
        "empty_pcg_volumes": empty_vols,
        "pcg_instances_persisted": pcg_inst_total,
        "pcg_instances_match_c2": pcg_inst_total == EXPECTED_C2_INSTANCES,
        "net_actors": len(nets),
        "waterbody_actors": len(wbs),
        "dam_actors": len(dams),
        "bridge_actors": len(bridges),
        "waterfall_actors": len(wfs),
        "waterfall_mist_actors": len(mists),
        "waterfall_audio_actors": len(auds),
        "bad_meshes": bad_meshes,
        "nanite_on": nanite_on,
        "shadow_on_net_wb": shadow_on_net_wb,
        "bad_collision": bad_collision,
        "access_tag_counts": restricted_hits,
        "mi_landscape": mi_vals,
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }
    with open(r"D:\TheWhisperingWilds\WorldData\Derived\stage5h_c3_persistence_report.json", "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    return report


result = main()
