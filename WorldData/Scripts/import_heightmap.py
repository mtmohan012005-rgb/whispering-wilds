"""Repeatable Stage 4 Terrain Heightmap Importer for Additional Tamil Nadu Regions.

Takes a 16-bit PNG heightmap produced by `build_nilgiris_heightmap.py` (or a new region's
Copernicus DEM crop), packs R=high byte / G=low byte RGBA texture if needed, decodes via
`/Game/TheWhisperingWilds/World/Terrain/M_HeightmapDecodeToRT`, and applies it to a
World Partition Landscape using real-relief Z scaling.

Run inside UE Editor Python / WWRPC.
"""

import json
import os
import numpy as np
from PIL import Image
import unreal


def pack_height16_to_rgba(height16_png: str, out_packed_png: str) -> tuple[int, int]:
    arr = np.array(Image.open(height16_png), dtype=np.uint16)
    h, w = arr.shape
    hi = ((arr >> 8) & 0xFF).astype(np.uint8)
    lo = (arr & 0xFF).astype(np.uint8)
    rgba = np.stack([hi, lo, np.zeros_like(hi), np.full_like(hi, 255)], axis=-1)
    Image.fromarray(rgba, mode="RGBA").save(out_packed_png)
    return w, h


def import_region_heightmap(metadata_json: str, packed_png: str, landscape_label: str = "Landscape"):
    with open(metadata_json, "r", encoding="utf-8") as f:
        meta = json.load(f)

    region_id = meta.get("region_id", "TN_REGION")
    tex_name = f"T_{region_id}_HeightPacked"
    tex_dest = "/Game/TheWhisperingWilds/World/Terrain"

    # Import packed RGBA texture (nearest, no sRGB, uncompressed HDR/RGBA8)
    task = unreal.AssetImportTask()
    task.filename = packed_png
    task.destination_path = tex_dest
    task.destination_name = tex_name
    task.replace_existing = True
    task.automated = True
    task.save = True
    unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])

    tex = unreal.load_asset(f"{tex_dest}/{tex_name}")
    tex.set_editor_property("srgb", False)
    tex.set_editor_property("filter", unreal.TextureFilter.TF_NEAREST)
    tex.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_HDR)
    unreal.EditorAssetLibrary.save_loaded_asset(tex)

    decode_mat = unreal.load_asset("/Game/TheWhisperingWilds/World/Terrain/M_HeightmapDecodeToRT")
    w_px = int(meta["processing"]["target_resolution_px"])
    rt = unreal.RenderingLibrary.create_render_target2d(
        unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world(),
        w_px, w_px, unreal.TextureRenderTargetFormat.RTF_RGBA16F
    )
    mid = unreal.MaterialLibrary.create_dynamic_material_instance(
        unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world(),
        decode_mat
    )
    mid.set_texture_parameter_value("HeightPacked", tex)
    w = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
    unreal.RenderingLibrary.draw_material_to_render_target(w, rt, mid)

    eas = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    ls = next((a for a in eas.get_all_level_actors() if isinstance(a, unreal.Landscape)), None)
    if ls is None:
        raise RuntimeError("No Landscape actor found in current map")

    scale_xy = float(meta["unreal"]["actor_scale_xy"])
    scale_z = float(meta["unreal"]["actor_scale_z"])
    loc_z = float(meta["unreal"]["actor_location_z_m"]) * 100.0
    extent_half = float(meta["unreal"]["extent_m"]) * 50.0
    ls.set_actor_location(unreal.Vector(-extent_half, -extent_half, loc_z), False, False)
    ls.set_actor_scale3d(unreal.Vector(scale_xy, scale_xy, scale_z))
    ok = ls.landscape_import_heightmap_from_render_target(rt, False)
    return {"region_id": region_id, "imported": bool(ok), "z_scale": scale_z, "z_cm": loc_z}
