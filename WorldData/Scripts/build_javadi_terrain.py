"""Stage 5F Checkpoint 2: Build L_TN_JavadiHills Landscape & World Partition Foundation.

Source DEM: Copernicus DEM GLO-30 DSM (Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif)
Heightmap Input: WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_height16.png (16-bit grayscale, 2017x2017)
Metadata: WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_metadata.json
  - Center: 12.5500 N, 78.8600 E
  - Extent: 28.224 km x 28.224 km (14.0 m/quad, 2016 quads)
  - Scale: (1400.0, 1400.0, 186.6966) cm
  - Location: (-1411200.0, -1411200.0, 68617.0) cm
  - Elevation: 208.23 m .. 1164.11 m
"""
import io
import numpy as np
from PIL import Image
import unreal

MAP_PATH = "/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills"
TEMPLATE_PATH = "/Engine/Maps/Templates/OpenWorld"
HEIGHT16_PNG = "D:/TheWhisperingWilds/WorldData/Derived/Javadi_EasternGhats_28km_2017x2017_height16.png"
MI_LANDSCAPE_PATH = "/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_TN_JavadiHills_Landscape"
M_DECODE_PATH = "/Game/TheWhisperingWilds/World/Terrain/M_HeightmapDecodeToRT"
HLOD_PATH = "/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills_HLOD0_Instancing"
DL_FOLDER = "/Game/TheWhisperingWilds/World/DataLayers"

LS_LOC = unreal.Vector(-1411200.0, -1411200.0, 68617.0)
LS_SCALE = unreal.Vector(1400.0, 1400.0, 186.6966)

DEM_PROBES = [
    ("Kavalur_VBO", -429800.0, -274400.0, 70479.4),
    ("Jamunamarathur", 302400.0, -522200.0, 70342.3),
    ("Komutteri_Lake", 270200.0, -543200.0, 69305.2),
    ("Bheemanmadavu_Falls", 75600.0, -628600.0, 63888.0),
    ("Candidate_SW_HighPoint", -1211000.0, 604800.0, 116412.0),
    ("Cheyyar_SE_Outflow", 543200.0, 884800.0, 40719.7),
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

JVD_DATA_LAYERS = [
    "DL_JVD_KavalurPlateau",
    "DL_JVD_JamunamarathurValley",
    "DL_JVD_KomutteriBasin",
    "DL_JVD_CheyyarEscarpment",
]

ALL_DATA_LAYERS = SHARED_DATA_LAYERS + JVD_DATA_LAYERS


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
    """Line trace vertically against WorldStatic to measure actual Landscape terrain elevation in cm."""
    start = unreal.Vector(x_cm, y_cm, 300000.0)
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
    hit_loc = hit.to_tuple()[4]
    return float(hit_loc.z)


def _ensure_javadi_open_and_loaded():
    eal = unreal.EditorAssetLibrary
    les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary
    world = unreal.EditorLevelLibrary.get_editor_world()
    if not world or world.get_name() != "L_TN_JavadiHills":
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

    world, descs = _ensure_javadi_open_and_loaded()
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
        raise RuntimeError("No Landscape actor found in L_TN_JavadiHills")

    landscape.modify()
    landscape.set_actor_location(LS_LOC, False, True)
    landscape.set_actor_scale3d(LS_SCALE)
    landscape.set_editor_property("landscape_material", mi_mat)

    # Neutralize template "Flat Middle" edit layer using get_name_bp() before importing heights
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

    # Ensure every proxy inherits/matches MI_TN_JavadiHills_Landscape & collision enabled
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
    if not world or world.get_name() != "L_TN_JavadiHills":
        raise RuntimeError("L_TN_JavadiHills must be open before phase2")

    dl_mgr = wpb.get_data_layer_manager(world)
    if not dl_sub or not dl_mgr:
        raise RuntimeError("Missing DataLayerEditorSubsystem or DataLayerManager")

    all_actors = eas.get_all_level_actors()
    wdl = next((a for a in all_actors if a.get_class().get_name() == "WorldDataLayers"), None)
    if not wdl:
        raise RuntimeError("No WorldDataLayers actor found in L_TN_JavadiHills")

    # 1. Ensure all 11 DataLayerInstances exist in L_TN_JavadiHills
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

    # 2. Assign Terrain, WaterBrushManager (if present), and Sky actors to DataLayers cleanly
    terrain_actors = []
    sky_actors = []
    wbm_actors = []
    hlod_actors = []
    for a in all_actors:
        cn = a.get_class().get_name()
        lbl = a.get_actor_label()
        if cn in ("Landscape", "LandscapeStreamingProxy"):
            terrain_actors.append(a)
            if cn == "Landscape":
                a.set_editor_property("is_spatially_loaded", False)
            else:
                a.set_editor_property("is_spatially_loaded", True)
        elif "WaterBrush" in cn or "WaterBrush" in lbl:
            wbm_actors.append(a)
            terrain_actors.append(a)
        elif cn in ("DirectionalLight", "SkyAtmosphere", "SkyLight", "ExponentialHeightFog", "VolumetricCloud") or lbl == "SM_SkySphere":
            a.set_editor_property("is_spatially_loaded", False)
            sky_actors.append(a)
        elif cn == "WorldPartitionHLOD":
            hlod_actors.append(a)
        elif cn == "PlayerStart":
            z_ps = _probe_landscape_z(world, 302400.0, -522200.0)
            if z_ps is not None:
                a.modify()
                a.set_actor_location(unreal.Vector(302400.0, -522200.0, z_ps + 120.0), False, True)
                a.set_editor_property("is_spatially_loaded", False)

    dl_sub.add_actors_to_data_layers(terrain_actors, [dl_instances["DL_Terrain"]])
    dl_sub.add_actors_to_data_layers(sky_actors, [dl_instances["DL_Sky"]])

    # 3. Verify HLOD Layer on WorldPartition & WorldSettings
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
        "default_hlod": str(wp.get_editor_property("default_hlod_layer").get_path_name()) if wp.get_editor_property("default_hlod_layer") else None,
        "dirty_maps_count": len(dirty_maps),
        "dirty_content_count": len(dirty_content),
    }


def save_map_first():
    world = unreal.EditorLevelLibrary.get_editor_world()
    if not world or world.get_name() != "L_TN_JavadiHills":
        raise RuntimeError("L_TN_JavadiHills must be open")
    ok = unreal.EditorLoadingAndSavingUtils.save_map(world, MAP_PATH)
    return {
        "save_map_ok": bool(ok),
        "dirty_maps_remaining": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content_remaining": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }


def save_dirty_batch(batch_size=16):
    """Save up to batch_size dirty map/content packages safely for removable exFAT D: stability."""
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
