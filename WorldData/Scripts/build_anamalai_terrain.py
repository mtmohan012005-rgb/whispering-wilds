"""Create Stage 5B map L_TN_Anamalai, import 8.064 km Copernicus DEM, setup ANM Data Layers, Water/Terrain/Sky."""

import unreal

eal = unreal.EditorAssetLibrary
at = unreal.AssetToolsHelpers.get_asset_tools()
lsys = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
rl = unreal.RenderingLibrary
ml = unreal.MaterialLibrary

HEIGHT_TEX_UE = "/Game/TheWhisperingWilds/World/Anamalai/Textures/T_Anamalai_HeightPacked"
MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_Anamalai"
TEMPLATE_UE = "/Engine/Maps/Templates/OpenWorld"
MI_LANDSCAPE_UE = "/Game/TheWhisperingWilds/World/Anamalai/Materials/MI_TN_Anamalai_Landscape"
M_DECODE_UE = "/Game/TheWhisperingWilds/World/Terrain/M_HeightmapDecodeToRT"
DL_DIR = "/Game/TheWhisperingWilds/World/DataLayers"

# Verified DEM constants from Anamalai_Valparai_8km_2017x2017_metadata.json
LS_LOC = unreal.Vector(-403200.0, -403200.0, 119182.5)
LS_SCALE = unreal.Vector(400.0, 400.0, 179.1002)

# Step 1: Ensure 7 shared functional + 4 new Stage 5B Anamalai regional DataLayerAssets
dl_names = [
    "DL_Terrain", "DL_Sky", "DL_Water", "DL_Vegetation",
    "DL_RoadsSettlements", "DL_Audio", "DL_Navigation",
    "DL_ANM_SholayarGorge", "DL_ANM_ValparaiRainforest",
    "DL_ANM_TopslipDeciduous", "DL_ANM_GrassHills",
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

# Step 2: Create or load L_TN_Anamalai from OpenWorld template
if eal.does_asset_exist(MAP_UE):
    w_cur = unreal.EditorLevelLibrary.get_editor_world()
    if not w_cur or "L_TN_Anamalai" not in w_cur.get_path_name():
        lsys.load_level(MAP_UE)
else:
    ok_new = lsys.new_level_from_template(MAP_UE, TEMPLATE_UE)
    if not ok_new:
        raise RuntimeError(f"Failed creating {MAP_UE} from {TEMPLATE_UE}")

world = unreal.EditorLevelLibrary.get_editor_world()

# Step 3: Register and activate all 11 DataLayerInstances in L_TN_Anamalai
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

# Step 4: Clean starter OpenWorld floor/sky-sphere props (never delete our own SM_WG_NightSkyDome)
removed = []
for a in list(unreal.EditorLevelLibrary.get_all_level_actors()):
    lbl = a.get_actor_label()
    cls = a.get_class().get_name()
    if cls == "StaticMeshActor" and ("Floor" in lbl or "SM_SkySphere" in lbl or "Cube" in lbl or "Template" in lbl):
        unreal.EditorLevelLibrary.destroy_actor(a)
        removed.append(lbl)

# Step 5: Configure Landscape transform, decode Anamalai packed heightmap, assign MI_TN_Anamalai_Landscape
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
gh_check = _raw_trace(396800.0, 296800.0)
if abs(cur_scale.x - LS_SCALE.x) > 1.0 or abs(ls.get_actor_location().x - LS_LOC.x) > 10.0 or gh_check is None or abs(gh_check - 162120.0) > 500.0:
    tex_pack.set_editor_property("never_stream", True)
    tex_pack.set_force_mip_levels_to_be_resident(30.0, 0)
    ls.set_actor_location(LS_LOC, False, True)
    ls.set_actor_scale3d(LS_SCALE)
    ls.set_editor_property("landscape_material", mi_ls)
    rt = rl.create_render_target2d(world, 2017, 2017, unreal.TextureRenderTargetFormat.RTF_RGBA8)
    dmi = ml.create_dynamic_material_instance(world, m_dec)
    dmi.set_texture_parameter_value("HeightTex", tex_pack)
    rl.draw_material_to_render_target(world, rt, dmi)
    px_gh = rl.read_render_target_raw_pixel(world, rt, 2000, 1750)
    if px_gh.r < 240:
        rl.release_render_target2d(rt)
        raise RuntimeError(f"HeightTex failed to stream into RT before heightmap import (px_gh={px_gh})")
    ok_hm = ls.landscape_import_heightmap_from_render_target(rt, False)
    rl.release_render_target2d(rt)
else:
    ls.set_editor_property("landscape_material", mi_ls)

# Disable OpenWorld template's 'Flat Middle' edit layer so pure DEM elevation applies across center tiles too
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

dle.add_actor_to_data_layer(ls, dl_instances["DL_Terrain"])
proxies = [a for a in unreal.EditorLevelLibrary.get_all_level_actors() if a.get_class().get_name() == "LandscapeStreamingProxy"]
p0_loc = None
p7_loc = None
for p in proxies:
    p.set_editor_property("landscape_material", mi_ls)
    dle.add_actor_to_data_layer(p, dl_instances["DL_Terrain"])
    if p.get_actor_label().endswith("_0_0_0"):
        p0_loc = str(p.get_actor_location())
    elif p.get_actor_label().endswith("_7_7_0"):
        p7_loc = str(p.get_actor_location())

# Step 6: Tag Sky/Lighting globals as non-spatially loaded on DL_Sky cleanly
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

# Step 7: Optionally defer save when chained, else save map & content dirty packages cleanly
def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 250000.0), unreal.Vector(x, y, 0.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    if hit and hit.to_tuple()[0]:
        return round(hit.to_tuple()[4].z, 1)
    return None

z_station = trace_z(26800.0, 6800.0)
player_start = find_first("PlayerStart")
if player_start and z_station is not None:
    player_start.set_editor_property("is_spatially_loaded", False)
    player_start.set_actor_location(unreal.Vector(26800.0, 6800.0, z_station + 220.0), False, True)
    player_start.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=-150.0, roll=0.0), True)

saved = True
if not globals().get("WW_DEFER_SAVE", False):
    saved = unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)

probes = {
    "ValparaiStation_expected_111785": z_station,
    "SholayarReservoir_expected_99575": trace_z(-359665.0, -106256.0),
    "SholayarGorgeSink_expected_73816": trace_z(-363200.0, -393200.0),
    "TopslipClearing_expected_113256": trace_z(206800.0, -183200.0),
    "KadamparaiValley_expected_106619": trace_z(-223200.0, 216800.0),
    "EastValleySink_expected_111066": trace_z(246800.0, 186800.0),
    "GrassHillsPeak_expected_162120": trace_z(396800.0, 296800.0),
    "NW_Corner": trace_z(-398000.0, -398000.0),
    "SE_Corner": trace_z(398000.0, 398000.0),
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
}
