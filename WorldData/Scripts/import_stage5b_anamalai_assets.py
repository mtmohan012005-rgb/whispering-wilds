"""Import Stage 5B Anamalai textures, heightmap, ambient audio, M_ANM_Landscape + MIs, and 8 multi-LOD StaticMeshes."""

import os
import unreal

at = unreal.AssetToolsHelpers.get_asset_tools()
eal = unreal.EditorAssetLibrary
mel = unreal.MaterialEditingLibrary
sm_sub = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)

TEX_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\Anamalai\Textures"
MESH_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\Anamalai\Meshes"
AUD_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\Audio"
PACKED_DEM = r"D:\TheWhisperingWilds\WorldData\Derived\Anamalai_Valparai_8km_2017x2017_packed_rgba.png"

BASE_UE = "/Game/TheWhisperingWilds/World/Anamalai"
TEX_UE = f"{BASE_UE}/Textures"
MAT_UE = f"{BASE_UE}/Materials"
MESH_UE = f"{BASE_UE}/Meshes"
AUD_UE = f"{BASE_UE}/Audio"

for d in (TEX_UE, MAT_UE, MESH_UE, AUD_UE):
    eal.make_directory(d)

touched = set()


def import_asset(src_path: str, dest_dir: str, dest_name: str):
    tasks = []
    t = unreal.AssetImportTask()
    t.filename = src_path
    t.destination_path = dest_dir
    t.destination_name = dest_name
    t.replace_existing = True
    t.automated = True
    t.save = False
    if src_path.lower().endswith(".obj"):
        ui = unreal.FbxImportUI()
        ui.set_editor_property("import_mesh", True)
        ui.set_editor_property("import_textures", False)
        ui.set_editor_property("import_materials", False)
        ui.set_editor_property("import_animations", False)
        smd = ui.static_mesh_import_data
        smd.set_editor_property("combine_meshes", True)
        smd.set_editor_property("auto_generate_collision", True)
        smd.set_editor_property("build_nanite", False)
        t.options = ui
    tasks.append(t)
    at.import_asset_tasks(tasks)
    asset = unreal.load_asset(f"{dest_dir}/{dest_name}")
    if asset:
        touched.add(asset.get_outermost())
    return asset


# =========================================================================
# 1. TEXTURES (22 biome PNGs + T_Anamalai_HeightPacked)
# =========================================================================
_MAT_ONLY = bool(globals().get("WW_ANM_MAT_ONLY", False))
tex_map = {}
aud_map = {}
if _MAT_ONLY:
    for name in ("T_ANM_GrassHillsTurf_Albedo", "T_ANM_HumusLoam_Albedo", "T_ANM_WetGneiss_Albedo", "T_ANM_WetGneiss_Normal"):
        tex_map[name] = unreal.load_asset(f"{TEX_UE}/{name}")
else:
    for fname in sorted(os.listdir(TEX_SRC)):
        if not fname.lower().endswith(".png"):
            continue
        name = os.path.splitext(fname)[0]
        tex = import_asset(os.path.join(TEX_SRC, fname), TEX_UE, name)
        if not tex:
            raise RuntimeError(f"Failed texture import: {fname}")
        if name.endswith("_Normal"):
            tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_NORMALMAP)
            tex.set_editor_property("srgb", False)
        else:
            tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_DEFAULT)
            tex.set_editor_property("srgb", True)
        tex_map[name] = tex
        touched.add(tex.get_outermost())

    tex_dem = import_asset(PACKED_DEM, TEX_UE, "T_Anamalai_HeightPacked")
    tex_dem.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_VECTOR_DISPLACEMENTMAP)
    tex_dem.set_editor_property("srgb", False)
    tex_dem.set_editor_property("filter", unreal.TextureFilter.TF_NEAREST)
    tex_dem.set_editor_property("mip_gen_settings", unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)
    tex_dem.set_editor_property("never_stream", True)
    touched.add(tex_dem.get_outermost())


    # =========================================================================
    # 2. AMBIENT AUDIO (3 seamless looping tropical WAVs)
    # =========================================================================
    for wav_name in ("Amb_ANM_RainforestChorus", "Amb_ANM_MonsoonRiver", "Amb_ANM_ForestWind"):
        snd = import_asset(os.path.join(AUD_SRC, f"{wav_name}.wav"), AUD_UE, wav_name)
        if not snd:
            raise RuntimeError(f"Failed WAV import: {wav_name}")
        snd.set_editor_property("looping", True)
        aud_map[wav_name] = snd
        touched.add(snd.get_outermost())


# =========================================================================
# 3. ANAMALAI OPTIMIZED LANDSCAPE MATERIAL (Wet Roughness >= 0.66, Valley Moss Blend, 5 samplers)
# =========================================================================
mpc = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/MPC_Environment")
mat_factory = unreal.MaterialFactoryNew()
m_ls_path = f"{MAT_UE}/M_ANM_Landscape"
if eal.does_asset_exist(m_ls_path):
    ml = unreal.load_asset(m_ls_path)
    mel.delete_all_material_expressions(ml)
else:
    ml = at.create_asset("M_ANM_Landscape", MAT_UE, unreal.Material, mat_factory)

wp = mel.create_material_expression(ml, unreal.MaterialExpressionWorldPosition, -1450, 0)
wp_xy = mel.create_material_expression(ml, unreal.MaterialExpressionComponentMask, -1250, -40)
wp_xy.set_editor_property("r", True); wp_xy.set_editor_property("g", True); wp_xy.set_editor_property("b", False)
mel.connect_material_expressions(wp, "", wp_xy, "")
wp_z = mel.create_material_expression(ml, unreal.MaterialExpressionComponentMask, -1250, 140)
wp_z.set_editor_property("r", False); wp_z.set_editor_property("g", False); wp_z.set_editor_property("b", True)
mel.connect_material_expressions(wp, "", wp_z, "")

c_tile = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -1250, -160); c_tile.set_editor_property("r", 0.0014)
uv_w = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -1040, -60)
mel.connect_material_expressions(wp_xy, "", uv_w, "A"); mel.connect_material_expressions(c_tile, "", uv_w, "B")

c_macro = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -1250, -280); c_macro.set_editor_property("r", 0.00018)
uv_m = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -1040, -240)
mel.connect_material_expressions(wp_xy, "", uv_m, "A"); mel.connect_material_expressions(c_macro, "", uv_m, "B")

t_turf = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -780, -340)
t_turf.set_editor_property("texture", tex_map["T_ANM_GrassHillsTurf_Albedo"])
mel.connect_material_expressions(uv_w, "", t_turf, "UVs")

t_macro = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -780, -540)
t_macro.set_editor_property("texture", tex_map["T_ANM_GrassHillsTurf_Albedo"])
mel.connect_material_expressions(uv_m, "", t_macro, "UVs")

c_m_bias = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -560, -520); c_m_bias.set_editor_property("r", 0.65)
mul_tm = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -520, -380)
mel.connect_material_expressions(t_turf, "RGB", mul_tm, "A"); mel.connect_material_expressions(t_macro, "RGB", mul_tm, "B")
mul_tb = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -380, -380)
c_boost = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -540, -300); c_boost.set_editor_property("r", 2.0)
mel.connect_material_expressions(mul_tm, "", mul_tb, "A"); mel.connect_material_expressions(c_boost, "", mul_tb, "B")
lrp_turf = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -240, -340)
mel.connect_material_expressions(t_turf, "RGB", lrp_turf, "A")
mel.connect_material_expressions(mul_tb, "", lrp_turf, "B")
mel.connect_material_expressions(c_m_bias, "", lrp_turf, "Alpha")

t_loam = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -780, -100)
t_loam.set_editor_property("texture", tex_map["T_ANM_HumusLoam_Albedo"])
mel.connect_material_expressions(uv_w, "", t_loam, "UVs")

t_rock = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -780, 120)
t_rock.set_editor_property("texture", tex_map["T_ANM_WetGneiss_Albedo"])
mel.connect_material_expressions(uv_w, "", t_rock, "UVs")

t_rnrm = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -780, 340)
t_rnrm.set_editor_property("texture", tex_map["T_ANM_WetGneiss_Normal"])
t_rnrm.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
mel.connect_material_expressions(uv_w, "", t_rnrm, "UVs")
mel.connect_material_property(t_rnrm, "RGB", unreal.MaterialProperty.MP_NORMAL)

# Altitude transition: Forest/Humus (< ForestElevCm=123000) -> Grass Hills Turf (> ~137000)
s_f_el = mel.create_material_expression(ml, unreal.MaterialExpressionScalarParameter, -1040, 220)
s_f_el.set_editor_property("parameter_name", "ForestElevCm"); s_f_el.set_editor_property("default_value", 123000.0)
sub_el = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -860, 200)
mel.connect_material_expressions(wp_z, "", sub_el, "A"); mel.connect_material_expressions(s_f_el, "", sub_el, "B")
c_f_inv = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -860, 290); c_f_inv.set_editor_property("r", 0.0000714)
mul_el = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -700, 220)
mel.connect_material_expressions(sub_el, "", mul_el, "A"); mel.connect_material_expressions(c_f_inv, "", mul_el, "B")
clp_el = mel.create_material_expression(ml, unreal.MaterialExpressionClamp, -560, 220)
mel.connect_material_expressions(mul_el, "", clp_el, "")

# Valley forest floor blends 45% emerald turf moss into dark humus loam below ForestElevCm=123000
c_valley_moss = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -360, -160); c_valley_moss.set_editor_property("r", 0.45)
lrp_forest_floor = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -240, -160)
mel.connect_material_expressions(t_loam, "RGB", lrp_forest_floor, "A")
mel.connect_material_expressions(lrp_turf, "", lrp_forest_floor, "B")
mel.connect_material_expressions(c_valley_moss, "", lrp_forest_floor, "Alpha")

lrp_bio = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -120, -140)
mel.connect_material_expressions(lrp_forest_floor, "", lrp_bio, "A")
mel.connect_material_expressions(lrp_turf, "", lrp_bio, "B")
mel.connect_material_expressions(clp_el, "", lrp_bio, "Alpha")

# Shoreline rock margin around WaterLevelCm=99600
s_wl = mel.create_material_expression(ml, unreal.MaterialExpressionScalarParameter, -1040, 420)
s_wl.set_editor_property("parameter_name", "WaterLevelCm"); s_wl.set_editor_property("default_value", 99600.0)
sub_wl = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -860, 420)
mel.connect_material_expressions(wp_z, "", sub_wl, "A"); mel.connect_material_expressions(s_wl, "", sub_wl, "B")
c_w_inv = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -860, 510); c_w_inv.set_editor_property("r", 0.0015)
mul_wl = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -700, 440)
mel.connect_material_expressions(sub_wl, "", mul_wl, "A"); mel.connect_material_expressions(c_w_inv, "", mul_wl, "B")
clp_wl = mel.create_material_expression(ml, unreal.MaterialExpressionClamp, -560, 440)
mel.connect_material_expressions(mul_wl, "", clp_wl, "")
c_one = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -560, 530); c_one.set_editor_property("r", 1.0)
shore_w = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -420, 460)
mel.connect_material_expressions(c_one, "", shore_w, "A"); mel.connect_material_expressions(clp_wl, "", shore_w, "B")

# Steep cliff mask (VertexNormalWS.Z < 0.76 -> WetGneiss cliffs)
wn = mel.create_material_expression(ml, unreal.MaterialExpressionVertexNormalWS, -1040, 620)
nz = mel.create_material_expression(ml, unreal.MaterialExpressionComponentMask, -880, 620)
nz.set_editor_property("r", False); nz.set_editor_property("g", False); nz.set_editor_property("b", True)
mel.connect_material_expressions(wn, "", nz, "")
c_s_thr = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -880, 710); c_s_thr.set_editor_property("r", 0.76)
sub_s = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -720, 640)
mel.connect_material_expressions(c_s_thr, "", sub_s, "A"); mel.connect_material_expressions(nz, "", sub_s, "B")
c_s_mul = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -720, 730); c_s_mul.set_editor_property("r", 4.5)
mul_s = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -560, 640)
mel.connect_material_expressions(sub_s, "", mul_s, "A"); mel.connect_material_expressions(c_s_mul, "", mul_s, "B")
clp_s = mel.create_material_expression(ml, unreal.MaterialExpressionClamp, -420, 640)
mel.connect_material_expressions(mul_s, "", clp_s, "")

add_rk = mel.create_material_expression(ml, unreal.MaterialExpressionAdd, -260, 520)
mel.connect_material_expressions(shore_w, "", add_rk, "A"); mel.connect_material_expressions(clp_s, "", add_rk, "B")
clp_rk = mel.create_material_expression(ml, unreal.MaterialExpressionClamp, -120, 520)
mel.connect_material_expressions(add_rk, "", clp_rk, "")

lrp_dry = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, 60, -20)
mel.connect_material_expressions(lrp_bio, "", lrp_dry, "A")
mel.connect_material_expressions(t_rock, "RGB", lrp_dry, "B")
mel.connect_material_expressions(clp_rk, "", lrp_dry, "Alpha")

# Stage 5B Wetness control with >= 0.66 roughness clamp (eliminates wet storm glare & saves Intel UHD SSR budget!)
c_dry_r = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -260, 260); c_dry_r.set_editor_property("r", 0.86)
c_rk_r = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -260, 340); c_rk_r.set_editor_property("r", 0.78)
lrp_r_dry = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -80, 280)
mel.connect_material_expressions(c_dry_r, "", lrp_r_dry, "A")
mel.connect_material_expressions(c_rk_r, "", lrp_r_dry, "B")
mel.connect_material_expressions(clp_rk, "", lrp_r_dry, "Alpha")

if mpc:
    p_wet = mel.create_material_expression(ml, unreal.MaterialExpressionCollectionParameter, -120, 740)
    p_wet.set_editor_property("collection", mpc); p_wet.set_editor_property("parameter_name", "Wetness")
    c_wet_d = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, 60, 120); c_wet_d.set_editor_property("r", 0.62)
    mul_wc = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, 200, 60)
    mel.connect_material_expressions(lrp_dry, "", mul_wc, "A"); mel.connect_material_expressions(c_wet_d, "", mul_wc, "B")
    lrp_fin = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, 360, -20)
    mel.connect_material_expressions(lrp_dry, "", lrp_fin, "A"); mel.connect_material_expressions(mul_wc, "", lrp_fin, "B"); mel.connect_material_expressions(p_wet, "", lrp_fin, "Alpha")
    mel.connect_material_property(lrp_fin, "", unreal.MaterialProperty.MP_BASE_COLOR)

    c_wet_r = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, 60, 380); c_wet_r.set_editor_property("r", 0.66)
    lrp_r_fin = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, 240, 320)
    mel.connect_material_expressions(lrp_r_dry, "", lrp_r_fin, "A"); mel.connect_material_expressions(c_wet_r, "", lrp_r_fin, "B"); mel.connect_material_expressions(p_wet, "", lrp_r_fin, "Alpha")
    mel.connect_material_property(lrp_r_fin, "", unreal.MaterialProperty.MP_ROUGHNESS)
else:
    mel.connect_material_property(lrp_dry, "", unreal.MaterialProperty.MP_BASE_COLOR)
    mel.connect_material_property(lrp_r_dry, "", unreal.MaterialProperty.MP_ROUGHNESS)

mel.recompile_material(ml)
touched.add(ml.get_outermost())

# Ensure reusable Stage 5A parent materials work cleanly on PCG ISMs & spline meshes
for parent_path in (
    "/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_OpaquePBR",
    "/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_RockCliffPBR",
    "/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_FoliageMasked",
):
    pm = unreal.load_asset(parent_path)
    if pm:
        pm.set_editor_property("used_with_instanced_static_meshes", True)
        pm.set_editor_property("used_with_spline_meshes", True)
        touched.add(pm.get_outermost())

# Material Instance helper
mi_factory = unreal.MaterialInstanceConstantFactoryNew()


def make_mi(name: str, parent_asset, tex_params=None, scal_params=None, vec_params=None):
    path = f"{MAT_UE}/{name}"
    if eal.does_asset_exist(path):
        mi = unreal.load_asset(path)
    else:
        mi = at.create_asset(name, MAT_UE, unreal.MaterialInstanceConstant, mi_factory)
    mi.set_editor_property("parent", parent_asset)
    for k, v in (tex_params or {}).items():
        mel.set_material_instance_texture_parameter_value(mi, k, v)
    for k, v in (scal_params or {}).items():
        mel.set_material_instance_scalar_parameter_value(mi, k, float(v))
    for k, v in (vec_params or {}).items():
        mel.set_material_instance_vector_parameter_value(mi, k, v)
    mel.update_material_instance(mi)
    touched.add(mi.get_outermost())
    return mi


mi_ls = make_mi("MI_TN_Anamalai_Landscape", ml, scal_params={"WaterLevelCm": 99600.0, "ForestElevCm": 123000.0})

if _MAT_ONLY:
    saved = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False)
    result = {
        "material_only": True,
        "valley_moss_blend": 0.45,
        "wet_roughness": 0.66,
        "touched_packages": len(touched),
        "saved": saved,
    }
else:
    m_opaque = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_OpaquePBR")
    m_rock = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_RockCliffPBR")
    m_foliage = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_FoliageMasked")

    mi_map = {
        "rainforest_bark": make_mi("MI_ANM_RainforestBark", m_opaque, {"AlbedoTex": tex_map["T_ANM_RainforestBark_Albedo"], "NormalTex": tex_map["T_ANM_RainforestBark_Normal"]}, {"BaseRoughness": 0.88, "UVTile": 1.0}),
        "teak_bark": make_mi("MI_ANM_TeakBark", m_opaque, {"AlbedoTex": tex_map["T_ANM_TeakBark_Albedo"], "NormalTex": tex_map["T_ANM_TeakBark_Normal"]}, {"BaseRoughness": 0.88, "UVTile": 1.0}),
        "bamboo_culm": make_mi("MI_ANM_BambooCulm", m_opaque, {"AlbedoTex": tex_map["T_ANM_BambooCulm_Albedo"], "NormalTex": tex_map["T_ANM_BambooCulm_Normal"]}, {"BaseRoughness": 0.56, "UVTile": 1.0}),
        "station_timber": make_mi("MI_ANM_StationTimber", m_opaque, {"AlbedoTex": tex_map["T_ANM_StationTimber_Albedo"], "NormalTex": tex_map["T_ANM_StationTimber_Normal"]}, {"BaseRoughness": 0.78, "UVTile": 1.0}),
        "station_roof": make_mi("MI_ANM_StationRoof", m_opaque, {"AlbedoTex": tex_map["T_ANM_WetGneiss_Albedo"], "NormalTex": tex_map["T_ANM_WetGneiss_Normal"]}, {"BaseRoughness": 0.74, "UVTile": 1.5}, {"Tint": unreal.LinearColor(0.52, 0.36, 0.25, 1.0)}),
        "station_stone": make_mi("MI_ANM_StationStone", m_rock, {"RockAlbedo": tex_map["T_ANM_WetGneiss_Albedo"], "RockNormal": tex_map["T_ANM_WetGneiss_Normal"], "TopMossAlbedo": tex_map["T_ANM_HumusLoam_Albedo"]}, {"UVTile": 1.0}),
        "moss_cliff": make_mi("MI_ANM_MossCliff", m_rock, {"RockAlbedo": tex_map["T_ANM_WetGneiss_Albedo"], "RockNormal": tex_map["T_ANM_WetGneiss_Normal"], "TopMossAlbedo": tex_map["T_ANM_GrassHillsTurf_Albedo"]}, {"UVTile": 1.0}),
        "river_boulder": make_mi("MI_ANM_RiverBoulder", m_rock, {"RockAlbedo": tex_map["T_ANM_WetGneiss_Albedo"], "RockNormal": tex_map["T_ANM_WetGneiss_Normal"], "TopMossAlbedo": tex_map["T_ANM_HumusLoam_Albedo"]}, {"UVTile": 1.2}),
        "evergreen_leaf": make_mi("MI_ANM_EvergreenLeaf", m_foliage, {"FoliageRGBA": tex_map["T_ANM_EvergreenLeaf_RGBA"], "FoliageNormal": tex_map["T_ANM_EvergreenLeaf_Normal"]}, {"RoughnessVal": 0.48, "WindAmpCm": 7.5, "SubsurfaceMul": 0.38}),
        "deciduous_leaf": make_mi("MI_ANM_DeciduousLeaf", m_foliage, {"FoliageRGBA": tex_map["T_ANM_DeciduousLeaf_RGBA"], "FoliageNormal": tex_map["T_ANM_DeciduousLeaf_Normal"]}, {"RoughnessVal": 0.54, "WindAmpCm": 8.5, "SubsurfaceMul": 0.42}),
        "bamboo_leaf": make_mi("MI_ANM_BambooLeaf", m_foliage, {"FoliageRGBA": tex_map["T_ANM_BambooLeaf_RGBA"], "FoliageNormal": tex_map["T_ANM_BambooLeaf_Normal"]}, {"RoughnessVal": 0.52, "WindAmpCm": 12.0, "SubsurfaceMul": 0.40}),
        "palm_frond": make_mi("MI_ANM_PalmUndergrowth", m_foliage, {"FoliageRGBA": tex_map["T_ANM_PalmUndergrowth_RGBA"], "FoliageNormal": tex_map["T_ANM_PalmUndergrowth_Normal"]}, {"RoughnessVal": 0.48, "WindAmpCm": 9.5, "SubsurfaceMul": 0.44}),
        "river_reed": make_mi("MI_ANM_RiverReed", m_foliage, {"FoliageRGBA": tex_map["T_ANM_BambooLeaf_RGBA"], "FoliageNormal": tex_map["T_ANM_BambooLeaf_Normal"]}, {"RoughnessVal": 0.55, "WindAmpCm": 11.0, "SubsurfaceMul": 0.38}),
    }

    # =========================================================================
    # 4. STATIC MESHES (8 multi-LOD meshes, Nanite False, tuned collision)
    # =========================================================================
    mesh_specs = [
        ("SM_ANM_RainforestGiant_A", 3, [1.0, 0.28, 0.09], {"bark": "rainforest_bark", "leaf": "evergreen_leaf"}, False, False),
        ("SM_ANM_DeciduousTree_A", 3, [1.0, 0.28, 0.09], {"bark": "teak_bark", "leaf": "deciduous_leaf"}, False, False),
        ("SM_ANM_BambooClump_A", 3, [1.0, 0.28, 0.09], {"culm": "bamboo_culm", "leaf": "bamboo_leaf"}, False, False),
        ("SM_ANM_PalmUndergrowth_A", 3, [1.0, 0.28, 0.09], {"frond": "palm_frond"}, True, False),
        ("SM_ANM_RiverReed_A", 3, [1.0, 0.28, 0.09], {"reed": "river_reed"}, True, False),
        ("SM_ANM_MossCliff_A", 3, [1.0, 0.28, 0.09], {"rock": "moss_cliff"}, False, True),
        ("SM_ANM_RiverBoulder_A", 3, [1.0, 0.28, 0.09], {"rock": "river_boulder"}, False, True),
        ("SM_ANM_TimberStation", 2, [1.0, 0.20], {"stone": "station_stone", "timber": "station_timber", "roof": "station_roof"}, False, True),
    ]

    mesh_report = {}
    for name, n_lods, screens, slot_map, no_coll, complex_coll in mesh_specs:
        sm = import_asset(os.path.join(MESH_SRC, f"{name}_LOD0.obj"), MESH_UE, name)
        if not sm:
            raise RuntimeError(f"Failed mesh import: {name}")
        for l_idx in range(1, n_lods):
            res_lod = sm_sub.import_lod(sm, l_idx, os.path.join(MESH_SRC, f"{name}_LOD{l_idx}.obj"))
            if res_lod < 0:
                raise RuntimeError(f"Failed LOD{l_idx} import for {name}")

        sm_sub.set_lod_screen_sizes(sm, screens)
        ns = sm.get_editor_property("nanite_settings")
        ns.set_editor_property("enabled", False)
        sm.set_editor_property("nanite_settings", ns)

        static_mats = list(sm.get_editor_property("static_materials"))
        non_blocking_slots = set()
        for idx, mat_slot in enumerate(static_mats):
            sname = str(mat_slot.material_slot_name).strip().lower()
            mi_key = slot_map.get(sname)
            if not mi_key:
                for k, v in slot_map.items():
                    if k in sname:
                        mi_key = v
                        break
            if mi_key:
                mat_slot.material_interface = mi_map[mi_key]
            if no_coll or sname in ("leaf", "frond", "reed"):
                non_blocking_slots.add(idx)
        sm.set_editor_property("static_materials", static_mats)

        for l_idx in range(n_lods):
            n_sec = sm.get_num_sections(l_idx)
            for sec_idx in range(n_sec):
                mat_idx = sm_sub.get_lod_material_slot(sm, l_idx, sec_idx)
                sm_sub.enable_section_collision(sm, not (mat_idx in non_blocking_slots), l_idx, sec_idx)

        if no_coll:
            sm_sub.remove_collisions(sm)
        elif complex_coll:
            bs = sm.get_editor_property("body_setup")
            if bs:
                bs.set_editor_property("collision_trace_flag", unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)

        if hasattr(sm, "build"):
            sm.build()
        touched.add(sm.get_outermost())
        bb = sm.get_bounding_box()
        mesh_report[name] = {
            "lods": sm.get_num_lods(),
            "z_min": round(bb.min.z, 1),
            "z_max": round(bb.max.z, 1),
            "mats": [str(m.material_slot_name) for m in static_mats],
            "no_coll": no_coll,
        }

    saved = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False)
    result = {
        "textures_imported": len(tex_map) + 1,
        "audio_imported": len(aud_map),
        "materials_created": len(mi_map) + 2,
        "meshes": mesh_report,
        "touched_packages": len(touched),
        "saved": saved,
    }
