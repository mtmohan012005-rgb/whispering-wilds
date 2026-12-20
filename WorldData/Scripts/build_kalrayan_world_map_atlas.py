"""Generate 1400x920 Kalrayan Hills & Tamil Nadu World Map Atlas PNG directly from verified Copernicus DEM & routes."""

import hashlib
import json
import os
import numpy as np
from PIL import Image, ImageDraw

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Kalrayan_EasternGhats_28km_2017x2017_height16.png"
ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\kalrayan_routes.json"
OUT_PNG = r"D:\TheWhisperingWilds\WorldData\Derived\T_KAL_WorldMap_Atlas.png"

arr = np.array(Image.open(H16_PATH), dtype=np.float32)
routes_data = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
routes = routes_data["routes"]

W, H = 1400, 920
img = Image.new("RGBA", (W, H), (14, 20, 18, 255))
draw = ImageDraw.Draw(img)

map_x0, map_y0, map_sz = 36, 46, 820
ds = Image.fromarray(arr).resize((map_sz, map_sz), Image.Resampling.BILINEAR)
z_px = np.array(ds, dtype=np.float32)
norm = (z_px - z_px.min()) / max(1.0, (z_px.max() - z_px.min()))
gy, gx = np.gradient(norm, 1.0 / map_sz)
shade = np.clip(0.62 + (-gx * 0.65 - gy * 0.55) * 0.08, 0.30, 1.15)

# Dry low Gomukhi/Manimuktha plains -> foothill scrub -> green teak/deciduous -> high Periya grass crests
r_c = np.interp(norm, [0.0, 0.22, 0.52, 0.80, 1.0], [116, 82, 52, 46, 88]) * shade
g_c = np.interp(norm, [0.0, 0.22, 0.52, 0.80, 1.0], [92, 106, 114, 126, 134]) * shade
b_c = np.interp(norm, [0.0, 0.22, 0.52, 0.80, 1.0], [52, 48, 44, 50, 64]) * shade
rgb = np.stack([np.clip(r_c, 0, 255), np.clip(g_c, 0, 255), np.clip(b_c, 0, 255)], axis=-1).astype(np.uint8)
img.paste(Image.fromarray(rgb, mode="RGB").convert("RGBA"), (map_x0, map_y0))

for k in range(5):
    off = int(k * map_sz / 4)
    draw.line([(map_x0 + off, map_y0), (map_x0 + off, map_y0 + map_sz)], fill=(255, 255, 255, 42), width=1)
    draw.line([(map_x0, map_y0 + off), (map_x0 + map_sz, map_y0 + off)], fill=(255, 255, 255, 42), width=1)
draw.rectangle([map_x0, map_y0, map_x0 + map_sz, map_y0 + map_sz], outline=(105, 215, 255, 230), width=3)


def ue_to_px(x_cm, y_cm):
    nx = (x_cm + 1411200.0) / 2822400.0
    ny = (y_cm + 1411200.0) / 2822400.0
    return (int(map_x0 + nx * map_sz), int(map_y0 + ny * map_sz))


# Gomukhi Dam Reservoir Basin + Periyar Falls Gorge Pool + Gomukhi/Manimuktha rivers
px_gd = ue_to_px(1107400, 399000)
draw.ellipse([px_gd[0] - 20, px_gd[1] - 15, px_gd[0] + 20, px_gd[1] + 15], fill=(64, 188, 245, 235), outline=(220, 248, 255, 255), width=2)
px_pp = ue_to_px(812000, 98000)
draw.ellipse([px_pp[0] - 10, px_pp[1] - 8, px_pp[0] + 10, px_pp[1] + 8], fill=(72, 198, 255, 240), outline=(220, 248, 255, 255), width=2)

for rname in (
    "River_PeriyaPlateau_to_GomukhiDam",
    "River_PeriyarPool_to_GomukhiDam",
    "River_GomukhiDam_Outflow",
    "River_Manimuktha_NE_Tributary",
    "River_Karumandurai_UplandBrook",
):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    draw.line(pts, fill=(75, 198, 255, 235), width=4)

for rname in (
    "Road_GomukhiGate_to_Vellimalai",
    "Road_Vellimalai_to_Karumandurai",
    "Road_Vellimalai_to_ChinnaHamlet",
    "Road_Karumandurai_to_PeriyaPeak",
    "Road_Chinna_to_ManimukthaOutpost",
):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    draw.line(pts, fill=(250, 204, 96, 245), width=4)

for rname in (
    "Trail_Vellimalai_to_PeriyarRim",
    "Trail_GomukhiGate_to_PeriyarPool",
    "Trail_Vellimalai_to_MegamFalls",
    "Trail_ChinnaHamlet_to_NorthCrest",
):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    for i in range(0, len(pts) - 1, 2):
        draw.line([pts[i], pts[i + 1]], fill=(238, 224, 186, 210), width=2)

# Right panel: Tamil Nadu State Inset highlighting all 5 regions (Stage 5A - 5E)
st_x0, st_y0, st_w, st_h = 890, 46, 474, 820
draw.rectangle([st_x0, st_y0, st_x0 + st_w, st_y0 + st_h], fill=(20, 26, 26, 240), outline=(150, 195, 165, 190), width=2)
tn_poly_norm = [
    (0.32, 0.08), (0.64, 0.06), (0.84, 0.14), (0.82, 0.24),
    (0.76, 0.36), (0.74, 0.48), (0.72, 0.60), (0.66, 0.68),
    (0.55, 0.76), (0.44, 0.88), (0.34, 0.92), (0.28, 0.84),
    (0.24, 0.72), (0.20, 0.56), (0.16, 0.38), (0.14, 0.24),
    (0.22, 0.14),
]
draw.polygon([(int(st_x0 + u * st_w), int(st_y0 + v * st_h)) for u, v in tn_poly_norm], fill=(40, 56, 46, 230), outline=(150, 195, 155, 210))
cauvery_norm = [(0.24, 0.34), (0.40, 0.39), (0.56, 0.45), (0.74, 0.49)]
draw.line([(int(st_x0 + u * st_w), int(st_y0 + v * st_h)) for u, v in cauvery_norm], fill=(75, 195, 255, 220), width=3)

wg_u, wg_v = st_x0 + int(0.18 * st_w), st_y0 + int(0.33 * st_h)
draw.rectangle([wg_u - 12, wg_v - 12, wg_u + 12, wg_v + 12], outline=(215, 185, 95, 190), width=2)
anm_u, anm_v = st_x0 + int(0.18 * st_w), st_y0 + int(0.587 * st_h)
draw.rectangle([anm_u - 11, anm_v - 11, anm_u + 11, anm_v + 11], outline=(90, 225, 145, 200), width=2)
khl_u, khl_v = st_x0 + int(0.455 * st_w), st_y0 + int(0.355 * st_h)
draw.rectangle([khl_u - 11, khl_v - 11, khl_u + 11, khl_v + 11], outline=(255, 198, 85, 200), width=2)
pcm_u, pcm_v = st_x0 + int(0.518 * st_w), st_y0 + int(0.338 * st_h)
draw.rectangle([pcm_u - 11, pcm_v - 11, pcm_u + 11, pcm_v + 11], outline=(105, 255, 168, 200), width=2)
# Kalrayan Hills lies north-northeast of Kolli & Pachaimalai (~11.83N, 78.72E)
kal_u, kal_v = st_x0 + int(0.546 * st_w), st_y0 + int(0.218 * st_h)
draw.rectangle([kal_u - 15, kal_v - 15, kal_u + 15, kal_v + 15], outline=(110, 224, 255, 255), width=3)
draw.line([(map_x0 + map_sz, map_y0 + int(map_sz * 0.25)), (kal_u - 15, kal_v)], fill=(110, 224, 255, 185), width=2)

img.save(OUT_PNG)
h = hashlib.sha256(open(OUT_PNG, "rb").read()).hexdigest().upper()
print("Saved", OUT_PNG, os.path.getsize(OUT_PNG), "SHA256=", h)
