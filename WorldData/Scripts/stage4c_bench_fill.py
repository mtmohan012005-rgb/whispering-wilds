"""Fill the instancing benchmark rigs at runtime.

Editor-time AddInstance on a component created through the subobject subsystem
leaves the render proxy bounds stale (one mesh at the origin), so the whole rig
is frustum-culled and draws nothing. Creating the instances once the game world
is live rebuilds bounds and render state properly, which is also how runtime
PCG feeds an ISM/HISM, so this is the representative path for the benchmark.

params.json:
    count   : instances per rig                (default 500)
    spacing : grid spacing in cm               (default 190)

The grid layout and jitter are identical to stage4c_bench_level.py so the
static-mesh rig and the instanced rigs hold the same distribution.
"""

import json
import math
import random

import unreal

PARAMS = r"D:/TheWhisperingWilds/Saved/WWRPC/params.json"
TAG = "S4C_BENCH"

with open(PARAMS, "r", encoding="utf-8") as handle:
    params = json.load(handle)
count = int(params.get("count", 500))
spacing = float(params.get("spacing", 190.0))

world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
out = {"filled": [], "actors_with_component": 0}


def positions(ox, oy, n, step):
    side = int(math.ceil(math.sqrt(n)))
    rng = random.Random(1234)
    pts = []
    for i in range(n):
        gx = i % side
        gy = i // side
        pts.append(unreal.Vector(
            ox + (gx - side * 0.5) * step + rng.uniform(-step * 0.2, step * 0.2),
            oy + (gy - side * 0.5) * step + rng.uniform(-step * 0.2, step * 0.2),
            0.0))
    return pts


for actor in unreal.GameplayStatics.get_all_actors_of_class(world, unreal.StaticMeshActor):
    tags = [str(t) for t in actor.tags]
    if TAG not in tags:
        continue
    comps = actor.get_components_by_class(unreal.InstancedStaticMeshComponent)
    if not comps:
        continue
    out["actors_with_component"] += 1
    loc = actor.get_actor_location()
    for comp in comps:
        mesh = comp.get_editor_property("static_mesh")
        if mesh is None:
            continue
        comp.clear_instances()
        for pos in positions(0.0, 0.0, count, spacing):
            comp.add_instance(unreal.Transform(location=pos), False)
        lo, hi = comp.get_local_bounds()
        out["filled"].append({
            "actor": actor.get_name(),
            "class": comp.get_class().get_name(),
            "instances": comp.get_instance_count(),
            "bounds_min": [round(lo.x), round(lo.y), round(lo.z)],
            "bounds_max": [round(hi.x), round(hi.y), round(hi.z)],
        })

result = out
