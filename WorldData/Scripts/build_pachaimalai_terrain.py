"""Create Stage 5D map L_TN_Pachaimalai, import 8.064 km Copernicus DEM, setup PCM Data Layers, Landscape, and PlayerStart."""

import unreal

eal = unreal.EditorAssetLibrary
at = unreal.AssetToolsHelpers.get_asset_tools()
lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
rl = unreal.RenderingLibrary
ml = unreal.MaterialLibrary

HEIGHT_TEX_UE = "/Game/TheWhisperingWilds/World/Pachaimalai/Textures/T_Pachaimalai_HeightPacked"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai"
TEMPLATE_UE = "/Engine/Maps/Templates/OpenWorld"
MI_LANDSCAPE_UE = "/Game/TheWhisperingWilds/World/Pachaimalai/Materials/MI_TN_Pachaimalai_Landscape"
M_DECODE_UE = "/Game/TheWhisperingWilds/World/Terrain/M_HeightmapDecodeToRT"
DL_DIR = "/Game/TheWhisperingWilds/World/DataLayers"

# Verified DEM constants from Pachaimalai_EasternGhats_8km_2017x2017_metadata.json
LS_LOC = unreal.Vector(-403200.0, -403200.0, 64607.3)
LS_SCALE = unreal.Vector(400.0, 400.0, 164.3908)

# Step 1: Ensure 7 shared functional + 4 new Stage 5D Pachaimalai regional DataLayerAssets
dl_names = [
    "DL_Terrain", "DL_Sky", "DL_Water", "DL_Vegetation",
    "DL_RoadsSettlements", "DL_Audio", "DL_Navigation",
    "DL_PCM_TuraiyurFoothills", "DL_PCM_KoraiyarGorgeFalls",
    "DL_PCM_PachaiyoorPlateau", "DL_PCM_PachaiPeakShola",
]
dl_assets = {}
dl_factory = unreal.DataLayerFactory()
for name in dl_names:
    p = f"{DL_DIR}/{name}"
    if eal.does_asset_exist(p):
        da = unreal.load_asset(p)
    else:
        da = at.create_asset(name, DL_DIR, unreal.DataLayerAsset, dl_factory)
        da.set_editor_property("data_layer_type", unreal.DataLayerType.RUNTIME)
        eal.save_loaded_asset(da, False)
    dl_assets[name] = da

# Step 2: Create or load L_TN_Pachaimalai from OpenWorld template
if eal.does_asset_exist(MAP_UE):
    w_cur = unreal.EditorLevelLibrary.get_editor_world()
    if not w_cur or "L_TN_Pachaimalai" not in w_cur.get_path_name():
        lsys.load_level(MAP_UE)
else:
    if not lsys.new_level_from_template(MAP_UE, TEMPLATE_UE):
        raise RuntimeError(f"Failed creating {MAP_UE} from {TEMPLATE_UE}")

world = unreal.EditorLevelLibrary.get_editor_world()
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)

# Step 3: Register and activate all 11 DataLayerInstances in L_TN_Pachaimalai
existing_instances = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}
dl_instances = {}
for name, da in dl_assets.items():
    if name in existing_instances:
        dli = existing_instances[name]
    else:
        params = unreal.DataLayerCreationParameters()
        params.data_layer_asset = da
        dli = dle.create_data_layer_instance(params)
    dle.set_data_layer_initial_runtime_state(dli, unreal.DataLayerRuntimeState.ACTIVATED)
    dle.set_data_layer_is_loaded_in_editor(dli, True, True)
    dl_instances[name] = dli

# Step 4: Clean starter OpenWorld template props
removed = []
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    lbl = a.get_actor_label()
    cls = a.get_class().get_name()
    if cls == "StaticMeshActor" and ("Floor" in lbl or "SM_SkySphere" in lbl or "Cube" in lbl or "Template" in lbl):
        unreal.EditorLevelLibrary.destroy_actor(a)
        removed.append(lbl)

# Step 5: Configure Landscape transform, decode Pachaimalai packed heightmap, assign MI_TN_Pachaimalai_Landscape
tex_pack = unreal.load_asset(HEIGHT_TEX_UE)
mi_ls = unreal.load_asset(MI_LANDSCAPE_UE)
m_dec = unreal.load_asset(M_DECODE_UE)
if not (tex_pack and mi_ls and m_dec):
    raise RuntimeError(f"Missing required landscape assets: tex={bool(tex_pack)} mi={bool(mi_ls)} dec={bool(m_dec)}")

landscapes = [a for a in unreal.EditorLevelLibrary.get_all_level_actors() if a.get_class().get_name() == "Landscape"]
if not landscapes:
    raise RuntimeError("No Landscape found in OpenWorld template")
ls = landscapes[0]
wpbl = unreal.WorldPartitionBlueprintLibrary
all_guids = [d.guid for d in wpbl.get_actor_descs()]
if all_guids:
    wpbl.load_actors(all_guids)


def _raw_trace(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, -50000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    return float(hit.to_tuple()[4].z) if (hit and hit.to_tuple()[0]) else None


ok_hm = True
cur_scale = ls.get_actor_scale3d()
hub_check = _raw_trace(-115200.0, 76800.0)
if abs(cur_scale.x - LS_SCALE.x) > 1.0 or abs(ls.get_actor_location().x - LS_LOC.x) > 10.0 or hub_check is None or abs(hub_check - 74821.4) > 500.0:
    tex_pack.set_editor_property("never_stream", True)
    tex_pack.set_force_mip_levels_to_be_resident(30.0, 0)
    ls.set_actor_location(LS_LOC, False, True)
    ls.set_actor_scale3d(LS_SCALE)
    ls.set_editor_property("landscape_material", mi_ls)
    rt = rl.create_render_target2d(world, 2017, 2017, unreal.TextureRenderTargetFormat.RTF_RGBA8)
    dmi = ml.create_dynamic_material_instance(world, m_dec)
    dmi.set_texture_parameter_value("HeightTex", tex_pack)
    rl.draw_material_to_render_target(world, rt, dmi)
    ok_hm = ls.landscape_import_heightmap_from_render_target(rt, False)
    rl.release_render_target2d(rt)
else:
    ls.set_editor_property("landscape_material", mi_ls)

# Disable OpenWorld template 'Flat Middle' edit layer so pure DEM elevation applies across center tiles
try:
    flat_lyr = ls.get_edit_layer_by_name_bp(unreal.Name("Flat Middle"))
    if flat_lyr:
        flat_lyr.modify()
        flat_lyr.set_editor_property("heightmap_alpha", 0.0)
        flat_lyr.set_editor_property("weightmap_alpha", 0.0)
        flat_lyr.set_editor_property("visible", False)
    ls.force_layers_full_update()
except Exception:
    pass

# Verify imported heightmap accuracy against Copernicus DEM BEFORE flushing tile saves
z_hub_chk = _raw_trace(-115200.0, 76800.0)
z_sw_chk = _raw_trace(-336000.0, 260000.0)
if z_hub_chk is None or abs(z_hub_chk - 74821.4) > 500.0 or z_sw_chk is None or abs(z_sw_chk - 36693.0) > 500.0:
    raise RuntimeError(f"Heightmap probe mismatch before save! hub={z_hub_chk} (exp 74821.4) sw={z_sw_chk} (exp 36693.0)")

dle.add_actor_to_data_layer(ls, dl_instances["DL_Terrain"])
proxies = [a for a in unreal.EditorLevelLibrary.get_all_level_actors() if a.get_class().get_name() == "LandscapeStreamingProxy"]
p0_loc = p7_loc = None
for p in proxies:
    p.set_editor_property("landscape_material", mi_ls)
    dle.add_actor_to_data_layer(p, dl_instances["DL_Terrain"])
    if p.get_actor_label().endswith("_0_0_0"):
        p0_loc = str(p.get_actor_location())
    elif p.get_actor_label().endswith("_7_7_0"):
        p7_loc = str(p.get_actor_location())


def find_first(cls_name):
    for a in unreal.EditorLevelLibrary.get_all_level_actors():
        if a.get_class().get_name() == cls_name:
            return a
    return None


for cls_name in ("DirectionalLight", "SkyLight", "SkyAtmosphere", "VolumetricCloud", "ExponentialHeightFog"):
    a = find_first(cls_name)
    if a:
        a.set_editor_property("is_spatially_loaded", False)
        dle.add_actor_to_data_layer(a, dl_instances["DL_Sky"])


def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, -50000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    return round(hit.to_tuple()[4].z, 1) if (hit and hit.to_tuple()[0]) else None


z_hub = trace_z(-115200.0, 76800.0)
player_start = find_first("PlayerStart")
if player_start and z_hub is not None:
    player_start.set_editor_property("is_spatially_loaded", False)
    player_start.set_actor_location(unreal.Vector(-115200.0, 76800.0, z_hub + 220.0), False, True)
    player_start.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=135.0, roll=0.0), True)

saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)

probes = {
    "PachaiyoorHub_expected_74821": z_hub,
    "TuraiyurGate_expected_36693": trace_z(-336000.0, 260000.0),
    "KombaiyoorAgri_expected_86756": trace_z(-83200.0, 236800.0),
    "KoraiyarCrest_expected_71957": trace_z(118000.0, -138000.0),
    "PlungePool_expected_29254": trace_z(214000.0, -178000.0),
    "CheckDam_expected_24861": trace_z(324000.0, -166000.0),
    "PachaiPeak_expected_101143": trace_z(-251200.0, -371200.0),
}

result = {
    "map": world.get_path_name(),
    "ok_heightmap": ok_hm,
    "removed_template": removed,
    "num_proxies": len(proxies),
    "p0_loc": p0_loc,
    "p7_loc": p7_loc,
    "dl_count": len(dl_instances),
    "probes_cm": probes,
    "saved": saved,
}
