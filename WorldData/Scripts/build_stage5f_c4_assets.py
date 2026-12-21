"""Stage 5F Checkpoint 4: Create Javadi-isolated C4 DataLayers, Simple Material + 8 MIs, and import 7 C4 StaticMeshes.

Zero modifications to any shared master material, Config/, or Stage 5A-5E asset!
All assets live under /Game/TheWhisperingWilds/World/JavadiHills/ and DataLayers/DL_JVD_*.
"""
import os
import unreal

MESH_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\TransportHydroMeshes"
MESH_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
MAT_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Materials"
DL_UE = "/Game/TheWhisperingWilds/World/DataLayers"

NEW_DLS = [
    ("DL_JVD_Hydro_Rivers", unreal.Color(15, 95, 245, 255)),
    ("DL_JVD_Hydro_Streams", unreal.Color(60, 165, 255, 255)),
    ("DL_JVD_Hydro_Waterbodies", unreal.Color(0, 200, 215, 255)),
    ("DL_JVD_Transport_MajorRoads", unreal.Color(235, 65, 35, 255)),
    ("DL_JVD_Transport_LocalRoads", unreal.Color(245, 195, 65, 255)),
    ("DL_JVD_Transport_TracksTrails", unreal.Color(190, 145, 85, 255)),
]

MI_SPECS = [
    # (name, (R,G,B), roughness, specular, metallic)
    ("MI_JVD_Water_River",       (0.02, 0.11, 0.18), 0.18, 0.55, 0.04),
    ("MI_JVD_Water_Stream",      (0.04, 0.16, 0.21), 0.20, 0.50, 0.03),
    ("MI_JVD_Water_DEMInferred", (0.11, 0.22, 0.26), 0.28, 0.38, 0.01),
    ("MI_JVD_Water_Lake",        (0.015, 0.085, 0.145), 0.16, 0.58, 0.04),
    ("MI_JVD_Road_Asphalt",      (0.11, 0.11, 0.12), 0.88, 0.28, 0.00),
    ("MI_JVD_Road_Gravel",       (0.36, 0.24, 0.16), 0.92, 0.18, 0.00),
    ("MI_JVD_Trail_Earth",       (0.42, 0.31, 0.19), 0.95, 0.12, 0.00),
    ("MI_JVD_Bridge_Stone",      (0.34, 0.35, 0.37), 0.86, 0.25, 0.00),
]

MESH_SPECS = [
    # (name, nlods, default_mi_name, blocking_complex)
    ("SM_JVD_RoadRibbon_A",   2, "MI_JVD_Road_Asphalt",  True),
    ("SM_JVD_WaterRibbon_A",  2, "MI_JVD_Water_River",   False),
    ("SM_JVD_BridgeDeck_A",   2, "MI_JVD_Bridge_Stone",  True),
    ("SM_JVD_Lake_387470791", 1, "MI_JVD_Water_Lake",    False),
    ("SM_JVD_Lake_387470792", 1, "MI_JVD_Water_Lake",    False),
    ("SM_JVD_Lake_531561049", 1, "MI_JVD_Water_Lake",    False),
    ("SM_JVD_Lake_Komutteri", 1, "MI_JVD_Water_Lake",    False),
]


def _ensure_master_mat(at, eal, mel, touched):
    m_path = f"{MAT_UE}/M_JVD_SimpleSurface"
    mat = eal.load_asset(m_path)
    if mat:
        return mat
    mat = at.create_asset("M_JVD_SimpleSurface", MAT_UE, unreal.Material, unreal.MaterialFactoryNew())
    mat.set_editor_property("blend_mode", unreal.BlendMode.BLEND_OPAQUE)
    mat.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_DEFAULT_LIT)
    mat.set_editor_property("two_sided", True)

    col = mel.create_material_expression(mat, unreal.MaterialExpressionVectorParameter, -320, -160)
    col.set_editor_property("parameter_name", unreal.Name("BaseColor"))
    col.set_editor_property("default_value", unreal.LinearColor(0.2, 0.2, 0.2, 1.0))
    mel.connect_material_property(col, "", unreal.MaterialProperty.MP_BASE_COLOR)

    rgh = mel.create_material_expression(mat, unreal.MaterialExpressionScalarParameter, -320, 40)
    rgh.set_editor_property("parameter_name", unreal.Name("Roughness"))
    rgh.set_editor_property("default_value", 0.85)
    mel.connect_material_property(rgh, "", unreal.MaterialProperty.MP_ROUGHNESS)

    spc = mel.create_material_expression(mat, unreal.MaterialExpressionScalarParameter, -320, 160)
    spc.set_editor_property("parameter_name", unreal.Name("Specular"))
    spc.set_editor_property("default_value", 0.25)
    mel.connect_material_property(spc, "", unreal.MaterialProperty.MP_SPECULAR)

    met = mel.create_material_expression(mat, unreal.MaterialExpressionScalarParameter, -320, 280)
    met.set_editor_property("parameter_name", unreal.Name("Metallic"))
    met.set_editor_property("default_value", 0.0)
    mel.connect_material_property(met, "", unreal.MaterialProperty.MP_METALLIC)

    mel.recompile_material(mat)
    touched.add(mat.get_outermost())
    return mat


def main():
    at = unreal.AssetToolsHelpers.get_asset_tools()
    eal = unreal.EditorAssetLibrary
    mel = unreal.MaterialEditingLibrary
    sm_sub = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)

    touched = set()

    # 1. Create 6 new Javadi Runtime DataLayerAssets
    dl_factory = unreal.DataLayerFactory()
    dl_created = []
    for dl_name, color in NEW_DLS:
        p = f"{DL_UE}/{dl_name}"
        dl = eal.load_asset(p)
        if not dl:
            dl = at.create_asset(dl_name, DL_UE, unreal.DataLayerAsset, dl_factory)
        dl.set_editor_property("data_layer_type", unreal.DataLayerType.RUNTIME)
        dl.set_editor_property("load_filter", unreal.DataLayerLoadFilter.NONE)
        dl.set_editor_property("debug_color", color)
        touched.add(dl.get_outermost())
        dl_created.append(dl_name)

    # 2. Javadi-only master material + 8 MIs (zero shared material edits!)
    master = _ensure_master_mat(at, eal, mel, touched)
    mi_map = {}
    for mi_name, (r, g, b), rgh, spc, met in MI_SPECS:
        p = f"{MAT_UE}/{mi_name}"
        mi = eal.load_asset(p)
        if not mi:
            mi = at.create_asset(mi_name, MAT_UE, unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
        mel.set_material_instance_parent(mi, master)
        mel.set_material_instance_vector_parameter_value(mi, "BaseColor", unreal.LinearColor(r, g, b, 1.0))
        mel.set_material_instance_scalar_parameter_value(mi, "Roughness", float(rgh))
        mel.set_material_instance_scalar_parameter_value(mi, "Specular", float(spc))
        mel.set_material_instance_scalar_parameter_value(mi, "Metallic", float(met))
        mel.update_material_instance(mi)
        touched.add(mi.get_outermost())
        mi_map[mi_name] = mi

    # 3. Import 7 C4 StaticMeshes (Nanite=False, D3D11 SM5 safe)
    mesh_report = {}
    for mname, nlods, def_mi, blocking in MESH_SPECS:
        task = unreal.AssetImportTask()
        task.filename = os.path.join(MESH_SRC, f"{mname}_LOD0.obj")
        task.destination_path = MESH_UE
        task.destination_name = mname
        task.replace_existing = True
        task.automated = True
        task.save = False
        at.import_asset_tasks([task])

        sm = eal.load_asset(f"{MESH_UE}/{mname}")
        if not sm:
            raise RuntimeError(f"Failed importing {mname}")
        if nlods >= 2:
            lod1 = os.path.join(MESH_SRC, f"{mname}_LOD1.obj")
            if sm_sub.import_lod(sm, 1, lod1) < 0:
                raise RuntimeError(f"Failed importing LOD1 for {mname}")
            sm_sub.set_lod_screen_sizes(sm, [1.0, 0.22])

        ns = sm.get_editor_property("nanite_settings")
        ns.set_editor_property("enabled", False)
        sm.set_editor_property("nanite_settings", ns)

        smats = list(sm.get_editor_property("static_materials"))
        for slot in smats:
            slot.material_interface = mi_map[def_mi]
        sm.set_editor_property("static_materials", smats)

        bs = sm.get_editor_property("body_setup")
        if bs:
            if blocking:
                bs.set_editor_property("collision_trace_flag", unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)
            else:
                bs.set_editor_property("collision_trace_flag", unreal.CollisionTraceFlag.CTF_USE_DEFAULT)
        if hasattr(sm, "build"):
            sm.build()
        touched.add(sm.get_outermost())
        mesh_report[mname] = {"lods": sm.get_num_lods(), "blocking": blocking, "default_mi": def_mi}

    saved_ok = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False)
    return {
        "saved_packages": len(touched),
        "saved_ok": bool(saved_ok),
        "new_data_layers": dl_created,
        "materials_created": len(mi_map) + 1,
        "meshes": mesh_report,
    }


result = main()
