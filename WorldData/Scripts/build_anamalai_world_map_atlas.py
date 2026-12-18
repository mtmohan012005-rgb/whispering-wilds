"""Generate 1400x920 Anamalai & Tamil Nadu World Map Atlas PNG from verified Copernicus DEM."""

import json
import os
import numpy as np
from PIL import Image, ImageDraw

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Anamalai_Valparai_8km_2017x2017_height16.png"
ROUTES_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\anamalai_routes.json"
OUT_PNG = r"D:\TheWhisperingWilds\WorldData\Derived\T_ANM_WorldMap_Atlas.png"

arr = np.array(Image.open(H16_PATH), dtype=np.float32)
routes_data = json.load(open(ROUTES_JSON, "r", encoding="utf-8"))
routes = routes_data["routes"]

W, H = 1400, 920
img = Image.new("RGBA", (W, H), (14, 22, 26, 255))
draw = ImageDraw.Draw(img)

map_x0, map_y0, map_sz = 36, 46, 820
ds = Image.fromarray(arr).resize((map_sz, map_sz), Image.Resampling.BILINEAR)
z_px = np.array(ds, dtype=np.float32)
norm = (z_px - z_px.min()) / max(1.0, (z_px.max() - z_px.min()))
gy, gx = np.gradient(norm, 1.0 / map_sz)
shade = np.clip(0.58 + (-gx * 0.65 - gy * 0.55) * 0.08, 0.30, 1.15)

# Tropical evergreen emerald -> Valparai mid-valley olive -> steep wet gneiss / golden Grass Hills ridge
r_c = np.interp(norm, [0.0, 0.25, 0.50, 0.78, 1.0], [26, 30, 42, 68, 118]) * shade
g_c = np.interp(norm, [0.0, 0.25, 0.50, 0.78, 1.0], [52, 76, 98, 116, 128]) * shade
b_c = np.interp(norm, [0.0, 0.25, 0.50, 0.78, 1.0], [44, 46, 52, 56, 72]) * shade
rgb = np.stack([np.clip(r_c, 0, 255), np.clip(g_c, 0, 255), np.clip(b_c, 0, 255)], axis=-1).astype(np.uint8)
img.paste(Image.fromarray(rgb, mode="RGB").convert("RGBA"), (map_x0, map_y0))

for k in range(5):
    off = int(k * map_sz / 4)
    draw.line([(map_x0 + off, map_y0), (map_x0 + off, map_y0 + map_sz)], fill=(255, 255, 255, 42), width=1)
    draw.line([(map_x0, map_y0 + off), (map_x0 + map_sz, map_y0 + off)], fill=(255, 255, 255, 42), width=1)
draw.rectangle([map_x0, map_y0, map_x0 + map_sz, map_y0 + map_sz], outline=(110, 225, 165, 210), width=3)


def ue_to_px(x_cm, y_cm):
    nx = (x_cm + 403200.0) / 806400.0
    ny = (y_cm + 403200.0) / 806400.0
    return (int(map_x0 + nx * map_sz), int(map_y0 + ny * map_sz))


# Sholayar Reservoir + Gorge Plunge Pool + DEM-traced rivers
px_sho = ue_to_px(-359665, -106256)
draw.ellipse([px_sho[0] - 28, px_sho[1] - 22, px_sho[0] + 28, px_sho[1] + 22], fill=(65, 185, 250, 235), outline=(210, 245, 255, 255), width=2)
px_gp = ue_to_px(-362600, -370000)
draw.ellipse([px_gp[0] - 10, px_gp[1] - 10, px_gp[0] + 10, px_gp[1] + 10], fill=(75, 195, 255, 240), outline=(210, 245, 255, 255), width=2)

for rname in ("River_GrassHills_to_Confluence", "River_Confluence_to_Sholayar", "River_GorgeSpillway_to_Crest", "River_GorgePlunge_to_Sink"):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    draw.line(pts, fill=(75, 195, 255, 235), width=4)

for rname in ("Road_SW_to_Valparai", "Road_Valparai_to_Sholayar", "Road_Valparai_to_Topslip"):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    draw.line(pts, fill=(248, 204, 102, 240), width=4)

for rname in ("Trail_Valparai_to_GrassHills", "Trail_Sholayar_to_GorgeOverlook", "Trail_Topslip_to_EastValley"):
    pts = [ue_to_px(p[0], p[1]) for p in routes[rname]]
    for i in range(0, len(pts) - 1, 2):
        draw.line([pts[i], pts[i + 1]], fill=(235, 226, 196, 210), width=2)

# Right panel: Tamil Nadu State Macro Map (both WG and Anamalai marked, highlighting Anamalai emerald)
st_x0, st_y0, st_w, st_h = 890, 46, 474, 820
draw.rectangle([st_x0, st_y0, st_x0 + st_w, st_y0 + st_h], fill=(18, 28, 34, 240), outline=(140, 165, 155, 180), width=2)
tn_poly_norm = [
    (0.32, 0.08), (0.64, 0.06), (0.84, 0.14), (0.82, 0.24),
    (0.76, 0.36), (0.74, 0.48), (0.72, 0.60), (0.66, 0.68),
    (0.55, 0.76), (0.44, 0.88), (0.34, 0.92), (0.28, 0.84),
    (0.24, 0.72), (0.20, 0.56), (0.16, 0.38), (0.14, 0.24),
    (0.22, 0.14),
]
draw.polygon([(int(st_x0 + u * st_w), int(st_y0 + v * st_h)) for u, v in tn_poly_norm], fill=(38, 62, 52, 230), outline=(120, 195, 160, 210))
cauvery_norm = [(0.24, 0.34), (0.40, 0.39), (0.56, 0.45), (0.74, 0.49)]
draw.line([(int(st_x0 + u * st_w), int(st_y0 + v * st_h)) for u, v in cauvery_norm], fill=(75, 195, 255, 220), width=3)

# Western Ghats 20km square (muted gold) + Anamalai 8km square (active bright emerald!) + leader line
wg_u, wg_v = st_x0 + int(0.18 * st_w), st_y0 + int(0.33 * st_h)
draw.rectangle([wg_u - 16, wg_v - 16, wg_u + 16, wg_v + 16], outline=(215, 185, 95, 190), width=2)
anm_u, anm_v = st_x0 + int(0.18 * st_w), st_y0 + int(0.587 * st_h)
draw.rectangle([anm_u - 14, anm_v - 14, anm_u + 14, anm_v + 14], outline=(90, 255, 145, 255), width=3)
draw.line([(map_x0 + map_sz, map_y0 + int(map_sz * 0.52)), (anm_u - 14, anm_v)], fill=(90, 255, 145, 160), width=2)

img.save(OUT_PNG)
print("Saved", OUT_PNG, os.path.getsize(OUT_PNG))
