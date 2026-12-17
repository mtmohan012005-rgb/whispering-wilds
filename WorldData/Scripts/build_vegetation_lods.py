"""Author the LOD1..LOD4 geometry for the TEMP proxy vegetation meshes.

The engine reduction path (`EditorStaticMeshLibrary.set_lods`) clamps these very
small proxy meshes at ~64 triangles, so it cannot produce a real LOD chain or an
impostor. This script instead emits explicit, hand-authored OBJ detail levels
with the same material groups as LOD0 ("bark" / "leaf" / "rock"), including a
crossed-quad billboard for LOD4. `stage4c_lod_pipeline.py` imports them with
`import_lod`.

Every level is generated from the same primitives that built the proxies, so
silhouette and pivot stay consistent. Output:
    WorldData/Generated/Vegetation/LOD/<mesh>_LOD<k>.obj
"""

from __future__ import annotations

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from build_vegetation_proxies import Mesh, write_obj  # noqa: E402

OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Generated",
    "Vegetation",
    "LOD",
)


def billboard(m: Mesh, height: float, width: float, material: str,
              trunk_height: float = 0.0, trunk_width: float = 0.0) -> None:
    """Two crossed vertical quads (4 triangles) plus an optional trunk card."""
    half_w = width * 0.5
    for yaw_axis in (0, 1):
        if yaw_axis == 0:
            quad = [(-half_w, 0.0, 0.0), (half_w, 0.0, 0.0),
                    (half_w, 0.0, height), (-half_w, 0.0, height)]
        else:
            quad = [(0.0, -half_w, 0.0), (0.0, half_w, 0.0),
                    (0.0, half_w, height), (0.0, -half_w, height)]
        b = m.verts(material, quad)
        m.faces(material, [(b, b + 1, b + 2), (b, b + 2, b + 3)])
    if trunk_height > 0.0 and trunk_width > 0.0:
        hw = trunk_width * 0.5
        quad = [(-hw, 0.0, 0.0), (hw, 0.0, 0.0),
                (hw, 0.0, trunk_height), (-hw, 0.0, trunk_height)]
        b = m.verts("bark", quad)
        m.faces("bark", [(b, b + 1, b + 2), (b, b + 2, b + 3)])


def conifer(level: int) -> Mesh:
    m = Mesh()
    if level == 1:
        m.cylinder("bark", 22, 12, 0, 1050, 6)
        m.cone("leaf", 300, 640, 1180, 6)
        m.cone("leaf", 235, 990, 1420, 6)
        m.cone("leaf", 150, 1250, 1640, 6)
    elif level == 2:
        m.cylinder("bark", 20, 14, 0, 1000, 4)
        m.cone("leaf", 290, 640, 1250, 5)
        m.cone("leaf", 170, 1150, 1640, 5)
    elif level == 3:
        m.cylinder("bark", 18, 14, 0, 950, 3)
        m.cone("leaf", 250, 700, 1600, 4)
    else:
        billboard(m, 1640.0, 620.0, "leaf", 950.0, 40.0)
    return m


def broadleaf(level: int) -> Mesh:
    m = Mesh()
    if level == 1:
        m.cylinder("bark", 28, 16, 0, 680, 8)
        m.cylinder("bark", 12, 8, 500, 940, 5, cx=120, cy=40)
        m.sphere("leaf", 0, 0, 930, 355, rings=4, segs=7, squash=0.72)
        m.sphere("leaf", 200, 150, 860, 240, rings=4, segs=6, squash=0.7)
    elif level == 2:
        m.cylinder("bark", 26, 16, 0, 700, 5)
        m.sphere("leaf", 0, 0, 950, 380, rings=4, segs=6, squash=0.74)
        m.sphere("leaf", 170, 120, 830, 210, rings=3, segs=5, squash=0.7)
    elif level == 3:
        m.cylinder("bark", 24, 16, 0, 720, 4)
        m.sphere("leaf", 0, 0, 950, 370, rings=3, segs=5, squash=0.75)
    else:
        billboard(m, 1400.0, 1000.0, "leaf", 720.0, 44.0)
    return m


def snag(level: int) -> Mesh:
    m = Mesh()
    if level == 1:
        m.cylinder("bark", 26, 8, 0, 920, 5)
        m.cylinder("bark", 6, 3, 620, 900, 4, cx=90, cy=30)
        m.cylinder("bark", 4, 2, 700, 860, 3, cx=-70, cy=-40)
    elif level == 2:
        m.cylinder("bark", 24, 9, 0, 920, 4)
        m.cylinder("bark", 5, 2, 620, 900, 3, cx=90, cy=30)
    elif level == 3:
        m.cylinder("bark", 22, 10, 0, 920, 3)
    else:
        billboard(m, 920.0, 220.0, "bark")
    return m


def shrub(level: int) -> Mesh:
    m = Mesh()
    if level == 1:
        m.sphere("leaf", 0, 0, 95, 112, rings=4, segs=6, squash=0.8)
        m.sphere("leaf", 68, 38, 148, 92, rings=3, segs=5, squash=0.8)
        m.sphere("leaf", -58, -34, 132, 96, rings=3, segs=5, squash=0.8)
    elif level == 2:
        m.sphere("leaf", 0, 0, 105, 128, rings=3, segs=6, squash=0.8)
        m.sphere("leaf", 66, 36, 150, 88, rings=3, segs=4, squash=0.8)
    elif level == 3:
        m.sphere("leaf", 0, 0, 110, 135, rings=3, segs=4, squash=0.8)
    else:
        billboard(m, 300.0, 320.0, "leaf")
    return m


def fern(level: int) -> Mesh:
    m = Mesh()
    if level == 1:
        for i in range(8):
            yaw = 2.0 * 3.141592653589793 * i / 8
            for s in range(2):
                t0, t1 = s / 2.0, (s + 1) / 2.0
                r0, r1 = 95.0 * t0, 95.0 * t1
                z0 = 8.0 + 62.0 * t0 - 42.0 * t0 * t0
                z1 = 8.0 + 62.0 * t1 - 42.0 * t1 * t1
                w0, w1 = 14.0 * (1.0 - 0.6 * t0), 14.0 * (1.0 - 0.6 * t1)
                import math
                cy, sy = math.cos(yaw), math.sin(yaw)
                px, py = -sy, cy
                p = [(cy * r0 - px * w0, sy * r0 - py * w0, z0),
                     (cy * r0 + px * w0, sy * r0 + py * w0, z0),
                     (cy * r1 + px * w1, sy * r1 + py * w1, z1),
                     (cy * r1 - px * w1, sy * r1 - py * w1, z1)]
                b = m.verts("leaf", p)
                m.faces("leaf", [(b, b + 1, b + 2, b + 3)])
    elif level == 2:
        for i in range(6):
            import math
            yaw = 2.0 * 3.141592653589793 * i / 6
            cy, sy = math.cos(yaw), math.sin(yaw)
            px, py = -sy, cy
            p = [(0.0, 0.0, 6.0), (cy * 92.0 + px * 15.0, sy * 92.0 + py * 15.0, 14.0),
                 (cy * 92.0 - px * 15.0, sy * 92.0 - py * 15.0, 14.0),
                 (0.0, 0.0, 34.0)]
            b = m.verts("leaf", p)
            m.faces("leaf", [(b, b + 1, b + 3), (b, b + 3, b + 2)])
    elif level == 3:
        for i in range(5):
            import math
            yaw = 2.0 * 3.141592653589793 * i / 5
            cy, sy = math.cos(yaw), math.sin(yaw)
            px, py = -sy, cy
            p = [(-px * 10.0, -py * 10.0, 6.0), (cy * 84.0 + px * 12.0, sy * 84.0 + py * 12.0, 16.0),
                 (cy * 84.0 - px * 12.0, sy * 84.0 - py * 12.0, 16.0), (px * 10.0, py * 10.0, 6.0)]
            b = m.verts("leaf", p)
            m.faces("leaf", [(b, b + 1, b + 2, b + 3)])
    else:
        billboard(m, 96.0, 170.0, "leaf")
    return m


def grass(level: int) -> Mesh:
    m = Mesh()
    import math
    import random
    rng = random.Random(11)
    count = {1: 14, 2: 8, 3: 4}.get(level, 0)
    segments = {1: 2, 2: 1, 3: 1}.get(level, 1)
    if level == 4:
        billboard(m, 92.0, 120.0, "leaf")
        return m
    for i in range(count):
        ang = rng.uniform(0.0, 2.0 * math.pi)
        rad = rng.uniform(0.0, 30.0)
        m.blade("leaf", math.cos(ang) * rad, math.sin(ang) * rad, 0.0,
                rng.uniform(0.0, 2.0 * math.pi), rng.uniform(48.0, 90.0),
                rng.uniform(3.0, 5.0), rng.uniform(8.0, 18.0), segments=segments)
    return m


def rock(level: int) -> Mesh:
    m = Mesh()
    if level == 1:
        m.sphere("rock", 0, 0, 58, 128, rings=4, segs=7, squash=0.62, jitter=0.12,
                 rng=__import__("random").Random(3))
    elif level == 2:
        m.sphere("rock", 0, 0, 58, 126, rings=3, segs=5, squash=0.62, jitter=0.08,
                 rng=__import__("random").Random(3))
    elif level == 3:
        m.sphere("rock", 0, 0, 58, 124, rings=2, segs=5, squash=0.62)
    else:
        billboard(m, 170.0, 235.0, "rock")
    return m


def fallen_log(level: int) -> Mesh:
    m = Mesh()
    if level == 1:
        m.cylinder("bark", 32, 26, 0, 560, 6)
    elif level == 2:
        m.cylinder("bark", 32, 26, 0, 560, 4)
    elif level == 3:
        m.cylinder("bark", 32, 26, 0, 560, 3)
    else:
        billboard(m, 560.0, 120.0, "bark")
    if level < 4:
        verts, faces = m.groups["bark"]
        m.groups["bark"] = ([(z, x, y) for (x, y, z) in verts], faces)
    else:
        # billboard already built upright; rotate its two axes to lie on the ground
        # along X so the impostor matches the fallen-log silhouette
        verts, faces = m.groups["bark"]
        m.groups["bark"] = ([(z, y, x) for (x, y, z) in verts], faces)
    return m


BUILDERS = {
    "SM_Veg_Conifer_TEMP": conifer,
    "SM_Veg_Broadleaf_TEMP": broadleaf,
    "SM_Veg_Snag_TEMP": snag,
    "SM_Veg_Shrub_TEMP": shrub,
    "SM_Veg_Fern_TEMP": fern,
    "SM_Veg_Grass_TEMP": grass,
    "SM_Veg_Rock_TEMP": rock,
    "SM_Veg_Log_TEMP": fallen_log,
}


def tri_count(mesh: Mesh) -> int:
    return sum(len(f) - 2 for _, (_, faces) in mesh.groups.items() for f in faces)


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    summary = {}
    for name, builder in BUILDERS.items():
        levels = {}
        for level in (1, 2, 3, 4):
            mesh = builder(level)
            path = os.path.join(OUT_DIR, "%s_LOD%d.obj" % (name, level))
            write_obj(path, mesh)
            levels[level] = tri_count(mesh)
            print("%-26s LOD%d tris=%3d  %s" % (name, level, levels[level], path))
        summary[name] = levels
    return summary


if __name__ == "__main__":
    main()
