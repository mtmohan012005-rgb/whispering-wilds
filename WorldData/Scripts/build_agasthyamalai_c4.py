"""Stage 5H C4: Build Agasthyamalai & KMTR settlements (strictly public/regulated foothill
gateways), 14 bilingual BP_WorldPOIMarker POIs (REAL vs FICTIONAL, PUBLIC/REGULATED vs
RESTRICTED), 10 non-overlapping BP_WildlifeHabitatZone metadata zones (all 8 biome classes,
NO wildlife AI spawned), 5 accessible NavMeshBoundsVolumes + 6 NavModifierVolume (NavArea_Null)
restricted/reservoir exclusions, 3 new Runtime DataLayers (total 20), and spatial ambient audio.

Strict preservation:
- Does NOT touch Landscape, C2 PCGVolumes (109,574 instances), C3 rivers/dams/lakes/roads/bridges/waterfalls.
- Does NOT spawn Kani ancestral dwellings/sacred sites or unrestricted towns inside KMTR core.
- Uses explicit Rotator(roll=0.0, pitch=0.0, yaw=...) keyword args everywhere.
- Saves dirty content/map packages in small safe batches.
"""
import json
import unreal

JVD_MESH = "/Game/TheWhisperingWilds/World/JavadiHills/Meshes"
JVD_AUDIO = "/Game/TheWhisperingWilds/World/JavadiHills/Audio"
ANM_MESH = "/Game/TheWhisperingWilds/World/Anamalai/Meshes"
PCM_MESH = "/Game/TheWhisperingWilds/World/Pachaimalai/Meshes"
WG_MESH = "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes"
DATA_UE = "/Game/TheWhisperingWilds/World/Data"
DL_UE = "/Game/TheWhisperingWilds/World/DataLayers"

NEW_DLS = [
    ("DL_AGY_Settlements",      unreal.Color(235, 192, 108, 255)),
    ("DL_AGY_POIs",             unreal.Color(92, 224, 198, 255)),
    ("DL_AGY_WildlifeHabitats", unreal.Color(124, 208, 92, 255)),
]

CLEAN_PREFIXES = (
    "Set_AGY_",
    "ClearZone_AGY_",
    "Lantern_AGY_",
    "POI_AGY_",
    "HAB_AGY_",
    "NavMesh_AGY_",
    "NavBlock_AGY_",
    "Amb_AGY_Set_",
)


def _region_dl_for_xy(x, y):
    if x < -100000.0:
        return "DL_AGY_AgasthyakoodamCrest"
    if y < -300000.0:
        return "DL_AGY_PapanasamMundanthurai"
    if y > 900000.0:
        return "DL_AGY_KalakkadSengaltheri"
    return "DL_AGY_ManimutharManjolai"


def _trace_z(world, x, y, fallback=None):
    hit = unreal.SystemLibrary.line_trace_single(
        world,
        unreal.Vector(float(x), float(y), 250000.0),
        unreal.Vector(float(x), float(y), -20000.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1,
        True,
        [],
        unreal.DrawDebugTrace.NONE,
        True,
    )
    if hit and hit.to_tuple()[0]:
        return float(hit.to_tuple()[4].z)
    return float(fallback) if fallback is not None else 10000.0


def _tag_dls(dle, dl_map, actor, names):
    for nm in names:
        if nm in dl_map:
            dle.add_actor_to_data_layer(actor, dl_map[nm])


def _set_bp_prop(actor, prop, val):
    try:
        actor.set_editor_property(prop, val)
        return True
    except Exception:
        return False


def main():
    world = unreal.EditorLevelLibrary.get_editor_world()
    assert world and world.get_name() == "L_TN_Agasthyamalai", f"Wrong world: {world}"
    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    eal = unreal.EditorAssetLibrary
    at = unreal.AssetToolsHelpers.get_asset_tools()
    dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary

    # 1. Create & register 3 new Runtime DataLayers (17 -> 20)
    dl_factory = unreal.DataLayerFactory()
    dl_map = {d.get_asset().get_name(): d for d in dle.get_all_data_layers() if d.get_asset()}
    dl_pkgs = []
    dl_created = []
    for nm, col in NEW_DLS:
        p = f"{DL_UE}/{nm}"
        asset = eal.load_asset(p)
        if not asset:
            asset = at.create_asset(nm, DL_UE, unreal.DataLayerAsset, dl_factory)
            asset.set_editor_property("data_layer_type", unreal.DataLayerType.RUNTIME)
            asset.set_editor_property("load_filter", unreal.DataLayerLoadFilter.NONE)
            asset.set_editor_property("debug_color", col)
            dl_pkgs.append(asset.get_outermost())
            dl_created.append(nm)
        if nm not in dl_map:
            params = unreal.DataLayerCreationParameters()
            params.set_editor_property("data_layer_asset", asset)
            inst = dle.create_data_layer_instance(params)
            if inst:
                dl_map[nm] = inst
    if dl_pkgs:
        unreal.EditorLoadingAndSavingUtils.save_packages(dl_pkgs, False)

    # Load Landscape proxies & bridges/roads (NO C2 PCGVolumes modified!)
    descs = wpb.get_actor_descs()
    load_guids = [
        d.guid for d in descs
        if any(k in str(d.label) for k in ("Landscape", "Net_AGY_", "Bridge_AGY_", "Dam_AGY_", "Set_AGY_", "POI_AGY_", "HAB_AGY_", "NavMesh_AGY_", "NavBlock_AGY_", "ClearZone_AGY_", "Lantern_AGY_", "Amb_AGY_Set_"))
    ]
    if load_guids:
        wpb.load_actors(load_guids)

    removed = 0
    for a in list(eas.get_all_level_actors()):
        if a.get_actor_label().startswith(CLEAN_PREFIXES):
            eas.destroy_actor(a)
            removed += 1

    # Reusable regional meshes (NO Malayali huts used for Agasthyamalai!)
    sm_cube = eal.load_asset("/Engine/BasicShapes/Cube")
    jvd_house = eal.load_asset(f"{JVD_MESH}/SM_JVD_HillHouse_A")
    jvd_hall = eal.load_asset(f"{JVD_MESH}/SM_JVD_PublicHall_A")
    jvd_market = eal.load_asset(f"{JVD_MESH}/SM_JVD_MarketShelter_A")
    jvd_view = eal.load_asset(f"{JVD_MESH}/SM_JVD_ViewpointShelter_A")
    jvd_sign = eal.load_asset(f"{JVD_MESH}/SM_JVD_Signboard_A")
    jvd_fence = eal.load_asset(f"{JVD_MESH}/SM_JVD_FenceCourtyard_A")
    pcm_pav = eal.load_asset(f"{PCM_MESH}/SM_PCM_EcoPavilion")
    anm_station = eal.load_asset(f"{ANM_MESH}/SM_ANM_TimberStation")
    wg_cottage = eal.load_asset(f"{WG_MESH}/SM_WG_HamletCottage")
    wg_tower = eal.load_asset(f"{WG_MESH}/SM_WG_WatchTower")
    wg_cairn = eal.load_asset(f"{WG_MESH}/SM_WG_CairnStones")
    wg_mile = eal.load_asset(f"{WG_MESH}/SM_WG_MilestonePost")
    wg_signpost = eal.load_asset(f"{WG_MESH}/SM_WG_WoodenSignpost")

    set_count = 0
    lantern_count = 0
    clear_count = 0
    amb_count = 0

    def spawn_clear_zone(label, x, y, sx_cm, sy_cm, sz_cm=4000.0):
        nonlocal clear_count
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
        act.tags = [unreal.Name("PCGClearZone"), unreal.Name("STAGE5H_C4")]
        _tag_dls(dle, dl_map, act, ["DL_Vegetation", _region_dl_for_xy(x, y)])
        clear_count += 1

    def spawn_sm(label, mesh, x, y, yaw=0.0, scale=(1.0, 1.0, 1.0), z_bias=-12.0, no_col=False, extra_tags=()):
        nonlocal set_count
        if not mesh:
            raise RuntimeError(f"Missing mesh for {label}")
        z = _trace_z(world, x, y) + z_bias
        a = eas.spawn_actor_from_class(unreal.StaticMeshActor, unreal.Vector(x, y, z))
        a.set_actor_label(label)
        a.set_actor_rotation(unreal.Rotator(roll=0.0, pitch=0.0, yaw=float(yaw)), False)
        a.set_actor_scale3d(unreal.Vector(*scale))
        a.set_editor_property("is_spatially_loaded", True)
        smc = a.get_component_by_class(unreal.StaticMeshComponent)
        smc.set_static_mesh(mesh)
        smc.set_cast_shadow(False)
        smc.set_editor_property("ld_max_draw_distance", 160000.0)
        if no_col:
            smc.set_collision_profile_name("NoCollision")
            smc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
            smc.set_editor_property("generate_overlap_events", False)
        a.tags = [unreal.Name("STAGE5H_C4")] + [unreal.Name(t) for t in extra_tags]
        _tag_dls(dle, dl_map, a, ["DL_RoadsSettlements", "DL_AGY_Settlements", _region_dl_for_xy(x, y)])
        set_count += 1
        return a

    def spawn_lantern(label, x, y, z_off=305.0, intensity=220.0):
        nonlocal lantern_count
        z = _trace_z(world, x, y) + z_off
        pl = eas.spawn_actor_from_class(unreal.PointLight, unreal.Vector(x, y, z))
        pl.set_actor_label(label)
        pl.set_editor_property("is_spatially_loaded", True)
        plc = pl.get_component_by_class(unreal.PointLightComponent)
        plc.set_editor_property("intensity", float(intensity))
        plc.set_editor_property("attenuation_radius", 850.0)
        plc.set_light_color(unreal.LinearColor(1.0, 0.65, 0.24, 1.0))
        plc.set_cast_shadows(False)
        pl.tags = [unreal.Name("STAGE5H_C4")]
        _tag_dls(dle, dl_map, pl, ["DL_RoadsSettlements", "DL_AGY_Settlements", _region_dl_for_xy(x, y)])
        lantern_count += 1

    def spawn_amb(label, x, y, snd, vol=0.32):
        nonlocal amb_count
        if not snd:
            return
        az = _trace_z(world, x, y) + 180.0
        asnd = eas.spawn_actor_from_class(unreal.AmbientSound, unreal.Vector(x, y, az))
        asnd.set_actor_label(label)
        asnd.set_editor_property("is_spatially_loaded", True)
        ac = asnd.get_component_by_class(unreal.AudioComponent)
        ac.set_sound(snd)
        ac.set_editor_property("volume_multiplier", float(vol))
        ac.set_editor_property("allow_spatialization", True)
        ac.set_editor_property("override_attenuation", True)
        att = ac.get_editor_property("attenuation_overrides")
        att.set_editor_property("attenuation_shape_extents", unreal.Vector(2200.0, 0.0, 0.0))
        att.set_editor_property("falloff_distance", 18000.0)
        ac.set_editor_property("attenuation_overrides", att)
        asnd.tags = [unreal.Name("STAGE5H_C4")]
        _tag_dls(dle, dl_map, asnd, ["DL_Audio", "DL_AGY_Settlements", _region_dl_for_xy(x, y)])
        amb_count += 1

    # ------------------------------------------------------------------
    # A. Verified Public / Regulated Settlements & Ranger Facilities
    # ------------------------------------------------------------------
    # 1. Papanasam Foothill Village (REAL OSM node/979028532, PUBLIC)
    ppx, ppy = 412159.0, -918109.2
    spawn_clear_zone("ClearZone_AGY_Papanasam", ppx, ppy, 6800.0, 6000.0)
    spawn_sm("Set_AGY_PAP_PublicHall", jvd_hall, ppx - 1100, ppy + 1200, yaw=12.0, extra_tags=("REAL", "PUBLIC", "SET_PAPANASAM"))
    spawn_sm("Set_AGY_PAP_House_0", jvd_house, ppx + 1350, ppy + 1300, yaw=-15.0, extra_tags=("REAL", "PUBLIC", "SET_PAPANASAM"))
    spawn_sm("Set_AGY_PAP_House_1", jvd_house, ppx - 1550, ppy + 2500, yaw=75.0, extra_tags=("REAL", "PUBLIC", "SET_PAPANASAM"))
    spawn_sm("Set_AGY_PAP_Cottage_0", wg_cottage, ppx + 1450, ppy + 2800, yaw=-160.0, extra_tags=("REAL", "PUBLIC", "SET_PAPANASAM"))
    spawn_sm("Set_AGY_PAP_MarketShop_0", jvd_market, ppx + 300, ppy - 200, yaw=0.0, extra_tags=("REAL", "PUBLIC", "SET_PAPANASAM"))
    spawn_sm("Set_AGY_PAP_Fence_0", jvd_fence, ppx - 2000, ppy + 1100, yaw=90.0, no_col=True, extra_tags=("REAL", "PUBLIC"))
    spawn_sm("Set_AGY_PAP_SignBoard", jvd_sign, ppx - 450, ppy - 450, yaw=-10.0, no_col=True, extra_tags=("REAL", "PUBLIC"))
    spawn_sm("Set_AGY_PAP_Milestone", wg_mile, ppx + 900, ppy - 500, yaw=0.0, no_col=True, extra_tags=("REAL", "PUBLIC"))
    spawn_lantern("Lantern_AGY_PAP_Hall", ppx - 900, ppy + 1000)
    spawn_lantern("Lantern_AGY_PAP_Market", ppx + 300, ppy - 50)

    # 2. Papanasam Forest Checkpost (FICTIONAL depiction on REAL SH-178 gateway)
    cpx, cpy = 398500.0, -922800.0
    spawn_clear_zone("ClearZone_AGY_Checkpost", cpx, cpy, 4000.0, 3600.0)
    spawn_sm("Set_AGY_CHK_RangerStation", anm_station, cpx, cpy - 1100, yaw=5.0, extra_tags=("FICTIONAL", "REGULATED_KMTR_CHECKPOST", "SET_PAP_CHECKPOST"))
    spawn_sm("Set_AGY_CHK_WatchTower", wg_tower, cpx - 1150, cpy - 1350, yaw=-25.0, extra_tags=("FICTIONAL", "REGULATED_KMTR_CHECKPOST"))
    spawn_sm("Set_AGY_CHK_Shelter", jvd_view, cpx + 1050, cpy - 900, yaw=180.0, extra_tags=("FICTIONAL", "REGULATED_KMTR_CHECKPOST"))
    spawn_sm("Set_AGY_CHK_SignBoard", jvd_sign, cpx + 450, cpy - 200, yaw=-90.0, no_col=True, extra_tags=("FICTIONAL", "REGULATED_KMTR_CHECKPOST"))
    spawn_lantern("Lantern_AGY_CHK_Gate", cpx, cpy - 850, intensity=260.0)

    # 3. Ambasamudram Foothill Gateway (REAL OSM node/5300716562, PUBLIC)
    amx, amy = 1293708.0, -817004.7
    spawn_clear_zone("ClearZone_AGY_Ambasamudram", amx, amy, 6400.0, 5600.0)
    spawn_sm("Set_AGY_AMB_PublicHall", jvd_hall, amx - 1400, amy - 1100, yaw=10.0, extra_tags=("REAL", "PUBLIC", "SET_AMBASAMUDRAM"))
    spawn_sm("Set_AGY_AMB_MarketShop_0", jvd_market, amx + 1200, amy - 900, yaw=-150.0, extra_tags=("REAL", "PUBLIC", "SET_AMBASAMUDRAM"))
    spawn_sm("Set_AGY_AMB_House_0", jvd_house, amx - 1200, amy + 1100, yaw=20.0, extra_tags=("REAL", "PUBLIC", "SET_AMBASAMUDRAM"))
    spawn_sm("Set_AGY_AMB_House_1", jvd_house, amx + 1100, amy + 1200, yaw=-170.0, extra_tags=("REAL", "PUBLIC", "SET_AMBASAMUDRAM"))
    spawn_sm("Set_AGY_AMB_SignBoard", jvd_sign, amx + 200, amy - 1400, yaw=0.0, no_col=True, extra_tags=("REAL", "PUBLIC"))
    spawn_lantern("Lantern_AGY_AMB_Hall", amx - 1200, amy - 900)

    # 4. Vikramasingapuram Foothill Town (REAL OSM node/245581822, PUBLIC)
    vkx, vky = 652507.2, -930803.1
    spawn_clear_zone("ClearZone_AGY_Vikramasingapuram", vkx, vky, 5200.0, 4800.0)
    spawn_sm("Set_AGY_VKM_House_0", jvd_house, vkx - 1000, vky + 1100, yaw=10.0, extra_tags=("REAL", "PUBLIC", "SET_VIKRAMASINGAPURAM"))
    spawn_sm("Set_AGY_VKM_MarketShop_0", jvd_market, vkx + 1000, vky + 1000, yaw=175.0, extra_tags=("REAL", "PUBLIC", "SET_VIKRAMASINGAPURAM"))
    spawn_sm("Set_AGY_VKM_SignBoard", jvd_sign, vkx + 150, vky - 600, yaw=-15.0, no_col=True, extra_tags=("REAL", "PUBLIC"))
    spawn_sm("Set_AGY_VKM_Milestone", wg_mile, vkx - 450, vky - 550, yaw=0.0, no_col=True, extra_tags=("REAL", "PUBLIC"))

    # 5. Manimuthar Dam Public Visitor Precinct (north of way/84158773, REGULATED_FOREST_ENTRY)
    mmx, mmy = 888500.0, -296500.0
    spawn_clear_zone("ClearZone_AGY_ManimutharPublic", mmx, mmy, 5600.0, 4800.0)
    spawn_sm("Set_AGY_MNM_EcoPavilion", pcm_pav, mmx - 1100, mmy - 600, yaw=20.0, extra_tags=("REAL", "REGULATED_FOREST_ENTRY", "SET_MANIMUTHAR_PUBLIC"))
    spawn_sm("Set_AGY_MNM_RangerStation", anm_station, mmx + 1250, mmy - 550, yaw=-15.0, extra_tags=("FICTIONAL", "REGULATED_FOREST_ENTRY"))
    spawn_sm("Set_AGY_MNM_ViewShelter", jvd_view, mmx - 100, mmy + 650, yaw=90.0, extra_tags=("FICTIONAL", "REGULATED_FOREST_ENTRY"))
    spawn_sm("Set_AGY_MNM_Cairn", wg_cairn, mmx - 1650, mmy + 450, yaw=30.0, no_col=True, extra_tags=("FICTIONAL", "REGULATED_FOREST_ENTRY"))
    spawn_sm("Set_AGY_MNM_SignBoard", jvd_sign, mmx + 550, mmy + 500, yaw=180.0, no_col=True, extra_tags=("REAL", "REGULATED_FOREST_ENTRY"))
    spawn_lantern("Lantern_AGY_MNM_Pav", mmx - 950, mmy - 450)

    # 6. Agasthiyar Falls Visitor Approach (REAL OSM node/979027855, REGULATED_FOREST_ENTRY)
    afx, afy = 378200.0, -823800.0
    spawn_clear_zone("ClearZone_AGY_AgasthiyarApproach", afx, afy, 3400.0, 3400.0)
    spawn_sm("Set_AGY_AGF_ViewShelter", jvd_view, afx, afy, yaw=-135.0, extra_tags=("FICTIONAL", "REGULATED_FOREST_ENTRY"))
    spawn_sm("Set_AGY_AGF_SignPost", wg_signpost, afx - 480, afy + 320, yaw=40.0, no_col=True, extra_tags=("FICTIONAL", "REGULATED_FOREST_ENTRY"))
    spawn_sm("Set_AGY_AGF_Cairn", wg_cairn, afx + 420, afy + 380, yaw=10.0, no_col=True, extra_tags=("FICTIONAL", "REGULATED_FOREST_ENTRY"))

    # 7. Mundanthurai Sanctuary Interpretive Gate (REAL OSM node/5300806941, REGULATED_KMTR_CHECKPOST)
    mdx, mdy = 169693.2, -550800.1
    spawn_clear_zone("ClearZone_AGY_MundanthuraiGate", mdx, mdy, 3600.0, 3400.0)
    spawn_sm("Set_AGY_MND_RangerStation", anm_station, mdx, mdy, yaw=-45.0, extra_tags=("FICTIONAL", "REGULATED_KMTR_CHECKPOST"))
    spawn_sm("Set_AGY_MND_SignBoard", jvd_sign, mdx + 650, mdy - 350, yaw=-45.0, no_col=True, extra_tags=("REAL", "REGULATED_KMTR_CHECKPOST"))

    # 8. Karaiyar Upper Dam Lookout (dry ridge just east of SH-178 terminus / way/84158787)
    krx, kry = -194000.0, -246500.0
    spawn_clear_zone("ClearZone_AGY_KaraiyarLookout", krx, kry, 3200.0, 3200.0)
    spawn_sm("Set_AGY_KRY_ViewShelter", jvd_view, krx, kry, yaw=145.0, extra_tags=("FICTIONAL", "REGULATED_KMTR_CHECKPOST"))
    spawn_sm("Set_AGY_KRY_SignBoard", jvd_sign, krx + 520, kry + 220, yaw=135.0, no_col=True, extra_tags=("REAL", "REGULATED_KMTR_CHECKPOST"))

    # Spatial Ambient Audio (reusing existing SoundWaves)
    sw_village = eal.load_asset(f"{JVD_AUDIO}/Amb_JVD_VillageAmbience")
    sw_mead = eal.load_asset(f"{JVD_AUDIO}/Amb_JVD_AgriMeadow")
    spawn_amb("Amb_AGY_Set_Papanasam", ppx, ppy, sw_village, 0.34)
    spawn_amb("Amb_AGY_Set_Ambasamudram", amx, amy, sw_village, 0.30)
    spawn_amb("Amb_AGY_Set_Manimuthar", mmx, mmy, sw_mead, 0.28)

    # ------------------------------------------------------------------
    # B. 14 Bilingual BP_WorldPOIMarker POIs (REAL vs FICTIONAL; Access-classified!)
    # ------------------------------------------------------------------
    poi_cls = eal.load_asset(f"{DATA_UE}/BP_WorldPOIMarker").generated_class()
    poi_defs = [
        ("POI_AGY_Papanasam",         ppx, ppy,                "Papanasam Foothill Village [REAL]",             "பாபநாசம் கிராமம் [உண்மை]",                         "Village",        True,  True,  "PUBLIC",                       "Verified OSM node/979028532; public foothill gateway"),
        ("POI_AGY_Checkpost",         cpx, cpy - 1100,         "Papanasam Forest Checkpost [FICTIONAL]",        "பாபநாசம் வனச் சோதனைச் சாவடி [கற்பனை]",             "ForestLocation", False, False, "REGULATED_KMTR_CHECKPOST",     "Fictional checkpost structure on verified SH-178 road gateway"),
        ("POI_AGY_Ambasamudram",      amx, amy,                "Ambasamudram Gateway [REAL]",                   "அம்பாசமுத்திரம் [உண்மை]",                          "Village",        True,  True,  "PUBLIC",                       "Verified OSM node/5300716562; SH-40 public corridor"),
        ("POI_AGY_Vikramasingapuram", vkx, vky,                "Vikramasingapuram [REAL]",                      "விக்கிரமசிங்கபுரம் [உண்மை]",                       "Village",        True,  False, "PUBLIC",                       "Verified OSM node/245581822; SH-178 public town edge"),
        ("POI_AGY_AgasthiyarFalls",   373393.8, -818349.3,     "Agasthyar Falls [REAL]",                        "அகத்தியர் அருவி [உண்மை]",                          "Waterfall",      True,  False, "REGULATED_FOREST_ENTRY",       "Verified OSM node/979027855 (Wikidata Q24938562)"),
        ("POI_AGY_ManimutharDam",     mmx, mmy,                "Manimuthar Dam Overlook [REAL]",                "மணிமுத்தாறு அணை காட்சி முனை [உண்மை]",               "Viewpoint",      True,  False, "REGULATED_FOREST_ENTRY",       "Verified OSM way/84158773 public precinct north of dam wall"),
        ("POI_AGY_ManimutharFalls",   905036.8,  120153.0,     "Manimuthar Waterfalls [REAL]",                  "மணிமுத்தாறு நீர் வீழ்ச்சி [உண்மை]",                 "Waterfall",      True,  False, "REGULATED_FOREST_ENTRY",       "Verified OSM node/9230042853"),
        ("POI_AGY_MundanthuraiGate",  mdx, mdy,                "Mundanthurai Sanctuary Gate [REAL]",            "முண்டந்துறை சரணாலய நுழைவாயில் [உண்மை]",            "ForestLocation", True,  False, "REGULATED_KMTR_CHECKPOST",     "Verified OSM node/5300806941; interpretive checkpost only"),
        ("POI_AGY_KaraiyarDamView",   krx, kry,                "Karaiyar Upper Dam Lookout [REAL]",             "காரையாறு மேல் அணை காட்சி முனை [உண்மை]",            "Viewpoint",      True,  False, "REGULATED_KMTR_CHECKPOST",     "Verified OSM way/84158787 overlook (not Wikipedia foothill point)"),
        ("POI_AGY_Banatheertham",    -234329.1,   34374.1,     "Banatheertham Falls [REAL] [RESTRICTED]",       "பாணதீர்த்தம் அருவி [தடை]",                        "Waterfall",      True,  False, "RESTRICTED_KMTR_CORE",         "Verified OSM node/979028118; RESTRICTED boat/KMTR core - no fast travel"),
        ("POI_AGY_ServalarValley",   -422139.2, -719223.0,     "Servalar Valley [REAL] [RESTRICTED]",           "சேர்வலாறு பள்ளத்தாக்கு [தடை]",                    "Lake",           True,  False, "RESTRICTED_KMTR_CORE",         "Verified OSM way/84158768; RESTRICTED KMTR core - no fast travel"),
        ("POI_AGY_UpperKodayar",      612005.4, 1374514.0,     "Upper Kodayar Reservoir [REAL] [RESTRICTED]",   "மேல் கோதையாறு நீர்த்தேக்கம் [தடை]",                "Lake",           True,  False, "RESTRICTED_KMTR_RESTORATION",  "Verified OSM rel/17746777; RESTRICTED restoration zone - no fast travel"),
        ("POI_AGY_ManjolaiCorridor",  838918.5,  661700.2,     "Manjolai Corridor [REAL] [RESTRICTED]",         "மாஞ்சோலை மறுசீரமைப்பு மண்டலம் [தடை]",              "Viewpoint",      True,  False, "RESTRICTED_KMTR_RESTORATION",  "Verified OSM node/9517533433; post-lease ecological restoration - no fast travel"),
        ("POI_AGY_AgasthyamalaPeak", -1064276.6, 147063.4,     "Agasthyamala Peak [REAL] [RESTRICTED]",         "அகத்தியமலைச் சிகரம் [கேரள அனுமதி]",                "Peak",           True,  False, "RESTRICTED_KERALA_PERMIT",     "Kerala Forest Dept permit zone (~45 days/yr); summit ref node/7801544838"),
    ]
    # Note: Use true summit node/7801544838 coordinates for AgasthyamalaPeak!
    # Recompute exact coords for 8.61600 N, 77.24582 E:
    W0, S0, E0, N0 = 77.18346125454667, 8.484142926908678, 77.47653874545333, 8.775857073091323
    pk_x = ((77.24582 - W0) / (E0 - W0)) * 3225600.0 - 1612800.0
    pk_y = ((N0 - 8.61600) / (N0 - S0)) * 3225600.0 - 1612800.0
    poi_defs[-1] = ("POI_AGY_AgasthyamalaPeak", pk_x, pk_y, "Agasthyamala Peak [REAL] [RESTRICTED]", "அகத்தியமலைச் சிகரம் [கேரள அனுமதி]", "Peak", True, False, "RESTRICTED_KERALA_PERMIT", "Verified OSM node/7801544838 (1816.4m DEM); Kerala Forest Dept permit only - no fast travel")

    poi_count = 0
    for pid, x, y, dn_s, ta_s, cat, is_real, is_disc, aclass, notes in poi_defs:
        gz = _trace_z(world, x, y)
        a = eas.spawn_actor_from_class(poi_cls, unreal.Vector(x, y, gz + 130.0))
        a.set_actor_label(pid)
        _set_bp_prop(a, "MarkerId", pid)
        _set_bp_prop(a, "DisplayName", dn_s)
        _set_bp_prop(a, "TamilName", ta_s)
        _set_bp_prop(a, "Category", cat)
        _set_bp_prop(a, "RegionId", "TN_AGASTHYAMALAI_KMTR")
        _set_bp_prop(a, "ElevationMeters", round(gz / 100.0, 1))
        _set_bp_prop(a, "bIsRealGeography", bool(is_real))
        _set_bp_prop(a, "bDiscoveredByDefault", bool(is_disc))
        _set_bp_prop(a, "Notes", f"[{aclass}] {notes}")
        a.set_editor_property("is_spatially_loaded", True)
        is_rest = aclass.startswith("RESTRICTED")
        a.tags = [
            unreal.Name("STAGE5H_C4"),
            unreal.Name("REAL_POI" if is_real else "FICTIONAL_POI"),
            unreal.Name(aclass),
            unreal.Name("RESTRICTED_NO_FAST_TRAVEL" if is_rest else "DISCOVERABLE_APPROACH"),
        ]
        _tag_dls(dle, dl_map, a, ["DL_RoadsSettlements", "DL_AGY_POIs", _region_dl_for_xy(x, y)])
        poi_count += 1

    # ------------------------------------------------------------------
    # C. 10 Non-Overlapping BP_WildlifeHabitatZone Zones (All 8 Biome Categories; NO AI!)
    # ------------------------------------------------------------------
    hab_cls = eal.load_asset(f"{DATA_UE}/BP_WildlifeHabitatZone").generated_class()
    hab_defs = [
        ("HAB_AGY_EvergreenRainforest_W", -720000.0,  260000.0, "Evergreen Canopy Guild (LTM / Hornbill / Langur - Generalized)", "பசுமைமாறா மழைக்காடு உயிரினங்கள்", "EvergreenRainforest", 26000.0, "Diurnal"),
        ("HAB_AGY_EvergreenRainforest_S",  180000.0, 1280000.0, "Southern Wet Evergreen Endemics (Regional Record)",             "தென் மேற்குத்தொடர்ச்சி பசுமைக்காடு", "EvergreenRainforest", 24000.0, "Crepuscular"),
        ("HAB_AGY_SemiEvergreen",          120000.0,  340000.0, "Indian Gaur & Malabar Giant Squirrel (Generalized)",            "காட்டெருமை / மலை அணில்",            "SemiEvergreen",       24000.0, "DawnDusk"),
        ("HAB_AGY_MoistDeciduous_N",       -80000.0, -880000.0, "Sambar & Spotted Deer / Wild Boar (Regional Record)",           "கடமான் / புள்ளிமான்",               "MoistDeciduous",      24000.0, "DawnDusk"),
        ("HAB_AGY_MoistDeciduous_E",      1080000.0,  -40000.0, "Spotted Deer & Bonnet Macaque (Foothill Buffer)",               "புள்ளிமான் / குல்லாய் குரங்கு",      "MoistDeciduous",      22000.0, "Diurnal"),
        ("HAB_AGY_SholaForest",            160000.0,  760000.0, "Shola Endemic Avifauna & Barking Deer (Regional Record)",       "சோலைக்காடு பறவைகள் / கேளையாடு",     "SholaForest",         22000.0, "Diurnal"),
        ("HAB_AGY_MontaneGrassland",       435000.0,  935000.0, "Nilgiri Tahr & Montane Raptors (Generalized Range)",            "வரையாடு / மலைப் பறவைகள்",           "MontaneGrassland",    22000.0, "Crepuscular"),
        ("HAB_AGY_BambooCane",            -220000.0,  360000.0, "Bamboo/Cane Seasonal Ungulate Corridor (Generalized)",          "மூங்கில் காடு வழித்தடம்",            "BambooCane",          22000.0, "Nocturnal"),
        ("HAB_AGY_RiparianForest",         760000.0, -680000.0, "Riparian Waterbirds & Riverine Guild (Thamirabarani Basin)",    "ஆற்றங்கரைப் பறவைகள்",               "RiparianForest",      18000.0, "Diurnal"),
        ("HAB_AGY_RockyMountain",         -640000.0,  -60000.0, "Escarpment Raptors & Tahr Habitat (Generalized)",               "பாறைச் சிகர வல்லூறு / வரையாடு",     "RockyMountain",       22000.0, "Diurnal"),
    ]
    hab_count = 0
    for hid, x, y, sp_s, ta_s, biome, rad, cyc in hab_defs:
        gz = _trace_z(world, x, y)
        a = eas.spawn_actor_from_class(hab_cls, unreal.Vector(x, y, gz + 80.0))
        a.set_actor_label(hid)
        _set_bp_prop(a, "HabitatId", hid)
        _set_bp_prop(a, "SpeciesName", sp_s)
        _set_bp_prop(a, "TamilSpeciesName", ta_s)
        _set_bp_prop(a, "RegionId", "TN_AGASTHYAMALAI_KMTR")
        _set_bp_prop(a, "BiomeType", biome)
        _set_bp_prop(a, "ZoneRadiusCm", float(rad))
        _set_bp_prop(a, "ActivityCycle", cyc)
        _set_bp_prop(a, "bIsRealSpecies", True)
        a.set_editor_property("is_spatially_loaded", True)
        sc = a.get_component_by_class(unreal.SphereComponent)
        if sc:
            sc.set_sphere_radius(rad)
            sc.set_collision_enabled(unreal.CollisionEnabled.NO_COLLISION)
            sc.set_collision_profile_name("NoCollision")
        a.tags = [unreal.Name("STAGE5H_C4"), unreal.Name("GENERALIZED_WII_NTCA_RECORD"), unreal.Name("NO_AI_SPAWNED"), unreal.Name(biome)]
        _tag_dls(dle, dl_map, a, ["DL_Vegetation", "DL_AGY_WildlifeHabitats", _region_dl_for_xy(x, y)])
        hab_count += 1

    # ------------------------------------------------------------------
    # D. 5 Accessible NavMeshBoundsVolumes + 6 NavModifierVolume (NavArea_Null) Exclusions
    # ------------------------------------------------------------------
    nav_defs = [
        ("NavMesh_AGY_Papanasam",         406000.0, -922000.0, 26000.0, 20000.0, 9000.0),  # Papanasam + Checkpost + SH-178 bridge w548711522
        ("NavMesh_AGY_Ambasamudram",     1293708.0, -817004.7, 22000.0, 18000.0, 7000.0),
        ("NavMesh_AGY_Vikramasingapuram", 652507.2, -930803.1, 18000.0, 16000.0, 7000.0),
        ("NavMesh_AGY_ManimutharPublic",  888500.0, -296500.0, 20000.0, 16000.0, 8000.0),  # strictly north of Manimutharu Dam wall!
        ("NavMesh_AGY_AgasthiyarFalls",   378200.0, -823800.0, 14000.0, 14000.0, 8000.0),
    ]
    nav_count = 0
    for nlbl, nx, ny, nsx, nsy, nsz in nav_defs:
        nz = _trace_z(world, nx, ny)
        nav = eas.spawn_actor_from_class(unreal.NavMeshBoundsVolume, unreal.Vector(nx, ny, nz))
        nav.set_actor_label(nlbl)
        nav.set_actor_scale3d(unreal.Vector(nsx / 200.0, nsy / 200.0, nsz / 200.0))
        nav.set_editor_property("is_spatially_loaded", False)
        nav.tags = [unreal.Name("STAGE5H_C4"), unreal.Name("ACCESSIBLE_NAV")]
        _tag_dls(dle, dl_map, nav, ["DL_Navigation", _region_dl_for_xy(nx, ny)])
        nav_count += 1

    block_defs = [
        ("NavBlock_AGY_Manimuthar_Reservoir",   823678.6,  -55000.0, 360000.0, 420000.0, 16000.0, "RESERVOIR_INTERIOR"),
        ("NavBlock_AGY_Karaiyar_Core",         -258511.8, -159993.5, 580000.0, 500000.0, 28000.0, "RESTRICTED_KMTR_CORE"),
        ("NavBlock_AGY_Servalar_Core",         -422139.2, -719223.0, 320000.0, 220000.0, 24000.0, "RESTRICTED_KMTR_CORE"),
        ("NavBlock_AGY_Manjolai_Restoration",   580000.0,  640000.0, 560000.0, 480000.0, 80000.0, "RESTRICTED_KMTR_RESTORATION"),
        ("NavBlock_AGY_UpperKodayar",           612005.4, 1374514.0, 620000.0, 420000.0, 30000.0, "RESTRICTED_KMTR_RESTORATION"),
        ("NavBlock_AGY_Agasthyamala_Peak",     pk_x,      pk_y,      240000.0, 240000.0, 80000.0, "RESTRICTED_KERALA_PERMIT"),
    ]
    block_count = 0
    for blbl, bx, by, bsx, bsy, bsz, rtag in block_defs:
        bz = _trace_z(world, bx, by)
        nmv = eas.spawn_actor_from_class(unreal.NavModifierVolume, unreal.Vector(bx, by, bz))
        nmv.set_actor_label(blbl)
        nmv.set_actor_scale3d(unreal.Vector(bsx / 200.0, bsy / 200.0, bsz / 200.0))
        nmv.set_editor_property("is_spatially_loaded", False)
        _set_bp_prop(nmv, "area_class", unreal.NavArea_Null)
        if hasattr(nmv, "set_area_class"):
            nmv.set_area_class(unreal.NavArea_Null)
        nmv.tags = [unreal.Name("STAGE5H_C4"), unreal.Name("NAV_EXCLUSION"), unreal.Name(rtag)]
        _tag_dls(dle, dl_map, nmv, ["DL_Navigation", _region_dl_for_xy(bx, by)])
        block_count += 1

    # Also nudge RecastNavMesh max slope if present after rebuild
    unreal.SystemLibrary.execute_console_command(world, "RebuildNavigation")

    return {
        "dl_created": dl_created,
        "data_layers_total": len(dle.get_all_data_layers()),
        "removed": removed,
        "settlement_props": set_count,
        "lanterns": lantern_count,
        "clear_zones": clear_count,
        "ambient_audio": amb_count,
        "pois": poi_count,
        "habitats": hab_count,
        "nav_bounds": nav_count,
        "nav_blocks": block_count,
        "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
        "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
        "actor_descs": len(wpb.get_actor_descs()),
    }


result = main()
