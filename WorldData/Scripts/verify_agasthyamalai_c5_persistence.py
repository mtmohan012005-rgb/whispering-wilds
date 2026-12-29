"""Stage 5H C5: Read-only cold-reload persistence check for L_TN_Agasthyamalai
(C1-C4 intact + C5 shared Day/Night, Weather, WeatherFX, Audio, SkyDome, PPV,
VolumetricCloud config, T_AGY_WorldMap_Atlas, DA_Region_Agasthyamalai_KMTR unregistered,
DA_Region_Agasthyamalai 8 km untouched, DA_WorldRegionRegistry untouched, WBP_WorldMap clean).
"""
import json, unreal

EXPECTED_C2_INSTANCES = 109574
EXPECTED_DESCS = 365
EXPECTED_DLS = 20
AGY_PINS = [
    "PIN_AGY_Papanasam", "PIN_AGY_Checkpost", "PIN_AGY_Ambasamudram",
    "PIN_AGY_Vikramasingapuram", "PIN_AGY_AgasthiyarFalls", "PIN_AGY_ManimutharDam",
    "PIN_AGY_ManimutharFalls", "PIN_AGY_MundanthuraiGate", "PIN_AGY_KaraiyarDamView",
    "PIN_AGY_Banatheertham", "PIN_AGY_ServalarValley", "PIN_AGY_UpperKodayar",
    "PIN_AGY_ManjolaiCorridor", "PIN_AGY_AgasthyamalaPeak",
]


def _prop(obj, name):
    try:
        return obj.get_editor_property(name)
    except Exception:
        return None


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_Agasthyamalai", f"Wrong world: {world}"
    wpb = unreal.WorldPartitionBlueprintLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    eal = unreal.EditorAssetLibrary

    descs = list(wpb.get_actor_descs())
    dls = sorted(d.get_asset().get_name() for d in dle.get_all_data_layers() if d.get_asset())
    wpb.load_actors([d.guid for d in descs])
    actors = list(eas.get_all_level_actors())

    # C1-C4 preservation
    proxies = sum(1 for a in actors if "LandscapeStreamingProxy" in a.get_class().get_name())
    hlods = sum(1 for a in actors if "WorldPartitionHLOD" in a.get_class().get_name())
    pcg_vols = [a for a in actors if a.get_class().get_name() == "PCGVolume"]
    pcg_inst = 0
    empty_vols = []
    for v in pcg_vols:
        vc = sum(int(ic.get_instance_count()) for ic in v.get_components_by_class(unreal.InstancedStaticMeshComponent))
        pcg_inst += vc
        if vc == 0:
            empty_vols.append(v.get_actor_label())

    c3 = {
        "nets": sum(1 for a in actors if a.get_actor_label().startswith("Net_AGY_")),
        "waterbodies": sum(1 for a in actors if a.get_actor_label().startswith("WaterBody_AGY_")),
        "dams": sum(1 for a in actors if a.get_actor_label().startswith("Dam_AGY_")),
        "bridges": sum(1 for a in actors if a.get_actor_label().startswith("Bridge_AGY_OSM_")),
        "waterfalls": sum(1 for a in actors if a.get_actor_label().startswith("Waterfall_AGY_")),
    }
    c4 = {
        "settlement_props": sum(1 for a in actors if a.get_actor_label().startswith("Set_AGY_")),
        "pois": sum(1 for a in actors if a.get_actor_label().startswith("POI_AGY_")),
        "habitats": sum(1 for a in actors if a.get_actor_label().startswith("HAB_AGY_")),
        "nav_bounds": sum(1 for a in actors if a.get_actor_label().startswith("NavMesh_AGY_")),
        "nav_blocks": sum(1 for a in actors if a.get_actor_label().startswith("NavBlock_AGY_")),
        "recast": sum(1 for a in actors if "RecastNavMesh" in a.get_class().get_name()),
    }

    # C5 actor audit (ZERO duplicate directors)
    dn_list = [a for a in actors if "DayNight" in a.get_class().get_name()]
    wd_list = [a for a in actors if "WeatherDirector" in a.get_class().get_name()]
    wfx_list = [a for a in actors if "WeatherFX" in a.get_class().get_name()]
    wmc_list = [a for a in actors if "WorldMapController" in a.get_class().get_name()]
    by_lbl = {a.get_actor_label(): a for a in actors}
    vc = next((a for a in actors if a.get_class().get_name() == "VolumetricCloud"), None)
    vcc = vc.get_component_by_class(unreal.VolumetricCloudComponent) if vc else None
    dn = dn_list[0] if dn_list else None
    wd = wd_list[0] if wd_list else None
    wfx = wfx_list[0] if wfx_list else None
    moon = by_lbl.get("MoonDirectionalLight")
    dome = by_lbl.get("SM_WG_NightSkyDome")
    ppv = by_lbl.get("PPV_Agasthyamalai_Exposure")
    aw = by_lbl.get("Amb_AGY_WindGlobal")
    af = by_lbl.get("Amb_AGY_ForestGlobal")

    # Asset preservation checks
    atlas = eal.load_asset("/Game/TheWhisperingWilds/UI/T_AGY_WorldMap_Atlas")
    da_kmtr = eal.load_asset("/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai_KMTR")
    da_8km = eal.load_asset("/Game/TheWhisperingWilds/World/Data/DA_Region_Agasthyamalai")
    reg = eal.load_asset("/Game/TheWhisperingWilds/World/Data/DA_WorldRegionRegistry")
    reg_entries = [str(e.get_name()) for e in (_prop(reg, "Regions") or [])] if reg else []

    wbp = eal.load_asset("/Game/TheWhisperingWilds/UI/WBP_WorldMap")
    wt = unreal.find_object(wbp, "WidgetTree") if wbp else None
    bge = unreal.BlueprintGraphEditor
    wbp_errs = wbp_warns = 0
    if wbp:
        for g in (getattr(wbp, "ubergraph_pages", []) or []) + (getattr(wbp, "function_graphs", []) or []):
            ge = bge.get_graph_editor(g)
            wbp_errs += len(list(ge.list_nodes_with_errors()))
            wbp_warns += len(list(ge.list_nodes_with_warnings()))
    ia = unreal.find_object(wt, "IMG_AgasthyamalaiAtlas") if wt else None
    ia_tex = _prop(_prop(ia, "brush"), "resource_object") if ia else None
    btn_ft = unreal.find_object(wt, "BTN_FastTravelLocked") if wt else None
    prior_imgs = {nm: bool(unreal.find_object(wt, nm)) for nm in ("IMG_JavadiAtlas", "IMG_KalrayanAtlas", "IMG_PachaimalaiAtlas", "IMG_KolliAtlas", "IMG_AnamalaiAtlas")}
    agy_pins_present = sum(1 for nm in AGY_PINS if wt and unreal.find_object(wt, nm))

    report = {
        "world": world.get_name(),
        "actor_descs": len(descs),
        "descs_match": len(descs) == EXPECTED_DESCS,
        "data_layers": len(dls),
        "dls_match": len(dls) == EXPECTED_DLS,
        "c1_c4": {
            "proxies": proxies,
            "hlods": hlods,
            "pcg_volumes": len(pcg_vols),
            "empty_pcg_volumes": empty_vols,
            "pcg_instances": pcg_inst,
            "pcg_match_c2": pcg_inst == EXPECTED_C2_INSTANCES,
            "c3": c3,
            "c4": c4,
        },
        "c5_directors": {
            "day_night": len(dn_list),
            "weather": len(wd_list),
            "weather_fx": len(wfx_list),
            "world_map_ctrl": len(wmc_list),
            "dn_hour": round(float(_prop(dn, "Hour")), 2) if dn else None,
            "dn_autoadvance": bool(_prop(dn, "AutoAdvance")) if dn else None,
            "dn_has_refs": bool(dn and _prop(dn, "EnvMPC") and _prop(dn, "SunLight") and _prop(dn, "SkyLight") and _prop(dn, "HeightFog") and _prop(dn, "WeatherDirector")),
            "wd_has_refs": bool(wd and _prop(wd, "EnvMPC") and _prop(wd, "SunLight") and _prop(wd, "SkyLight") and _prop(wd, "HeightFog") and _prop(wd, "VolCloud") and _prop(wd, "WindAudio") and _prop(wd, "ForestAudio")),
            "wfx_has_refs": bool(wfx and _prop(wfx, "WeatherDirectorRef") and _prop(wfx, "EnvMPC")),
        },
        "c5_env": {
            "cloud_mat": _prop(vcc, "material").get_name() if (vcc and _prop(vcc, "material")) else None,
            "cloud_bottom_km": round(float(_prop(vcc, "layer_bottom_altitude")), 2) if vcc else None,
            "cloud_height_km": round(float(_prop(vcc, "layer_height")), 2) if vcc else None,
            "cloud_trace_km": round(float(_prop(vcc, "tracing_start_max_distance")), 2) if vcc else None,
            "moon_present": bool(moon),
            "night_dome_present": bool(dome),
            "night_dome_scale": round(float(dome.get_actor_scale3d().x), 1) if dome else None,
            "ppv_present": bool(ppv),
            "wind_audio": aw.get_component_by_class(unreal.AudioComponent).sound.get_name() if (aw and aw.get_component_by_class(unreal.AudioComponent).sound) else None,
            "forest_audio": af.get_component_by_class(unreal.AudioComponent).sound.get_name() if (af and af.get_component_by_class(unreal.AudioComponent).sound) else None,
        },
        "c5_ui_assets": {
            "atlas_size": [int(atlas.blueprint_get_size_x()), int(atlas.blueprint_get_size_y())] if atlas else None,
            "da_kmtr_id": str(_prop(da_kmtr, "RegionId")) if da_kmtr else None,
            "da_kmtr_extent_km": round(float(_prop(da_kmtr, "ExtentKm")), 3) if (da_kmtr and _prop(da_kmtr, "ExtentKm") is not None) else None,
            "da_8km_id": str(_prop(da_8km, "RegionId")) if da_8km else None,
            "da_8km_extent_km": round(float(_prop(da_8km, "ExtentKm")), 3) if (da_8km and _prop(da_8km, "ExtentKm") is not None) else None,
            "registry_has_kmtr": any("Agasthyamalai_KMTR" in e for e in reg_entries),
            "registry_entries": reg_entries,
            "wbp_errs": wbp_errs,
            "wbp_warns": wbp_warns,
            "wbp_ft_enabled": bool(btn_ft.get_is_enabled()) if btn_ft else None,
            "img_agy_tex": ia_tex.get_name() if ia_tex else None,
            "agy_pins_present": agy_pins_present,
            "prior_imgs": prior_imgs,
        },
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }
    with open(r"D:\TheWhisperingWilds\WorldData\Derived\stage5h_c5_persistence_report.json", "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2, ensure_ascii=False)
    return report


result = main()
