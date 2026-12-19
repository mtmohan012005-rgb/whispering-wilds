"""Generate 30 Stage 5D Pachaimalai Hills & Eastern Ghats textures (gneiss, loam, emerald turf, sal, tapioca, cashew, thatch)."""

import math
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\Pachaimalai\Textures"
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
# A. Pachaimalai Valley Clay-Loam Soil (warmer umber-ochre loam for tapioca/millet foothill & plateau basins)
f_base = tileable_fbm(s_ground, octaves=6, base_freq=5, seed=501)
f_grit = tileable_fbm(s_ground, octaves=5, base_freq=22, seed=502)
c_loam = np.stack([0.33 + 0.13 * f_base - 0.04 * f_grit, 0.24 + 0.10 * f_base - 0.03 * f_grit, 0.15 + 0.06 * f_base], axis=-1)
litter = np.clip((f_grit - 0.58) * 2.4, 0.0, 1.0)[..., None]
c_loam = c_loam * (1.0 - 0.30 * litter) + np.array([0.40, 0.35, 0.20]) * (0.30 * litter)
save_rgb_pair("T_PCM_ValleyLoam", c_loam, 0.65 * f_base + 0.35 * f_grit, strength=10.0)

# B. Rounded Paleoproterozoic Granitic Gneiss (banded cool grey-buff stone + subtle moss patina)
f_band = tileable_fbm(s_ground, octaves=6, base_freq=4, seed=511, stretch_x=2.4, stretch_y=0.65)
f_crk = tileable_voronoi_edges(s_ground, cells=8, seed=512)
c_rock = np.stack([0.36 + 0.14 * f_band, 0.34 + 0.13 * f_band, 0.31 + 0.11 * f_band], axis=-1)
c_rock *= (0.50 + 0.50 * f_crk[..., None])
patina = np.clip((tileable_fbm(s_ground, octaves=4, base_freq=8, seed=513) - 0.60) * 2.3, 0.0, 1.0)[..., None]
c_rock = c_rock * (1.0 - 0.32 * patina) + np.array([0.26, 0.32, 0.20]) * (0.32 * patina)
save_rgb_pair("T_PCM_GraniteGneiss", c_rock, 0.55 * f_band + 0.45 * f_crk, strength=13.5)

# C. Verdant Emerald Monsoon Hill Turf (giving "Pachai Malai" / Green Hills signature rich greenery)
f_t1 = tileable_fbm(s_ground, octaves=6, base_freq=6, seed=521)
f_t2 = tileable_fbm(s_ground, octaves=5, base_freq=26, seed=522)
c_turf = np.stack([0.13 + 0.11 * f_t2, 0.34 + 0.16 * f_t1, 0.12 + 0.07 * f_t2], axis=-1)
sun = np.clip((tileable_fbm(s_ground, octaves=4, base_freq=9, seed=523) - 0.58) * 2.0, 0.0, 1.0)[..., None]
c_turf = c_turf * (1.0 - 0.28 * sun) + np.array([0.32, 0.44, 0.16]) * (0.28 * sun)
save_rgb_pair("T_PCM_EmeraldTurf", c_turf, 0.6 * f_t1 + 0.4 * f_t2, strength=9.0)

# 2. 512x512 Bark & Architecture Pairs
s_pbr = 512
# D. Sal-inspired tall dark grey-brown vertically fissured bark
f_sb = tileable_fbm(s_pbr, octaves=5, base_freq=5, seed=531, stretch_x=0.28, stretch_y=3.2)
c_sb = np.stack([0.23 + 0.13 * f_sb, 0.20 + 0.11 * f_sb, 0.16 + 0.09 * f_sb], axis=-1)
save_rgb_pair("T_PCM_SalBark", c_sb, f_sb, strength=13.5)

# E. Dry Deciduous mottled ash-tan bark
f_db = tileable_fbm(s_pbr, octaves=5, base_freq=6, seed=536, stretch_x=0.38, stretch_y=2.4)
c_db = np.stack([0.34 + 0.15 * f_db, 0.31 + 0.13 * f_db, 0.25 + 0.10 * f_db], axis=-1)
save_rgb_pair("T_PCM_DecidBark", c_db, f_db, strength=12.0)

# F. Jackfruit & Cashew orchard textured brown bark
f_jb = tileable_fbm(s_pbr, octaves=5, base_freq=6, seed=541, stretch_x=0.55, stretch_y=1.9)
f_jl = tileable_fbm(s_pbr, octaves=4, base_freq=10, seed=542)
c_jb = np.stack([0.22 + 0.11 * f_jb, 0.18 + 0.09 * f_jb, 0.13 + 0.07 * f_jb], axis=-1)
lich = np.clip((f_jl - 0.65) * 3.0, 0.0, 1.0)[..., None]
c_jb = c_jb * (1.0 - 0.42 * lich) + np.array([0.36, 0.41, 0.25]) * (0.42 * lich)
save_rgb_pair("T_PCM_JackfruitBark", c_jb, 0.75 * f_jb + 0.25 * f_jl, strength=11.0)

# G. Malayali hill dwelling terracotta-ochre mud plaster
f_pl = tileable_fbm(s_pbr, octaves=5, base_freq=6, seed=551)
f_pl2 = tileable_fbm(s_pbr, octaves=4, base_freq=18, seed=552)
c_pl = np.stack([0.70 + 0.10 * f_pl - 0.06 * f_pl2, 0.56 + 0.09 * f_pl - 0.05 * f_pl2, 0.41 + 0.07 * f_pl], axis=-1)
save_rgb_pair("T_PCM_MudPlaster", c_pl, 0.5 * f_pl + 0.5 * f_pl2, strength=6.5)

# H. Woven bamboo & golden-brown hill grass thatch roofing
f_th = tileable_fbm(s_pbr, octaves=5, base_freq=8, seed=556, stretch_x=0.35, stretch_y=2.8)
f_tw = tileable_fbm(s_pbr, octaves=4, base_freq=20, seed=557, stretch_x=2.2, stretch_y=0.5)
c_th = np.stack([0.46 + 0.16 * f_th - 0.06 * f_tw, 0.36 + 0.13 * f_th - 0.05 * f_tw, 0.21 + 0.08 * f_th], axis=-1)
save_rgb_pair("T_PCM_BambooThatch", c_th, 0.7 * f_th + 0.3 * f_tw, strength=11.5)

# I. Dressed granitic gneiss ashlar masonry blocks
f_st = tileable_fbm(s_pbr, octaves=5, base_freq=7, seed=561)
gy_g, gx_g = np.meshgrid(np.linspace(0, 1, s_pbr, endpoint=False), np.linspace(0, 1, s_pbr, endpoint=False), indexing="ij")
mortar = ((np.sin(gy_g * 6 * 2 * math.pi) > 0.94) | (np.sin((gx_g + 0.15 * np.floor(gy_g * 6)) * 3 * 2 * math.pi) > 0.95)).astype(np.float32)
c_st = np.stack([0.44 + 0.12 * f_st, 0.43 + 0.11 * f_st, 0.41 + 0.10 * f_st], axis=-1) * (1.0 - 0.36 * mortar[..., None])
save_rgb_pair("T_PCM_GneissStone", c_st, np.clip(f_st - 0.4 * mortar, 0.0, 1.0), strength=12.0)


# 3. 512x512 RGBA Leaf & Crop Cards
def make_leaf_card(seed: int, n_leaves: int, col_lo: tuple, col_hi: tuple, l_len: int, l_wid: int, fruit_col=None, n_fruits: int = 0) -> Image.Image:
    rng = random.Random(seed)
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    dr.line([(256, 504), (252, 260), (260, 48)], fill=(76, 60, 40, 255), width=8)
    for _ in range(n_leaves):
        bx = rng.randint(150, 362)
        by = rng.randint(60, 440)
        ang = rng.uniform(-1.35, 1.35)
        ca, sa = math.cos(ang), math.sin(ang)
        tip = (bx + sa * l_len, by - ca * l_len)
        dr.line([(256, max(by, min(480, by + 36))), (bx, by)], fill=(82, 68, 44, 255), width=3)
        poly = []
        for t_i in range(14):
            t = t_i / 13.0
            rad = math.sin(math.pi * t) ** 0.85 * l_wid
            cx = bx + sa * (t * l_len)
            cy = by - ca * (t * l_len)
            poly.append((cx + ca * rad, cy + sa * rad))
        for t_i in range(13, -1, -1):
            t = t_i / 13.0
            rad = math.sin(math.pi * t) ** 0.85 * l_wid
            cx = bx + sa * (t * l_len)
            cy = by - ca * (t * l_len)
            poly.append((cx - ca * rad, cy - sa * rad))
        u = rng.random()
        col = tuple(int(col_lo[k] * (1.0 - u) + col_hi[k] * u) for k in range(3)) + (255,)
        dr.polygon(poly, fill=col)
        dr.line([(bx, by), tip], fill=(min(255, col[0] + 22), min(255, col[1] + 28), col[2], 255), width=2)
    if fruit_col and n_fruits > 0:
        for _ in range(n_fruits):
            fx = rng.randint(185, 327)
            fy = rng.randint(150, 420)
            rx = rng.randint(8, 13)
            ry = rng.randint(10, 17)
            dr.ellipse([fx - rx, fy - ry, fx + rx, fy + ry], fill=fruit_col)
    return im


finalize_foliage("T_PCM_SalCanopy", make_leaf_card(601, 28, (22, 82, 34), (48, 128, 48), 124, 38))
finalize_foliage("T_PCM_DecidLeaf", make_leaf_card(602, 26, (58, 96, 36), (112, 138, 52), 108, 34))
finalize_foliage("T_PCM_JackfruitLeaf", make_leaf_card(603, 22, (28, 86, 34), (62, 124, 44), 125, 44, fruit_col=(154, 142, 46, 255), n_fruits=4))
finalize_foliage("T_PCM_CashewLeaf", make_leaf_card(604, 24, (36, 92, 40), (74, 126, 48), 106, 40, fruit_col=(206, 124, 34, 255), n_fruits=6))

# Palmately lobed Tapioca / Cassava leaf fan + Green Foothill Scrub
im_tap = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
dr_t = ImageDraw.Draw(im_tap)
rng_t = random.Random(605)
dr_t.line([(256, 506), (254, 270), (256, 120)], fill=(116, 108, 72, 255), width=10)
for stem_y in (360, 270, 195, 130):
    for side in (-1, 1):
        cx = 256 + side * rng_t.randint(52, 92)
        cy = stem_y - rng_t.randint(25, 55)
        dr_t.line([(256, stem_y + 20), (cx, cy)], fill=(142, 82, 74, 255), width=4)
        for ang_deg in range(-75, 80, 30):
            ang = math.radians(ang_deg + side * 12)
            l_len = rng_t.randint(74, 98)
            tip = (cx + math.sin(ang) * l_len, cy - math.cos(ang) * l_len)
            ca, sa = math.cos(ang), math.sin(ang)
            poly = [
                (cx - ca * 7, cy - sa * 7),
                (cx + sa * l_len * 0.48 - ca * 14, cy - ca * l_len * 0.48 - sa * 14),
                tip,
                (cx + sa * l_len * 0.48 + ca * 14, cy - ca * l_len * 0.48 + sa * 14),
                (cx + ca * 7, cy + sa * 7),
            ]
            col = (rng_t.randint(44, 72), rng_t.randint(122, 166), rng_t.randint(42, 68), 255)
            dr_t.polygon(poly, fill=col)
            dr_t.line([(cx, cy), tip], fill=(138, 186, 104, 255), width=2)
finalize_foliage("T_PCM_TapiocaLeaf", im_tap)

finalize_foliage("T_PCM_GreenScrub", make_leaf_card(606, 40, (68, 102, 42), (124, 138, 56), 82, 14))

print("Generated textures in", OUT_DIR, "count=", len(os.listdir(OUT_DIR)))
