"""Stage 5F Checkpoint 3: Import Javadi-specific textures, create MaterialInstances (reusing M_WG_* masters),
and import 6 multi-LOD StaticMeshes (Nanite=False, D3D11 SM5) with verified LODs & collision.

Zero duplication of master materials: reuses M_WG_OpaquePBR, M_WG_RockCliffPBR, and M_WG_FoliageMasked
(MPC_Environment wind-driven).
"""
import os
import unreal

TEX_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\Textures"
MESH_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\Meshes"

BASE_UE = "/Game/TheWhisperingWilds/World/JavadiHills"
TEX_UE = f"{BASE_UE}/Textures"
MAT_UE = f"{BASE_UE}/Materials"
MESH_UE = f"{BASE_UE}/Meshes"

at = unreal.AssetToolsHelpers.get_asset_tools()
eal = unreal.EditorAssetLibrary
mel = unreal.MaterialEditingLibrary
sm_sub = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
touched = set()


def import_asset(src_file: str, dest_path: str, dest_name: str):
    task = unreal.AssetImportTask()
    task.filename = src_file
    task.destination_path = dest_path
    task.destination_name = dest_name
    task.replace_existing = True
    task.automated = True
    task.save = False
    at.import_asset_tasks([task])
    obj = unreal.load_asset(f"{dest_path}/{dest_name}")
    if obj:
        touched.add(obj.get_outermost())
    return obj


def make_mi(name: str, parent_asset, tex_params=None, scal_params=None):
    path = f"{MAT_UE}/{name}"
    if eal.does_asset_exist(path):
        mi = unreal.load_asset(path)
    else:
        mi = at.create_asset(name, MAT_UE, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    mi.set_editor_property("parent", parent_asset)
    for k, v in (tex_params or {}).items():
        mel.set_material_instance_texture_parameter_value(mi, k, v)
    for k, v in (scal_params or {}).items():
        mel.set_material_instance_scalar_parameter_value(mi, k, float(v))
    mel.update_material_instance(mi)
    touched.add(mi.get_outermost())
    return mi


def main():
    # Ensure directories exist
    for d in (TEX_UE, MAT_UE, MESH_UE):
        if not eal.does_directory_exist(d):
            eal.make_directory(d)

    # 1. Import 18 Javadi PBR & foliage textures
    tex_map = {}
    for fname in sorted(os.listdir(TEX_SRC)):
        if not fname.lower().endswith(".png"):
            continue
        name = os.path.splitext(fname)[0]
        tex = import_asset(os.path.join(TEX_SRC, fname), TEX_UE, name)
        if not tex:
            raise RuntimeError(f"Failed texture import: {fname}")
        if "_Normal" in name:
            tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_NORMALMAP)
            tex.set_editor_property("srgb", False)
        else:
            tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_DEFAULT)
            tex.set_editor_property("srgb", True)
        tex_map[name] = tex

    # 2. Reuse existing wind-enabled masters (zero duplication!)
    m_opaque = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_OpaquePBR")
    m_rock = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_RockCliffPBR")
    m_foliage = unreal.load_asset("/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_FoliageMasked")
    t_hill_turf = unreal.load_asset("/Game/TheWhisperingWilds/World/KalrayanHills/Textures/T_KAL_HillTurf_Albedo")
    if not (m_opaque and m_rock and m_foliage and t_hill_turf):
        raise RuntimeError("Missing shared M_WG_* masters or T_KAL_HillTurf_Albedo")

    mi_map = {
        "sandal_bark": make_mi(
            "MI_JVD_SandalwoodBark", m_opaque,
            {"AlbedoTex": tex_map["T_JVD_SandalwoodBark_Albedo"], "NormalTex": tex_map["T_JVD_SandalwoodBark_Normal"]},
            {"BaseRoughness": 0.88, "UVTile": 1.0},
        ),
        "tamarind_bark": make_mi(
            "MI_JVD_TamarindBark", m_opaque,
            {"AlbedoTex": tex_map["T_JVD_TamarindBark_Albedo"], "NormalTex": tex_map["T_JVD_TamarindBark_Normal"]},
            {"BaseRoughness": 0.91, "UVTile": 1.0},
        ),
        "bamboo_culm": make_mi(
            "MI_JVD_BambooCulm", m_opaque,
            {"AlbedoTex": tex_map["T_JVD_BambooCulm_Albedo"], "NormalTex": tex_map["T_JVD_BambooCulm_Normal"]},
            {"BaseRoughness": 0.56, "UVTile": 1.0},
        ),
        "log_bark": make_mi(
            "MI_JVD_LogBark", m_opaque,
            {"AlbedoTex": tex_map["T_JVD_LogBark_Albedo"], "NormalTex": tex_map["T_JVD_LogBark_Normal"]},
            {"BaseRoughness": 0.92, "UVTile": 1.0},
        ),
        "blue_granite": make_mi(
            "MI_JVD_BlueGranite", m_rock,
            {"RockAlbedo": tex_map["T_JVD_BlueGranite_Albedo"], "RockNormal": tex_map["T_JVD_BlueGranite_Normal"], "TopMossAlbedo": t_hill_turf},
            {"UVTile": 1.0},
        ),
        # Foliage wind amplitudes calibrated per species (MPC_Environment.WindStrength / WindSpeed driven!)
        # Higher roughness & restrained subsurface prevent chalky specular blowout under bright Eastern Ghats sun.
        "sandal_leaf": make_mi(
            "MI_JVD_SandalwoodLeaf", m_foliage,
            {"FoliageRGBA": tex_map["T_JVD_SandalwoodLeaf_RGBA"], "FoliageNormal": tex_map["T_JVD_SandalwoodLeaf_Normal"]},
            {"RoughnessVal": 0.72, "WindAmpCm": 7.5, "SubsurfaceMul": 0.18},
        ),
        "tamarind_leaf": make_mi(
            "MI_JVD_TamarindLeaf", m_foliage,
            {"FoliageRGBA": tex_map["T_JVD_TamarindLeaf_RGBA"], "FoliageNormal": tex_map["T_JVD_TamarindLeaf_Normal"]},
            {"RoughnessVal": 0.74, "WindAmpCm": 6.2, "SubsurfaceMul": 0.16},
        ),
        "bamboo_leaf": make_mi(
            "MI_JVD_BambooLeaf", m_foliage,
            {"FoliageRGBA": tex_map["T_JVD_BambooLeaf_RGBA"], "FoliageNormal": tex_map["T_JVD_BambooLeaf_Normal"]},
            {"RoughnessVal": 0.72, "WindAmpCm": 12.5, "SubsurfaceMul": 0.20},
        ),
        "scrub_leaf": make_mi(
            "MI_JVD_ScrubFoliage", m_foliage,
            {"FoliageRGBA": tex_map["T_JVD_ScrubFoliage_RGBA"], "FoliageNormal": tex_map["T_JVD_ScrubFoliage_Normal"]},
            {"RoughnessVal": 0.76, "WindAmpCm": 8.0, "SubsurfaceMul": 0.16},
        ),
    }

    # 3. Import 6 multi-LOD StaticMeshes (Nanite=False, D3D11 SM5)
    mesh_specs = [
        ("SM_JVD_SandalwoodTree_A", 3, [1.0, 0.24, 0.07], {"bark": "sandal_bark", "leaf": "sandal_leaf"}, False, False),
        ("SM_JVD_BambooCluster_A", 3, [1.0, 0.24, 0.07], {"culm": "bamboo_culm", "leaf": "bamboo_leaf"}, True, False),
        ("SM_JVD_TamarindTree_A", 3, [1.0, 0.24, 0.07], {"bark": "tamarind_bark", "leaf": "tamarind_leaf"}, False, False),
        ("SM_JVD_ScrubBush_A", 3, [1.0, 0.22, 0.06], {"scrub": "scrub_leaf"}, True, False),
        ("SM_JVD_BlueGraniteRock_A", 3, [1.0, 0.24, 0.07], {"rock": "blue_granite"}, False, True),
        ("SM_JVD_FallenLog_A", 2, [1.0, 0.16], {"log": "log_bark"}, False, True),
        ("SM_JVD_ExposedRoots_A", 2, [1.0, 0.18], {"bark": "tamarind_bark"}, False, True),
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
            if no_coll or sname in ("leaf", "scrub", "culm"):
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
            "z_min_cm": round(bb.min.z, 1),
            "z_max_cm": round(bb.max.z, 1),
            "mats": [str(m.material_slot_name) for m in static_mats],
            "nanite": False,
            "no_coll": no_coll,
            "complex_coll": complex_coll,
        }

    saved = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False)
    dirty_c = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()]
    return {
        "textures_imported": len(tex_map),
        "materials_created": len(mi_map),
        "meshes": mesh_report,
        "saved_packages": len(touched),
        "saved_ok": bool(saved),
        "dirty_content_after": dirty_c,
    }


result = main()
