"""Stage 5G Checkpoint 2: Create Shevaroy Hills Landscape MaterialInstance & 4 Regional DataLayerAssets.

Runs cleanly on lightweight startup map (L_WhisperingWilds) before creating L_TN_ShevaroyHills.
Does NOT duplicate or modify any master material; parents MI_TN_ShevaroyHills_Landscape to M_KAL_Landscape.
"""
import unreal

MAT_PARENT_PATH = "/Game/TheWhisperingWilds/World/KalrayanHills/Materials/M_KAL_Landscape"
MI_FOLDER = "/Game/TheWhisperingWilds/World/ShevaroyHills/Materials"
MI_NAME = "MI_TN_ShevaroyHills_Landscape"
MI_PATH = f"{MI_FOLDER}/{MI_NAME}"

DL_FOLDER = "/Game/TheWhisperingWilds/World/DataLayers"
SHARED_DATA_LAYERS = [
    "DL_Terrain",
    "DL_Water",
    "DL_Sky",
    "DL_Vegetation",
    "DL_RoadsSettlements",
    "DL_Navigation",
    "DL_Audio",
]

SHV_DATA_LAYERS = [
    ("DL_SHV_YercaudPlateau", unreal.Color(92, 214, 143, 255)),
    ("DL_SHV_ServarayanCrest", unreal.Color(235, 158, 87, 255)),
    ("DL_SHV_KaradiyurEscarpment", unreal.Color(82, 184, 240, 255)),
    ("DL_SHV_GhatApproach", unreal.Color(186, 148, 232, 255)),
]


def main():
    eal = unreal.EditorAssetLibrary
    mel = unreal.MaterialEditingLibrary
    at = unreal.AssetToolsHelpers.get_asset_tools()

    missing_shared = []
    shared_status = {}
    for dl_name in SHARED_DATA_LAYERS:
        p = f"{DL_FOLDER}/{dl_name}"
        asset = eal.load_asset(p)
        if not asset:
            missing_shared.append(p)
        else:
            shared_status[dl_name] = str(asset.get_editor_property("data_layer_type"))
    if missing_shared:
        raise RuntimeError(f"Missing shared DataLayers: {missing_shared}")

    parent_mat = eal.load_asset(MAT_PARENT_PATH)
    if not parent_mat:
        raise RuntimeError(f"Missing parent material: {MAT_PARENT_PATH}")

    if not eal.does_directory_exist(MI_FOLDER):
        eal.make_directory(MI_FOLDER)

    touched_packages = set()
    mi = eal.load_asset(MI_PATH)
    mi_created = False
    if not mi:
        factory = unreal.MaterialInstanceConstantFactoryNew()
        mi = at.create_asset(MI_NAME, MI_FOLDER, unreal.MaterialInstanceConstant, factory)
        mi_created = True
    if not mi:
        raise RuntimeError(f"Failed to create/load {MI_PATH}")

    mel.set_material_instance_parent(mi, parent_mat)
    # Calibrated to Shevaroy relief (min 305.09 m, Kuppanur plain 374.57 m, plateau 1347-1436 m, crest 1641.90 m):
    # WaterLevelCm = 32000.0 (320 m lower foothill apron); ForestElevCm = 88000.0 (880 m foothill-to-upland blend)
    mel.set_material_instance_scalar_parameter_value(mi, "WaterLevelCm", 32000.0)
    mel.set_material_instance_scalar_parameter_value(mi, "ForestElevCm", 88000.0)
    mel.update_material_instance(mi)
    touched_packages.add(mi.get_outermost())

    dl_factory = unreal.DataLayerFactory()
    dl_report = {}
    for dl_name, color in SHV_DATA_LAYERS:
        p = f"{DL_FOLDER}/{dl_name}"
        dl_asset = eal.load_asset(p)
        created = False
        if not dl_asset:
            dl_asset = at.create_asset(dl_name, DL_FOLDER, unreal.DataLayerAsset, dl_factory)
            created = True
        if not dl_asset:
            raise RuntimeError(f"Failed to create/load DataLayerAsset: {p}")
        dl_asset.set_editor_property("data_layer_type", unreal.DataLayerType.RUNTIME)
        dl_asset.set_editor_property("load_filter", unreal.DataLayerLoadFilter.NONE)
        dl_asset.set_editor_property("debug_color", color)
        touched_packages.add(dl_asset.get_outermost())
        dl_report[dl_name] = {
            "path": p,
            "created": created,
            "type": str(dl_asset.get_editor_property("data_layer_type")),
            "load_filter": str(dl_asset.get_editor_property("load_filter")),
        }

    saved_ok = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched_packages), False)
    dirty_after = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()]

    return {
        "shared_data_layers": shared_status,
        "mi_path": MI_PATH,
        "mi_created": mi_created,
        "mi_parent": str(mi.get_editor_property("parent").get_path_name()),
        "WaterLevelCm": mel.get_material_instance_scalar_parameter_value(mi, "WaterLevelCm"),
        "ForestElevCm": mel.get_material_instance_scalar_parameter_value(mi, "ForestElevCm"),
        "shv_data_layers": dl_report,
        "saved_packages_count": len(touched_packages),
        "saved_ok": bool(saved_ok),
        "dirty_content_after": dirty_after,
    }


if __name__ == "__main__":
    result = main()
