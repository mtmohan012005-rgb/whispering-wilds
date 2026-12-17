"""Stage 4C instancing benchmark level builder.

Creates a dedicated, minimal benchmark map so the three instancing strategies can
be measured without the test region's terrain, PCG vegetation, weather or cloud
pass in the way. The map contains only:

  * one directional light with shadows
  * one sky light
  * a ground plane (scaled cube) so contact shadows are representative
  * three vegetation rigs, 600 m apart, each holding the same instance count:
      - SMC  : N separate StaticMeshActors
      - ISM  : one actor, one InstancedStaticMeshComponent, N instances
      - HISM : one actor, one HierarchicalInstancedStaticMeshComponent, N instances

Run with params {"count": N} from the editor RPC while PIE is stopped. Existing
rigs tagged S4C_BENCH are removed first so the build is idempotent.

The map is a test asset; it is not referenced by any shipping configuration.
"""

import json
import math
import random

import unreal

MAP_PATH = "/Game/TheWhisperingWilds/Maps/Dev/L_S4C_InstancingBench"
MESH = "/Game/TheWhisperingWilds/World/Vegetation/Meshes/SM_Veg_Broadleaf_TEMP"
FLOOR = "/Engine/BasicShapes/Cube.Cube"
TAG = "S4C_BENCH"
PARAMS = r"D:/TheWhisperingWilds/Saved/WWRPC/params.json"

with open(PARAMS, "r", encoding="utf-8") as handle:
    params = json.load(handle)
count = int(params.get("count", 500))
spacing = float(params.get("spacing", 190.0))
rigs = params.get("rigs", ["smc", "ism", "hism"])
origin_x = -60000.0
rig_gap = 60000.0

les = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
actors_sub = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)

out = {"map": MAP_PATH, "count": count, "spacing": spacing, "steps": []}

unes = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
current_map = unes.get_editor_world().get_name() if unes.get_editor_world() else ""
if current_map != "L_S4C_InstancingBench":
    if not unreal.EditorAssetLibrary.does_asset_exist(MAP_PATH):
        les.new_level(MAP_PATH)
        out["steps"].append("created level")
    else:
        les.load_level(MAP_PATH)
        out["steps"].append("loaded level")
else:
    out["steps"].append("already current")
out["current_map"] = unes.get_editor_world().get_name() if unes.get_editor_world() else None


def clear_tagged():
    removed = 0
    for actor in actors_sub.get_all_level_actors():
        if TAG in [str(t) for t in actor.tags]:
            actors_sub.destroy_actor(actor)
            removed += 1
    return removed


out["removed"] = clear_tagged()


def spawn(cls, location, label):
    actor = actors_sub.spawn_actor_from_class(cls, location, unreal.Rotator(0, 0, 0))
    if actor is None:
        raise RuntimeError("spawn failed for %s" % label)
    actor.set_actor_label(label)
    actor.tags = [unreal.Name(TAG)]
    return actor


# ---- environment -----------------------------------------------------------
if not params.get("skip_environment"):
    for actor in actors_sub.get_all_level_actors():
        if actor.get_class().get_name() in ("DirectionalLight", "SkyLight", "SkyAtmosphere"):
            actor.tags = [unreal.Name(TAG)]
    if not any(a.get_class().get_name() == "DirectionalLight" for a in actors_sub.get_all_level_actors()):
        sun = spawn(unreal.DirectionalLight, unreal.Vector(0, 0, 40000), "BENCH_Sun")
        sun.light_component.set_editor_property("mobility", unreal.ComponentMobility.MOVABLE)
        sun.set_actor_rotation(unreal.Rotator(pitch=-42.0, yaw=35.0, roll=0.0), False)
        sun.light_component.set_editor_property("atmosphere_sun_light", True)
        out["steps"].append("added sun")
    if not any(a.get_class().get_name() == "SkyAtmosphere" for a in actors_sub.get_all_level_actors()):
        spawn(unreal.SkyAtmosphere, unreal.Vector(0, 0, 0), "BENCH_Atmosphere")
        out["steps"].append("added atmosphere")
    if not any(a.get_class().get_name() == "SkyLight" for a in actors_sub.get_all_level_actors()):
        sky = spawn(unreal.SkyLight, unreal.Vector(0, 0, 20000), "BENCH_SkyLight")
        sky.light_component.set_editor_property("mobility", unreal.ComponentMobility.MOVABLE)
        out["steps"].append("added skylight")
    floor = None
    for actor in actors_sub.get_all_level_actors():
        if actor.get_actor_label().startswith("BENCH_Floor"):
            floor = actor
            break
    if floor is None:
        floor = spawn(unreal.StaticMeshActor, unreal.Vector(0, 0, -200), "BENCH_Floor")
        fc = floor.static_mesh_component
        fc.set_editor_property("static_mesh", unreal.load_asset(FLOOR))
        fc.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
        out["steps"].append("added floor")
    floor.set_actor_location(unreal.Vector(0, 0, -200), False, False)
    floor.set_actor_scale3d(unreal.Vector(1500.0, 1500.0, 4.0))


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


def add_instanced_component(actor, cls):
    """Add a component of cls to an actor through the subobject subsystem.

    Actor.add_component_by_class does not exist in this engine build and
    SceneComponent.register_component is not exposed to Python, so the editor's
    own subobject path is the only scriptable way to create a live component.
    """
    sds = unreal.get_engine_subsystem(unreal.SubobjectDataSubsystem)
    params = unreal.AddNewSubobjectParams()
    params.new_class = cls
    params.parent_handle = sds.k2_gather_subobject_data_for_instance(actor)[0]
    sds.add_new_subobject(params)
    comps = actor.get_components_by_class(cls)
    if not comps:
        raise RuntimeError("component was not created")
    return comps[-1]


mesh_asset = unreal.load_asset(MESH)
built = []

for index, mode in enumerate(rigs):
    ox = origin_x + index * rig_gap
    oy = 0.0
    if mode == "smc":
        for i, pos in enumerate(positions(ox, oy, count, spacing)):
            actor = spawn(unreal.StaticMeshActor, pos, "BENCH_SMC_%04d" % i)
            comp = actor.static_mesh_component
            comp.set_editor_property("static_mesh", mesh_asset)
            comp.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
            comp.set_editor_property("cast_shadow", True)
        built.append({"mode": "smc", "actors": count, "origin": [ox, oy]})
    else:
        actor = spawn(unreal.StaticMeshActor, unreal.Vector(ox, oy, 0), "BENCH_%s" % mode.upper())
        base = actor.static_mesh_component
        base.set_editor_property("static_mesh", None)
        cls = unreal.HierarchicalInstancedStaticMeshComponent if mode == "hism" else unreal.InstancedStaticMeshComponent
        comp = add_instanced_component(actor, cls)
        comp.set_editor_property("static_mesh", mesh_asset)
        comp.set_editor_property("mobility", unreal.ComponentMobility.STATIC)
        comp.set_editor_property("cast_shadow", True)
        if mode == "hism":
            try:
                comp.set_editor_property("enable_density_scaling", False)
            except Exception:
                pass
        for pos in positions(ox, oy, count, spacing):
            comp.add_instance(unreal.Transform(location=pos - unreal.Vector(ox, oy, 0)), False)
        built.append({"mode": mode, "actors": 1, "instances": comp.get_instance_count(),
                      "origin": [ox, oy], "actor": actor.get_name()})

out["rigs"] = built
try:
    les.save_current_level()
    out["saved"] = True
except Exception as exc:
    out["save_error"] = str(exc)[:200]

result = out
