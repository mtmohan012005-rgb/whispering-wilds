"""Stage 5H C5.1.2: Read-only inspection of BP_WG_WeatherFX, NS_WG_RainSheet,
BP_WeatherDirector, M_PP_Rain, ExponentialHeightFog, and PPV_Agasthyamalai_Exposure.
"""
import json, unreal


def _sp(obj, name):
    try:
        v = obj.get_editor_property(name)
        return str(v.get_name() if hasattr(v, "get_name") else v)[:220]
    except Exception as e:
        return f"<err:{type(e).__name__}>"


def main():
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    actors = list(eas.get_all_level_actors())
    wfx = next((a for a in actors if "WeatherFX" in a.get_class().get_name()), None)
    wd = next((a for a in actors if "WeatherDirector" in a.get_class().get_name()), None)
    fog = next((a for a in actors if a.get_class().get_name() == "ExponentialHeightFog"), None)
    ppv = next((a for a in actors if a.get_actor_label() == "PPV_Agasthyamalai_Exposure"), None)

    comps = []
    if wfx:
        for c in wfx.get_components_by_class(unreal.ActorComponent):
            d = {"name": c.get_name(), "cls": c.get_class().get_name()}
            if isinstance(c, unreal.NiagaraComponent):
                a = c.get_asset()
                d["asset"] = a.get_path_name() if a else None
                d["auto_act"] = _sp(c, "auto_activate")
                d["cast_shadow"] = _sp(c, "cast_shadow")
                d["visible"] = _sp(c, "visible")
                d["allow_scalability"] = _sp(c, "allow_scalability")
            elif isinstance(c, unreal.PointLightComponent):
                d["cast_shadows"] = _sp(c, "cast_shadows")
                d["cast_volumetric_shadow"] = _sp(c, "cast_volumetric_shadow")
                d["atten_rad"] = _sp(c, "attenuation_radius")
                d["intensity"] = _sp(c, "intensity")
                d["mobility"] = _sp(c, "mobility")
            elif isinstance(c, unreal.AudioComponent):
                d["sound"] = c.sound.get_name() if c.sound else None
            comps.append(d)

    wfx_props = {}
    if wfx:
        for pn in dir(wfx):
            if pn.startswith("rain") or pn.startswith("lightning") or pn.startswith("thunder") or "rain" in pn.lower() or "count" in pn.lower() or "spawn" in pn.lower() or "rate" in pn.lower():
                if not pn.startswith("_") and not callable(getattr(wfx, pn, None)):
                    wfx_props[pn] = _sp(wfx, pn)

    ns = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_RainSheet")
    ns_info = {"loaded": bool(ns)}
    if ns:
        for pn in ("warm_up_time", "max_delta_time_per_tick", "fixed_bounds", "effect_type", "cast_shadow", "determinism", "require_current_frame_data"):
            ns_info[pn] = _sp(ns, pn)
        try:
            eh = ns.get_emitter_handles() if hasattr(ns, "get_emitter_handles") else []
            ns_info["emitter_handles_count"] = len(eh)
        except Exception as e:
            ns_info["emitter_handles_err"] = str(e)

    wd_info = {}
    if wd:
        for pn in ("RainAudio", "ThunderAudio", "WindAudio", "ForestAudio", "RainThreshold", "TransitionSpeed", "Cloud", "FogMul", "Rain", "Wind", "Wetness", "ThunderCooldown", "LightningInterval"):
            wd_info[pn] = _sp(wd, pn)

    hfc = fog.get_component_by_class(unreal.ExponentialHeightFogComponent) if fog else None
    fog_info = {
        "volumetric_fog": _sp(hfc, "enable_volumetric_fog") if hfc else None,
        "density": _sp(hfc, "fog_density") if hfc else None,
        "falloff": _sp(hfc, "fog_height_falloff") if hfc else None,
        "start_dist": _sp(hfc, "start_distance") if hfc else None,
        "cutoff": _sp(hfc, "fog_cutoff_distance") if hfc else None,
    }

    ppv_info = []
    if ppv:
        wb = ppv.get_editor_property("settings").get_editor_property("weighted_blendables").get_editor_property("array")
        for x in wb:
            ppv_info.append({"w": float(x.weight), "obj": x.object.get_name() if x.object else None})

    out = {"wfx_comps": comps, "wfx_props": wfx_props, "ns_rain": ns_info, "wd": wd_info, "fog": fog_info, "ppv": ppv_info}
    with open(r"D:\TheWhisperingWilds\Saved\WWRPC\c51_diag.json", "w", encoding="utf-8") as f:
        json.dump(out, f, indent=2)
    return {"comps": len(comps), "ns_loaded": bool(ns), "vol_fog": fog_info["volumetric_fog"], "ppv_cnt": len(ppv_info)}


result = main()
