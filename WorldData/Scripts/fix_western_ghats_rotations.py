"""Fix all UE Python Rotator(roll, pitch, yaw) swaps cleanly across placed actors and save only touched packages."""

import json
import math
import unreal

ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\western_ghats_routes.json"
data = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
wp = data["waypoints"]

world = unreal.EditorLevelLibrary.get_editor_world()
def trace_z(x, y):
    hit = unreal.SystemLibrary.line_trace_single(
        world, unreal.Vector(x, y, 350000.0), unreal.Vector(x, y, 0.0),
        unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, True, [], unreal.DrawDebugTrace.NONE, True
    )
    return float(hit.to_tuple()[4].z) if hit and hit.to_tuple()[0] else 180000.0

by_label = {a.get_actor_label(): a for a in unreal.EditorLevelLibrary.get_all_level_actors()}
touched_pkgs = set()

def fix_rot(actor, pitch=0.0, yaw=0.0, roll=0.0, z_override=None):
    if not actor:
        return
    if z_override is not None:
        loc = actor.get_actor_location()
        actor.set_actor_location(unreal.Vector(loc.x, loc.y, z_override), False, True)
    actor.set_actor_rotation(unreal.Rotator(pitch=pitch, yaw=yaw, roll=roll), True)
    touched_pkgs.add(actor.get_outermost())

# 1. DirectionalLight & PlayerStart
fix_rot(by_label.get("DirectionalLight"), pitch=-38.0, yaw=-52.0, roll=0.0)
fix_rot(by_label.get("PlayerStart"), pitch=0.0, yaw=115.0, roll=0.0)

# 2. Settlement buildings & props (exact original intended yaws!)
ax, ay = wp["Avalanche_Hamlet_Flat"]["x"], wp["Avalanche_Hamlet_Flat"]["y"]
intended_yaws = {
    "Hamlet_Cottage_00": 35.0,
    "Hamlet_Cottage_01": 145.0,
    "Hamlet_Cottage_02": -45.0,
    "Hamlet_Cottage_03": -135.0,
    "Hamlet_WatchTower": 180.0,
    "Hamlet_HearthCairn": 20.0,
    "Outpost_Ooty_Cottage": -125.0,
    "Outpost_Ooty_WatchTower": 40.0,
    "Outpost_Ooty_Cairn": 0.0,
    "Lookout_Anamalai_WatchTower": -60.0,
    "Lookout_Anamalai_Cairn": 30.0,
    "Lookout_Doddabetta_Tower": 135.0,
    "Lookout_Doddabetta_Milestone": 90.0,
    "Lookout_Waterfall_Tower": 65.0,
    "Lookout_Waterfall_Sign": 145.0,
    "Bridge_WG_AvalancheValley": 32.0,
    "Bridge_WG_CoonoorStream": 118.0,
    "Bridge_WG_KallarOutflow": 28.0,
    "Signpost_WG_OotyHub": 45.0,
    "Signpost_WG_Mudumalai": 140.0,
    "Signpost_WG_AvalancheHamlet": -35.0,
    "Signpost_WG_CoonoorTea": 80.0,
}
for lbl, yaw in intended_yaws.items():
    if lbl in by_label:
        fix_rot(by_label[lbl], pitch=0.0, yaw=yaw, roll=0.0)

# Tea bushes, roadside milestones, cairns & road clearzones: swap pitch->yaw (for |yaw|<=90, roll=0 else if roll~180, yaw=180-pitch)
for lbl, act in by_label.items():
    if lbl.startswith(("Hamlet_TeaBush_", "Milestone_WG_", "Cairn_WG_", "ClearZone_WG_")):
        r = act.get_actor_rotation()
        if abs(r.roll) > 90.0:
            real_yaw = 180.0 - r.pitch
        else:
            real_yaw = r.pitch
        # Normalize to [-180, 180]
        while real_yaw > 180.0: real_yaw -= 360.0
        while real_yaw < -180.0: real_yaw += 360.0
        fix_rot(act, pitch=0.0, yaw=real_yaw, roll=0.0)

# Refresh nearby PCG volumes so ClearZones align perfectly cleanly
for lbl, act in by_label.items():
    if lbl.startswith("PCG_WG_"):
        pc = act.get_component_by_class(unreal.PCGComponent)
        if pc:
            pc.generate_local(True)
            touched_pkgs.add(act.get_outermost())

saved = unreal.EditorLoadingAndSavingUtils.save_packages(list(touched_pkgs), False)
result = {"fixed_count": len(touched_pkgs), "saved": saved}
