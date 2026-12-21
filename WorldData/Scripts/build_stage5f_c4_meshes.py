"""Generate Stage 5F Checkpoint 4 Javadi-isolated low-poly OBJ meshes:
- SM_JVD_RoadRibbon_A (LOD0/1): 100 cm along +X, crowned 1200 cm width w/ -45 cm bank skirts (zero floating!)
- SM_JVD_WaterRibbon_A (LOD0/1): 100 cm along +X, 1000 cm width w/ -40 cm submerged edge skirts
- SM_JVD_BridgeDeck_A (LOD0/1): 1000 cm long x 900 cm wide deck + low stone parapets + -350 cm abutments
- 4 real polygon waterbody sheet meshes (ear-clip triangulated in local XY cm + -80 cm rim skirt)
"""
import json
import math
import pathlib

ROOT = pathlib.Path(r"D:\TheWhisperingWilds")
DATA_JSON = ROOT / "WorldData/Derived/javadi_hydro_roads.json"
OUT_DIR = ROOT / "WorldData/Generated/JavadiHills/TransportHydroMeshes"
OUT_DIR.mkdir(parents=True, exist_ok=True)


class ObjWriter:
    def __init__(self):
        self.v = []
        self.vt = []
        self.f = []  # list of (mat, [(vi, vti), ...])

    def add_quad(self, mat, p0, p1, p2, p3, uv0=(0, 0), uv1=(1, 0), uv2=(1, 1), uv3=(0, 1)):
        base = len(self.v) + 1
        tbase = len(self.vt) + 1
        self.v.extend([p0, p1, p2, p3])
        self.vt.extend([uv0, uv1, uv2, uv3])
        # Outward CCW upward winding (+Z normal when p0=(0,-w), p1=(L,-w), p2=(L,+w), p3=(0,+w) => (p1-p0)x(p2-p0) = +Z)
        self.f.append((mat, [(base, tbase), (base + 1, tbase + 1), (base + 2, tbase + 2)]))
        self.f.append((mat, [(base, tbase), (base + 2, tbase + 2), (base + 3, tbase + 3)]))

    def add_tri(self, mat, p0, p1, p2, uv0=(0, 0), uv1=(1, 0), uv2=(0, 1)):
        base = len(self.v) + 1
        tbase = len(self.vt) + 1
        self.v.extend([p0, p1, p2])
        self.vt.extend([uv0, uv1, uv2])
        self.f.append((mat, [(base, tbase), (base + 1, tbase + 1), (base + 2, tbase + 2)]))

    def add_box(self, mat, x0, x1, y0, y1, z0, z1):
        # +Z top
        self.add_quad(mat, (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1))
        # -Z bottom
        self.add_quad(mat, (x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0))
        # +Y side
        self.add_quad(mat, (x0, y1, z0), (x0, y1, z1), (x1, y1, z1), (x1, y1, z0))
        # -Y side
        self.add_quad(mat, (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), (x0, y0, z0))
        # +X end
        self.add_quad(mat, (x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1))
        # -X end
        self.add_quad(mat, (x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1))

    def save(self, path: pathlib.Path):
        # UE 5.8 Interchange OBJ importer converts RH OBJ (x,y,z) -> LH UE (x,-y,z);
        # negate Y here so asymmetric lake polygons match UE world coordinates exactly.
        lines = ["# Stage 5F C4 generated mesh (Y-negated for UE Interchange OBJ)"]
        for x, y, z in self.v:
            lines.append(f"v {x:.2f} {-y:.2f} {z:.2f}")
        for u, v in self.vt:
            lines.append(f"vt {u:.4f} {v:.4f}")
        cur_mat = None
        for mat, verts in self.f:
            if mat != cur_mat:
                lines.append(f"usemtl {mat}")
                cur_mat = mat
            # Reverse winding (0,2,1) alongside Y-negation so RH OBJ normals stay outward/+Z
            # after UE Interchange converts (x,-y,z) -> (x,y,z).
            v_rev = (verts[0], verts[2], verts[1])
            toks = " ".join(f"{vi}/{ti}" for vi, ti in v_rev)
            lines.append(f"f {toks}")
        path.write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
        return len(self.f)


def make_road_ribbon(lod: int) -> ObjWriter:
    """100 cm along +X (0..100), centered on Y=0, crowned surface +24 cm center, +18 cm edge, skirts -55 cm."""
    o = ObjWriter()
    if lod == 0:
        # Left skirt, left lane, right lane, right skirt
        o.add_quad("road", (0, -680, -55), (100, -680, -55), (100, -560, 18), (0, -560, 18), (0, 0), (1, 0), (1, 0.2), (0, 0.2))
        o.add_quad("road", (0, -560, 18), (100, -560, 18), (100, 0, 26), (0, 0, 26), (0, 0.2), (1, 0.2), (1, 0.5), (0, 0.5))
        o.add_quad("road", (0, 0, 26), (100, 0, 26), (100, 560, 18), (0, 560, 18), (0, 0.5), (1, 0.5), (1, 0.8), (0, 0.8))
        o.add_quad("road", (0, 560, 18), (100, 560, 18), (100, 680, -55), (0, 680, -55), (0, 0.8), (1, 0.8), (1, 1.0), (0, 1.0))
    else:
        o.add_quad("road", (0, -620, -45), (100, -620, -45), (100, 0, 24), (0, 0, 24))
        o.add_quad("road", (0, 0, 24), (100, 0, 24), (100, 620, -45), (0, 620, -45))
    return o


def make_water_ribbon(lod: int) -> ObjWriter:
    """100 cm along +X (0..100), centered on Y=0, 1000 cm flat sheet at Z=0 + -45 cm bank skirts."""
    o = ObjWriter()
    if lod == 0:
        o.add_quad("water", (0, -560, -45), (100, -560, -45), (100, -500, 0), (0, -500, 0), (0, 0), (1, 0), (1, 0.1), (0, 0.1))
        o.add_quad("water", (0, -500, 0), (100, -500, 0), (100, 500, 0), (0, 500, 0), (0, 0.1), (1, 0.1), (1, 0.9), (0, 0.9))
        o.add_quad("water", (0, 500, 0), (100, 500, 0), (100, 560, -45), (0, 560, -45), (0, 0.9), (1, 0.9), (1, 1.0), (0, 1.0))
    else:
        o.add_quad("water", (0, -520, -35), (100, -520, -35), (100, 520, -35), (0, 520, -35))
        o.add_quad("water", (0, -500, 0), (100, -500, 0), (100, 500, 0), (0, 500, 0))
    return o


def make_bridge_deck(lod: int) -> ObjWriter:
    """1000 cm long (-500..+500) x 900 cm wide (-450..+450) stone deck + low parapets + deep abutments."""
    o = ObjWriter()
    # Main deck slab (top at Z=+48 cm so gently proud of river crossing)
    o.add_box("stone", -500, 500, -450, 450, -35, 48)
    # Twin parapets
    o.add_box("stone", -500, 500, -450, -395, 48, 128)
    o.add_box("stone", -500, 500, 395, 450, 48, 128)
    # Corner abutments descending -350 cm so zero floating on ravine walls
    if lod == 0:
        o.add_box("stone", -500, -390, -450, 450, -350, -35)
        o.add_box("stone", 390, 500, -450, 450, -350, -35)
        o.add_box("stone", -40, 40, -420, 420, -320, -35)
    else:
        o.add_box("stone", -500, -390, -450, 450, -350, -35)
        o.add_box("stone", 390, 500, -450, 450, -350, -35)
    return o


def _signed_area(pts):
    return sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1] for i in range(len(pts))) * 0.5


def _point_in_tri(p, a, b, c):
    def sign(p1, p2, p3):
        return (p1[0] - p3[0]) * (p2[1] - p3[1]) - (p2[0] - p3[0]) * (p1[1] - p3[1])
    d1, d2, d3 = sign(p, a, b), sign(p, b, c), sign(p, c, a)
    has_neg = (d1 < 0) or (d2 < 0) or (d3 < 0)
    has_pos = (d1 > 0) or (d2 > 0) or (d3 > 0)
    return not (has_neg and has_pos)


def ear_clip_triangulate(poly):
    pts = list(poly)
    if _signed_area(pts) < 0:
        pts.reverse()
    tris = []
    guard = 0
    while len(pts) > 3 and guard < 4000:
        guard += 1
        clipped = False
        n = len(pts)
        for i in range(n):
            a, b, c = pts[(i - 1) % n], pts[i], pts[(i + 1) % n]
            cross = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
            if cross <= 1e-4:
                continue
            if any(_point_in_tri(pts[j], a, b, c) for j in range(n) if j not in ((i - 1) % n, i, (i + 1) % n)):
                continue
            tris.append((a, b, c))
            pts.pop(i)
            clipped = True
            break
        if not clipped:
            break
    if len(pts) == 3:
        tris.append((pts[0], pts[1], pts[2]))
    return tris


def make_lake_sheet(local_poly):
    """Exact polygon flat water sheet at Z=0 with -95 cm shoreline skirt."""
    o = ObjWriter()
    pts = list(local_poly)
    if _signed_area(pts) < 0:
        pts.reverse()
    xs = [p[0] for p in pts]
    ys = [p[1] for p in pts]
    minx, maxx = min(xs), max(xs)
    miny, maxy = min(ys), max(ys)
    dx = max(1.0, maxx - minx)
    dy = max(1.0, maxy - miny)

    tris = ear_clip_triangulate(pts)
    for a, b, c in tris:
        o.add_tri(
            "water",
            (a[0], a[1], 0.0), (b[0], b[1], 0.0), (c[0], c[1], 0.0),
            ((a[0] - minx) / dx, (a[1] - miny) / dy),
            ((b[0] - minx) / dx, (b[1] - miny) / dy),
            ((c[0] - minx) / dx, (c[1] - miny) / dy),
        )
    # Shoreline skirt dipping -95 cm so zero gap on sloping rims
    n = len(pts)
    for i in range(n):
        p0, p1 = pts[i], pts[(i + 1) % n]
        o.add_quad("water", (p0[0], p0[1], 0.0), (p1[0], p1[1], 0.0), (p1[0], p1[1], -95.0), (p0[0], p0[1], -95.0))
    return o


def main():
    manifest = {}
    for name, fn in [
        ("SM_JVD_RoadRibbon_A", make_road_ribbon),
        ("SM_JVD_WaterRibbon_A", make_water_ribbon),
        ("SM_JVD_BridgeDeck_A", make_bridge_deck),
    ]:
        tris = []
        for lod in (0, 1):
            p = OUT_DIR / f"{name}_LOD{lod}.obj"
            tris.append(fn(lod).save(p))
        manifest[name] = {"lods": 2, "tris": tris}

    # Generate exact waterbody sheets from javadi_hydro_roads.json
    data = json.loads(DATA_JSON.read_text(encoding="utf-8"))
    for wb in data["waterbodies"]:
        cx, cy = wb["center_cm"]
        local_poly = [(x - cx, y - cy) for x, y in wb["polygon_cm"]]
        wname = "SM_JVD_Lake_Komutteri" if wb["id"] == "ref_komutteri_lake" else f"SM_JVD_Lake_{wb['osm_id']}"
        p = OUT_DIR / f"{wname}_LOD0.obj"
        t = make_lake_sheet(local_poly).save(p)
        manifest[wname] = {"lods": 1, "tris": [t], "id": wb["id"], "name": wb["name"], "area_ha": wb["area_ha"]}

    (OUT_DIR / "javadi_c4_meshes_manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8", newline="\n")
    print("C4 MESHES:", json.dumps(manifest, indent=2))
    print("\nHYDRO DETAILS:")
    for grp in ("rivers", "streams", "dem_inferred_channels", "waterbodies", "hydro_structures"):
        print(f"  [{grp}] ({len(data[grp])}):")
        for x in data[grp]:
            print("   ", x.get("id"), repr(x.get("name", "")), x.get("kind"), x.get("classification"), x.get("length_m") or x.get("area_ha"))


if __name__ == "__main__":
    main()
