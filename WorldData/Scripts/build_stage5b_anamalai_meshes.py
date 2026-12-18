"""Generate 8 multi-LOD Stage 5B Anamalai meshes (.obj in Z-up cm) + anamalai_meshes_manifest.json."""

import json
import math
import os
import random

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\Anamalai\Meshes"


class AnamalaiObjBuilder:
    def __init__(self) -> None:
        self.groups: dict[str, tuple[list, list, list, list]] = {}

    def _grp(self, mat: str) -> tuple[list, list, list, list]:
        if mat not in self.groups:
            self.groups[mat] = ([], [], [], [])
        return self.groups[mat]

    @staticmethod
    def _sub(a: tuple[float, float, float], b: tuple[float, float, float]) -> tuple[float, float, float]:
        return (a[0] - b[0], a[1] - b[1], a[2] - b[2])

    @staticmethod
    def _add(a: tuple[float, float, float], b: tuple[float, float, float]) -> tuple[float, float, float]:
        return (a[0] + b[0], a[1] + b[1], a[2] + b[2])

    @staticmethod
    def _mul(a: tuple[float, float, float], s: float) -> tuple[float, float, float]:
        return (a[0] * s, a[1] * s, a[2] * s)

    @staticmethod
    def _cross(a: tuple[float, float, float], b: tuple[float, float, float]) -> tuple[float, float, float]:
        return (
            a[1] * b[2] - a[2] * b[1],
            a[2] * b[0] - a[0] * b[2],
            a[0] * b[1] - a[1] * b[0],
        )

    @staticmethod
    def _norm(a: tuple[float, float, float]) -> tuple[float, float, float]:
        ln = math.sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2])
        if ln < 1e-8:
            return (0.0, 0.0, 1.0)
        return (a[0] / ln, a[1] / ln, a[2] / ln)

    def add_curved_tube(
        self,
        mat: str,
        spine_pts: list[tuple[float, float, float]],
        radii: list[float],
        segs: int = 8,
        uv_u_scale: float = 1.0,
        uv_v_scale: float = 0.004,
        flare_lobes: int = 0,
        flare_amp: float = 0.0,
    ) -> None:
        pos, uvs, nrms, faces = self._grp(mat)
        n_rings = len(spine_pts)
        up_ref = (0.0, 0.0, 1.0)
        v_cum = 0.0
        ring_indices = []
        for r_i in range(n_rings):
            p = spine_pts[r_i]
            if r_i == 0:
                tang = self._norm(self._sub(spine_pts[1], p))
            elif r_i == n_rings - 1:
                tang = self._norm(self._sub(p, spine_pts[-2]))
            else:
                tang = self._norm(self._sub(spine_pts[r_i + 1], spine_pts[r_i - 1]))
            if r_i > 0:
                step = self._sub(p, spine_pts[r_i - 1])
                v_cum += math.sqrt(step[0] ** 2 + step[1] ** 2 + step[2] ** 2)
            ref = (1.0, 0.0, 0.0) if abs(tang[2]) > 0.92 else up_ref
            side_a = self._norm(self._cross(ref, tang))
            side_b = self._norm(self._cross(tang, side_a))
            rad = radii[r_i]
            t_along = r_i / max(1, n_rings - 1)
            row_idx = []
            for s in range(segs + 1):
                u = s / segs
                ang = 2.0 * math.pi * u
                ca, sa = math.cos(ang), math.sin(ang)
                rad_local = rad
                if flare_lobes > 0 and t_along < 0.34:
                    flare_t = (1.0 - t_along / 0.34) ** 1.5
                    rad_local *= 1.0 + flare_t * flare_amp * max(0.0, math.cos(flare_lobes * ang))
                n_vec = self._norm(self._add(self._mul(side_a, ca), self._mul(side_b, sa)))
                vp = self._add(p, self._mul(n_vec, rad_local))
                pi = len(pos); pos.append(vp)
                ti = len(uvs); uvs.append((u * uv_u_scale, v_cum * uv_v_scale))
                ni = len(nrms); nrms.append(n_vec)
                row_idx.append((pi, ti, ni))
            ring_indices.append(row_idx)
        for r_i in range(n_rings - 1):
            for s in range(segs):
                c00 = ring_indices[r_i][s]
                c01 = ring_indices[r_i][s + 1]
                c10 = ring_indices[r_i + 1][s]
                c11 = ring_indices[r_i + 1][s + 1]
                faces.append((c00, c01, c11))
                faces.append((c00, c11, c10))

    def add_sprig_card(
        self,
        mat: str,
        origin: tuple[float, float, float],
        fwd_dir: tuple[float, float, float],
        length: float,
        width: float,
        droop: float = 0.20,
        roll_rad: float = 0.0,
        cross_twist: bool = True,
        segs_l: int = 3,
    ) -> None:
        for card_k in ([0.0, 0.95] if cross_twist else [0.0]):
            r_ang = roll_rad + card_k
            fwd = self._norm(fwd_dir)
            ref = (1.0, 0.0, 0.0) if abs(fwd[2]) > 0.90 else (0.0, 0.0, 1.0)
            right = self._norm(self._cross(fwd, ref))
            up = self._norm(self._cross(right, fwd))
            cr, sr = math.cos(r_ang), math.sin(r_ang)
            r_vec = self._add(self._mul(right, cr), self._mul(up, sr))
            u_vec = self._add(self._mul(right, -sr), self._mul(up, cr))

            pos, uvs, nrms, faces = self._grp(mat)
            rows = []
            for s in range(segs_l + 1):
                v = s / segs_l
                c_pos = self._add(origin, self._mul(fwd, length * v))
                c_pos = self._add(c_pos, self._mul(u_vec, -droop * length * v * v))
                fold = 0.07 * width
                pL = self._add(self._sub(c_pos, self._mul(r_vec, width * 0.5)), self._mul(u_vec, fold))
                pM = c_pos
                pR = self._add(self._add(c_pos, self._mul(r_vec, width * 0.5)), self._mul(u_vec, fold))
                nv = self._norm(u_vec)
                row = []
                for u_val, pt in [(0.0, pL), (0.5, pM), (1.0, pR)]:
                    pi = len(pos); pos.append(pt)
                    ti = len(uvs); uvs.append((u_val, v))
                    ni = len(nrms); nrms.append(nv)
                    row.append((pi, ti, ni))
                rows.append(row)
            for s in range(segs_l):
                for u_i in range(2):
                    a, b, c, d = rows[s][u_i], rows[s][u_i + 1], rows[s + 1][u_i + 1], rows[s + 1][u_i]
                    faces.append((a, b, c))
                    faces.append((a, c, d))

    def add_faceted_rock(
        self,
        mat: str,
        cx: float, cy: float, cz: float,
        rx: float, ry: float, rz: float,
        seed: int = 1,
        rings: int = 6,
        segs: int = 10,
        uv_scale: float = 0.004,
        strata_steps: int = 4,
    ) -> None:
        rng = random.Random(seed)
        pos, uvs, nrms, faces = self._grp(mat)
        pts_grid = []
        ang_phases = [rng.uniform(0, 6.28) for _ in range(5)]
        for r_i in range(rings + 1):
            phi = math.pi * r_i / rings
            sp, cp = math.sin(phi), math.cos(phi)
            row_pts = []
            for s in range(segs):
                theta = 2.0 * math.pi * s / segs
                ct, st = math.cos(theta), math.sin(theta)
                disp = (
                    1.0
                    + 0.22 * math.sin(2 * theta + ang_phases[0])
                    + 0.14 * math.cos(3 * theta - phi * 2.0 + ang_phases[1])
                    + 0.09 * math.sin(5 * theta + phi * 3.0 + ang_phases[2])
                )
                strata = 1.0 + (0.08 * math.sin(cp * strata_steps * math.pi) if strata_steps > 0 else 0.0)
                x = cx + rx * sp * ct * disp * strata
                y = cy + ry * sp * st * disp * strata
                z = cz + rz * cp * (0.55 if cp < -0.5 else 1.0) * (1.0 + 0.10 * math.cos(2 * theta + ang_phases[3]))
                row_pts.append((x, y, z))
            pts_grid.append(row_pts)

        for r_i in range(rings):
            for s in range(segs):
                ns = (s + 1) % segs
                p00 = pts_grid[r_i][s]
                p01 = pts_grid[r_i][ns]
                p10 = pts_grid[r_i + 1][s]
                p11 = pts_grid[r_i + 1][ns]
                for tri in [(p00, p10, p11), (p00, p11, p01)]:
                    e1 = self._sub(tri[1], tri[0])
                    e2 = self._sub(tri[2], tri[0])
                    fn = self._norm(self._cross(e1, e2))
                    if math.sqrt(e1[0] ** 2 + e1[1] ** 2 + e1[2] ** 2) < 1e-4 or math.sqrt(e2[0] ** 2 + e2[1] ** 2 + e2[2] ** 2) < 1e-4:
                        continue
                    c_idx = []
                    for pt in tri:
                        pi = len(pos); pos.append(pt)
                        if abs(fn[2]) > 0.6:
                            uv = (pt[0] * uv_scale, pt[1] * uv_scale)
                        elif abs(fn[0]) > abs(fn[1]):
                            uv = (pt[1] * uv_scale, pt[2] * uv_scale)
                        else:
                            uv = (pt[0] * uv_scale, pt[2] * uv_scale)
                        ti = len(uvs); uvs.append(uv)
                        ni = len(nrms); nrms.append(fn)
                        c_idx.append((pi, ti, ni))
                    faces.append(tuple(c_idx))

    def add_box(
        self,
        mat: str,
        cx: float, cy: float, cz: float,
        sx: float, sy: float, sz: float,
        pitch_deg: float = 0.0,
        yaw_deg: float = 0.0,
        uv_scale: float = 0.006,
    ) -> None:
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        raw = [
            (-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
            (-hx, -hy, hz),  (hx, -hy, hz),  (hx, hy, hz),  (-hx, hy, hz),
        ]
        pr, yr = math.radians(pitch_deg), math.radians(yaw_deg)
        cp, sp = math.cos(pr), math.sin(pr)
        cyw, syw = math.cos(yr), math.sin(yr)
        pts = []
        for x, y, z in raw:
            x1 = x * cp + z * sp
            z1 = -x * sp + z * cp
            x2 = x1 * cyw - y * syw
            y2 = x1 * syw + y * cyw
            pts.append((cx + x2, cy + y2, cz + z1))
        quads = [
            (0, 3, 2, 1), (4, 5, 6, 7),
            (0, 1, 5, 4), (1, 2, 6, 5),
            (2, 3, 7, 6), (3, 0, 4, 7),
        ]
        pos, uvs, nrms, faces = self._grp(mat)
        for q in quads:
            a, b, c, d = [pts[i] for i in q]
            fn = self._norm(self._cross(self._sub(b, a), self._sub(c, a)))
            c_idx = []
            for pt in (a, b, c, d):
                pi = len(pos); pos.append(pt)
                if abs(fn[2]) > 0.6:
                    uv = (pt[0] * uv_scale, pt[1] * uv_scale)
                elif abs(fn[0]) > abs(fn[1]):
                    uv = (pt[1] * uv_scale, pt[2] * uv_scale)
                else:
                    uv = (pt[0] * uv_scale, pt[2] * uv_scale)
                ti = len(uvs); uvs.append(uv)
                ni = len(nrms); nrms.append(fn)
                c_idx.append((pi, ti, ni))
            faces.append((c_idx[0], c_idx[1], c_idx[2]))
            faces.append((c_idx[0], c_idx[2], c_idx[3]))

    def write(self, path: str) -> int:
        lines = [
            "# Stage 5B Anamalai Biome Mesh - The Whispering Wilds",
            "# Original geometry generated in Z-up cm with UV & normal coordinates.",
        ]
        v_off = vt_off = vn_off = 1
        total_tris = 0
        for mat, (pos, uvs, nrms, faces) in self.groups.items():
            if not faces:
                continue
            lines.append(f"usemtl {mat}")
            for x, y, z in pos:
                lines.append(f"v {x:.3f} {y:.3f} {z:.3f}")
            for u, v in uvs:
                lines.append(f"vt {u:.5f} {v:.5f}")
            for nx, ny, nz in nrms:
                lines.append(f"vn {nx:.4f} {ny:.4f} {nz:.4f}")
            for c0, c1, c2 in faces:
                lines.append(
                    f"f {c0[0]+v_off}/{c0[1]+vt_off}/{c0[2]+vn_off} "
                    f"{c1[0]+v_off}/{c1[1]+vt_off}/{c1[2]+vn_off} "
                    f"{c2[0]+v_off}/{c2[1]+vt_off}/{c2[2]+vn_off}"
                )
                total_tris += 1
            v_off += len(pos)
            vt_off += len(uvs)
            vn_off += len(nrms)
        with open(path, "w", encoding="utf-8") as fh:
            fh.write("\n".join(lines) + "\n")
        return total_tris


def build_rainforest_giant(lod: int) -> AnamalaiObjBuilder:
    """Tall plank-buttressed tropical evergreen canopy giant (Cullenia/Mesua, ~17m)."""
    m = AnamalaiObjBuilder()
    rng = random.Random(801)
    h = 1720.0
    segs_t = 10 if lod == 0 else (6 if lod == 1 else 5)
    trunk_pts = [(0, 0, -65), (14, -8, h * 0.16), (-10, 14, h * 0.36), (16, 10, h * 0.54), (8, -6, h * 0.72)]
    trunk_r = [64.0, 44.0, 35.0, 28.0, 20.0]
    m.add_curved_tube("bark", trunk_pts, trunk_r, segs=segs_t, uv_u_scale=2.0, uv_v_scale=0.0035, flare_lobes=5, flare_amp=0.82)

    n_boughs = 6 if lod == 0 else 4
    tips = []
    p_top = trunk_pts[-1]
    for i in range(n_boughs):
        az = 2.0 * math.pi * i / n_boughs + rng.uniform(-0.22, 0.22)
        span = rng.uniform(380.0, 520.0)
        dz = rng.uniform(180.0, 310.0)
        ca, sa = math.cos(az), math.sin(az)
        mid = (p_top[0] + ca * span * 0.52, p_top[1] + sa * span * 0.52, p_top[2] + dz * 0.65)
        tip = (p_top[0] + ca * span, p_top[1] + sa * span, p_top[2] + dz)
        b_start = trunk_pts[3] if i % 2 == 0 else p_top
        m.add_curved_tube("bark", [b_start, mid, tip], [18.0, 11.0, 4.5], segs=max(4, segs_t - 3), uv_v_scale=0.005)
        tips.append((mid, tip))
    tips.append((p_top, (p_top[0], p_top[1], h * 0.96)))

    sprigs = 6 if lod == 0 else (3 if lod == 1 else 1)
    for mid, tip in tips:
        if lod == 2:
            m.add_sprig_card("leaf", (0.25 * mid[0] + 0.75 * tip[0], 0.25 * mid[1] + 0.75 * tip[1], tip[2] - 40), (0, 0, 1), 540.0, 480.0, droop=0.18, cross_twist=True, segs_l=2)
            continue
        for _ in range(sprigs):
            t_a = rng.uniform(0.35, 1.02)
            ox = mid[0] + (tip[0] - mid[0]) * t_a + rng.uniform(-125, 125)
            oy = mid[1] + (tip[1] - mid[1]) * t_a + rng.uniform(-125, 125)
            oz = mid[2] + (tip[2] - mid[2]) * t_a + rng.uniform(-55, 95)
            dx = (ox - p_top[0]) * 0.004 + rng.uniform(-0.35, 0.35)
            dy = (oy - p_top[1]) * 0.004 + rng.uniform(-0.35, 0.35)
            dz = rng.uniform(0.35, 1.05)
            slen = rng.uniform(310.0, 420.0)
            m.add_sprig_card("leaf", (ox, oy, oz), (dx, dy, dz), slen, slen * 0.88, droop=0.22, roll_rad=rng.uniform(0, 3.14), cross_twist=(lod == 0))
    return m


def build_deciduous_tree(lod: int) -> AnamalaiObjBuilder:
    """Spreading Teak / Terminalia moist-deciduous tree (~13m)."""
    m = AnamalaiObjBuilder()
    rng = random.Random(811)
    h = 1320.0
    segs_t = 8 if lod == 0 else (6 if lod == 1 else 4)
    trunk_pts = [(0, 0, -50), (-12, 8, h * 0.22), (16, -10, h * 0.44), (6, 4, h * 0.64)]
    trunk_r = [36.0, 29.0, 22.0, 15.0]
    m.add_curved_tube("bark", trunk_pts, trunk_r, segs=segs_t, uv_u_scale=1.6, uv_v_scale=0.004, flare_lobes=4, flare_amp=0.35)

    n_boughs = 5 if lod == 0 else 4
    tips = []
    p_top = trunk_pts[-1]
    for i in range(n_boughs):
        az = 2.0 * math.pi * i / n_boughs + rng.uniform(-0.25, 0.25)
        span = rng.uniform(300.0, 420.0)
        dz = rng.uniform(220.0, 340.0)
        ca, sa = math.cos(az), math.sin(az)
        mid = (p_top[0] + ca * span * 0.48, p_top[1] + sa * span * 0.48, p_top[2] + dz * 0.58)
        tip = (p_top[0] + ca * span, p_top[1] + sa * span, p_top[2] + dz)
        m.add_curved_tube("bark", [p_top, mid, tip], [14.0, 8.5, 3.5], segs=max(4, segs_t - 3), uv_v_scale=0.005)
        tips.append((mid, tip))
    tips.append((p_top, (0, 0, h * 0.94)))

    sprigs = 5 if lod == 0 else (3 if lod == 1 else 1)
    for mid, tip in tips:
        if lod == 2:
            m.add_sprig_card("leaf", (tip[0], tip[1], tip[2] - 50), (0, 0, 1), 440.0, 400.0, droop=0.20, cross_twist=True, segs_l=2)
            continue
        for _ in range(sprigs):
            t_a = rng.uniform(0.30, 1.02)
            ox = mid[0] + (tip[0] - mid[0]) * t_a + rng.uniform(-100, 100)
            oy = mid[1] + (tip[1] - mid[1]) * t_a + rng.uniform(-100, 100)
            oz = mid[2] + (tip[2] - mid[2]) * t_a + rng.uniform(-45, 85)
            dx = ox * 0.003 + rng.uniform(-0.4, 0.4)
            dy = oy * 0.003 + rng.uniform(-0.4, 0.4)
            slen = rng.uniform(250.0, 340.0)
            m.add_sprig_card("leaf", (ox, oy, oz), (dx, dy, rng.uniform(0.4, 1.0)), slen, slen * 0.85, droop=0.20, roll_rad=rng.uniform(0, 3.14), cross_twist=(lod == 0))
    return m


def build_bamboo_clump(lod: int) -> AnamalaiObjBuilder:
    """Arching clump of tall segmented Bambusa culms with feathery crown leaf sprays."""
    m = AnamalaiObjBuilder()
    rng = random.Random(821)
    n_culms = 9 if lod == 0 else (6 if lod == 1 else 4)
    segs_c = 6 if lod == 0 else 4
    for i in range(n_culms):
        az = 2.0 * math.pi * i / n_culms + rng.uniform(-0.2, 0.2)
        bx, by = math.cos(az) * rng.uniform(18.0, 56.0), math.sin(az) * rng.uniform(18.0, 56.0)
        h = rng.uniform(620.0, 920.0)
        lean = rng.uniform(140.0, 290.0)
        ca, sa = math.cos(az), math.sin(az)
        pts = [
            (bx, by, -35.0),
            (bx + ca * lean * 0.12, by + sa * lean * 0.12, h * 0.28),
            (bx + ca * lean * 0.36, by + sa * lean * 0.36, h * 0.56),
            (bx + ca * lean * 0.70, by + sa * lean * 0.70, h * 0.82),
            (bx + ca * lean, by + sa * lean, h),
        ]
        m.add_curved_tube("culm", pts, [8.5, 7.2, 5.5, 3.4, 1.4], segs=segs_c, uv_u_scale=1.0, uv_v_scale=0.0045)
        n_sprays = 3 if lod == 0 else (2 if lod == 1 else 1)
        for j in range(n_sprays):
            idx = min(len(pts) - 1, 2 + j)
            ox, oy, oz = pts[idx]
            m.add_sprig_card(
                "leaf",
                (ox, oy, oz),
                (ca + rng.uniform(-0.4, 0.4), sa + rng.uniform(-0.4, 0.4), rng.uniform(0.15, 0.75)),
                rng.uniform(170.0, 240.0),
                rng.uniform(140.0, 190.0),
                droop=0.32,
                roll_rad=rng.uniform(0, 3.14),
                cross_twist=(lod == 0),
                segs_l=2 if lod >= 1 else 3,
            )
    return m


def build_palm_undergrowth(lod: int) -> AnamalaiObjBuilder:
    """Broad rainforest wild-banana / cardamom / rattan palm floor rosette (~2.2m)."""
    m = AnamalaiObjBuilder()
    rng = random.Random(831)
    n_fronds = 10 if lod == 0 else (7 if lod == 1 else 4)
    segs_l = 3 if lod == 0 else 2
    for i in range(n_fronds):
        az = 2.0 * math.pi * i / n_fronds + rng.uniform(-0.18, 0.18)
        ca, sa = math.cos(az), math.sin(az)
        dz = rng.uniform(0.65, 1.35)
        ln = rng.uniform(165.0, 235.0)
        m.add_sprig_card("frond", (ca * 14, sa * 14, -12), (ca, sa, dz), ln, ln * 0.62, droop=0.38, roll_rad=rng.uniform(-0.2, 0.2), cross_twist=False, segs_l=segs_l)
    return m


def build_river_reed(lod: int) -> AnamalaiObjBuilder:
    """Dense riparian Ochlandra / Pandanus stream reed clump (~1.9m)."""
    m = AnamalaiObjBuilder()
    rng = random.Random(841)
    n_blades = 7 if lod == 0 else (5 if lod == 1 else 3)
    segs_l = 3 if lod == 0 else 2
    for i in range(n_blades):
        az = 2.0 * math.pi * i / n_blades + rng.uniform(-0.25, 0.25)
        ca, sa = math.cos(az), math.sin(az)
        ox, oy = rng.uniform(-22, 22), rng.uniform(-22, 22)
        m.add_sprig_card("reed", (ox, oy, -18), (ca * 0.45, sa * 0.45, 1.0), rng.uniform(150.0, 215.0), rng.uniform(95.0, 130.0), droop=0.28, roll_rad=az, cross_twist=False, segs_l=segs_l)
    return m


def build_moss_cliff(lod: int) -> AnamalaiObjBuilder:
    """Stratified mossy Anamalai hornblende-gneiss cliff outcrop."""
    m = AnamalaiObjBuilder()
    rings = 6 if lod == 0 else (4 if lod == 1 else 3)
    segs = 10 if lod == 0 else (7 if lod == 1 else 5)
    m.add_faceted_rock("rock", 0, 0, -35, 390, 270, 235, seed=851, rings=rings, segs=segs, strata_steps=5)
    if lod <= 1:
        m.add_faceted_rock("rock", 240, -90, -70, 210, 175, 145, seed=852, rings=max(3, rings - 1), segs=max(5, segs - 2), strata_steps=4)
    if lod == 0:
        m.add_faceted_rock("rock", -220, 110, -85, 185, 160, 125, seed=853, rings=4, segs=7, strata_steps=3)
    return m


def build_river_boulder(lod: int) -> AnamalaiObjBuilder:
    """Water-worn rounded Anamalai river boulder cluster."""
    m = AnamalaiObjBuilder()
    rings = 5 if lod == 0 else (4 if lod == 1 else 3)
    segs = 9 if lod == 0 else (6 if lod == 1 else 5)
    m.add_faceted_rock("rock", 0, 0, -28, 175, 140, 102, seed=861, rings=rings, segs=segs, strata_steps=0)
    if lod <= 1:
        m.add_faceted_rock("rock", 120, 65, -45, 92, 78, 58, seed=862, rings=3, segs=6, strata_steps=0)
    return m


def build_timber_station(lod: int) -> AnamalaiObjBuilder:
    """Raised pier Valparai forestry/timber research outpost (distinct from Ooty cottage)."""
    m = AnamalaiObjBuilder()
    # 12 Gneiss masonry foundation piers grounded deeply to -120cm for hill slopes
    for px in (-260, -90, 90, 260):
        for py in (-210, 0, 210):
            m.add_box("stone", px, py, -10, 48, 48, 220)
    # Raised timber deck floor at z=100..124 + steps down front (+X)
    m.add_box("timber", 20, 0, 112, 620, 490, 24)
    for st in range(4):
        m.add_box("timber", 355 + st * 42, 0, 88 - st * 28, 46, 170, 22)
    # Main timber cabin core (back 2/3 of deck, leaving front shaded veranda)
    m.add_box("timber", -95, 0, 255, 340, 430, 262)
    # Veranda posts & safety balustrade rails
    for py in (-215, -75, 75, 215):
        m.add_box("timber", 295, py, 248, 24, 24, 252)
    for side_y in (-215, 215):
        m.add_box("timber", 185, side_y, 200, 230, 18, 18)
    m.add_box("timber", 295, -145, 200, 18, 140, 18)
    m.add_box("timber", 295, 145, 200, 18, 140, 18)
    # Steep monsoon-overhang slate-brown gable roof covering cabin + veranda
    m.add_box("roof", 140, 0, 430, 440, 560, 24, pitch_deg=23.0)
    m.add_box("roof", -175, 0, 430, 430, 560, 24, pitch_deg=-23.0)
    m.add_box("timber", -18, 0, 515, 42, 568, 30)
    if lod == 0:
        # Doorframe & side shutters detail
        m.add_box("stone", 82, 0, 232, 16, 128, 216)
        m.add_box("stone", -95, -220, 275, 150, 14, 96)
        m.add_box("stone", -95, 220, 275, 150, 14, 96)
    return m


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    specs = {
        "SM_ANM_RainforestGiant_A": (build_rainforest_giant, 3),
        "SM_ANM_DeciduousTree_A": (build_deciduous_tree, 3),
        "SM_ANM_BambooClump_A": (build_bamboo_clump, 3),
        "SM_ANM_PalmUndergrowth_A": (build_palm_undergrowth, 3),
        "SM_ANM_RiverReed_A": (build_river_reed, 3),
        "SM_ANM_MossCliff_A": (build_moss_cliff, 3),
        "SM_ANM_RiverBoulder_A": (build_river_boulder, 3),
        "SM_ANM_TimberStation": (build_timber_station, 2),
    }
    report = {}
    for name, (fn, lods) in specs.items():
        tris = []
        for l in range(lods):
            mesh = fn(l)
            obj_path = os.path.join(OUT_DIR, f"{name}_LOD{l}.obj")
            tris.append(mesh.write(obj_path))
        report[name] = {"lods": lods, "tris": tris}
        print(f"{name:26s} LODs={lods} tris={tris}")

    manifest = os.path.join(OUT_DIR, "anamalai_meshes_manifest.json")
    with open(manifest, "w", encoding="utf-8") as fh:
        json.dump(report, fh, indent=2)


if __name__ == "__main__":
    main()
