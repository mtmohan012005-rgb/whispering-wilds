"""Stage 5G Checkpoint 5: Populate Shevaroy Hills / Yercaud settlements, viewpoints,
bilingual REAL/FICTIONAL POIs (BP_WorldPOIMarker), documented wildlife habitat zones
(BP_WildlifeHabitatZone, NO AI spawned), NavMeshBoundsVolumes, AmbientSound emitters,
and PCGClearZone pads.
"""
import unreal

JVD_MESH = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
JVD_AUDIO = "/Game/TheWhisperingWilds/World/JavadiHills/Audio"
KAL_MESH = "/Game/TheWhisperingWilds/World/KalrayanHills/Meshes"
KHL_MESH = "/Game/TheWhisperingWilds/World/KolliHills/Meshes"
PCM_MESH = "/Game/TheWhisperingWilds/World/Pachaimalai/Meshes"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
DATA_UE = "/Game/TheWhisperingWilds/World/Data"
DL_UE = "/Game/TheWhisperingWilds/World/DataLayers"

NEW_DL_NAMES = ["DL_SHV_Settlements", "DL_SHV_POIs", "DL_SHV_WildlifeHabitats"]

CLEAN_PREFIXES = (
    "Set_SHV_",
    "ClearZone_SHV_",
    "NavMesh_SHV_",
    "Lantern_SHV_",
    "POI_SHV_",
    "HAB_SHV_",
    "Amb_SHV_",
)


def _region_dl_for_xy(x, y):
    if y > 350000.0:
        return "DL_SHV_GhatApproach"
    if x < -250000.0:
        return "DL_SHV_KaradiyurEscarpment"
    if y < -180000.0:
        return "DL_SHV_ServarayanCrest"
    return "DL_SHV_YercaudPlateau"


def _register_dls(dle, eal):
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


def _trace_z(world, x, y, fallback=136000.0):
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(x, y, 240000.0),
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


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_ShevaroyHills", f"Open L_TN_ShevaroyHills first: {world}"
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary

    descs = wpb.get_actor_descs()
    guids = [d.guid for d in descs if any(k in str(d.label) for k in ("Landscape", "PlayerStart", "Set_SHV_", "POI_SHV_", "HAB_SHV_", "NavMesh_SHV_", "ClearZone_SHV_", "Lantern_SHV_", "Amb_SHV_"))]
    if guids:
        wpb.load_actors(guids)

    dl_map = _register_dls(dle, eal)

    removed = 0
    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith(CLEAN_PREFIXES):
            eas.destroy_actor(a)
            removed += 1

    sm_cube = eal.load_asset("/Engine/BasicShapes/Cube")

    def spawn_clear_zone(label, x, y, sx_cm, sy_cm, sz_cm=4200.0):
        z = _trace_z(world, x, y)
        act = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
        act.set_actor_label(label)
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
        smc.set_cast_shadow(False)
        if no_col:
            smc.set_collision_profile_name("NoCollision")
            smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
            smc.set_editor_property("generate_overlap_events", False)
        _tag_dls(dle, dl_map, a, ["DL_RoadsSettlements", "DL_SHV_Settlements", _region_dl_for_xy(x, y)])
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
        _tag_dls(dle, dl_map, pl, ["DL_RoadsSettlements", "DL_SHV_Settlements", _region_dl_for_xy(x, y)])

    jvd_house = eal.load_asset(f"{JVD_MESH}/SM_JVD_HillHouse_A")
    jvd_market = eal.load_asset(f"{JVD_MESH}/SM_JVD_MarketShelter_A")
    jvd_grain = eal.load_asset(f"{JVD_MESH}/SM_JVD_GrainStore_A")
    jvd_hall = eal.load_asset(f"{JVD_MESH}/SM_JVD_PublicHall_A")
    jvd_fence = eal.load_asset(f"{JVD_MESH}/SM_JVD_FenceCourtyard_A")
    jvd_view = eal.load_asset(f"{JVD_MESH}/SM_JVD_ViewpointShelter_A")
    jvd_sign = eal.load_asset(f"{JVD_MESH}/SM_JVD_Signboard_A")
    kal_hut = eal.load_asset(f"{KAL_MESH}/SM_KAL_MalayaliHut_A")
    khl_home = eal.load_asset(f"{KHL_MESH}/SM_KHL_HillHome_A")
    khl_shandy = eal.load_asset(f"{KHL_MESH}/SM_KHL_MarketShandy")
    khl_shrine = eal.load_asset(f"{KHL_MESH}/SM_KHL_VillageShrine")
    khl_coffee = eal.load_asset(f"{KHL_MESH}/SM_KHL_CoffeeBush_A")
    pcm_hut = eal.load_asset(f"{PCM_MESH}/SM_PCM_MalayaliHut_A")
    pcm_pav = eal.load_asset(f"{PCM_MESH}/SM_PCM_EcoPavilion")
    anm_station = eal.load_asset(f"{ANM_MESH}/SM_ANM_TimberStation")
    wg_cottage = eal.load_asset(f"{WG_MESH}/SM_WG_HamletCottage")
    wg_tower = eal.load_asset(f"{WG_MESH}/SM_WG_WatchTower")
    wg_cairn = eal.load_asset(f"{WG_MESH}/SM_WG_CairnStones")
    wg_mile = eal.load_asset(f"{WG_MESH}/SM_WG_MilestonePost")

    # A. Yercaud Town Hub (REAL OSM node/245598638)
    yx, yy = -135785.0, 108281.0
    spawn_clear_zone("ClearZone_SHV_Set_Yercaud", yx, yy, 6800.0, 6200.0)
    ps = next((a for a in eas.get_all_level_actors() if "PlayerStart" in a.get_class().get_name()), None)
    if ps:
        ps.set_actor_location(unreal.Vector(yx + 160.0, yy + 160.0, _trace_z(world, yx + 160.0, yy + 160.0) + 125.0), False, False)
        ps.set_editor_property("is_spatially_loaded", False)
    spawn_sm("Set_SHV_YCD_PublicHall", jvd_hall, yx - 1600, yy - 1200, yaw=20.0)
    spawn_sm("Set_SHV_YCD_Market0", khl_shandy, yx + 1300, yy - 900, yaw=-140.0)
    spawn_sm("Set_SHV_YCD_Market1", jvd_market, yx + 1850, yy + 450, yaw=-90.0)
    spawn_sm("Set_SHV_YCD_House0", jvd_house, yx - 1750, yy + 1000, yaw=-35.0)
    spawn_sm("Set_SHV_YCD_House1", khl_home, yx - 450, yy + 1800, yaw=-90.0)
    spawn_sm("Set_SHV_YCD_Pavilion", pcm_pav, yx + 1050, yy + 1500, yaw=135.0)
    spawn_sm("Set_SHV_YCD_Fence0", jvd_fence, yx - 2100, yy - 350, yaw=90.0, no_col=True)
    spawn_sm("Set_SHV_YCD_Sign", jvd_sign, yx + 650, yy - 1400, yaw=-30.0, no_col=True)
    spawn_sm("Set_SHV_YCD_Mile", wg_mile, yx + 380, yy + 550, yaw=0.0, no_col=True)
    spawn_lantern("Lantern_SHV_YCD_Hall", yx - 1400, yy - 950)
    spawn_lantern("Lantern_SHV_YCD_Market", yx + 1250, yy - 800)

    # B. Servarayan Temple Crest Approach (REAL OSM cave/attraction 354952659 — stylized shrine)
    sx, sy = -43406.0, -214055.0
    spawn_clear_zone("ClearZone_SHV_Set_Servarayan", sx, sy, 4800.0, 4600.0)
    spawn_sm("Set_SHV_SRV_Shrine", khl_shrine, sx, sy, yaw=180.0)
    spawn_sm("Set_SHV_SRV_Shelter", jvd_view, sx + 1050, sy + 600, yaw=-135.0)
    spawn_sm("Set_SHV_SRV_Cairn", wg_cairn, sx - 650, sy + 420, yaw=20.0, no_col=True)
    spawn_sm("Set_SHV_SRV_Sign", jvd_sign, sx + 550, sy - 650, yaw=0.0, no_col=True)
    spawn_lantern("Lantern_SHV_SRV_Shrine", sx, sy + 200)

    # C. Salem View / Lady's Seat Ridge (REAL OSM 354952675)
    lvx, lvy = -148913.0, 345755.0
    spawn_clear_zone("ClearZone_SHV_Set_SalemView", lvx, lvy, 3800.0, 3800.0)
    spawn_sm("Set_SHV_SLV_Shelter", jvd_view, lvx, lvy, yaw=180.0)
    spawn_sm("Set_SHV_SLV_Sign", jvd_sign, lvx + 450, lvy - 300, yaw=-45.0, no_col=True)
    spawn_lantern("Lantern_SHV_SLV", lvx, lvy, z_off=285.0, intensity=180.0)

    # D. Manjakuttai Viewpoint (REAL OSM 354952671)
    mx, my = 162190.0, -130882.0
    spawn_clear_zone("ClearZone_SHV_Set_Manjakuttai", mx, my, 3800.0, 3800.0)
    spawn_sm("Set_SHV_MJK_Shelter", jvd_view, mx, my, yaw=-60.0)
    spawn_sm("Set_SHV_MJK_Sign", jvd_sign, mx - 420, my + 260, yaw=30.0, no_col=True)

    # E. Karadiyur Viewpoint (REAL OSM 4229410394)
    krx, kry = -328528.0, -484758.0
    spawn_clear_zone("ClearZone_SHV_Set_Karadiyur", krx, kry, 3800.0, 3800.0)
    spawn_sm("Set_SHV_KRD_Shelter", jvd_view, krx, kry, yaw=140.0)
    spawn_sm("Set_SHV_KRD_Cairn", wg_cairn, krx + 520, kry + 340, yaw=10.0, no_col=True)

    # F. Kuppanur Foothill Village (REAL OSM 10153875436)
    kpx, kpy = 703107.0, 577392.0
    spawn_clear_zone("ClearZone_SHV_Set_Kuppanur", kpx, kpy, 5600.0, 5200.0)
    spawn_sm("Set_SHV_KPN_Hall", jvd_hall, kpx - 1350, kpy - 900, yaw=15.0)
    spawn_sm("Set_SHV_KPN_House0", jvd_house, kpx + 1250, kpy - 650, yaw=-135.0)
    spawn_sm("Set_SHV_KPN_House1", wg_cottage, kpx - 1150, kpy + 1050, yaw=40.0)
    spawn_sm("Set_SHV_KPN_Grain", jvd_grain, kpx + 1350, kpy + 1150, yaw=180.0)
    spawn_sm("Set_SHV_KPN_Sign", jvd_sign, kpx + 150, kpy - 1400, yaw=0.0, no_col=True)
    spawn_lantern("Lantern_SHV_KPN", kpx, kpy)

    # G. Danishpet NW Village (REAL OSM 1114856469)
    dpx, dpy = -895776.0, -699688.0
    spawn_clear_zone("ClearZone_SHV_Set_Danishpet", dpx, dpy, 5200.0, 4800.0)
    spawn_sm("Set_SHV_DNP_Station", anm_station, dpx - 950, dpy - 550, yaw=30.0)
    spawn_sm("Set_SHV_DNP_House0", pcm_hut, dpx + 1100, dpy + 650, yaw=-150.0)
    spawn_sm("Set_SHV_DNP_House1", kal_hut, dpx - 1050, dpy + 1050, yaw=60.0)
    spawn_sm("Set_SHV_DNP_Sign", jvd_sign, dpx + 100, dpy - 1200, yaw=-15.0, no_col=True)

    # H. Fictional Coffee Estate Farmstead & Ranger Outpost (clearly labelled FICTIONAL)
    fx, fy = 120000.0, 210000.0
    spawn_clear_zone("ClearZone_SHV_Set_CoffeeEstate", fx, fy, 4600.0, 4200.0)
    spawn_sm("Set_SHV_COF_Grain", jvd_grain, fx - 900, fy - 700, yaw=15.0)
    spawn_sm("Set_SHV_COF_Hut", pcm_hut, fx + 950, fy + 550, yaw=-155.0)
    spawn_sm("Set_SHV_COF_Bush0", khl_coffee, fx + 150, fy - 1100, yaw=20.0, z_bias=0.0, no_col=True)
    spawn_sm("Set_SHV_COF_Bush1", khl_coffee, fx - 450, fy - 1050, yaw=80.0, z_bias=0.0, no_col=True)

    ox, oy = -390000.0, 80000.0
    spawn_clear_zone("ClearZone_SHV_Set_RangerOutpost", ox, oy, 3600.0, 3600.0)
    spawn_sm("Set_SHV_RNG_Tower", wg_tower, ox, oy, yaw=-110.0)
    spawn_sm("Set_SHV_RNG_Shelter", jvd_view, ox + 900, oy + 400, yaw=150.0)

    # 7 Regional NavMeshBoundsVolumes
    nav_defs = [
        ("NavMesh_SHV_Yercaud",    yx, yy, 24000.0, 22000.0),
        ("NavMesh_SHV_Servarayan", sx, sy, 16000.0, 16000.0),
        ("NavMesh_SHV_SalemView",  lvx, lvy, 14000.0, 14000.0),
        ("NavMesh_SHV_Manjakuttai", mx, my, 14000.0, 14000.0),
        ("NavMesh_SHV_Karadiyur",  krx, kry, 14000.0, 14000.0),
        ("NavMesh_SHV_Kuppanur",   kpx, kpy, 18000.0, 18000.0),
        ("NavMesh_SHV_Danishpet",  dpx, dpy, 16000.0, 16000.0),
    ]
    for nlbl, nx, ny, nsx, nsy in nav_defs:
        nz = _trace_z(world, nx, ny)
        nav = eas.spawn_actor_from_class(unreal.NavMeshBoundsVolume, unreal.Vector(nx, ny, nz))
        nav.set_actor_label(nlbl)
        nav.set_actor_scale3d(unreal.Vector(nsx / 200.0, nsy / 200.0, 7000.0 / 200.0))
        nav.set_editor_property("is_spatially_loaded", False)
        _tag_dls(dle, dl_map, nav, ["DL_Navigation", _region_dl_for_xy(nx, ny)])

    # 14 Bilingual POIs (REAL vs FICTIONAL strictly separated!)
    poi_cls = eal.load_asset(f"{DATA_UE}/BP_WorldPOIMarker").generated_class()
    poi_defs = [
        ("POI_SHV_Yercaud",        yx, yy,                "Yercaud Town [REAL]",                   "ஏற்காடு நகரம் (உண்மை இடம்)",             "Village",         True,  True,  "Verified OSM node/245598638; Shevaroy hill-station hub (stylized layout)"),
        ("POI_SHV_YercaudLake",   -120891.5, 129126.5,    "Yercaud Lake (Emerald Lake) [REAL]",    "ஏற்காடு ஏரி (உண்மை இடம்)",               "Lake",            True,  True,  "Verified OSM rel/3458277"),
        ("POI_SHV_KiliyurFalls",  -249667.7,  48693.5,    "Kiliyur Falls [REAL]",                  "கிளியூர் அருவி (உண்மை இடம்)",              "Waterfall",       True,  False, "Verified OSM node/6881503985"),
        ("POI_SHV_Servarayan",     sx, sy,                "Servarayan Temple / Cave [REAL]",       "சேர்வராயன் கோவில் / குகை (உண்மை)",         "TempleLandmark",  True,  False, "Verified OSM node/354952659 (stylized shrine marker)"),
        ("POI_SHV_SalemView",      lvx, lvy,              "Salem View / Lady's Seat Ridge [REAL]", "சேலம் காட்சி முனை (உண்மை இடம்)",          "Viewpoint",       True,  False, "Verified OSM node/354952675"),
        ("POI_SHV_Manjakuttai",    mx, my,                "Manjakuttai Viewpoint [REAL]",          "மஞ்சக்குட்டை காட்சி முனை (உண்மை)",         "Viewpoint",       True,  False, "Verified OSM node/354952671"),
        ("POI_SHV_Karadiyur",      krx, kry,              "Karadiyur Viewpoint [REAL]",            "கரடியூர் காட்சி முனை (உண்மை)",            "Viewpoint",       True,  False, "Verified OSM node/4229410394"),
        ("POI_SHV_MontfortLake",  -136563.6, 270232.6,    "Montfort Lake [REAL]",                  "மாண்ட்போர்ட் ஏரி (உண்மை)",                 "Lake",            True,  False, "Verified OSM way/1290397484"),
        ("POI_SHV_ValasaiyurLake", 346033.4, 831873.3,    "Valasaiyur Lake [REAL]",                "வலசையூர் ஏரி (உண்மை)",                    "Lake",            True,  False, "Verified OSM way/1109082010"),
        ("POI_SHV_Kuppanur",       kpx, kpy,              "Kuppanur Village [REAL]",               "குப்பனூர் கிராமம் (உண்மை இடம்)",           "Village",         True,  False, "Verified OSM node/10153875436"),
        ("POI_SHV_Danishpet",      dpx, dpy,              "Danishpet Foothill Village [REAL]",     "டேனிஷ்பேட்டை (உண்மை இடம்)",               "Village",         True,  False, "Verified OSM node/1114856469"),
        ("POI_SHV_Vedapatti",     -20623.6, 941526.6,     "Vedapatti Village [REAL]",              "வேடப்பட்டி (உண்மை இடம்)",                 "Village",         True,  False, "Verified OSM node/11402487083"),
        ("POI_SHV_CoffeeEstate",   fx, fy,                "Yercaud Coffee Estate [FICTIONAL]",     "ஏற்காடு காபி தோட்டம் [கற்பனை]",            "AgriculturalSite",False, False, "Fictional shade-grown coffee & granary farmstead on Yercaud plateau"),
        ("POI_SHV_RangerOutpost",  ox, oy,                "Kiliyur Ridge Lookout [FICTIONAL]",     "கிளியூர் கண்காணிப்பு கோபுரம் [கற்பனை]",     "ForestLocation",  False, False, "Fictional ranger lookout tower above Kiliyur escarpment"),
    ]
    for pid, x, y, dn_s, ta_s, cat, is_real, is_disc, notes in poi_defs:
        gz = _trace_z(world, x, y)
        a = eas.spawn_actor_from_class(poi_cls, unreal.Vector(x, y, gz + 120.0))
        a.set_actor_label(pid)
        a.set_editor_property("MarkerId", pid)
        a.set_editor_property("DisplayName", dn_s)
        a.set_editor_property("TamilName", ta_s)
        a.set_editor_property("Category", cat)
        a.set_editor_property("RegionId", "TN_SHEVAROY")
        a.set_editor_property("ElevationMeters", round(gz / 100.0, 1))
        a.set_editor_property("bIsRealGeography", is_real)
        a.set_editor_property("bDiscoveredByDefault", is_disc)
        a.set_editor_property("Notes", notes)
        a.set_editor_property("is_spatially_loaded", True)
        a.tags = [unreal.Name("REAL_POI" if is_real else "FICTIONAL_POI")]
        _tag_dls(dle, dl_map, a, ["DL_RoadsSettlements", "DL_SHV_POIs", _region_dl_for_xy(x, y)])

    # 7 Wildlife Habitat Zones (NO AI spawned, NoCollision)
    hab_cls = eal.load_asset(f"{DATA_UE}/BP_WildlifeHabitatZone").generated_class()
    hab_defs = [
        ("HAB_SHV_IndianGaur",        -180000.0, -340000.0, "Indian Gaur",                      "காட்டெருமை",                "ServarayanSholaGrassland",  38000.0, "Crepuscular"),
        ("HAB_SHV_SpottedDeer",        260000.0, -180000.0, "Spotted Deer (Chital)",            "புள்ளிமான்",                "ManjakuttaiCoffeeEdge",     34000.0, "DawnDusk"),
        ("HAB_SHV_SambarDeer",        -320000.0,   40000.0, "Sambar Deer",                      "கடமான்",                    "KilliyurMoistDeciduous",    36000.0, "DawnDusk"),
        ("HAB_SHV_MalabarGiantSquirrel", 440000.0, 60000.0, "Malabar Giant Squirrel (Regional)","மலை அணில்",                 "EastSlopeCanopy",           30000.0, "Diurnal"),
        ("HAB_SHV_WildBoar",           520000.0,  420000.0, "Wild Boar",                        "காட்டுப் பன்றி",             "GhatApproachDeciduous",     32000.0, "Nocturnal"),
        ("HAB_SHV_BonnetMacaque",      -148913.0, 345755.0, "Bonnet Macaque",                   "குல்லாய் குரங்கு",            "SalemViewEscarpment",       28000.0, "Diurnal"),
        ("HAB_SHV_NativeHillBirds",    160000.0,  160000.0, "Nilgiri/Eastern Ghats Hill Birds", "மலைப் பறவைகள்",              "YercaudCoffeeCanopy",       40000.0, "Diurnal"),
    ]
    for hid, x, y, sp_s, ta_s, biome, rad, cyc in hab_defs:
        gz = _trace_z(world, x, y)
        a = eas.spawn_actor_from_class(hab_cls, unreal.Vector(x, y, gz + 80.0))
        a.set_actor_label(hid)
        a.set_editor_property("HabitatId", hid)
        a.set_editor_property("SpeciesName", sp_s)
        a.set_editor_property("TamilSpeciesName", ta_s)
        a.set_editor_property("RegionId", "TN_SHEVAROY")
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
        _tag_dls(dle, dl_map, a, ["DL_Vegetation", "DL_SHV_WildlifeHabitats", _region_dl_for_xy(x, y)])

    # 4 Spatial AmbientSound Emitters (reusing Javadi SoundWaves)
    sw_village = eal.load_asset(f"{JVD_AUDIO}/Amb_JVD_VillageAmbience")
    sw_birds = eal.load_asset(f"{JVD_AUDIO}/Amb_JVD_DryForestBirds")
    sw_mead = eal.load_asset(f"{JVD_AUDIO}/Amb_JVD_AgriMeadow")
    for albl, ax, ay, snd, vol in [
        ("Amb_SHV_YercaudVillage", yx, yy, sw_village, 0.35),
        ("Amb_SHV_ServarayanBirds", sx, sy, sw_birds, 0.30),
        ("Amb_SHV_KuppanurMeadow", kpx, kpy, sw_mead, 0.28),
        ("Amb_SHV_KilliyurForest", -320000.0, 40000.0, sw_birds, 0.32),
    ]:
        if snd:
            az = _trace_z(world, ax, ay) + 180.0
            asnd = eas.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(ax, ay, az))
            asnd.set_actor_label(albl)
            asnd.set_editor_property("is_spatially_loaded", True)
            ac = asnd.get_component_by_class(unreal.AudioComponent)
            ac.set_editor_property("sound", snd)
            ac.set_volume_multiplier(vol)
            _tag_dls(dle, dl_map, asnd, ["DL_Audio", _region_dl_for_xy(ax, ay)])

    return {
        "removed": removed,
        "pois": len(poi_defs),
        "habitats": len(hab_defs),
        "nav_volumes": len(nav_defs),
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
    }


result = main()
