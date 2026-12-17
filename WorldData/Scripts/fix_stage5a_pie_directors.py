import unreal

w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
dl_sub = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

# Load all actors or modify currently loaded ones + ensure we find Amb_WG_SholaForest if needed
all_acts = unreal.EditorLevelLibrary.get_all_level_actors()
by_lbl = {a.get_actor_label(): a for a in all_acts}

touched = set()

# 1. Global singleton actors must NEVER spatially stream out across the 20.16 km world!
global_labels = [
    "WorldMapController",
    "Env_DayNight",
    "Env_Weather",
    "Env_WeatherFX_WG",
    "SM_WG_NightSkyDome",
    "DirectionalLight",
    "MoonDirectionalLight",
    "SkyLight",
    "SkyAtmosphere",
    "VolumetricCloud",
    "ExponentialHeightFog",
    "PPV_WesternGhats_Exposure",
    "WaterZone_WG",
    "PlayerStart",
    "Amb_WG_MountainWind",
    "Amb_WG_SholaForest",
]

sp_fixed = {}
for lbl in global_labels:
    a = by_lbl.get(lbl)
    if not a:
        sp_fixed[lbl] = "NOT_LOADED_IN_EDITOR"
        continue
    was = a.get_editor_property("is_spatially_loaded")
    if was:
        a.modify()
        a.set_editor_property("is_spatially_loaded", False)
        touched.add(a.get_outermost())
    sp_fixed[lbl] = f"{was}->False"

# 2. Fix SM_WG_NightSkyDome: enclose entire 20.16km map (45000 => 22.5km radius) & disable collision!
dome = by_lbl.get("SM_WG_NightSkyDome")
if dome:
    dome.modify()
    dome.set_actor_location(unreal.Vector(0.0, 0.0, 150000.0), False, False)
    dome.set_actor_scale3d(unreal.Vector(45000.0, 45000.0, 45000.0))
    smc = dome.get_component_by_class(unreal.StaticMeshComponent)
    if smc:
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
        smc.set_collision_profile_name("NoCollision")
        smc.set_cast_shadow(False)
    touched.add(dome.get_outermost())

# 2b. Eliminate 'Multiple directional lights ... ForwardShadingPriority' PIE warning cleanly
sun = by_lbl.get("DirectionalLight")
moon = by_lbl.get("MoonDirectionalLight")
if sun:
    dlc = sun.get_component_by_class(unreal.DirectionalLightComponent)
    if dlc:
        sun.modify()
        dlc.set_editor_property("forward_shading_priority", 1)
        touched.add(sun.get_outermost())
if moon:
    mlc = moon.get_component_by_class(unreal.DirectionalLightComponent)
    if mlc:
        moon.modify()
        mlc.set_editor_property("forward_shading_priority", 0)
        dlc_idx = mlc.get_editor_property("atmosphere_sun_light_index") if hasattr(mlc, "get_editor_property") else 1
        mlc.set_editor_property("atmosphere_sun_light", True)
        mlc.set_editor_property("atmosphere_sun_light_index", 1)
        touched.add(moon.get_outermost())

# 3. Align PlayerStart cleanly at Ooty Saddle Hub (-60800, -42400) just above terrain (trace ignoring dome)
ig = [dome] if dome else []
r = unreal.SystemLibrary.line_trace_single(
    w, unreal.Vector(-60800.0, -42400.0, 350000.0), unreal.Vector(-60800.0, -42400.0, 0.0),
    unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, False, ig, unreal.DrawDebugTrace.NONE, True
)
ps_z = 206120.0
if r:
    imp = r.to_tuple()[5]
    ps_z = float(imp.z) + 115.0

ps = by_lbl.get("PlayerStart")
if ps:
    ps.modify()
    ps.set_actor_location(unreal.Vector(-60800.0, -42400.0, ps_z), False, False)
    ps.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=180.0, roll=0.0), False)
    touched.add(ps.get_outermost())

# Also snap Env_WeatherFX_WG near Ooty Hub & check MainGrid RuntimeHash text via AssetExportTask on World
exp_lines = []
try:
    t = unreal.AssetExportTask()
    t.object = w
    t.filename = r"C:\Users\mohan\.gemini\antigravity\brain\32fa7b19-77fc-499f-adcf-44a57c5a6a22\scratch\_tmp_wg_world.t3d"
    t.automated = True
    t.replace_identical = False
    unreal.Exporter.run_asset_export_task(t)
    with open(t.filename, "r", encoding="utf-8", errors="ignore") as f:
        for ln in f:
            if any(k in ln for k in ("LoadingRange", "CellSize", "GridName", "BlockOnSlowStreaming", "DefaultPlacementGrid")):
                exp_lines.append(ln.strip())
except Exception as e:
    exp_lines.append(str(e))

saved = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False) if touched else True
result = {"sp_fixed": sp_fixed, "ps_z": round(ps_z, 1), "saved_cnt": len(touched), "saved": saved, "wp_grid_lines": exp_lines[:20]}
