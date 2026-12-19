"""Import Stage 5D Pachaimalai Hills textures, heightmap, ambient audio, M_PCM_Landscape + MIs, and 10 multi-LOD StaticMeshes."""

import os
import unreal

at = unreal.AssetToolsHelpers.get_asset_tools()
eal = unreal.EditorAssetLibrary
mel = unreal.MaterialEditingLibrary
sm_sub = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)

TEX_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\Pachaimalai\Textures"
MESH_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\Pachaimalai\Meshes"
AUD_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\Audio"
PACKED_DEM = r"D:\TheWhisperingWilds\WorldData\Derived\Pachaimalai_EasternGhats_8km_2017x2017_packed_rgba.png"

BASE_UE = "/Game/TheWhisperingWilds/World/Pachaimalai"
TEX_UE = f"{BASE_UE}/Textures"
MAT_UE = f"{BASE_UE}/Materials"
MESH_UE = f"{BASE_UE}/Meshes"
AUD_UE = f"{BASE_UE}/Audio"

for d in (TEX_UE, MAT_UE, MESH_UE, AUD_UE):
    eal.make_directory(d)

touched = set()


def import_asset(src_path: str, dest_dir: str, dest_name: str):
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
    at.import_asset_tasks([t])
    asset = unreal.load_asset(f"{dest_dir}/{dest_name}")
    if asset:
        touched.add(asset.get_outermost())
    return asset


# =========================================================================
# 1. TEXTURES (30 biome PNGs + T_Pachaimalai_HeightPacked)
# =========================================================================
tex_map = {}
aud_map = {}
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

tex_dem = import_asset(PACKED_DEM, TEX_UE, "T_Pachaimalai_HeightPacked")
tex_dem.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_VECTOR_DISPLACEMENTMAP)
tex_dem.set_editor_property("srgb", False)
tex_dem.set_editor_property("filter", unreal.TextureFilter.TF_NEAREST)
tex_dem.set_editor_property("mip_gen_settings", unreal.TextureMipGenSettings.TMGS_NO_MIPMAPS)
tex_dem.set_editor_property("never_stream", True)
touched.add(tex_dem.get_outermost())

# =========================================================================
# 2. AMBIENT AUDIO (3 seamless looping Pachaimalai WAVs)
# =========================================================================
for wav_name in ("Amb_PCM_PachaiForestChorus", "Amb_PCM_MonsoonRidgeWind", "Amb_PCM_KoraiyarCascade"):
    snd = import_asset(os.path.join(AUD_SRC, f"{wav_name}.wav"), AUD_UE, wav_name)
    if not snd:
        raise RuntimeError(f"Failed WAV import: {wav_name}")
    snd.set_editor_property("looping", True)
    aud_map[wav_name] = snd
    touched.add(snd.get_outermost())

# =========================================================================
# 3. PACHAIMALAI LANDSCAPE MATERIAL (Valley Loam -> Emerald Turf -> Granitic Gneiss Cliffs, Wet Roughness >= 0.68)
# =========================================================================
mpc = unreal.load_asset("/Game/TheWhisperingWilds/World/Environment/MPC_Environment")
mat_factory = unreal.MaterialFactoryNew()
m_ls_path = f"{MAT_UE}/M_PCM_Landscape"
if eal.does_asset_exist(m_ls_path):
    ml = unreal.load_asset(m_ls_path)
    mel.delete_all_material_expressions(ml)
else:
    ml = at.create_asset("M_PCM_Landscape", MAT_UE, unreal.Material, mat_factory)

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
t_turf.set_editor_property("texture", tex_map["T_PCM_EmeraldTurf_Albedo"])
mel.connect_material_expressions(uv_w, "", t_turf, "UVs")

t_macro = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -780, -540)
t_macro.set_editor_property("texture", tex_map["T_PCM_EmeraldTurf_Albedo"])
mel.connect_material_expressions(uv_m, "", t_macro, "UVs")

c_m_bias = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -560, -520); c_m_bias.set_editor_property("r", 0.65)
mul_tm = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -520, -380)
mel.connect_material_expressions(t_turf, "RGB", mul_tm, "A"); mel.connect_material_expressions(t_macro, "RGB", mul_tm, "B")
mul_tb = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -380, -380)
c_boost = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -540, -300); c_boost.set_editor_property("r", 1.95)
mel.connect_material_expressions(mul_tm, "", mul_tb, "A"); mel.connect_material_expressions(c_boost, "", mul_tb, "B")
lrp_turf = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -240, -340)
mel.connect_material_expressions(t_turf, "RGB", lrp_turf, "A")
mel.connect_material_expressions(mul_tb, "", lrp_turf, "B")
mel.connect_material_expressions(c_m_bias, "", lrp_turf, "Alpha")

t_loam = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -780, -100)
t_loam.set_editor_property("texture", tex_map["T_PCM_ValleyLoam_Albedo"])
mel.connect_material_expressions(uv_w, "", t_loam, "UVs")

t_rock = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -780, 120)
t_rock.set_editor_property("texture", tex_map["T_PCM_GraniteGneiss_Albedo"])
mel.connect_material_expressions(uv_w, "", t_rock, "UVs")

t_rnrm = mel.create_material_expression(ml, unreal.MaterialExpressionTextureSample, -780, 340)
t_rnrm.set_editor_property("texture", tex_map["T_PCM_GraniteGneiss_Normal"])
t_rnrm.set_editor_property("sampler_type", unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
mel.connect_material_expressions(uv_w, "", t_rnrm, "UVs")
mel.connect_material_property(t_rnrm, "RGB", unreal.MaterialProperty.MP_NORMAL)

# Warm Foothill Loam (<232m) -> Lusher Emerald Monsoon Slopes & Plateau (232..340m+)
s_f_el = mel.create_material_expression(ml, unreal.MaterialExpressionScalarParameter, -1040, 220)
s_f_el.set_editor_property("parameter_name", "ForestElevCm"); s_f_el.set_editor_property("default_value", 23200.0)
sub_el = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -860, 200)
mel.connect_material_expressions(wp_z, "", sub_el, "A"); mel.connect_material_expressions(s_f_el, "", sub_el, "B")
c_f_inv = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -860, 290); c_f_inv.set_editor_property("r", 0.000095)
mul_el = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -700, 220)
mel.connect_material_expressions(sub_el, "", mul_el, "A"); mel.connect_material_expressions(c_f_inv, "", mul_el, "B")
clp_el = mel.create_material_expression(ml, unreal.MaterialExpressionClamp, -560, 220)
mel.connect_material_expressions(mul_el, "", clp_el, "")

c_grass_cap = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -420, 220); c_grass_cap.set_editor_property("r", 0.88)
mul_el_cap = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -280, 120)
mel.connect_material_expressions(clp_el, "", mul_el_cap, "A"); mel.connect_material_expressions(c_grass_cap, "", mul_el_cap, "B")

lrp_bio = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -120, -140)
mel.connect_material_expressions(t_loam, "RGB", lrp_bio, "A")
mel.connect_material_expressions(lrp_turf, "", lrp_bio, "B")
mel.connect_material_expressions(mul_el_cap, "", lrp_bio, "Alpha")

# Water shoreline gneiss apron around WaterLevelCm=24400 (Check-Dam Shoreline)
s_wl = mel.create_material_expression(ml, unreal.MaterialExpressionScalarParameter, -1040, 420)
s_wl.set_editor_property("parameter_name", "WaterLevelCm"); s_wl.set_editor_property("default_value", 24400.0)
sub_wl = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -860, 420)
mel.connect_material_expressions(wp_z, "", sub_wl, "A"); mel.connect_material_expressions(s_wl, "", sub_wl, "B")
c_w_inv = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -860, 510); c_w_inv.set_editor_property("r", 0.0014)
mul_wl = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, -700, 440)
mel.connect_material_expressions(sub_wl, "", mul_wl, "A"); mel.connect_material_expressions(c_w_inv, "", mul_wl, "B")
clp_wl = mel.create_material_expression(ml, unreal.MaterialExpressionClamp, -560, 440)
mel.connect_material_expressions(mul_wl, "", clp_wl, "")
c_one = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -560, 530); c_one.set_editor_property("r", 1.0)
shore_w = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -420, 460)
mel.connect_material_expressions(c_one, "", shore_w, "A"); mel.connect_material_expressions(clp_wl, "", shore_w, "B")

# Steep cliff mask (VertexNormalWS.Z < 0.78 -> Banded Granitic Gneiss)
wn = mel.create_material_expression(ml, unreal.MaterialExpressionVertexNormalWS, -1040, 620)
nz = mel.create_material_expression(ml, unreal.MaterialExpressionComponentMask, -880, 620)
nz.set_editor_property("r", False); nz.set_editor_property("g", False); nz.set_editor_property("b", True)
mel.connect_material_expressions(wn, "", nz, "")
c_s_thr = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -880, 710); c_s_thr.set_editor_property("r", 0.78)
sub_s = mel.create_material_expression(ml, unreal.MaterialExpressionSubtract, -720, 640)
mel.connect_material_expressions(c_s_thr, "", sub_s, "A"); mel.connect_material_expressions(nz, "", sub_s, "B")
c_s_mul = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -720, 730); c_s_mul.set_editor_property("r", 4.6)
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

c_dry_r = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -260, 260); c_dry_r.set_editor_property("r", 0.88)
c_rk_r = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, -260, 340); c_rk_r.set_editor_property("r", 0.80)
lrp_r_dry = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, -80, 280)
mel.connect_material_expressions(c_dry_r, "", lrp_r_dry, "A")
mel.connect_material_expressions(c_rk_r, "", lrp_r_dry, "B")
mel.connect_material_expressions(clp_rk, "", lrp_r_dry, "Alpha")

if mpc:
    p_wet = mel.create_material_expression(ml, unreal.MaterialExpressionCollectionParameter, -120, 740)
    p_wet.set_editor_property("collection", mpc); p_wet.set_editor_property("parameter_name", "Wetness")
    c_wet_d = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, 60, 120); c_wet_d.set_editor_property("r", 0.65)
    mul_wc = mel.create_material_expression(ml, unreal.MaterialExpressionMultiply, 200, 60)
    mel.connect_material_expressions(lrp_dry, "", mul_wc, "A"); mel.connect_material_expressions(c_wet_d, "", mul_wc, "B")
    lrp_fin = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, 360, -20)
    mel.connect_material_expressions(lrp_dry, "", lrp_fin, "A"); mel.connect_material_expressions(mul_wc, "", lrp_fin, "B"); mel.connect_material_expressions(p_wet, "", lrp_fin, "Alpha")
    mel.connect_material_property(lrp_fin, "", unreal.MaterialProperty.MP_BASE_COLOR)

    c_wet_r = mel.create_material_expression(ml, unreal.MaterialExpressionConstant, 60, 380); c_wet_r.set_editor_property("r", 0.68)
    lrp_r_fin = mel.create_material_expression(ml, unreal.MaterialExpressionLinearInterpolate, 240, 320)
    mel.connect_material_expressions(lrp_r_dry, "", lrp_r_fin, "A"); mel.connect_material_expressions(c_wet_r, "", lrp_r_fin, "B"); mel.connect_material_expressions(p_wet, "", lrp_r_fin, "Alpha")
    mel.connect_material_property(lrp_r_fin, "", unreal.MaterialProperty.MP_ROUGHNESS)
else:
    mel.connect_material_property(lrp_dry, "", unreal.MaterialProperty.MP_BASE_COLOR)
    mel.connect_material_property(lrp_r_dry, "", unreal.MaterialProperty.MP_ROUGHNESS)

mel.recompile_material(ml)
touched.add(ml.get_outermost())

mi_factory = unreal.MaterialInstanceConstantFactoryNew()


def make_mi(name: str, parent_asset, tex_params=None, scal_params=None, vec_params=None):
    path = f"{MAT_UE}/{name}"
    mi = unreal.load_asset(path) if eal.does_asset_exist(path) else at.create_asset(name, MAT_UE, unreal.MaterialInstanceConstant, mi_factory)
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


mi_ls = make_mi("MI_TN_Pachaimalai_Landscape", ml, scal_params={"WaterLevelCm": 24400.0, "ForestElevCm": 23200.0})

m_opaque = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_OpaquePBR")
m_rock = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_RockCliffPBR")
m_foliage = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_FoliageMasked")
t_timber = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Textures/T_WG_AgedTimber_Albedo")
t_timber_n = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Textures/T_WG_AgedTimber_Normal")

mi_map = {
    "sal_bark": make_mi("MI_PCM_SalBark", m_opaque, {"AlbedoTex": tex_map["T_PCM_SalBark_Albedo"], "NormalTex": tex_map["T_PCM_SalBark_Normal"]}, {"BaseRoughness": 0.90, "UVTile": 1.0}),
    "decid_bark": make_mi("MI_PCM_DecidBark", m_opaque, {"AlbedoTex": tex_map["T_PCM_DecidBark_Albedo"], "NormalTex": tex_map["T_PCM_DecidBark_Normal"]}, {"BaseRoughness": 0.89, "UVTile": 1.0}),
    "jack_bark": make_mi("MI_PCM_JackfruitBark", m_opaque, {"AlbedoTex": tex_map["T_PCM_JackfruitBark_Albedo"], "NormalTex": tex_map["T_PCM_JackfruitBark_Normal"]}, {"BaseRoughness": 0.88, "UVTile": 1.0}),
    "soil_plot": make_mi("MI_PCM_AgriLoam", m_opaque, {"AlbedoTex": tex_map["T_PCM_ValleyLoam_Albedo"], "NormalTex": tex_map["T_PCM_ValleyLoam_Normal"]}, {"BaseRoughness": 0.90, "UVTile": 1.0}),
    "plaster": make_mi("MI_PCM_MudPlaster", m_opaque, {"AlbedoTex": tex_map["T_PCM_MudPlaster_Albedo"], "NormalTex": tex_map["T_PCM_MudPlaster_Normal"]}, {"BaseRoughness": 0.86, "UVTile": 1.0}),
    "stone": make_mi("MI_PCM_GneissStone", m_opaque, {"AlbedoTex": tex_map["T_PCM_GneissStone_Albedo"], "NormalTex": tex_map["T_PCM_GneissStone_Normal"]}, {"BaseRoughness": 0.82, "UVTile": 1.0}),
    "thatch": make_mi("MI_PCM_BambooThatch", m_opaque, {"AlbedoTex": tex_map["T_PCM_BambooThatch_Albedo"], "NormalTex": tex_map["T_PCM_BambooThatch_Normal"]}, {"BaseRoughness": 0.88, "UVTile": 1.4}),
    "timber": make_mi("MI_PCM_VillageTimber", m_opaque, {"AlbedoTex": t_timber, "NormalTex": t_timber_n}, {"BaseRoughness": 0.78, "UVTile": 1.0}),
    "rock": make_mi("MI_PCM_GneissOutcrop", m_rock, {"RockAlbedo": tex_map["T_PCM_GraniteGneiss_Albedo"], "RockNormal": tex_map["T_PCM_GraniteGneiss_Normal"], "TopMossAlbedo": tex_map["T_PCM_EmeraldTurf_Albedo"]}, {"UVTile": 1.0}),
    "sal_leaf": make_mi("MI_PCM_SalCanopy", m_foliage, {"FoliageRGBA": tex_map["T_PCM_SalCanopy_RGBA"], "FoliageNormal": tex_map["T_PCM_SalCanopy_Normal"]}, {"RoughnessVal": 0.48, "WindAmpCm": 6.5, "SubsurfaceMul": 0.40}),
    "decid_leaf": make_mi("MI_PCM_DecidLeaf", m_foliage, {"FoliageRGBA": tex_map["T_PCM_DecidLeaf_RGBA"], "FoliageNormal": tex_map["T_PCM_DecidLeaf_Normal"]}, {"RoughnessVal": 0.56, "WindAmpCm": 7.5, "SubsurfaceMul": 0.36}),
    "jack_leaf": make_mi("MI_PCM_JackfruitFoliage", m_foliage, {"FoliageRGBA": tex_map["T_PCM_JackfruitLeaf_RGBA"], "FoliageNormal": tex_map["T_PCM_JackfruitLeaf_Normal"]}, {"RoughnessVal": 0.48, "WindAmpCm": 6.5, "SubsurfaceMul": 0.38}),
    "cashew_leaf": make_mi("MI_PCM_CashewOrchard", m_foliage, {"FoliageRGBA": tex_map["T_PCM_CashewLeaf_RGBA"], "FoliageNormal": tex_map["T_PCM_CashewLeaf_Normal"]}, {"RoughnessVal": 0.48, "WindAmpCm": 7.5, "SubsurfaceMul": 0.40}),
    "tapioca_leaf": make_mi("MI_PCM_TapiocaCrop", m_foliage, {"FoliageRGBA": tex_map["T_PCM_TapiocaLeaf_RGBA"], "FoliageNormal": tex_map["T_PCM_TapiocaLeaf_Normal"]}, {"RoughnessVal": 0.50, "WindAmpCm": 9.5, "SubsurfaceMul": 0.44}),
    "scrub_leaf": make_mi("MI_PCM_GreenScrub", m_foliage, {"FoliageRGBA": tex_map["T_PCM_GreenScrub_RGBA"], "FoliageNormal": tex_map["T_PCM_GreenScrub_Normal"]}, {"RoughnessVal": 0.58, "WindAmpCm": 8.5, "SubsurfaceMul": 0.34}),
}

# =========================================================================
# 4. STATIC MESHES (10 multi-LOD meshes, Nanite False, early LOD screens)
# =========================================================================
mesh_specs = [
    ("SM_PCM_SalTree_A", 3, [1.0, 0.24, 0.07], {"bark": "sal_bark", "leaf": "sal_leaf"}, False, False),
    ("SM_PCM_DryDeciduous_A", 3, [1.0, 0.24, 0.07], {"bark": "decid_bark", "leaf": "decid_leaf"}, False, False),
    ("SM_PCM_JackfruitTree_A", 3, [1.0, 0.24, 0.07], {"bark": "jack_bark", "leaf": "jack_leaf"}, False, False),
    ("SM_PCM_CashewOrchard_A", 3, [1.0, 0.24, 0.07], {"bark": "jack_bark", "leaf": "cashew_leaf"}, False, False),
    ("SM_PCM_TapiocaPlot_A", 3, [1.0, 0.24, 0.07], {"soil": "soil_plot", "crop": "tapioca_leaf"}, True, False),
    ("SM_PCM_GreenScrub_A", 3, [1.0, 0.24, 0.07], {"scrub": "scrub_leaf"}, True, False),
    ("SM_PCM_GneissOutcrop_A", 3, [1.0, 0.24, 0.07], {"rock": "rock"}, False, True),
    ("SM_PCM_MalayaliHut_A", 2, [1.0, 0.18], {"stone": "stone", "plaster": "plaster", "timber": "timber", "thatch": "thatch"}, False, True),
    ("SM_PCM_EcoPavilion", 2, [1.0, 0.18], {"stone": "stone", "plaster": "plaster", "timber": "timber", "thatch": "thatch"}, False, True),
    ("SM_PCM_ForestPillarShrine", 2, [1.0, 0.18], {"stone": "stone", "timber": "timber"}, False, True),
]

mesh_report = {}
for name, n_lods, screens, slot_map, no_coll, complex_coll in mesh_specs:
    sm = import_asset(os.path.join(MESH_SRC, f"{name}_LOD0.obj"), MESH_UE, name)
    if not sm:
        raise RuntimeError(f"Failed mesh import: {name}")
    for l_idx in range(1, n_lods):
        if sm_sub.import_lod(sm, l_idx, os.path.join(MESH_SRC, f"{name}_LOD{l_idx}.obj")) < 0:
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
        if no_coll or sname in ("leaf", "scrub", "crop"):
            non_blocking_slots.add(idx)
    sm.set_editor_property("static_materials", static_mats)

    for l_idx in range(n_lods):
        for sec_idx in range(sm.get_num_sections(l_idx)):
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
    "textures": len(tex_map) + 1,
    "audio": len(aud_map),
    "materials": len(mi_map) + 2,
    "meshes": mesh_report,
    "mat_expr": mel.get_num_material_expressions(ml),
    "saved": saved,
}
