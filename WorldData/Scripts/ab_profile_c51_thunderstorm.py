"""Stage 5H C5.1.2: Live A/B isolation benchmark in Banatheertham Forest (Thunderstorm)
to measure exact ms cost of Niagara rain, LightningFlashLight shadows, M_PP_Rain,
VolumetricCloud coverage, and Wetness specular shader. Read-only (no asset saves!).
"""
import json, time, urllib.request

# Quick helper for A/B inside active PIE via slate post-tick
import unreal


def measure_frames(w, label, n=45, warm=10):
    state = {"warm": 0, "dts": [], "done": False}
    h = [None]
    # Note: called from WWRPC -> async file output
    return state


def run_ab():
    w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
    assert w, "Not in PIE!"
    all_a = unreal.GameplayStatics.get_all_actors_of_class(w, unreal.Actor)
    wd = next((a for a in all_a if "WeatherDirector" in a.get_class().get_name()), None)
    dn = next((a for a in all_a if "DayNight" in a.get_class().get_name()), None)
    wfx = next((a for a in all_a if "WeatherFX" in a.get_class().get_name()), None)
    ppv = next((a for a in all_a if a.get_actor_label() == "PPV_Agasthyamalai_Exposure"), None)
    nc = next((c for c in wfx.get_components_by_class(unreal.NiagaraComponent)), None) if wfx else None
    lt = next((c for c in wfx.get_components_by_class(unreal.PointLightComponent)), None) if wfx else None
    vc = next((a for a in all_a if a.get_class().get_name() == "VolumetricCloud"), None)
    vcc = vc.get_component_by_class(unreal.VolumetricCloudComponent) if vc else None

    def set_ts(rain=1.0, wet=1.0, wind=1.0, cloud=1.0, fog_mul=3.25):
        wd.set_editor_property("WeatherState", 4)
        wd.set_editor_property("TransitionSpeed", 50.0)
        wd.set_editor_property("Rain", rain)
        wd.set_editor_property("Wetness", wet)
        wd.set_editor_property("Wind", wind)
        wd.set_editor_property("Cloud", cloud)
        wd.set_editor_property("FogMul", fog_mul)
        wd.set_editor_property("SunMul", 0.32)
        wd.set_editor_property("SkyMul", 0.52)
        wd.call_method("PublishWeather")
        dn.set_editor_property("AutoAdvance", False)
        dn.set_editor_property("Hour", 12.5)
        dn.call_method("ApplyEnvironment")
        dn.call_method("ApplySunTint")

    # Inspect live RainSheetComp asset & particle count too!
    nc_info = {}
    if nc:
        a = nc.get_asset()
        nc_info = {
            "asset": a.get_path_name() if a else None,
            "visible": bool(nc.is_visible()),
            "active": bool(nc.is_active()),
            "cast_shadow": bool(nc.get_editor_property("cast_shadow")),
        }

    # Check PPV M_PP_Rain weight index
    def set_pp_rain(wt):
        if not ppv:
            return
        pps = ppv.get_editor_property("settings")
        wbs = pps.get_editor_property("weighted_blendables").get_editor_property("array")
        new_arr = []
        for x in wbs:
            nm = x.object.get_name() if x.object else ""
            new_arr.append(unreal.WeightedBlendable(weight=(wt if nm == "M_PP_Rain" else x.weight), object=x.object))
        pps.set_editor_property("weighted_blendables", unreal.WeightedBlendables(array=new_arr))
        ppv.set_editor_property("settings", pps)

    steps = [
        ("A_Full_Thunderstorm",   lambda: (set_ts(), nc and nc.set_visibility(True, True), lt and lt.set_cast_shadows(True), set_pp_rain(1.0), vcc and vcc.set_visibility(True))),
        ("B_NoNiagaraRain",       lambda: (set_ts(), nc and nc.set_visibility(False, True), lt and lt.set_cast_shadows(True), set_pp_rain(1.0), vcc and vcc.set_visibility(True))),
        ("C_NoLightningShadows",  lambda: (set_ts(), nc and nc.set_visibility(True, True), lt and lt.set_cast_shadows(False), set_pp_rain(1.0), vcc and vcc.set_visibility(True))),
        ("D_NoM_PP_Rain",         lambda: (set_ts(), nc and nc.set_visibility(True, True), lt and lt.set_cast_shadows(True), set_pp_rain(0.0), vcc and vcc.set_visibility(True))),
        ("E_NoVolCloud",          lambda: (set_ts(), nc and nc.set_visibility(True, True), lt and lt.set_cast_shadows(True), set_pp_rain(1.0), vcc and vcc.set_visibility(False))),
        ("F_NoWetness",           lambda: (set_ts(wet=0.0), nc and nc.set_visibility(True, True), lt and lt.set_cast_shadows(True), set_pp_rain(1.0), vcc and vcc.set_visibility(True))),
        ("G_NoNiagara_NoPP_NoSh", lambda: (set_ts(), nc and nc.set_visibility(False, True), lt and lt.set_cast_shadows(False), set_pp_rain(0.0), vcc and vcc.set_visibility(True))),
        ("H_Restore_Full",        lambda: (set_ts(), nc and nc.set_visibility(True, True), lt and lt.set_cast_shadows(True), set_pp_rain(1.0), vcc and vcc.set_visibility(True))),
    ]

    st = {"idx": 0, "warm": 0, "dts": [], "res": [], "nc_info": nc_info}
    steps[0][1]()
    h = [None]

    def tick_cb(_dt):
        if st["warm"] < 15:
            st["warm"] += 1
            return
        st["dts"].append(float(unreal.GameplayStatics.get_world_delta_seconds(w)) * 1000.0)
        if len(st["dts"]) >= 45:
            s = sorted(st["dts"])
            avg = sum(s) / len(s)
            nm = steps[st["idx"]][0]
            st["res"].append({"case": nm, "fps": round(1000.0 / avg, 2), "avg_ms": round(avg, 2), "p95_ms": round(s[int(len(s)*0.95)], 2), "max_ms": round(s[-1], 2), "nc_vis": bool(nc.is_visible()) if nc else None})
            st["idx"] += 1
            st["warm"] = 0
            st["dts"] = []
            if st["idx"] >= len(steps):
                with open(r"D:\TheWhisperingWilds\Saved\WWRPC\c51_ab.json", "w", encoding="utf-8") as f:
                    json.dump({"nc_live": st["nc_info"], "results": st["res"]}, f, indent=2)
                unreal.unregister_slate_post_tick_callback(h[0])
            else:
                steps[st["idx"]][1]()

    h[0] = unreal.register_slate_post_tick_callback(tick_cb)
    return {"started": True, "nc_live": nc_info}


result = run_ab()
