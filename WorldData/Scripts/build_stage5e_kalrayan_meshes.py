"""Generate 10 multi-LOD Stage 5E Kalrayan Hills meshes (.obj in Z-up cm) + kalrayan_meshes_manifest.json."""

import json
import math
import os
import random

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\KalrayanHills\Meshes"
os.makedirs(OUT_DIR, exist_ok=True)


class KalrayanObjBuilder:
    def __init__(self) -> None:
        self.groups: dict[str, tuple[list, list, list, list]] = {}

    def _grp(self, mat: str) -> tuple[list, list, list, list]:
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
            tng = self._norm(self._sub(pts[1], p)) if i == 0 else (self._norm(self._sub(p, pts[-2])) if i == len(pts) - 1 else self._norm(self._sub(pts[i + 1], pts[i - 1])))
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
                pos.append(vp); uvs.append((u * uv_u, v_cum * uv_v)); nrms.append(nv)
            rings.append(row)
        for i in range(len(pts) - 1):
            for s in range(segs):
                c00, c01, c10, c11 = rings[i][s], rings[i][s + 1], rings[i + 1][s], rings[i + 1][s + 1]
                faces.append((c00, c10, c11)); faces.append((c00, c11, c01))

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
            for col, (u, rx) in enumerate(((0.0, -hw), (1.0, hw))):
                p = self._add(center, self._mul(right, rx))
                p = self._add(p, self._mul(up, (v - 0.15) * height))
                if row == 1:
                    p = self._add(p, self._mul(nrm, -height * bend))
                r_list.append((len(pos), len(uvs), len(nrms)))
                pos.append(p); uvs.append((u, 1.0 - v)); nrms.append(nrm)
            grid.append(r_list)
        for row in range(2):
            a0, a1 = grid[row]
            b0, b1 = grid[row + 1]
            faces.append((a0, a1, b1)); faces.append((a0, b1, b0))

    def add_crossed_tuft(self, mat: str, center, width, height, blades=3, yaw_off=0.0):
        for i in range(blades):
            self.add_foliage_card(mat, center, yaw_off + i * (math.pi / blades), 0.35 + (i % 2) * 0.18, width, height, bend=0.12)

    def add_box(self, mat: str, mn, mx):
        pos, uvs, nrms, faces = self._grp(mat)
        x0, y0, z0 = mn; x1, y1, z1 = mx
        quads = [
            ((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1), (0, 0, 1)),
            ((x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0), (0, 0, -1)),
            ((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), (0, -1, 0)),
            ((x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1), (0, 1, 0)),
            ((x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1), (-1, 0, 0)),
            ((x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1), (1, 0, 0)),
        ]
        for a, b, c, d, nv in quads:
            ni = len(nrms); nrms.append(nv)
            vi = [len(pos), len(pos) + 1, len(pos) + 2, len(pos) + 3]
            pos.extend([a, b, c, d])
            ti = len(uvs)
            uvs.extend([(0, 0), (1, 0), (1, 1), (0, 1)])
            faces.append(((vi[0], ti, ni), (vi[1], ti + 1, ni), (vi[2], ti + 2, ni)))
            faces.append(((vi[0], ti, ni), (vi[2], ti + 2, ni), (vi[3], ti + 3, ni)))

    def add_hip_roof(self, mat: str, x0, x1, y0, y1, z_eave, z_peak):
        pos, uvs, nrms, faces = self._grp(mat)
        xm, ym = 0.5 * (x0 + x1), 0.5 * (y0 + y1)
        inset = min(abs(x1 - x0), abs(y1 - y0)) * 0.22
        rx0, rx1 = xm - inset, xm + inset
        quads = [
            ((x0, y0, z_eave), (x1, y0, z_eave), (rx1, ym, z_peak), (rx0, ym, z_peak), (0.0, -0.45, 0.89)),
            ((x1, y1, z_eave), (x0, y1, z_eave), (rx0, ym, z_peak), (rx1, ym, z_peak), (0.0, 0.45, 0.89)),
        ]
        tris = [
            ((x0, y1, z_eave), (x0, y0, z_eave), (rx0, ym, z_peak), (-0.45, 0.0, 0.89)),
            ((x1, y0, z_eave), (x1, y1, z_eave), (rx1, ym, z_peak), (0.45, 0.0, 0.89)),
        ]
        for p0, p1, p2, p3, nv in quads:
            ni = len(nrms); nrms.append(nv)
            vi = len(pos); pos.extend([p0, p1, p2, p3])
            ti = len(uvs); uvs.extend([(0, 0), (2, 0), (1.6, 1.5), (0.4, 1.5)])
            faces.append(((vi, ti, ni), (vi + 1, ti + 1, ni), (vi + 2, ti + 2, ni)))
            faces.append(((vi, ti, ni), (vi + 2, ti + 2, ni), (vi + 3, ti + 3, ni)))
        for p0, p1, p2, nv in tris:
            ni = len(nrms); nrms.append(nv)
            vi = len(pos); pos.extend([p0, p1, p2])
            ti = len(uvs); uvs.extend([(0, 0), (2, 0), (1, 1.5)])
            faces.append(((vi, ti, ni), (vi + 1, ti + 1, ni), (vi + 2, ti + 2, ni)))

    def add_deformed_rock(self, mat: str, rx, ry, rz, rings, slices, seed):
        pos, uvs, nrms, faces = self._grp(mat)
        rng = random.Random(seed)
        phase = rng.uniform(0, 6.28)
        v_grid = []
        for ir in range(rings + 1):
            phi = -math.pi * 0.5 + math.pi * (ir / rings)
            cp, sp = math.cos(phi), math.sin(phi)
            row = []
            for is_ in range(slices + 1):
                u = is_ / slices
                th = 2.0 * math.pi * u
                ct, st = math.cos(th), math.sin(th)
                disp = 1.0 + 0.16 * math.sin(3 * th + phase) * cp + 0.11 * math.cos(2 * phi - 0.5)
                vp = (rx * disp * cp * ct, ry * disp * cp * st, rz * disp * sp)
                nv = self._norm((vp[0] / rx, vp[1] / ry, vp[2] / rz))
                row.append((len(pos), len(uvs), len(nrms)))
                pos.append(vp); uvs.append((u * 2.0, ir / rings)); nrms.append(nv)
            v_grid.append(row)
        for ir in range(rings):
            for is_ in range(slices):
                a, b = v_grid[ir][is_], v_grid[ir][is_ + 1]
                c, d = v_grid[ir + 1][is_], v_grid[ir + 1][is_ + 1]
                faces.append((a, c, d)); faces.append((a, d, b))

    def save(self, path: str) -> int:
        total_tris = 0
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write("# Stage 5E Kalrayan Hills Mesh\n")
            vo = to = no = 1
            for mat, (pos, uvs, nrms, faces) in self.groups.items():
                for p in pos: f.write(f"v {p[0]:.3f} {p[1]:.3f} {p[2]:.3f}\n")
                for uv in uvs: f.write(f"vt {uv[0]:.4f} {uv[1]:.4f}\n")
                for n in nrms: f.write(f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}\n")
                f.write(f"usemtl {mat}\n")
                for a, b, c in faces:
                    f.write(f"f {a[0]+vo}/{a[1]+to}/{a[2]+no} {b[0]+vo}/{b[1]+to}/{b[2]+no} {c[0]+vo}/{c[1]+to}/{c[2]+no}\n")
                total_tris += len(faces)
                vo += len(pos); to += len(uvs); no += len(nrms)
        return total_tris


def make_teak_tree(lod):
    b = KalrayanObjBuilder()
    t_seg = [7, 5, 4][lod]
    b.add_tube("bark", [(0, 0, -60), (4, 3, 240), (-3, 4, 560), (3, -2, 860)], [33, 26, 20, 12], segs=t_seg)
    arms = [(0.2, 215, 1050), (2.2, 225, 1070), (4.4, 205, 1020)]
    if lod == 0:
        arms.append((1.2, 165, 1170))
    for i, (ang, r_out, ht) in enumerate(arms):
        pts = [(0, 0, 640), (math.cos(ang) * r_out * 0.55, math.sin(ang) * r_out * 0.55, 860), (math.cos(ang) * r_out, math.sin(ang) * r_out, ht)]
        b.add_tube("bark", pts, [12, 7.5, 3.5], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[315, 345, 365][lod], height=[265, 285, 305][lod], blades=[3, 2, 2][lod], yaw_off=i * 0.8)
    b.add_crossed_tuft("leaf", (0, 0, 1210), width=385, height=305, blades=[3, 2, 2][lod], yaw_off=0.4)
    return b


def make_deciduous_tree(lod):
    b = KalrayanObjBuilder()
    t_seg = [7, 5, 4][lod]
    b.add_tube("bark", [(0, 0, -55), (5, -3, 155), (-6, 5, 380), (7, -4, 590)], [27, 21, 16, 10], segs=t_seg)
    arms = [(0, 245, 835, 12), (2.1, 235, 810, 11), (4.2, 220, 825, 11)]
    if lod == 0:
        arms.append((1.1, 175, 920, 8))
    rng = random.Random(301)
    for ang, r_out, h_top, r0 in arms:
        pts = [(-2, 2, 410), (math.cos(ang) * r_out * 0.55, math.sin(ang) * r_out * 0.55, 630), (math.cos(ang) * r_out, math.sin(ang) * r_out, h_top)]
        b.add_tube("bark", pts, [r0, r0 * 0.65, 3.5], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[280, 310, 340][lod], height=[235, 255, 275][lod], blades=[3, 2, 2][lod], yaw_off=rng.random() * 3.1)
    b.add_crossed_tuft("leaf", (0, 0, 945), width=350, height=270, blades=[3, 2, 2][lod], yaw_off=0.5)
    return b


def make_orchard_tree(lod):
    b = KalrayanObjBuilder()
    t_seg = [7, 5, 4][lod]
    b.add_tube("bark", [(0, 0, -60), (6, 4, 150), (-4, -3, 350), (2, 2, 540)], [34, 27, 22, 15], segs=t_seg)
    arms = [(0.3, 220, 740), (2.4, 210, 720), (4.5, 225, 760)]
    if lod == 0:
        arms.extend([(1.35, 175, 860), (3.6, 170, 850)])
    for i, (ang, r_out, ht) in enumerate(arms):
        pts = [(0, 0, 390), (math.cos(ang) * r_out * 0.55, math.sin(ang) * r_out * 0.55, 580), (math.cos(ang) * r_out, math.sin(ang) * r_out, ht)]
        b.add_tube("bark", pts, [12, 8, 4], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[265, 285, 310][lod], height=[230, 250, 270][lod], blades=[3, 2, 2][lod], yaw_off=i * 0.7)
    b.add_crossed_tuft("leaf", (0, 0, 890), width=335, height=265, blades=[3, 2, 2][lod], yaw_off=0.2)
    return b


def make_shola_tree(lod):
    b = KalrayanObjBuilder()
    t_seg = [6, 5, 4][lod]
    b.add_tube("bark", [(0, 0, -45), (14, 6, 120), (4, -8, 260)], [24, 17, 13], segs=t_seg)
    arms = [(0.1, 210, 415), (2.2, 225, 430), (4.3, 200, 405)]
    for i, (ang, r_out, ht) in enumerate(arms):
        pts = [(4, -6, 225), (math.cos(ang) * r_out * 0.6, math.sin(ang) * r_out * 0.6, 330), (math.cos(ang) * r_out, math.sin(ang) * r_out, ht)]
        b.add_tube("bark", pts, [10, 6.5, 3.0], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[225, 245, 270][lod], height=[175, 190, 210][lod], blades=[3, 2, 1][lod], yaw_off=i * 0.9)
    b.add_crossed_tuft("leaf", (0, 0, 470), width=265, height=200, blades=[3, 2, 1][lod], yaw_off=0.3)
    return b


def make_scrub_acacia(lod):
    b = KalrayanObjBuilder()
    blades = [3, 2, 1][lod]
    offs = [(0, 0, 6), (52, -26, 30), (-46, 36, 26)] if lod == 0 else [(0, 0, 12)]
    for i, p in enumerate(offs):
        b.add_crossed_tuft("scrub", p, width=[160, 175, 190][lod], height=[140, 155, 165][lod], blades=blades, yaw_off=i * 1.1)
    return b


def make_millet_plot(lod):
    b = KalrayanObjBuilder()
    b.add_box("soil", (-120, -80, -18), (120, 80, 18))
    rows = [(-75, 0), (0, 0), (75, 0)] if lod == 0 else [(0, 0)]
    for i, (cx, cy) in enumerate(rows):
        b.add_crossed_tuft("crop", (cx, cy, 14), width=125 if lod == 0 else 170, height=136, blades=[3, 2, 1][lod], yaw_off=i * 0.4)
    return b


def make_charnockite_rock(lod):
    b = KalrayanObjBuilder()
    rings = [7, 5, 3][lod]
    slices = [9, 6, 4][lod]
    b.add_deformed_rock("rock", 240, 190, 190, rings, slices, seed=911)
    return b


def make_malayali_hut(lod):
    b = KalrayanObjBuilder()
    b.add_box("stone", (-255, -205, -110), (255, 205, 28))
    b.add_box("plaster", (-225, -175, 28), (135, 175, 265))
    b.add_box("stone", (135, -175, 28), (245, 175, 44))
    for py in (-145, -48, 48, 145):
        b.add_box("timber", (215, py - 9, 44), (235, py + 9, 265))
    b.add_hip_roof("thatch", -270, 275, -210, 210, 260, 405)
    if lod == 0:
        b.add_box("timber", (133, -32, 44), (141, 32, 195))
        b.add_box("timber", (133, -130, 120), (141, -78, 188))
        b.add_box("timber", (133, 78, 120), (141, 130, 188))
    return b


def make_santhai_stall(lod):
    b = KalrayanObjBuilder()
    b.add_box("stone", (-265, -175, -90), (265, 175, 18))
    for px in (-225, 0, 225):
        for py in (-145, 145):
            b.add_box("timber", (px - 11, py - 11, 18), (px + 11, py + 11, 260))
    b.add_hip_roof("thatch", -285, 285, -195, 195, 255, 370)
    b.add_box("timber", (-180, -35, 18), (180, 35, 92))
    if lod == 0:
        b.add_box("timber", (55, -110, 18), (195, -55, 68))
        b.add_box("timber", (55, 55, 18), (195, 110, 68))
    return b


def make_dam_bund(lod):
    b = KalrayanObjBuilder()
    # Masonry gravity dam spillway & embankment block (20m long x 8m wide x 9m tall local cm)
    b.add_box("stone", (-1000, -420, -450), (1000, 420, 420))
    b.add_box("stone", (-1000, -260, 420), (1000, 260, 520))
    if lod == 0:
        for px in (-750, -250, 250, 750):
            b.add_box("stone", (px - 55, -240, 520), (px + 55, -175, 620))
            b.add_box("stone", (px - 55, 175, 520), (px + 55, 240, 620))
    return b


SPECS = {
    "SM_KAL_TeakTree_A": (make_teak_tree, 3),
    "SM_KAL_DeciduousTree_A": (make_deciduous_tree, 3),
    "SM_KAL_OrchardTree_A": (make_orchard_tree, 3),
    "SM_KAL_SholaTree_A": (make_shola_tree, 3),
    "SM_KAL_ScrubAcacia_A": (make_scrub_acacia, 3),
    "SM_KAL_MilletPlot_A": (make_millet_plot, 3),
    "SM_KAL_CharnockiteRock_A": (make_charnockite_rock, 3),
    "SM_KAL_MalayaliHut_A": (make_malayali_hut, 2),
    "SM_KAL_SanthaiStall": (make_santhai_stall, 2),
    "SM_KAL_DamBundSegment": (make_dam_bund, 2),
}

manifest = {}
for name, (fn, nlods) in SPECS.items():
    tris = []
    for lod in range(nlods):
        p = os.path.join(OUT_DIR, f"{name}_LOD{lod}.obj")
        tris.append(fn(lod).save(p))
    manifest[name] = {"lods": nlods, "tris": tris}

man_path = os.path.join(OUT_DIR, "kalrayan_meshes_manifest.json")
with open(man_path, "w", encoding="utf-8", newline="\n") as f:
    json.dump(manifest, f, indent=2)
print("KALRAYAN MESHES:", json.dumps(manifest, indent=2))
