"""Stage 5G Checkpoint 4: Build flat polygon OBJ meshes for all 9 OSM waterbodies in
shevaroy_hydro_roads.json (including Yercaud Lake rel/3458277, Montfort Lake, Valasaiyur Lake,
Vedapatti Pond). Pure Python (no UE required).
"""
import json
import os

HYDRO_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\shevaroy_hydro_roads.json"
OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\ShevaroyHills\LakeMeshes"
os.makedirs(OUT_DIR, exist_ok=True)

data = json.load(open(HYDRO_JSON, "r", encoding="utf-8"))
manifest = []
for wb in data["waterbodies"]:
    poly = wb.get("poly_cm") or []
    if len(poly) < 3:
        continue
    # Strip closing duplicate point
    if poly[0][0] == poly[-1][0] and poly[0][1] == poly[-1][1]:
        poly = poly[:-1]
    if len(poly) < 3:
        continue
    cx, cy, cz = wb["center_cm"]
    slug = wb["osm_id"].replace("/", "_")
    mname = f"SM_SHV_Lake_{slug}"
    obj_path = os.path.join(OUT_DIR, f"{mname}.obj")
    lines = [f"# Shevaroy OSM waterbody {wb['osm_id']} ({wb['name']})", f"o {mname}"]
    # Vertex 1 = centroid (0,0,0), vertices 2..N+1 = local perimeter
    lines.append("v 0.0 0.0 0.0")
    xs = [p[0] - cx for p in poly]
    ys = [p[1] - cy for p in poly]
    minx, maxx = min(xs), max(xs)
    miny, maxy = min(ys), max(ys)
    sx = max(1.0, maxx - minx)
    sy = max(1.0, maxy - miny)
    lines.append(f"vt 0.500 0.500")
    for p in poly:
        lx, ly = p[0] - cx, p[1] - cy
        lines.append(f"v {lx:.2f} {ly:.2f} 0.0")
        lines.append(f"vt {(lx - minx)/sx:.4f} {(ly - miny)/sy:.4f}")
    lines.append("vn 0.0 0.0 1.0")
    n = len(poly)
    for i in range(n):
        a = 2 + i
        b = 2 + ((i + 1) % n)
        lines.append(f"f 1/1/1 {a}/{a}/1 {b}/{b}/1")
    with open(obj_path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    manifest.append({
        "mesh_name": mname,
        "osm_id": wb["osm_id"],
        "name": wb["name"],
        "center_cm": [round(cx, 1), round(cy, 1), round(cz, 1)],
        "verts": n + 1,
        "tris": n,
        "obj_path": obj_path,
    })

man_path = os.path.join(OUT_DIR, "shevaroy_c4_lake_manifest.json")
with open(man_path, "w", encoding="utf-8") as f:
    json.dump(manifest, f, indent=2)
print(f"Wrote {len(manifest)} lake OBJs -> {OUT_DIR}")
