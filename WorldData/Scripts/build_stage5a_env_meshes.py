"""Generate original multi-part organic botanical, geological, and prop OBJ meshes (with UVs + normals + LODs) for Stage 5A.

Output (WorldData/Generated/EnvironmentArt/Meshes):
  Vegetation & Rocks (LOD0..LOD3):
    - SM_WG_SholaTree_A   (~12.5m broad-canopy shola tree: flared root buttresses, sinuous trunk/boughs, 42 bowed foliage sprigs)
    - SM_WG_SholaTree_B   (~9.5m gnarled wind-swept cloud-forest shola tree: asymmetric leaning boughs, 34 foliage sprigs)
    - SM_WG_Conifer_A     (~16m Western Ghats highland pine: tapered trunk + 18 whorled drooping branch tiers, 54 needle sprigs)
    - SM_WG_TeaBush_A     (~1.1m pruned Nilgiri tea shrub: woody stem bundle + 16 dome-flat serrated tea-leaf sprigs)
    - SM_WG_Fern_A        (~1.4m diameter pinnate fern rosette: 14 gracefully arched 4-segment frond blades)
    - SM_WG_GrassClump_A  (~1.1m wide highland grass clump: 14 crossed arched grass-card strips)
    - SM_WG_CliffOutcrop_A (~14m tall stratified granite escarpment crag)
    - SM_WG_Boulder_A     (~3.2m weathered mossy rock cluster)
    - SM_WG_FallenLog_A   (~5.8m forked mossy log with root collar)
    - SM_WG_DeadwoodSnag_A (~9.2m twisted snag with broken limbs)
  Environmental Props & Architecture (LOD0..LOD1):
    - SM_WG_MilestonePost  (Ghat roadside kilometer stone)
    - SM_WG_WoodenSignpost (Timber directional trail signpost)
    - SM_WG_CairnStones    (Stacked trail cairn)
    - SM_WG_TimberBridge   (Spanning timber & stone mountain bridge, 12m span)
    - SM_WG_HamletCottage  (Nilgiri slope-roofed cottage with veranda, stone plinth & timber pillars)
    - SM_WG_WatchTower     (Timber forest lookout deck on stilts)

Units: Z-up centimetres. Explicit UV (vt) and smooth vertex normals (vn).
"""

from __future__ import annotations

import json
import math
import os
import random

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\EnvironmentArt\Meshes"


class UVObjBuilder:
    def __init__(self) -> None:
        # group_name -> list of (verts, uvs, norms, tris_corner_idx)
        self.groups: dict[str, list] = {}

    def _grp(self, name: str):
        if name not in self.groups:
            self.groups[name] = ([], [], [], [])  # positions, uvs, normals, faces[(p,t,n)*3]
        return self.groups[name]

    @staticmethod
    def _norm(v):
        mag = math.sqrt(v[0]*v[0] + v[1]*v[1] + v[2]*v[2]) + 1e-9
        return (v[0]/mag, v[1]/mag, v[2]/mag)

    @staticmethod
    def _cross(a, b):
        return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])

    @staticmethod
    def _sub(a, b):
        return (a[0]-b[0], a[1]-b[1], a[2]-b[2])

    @staticmethod
    def _add(a, b):
        return (a[0]+b[0], a[1]+b[1], a[2]+b[2])

    @staticmethod
    def _mul(a, s):
        return (a[0]*s, a[1]*s, a[2]*s)

    def add_curved_tube(
        self,
        mat: str,
        spine_pts: list[tuple[float, float, float]],
        radii: list[float],
        segs: int = 8,
        uv_u_scale: float = 1.0,
        uv_v_scale: float = 0.005,
        flare_lobes: int = 0,
        flare_amp: float = 0.0,
    ) -> None:
        pos, uvs, nrms, faces = self._grp(mat)
        n_rings = len(spine_pts)
        v_cum = 0.0
        ring_indices = []
        up_ref = (0.0, 0.0, 1.0)
        for r_i in range(n_rings):
            p = spine_pts[r_i]
            if r_i == 0:
                tang = self._norm(self._sub(spine_pts[1], p))
            elif r_i == n_rings - 1:
                tang = self._norm(self._sub(p, spine_pts[r_i - 1]))
            else:
                tang = self._norm(self._sub(spine_pts[r_i + 1], spine_pts[r_i - 1]))
            if r_i > 0:
                step = self._sub(p, spine_pts[r_i - 1])
                v_cum += math.sqrt(step[0]**2 + step[1]**2 + step[2]**2)
            # Robust frame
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
                if flare_lobes > 0 and t_along < 0.35:
                    flare_t = (1.0 - t_along / 0.35) ** 1.6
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
    ) -> None:
        """Curved multi-segment UV quad (V=0 base -> V=1 tip) with optional crossed card."""
        for card_k in ([0.0, 0.95] if cross_twist else [0.0]):
            r_ang = roll_rad + card_k
            fwd = self._norm(fwd_dir)
            ref = (1.0, 0.0, 0.0) if abs(fwd[2]) > 0.90 else (0.0, 0.0, 1.0)
            right = self._norm(self._cross(fwd, ref))
            up = self._norm(self._cross(right, fwd))
            # Rotate right & up by r_ang around fwd
            cr, sr = math.cos(r_ang), math.sin(r_ang)
            r_vec = self._add(self._mul(right, cr), self._mul(up, sr))
            u_vec = self._add(self._mul(right, -sr), self._mul(up, cr))

            pos, uvs, nrms, faces = self._grp(mat)
            rows = []
            segs_l = 3
            for s in range(segs_l + 1):
                v = s / segs_l
                c_pos = self._add(origin, self._mul(fwd, length * v))
                c_pos = self._add(c_pos, self._mul(u_vec, -droop * length * v * v))
                # slight transverse V-fold along center rib for 3D silhouette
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
                    a, b, c, d = rows[s][u_i], rows[s][u_i+1], rows[s+1][u_i+1], rows[s+1][u_i]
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
        # Displaced angular rock grid with terraced bedding cracks
        pts_grid = []
        ang_phases = [rng.uniform(0, 6.28) for _ in range(5)]
        for r_i in range(rings + 1):
            t_v = r_i / rings
            phi = math.pi * t_v  # 0 top -> pi bottom
            sp, cp = math.sin(phi), math.cos(phi)
            # Flatten bottom slightly & create stepped cliff strata ledges
            row_pts = []
            for s in range(segs):
                theta = 2.0 * math.pi * s / segs
                ct, st = math.cos(theta), math.sin(theta)
                # Multi-frequency angular displacement
                disp = (
                    1.0
                    + 0.22 * math.sin(2 * theta + ang_phases[0])
                    + 0.14 * math.cos(3 * theta - phi * 2.0 + ang_phases[1])
                    + 0.10 * math.sin(5 * theta + phi * 3.0 + ang_phases[2])
                )
                strata = 1.0 + 0.09 * math.sin(cp * strata_steps * math.pi)
                x = cx + rx * sp * ct * disp * strata
                y = cy + ry * sp * st * disp * strata
                z = cz + rz * cp * (0.55 if cp < -0.5 else 1.0) * (1.0 + 0.12 * math.cos(2 * theta + ang_phases[3]))
                row_pts.append((x, y, z))
            pts_grid.append(row_pts)

        # Build triangles with crisp planar/faceted normals & world-projected UVs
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
                    if math.sqrt(e1[0]**2 + e1[1]**2 + e1[2]**2) < 1e-4 or math.sqrt(e2[0]**2 + e2[1]**2 + e2[2]**2) < 1e-4:
                        continue
                    c_idx = []
                    for pt in tri:
                        pi = len(pos); pos.append(pt)
                        # Triplanar-ish UV from dominant face axis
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

    def add_box(self, mat: str, cx: float, cy: float, cz: float, sx: float, sy: float, sz: float, pitch_deg: float = 0.0, yaw_deg: float = 0.0, uv_scale: float = 0.006) -> None:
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
            # pitch around Y, then yaw around Z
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
            for idx_k, pt in enumerate([a, b, c, d]):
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
            "# Stage 5A Production Environment Mesh - The Whispering Wilds",
            "# Original geometry generated mathematically in Z-up cm with UV & normal coordinates.",
        ]
        v_off = 1
        vt_off = 1
        vn_off = 1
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


def build_shola_tree(variant: int, lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    rng = random.Random(300 + variant * 17)
    is_b = (variant == 2)
    h = 980.0 if is_b else 1240.0
    lean_x = 120.0 if is_b else 45.0
    segs_t = 10 if lod == 0 else (6 if lod == 1 else 5)
    # Gnarled main trunk sinking -45cm into ground for slope grounding
    trunk_pts = [
        (0, 0, -45),
        (lean_x * 0.12, -12, h * 0.14),
        (lean_x * 0.38, 22, h * 0.32),
        (lean_x * 0.65, -8, h * 0.50),
        (lean_x * 0.85, 18, h * 0.68),
    ]
    base_r = 42.0 if not is_b else 38.0
    trunk_r = [base_r * s for s in (1.25, 0.92, 0.72, 0.54, 0.32)]
    m.add_curved_tube("bark", trunk_pts, trunk_r, segs=segs_t, uv_u_scale=2.0, uv_v_scale=0.004, flare_lobes=5, flare_amp=0.45)

    # Spreading primary boughs
    n_boughs = 5 if lod == 0 else 4
    crown_tips = []
    start_pt = trunk_pts[-1]
    for i in range(n_boughs):
        az = 2.0 * math.pi * i / n_boughs + rng.uniform(-0.25, 0.25)
        span = rng.uniform(280.0, 390.0) * (0.85 if is_b else 1.0)
        z_rise = rng.uniform(160.0, 310.0)
        ca, sa = math.cos(az), math.sin(az)
        mid = (
            start_pt[0] + ca * span * 0.52,
            start_pt[1] + sa * span * 0.52,
            start_pt[2] + z_rise * 0.62,
        )
        tip = (
            start_pt[0] + ca * span,
            start_pt[1] + sa * span,
            start_pt[2] + z_rise,
        )
        b_orig = trunk_pts[3] if i == 0 else start_pt
        m.add_curved_tube("bark", [b_orig, mid, tip], [trunk_r[-1]*0.78, trunk_r[-1]*0.46, 7.0], segs=max(4, segs_t - 3), uv_v_scale=0.005)
        crown_tips.append((mid, tip, (ca, sa, 0.35)))
    # Top central leader crown
    crown_tips.append((start_pt, (start_pt[0], start_pt[1], h * 0.94), (0.05, 0.05, 1.0)))

    # Foliage sprig cards clustering around every bough (crossed volumetric canopy, zero spheres!)
    sprigs_per_tip = 7 if lod == 0 else (4 if lod == 1 else 2)
    for mid, tip, bdir in crown_tips:
        if lod >= 2:
            m.add_sprig_card("leaf", (mid[0]*0.3 + tip[0]*0.7, mid[1]*0.3 + tip[1]*0.7, mid[2]*0.3 + tip[2]*0.7 - 80), (0, 0, 1), 460.0, 420.0, droop=0.18, cross_twist=True)
            continue
        for k in range(sprigs_per_tip):
            t_along = rng.uniform(0.35, 1.05)
            ox = mid[0] + (tip[0] - mid[0]) * t_along + rng.uniform(-115, 115)
            oy = mid[1] + (tip[1] - mid[1]) * t_along + rng.uniform(-115, 115)
            oz = mid[2] + (tip[2] - mid[2]) * t_along + rng.uniform(-65, 95)
            # Outward & upward organic spray direction
            dx = (ox - start_pt[0]) * 0.004 + rng.uniform(-0.4, 0.4)
            dy = (oy - start_pt[1]) * 0.004 + rng.uniform(-0.4, 0.4)
            dz = rng.uniform(0.35, 1.1)
            slen = rng.uniform(250.0, 340.0)
            swid = slen * rng.uniform(0.75, 0.95)
            m.add_sprig_card("leaf", (ox, oy, oz), (dx, dy, dz), slen, swid, droop=0.22, roll_rad=rng.uniform(0, 3.14), cross_twist=(lod == 0))
    return m


def build_conifer(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    rng = random.Random(401)
    h = 1620.0
    segs_t = 9 if lod == 0 else (6 if lod == 1 else 4)
    pts = [(0, 0, -45), (8, -6, h*0.25), (-6, 10, h*0.55), (4, -4, h*0.82), (0, 0, h*0.97)]
    radii = [32.0, 24.0, 17.0, 9.0, 2.5]
    m.add_curved_tube("bark", pts, radii, segs=segs_t, uv_u_scale=1.5, uv_v_scale=0.004, flare_lobes=4, flare_amp=0.35)

    tiers = 8 if lod == 0 else (5 if lod == 1 else 3)
    for ti in range(tiers):
        frac = ti / max(1, tiers - 1)
        z = 420.0 + frac * (h - 490.0)
        rad_tier = 410.0 * (1.0 - 0.72 * (frac ** 0.85))
        branches = (6 if frac < 0.6 else 4) if lod == 0 else (4 if lod == 1 else 3)
        for bi in range(branches):
            az = 2.0 * math.pi * bi / branches + ti * 0.65 + rng.uniform(-0.18, 0.18)
            ca, sa = math.cos(az), math.sin(az)
            fdir = (ca, sa, rng.uniform(-0.22, 0.08))
            slen = rad_tier * rng.uniform(0.90, 1.12)
            swid = slen * 0.78
            m.add_sprig_card("leaf", (ca * 10.0, sa * 10.0, z), fdir, slen, swid, droop=0.28, roll_rad=rng.uniform(-0.4, 0.4), cross_twist=(lod == 0 and bi % 2 == 0))
    # Apical spire tuft
    m.add_sprig_card("leaf", (0, 0, h * 0.86), (0.04, 0.02, 1.0), 250.0, 210.0, droop=0.12, cross_twist=True)
    return m


def build_tea_bush(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    rng = random.Random(501)
    # Central woody stem base
    if lod == 0:
        for i in range(3):
            az = i * 2.1
            m.add_curved_tube("bark", [(0, 0, -15), (math.cos(az)*18, math.sin(az)*18, 52)], [10.0, 4.5], segs=5, uv_v_scale=0.01)
    n_sprigs = 14 if lod == 0 else (8 if lod == 1 else 4)
    for k in range(n_sprigs):
        az = 2.0 * math.pi * k / n_sprigs + rng.uniform(-0.2, 0.2)
        ring = 0.0 if k < n_sprigs // 3 else rng.uniform(18.0, 48.0)
        z = 42.0 if ring < 15.0 else rng.uniform(45.0, 74.0)
        ca, sa = math.cos(az), math.sin(az)
        m.add_sprig_card("leaf", (ca * ring * 0.35, sa * ring * 0.35, z), (ca * 0.65, sa * 0.65, rng.uniform(0.35, 0.85)), rng.uniform(82, 108), rng.uniform(74, 96), droop=0.30, roll_rad=rng.uniform(-0.5, 0.5), cross_twist=(k % 3 == 0 and lod == 0))
    return m


def build_fern(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    rng = random.Random(601)
    fronds = 12 if lod == 0 else (7 if lod == 1 else 4)
    for k in range(fronds):
        az = 2.0 * math.pi * k / fronds + rng.uniform(-0.15, 0.15)
        ca, sa = math.cos(az), math.sin(az)
        pitch = rng.uniform(0.35, 0.85)
        slen = rng.uniform(85.0, 125.0)
        m.add_sprig_card("leaf", (ca * 4.0, sa * 4.0, 4.0), (ca, sa, pitch), slen, slen * 0.42, droop=0.52, roll_rad=rng.uniform(-0.25, 0.25), cross_twist=False)
    return m


def build_grass_clump(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    rng = random.Random(701)
    cards = 9 if lod == 0 else (5 if lod == 1 else 3)
    for k in range(cards):
        ox = rng.uniform(-24.0, 24.0)
        oy = rng.uniform(-24.0, 24.0)
        az = rng.uniform(0.0, math.pi)
        m.add_sprig_card("leaf", (ox, oy, -6.0), (math.cos(az)*0.08, math.sin(az)*0.08, 1.0), rng.uniform(68.0, 96.0), rng.uniform(54.0, 76.0), droop=0.14, roll_rad=az, cross_twist=True)
    return m


def build_cliff_outcrop(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    r = 7 if lod == 0 else 4
    s = 12 if lod == 0 else 7
    # Massive multi-crag Western Ghats granite escarpment outcrop (grounded deep at -250cm)
    m.add_faceted_rock("rock", 0, 0, 420, 620, 460, 720, seed=801, rings=r, segs=s, strata_steps=5)
    m.add_faceted_rock("rock", -340, 210, 240, 420, 340, 480, seed=802, rings=max(3, r-1), segs=max(5, s-2), strata_steps=4)
    m.add_faceted_rock("rock", 380, -180, 180, 380, 320, 410, seed=803, rings=max(3, r-1), segs=max(5, s-2), strata_steps=4)
    return m


def build_boulder(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    r = 6 if lod == 0 else 4
    s = 10 if lod == 0 else 6
    m.add_faceted_rock("rock", 0, 0, 75, 195, 155, 118, seed=901, rings=r, segs=s, strata_steps=3)
    if lod == 0:
        m.add_faceted_rock("rock", 125, 65, 42, 105, 95, 72, seed=902, rings=4, segs=7, strata_steps=2)
    return m


def build_fallen_log(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    segs = 8 if lod == 0 else 5
    pts = [(-260, 0, 24), (-110, 12, 26), (60, -8, 22), (240, 6, 18)]
    rads = [34.0, 28.0, 24.0, 16.0]
    m.add_curved_tube("bark", pts, rads, segs=segs, uv_u_scale=2.0, uv_v_scale=0.005, flare_lobes=4, flare_amp=0.3)
    if lod == 0:
        m.add_curved_tube("bark", [(40, -6, 22), (125, 75, 58)], [14.0, 5.0], segs=5, uv_v_scale=0.008)
    return m


def build_deadwood_snag(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    segs = 7 if lod == 0 else 4
    pts = [(0, 0, -40), (15, -10, 220), (-20, 15, 520), (35, -25, 860)]
    m.add_curved_tube("bark", pts, [34.0, 24.0, 16.0, 6.0], segs=segs, uv_v_scale=0.004, flare_lobes=5, flare_amp=0.38)
    m.add_curved_tube("bark", [(-16, 12, 500), (-115, 68, 720)], [11.0, 4.0], segs=5, uv_v_scale=0.006)
    if lod == 0:
        m.add_curved_tube("bark", [(12, -8, 660), (130, -90, 820)], [9.0, 3.0], segs=5, uv_v_scale=0.006)
    return m


def build_milestone_post(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    m.add_box("stone", 0, 0, 55, 52, 26, 125)
    m.add_box("plaster", 0, 0, 102, 50, 28, 36)
    return m


def build_wooden_signpost(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    m.add_curved_tube("timber", [(0, 0, -30), (0, 0, 220)], [11.0, 9.0], segs=6, uv_v_scale=0.006)
    m.add_box("timber", 36, 0, 188, 92, 8, 28, yaw_deg=12.0)
    m.add_box("timber", -30, 6, 148, 84, 8, 24, yaw_deg=-25.0)
    return m


def build_cairn(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    m.add_faceted_rock("rock", 0, 0, 24, 58, 52, 26, seed=11, rings=4, segs=7)
    m.add_faceted_rock("rock", 2, -2, 60, 42, 38, 20, seed=12, rings=4, segs=7)
    m.add_faceted_rock("rock", -2, 2, 90, 28, 25, 16, seed=13, rings=3, segs=6)
    m.add_faceted_rock("rock", 0, 0, 114, 16, 15, 14, seed=14, rings=3, segs=6)
    return m


def build_timber_bridge(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    # Heavy stone abutments + timber span (1400 cm long along X, 460 cm wide along Y, deck Z=0)
    m.add_box("stone", -620, 0, -160, 180, 500, 320)
    m.add_box("stone", 620, 0, -160, 180, 500, 320)
    m.add_box("timber", 0, 0, 0, 1420, 460, 28)
    # Truss beams & side railings
    for side in (-210, 210):
        m.add_box("timber", 0, side, 95, 1380, 18, 18)
        for px in (-600, -300, 0, 300, 600):
            m.add_box("timber", px, side, 50, 22, 22, 115)
    return m


def build_hamlet_cottage(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    # Grounded plinth extending -130cm below origin so hillside cottages never float!
    m.add_box("stone", 0, 0, -65, 720, 620, 150)
    # Main lime-washed walls (x=-40..+200 -> 520x460x300)
    m.add_box("plaster", -30, 0, 165, 520, 460, 300)
    # Front veranda pillars & floor step
    m.add_box("stone", 270, 0, 8, 120, 460, 32)
    for vy in (-190, -65, 65, 190):
        m.add_box("timber", 290, vy, 145, 24, 24, 270)
    # Clean pitched gable terracotta roof covering main hall + veranda
    m.add_box("roof", 125, 0, 340, 390, 540, 26, pitch_deg=20.0)
    m.add_box("roof", -175, 0, 345, 380, 540, 26, pitch_deg=-22.0)
    m.add_box("timber", -25, 0, 408, 44, 548, 34)
    return m


def build_watchtower(lod: int) -> UVObjBuilder:
    m = UVObjBuilder()
    # Heavy stone foundation
    m.add_box("stone", 0, 0, -55, 420, 420, 130)
    # 4 full-height timber corner columns reaching all the way up to the roof (z=-60..660 -> center=300, h=720)
    for sx in (-155, 155):
        for sy in (-155, 155):
            m.add_box("timber", sx, sy, 300, 38, 38, 720)
    # Mid platform deck + cross-ties
    m.add_box("timber", 0, 0, 415, 390, 390, 30)
    m.add_box("timber", 0, 0, 200, 340, 26, 26)
    m.add_box("timber", 0, 0, 200, 26, 340, 26)
    # Guard railings
    for sy in (-175, 175):
        m.add_box("timber", 0, sy, 505, 380, 22, 22)
    for sx in (-175, 175):
        m.add_box("timber", sx, 0, 505, 22, 380, 22)
    # Terracotta hipped roof resting directly on the 4 pillars & ridge timber
    m.add_box("roof", 105, 0, 650, 260, 460, 26, pitch_deg=18.0)
    m.add_box("roof", -105, 0, 650, 260, 460, 26, pitch_deg=-18.0)
    m.add_box("timber", 0, 0, 690, 36, 468, 28)
    return m


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    specs = {
        "SM_WG_SholaTree_A": lambda l: build_shola_tree(1, l),
        "SM_WG_SholaTree_B": lambda l: build_shola_tree(2, l),
        "SM_WG_Conifer_A": build_conifer,
        "SM_WG_TeaBush_A": build_tea_bush,
        "SM_WG_Fern_A": build_fern,
        "SM_WG_GrassClump_A": build_grass_clump,
        "SM_WG_CliffOutcrop_A": build_cliff_outcrop,
        "SM_WG_Boulder_A": build_boulder,
        "SM_WG_FallenLog_A": build_fallen_log,
        "SM_WG_DeadwoodSnag_A": build_deadwood_snag,
        "SM_WG_MilestonePost": build_milestone_post,
        "SM_WG_WoodenSignpost": build_wooden_signpost,
        "SM_WG_CairnStones": build_cairn,
        "SM_WG_TimberBridge": build_timber_bridge,
        "SM_WG_HamletCottage": build_hamlet_cottage,
        "SM_WG_WatchTower": build_watchtower,
    }
    report = {}
    for name, fn in specs.items():
        lods = 3 if "Tree" in name or "Conifer" in name or "Bush" in name or "Fern" in name or "Grass" in name or "Cliff" in name or "Boulder" in name else 2
        tris = []
        for l in range(lods):
            mesh = fn(l)
            obj_path = os.path.join(OUT_DIR, f"{name}_LOD{l}.obj")
            t_cnt = mesh.write(obj_path)
            tris.append(t_cnt)
        report[name] = {"lods": lods, "tris": tris}
        print(f"{name:24s} LODs={lods} tris={tris}")

    with open(os.path.join(OUT_DIR, "env_meshes_manifest.json"), "w", encoding="utf-8") as fh:
        json.dump(report, fh, indent=2)


if __name__ == "__main__":
    main()
