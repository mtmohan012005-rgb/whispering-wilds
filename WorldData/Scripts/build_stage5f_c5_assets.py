"""Stage 5F Checkpoint 5: Create 3 Javadi C5 Runtime DataLayers, import 7 modular Tamil Nadu
architecture meshes (LOD0/1, Nanite=False, mapped to read-only shared M_TN_* materials), and
import 4 seamless looping Javadi ambient SoundWaves. Zero modifications to shared materials!
"""
import os
import unreal

MESH_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\SettlementMeshes"
AUDIO_SRC = r"D:\TheWhisperingWilds\WorldData\Generated\Audio"
MESH_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
AUDIO_UE = "/Game/TheWhisperingWilds/World/JavadiHills/Audio"
SHARED_MAT_UE = "/Game/TheWhisperingWilds/World/Materials"
DL_UE = "/Game/TheWhisperingWilds/World/DataLayers"

NEW_DLS = [
    ("DL_JVD_Settlements", unreal.Color(235, 165, 65, 255)),
    ("DL_JVD_POIs", unreal.Color(245, 225, 70, 255)),
    ("DL_JVD_WildlifeHabitats", unreal.Color(105, 215, 125, 255)),
]

SLOT_TO_MAT = {
    "wall":    "M_TN_OutpostWall",
    "stone":   "M_TN_ModularStone",
    "timber":  "M_TN_ModularTimber",
    "roof":    "M_TN_TerracottaRoof",
    "lantern": "M_TN_LanternGlow",
}

MESH_SPECS = [
    # (name, blocking_collision)
    ("SM_JVD_HillHouse_A",        True),
    ("SM_JVD_MarketShelter_A",    True),
    ("SM_JVD_GrainStore_A",       True),
    ("SM_JVD_PublicHall_A",       True),
    ("SM_JVD_FenceCourtyard_A",   False),  # decorative boundary; keeps nav/movement smooth
    ("SM_JVD_ViewpointShelter_A", True),
    ("SM_JVD_Signboard_A",        False),  # decorative prop; does not block NavMesh
]

AUDIO_FILES = [
    "Amb_JVD_VillageAmbience",
    "Amb_JVD_DryForestBirds",
    "Amb_JVD_AgriMeadow",
    "Amb_JVD_NightHillAmbience",
]


def main():
    at = unreal.AssetToolsHelpers.get_asset_tools()
    eal = unreal.EditorAssetLibrary
    sm_sub = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
    touched = set()

    if not eal.does_directory_exist(AUDIO_UE):
        eal.make_directory(AUDIO_UE)

    # 1. Create 3 new Runtime DataLayerAssets
    dl_factory = unreal.DataLayerFactory()
    dl_out = []
    for dl_name, color in NEW_DLS:
        p = f"{DL_UE}/{dl_name}"
        dl = eal.load_asset(p)
        if not dl:
            dl = at.create_asset(dl_name, DL_UE, unreal.DataLayerAsset, dl_factory)
        dl.set_editor_property("data_layer_type", unreal.DataLayerType.RUNTIME)
        dl.set_editor_property("load_filter", unreal.DataLayerLoadFilter.NONE)
        dl.set_editor_property("debug_color", color)
        touched.add(dl.get_outermost())
        dl_out.append(dl_name)

    # 2. Load read-only shared M_TN_* materials (NEVER modify them!)
    mats = {}
    for slot_key, mname in SLOT_TO_MAT.items():
        m = eal.load_asset(f"{SHARED_MAT_UE}/{mname}")
        if not m:
            raise RuntimeError(f"Missing shared material: {SHARED_MAT_UE}/{mname}")
        mats[slot_key] = m

    # 3. Import 7 Javadi settlement meshes (LOD0+LOD1, Nanite=False)
    mesh_report = {}
    for mname, blocking in MESH_SPECS:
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
        # Use native UE reduction for multi-material LOD1 (avoids UE 5.8 Interchange ImportLOD SourceMaterials assertion)
        try:
            r_opts = unreal.StaticMeshReductionOptions()
            r_opts.auto_compute_lod_screen_size = False
            s0 = unreal.StaticMeshReductionSettings()
            s0.percent_triangles = 1.0
            s0.screen_size = 1.0
            s1 = unreal.StaticMeshReductionSettings()
            s1.percent_triangles = 0.55
            s1.screen_size = 0.25
            r_opts.reduction_settings = [s0, s1]
            sm_sub.set_lods(sm, r_opts)
        except Exception as exc:
            unreal.log_warning(f"LOD reduction skipped for {mname}: {exc}")

        ns = sm.get_editor_property("nanite_settings")
        ns.set_editor_property("enabled", False)
        sm.set_editor_property("nanite_settings", ns)

        # Assign read-only M_TN_* material per OBJ usemtl slot name
        smats = list(sm.get_editor_property("static_materials"))
        slot_names = []
        for slot in smats:
            sn = str(slot.material_slot_name).lower()
            matched = mats["stone"]
            for k, mat_obj in mats.items():
                if k in sn:
                    matched = mat_obj
                    break
            slot.material_interface = matched
            slot_names.append(f"{sn}->{matched.get_name()}")
        sm.set_editor_property("static_materials", smats)

        bs = sm.get_editor_property("body_setup")
        if bs:
            bs.set_editor_property(
                "collision_trace_flag",
                unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE if blocking else unreal.CollisionTraceFlag.CTF_USE_DEFAULT,
            )
        if hasattr(sm, "build"):
            sm.build()
        touched.add(sm.get_outermost())
        mesh_report[mname] = {"lods": sm.get_num_lods(), "blocking": blocking, "slots": slot_names}

    # 4. Import 4 seamless looping SoundWaves
    audio_report = {}
    for aname in AUDIO_FILES:
        wav_path = os.path.join(AUDIO_SRC, f"{aname}.wav")
        task = unreal.AssetImportTask()
        task.filename = wav_path
        task.destination_path = AUDIO_UE
        task.destination_name = aname
        task.replace_existing = True
        task.automated = True
        task.save = False
        at.import_asset_tasks([task])

        sw = eal.load_asset(f"{AUDIO_UE}/{aname}")
        if not sw:
            raise RuntimeError(f"Failed importing SoundWave {aname}")
        sw.set_editor_property("looping", True)
        touched.add(sw.get_outermost())
        audio_report[aname] = {"looping": bool(sw.get_editor_property("looping")), "duration": round(float(sw.get_editor_property("duration")), 2)}

    saved_ok = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched), False)
    return {
        "saved_packages": len(touched),
        "saved_ok": bool(saved_ok),
        "new_data_layers": dl_out,
        "meshes": mesh_report,
        "audio": audio_report,
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }


result = main()
