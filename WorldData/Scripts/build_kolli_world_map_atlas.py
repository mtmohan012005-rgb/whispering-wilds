"""Generate 1400x920 Kolli Hills & Tamil Nadu World Map Atlas PNG directly from verified Copernicus DEM & routes."""

import json
import os
import numpy as np
from PIL import Image, ImageDraw

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\KolliHills_EasternGhats_8km_2017x2017_height16.png"
ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\kolli_hills_routes.json"
OUT_PNG = r"D:\TheWhisperingWilds\WorldData\Derived\T_KHL_WorldMap_Atlas.png"

arr = np.array(Image.open(H16_PATH), dtype=np.float32)
routes_data = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
routes = routes_data["routes"]

W, H = 1400, 920
img = Image.new("RGBA", (W, H), (16, 20, 22, 255))
draw = ImageDraw.Draw(img)

map_x0, map_y0, map_sz = 36, 46, 820
ds = Image.fromarray(arr).resize((map_sz, map_sz), Image.Resampling.BILINEAR)
z_px = np.array(ds, dtype=np.float32)
norm = (z_px - z_px.min()) / max(1.0, (z_px.max() - z_px.min()))
gy, gx = np.gradient(norm, 1.0 / map_sz)
shade = np.clip(0.60 + (-gx * 0.65 - gy * 0.55) * 0.08, 0.30, 1.15)

# Dry ochre-scrub foothills -> Eastern Ghats laterite & deciduous -> Coffee/Jackfruit plateau green -> Shola crest
r_c = np.interp(norm, [0.0, 0.28, 0.58, 0.80, 1.0], [108, 122, 74, 52, 88]) * shade
g_c = np.interp(norm, [0.0, 0.28, 0.58, 0.80, 1.0], [74, 86, 102, 114, 126]) * shade
b_c = np.interp(norm, [0.0, 0.28, 0.58, 0.80, 1.0], [42, 46, 48, 52, 64]) * shade
rgb = np.stack([np.clip(r_c, 0, 255), np.clip(g_c, 0, 255), np.clip(b_c, 0, 255)], axis=-1).astype(np.uint8)
img.paste(Image.fromarray(rgb, mode="RGB").convert("RGBA"), (map_x0, map_y0))

for k in range(5):
    off = int(k * map_sz / 4)
    draw.line([(map_x0 + off, map_y0), (map_x0 + off, map_y0 + map_sz)], fill=(255, 255, 255, 42), width=1)
    draw.line([(map_x0, map_y0 + off), (map_x0 + map_sz, map_y0 + off)], fill=(255, 255, 255, 42), width=1)
draw.rectangle([map_x0, map_y0, map_x0 + map_sz, map_y0 + map_sz], outline=(245, 195, 95, 220), width=3)


def ue_to_px(x_cm, y_cm):
    nx = (x_cm + 403200.0) / 806400.0
    ny = (y_cm + 403200.0) / 806400.0
    return (int(map_x0 + nx * map_sz), int(map_y0 + ny * map_sz))


# NW Gorge Plunge Pool + East Valley Check-Dam Reservoir + DEM Rivers
px_gp = ue_to_px(-364000, -285000)
draw.ellipse([px_gp[0] - 12, px_gp[1] - 10, px_gp[0] + 12, px_gp[1] + 10], fill=(72, 195, 255, 240), outline=(220, 248, 255, 255), width=2)
px_cd = ue_to_px(345600, -57600)
draw.ellipse([px_cd[0] - 18, px_cd[1] - 15, px_cd[0] + 18, px_cd[1] + 15], fill=(64, 185, 245, 235), outline=(220, 248, 255, 255), width=2)

for rname in ("River_Plateau_to_CheckDam", "River_SouthCrest_to_CentralValley", "River_Plateau_to_GorgeCrest", "River_GorgePool_to_Exit"):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    draw.line(pts, fill=(75, 195, 255, 235), width=4)

for rname in ("Road_GhatHairpins_to_Malaiyoor", "Road_Malaiyoor_to_CoffeeCamp", "Road_Malaiyoor_to_AgriCheckDam", "Road_Malaiyoor_to_GorgeOverlook"):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    draw.line(pts, fill=(250, 198, 92, 245), width=4)

for rname in ("Trail_Malaiyoor_to_SeekuparaCrest", "Trail_CoffeeCamp_to_CheckDam", "Trail_GorgeOverlook_to_WaterfallSteps"):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    for i in range(0, len(pts) - 1, 2):
        draw.line([pts[i], pts[i + 1]], fill=(238, 224, 186, 210), width=2)

# Right panel: Tamil Nadu State Macro Map (WG + Anamalai gold/emerald + Kolli Hills active bright amber!)
st_x0, st_y0, st_w, st_h = 890, 46, 474, 820
draw.rectangle([st_x0, st_y0, st_x0 + st_w, st_y0 + st_h], fill=(20, 26, 28, 240), outline=(170, 155, 125, 185), width=2)
tn_poly_norm = [
    (0.32, 0.08), (0.64, 0.06), (0.84, 0.14), (0.82, 0.24),
    (0.76, 0.36), (0.74, 0.48), (0.72, 0.60), (0.66, 0.68),
    (0.55, 0.76), (0.44, 0.88), (0.34, 0.92), (0.28, 0.84),
    (0.24, 0.72), (0.20, 0.56), (0.16, 0.38), (0.14, 0.24),
    (0.22, 0.14),
]
draw.polygon([(int(st_x0 + u * st_w), int(st_y0 + v * st_h)) for u, v in tn_poly_norm], fill=(42, 58, 48, 230), outline=(150, 195, 155, 210))
cauvery_norm = [(0.24, 0.34), (0.40, 0.39), (0.56, 0.45), (0.74, 0.49)]
draw.line([(int(st_x0 + u * st_w), int(st_y0 + v * st_h)) for u, v in cauvery_norm], fill=(75, 195, 255, 220), width=3)

# Western Ghats (11.40N, 76.72E) & Anamalai (10.33N, 76.95E) + Kolli Hills (11.25N, 78.34E) active!
wg_u, wg_v = st_x0 + int(0.18 * st_w), st_y0 + int(0.33 * st_h)
draw.rectangle([wg_u - 14, wg_v - 14, wg_u + 14, wg_v + 14], outline=(215, 185, 95, 190), width=2)
anm_u, anm_v = st_x0 + int(0.18 * st_w), st_y0 + int(0.587 * st_h)
draw.rectangle([anm_u - 12, anm_v - 12, anm_u + 12, anm_v + 12], outline=(90, 225, 145, 200), width=2)
# Kolli Hills sits in north-central Namakkal Eastern Ghats east of Cauvery bend (~u=0.45, v=0.355)
khl_u, khl_v = st_x0 + int(0.455 * st_w), st_y0 + int(0.355 * st_h)
draw.rectangle([khl_u - 15, khl_v - 15, khl_u + 15, khl_v + 15], outline=(255, 205, 85, 255), width=3)
draw.line([(map_x0 + map_sz, map_y0 + int(map_sz * 0.45)), (khl_u - 15, khl_v)], fill=(255, 205, 85, 175), width=2)

img.save(OUT_PNG)
print("Saved", OUT_PNG, os.path.getsize(OUT_PNG))
