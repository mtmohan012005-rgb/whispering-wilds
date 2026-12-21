"""Stage 5F Checkpoint 6: Read-only multi-region regression load check.

Opens each prior playable map + L_WhisperingWilds strictly read-only, runs descriptor check,
MAP CHECK, and confirms zero dirty packages (never saves or modifies any prior region!).
"""
import unreal

MAPS = [
    "/Game/TheWhisperingWilds/Maps/L_WhisperingWilds",
    "/Game/TheWhisperingWilds/Maps/L_TN_TestRegion_Nilgiris",
    "/Game/TheWhisperingWilds/Maps/L_TN_WesternGhats",
    "/Game/TheWhisperingWilds/Maps/L_TN_Anamalai",
    "/Game/TheWhisperingWilds/Maps/L_TN_KolliHills",
    "/Game/TheWhisperingWilds/Maps/L_TN_Pachaimalai",
    "/Game/TheWhisperingWilds/Maps/L_TN_KalrayanHills",
]


def check_one(map_path):
    les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    wpb = unreal.WorldPartitionBlueprintLibrary
    if les.is_in_play_in_editor():
        les.editor_request_end_play()
    ok = les.load_level(map_path)
    world = unreal.EditorLevelLibrary.get_editor_world()
    wname = world.get_name() if world else "NONE"
    is_wp = False
    desc_cnt = 0
    try:
        descs = wpb.get_actor_descs()
        desc_cnt = len(descs)
        is_wp = desc_cnt > 0
    except Exception:
        desc_cnt = len(unreal.get_editor_subsystem(unreal.EditorActorSubsystem).get_all_level_actors())
    unreal.SystemLibrary.execute_console_command(world, "MAP CHECK")
    dm = len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages())
    dc = len(unreal.EditorLoadingAndSavingUtils.get_dirty_content_packages())
    return {
        "map": wname,
        "load_ok": bool(ok),
        "is_wp": is_wp,
        "actor_or_desc_count": desc_cnt,
        "dirty_maps": dm,
        "dirty_content": dc,
    }


def main():
    return [check_one(m) for m in MAPS]


if __name__ == "__main__":
    result = main()
