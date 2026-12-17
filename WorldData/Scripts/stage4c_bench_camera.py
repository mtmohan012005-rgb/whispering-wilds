"""Place the benchmark PlayerStart for a standalone (non-PIE) perf run.

params.json: {"x": -60000, "y": -3200, "z": 900, "pitch": -5, "yaw": 90}

Standalone fps needs a deterministic camera without the editor, so the bench map
carries a single tagged PlayerStart that this script repositions. GameModeBase
spawns the DefaultPawn there, and the pawn's camera inherits the start rotation.
"""

import json

import unreal

PARAMS = r"D:/TheWhisperingWilds/Saved/WWRPC/params.json"
TAG = "S4C_CAMERA"

with open(PARAMS, "r", encoding="utf-8") as handle:
    params = json.load(handle)

les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
actors_sub = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
location = unreal.Vector(float(params.get("x", 0.0)), float(params.get("y", 0.0)), float(params.get("z", 900.0)))
rotation = unreal.Rotator(pitch=float(params.get("pitch", -5.0)), yaw=float(params.get("yaw", 90.0)), roll=0.0)

out = {"removed": 0}
for actor in actors_sub.get_all_level_actors():
    if TAG in [str(t) for t in actor.tags]:
        actors_sub.destroy_actor(actor)
        out["removed"] += 1

start = actors_sub.spawn_actor_from_class(unreal.PlayerStart, location, rotation)
if start is None:
    raise RuntimeError("could not spawn PlayerStart")
start.set_actor_label("BENCH_PlayerStart")
start.tags = [unreal.Name(TAG)]
out["placed"] = {"actor": start.get_name(), "location": [round(location.x), round(location.y), round(location.z)],
                 "rotation": [rotation.pitch, rotation.yaw]}
out["saved"] = les.save_current_level()
result = out
