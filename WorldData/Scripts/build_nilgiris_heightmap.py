"""Build Unreal-ready heightmaps from the Copernicus DEM tile (Nilgiris / Ooty test region).

Outputs (WorldData/Derived):
  * *_height16.png   : 16-bit grayscale preview / archival heightmap
  * *_packed_rgba.png: RGBA8 packed (R = high byte, G = low byte) for the UE import material
  * *_hillshade.png  : 8-bit hillshade for human inspection / docs
  * *_metadata.json  : provenance, window, CRS, resampling, vertical mapping

The window is a square in metres centred between Ooty and Doddabetta.
"""

import json
import math
import os

import numpy as np
import rasterio
from PIL import Image
from rasterio.enums import Resampling
from rasterio.warp import transform_bounds
from rasterio.windows import from_bounds

SRC = r"D:\TheWhisperingWilds\WorldData\DEM\Copernicus_DSM_COG_10_N11_00_E076_00_DEM.tif"
OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Derived"
RES = 2017          # landscape vertices (2016 quads) of the OpenWorld template
SIDE_M = 8064.0     # 2016 quads * 4 m
CENTER_LAT = 11.4050
CENTER_LON = 76.7200

os.makedirs(OUT_DIR, exist_ok=True)

# --- geographic window ------------------------------------------------------
lat_per_km = 1.0 / 110.574
lon_per_km = 1.0 / (111.320 * math.cos(math.radians(CENTER_LAT)))
half_lat = (SIDE_M / 1000.0 / 2.0) * lat_per_km
half_lon = (SIDE_M / 1000.0 / 2.0) * lon_per_km
bounds = (CENTER_LON - half_lon, CENTER_LAT - half_lat,
          CENTER_LON + half_lon, CENTER_LAT + half_lat)

with rasterio.open(SRC) as ds:
    src_crs = ds.crs
    window = from_bounds(*bounds, transform=ds.transform)
    crop = ds.read(1, window=window, boundless=True, masked=True)
    crop_t = ds.transform
    profile_window = {
        "col_off": float(window.col_off), "row_off": float(window.row_off),
        "width": float(window.width), "height": float(window.height),
    }
    crop_bounds = rasterio.windows.bounds(window, ds.transform)
    src_meta = {
        "path": SRC,
        "crs": str(ds.crs),
        "bounds_4326": list(ds.bounds),
        "resolution_deg": list(ds.res),
        "size": [ds.width, ds.height],
        "dtype": ds.dtypes[0],
    }

# --- resample to landscape grid --------------------------------------------
# rasterio resamples in the source CRS; sample a square window of the same
# ground size in degrees, so the aspect ratio is handled by the CRS itself.
with rasterio.open(SRC) as ds:
    arr = ds.read(
        1,
        window=window,
        out_shape=(RES, RES),
        resampling=Resampling.cubic,
        boundless=True,
        masked=True,
    ).astype(np.float64)

valid = np.isfinite(arr)
if not valid.all():
    raise SystemExit("DEM window contains nodata; choose a different window")

h_min = float(arr.min())
h_max = float(arr.max())
h_range = h_max - h_min

# Landscape vertical mapping: RT value 0..1 -> -256..+256 m at scale Z = 100.
# Choose scale Z so 0..1 spans exactly the data range, then place the actor at mid.
scale_z = 100.0 * h_range / 512.0
actor_z_m = (h_min + h_max) / 2.0

norm = (arr - h_min) / h_range
u16 = np.clip(np.round(norm * 65535.0), 0, 65535).astype(np.uint16)

# NOTE: rasterio row 0 = north. UE landscape import orientation is verified
# separately after import; this file is written north-up.
Image.fromarray(u16).save(os.path.join(OUT_DIR, "Nilgiris_Ooty_8km_2017x2017_height16.png"))

rgba = np.zeros((RES, RES, 4), dtype=np.uint8)
rgba[..., 0] = (u16 >> 8) & 0xFF
rgba[..., 1] = u16 & 0xFF
rgba[..., 2] = 0
rgba[..., 3] = 255
Image.fromarray(rgba, mode="RGBA").save(os.path.join(OUT_DIR, "Nilgiris_Ooty_8km_2017x2017_packed_rgba.png"))

# --- hillshade --------------------------------------------------------------
# 30 m ground sample after resampling is ~4 m per cell; use 4 m spacing.
cellsize = SIDE_M / (RES - 1)
gy, gx = np.gradient(arr, cellsize, cellsize)
slope = np.pi / 2.0 - np.arctan(np.hypot(gx, gy))
aspect = np.arctan2(-gx, gy)
azimuth = np.radians(315.0)
altitude = np.radians(45.0)
hs = (np.sin(altitude) * np.sin(slope) +
      np.cos(altitude) * np.cos(slope) * np.cos(azimuth - aspect))
hs = np.clip((hs + 1.0) / 2.0, 0, 1)
Image.fromarray((hs * 255).astype(np.uint8), mode="L").save(
    os.path.join(OUT_DIR, "Nilgiris_Ooty_8km_2017x2017_hillshade.png"))

meta = {
    "region_id": "TN_NILGIRIS_OOTY_TEST",
    "display_name": "Nilgiris - Ooty / Doddabetta test region",
    "classification": "real place (test region); game content built on it is fictional",
    "source": {
        **src_meta,
        "product": "Copernicus DEM GLO-30 Public (COP-DEM_GLO-30-DGED), Copernicus DEM 2021 release, as distributed on AWS Open Data",
        "licence": "Copernicus DEM: free, worldwide, royalty-free use with attribution to ESA/European Commission (Copernicus DEM product licence).",
        "attribution": "(c) DLR e.V. 2010-2014 and (c) Airbus DS Geo GmbH 2014-2018, provided under COPERNICUS by the European Union and ESA.",
        "download_url": "https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N11_00_E076_00_DEM/Copernicus_DSM_COG_10_N11_00_E076_00_DEM.tif",
        "tile": "N11_00_E076_00",
        "crs": "EPSG:4326",
        "vertical_datum": "EGM2008 (Copernicus DEM geoid heights)",
        "surface": "DSM (surface model, includes buildings, infrastructure and vegetation); treated as a terrain surrogate - documented limitation",
        "resolution_native_m": 30.0,
    },
    "window": {
        "center_lat": CENTER_LAT,
        "center_lon": CENTER_LON,
        "bounds_4326": list(bounds),
        "window_bounds_4326": list(crop_bounds),
        "size_m": SIDE_M,
        "side_m": SIDE_M,
    },
    "processing": {
        "tool": "rasterio " + rasterio.__version__ + " / numpy " + np.__version__,
        "resampling": "cubic",
        "target_resolution_px": RES,
        "ground_sample_m": round(cellsize, 3),
        "orientation_in_file": "north-up (row 0 = north)",
    },
    "elevation": {
        "min_m": round(h_min, 2),
        "max_m": round(h_max, 2),
        "range_m": round(h_range, 2),
        "mean_m": round(float(arr.mean()), 2),
    },
    "unreal": {
        "landscape_vertices": RES,
        "landscape_quads": RES - 1,
        "quad_size_m": round(SIDE_M / (RES - 1), 3),
        "actor_scale_xy": round(100.0 * (SIDE_M / (RES - 1)) / 1.0, 4),
        "extent_m": SIDE_M,
        "actor_scale_z": round(scale_z, 4),
        "actor_location_z_m": round(actor_z_m, 3),
        "note": "Actor scale X/Y = quad size in metres (template default 100 => 1 m). scale Z chosen so RT 0..1 maps to the real relief exactly.",
    },
}

with open(os.path.join(OUT_DIR, "Nilgiris_Ooty_8km_2017x2017_metadata.json"), "w", encoding="utf-8") as fh:
    json.dump(meta, fh, indent=2)

print(json.dumps(meta["elevation"], indent=2))
print("scale_xy", meta["unreal"]["actor_scale_xy"], "scale_z", meta["unreal"]["actor_scale_z"],
      "actor_z", meta["unreal"]["actor_location_z_m"])
print("wrote", OUT_DIR)
