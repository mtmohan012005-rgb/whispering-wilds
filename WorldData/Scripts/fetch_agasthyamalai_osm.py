"""Stage 5H C3.1: One-time cached Overpass API fetch for Agasthyamalai & KMTR.
Writes raw Overpass JSON + _meta provenance (URL, query, UTC timestamp, osm_base, SHA-256, ODbL).
Uses a single polite POST request; falls back to one mirror only on transient 429/502/503/504/timeout.
"""
import datetime
import hashlib
import json
import pathlib
import urllib.error
import urllib.parse
import urllib.request

OUT_PATH = pathlib.Path(r"D:\TheWhisperingWilds\WorldData\Derived\agasthyamalai_osm_extract.json")
BBOX = (8.464, 77.163, 8.796, 77.497)  # south, west, north, east (~0.02 deg buffer)

s, w, n, e = BBOX
QUERY = f"""[out:json][timeout:120][maxsize:134217728];
(
  way["waterway"~"^(river|stream|drain|canal|dam|weir)$"]({s},{w},{n},{e});
  node["waterway"~"^(waterfall|dam|weir)$"]({s},{w},{n},{e});
  way["natural"="water"]({s},{w},{n},{e});
  relation["natural"="water"]({s},{w},{n},{e});
  way["landuse"="reservoir"]({s},{w},{n},{e});
  relation["landuse"="reservoir"]({s},{w},{n},{e});
  way["highway"~"^(trunk|primary|secondary|tertiary|unclassified|service|track|path|footway|bridleway|steps)$"]({s},{w},{n},{e});
  node["highway"="crossing"]({s},{w},{n},{e});
  node["barrier"~"^(gate|lift_gate|check_point|toll_booth)$"]({s},{w},{n},{e});
  node["place"~"^(town|village|hamlet|locality|suburb|isolated_dwelling)$"]({s},{w},{n},{e});
  node["tourism"~"^(viewpoint|attraction)$"]({s},{w},{n},{e});
  node["natural"="peak"]({s},{w},{n},{e});
  node["man_made"="dam"]({s},{w},{n},{e});
  way["man_made"="dam"]({s},{w},{n},{e});
);
out geom;
"""

ENDPOINTS = [
    "https://overpass-api.de/api/interpreter",
    "https://overpass.kumi.systems/api/interpreter",
]


def fetch():
    data = urllib.parse.urlencode({"data": QUERY}).encode("utf-8")
    last_err = None
    for url in ENDPOINTS:
        req = urllib.request.Request(
            url,
            data=data,
            headers={
                "User-Agent": "TheWhisperingWilds-Stage5H-Research/1.0 (local UE5 terrain reference)",
                "Content-Type": "application/x-www-form-urlencoded; charset=utf-8",
            },
            method="POST",
        )
        try:
            print(f"Fetching from {url} ...")
            with urllib.request.urlopen(req, timeout=150) as resp:
                raw = resp.read()
                status = resp.status
            if status != 200:
                last_err = f"HTTP {status} from {url}"
                continue
            payload = json.loads(raw.decode("utf-8"))
            sha256_raw = hashlib.sha256(raw).hexdigest().upper()
            now_utc = datetime.datetime.now(datetime.timezone.utc).isoformat()
            payload["_meta"] = {
                "source": "OpenStreetMap Overpass API",
                "license": "ODbL 1.0 - (c) OpenStreetMap contributors",
                "attribution_url": "https://www.openstreetmap.org/copyright",
                "endpoint_url": url,
                "bbox_swne_4326": list(BBOX),
                "query": QUERY.strip(),
                "extraction_timestamp_utc": now_utc,
                "osm_base_timestamp": payload.get("osm3s", {}).get("timestamp_osm_base"),
                "osm_areas_timestamp": payload.get("osm3s", {}).get("timestamp_areas_base"),
                "raw_response_bytes": len(raw),
                "raw_response_sha256": sha256_raw,
                "element_count": len(payload.get("elements", [])),
            }
            OUT_PATH.write_text(json.dumps(payload, ensure_ascii=False), encoding="utf-8")
            print(json.dumps({
                "status": "OK",
                "endpoint": url,
                "out_path": str(OUT_PATH),
                "bytes": OUT_PATH.stat().st_size,
                "raw_bytes": len(raw),
                "raw_sha256": sha256_raw,
                "osm_base": payload["_meta"]["osm_base_timestamp"],
                "elements": payload["_meta"]["element_count"],
            }, indent=2))
            return
        except urllib.error.HTTPError as exc:
            last_err = f"HTTPError {exc.code} from {url}: {exc.reason}"
            print(last_err)
            if exc.code not in (429, 502, 503, 504):
                break
        except Exception as exc:
            last_err = f"{type(exc).__name__} from {url}: {exc}"
            print(last_err)
    raise RuntimeError(f"Overpass fetch failed: {last_err}")


if __name__ == "__main__":
    fetch()
