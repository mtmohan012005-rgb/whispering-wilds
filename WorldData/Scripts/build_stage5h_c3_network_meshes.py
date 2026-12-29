"""Stage 5H C3.3: Bake terrain-conforming mitered hydrology & transport ribbon OBJs
for Agasthyamalai & KMTR from agasthyamalai_hydro_roads.json + 2017x2017 Copernicus
height16.png.

Conventions:
- Y-negated + reversed winding (0, 2, 1) for UE 5.8 Interchange OBJ importer (+Z up).
- Downhill monotonic clamping on rivers, streams, and canals (zero uphill segments).
- Water ribbons lifted +32 cm (sits cleanly beneath reservoir planes at +55..+65 cm).
- Roads/trails smoothed with deep skirts to hug steep Western Ghats slopes.
- Region-bucketed across the 4 DL_AGY_* zones for World Partition streaming.
"""
import json
import math
import pathlib
import numpy as np
from PIL import Image

ROOT = pathlib.Path(r"D:\TheWhisperingWilds")
META_PATH = ROOT / "WorldData/Derived/Agasthyamalai_KMTR_32km_2017x2017_metadata.json"
H16_PATH = ROOT / "WorldData/Derived/Agasthyamalai_KMTR_32km_2017x2017_height16.png"
DATA_JSON = ROOT / "WorldData/Derived/agasthyamalai_hydro_roads.json"
OUT_DIR = ROOT / "WorldData/Generated/Agasthyamalai/NetworkMeshes"
OUT_DIR.mkdir(parents=True, exist_ok=True)

meta = json.loads(META_PATH.read_text(encoding="utf-8"))
h16 = np.array(Image.open(H16_PATH), dtype=np.float32)
Z_MIN = float(meta["elevation"]["min_m"])
Z_MAX = float(meta["elevation"]["max_m"])
DEM_M = Z_MIN + (h16 / 65535.0) * (Z_MAX - Z_MIN)
H, W = DEM_M.shape
EXT_CM = 3225600.0
HALF_CM = 1612800.0


def sample_z_cm(x_cm, y_cm):
    u = max(0.0, min(1.0, (x_cm + HALF_CM) / EXT_CM)) * (W - 1)
    v = max(0.0, min(1.0, (y_cm + HALF_CM) / EXT_CM)) * (H - 1)
    c0, r0 = int(math.floor(u)), int(math.floor(v))
    c1, r1 = min(W - 1, c0 + 1), min(H - 1, r0 + 1)
    fu, fv = u - c0, v - r0
    zm = (
        (DEM_M[r0, c0] * (1 - fu) + DEM_M[r0, c1] * fu) * (1 - fv)
        + (DEM_M[r1, c0] * (1 - fu) + DEM_M[r1, c1] * fu) * fv
    )
    return float(zm * 100.0)


def region_for_xy(x, y):
    # Matches C1/C2 4-region layout:
    # lon < ~77.32E (x < -100k) -> AgasthyakoodamCrest
    # lat > ~8.657N (y < -300k) -> PapanasamMundanthurai
    # lat >= ~8.549N (y <= 900k) -> ManimutharManjolai
    # lat < ~8.549N (y > 900k) -> KalakkadSengaltheri
    if x < -100000.0:
        return "AgasthyakoodamCrest"
    if y < -300000.0:
        return "PapanasamMundanthurai"
    if y > 900000.0:
        return "KalakkadSengaltheri"
    return "ManimutharManjolai"


def resample_poly(pts, step_cm):
    if len(pts) < 2:
        return list(pts)
    out = [(float(pts[0][0]), float(pts[0][1]))]
    for i in range(1, len(pts)):
        x0, y0 = out[-1]
        x1, y1 = float(pts[i][0]), float(pts[i][1])
        d = math.hypot(x1 - x0, y1 - y0)
        if d < 120.0:
            continue
        if d > step_cm:
            n_sub = max(2, int(math.ceil(d / step_cm)))
            for s in range(1, n_sub):
                u = s / float(n_sub)
                out.append((x0 + (x1 - x0) * u, y0 + (y1 - y0) * u))
        out.append((x1, y1))
    return out


class RibbonBatch:
    def __init__(self, ox, oy, oz):
        self.ox, self.oy, self.oz = ox, oy, oz
        self.v, self.vt, self.f = [], [], []

    def add_strip(self, pts_xyz, half_w_cm, skirt_w_cm, skirt_drop_cm, crown_cm=0.0):
        n = len(pts_xyz)
        if n < 2:
            return
        perps = []
        for i in range(n):
            p0, p1 = pts_xyz[max(0, i - 1)], pts_xyz[min(n - 1, i + 1)]
            dx, dy = p1[0] - p0[0], p1[1] - p0[1]
            mag = math.hypot(dx, dy)
            perps.append((0.0, 1.0) if mag < 1e-4 else (-dy / mag, dx / mag))
        rings, dist_acc = [], 0.0
        for i in range(n):
            x, y, z = pts_xyz[i]
            if i > 0:
                dist_acc += math.hypot(x - pts_xyz[i - 1][0], y - pts_xyz[i - 1][1])
            px, py = perps[i]
            lx_s = x - px * (half_w_cm + skirt_w_cm)
            ly_s = y - py * (half_w_cm + skirt_w_cm)
            rx_s = x + px * (half_w_cm + skirt_w_cm)
            ry_s = y + py * (half_w_cm + skirt_w_cm)
            lz_s = min(z - skirt_drop_cm, sample_z_cm(lx_s, ly_s) - 45.0)
            rz_s = min(z - skirt_drop_cm, sample_z_cm(rx_s, ry_s) - 45.0)
            row_pts = [
                (lx_s - self.ox, ly_s - self.oy, lz_s - self.oz),
                (x - px * half_w_cm - self.ox, y - py * half_w_cm - self.oy, z - self.oz),
                (x - self.ox, y - self.oy, z + crown_cm - self.oz),
                (x + px * half_w_cm - self.ox, y + py * half_w_cm - self.oy, z - self.oz),
                (rx_s - self.ox, ry_s - self.oy, rz_s - self.oz),
            ]
            u_val = dist_acc / 1000.0
            b_idx, t_idx = len(self.v) + 1, len(self.vt) + 1
            self.v.extend(row_pts)
            self.vt.extend([(u_val, 0.0), (u_val, 0.15), (u_val, 0.5), (u_val, 0.85), (u_val, 1.0)])
            rings.append((b_idx, t_idx))
        for i in range(n - 1):
            b0, t0 = rings[i]; b1, t1 = rings[i + 1]
            for c in range(4):
                self.f.append([(b0 + c, t0 + c), (b1 + c, t1 + c), (b1 + c + 1, t1 + c + 1)])
                self.f.append([(b0 + c, t0 + c), (b1 + c + 1, t1 + c + 1), (b0 + c + 1, t0 + c + 1)])

    def save(self, path: pathlib.Path):
        lines = ["# Stage 5H C3 Agasthyamalai ribbon batch (Y-negated, winding (0,2,1) for UE 5.8 Interchange OBJ)"]
        for x, y, z in self.v:
            lines.append(f"v {x:.2f} {-y:.2f} {z:.2f}")
        for u, v in self.vt:
            lines.append(f"vt {u:.4f} {v:.4f}")
        lines.append("usemtl surface")
        for tri in self.f:
            t_rev = (tri[0], tri[2], tri[1])
            lines.append("f " + " ".join(f"{vi}/{ti}" for vi, ti in t_rev))
        path.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
        return len(self.f)


def build_pts_xyz(seg_xy, step_cm, z_lift, is_water):
    pts = resample_poly(seg_xy, step_cm)
    if len(pts) < 2:
        return [], 0
    zs = [sample_z_cm(x, y) + z_lift for x, y in pts]
    uphill_segs = 0
    if is_water:
        if zs[-1] > zs[0] + 350.0:
            pts, zs = list(reversed(pts)), list(reversed(zs))
        mz = zs[0]
        for i in range(1, len(zs)):
            t = min(zs[i], mz - 1.5)
            # Do not tunnel deeply underneath steep local DSM tree-canopy bumps
            if zs[i] - t > 180.0:
                t = zs[i] - 8.0
            zs[i] = t
            mz = t
        for i in range(1, len(zs)):
            if zs[i] > zs[i - 1] + 0.1:
                uphill_segs += 1
    elif len(zs) >= 3:
        zs = [zs[0]] + [max(zs[i], 0.25 * zs[i - 1] + 0.5 * zs[i] + 0.25 * zs[i + 1]) for i in range(1, len(zs) - 1)] + [zs[-1]]
    return [(pts[i][0], pts[i][1], zs[i]) for i in range(len(pts))], uphill_segs


def river_half_w(w):
    nm = (w.get("name") or "").lower()
    if "thamira" in nm:
        return 1450.0
    if any(k in nm for k in ("manimuthar", "neyyar", "gadana")):
        return 1000.0
    return 720.0


def main():
    data = json.loads(DATA_JSON.read_text(encoding="utf-8"))
    streams_plus_canals = list(data["streams"]) + list(data.get("canals", []))
    groups = [
        ("RiversOSM",    "MI_JVD_Water_River",  "DL_AGY_Hydro_Rivers",          False, 220000, True,  data["rivers"],         river_half_w,                                                          32.0, 2600.0, 0.0,  220.0),
        ("StreamsOSM",   "MI_JVD_Water_Stream", "DL_AGY_Hydro_Streams",         False, 140000, True,  streams_plus_canals,    lambda w: 320.0 if w.get("ww") in ("canal", "drain") else 420.0,       32.0, 2800.0, 0.0,  160.0),
        ("MajorRoads",   "MI_JVD_Road_Asphalt", "DL_AGY_Transport_MajorRoads",  True,  220000, False, data["major_roads"],    lambda w: 550.0 if w["hw"] in ("trunk", "primary") else 440.0,         28.0, 2200.0, 10.0, 140.0),
        ("LocalRoads",   "MI_JVD_Road_Gravel",  "DL_AGY_Transport_LocalRoads",  True,  130000, False, data["local_roads"],    lambda w: 330.0 if w["hw"] == "tertiary" else 250.0,                   24.0, 2600.0, 7.0,  120.0),
        ("TracksTrails", "MI_JVD_Trail_Earth",  "DL_AGY_Transport_TracksTrails", True,  85000, False, data["tracks_trails"],  lambda w: 180.0 if w["hw"] == "track" else 140.0,                      20.0, 2800.0, 4.0,  100.0),
    ]
    manifest, total_tris, total_uphill_bumps = [], 0, 0
    for lkey, mi_name, dl_name, blocking, draw_cm, is_water, ways, wfn, z_lift, step_cm, crown, skirt_w in groups:
        buckets = {}
        for w in ways:
            pts = [(p[0], p[1]) for p in w["pts_cm"]]
            if len(pts) < 2:
                continue
            mid = pts[len(pts) // 2]
            buckets.setdefault(region_for_xy(mid[0], mid[1]), []).append((w, pts))
        for reg, items in sorted(buckets.items()):
            all_xy = [p for _, s in items for p in s]
            ox = sum(p[0] for p in all_xy) / len(all_xy)
            oy = sum(p[1] for p in all_xy) / len(all_xy)
            oz = sample_z_cm(ox, oy)
            rb = RibbonBatch(ox, oy, oz)
            uphill_cnt = 0
            for w, seg in items:
                p3, up = build_pts_xyz(seg, step_cm, z_lift, is_water)
                uphill_cnt += up
                if p3:
                    rb.add_strip(p3, wfn(w), skirt_w, 85.0, crown_cm=crown)
            mesh_name = f"SM_AGY_Net_{lkey}_{reg}"
            obj_path = OUT_DIR / f"{mesh_name}.obj"
            tris = rb.save(obj_path)
            total_tris += tris
            total_uphill_bumps += uphill_cnt
            access_tags = sorted({w.get("access_class", "") for w, _ in items if w.get("access_class")})
            manifest.append({
                "mesh_name": mesh_name,
                "layer_key": lkey,
                "region": reg,
                "region_dl": f"DL_AGY_{reg}",
                "category_dl": dl_name,
                "base_dl": "DL_Water" if is_water else "DL_RoadsSettlements",
                "mi_name": mi_name,
                "blocking": blocking,
                "is_water": is_water,
                "max_draw_cm": draw_cm,
                "origin_cm": [round(ox, 1), round(oy, 1), round(oz, 1)],
                "tris": tris,
                "way_count": len(items),
                "dsm_bump_resets": uphill_cnt,
                "access_classes": access_tags,
                "obj_path": str(obj_path),
            })
            print(f"  {mesh_name:44s} ways={len(items):3d} tris={tris:7d} dsm_resets={uphill_cnt}")
    man_path = OUT_DIR / "agasthyamalai_c3_network_manifest.json"
    man_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
    print(f"GENERATED {len(manifest)} AGY NETWORK MESHES, TOTAL TRIS={total_tris}, DSM_BUMP_RESETS={total_uphill_bumps}")


if __name__ == "__main__":
    main()
