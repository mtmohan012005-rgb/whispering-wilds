"""Generate 6 multi-LOD Stage 5F Javadi Hills Static Mesh OBJs (Z-up cm, pivot at ground Z=0).

Meshes prioritized for Stage 5F Checkpoint 3:
  1. SM_JVD_SandalwoodTree_A  (Santalum album, 3 LODs)
  2. SM_JVD_BambooCluster_A   (Dendrocalamus strictus / Bambusa bambos, 3 LODs)
  3. SM_JVD_TamarindTree_A    (Tamarindus indica, 3 LODs)
  4. SM_JVD_ScrubBush_A       (Dry Eastern Ghats scrub shrub, 3 LODs)
  5. SM_JVD_BlueGraniteRock_A (Bluish-grey granite outcrop, 3 LODs)
  6. SM_JVD_FallenLog_A       (Weathered dry-forest fallen log flush to ground, 2 LODs)
"""
import json
import math
import os
import random

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\JavadiHills\Meshes"
os.makedirs(OUT_DIR, exist_ok=True)


class JvdObjBuilder:
    def __init__(self) -> None:
        self.groups: dict[str, tuple[list, list, list, list]] = {}

    def _grp(self, mat: str):
        if mat not in self.groups:
            self.groups[mat] = ([], [], [], [])
        return self.groups[mat]

    @staticmethod
    def _sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
    @staticmethod
    def _add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
    @staticmethod
    def _mul(a, s): return (a[0] * s, a[1] * s, a[2] * s)
    @staticmethod
    def _cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
    @staticmethod
    def _norm(a):
        ln = math.sqrt(a[0] ** 2 + a[1] ** 2 + a[2] ** 2)
        return (0.0, 0.0, 1.0) if ln < 1e-8 else (a[0] / ln, a[1] / ln, a[2] / ln)

    def add_tube(self, mat: str, pts, radii, segs=7, uv_u=1.0, uv_v=0.005):
        pos, uvs, nrms, faces = self._grp(mat)
        rings = []
        v_cum = 0.0
        for i, p in enumerate(pts):
            tng = (
                self._norm(self._sub(pts[1], p)) if i == 0
                else (self._norm(self._sub(p, pts[-2])) if i == len(pts) - 1 else self._norm(self._sub(pts[i + 1], pts[i - 1])))
            )
            if i > 0:
                d = self._sub(p, pts[i - 1])
                v_cum += math.sqrt(d[0] ** 2 + d[1] ** 2 + d[2] ** 2)
            ref = (1.0, 0.0, 0.0) if abs(tng[2]) > 0.92 else (0.0, 0.0, 1.0)
            sa = self._norm(self._cross(ref, tng))
            sb = self._norm(self._cross(tng, sa))
            rad = radii[i]
            row = []
            for s in range(segs + 1):
                u = s / segs
                ang = 2.0 * math.pi * u
                nv = self._norm(self._add(self._mul(sa, math.cos(ang)), self._mul(sb, math.sin(ang))))
                vp = self._add(p, self._mul(nv, rad))
                row.append((len(pos), len(uvs), len(nrms)))
                pos.append(vp)
                uvs.append((u * uv_u, v_cum * uv_v))
                nrms.append(nv)
            rings.append(row)
        for i in range(len(pts) - 1):
            for s in range(segs):
                c00, c01, c10, c11 = rings[i][s], rings[i][s + 1], rings[i + 1][s], rings[i + 1][s + 1]
                faces.append((c00, c10, c11))
                faces.append((c00, c11, c01))

    def add_foliage_card(self, mat: str, center, yaw_rad, pitch_rad, width, height, bend=0.14):
        pos, uvs, nrms, faces = self._grp(mat)
        cy, sy = math.cos(yaw_rad), math.sin(yaw_rad)
        cp, sp = math.cos(pitch_rad), math.sin(pitch_rad)
        right = (-sy, cy, 0.0)
        up = (cy * sp, sy * sp, cp)
        nrm = (cy * cp, sy * cp, -sp)
        hw = width * 0.5
        grid = []
        for row, v in enumerate((0.0, 0.5, 1.0)):
            r_list = []
            for _, (u, rx) in enumerate(((0.0, -hw), (1.0, hw))):
                p = self._add(center, self._mul(right, rx))
                p = self._add(p, self._mul(up, (v - 0.15) * height))
                if row == 1:
                    p = self._add(p, self._mul(nrm, -height * bend))
                r_list.append((len(pos), len(uvs), len(nrms)))
                pos.append(p)
                uvs.append((u, 1.0 - v))
                nrms.append(nrm)
            grid.append(r_list)
        for row in range(2):
            a0, a1 = grid[row]
            b0, b1 = grid[row + 1]
            faces.append((a0, a1, b1))
            faces.append((a0, b1, b0))

    def add_crossed_tuft(self, mat: str, center, width, height, blades=3, yaw_off=0.0):
        for i in range(blades):
            self.add_foliage_card(
                mat, center, yaw_off + i * (math.pi / blades), 0.34 + (i % 2) * 0.18, width, height, bend=0.12
            )

    def add_deformed_rock(self, mat: str, rx, ry, rz, rings, slices, seed):
        pos, uvs, nrms, faces = self._grp(mat)
        rng = random.Random(seed)
        phase = rng.uniform(0.0, 6.28)
        v_grid = []
        for ir in range(rings + 1):
            phi = -math.pi * 0.5 + math.pi * (ir / rings)
            cp, sp = math.cos(phi), math.sin(phi)
            row = []
            for is_ in range(slices + 1):
                u = is_ / slices
                th = 2.0 * math.pi * u
                ct, st = math.cos(th), math.sin(th)
                disp = 1.0 + 0.18 * math.sin(3 * th + phase) * cp + 0.12 * math.cos(2 * phi - 0.4)
                # Slightly flattened bottom so boulders seat cleanly without floating
                z_val = rz * disp * sp
                if z_val < -rz * 0.55:
                    z_val = -rz * 0.55
                vp = (rx * disp * cp * ct, ry * disp * cp * st, z_val)
                nv = self._norm((vp[0] / rx, vp[1] / ry, vp[2] / rz))
                row.append((len(pos), len(uvs), len(nrms)))
                pos.append(vp)
                uvs.append((u * 2.0, ir / rings))
                nrms.append(nv)
            v_grid.append(row)
        for ir in range(rings):
            for is_ in range(slices):
                a, b = v_grid[ir][is_], v_grid[ir][is_ + 1]
                c, d = v_grid[ir + 1][is_], v_grid[ir + 1][is_ + 1]
                # Outward CCW winding for right-handed sphere (+phi x +theta points inward)
                faces.append((a, b, d))
                faces.append((a, d, c))

    def save(self, path: str) -> int:
        total_tris = 0
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write("# Stage 5F Javadi Hills Mesh\n")
            vo = to = no = 1
            for mat, (pos, uvs, nrms, faces) in self.groups.items():
                for p in pos:
                    f.write(f"v {p[0]:.3f} {p[1]:.3f} {p[2]:.3f}\n")
                for uv in uvs:
                    f.write(f"vt {uv[0]:.4f} {uv[1]:.4f}\n")
                for n in nrms:
                    f.write(f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}\n")
                f.write(f"usemtl {mat}\n")
                for a, b, c in faces:
                    f.write(
                        f"f {a[0]+vo}/{a[1]+to}/{a[2]+no} "
                        f"{b[0]+vo}/{b[1]+to}/{b[2]+no} "
                        f"{c[0]+vo}/{c[1]+to}/{c[2]+no}\n"
                    )
                total_tris += len(faces)
                vo += len(pos)
                to += len(uvs)
                no += len(nrms)
        return total_tris


def make_sandalwood_tree(lod: int) -> JvdObjBuilder:
    """Santalum album: slender 6.5-7.5 m evergreen/semi-deciduous crown with drooping airy shoots."""
    b = JvdObjBuilder()
    t_seg = [7, 5, 4][lod]
    b.add_tube("bark", [(0, 0, -50), (3, 2, 130), (-4, 5, 290), (2, -2, 430)], [19, 15, 11.5, 8], segs=t_seg)
    arms = [(0.15, 145, 560), (2.25, 155, 580), (4.35, 140, 545)]
    if lod == 0:
        arms.append((1.2, 120, 645))
        arms.append((3.4, 115, 625))
    for i, (ang, r_out, ht) in enumerate(arms):
        pts = [
            (0, 0, 310),
            (math.cos(ang) * r_out * 0.58, math.sin(ang) * r_out * 0.58, 455),
            (math.cos(ang) * r_out, math.sin(ang) * r_out, ht),
        ]
        b.add_tube("bark", pts, [8.0, 5.2, 2.5], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[285, 305, 325][lod], height=[255, 270, 285][lod], blades=[3, 2, 1][lod], yaw_off=i * 0.72)
    b.add_crossed_tuft("leaf", (0, 0, 680), width=335, height=275, blades=[3, 2, 1][lod], yaw_off=0.35)
    return b


def make_bamboo_cluster(lod: int) -> JvdObjBuilder:
    """Dendrocalamus strictus / Bambusa bambos: 9 arching olive-gold culms (6 at LOD1, 4 at LOD2)."""
    b = JvdObjBuilder()
    rng = random.Random(961)
    n_culms = [9, 6, 4][lod]
    segs = [5, 4, 3][lod]
    for i in range(n_culms):
        ang = (2.0 * math.pi * i / n_culms) + rng.uniform(-0.18, 0.18)
        r0 = rng.uniform(14.0, 48.0)
        lean = rng.uniform(145.0, 265.0)
        ht = rng.uniform(620.0, 860.0)
        bx, by = math.cos(ang) * r0, math.sin(ang) * r0
        pts = [
            (bx, by, -45.0),
            (bx + math.cos(ang) * lean * 0.18, by + math.sin(ang) * lean * 0.18, ht * 0.34),
            (bx + math.cos(ang) * lean * 0.54, by + math.sin(ang) * lean * 0.54, ht * 0.70),
            (bx + math.cos(ang) * lean, by + math.sin(ang) * lean, ht),
        ]
        b.add_tube("culm", pts, [6.2, 5.2, 3.8, 2.0], segs=segs, uv_u=1.0, uv_v=0.008)
        # Feathery upper leaf tufts
        b.add_crossed_tuft("leaf", pts[2], width=[195, 210, 225][lod], height=[165, 180, 195][lod], blades=[2, 2, 1][lod], yaw_off=ang)
        b.add_crossed_tuft("leaf", pts[3], width=[225, 240, 260][lod], height=[190, 205, 220][lod], blades=[3, 2, 1][lod], yaw_off=ang + 0.5)
    return b


def make_tamarind_tree(lod: int) -> JvdObjBuilder:
    """Tamarindus indica: stout gnarled 11-13 m wide umbrella canopy characteristic of Jamunamarathur."""
    b = JvdObjBuilder()
    t_seg = [7, 5, 4][lod]
    b.add_tube("bark", [(0, 0, -65), (8, -5, 170), (-6, 8, 370), (3, 2, 560)], [48, 38, 31, 22], segs=t_seg)
    arms = [(0.1, 340, 810), (1.35, 325, 860), (2.6, 355, 800), (3.85, 330, 845), (5.05, 345, 790)]
    if lod >= 1:
        arms = arms[::1] if lod == 1 else arms[:3]
    for i, (ang, r_out, ht) in enumerate(arms):
        pts = [
            (0, 0, 440),
            (math.cos(ang) * r_out * 0.55, math.sin(ang) * r_out * 0.55, 675),
            (math.cos(ang) * r_out, math.sin(ang) * r_out, ht),
        ]
        b.add_tube("bark", pts, [18, 12, 6], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[465, 490, 515][lod], height=[335, 355, 375][lod], blades=[3, 2, 1][lod], yaw_off=i * 0.65)
    b.add_crossed_tuft("leaf", (0, 0, 995), width=550, height=360, blades=[3, 2, 2][lod], yaw_off=0.3)
    return b


def make_scrub_bush(lod: int) -> JvdObjBuilder:
    """Compact Eastern Ghats thorny scrub shrub (1.5-1.9 m tall, NoCollision)."""
    b = JvdObjBuilder()
    blades = [3, 2, 1][lod]
    offs = [(0, 0, 6), (55, -34, 18), (-52, 32, 16)] if lod == 0 else [(0, 0, 10)]
    for i, p in enumerate(offs):
        b.add_crossed_tuft("scrub", p, width=[165, 180, 195][lod], height=[145, 160, 175][lod], blades=blades, yaw_off=i * 1.05)
    return b


def make_blue_granite_rock(lod: int) -> JvdObjBuilder:
    """Characteristic Javadi bluish-grey granite outcrop."""
    b = JvdObjBuilder()
    rings = [7, 5, 3][lod]
    slices = [9, 6, 4][lod]
    b.add_deformed_rock("rock", 265, 205, 185, rings, slices, seed=971)
    return b


def make_fallen_log(lod: int) -> JvdObjBuilder:
    """Weathered dry-forest fallen timber log (~3.8 m) resting flush on Z=0."""
    b = JvdObjBuilder()
    segs = [7, 5][lod]
    pts = [(-190, 0, 26), (-70, 12, 24), (65, -8, 22), (185, 6, 18)]
    b.add_tube("log", pts, [28, 25, 21, 16], segs=segs, uv_u=1.0, uv_v=0.008)
    if lod == 0:
        b.add_tube("log", [(40, -6, 28), (78, -58, 48), (112, -88, 62)], [10, 6.5, 3.0], segs=5)
    return b


def make_exposed_roots(lod: int) -> JvdObjBuilder:
    """Gnarled radiating surface root flare cluster (~2.8 m span) for forest clearings and slopes."""
    b = JvdObjBuilder()
    segs = [6, 4][lod]
    n_roots = 5 if lod == 0 else 3
    for i in range(n_roots):
        ang = (2.0 * math.pi * i / n_roots) + 0.32 * math.sin(i * 2.1)
        ca, sa = math.cos(ang), math.sin(ang)
        pts = [
            (ca * 10, sa * 10, 42 - (i % 2) * 8),
            (ca * 58, sa * 58, 22),
            (ca * 112, sa * 112, 8),
            (ca * 155, sa * 155, -18),
        ]
        b.add_tube("bark", pts, [18, 13, 8.5, 4.0], segs=segs, uv_u=1.0, uv_v=0.009)
    # Central stump crown stub seated flush
    b.add_tube("bark", [(0, 0, -24), (3, -2, 22), (-2, 4, 58)], [30, 26, 20], segs=segs)
    return b


SPECS = {
    "SM_JVD_SandalwoodTree_A": (make_sandalwood_tree, 3),
    "SM_JVD_BambooCluster_A": (make_bamboo_cluster, 3),
    "SM_JVD_TamarindTree_A": (make_tamarind_tree, 3),
    "SM_JVD_ScrubBush_A": (make_scrub_bush, 3),
    "SM_JVD_BlueGraniteRock_A": (make_blue_granite_rock, 3),
    "SM_JVD_FallenLog_A": (make_fallen_log, 2),
    "SM_JVD_ExposedRoots_A": (make_exposed_roots, 2),
}

manifest = {}
for name, (fn, nlods) in SPECS.items():
    tris = []
    for lod in range(nlods):
        p = os.path.join(OUT_DIR, f"{name}_LOD{lod}.obj")
        tris.append(fn(lod).save(p))
    manifest[name] = {"lods": nlods, "tris": tris}

man_path = os.path.join(OUT_DIR, "javadi_meshes_manifest.json")
with open(man_path, "w", encoding="utf-8", newline="\n") as f:
    json.dump(manifest, f, indent=2)
print("JAVADI MESHES:", json.dumps(manifest, indent=2))
