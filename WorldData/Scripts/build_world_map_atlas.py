"""Generate 1400x920 Western Ghats & Tamil Nadu World Map Atlas PNG from verified Copernicus DEM."""

import json
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\WesternGhats_20km_2017x2017_height16.png"
ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\western_ghats_routes.json"
OUT_PNG = r"D:\TheWhisperingWilds\WorldData\Derived\T_TN_WorldMap_Atlas.png"

arr = np.array(Image.open(H16_PATH), dtype=np.float32)  # 2017x2017
routes_data = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
routes = routes_data["routes"]

W, H = 1400, 920
img = Image.new("RGBA", (W, H), (14, 22, 26, 255))
draw = ImageDraw.Draw(img)

# Left panel (x: 32..860, y: 32..860 -> 828x828): Real Copernicus DEM Western Ghats shaded terrain
map_x0, map_y0, map_sz = 36, 46, 820
ds = Image.fromarray(arr).resize((map_sz, map_sz), Image.Resampling.BILINEAR)
z_px = np.array(ds, dtype=np.float32)
norm = (z_px - z_px.min()) / max(1.0, (z_px.max() - z_px.min()))
gy, gx = np.gradient(norm, 1.0 / map_sz)
# NW hillshade light
shade = np.clip(0.55 + (-gx * 0.65 - gy * 0.55) * 0.08, 0.28, 1.15)

# Hypsometric Ghats palette: Deep lower canyon -> lush green shola valleys -> golden-green highlands -> pale rocky peak
r_c = np.interp(norm, [0.0, 0.25, 0.55, 0.78, 1.0], [32, 34, 48, 78, 134]) * shade
g_c = np.interp(norm, [0.0, 0.25, 0.55, 0.78, 1.0], [46, 72, 96, 108, 128]) * shade
b_c = np.interp(norm, [0.0, 0.25, 0.55, 0.78, 1.0], [38, 48, 54, 62, 106]) * shade
rgb = np.stack([np.clip(r_c, 0, 255), np.clip(g_c, 0, 255), np.clip(b_c, 0, 255)], axis=-1).astype(np.uint8)
dem_img = Image.fromarray(rgb, mode="RGB").convert("RGBA")
img.paste(dem_img, (map_x0, map_y0))

# Subtle coordinate gridlines (5 km lines)
for k in range(5):
    off = int(k * map_sz / 4)
    draw.line([(map_x0 + off, map_y0), (map_x0 + off, map_y0 + map_sz)], fill=(255, 255, 255, 42), width=1)
    draw.line([(map_x0, map_y0 + off), (map_x0 + map_sz, map_y0 + off)], fill=(255, 255, 255, 42), width=1)
draw.rectangle([map_x0, map_y0, map_x0 + map_sz, map_y0 + map_sz], outline=(215, 190, 120, 200), width=3)

def ue_to_px(x_cm, y_cm):
    nx = (x_cm + 1008000.0) / 2016000.0
    ny = (y_cm + 1008000.0) / 2016000.0
    return (int(map_x0 + nx * map_sz), int(map_y0 + ny * map_sz))

# Draw rivers (bright azure) + Pykara & Kallar lakes
for rname in ("River_OotySaddle_to_Avalanche", "River_CoonoorSpring_to_WaterfallCrest", "River_WaterfallPlunge_to_KallarOutflow"):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    draw.line(pts, fill=(75, 195, 255, 235), width=4)

px_pyk = ue_to_px(-918000, -821000)
draw.ellipse([px_pyk[0] - 12, px_pyk[1] - 9, px_pyk[0] + 12, px_pyk[1] + 9], fill=(75, 195, 255, 240), outline=(210, 245, 255, 255), width=2)
px_kal = ue_to_px(650000, 857000)
draw.ellipse([px_kal[0] - 9, px_kal[1] - 8, px_kal[0] + 9, px_kal[1] + 8], fill=(75, 195, 255, 240), outline=(210, 245, 255, 255), width=2)

# Draw highways (warm gold) & forest trails (dashed cream)
for rname in ("Road_Mudumalai_to_Ooty", "Road_Ooty_to_Avalanche", "Road_Ooty_to_CoonoorTea", "Road_CoonoorTea_to_KallarHairpin"):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    draw.line(pts, fill=(248, 204, 102, 240), width=4)

for rname in ("Trail_Avalanche_to_AnamalaiLookout", "Trail_Pykara_to_Mudumalai"):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    for i in range(0, len(pts) - 1, 2):
        draw.line([pts[i], pts[i + 1]], fill=(235, 226, 196, 210), width=2)

# Right panel (x: 890..1365, y: 46..866): Schematic Tamil Nadu State Macro Map (distinct from real DEM on left)
st_x0, st_y0, st_w, st_h = 890, 46, 474, 820
draw.rectangle([st_x0, st_y0, st_x0 + st_w, st_y0 + st_h], fill=(18, 28, 34, 240), outline=(140, 165, 155, 180), width=2)

# Stylized Tamil Nadu polygon (west Ghats to east Bay of Bengal coastline)
tn_poly_norm = [
    (0.32, 0.08), (0.64, 0.06), (0.84, 0.14), (0.82, 0.24),
    (0.76, 0.36), (0.74, 0.48), (0.72, 0.60), (0.66, 0.68),
    (0.55, 0.76), (0.44, 0.88), (0.34, 0.92), (0.28, 0.84),
    (0.24, 0.72), (0.20, 0.56), (0.16, 0.38), (0.14, 0.24),
    (0.22, 0.14),
]
tn_poly = [(int(st_x0 + u * st_w), int(st_y0 + v * st_h)) for u, v in tn_poly_norm]
draw.polygon(tn_poly, fill=(38, 62, 52, 230), outline=(120, 195, 160, 210))

# State schematic Cauvery river curve
cauvery_norm = [(0.24, 0.34), (0.40, 0.39), (0.56, 0.45), (0.74, 0.49)]
draw.line([(int(st_x0 + u * st_w), int(st_y0 + v * st_h)) for u, v in cauvery_norm], fill=(75, 195, 255, 220), width=3)

# Active Western Ghats 20km bounding square inside state schematic
wg_box_u, wg_box_v = st_x0 + int(0.18 * st_w), st_y0 + int(0.33 * st_h)
draw.rectangle([wg_box_u - 18, wg_box_v - 18, wg_box_u + 18, wg_box_v + 18], outline=(255, 215, 90, 255), width=2)
draw.line([(map_x0 + map_sz, map_y0 + 180), (wg_box_u - 18, wg_box_v)], fill=(255, 215, 90, 140), width=2)

img.save(OUT_PNG)
print("Saved", OUT_PNG, os.path.getsize(OUT_PNG))
