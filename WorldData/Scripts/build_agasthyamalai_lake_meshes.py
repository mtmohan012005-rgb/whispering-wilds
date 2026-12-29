"""Stage 5H C3.4: Build concave-safe, island-hole-respecting flat waterbody OBJ meshes
for all verified impounded reservoirs, lakes, and ponds in agasthyamalai_hydro_roads.json.

Unlike naive centroid fans (which fail on finger-bay reservoirs like Karaiyar, Manimuthar,
Servalar, and Kodayar), this builds an adaptive masked grid mesh:
- Cell kept if center OR any corner is inside outer ring (tucks rim smoothly into banks).
- Cell dropped if center is inside any OSM inner island ring.
- Y-negated + reversed winding (0, 2, 1) for UE 5.8 Interchange OBJ importer (+Z up).
- Surface Z = median interior DEM + lift (0.55 m for major reservoirs, 0.45 m for smaller pools)
  so water sits cleanly above submerged river centerlines (+0.32 m) and fills carved basins.
"""
import json
import math
import pathlib
import numpy as np

HYDRO_JSON = pathlib.Path(r"D:\TheWhisperingWilds\WorldData\Derived\agasthyamalai_hydro_roads.json")
OUT_DIR = pathlib.Path(r"D:\TheWhisperingWilds\WorldData\Generated\Agasthyamalai\LakeMeshes")
OUT_DIR.mkdir(parents=True, exist_ok=True)


def pip_mask(xs, ys, poly):
    inside = np.zeros(xs.shape, dtype=bool)
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % n]
        dy = y2 - y1
        if abs(dy) < 1e-12:
            continue
        cond = ((y1 > ys) != (y2 > ys)) & (xs < (x2 - x1) * (ys - y1) / dy + x1)
        inside ^= cond
    return inside


def grid_step_cm(area_ha):
    if area_ha >= 200.0:
        return 8500.0   # 85 m
    if area_ha >= 50.0:
        return 4800.0   # 48 m
    if area_ha >= 10.0:
        return 2800.0   # 28 m
    return 1800.0       # 18 m


def region_for_xy(x, y):
    if x < -100000.0:
        return "AgasthyakoodamCrest"
    if y < -300000.0:
        return "PapanasamMundanthurai"
    if y > 900000.0:
        return "KalakkadSengaltheri"
    return "ManimutharManjolai"


def main():
    data = json.loads(HYDRO_JSON.read_text(encoding="utf-8"))
    manifest = []
    total_tris = 0

    for wb in data["waterbodies"]:
        outer = [(float(p[0]), float(p[1])) for p in wb["outer_cm"]]
        inners = [[(float(p[0]), float(p[1])) for p in ir] for ir in wb.get("inners_cm", []) if len(ir) >= 3]
        if len(outer) < 3:
            continue

        xs = [p[0] for p in outer]
        ys = [p[1] for p in outer]
        minx, maxx = min(xs), max(xs)
        miny, maxy = min(ys), max(ys)
        cx, cy = wb["center_cm"][0], wb["center_cm"][1]
        surface_lift_m = 0.55 if wb["area_ha"] >= 50.0 else 0.45
        surface_z_cm = (wb["surface_z_m"] + surface_lift_m) * 100.0

        step = grid_step_cm(wb["area_ha"])
        nx = max(2, int(math.ceil((maxx - minx) / step)))
        ny = max(2, int(math.ceil((maxy - miny) / step)))
        # Cap extreme aspect grid counts gently
        if nx * ny > 12000:
            scale = math.sqrt((nx * ny) / 10000.0)
            nx = max(2, int(nx / scale))
            ny = max(2, int(ny / scale))

        gx = np.linspace(minx, maxx, nx + 1)
        gy = np.linspace(miny, maxy, ny + 1)
        GX, GY = np.meshgrid(gx, gy)  # shape (ny+1, nx+1)

        corner_in = pip_mask(GX.ravel(), GY.ravel(), outer).reshape(ny + 1, nx + 1)
        for ir in inners:
            corner_in &= ~pip_mask(GX.ravel(), GY.ravel(), ir).reshape(ny + 1, nx + 1)

        # Cell centers
        CX = 0.5 * (GX[:-1, :-1] + GX[1:, 1:])
        CY = 0.5 * (GY[:-1, :-1] + GY[1:, 1:])
        center_in = pip_mask(CX.ravel(), CY.ravel(), outer).reshape(ny, nx)
        center_in_hole = np.zeros((ny, nx), dtype=bool)
        for ir in inners:
            center_in_hole |= pip_mask(CX.ravel(), CY.ravel(), ir).reshape(ny, nx)

        any_corner = corner_in[:-1, :-1] | corner_in[:-1, 1:] | corner_in[1:, :-1] | corner_in[1:, 1:]
        keep_cell = (center_in | any_corner) & (~center_in_hole)

        if not np.any(keep_cell):
            continue

        # Emit only referenced vertices
        vert_map = {}
        verts = []
        uvs = []
        tris = []
        sx = max(1.0, maxx - minx)
        sy = max(1.0, maxy - miny)

        def get_vid(r, c):
            key = (r, c)
            vid = vert_map.get(key)
            if vid is None:
                px, py = float(GX[r, c]), float(GY[r, c])
                verts.append((px - cx, py - cy, 0.0))
                uvs.append(((px - minx) / sx, (py - miny) / sy))
                vid = len(verts)
                vert_map[key] = vid
            return vid

        rows, cols = np.where(keep_cell)
        for r, c in zip(rows.tolist(), cols.tolist()):
            v00 = get_vid(r, c)
            v10 = get_vid(r, c + 1)
            v11 = get_vid(r + 1, c + 1)
            v01 = get_vid(r + 1, c)
            # Standard CCw in (x,y): (v00, v10, v11), (v00, v11, v01); then Y-negate + swap (0,2,1) in OBJ export!
            tris.append((v00, v10, v11))
            tris.append((v00, v11, v01))

        slug = wb["osm_id"].replace("/", "_")
        mname = f"SM_AGY_Lake_{slug}"
        obj_path = OUT_DIR / f"{mname}.obj"
        lines = [
            f"# Stage 5H C3 Agasthyamalai waterbody {wb['osm_id']} ({wb['name']})",
            f"# Surface Z = {wb['surface_z_m'] + surface_lift_m:.2f} m (med DEM {wb['surface_z_m']:.2f} + {surface_lift_m:.2f} m)",
            f"# Y-negated, winding reversed (0,2,1) for UE 5.8 Interchange OBJ (+Z up)",
            f"o {mname}",
        ]
        for vx, vy, vz in verts:
            lines.append(f"v {vx:.2f} {-vy:.2f} {vz:.2f}")
        for u, v in uvs:
            lines.append(f"vt {u:.4f} {v:.4f}")
        lines.append("vn 0.0 0.0 1.0")
        lines.append("usemtl surface")
        for a, b, c in tris:
            # Reverse winding (a, c, b) for Y-negated coords -> normal points +Z up in UE
            lines.append(f"f {a}/{a}/1 {c}/{c}/1 {b}/{b}/1")
        obj_path.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
        total_tris += len(tris)
        manifest.append({
            "mesh_name": mname,
            "osm_id": wb["osm_id"],
            "name": wb["name"],
            "water_type": wb["water_type"],
            "area_ha": wb["area_ha"],
            "clipped": wb["clipped"],
            "holes": len(inners),
            "region": region_for_xy(cx, cy),
            "region_dl": f"DL_AGY_{region_for_xy(cx, cy)}",
            "center_cm": [round(cx, 1), round(cy, 1), round(surface_z_cm, 1)],
            "surface_z_m": round(wb["surface_z_m"] + surface_lift_m, 2),
            "dem_med_m": wb["surface_z_m"],
            "verts": len(verts),
            "tris": len(tris),
            "obj_path": str(obj_path),
        })
        print(f"  {mname:28s} area={wb['area_ha']:7.2f}ha holes={len(inners)} z={wb['surface_z_m'] + surface_lift_m:7.2f}m verts={len(verts):4d} tris={len(tris):5d} {wb['name']}")

    man_path = OUT_DIR / "agasthyamalai_c3_lake_manifest.json"
    man_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
    print(f"GENERATED {len(manifest)} AGY LAKE MESHES, TOTAL TRIS={total_tris} -> {OUT_DIR}")


if __name__ == "__main__":
    main()
