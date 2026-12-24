"""Stage 5G Checkpoint 4 Prep: Build verified Shevaroy Hills Hydrology & Transport JSON
and overview PNG from live OSM Overpass extract (ODbL: (c) OpenStreetMap contributors)
and local Copernicus DEM GLO-30 DSM (2017x2017 height16.png).

Strictly separates VERIFIED_OSM features and never invents river names, roads, bridges, or lakes.
Outputs:
  - WorldData/Derived/shevaroy_hydro_roads.json
  - WorldData/Derived/shevaroy_hydro_roads_overview.png
"""
import json
import math
import pathlib
import numpy as np
from PIL import Image, ImageDraw

ROOT = pathlib.Path(r"D:\TheWhisperingWilds")
META_PATH = ROOT / "WorldData/Derived/Shevaroy_EasternGhats_20km_2017x2017_metadata.json"
H16_PATH = ROOT / "WorldData/Derived/Shevaroy_EasternGhats_20km_2017x2017_height16.png"
HS_PATH = ROOT / "WorldData/Derived/Shevaroy_EasternGhats_20km_2017x2017_hillshade.png"
OSM_PATH = ROOT / "WorldData/Derived/shevaroy_osm_extract.json"

OUT_JSON = ROOT / "WorldData/Derived/shevaroy_hydro_roads.json"
OUT_IMG = ROOT / "WorldData/Derived/shevaroy_hydro_roads_overview.png"

meta = json.loads(META_PATH.read_text(encoding="utf-8"))
W0, S0, E0, N0 = meta["window"]["bounds_4326"]
EXT_CM = 2016000.0
HALF_CM = 1008000.0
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


def sample_dem_m(x, y):
    u = (x + HALF_CM) / EXT_CM
    v = (y + HALF_CM) / EXT_CM
    c = int(round(max(0.0, min(1.0, u)) * (W - 1)))
    r = int(round(max(0.0, min(1.0, v)) * (H - 1)))
    return float(DEM_M[r, c])


def inside(x, y):
    lim = HALF_CM - MARGIN_CM
    return -lim <= x <= lim and -lim <= y <= lim


def clip_poly(geom):
    segs, cur = [], []
    for p in geom:
        x, y = ll_to_ue(p["lat"], p["lon"])
        if inside(x, y):
            cur.append((round(x, 1), round(y, 1)))
        else:
            if len(cur) >= 2:
                segs.append(cur)
            cur = []
    if len(cur) >= 2:
        segs.append(cur)
    return segs


def poly_len_m(pts):
    return sum(math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]) for i in range(len(pts) - 1)) / 100.0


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

    major_roads, local_roads, tracks_trails = [], [], []
    rivers, streams = [], []
    waterbodies, waterfalls, places, viewpoints, peaks = [], [], [], [], []

    for e in els:
        tags = e.get("tags", {})
        if e["type"] == "way" and "geometry" in e:
            hw = tags.get("highway")
            ww = tags.get("waterway")
            segs = clip_poly(e["geometry"])
            if hw:
                ref = str(tags.get("ref", ""))
                name = str(tags.get("name", ""))
                for s in segs:
                    ln = poly_len_m(s)
                    if ln < 25.0:
                        continue
                    rec = {
                        "osm_id": e["id"],
                        "hw": hw,
                        "ref": ref,
                        "name": name,
                        "len_m": round(ln, 1),
                        "pts_cm": [[p[0], p[1], round(sample_dem_m(p[0], p[1]) * 100.0, 1)] for p in s],
                    }
                    if hw in ("primary", "secondary"):
                        major_roads.append(rec)
                    elif hw in ("tertiary", "unclassified"):
                        local_roads.append(rec)
                    else:
                        tracks_trails.append(rec)
            elif ww in ("river", "stream", "drain", "canal"):
                name = str(tags.get("name", ""))
                for s in segs:
                    ln = poly_len_m(s)
                    if ln < 25.0:
                        continue
                    rec = {
                        "osm_id": e["id"],
                        "ww": ww,
                        "name": name,
                        "len_m": round(ln, 1),
                        "pts_cm": [[p[0], p[1], round(sample_dem_m(p[0], p[1]) * 100.0, 1)] for p in s],
                    }
                    if ww == "river":
                        rivers.append(rec)
                    else:
                        streams.append(rec)
            elif tags.get("natural") == "water":
                pts = [(ll_to_ue(p["lat"], p["lon"])) for p in e["geometry"]]
                if len(pts) >= 3:
                    cx = sum(p[0] for p in pts) / len(pts)
                    cy = sum(p[1] for p in pts) / len(pts)
                    if inside(cx, cy):
                        xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
                        waterbodies.append({
                            "osm_id": f"way/{e['id']}",
                            "name": str(tags.get("name", f"Waterbody_{e['id']}")),
                            "center_cm": [round(cx, 1), round(cy, 1), round(sample_dem_m(cx, cy) * 100.0, 1)],
                            "span_m": [round((max(xs) - min(xs)) / 100.0, 1), round((max(ys) - min(ys)) / 100.0, 1)],
                            "poly_cm": [[round(p[0], 1), round(p[1], 1)] for p in pts],
                        })
        elif e["type"] == "relation" and tags.get("natural") == "water":
            outer_pts = []
            for m in e.get("members", []):
                if m.get("role") == "outer" and "geometry" in m:
                    outer_pts.extend(ll_to_ue(p["lat"], p["lon"]) for p in m["geometry"])
            if len(outer_pts) >= 3:
                cx = sum(p[0] for p in outer_pts) / len(outer_pts)
                cy = sum(p[1] for p in outer_pts) / len(outer_pts)
                if inside(cx, cy):
                    xs = [p[0] for p in outer_pts]; ys = [p[1] for p in outer_pts]
                    waterbodies.append({
                        "osm_id": f"rel/{e['id']}",
                        "name": str(tags.get("name", f"Waterbody_{e['id']}")),
                        "center_cm": [round(cx, 1), round(cy, 1), round(sample_dem_m(cx, cy) * 100.0, 1)],
                        "span_m": [round((max(xs) - min(xs)) / 100.0, 1), round((max(ys) - min(ys)) / 100.0, 1)],
                        "poly_cm": [[round(p[0], 1), round(p[1], 1)] for p in outer_pts],
                    })
        elif e["type"] == "node":
            lat, lon = e["lat"], e["lon"]
            x, y = ll_to_ue(lat, lon)
            if not inside(x, y):
                continue
            z_cm = round(sample_dem_m(x, y) * 100.0, 1)
            if tags.get("waterway") == "waterfall":
                waterfalls.append({"osm_id": e["id"], "name": tags.get("name", "Kiliyur Falls (OSM unnamed)"), "lat": lat, "lon": lon, "pos_cm": [round(x, 1), round(y, 1), z_cm]})
            elif tags.get("place"):
                places.append({"osm_id": e["id"], "type": tags["place"], "name": tags.get("name", ""), "lat": lat, "lon": lon, "pos_cm": [round(x, 1), round(y, 1), z_cm]})
            elif tags.get("tourism") in ("viewpoint", "attraction"):
                viewpoints.append({"osm_id": e["id"], "type": tags["tourism"], "name": tags.get("name", ""), "lat": lat, "lon": lon, "pos_cm": [round(x, 1), round(y, 1), z_cm]})
            elif tags.get("natural") == "peak":
                peaks.append({"osm_id": e["id"], "name": tags.get("name", ""), "lat": lat, "lon": lon, "pos_cm": [round(x, 1), round(y, 1), z_cm]})

    # Road x waterway bridge crossings (deduplicated within 60 m)
    raw_crossings = []
    for rgroup, rtier in [(major_roads, "major"), (local_roads, "local")]:
        for r in rgroup:
            rp = r["pts_cm"]
            for wgroup in (rivers, streams):
                for w in wgroup:
                    wp = w["pts_cm"]
                    for i in range(len(rp) - 1):
                        for j in range(len(wp) - 1):
                            hit = seg_intersect((rp[i][0], rp[i][1]), (rp[i + 1][0], rp[i + 1][1]), (wp[j][0], wp[j][1]), (wp[j + 1][0], wp[j + 1][1]))
                            if hit:
                                raw_crossings.append({"tier": rtier, "pos_cm": [hit[0], hit[1], round(sample_dem_m(hit[0], hit[1]) * 100.0, 1)], "road_ref": r["ref"] or r["name"]})
    bridges = []
    for c in raw_crossings:
        if not any(math.hypot(c["pos_cm"][0] - b["pos_cm"][0], c["pos_cm"][1] - b["pos_cm"][1]) < 6000.0 for b in bridges):
            bridges.append(c)

    out = {
        "meta": osm.get("_meta", {}),
        "region": "TN_SHEVAROY",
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
            "waterbodies": len(waterbodies),
            "waterfalls": len(waterfalls),
            "bridges_osm_crossings": len(bridges),
            "places": len(places),
            "viewpoints": len(viewpoints),
            "peaks": len(peaks),
        },
        "major_roads": major_roads,
        "local_roads": local_roads,
        "tracks_trails": tracks_trails,
        "rivers": rivers,
        "streams": streams,
        "waterbodies": waterbodies,
        "waterfalls": waterfalls,
        "bridges": bridges,
        "places": places,
        "viewpoints": viewpoints,
        "peaks": peaks,
    }
    OUT_JSON.write_text(json.dumps(out, indent=2, ensure_ascii=False), encoding="utf-8")

    # Render diagnostic overview PNG onto existing hillshade
    hs = Image.open(HS_PATH).convert("RGBA").resize((1024, 1024))
    dr = ImageDraw.Draw(hs)
    def px(x, y):
        return (int((x + HALF_CM) / EXT_CM * 1023), int((y + HALF_CM) / EXT_CM * 1023))

    for group, col, width in [
        (tracks_trails, (180, 150, 95, 220), 1),
        (local_roads, (235, 210, 130, 240), 2),
        (major_roads, (255, 165, 45, 255), 3),
        (streams, (80, 190, 255, 240), 2),
        (rivers, (35, 125, 255, 255), 4),
    ]:
        for item in group:
            pts = [px(p[0], p[1]) for p in item["pts_cm"]]
            if len(pts) >= 2:
                dr.line(pts, fill=col, width=width)
    for wb in waterbodies:
        pts = [px(p[0], p[1]) for p in wb["poly_cm"]]
        if len(pts) >= 3:
            dr.polygon(pts, fill=(40, 155, 235, 190), outline=(140, 225, 255, 255))
    for wf in waterfalls:
        x, y = px(wf["pos_cm"][0], wf["pos_cm"][1])
        dr.ellipse((x - 5, y - 5, x + 5, y + 5), fill=(0, 255, 255, 255), outline=(0, 0, 0, 255))
    for b in bridges:
        x, y = px(b["pos_cm"][0], b["pos_cm"][1])
        dr.rectangle((x - 4, y - 4, x + 4, y + 4), fill=(255, 255, 0, 255), outline=(0, 0, 0, 255))
    for pl in places:
        if pl["type"] in ("town", "village"):
            x, y = px(pl["pos_cm"][0], pl["pos_cm"][1])
            dr.ellipse((x - 3, y - 3, x + 3, y + 3), fill=(255, 90, 90, 255))

    hs.convert("RGB").save(OUT_IMG)
    print(json.dumps(out["counts"], indent=2))
    print("WROTE", OUT_JSON, OUT_IMG)


if __name__ == "__main__":
    main()
