"""Generate 24 Stage 5C Kolli Hills & Eastern Ghats textures (terrain, flora, coffee, jackfruit, architecture)."""

import math
import os
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT_DIR = r"D:\TheWhisperingWilds\WorldData\Generated\KolliHills\Textures"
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
# A. Red-ochre ferralitic Eastern Ghats plateau soil & dry leaf litter
f_base = tileable_fbm(s_ground, octaves=6, base_freq=5, seed=301)
f_grit = tileable_fbm(s_ground, octaves=5, base_freq=22, seed=302)
c_red = np.stack([0.36 + 0.14 * f_base - 0.05 * f_grit, 0.21 + 0.09 * f_base - 0.03 * f_grit, 0.12 + 0.05 * f_base], axis=-1)
litter = np.clip((f_grit - 0.56) * 2.5, 0.0, 1.0)[..., None]
c_red = c_red * (1.0 - 0.35 * litter) + np.array([0.44, 0.33, 0.17]) * (0.35 * litter)
save_rgb_pair("T_KHL_RedLoam", c_red, 0.65 * f_base + 0.35 * f_grit, strength=10.5)

# B. Warm weathered Eastern Ghats charnockite cliff & ferric bands
f_band = tileable_fbm(s_ground, octaves=6, base_freq=4, seed=311, stretch_x=2.6, stretch_y=0.55)
f_crk = tileable_voronoi_edges(s_ground, cells=9, seed=312)
c_rock = np.stack([0.32 + 0.14 * f_band, 0.27 + 0.11 * f_band, 0.22 + 0.08 * f_band], axis=-1)
c_rock *= (0.48 + 0.52 * f_crk[..., None])
rust = np.clip((tileable_fbm(s_ground, octaves=4, base_freq=7, seed=313) - 0.58) * 2.2, 0.0, 1.0)[..., None]
c_rock = c_rock * (1.0 - 0.38 * rust) + np.array([0.42, 0.24, 0.14]) * (0.38 * rust)
save_rgb_pair("T_KHL_Charnockite", c_rock, 0.55 * f_band + 0.45 * f_crk, strength=14.0)

# C. Warm olive-emerald Kolli Hills shola/ridge turf
f_t1 = tileable_fbm(s_ground, octaves=6, base_freq=6, seed=321)
f_t2 = tileable_fbm(s_ground, octaves=5, base_freq=26, seed=322)
c_turf = np.stack([0.16 + 0.13 * f_t2, 0.31 + 0.15 * f_t1, 0.11 + 0.07 * f_t2], axis=-1)
gold = np.clip((tileable_fbm(s_ground, octaves=4, base_freq=9, seed=323) - 0.55) * 2.0, 0.0, 1.0)[..., None]
c_turf = c_turf * (1.0 - 0.36 * gold) + np.array([0.40, 0.38, 0.16]) * (0.36 * gold)
save_rgb_pair("T_KHL_MontaneTurf", c_turf, 0.6 * f_t1 + 0.4 * f_t2, strength=9.0)

# 2. 512x512 Bark & Architecture Pairs
s_pbr = 512
# D. Silver-oak / dry deciduous grey-brown fissured bark
f_bk = tileable_fbm(s_pbr, octaves=5, base_freq=5, seed=331, stretch_x=0.32, stretch_y=3.0)
c_db = np.stack([0.30 + 0.16 * f_bk, 0.27 + 0.13 * f_bk, 0.22 + 0.10 * f_bk], axis=-1)
save_rgb_pair("T_KHL_DryDecidBark", c_db, f_bk, strength=13.0)

# E. Jackfruit mottled dark brown trunk bark + warm lichen patches
f_jb = tileable_fbm(s_pbr, octaves=5, base_freq=6, seed=341, stretch_x=0.55, stretch_y=1.9)
f_jl = tileable_fbm(s_pbr, octaves=4, base_freq=10, seed=342)
c_jb = np.stack([0.21 + 0.11 * f_jb, 0.17 + 0.09 * f_jb, 0.13 + 0.07 * f_jb], axis=-1)
lich = np.clip((f_jl - 0.66) * 3.0, 0.0, 1.0)[..., None]
c_jb = c_jb * (1.0 - 0.45 * lich) + np.array([0.38, 0.42, 0.26]) * (0.45 * lich)
save_rgb_pair("T_KHL_JackfruitBark", c_jb, 0.75 * f_jb + 0.25 * f_jl, strength=11.0)

# F. Warm ochre lime-washed hill village plaster
f_pl = tileable_fbm(s_pbr, octaves=5, base_freq=6, seed=351)
f_pl2 = tileable_fbm(s_pbr, octaves=4, base_freq=18, seed=352)
c_pl = np.stack([0.74 + 0.10 * f_pl - 0.06 * f_pl2, 0.58 + 0.09 * f_pl - 0.05 * f_pl2, 0.40 + 0.07 * f_pl], axis=-1)
save_rgb_pair("T_KHL_HillPlaster", c_pl, 0.5 * f_pl + 0.5 * f_pl2, strength=6.5)

# G. Carved Eastern Ghats sandstone / temple granite blocks
f_st = tileable_fbm(s_pbr, octaves=5, base_freq=7, seed=361)
gy_g, gx_g = np.meshgrid(np.linspace(0, 1, s_pbr, endpoint=False), np.linspace(0, 1, s_pbr, endpoint=False), indexing="ij")
mortar = ((np.sin(gy_g * 6 * 2 * math.pi) > 0.94) | (np.sin((gx_g + 0.15 * np.floor(gy_g * 6)) * 3 * 2 * math.pi) > 0.95)).astype(np.float32)
c_st = np.stack([0.46 + 0.12 * f_st, 0.43 + 0.10 * f_st, 0.37 + 0.09 * f_st], axis=-1) * (1.0 - 0.35 * mortar[..., None])
save_rgb_pair("T_KHL_ChiseledStone", c_st, np.clip(f_st - 0.4 * mortar, 0.0, 1.0), strength=12.0)

# 3. 512x512 RGBA Leaf & Crop Cards
def make_leaf_card(seed: int, n_leaves: int, col_lo: tuple, col_hi: tuple, l_len: int, l_wid: int, fruit_col=None, n_fruits: int = 0) -> Image.Image:
    rng = random.Random(seed)
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    # Main woody twig spine bottom-up
    dr.line([(256, 504), (252, 260), (260, 48)], fill=(78, 62, 42, 255), width=8)
    for _ in range(n_leaves):
        bx = rng.randint(150, 362)
        by = rng.randint(60, 440)
        ang = rng.uniform(-1.35, 1.35)
        ca, sa = math.cos(ang), math.sin(ang)
        tip = (bx + sa * l_len, by - ca * l_len)
        dr.line([(256, max(by, min(480, by + 36))), (bx, by)], fill=(86, 70, 46, 255), width=3)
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
            rx = rng.randint(8, 14)
            ry = rng.randint(10, 18)
            dr.ellipse([fx - rx, fy - ry, fx + rx, fy + ry], fill=fruit_col)
    return im

finalize_foliage("T_KHL_DryDecidLeaf", make_leaf_card(401, 26, (64, 96, 38), (118, 142, 54), 108, 34))
finalize_foliage("T_KHL_CoffeeLeaf", make_leaf_card(402, 28, (24, 68, 30), (42, 102, 46), 115, 32, fruit_col=(188, 28, 32, 255), n_fruits=16))
finalize_foliage("T_KHL_JackfruitFoliage", make_leaf_card(403, 22, (28, 84, 34), (62, 122, 44), 125, 44, fruit_col=(154, 142, 46, 255), n_fruits=4))

# H. Thorny foothill scrub (golden-olive tiny acacia leaflets) & I. Finger-millet/pineapple crop tuft
im_scrub = make_leaf_card(404, 42, (98, 104, 48), (154, 138, 62), 78, 12)
finalize_foliage("T_KHL_ScrubThorns", im_scrub)

im_crop = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
dr_c = ImageDraw.Draw(im_crop)
rng_c = random.Random(405)
for _ in range(38):
    bx = rng_c.randint(135, 377)
    tx = bx + rng_c.randint(-95, 95)
    ty = rng_c.randint(52, 210)
    col = (rng_c.randint(68, 125), rng_c.randint(120, 168), rng_c.randint(36, 62), 255)
    dr_c.polygon([(bx - 12, 505), (tx, ty), (bx + 12, 505)], fill=col)
    if ty < 175:
        dr_c.ellipse([tx - 10, ty - 14, tx + 10, ty + 14], fill=(182, 144, 54, 255))
finalize_foliage("T_KHL_CropMillet", im_crop)

print("Generated textures in", OUT_DIR, "count=", len(os.listdir(OUT_DIR)))
