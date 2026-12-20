"""Generate 30 Stage 5E Kalrayan Hills textures (clayey loam, Eastern Ghats charnockite, turf, teak, dry deciduous, orchard, acacia, millet, palm thatch, dam stone)."""

import math
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\KalrayanHills\Textures"
os.makedirs(OUT_DIR, exist_ok=True)


def tileable_fbm(
    size: int,
    octaves: int = 6,
    base_freq: int = 4,
    seed: int = 1,
    stretch_x: float = 1.0,
    stretch_y: float = 1.0,
    persistence: float = 0.52,
) -> np.ndarray:
    rng = np.random.default_rng(seed)
    fy = np.fft.fftfreq(size)[:, None] * size
    fx = np.fft.rfftfreq(size)[None, :] * size
    rad = np.hypot(fx / max(0.05, stretch_x), fy / max(0.05, stretch_y))

    spec = np.zeros_like(rad, dtype=np.complex128)
    f_low = max(1.0, float(base_freq) * 0.65)
    f_high = max(f_low + 1.0, float(base_freq) * (2.0 ** octaves))
    mask = (rad >= f_low) & (rad <= f_high)
    phase = rng.uniform(0.0, 2.0 * math.pi, size=rad.shape)
    mag = rng.normal(1.0, 0.35, size=rad.shape)
    falloff = np.power(np.maximum(rad, 1.0), -0.85 - (1.0 - persistence) * 1.1)
    spec[mask] = mag[mask] * falloff[mask] * (np.cos(phase[mask]) + 1j * np.sin(phase[mask]))
    spec[0, 0] = 0.0

    field = np.fft.irfft2(spec, s=(size, size))
    lo, hi = np.percentile(field, [1.5, 98.5])
    return np.clip((field - lo) / max(1e-6, hi - lo), 0.0, 1.0)


def tileable_voronoi_edges(size: int, cells: int = 8, seed: int = 44) -> np.ndarray:
    rng = np.random.default_rng(seed)
    pts_y = ((np.arange(cells)[:, None] + rng.random((cells, cells))) / cells).ravel()
    pts_x = ((np.arange(cells)[None, :] + rng.random((cells, cells))) / cells).ravel()
    gy, gx = np.meshgrid(
        np.linspace(0.0, 1.0, size, endpoint=False),
        np.linspace(0.0, 1.0, size, endpoint=False),
        indexing="ij",
    )
    dx = np.minimum(np.abs(gx[..., None] - pts_x[None, None, :]), 1.0 - np.abs(gx[..., None] - pts_x[None, None, :]))
    dy = np.minimum(np.abs(gy[..., None] - pts_y[None, None, :]), 1.0 - np.abs(gy[..., None] - pts_y[None, None, :]))
    part = np.partition(np.hypot(dx, dy), 1, axis=-1)
    return np.clip((part[..., 1] - part[..., 0]) * cells * 1.45, 0.0, 1.0)


def height_to_normal(h: np.ndarray, strength: float = 8.0) -> Image.Image:
    dx = 0.5 * (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    dy = 0.5 * (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nz = np.ones_like(h)
    inv_len = 1.0 / np.sqrt(dx * dx + dy * dy + nz * nz)
    rgb = np.stack([0.5 - 0.5 * dx * inv_len, 0.5 + 0.5 * dy * inv_len, 0.5 + 0.5 * nz * inv_len], axis=-1)
    return Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB")


def save_rgb_pair(name: str, rgb: np.ndarray, h: np.ndarray, strength: float = 8.0) -> None:
    Image.fromarray(np.clip(rgb * 255.0, 0, 255).astype(np.uint8), mode="RGB").save(os.path.join(OUT_DIR, f"{name}_Albedo.png"))
    norm = height_to_normal(h, strength=strength)
    if norm.size[0] != 512:
        norm = norm.resize((512, 512), Image.Resampling.BILINEAR)
    norm.save(os.path.join(OUT_DIR, f"{name}_Normal.png"))


def finalize_foliage(name: str, rgba_img: Image.Image, normal_strength: float = 3.0) -> None:
    arr = np.array(rgba_img, dtype=np.uint8)
    alpha = arr[..., 3]
    rgb = arr[..., :3].astype(np.float32)
    mask = alpha > 20
    img_rgb = Image.fromarray(arr[..., :3], mode="RGB")
    for _ in range(5):
        blurred = np.array(img_rgb.filter(ImageFilter.BoxBlur(4)), dtype=np.float32)
        img_rgb = Image.fromarray(np.clip(np.where(mask[..., None], rgb, blurred), 0, 255).astype(np.uint8), mode="RGB")
    final_arr = np.dstack([np.where(mask[..., None], arr[..., :3], np.array(img_rgb)), alpha])
    Image.fromarray(final_arr.astype(np.uint8), mode="RGBA").save(os.path.join(OUT_DIR, f"{name}_RGBA.png"))
    lum = (arr[..., :3].mean(axis=-1) / 255.0) * (alpha / 255.0)
    height_to_normal(lum, strength=normal_strength).save(os.path.join(OUT_DIR, f"{name}_Normal.png"))


# 1. Ground Albedos (1024x1024) + Normals (512x512)
s_ground = 1024
# A. Kalrayan Leached Clayey-Skeletal Loam (red-brown Eastern Ghats foothill & rainfed terrace soil)
f_base = tileable_fbm(s_ground, octaves=6, base_freq=5, seed=701)
f_grit = tileable_fbm(s_ground, octaves=5, base_freq=22, seed=702)
c_loam = np.stack([0.38 + 0.14 * f_base - 0.04 * f_grit, 0.25 + 0.09 * f_base - 0.03 * f_grit, 0.16 + 0.06 * f_base], axis=-1)
litter = np.clip((f_grit - 0.60) * 2.3, 0.0, 1.0)[..., None]
c_loam = c_loam * (1.0 - 0.28 * litter) + np.array([0.42, 0.34, 0.20]) * (0.28 * litter)
save_rgb_pair("T_KAL_ClayLoam", c_loam, 0.65 * f_base + 0.35 * f_grit, strength=10.5)

# B. Eastern Ghats Dark Banded Charnockite & Gneiss Cliffs
f_band = tileable_fbm(s_ground, octaves=6, base_freq=4, seed=711, stretch_x=2.2, stretch_y=0.68)
f_crk = tileable_voronoi_edges(s_ground, cells=9, seed=712)
c_rock = np.stack([0.32 + 0.15 * f_band, 0.30 + 0.14 * f_band, 0.28 + 0.12 * f_band], axis=-1)
c_rock *= (0.48 + 0.52 * f_crk[..., None])
patina = np.clip((tileable_fbm(s_ground, octaves=4, base_freq=8, seed=713) - 0.62) * 2.2, 0.0, 1.0)[..., None]
c_rock = c_rock * (1.0 - 0.26 * patina) + np.array([0.28, 0.34, 0.18]) * (0.26 * patina)
save_rgb_pair("T_KAL_Charnockite", c_rock, 0.55 * f_band + 0.45 * f_crk, strength=14.0)

# C. Kalrayan Savannah Olive-Emerald Upland Turf (Chinnya & Periya grassy hills)
f_t1 = tileable_fbm(s_ground, octaves=6, base_freq=6, seed=721)
f_t2 = tileable_fbm(s_ground, octaves=5, base_freq=26, seed=722)
c_turf = np.stack([0.16 + 0.12 * f_t2, 0.33 + 0.15 * f_t1, 0.12 + 0.06 * f_t2], axis=-1)
gold = np.clip((tileable_fbm(s_ground, octaves=4, base_freq=9, seed=723) - 0.56) * 2.0, 0.0, 1.0)[..., None]
c_turf = c_turf * (1.0 - 0.30 * gold) + np.array([0.36, 0.42, 0.16]) * (0.30 * gold)
save_rgb_pair("T_KAL_HillTurf", c_turf, 0.6 * f_t1 + 0.4 * f_t2, strength=9.0)

# 2. 512x512 Bark & Cultural Architecture Pairs
s_pbr = 512
f_tk = tileable_fbm(s_pbr, octaves=5, base_freq=5, seed=731, stretch_x=0.30, stretch_y=3.0)
c_tk = np.stack([0.28 + 0.14 * f_tk, 0.24 + 0.12 * f_tk, 0.19 + 0.09 * f_tk], axis=-1)
save_rgb_pair("T_KAL_TeakBark", c_tk, f_tk, strength=13.5)

f_db = tileable_fbm(s_pbr, octaves=5, base_freq=6, seed=736, stretch_x=0.38, stretch_y=2.4)
c_db = np.stack([0.36 + 0.14 * f_db, 0.31 + 0.12 * f_db, 0.24 + 0.10 * f_db], axis=-1)
save_rgb_pair("T_KAL_DecidBark", c_db, f_db, strength=12.0)

f_ob = tileable_fbm(s_pbr, octaves=5, base_freq=6, seed=741, stretch_x=0.55, stretch_y=1.8)
f_ol = tileable_fbm(s_pbr, octaves=4, base_freq=10, seed=742)
c_ob = np.stack([0.24 + 0.11 * f_ob, 0.19 + 0.09 * f_ob, 0.14 + 0.07 * f_ob], axis=-1)
lich = np.clip((f_ol - 0.65) * 3.0, 0.0, 1.0)[..., None]
c_ob = c_ob * (1.0 - 0.40 * lich) + np.array([0.38, 0.41, 0.25]) * (0.40 * lich)
save_rgb_pair("T_KAL_OrchardBark", c_ob, 0.75 * f_ob + 0.25 * f_ol, strength=11.0)

f_ew = tileable_fbm(s_pbr, octaves=5, base_freq=6, seed=751)
f_ew2 = tileable_fbm(s_pbr, octaves=4, base_freq=18, seed=752)
c_ew = np.stack([0.72 + 0.09 * f_ew - 0.06 * f_ew2, 0.54 + 0.09 * f_ew - 0.05 * f_ew2, 0.38 + 0.07 * f_ew], axis=-1)
save_rgb_pair("T_KAL_RedEarthWall", c_ew, 0.5 * f_ew + 0.5 * f_ew2, strength=6.8)

f_pt = tileable_fbm(s_pbr, octaves=5, base_freq=8, seed=756, stretch_x=0.32, stretch_y=2.9)
f_ptw = tileable_fbm(s_pbr, octaves=4, base_freq=22, seed=757, stretch_x=2.2, stretch_y=0.45)
c_pt = np.stack([0.48 + 0.15 * f_pt - 0.06 * f_ptw, 0.37 + 0.12 * f_pt - 0.05 * f_ptw, 0.20 + 0.07 * f_pt], axis=-1)
save_rgb_pair("T_KAL_PalmThatch", c_pt, 0.7 * f_pt + 0.3 * f_ptw, strength=11.8)

f_ds = tileable_fbm(s_pbr, octaves=5, base_freq=7, seed=761)
gy_g, gx_g = np.meshgrid(np.linspace(0, 1, s_pbr, endpoint=False), np.linspace(0, 1, s_pbr, endpoint=False), indexing="ij")
mortar = ((np.sin(gy_g * 5 * 2 * math.pi) > 0.94) | (np.sin((gx_g + 0.18 * np.floor(gy_g * 5)) * 3 * 2 * math.pi) > 0.95)).astype(np.float32)
c_ds = np.stack([0.42 + 0.11 * f_ds, 0.41 + 0.11 * f_ds, 0.39 + 0.10 * f_ds], axis=-1) * (1.0 - 0.38 * mortar[..., None])
save_rgb_pair("T_KAL_DamStone", c_ds, np.clip(f_ds - 0.42 * mortar, 0.0, 1.0), strength=12.5)


# 3. 512x512 RGBA Foliage & Crop Cards
def make_leaf_card(seed: int, n_leaves: int, col_lo: tuple, col_hi: tuple, l_len: int, l_wid: int, fruit_col=None, n_fruits: int = 0) -> Image.Image:
    rng = random.Random(seed)
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    dr.line([(256, 504), (253, 260), (258, 48)], fill=(78, 62, 42, 255), width=8)
    for _ in range(n_leaves):
        bx = rng.randint(150, 362)
        by = rng.randint(60, 440)
        ang = rng.uniform(-1.35, 1.35)
        ca, sa = math.cos(ang), math.sin(ang)
        tip = (bx + sa * l_len, by - ca * l_len)
        dr.line([(256, max(by, min(480, by + 36))), (bx, by)], fill=(84, 68, 44, 255), width=3)
        poly = []
        for t_i in range(14):
            t = t_i / 13.0
            rad = math.sin(math.pi * t) ** 0.85 * l_wid
            poly.append((bx + sa * (t * l_len) + ca * rad, by - ca * (t * l_len) + sa * rad))
        for t_i in range(13, -1, -1):
            t = t_i / 13.0
            rad = math.sin(math.pi * t) ** 0.85 * l_wid
            poly.append((bx + sa * (t * l_len) - ca * rad, by - ca * (t * l_len) - sa * rad))
        u = rng.random()
        col = tuple(int(col_lo[k] * (1.0 - u) + col_hi[k] * u) for k in range(3)) + (255,)
        dr.polygon(poly, fill=col)
        dr.line([(bx, by), tip], fill=(min(255, col[0] + 22), min(255, col[1] + 28), col[2], 255), width=2)
    if fruit_col and n_fruits > 0:
        for _ in range(n_fruits):
            fx, fy = rng.randint(185, 327), rng.randint(150, 420)
            rx, ry = rng.randint(8, 12), rng.randint(10, 15)
            dr.ellipse([fx - rx, fy - ry, fx + rx, fy + ry], fill=fruit_col)
    return im


finalize_foliage("T_KAL_TeakCanopy", make_leaf_card(801, 20, (34, 86, 32), (68, 126, 46), 134, 48))
finalize_foliage("T_KAL_DecidLeaf", make_leaf_card(802, 26, (66, 98, 38), (118, 136, 52), 108, 34))
finalize_foliage("T_KAL_OrchardLeaf", make_leaf_card(803, 24, (28, 92, 34), (62, 130, 46), 118, 38, fruit_col=(224, 158, 38, 255), n_fruits=7))
finalize_foliage("T_KAL_ScrubAcacia", make_leaf_card(804, 44, (74, 102, 40), (132, 136, 56), 76, 12))
finalize_foliage("T_KAL_SholaLeaf", make_leaf_card(805, 30, (24, 78, 36), (52, 118, 48), 112, 34))

# Golden-green Finger Millet / Samai Crop Card
im_mil = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
dr_m = ImageDraw.Draw(im_mil)
rng_m = random.Random(806)
for stem_x in range(136, 386, 22):
    top_y = rng_m.randint(75, 165)
    dx = rng_m.randint(-18, 18)
    dr_m.line([(stem_x, 504), (stem_x + dx, top_y)], fill=(96, 126, 54, 255), width=6)
    for _ in range(3):
        fx = stem_x + dx + rng_m.randint(-14, 14)
        fy = top_y + rng_m.randint(-10, 26)
        dr_m.ellipse([fx - 9, fy - 14, fx + 9, fy + 14], fill=(178, 152, 58, 255))
    for ly in range(top_y + 30, 440, 52):
        side = -1 if rng_m.random() < 0.5 else 1
        dr_m.polygon([(stem_x, ly), (stem_x + side * 52, ly - 18), (stem_x + side * 66, ly + 4), (stem_x, ly + 10)], fill=(72, 132, 46, 255))
finalize_foliage("T_KAL_MilletSorghum", im_mil)

print("Generated textures in", OUT_DIR, "count=", len(os.listdir(OUT_DIR)))
