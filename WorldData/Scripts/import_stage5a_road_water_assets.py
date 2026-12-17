"""Import Stage 5A road, trail, waterfall ribbon meshes and create waterfall/highway materials + VFX."""

import os
import unreal

eal = unreal.EditorAssetLibrary
at = unreal.AssetToolsHelpers.get_asset_tools()
mel = unreal.MaterialEditingLibrary
slib = unreal.EditorStaticMeshLibrary

MESH_DISK = r"D:\TheWhisperingWilds\WorldData\Generated\EnvironmentArt\Meshes"
MAT_UE = "/Game/TheWhisperingWilds/World/EnvironmentArt/Materials"
MESH_UE = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
VFX_UE = "/Game/TheWhisperingWilds/World/EnvironmentArt/VFX"
eal.make_directory(VFX_UE)

# 1. Create MI_WG_MountainHighway (weathered dark basalt macadam / gravel)
mo = unreal.load_asset(f"{MAT_UE}/M_WG_OpaquePBR")
t_gr_alb = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Textures/T_WG_GraniteCliff_Albedo")
t_tr_nrm = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Textures/T_WG_SoilTrail_Normal")

mi_hw_p = f"{MAT_UE}/MI_WG_MountainHighway"
mi_hw = unreal.load_asset(mi_hw_p) if eal.does_asset_exist(mi_hw_p) else at.create_asset("MI_WG_MountainHighway", MAT_UE, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
mi_hw.set_editor_property("parent", mo)
mel.set_material_instance_texture_parameter_value(mi_hw, "AlbedoTex", t_gr_alb)
mel.set_material_instance_texture_parameter_value(mi_hw, "NormalTex", t_tr_nrm)
mel.set_material_instance_scalar_parameter_value(mi_hw, "UVTile", 1.8)
mel.set_material_instance_scalar_parameter_value(mi_hw, "BaseRoughness", 0.84)
mel.set_material_instance_vector_parameter_value(mi_hw, "Tint", unreal.LinearColor(0.42, 0.43, 0.45, 1.0))
eal.save_loaded_asset(mi_hw, False)

# 2. Create M_WG_WaterfallCascade (Animated foamy translucent scrolling water cascade + edge fade)
m_wf_p = f"{MAT_UE}/M_WG_WaterfallCascade"
if eal.does_asset_exist(m_wf_p):
    mw = unreal.load_asset(m_wf_p)
    mel.delete_all_material_expressions(mw)
else:
    mw = at.create_asset("M_WG_WaterfallCascade", MAT_UE, unreal.Material, unreal.MaterialFactoryNew())

mw.set_editor_property("blend_mode", unreal.BlendMode.BLEND_TRANSLUCENT)
mw.set_editor_property("two_sided", True)
mw.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_DEFAULT_LIT)

tc = mel.create_material_expression(mw, unreal.MaterialExpressionTextureCoordinate, -950, 0)
mul_uv = mel.create_material_expression(mw, unreal.MaterialExpressionMultiply, -780, 0)
c_uv_st = mel.create_material_expression(mw, unreal.MaterialExpressionConstant2Vector, -950, 120)
c_uv_st.set_editor_property("r", 3.5); c_uv_st.set_editor_property("g", 1.8)
mel.connect_material_expressions(tc, "", mul_uv, "A"); mel.connect_material_expressions(c_uv_st, "", mul_uv, "B")

pan = mel.create_material_expression(mw, unreal.MaterialExpressionPanner, -600, 0)
pan.set_editor_property("speed_x", -1.9); pan.set_editor_property("speed_y", 0.08)
mel.connect_material_expressions(mul_uv, "", pan, "Coordinate")

t_noise = mel.create_material_expression(mw, unreal.MaterialExpressionTextureSample, -420, 0)
t_noise.set_editor_property("texture", t_gr_alb)
mel.connect_material_expressions(pan, "", t_noise, "UVs")

# Bright frothy blue-white cascade color & emissive boost so foam shines cleanly in mist
v_foam = mel.create_material_expression(mw, unreal.MaterialExpressionConstant3Vector, -420, -180)
v_foam.set_editor_property("constant", unreal.LinearColor(0.75, 0.88, 0.96, 1.0))
v_deep = mel.create_material_expression(mw, unreal.MaterialExpressionConstant3Vector, -420, -280)
v_deep.set_editor_property("constant", unreal.LinearColor(0.24, 0.42, 0.52, 1.0))
lrp_w = mel.create_material_expression(mw, unreal.MaterialExpressionLinearInterpolate, -160, -160)
mel.connect_material_expressions(v_deep, "", lrp_w, "A"); mel.connect_material_expressions(v_foam, "", lrp_w, "B"); mel.connect_material_expressions(t_noise, "R", lrp_w, "Alpha")
mel.connect_material_property(lrp_w, "", unreal.MaterialProperty.MP_BASE_COLOR)

mul_em = mel.create_material_expression(mw, unreal.MaterialExpressionMultiply, 20, -80)
c_em = mel.create_material_expression(mw, unreal.MaterialExpressionConstant, -160, -20); c_em.set_editor_property("r", 0.45)
mel.connect_material_expressions(lrp_w, "", mul_em, "A"); mel.connect_material_expressions(c_em, "", mul_em, "B")
mel.connect_material_property(mul_em, "", unreal.MaterialProperty.MP_EMISSIVE_COLOR)

c_op_r = mel.create_material_expression(mw, unreal.MaterialExpressionConstant, -160, 260); c_op_r.set_editor_property("r", 0.16)
mel.connect_material_property(c_op_r, "", unreal.MaterialProperty.MP_ROUGHNESS)

# Soft edge opacity fade across V (0.5 center bright, edges 0/1 transparent)
mask_v = mel.create_material_expression(mw, unreal.MaterialExpressionComponentMask, -780, 320)
mask_v.set_editor_property("r", False); mask_v.set_editor_property("g", True)
mel.connect_material_expressions(tc, "", mask_v, "")
sub_e = mel.create_material_expression(mw, unreal.MaterialExpressionSubtract, -620, 320)
c_half = mel.create_material_expression(mw, unreal.MaterialExpressionConstant, -780, 420); c_half.set_editor_property("r", 0.5)
mel.connect_material_expressions(mask_v, "", sub_e, "A"); mel.connect_material_expressions(c_half, "", sub_e, "B")
abs_e = mel.create_material_expression(mw, unreal.MaterialExpressionAbs, -480, 320)
mel.connect_material_expressions(sub_e, "", abs_e, "")
mul_e2 = mel.create_material_expression(mw, unreal.MaterialExpressionMultiply, -340, 320)
c_two = mel.create_material_expression(mw, unreal.MaterialExpressionConstant, -480, 420); c_two.set_editor_property("r", 2.0)
mel.connect_material_expressions(abs_e, "", mul_e2, "A"); mel.connect_material_expressions(c_two, "", mul_e2, "B")
om_e = mel.create_material_expression(mw, unreal.MaterialExpressionOneMinus, -200, 320)
mel.connect_material_expressions(mul_e2, "", om_e, "")
mul_opa = mel.create_material_expression(mw, unreal.MaterialExpressionMultiply, -40, 200)
c_opa_b = mel.create_material_expression(mw, unreal.MaterialExpressionConstant, -200, 200); c_opa_b.set_editor_property("r", 0.85)
mel.connect_material_expressions(om_e, "", mul_opa, "A"); mel.connect_material_expressions(c_opa_b, "", mul_opa, "B")
mel.connect_material_property(mul_opa, "", unreal.MaterialProperty.MP_OPACITY)
mel.recompile_material(mw)
eal.save_loaded_asset(mw, False)

# 3. Import the 3 ribbon meshes
mi_trail = unreal.load_asset(f"{MAT_UE}/MI_WG_TrailRoad")
mesh_defs = [
    ("SM_WG_RoadSegment", mi_hw, True),
    ("SM_WG_TrailSegment", mi_trail, True),
    ("SM_WG_WaterfallRibbon", mw, False),
]
imported = {}
for mname, mat_asset, enable_col in mesh_defs:
    obj = os.path.join(MESH_DISK, f"{mname}_LOD0.obj")
    upath = f"{MESH_UE}/{mname}"
    task = unreal.AssetImportTask()
    task.filename = obj; task.destination_path = MESH_UE; task.destination_name = mname
    task.replace_existing = True; task.automated = True; task.save = False
    at.import_asset_tasks([task])
    sm = unreal.load_asset(upath)
    ns = sm.get_editor_property("nanite_settings")
    if ns.enabled:
        ns.enabled = False; sm.set_editor_property("nanite_settings", ns)
    sm.set_material(0, mat_asset)
    slib.remove_collisions(sm)
    bd = sm.get_editor_property("body_setup")
    if bd:
        bd.set_editor_property("collision_trace_flag", unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)
    slib.enable_section_collision(sm, enable_col, 0, 0)
    eal.save_loaded_asset(sm, False)
    imported[mname] = {"tris": sm.get_num_triangles(0), "col": enable_col}

# 4. Duplicate Niagara FountainLightweight into NS_WG_WaterfallMist & NS_WG_RainSheet
ns_mist_p = f"{VFX_UE}/NS_WG_WaterfallMist"
if not eal.does_asset_exist(ns_mist_p):
    eal.duplicate_asset("/Niagara/DefaultAssets/Templates/Systems/FountainLightweight", ns_mist_p)
ns_rain_p = f"{VFX_UE}/NS_WG_RainSheet"
if not eal.does_asset_exist(ns_rain_p):
    eal.duplicate_asset("/Niagara/DefaultAssets/Templates/Systems/FountainLightweight", ns_rain_p)

saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {"imported": imported, "ns_mist": eal.does_asset_exist(ns_mist_p), "ns_rain": eal.does_asset_exist(ns_rain_p), "saved": saved}
