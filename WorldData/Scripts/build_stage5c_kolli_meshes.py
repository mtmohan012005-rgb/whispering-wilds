"""Generate 9 multi-LOD Stage 5C Kolli Hills meshes (.obj in Z-up cm) + kolli_meshes_manifest.json."""

import json
import math
import os
import random

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\KolliHills\Meshes"
os.makedirs(OUT_DIR, exist_ok=True)


class KolliObjBuilder:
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
            if abs(nv[2]) > 0.5:
                uvs.extend([(0, 0), (1, 0), (1, 1), (0, 1)])
            else:
                uvs.extend([(0, 0), (1, 0), (1, 1), (0, 1)])
            faces.append(((vi[0], ti, ni), (vi[1], ti + 1, ni), (vi[2], ti + 2, ni)))
            faces.append(((vi[0], ti, ni), (vi[2], ti + 2, ni), (vi[3], ti + 3, ni)))

    def add_pitched_roof(self, mat: str, x0, x1, y0, y1, z_eave, z_peak):
        pos, uvs, nrms, faces = self._grp(mat)
        ym = 0.5 * (y0 + y1)
        for p0, p1, p2, p3, ny, nz in [
            ((x0, y0, z_eave), (x1, y0, z_eave), (x1, ym, z_peak), (x0, ym, z_peak), -0.45, 0.89),
            ((x1, y1, z_eave), (x0, y1, z_eave), (x0, ym, z_peak), (x1, ym, z_peak), 0.45, 0.89),
        ]:
            ni = len(nrms); nrms.append((0.0, ny, nz))
            vi = len(pos); pos.extend([p0, p1, p2, p3])
            ti = len(uvs); uvs.extend([(0, 0), (2, 0), (2, 1.5), (0, 1.5)])
            faces.append(((vi, ti, ni), (vi + 1, ti + 1, ni), (vi + 2, ti + 2, ni)))
            faces.append(((vi, ti, ni), (vi + 2, ti + 2, ni), (vi + 3, ti + 3, ni)))

    def add_deformed_rock(self, mat: str, rx, ry, rz, rings, slices, seed, ang=True):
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
                disp = 1.0 + (0.18 if ang else 0.14) * math.sin(3 * th + phase) * cp + 0.12 * math.cos(2 * phi - 0.7)
                if ang and sp < 0.0:
                    disp *= 1.08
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
            f.write("# Stage 5C Kolli Hills Mesh\n")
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


def make_dry_deciduous(lod):
    b = KolliObjBuilder()
    t_seg = [7, 5, 4][lod]
    b.add_tube("bark", [(0, 0, -55), (4, -2, 160), (-6, 5, 390), (8, -4, 620)], [28, 22, 17, 11], segs=t_seg)
    arms = [(0, 260, 860, 12), (2.1, 240, 820, 11), (4.2, 230, 840, 11)]
    if lod == 0:
        arms.append((1.1, 180, 960, 8))
    rng = random.Random(101)
    for ang, r_out, h_top, r0 in arms:
        pts = [(-2, 2, 430), (math.cos(ang) * r_out * 0.55, math.sin(ang) * r_out * 0.55, 650), (math.cos(ang) * r_out, math.sin(ang) * r_out, h_top)]
        b.add_tube("bark", pts, [r0, r0 * 0.65, 3.5], segs=max(4, t_seg - 1))
        b.add_crossed_tuft("leaf", pts[-1], width=[290, 320, 350][lod], height=[240, 260, 280][lod], blades=[3, 2, 2][lod], yaw_off=rng.random() * 3.1)
    b.add_crossed_tuft("leaf", (0, 0, 980), width=360, height=280, blades=[3, 2, 2][lod], yaw_off=0.5)
    return b


def make_jackfruit_tree(lod):
    b = KolliObjBuilder()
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


def make_coffee_bush(lod):
    b = KolliObjBuilder()
    blades = [3, 2, 1][lod]
    pts = [(0, 0, 8), (-42, 24, 58), (44, -22, 62), (18, 42, 66)] if lod == 0 else [(0, 0, 8), (22, -16, 62)]
    for i, p in enumerate(pts):
        b.add_crossed_tuft("leaf", p, width=[135, 145, 165][lod], height=[125, 135, 145][lod], blades=blades, yaw_off=i * 0.8)
    return b


def make_dry_scrub(lod):
    b = KolliObjBuilder()
    blades = [3, 2, 1][lod]
    offs = [(0, 0, 5), (58, -32, 34), (-52, 42, 30)] if lod == 0 else [(0, 0, 12)]
    for i, p in enumerate(offs):
        b.add_crossed_tuft("scrub", p, width=[160, 175, 190][lod], height=[140, 150, 160][lod], blades=blades, yaw_off=i * 1.1)
    return b


def make_crop_plot(lod):
    b = KolliObjBuilder()
    b.add_box("soil", (-115, -75, -18), (115, 75, 16))
    rows = [(-68, 0), (0, 0), (68, 0)] if lod == 0 else [(0, 0)]
    for i, (cx, cy) in enumerate(rows):
        b.add_crossed_tuft("crop", (cx, cy, 12), width=110 if lod == 0 else 160, height=118, blades=[3, 2, 1][lod], yaw_off=i * 0.4)
    return b


def make_escarpment_cliff(lod):
    b = KolliObjBuilder()
    rings = [7, 5, 3][lod]
    slices = [9, 6, 4][lod]
    b.add_deformed_rock("rock", 240, 175, 195, rings, slices, seed=711, ang=True)
    return b


def make_hill_home(lod):
    b = KolliObjBuilder()
    # Raised granite base plinth
    b.add_box("stone", (-265, -210, -110), (265, 210, 26))
    # Oiled/plaster walls + front thinnai veranda open slab & columns
    b.add_box("plaster", (-235, -180, 26), (140, 180, 275))
    b.add_box("stone", (140, -180, 26), (255, 180, 40))
    for py in (-150, -50, 50, 150):
        b.add_box("timber", (222, py - 10, 40), (242, py + 10, 275))
    # Sloped Mangalore terracotta pitched roof extending over veranda
    b.add_pitched_roof("roof", -275, 285, -215, 215, 270, 398)
    if lod == 0:
        # Door & window reliefs
        b.add_box("timber", (138, -32, 40), (146, 32, 200))
        b.add_box("timber", (138, -135, 120), (146, -80, 195))
        b.add_box("timber", (138, 80, 120), (146, 135, 195))
    return b


def make_market_shandy(lod):
    b = KolliObjBuilder()
    b.add_box("stone", (-240, -150, -90), (240, 150, 14))
    for px in (-210, 0, 210):
        for py in (-125, 125):
            b.add_box("timber", (px - 10, py - 10, 14), (px + 10, py + 10, 245))
    b.add_pitched_roof("roof", -255, 255, -175, 175, 240, 315)
    # Display market benches & bamboo produce baskets/crates
    b.add_box("timber", (-195, -95, 14), (195, -30, 88))
    b.add_box("timber", (-195, 30, 14), (195, 95, 88))
    if lod == 0:
        b.add_box("timber", (-130, -82, 88), (-75, -40, 122))
        b.add_box("timber", (-25, -82, 88), (35, -40, 124))
        b.add_box("timber", (60, 42, 88), (125, 85, 126))
    return b


def make_village_shrine(lod):
    b = KolliObjBuilder()
    # Stepped granite mandapam base
    b.add_box("stone", (-210, -210, -90), (210, 210, 22))
    b.add_box("stone", (-170, -170, 22), (170, 170, 46))
    for px in (-135, 135):
        for py in (-135, 135):
            b.add_box("stone", (px - 18, py - 18, 46), (px + 18, py + 18, 265))
    # Cornice stone slab + small tiered granite shikara crown
    b.add_box("stone", (-185, -185, 265), (185, 185, 298))
    b.add_box("stone", (-110, -110, 298), (110, 110, 355))
    b.add_box("stone", (-58, -58, 355), (58, 58, 412))
    if lod == 0:
        b.add_box("stone", (-45, -45, 46), (45, 45, 145))
        b.add_box("timber", (-12, -12, 232), (12, 12, 265))
    return b


SPECS = {
    "SM_KHL_DryDeciduous_A": (make_dry_deciduous, 3),
    "SM_KHL_JackfruitTree_A": (make_jackfruit_tree, 3),
    "SM_KHL_CoffeeBush_A": (make_coffee_bush, 3),
    "SM_KHL_DryScrub_A": (make_dry_scrub, 3),
    "SM_KHL_CropPlot_A": (make_crop_plot, 3),
    "SM_KHL_EasternGhatsCliff_A": (make_escarpment_cliff, 3),
    "SM_KHL_HillHome_A": (make_hill_home, 2),
    "SM_KHL_MarketShandy": (make_market_shandy, 2),
    "SM_KHL_VillageShrine": (make_village_shrine, 2),
}

manifest = {}
for name, (fn, nlods) in SPECS.items():
    tris = []
    for lod in range(nlods):
        p = os.path.join(OUT_DIR, f"{name}_LOD{lod}.obj")
        tris.append(fn(lod).save(p))
    manifest[name] = {"lods": nlods, "tris": tris}

man_path = os.path.join(OUT_DIR, "kolli_meshes_manifest.json")
with open(man_path, "w", encoding="utf-8", newline="\n") as f:
    json.dump(manifest, f, indent=2)
print("KOLLI MESHES:", json.dumps(manifest, indent=2))
