import unreal

world = unreal.EditorLevelLibrary.get_editor_world()
wpb = unreal.WorldPartitionBlueprintLibrary
dle = unreal.get_editor_subsystem(unreal.DataLayerEditorSubsystem)
eal = unreal.EditorAssetLibrary

descs = wpb.get_actor_descs()
dls = sorted(d.get_asset().get_name() for d in dle.get_all_data_layers() if d.get_asset())

# Check PCG volumes and loaded proxies
pcg_vols = [a for a in unreal.get_editor_subsystem(unreal.EditorActorSubsystem).get_all_level_actors() if a.get_class().get_name() == "PCGVolume"]
pcg_inst = 0
for v in pcg_vols:
    c = v.get_component_by_class(unreal.PCGComponent)
    if c:
        for ic in v.get_components_by_class(unreal.InstancedStaticMeshComponent):
            pcg_inst += int(ic.get_instance_count())

# Inspect reusable assets
assets_info = {}
for p in [
    "/Game/TheWhisperingWilds/World/JavadiHills/Meshes/SM_JVD_BridgeDeck_A",
    "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_WaterfallRibbon",
    "/Game/TheWhisperingWilds/World/EnvironmentArt/Meshes/SM_WG_TimberBridge",
    "/Game/TheWhisperingWilds/World/EnvironmentArt/Materials/M_WG_WaterfallCascade",
    "/Game/TheWhisperingWilds/World/EnvironmentArt/VFX/NS_WG_WaterfallMist",
    "/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_JVD_Water_Lake",
    "/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_JVD_Water_River",
    "/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_JVD_Water_Stream",
    "/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_JVD_Road_Asphalt",
    "/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_JVD_Road_Gravel",
    "/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_JVD_Trail_Earth",
    "/Game/TheWhisperingWilds/World/JavadiHills/Materials/MI_JVD_Bridge_Stone",
    "/Game/TheWhisperingWilds/World/KolliHills/Audio/Amb_KHL_GorgeCascade",
    "/Game/TheWhisperingWilds/World/Anamalai/Audio/Amb_ANM_MonsoonRiver",
]:
    a = eal.load_asset(p)
    if not a:
        assets_info[p.split("/")[-1]] = None
        continue
    info = {"class": a.get_class().get_name()}
    if isinstance(a, unreal.StaticMesh):
        b = a.get_bounds()
        info["origin"] = [round(b.origin.x, 1), round(b.origin.y, 1), round(b.origin.z, 1)]
        info["box_extent"] = [round(b.box_extent.x, 1), round(b.box_extent.y, 1), round(b.box_extent.z, 1)]
    assets_info[p.split("/")[-1]] = info

result = {
    "world": world.get_name() if world else None,
    "actor_descs": len(descs),
    "data_layers_count": len(dls),
    "data_layers": dls,
    "pcg_vols_loaded": len(pcg_vols),
    "pcg_inst_loaded": pcg_inst,
    "dirty_maps": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
    "dirty_content": len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages()),
    "assets": assets_info,
}
