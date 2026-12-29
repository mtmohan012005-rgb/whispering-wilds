"""Stage 5H C3.2: Build verified Agasthyamalai & KMTR Hydrology & Transport JSON
and labeled diagnostic overview PNG from cached OSM Overpass extract
(ODbL 1.0: (c) OpenStreetMap contributors) and Copernicus DEM GLO-30 DSM (2017x2017).

Strict honesty rules:
- Deduplicates way/553812526 (outer of rel/7910017 Papansam-Karaiyar Reservoir).
- Excludes sloping waterway/river polygons (water=river) from flat reservoir meshes.
- Preserves inner island rings for multipolygon reservoirs.
- Separates Karaiyar Upper Dam (way/84158787) vs Papanasam Lower Dam (way/1033000561).
- Tags access classifications: PUBLIC, REGULATED, RESTRICTED, KERALA_CROSS_BORDER, UNVERIFIED.
- Never invents real coordinates, dams, waterfalls, rivers, or roads.

Outputs:
  - WorldData/Derived/agasthyamalai_hydro_roads.json
  - WorldData/Derived/agasthyamalai_hydro_roads_overview.png
"""
import json
import math
import pathlib
import numpy as np
from PIL import Image, ImageDraw

ROOT = pathlib.Path(r"D:\TheWhisperingWilds")
META_PATH = ROOT / "WorldData/Derived/Agasthyamalai_KMTR_32km_2017x2017_metadata.json"
H16_PATH = ROOT / "WorldData/Derived/Agasthyamalai_KMTR_32km_2017x2017_height16.png"
HS_PATH = ROOT / "WorldData/Derived/Agasthyamalai_KMTR_32km_2017x2017_hillshade.png"
OSM_PATH = ROOT / "WorldData/Derived/agasthyamalai_osm_extract.json"

OUT_JSON = ROOT / "WorldData/Derived/agasthyamalai_hydro_roads.json"
OUT_IMG = ROOT / "WorldData/Derived/agasthyamalai_hydro_roads_overview.png"

meta = json.loads(META_PATH.read_text(encoding="utf-8"))
W0, S0, E0, N0 = meta["window"]["bounds_4326"]
EXT_CM = 3225600.0
HALF_CM = 1612800.0
MARGIN_CM = 1000.0  # 10 m inside edge

h16 = np.array(Image.open(H16_PATH), dtype=np.float32)
Z_MIN = float(meta["elevation"]["min_m"])
Z_MAX = float(meta["elevation"]["max_m"])
DEM_M = Z_MIN + (h16 / 65535.0) * (Z_MAX - Z_MIN)
H, W = DEM_M.shape


def ll_to_ue(lat, lon):
    u = (lon - W0) / (E0 - W0)
    v = (N0 - lat) / (N0 - S0)
    return (u * EXT_CM - HALF_CM, v * EXT_CM - HALF_CM)


def ue_to_ll(x, y):
    u = (x + HALF_CM) / EXT_CM
    v = (y + HALF_CM) / EXT_CM
    return (N0 - v * (N0 - S0), W0 + u * (E0 - W0))


def sample_dem_m(x, y):
    u = max(0.0, min(1.0, (x + HALF_CM) / EXT_CM)) * (W - 1)
    v = max(0.0, min(1.0, (y + HALF_CM) / EXT_CM)) * (H - 1)
    c0, r0 = int(math.floor(u)), int(math.floor(v))
    c1, r1 = min(W - 1, c0 + 1), min(H - 1, r0 + 1)
    fu, fv = u - c0, v - r0
    return float(
        (DEM_M[r0, c0] * (1 - fu) + DEM_M[r0, c1] * fu) * (1 - fv)
        + (DEM_M[r1, c0] * (1 - fu) + DEM_M[r1, c1] * fu) * fv
    )


def inside_cm(x, y):
    lim = HALF_CM - MARGIN_CM
    return -lim <= x <= lim and -lim <= y <= lim


def clip_poly_to_rect(geom):
    """Split polyline into contiguous segments strictly inside the world rect (with margin)."""
    lim = HALF_CM - MARGIN_CM
    segs, cur = [], []
    for p in geom:
        x, y = ll_to_ue(p["lat"], p["lon"])
        if -lim <= x <= lim and -lim <= y <= lim:
            cur.append((round(x, 1), round(y, 1)))
        else:
            if len(cur) >= 2:
                segs.append(cur)
            cur = []
    if len(cur) >= 2:
        segs.append(cur)
    return segs


def clip_closed_poly_sh(pts, lim=HALF_CM - MARGIN_CM):
    """Sutherland-Hodgman clip of a closed 2D polygon to [-lim, lim]^2."""
    def clip_edge(poly, inside_fn, intersect_fn):
        if not poly:
            return []
        out = []
        prev = poly[-1]
        prev_in = inside_fn(prev)
        for cur in poly:
            cur_in = inside_fn(cur)
            if cur_in:
                if not prev_in:
                    out.append(intersect_fn(prev, cur))
                out.append(cur)
            elif prev_in:
                out.append(intersect_fn(prev, cur))
            prev, prev_in = cur, cur_in
        return out

    def ix_x(a, b, xv):
        t = (xv - a[0]) / (b[0] - a[0]) if abs(b[0] - a[0]) > 1e-9 else 0.0
        return (xv, a[1] + t * (b[1] - a[1]))

    def ix_y(a, b, yv):
        t = (yv - a[1]) / (b[1] - a[1]) if abs(b[1] - a[1]) > 1e-9 else 0.0
        return (a[0] + t * (b[0] - a[0]), yv)

    p = list(pts)
    p = clip_edge(p, lambda q: q[0] >= -lim, lambda a, b: ix_x(a, b, -lim))
    p = clip_edge(p, lambda q: q[0] <= lim, lambda a, b: ix_x(a, b, lim))
    p = clip_edge(p, lambda q: q[1] >= -lim, lambda a, b: ix_y(a, b, -lim))
    p = clip_edge(p, lambda q: q[1] <= lim, lambda a, b: ix_y(a, b, lim))
    return p


def stitch_rings(way_geoms):
    """Chain unordered OSM relation member geometries into closed rings (matching endpoints within ~5 m)."""
    segs = [[ll_to_ue(p["lat"], p["lon"]) for p in g] for g in way_geoms if len(g) >= 2]
    rings = []
    used = [False] * len(segs)
    tol = 500.0  # 5 m in cm
    for i in range(len(segs)):
        if used[i]:
            continue
        used[i] = True
        ring = list(segs[i])
        while True:
            if math.hypot(ring[-1][0] - ring[0][0], ring[-1][1] - ring[0][1]) < tol and len(ring) >= 4:
                break
            matched = False
            for j in range(len(segs)):
                if used[j]:
                    continue
                s = segs[j]
                if math.hypot(ring[-1][0] - s[0][0], ring[-1][1] - s[0][1]) < tol:
                    ring.extend(s[1:])
                    used[j] = True
                    matched = True
                    break
                if math.hypot(ring[-1][0] - s[-1][0], ring[-1][1] - s[-1][1]) < tol:
                    ring.extend(reversed(s[:-1]))
                    used[j] = True
                    matched = True
                    break
            if not matched:
                break
        if len(ring) >= 3:
            if math.hypot(ring[-1][0] - ring[0][0], ring[-1][1] - ring[0][1]) < 1.0:
                ring = ring[:-1]
            if len(ring) >= 3:
                rings.append(ring)
    return rings


def poly_area_m2(pts):
    if len(pts) < 3:
        return 0.0
    s = 0.0
    for i in range(len(pts)):
        x1, y1 = pts[i]
        x2, y2 = pts[(i + 1) % len(pts)]
        s += x1 * y2 - x2 * y1
    return abs(s) * 0.5 / 10000.0


def poly_len_m(pts):
    return sum(math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]) for i in range(len(pts) - 1)) / 100.0


def pip_mask(xs, ys, poly):
    """Vectorized even-odd point-in-polygon for 1D arrays xs, ys."""
    inside = np.zeros(xs.shape, dtype=bool)
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % n]
        cond = ((y1 > ys) != (y2 > ys)) & (xs < (x2 - x1) * (ys - y1) / ((y2 - y1) if abs(y2 - y1) > 1e-12 else 1e-12) + x1)
        inside ^= cond
    return inside


def sample_interior_z_stats(outer, inners):
    xs = [p[0] for p in outer]
    ys = [p[1] for p in outer]
    minx, maxx = min(xs), max(xs)
    miny, maxy = min(ys), max(ys)
    gx = np.linspace(minx, maxx, 36)
    gy = np.linspace(miny, maxy, 36)
    XX, YY = np.meshgrid(gx, gy)
    xf, yf = XX.ravel(), YY.ravel()
    m = pip_mask(xf, yf, outer)
    for inn in inners:
        if len(inn) >= 3:
            m &= ~pip_mask(xf, yf, inn)
    pts_x, pts_y = xf[m], yf[m]
    if len(pts_x) == 0:
        pts_x = np.array(xs)
        pts_y = np.array(ys)
    zs = np.array([sample_dem_m(float(px), float(py)) for px, py in zip(pts_x, pts_y)], dtype=np.float32)
    return {
        "sample_count": int(len(zs)),
        "min_m": round(float(np.min(zs)), 2),
        "p15_m": round(float(np.percentile(zs, 15)), 2),
        "p25_m": round(float(np.percentile(zs, 25)), 2),
        "median_m": round(float(np.median(zs)), 2),
        "p75_m": round(float(np.percentile(zs, 75)), 2),
        "max_m": round(float(np.max(zs)), 2),
        "spread_m": round(float(np.max(zs) - np.min(zs)), 2),
    }


def classify_road_access(tags, mid_lat, mid_lon, mid_z_m):
    ref = str(tags.get("ref", ""))
    name = str(tags.get("name", ""))
    acc = str(tags.get("access", "")).lower()
    hw = str(tags.get("highway", ""))
    nl = name.lower()
    # Kerala cross-border corridors (west of crest divide)
    if any(k in nl for k in ("amboori", "vazhichal", "vithura", "bonacaud", "athirumala", "nedumangad", "kuttamala", "kumbichal", "anakulam", "thudiyamkonam", "mayam", "koottappu", "pantha", "kuzhithurai")) or ref == "SH3" or (mid_lon < 77.248 and mid_lat < 8.67):
        if "agastyar" in nl or "agasthyar" in nl or "athirumala" in nl:
            return "RESTRICTED_KERALA_PERMIT"
        return "KERALA_CROSS_BORDER"
    # Foothills public corridors
    if ref in ("SH40", "SH40B", "SH41A", "MDR1157", "MDR1158", "MDR1290", "MDR16") or "ambasamudram bypass" in nl or "thamirabarani new bridge" in nl:
        return "PUBLIC"
    # SH-178 Papanasam -> Upper Dam road: regulated past Papanasam forest checkpost
    if ref == "SH178":
        if mid_lon < 77.365 or mid_z_m > 120.0:
            return "REGULATED_KMTR_CHECKPOST"
        return "PUBLIC"
    # Manjolai / Oothu / Nalumukku / Upper Kodayar restoration & KMTR corridor
    if (8.50 <= mid_lat <= 8.635 and 77.32 <= mid_lon <= 77.435 and mid_z_m >= 180.0):
        return "RESTRICTED_KMTR_RESTORATION"
    if mid_z_m >= 350.0 and hw in ("tertiary", "unclassified", "track", "path"):
        return "RESTRICTED_KMTR_CORE_OR_BORDER"
    if acc in ("private", "no", "restricted", "permit"):
        return "RESTRICTED"
    if acc == "permissive":
        return "REGULATED"
    return "PUBLIC_OR_LOCAL"


def seg_intersect(a1, a2, b1, b2):
    x1, y1 = a1; x2, y2 = a2; x3, y3 = b1; x4, y4 = b2
    denom = (x1 - x2) * (y3 - y4) - (y1 - y2) * (x3 - x4)
    if abs(denom) < 1e-6:
        return None
    t = ((x1 - x3) * (y3 - y4) - (y1 - y3) * (x3 - x4)) / denom
    u = -((x1 - x2) * (y1 - y3) - (y1 - y2) * (x1 - x3)) / denom
    if 0.0 <= t <= 1.0 and 0.0 <= u <= 1.0:
        return (round(x1 + t * (x2 - x1), 1), round(y1 + t * (y2 - y1), 1))
    return None


def main():
    osm = json.loads(OSM_PATH.read_text(encoding="utf-8"))
    els = osm["elements"]

    # Collect member way IDs of multipolygon water relations to avoid duplicating outer ways
    rel_outer_way_ids = set()
    rel_name_fallback = {}
    way_by_id = {e["id"]: e for e in els if e["type"] == "way"}
    for e in els:
        if e["type"] == "relation" and (e.get("tags", {}).get("natural") == "water" or e.get("tags", {}).get("landuse") == "reservoir"):
            for m in e.get("members", []):
                if m.get("role") == "outer" and m.get("type") == "way":
                    rel_outer_way_ids.add(m["ref"])
                    ow = way_by_id.get(m["ref"])
                    if ow and ow.get("tags", {}).get("name") and not e.get("tags", {}).get("name"):
                        rel_name_fallback[e["id"]] = ow["tags"]["name"]

    major_roads, local_roads, tracks_trails = [], [], []
    rivers, streams, canals = [], [], []
    waterbodies, excluded_waterbodies = [], []
    dams, waterfalls, places, viewpoints, peaks = [], [], [], [], []
    osm_bridge_ways = []

    for e in els:
        tags = e.get("tags", {})
        if e["type"] == "way" and "geometry" in e:
            hw = tags.get("highway")
            ww = tags.get("waterway")
            if hw:
                ref = str(tags.get("ref", ""))
                name = str(tags.get("name", ""))
                br_tag = str(tags.get("bridge", ""))
                segs = clip_poly_to_rect(e["geometry"])
                for s in segs:
                    ln = poly_len_m(s)
                    if ln < 20.0:
                        continue
                    mid = s[len(s) // 2]
                    mlat, mlon = ue_to_ll(mid[0], mid[1])
                    mz = sample_dem_m(mid[0], mid[1])
                    aclass = classify_road_access(tags, mlat, mlon, mz)
                    pts_xyz = [[p[0], p[1], round(sample_dem_m(p[0], p[1]) * 100.0, 1)] for p in s]
                    rec = {
                        "osm_id": f"way/{e['id']}",
                        "hw": hw,
                        "ref": ref,
                        "name": name,
                        "access_tag": str(tags.get("access", "")),
                        "access_class": aclass,
                        "is_bridge": br_tag in ("yes", "viaduct"),
                        "bridge_tag": br_tag,
                        "len_m": round(ln, 1),
                        "mid_ll": [round(mlat, 5), round(mlon, 5)],
                        "mid_z_m": round(mz, 1),
                        "pts_cm": pts_xyz,
                    }
                    if rec["is_bridge"]:
                        osm_bridge_ways.append({
                            "osm_id": f"way/{e['id']}",
                            "source": "VERIFIED_OSM_BRIDGE_WAY",
                            "hw": hw,
                            "ref": ref,
                            "name": name,
                            "access_class": aclass,
                            "len_m": round(ln, 1),
                            "start_cm": pts_xyz[0],
                            "end_cm": pts_xyz[-1],
                            "center_cm": [round((pts_xyz[0][0] + pts_xyz[-1][0]) * 0.5, 1), round((pts_xyz[0][1] + pts_xyz[-1][1]) * 0.5, 1), round((pts_xyz[0][2] + pts_xyz[-1][2]) * 0.5, 1)],
                            "lat_lon": [round(mlat, 5), round(mlon, 5)],
                        })
                    if hw in ("trunk", "primary", "secondary"):
                        major_roads.append(rec)
                    elif hw in ("tertiary", "unclassified", "service"):
                        local_roads.append(rec)
                    else:
                        tracks_trails.append(rec)
            elif ww in ("river", "stream", "drain", "canal"):
                name = str(tags.get("name", ""))
                segs = clip_poly_to_rect(e["geometry"])
                for s in segs:
                    ln = poly_len_m(s)
                    if ln < 25.0:
                        continue
                    pts_xyz = [[p[0], p[1], round(sample_dem_m(p[0], p[1]) * 100.0, 1)] for p in s]
                    z0, z1 = pts_xyz[0][2] / 100.0, pts_xyz[-1][2] / 100.0
                    reversed_flag = False
                    if z1 > z0 + 3.5:
                        pts_xyz = list(reversed(pts_xyz))
                        reversed_flag = True
                        z0, z1 = pts_xyz[0][2] / 100.0, pts_xyz[-1][2] / 100.0
                    rec = {
                        "osm_id": f"way/{e['id']}",
                        "ww": ww,
                        "name": name,
                        "len_m": round(ln, 1),
                        "z_start_m": round(z0, 1),
                        "z_end_m": round(z1, 1),
                        "reversed_for_downhill": reversed_flag,
                        "pts_cm": pts_xyz,
                    }
                    if ww == "river":
                        rivers.append(rec)
                    elif ww == "canal" or ww == "drain":
                        canals.append(rec)
                    else:
                        streams.append(rec)
            elif ww in ("dam", "weir") or tags.get("man_made") == "dam":
                pts = [ll_to_ue(p["lat"], p["lon"]) for p in e["geometry"]]
                cx = sum(p[0] for p in pts) / len(pts)
                cy = sum(p[1] for p in pts) / len(pts)
                if inside_cm(cx, cy):
                    clat, clon = ue_to_ll(cx, cy)
                    zs = [sample_dem_m(p[0], p[1]) for p in pts]
                    dams.append({
                        "osm_id": f"way/{e['id']}",
                        "kind": ww or "dam",
                        "name": str(tags.get("name", "")),
                        "lat": round(clat, 5),
                        "lon": round(clon, 5),
                        "pos_cm": [round(cx, 1), round(cy, 1), round(sample_dem_m(cx, cy) * 100.0, 1)],
                        "z_range_m": [round(min(zs), 1), round(max(zs), 1)],
                        "len_m": round(poly_len_m(pts), 1),
                    })
            elif (tags.get("natural") == "water" or tags.get("landuse") == "reservoir") and e["id"] not in rel_outer_way_ids:
                wtype = str(tags.get("water", ""))
                nm = str(tags.get("name", ""))
                if wtype == "river":
                    excluded_waterbodies.append({"osm_id": f"way/{e['id']}", "reason": "sloping_riverbed_polygon", "name": nm})
                    continue
                pts_raw = [ll_to_ue(p["lat"], p["lon"]) for p in e["geometry"]]
                if len(pts_raw) < 3:
                    continue
                if math.hypot(pts_raw[0][0] - pts_raw[-1][0], pts_raw[0][1] - pts_raw[-1][1]) < 1.0:
                    pts_raw = pts_raw[:-1]
                pts = clip_closed_poly_sh(pts_raw)
                if len(pts) < 3:
                    excluded_waterbodies.append({"osm_id": f"way/{e['id']}", "reason": "outside_bounds", "name": nm})
                    continue
                area_m2 = poly_area_m2(pts)
                if area_m2 < 2500.0:  # < 50x50 m tiny pond
                    excluded_waterbodies.append({"osm_id": f"way/{e['id']}", "reason": f"tiny_area_{area_m2:.0f}m2", "name": nm})
                    continue
                zstats = sample_interior_z_stats(pts, [])
                xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
                cx, cy = sum(xs) / len(xs), sum(ys) / len(ys)
                clat, clon = ue_to_ll(cx, cy)
                waterbodies.append({
                    "osm_id": f"way/{e['id']}",
                    "name": nm or f"Unnamed_{wtype or 'water'}_{e['id']}",
                    "water_type": wtype or "water",
                    "intermittent": str(tags.get("intermittent", "")),
                    "clipped": len(pts) != len(pts_raw) or any(abs(p[0]) >= HALF_CM - MARGIN_CM - 1.0 or abs(p[1]) >= HALF_CM - MARGIN_CM - 1.0 for p in pts),
                    "area_ha": round(area_m2 / 10000.0, 2),
                    "span_m": [round((max(xs) - min(xs)) / 100.0, 1), round((max(ys) - min(ys)) / 100.0, 1)],
                    "center_ll": [round(clat, 5), round(clon, 5)],
                    "center_cm": [round(cx, 1), round(cy, 1), round(zstats["median_m"] * 100.0, 1)],
                    "z_stats": zstats,
                    "surface_z_m": zstats["median_m"],
                    "outer_cm": [[round(p[0], 1), round(p[1], 1)] for p in pts],
                    "inners_cm": [],
                })
        elif e["type"] == "relation" and (tags.get("natural") == "water" or tags.get("landuse") == "reservoir"):
            nm = str(tags.get("name", "")) or rel_name_fallback.get(e["id"], f"Unnamed_rel_{e['id']}")
            outer_geoms = [m["geometry"] for m in e.get("members", []) if m.get("role") == "outer" and "geometry" in m]
            inner_geoms = [m["geometry"] for m in e.get("members", []) if m.get("role") == "inner" and "geometry" in m]
            outer_rings = stitch_rings(outer_geoms)
            inner_rings = stitch_rings(inner_geoms)
            if not outer_rings:
                excluded_waterbodies.append({"osm_id": f"rel/{e['id']}", "reason": "no_outer_ring", "name": nm})
                continue
            # Take largest outer ring (or keep each valid clipped ring)
            kept_any = False
            for ridx, oring in enumerate(outer_rings):
                pts = clip_closed_poly_sh(oring)
                if len(pts) < 3:
                    continue
                area_m2 = poly_area_m2(pts)
                if area_m2 < 2500.0:
                    continue
                inners_clipped = [ip for ip in (clip_closed_poly_sh(ir) for ir in inner_rings) if len(ip) >= 3 and poly_area_m2(ip) >= 100.0]
                zstats = sample_interior_z_stats(pts, inners_clipped)
                xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
                cx, cy = sum(xs) / len(xs), sum(ys) / len(ys)
                clat, clon = ue_to_ll(cx, cy)
                waterbodies.append({
                    "osm_id": f"rel/{e['id']}" + (f"_p{ridx}" if len(outer_rings) > 1 else ""),
                    "name": nm,
                    "water_type": str(tags.get("water", "reservoir")),
                    "intermittent": str(tags.get("intermittent", "")),
                    "clipped": any(abs(p[0]) >= HALF_CM - MARGIN_CM - 1.0 or abs(p[1]) >= HALF_CM - MARGIN_CM - 1.0 for p in pts),
                    "area_ha": round(area_m2 / 10000.0, 2),
                    "span_m": [round((max(xs) - min(xs)) / 100.0, 1), round((max(ys) - min(ys)) / 100.0, 1)],
                    "center_ll": [round(clat, 5), round(clon, 5)],
                    "center_cm": [round(cx, 1), round(cy, 1), round(zstats["median_m"] * 100.0, 1)],
                    "z_stats": zstats,
                    "surface_z_m": zstats["median_m"],
                    "outer_cm": [[round(p[0], 1), round(p[1], 1)] for p in pts],
                    "inners_cm": [[[round(p[0], 1), round(p[1], 1)] for p in ir] for ir in inners_clipped],
                })
                kept_any = True
            if not kept_any:
                excluded_waterbodies.append({"osm_id": f"rel/{e['id']}", "reason": "outside_bounds", "name": nm})
        elif e["type"] == "node":
            lat, lon = e["lat"], e["lon"]
            x, y = ll_to_ue(lat, lon)
            if not inside_cm(x, y):
                continue
            z_m = sample_dem_m(x, y)
            z_cm = round(z_m * 100.0, 1)
            if tags.get("waterway") == "waterfall":
                nm = str(tags.get("name") or tags.get("name:en") or f"Waterfall_{e['id']}")
                waterfalls.append({
                    "osm_id": f"node/{e['id']}",
                    "name": nm,
                    "name_ta": str(tags.get("name:ta", "")),
                    "wikidata": str(tags.get("wikidata", "")),
                    "lat": round(lat, 5),
                    "lon": round(lon, 5),
                    "z_m": round(z_m, 1),
                    "pos_cm": [round(x, 1), round(y, 1), z_cm],
                    "access_class": "RESTRICTED_KMTR_CORE" if "banatheer" in nm.lower() else ("KERALA_CROSS_BORDER" if "anakulam" in nm.lower() else "REGULATED_FOREST_ENTRY"),
                })
            elif tags.get("place"):
                places.append({"osm_id": f"node/{e['id']}", "type": tags["place"], "name": str(tags.get("name", "")), "lat": round(lat, 5), "lon": round(lon, 5), "z_m": round(z_m, 1), "pos_cm": [round(x, 1), round(y, 1), z_cm]})
            elif tags.get("tourism") in ("viewpoint", "attraction"):
                viewpoints.append({"osm_id": f"node/{e['id']}", "type": tags["tourism"], "name": str(tags.get("name", "")), "lat": round(lat, 5), "lon": round(lon, 5), "z_m": round(z_m, 1), "pos_cm": [round(x, 1), round(y, 1), z_cm]})
            elif tags.get("natural") == "peak":
                peaks.append({"osm_id": f"node/{e['id']}", "name": str(tags.get("name", "")), "ele_tag": str(tags.get("ele", "")), "lat": round(lat, 5), "lon": round(lon, 5), "z_m": round(z_m, 1), "pos_cm": [round(x, 1), round(y, 1), z_cm]})

    # Sort waterbodies largest first
    waterbodies.sort(key=lambda w: w["area_ha"], reverse=True)

    # Also compute road x river/stream intersection crossings (separate from verified bridge ways)
    raw_crossings = []
    for rgroup, rtier in [(major_roads, "major"), (local_roads, "local")]:
        for r in rgroup:
            if r["is_bridge"]:
                continue
            rp = r["pts_cm"]
            for wgroup in (rivers, streams):
                for w in wgroup:
                    wp = w["pts_cm"]
                    for i in range(len(rp) - 1):
                        for j in range(len(wp) - 1):
                            hit = seg_intersect((rp[i][0], rp[i][1]), (rp[i + 1][0], rp[i + 1][1]), (wp[j][0], wp[j][1]), (wp[j + 1][0], wp[j + 1][1]))
                            if hit:
                                raw_crossings.append({
                                    "source": "INFERRED_ROAD_WATER_CROSSING",
                                    "tier": rtier,
                                    "road_osm_id": r["osm_id"],
                                    "water_osm_id": w["osm_id"],
                                    "road_ref": r["ref"] or r["name"],
                                    "access_class": r["access_class"],
                                    "pos_cm": [hit[0], hit[1], round(sample_dem_m(hit[0], hit[1]) * 100.0, 1)],
                                })
    inferred_crossings = []
    for c in raw_crossings:
        cx, cy = c["pos_cm"][0], c["pos_cm"][1]
        if any(math.hypot(cx - b["center_cm"][0], cy - b["center_cm"][1]) < 6000.0 for b in osm_bridge_ways):
            continue
        if any(math.hypot(cx - b["pos_cm"][0], cy - b["pos_cm"][1]) < 6000.0 for b in inferred_crossings):
            continue
        inferred_crossings.append(c)

    # Check key web-referenced non-OSM points against DEM
    web_refs = []
    for label, lat, lon, note in [
        ("Muthukuzhivayal_swamp_web_ref", 8.4926, 77.3803, "High plateau wetland near Upper Kodayar (~1324-1364m per web refs; NOT in OSM extract)"),
        ("Muthukuzhivayal_old_blogspot_WRONG", 8.3900, 77.3700, "Outside bounds; prior DEM check was ~181.7m - REJECTED"),
        ("Kuthiraivetti_FRH_web_ref", 8.5946, 77.3591, "Forest Rest House / grassland near Oothu (~1144-1500m per web refs; RESTRICTED KMTR)"),
        ("Papanasam_Lower_Dam_wikimapia", 8.70056, 77.35611, "Lower weir/reservoir reference (OSM way/1033000561 = 8.69708, 77.35791)"),
        ("Karaiyar_Wikipedia_conflated_WRONG", 8.71194, 77.39306, "Wikipedia conflates Upper Dam with foothill point (DEM ~87m) - REJECTED; real OSM way/84158787 = 8.65071, 77.31150 (~245m)"),
        ("Agasthyakoodam_mislocated_OSM_pin", 8.61670, 77.23330, "OSM node/13621219202 attraction pin ~1.3km west of summit - USE node/7801544838"),
    ]:
        x, y = ll_to_ue(lat, lon)
        inb = inside_cm(x, y)
        web_refs.append({
            "label": label,
            "lat": lat, "lon": lon,
            "in_bounds": inb,
            "dem_m": round(sample_dem_m(x, y), 1) if inb else None,
            "note": note,
        })

    # Re-verify downhill direction across all river/stream/canal ways
    uphill_errors = 0
    for grp in (rivers, streams, canals):
        for w in grp:
            if w["z_end_m"] > w["z_start_m"] + 3.5:
                uphill_errors += 1

    out = {
        "meta": osm.get("_meta", {}),
        "region": "TN_AGASTHYAMALAI_KMTR",
        "extent_cm": EXT_CM,
        "bounds_4326": [W0, S0, E0, N0],
        "counts": {
            "major_roads": len(major_roads),
            "major_km": round(sum(r["len_m"] for r in major_roads) / 1000.0, 2),
            "local_roads": len(local_roads),
            "local_km": round(sum(r["len_m"] for r in local_roads) / 1000.0, 2),
            "tracks_trails": len(tracks_trails),
            "tracks_km": round(sum(r["len_m"] for r in tracks_trails) / 1000.0, 2),
            "rivers": len(rivers),
            "rivers_km": round(sum(w["len_m"] for w in rivers) / 1000.0, 2),
            "streams": len(streams),
            "streams_km": round(sum(w["len_m"] for w in streams) / 1000.0, 2),
            "canals_drains": len(canals),
            "canals_km": round(sum(w["len_m"] for w in canals) / 1000.0, 2),
            "waterbodies_kept": len(waterbodies),
            "waterbodies_excluded": len(excluded_waterbodies),
            "dams_weirs": len(dams),
            "waterfalls": len(waterfalls),
            "osm_bridge_ways": len(osm_bridge_ways),
            "inferred_crossings": len(inferred_crossings),
            "places": len(places),
            "viewpoints": len(viewpoints),
            "peaks": len(peaks),
            "uphill_water_errors": uphill_errors,
            "water_ways_reversed_for_downhill": sum(1 for g in (rivers, streams, canals) for w in g if w["reversed_for_downhill"]),
        },
        "major_roads": major_roads,
        "local_roads": local_roads,
        "tracks_trails": tracks_trails,
        "rivers": rivers,
        "streams": streams,
        "canals": canals,
        "waterbodies": waterbodies,
        "excluded_waterbodies": excluded_waterbodies,
        "dams": dams,
        "waterfalls": waterfalls,
        "osm_bridge_ways": osm_bridge_ways,
        "inferred_crossings": inferred_crossings,
        "places": places,
        "viewpoints": viewpoints,
        "peaks": peaks,
        "web_reference_checks": web_refs,
    }
    OUT_JSON.write_text(json.dumps(out, indent=2, ensure_ascii=False), encoding="utf-8")

    # Render diagnostic overview PNG onto hillshade
    S = 1280
    hs = Image.open(HS_PATH).convert("RGBA").resize((S, S))
    dr = ImageDraw.Draw(hs, "RGBA")

    def px(x, y):
        return (int((x + HALF_CM) / EXT_CM * (S - 1)), int((y + HALF_CM) / EXT_CM * (S - 1)))

    # Waterbodies first (with island cutouts via mask-like dark fill)
    for wb in waterbodies:
        pts = [px(p[0], p[1]) for p in wb["outer_cm"]]
        if len(pts) >= 3:
            dr.polygon(pts, fill=(32, 130, 225, 200), outline=(145, 225, 255, 255))
        for ir in wb["inners_cm"]:
            ipts = [px(p[0], p[1]) for p in ir]
            if len(ipts) >= 3:
                dr.polygon(ipts, fill=(100, 95, 80, 220), outline=(220, 210, 180, 255))

    # Networks
    for group, col, width in [
        (tracks_trails, (195, 160, 100, 220), 1),
        (local_roads, (235, 215, 145, 235), 2),
        (major_roads, (255, 150, 35, 255), 3),
        (canals, (95, 205, 195, 210), 1),
        (streams, (70, 185, 255, 235), 2),
        (rivers, (25, 115, 255, 255), 4),
    ]:
        for item in group:
            pts = [px(p[0], p[1]) for p in item["pts_cm"]]
            if len(pts) >= 2:
                dr.line(pts, fill=col, width=width)

    # Highlight SH-178 & SH-40 distinctly
    for r in major_roads:
        if r["ref"] == "SH178":
            dr.line([px(p[0], p[1]) for p in r["pts_cm"]], fill=(255, 70, 70, 255), width=4)
        elif r["ref"] == "SH40":
            dr.line([px(p[0], p[1]) for p in r["pts_cm"]], fill=(255, 220, 40, 255), width=4)

    # Dams
    for d in dams:
        x, y = px(d["pos_cm"][0], d["pos_cm"][1])
        dr.rectangle((x - 5, y - 5, x + 5, y + 5), fill=(255, 40, 200, 255), outline=(255, 255, 255, 255))

    # Waterfalls
    for wf in waterfalls:
        x, y = px(wf["pos_cm"][0], wf["pos_cm"][1])
        dr.ellipse((x - 6, y - 6, x + 6, y + 6), fill=(0, 255, 255, 255), outline=(0, 0, 0, 255))
        dr.text((x + 8, y - 6), wf["name"], fill=(0, 255, 255, 255))

    # Named major reservoirs labels
    for wb in waterbodies[:8]:
        x, y = px(wb["center_cm"][0], wb["center_cm"][1])
        dr.text((x - 45, y - 6), f"{wb['name']} ({wb['surface_z_m']:.0f}m)", fill=(235, 250, 255, 255))

    # Key places/peaks
    for pk in peaks:
        if "agasthya" in pk["name"].lower():
            x, y = px(pk["pos_cm"][0], pk["pos_cm"][1])
            dr.polygon([(x, y - 8), (x - 7, y + 6), (x + 7, y + 6)], fill=(255, 255, 255, 255), outline=(0, 0, 0, 255))
            dr.text((x + 9, y - 6), f"{pk['name']} ({pk['z_m']:.0f}m)", fill=(255, 255, 255, 255))

    # Legend box
    dr.rectangle((12, 12, 415, 195), fill=(15, 20, 25, 210), outline=(180, 200, 210, 255))
    legend = [
        ("Stage 5H C3 Agasthyamalai OSM Hydro & Roads (ODbL)", (255, 255, 255)),
        ("Blue thick: Rivers | Cyan: Streams | Teal: Canals", (80, 195, 255)),
        ("Yellow: SH-40 (Public) | Red: SH-178 (Regulated)", (255, 210, 80)),
        ("Orange: Other Major | Cream: Local (Manjolai/etc.)", (255, 165, 65)),
        ("Brown: Tracks/Trails | Cyan dot: Waterfalls", (0, 255, 255)),
        ("Magenta sq: Dams/Weirs | Triangle: Agasthyamala", (255, 90, 220)),
        (f"Waterbodies: {len(waterbodies)} | Rivers: {out['counts']['rivers_km']}km | Streams: {out['counts']['streams_km']}km", (210, 230, 240)),
        (f"Roads: {out['counts']['major_km']}+{out['counts']['local_km']}km | Trails: {out['counts']['tracks_km']}km | Bridges: {len(osm_bridge_ways)}", (210, 230, 240)),
    ]
    for i, (txt, col) in enumerate(legend):
        dr.text((22, 20 + i * 21), txt, fill=col)

    hs.convert("RGB").save(OUT_IMG)
    print("COUNTS:", json.dumps(out["counts"], indent=2))
    print("\nTOP 12 WATERBODIES:")
    for wb in waterbodies[:12]:
        zs = wb["z_stats"]
        print(f"  {wb['osm_id']:14s} area={wb['area_ha']:7.2f}ha clip={str(wb['clipped']):5s} holes={len(wb['inners_cm'])} z=[{zs['min_m']:.1f}, med={zs['median_m']:.1f}, max={zs['max_m']:.1f}] spr={zs['spread_m']:.1f}m name={wb['name']!r}")
    print("\nWATERFALLS:")
    for wf in waterfalls:
        print(" ", wf["osm_id"], wf["name"], wf["lat"], wf["lon"], wf["z_m"], wf["access_class"])
    print("\nWEB REF CHECKS:")
    for wr in web_refs:
        print(" ", wr["label"], f"in={wr['in_bounds']} z={wr['dem_m']}", wr["note"])
    print("\nWROTE", OUT_JSON, OUT_IMG)


if __name__ == "__main__":
    main()
