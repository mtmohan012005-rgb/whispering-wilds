"""Stage 5H C3: Build simple stone-wall prism OBJs for the 6 verified Tamil Nadu OSM dams
(exact OSM footprints/lines from agasthyamalai_osm_extract.json + Copernicus DEM crest height).
Y-negated + reversed winding (0,2,1) for UE 5.8 Interchange OBJ importer.
"""
import json, math, pathlib
import numpy as np
from PIL import Image

ROOT = pathlib.Path(r"D:\TheWhisperingWilds")
META = json.loads((ROOT / "WorldData/Derived/Agasthyamalai_KMTR_32km_2017x2017_metadata.json").read_text(encoding="utf-8"))
OSM = json.loads((ROOT / "WorldData/Derived/agasthyamalai_osm_extract.json").read_text(encoding="utf-8"))
OUT_DIR = ROOT / "WorldData/Generated/Agasthyamalai/DamMeshes"
OUT_DIR.mkdir(parents=True, exist_ok=True)

W0, S0, E0, N0 = META["window"]["bounds_4326"]
EXT_CM, HALF_CM = 3225600.0, 1612800.0
Z_MIN, Z_MAX = float(META["elevation"]["min_m"]), float(META["elevation"]["max_m"])
DEM = Z_MIN + (np.array(Image.open(ROOT / "WorldData/Derived/Agasthyamalai_KMTR_32km_2017x2017_height16.png"), dtype=np.float32) / 65535.0) * (Z_MAX - Z_MIN)
H, W = DEM.shape

TARGET_DAMS = {
    84158787:   ("KaraiyarUpperDam",   246.5, "PapanasamMundanthurai", "REGULATED_KMTR_CHECKPOST"),
    1033000561: ("PapanasamLowerDam",  196.0, "PapanasamMundanthurai", "REGULATED_KMTR_CHECKPOST"),
    548711530:  ("ServalarDam",        248.0, "AgasthyakoodamCrest",   "RESTRICTED_KMTR_CORE"),
    84158773:   ("ManimutharuDam",     102.0, "ManimutharManjolai",    "REGULATED_FOREST_ENTRY"),
    204957247:  ("KodayarIDam",       1319.5, "KalakkadSengaltheri",   "RESTRICTED_KMTR_RESTORATION"),
    204957249:  ("ChinnaKuttiyarDam", 1266.5, "KalakkadSengaltheri",   "RESTRICTED_KMTR_RESTORATION"),
}


def ll_to_ue(lat, lon):
    u = (lon - W0) / (E0 - W0)
    v = (N0 - lat) / (N0 - S0)
    return (u * EXT_CM - HALF_CM, v * EXT_CM - HALF_CM)


def dem_cm(x, y):
    u = max(0.0, min(1.0, (x + HALF_CM) / EXT_CM)) * (W - 1)
    v = max(0.0, min(1.0, (y + HALF_CM) / EXT_CM)) * (H - 1)
    return float(DEM[int(round(v)), int(round(u))] * 100.0)


def main():
    by_id = {e["id"]: e for e in OSM["elements"] if e["type"] == "way" and e["id"] in TARGET_DAMS}
    manifest = []
    for wid, (label, fallback_crest_m, reg, aclass) in TARGET_DAMS.items():
        w = by_id.get(wid)
        if not w or "geometry" not in w:
            print(f"SKIP missing way/{wid}")
            continue
        pts = [ll_to_ue(p["lat"], p["lon"]) for p in w["geometry"]]
        closed = len(pts) >= 4 and math.hypot(pts[0][0] - pts[-1][0], pts[0][1] - pts[-1][1]) < 300.0
        if closed:
            pts = pts[:-1]
            ring = pts
        else:
            # Extrude open centerline into a 14 m thick wall polygon
            left, right = [], []
            hw = 700.0  # 7 m half-thickness
            for i in range(len(pts)):
                p0, p1 = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]
                dx, dy = p1[0] - p0[0], p1[1] - p0[1]
                m = max(1e-4, math.hypot(dx, dy))
                nx, ny = -dy / m, dx / m
                left.append((pts[i][0] - nx * hw, pts[i][1] - ny * hw))
                right.append((pts[i][0] + nx * hw, pts[i][1] + ny * hw))
            ring = left + list(reversed(right))

        cx = sum(p[0] for p in ring) / len(ring)
        cy = sum(p[1] for p in ring) / len(ring)
        zs = [dem_cm(p[0], p[1]) for p in ring]
        crest_cm = max(fallback_crest_m * 100.0, float(np.percentile(zs, 70)) + 150.0)
        base_cm = min(zs) - 900.0  # anchor 9 m below toe

        # Build walls + flat top cap (centroid fan only works on convex; safe for simple narrow wall bands or bounding strip)
        verts, uvs, tris = [], [], []
        n = len(ring)
        # Vertices: 1..n top ring, n+1..2n bottom ring, 2n+1 top centroid
        for x, y in ring:
            verts.append((x - cx, y - cy, crest_cm - base_cm))
            uvs.append(((x - cx) / 1000.0, (y - cy) / 1000.0))
        for x, y in ring:
            verts.append((x - cx, y - cy, 0.0))
            uvs.append(((x - cx) / 1000.0, 0.0))
        # Ensure CCW order for outward normals
        signed = sum(ring[i][0] * ring[(i + 1) % n][1] - ring[(i + 1) % n][0] * ring[i][1] for i in range(n))
        top_idx = list(range(1, n + 1))
        bot_idx = list(range(n + 1, 2 * n + 1))
        if signed < 0:
            top_idx.reverse()
            bot_idx.reverse()
        # Side faces
        for i in range(n):
            j = (i + 1) % n
            t0, t1 = top_idx[i], top_idx[j]
            b0, b1 = bot_idx[i], bot_idx[j]
            tris.append((b0, b1, t1))
            tris.append((b0, t1, t0))
        # Top cap (convex-ish strip or centroid fan only if narrow)
        if closed:
            # Safe ear-clipping for simple polygon without holes
            poly_local = [(verts[idx - 1][0], verts[idx - 1][1]) for idx in top_idx]
            rem = list(range(len(top_idx)))
            guard = 0
            while len(rem) > 3 and guard < 2000:
                guard += 1
                clipped = False
                m = len(rem)
                for i in range(m):
                    ia, ib, ic = rem[(i - 1) % m], rem[i], rem[(i + 1) % m]
                    ax, ay = poly_local[ia]; bx, by = poly_local[ib]; cxp, cyp = poly_local[ic]
                    if (bx - ax) * (cyp - ay) - (by - ay) * (cxp - ax) <= 1e-6:
                        continue
                    def inside_tri(px, py):
                        d1 = (px - bx) * (ay - by) - (ax - bx) * (py - by)
                        d2 = (px - cxp) * (by - cyp) - (bx - cxp) * (py - cyp)
                        d3 = (px - ax) * (cyp - ay) - (cxp - ax) * (py - ay)
                        return (d1 >= 0 and d2 >= 0 and d3 >= 0) or (d1 <= 0 and d2 <= 0 and d3 <= 0)
                    if any(inside_tri(poly_local[k][0], poly_local[k][1]) for k in rem if k not in (ia, ib, ic)):
                        continue
                    tris.append((top_idx[ia], top_idx[ib], top_idx[ic]))
                    rem.pop(i)
                    clipped = True
                    break
                if not clipped:
                    break
            if len(rem) == 3:
                tris.append((top_idx[rem[0]], top_idx[rem[1]], top_idx[rem[2]]))
        else:
            half = len(pts)
            for i in range(half - 1):
                l0, l1 = i + 1, i + 2
                r0, r1 = (2 * half - i), (2 * half - i - 1)
                if signed < 0:
                    tris.append((r0, r1, l1))
                    tris.append((r0, l1, l0))
                else:
                    tris.append((l0, l1, r1))
                    tris.append((l0, r1, r0))

        mname = f"SM_AGY_Dam_{label}"
        obj_path = OUT_DIR / f"{mname}.obj"
        lines = [f"# Stage 5H C3 verified OSM dam way/{wid} ({label})"]
        for vx, vy, vz in verts:
            lines.append(f"v {vx:.2f} {-vy:.2f} {vz:.2f}")
        for u, v in uvs:
            lines.append(f"vt {u:.4f} {v:.4f}")
        lines.append("usemtl surface")
        for a, b, c in tris:
            lines.append(f"f {a}/{a} {c}/{c} {b}/{b}")
        obj_path.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
        manifest.append({
            "mesh_name": mname, "osm_id": f"way/{wid}", "label": label,
            "region": reg, "region_dl": f"DL_AGY_{reg}", "access_class": aclass,
            "origin_cm": [round(cx, 1), round(cy, 1), round(base_cm, 1)],
            "crest_m": round(crest_cm / 100.0, 2), "base_m": round(base_cm / 100.0, 2),
            "closed_osm_footprint": closed, "tris": len(tris), "obj_path": str(obj_path),
        })
        print(f"  {mname:30s} way/{wid:<10d} closed={str(closed):5s} base={base_cm/100:.1f}m crest={crest_cm/100:.1f}m tris={len(tris)}")

    (OUT_DIR / "agasthyamalai_c3_dam_manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
    print(f"GENERATED {len(manifest)} DAM MESHES -> {OUT_DIR}")


if __name__ == "__main__":
    main()
