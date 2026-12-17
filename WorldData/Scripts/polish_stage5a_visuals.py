"""Targeted visual polish: fix WatchTower/HamletCottage, Landscape elevation/water bands, Lanterns, Road ends, Pykara PCG."""

import json
import math
import os
import unreal

eal = unreal.EditorAssetLibrary
at = unreal.AssetToolsHelpers.get_asset_tools()
mel = unreal.MaterialEditingLibrary
slib = unreal.EditorStaticMeshLibrary
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

MESH_DISK = r"D:\TheWhisperingWilds\WorldData\Generated\EnvironmentArt\Meshes"
MAT_UE = "/Game/TheWhisperingWilds/World/EnvironmentArt/Materials"
MESH_UE = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
PCG_DIR = "/Game/TheWhisperingWilds/World/EnvironmentArt/PCG"
ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\western_ghats_routes.json"

touched_pkgs = set()

# 0. Disable Editor AutoSave in current session so long saves/shots are never interrupted
try:
    els = unreal.get_default_object(unreal.EditorLoadingSavingSettings)
    els.set_editor_property("auto_save_enable", False)
except Exception:
    pass

# 1. Fix MI_TN_WesternGhats_Landscape WaterLevelCm=76500 & ForestElevCm=112000
mi_ls = unreal.load_asset("/Game/TheWhisperingWilds/World/Terrain/MI_TN_WesternGhats_Landscape")
mel.set_material_instance_scalar_parameter_value(mi_ls, "WaterLevelCm", 76500.0)
mel.set_material_instance_scalar_parameter_value(mi_ls, "ForestElevCm", 112000.0)
touched_pkgs.add(mi_ls.get_outermost())

# 2. Reimport SM_WG_HamletCottage & SM_WG_WatchTower cleanly
mis = {
    "stone": unreal.load_asset(f"{MAT_UE}/MI_WG_StoneWall"),
    "plaster": unreal.load_asset(f"{MAT_UE}/MI_WG_HamletPlaster"),
    "timber": unreal.load_asset(f"{MAT_UE}/MI_WG_AgedTimber"),
    "roof": unreal.load_asset(f"{MAT_UE}/MI_WG_TerracottaTile"),
}
for mname in ("SM_WG_HamletCottage", "SM_WG_WatchTower"):
    obj0 = os.path.join(MESH_DISK, f"{mname}_LOD0.obj")
    obj1 = os.path.join(MESH_DISK, f"{mname}_LOD1.obj")
    t = unreal.AssetImportTask()
    t.filename = obj0; t.destination_path = MESH_UE; t.destination_name = mname
    t.replace_existing = True; t.automated = True; t.save = False
    at.import_asset_tasks([t])
    sm = unreal.load_asset(f"{MESH_UE}/{mname}")
    ns = sm.get_editor_property("nanite_settings")
    if ns.enabled:
        ns.enabled = False; sm.set_editor_property("nanite_settings", ns)
    mats = sm.get_editor_property("static_materials")
    for idx, slot in enumerate(mats):
        sn = str(slot.get_editor_property("material_slot_name")).lower()
        for k, m_inst in mis.items():
            if k in sn:
                sm.set_material(idx, m_inst)
                break
    slib.remove_lods(sm)
    opts = unreal.StaticMeshReductionOptions(); opts.auto_compute_lod_screen_size = False
    rs0, rs1 = unreal.StaticMeshReductionSettings(), unreal.StaticMeshReductionSettings()
    rs0.percent_triangles = 1.0; rs0.screen_size = 1.0
    rs1.percent_triangles = 0.55; rs1.screen_size = 0.35
    opts.reduction_settings = [rs0, rs1]
    slib.set_lods_with_notification(sm, opts, True)
    slib.import_lod(sm, 1, obj1)
    slib.remove_collisions(sm)
    bd = sm.get_editor_property("body_setup")
    if bd:
        bd.set_editor_property("collision_trace_flag", unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)
    for idx in range(len(mats)):
        for l_i in range(sm.get_num_lods()):
            try: slib.enable_section_collision(sm, True, l_i, idx)
            except Exception: pass
    touched_pkgs.add(sm.get_outermost())

# 3. Fix Lantern intensities + ground road/trail end lips + check waterfall center
by_label = {a.get_actor_label(): a for a in unreal.EditorLevelLibrary.get_all_level_actors()}
for lbl, a in by_label.items():
    if lbl.startswith("Lantern_WG_"):
        plc = a.get_component_by_class(unreal.PointLightComponent)
        if plc:
            plc.set_editor_property("intensity", 260.0)
            plc.set_editor_property("attenuation_radius", 1600.0)
            plc.set_editor_property("light_color", unreal.Color(255, 178, 86, 255))
            touched_pkgs.add(a.get_outermost())
    elif lbl.startswith(("RoadSeg_", "TrailSeg_")):
        loc = a.get_actor_location()
        # Drop slightly 14cm lower into ground skirt so zero visible road edge overhangs
        a.set_actor_location(loc - unreal.Vector(0.0, 0.0, 14.0), False, True)
        touched_pkgs.add(a.get_outermost())

# Lower terminal segment ends (-55cm) where routes meet settlements
for term_lbl in ("RoadSeg_OotyAvalanche_12", "RoadSeg_OotyAvalanche_00", "RoadSeg_MudumalaiOoty_15", "RoadSeg_OotyCoonoorTea_00", "RoadSeg_OotyCoonoorTea_14", "RoadSeg_CoonoorHairpin_23"):
    if term_lbl in by_label:
        sma = by_label[term_lbl]
        smc = sma.spline_mesh_component
        sp = smc.get_start_position()
        ep = smc.get_end_position()
        st = smc.get_start_tangent()
        et = smc.get_end_tangent()
        if term_lbl.endswith("_00"):
            sp = sp - unreal.Vector(0, 0, 50.0)
        else:
            ep = ep - unreal.Vector(0, 0, 50.0)
        smc.set_start_and_end(sp, st * 0.85, ep, et * 0.85, True)
        touched_pkgs.add(sma.get_outermost())

# 4. Update PCG_WG_GroundCover cull distances (14000..22000) & add Pykara Lake shoreline forest/ground PCGVolumes
pcg_ground = unreal.load_asset(f"{PCG_DIR}/PCG_WG_GroundCover")
pcg_shola = unreal.load_asset(f"{PCG_DIR}/PCG_WG_SholaForest")
for n in pcg_ground.nodes:
    s = n.get_settings()
    if s.get_class().get_name() == "PCGStaticMeshSpawnerSettings":
        ms = s.get_editor_property("mesh_selector_instance")
        for e in ms.get_editor_property("mesh_entries"):
            d = e.get_editor_property("descriptor")
            d.set_editor_property("instance_start_cull_distance", 14000)
            d.set_editor_property("instance_end_cull_distance", 22000)
            e.set_editor_property("descriptor", d)
touched_pkgs.add(pcg_ground.get_outermost())

dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}
world = unreal.EditorLevelLibrary.get_editor_world()
def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(world, unreal.Vector(x, y, 350000.0), unreal.Vector(x, y, 0.0), unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True)
    return float(hit.to_tuple()[4].z) if hit and hit.to_tuple()[0] else 214000.0

for lbl, grp, px, py, sx, sy in [
    ("PCG_WG_Pykara_Forest", pcg_shola, -918000.0, -821000.0, 140000.0, 140000.0),
    ("PCG_WG_Pykara_Ground", pcg_ground, -918000.0, -821000.0, 110000.0, 110000.0),
]:
    if lbl in by_label:
        pv = by_label[lbl]
    else:
        pz = trace_z(px, py)
        pv = unreal.EditorLevelLibrary.spawn_actor_from_class(unreal.PCGVolume, unreal.Vector(px, py, pz))
        pv.set_actor_label(lbl)
        pv.set_actor_scale3d(unreal.Vector(sx / 200.0, sy / 200.0, 55000.0 / 200.0))
        dle.add_actor_to_data_layer(pv, dl_map["DL_Vegetation"])
        dle.add_actor_to_data_layer(pv, dl_map["DL_Region_MudumalaiShola"])
    pc = pv.get_component_by_class(unreal.PCGComponent)
    pc.set_graph(grp)
    pc.set_editor_property("generation_trigger", unreal.PCGComponentGenerationTrigger.GENERATE_ON_DEMAND)
    pc.generate_local(True)
    touched_pkgs.add(pv.get_outermost())

# Refresh Ground volumes so expanded cull distances bake in
for glbl in ("PCG_WG_Ooty_Ground", "PCG_WG_Avalanche_Ground", "PCG_WG_Mudumalai_Ground"):
    if glbl in by_label:
        pc = by_label[glbl].get_component_by_class(unreal.PCGComponent)
        if pc:
            pc.generate_local(True)
            touched_pkgs.add(by_label[glbl].get_outermost())

# Also compute waterfall camera look-at vector cleanly
wf_mid = by_label.get("WaterfallRibbon_03")
wf_loc = wf_mid.get_actor_location() if wf_mid else unreal.Vector(630000.0, 740000.0, 138000.0)
cam_wf = unreal.Vector(695000.0, 815000.0, 132000.0)
dv = wf_loc - cam_wf
wf_yaw = math.degrees(math.atan2(dv.y, dv.x))
wf_pitch = math.degrees(math.atan2(dv.z, math.hypot(dv.x, dv.y)))

saved = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched_pkgs), False)
result = {
    "touched": len(touched_pkgs),
    "saved": saved,
    "wf_cam": [cam_wf.x, cam_wf.y, cam_wf.z, round(wf_pitch, 1), round(wf_yaw, 1)],
    "wf_loc": [round(wf_loc.x, 1), round(wf_loc.y, 1), round(wf_loc.z, 1)],
}
