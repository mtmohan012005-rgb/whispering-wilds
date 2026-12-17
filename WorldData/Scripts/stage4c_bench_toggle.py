"""Toggle visibility of one benchmark rig for A/B frame-time attribution.

params.json: {"group": "smc"|"ism"|"hism", "visible": true|false}

  smc  -> every StaticMeshActor carrying the broadleaf proxy west of x = -30000
  ism  -> the flat InstancedStaticMeshComponent argument
  hism -> the HierarchicalInstancedStaticMeshComponent argument

Hiding only the rig (not ShowFlag.StaticMeshes) keeps the floor and sky identical
between the two runs, so the frame-time delta is attributable to that rig alone.
"""

import json

import unreal

PARAMS = r"D:/TheWhisperingWilds/Saved/WWRPC/params.json"
MESH = "SM_Veg_Broadleaf_TEMP"

with open(PARAMS, "r", encoding="utf-8") as handle:
    params = json.load(handle)
group = params.get("group", "smc")
visible = bool(params.get("visible", True))

world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_game_world()
out = {"group": group, "visible": visible, "touched": 0}


def toggle_actor(actor):
    actor.set_actor_hidden_in_game(not visible)


for actor in unreal.GameplayStatics.get_all_actors_of_class(world, unreal.StaticMeshActor):
    # group "all" drives every rig; "smc"/"ism"/"hism" drive one rig only
    if group in ("smc", "all"):
        try:
            mesh = actor.static_mesh_component.get_editor_property("static_mesh")
        except Exception:
            mesh = None
        if mesh is not None and mesh.get_name() == MESH and actor.get_actor_location().x < -30000:
            toggle_actor(actor)
            out["touched"] += 1
        if group == "smc":
            continue
    for comp in actor.get_components_by_class(unreal.InstancedStaticMeshComponent):
        if comp.get_instance_count() <= 0:
            continue
        is_hier = isinstance(comp, unreal.HierarchicalInstancedStaticMeshComponent)
        if group == "all" or (group == "hism") == is_hier:
            comp.set_visibility(visible, True)
            out["touched"] += 1

result = out
