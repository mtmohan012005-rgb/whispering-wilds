"""Stage 5G Checkpoint 2: Build L_TN_ShevaroyHills Landscape & World Partition Foundation.

Source DEM: Copernicus DEM GLO-30 DSM (Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif)
Heightmap Input: WorldData/Derived/Shevaroy_EasternGhats_20km_2017x2017_height16.png (16-bit grayscale, 2017x2017)
Metadata: WorldData/Derived/Shevaroy_EasternGhats_20km_2017x2017_metadata.json
  - Center: 11.7950 N, 78.2200 E
  - Extent: 20.160 km x 20.160 km (10.0 m/quad, 2016 quads)
  - Scale: (1000.0, 1000.0, 261.096) cm
  - Location: (-1008000.0, -1008000.0, 97349.1) cm
  - Elevation: 305.09 m .. 1641.90 m
"""
import io
import numpy as np
from PIL import Image
import unreal

MAP_PATH = "/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills"
TEMPLATE_PATH = "/Engine/Maps/Templates/OpenWorld"
HEIGHT16_PNG = "D:/TheWhisperingWilds/WorldData/Derived/Shevaroy_EasternGhats_20km_2017x2017_height16.png"
MI_LANDSCAPE_PATH = "/Game/TheWhisperingWilds/World/ShevaroyHills/Materials/MI_TN_ShevaroyHills_Landscape"
M_DECODE_PATH = "/Game/TheWhisperingWilds/World/Terrain/M_HeightmapDecodeToRT"
MI_CLOUD_PATH = "/Game/TheWhisperingWilds/World/Environment/MI_TN_VolumetricClouds"
HLOD_PATH = "/Game/TheWhisperingWilds/Maps/L_TN_ShevaroyHills_HLOD0_Instancing"
DL_FOLDER = "/Game/TheWhisperingWilds/World/DataLayers"

LS_LOC = unreal.Vector(-1008000.0, -1008000.0, 97349.1)
LS_SCALE = unreal.Vector(1000.0, 1000.0, 261.096)

DEM_PROBES = [
    ("Yercaud_Lake", -104000.0, 130000.0, 134698.0),
    ("Yercaud_Town", -136000.0, 108000.0, 135826.0),
    ("Kiliyur_Falls", -250000.0, 49000.0, 128476.5),
    ("Ladys_Seat", -239000.0, 271000.0, 137237.6),
    ("Pagoda_Point", 207000.0, 317000.0, 136837.8),
    ("Servarayan_Temple", -25000.0, -222000.0, 161266.9),
    ("DEM_Max_Massif", 62000.0, -398000.0, 164000.3),
    ("Kuppanur_Foothill", 703000.0, 577000.0, 37450.6),
]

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
    "DL_SHV_YercaudPlateau",
    "DL_SHV_ServarayanCrest",
    "DL_SHV_KaradiyurEscarpment",
    "DL_SHV_GhatApproach",
]

ALL_DATA_LAYERS = SHARED_DATA_LAYERS + SHV_DATA_LAYERS


def _load_height16_to_render_target(world):
    """Read 16-bit grayscale height16.png cleanly into a transient RTF_RGBA32F render target."""
    img = Image.open(HEIGHT16_PNG)
    if img.mode != "I;16" or img.size != (2017, 2017):
        raise RuntimeError(f"Expected 2017x2017 I;16 heightmap, got mode={img.mode} size={img.size}")
    arr = np.array(img, dtype=np.uint16)
    rgba = np.stack(
        [
            (arr >> 8).astype(np.uint8),
            (arr & 0xFF).astype(np.uint8),
            np.zeros_like(arr, dtype=np.uint8),
            np.full_like(arr, 255, dtype=np.uint8),
        ],
        axis=-1,
    )
    buf = io.BytesIO()
    Image.fromarray(rgba, mode="RGBA").save(buf, format="PNG")

    rl = unreal.RenderingLibrary
    eal = unreal.EditorAssetLibrary
    tex = rl.import_buffer_as_texture2d(world, buf.getvalue())
    if not tex:
        raise RuntimeError("import_buffer_as_texture2d returned None")
    tex.set_editor_property("srgb", False)
    tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_VECTOR_DISPLACEMENTMAP)
    tex.set_editor_property("filter", unreal.TextureFilter.TF_NEAREST)

    m_dec = eal.load_asset(M_DECODE_PATH)
    if not m_dec:
        raise RuntimeError(f"Missing decode material {M_DECODE_PATH}")
    mid = unreal.MaterialLibrary.create_dynamic_material_instance(world, m_dec)
    mid.set_texture_parameter_value("HeightTex", tex)

    rt = rl.create_render_target2d(world, 2017, 2017, unreal.TextureRenderTargetFormat.RTF_RGBA32F)
    rl.clear_render_target2d(world, rt, unreal.LinearColor(0.0, 0.0, 0.0, 1.0))
    rl.draw_material_to_render_target(world, rt, mid)
    return rt


def _probe_landscape_z(world, x_cm, y_cm):
    start = unreal.Vector(x_cm, y_cm, 350000.0)
    end = unreal.Vector(x_cm, y_cm, -100000.0)
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        start,
        end,
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    if not hit:
        return None
    return float(hit.to_tuple()[4].z)


def _ensure_shevaroy_open_and_loaded():
    eal = unreal.EditorAssetLibrary
    les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary
    world = unreal.EditorLevelLibrary.get_editor_world()
    if not world or world.get_name() != "L_TN_ShevaroyHills":
        if eal.does_asset_exist(MAP_PATH):
            if not les.load_level(MAP_PATH):
                raise RuntimeError(f"Failed load_level({MAP_PATH})")
        else:
            if not les.new_level_from_template(MAP_PATH, TEMPLATE_PATH):
                raise RuntimeError(f"Failed new_level_from_template({MAP_PATH}, {TEMPLATE_PATH})")
        world = unreal.EditorLevelLibrary.get_editor_world()

    descs = wpb.get_actor_descs()
    guids = [d.guid for d in descs]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)
    return world, descs


def phase1_import_and_verify():
    eal = unreal.EditorAssetLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)

    mi_mat = eal.load_asset(MI_LANDSCAPE_PATH)
    if not mi_mat:
        raise RuntimeError(f"Missing landscape material instance: {MI_LANDSCAPE_PATH}")

    world, descs = _ensure_shevaroy_open_and_loaded()
    all_actors = eas.get_all_level_actors()

    removed_placeholders = []
    landscape = None
    proxies = []
    for a in all_actors:
        cn = a.get_class().get_name()
        lbl = a.get_actor_label()
        if cn == "StaticMeshActor" and ("Floor" in lbl or "Cube" in lbl or "Chamfer" in lbl or "Template" in lbl):
            eas.destroy_actor(a)
            removed_placeholders.append(lbl)
        elif cn == "Landscape":
            landscape = a
        elif cn == "LandscapeStreamingProxy":
            proxies.append(a)

    if not landscape:
        raise RuntimeError("No Landscape actor found in L_TN_ShevaroyHills")

    landscape.modify()
    landscape.set_actor_location(LS_LOC, False, True)
    landscape.set_actor_scale3d(LS_SCALE)
    landscape.set_editor_property("landscape_material", mi_mat)

    edit_layers_info = []
    for idx, lyr in enumerate(landscape.get_edit_layers_bp()):
        name_bp = str(lyr.get_name_bp())
        if "flat" in name_bp.lower():
            lyr.modify()
            lyr.set_editor_property("visible", False)
            lyr.set_editor_property("heightmap_alpha", 0.0)
            lyr.set_editor_property("weightmap_alpha", 0.0)
        edit_layers_info.append({
            "idx": idx,
            "name_bp": name_bp,
            "visible": bool(lyr.get_editor_property("visible")),
            "heightmap_alpha": float(lyr.get_editor_property("heightmap_alpha")),
            "weightmap_alpha": float(lyr.get_editor_property("weightmap_alpha")),
        })

    rt = _load_height16_to_render_target(world)
    ok_imp = landscape.landscape_import_heightmap_from_render_target(rt, True, 0)
    landscape.force_layers_full_update()

    for p in proxies:
        p.modify()
        try:
            p.set_editor_property("landscape_material", mi_mat)
        except Exception:
            pass
        p.set_actor_enable_collision(True)

    probe_results = {}
    max_err_cm = 0.0
    for pname, px, py, exp_z in DEM_PROBES:
        got_z = _probe_landscape_z(world, px, py)
        err_cm = abs(got_z - exp_z) if got_z is not None else 999999.0
        max_err_cm = max(max_err_cm, err_cm)
        probe_results[pname] = {
            "x_cm": px,
            "y_cm": py,
            "exp_z_cm": exp_z,
            "got_z_cm": round(got_z, 2) if got_z is not None else None,
            "err_cm": round(err_cm, 2) if got_z is not None else None,
        }

    return {
        "map_name": world.get_name(),
        "desc_count": len(descs),
        "removed_placeholders": removed_placeholders,
        "proxy_count": len(proxies),
        "landscape_loc": str(landscape.get_actor_location()),
        "landscape_scale": str(landscape.get_actor_scale3d()),
        "landscape_mat": str(landscape.get_editor_property("landscape_material").get_path_name()),
        "edit_layers": edit_layers_info,
        "ok_import_rg": bool(ok_imp),
        "probes": probe_results,
        "max_err_cm": round(max_err_cm, 2),
    }


def phase2_configure_datalayers_hlod():
    eal = unreal.EditorAssetLibrary
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary
    dl_sub = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    world = unreal.EditorLevelLibrary.get_editor_world()
    if not world or world.get_name() != "L_TN_ShevaroyHills":
        raise RuntimeError("L_TN_ShevaroyHills must be open before phase2")

    dl_mgr = wpb.get_data_layer_manager(world)
    if not dl_sub or not dl_mgr:
        raise RuntimeError("Missing DataLayerEditorSubsystem or DataLayerManager")

    all_actors = eas.get_all_level_actors()
    wdl = next((a for a in all_actors if a.get_class().get_name() == "WorldDataLayers"), None)
    if not wdl:
        raise RuntimeError("No WorldDataLayers actor found in L_TN_ShevaroyHills")

    dl_instances = {}
    for dl_name in ALL_DATA_LAYERS:
        dl_asset = eal.load_asset(f"{DL_FOLDER}/{dl_name}")
        if not dl_asset:
            raise RuntimeError(f"Missing DataLayerAsset: {DL_FOLDER}/{dl_name}")
        inst = dl_mgr.get_data_layer_instance_from_asset(dl_asset)
        if not inst:
            params = unreal.DataLayerCreationParameters()
            params.data_layer_asset = dl_asset
            params.world_data_layers = wdl
            inst = dl_sub.create_data_layer_instance(params)
        if not inst:
            raise RuntimeError(f"Failed creating DataLayerInstance for {dl_name}")
        dl_sub.set_data_layer_initial_runtime_state(inst, unreal.DataLayerRuntimeState.ACTIVATED)
        dl_sub.set_data_layer_is_initially_visible(inst, True)
        dl_sub.set_data_layer_is_loaded_in_editor(inst, True, False)
        dl_instances[dl_name] = inst

    terrain_actors = []
    sky_actors = []
    wbm_actors = []
    hlod_actors = []
    cloud_configured = None
    mi_cloud = eal.load_asset(MI_CLOUD_PATH)
    for a in all_actors:
        cn = a.get_class().get_name()
        lbl = a.get_actor_label()
        if cn in ("Landscape", "LandscapeStreamingProxy"):
            terrain_actors.append(a)
            a.set_editor_property("is_spatially_loaded", cn != "Landscape")
        elif "WaterBrush" in cn or "WaterBrush" in lbl:
            wbm_actors.append(a)
            terrain_actors.append(a)
        elif cn in ("DirectionalLight", "SkyAtmosphere", "SkyLight", "ExponentialHeightFog", "VolumetricCloud") or lbl == "SM_SkySphere":
            a.set_editor_property("is_spatially_loaded", False)
            sky_actors.append(a)
            if cn == "VolumetricCloud" and mi_cloud:
                vcc = a.get_component_by_class(unreal.VolumetricCloudComponent)
                if vcc:
                    a.modify()
                    vcc.set_editor_property("material", mi_cloud)
                    vcc.set_editor_property("layer_bottom_altitude", 3.2)
                    vcc.set_editor_property("layer_height", 5.5)
                    vcc.set_editor_property("tracing_start_max_distance", 340.0)
                    cloud_configured = {
                        "mat": vcc.get_editor_property("material").get_name(),
                        "bottom": round(float(vcc.get_editor_property("layer_bottom_altitude")), 2),
                        "height": round(float(vcc.get_editor_property("layer_height")), 2),
                        "trace": round(float(vcc.get_editor_property("tracing_start_max_distance")), 2),
                    }
        elif cn == "WorldPartitionHLOD":
            hlod_actors.append(a)
        elif cn == "PlayerStart":
            z_ps = _probe_landscape_z(world, -136000.0, 108000.0)
            if z_ps is not None:
                a.modify()
                a.set_actor_location(unreal.Vector(-136000.0, 108000.0, z_ps + 120.0), False, True)
                a.set_editor_property("is_spatially_loaded", False)

    dl_sub.add_actors_to_data_layers(terrain_actors, [dl_instances["DL_Terrain"]])
    dl_sub.add_actors_to_data_layers(sky_actors, [dl_instances["DL_Sky"]])

    ws = world.get_world_settings()
    wp = ws.get_editor_property("world_partition")
    hlod_layer = eal.load_asset(HLOD_PATH)
    if hlod_layer:
        hlod_layer.set_editor_property("is_spatially_loaded", False)
        wp.set_editor_property("default_hlod_layer", hlod_layer)

    dirty_maps = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()]
    dirty_content = [p.get_name() for p in unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()]

    return {
        "dl_instances_registered": sorted([dl.get_data_layer_short_name() for dl in dl_mgr.get_data_layer_instances()]),
        "dl_terrain_assigned": len(terrain_actors),
        "dl_sky_assigned": len(sky_actors),
        "wbm_count": len(wbm_actors),
        "hlod_actors_count": len(hlod_actors),
        "cloud_configured": cloud_configured,
        "default_hlod": str(wp.get_editor_property("default_hlod_layer").get_path_name()) if wp.get_editor_property("default_hlod_layer") else None,
        "dirty_maps_count": len(dirty_maps),
        "dirty_content_count": len(dirty_content),
    }


def save_map_first():
    world = unreal.EditorLevelLibrary.get_editor_world()
    if not world or world.get_name() != "L_TN_ShevaroyHills":
        raise RuntimeError("L_TN_ShevaroyHills must be open")
    ok = unreal.EditorLoadingAndSavingUtils.save_map(world, MAP_PATH)
    return {
        "save_map_ok": bool(ok),
        "dirty_maps_remaining": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content_remaining": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }


def save_dirty_batch(batch_size=16):
    dirty = list(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()) + list(
        unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()
    )
    batch = dirty[:batch_size]
    if not batch:
        return {"saved_in_batch": 0, "ok": True, "dirty_remaining": 0}
    names = [p.get_name() for p in batch]
    ok = unreal.EditorLoadingAndSavingUtils.save_packages(batch, False)
    rem_m = len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages())
    rem_c = len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages())
    return {
        "saved_in_batch": len(batch),
        "ok": bool(ok),
        "dirty_remaining": rem_m + rem_c,
        "dirty_maps_remaining": rem_m,
        "dirty_content_remaining": rem_c,
        "sample_names": names[:4],
    }
