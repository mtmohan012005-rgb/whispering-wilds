"""Fix UE Python Rotator(roll, pitch, yaw) positional-arg bug on existing 43 bridges + 5 waterfalls
in-place: move accidentally-set pitch -> yaw, zero roll & pitch, and save only dirty map packages.
"""
import unreal

eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
wpb = unreal.WorldPartitionBlueprintLibrary
wpb.load_actors([d.guid for d in wpb.get_actor_descs()])

fixed_bridges = 0
fixed_falls = 0
samples = []
for a in eas.get_all_level_actors():
    lbl = a.get_actor_label()
    if lbl.startswith("Bridge_AGY_OSM_") or lbl.startswith("Waterfall_AGY_"):
        r = a.get_actor_rotation()
        # Old buggy call Rotator(0.0, yaw_deg, 0.0) wrote yaw_deg into pitch!
        target_yaw = r.pitch if abs(r.pitch) > 1e-4 else r.yaw
        a.modify()
        a.set_actor_rotation(unreal.Rotator(roll=0.0, pitch=0.0, yaw=target_yaw), False)
        rn = a.get_actor_rotation()
        if lbl.startswith("Bridge_AGY_OSM_"):
            fixed_bridges += 1
        else:
            fixed_falls += 1
        if len(samples) < 5 or lbl.startswith("Waterfall_AGY_") or "w96184308" in lbl or "w548711513" in lbl or "w548176490" in lbl:
            samples.append((lbl, round(r.pitch, 1), "->", round(rn.roll, 1), round(rn.pitch, 1), round(rn.yaw, 1)))

dirty = list(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages())
saved_ok = True
for i in range(0, len(dirty), 12):
    saved_ok = saved_ok and bool(unreal.EditorLoadingAndSavingUtils.save_packages(dirty[i:i+12], False))

result = {
    "fixed_bridges": fixed_bridges,
    "fixed_falls": fixed_falls,
    "dirty_saved": len(dirty),
    "saved_ok": saved_ok,
    "dirty_remaining": len(unreal.EditorLoadingAndSavingUtils.get_dirty_map_packages()),
    "samples": samples,
}
