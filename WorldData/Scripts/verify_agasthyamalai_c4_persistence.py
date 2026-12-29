"""Stage 5H C4: Cold-reload persistence, bilingual Tamil/English POI validation,
habitat non-overlap & zero-AI audit, NavMesh/NavModifier audit, C1-C3 intact audit,
and zero-dirty check on L_TN_Agasthyamalai.
"""
import json, math, unreal

EXPECTED_C2_INSTANCES = 109574
EXPECTED_C4_DLS = ["DL_AGY_Settlements", "DL_AGY_POIs", "DL_AGY_WildlifeHabitats"]
EXPECTED_BIOMES = {
    "EvergreenRainforest", "SemiEvergreen", "MoistDeciduous",
    "SholaForest", "MontaneGrassland", "BambooCane",
    "RiparianForest", "RockyMountain",
}


def _prop(a, name):
    try:
        return a.get_editor_property(name)
    except Exception:
        return None


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_Agasthyamalai", f"Wrong world: {world}"
    wpb = unreal.WorldPartitionBlueprintLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

    descs = list(wpb.get_actor_descs())
    dls = sorted(d.get_asset().get_name() for d in dle.get_all_data_layers() if d.get_asset())
    missing_dls = [nm for nm in EXPECTED_C4_DLS if nm not in dls]

    wpb.load_actors([d.guid for d in descs])
    actors = list(eas.get_all_level_actors())

    # C1-C3 preservation checks
    proxies = [a for a in actors if "LandscapeStreamingProxy" in a.get_class().get_name()]
    hlods = [a for a in actors if "WorldPartitionHLOD" in a.get_class().get_name()]
    pcg_vols = [a for a in actors if a.get_class().get_name() == "PCGVolume"]
    pcg_inst = 0
    empty_vols = []
    for v in pcg_vols:
        vc = sum(int(ic.get_instance_count()) for ic in v.get_components_by_class(unreal.InstancedStaticMeshComponent))
        pcg_inst += vc
        if vc == 0:
            empty_vols.append(v.get_actor_label())
    c3_nets = sum(1 for a in actors if a.get_actor_label().startswith("Net_AGY_"))
    c3_wbs = sum(1 for a in actors if a.get_actor_label().startswith("WaterBody_AGY_"))
    c3_dams = sum(1 for a in actors if a.get_actor_label().startswith("Dam_AGY_"))
    c3_bridges = sum(1 for a in actors if a.get_actor_label().startswith("Bridge_AGY_OSM_"))
    c3_wfs = sum(1 for a in actors if a.get_actor_label().startswith("Waterfall_AGY_"))

    # C4 checks
    set_props = [a for a in actors if a.get_actor_label().startswith("Set_AGY_")]
    lanterns = [a for a in actors if a.get_actor_label().startswith("Lantern_AGY_")]
    clear_zones = [a for a in actors if a.get_actor_label().startswith("ClearZone_AGY_")]
    amb_set = [a for a in actors if a.get_actor_label().startswith("Amb_AGY_Set_")]
    pois = [a for a in actors if a.get_actor_label().startswith("POI_AGY_")]
    habs = [a for a in actors if a.get_actor_label().startswith("HAB_AGY_")]
    nav_bounds = [a for a in actors if a.get_actor_label().startswith("NavMesh_AGY_")]
    nav_blocks = [a for a in actors if a.get_actor_label().startswith("NavBlock_AGY_")]
    recast = [a for a in actors if "RecastNavMesh" in a.get_class().get_name()]

    # Validate zero wildlife AI / Character pawns added
    extra_ai_chars = [a.get_actor_label() for a in actors if isinstance(a, unreal.Character) or "AIController" in a.get_class().get_name()]

    # Validate POIs (bilingual Tamil + English, RegionId, restricted flag)
    poi_table = []
    poi_bad = []
    for p in sorted(pois, key=lambda x: x.get_actor_label()):
        dn = str(_prop(p, "DisplayName") or "")
        ta = str(_prop(p, "TamilName") or "")
        reg = str(_prop(p, "RegionId") or "")
        elev = _prop(p, "ElevationMeters")
        is_real = bool(_prop(p, "bIsRealGeography"))
        is_disc = bool(_prop(p, "bDiscoveredByDefault"))
        tags = [str(t) for t in p.tags]
        loc = p.get_actor_location()
        has_tamil = any(0x0B80 <= ord(ch) <= 0x0BFF for ch in ta)
        if not dn or not has_tamil or reg != "TN_AGASTHYAMALAI_KMTR":
            poi_bad.append(p.get_actor_label())
        if "RESTRICTED_NO_FAST_TRAVEL" in tags and is_disc:
            poi_bad.append(p.get_actor_label() + ":restricted_discovered")
        poi_table.append({
            "id": p.get_actor_label(), "en": dn, "ta": ta, "real": is_real,
            "discovered": is_disc, "elev_m": elev,
            "loc_cm": [round(loc.x, 1), round(loc.y, 1), round(loc.z, 1)],
            "tags": tags,
        })

    # Validate habitats (all 8 biomes, zero overlaps, NoCollision, Tamil names)
    hab_table = []
    hab_biomes = set()
    hab_overlaps = []
    hab_bad_col = []
    for h in sorted(habs, key=lambda x: x.get_actor_label()):
        bt = str(_prop(h, "BiomeType") or "")
        ta = str(_prop(h, "TamilSpeciesName") or "")
        rad = float(_prop(h, "ZoneRadiusCm") or 0.0)
        hab_biomes.add(bt)
        loc = h.get_actor_location()
        sc = h.get_component_by_class(unreal.SphereComponent)
        if sc and sc.get_collision_enabled() != unreal.CollisionEnabled.NO_COLLISION:
            hab_bad_col.append(h.get_actor_label())
        hab_table.append({"id": h.get_actor_label(), "biome": bt, "ta": ta, "rad_m": round(rad / 100.0, 1), "loc_cm": [round(loc.x, 1), round(loc.y, 1), round(loc.z, 1)]})
    for i in range(len(hab_table)):
        for j in range(i + 1, len(hab_table)):
            a, b = hab_table[i], hab_table[j]
            d = math.hypot(a["loc_cm"][0] - b["loc_cm"][0], a["loc_cm"][1] - b["loc_cm"][1]) / 100.0
            if d < a["rad_m"] + b["rad_m"]:
                hab_overlaps.append((a["id"], b["id"], round(d, 1)))

    # Validate no Nanite enabled on settlement meshes
    nanite_on = []
    col_count = 0
    for a in set_props:
        smc = a.get_component_by_class(unreal.StaticMeshComponent)
        if smc and smc.static_mesh:
            ns = smc.static_mesh.get_editor_property("nanite_settings")
            if ns.get_editor_property("enabled"):
                nanite_on.append(a.get_actor_label())
            if smc.get_collision_enabled() != unreal.CollisionEnabled.NO_COLLISION:
                col_count += 1

    # Check NavModifierVolume area classes
    nav_block_info = []
    for nb in sorted(nav_blocks, key=lambda x: x.get_actor_label()):
        ac = _prop(nb, "area_class")
        nav_block_info.append({"label": nb.get_actor_label(), "area_class": str(ac.get_name()) if ac else None})

    # Validate zero Kani ancestral village names exposed
    kani_hits = [a.get_actor_label() for a in pois + set_props if any(k in a.get_actor_label().lower() for k in ("inchikuzhi", "mayilar", "kani"))]

    report = {
        "world": world.get_name(),
        "actor_descs": len(descs),
        "data_layers_count": len(dls),
        "missing_c4_dls": missing_dls,
        "c1_c3_intact": {
            "proxies": len(proxies),
            "hlods": len(hlods),
            "pcg_volumes": len(pcg_vols),
            "empty_pcg_volumes": empty_vols,
            "pcg_instances": pcg_inst,
            "pcg_match_c2": pcg_inst == EXPECTED_C2_INSTANCES,
            "nets": c3_nets, "waterbodies": c3_wbs, "dams": c3_dams, "bridges": c3_bridges, "waterfalls": c3_wfs,
        },
        "c4_counts": {
            "settlement_props": len(set_props),
            "settlement_colliding": col_count,
            "lanterns": len(lanterns),
            "clear_zones": len(clear_zones),
            "ambient_audio": len(amb_set),
            "pois": len(pois),
            "habitats": len(habs),
            "nav_bounds": len(nav_bounds),
            "nav_blocks": len(nav_blocks),
            "recast_navmesh": len(recast),
            "extra_ai_chars": extra_ai_chars,
        },
        "poi_bad": poi_bad,
        "missing_biomes": sorted(EXPECTED_BIOMES - hab_biomes),
        "hab_overlaps": hab_overlaps,
        "hab_bad_col": hab_bad_col,
        "nanite_on_settlements": nanite_on,
        "kani_exposure_hits": kani_hits,
        "nav_blocks": nav_block_info,
        "pois": poi_table,
        "habitats": hab_table,
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }
    with open(r"D:\TheWhisperingWilds\WorldData\Derived\stage5h_c4_persistence_report.json", "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2, ensure_ascii=False)
    return {k: v for k, v in report.items() if k not in ("pois", "habitats")}


result = main()
