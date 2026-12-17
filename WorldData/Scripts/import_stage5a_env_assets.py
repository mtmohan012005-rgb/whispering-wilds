"""Import Stage 5A textures, build PBR materials/instances, and import multi-LOD meshes."""

import json
import os
import unreal

TEX_DISK = r"D:\TheWhisperingWilds\WorldData\Generated\EnvironmentArt\Textures"
MESH_DISK = r"D:\TheWhisperingWilds\WorldData\Generated\EnvironmentArt\Meshes"

BASE_UE = "/Game/TheWhisperingWilds/World/EnvironmentArt"
TEX_UE = f"{BASE_UE}/Textures"
MAT_UE = f"{BASE_UE}/Materials"
MESH_UE = f"{BASE_UE}/Meshes"

eal = unreal.EditorAssetLibrary
at = unreal.AssetToolsHelpers.get_asset_tools()
mel = unreal.MaterialEditingLibrary
slib = unreal.EditorStaticMeshLibrary


def ensure_dir(p):
    eal.make_directory(p)


for d in [BASE_UE, TEX_UE, MAT_UE, MESH_UE]:
    ensure_dir(d)


# 1. Import all 28 generated PNG textures
def import_textures(force_reimport=False):
    imported = {}
    for fname in sorted(os.listdir(TEX_DISK)):
        if not fname.endswith(".png"):
            continue
        aname = os.path.splitext(fname)[0]
        upath = f"{TEX_UE}/{aname}"
        if not force_reimport and eal.does_asset_exist(upath):
            tex = unreal.load_asset(upath)
            if tex:
                imported[aname] = tex
                continue
        task = unreal.AssetImportTask()
        task.filename = os.path.join(TEX_DISK, fname)
        task.destination_path = TEX_UE
        task.destination_name = aname
        task.replace_existing = True
        task.automated = True
        task.save = False
        at.import_asset_tasks([task])
        tex = unreal.load_asset(upath)
        if tex:
            if "_Normal" in aname:
                tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_NORMALMAP)
                tex.set_editor_property("srgb", False)
            else:
                tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_DEFAULT)
                tex.set_editor_property("srgb", True)
            eal.save_loaded_asset(tex, False)
            imported[aname] = tex
    return imported


def create_or_load_mat(name):
    p = f"{MAT_UE}/{name}"
    if eal.does_asset_exist(p):
        m = unreal.load_asset(p)
        mel.delete_all_material_expressions(m)
        return m
    return at.create_asset(name, MAT_UE, unreal.Material, unreal.MaterialFactoryNew())


def build_materials(tex_map):
    mpc = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/MPC_Environment")

    # ---- A. M_WG_FoliageMasked (Alpha Cutout + Subsurface + Wind WPO) ----
    mf = create_or_load_mat("M_WG_FoliageMasked")
    mf.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
    mf.set_editor_property("two_sided", True)
    mf.set_editor_property("opacity_mask_clip_value", 0.35)
    mf.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_TWO_SIDED_FOLIAGE)

    t_rgba = mel.create_material_expression(mf, unreal.MaterialExpressionTextureSampleParameter2D, -600, -160)
    t_rgba.set_editor_property("parameter_name", "FoliageRGBA")
    t_rgba.set_editor_property("texture", tex_map["T_WG_SholaLeaf_RGBA"])

    v_tint = mel.create_material_expression(mf, unreal.MaterialExpressionVectorParameter, -600, 60)
    v_tint.set_editor_property("parameter_name", "TintColor")
    v_tint.set_editor_property("default_value", unreal.LinearColor(1.0, 1.0, 1.0, 1.0))

    mul_col = mel.create_material_expression(mf, unreal.MaterialExpressionMultiply, -280, -80)
    mel.connect_material_expressions(t_rgba, "RGB", mul_col, "A")
    mel.connect_material_expressions(v_tint, "", mul_col, "B")
    mel.connect_material_property(mul_col, "", unreal.MaterialProperty.MP_BASE_COLOR)
    mel.connect_material_property(t_rgba, "A", unreal.MaterialProperty.MP_OPACITY_MASK)

    # Subsurface scattering color
    s_sss = mel.create_material_expression(mf, unreal.MaterialExpressionScalarParameter, -280, 120)
    s_sss.set_editor_property("parameter_name", "SubsurfaceMul")
    s_sss.set_editor_property("default_value", 0.32)
    mul_sss = mel.create_material_expression(mf, unreal.MaterialExpressionMultiply, -80, 60)
    mel.connect_material_expressions(mul_col, "", mul_sss, "A")
    mel.connect_material_expressions(s_sss, "", mul_sss, "B")
    mel.connect_material_property(mul_sss, "", unreal.MaterialProperty.MP_SUBSURFACE_COLOR)

    # Roughness modulated slightly by rain Wetness
    s_rgh = mel.create_material_expression(mf, unreal.MaterialExpressionScalarParameter, -450, 260)
    s_rgh.set_editor_property("parameter_name", "RoughnessVal")
    s_rgh.set_editor_property("default_value", 0.58)
    mel.connect_material_property(s_rgh, "", unreal.MaterialProperty.MP_ROUGHNESS)

    t_nrm = mel.create_material_expression(mf, unreal.MaterialExpressionTextureSampleParameter2D, -600, 380)
    t_nrm.set_editor_property("parameter_name", "FoliageNormal")
    t_nrm.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
    t_nrm.set_editor_property("texture", tex_map["T_WG_SholaLeaf_Normal"])
    mel.connect_material_property(t_nrm, "RGB", unreal.MaterialProperty.MP_NORMAL)

    # Gentle Wind WPO masked by V (stems stay rooted at UV.Y bottom)
    if mpc:
        tc_w = mel.create_material_expression(mf, unreal.MaterialExpressionTextureCoordinate, -980, 640)
        om_v = mel.create_material_expression(mf, unreal.MaterialExpressionOneMinus, -780, 640)
        mask_v = mel.create_material_expression(mf, unreal.MaterialExpressionComponentMask, -880, 640)
        mask_v.set_editor_property("r", False); mask_v.set_editor_property("g", True)
        mel.connect_material_expressions(tc_w, "", mask_v, "")
        mel.connect_material_expressions(mask_v, "", om_v, "")

        t_time = mel.create_material_expression(mf, unreal.MaterialExpressionTime, -980, 780)
        wpos = mel.create_material_expression(mf, unreal.MaterialExpressionWorldPosition, -980, 900)
        w_comp = mel.create_material_expression(mf, unreal.MaterialExpressionComponentMask, -800, 900)
        w_comp.set_editor_property("r", True); w_comp.set_editor_property("g", False)
        mel.connect_material_expressions(wpos, "", w_comp, "")
        mul_wp = mel.create_material_expression(mf, unreal.MaterialExpressionMultiply, -640, 900)
        c_freq = mel.create_material_expression(mf, unreal.MaterialExpressionConstant, -780, 980)
        c_freq.set_editor_property("r", 0.008)
        mel.connect_material_expressions(w_comp, "", mul_wp, "A")
        mel.connect_material_expressions(c_freq, "", mul_wp, "B")

        mul_tm = mel.create_material_expression(mf, unreal.MaterialExpressionMultiply, -640, 780)
        c_spd = mel.create_material_expression(mf, unreal.MaterialExpressionConstant, -780, 820)
        c_spd.set_editor_property("r", 2.2)
        mel.connect_material_expressions(t_time, "", mul_tm, "A")
        mel.connect_material_expressions(c_spd, "", mul_tm, "B")

        add_ph = mel.create_material_expression(mf, unreal.MaterialExpressionAdd, -480, 820)
        mel.connect_material_expressions(mul_tm, "", add_ph, "A")
        mel.connect_material_expressions(mul_wp, "", add_ph, "B")
        sin_w = mel.create_material_expression(mf, unreal.MaterialExpressionSine, -350, 820)
        mel.connect_material_expressions(add_ph, "", sin_w, "")

        p_wind = mel.create_material_expression(mf, unreal.MaterialExpressionCollectionParameter, -600, 1020)
        p_wind.set_editor_property("collection", mpc); p_wind.set_editor_property("parameter_name", "WindStrength")
        s_amp = mel.create_material_expression(mf, unreal.MaterialExpressionScalarParameter, -600, 1120)
        s_amp.set_editor_property("parameter_name", "WindAmpCm"); s_amp.set_editor_property("default_value", 9.0)

        m1 = mel.create_material_expression(mf, unreal.MaterialExpressionMultiply, -220, 820)
        mel.connect_material_expressions(sin_w, "", m1, "A"); mel.connect_material_expressions(p_wind, "", m1, "B")
        m2 = mel.create_material_expression(mf, unreal.MaterialExpressionMultiply, -120, 820)
        mel.connect_material_expressions(m1, "", m2, "A"); mel.connect_material_expressions(s_amp, "", m2, "B")
        m3 = mel.create_material_expression(mf, unreal.MaterialExpressionMultiply, -20, 740)
        mel.connect_material_expressions(m2, "", m3, "A"); mel.connect_material_expressions(om_v, "", m3, "B")

        vec_w = mel.create_material_expression(mf, unreal.MaterialExpressionAppendVector, 100, 740)
        c_zero = mel.create_material_expression(mf, unreal.MaterialExpressionConstant, -20, 880); c_zero.set_editor_property("r", 0.0)
        mel.connect_material_expressions(m3, "", vec_w, "A"); mel.connect_material_expressions(m3, "", vec_w, "B")
        vec3_w = mel.create_material_expression(mf, unreal.MaterialExpressionAppendVector, 220, 740)
        mel.connect_material_expressions(vec_w, "", vec3_w, "A"); mel.connect_material_expressions(c_zero, "", vec3_w, "B")
        mel.connect_material_property(vec3_w, "", unreal.MaterialProperty.MP_WORLD_POSITION_OFFSET)

    mel.recompile_material(mf)
    eal.save_loaded_asset(mf, False)

    # ---- B. M_WG_OpaquePBR (Bark, Timber, Plaster, Roof, Stone) ----
    mo = create_or_load_mat("M_WG_OpaquePBR")
    tc = mel.create_material_expression(mo, unreal.MaterialExpressionTextureCoordinate, -900, 0)
    s_uv = mel.create_material_expression(mo, unreal.MaterialExpressionScalarParameter, -900, 120)
    s_uv.set_editor_property("parameter_name", "UVTile"); s_uv.set_editor_property("default_value", 1.0)
    uv_mul = mel.create_material_expression(mo, unreal.MaterialExpressionMultiply, -720, 40)
    mel.connect_material_expressions(tc, "", uv_mul, "A"); mel.connect_material_expressions(s_uv, "", uv_mul, "B")

    t_alb = mel.create_material_expression(mo, unreal.MaterialExpressionTextureSampleParameter2D, -500, -100)
    t_alb.set_editor_property("parameter_name", "AlbedoTex"); t_alb.set_editor_property("texture", tex_map["T_WG_SholaBark_Albedo"])
    mel.connect_material_expressions(uv_mul, "", t_alb, "UVs")

    v_c = mel.create_material_expression(mo, unreal.MaterialExpressionVectorParameter, -500, 120)
    v_c.set_editor_property("parameter_name", "Tint"); v_c.set_editor_property("default_value", unreal.LinearColor(1.0, 1.0, 1.0, 1.0))
    mul_bc = mel.create_material_expression(mo, unreal.MaterialExpressionMultiply, -240, -60)
    mel.connect_material_expressions(t_alb, "RGB", mul_bc, "A"); mel.connect_material_expressions(v_c, "", mul_bc, "B")

    s_r = mel.create_material_expression(mo, unreal.MaterialExpressionScalarParameter, -500, 300)
    s_r.set_editor_property("parameter_name", "BaseRoughness"); s_r.set_editor_property("default_value", 0.85)
    if mpc:
        pw = mel.create_material_expression(mo, unreal.MaterialExpressionCollectionParameter, -500, 420)
        pw.set_editor_property("collection", mpc); pw.set_editor_property("parameter_name", "Wetness")
        c_wet_r = mel.create_material_expression(mo, unreal.MaterialExpressionConstant, -500, 520); c_wet_r.set_editor_property("r", 0.25)
        lrp_r = mel.create_material_expression(mo, unreal.MaterialExpressionLinearInterpolate, -240, 340)
        mel.connect_material_expressions(s_r, "", lrp_r, "A"); mel.connect_material_expressions(c_wet_r, "", lrp_r, "B"); mel.connect_material_expressions(pw, "", lrp_r, "Alpha")
        mel.connect_material_property(lrp_r, "", unreal.MaterialProperty.MP_ROUGHNESS)

        c_wet_d = mel.create_material_expression(mo, unreal.MaterialExpressionConstant, -480, -240); c_wet_d.set_editor_property("r", 0.65)
        mul_dark = mel.create_material_expression(mo, unreal.MaterialExpressionMultiply, -220, -200)
        mel.connect_material_expressions(mul_bc, "", mul_dark, "A"); mel.connect_material_expressions(c_wet_d, "", mul_dark, "B")
        lrp_bc = mel.create_material_expression(mo, unreal.MaterialExpressionLinearInterpolate, -60, -100)
        mel.connect_material_expressions(mul_bc, "", lrp_bc, "A"); mel.connect_material_expressions(mul_dark, "", lrp_bc, "B"); mel.connect_material_expressions(pw, "", lrp_bc, "Alpha")
        mel.connect_material_property(lrp_bc, "", unreal.MaterialProperty.MP_BASE_COLOR)
    else:
        mel.connect_material_property(mul_bc, "", unreal.MaterialProperty.MP_BASE_COLOR)
        mel.connect_material_property(s_r, "", unreal.MaterialProperty.MP_ROUGHNESS)

    t_no = mel.create_material_expression(mo, unreal.MaterialExpressionTextureSampleParameter2D, -500, 620)
    t_no.set_editor_property("parameter_name", "NormalTex")
    t_no.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
    t_no.set_editor_property("texture", tex_map["T_WG_SholaBark_Normal"])
    mel.connect_material_expressions(uv_mul, "", t_no, "UVs")
    mel.connect_material_property(t_no, "RGB", unreal.MaterialProperty.MP_NORMAL)
    mel.recompile_material(mo)
    eal.save_loaded_asset(mo, False)

    # ---- C. M_WG_RockCliffPBR (Rock + Top-Slope Moss + Wetness) ----
    mr = create_or_load_mat("M_WG_RockCliffPBR")
    tc_r = mel.create_material_expression(mr, unreal.MaterialExpressionTextureCoordinate, -950, 0)
    s_uvr = mel.create_material_expression(mr, unreal.MaterialExpressionScalarParameter, -950, 120)
    s_uvr.set_editor_property("parameter_name", "UVTile"); s_uvr.set_editor_property("default_value", 1.0)
    uv_mr = mel.create_material_expression(mr, unreal.MaterialExpressionMultiply, -780, 40)
    mel.connect_material_expressions(tc_r, "", uv_mr, "A"); mel.connect_material_expressions(s_uvr, "", uv_mr, "B")

    t_rk = mel.create_material_expression(mr, unreal.MaterialExpressionTextureSampleParameter2D, -560, -120)
    t_rk.set_editor_property("parameter_name", "RockAlbedo"); t_rk.set_editor_property("texture", tex_map["T_WG_GraniteCliff_Albedo"])
    mel.connect_material_expressions(uv_mr, "", t_rk, "UVs")

    t_moss = mel.create_material_expression(mr, unreal.MaterialExpressionTextureSampleParameter2D, -560, 100)
    t_moss.set_editor_property("parameter_name", "TopMossAlbedo"); t_moss.set_editor_property("texture", tex_map["T_WG_MeadowTurf_Albedo"])
    mel.connect_material_expressions(uv_mr, "", t_moss, "UVs")

    wn_r = mel.create_material_expression(mr, unreal.MaterialExpressionVertexNormalWS, -780, 280)
    nz = mel.create_material_expression(mr, unreal.MaterialExpressionComponentMask, -620, 280)
    nz.set_editor_property("r", False); nz.set_editor_property("g", False); nz.set_editor_property("b", True)
    mel.connect_material_expressions(wn_r, "", nz, "")
    sub_m = mel.create_material_expression(mr, unreal.MaterialExpressionSubtract, -460, 280)
    c_m0 = mel.create_material_expression(mr, unreal.MaterialExpressionConstant, -600, 380); c_m0.set_editor_property("r", 0.58)
    mel.connect_material_expressions(nz, "", sub_m, "A"); mel.connect_material_expressions(c_m0, "", sub_m, "B")
    mul_m = mel.create_material_expression(mr, unreal.MaterialExpressionMultiply, -320, 280)
    c_m1 = mel.create_material_expression(mr, unreal.MaterialExpressionConstant, -460, 380); c_m1.set_editor_property("r", 4.0)
    mel.connect_material_expressions(sub_m, "", mul_m, "A"); mel.connect_material_expressions(c_m1, "", mul_m, "B")
    clp_m = mel.create_material_expression(mr, unreal.MaterialExpressionClamp, -180, 280)
    mel.connect_material_expressions(mul_m, "", clp_m, "")

    lrp_top = mel.create_material_expression(mr, unreal.MaterialExpressionLinearInterpolate, -40, 0)
    mel.connect_material_expressions(t_rk, "RGB", lrp_top, "A"); mel.connect_material_expressions(t_moss, "RGB", lrp_top, "B"); mel.connect_material_expressions(clp_m, "", lrp_top, "Alpha")
    mel.connect_material_property(lrp_top, "", unreal.MaterialProperty.MP_BASE_COLOR)

    t_rn = mel.create_material_expression(mr, unreal.MaterialExpressionTextureSampleParameter2D, -560, 480)
    t_rn.set_editor_property("parameter_name", "RockNormal"); t_rn.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
    t_rn.set_editor_property("texture", tex_map["T_WG_GraniteCliff_Normal"])
    mel.connect_material_expressions(uv_mr, "", t_rn, "UVs")
    mel.connect_material_property(t_rn, "RGB", unreal.MaterialProperty.MP_NORMAL)

    c_rr = mel.create_material_expression(mr, unreal.MaterialExpressionConstant, -260, 480); c_rr.set_editor_property("r", 0.82)
    mel.connect_material_property(c_rr, "", unreal.MaterialProperty.MP_ROUGHNESS)
    mel.recompile_material(mr)
    eal.save_loaded_asset(mr, False)

    # ---- D. M_WG_Landscape (Textured Altitude + Slope + Shoreline + Wetness Terrain Material) ----
    ml = create_or_load_mat("M_WG_Landscape")
    # World XY UV tiling (0.00055 -> ~18m repeat, blended across altitude & slope)
    wp = mel.create_material_expression(ml, unreal.MaterialExpressionWorldPosition, -1400, 0)
    wp_xy = mel.create_material_expression(ml, unreal.MaterialExpressionComponentMask, -1200, 0)
    wp_xy.set_editor_property("r", True); wp_xy.set_editor_property("g", True)
    mel.connect_material_expressions(wp, "", wp_xy, "")
    wp_z = mel.create_material_expression(ml, unreal.MaterialExpressionComponentMask, -1200, 120)
    wp_z.set_editor_property("r", False); wp_z.set_editor_property("g", False); wp_z.set_editor_property("b", True)
    mel.connect_material_expressions(wp, "", wp_z, "")

    c_tile = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -1200, -100); c_tile.set_editor_property("r", 0.0014)
    uv_w = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -1000, -20)
    mel.connect_material_expressions(wp_xy, "", uv_w, "A"); mel.connect_material_expressions(c_tile, "", uv_w, "B")

    c_macro = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -1200, -220); c_macro.set_editor_property("r", 0.00018)
    uv_macro = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -1000, -200)
    mel.connect_material_expressions(wp_xy, "", uv_macro, "A"); mel.connect_material_expressions(c_macro, "", uv_macro, "B")

    t_grass = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -760, -320)
    t_grass.set_editor_property("texture", tex_map["T_WG_MeadowTurf_Albedo"])
    mel.connect_material_expressions(uv_w, "", t_grass, "UVs")

    t_macro = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -760, -520)
    t_macro.set_editor_property("texture", tex_map["T_WG_MeadowTurf_Albedo"])
    mel.connect_material_expressions(uv_macro, "", t_macro, "UVs")

    lrp_gm = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -560, -360)
    c_gm_a = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -740, -400); c_gm_a.set_editor_property("r", 0.35)
    mel.connect_material_expressions(t_grass, "RGB", lrp_gm, "A"); mel.connect_material_expressions(t_macro, "RGB", lrp_gm, "B"); mel.connect_material_expressions(c_gm_a, "", lrp_gm, "Alpha")

    t_soil = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -760, -100)
    t_soil.set_editor_property("texture", tex_map["T_WG_SoilTrail_Albedo"])
    mel.connect_material_expressions(uv_w, "", t_soil, "UVs")

    t_cliff = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -760, 120)
    t_cliff.set_editor_property("texture", tex_map["T_WG_GraniteCliff_Albedo"])
    mel.connect_material_expressions(uv_w, "", t_cliff, "UVs")

    # Altitude blend: below 145,000cm warmer foothill soil/forest; above 145,000cm montane grass/forest
    s_alt = mel.create_material_expression(ml, unreal.MaterialExpressionScalarParameter, -960, 260)
    s_alt.set_editor_property("parameter_name", "ForestElevCm"); s_alt.set_editor_property("default_value", 160000.0)
    sub_a = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -760, 280)
    mel.connect_material_expressions(wp_z, "", sub_a, "A"); mel.connect_material_expressions(s_alt, "", sub_a, "B")
    div_a = mel.create_material_expression(ml, unreal.MaterialExpressionDivide, -620, 280)
    c_diva = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -760, 380); c_diva.set_editor_property("r", 35000.0)
    mel.connect_material_expressions(sub_a, "", div_a, "A"); mel.connect_material_expressions(c_diva, "", div_a, "B")
    clp_a = mel.create_material_expression(ml, unreal.MaterialExpressionClamp, -480, 280)
    mel.connect_material_expressions(div_a, "", clp_a, "")

    lrp_fg = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -420, -140)
    mel.connect_material_expressions(t_soil, "RGB", lrp_fg, "A"); mel.connect_material_expressions(lrp_gm, "", lrp_fg, "B"); mel.connect_material_expressions(clp_a, "", lrp_fg, "Alpha")

    # Slope cliff mask from VertexNormalWS.Z (< 0.86 transitions sharply to GraniteCliff!)
    wn_l = mel.create_material_expression(ml, unreal.MaterialExpressionVertexNormalWS, -960, 500)
    wnz = mel.create_material_expression(ml, unreal.MaterialExpressionComponentMask, -780, 500)
    wnz.set_editor_property("r", False); wnz.set_editor_property("g", False); wnz.set_editor_property("b", True)
    mel.connect_material_expressions(wn_l, "", wnz, "")
    sub_s = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -620, 500)
    c_s0 = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -780, 580); c_s0.set_editor_property("r", 0.86)
    mel.connect_material_expressions(c_s0, "", sub_s, "A"); mel.connect_material_expressions(wnz, "", sub_s, "B")
    mul_s = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -480, 500)
    c_s1 = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -620, 580); c_s1.set_editor_property("r", 6.5)
    mel.connect_material_expressions(sub_s, "", mul_s, "A"); mel.connect_material_expressions(c_s1, "", mul_s, "B")
    clp_s = mel.create_material_expression(ml, unreal.MaterialExpressionClamp, -340, 500)
    mel.connect_material_expressions(mul_s, "", clp_s, "")

    lrp_cliff = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -180, -40)
    mel.connect_material_expressions(lrp_fg, "", lrp_cliff, "A"); mel.connect_material_expressions(t_cliff, "RGB", lrp_cliff, "B"); mel.connect_material_expressions(clp_s, "", lrp_cliff, "Alpha")

    # Normal map blending grass & cliff normals cleanly
    tn_gr = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -760, 720)
    tn_gr.set_editor_property("texture", tex_map["T_WG_MeadowTurf_Normal"]); tn_gr.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
    mel.connect_material_expressions(uv_w, "", tn_gr, "UVs")
    tn_cl = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -760, 920)
    tn_cl.set_editor_property("texture", tex_map["T_WG_GraniteCliff_Normal"]); tn_cl.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
    mel.connect_material_expressions(uv_w, "", tn_cl, "UVs")
    lrp_n = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -180, 760)
    mel.connect_material_expressions(tn_gr, "RGB", lrp_n, "A"); mel.connect_material_expressions(tn_cl, "RGB", lrp_n, "B"); mel.connect_material_expressions(clp_s, "", lrp_n, "Alpha")
    mel.connect_material_property(lrp_n, "", unreal.MaterialProperty.MP_NORMAL)

    # WaterLevelCm shoreline darkening + Rain Wetness roughness
    s_wl = mel.create_material_expression(ml, unreal.MaterialExpressionScalarParameter, -960, -460)
    s_wl.set_editor_property("parameter_name", "WaterLevelCm"); s_wl.set_editor_property("default_value", 213500.0)
    sub_wl = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -740, -460)
    mel.connect_material_expressions(wp_z, "", sub_wl, "A"); mel.connect_material_expressions(s_wl, "", sub_wl, "B")
    div_wl = mel.create_material_expression(ml, unreal.MaterialExpressionDivide, -600, -460)
    c_wl = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -740, -540); c_wl.set_editor_property("r", 380.0)
    mel.connect_material_expressions(sub_wl, "", div_wl, "A"); mel.connect_material_expressions(c_wl, "", div_wl, "B")
    clp_wl = mel.create_material_expression(ml, unreal.MaterialExpressionClamp, -460, -460)
    mel.connect_material_expressions(div_wl, "", clp_wl, "")
    v_wet = mel.create_material_expression(ml, unreal.MaterialExpressionConstant3Vector, -460, -340)
    v_wet.set_editor_property("constant", unreal.LinearColor(0.08, 0.06, 0.04, 1.0))
    lrp_shore = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, 40, -140)
    mel.connect_material_expressions(v_wet, "", lrp_shore, "A"); mel.connect_material_expressions(lrp_cliff, "", lrp_shore, "B"); mel.connect_material_expressions(clp_wl, "", lrp_shore, "Alpha")
    mel.connect_material_property(lrp_shore, "", unreal.MaterialProperty.MP_BASE_COLOR)

    if mpc:
        pw_l = mel.create_material_expression(ml, unreal.MaterialExpressionCollectionParameter, -260, 420)
        pw_l.set_editor_property("collection", mpc); pw_l.set_editor_property("parameter_name", "Wetness")
        lrp_lr = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, 40, 420)
        c_dry_l = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -120, 340); c_dry_l.set_editor_property("r", 0.88)
        c_wet_l = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -120, 480); c_wet_l.set_editor_property("r", 0.28)
        mel.connect_material_expressions(c_dry_l, "", lrp_lr, "A"); mel.connect_material_expressions(c_wet_l, "", lrp_lr, "B"); mel.connect_material_expressions(pw_l, "", lrp_lr, "Alpha")
        mel.connect_material_property(lrp_lr, "", unreal.MaterialProperty.MP_ROUGHNESS)

    mel.recompile_material(ml)
    eal.save_loaded_asset(ml, False)

    # Material Instance for Western Ghats Landscape
    mi_l_path = "/Game/TheWhisperingWilds/World/Terrain/MI_TN_WesternGhats_Landscape"
    if eal.does_asset_exist(mi_l_path):
        mi_l = unreal.load_asset(mi_l_path)
    else:
        mi_l = at.create_asset("MI_TN_WesternGhats_Landscape", "/Game/TheWhisperingWilds/World/Terrain", unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    mi_l.set_editor_property("parent", ml)
    mel.set_material_instance_scalar_parameter_value(mi_l, "WaterLevelCm", 213500.0)
    mel.set_material_instance_scalar_parameter_value(mi_l, "ForestElevCm", 155000.0)
    eal.save_loaded_asset(mi_l, False)

    # ---- E. Build MI_WG_* Material Instances ----
    def make_mi(name, parent, tex_params=None, scalar_params=None, vec_params=None):
        p = f"{MAT_UE}/{name}"
        if eal.does_asset_exist(p):
            mi = unreal.load_asset(p)
        else:
            mi = at.create_asset(name, MAT_UE, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
        mi.set_editor_property("parent", parent)
        for k, t in (tex_params or {}).items():
            mel.set_material_instance_texture_parameter_value(mi, k, t)
        for k, s in (scalar_params or {}).items():
            mel.set_material_instance_scalar_parameter_value(mi, k, float(s))
        for k, v in (vec_params or {}).items():
            mel.set_material_instance_vector_parameter_value(mi, k, v)
        eal.save_loaded_asset(mi, False)
        return mi

    mis = {
        "shola_bark": make_mi("MI_WG_SholaBark", mo, {"AlbedoTex": tex_map["T_WG_SholaBark_Albedo"], "NormalTex": tex_map["T_WG_SholaBark_Normal"]}, {"UVTile": 1.5, "BaseRoughness": 0.9}),
        "conifer_bark": make_mi("MI_WG_ConiferBark", mo, {"AlbedoTex": tex_map["T_WG_ConiferBark_Albedo"], "NormalTex": tex_map["T_WG_ConiferBark_Normal"]}, {"UVTile": 1.5, "BaseRoughness": 0.88}),
        "shola_leaf": make_mi("MI_WG_SholaLeaf", mf, {"FoliageRGBA": tex_map["T_WG_SholaLeaf_RGBA"], "FoliageNormal": tex_map["T_WG_SholaLeaf_Normal"]}, {"RoughnessVal": 0.52, "WindAmpCm": 6.5, "SubsurfaceMul": 0.35}),
        "pine_needles": make_mi("MI_WG_PineNeedles", mf, {"FoliageRGBA": tex_map["T_WG_PineNeedles_RGBA"], "FoliageNormal": tex_map["T_WG_PineNeedles_Normal"]}, {"RoughnessVal": 0.60, "WindAmpCm": 5.0, "SubsurfaceMul": 0.22}),
        "tea_leaves": make_mi("MI_WG_TeaLeaves", mf, {"FoliageRGBA": tex_map["T_WG_TeaLeaves_RGBA"], "FoliageNormal": tex_map["T_WG_TeaLeaves_Normal"]}, {"RoughnessVal": 0.45, "WindAmpCm": 3.5, "SubsurfaceMul": 0.40}),
        "fern_frond": make_mi("MI_WG_FernFrond", mf, {"FoliageRGBA": tex_map["T_WG_FernFrond_RGBA"], "FoliageNormal": tex_map["T_WG_FernFrond_Normal"]}, {"RoughnessVal": 0.55, "WindAmpCm": 5.5, "SubsurfaceMul": 0.38}),
        "grass_card": make_mi("MI_WG_GrassCard", mf, {"FoliageRGBA": tex_map["T_WG_GrassCard_RGBA"], "FoliageNormal": tex_map["T_WG_GrassCard_Normal"]}, {"RoughnessVal": 0.62, "WindAmpCm": 8.5, "SubsurfaceMul": 0.32}),
        "granite_cliff": make_mi("MI_WG_GraniteCliff", mr, {"RockAlbedo": tex_map["T_WG_GraniteCliff_Albedo"], "RockNormal": tex_map["T_WG_GraniteCliff_Normal"], "TopMossAlbedo": tex_map["T_WG_MeadowTurf_Albedo"]}, {"UVTile": 1.2}),
        "mossy_rock": make_mi("MI_WG_MossyRock", mr, {"RockAlbedo": tex_map["T_WG_MossyRock_Albedo"], "RockNormal": tex_map["T_WG_MossyRock_Normal"], "TopMossAlbedo": tex_map["T_WG_MeadowTurf_Albedo"]}, {"UVTile": 1.0}),
        "timber": make_mi("MI_WG_AgedTimber", mo, {"AlbedoTex": tex_map["T_WG_AgedTimber_Albedo"], "NormalTex": tex_map["T_WG_AgedTimber_Normal"]}, {"UVTile": 1.2, "BaseRoughness": 0.85}),
        "roof": make_mi("MI_WG_TerracottaTile", mo, {"AlbedoTex": tex_map["T_WG_TerracottaTile_Albedo"], "NormalTex": tex_map["T_WG_TerracottaTile_Normal"]}, {"UVTile": 1.6, "BaseRoughness": 0.72}),
        "plaster": make_mi("MI_WG_HamletPlaster", mo, {"AlbedoTex": tex_map["T_WG_HamletPlaster_Albedo"], "NormalTex": tex_map["T_WG_HamletPlaster_Normal"]}, {"UVTile": 1.0, "BaseRoughness": 0.88}),
        "stone": make_mi("MI_WG_StoneWall", mo, {"AlbedoTex": tex_map["T_WG_MossyRock_Albedo"], "NormalTex": tex_map["T_WG_MossyRock_Normal"]}, {"UVTile": 1.2, "BaseRoughness": 0.86}),
        "road_trail": make_mi("MI_WG_TrailRoad", mo, {"AlbedoTex": tex_map["T_WG_SoilTrail_Albedo"], "NormalTex": tex_map["T_WG_SoilTrail_Normal"]}, {"UVTile": 1.5, "BaseRoughness": 0.90}),
    }
    return mis


def import_meshes(mis):
    manifest = json.load(open(os.path.join(MESH_DISK, "env_meshes_manifest.json")))
    screen_sizes = [1.0, 0.42, 0.14]
    slot_map_per_mesh = {
        "SM_WG_SholaTree_A": {"bark": mis["shola_bark"], "leaf": mis["shola_leaf"]},
        "SM_WG_SholaTree_B": {"bark": mis["shola_bark"], "leaf": mis["shola_leaf"]},
        "SM_WG_Conifer_A": {"bark": mis["conifer_bark"], "leaf": mis["pine_needles"]},
        "SM_WG_TeaBush_A": {"bark": mis["shola_bark"], "leaf": mis["tea_leaves"]},
        "SM_WG_Fern_A": {"leaf": mis["fern_frond"]},
        "SM_WG_GrassClump_A": {"leaf": mis["grass_card"]},
        "SM_WG_CliffOutcrop_A": {"rock": mis["granite_cliff"]},
        "SM_WG_Boulder_A": {"rock": mis["mossy_rock"]},
        "SM_WG_FallenLog_A": {"bark": mis["shola_bark"]},
        "SM_WG_DeadwoodSnag_A": {"bark": mis["conifer_bark"]},
        "SM_WG_MilestonePost": {"stone": mis["stone"], "plaster": mis["plaster"]},
        "SM_WG_WoodenSignpost": {"timber": mis["timber"]},
        "SM_WG_CairnStones": {"rock": mis["mossy_rock"]},
        "SM_WG_TimberBridge": {"stone": mis["stone"], "timber": mis["timber"]},
        "SM_WG_HamletCottage": {"stone": mis["stone"], "plaster": mis["plaster"], "timber": mis["timber"], "roof": mis["roof"]},
        "SM_WG_WatchTower": {"stone": mis["stone"], "timber": mis["timber"], "roof": mis["roof"]},
    }

    imported_summary = {}
    for mname, info in manifest.items():
        obj0 = os.path.join(MESH_DISK, f"{mname}_LOD0.obj")
        upath = f"{MESH_UE}/{mname}"
        task = unreal.AssetImportTask()
        task.filename = obj0
        task.destination_path = MESH_UE
        task.destination_name = mname
        task.replace_existing = True
        task.automated = True
        task.save = False
        at.import_asset_tasks([task])

        sm = unreal.load_asset(upath)
        if not sm:
            imported_summary[mname] = {"error": "load failed"}
            continue

        # Ensure Nanite stays disabled for D3D11/SM5 compatibility
        ns = sm.get_editor_property("nanite_settings")
        if ns.enabled:
            ns.enabled = False
            sm.set_editor_property("nanite_settings", ns)

        # Assign Material Instances per slot
        s_map = slot_map_per_mesh.get(mname, {})
        mats = sm.get_editor_property("static_materials")
        for idx, mat_slot in enumerate(mats):
            sn = str(mat_slot.get_editor_property("material_slot_name")).lower()
            assigned = None
            for k, mi in s_map.items():
                if k in sn:
                    assigned = mi
                    break
            if assigned:
                sm.set_material(idx, assigned)

        # Configure explicit LODs
        n_lods = info["lods"]
        if n_lods > 1:
            slib.remove_lods(sm)
            opts = unreal.StaticMeshReductionOptions()
            opts.auto_compute_lod_screen_size = False
            rlist = []
            for l_i in range(n_lods):
                rs = unreal.StaticMeshReductionSettings()
                rs.percent_triangles = 1.0 if l_i == 0 else (0.45 if l_i == 1 else 0.18)
                rs.screen_size = screen_sizes[min(l_i, len(screen_sizes) - 1)]
                rlist.append(rs)
            opts.reduction_settings = rlist
            slib.set_lods_with_notification(sm, opts, True)
            for l_i in range(1, n_lods):
                lod_obj = os.path.join(MESH_DISK, f"{mname}_LOD{l_i}.obj")
                if os.path.exists(lod_obj):
                    slib.import_lod(sm, l_i, lod_obj)

        # Non-blocking collision on soft ferns/grass/leaves; trunk/structure collision on trees/props
        slib.remove_collisions(sm)
        bd = sm.get_editor_property("body_setup")
        if bd:
            bd.set_editor_property("collision_trace_flag", unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)
        for idx, mat_slot in enumerate(mats):
            sn = str(mat_slot.get_editor_property("material_slot_name")).lower()
            enable_col = mname not in ("SM_WG_Fern_A", "SM_WG_GrassClump_A") and ("leaf" not in sn)
            for lod_i in range(sm.get_num_lods()):
                try:
                    slib.enable_section_collision(sm, enable_col, lod_i, idx)
                except Exception:
                    pass
        eal.save_loaded_asset(sm, False)
        imported_summary[mname] = {
            "lods": sm.get_num_lods(),
            "tris": [sm.get_num_triangles(i) for i in range(sm.get_num_lods())],
            "slots": [str(m.get_editor_property("material_slot_name")) for m in sm.get_editor_property("static_materials")],
        }
    return imported_summary


tex_map = import_textures()
mis = build_materials(tex_map)
meshes = import_meshes(mis)
saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
result = {"tex_count": len(tex_map), "mi_count": len(mis), "meshes": meshes, "saved": saved}
