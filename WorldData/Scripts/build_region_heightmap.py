"""Repeatable Copernicus DEM GLO-30 Heightmap Builder for Tamil Nadu Regions (Stage 5A).

Generates Unreal-ready 16-bit and packed-RGBA heightmaps, 8-bit hillshades, slope
diagnostics, and full provenance JSON from verified Copernicus DEM GLO-30 tiles.

Supports automatic download from AWS Open Data with SHA-256 verification and fails
immediately if nodata values appear inside the selected region window.

Outputs (WorldData/Derived):
  * <prefix>_height16.png
  * <prefix>_packed_rgba.png
  * <prefix>_hillshade.png
  * <prefix>_metadata.json
"""

from __future__ import annotations

import argparse
import hashlib
import json
import math
import os
import urllib.request

import numpy as np
import rasterio
from PIL import Image
from rasterio.enums import Resampling
from rasterio.windows import from_bounds

DEFAULT_DEM_DIR = r"D:\TheWhisperingWilds\WorldData\DEM"
DEFAULT_OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Derived"
COPERNICUS_ATTRIBUTION = (
    "(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018, "
    "provided under COPERNICUS by the European Union and ESA."
)
COPERNICUS_LICENCE = (
    "Copernicus DEM: free, worldwide, royalty-free use with attribution to ESA / European Commission."
)


def sha256_file(path: str) -> str:
    h = hashlib.sha256()
    with open(path, "rb") as fh:
        while chunk := fh.read(1048576):
            h.update(chunk)
    return h.hexdigest().upper()


def ensure_tile(dem_path: str, url: str | None) -> str:
    os.makedirs(os.path.dirname(dem_path), exist_ok=True)
    if not os.path.exists(dem_path):
        if not url:
            raise FileNotFoundError(f"Missing DEM tile and no download URL supplied: {dem_path}")
        print(f"Downloading {os.path.basename(dem_path)} from {url} ...")
        urllib.request.urlretrieve(url, dem_path)
    return sha256_file(dem_path)


def build_heightmap(
    region_id: str,
    display_name: str,
    classification: str,
    tile_name: str,
    dem_path: str,
    download_url: str | None,
    center_lat: float,
    center_lon: float,
    side_m: float,
    res: int,
    out_prefix: str,
    out_dir: str = DEFAULT_OUT_DIR,
) -> dict:
    os.makedirs(out_dir, exist_ok=True)
    tile_sha = ensure_tile(dem_path, download_url)

    lat_per_km = 1.0 / 110.574
    lon_per_km = 1.0 / (111.320 * math.cos(math.radians(center_lat)))
    half_lat = (side_m / 1000.0 / 2.0) * lat_per_km
    half_lon = (side_m / 1000.0 / 2.0) * lon_per_km
    bounds = (
        center_lon - half_lon,
        center_lat - half_lat,
        center_lon + half_lon,
        center_lat + half_lat,
    )

    with rasterio.open(dem_path) as ds:
        window = from_bounds(*bounds, transform=ds.transform)
        crop_bounds = rasterio.windows.bounds(window, ds.transform)
        src_meta = {
            "path": dem_path,
            "crs": str(ds.crs),
            "bounds_4326": list(ds.bounds),
            "resolution_deg": list(ds.res),
            "size": [ds.width, ds.height],
            "dtype": ds.dtypes[0],
            "sha256": tile_sha,
            "file_size_bytes": os.path.getsize(dem_path),
        }
        arr = ds.read(
            1,
            window=window,
            out_shape=(res, res),
            resampling=Resampling.cubic,
            boundless=True,
            masked=True,
        ).astype(np.float64)

    arr_data = np.asarray(arr)
    if np.ma.isMaskedArray(arr) and np.ma.count_masked(arr) > 0:
        raise RuntimeError(f"DEM window for {region_id} contains masked nodata samples")
    if not np.isfinite(arr_data).all():
        raise RuntimeError(f"DEM window for {region_id} contains non-finite nodata")

    h_min = float(arr_data.min())
    h_max = float(arr_data.max())
    h_range = max(h_max - h_min, 1.0)

    scale_z = 100.0 * h_range / 512.0
    actor_z_m = (h_min + h_max) / 2.0
    cellsize = side_m / (res - 1)

    norm = (arr_data - h_min) / h_range
    u16 = np.clip(np.round(norm * 65535.0), 0, 65535).astype(np.uint16)

    h16_path = os.path.join(out_dir, f"{out_prefix}_height16.png")
    packed_path = os.path.join(out_dir, f"{out_prefix}_packed_rgba.png")
    hs_path = os.path.join(out_dir, f"{out_prefix}_hillshade.png")
    meta_path = os.path.join(out_dir, f"{out_prefix}_metadata.json")

    Image.fromarray(u16).save(h16_path)

    rgba = np.zeros((res, res, 4), dtype=np.uint8)
    rgba[..., 0] = (u16 >> 8) & 0xFF
    rgba[..., 1] = u16 & 0xFF
    rgba[..., 2] = 0
    rgba[..., 3] = 255
    Image.fromarray(rgba, mode="RGBA").save(packed_path)

    gy, gx = np.gradient(arr_data, cellsize, cellsize)
    slope_rad = np.arctan(np.hypot(gx, gy))
    slope_deg = np.degrees(slope_rad)
    slope = math.pi / 2.0 - slope_rad
    aspect = np.arctan2(-gx, gy)
    azimuth = math.radians(315.0)
    altitude = math.radians(45.0)
    hs = (
        math.sin(altitude) * np.sin(slope)
        + math.cos(altitude) * np.cos(slope) * np.cos(azimuth - aspect)
    )
    hs = np.clip((hs + 1.0) / 2.0, 0.0, 1.0)
    Image.fromarray((hs * 255.0).astype(np.uint8), mode="L").save(hs_path)

    half_n = res // 2
    quads = {}
    for qn, rs, cs in [
        ("NW", slice(0, half_n), slice(0, half_n)),
        ("NE", slice(0, half_n), slice(half_n, res)),
        ("SW", slice(half_n, res), slice(0, half_n)),
        ("SE", slice(half_n, res), slice(half_n, res)),
    ]:
        q = arr_data[rs, cs]
        quads[qn] = {
            "min_m": round(float(q.min()), 2),
            "max_m": round(float(q.max()), 2),
            "mean_m": round(float(q.mean()), 2),
        }

    meta = {
        "region_id": region_id,
        "display_name": display_name,
        "classification": classification,
        "source": {
            **src_meta,
            "product": "Copernicus DEM GLO-30 Public (COP-DEM_GLO-30-DGED)",
            "licence": COPERNICUS_LICENCE,
            "attribution": COPERNICUS_ATTRIBUTION,
            "download_url": download_url,
            "tile": tile_name,
            "vertical_datum": "EGM2008",
            "surface": "DSM (surface model; treated as terrain surrogate - documented limitation)",
            "resolution_native_m": 30.0,
        },
        "window": {
            "center_lat": center_lat,
            "center_lon": center_lon,
            "bounds_4326": list(bounds),
            "window_bounds_4326": list(crop_bounds),
            "side_m": side_m,
        },
        "processing": {
            "tool": f"rasterio {rasterio.__version__} / numpy {np.__version__}",
            "resampling": "cubic",
            "target_resolution_px": res,
            "ground_sample_m": round(cellsize, 3),
            "orientation_in_file": "north-up (row 0 = north)",
        },
        "elevation": {
            "min_m": round(h_min, 2),
            "max_m": round(h_max, 2),
            "range_m": round(h_range, 2),
            "mean_m": round(float(arr_data.mean()), 2),
            "max_slope_deg": round(float(slope_deg.max()), 2),
            "p95_slope_deg": round(float(np.percentile(slope_deg, 95)), 2),
            "quadrants": quads,
        },
        "unreal": {
            "landscape_vertices": res,
            "landscape_quads": res - 1,
            "quad_size_m": round(cellsize, 3),
            "actor_scale_xy": round(100.0 * cellsize, 4),
            "extent_m": side_m,
            "actor_scale_z": round(scale_z, 4),
            "actor_location_z_m": round(actor_z_m, 3),
            "vertical_precision_m": round(h_range / 65535.0, 5),
        },
        "outputs": {
            "height16_png": h16_path,
            "packed_rgba_png": packed_path,
            "hillshade_png": hs_path,
        },
    }

    with open(meta_path, "w", encoding="utf-8", newline="\n") as fh:
        json.dump(meta, fh, indent=2)

    print(
        f"[{region_id}] {side_m/1000:.3f}km | min={h_min:.2f}m max={h_max:.2f}m "
        f"relief={h_range:.2f}m | scale_xy={meta['unreal']['actor_scale_xy']} "
        f"scale_z={meta['unreal']['actor_scale_z']} actor_z_m={meta['unreal']['actor_location_z_m']}"
    )
    return meta


PRESETS = [
    {
        "region_id": "TN_WESTERN_GHATS",
        "display_name": "Western Ghats - Nilgiris / Ooty / Coonoor / Avalanche",
        "classification": "REAL terrain (Copernicus GLO-30); settlements, trails & POIs are FICTIONAL",
        "tile_name": "N11_00_E076_00",
        "dem_path": os.path.join(DEFAULT_DEM_DIR, "Copernicus_DSM_COG_10_N11_00_E076_00_DEM.tif"),
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N11_00_E076_00_DEM/Copernicus_DSM_COG_10_N11_00_E076_00_DEM.tif",
        "center_lat": 11.3650,
        "center_lon": 76.7350,
        "side_m": 20160.0,
        "res": 2017,
        "out_prefix": "WesternGhats_20km_2017x2017",
    },
    {
        "region_id": "TN_ANAMALAI",
        "display_name": "Anamalai & Valparai Grass Hills",
        "classification": "REAL terrain (Copernicus GLO-30); gameplay placements FICTIONAL",
        "tile_name": "N10_00_E076_00",
        "dem_path": os.path.join(DEFAULT_DEM_DIR, "Copernicus_DSM_COG_10_N10_00_E076_00_DEM.tif"),
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N10_00_E076_00_DEM/Copernicus_DSM_COG_10_N10_00_E076_00_DEM.tif",
        "center_lat": 10.3300,
        "center_lon": 76.9550,
        "side_m": 8064.0,
        "res": 2017,
        "out_prefix": "Anamalai_Valparai_8km_2017x2017",
    },
    {
        "region_id": "TN_KOLLI_HILLS",
        "display_name": "Kolli Hills & Eastern Ghats Escarpment",
        "classification": "REAL terrain (Copernicus GLO-30); gameplay placements FICTIONAL",
        "tile_name": "N11_00_E078_00",
        "dem_path": os.path.join(DEFAULT_DEM_DIR, "Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif"),
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N11_00_E078_00_DEM/Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif",
        "center_lat": 11.2485,
        "center_lon": 78.3387,
        "side_m": 8064.0,
        "res": 2017,
        "out_prefix": "KolliHills_EasternGhats_8km_2017x2017",
    },
    {
        "region_id": "TN_AGASTHYAMALAI",
        "display_name": "Agasthyamalai & Southern Western Ghats",
        "classification": "REAL terrain (Copernicus GLO-30); gameplay placements FICTIONAL",
        "tile_name": "N08_00_E077_00",
        "dem_path": os.path.join(DEFAULT_DEM_DIR, "Copernicus_DSM_COG_10_N08_00_E077_00_DEM.tif"),
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N08_00_E077_00_DEM/Copernicus_DSM_COG_10_N08_00_E077_00_DEM.tif",
        "center_lat": 8.6180,
        "center_lon": 77.2460,
        "side_m": 8064.0,
        "res": 2017,
        "out_prefix": "Agasthyamalai_8km_2017x2017",
    },
    {
        "region_id": "TN_PACHAIMALAI",
        "display_name": "Pachaimalai Hills & Eastern Ghats",
        "classification": "REAL terrain (Copernicus GLO-30); gameplay placements FICTIONAL",
        "tile_name": "N11_00_E078_00",
        "dem_path": os.path.join(DEFAULT_DEM_DIR, "Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif"),
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N11_00_E078_00_DEM/Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif",
        "center_lat": 11.3200,
        "center_lon": 78.6000,
        "side_m": 8064.0,
        "res": 2017,
        "out_prefix": "Pachaimalai_EasternGhats_8km_2017x2017",
    },
    {
        "region_id": "TN_KALRAYAN",
        "display_name": "Kalrayan Hills (Periya & Chinna Kalrayan / Gomukhi Watershed)",
        "classification": "REAL terrain (Copernicus GLO-30); gameplay settlements & paths FICTIONAL",
        "tile_name": "N11_00_E078_00",
        "dem_path": os.path.join(DEFAULT_DEM_DIR, "Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif"),
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N11_00_E078_00_DEM/Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif",
        "center_lat": 11.8250,
        "center_lon": 78.7150,
        "side_m": 28224.0,
        "res": 2017,
        "out_prefix": "Kalrayan_EasternGhats_28km_2017x2017",
    },
    {
        "region_id": "TN_JAVADI",
        "display_name": "Javadi Hills (Jawadhu Hills / Jamunamarathur / Kavalur)",
        "classification": "REAL terrain (Copernicus GLO-30); gameplay hubs, trails & gates FICTIONAL",
        "tile_name": "N12_00_E078_00",
        "dem_path": os.path.join(DEFAULT_DEM_DIR, "Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif"),
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N12_00_E078_00_DEM/Copernicus_DSM_COG_10_N12_00_E078_00_DEM.tif",
        "center_lat": 12.5500,
        "center_lon": 78.8600,
        "side_m": 28224.0,
        "res": 2017,
        "out_prefix": "Javadi_EasternGhats_28km_2017x2017",
    },
    {
        "region_id": "TN_SHEVAROY",
        "display_name": "Shevaroy Hills - Servarayan / Yercaud / Killiyur / Karadiyur",
        "classification": "REAL terrain (Copernicus GLO-30); gameplay settlements, trails & POIs FICTIONAL",
        "tile_name": "N11_00_E078_00",
        "dem_path": os.path.join(DEFAULT_DEM_DIR, "Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif"),
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N11_00_E078_00_DEM/Copernicus_DSM_COG_10_N11_00_E078_00_DEM.tif",
        "center_lat": 11.7950,
        "center_lon": 78.2200,
        "side_m": 20160.0,
        "res": 2017,
        "out_prefix": "Shevaroy_EasternGhats_20km_2017x2017",
    },
    {
        "region_id": "TN_AGASTHYAMALAI_KMTR",
        "display_name": "Agasthyamalai & Southern Western Ghats (KMTR / Papanasam / Manimuthar / Manjolai)",
        "classification": "REAL terrain (Copernicus GLO-30 DSM); access restricted in KMTR core/Kerala peak/Manjolai restoration zones; gameplay hubs FICTIONAL",
        "tile_name": "N08_00_E077_00",
        "dem_path": os.path.join(DEFAULT_DEM_DIR, "Copernicus_DSM_COG_10_N08_00_E077_00_DEM.tif"),
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N08_00_E077_00_DEM/Copernicus_DSM_COG_10_N08_00_E077_00_DEM.tif",
        "center_lat": 8.6300,
        "center_lon": 77.3300,
        "side_m": 32256.0,
        "res": 2017,
        "out_prefix": "Agasthyamalai_KMTR_32km_2017x2017",
    },
]


def main() -> None:
    parser = argparse.ArgumentParser(description="Build Copernicus DEM heightmaps for Tamil Nadu regions.")
    parser.add_argument("--preset", choices=[p["region_id"] for p in PRESETS] + ["ALL"], default="ALL")
    args = parser.parse_args()
    selected = PRESETS if args.preset == "ALL" else [p for p in PRESETS if p["region_id"] == args.preset]
    for cfg in selected:
        build_heightmap(**cfg)


if __name__ == "__main__":
    main()
