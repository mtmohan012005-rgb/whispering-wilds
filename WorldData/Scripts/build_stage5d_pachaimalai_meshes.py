"""Generate 10 multi-LOD Stage 5D Pachaimalai Hills meshes (.obj in Z-up cm) + pachaimalai_meshes_manifest.json."""

import json
import math
import os
import random

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\Pachaimalai\Meshes"
os.makedirs(OUT_DIR, exist_ok=True)


class PachaimalaiObjBuilder:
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

    def add_deformed_rock(self, mat: str, rx, ry, rz, rings, slices, seed, rounded=True):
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
                disp = 1.0 + (0.12 if rounded else 0.18) * math.sin(3 * th + phase) * cp + 0.10 * math.cos(2 * phi - 0.5)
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
        with open(path, "w", encoding="utf-8") as f:
            f.write("# Stage 5D Pachaimalai Hills Mesh\n")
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


def make_sal_tree(lod):
    b = PachaimalaiObjBuilder()
    t_seg = [7, 5, 4][lod]
    # Straight towering Shorea / Eastern Ghats moist-forest trunk
    b.add_tube("bark", [(0, 0, -60), (4, 2, 220), (-3, 4, 520), (3, -2, 820)], [34, 27, 21, 13], segs=t_seg)
    arms = [(0.2, 210, 1020), (2.2, 220, 1040), (4.4, 200, 1000)]
    if lod == 0:
        arms.append((1.2, 160, 1140))
    for i, (ang, r_out, ht) in enumerate(arms):
        pts = [(0, 0, 620), (math.cos(ang) * r_out * 0.55, math.sin(ang) * r_out * 0.55, 840), (math.cos(ang) * r_out, math.sin(ang) * r_out, ht)]
        b.add_tube("bark", pts, [12, 7.5, 3.5], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[310, 340, 360][lod], height=[260, 280, 300][lod], blades=[3, 2, 2][lod], yaw_off=i * 0.8)
    b.add_crossed_tuft("leaf", (0, 0, 1180), width=380, height=300, blades=[3, 2, 2][lod], yaw_off=0.4)
    return b


def make_dry_deciduous(lod):
    b = PachaimalaiObjBuilder()
    t_seg = [7, 5, 4][lod]
    b.add_tube("bark", [(0, 0, -55), (5, -3, 155), (-6, 5, 380), (7, -4, 590)], [27, 21, 16, 10], segs=t_seg)
    arms = [(0, 250, 840, 12), (2.1, 235, 810, 11), (4.2, 225, 825, 11)]
    if lod == 0:
        arms.append((1.1, 175, 930, 8))
    rng = random.Random(201)
    for ang, r_out, h_top, r0 in arms:
        pts = [(-2, 2, 410), (math.cos(ang) * r_out * 0.55, math.sin(ang) * r_out * 0.55, 630), (math.cos(ang) * r_out, math.sin(ang) * r_out, h_top)]
        b.add_tube("bark", pts, [r0, r0 * 0.65, 3.5], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[280, 310, 340][lod], height=[235, 255, 275][lod], blades=[3, 2, 2][lod], yaw_off=rng.random() * 3.1)
    b.add_crossed_tuft("leaf", (0, 0, 950), width=350, height=270, blades=[3, 2, 2][lod], yaw_off=0.5)
    return b


def make_jackfruit_tree(lod):
    b = PachaimalaiObjBuilder()
    t_seg = [7, 5, 4][lod]
    b.add_tube("bark", [(0, 0, -60), (6, 4, 150), (-4, -3, 350), (2, 2, 540)], [36, 28, 23, 16], segs=t_seg)
    arms = [(0.3, 220, 740), (2.4, 210, 720), (4.5, 225, 760)]
    if lod == 0:
        arms.extend([(1.35, 175, 860), (3.6, 170, 850)])
    for i, (ang, r_out, ht) in enumerate(arms):
        pts = [(0, 0, 390), (math.cos(ang) * r_out * 0.55, math.sin(ang) * r_out * 0.55, 580), (math.cos(ang) * r_out, math.sin(ang) * r_out, ht)]
        b.add_tube("bark", pts, [13, 8, 4], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[260, 280, 310][lod], height=[230, 250, 270][lod], blades=[3, 2, 2][lod], yaw_off=i * 0.7)
    b.add_crossed_tuft("leaf", (0, 0, 890), width=340, height=270, blades=[3, 2, 2][lod], yaw_off=0.2)
    return b


def make_cashew_orchard(lod):
    b = PachaimalaiObjBuilder()
    t_seg = [6, 5, 4][lod]
    # Low twisted orchard trunk with wide spreading crown
    b.add_tube("bark", [(0, 0, -45), (12, 6, 110), (4, -8, 240)], [22, 16, 12], segs=t_seg)
    arms = [(0.1, 215, 390), (2.2, 225, 410), (4.3, 205, 385)]
    for i, (ang, r_out, ht) in enumerate(arms):
        pts = [(4, -6, 210), (math.cos(ang) * r_out * 0.6, math.sin(ang) * r_out * 0.6, 315), (math.cos(ang) * r_out, math.sin(ang) * r_out, ht)]
        b.add_tube("bark", pts, [10, 6.5, 3.0], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[225, 245, 270][lod], height=[175, 190, 210][lod], blades=[3, 2, 1][lod], yaw_off=i * 0.9)
    b.add_crossed_tuft("leaf", (0, 0, 445), width=265, height=195, blades=[3, 2, 1][lod], yaw_off=0.3)
    return b


def make_tapioca_plot(lod):
    b = PachaimalaiObjBuilder()
    b.add_box("soil", (-115, -75, -18), (115, 75, 18))
    rows = [(-72, 0), (0, 0), (72, 0)] if lod == 0 else [(0, 0)]
    for i, (cx, cy) in enumerate(rows):
        b.add_crossed_tuft("crop", (cx, cy, 14), width=120 if lod == 0 else 165, height=132, blades=[3, 2, 1][lod], yaw_off=i * 0.4)
    return b


def make_green_scrub(lod):
    b = PachaimalaiObjBuilder()
    blades = [3, 2, 1][lod]
    offs = [(0, 0, 5), (55, -28, 32), (-48, 38, 28)] if lod == 0 else [(0, 0, 12)]
    for i, p in enumerate(offs):
        b.add_crossed_tuft("scrub", p, width=[155, 170, 185][lod], height=[138, 150, 160][lod], blades=blades, yaw_off=i * 1.1)
    return b


def make_gneiss_outcrop(lod):
    b = PachaimalaiObjBuilder()
    rings = [7, 5, 3][lod]
    slices = [9, 6, 4][lod]
    b.add_deformed_rock("rock", 230, 180, 185, rings, slices, seed=811, rounded=True)
    return b


def make_malayali_hut(lod):
    b = PachaimalaiObjBuilder()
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


def make_eco_pavilion(lod):
    b = PachaimalaiObjBuilder()
    b.add_box("stone", (-250, -165, -90), (250, 165, 18))
    for px in (-215, 0, 215):
        for py in (-135, 135):
            b.add_box("timber", (px - 11, py - 11, 18), (px + 11, py + 11, 260))
    b.add_hip_roof("thatch", -270, 270, -185, 185, 255, 365)
    # Eco interpretation display board & benches
    b.add_box("timber", (-145, -18, 18), (-125, 18, 185))
    b.add_box("plaster", (-125, -4, 95), (25, 4, 175))
    if lod == 0:
        b.add_box("timber", (55, -80, 18), (185, -35, 68))
        b.add_box("timber", (55, 35, 18), (185, 80, 68))
    return b


def make_pillar_shrine(lod):
    b = PachaimalaiObjBuilder()
    b.add_box("stone", (-205, -205, -90), (205, 205, 22))
    b.add_box("stone", (-165, -165, 22), (165, 165, 45))
    for px in (-130, 130):
        for py in (-130, 130):
            b.add_box("stone", (px - 18, py - 18, 45), (px + 18, py + 18, 255))
    b.add_box("stone", (-180, -180, 255), (180, 180, 288))
    b.add_box("stone", (-105, -105, 288), (105, 105, 345))
    b.add_box("stone", (-54, -54, 345), (54, 54, 398))
    if lod == 0:
        b.add_box("stone", (-42, -42, 45), (42, 42, 138))
        b.add_box("timber", (-12, -12, 222), (12, 12, 255))
    return b


SPECS = {
    "SM_PCM_SalTree_A": (make_sal_tree, 3),
    "SM_PCM_DryDeciduous_A": (make_dry_deciduous, 3),
    "SM_PCM_JackfruitTree_A": (make_jackfruit_tree, 3),
    "SM_PCM_CashewOrchard_A": (make_cashew_orchard, 3),
    "SM_PCM_TapiocaPlot_A": (make_tapioca_plot, 3),
    "SM_PCM_GreenScrub_A": (make_green_scrub, 3),
    "SM_PCM_GneissOutcrop_A": (make_gneiss_outcrop, 3),
    "SM_PCM_MalayaliHut_A": (make_malayali_hut, 2),
    "SM_PCM_EcoPavilion": (make_eco_pavilion, 2),
    "SM_PCM_ForestPillarShrine": (make_pillar_shrine, 2),
}

manifest = {}
for name, (fn, nlods) in SPECS.items():
    tris = []
    for lod in range(nlods):
        p = os.path.join(OUT_DIR, f"{name}_LOD{lod}.obj")
        tris.append(fn(lod).save(p))
    manifest[name] = {"lods": nlods, "tris": tris}

man_path = os.path.join(OUT_DIR, "pachaimalai_meshes_manifest.json")
with open(man_path, "w", encoding="utf-8", newline="\n") as f:
    json.dump(manifest, f, indent=2)
print("PACHAIMALAI MESHES:", json.dumps(manifest, indent=2))
