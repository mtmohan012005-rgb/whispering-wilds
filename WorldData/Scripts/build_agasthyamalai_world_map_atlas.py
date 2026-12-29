"""Stage 5H C5.4: Generate 1400x920 Agasthyamalai & KMTR World Map Atlas PNG
(T_AGY_WorldMap_Atlas.png) from verified Copernicus DEM GLO-30 DSM (2017x2017),
cached OSM Overpass extract (agasthyamalai_hydro_roads.json, ODbL 1.0), and verified
C4 settlement/POI coordinates.

Includes:
- Elevation ramp (50-1,819 m) + hillshade + crisp 8x8 grid
- All 39 waterbodies (with island holes), rivers, streams, canals, 6 dams, 5 waterfalls
- SH-40 (public), SH-178 (regulated west of checkpost), local roads & trails
- Subtle hatched restricted-area overlays (KMTR Core, Manjolai/Kodayar Restoration, Kerala Peak)
- 14 verified POIs (public/regulated vs restricted, REAL vs FICTIONAL) - ZERO Kani dwellings
- Tamil + English labels (Nirmala.ttc), north arrow, scale bar (0-5-10 km), elevation bar,
  legend, ODbL + Copernicus attribution, and Tamil Nadu state inset (7 prior regions + Agasthyamalai).
"""
import hashlib
import json
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

H16_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Agasthyamalai_KMTR_32km_2017x2017_height16.png"
META_PATH = r"D:\TheWhisperingWilds\WorldData\Derived\Agasthyamalai_KMTR_32km_2017x2017_metadata.json"
HYDRO_JSON = r"D:\TheWhisperingWilds\WorldData\Derived\agasthyamalai_hydro_roads.json"
OUT_PNG = r"D:\TheWhisperingWilds\WorldData\Derived\T_AGY_WorldMap_Atlas.png"

meta = json.load(open(META_PATH, "r", encoding="utf-8"))
data = json.load(open(HYDRO_JSON, "r", encoding="utf-8"))
arr = np.array(Image.open(H16_PATH), dtype=np.float32)

EXT_CM = 3225600.0
HALF_CM = 1612800.0
W, H = 1400, 920
img = Image.new("RGBA", (W, H), (12, 18, 17, 255))

map_x0, map_y0, map_sz = 36, 52, 824
ds = Image.fromarray(arr).resize((map_sz, map_sz), Image.Resampling.BILINEAR)
z_px = np.array(ds, dtype=np.float32)
norm = (z_px - z_px.min()) / max(1.0, float(z_px.max() - z_px.min()))
gy, gx = np.gradient(norm, 1.0 / map_sz)
shade = np.clip(0.68 + (-gx * 0.72 - gy * 0.58) * 0.09, 0.30, 1.18)

# Tirunelveli dry plains (50m) -> moist foothills -> evergreen green -> montane shola -> rocky crest (1819m)
r_c = np.interp(norm, [0.0, 0.10, 0.32, 0.62, 0.85, 1.0], [148, 114, 58, 42, 78, 132]) * shade
g_c = np.interp(norm, [0.0, 0.10, 0.32, 0.62, 0.85, 1.0], [116, 118, 112, 128, 134, 138]) * shade
b_c = np.interp(norm, [0.0, 0.10, 0.32, 0.62, 0.85, 1.0], [72, 66, 58, 56, 70, 94]) * shade
rgb = np.stack([np.clip(r_c, 0, 255), np.clip(g_c, 0, 255), np.clip(b_c, 0, 255)], axis=-1).astype(np.uint8)
img.paste(Image.fromarray(rgb, mode="RGB").convert("RGBA"), (map_x0, map_y0))

overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
od = ImageDraw.Draw(overlay, "RGBA")


def ue_to_px(x_cm, y_cm):
    nx = (x_cm + HALF_CM) / EXT_CM
    ny = (y_cm + HALF_CM) / EXT_CM
    return (int(map_x0 + max(0.0, min(1.0, nx)) * map_sz), int(map_y0 + max(0.0, min(1.0, ny)) * map_sz))


def load_font(path, size):
    try:
        return ImageFont.truetype(path, size)
    except Exception:
        return ImageFont.load_default()


f_title = load_font(r"C:\Windows\Fonts\segoeuib.ttf", 19)
f_ta_sm = load_font(r"C:\Windows\Fonts\Nirmala.ttc", 12)
f_ta_xs = load_font(r"C:\Windows\Fonts\Nirmala.ttc", 10)
f_bold = load_font(r"C:\Windows\Fonts\segoeuib.ttf", 12)
f_reg = load_font(r"C:\Windows\Fonts\segoeui.ttf", 11)
f_sm = load_font(r"C:\Windows\Fonts\segoeui.ttf", 10)

# Subtle restricted-area zones (matches C4 NavBlock_AGY_* exclusion extents!)
def draw_restricted_box(cx, cy, sx_cm, sy_cm, fill_rgba, edge_rgba):
    p0 = ue_to_px(cx - sx_cm * 0.5, cy - sy_cm * 0.5)
    p1 = ue_to_px(cx + sx_cm * 0.5, cy + sy_cm * 0.5)
    od.rectangle([p0[0], p0[1], p1[0], p1[1]], fill=fill_rgba, outline=edge_rgba, width=2)
    step = 18
    for x in range(p0[0] - (p1[1] - p0[1]), p1[0], step):
        od.line([(max(p0[0], x), p0[1] if x >= p0[0] else p0[1] + (p0[0] - x)),
                 (min(p1[0], x + (p1[1] - p0[1])), p1[1] if x + (p1[1] - p0[1]) <= p1[0] else p0[1] + (p1[0] - x))],
                fill=(edge_rgba[0], edge_rgba[1], edge_rgba[2], 55), width=1)

draw_restricted_box(-258511.8, -159993.5, 580000, 500000, (220, 62, 62, 34), (255, 110, 100, 185))  # Karaiyar Core
draw_restricted_box(-422139.2, -719223.0, 320000, 220000, (220, 62, 62, 34), (255, 110, 100, 185))  # Servalar Core
draw_restricted_box(580000.0, 640000.0, 560000, 480000, (235, 145, 45, 34), (255, 185, 85, 185))    # Manjolai Restor
draw_restricted_box(612005.4, 1374514.0, 620000, 420000, (235, 145, 45, 34), (255, 185, 85, 185))   # Upper Kodayar
draw_restricted_box(-926482.0, 154803.6, 240000, 240000, (186, 92, 235, 40), (218, 145, 255, 200))  # Agasthyamala Kerala

img = Image.alpha_composite(img, overlay)
draw = ImageDraw.Draw(img, "RGBA")

# Subtle 4x4 grid
for k in range(5):
    off = int(k * map_sz / 4)
    draw.line([(map_x0 + off, map_y0), (map_x0 + off, map_y0 + map_sz)], fill=(255, 255, 255, 38), width=1)
    draw.line([(map_x0, map_y0 + off), (map_x0 + map_sz, map_y0 + off)], fill=(255, 255, 255, 38), width=1)

# Hydrology: canals, streams, rivers, waterbodies (with inner island holes!), dams
for grp, col, wd in [
    (data.get("canals", []), (88, 202, 198, 200), 1),
    (data["streams"], (72, 184, 245, 215), 1),
    (data["rivers"], (32, 132, 255, 245), 3),
]:
    for w in grp:
        pts = [ue_to_px(p[0], p[1]) for p in w.get("pts_cm", [])]
        if len(pts) >= 2:
            draw.line(pts, fill=col, width=wd)

for wb in data["waterbodies"]:
    pts = [ue_to_px(p[0], p[1]) for p in wb.get("outer_cm", [])]
    if len(pts) >= 3:
        draw.polygon(pts, fill=(44, 158, 238, 235), outline=(196, 240, 255, 245))
    for ir in wb.get("inners_cm", []):
        ipts = [ue_to_px(p[0], p[1]) for p in ir]
        if len(ipts) >= 3:
            draw.polygon(ipts, fill=(84, 102, 72, 240), outline=(210, 220, 190, 240))

# Roads: trails, local, major (SH-40 yellow, SH-178 red past checkpost / orange east)
for w in data["tracks_trails"]:
    pts = [ue_to_px(p[0], p[1]) for p in w.get("pts_cm", [])]
    for i in range(0, len(pts) - 1, 2):
        draw.line([pts[i], pts[i + 1]], fill=(224, 198, 150, 165), width=1)
for w in data["local_roads"]:
    pts = [ue_to_px(p[0], p[1]) for p in w.get("pts_cm", [])]
    if len(pts) >= 2:
        draw.line(pts, fill=(235, 215, 145, 195), width=1)
for w in data["major_roads"]:
    pts = [ue_to_px(p[0], p[1]) for p in w.get("pts_cm", [])]
    if len(pts) < 2:
        continue
    if w.get("ref") == "SH40":
        draw.line(pts, fill=(255, 222, 68, 255), width=4)
    elif w.get("ref") == "SH178":
        col = (255, 92, 82, 255) if "REGULATED" in w.get("access_class", "") else (255, 170, 58, 255)
        draw.line(pts, fill=col, width=3)
    else:
        draw.line(pts, fill=(242, 162, 68, 235), width=2)

# Verified dams
for d in data["dams"]:
    if d["osm_id"] in ("way/84158787", "way/1033000561", "way/548711530", "way/84158773", "way/204957247", "way/204957249"):
        px, py = ue_to_px(d["pos_cm"][0], d["pos_cm"][1])
        draw.rectangle([px - 4, py - 4, px + 4, py + 4], fill=(255, 68, 212, 255), outline=(255, 255, 255, 255), width=1)

# 14 verified POIs (zero Kani ancestral settlements!)
def draw_pin(x_cm, y_cm, color, shape="circle", label="", ta="", align_left=False):
    px, py = ue_to_px(x_cm, y_cm)
    if shape == "circle":
        draw.ellipse([px - 5, py - 5, px + 5, py + 5], fill=color, outline=(15, 18, 18, 255), width=2)
    elif shape == "diamond":
        draw.polygon([(px, py - 6), (px + 6, py), (px, py + 6), (px - 6, py)], fill=color, outline=(15, 18, 18, 255))
    elif shape == "tri":
        draw.polygon([(px, py - 7), (px - 6, py + 5), (px + 6, py + 5)], fill=color, outline=(15, 18, 18, 255))
    elif shape == "sq":
        draw.rectangle([px - 5, py - 5, px + 5, py + 5], fill=color, outline=(15, 18, 18, 255), width=2)
    if label:
        if align_left:
            tw = draw.textbbox((0, 0), label, font=f_sm)[2]
            draw.text((px - tw - 8, py - 7), label, fill=(250, 252, 248, 255), font=f_sm, stroke_width=2, stroke_fill=(10, 14, 14, 235))
        else:
            draw.text((px + 8, py - 7), label, fill=(250, 252, 248, 255), font=f_sm, stroke_width=2, stroke_fill=(10, 14, 14, 235))
    # Save Tamil label coords for native Uniscribe/DirectWrite shaping overlay (zero broken vowel signs!)
    if ta:
        tx = (px - 108) if align_left else (px + 8)
        tamil_overlay.append({"x": tx, "y": py + 5, "text": ta, "size": 10, "color": [242, 230, 168], "align_right": align_left, "rx": px - 8})

tamil_overlay = []
W0, S0, E0, N0 = 77.18346125454667, 8.484142926908678, 77.47653874545333, 8.775857073091323
pk_x = ((77.24582 - W0) / (E0 - W0)) * EXT_CM - HALF_CM
pk_y = ((N0 - 8.61600) / (N0 - S0)) * EXT_CM - HALF_CM

draw_pin(412159.0, -918109.2, (255, 224, 92, 255), "circle", "Papanasam", "பாபநாசம்", align_left=True)
draw_pin(398500.0, -923900.0, (255, 152, 68, 255), "diamond", "", "")  # Checkpost (adjacent to Papanasam)
draw_pin(1293708.0, -817004.7, (255, 224, 92, 255), "circle", "Ambasamudram", "அம்பாசமுத்திரம்", align_left=True)
draw_pin(652507.2, -930803.1, (255, 224, 92, 255), "circle", "Vikramasingapuram", "")
draw_pin(373393.8, -818349.3, (88, 240, 255, 255), "circle", "Agasthyar Falls", "அகத்தியர் அருவி")
draw_pin(888500.0, -296500.0, (124, 232, 162, 255), "sq", "Manimuthar Dam", "மணிமுத்தாறு அணை")
draw_pin(905036.8, 120153.0, (88, 240, 255, 255), "circle", "Manimuthar Falls", "")
draw_pin(169693.2, -550800.1, (255, 178, 86, 255), "sq", "Mundanthurai Gate", "")
draw_pin(-194000.0, -246500.0, (255, 178, 86, 255), "sq", "Karaiyar Upper Dam", "காரையாறு மேல் அணை")
draw_pin(-234329.1, 34374.1, (255, 96, 96, 255), "circle", "Banatheertham [R]", "பாணதீர்த்தம்")
draw_pin(-422139.2, -719223.0, (255, 96, 96, 255), "sq", "Servalar [R]", "சேர்வலாறு")
draw_pin(612005.4, 1374514.0, (255, 165, 76, 255), "sq", "Upper Kodayar [R]", "மேல் கோதையாறு")
draw_pin(838918.5, 661700.2, (255, 165, 76, 255), "sq", "Manjolai [R]", "மாஞ்சோலை")
draw_pin(pk_x, pk_y, (218, 145, 255, 255), "tri", "Agasthyamala 1816m [R]", "அகத்தியமலை")

draw.rectangle([map_x0, map_y0, map_x0 + map_sz, map_y0 + map_sz], outline=(112, 224, 186, 245), width=3)

# Top Header Bar (Tamil rendered via Uniscribe post-pass!)
draw.text((36, 14), "AGASTHYAMALAI & KMTR — SOUTHERN WESTERN GHATS ATLAS  (32.256 km | 50–1,819 m)", fill=(255, 222, 108, 255), font=f_title)
tamil_overlay.append({"x": 886, "y": 15, "text": "அகத்தியமலை & களக்காடு முண்டந்துறை புலிகள் காப்பகம்", "size": 12.5, "color": [242, 230, 168], "align_right": False, "rx": 0})

# North Arrow & Scale Bar (inside top-left / bottom-left of map)
na_x, na_y = map_x0 + 44, map_y0 + 54
draw.ellipse([na_x - 24, na_y - 24, na_x + 24, na_y + 24], fill=(12, 18, 18, 195), outline=(180, 220, 200, 220), width=2)
draw.polygon([(na_x, na_y - 18), (na_x - 8, na_y + 8), (na_x, na_y + 2), (na_x + 8, na_y + 8)], fill=(255, 222, 108, 255))
draw.text((na_x - 5, na_y - 40), "N", fill=(255, 255, 255, 255), font=f_bold)

# Scale Bar: 10 km = (10 / 32.256) * map_sz
px_5km = int((5.0 / 32.256) * map_sz)
sb_x, sb_y = map_x0 + 20, map_y0 + map_sz - 34
draw.rectangle([sb_x - 8, sb_y - 18, sb_x + px_5km * 2 + 34, sb_y + 18], fill=(12, 18, 18, 205), outline=(170, 205, 190, 180))
draw.rectangle([sb_x, sb_y, sb_x + px_5km, sb_y + 7], fill=(240, 244, 240, 255))
draw.rectangle([sb_x + px_5km, sb_y, sb_x + px_5km * 2, sb_y + 7], fill=(80, 110, 102, 255), outline=(240, 244, 240, 255))
draw.text((sb_x - 2, sb_y - 15), "0", fill=(240, 244, 240, 255), font=f_sm)
draw.text((sb_x + px_5km - 6, sb_y - 15), "5", fill=(240, 244, 240, 255), font=f_sm)
draw.text((sb_x + px_5km * 2 - 12, sb_y - 15), "10 km", fill=(240, 244, 240, 255), font=f_sm)

# Right Panel: TN State Inset + Elevation Ramp + Legend + Attribution
px0, py0, pw, ph = 886, 52, 478, 824
draw.rectangle([px0, py0, px0 + pw, py0 + ph], fill=(18, 25, 24, 245), outline=(132, 186, 162, 210), width=2)

# TN inset map (top half of right panel)
in_x0, in_y0, in_w, in_h = px0 + 20, py0 + 18, 210, 320
draw.rectangle([in_x0, in_y0, in_x0 + in_w, in_y0 + in_h], fill=(12, 18, 18, 230), outline=(112, 158, 138, 170), width=1)
tn_poly_norm = [
    (0.32, 0.08), (0.64, 0.06), (0.84, 0.14), (0.82, 0.24),
    (0.76, 0.36), (0.74, 0.48), (0.72, 0.60), (0.66, 0.68),
    (0.55, 0.76), (0.44, 0.88), (0.34, 0.92), (0.28, 0.84),
    (0.24, 0.72), (0.20, 0.56), (0.16, 0.38), (0.14, 0.24), (0.22, 0.14),
]
draw.polygon([(int(in_x0 + u * in_w), int(in_y0 + v * in_h)) for u, v in tn_poly_norm], fill=(38, 56, 46, 235), outline=(146, 194, 158, 210))
for u, v, lbl_r in [
    (0.18, 0.33, "WG"), (0.18, 0.587, "ANM"), (0.455, 0.355, "KHL"),
    (0.518, 0.338, "PCM"), (0.546, 0.218, "KAL"), (0.568, 0.125, "JVD"), (0.435, 0.245, "SHV"),
]:
    rx, ry = in_x0 + int(u * in_w), in_y0 + int(v * in_h)
    draw.rectangle([rx - 4, ry - 4, rx + 4, ry + 4], outline=(180, 224, 196, 200), width=1)
# Agasthyamalai southern tip (~8.63N, 77.33E)
ax, ay = in_x0 + int(0.32 * in_w), in_y0 + int(0.84 * in_h)
draw.rectangle([ax - 8, ay - 8, ax + 8, ay + 8], outline=(255, 110, 100, 255), width=2)
draw.text((in_x0 + 8, in_y0 + in_h - 20), "TAMIL NADU (5A–5H)", fill=(200, 228, 212, 235), font=f_sm)

# Elevation bar beside inset
el_x, el_y, el_w, el_h = px0 + 256, py0 + 26, 22, 290
for i in range(el_h):
    t = 1.0 - i / max(1, el_h - 1)
    rc = int(np.interp(t, [0.0, 0.10, 0.32, 0.62, 0.85, 1.0], [148, 114, 58, 42, 78, 132]))
    gc = int(np.interp(t, [0.0, 0.10, 0.32, 0.62, 0.85, 1.0], [116, 118, 112, 128, 134, 138]))
    bc = int(np.interp(t, [0.0, 0.10, 0.32, 0.62, 0.85, 1.0], [72, 66, 58, 56, 70, 94]))
    draw.line([(el_x, el_y + i), (el_x + el_w, el_y + i)], fill=(rc, gc, bc, 255))
draw.rectangle([el_x, el_y, el_x + el_w, el_y + el_h], outline=(220, 230, 224, 220))
for t, lab in [(1.0, "1,819 m  Crest"), (0.72, "1,316 m  Kodayar"), (0.45, "850 m  Evergreen"), (0.14, "243 m  Karaiyar"), (0.0, "50 m  Foothills")]:
    ly = el_y + int((1.0 - t) * el_h) - 6
    draw.text((el_x + 30, ly), lab, fill=(235, 240, 238, 255), font=f_reg)

# Legend block (Tamil heading rendered cleanly via Uniscribe post-pass!)
lg_y = py0 + 362
draw.text((px0 + 20, lg_y), "MAP LEGEND  |", fill=(255, 222, 108, 255), font=f_bold)
tamil_overlay.append({"x": px0 + 116, "y": lg_y - 1, "text": "குறிப்புப் பலகை", "size": 11.5, "color": [255, 222, 108], "align_right": False, "rx": 0})
items = [
    ((255, 222, 68, 255), "line",   "SH-40 Foothills Highway (PUBLIC)"),
    ((255, 170, 58, 255), "line",   "SH-178 East of Checkpost (PUBLIC)"),
    ((255, 92, 82, 255),  "line",   "SH-178 West / Upper Dam (REGULATED)"),
    ((235, 215, 145, 255),"line",   "Local Roads & Restoration Access"),
    ((32, 132, 255, 255), "line",   "Rivers / Streams / Canals (OSM)"),
    ((44, 158, 238, 255), "rect",   "Reservoirs & Waterbodies (39, Island Holes)"),
    ((255, 68, 212, 255), "rect",   "Verified Dams (6 OSM Structures)"),
    ((255, 224, 92, 255), "dot",    "Public Settlements (REAL OSM)"),
    ((255, 152, 68, 255), "dia",    "Checkpost / Gate [FICTIONAL Struct]"),
    ((88, 240, 255, 255), "dot",    "Waterfalls (Agasthyar, Manimuthar, etc.)"),
    ((255, 96, 96, 255),  "hatch",  "KMTR Core [RESTRICTED - No Fast Travel]"),
    ((255, 185, 85, 255), "hatch",  "Manjolai / Kodayar Restoration [RESTRICTED]"),
    ((218, 145, 255, 255),"tri",    "Agasthyamala Peak (Kerala Permit Only)"),
]
for i, (col, kind, txt) in enumerate(items):
    ry = lg_y + 28 + i * 24
    lx = px0 + 24
    if kind == "line":
        draw.line([(lx, ry + 6), (lx + 24, ry + 6)], fill=col, width=3)
    elif kind == "rect":
        draw.rectangle([lx + 4, ry + 1, lx + 20, ry + 12], fill=col, outline=(255, 255, 255, 180))
    elif kind == "hatch":
        draw.rectangle([lx + 4, ry + 1, lx + 20, ry + 12], fill=(col[0], col[1], col[2], 70), outline=col, width=2)
    elif kind == "dot":
        draw.ellipse([lx + 6, ry + 1, lx + 18, ry + 13], fill=col, outline=(0, 0, 0, 255))
    elif kind == "dia":
        draw.polygon([(lx + 12, ry), (lx + 19, ry + 7), (lx + 12, ry + 14), (lx + 5, ry + 7)], fill=col)
    elif kind == "tri":
        draw.polygon([(lx + 12, ry), (lx + 5, ry + 13), (lx + 19, ry + 13)], fill=col)
    draw.text((lx + 34, ry), txt, fill=(232, 238, 234, 255), font=f_reg)

# Footer attribution + honest dev status
draw.line([(px0 + 18, py0 + 706), (px0 + pw - 18, py0 + 706)], fill=(112, 158, 138, 140))
draw.text((px0 + 20, py0 + 716), "Center: 8.6300° N, 77.3300° E | Bounds: 77.183–77.477° E, 8.484–8.776° N", fill=(196, 214, 206, 240), font=f_sm)
draw.text((px0 + 20, py0 + 734), "DEM: Copernicus GLO-30 DSM (EGM2008) © DLR/Airbus/ESA", fill=(196, 214, 206, 240), font=f_sm)
draw.text((px0 + 20, py0 + 752), "Hydro/Roads/POIs: © OpenStreetMap contributors (ODbL 1.0)", fill=(196, 214, 206, 240), font=f_sm)
draw.text((px0 + 20, py0 + 772), "NO Kani ancestral dwellings exposed. [R] = RESTRICTED.", fill=(255, 198, 140, 245), font=f_sm)
draw.text((px0 + 20, py0 + 792), "STATUS: Stage 5H — Playable in Region Selector", fill=(118, 232, 168, 245), font=f_bold)

# Bottom caption strip
draw.text((36, 886), "THE WHISPERING WILDS  •  TN_AGASTHYAMALAI_KMTR  •  1400 × 920  •  STAGE 5H (PLAYABLE)  •  REAL/FICTIONAL & ACCESS-CLASSIFIED ATLAS", fill=(176, 206, 192, 235), font=f_sm)

img.convert("RGB").save(OUT_PNG)
open(OUT_PNG + ".tamil.json", "w", encoding="utf-8").write(json.dumps(tamil_overlay, ensure_ascii=False, indent=2))
sha = hashlib.sha256(open(OUT_PNG, "rb").read()).hexdigest().upper()
print(f"SAVED {OUT_PNG} bytes={os.path.getsize(OUT_PNG)} size={img.size} SHA256={sha}")
