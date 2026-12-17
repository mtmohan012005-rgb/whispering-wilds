"""Procedural proxy vegetation meshes for the Nilgiris Stage 4B test region.

These are ORIGINAL, temporary stand-in meshes generated from primitives. They are
NOT photo-scanned or licensed third-party vegetation. Every asset name and the
Stage 4B verification report must mark them as TEMP PROXY art. They exist so the
PCG / wind / biome pipeline can be built and measured before final art arrives.

Output: WorldData/Generated/Vegetation/*.obj (Z-up, centimetres, two material
groups per mesh: "bark"/"rock"/"leaf").
"""

from __future__ import annotations

import math
import os
import random

OUT_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Generated",
    "Vegetation",
)


class Mesh:
    def __init__(self) -> None:
        self.groups: dict[str, tuple[list, list]] = {}

    def group(self, name: str):
        if name not in self.groups:
            self.groups[name] = ([], [])
        return self.groups[name]

    def verts(self, name: str, points):
        verts, _ = self.group(name)
        base = len(verts)
        verts.extend(points)
        return base

    def faces(self, name: str, faces):
        _, out = self.group(name)
        out.extend(faces)

    # ---- primitives -----------------------------------------------------
    def cylinder(self, name, r0, r1, z0, z1, segs=8, cx=0.0, cy=0.0, cap=True):
        ring0, ring1 = [], []
        for i in range(segs):
            a = 2.0 * math.pi * i / segs
            ring0.append((cx + r0 * math.cos(a), cy + r0 * math.sin(a), z0))
            ring1.append((cx + r1 * math.cos(a), cy + r1 * math.sin(a), z1))
        b = self.verts(name, ring0 + ring1)
        for i in range(segs):
            j = (i + 1) % segs
            self.faces(name, [(b + i, b + j, b + segs + j, b + segs + i)])
        if cap and r1 > 0.01:
            c = self.verts(name, [(cx, cy, z1)])
            for i in range(segs):
                j = (i + 1) % segs
                self.faces(name, [(c, b + segs + i, b + segs + j)])

    def cone(self, name, r, z0, z1, segs=8, cx=0.0, cy=0.0):
        ring = []
        for i in range(segs):
            a = 2.0 * math.pi * i / segs
            ring.append((cx + r * math.cos(a), cy + r * math.sin(a), z0))
        b = self.verts(name, ring)
        apex = self.verts(name, [(cx, cy, z1)])
        for i in range(segs):
            j = (i + 1) % segs
            self.faces(name, [(b + i, b + j, apex)])
        c = self.verts(name, [(cx, cy, z0)])
        for i in range(segs):
            j = (i + 1) % segs
            self.faces(name, [(c, b + j, b + i)])

    def sphere(self, name, cx, cy, cz, r, rings=5, segs=8, squash=1.0, jitter=0.0, rng=None):
        rows = []
        for ring in range(1, rings):
            phi = math.pi * ring / rings
            rr = r * math.sin(phi)
            zz = r * math.cos(phi) * squash
            row = []
            for i in range(segs):
                a = 2.0 * math.pi * i / segs
                j = 1.0 + (rng.uniform(-jitter, jitter) if rng and jitter else 0.0)
                row.append((cx + rr * math.cos(a) * j, cy + rr * math.sin(a) * j, cz + zz * j))
            rows.append(row)
        b = self.verts(name, [p for row in rows for p in row])
        for r in range(len(rows) - 1):
            for i in range(segs):
                j = (i + 1) % segs
                self.faces(name, [(
                    b + r * segs + i, b + r * segs + j,
                    b + (r + 1) * segs + j, b + (r + 1) * segs + i,
                )])
        top = self.verts(name, [(cx, cy, cz + r * squash)])
        bot = self.verts(name, [(cx, cy, cz - r * squash)])
        for i in range(segs):
            j = (i + 1) % segs
            self.faces(name, [(top, b + i, b + j)])
            last = b + (len(rows) - 1) * segs
            self.faces(name, [(bot, last + j, last + i)])

    def blade(self, name, x, y, z, yaw, height, width, bend, segments=3):
        rows = []
        for s in range(segments + 1):
            t = s / segments
            h = height * t
            w = width * (1.0 - 0.85 * t)
            off = bend * t * t
            cy, sy = math.cos(yaw), math.sin(yaw)
            px, py = -sy * w, cy * w
            bx, by = x + cy * off, y + sy * off
            rows.append(((bx - px, by - py, z + h), (bx + px, by + py, z + h)))
        pts = [p for row in rows for p in row]
        b = self.verts(name, pts)
        for s in range(segments):
            i0 = b + s * 2
            i1 = b + (s + 1) * 2
            self.faces(name, [(i0, i0 + 1, i1 + 1, i1)])


def tree_conifer() -> Mesh:
    m = Mesh()
    m.cylinder("bark", 24, 10, 0, 1050, 8)
    m.cone("leaf", 310, 620, 1180, 8)
    m.cone("leaf", 245, 985, 1420, 8)
    m.cone("leaf", 160, 1240, 1640, 8)
    return m


def tree_broadleaf() -> Mesh:
    m = Mesh()
    m.cylinder("bark", 32, 16, 0, 680, 10)
    m.cylinder("bark", 14, 8, 500, 940, 6, cx=120, cy=40)
    m.sphere("leaf", 0, 0, 930, 360, rings=5, segs=9, squash=0.72)
    m.sphere("leaf", 230, 170, 840, 250, rings=4, segs=8, squash=0.7)
    m.sphere("leaf", -210, -130, 880, 265, rings=4, segs=8, squash=0.7)
    m.sphere("leaf", 30, -20, 1160, 235, rings=4, segs=8, squash=0.75)
    return m


def tree_snag() -> Mesh:
    m = Mesh()
    m.cylinder("bark", 30, 7, 0, 920, 7)
    m.cylinder("bark", 7, 3, 620, 900, 5, cx=90, cy=30)
    m.cylinder("bark", 5, 2, 700, 860, 4, cx=-70, cy=-40)
    return m


def shrub() -> Mesh:
    m = Mesh()
    m.sphere("leaf", 0, 0, 95, 115, rings=4, segs=8, squash=0.8)
    m.sphere("leaf", 70, 40, 150, 95, rings=4, segs=7, squash=0.8)
    m.sphere("leaf", -60, -35, 135, 100, rings=4, segs=7, squash=0.8)
    return m


def fern() -> Mesh:
    m = Mesh()
    rng = random.Random(7)
    for i in range(12):
        yaw = 2.0 * math.pi * i / 12 + rng.uniform(-0.12, 0.12)
        length = rng.uniform(70.0, 110.0)
        for s in range(4):
            t0 = s / 4.0
            t1 = (s + 1) / 4.0
            r0 = length * t0
            r1 = length * t1
            z0 = 8.0 + 70.0 * t0 - 55.0 * t0 * t0
            z1 = 8.0 + 70.0 * t1 - 55.0 * t1 * t1
            w0 = 16.0 * (1.0 - 0.6 * t0)
            w1 = 16.0 * (1.0 - 0.6 * t1)
            cy, sy = math.cos(yaw), math.sin(yaw)
            px, py = -sy, cy
            p = [
                (cy * r0 - px * w0, sy * r0 - py * w0, z0),
                (cy * r0 + px * w0, sy * r0 + py * w0, z0),
                (cy * r1 + px * w1, sy * r1 + py * w1, z1),
                (cy * r1 - px * w1, sy * r1 - py * w1, z1),
            ]
            b = m.verts("leaf", p)
            m.faces("leaf", [(b, b + 1, b + 2, b + 3)])
    return m


def grass_clump() -> Mesh:
    m = Mesh()
    rng = random.Random(11)
    for i in range(22):
        ang = rng.uniform(0.0, 2.0 * math.pi)
        rad = rng.uniform(0.0, 34.0)
        x, y = math.cos(ang) * rad, math.sin(ang) * rad
        yaw = rng.uniform(0.0, 2.0 * math.pi)
        m.blade("leaf", x, y, 0.0, yaw, rng.uniform(42.0, 92.0), rng.uniform(3.0, 5.0),
                rng.uniform(8.0, 20.0), segments=3)
    return m


def rock() -> Mesh:
    m = Mesh()
    m.sphere("rock", 0, 0, 58, 130, rings=5, segs=9, squash=0.62, jitter=0.18, rng=random.Random(3))
    return m


def fallen_log() -> Mesh:
    m = Mesh()
    m.cylinder("bark", 34, 26, 0, 560, 8)
    # rotate to lie along X by writing vertices already rotated
    verts, faces = m.groups["bark"]
    rotated = [(z, x, y) for (x, y, z) in verts]
    m.groups["bark"] = (rotated, faces)
    return m


def write_obj(path: str, mesh: Mesh) -> None:
    lines = ["# TEMP PROXY vegetation - original procedural geometry - The Whispering Wilds"]
    lines.append("# Units: centimetres, Z up. Not scanned or third-party art.")
    index = 1
    for name, (verts, faces) in mesh.groups.items():
        lines.append("usemtl " + name)
        for x, y, z in verts:
            lines.append("v %.4f %.4f %.4f" % (x, y, z))
        for face in faces:
            lines.append("f " + " ".join(str(index + i) for i in face))
        index += len(verts)
    with open(path, "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines) + "\n")


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    items = {
        "SM_Veg_Conifer_TEMP": tree_conifer(),
        "SM_Veg_Broadleaf_TEMP": tree_broadleaf(),
        "SM_Veg_Snag_TEMP": tree_snag(),
        "SM_Veg_Shrub_TEMP": shrub(),
        "SM_Veg_Fern_TEMP": fern(),
        "SM_Veg_Grass_TEMP": grass_clump(),
        "SM_Veg_Rock_TEMP": rock(),
        "SM_Veg_Log_TEMP": fallen_log(),
    }
    for name, mesh in items.items():
        path = os.path.join(OUT_DIR, name + ".obj")
        write_obj(path, mesh)
        tris = sum(len(f) - 2 for _, (_, faces) in mesh.groups.items() for f in faces)
        print("%-28s %s  faces=%d" % (name, path, tris))


if __name__ == "__main__":
    main()
