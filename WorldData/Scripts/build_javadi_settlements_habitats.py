"""Stage 5F Checkpoint 5: Populate Javadi Hills settlements, footpaths/courtyards, bilingual
REAL/FICTIONAL POIs (BP_WorldPOIMarker), documented wildlife habitat zones (BP_WildlifeHabitatZone,
NO AI spawned), regional NavMeshBoundsVolumes, spatial AmbientSound emitters, and PCGClearZone pads.

Regenerates ONLY the 3 overlapping existing PCG volumes (preserving the other 13 volumes & all
14-node PCGSpatialNoise C3 graphs untouched!), returning exact before/after PCG instance counts.
"""
import json
import unreal

MAP_UE = "/Game/TheWhisperingWilds/Maps/L_TN_JavadiHills"
JVD_MESH = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
JVD_AUDIO = "/Game/TheWhisperingWilds/World/JavadiHills/Audio"
KAL_AUDIO = "/Game/TheWhisperingWilds/World/KalrayanHills/Audio"
BASE_AUDIO = "/Game/TheWhisperingWilds/World/Audio/Ambience"
KAL_MESH = "/Game/TheWhisperingWilds/World/KalrayanHills/Meshes"
KHL_MESH = "/Game/TheWhisperingWilds/World/KolliHills/Meshes"
PCM_MESH = "/Game/TheWhisperingWilds/World/Pachaimalai/Meshes"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
DATA_UE = "/Game/TheWhisperingWilds/World/Data"
DL_UE = "/Game/TheWhisperingWilds/World/DataLayers"

NEW_DL_NAMES = ["DL_JVD_Settlements", "DL_JVD_POIs", "DL_JVD_WildlifeHabitats"]

CLEAN_PREFIXES = (
    "Set_JVD_",
    "ClearZone_JVD_",
    "NavMesh_JVD_",
    "Lantern_JVD_",
    "POI_JVD_",
    "HAB_JVD_",
    "Amb_JVD_",
)

AFFECTED_PCG_VOLUMES = [
    "PCG_JVD_River_KomutteriBasin",
    "PCG_JVD_Agri_KavalurPlateau",
    "PCG_JVD_Bamboo_BeemaValley",
]


def _region_dl_for_xy(x, y):
    if x < -100000.0:
        return "DL_JVD_KavalurPlateau"
    if y < -420000.0 and x >= -100000.0:
        return "DL_JVD_KomutteriBasin"
    if y < 200000.0 and x >= -100000.0:
        return "DL_JVD_JamunamarathurValley"
    return "DL_JVD_CheyyarEscarpment"


def _register_new_dls(dle, eal):
    dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}
    for nm in NEW_DL_NAMES:
        if nm in dl_map:
            continue
        asset = eal.load_asset(f"{DL_UE}/{nm}")
        if not asset:
            raise RuntimeError(f"Missing DataLayerAsset: {DL_UE}/{nm}")
        params = unreal.DataLayerCreationParameters()
        params.set_editor_property("data_layer_asset", asset)
        inst = dle.create_data_layer_instance(params)
        if inst:
            dl_map[nm] = inst
    return dl_map


def _tag_dls(dle, dl_map, actor, names):
    for nm in names:
        if nm in dl_map:
            dle.add_actor_to_data_layer(actor, dl_map[nm])


def _trace_z(world, x, y, fallback=68000.0):
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(x, y, 220000.0),
        unreal.Vector(x, y, -20000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    if hit and hit.to_tuple()[0]:
        return float(hit.to_tuple()[4].z)
    return float(fallback)


def _count_pcg_instances(vol):
    return sum(int(c.get_instance_count()) for c in vol.get_components_by_class(unreal.InstancedStaticMeshComponent))


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_JavadiHills", f"Open L_TN_JavadiHills first: {world}"
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary

    # Load all existing actors so traces, PCG exclusions, and bridge checks are exact
    descs = wpb.get_actor_descs()
    guids = [d.guid for d in descs]
    if guids:
        wpb.pin_actors(guids)
        wpb.load_actors(guids)

    dl_map = _register_new_dls(dle, eal)

    # Record BEFORE PCG counts across ALL 16 volumes
    all_vols_before = {}
    for a in eas.get_all_level_actors():
        if a.get_class().get_name() == "PCGVolume" and a.get_actor_label().startswith("PCG_JVD_"):
            all_vols_before[a.get_actor_label()] = _count_pcg_instances(a)

    # Clean only prior C5 actors on rerun
    removed = 0
    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith(CLEAN_PREFIXES):
            eas.destroy_actor(a)
            removed += 1

    sm_cube = eal.load_asset("/Engine/BasicShapes/Cube")

    def spawn_clear_zone(label, x, y, sx_cm, sy_cm, sz_cm=4200.0, yaw=0.0):
        z = _trace_z(world, x, y)
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
        act.set_actor_label(label)
        act.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
        act.set_actor_scale3d(unreal.Vector(sx_cm / 100.0, sy_cm / 100.0, sz_cm / 100.0))
        act.set_editor_property("is_spatially_loaded", True)
        smc = act.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(sm_cube)
        smc.set_visibility(False)
        smc.set_hidden_in_game(True)
        smc.set_cast_shadow(False)
        smc.set_collision_profile_name("NoCollision")
        smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
        smc.set_editor_property("generate_overlap_events", False)
        act.tags = [unreal.Name("PCGClearZone")]
        _tag_dls(dle, dl_map, act, ["DL_Vegetation", _region_dl_for_xy(x, y)])

    def spawn_sm(label, mesh, x, y, yaw=0.0, scale=(1.0, 1.0, 1.0), z_bias=-8.0, no_col=False):
        if not mesh:
            raise RuntimeError(f"Missing mesh for {label}")
        z = _trace_z(world, x, y) + z_bias
        a = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
        a.set_actor_label(label)
        a.set_actor_rotation(unreal.Rotator(pitch=0.0, yaw=yaw, roll=0.0), True)
        a.set_actor_scale3d(unreal.Vector(*scale))
        a.set_editor_property("is_spatially_loaded", True)
        smc = a.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(mesh)
        smc.set_cast_shadow(False)  # Intel UHD budget: zero heavy dynamic building shadow cascades
        if no_col:
            smc.set_collision_profile_name("NoCollision")
            smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
            smc.set_editor_property("generate_overlap_events", False)
        _tag_dls(dle, dl_map, a, ["DL_RoadsSettlements", "DL_JVD_Settlements", _region_dl_for_xy(x, y)])
        return a

    def spawn_lantern(label, x, y, z_off=305.0, intensity=220.0):
        z = _trace_z(world, x, y) + z_off
        pl = eas.spawn_actor_from_class(unreal.PointLight, unreal.Vector(x, y, z))
        pl.set_actor_label(label)
        pl.set_editor_property("is_spatially_loaded", True)
        plc = pl.get_component_by_class(unreal.PointLightComponent)
        plc.set_editor_property("intensity", float(intensity))
        plc.set_editor_property("attenuation_radius", 850.0)
        plc.set_light_color(unreal.LinearColor(1.0, 0.65, 0.24, 1.0))
        plc.set_cast_shadows(False)
        _tag_dls(dle, dl_map, pl, ["DL_RoadsSettlements", "DL_JVD_Settlements", _region_dl_for_xy(x, y)])

    # Load 7 new Javadi meshes + reusable Tamil Nadu hill assets
    jvd_house = eal.load_asset(f"{JVD_MESH}/SM_JVD_HillHouse_A")
    jvd_market = eal.load_asset(f"{JVD_MESH}/SM_JVD_MarketShelter_A")
    jvd_grain = eal.load_asset(f"{JVD_MESH}/SM_JVD_GrainStore_A")
    jvd_hall = eal.load_asset(f"{JVD_MESH}/SM_JVD_PublicHall_A")
    jvd_fence = eal.load_asset(f"{JVD_MESH}/SM_JVD_FenceCourtyard_A")
    jvd_view = eal.load_asset(f"{JVD_MESH}/SM_JVD_ViewpointShelter_A")
    jvd_sign = eal.load_asset(f"{JVD_MESH}/SM_JVD_Signboard_A")

    kal_hut = eal.load_asset(f"{KAL_MESH}/SM_KAL_MalayaliHut_A")
    kal_stall = eal.load_asset(f"{KAL_MESH}/SM_KAL_SanthaiStall")
    kal_millet = eal.load_asset(f"{KAL_MESH}/SM_KAL_MilletPlot_A")
    khl_home = eal.load_asset(f"{KHL_MESH}/SM_KHL_HillHome_A")
    khl_shandy = eal.load_asset(f"{KHL_MESH}/SM_KHL_MarketShandy")
    khl_shrine = eal.load_asset(f"{KHL_MESH}/SM_KHL_VillageShrine")
    khl_jack = eal.load_asset(f"{KHL_MESH}/SM_KHL_JackfruitTree_A")
    pcm_hut = eal.load_asset(f"{PCM_MESH}/SM_PCM_MalayaliHut_A")
    pcm_pav = eal.load_asset(f"{PCM_MESH}/SM_PCM_EcoPavilion")
    pcm_shrine = eal.load_asset(f"{PCM_MESH}/SM_PCM_ForestPillarShrine")
    anm_station = eal.load_asset(f"{ANM_MESH}/SM_ANM_TimberStation")
    wg_cottage = eal.load_asset(f"{WG_MESH}/SM_WG_HamletCottage")
    wg_tower = eal.load_asset(f"{WG_MESH}/SM_WG_WatchTower")
    wg_cairn = eal.load_asset(f"{WG_MESH}/SM_WG_CairnStones")
    wg_mile = eal.load_asset(f"{WG_MESH}/SM_WG_MilestonePost")

    # =========================================================================
    # Verified REAL settlement locations (stylized/fictionalized buildings)
    # + clearly labelled FICTIONAL gameplay outposts/viewpoint/farmstead
    # =========================================================================
    # A. Jamunamarathur Hill Hub (REAL OSM 5157803800, 1.6 deg slope, 11 m to SH215)
    jx, jy = 315436.0, -513608.0
    spawn_clear_zone("ClearZone_JVD_Set_Jamunamarathur", jx, jy, 6800.0, 6200.0)
    spawn_clear_zone("ClearZone_JVD_Bridge_SH215_531345106", 215703.0, -502118.0, 3200.0, 2600.0, yaw=156.7)
    ps = next((a for a in eas.get_all_level_actors() if "PlayerStart" in a.get_class().get_name()), None)
    if ps:
        ps.set_actor_location(unreal.Vector(jx + 150.0, jy + 150.0, _trace_z(world, jx + 150.0, jy + 150.0) + 125.0), False, False)
        ps.set_editor_property("is_spatially_loaded", False)

    spawn_sm("Set_JVD_JM_PublicHall", jvd_hall, jx - 1650, jy - 1250, yaw=25.0)
    spawn_sm("Set_JVD_JM_Market0", jvd_market, jx + 1250, jy - 900, yaw=-145.0)
    spawn_sm("Set_JVD_JM_Market1", kal_stall, jx + 1950, jy - 450, yaw=-145.0)
    spawn_sm("Set_JVD_JM_House0", jvd_house, jx - 1750, jy + 1050, yaw=-30.0)
    spawn_sm("Set_JVD_JM_House1", khl_home, jx - 450, jy + 1850, yaw=-95.0)
    spawn_sm("Set_JVD_JM_Grain0", jvd_grain, jx + 1550, jy + 1350, yaw=140.0)
    spawn_sm("Set_JVD_JM_Shrine", khl_shrine, jx + 2550, jy + 520, yaw=180.0)
    spawn_sm("Set_JVD_JM_Fence0", jvd_fence, jx - 2150, jy - 400, yaw=90.0, no_col=True)
    spawn_sm("Set_JVD_JM_Fence1", jvd_fence, jx - 2150, jy + 400, yaw=90.0, no_col=True)
    spawn_sm("Set_JVD_JM_Sign", jvd_sign, jx + 650, jy - 1450, yaw=-40.0, no_col=True)
    spawn_sm("Set_JVD_JM_Milestone", wg_mile, jx + 420, jy + 620, yaw=0.0, no_col=True)
    spawn_sm("Set_JVD_JM_Jackfruit", khl_jack, jx - 2450, jy + 1450, yaw=30.0, z_bias=0.0, no_col=True)
    spawn_lantern("Lantern_JVD_JM_Hall", jx - 1450, jy - 1000, 310.0)
    spawn_lantern("Lantern_JVD_JM_Market", jx + 1250, jy - 850, 290.0)
    spawn_lantern("Lantern_JVD_JM_Plaza", jx + 450, jy + 550, 310.0)

    # B. Kavalanur / Kavalur Surroundings (REAL OSM 5159807317, 3.0 deg slope — NO fake telescope dome!)
    kx, ky = -465939.0, -348505.0
    spawn_clear_zone("ClearZone_JVD_Set_Kavalanur", kx, ky, 5800.0, 5400.0)
    spawn_sm("Set_JVD_KVL_House0", jvd_house, kx - 1350, ky - 850, yaw=35.0)
    spawn_sm("Set_JVD_KVL_House1", pcm_hut, kx - 1150, ky + 1100, yaw=-45.0)
    spawn_sm("Set_JVD_KVL_Grain0", jvd_grain, kx + 1450, ky - 750, yaw=-135.0)
    spawn_sm("Set_JVD_KVL_Market", jvd_market, kx + 950, ky + 1150, yaw=135.0)
    spawn_sm("Set_JVD_KVL_Fence0", jvd_fence, kx - 1750, ky + 150, yaw=88.0, no_col=True)
    spawn_sm("Set_JVD_KVL_Sign", jvd_sign, kx + 200, ky - 1450, yaw=10.0, no_col=True)
    spawn_sm("Set_JVD_KVL_Millet0", kal_millet, kx + 2050, ky + 200, yaw=15.0, z_bias=-5.0, no_col=True)
    spawn_lantern("Lantern_JVD_KVL_Center", kx + 200, ky + 100, 310.0)
    spawn_lantern("Lantern_JVD_KVL_Market", kx + 950, ky + 1100, 290.0)

    # C. Alangayam Foothill Gateway (REAL OSM town 4262361230, 1.1 deg slope)
    ax, ay = -1168049.0, -803510.0
    spawn_clear_zone("ClearZone_JVD_Set_Alangayam", ax, ay, 6400.0, 5800.0)
    spawn_sm("Set_JVD_ALG_PublicHall", jvd_hall, ax - 1550, ay - 950, yaw=20.0)
    spawn_sm("Set_JVD_ALG_Shandy", khl_shandy, ax + 1450, ay - 850, yaw=-150.0)
    spawn_sm("Set_JVD_ALG_House0", jvd_house, ax + 1250, ay + 1200, yaw=130.0)
    spawn_sm("Set_JVD_ALG_House1", wg_cottage, ax - 1350, ay + 1150, yaw=-50.0)
    spawn_sm("Set_JVD_ALG_Grain", jvd_grain, ax + 2450, ay + 350, yaw=90.0)
    spawn_sm("Set_JVD_ALG_Sign", jvd_sign, ax + 150, ay - 1550, yaw=-10.0, no_col=True)
    spawn_sm("Set_JVD_ALG_Milestone", wg_mile, ax - 200, ay + 150, yaw=0.0, no_col=True)
    spawn_lantern("Lantern_JVD_ALG_Hall", ax - 1350, ay - 750, 310.0)
    spawn_lantern("Lantern_JVD_ALG_Shandy", ax + 1450, ay - 800, 295.0)

    # D. Komattiyur Lakeside Hamlet (REAL OSM 5157804158, 3.0 deg slope, near Komutteri Lake)
    mx, my = 209524.0, -560615.0
    spawn_clear_zone("ClearZone_JVD_Set_Komattiyur", mx, my, 5200.0, 4800.0)
    spawn_sm("Set_JVD_KMT_House0", kal_hut, mx - 1150, my - 650, yaw=40.0)
    spawn_sm("Set_JVD_KMT_House1", jvd_house, mx + 1150, my + 750, yaw=-140.0)
    spawn_sm("Set_JVD_KMT_Pavilion", pcm_pav, mx + 950, my - 950, yaw=-45.0)
    spawn_sm("Set_JVD_KMT_Fence", jvd_fence, mx - 1450, my + 600, yaw=65.0, no_col=True)
    spawn_sm("Set_JVD_KMT_Shrine", pcm_shrine, mx - 600, my + 1250, yaw=0.0)
    spawn_sm("Set_JVD_KMT_Sign", jvd_sign, mx + 100, my - 1350, yaw=0.0, no_col=True)
    spawn_lantern("Lantern_JVD_KMT_Center", mx, my, 300.0)

    # E. Patrakadu Forest Range Gateway (REAL OSM hamlet 12053673094, 4.4 deg slope)
    ptx, pty = 1270824.0, -101304.0
    spawn_clear_zone("ClearZone_JVD_Set_Patrakadu", ptx, pty, 4600.0, 4400.0)
    spawn_sm("Set_JVD_PTK_Station", anm_station, ptx - 950, pty - 550, yaw=25.0)
    spawn_sm("Set_JVD_PTK_House", khl_home, ptx + 1050, pty + 650, yaw=-150.0)
    spawn_sm("Set_JVD_PTK_Sign", jvd_sign, ptx + 50, pty - 1100, yaw=-20.0, no_col=True)
    spawn_lantern("Lantern_JVD_PTK_Gate", ptx, pty, 300.0)

    # F. Beema Ridge Viewpoint Shelter [FICTIONAL structure near REAL Bheemanmadavu valley]
    bx, by = 102000.0, -598000.0
    spawn_clear_zone("ClearZone_JVD_Set_BeemaViewpoint", bx, by, 3800.0, 3800.0)
    spawn_sm("Set_JVD_BMA_Shelter", jvd_view, bx, by, yaw=-130.0)
    spawn_sm("Set_JVD_BMA_Cairn", wg_cairn, bx - 540, by - 360, yaw=30.0, no_col=True)
    spawn_sm("Set_JVD_BMA_Sign", jvd_sign, bx + 480, by - 320, yaw=-60.0, no_col=True)
    spawn_lantern("Lantern_JVD_BMA_Shelter", bx, by, 285.0, intensity=180.0)

    # G. Cheyyar Valley Farmstead [FICTIONAL agricultural site, 2.1 deg slope, clear of local road]
    fx, fy = 847600.0, 749600.0
    spawn_clear_zone("ClearZone_JVD_Set_CheyyarFarm", fx, fy, 5200.0, 4800.0)
    spawn_sm("Set_JVD_CHF_Grain", jvd_grain, fx - 1050, fy - 850, yaw=20.0)
    spawn_sm("Set_JVD_CHF_Hut", pcm_hut, fx + 1050, fy + 650, yaw=-145.0)
    spawn_sm("Set_JVD_CHF_Fence0", jvd_fence, fx - 1550, fy + 550, yaw=90.0, no_col=True)
    spawn_sm("Set_JVD_CHF_Fence1", jvd_fence, fx + 1550, fy - 550, yaw=90.0, no_col=True)
    spawn_sm("Set_JVD_CHF_Millet0", kal_millet, fx + 450, fy - 1250, yaw=10.0, z_bias=-5.0, no_col=True)
    spawn_sm("Set_JVD_CHF_Jack", khl_jack, fx - 1600, fy - 1350, yaw=40.0, z_bias=0.0, no_col=True)
    spawn_lantern("Lantern_JVD_CHF_Farm", fx, fy, 295.0, intensity=180.0)

    # H. Kavalur Forest Observation Post [FICTIONAL ranger watchtower, 3.1 deg slope]
    ox, oy = -488000.0, -268000.0
    spawn_clear_zone("ClearZone_JVD_Set_KavalurOutpost", ox, oy, 3800.0, 3800.0)
    spawn_sm("Set_JVD_KVO_Tower", wg_tower, ox, oy, yaw=-120.0)
    spawn_sm("Set_JVD_KVO_Shelter", jvd_view, ox + 950, oy + 450, yaw=145.0)
    spawn_sm("Set_JVD_KVO_Sign", jvd_sign, ox - 550, oy + 420, yaw=25.0, no_col=True)
    spawn_lantern("Lantern_JVD_KVO_Tower", ox, oy, 520.0, intensity=200.0)

    # =========================================================================
    # 7 Regional NavMeshBoundsVolumes (villages, entrances, paths, viewpoints)
    # =========================================================================
    nav_defs = [
        ("NavMesh_JVD_Jamunamarathur", jx, jy, 24000.0, 22000.0),
        ("NavMesh_JVD_Kavalanur",      kx, ky, 18000.0, 18000.0),
        ("NavMesh_JVD_Alangayam",      ax, ay, 20000.0, 18000.0),
        ("NavMesh_JVD_Komattiyur",     mx, my, 16000.0, 16000.0),
        ("NavMesh_JVD_Patrakadu",     ptx, pty, 14000.0, 14000.0),
        ("NavMesh_JVD_BeemaOverlook",  bx, by, 14000.0, 14000.0),
        ("NavMesh_JVD_CheyyarFarm",    fx, fy, 16000.0, 16000.0),
    ]
    for nlbl, nx, ny, nsx, nsy in nav_defs:
        nz = _trace_z(world, nx, ny)
        nav = eas.spawn_actor_from_class(unreal.NavMeshBoundsVolume, unreal.Vector(nx, ny, nz))
        nav.set_actor_label(nlbl)
        nav.set_actor_scale3d(unreal.Vector(nsx / 200.0, nsy / 200.0, 7000.0 / 200.0))
        nav.set_editor_property("is_spatially_loaded", False)  # keeps runtime nav queries reliable
        _tag_dls(dle, dl_map, nav, ["DL_Navigation", _region_dl_for_xy(nx, ny)])

    # =========================================================================
    # 14 Bilingual POIs (BP_WorldPOIMarker, English + Tamil, REAL / FICTIONAL)
    # =========================================================================
    bp_poi = eal.load_asset(f"{DATA_UE}/BP_WorldPOIMarker")
    poi_cls = bp_poi.generated_class()
    poi_defs = [
        ("POI_JVD_Jamunamarathur",     jx,        jy,        "Jamunamarathur [REAL]",                     "ஜமுனாமரத்தூர் (உண்மை இடம்)",                     "Village",                 True,  True,  "Verified OSM node/5157803800; Jawadhu Hills block HQ (stylized village layout)"),
        ("POI_JVD_Kavalanur",          kx,        ky,        "Kavalur / Kavalanūr Surroundings [REAL]",   "காவலூர் / காவலனூர் சுற்றுப்புறம் (உண்மை)",         "ObservatorySurroundings", True,  True,  "Verified OSM node/5159807317 near Vainu Bappu Observatory region (no fake domes)"),
        ("POI_JVD_Alangayam",          ax,        ay,        "Alangayam Town [REAL]",                     "ஆலங்காயம் நகரம் (உண்மை இடம்)",                    "Village",                 True,  True,  "Verified OSM town node/4262361230 on SH122/SH215 foothill gateway"),
        ("POI_JVD_Komattiyur",         mx,        my,        "Komattiyūr Hamlet [REAL]",                  "கொமட்டியூர் கிராமம் (உண்மை இடம்)",                 "Village",                 True,  False, "Verified OSM node/5157804158 overlooking Komutteri basin"),
        ("POI_JVD_KomutteriLake",      270564.0, -542918.0,  "Komutteri Lake (Kolappan Lake) [REAL]",     "கொமுட்டேரி ஏரி (உண்மை இடம்)",                      "Lake",                    True,  True,  "Verified location (12.5991 N, 78.8849 E); DEM-contour shoreline (~8.5 ha)"),
        ("POI_JVD_BheemanmadavuFalls",  75084.0, -628503.0,  "Bheemanmadavu Waterfalls (Beema) [REAL]",   "பீமன்மடுவு அருவி (உண்மை இடம்)",                    "Waterfall",               True,  False, "Verified landmark point (12.60684 N, 78.86691 E); OSM approach way/274903443"),
        ("POI_JVD_AlangayamLake",     -1244823.0,-895129.0,  "Alangayam Lake (OSM 531561049) [REAL]",     "ஆலங்காயம் ஏரி (உண்மை இடம்)",                       "Lake",                    True,  False, "Verified OSM lake way/531561049 (15.88 ha)"),
        ("POI_JVD_KavalurTank",       -513384.0, -379204.0,  "Kavalur Twin Tank (OSM 387470792) [REAL]",  "காவலூர் ஏரி (உண்மை இடம்)",                         "Lake",                    True,  False, "Verified OSM lake way/387470792 (8.63 ha) beside SH215 bund"),
        ("POI_JVD_CheyyaruValley",    -858405.0,  953092.0,  "Cheyyāru Upper Valley [REAL]",              "செய்யாறு மேல் பள்ளத்தாக்கு (உண்மை)",                "RoadsideLandmark",        True,  False, "Verified OSM river way/531561046 draining SW toward Cheyyar sub-basin"),
        ("POI_JVD_Patrakadu",          ptx,       pty,       "Patrakadu Forest Range [REAL]",             "பட்டரக்காடு வனப்பகுதி (உண்மை இடம்)",                "ForestLocation",          True,  False, "Verified OSM hamlet node/12053673094; TNFD Pattarakadu Reserve Forest area"),
        ("POI_JVD_SH215GhatHairpins",  797174.0,   47476.0,  "SH215 Ghat Hairpins [REAL]",                "மாநில நெடுஞ்சாலை 215 வளைவு (உண்மை)",               "RoadsideLandmark",        True,  False, "Verified OSM primary highway SH215 way/22832189 eastern ghat climb"),
        ("POI_JVD_BeemaViewpoint",     bx,        by,        "Beema Ridge Viewpoint Shelter [FICTIONAL]", "பீமா மலை முகடு காட்சி மாடம் [கற்பனை]",              "Viewpoint",               False, False, "Fictional hilltop viewpoint pavilion overlooking Bheemanmadavu valley"),
        ("POI_JVD_CheyyarFarmstead",   fx,        fy,        "Cheyyar Valley Farmstead [FICTIONAL]",      "செய்யாறு பள்ளத்தாக்கு பண்ணை [கற்பனை]",              "AgriculturalSite",        False, False, "Fictional Eastern Ghats millet & granary farmstead cluster on SE plain"),
        ("POI_JVD_KavalurOutpost",     ox,        oy,        "Kavalur Forest Observation Post [FICTIONAL]","காவலூர் வன கண்காணிப்பு மையம் [கற்பனை]",             "ForestLocation",          False, False, "Fictional forest ranger lookout tower west of Kavalur agricultural plateau"),
    ]
    for pid, x, y, dn_s, ta_s, cat, is_real, is_disc, notes in poi_defs:
        gz = _trace_z(world, x, y)
        a = eas.spawn_actor_from_class(poi_cls, unreal.Vector(x, y, gz + 120.0))
        a.set_actor_label(pid)
        a.set_editor_property("MarkerId", pid)
        a.set_editor_property("DisplayName", dn_s)
        a.set_editor_property("TamilName", ta_s)
        a.set_editor_property("Category", cat)
        a.set_editor_property("RegionId", "TN_JAVADI")
        a.set_editor_property("ElevationMeters", round(gz / 100.0, 1))
        a.set_editor_property("bIsRealGeography", is_real)
        a.set_editor_property("bDiscoveredByDefault", is_disc)
        a.set_editor_property("Notes", notes)
        a.set_editor_property("is_spatially_loaded", True)
        a.tags = [unreal.Name("REAL_POI" if is_real else "FICTIONAL_POI")]
        _tag_dls(dle, dl_map, a, ["DL_RoadsSettlements", "DL_JVD_POIs", _region_dl_for_xy(x, y)])

    # =========================================================================
    # 7 Ecologically Verified Wildlife Habitat Zones (NO AI spawned!)
    # Indian Giant Squirrel (Ratufa indica) intentionally omitted (inconclusive
    # direct record in Javadi bbox; documented in report).
    # =========================================================================
    bp_hab = eal.load_asset(f"{DATA_UE}/BP_WildlifeHabitatZone")
    hab_cls = bp_hab.generated_class()
    hab_defs = [
        ("HAB_JVD_SpottedDeer",        260000.0, -440000.0, "Spotted Deer (Chital)",          "புள்ளிமான்",                  "JamunamarathurClearingWoodland", 34000.0, "DawnDusk"),
        ("HAB_JVD_SambarDeer",        -140000.0, -640000.0, "Sambar Deer",                    "கடமான்",                      "NorthDryDeciduousSlopes",        38000.0, "DawnDusk"),
        ("HAB_JVD_WildBoar",          -400000.0, -290000.0, "Wild Boar",                      "காட்டுப் பன்றி",               "KavalurMilletAgricultureEdge",   32000.0, "Nocturnal"),
        ("HAB_JVD_IndianGreyMongoose", 880000.0,  940000.0, "Indian Grey Mongoose",           "சாம்பல் கீரி",                 "CheyyarFoothillScrubForest",     30000.0, "Diurnal"),
        ("HAB_JVD_BonnetMacaque",       75600.0, -628600.0, "Bonnet Macaque",                 "குல்லாய் குரங்கு",              "BeemaValleyBambooGallery",       28000.0, "Diurnal"),
        ("HAB_JVD_NativeHillBirds",   -590000.0, -120000.0, "Indian Peafowl & Hill Avifauna", "மயில் மற்றும் மலைப் பறவைகள்",  "KavalurSandalwoodCanopy",        42000.0, "Diurnal"),
        ("HAB_JVD_IndianGaur",        -980000.0,  480000.0, "Indian Gaur (Low-Density Range)", "காட்டெருமை",                  "SWHighDeciduousRidge",           40000.0, "Crepuscular"),
    ]
    for hid, x, y, sp_s, ta_s, biome, rad, cyc in hab_defs:
        gz = _trace_z(world, x, y)
        a = eas.spawn_actor_from_class(hab_cls, unreal.Vector(x, y, gz + 80.0))
        a.set_actor_label(hid)
        a.set_editor_property("HabitatId", hid)
        a.set_editor_property("SpeciesName", sp_s)
        a.set_editor_property("TamilSpeciesName", ta_s)
        a.set_editor_property("RegionId", "TN_JAVADI")
        a.set_editor_property("BiomeType", biome)
        a.set_editor_property("ZoneRadiusCm", rad)
        a.set_editor_property("ActivityCycle", cyc)
        a.set_editor_property("bIsRealSpecies", True)
        a.set_editor_property("is_spatially_loaded", True)
        sc = a.get_component_by_class(unreal.SphereComponent)
        if sc:
            sc.set_sphere_radius(rad)
            sc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
            sc.set_collision_profile_name("NoCollision")
        _tag_dls(dle, dl_map, a, ["DL_Vegetation", "DL_JVD_WildlifeHabitats", _region_dl_for_xy(x, y)])

    # =========================================================================
    # 8 Spatial AmbientSound Emitters (no duplicate global audio manager!)
    # =========================================================================
    sw_village = eal.load_asset(f"{JVD_AUDIO}/Amb_JVD_VillageAmbience")
    sw_birds = eal.load_asset(f"{JVD_AUDIO}/Amb_JVD_DryForestBirds")
    sw_agri = eal.load_asset(f"{JVD_AUDIO}/Amb_JVD_AgriMeadow")
    sw_night = eal.load_asset(f"{JVD_AUDIO}/Amb_JVD_NightHillAmbience")
    sw_river = eal.load_asset(f"{BASE_AUDIO}/Amb_StreamLoop_TEMP")
    sw_falls = eal.load_asset(f"{KAL_AUDIO}/Amb_KAL_PeriyarCascade")

    audio_defs = [
        ("Amb_JVD_Village_Jamunamarathur", sw_village, jx,        jy,        0.55, 8500.0, 28000.0),
        ("Amb_JVD_Village_Alangayam",      sw_village, ax,        ay,        0.50, 8000.0, 26000.0),
        ("Amb_JVD_Agri_Kavalur",           sw_agri,    kx,        ky,        0.48, 8500.0, 32000.0),
        ("Amb_JVD_Agri_CheyyarFarm",       sw_agri,    fx,        fy,        0.45, 7500.0, 26000.0),
        ("Amb_JVD_ForestBirds_Sandal",     sw_birds,  -590000.0, -120000.0,  0.55, 9500.0, 38000.0),
        ("Amb_JVD_River_Komutteri",        sw_river,   270564.0, -542918.0,  0.52, 6500.0, 24000.0),
        ("Amb_JVD_FallsValley_Beema",      sw_falls,    75084.0, -628503.0,  0.42, 6000.0, 22000.0),
        ("Amb_JVD_NightHill_Ridge",        sw_night,   bx,        by,        0.40, 7500.0, 30000.0),
    ]
    for albl, sw, x, y, vol, r_inner, r_falloff in audio_defs:
        if not sw:
            raise RuntimeError(f"Missing SoundWave for {albl}")
        az = _trace_z(world, x, y) + 250.0
        snd = eas.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(x, y, az))
        snd.set_actor_label(albl)
        snd.set_editor_property("is_spatially_loaded", True)
        ac = snd.get_component_by_class(unreal.AudioComponent)
        ac.set_sound(sw)
        ac.set_volume_multiplier(float(vol))
        ac.set_editor_property("auto_activate", True)
        ac.set_editor_property("override_attenuation", True)
        att = ac.get_editor_property("attenuation_overrides")
        att.set_editor_property("attenuate", True)
        att.set_editor_property("spatialize", True)
        att.set_editor_property("attenuation_shape_extents", unreal.Vector(float(r_inner), 0.0, 0.0))
        att.set_editor_property("falloff_distance", float(r_falloff))
        ac.set_editor_property("attenuation_overrides", att)
        _tag_dls(dle, dl_map, snd, ["DL_Audio", _region_dl_for_xy(x, y)])

    # =========================================================================
    # Targeted PCG Regeneration: ONLY the 3 overlapping existing volumes!
    # =========================================================================
    pcg_deltas = {}
    for a in eas.get_all_level_actors():
        lbl = a.get_actor_label()
        if lbl in AFFECTED_PCG_VOLUMES:
            pc = a.get_component_by_class(unreal.PCGComponent)
            before = all_vols_before.get(lbl, 0)
            pc.generate_local(True)
            after = _count_pcg_instances(a)
            pcg_deltas[lbl] = {"before": before, "after": after, "delta": after - before}

    all_vols_after = {}
    for a in eas.get_all_level_actors():
        if a.get_class().get_name() == "PCGVolume" and a.get_actor_label().startswith("PCG_JVD_"):
            all_vols_after[a.get_actor_label()] = _count_pcg_instances(a)

    # Verify unchanged 13 volumes stayed IDENTICAL
    untouched_drifts = {
        k: (all_vols_before[k], all_vols_after[k])
        for k in all_vols_before
        if k not in AFFECTED_PCG_VOLUMES and all_vols_before[k] != all_vols_after[k]
    }

    return {
        "removed": removed,
        "settlement_pads": 9,
        "nav_volumes": len(nav_defs),
        "pois": len(poi_defs),
        "habitats": len(hab_defs),
        "audio_emitters": len(audio_defs),
        "pcg_total_before": sum(all_vols_before.values()),
        "pcg_total_after": sum(all_vols_after.values()),
        "pcg_delta_total": sum(all_vols_after.values()) - sum(all_vols_before.values()),
        "pcg_affected": pcg_deltas,
        "untouched_drifts": untouched_drifts,
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    }


def save_dirty_batch(batch_size=20):
    dirty = list(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()) + list(
        unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()
    )
    batch = dirty[:batch_size]
    if not batch:
        return {"saved": 0, "ok": True, "dirty_remaining": 0}
    ok = unreal.EditorLoadingAndSavingUtils.save_packages(batch, False)
    rm = len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages())
    rc = len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages())
    return {"saved": len(batch), "ok": bool(ok), "dirty_remaining": rm + rc, "dirty_m": rm, "dirty_c": rc}


if __name__ == "__main__":
    result = main()
