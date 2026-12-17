"""Stage 4C instancing benchmark rig builder.

Builds one of three equivalent vegetation layouts around an anchor point so the
same instance count can be measured as separate actors, as a single Instanced
Static Mesh component and as a single Hierarchical Instanced Static Mesh
component.

Usage (through the editor RPC): params.json = {"mode": "smc"|"ism"|"hism"|"clean",
"count": 500, "anchor": [x, y, z], "mesh": "<asset path>", "spacing": 220}

Every actor it creates is tagged with BENCH_TAG so cleanup is exact.
"""

import json
import math
import random

import unreal

TAG = "S4C_BENCH"
PARAMS = r"D:/TheWhisperingWilds/Saved/WWRPC/params.json"
DEFAULT_MESH = "/Game/TheWhisperingWilds/World/Vegetation/Meshes/SM_Veg_Broadleaf_TEMP"

with open(PARAMS, "r", encoding="utf-8") as handle:
    p = json.load(handle)

world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
mode = p.get("mode", "clean")
count = int(p.get("count", 500))
anchor = p.get("anchor", [-150500, -162000, 221650])
mesh_path = p.get("mesh", DEFAULT_MESH)
spacing = float(p.get("spacing", 220.0))


def cleanup():
    removed = 0
    for actor in unreal.GameplayStatics.get_all_actors_of_class(world, unreal.Actor):
        tags = [str(t) for t in actor.tags]
        if TAG in tags:
            actor.destroy_actor()
            removed += 1
    return removed


def grid_positions(n, ox, oy, oz, step):
    side = int(math.ceil(math.sqrt(n)))
    rng = random.Random(41)
    out = []
    for i in range(n):
        gx = i % side
        gy = i // side
        x = ox + (gx - side * 0.5) * step + rng.uniform(-step * 0.25, step * 0.25)
        y = oy + (gy - side * 0.5) * step + rng.uniform(-step * 0.25, step * 0.25)
        out.append(unreal.Vector(x, y, oz))
    return out


def spawn_actor(location, label):
    actor = unreal.GameplayStatics.begin_spawn_actor_from_class(
        world, location, unreal.Rotator(0.0, 0.0, 0.0), False)
    if actor is None:
        raise RuntimeError("spawn failed")
    actor.set_actor_label(label)
    actor.tags = [unreal.Name(TAG)]
    comp = actor.static_mesh_component
    comp.set_editor_property("static_mesh", unreal.load_asset(mesh_path))
    comp.set_editor_property("mobility", unreal.ComponentMobility.MOVABLE if False else unreal.ComponentMobility.STATIC)
    comp.set_editor_property("cast_shadow", True)
    return actor


result = {"mode": mode, "removed": cleanup()}

if mode in ("smc", "ism", "hism"):
    positions = grid_positions(count, anchor[0], anchor[1], anchor[2], spacing)
    if mode == "smc":
        for i, pos in enumerate(positions):
            spawn_actor(pos, "BENCH_SMC_%03d" % i)
        result["actors"] = count
    else:
        actor = spawn_actor(unreal.Vector(anchor[0], anchor[1], anchor[2]), "BENCH_%s" % mode.upper())
        old = actor.static_mesh_component
        cls = unreal.HierarchicalInstancedStaticMeshComponent if mode == "hism" else unreal.InstancedStaticMeshComponent
        comp = actor.add_component_by_class(cls, False, unreal.Transform(), False)
        if comp is None:
            result["error"] = "could not add %s" % cls.__name__
        else:
            comp.set_editor_property("static_mesh", old.get_editor_property("static_mesh"))
            comp.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
            for pos in positions:
                comp.add_instance(unreal.Transform(location=pos), True)
        actor.static_mesh_component.set_editor_property("static_mesh", None)
        result["actors"] = 1
        result["instances"] = positions and count
    result["mesh"] = mesh_path
    result["annotation"] = unreal.GameplayStatics.get_game_mode(world) and "pie" or "editor"
else:
    result["note"] = "cleanup only"

result["actors_tagged_now"] = len([
    a for a in unreal.GameplayStatics.get_all_actors_of_class(world, unreal.Actor)
    if TAG in [str(t) for t in a.tags]
])
