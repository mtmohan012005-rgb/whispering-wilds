"""Stage 5H C3: Create 6 AGY hydro/transport Runtime DataLayerAssets and import
18 network OBJs + 39 waterbody OBJs + 6 dam OBJs into /Game/TheWhisperingWilds/World/Agasthyamalai/.
Saves content in small batches of 8 to respect exFAT throughput and 7.75 GiB RAM.
"""
import json
import unreal

NET_MAN = r"D:\TheWhisperingWilds\WorldData\Generated\Agasthyamalai\NetworkMeshes\agasthyamalai_c3_network_manifest.json"
LAKE_MAN = r"D:\TheWhisperingWilds\WorldData\Generated\Agasthyamalai\LakeMeshes\agasthyamalai_c3_lake_manifest.json"
DAM_MAN = r"D:\TheWhisperingWilds\WorldData\Generated\Agasthyamalai\DamMeshes\agasthyamalai_c3_dam_manifest.json"

NET_UE = "/Game/TheWhisperingWilds/World/Agasthyamalai/NetworkMeshes"
LAKE_UE = "/Game/TheWhisperingWilds/World/Agasthyamalai/LakeMeshes"
DAM_UE = "/Game/TheWhisperingWilds/World/Agasthyamalai/DamMeshes"
JVD_MAT = "/Game/TheWhisperingWilds/World/JavadiHills/Materials"
DL_UE = "/Game/TheWhisperingWilds/World/DataLayers"

NEW_DLS = [
    ("DL_AGY_Hydro_Rivers",           unreal.Color(28, 128, 255, 255)),
    ("DL_AGY_Hydro_Streams",          unreal.Color(78, 196, 255, 255)),
    ("DL_AGY_Hydro_Waterbodies",      unreal.Color(42, 162, 232, 255)),
    ("DL_AGY_Transport_MajorRoads",   unreal.Color(255, 168, 48, 255)),
    ("DL_AGY_Transport_LocalRoads",   unreal.Color(232, 212, 138, 255)),
    ("DL_AGY_Transport_TracksTrails", unreal.Color(188, 152, 92, 255)),
]


def _import_obj(at, eal, obj_path, dest_ue, mname, mi, blocking):
    task = unreal.AssetImportTask()
    task.filename = obj_path
    task.destination_path = dest_ue
    task.destination_name = mname
    task.replace_existing = True
    task.automated = True
    task.save = False
    at.import_asset_tasks([task])

    sm = eal.load_asset(f"{dest_ue}/{mname}")
    if not sm:
        raise RuntimeError(f"Failed importing {mname} from {obj_path}")
    ns = sm.get_editor_property("nanite_settings")
    ns.set_editor_property("enabled", False)
    sm.set_editor_property("nanite_settings", ns)

    smats = list(sm.get_editor_property("static_materials"))
    for slot in smats:
        slot.material_interface = mi
    sm.set_editor_property("static_materials", smats)

    bs = sm.get_editor_property("body_setup")
    if bs:
        bs.set_editor_property(
            "collision_trace_flag",
            unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE if blocking else unreal.CollisionTraceFlag.CTF_USE_DEFAULT,
        )
    if hasattr(sm, "build"):
        sm.build()
    return sm


def _save_batches(pkgs, batch_size=8):
    pkgs = list(pkgs)
    ok_all = True
    for i in range(0, len(pkgs), batch_size):
        chunk = pkgs[i:i + batch_size]
        ok = unreal.EditorLoadingAndSavingUtils.save_packages(chunk, False)
        ok_all = ok_all and bool(ok)
    return ok_all


def main():
    phase = globals().get("AGY_PHASE", "all")
    eal = unreal.EditorAssetLibrary
    at = unreal.AssetToolsHelpers.get_asset_tools()
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

    for folder in (NET_UE, LAKE_UE, DAM_UE):
        if not eal.does_directory_exist(folder):
            eal.make_directory(folder)

    report = {"phase": phase}

    if phase in ("all", "datalayers"):
        dl_factory = unreal.DataLayerFactory()
        created, registered = [], []
        dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}
        pkgs = []
        for nm, col in NEW_DLS:
            p = f"{DL_UE}/{nm}"
            asset = eal.load_asset(p)
            if not asset:
                asset = at.create_asset(nm, DL_UE, unreal.DataLayerAsset, dl_factory)
                asset.set_editor_property("data_layer_type", unreal.DataLayerType.RUNTIME)
                asset.set_editor_property("load_filter", unreal.DataLayerLoadFilter.NONE)
                asset.set_editor_property("debug_color", col)
                pkgs.append(asset.get_outermost())
                created.append(nm)
            if nm not in dl_map:
                params = unreal.DataLayerCreationParameters()
                params.set_editor_property("data_layer_asset", asset)
                inst = dle.create_data_layer_instance(params)
                if inst:
                    dl_map[nm] = inst
                    registered.append(nm)
        ok = _save_batches(pkgs, 6) if pkgs else True
        report["dl_created"] = created
        report["dl_registered"] = registered
        report["dl_saved_ok"] = ok

    if phase in ("all", "networks"):
        net_man = json.load(open(NET_MAN, "r", encoding="utf-8"))
        pkgs = []
        for e in net_man:
            mi = eal.load_asset(f"{JVD_MAT}/{e['mi_name']}")
            if not mi:
                raise RuntimeError(f"Missing MI {JVD_MAT}/{e['mi_name']}")
            sm = _import_obj(at, eal, e["obj_path"], NET_UE, e["mesh_name"], mi, e["blocking"])
            pkgs.append(sm.get_outermost())
        report["networks_imported"] = len(pkgs)
        report["networks_saved_ok"] = _save_batches(pkgs, 6)

    if phase in ("all", "lakes"):
        lake_man = json.load(open(LAKE_MAN, "r", encoding="utf-8"))
        mi_lake = eal.load_asset(f"{JVD_MAT}/MI_JVD_Water_Lake")
        pkgs = []
        for e in lake_man:
            sm = _import_obj(at, eal, e["obj_path"], LAKE_UE, e["mesh_name"], mi_lake, False)
            pkgs.append(sm.get_outermost())
        report["lakes_imported"] = len(pkgs)
        report["lakes_saved_ok"] = _save_batches(pkgs, 8)

    if phase in ("all", "dams"):
        dam_man = json.load(open(DAM_MAN, "r", encoding="utf-8"))
        mi_stone = eal.load_asset(f"{JVD_MAT}/MI_JVD_Bridge_Stone")
        pkgs = []
        for e in dam_man:
            sm = _import_obj(at, eal, e["obj_path"], DAM_UE, e["mesh_name"], mi_stone, True)
            pkgs.append(sm.get_outermost())
        report["dams_imported"] = len(pkgs)
        report["dams_saved_ok"] = _save_batches(pkgs, 6)

    report["dirty_content_after"] = len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages())
    return report


result = main()
