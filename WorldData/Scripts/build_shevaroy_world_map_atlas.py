"""Generate 1400x920 Shevaroy Hills (Yercaud) & Tamil Nadu World Map Atlas PNG directly
from verified Copernicus GLO-30 DSM height16.png and shevaroy_hydro_roads.json.
Highlights ALL 7 playable Tamil Nadu hill regions (5A-5G) in the right-hand state inset.
"""
import hashlib
import json
import os
import numpy as np
from PIL import Image, ImageDraw

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Shevaroy_EasternGhats_20km_2017x2017_height16.png"
HYDRO_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\shevaroy_hydro_roads.json"
OUT_PNG = r"D:\TheWhisperingWilds\WorldData\Derived\T_SHV_WorldMap_Atlas.png"

arr = np.array(Image.open(H16_PATH), dtype=np.float32)
data = json.load(open(HYDRO_JSON, "r", encoding="utf-8"))

W, H = 1400, 920
img = Image.new("RGBA", (W, H), (14, 20, 18, 255))
draw = ImageDraw.Draw(img)

map_x0, map_y0, map_sz = 36, 46, 820
ds = Image.fromarray(arr).resize((map_sz, map_sz), Image.Resampling.BILINEAR)
z_px = np.array(ds, dtype=np.float32)
norm = (z_px - z_px.min()) / max(1.0, float(z_px.max() - z_px.min()))
gy, gx = np.gradient(norm, 1.0 / map_sz)
shade = np.clip(0.64 + (-gx * 0.65 - gy * 0.55) * 0.08, 0.30, 1.15)

# Salem dry foothills -> moist escarpment -> deep green coffee plateau -> Servarayan shola crest
r_c = np.interp(norm, [0.0, 0.25, 0.55, 0.80, 1.0], [130, 96, 52, 42, 86]) * shade
g_c = np.interp(norm, [0.0, 0.25, 0.55, 0.80, 1.0], [98, 112, 126, 138, 142]) * shade
b_c = np.interp(norm, [0.0, 0.25, 0.55, 0.80, 1.0], [56, 54, 48, 56, 70]) * shade
rgb = np.stack([np.clip(r_c, 0, 255), np.clip(g_c, 0, 255), np.clip(b_c, 0, 255)], axis=-1).astype(np.uint8)
img.paste(Image.fromarray(rgb, mode="RGB").convert("RGBA"), (map_x0, map_y0))

for k in range(5):
    off = int(k * map_sz / 4)
    draw.line([(map_x0 + off, map_y0), (map_x0 + off, map_y0 + map_sz)], fill=(255, 255, 255, 40), width=1)
    draw.line([(map_x0, map_y0 + off), (map_x0 + map_sz, map_y0 + off)], fill=(255, 255, 255, 40), width=1)
draw.rectangle([map_x0, map_y0, map_x0 + map_sz, map_y0 + map_sz], outline=(112, 224, 178, 235), width=3)


def ue_to_px(x_cm, y_cm):
    nx = (x_cm + 1008000.0) / 2016000.0
    ny = (y_cm + 1008000.0) / 2016000.0
    return (int(map_x0 + max(0.0, min(1.0, nx)) * map_sz), int(map_y0 + max(0.0, min(1.0, ny)) * map_sz))


for w in data["streams"]:
    pts = [ue_to_px(p[0], p[1]) for p in w.get("pts_cm", [])]
    if len(pts) >= 2:
        draw.line(pts, fill=(65, 178, 235, 220), width=2)

for wb in data["waterbodies"]:
    pts = [ue_to_px(p[0], p[1]) for p in wb.get("poly_cm", [])]
    if len(pts) >= 3:
        draw.polygon(pts, fill=(64, 192, 248, 240), outline=(222, 248, 255, 255))

for w in data["tracks_trails"]:
    pts = [ue_to_px(p[0], p[1]) for p in w.get("pts_cm", [])]
    for i in range(0, len(pts) - 1, 2):
        draw.line([pts[i], pts[i + 1]], fill=(230, 212, 172, 155), width=1)

for w in data["local_roads"]:
    pts = [ue_to_px(p[0], p[1]) for p in w.get("pts_cm", [])]
    if len(pts) >= 2:
        draw.line(pts, fill=(235, 195, 120, 200), width=2)

for w in data["major_roads"]:
    pts = [ue_to_px(p[0], p[1]) for p in w.get("pts_cm", [])]
    if len(pts) >= 2:
        draw.line(pts, fill=(255, 212, 92, 250), width=4)

for br in data["bridges"]:
    px = ue_to_px(br["pos_cm"][0], br["pos_cm"][1])
    draw.ellipse([px[0] - 2, px[1] - 2, px[0] + 2, px[1] + 2], fill=(255, 120, 90, 240))

for x, y, col in [
    (-135785, 108281, (255, 224, 96, 255)),   # Yercaud
    (-43406, -214055, (255, 224, 96, 255)),   # Servarayan
    (703107, 577392, (255, 224, 96, 255)),    # Kuppanur
    (-895776, -699688, (255, 224, 96, 255)),  # Danishpet
    (-249668, 48694, (96, 226, 255, 255)),    # Kiliyur Falls
]:
    px = ue_to_px(x, y)
    draw.ellipse([px[0] - 6, px[1] - 6, px[0] + 6, px[1] + 6], fill=col, outline=(20, 24, 22, 255), width=2)

for x, y in [(120000, 210000), (-390000, 80000)]:
    px = ue_to_px(x, y)
    draw.polygon([(px[0], px[1] - 6), (px[0] + 6, px[1]), (px[0], px[1] + 6), (px[0] - 6, px[1])], fill=(255, 156, 72, 255), outline=(20, 24, 22, 255))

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

for u, v, sz, col in [
    (0.18, 0.33, 12, (215, 185, 95, 190)),   # WG
    (0.18, 0.587, 11, (90, 225, 145, 200)),  # Anamalai
    (0.455, 0.355, 11, (255, 198, 85, 200)), # Kolli
    (0.518, 0.338, 11, (105, 255, 168, 200)),# Pachaimalai
    (0.546, 0.218, 12, (110, 224, 255, 200)),# Kalrayan
    (0.568, 0.125, 12, (112, 245, 182, 200)),# Javadi
]:
    px, py = st_x0 + int(u * st_w), st_y0 + int(v * st_h)
    draw.rectangle([px - sz, py - sz, px + sz, py + sz], outline=col, width=2)

# Shevaroy Hills (~11.80N, 78.22E) west of Kalrayan, north of Kolli
shv_x, shv_y = st_x0 + int(0.435 * st_w), st_y0 + int(0.245 * st_h)
draw.rectangle([shv_x - 16, shv_y - 16, shv_x + 16, shv_y + 16], outline=(112, 255, 192, 255), width=3)
draw.line([(map_x0 + map_sz, map_y0 + int(map_sz * 0.25)), (shv_x - 16, shv_y)], fill=(112, 255, 192, 200), width=2)

img.save(OUT_PNG)
h = hashlib.sha256(open(OUT_PNG, "rb").read()).hexdigest().upper()
print("Saved", OUT_PNG, os.path.getsize(OUT_PNG), "SHA256=", h)
